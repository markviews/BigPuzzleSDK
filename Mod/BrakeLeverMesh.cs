using System;
using System.IO;
using System.Threading.Tasks;
using BigPuzzleSDK.GameAssets;
using UnityEngine;

namespace BigPuzzleSDK {

// The mesh of the brake lever's stand. The game keeps it as part of its dashboard mesh, which it doesn't let anyone read from
// memory, so it is read from the player's own game files (as the editor previews do), once, on another thread.
internal static class BrakeLeverMesh {
    private static Task<RippedMesh> reading;
    private static Mesh mesh;
    private static bool failed;

    internal static void Start() {
        if (reading != null) return;
        string file = Path.Combine(Application.dataPath, "data.unity3d");
        reading = Task.Run(() => BrakeLeverStand.Read(file));
    }

    // Null while it is still being read, or when it can't be
    internal static Mesh Get(out bool done) {
        done = mesh != null || failed;
        if (done || reading == null || !reading.IsCompleted) return mesh;
        done = true;
        try {
            mesh = Build(reading.Result);
        } catch (Exception ex) {
            failed = true;
            Exception inner = ex.InnerException ?? ex;
            Plugin.log.LogWarning($"[PuzzleButton] The brake lever's stand couldn't be read from the game's files, so it isn't shown: {inner.Message}");
        }
        return mesh;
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
