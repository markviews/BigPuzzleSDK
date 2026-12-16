// BigPuzzleSDK: builds the editor view of a Terrain Patch (a real Unity Terrain with the game's ground layers and plants, which the
// paint tools work on) and bakes what was painted back into the patch's fields, where the exporter and the mod read it.
//
// The view is never saved: it is made again when the scene opens or the scripts reload, from the baked fields, and it isn't part of
// the puzzle's hierarchy, so it is never exported either.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BigPuzzleSDK.GameAssets {

[InitializeOnLoad]
internal static class TerrainPatchBuilder {
    internal const string ViewPrefix = "Terrain Patch view #";
    private const float HeadRoom = 60f;      // metres above the highest ground that trees can stand at
    private const float DownRoom = 30f;      // metres below the lowest ground, so it can be dug down
    private static bool scheduled, askedToLoad;
    private static readonly Dictionary<int, Vector3> builtAt = new Dictionary<int, Vector3>();

    static TerrainPatchBuilder() {
        EditorApplication.hierarchyChanged += Schedule;
        EditorSceneManager.sceneOpened += (s, m) => Schedule();
        EditorSceneManager.sceneSaving += (s, p) => BakeAll();
        AssemblyReloadEvents.beforeAssemblyReload += BakeAll;
        EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.ExitingEditMode) BakeAll(); };
        EditorApplication.update += WatchMoves;
        EditorApplication.delayCall += Schedule;
    }

    private static void Schedule() {
        if (scheduled) return;
        scheduled = true;
        EditorApplication.delayCall += () => { scheduled = false; Sync(); };
    }

    internal static PuzzleTerrainPatch[] AllPatches() {
        return UnityEngine.Object.FindObjectsByType<PuzzleTerrainPatch>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    internal static string ViewName(PuzzleTerrainPatch p) { return ViewPrefix + p.GetInstanceID(); }

    // Ours is told by its data (the hide flags don't always survive a reload)
    private const string DataName = "Terrain Patch data";
    private static bool IsOurs(Terrain t) { return t != null && ((t.hideFlags & HideFlags.DontSave) != 0 || (t.terrainData != null && t.terrainData.name == DataName)); }

    internal static Terrain ViewOf(PuzzleTerrainPatch p) {
        // A standalone terrain lives on the patch's own object (it is made by this script, never saved)
        Terrain own = p.GetComponent<Terrain>();
        if (IsOurs(own)) return own;
        GameObject go = GameObject.Find(ViewName(p));
        if (go == null) {
            foreach (Terrain t in UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.gameObject.name == ViewName(p)) return t;
            return null;
        }
        return go.GetComponent<Terrain>();
    }

    // Removes a view: a separate view object goes whole; a terrain made on the patch's own object loses just its Terrain and collider
    private static void DestroyView(Terrain v) {
        if (v == null) return;
        TerrainData data = v.terrainData;
        GameObject g = v.gameObject;
        if (g.name.StartsWith(ViewPrefix, StringComparison.Ordinal)) UnityEngine.Object.DestroyImmediate(g);
        else {
            TerrainCollider c = g.GetComponent<TerrainCollider>();
            if (c != null && c.terrainData == data) UnityEngine.Object.DestroyImmediate(c);
            UnityEngine.Object.DestroyImmediate(v);
        }
        if (data != null) UnityEngine.Object.DestroyImmediate(data);
    }

    // Makes the views of new patches, removes the views of deleted ones
    private static void Sync() {
        try {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var patches = AllPatches();
            var names = new HashSet<string>();
            foreach (PuzzleTerrainPatch p in patches) names.Add(ViewName(p));
            foreach (Terrain t in UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t != null && t.gameObject.name.StartsWith(ViewPrefix, StringComparison.Ordinal) && !names.Contains(t.gameObject.name)) UnityEngine.Object.DestroyImmediate(t.gameObject);
            if (patches.Length == 0) return;
            bool reread = false;
            if (!TerrainPatchGame.Loaded && !TerrainPatchGame.Restore()) {
                // Reading the game takes a while: do it on its own, once per editor session, with a progress bar
                if (askedToLoad || SessionState.GetBool("BigPuzzleSDK.TerrainLoadTried" + TerrainPatchGame.LayerVersion, false)) return;
                askedToLoad = true;
                SessionState.SetBool("BigPuzzleSDK.TerrainLoadTried" + TerrainPatchGame.LayerVersion, true);
                if (!TerrainPatchGame.Load(true)) return;
                reread = true;
            }
            foreach (PuzzleTerrainPatch p in patches) {
                if (ViewOf(p) == null) Build(p);
                else if (reread) Rebuild(p);    // the view still holds the old ground layers
            }
        } catch (Exception ex) {
            Debug.LogWarning("[Terrain Patch] " + ex);
        }
    }

    // A patch that is moved or resized gets its view rebuilt (what was painted is kept)
    private static double nextWatch;
    private static void WatchMoves() {
        if (EditorApplication.timeSinceStartup < nextWatch) return;
        nextWatch = EditorApplication.timeSinceStartup + 0.5;
        if (!TerrainPatchGame.Loaded) return;
        foreach (PuzzleTerrainPatch p in AllPatches()) {
            Terrain view = ViewOf(p);
            if (view == null) continue;
            Vector3 pos = p.transform.position;
            Vector3 size = view.terrainData != null ? view.terrainData.size : Vector3.zero;
            bool moved = !builtAt.TryGetValue(p.GetInstanceID(), out Vector3 was) || (was - pos).sqrMagnitude > 1e-6f;
            bool resized = Mathf.Abs(size.x - Mathf.Max(5f, p.SizeX)) > 0.01f || Mathf.Abs(size.z - Mathf.Max(5f, p.SizeZ)) > 0.01f;
            if (moved || resized) Rebuild(p);
        }
    }

    // ---- build ----

    internal static void Rebuild(PuzzleTerrainPatch p, bool keepHeights = true) {
        Bake(p, false);
        if (!keepHeights) {
            var hso = new SerializedObject(p);
            hso.FindProperty("heights").stringValue = "";
            hso.FindProperty("heightRes").intValue = 0;
            hso.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(p.gameObject.scene);
            Terrain v = ViewOf(p);
            DestroyView(v);
            Build(p);
            return;
        }
        Terrain old = ViewOf(p);
        if (old != null) {
            Selection.activeObject = Selection.activeObject == old.gameObject ? p.gameObject : Selection.activeObject;
            DestroyView(old);
        }
        Build(p);
    }

    internal static Terrain Build(PuzzleTerrainPatch p) {
        if (!TerrainPatchGame.Loaded && !TerrainPatchGame.Restore()) return null;
        float sx = Mathf.Max(5f, p.SizeX), sz = Mathf.Max(5f, p.SizeZ);
        Vector3 origin = p.transform.position;

        var so = new SerializedObject(p);
        int paintRes = so.FindProperty("paintRes").intValue;
        string paint = so.FindProperty("paint").stringValue, trees = so.FindProperty("trees").stringValue;
        paintRes = PaintResFor(sx, sz);

        // the ground: the game's (plus what was sculpted), or flat for a standalone terrain
        int hres = Mathf.Clamp(Mathf.NextPowerOfTwo((int)Mathf.Max(sx, sz)) + 1, 33, 513);
        var heights = new float[hres, hres];
        float[] deltas = DecodeHeights(so.FindProperty("heights").stringValue, so.FindProperty("heightRes").intValue, hres);
        float min = float.MaxValue, max = float.MinValue;
        bool known = p.Standalone || TerrainPatchGame.HasWorld;
        for (int i = 0; i < hres; i++)
            for (int j = 0; j < hres; j++) {
                float h = GroundOf(p, origin.x + sx * j / (hres - 1), origin.z + sz * i / (hres - 1), origin.y) + (deltas != null ? deltas[i * hres + j] : 0f);
                heights[i, j] = h;
                if (h < min) min = h;
                if (h > max) max = h;
            }
        // A standalone terrain sits on the patch's own object, so its bottom is that object's height (it can be raised, not dug below it)
        float baseY = p.Standalone ? origin.y : min - DownRoom, range = Mathf.Max(10f, max - baseY + HeadRoom);
        for (int i = 0; i < hres; i++) for (int j = 0; j < hres; j++) heights[i, j] = Mathf.Clamp01((heights[i, j] - baseY) / range);

        var td = new TerrainData { name = DataName, hideFlags = HideFlags.DontSave };
        td.heightmapResolution = hres;
        td.size = new Vector3(sx, range, sz);
        td.SetHeights(0, 0, heights);

        TerrainLayer[] layers = TerrainPatchGame.Layers;
        if (p.Standalone) {                              // nothing to keep: "no paint" is the base ground
            layers = (TerrainLayer[])layers.Clone();
            layers[0] = layers[Mathf.Clamp(p.BaseLayer, 0, 11) + 1];
        }
        td.terrainLayers = layers;
        td.alphamapResolution = paintRes;
        var alphas = new float[paintRes, paintRes, 13];
        byte[] planes = Decode(paint);
        int oldRes = so.FindProperty("paintRes").intValue;
        if (planes != null && oldRes == paintRes && planes.Length >= paintRes * paintRes * 13) {
            for (int l = 0; l < 13; l++)
                for (int z = 0; z < paintRes; z++)
                    for (int x = 0; x < paintRes; x++) alphas[z, x, l] = planes[l * paintRes * paintRes + z * paintRes + x] / 255f;
        } else if (planes != null && oldRes > 0 && planes.Length >= oldRes * oldRes * 13) {
            // the area was resized: resample the old paint
            for (int l = 0; l < 13; l++)
                for (int z = 0; z < paintRes; z++)
                    for (int x = 0; x < paintRes; x++) {
                        int ox = Mathf.Min(oldRes - 1, x * oldRes / paintRes), oz = Mathf.Min(oldRes - 1, z * oldRes / paintRes);
                        alphas[z, x, l] = planes[l * oldRes * oldRes + oz * oldRes + ox] / 255f;
                    }
        } else {
            for (int z = 0; z < paintRes; z++) for (int x = 0; x < paintRes; x++) alphas[z, x, 0] = 1f;
        }
        td.SetAlphamaps(0, 0, alphas);

        var protos = new TreePrototype[TerrainPatchGame.PlantCount];
        for (int i = 0; i < protos.Length; i++) protos[i] = new TreePrototype { prefab = TerrainPatchGame.Plants[i] };
        td.treePrototypes = protos;
        byte[] treeBytes = Decode(trees);
        if (treeBytes != null && treeBytes.Length >= 4) {
            var list = new List<TreeInstance>();
            using (var r = new BinaryReader(new MemoryStream(treeBytes))) {
                int n = r.ReadInt32();
                for (int i = 0; i < n && r.BaseStream.Position + 24 <= r.BaseStream.Length; i++) {
                    float x = r.ReadSingle(), z = r.ReadSingle(), w = r.ReadSingle(), h = r.ReadSingle(), rot = r.ReadSingle();
                    int proto = r.ReadInt32();
                    if (proto < 0 || proto >= protos.Length) continue;
                    list.Add(new TreeInstance {
                        position = new Vector3(x, td.GetInterpolatedHeight(x, z) / range, z), widthScale = w, heightScale = h, rotation = rot,
                        prototypeIndex = proto, color = new Color32(255, 255, 255, 255), lightmapColor = new Color32(255, 255, 255, 255),
                    });
                }
            }
            td.SetTreeInstances(list.ToArray(), true);
        }

        Terrain terrain;
        Terrain existing = p.GetComponent<Terrain>();
        if (IsOurs(existing)) { DestroyView(existing); existing = null; }
        if (p.Standalone && existing == null) {
            // On the patch's own object, kept out of the scene file and the export
            // A Terrain added by hand has no material and draws nothing: take the one Unity gives a terrain it makes itself
            GameObject sample = Terrain.CreateTerrainGameObject(td);
            Terrain sampleTerrain = sample.GetComponent<Terrain>();
            Material template = sampleTerrain.materialTemplate;
            UnityEngine.Object.DestroyImmediate(sample);
            terrain = p.gameObject.AddComponent<Terrain>();
            terrain.terrainData = td;
            if (template != null) terrain.materialTemplate = template;
            terrain.hideFlags = HideFlags.DontSave;
            TerrainCollider tc = p.gameObject.GetComponent<TerrainCollider>();
            if (tc == null) tc = p.gameObject.AddComponent<TerrainCollider>();
            tc.terrainData = td;
            tc.hideFlags = HideFlags.DontSave;
        } else {
            GameObject go = Terrain.CreateTerrainGameObject(td);
            go.name = ViewName(p);
            go.hideFlags = HideFlags.DontSave;
            go.transform.position = new Vector3(origin.x, baseY, origin.z);
            go.layer = 2;                                   // Ignore Raycast: stays out of the way of anything else
            terrain = go.GetComponent<Terrain>();
            SceneManager.MoveGameObjectToScene(go, p.gameObject.scene);
        }
        terrain.allowAutoConnect = false;               // views of different patches must not join up
        terrain.drawInstanced = true;
        terrain.treeDistance = 2000f;
        terrain.treeBillboardDistance = 1500f;
        terrain.treeCrossFadeLength = 5f;
        terrain.basemapDistance = 600f;
        terrain.heightmapPixelError = 4f;
        builtAt[p.GetInstanceID()] = origin;

        // remember the resolution the baked paint is in
        so.FindProperty("paintRes").intValue = paintRes;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (!known) Debug.LogWarning("[Terrain Patch] The game's ground heights haven't been read yet, so the patch is flat. Click Import Components in Tools > Big Puzzle SDK > Setup.");
        return terrain;
    }

    // the ground under a point: the game's, or (standalone) the patch's own height
    private static float GroundOf(PuzzleTerrainPatch p, float x, float z, float fallback) {
        if (p.Standalone) return fallback;
        return TerrainPatchGame.GroundAt(x, z) ?? fallback;
    }

    // the baked height changes (centimetres, shorts), resampled to a grid of 'want' samples; null if there are none
    private static float[] DecodeHeights(string packed, int res, int want) {
        byte[] raw = Decode(packed);
        if (raw == null || res < 2 || raw.Length < res * res * 2) return null;
        var src = new float[res * res];
        for (int i = 0; i < src.Length; i++) src[i] = BitConverter.ToInt16(raw, i * 2) / 100f;
        if (res == want) return src;
        var dst = new float[want * want];
        for (int i = 0; i < want; i++)
            for (int j = 0; j < want; j++) {
                float fx = j / (float)(want - 1) * (res - 1), fz = i / (float)(want - 1) * (res - 1);
                int x0 = Mathf.Min(res - 2, (int)fx), z0 = Mathf.Min(res - 2, (int)fz);
                float tx = fx - x0, tz = fz - z0;
                dst[i * want + j] = Mathf.Lerp(Mathf.Lerp(src[z0 * res + x0], src[z0 * res + x0 + 1], tx), Mathf.Lerp(src[(z0 + 1) * res + x0], src[(z0 + 1) * res + x0 + 1], tx), tz);
            }
        return dst;
    }

    internal static int PaintResFor(float sx, float sz) {
        return Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.CeilToInt(Mathf.Max(sx, sz) * 2f)), 64, 512);
    }

    // ---- bake ----

    internal static void BakeAll() {
        try {
            foreach (PuzzleTerrainPatch p in AllPatches()) Bake(p, true);
        } catch (Exception ex) { Debug.LogWarning("[Terrain Patch] " + ex); }
    }

    // Writes what is painted on the view into the patch's fields
    internal static void Bake(PuzzleTerrainPatch p, bool markDirty) {
        Terrain view = ViewOf(p);
        if (view == null || view.terrainData == null) return;
        TerrainData td = view.terrainData;
        int res = td.alphamapResolution, layers = Mathf.Min(13, td.alphamapLayers);
        if (layers < 13) return;

        float[,,] a = td.GetAlphamaps(0, 0, res, res);
        var planes = new byte[13 * res * res];
        bool anyPaint = false;
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++) {
                for (int l = 0; l < 13; l++) planes[l * res * res + z * res + x] = (byte)Mathf.Clamp(Mathf.RoundToInt(a[z, x, l] * 255f), 0, 255);
                if (planes[z * res + x] < 250) anyPaint = true;
            }

        TreeInstance[] inst = td.treeInstances;
        string trees = "";
        if (inst.Length > 0) {
            using (var m = new MemoryStream())
            using (var w = new BinaryWriter(m)) {
                w.Write(inst.Length);
                foreach (TreeInstance t in inst) {
                    w.Write(t.position.x); w.Write(t.position.z); w.Write(t.widthScale); w.Write(t.heightScale); w.Write(t.rotation); w.Write(t.prototypeIndex);
                }
                w.Flush();
                trees = Encode(m.ToArray());
            }
        }
        string paint = anyPaint ? Encode(planes) : "";
        string bakedMap = anyPaint && p.Standalone ? Encode(BakeGround(planes, res, p.BaseLayer)) : "";

        // the shape: how far each height sample is from the ground it was built on
        string shape = null; int shapeRes = 0;
        if (p.Standalone || TerrainPatchGame.HasWorld) {
            int hr = td.heightmapResolution;
            float[,] hm = td.GetHeights(0, 0, hr, hr);
            Vector3 o = builtAt.TryGetValue(p.GetInstanceID(), out Vector3 at) ? at : p.transform.position;
            float by = view.transform.position.y;
            var cm = new short[hr * hr];
            bool any = false;
            for (int i = 0; i < hr; i++)
                for (int j = 0; j < hr; j++) {
                    float x = o.x + td.size.x * j / (hr - 1), z = o.z + td.size.z * i / (hr - 1);
                    float delta = by + hm[i, j] * td.size.y - GroundOf(p, x, z, o.y);
                    short c = (short)Mathf.Clamp(Mathf.RoundToInt(delta * 100f), -32000, 32000);
                    cm[i * hr + j] = c;
                    if (Mathf.Abs(c) >= 3) any = true;
                }
            if (any) {
                var bytes = new byte[cm.Length * 2];
                Buffer.BlockCopy(cm, 0, bytes, 0, bytes.Length);
                shape = Encode(bytes);
                shapeRes = hr;
            } else { shape = ""; }
        }

        var so = new SerializedObject(p);
        bool changed = false;
        changed |= Set(so.FindProperty("paint"), paint);
        changed |= Set(so.FindProperty("baked"), bakedMap);
        changed |= Set(so.FindProperty("trees"), trees);
        if (shape != null) {
            changed |= Set(so.FindProperty("heights"), shape);
            SerializedProperty hp = so.FindProperty("heightRes");
            if (hp.intValue != shapeRes) { hp.intValue = shapeRes; changed = true; }
        }
        SerializedProperty rp = so.FindProperty("paintRes"), lp = so.FindProperty("paintLayers");
        if (rp.intValue != res) { rp.intValue = res; changed = true; }
        if (lp.intValue != 13) { lp.intValue = 13; changed = true; }
        if (changed) {
            so.ApplyModifiedPropertiesWithoutUndo();
            if (markDirty) EditorSceneManager.MarkSceneDirty(p.gameObject.scene);
        }
    }

    // A standalone terrain's finished ground map (4 textures of res x res RGBA, 13 layer weights), so the game doesn't have to work it out when
    // the puzzle loads. Layer 0 of the paint is "base ground"; the mod's own blend is the same sum, so this is what it would have made.
    private static byte[] BakeGround(byte[] planes, int res, int baseLayer) {
        int n = res * res;
        var outp = new byte[4 * n * 4];
        var wts = new float[16];
        baseLayer = Mathf.Clamp(baseLayer, 0, 11);
        for (int p = 0; p < n; p++) {
            float total = 0f;
            for (int c = 0; c < 16; c++) {
                float w = c == baseLayer ? planes[p] / 255f : 0f;
                if (c < 12) w += planes[(c + 1) * n + p] / 255f;
                wts[c] = c < 13 ? w : 0f;
                total += wts[c];
            }
            if (total <= 0.0001f) { wts[baseLayer] = 1f; total = 1f; }
            for (int c = 0; c < 16; c++) {
                int iv = (int)(wts[c] / total * 255f + 0.5f);
                outp[(c / 4) * n * 4 + p * 4 + (c & 3)] = (byte)(iv < 0 ? 0 : iv > 255 ? 255 : iv);
            }
        }
        return outp;
    }

    private static bool Set(SerializedProperty prop, string value) {
        if (prop.stringValue == value) return false;
        prop.stringValue = value;
        return true;
    }

    // ---- packing (the same format the mod reads) ----

    internal static string Encode(byte[] raw) {
        using (var output = new MemoryStream()) {
            using (var deflate = new DeflateStream(output, System.IO.Compression.CompressionLevel.Optimal, true)) deflate.Write(raw, 0, raw.Length);
            return Convert.ToBase64String(output.ToArray());
        }
    }

    internal static byte[] Decode(string base64) {
        if (string.IsNullOrEmpty(base64)) return null;
        try {
            byte[] packed = Convert.FromBase64String(base64);
            using (var input = new MemoryStream(packed))
            using (var deflate = new DeflateStream(input, CompressionMode.Decompress))
            using (var output = new MemoryStream()) { deflate.CopyTo(output); return output.ToArray(); }
        } catch (Exception) { return null; }
    }
}

} // namespace BigPuzzleSDK.GameAssets
