// The buttons on PuzzleMapMarker: Snap To Map Room puts it at the puzzle's place on the game's map, and Generate Miniature makes
// a tiny low-res copy of the puzzle out of coloured boxes.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using BigPuzzleSDK.GameAssets;

namespace BigPuzzleSDK {

[CustomEditor(typeof(PuzzleMapMarker))]
internal class PuzzleMapMarkerEditor : PuzzleComponentEditor {
    private const string GeneratedName = "Miniature (generated)";
    private const int Cells = 12;        // cells along the puzzle's longest side
    private const int MaxColors = 8;
    private const string RootFolder = "Assets/Miniature Materials";   // one asset file per puzzle, named after its root object

    public override void OnInspectorGUI() {
        base.OnInspectorGUI();
        EditorGUILayout.Space();
        if (GUILayout.Button("Snap To Map Room")) SnapToMap((PuzzleMapMarker)target);
        EditorGUILayout.HelpBox("Moves the marker to this puzzle's place on the big map in the game's map room. Press it again after moving the puzzle.", MessageType.None);
        if (GUILayout.Button("Generate Miniature")) Generate((PuzzleMapMarker)target);
        EditorGUILayout.HelpBox("Builds a tiny, blocky copy of this puzzle from coloured boxes, baked into one mesh next to the marker, and fills in Miniature. Run it again after changing the puzzle. Move or edit the result freely; a miniature you made by hand is never replaced.", MessageType.None);
    }

    private class Part { public Renderer renderer; public Color32 color; public int index; }

    // The map room's map is the world, unturned and 1:69: this is where the world's zero point is on it, at the height of the game's
    // own markers (worked out from where those stand and where their gourds are)
    private static readonly Vector3 MapOrigin = new Vector3(-113.68f, 45.30f, -482.11f);
    private const float MapScale = 0.01448f;
    private const float WorldEdge = 1024f;   // the game's terrain, and so its map, goes this far from zero

    // The puzzle's place is its Gourd Vice if it has one, else its root object
    private static void SnapToMap(PuzzleMapMarker marker) {
        Transform root = marker.transform.root;
        if (root == marker.transform) { EditorUtility.DisplayDialog("Snap To Map Room", "The marker is on the puzzle's root object, so moving it would move the whole puzzle. Put the Map Marker on a child object.", "OK"); return; }
        PuzzleGourdVice vice = root.GetComponentInChildren<PuzzleGourdVice>(true);
        Vector3 place = vice != null ? vice.transform.position : root.position;
        if (Mathf.Abs(place.x) > WorldEdge || Mathf.Abs(place.z) > WorldEdge) {
            EditorUtility.DisplayDialog("Snap To Map Room", "This puzzle is outside the area the game's map shows.", "OK");
            return;
        }
        Undo.RecordObject(marker.transform, "Snap To Map Room");
        marker.transform.SetPositionAndRotation(MapOrigin + place * MapScale, Quaternion.identity);
        PrefabUtility.RecordPrefabInstancePropertyModifications(marker.transform);
    }

    // Under a Hider that has Exclude From Miniature ticked
    private static bool Excluded(Transform t) {
        foreach (PuzzleHider h in t.GetComponentsInParent<PuzzleHider>(true)) if (h.ExcludedFromMiniature) return true;
        return false;
    }

    private static void Generate(PuzzleMapMarker marker) {
        Transform root = marker.transform.root;
        var parts = new List<Part>();
        foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true)) {
            if (r.transform.IsChildOf(marker.transform) || !r.enabled || Excluded(r.transform)) continue;
            if (r.GetComponent<MeshFilter>() == null || r.GetComponent<MeshFilter>().sharedMesh == null) continue;
            Color c = ColorOf(r);
            if (c.a < 0.5f) continue;
            parts.Add(new Part { renderer = r, color = Quantize(c) });
        }
        if (parts.Count == 0) { EditorUtility.DisplayDialog("Generate Miniature", "Nothing to copy: the puzzle has no mesh renderers.", "OK"); return; }

        // Few colours: merge the closest pair until there are at most MaxColors
        var palette = new List<Color32>();
        foreach (Part p in parts) if (!palette.Contains(p.color)) palette.Add(p.color);
        var weight = new Dictionary<Color32, int>();
        foreach (Part p in parts) { weight.TryGetValue(p.color, out int w); weight[p.color] = w + 1; }
        var remap = new Dictionary<Color32, Color32>();
        foreach (Color32 c in palette) remap[c] = c;
        while (palette.Count > MaxColors) {
            int bi = 0, bj = 1; float best = float.MaxValue;
            for (int i = 0; i < palette.Count; i++)
                for (int j = i + 1; j < palette.Count; j++) {
                    float d = Dist(palette[i], palette[j]);
                    if (d < best) { best = d; bi = i; bj = j; }
                }
            Color32 keep = weight[palette[bi]] >= weight[palette[bj]] ? palette[bi] : palette[bj];
            Color32 drop = keep.Equals(palette[bi]) ? palette[bj] : palette[bi];
            weight[keep] += weight[drop];
            palette.Remove(drop);
            foreach (Color32 k in new List<Color32>(remap.Keys)) if (remap[k].Equals(drop)) remap[k] = keep;
        }
        foreach (Part p in parts) { p.color = remap[p.color]; p.index = palette.IndexOf(p.color); }

        // The puzzle's bounds in the marker's own space (so a turned puzzle is not cut on a slant), and a grid of Cells along its longest side
        Matrix4x4 toGrid = marker.transform.worldToLocalMatrix;
        Bounds b = LocalBounds(parts[0].renderer, toGrid);
        foreach (Part p in parts) b.Encapsulate(LocalBounds(p.renderer, toGrid));
        float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (longest < 0.01f) return;
        float cell = longest / Cells;
        int nx = Mathf.Max(1, Mathf.CeilToInt(b.size.x / cell - 0.001f));
        int ny = Mathf.Max(1, Mathf.CeilToInt(b.size.y / cell - 0.001f));
        int nz = Mathf.Max(1, Mathf.CeilToInt(b.size.z / cell - 0.001f));
        var votes = new int[nx * ny * nz * MaxColors];
        Vector3 origin = b.min;

        foreach (Part p in parts) Raster(p, toGrid, origin, cell, nx, ny, nz, votes);

        var color = new int[nx * ny * nz];
        for (int i = 0; i < color.Length; i++) {
            int best = -1, bestVotes = 0;
            for (int c = 0; c < MaxColors; c++) { int v = votes[i * MaxColors + c]; if (v > bestVotes) { bestVotes = v; best = c; } }
            color[i] = best;
        }

        SerializedObject so = new SerializedObject(marker);
        SerializedProperty field = so.FindProperty("miniature");
        GameObject old = field.objectReferenceValue as GameObject;
        if (old != null && old.name != GeneratedName) {
            if (!EditorUtility.DisplayDialog("Generate Miniature", "'" + old.name + "' is already set as the miniature and was not generated here. Replace the field with a new generated one? (The old object is kept.)", "Replace", "Cancel")) return;
            old = null;
        }
        if (old != null) Undo.DestroyObjectImmediate(old);

        float worldScale = Mathf.Max(0.0001f, marker.transform.lossyScale.x);
        float scale = so.FindProperty("miniatureSize").floatValue / (longest * worldScale);
        var holder = new GameObject(GeneratedName);
        Undo.RegisterCreatedObjectUndo(holder, "Generate Miniature");
        holder.transform.SetParent(marker.transform, false);
        float width = Mathf.Max(b.size.x, b.size.z) * scale;
        holder.transform.localPosition = new Vector3(width * 0.5f + 0.15f / worldScale, 0f, 0f);
        holder.transform.localRotation = Quaternion.identity;
        holder.transform.localScale = Vector3.one * scale;

        var done = new bool[color.Length];
        int boxes = 0;
        var boxList = new List<(Vector3 center, Vector3 size, int color)>();
        Vector3 baseCenter = new Vector3(b.center.x, b.min.y, b.center.z);
        for (int y = 0; y < ny; y++)
        for (int z = 0; z < nz; z++)
        for (int x = 0; x < nx; x++) {
            int i = Index(x, y, z, nx, ny);
            if (done[i] || color[i] < 0) continue;
            int c = color[i];
            int x2 = x; while (x2 + 1 < nx && !done[Index(x2 + 1, y, z, nx, ny)] && color[Index(x2 + 1, y, z, nx, ny)] == c) x2++;
            int z2 = z;
            while (z2 + 1 < nz && RowMatches(done, color, c, x, x2, y, z2 + 1, nx, ny)) z2++;
            int y2 = y;
            while (y2 + 1 < ny && SlabMatches(done, color, c, x, x2, y2 + 1, z, z2, nx, ny)) y2++;
            for (int yy = y; yy <= y2; yy++) for (int zz = z; zz <= z2; zz++) for (int xx = x; xx <= x2; xx++) done[Index(xx, yy, zz, nx, ny)] = true;
            Vector3 min = origin + new Vector3(x, y, z) * cell, max = origin + new Vector3(x2 + 1, y2 + 1, z2 + 1) * cell;
            boxList.Add(((min + max) * 0.5f - baseCenter, max - min, c));
            boxes++;
        }

        // One mesh, one material: the colours are a tiny palette texture, and each face points at its colour
        Material material;
        Mesh miniMesh = BakeAsset(root.name, boxList, palette, out material);
        holder.AddComponent<MeshFilter>().sharedMesh = miniMesh;
        holder.AddComponent<MeshRenderer>().sharedMaterial = material;

        field.objectReferenceValue = holder;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(marker);
        Selection.activeGameObject = marker.gameObject;
        Debug.Log("[Map Marker] Generated a miniature of " + boxes + " boxes in " + palette.Count + " colours.");
    }

    private static int Index(int x, int y, int z, int nx, int ny) { return (z * ny + y) * nx + x; }

    private static bool RowMatches(bool[] done, int[] color, int c, int x1, int x2, int y, int z, int nx, int ny) {
        for (int x = x1; x <= x2; x++) { int i = Index(x, y, z, nx, ny); if (done[i] || color[i] != c) return false; }
        return true;
    }
    private static bool SlabMatches(bool[] done, int[] color, int c, int x1, int x2, int y, int z1, int z2, int nx, int ny) {
        for (int z = z1; z <= z2; z++) if (!RowMatches(done, color, c, x1, x2, y, z, nx, ny)) return false;
        return true;
    }

    // Marks the cells a renderer's surface passes through; each mark is a vote for that renderer's colour
    private static Bounds LocalBounds(Renderer r, Matrix4x4 toGrid) {
        Bounds mb = r.GetComponent<MeshFilter>().sharedMesh.bounds;
        Matrix4x4 m = toGrid * r.transform.localToWorldMatrix;
        Bounds result = new Bounds(m.MultiplyPoint3x4(mb.center), Vector3.zero);
        for (int i = 0; i < 8; i++) {
            Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            result.Encapsulate(m.MultiplyPoint3x4(corner));
        }
        return result;
    }

    private static void Raster(Part p, Matrix4x4 toGrid, Vector3 origin, float cell, int nx, int ny, int nz, int[] votes) {
        Mesh mesh = p.renderer.GetComponent<MeshFilter>().sharedMesh;
        Matrix4x4 m = toGrid * p.renderer.transform.localToWorldMatrix;
        if (!mesh.isReadable) { FillBounds(p, toGrid, origin, cell, nx, ny, nz, votes); return; }
        Vector3[] v = mesh.vertices;
        int[] t = mesh.triangles;
        int step = Mathf.Max(1, t.Length / 3 / 4000) * 3;
        for (int i = 0; i + 2 < t.Length; i += step) {
            Vector3 a = m.MultiplyPoint3x4(v[t[i]]), bb = m.MultiplyPoint3x4(v[t[i + 1]]), c = m.MultiplyPoint3x4(v[t[i + 2]]);
            float edge = Mathf.Max((bb - a).magnitude, Mathf.Max((c - a).magnitude, (c - bb).magnitude));
            int n = Mathf.Clamp(Mathf.CeilToInt(edge / (cell * 0.5f)), 1, 40);
            for (int u = 0; u <= n; u++)
                for (int w = 0; w <= n - u; w++) {
                    Vector3 pt = a + (bb - a) * (u / (float)n) + (c - a) * (w / (float)n);
                    Vote(pt, p.index, origin, cell, nx, ny, nz, votes);
                }
        }
    }

    private static void FillBounds(Part p, Matrix4x4 toGrid, Vector3 origin, float cell, int nx, int ny, int nz, int[] votes) {
        Bounds r = LocalBounds(p.renderer, toGrid);
        for (float x = r.min.x; x <= r.max.x + cell * 0.5f; x += cell * 0.5f)
        for (float y = r.min.y; y <= r.max.y + cell * 0.5f; y += cell * 0.5f)
        for (float z = r.min.z; z <= r.max.z + cell * 0.5f; z += cell * 0.5f)
            Vote(new Vector3(Mathf.Min(x, r.max.x), Mathf.Min(y, r.max.y), Mathf.Min(z, r.max.z)), p.index, origin, cell, nx, ny, nz, votes);
    }

    private static void Vote(Vector3 pt, int colorIndex, Vector3 origin, float cell, int nx, int ny, int nz, int[] votes) {
        int x = Mathf.Clamp(Mathf.FloorToInt((pt.x - origin.x) / cell), 0, nx - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt((pt.y - origin.y) / cell), 0, ny - 1);
        int z = Mathf.Clamp(Mathf.FloorToInt((pt.z - origin.z) / cell), 0, nz - 1);
        votes[Index(x, y, z, nx, ny) * MaxColors + colorIndex]++;
    }

    private static Color ColorOf(Renderer r) {
        Material mat = r.sharedMaterial;
        if (mat == null) return new Color(0.6f, 0.6f, 0.6f, 1f);
        // The SDK's game materials: white paint means the game's own colour for that material
        if (GameMaterialLooks.TryGetType(mat, out GameMaterialType type)) {
            GameMaterialLook look = GameMaterialLooks.Of(type);
            if (look.opacity < 1f) return new Color(1f, 1f, 1f, 0f);
            Color paint = GameMaterialLooks.PaintFor(look, mat.GetColor("_Color"));
            if (!look.usesColor) paint = Color.white;
            Color lookTint = look.tint;
            Texture2D lookTex = look.texture != null ? BigWalkGameModels.GetTexture(look.texture) : null;
            Color lookAvg = lookTex != null ? AverageColor(lookTex) : Color.white;
            return new Color(paint.r * lookTint.r * lookAvg.r, paint.g * lookTint.g * lookAvg.g, paint.b * lookTint.b * lookAvg.b, 1f);
        }
        Color tint = Color.white;
        if (mat.HasProperty("_BaseColor")) tint = mat.GetColor("_BaseColor");
        else if (mat.HasProperty("_Color")) tint = mat.GetColor("_Color");
        Texture tex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : mat.mainTexture;
        if (tex != null) { Color avg = AverageColor(tex); tint = new Color(tint.r * avg.r, tint.g * avg.g, tint.b * avg.b, tint.a); }
        return tint;
    }

    private static readonly Dictionary<Texture, Color> averages = new Dictionary<Texture, Color>();

    // The texture's average colour (shrunk on the GPU, so it works on textures that are not readable)
    private static Color AverageColor(Texture tex) {
        if (averages.TryGetValue(tex, out Color known)) return known;
        Color result = new Color(0.6f, 0.6f, 0.6f, 1f);
        RenderTexture rt = RenderTexture.GetTemporary(4, 4, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture previous = RenderTexture.active;
        try {
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var small = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            small.ReadPixels(new Rect(0, 0, 4, 4), 0, 0);
            Color sum = Color.black;
            foreach (Color c in small.GetPixels()) sum += c;
            result = sum / 16f; result.a = 1f;
            Object.DestroyImmediate(small);
        } catch (System.Exception) { }
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);
        averages[tex] = result;
        return result;
    }

    // 4 bits per channel, so near-equal colours count as one
    private static Color32 Quantize(Color c) {
        byte q(float f) { return (byte)(Mathf.RoundToInt(Mathf.Clamp01(f) * 15f) * 17); }
        return new Color32(q(c.r), q(c.g), q(c.b), 255);
    }

    private static float Dist(Color32 a, Color32 b) {
        float dr = a.r - b.r, dg = a.g - b.g, db = a.b - b.b;
        return dr * dr + dg * dg + db * db;
    }

    private const int PaletteWidth = 8;

    // The miniature as one asset (Assets/Miniature Materials/<puzzle name>.asset); running it again overwrites it.
    private static Mesh BakeAsset(string puzzleName, List<(Vector3 center, Vector3 size, int color)> boxes, List<Color32> palette, out Material material) {
        foreach (char ch in System.IO.Path.GetInvalidFileNameChars()) puzzleName = puzzleName.Replace(ch, '_');
        puzzleName = puzzleName.Trim();
        if (puzzleName.Length == 0) puzzleName = "Puzzle";
        if (!AssetDatabase.IsValidFolder(RootFolder)) AssetDatabase.CreateFolder("Assets", "Miniature Materials");
        string path = RootFolder + "/" + puzzleName + ".asset";

        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        Material mat = null;
        Texture2D tex = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path)) {
            if (o is Material m) mat = m;
            else if (o is Texture2D t) tex = t;
        }
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh(); else mesh.Clear();
        mesh.name = puzzleName;

        if (tex == null) { tex = new Texture2D(PaletteWidth, 1, TextureFormat.RGBA32, false); tex.name = "Miniature Palette"; }
        var pixels = new Color32[PaletteWidth];
        for (int i = 0; i < PaletteWidth; i++) pixels[i] = palette[Mathf.Min(i, palette.Count - 1)];
        tex.SetPixels32(pixels);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply(false);

        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        Vector3[] faceNormal = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (var (center, size, color) in boxes) {
            Vector3 h = size * 0.5f;
            var uv = new Vector2((Mathf.Min(color, PaletteWidth - 1) + 0.5f) / PaletteWidth, 0.5f);
            foreach (Vector3 n in faceNormal) {
                Vector3 u = Vector3.Cross(n, Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up).normalized;
                Vector3 v = Vector3.Cross(n, u);
                Vector3 fc = center + Vector3.Scale(n, h);
                Vector3 ue = Vector3.Scale(new Vector3(Mathf.Abs(u.x), Mathf.Abs(u.y), Mathf.Abs(u.z)), h);
                Vector3 ve = Vector3.Scale(new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)), h);
                int i0 = verts.Count;
                verts.Add(fc - ue - ve); verts.Add(fc + ue - ve); verts.Add(fc + ue + ve); verts.Add(fc - ue + ve);
                for (int k = 0; k < 4; k++) { normals.Add(n); uvs.Add(uv); }
                Vector3 cross = Vector3.Cross((fc + ue - ve) - (fc - ue - ve), (fc + ue + ve) - (fc - ue - ve));
                if (Vector3.Dot(cross, n) >= 0f) { tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2); tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 3); }
                else { tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1); tris.Add(i0); tris.Add(i0 + 3); tris.Add(i0 + 2); }
            }
        }
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        if (mat == null) {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(shader != null ? shader : Shader.Find("Standard")) { name = "Miniature" };
        }
        mat.SetTexture("_BaseMap", tex);
        mat.SetTexture("_MainTex", tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0f);
        mat.SetFloat("_Metallic", 0f);

        if (isNew) {
            AssetDatabase.CreateAsset(mesh, path);
            AssetDatabase.AddObjectToAsset(mat, path);
            AssetDatabase.AddObjectToAsset(tex, path);
        } else {
            if (!AssetDatabase.Contains(mat)) AssetDatabase.AddObjectToAsset(mat, path);
            if (!AssetDatabase.Contains(tex)) AssetDatabase.AddObjectToAsset(tex, path);
            EditorUtility.SetDirty(mesh);
        }
        EditorUtility.SetDirty(mat);
        EditorUtility.SetDirty(tex);
        AssetDatabase.SaveAssets();
        material = mat;
        return mesh;
    }
}

}
