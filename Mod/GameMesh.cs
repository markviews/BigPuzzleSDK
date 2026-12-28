using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using BigPuzzleSDK.GameAssets;
using UnityEngine;

namespace BigPuzzleSDK {

// A mesh read from the player's own game files (as the editor previews do), once, on another thread:
// the game doesn't let anyone read its meshes from memory
internal sealed class GameMesh {
    private static readonly Dictionary<GamePart, GameMesh> all = new Dictionary<GamePart, GameMesh>();

    private readonly GamePart part;
    private readonly Task<RippedMesh> reading;
    private Mesh mesh;
    private bool failed;

    private GameMesh(GamePart part) {
        this.part = part;
        string file = Path.Combine(Application.dataPath, "data.unity3d");
        reading = Task.Run(() => part.Read(file));
    }

    internal static GameMesh Of(GamePart part) {
        if (!all.TryGetValue(part, out GameMesh found)) all[part] = found = new GameMesh(part);
        return found;
    }

    // Null while it is still being read, or when it can't be
    internal Mesh Get(out bool done) {
        done = mesh != null || failed;
        if (done || !reading.IsCompleted) return mesh;
        done = true;
        try {
            mesh = Build(reading.Result);
        } catch (Exception ex) {
            failed = true;
            Exception inner = ex.InnerException ?? ex;
            Plugin.log.LogWarning($"[PuzzleSDK] '{part.name}' couldn't be read from the game's files, so it isn't shown: {inner.Message}");
        }
        return mesh;
    }

    // The game keeps these colours in the mesh itself, so everything under 'owner' that uses it gets a repainted copy (the caller's to
    // destroy). Only the red corners change (or the blue ones), darker ones in step; 'full' is the brightest red (or blue) in it.
    internal Mesh Repaint(GameObject owner, Color color, bool blue, float full, out bool done) {
        Mesh original = Get(out done);
        if (original == null) return null;
        Mesh copy = UnityEngine.Object.Instantiate(original);
        Color[] colors = copy.colors;
        Color chosen = color.linear;
        for (int i = 0; i < colors.Length; i++) {
            Color was = colors[i];
            float own = blue ? was.b : was.r;
            if (own < was.maxColorComponent) continue;
            float shade = own * 255f / full;
            colors[i] = new Color(chosen.r * shade, chosen.g * shade, chosen.b * shade, 1f);
        }
        copy.colors = colors;
        foreach (MeshFilter f in owner.GetComponentsInChildren<MeshFilter>(true))
            if (f.sharedMesh != null && f.sharedMesh.name == original.name) f.sharedMesh = copy;
        return copy;
    }

    private static Mesh Build(RippedMesh r) {
        int count = r.vertexCount;
        var vertices = new Vector3[count];
        for (int i = 0; i < count; i++) vertices[i] = new Vector3(r.positions[i * 3], r.positions[i * 3 + 1], r.positions[i * 3 + 2]);
        var m = new Mesh { name = r.name, hideFlags = HideFlags.HideAndDontSave };   // kept for the next puzzle that uses it
        m.vertices = vertices;
        if (r.normals != null) {
            var normals = new Vector3[count];
            for (int i = 0; i < count; i++) normals[i] = new Vector3(r.normals[i * 3], r.normals[i * 3 + 1], r.normals[i * 3 + 2]);
            m.normals = normals;
        }
        if (r.colors != null) {
            var colors = new Color32[count];
            for (int i = 0; i < count; i++) colors[i] = new Color(r.colors[i * 4], r.colors[i * 4 + 1], r.colors[i * 4 + 2], r.colors[i * 4 + 3]);
            m.colors32 = colors;
        }
        if (r.uv0 != null) {
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++) uv[i] = new Vector2(r.uv0[i * 2], r.uv0[i * 2 + 1]);
            m.uv = uv;
        }
        m.subMeshCount = r.subMeshes.Count;
        for (int s = 0; s < r.subMeshes.Count; s++) m.SetTriangles(r.subMeshes[s].indices, s);
        m.RecalculateBounds();
        return m;
    }
}

} // namespace BigPuzzleSDK
