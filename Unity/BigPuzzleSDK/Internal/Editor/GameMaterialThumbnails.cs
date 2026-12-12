// BigPuzzleSDK: the Game Materials' pictures in the Project window. Unity's own picture of a material that uses the
// Game Material shader comes out pink there (the Inspector preview and the Scene are right), so the SDK draws its
// own over it: a sphere drawn the way the Inspector preview draws it. In memory only; nothing is saved.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BigPuzzleSDK.GameAssets {

[InitializeOnLoad]
internal static class GameMaterialThumbnails {
    private const string ShaderName = "BigPuzzleSDK/Game Material";
    private const int Size = 128;
    private const int PerFrame = 4;

    private sealed class Entry { public string hash; public Texture2D texture; }
    private static readonly Dictionary<string, Entry> cache = new Dictionary<string, Entry>();
    private static readonly List<string> queue = new List<string>();
    private static PreviewRenderUtility renderer;

    static GameMaterialThumbnails() {
        EditorApplication.projectWindowItemOnGUI += OnItem;
        EditorApplication.update += Process;
        BigWalkGameModels.Changed += ClearAll;   // the textures the preview shows come from the game
        AssemblyReloadEvents.beforeAssemblyReload += () => { ClearAll(); if (renderer != null) { renderer.Cleanup(); renderer = null; } };
    }

    private static void ClearAll() {
        foreach (Entry e in cache.Values) if (e.texture != null) UnityEngine.Object.DestroyImmediate(e.texture);
        cache.Clear();
        queue.Clear();
        EditorApplication.RepaintProjectWindow();
    }

    private static bool IsOurs(Material m) { return m != null && m.shader != null && m.shader.name == ShaderName; }

    private static string HashOf(string path, Material m) {
        string hash = AssetDatabase.GetAssetDependencyHash(path).ToString();
        if (!IsOurs(m) || !m.HasProperty("_GameMaterial") || !m.HasProperty("_Color")) return hash;
        return hash + "|" + m.GetFloat("_GameMaterial") + "|" + m.GetColor("_Color");
    }

    private static void OnItem(string guid, Rect rect) {
        if (Event.current.type != EventType.Repaint) return;
        string path = AssetDatabase.GUIDToAssetPath(guid);
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase)) return;
        if (!cache.TryGetValue(guid, out Entry entry)) {
            if (!queue.Contains(guid)) queue.Add(guid);
            return;
        }
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!IsOurs(material)) return;
        if (entry.hash != HashOf(path, material)) { if (!queue.Contains(guid)) queue.Add(guid); }
        if (entry.texture == null) return;

        // The icon part of the item: the square top of a grid cell, or the small icon in list view
        Rect icon = rect.height > rect.width * 0.9f || rect.height > 24f
            ? new Rect(rect.x, rect.y, rect.width, rect.width)
            : new Rect(rect.x + 3f, rect.y, rect.height, rect.height);
        EditorGUI.DrawRect(icon, EditorGUIUtility.isProSkin ? new Color(0.2f, 0.2f, 0.2f) : new Color(0.76f, 0.76f, 0.76f));
        GUI.DrawTexture(icon, entry.texture, ScaleMode.ScaleToFit);
    }

    private static void Process() {
        if (queue.Count == 0) return;
        int done = 0;
        while (queue.Count > 0 && done < PerFrame) {
            string guid = queue[0];
            queue.RemoveAt(0);
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var entry = new Entry { hash = material != null ? HashOf(path, material) : "" };
            if (IsOurs(material)) {
                try { entry.texture = Render(material); }
                catch (Exception ex) { Debug.LogWarning($"[PuzzleSDK] Could not draw the picture of {path}: {ex.Message}"); }
            }
            if (cache.TryGetValue(guid, out Entry old) && old.texture != null) UnityEngine.Object.DestroyImmediate(old.texture);
            cache[guid] = entry;
            done++;
        }
        EditorApplication.RepaintProjectWindow();
    }

    private static Texture2D Render(Material material) {
        if (renderer == null) renderer = new PreviewRenderUtility();
        Camera cam = renderer.camera;
        cam.fieldOfView = 30f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.32f, 0.32f, 0.32f, 1f);
        cam.transform.position = new Vector3(0f, 0f, -3.2f);
        cam.transform.rotation = Quaternion.identity;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 10f;
        renderer.BeginStaticPreview(new Rect(0, 0, Size, Size));
        renderer.DrawMesh(Resources.GetBuiltinResource<Mesh>("Sphere.fbx"), Matrix4x4.identity, material, 0);
        renderer.Render(true);
        Texture2D texture = renderer.EndStaticPreview();
        texture.hideFlags = HideFlags.HideAndDontSave;
        return texture;
    }
}

}
