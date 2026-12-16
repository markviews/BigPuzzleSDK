// BigPuzzleSDK: reads the game's terrain ground layers, plant models (trees, bushes, ferns, logs) and the height of the world's ground
// from the creator's own copy of Big Walk, for the Terrain Patch's editor tools.
//
// Like the other game models, nothing here is an asset: the pictures and meshes live only in memory (and a height cache under Library/,
// which Unity never exports or commits), so none of the game's files can end up in a .puzzlepack or be shared.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BigPuzzleSDK.GameAssets {

internal static class TerrainPatchGame {
    // The game's 12 ground layers, in the order the game (and the mod) number them
    internal static readonly string[] LayerObjectNames = {
        "00_SandWet", "01_SandDry", "02_Woodland", "03_GraniteCracked", "04_GraniteSand", "05_Grassland",
        "06_Heathland", "07_Moss", "08_RainforestWarm", "09_WetlandGrass", "10_Gravel", "11_Mud",
    };
    internal static readonly string[] LayerTitles = {
        "Sand (wet)", "Sand (dry)", "Woodland floor", "Granite (cracked)", "Granite (sandy)", "Grassland",
        "Heathland", "Moss", "Rainforest floor", "Wetland grass", "Gravel", "Mud",
    };
    private const int TerrainLayerClass = 1953259897, MaterialClass = 21;
    private const string LayerPrefix = "BigWalk Ground: ", PlantPrefix = "BigWalk Plant: ";
    internal const string LayerVersion = " v13";    // layers kept from an older version of the code are read again

    // The game tints some layers when it draws them (not saved in its files). Rough multipliers from a photo of the game next to the preview:
    // compared layer by layer against the game (the picture's colours, not its lighting).
    private static readonly Dictionary<string, Color> GameTint = new Dictionary<string, Color> {
        { "00_SandWet", new Color(1.0f, 0.91f, 0.75f, 1f) },
        { "01_SandDry", new Color(0.98f, 0.91f, 0.77f, 1f) },
        { "02_Woodland", new Color(0.94f, 0.90f, 0.83f, 1f) },
        { "03_GraniteCracked", new Color(0.88f, 0.86f, 0.81f, 1f) },
        { "04_GraniteSand", new Color(0.85f, 0.83f, 0.77f, 1f) },
        { "05_Grassland", new Color(0.97f, 0.96f, 0.87f, 1f) },
        { "06_Heathland", new Color(0.80f, 0.77f, 0.72f, 1f) },
        { "07_Moss", new Color(0.53f, 0.65f, 0.70f, 1f) },
        { "08_RainforestWarm", new Color(0.91f, 0.85f, 0.74f, 1f) },
        { "09_WetlandGrass", new Color(0.75f, 0.79f, 0.72f, 1f) },
        { "10_Gravel", new Color(0.99f, 0.93f, 0.85f, 1f) },
        { "11_Mud", new Color(0.80f, 0.84f, 0.86f, 1f) },
    };

    // The raw values of a data picture (no colour conversion), resized to w x h
    private static Color32[] ReadLinear(Texture2D t, int w, int h) {
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        RenderTexture previous = RenderTexture.active;
        try {
            Graphics.Blit(t, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            Color32[] px = read.GetPixels32();
            UnityEngine.Object.DestroyImmediate(read);
            return px;
        } finally {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    // A copy of the picture multiplied by the tint (the terrain shader in URP ignores a layer's own colour remap), with the alpha cleared:
    // the game's pictures keep other data there, and the terrain shader can read it as smoothness (a glossy ground)
    // 'relief': a normal map whose bumps are also painted into the picture as light and shade (the sand's ripples), 0 for none
    private static Texture2D Tinted(Texture2D src, Color tint, Texture2D relief = null, float reliefStrength = 0f) {
        var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture previous = RenderTexture.active;
        try {
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(src.width, src.height, TextureFormat.RGBA32, true, false) { name = src.name + " (tinted)", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat };
            read.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            Color32[] px = read.GetPixels32();
            Color32[] bumps = relief != null && reliefStrength > 0f ? ReadLinear(relief, src.width, src.height) : null;
            bool flipX = false;
            if (bumps != null) {    // a normal map in DXT5nm keeps its X in alpha (red is full), in BC5 / RGB it is in red
                long r = 0; for (int i = 0; i < bumps.Length; i += 97) r += bumps[i].r;
                flipX = r / (bumps.Length / 97 + 1) > 240;
            }
            var light = new Vector3(-0.5f, 0.5f, 0.7f).normalized;
            for (int i = 0; i < px.Length; i++) {
                float shade = 1f;
                if (bumps != null) {
                    float nx = ((flipX ? bumps[i].a : bumps[i].r) / 255f) * 2f - 1f, ny = (bumps[i].g / 255f) * 2f - 1f;
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx - ny * ny));
                    shade = Mathf.Clamp(1f + (nx * light.x + ny * light.y + nz * light.z) / light.z * reliefStrength - reliefStrength, 0.4f, 1.6f);
                }
                px[i] = new Color32((byte)Mathf.Min(255, px[i].r * tint.r * shade), (byte)Mathf.Min(255, px[i].g * tint.g * shade), (byte)Mathf.Min(255, px[i].b * tint.b * shade), 0);
            }
            read.SetPixels32(px);
            read.Apply(true, true);
            return read;
        } finally {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    // [0] is "keep the game's ground" (a plain stand-in picture); [1..12] are the game's layers
    internal static TerrainLayer[] Layers;
    internal static GameObject[] Plants;       // one per entry of TerrainPlantTable.Plants
    internal static Mesh[] PlantMeshes;
    internal static Material[] PlantMaterials;
    internal static WorldTerrain[] World;      // the game's ground heights, null until read once

    internal static bool Loaded => Layers != null && Plants != null && Layers[1] != null;
    internal static int PlantCount => TerrainPlantTable.Plants.Length;
    internal static string LastError = "";

    private static string HeightCache => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "BigPuzzleSDK", "WorldHeights.bin"));

    // After a script reload the managed arrays are gone, but the objects are still alive in the editor: pick them up again
    // "BigWalk Plant: 7 Some name" -> "7"
    private static string IndexOf(string name, string prefix) {
        string rest = name.Substring(prefix.Length);
        int space = rest.IndexOf(' ');
        return space < 0 ? rest : rest.Substring(0, space);
    }

    internal static bool Restore() {
        if (Loaded) return true;
        var layers = new TerrainLayer[13];
        var plants = new GameObject[PlantCount];
        var meshes = new Mesh[PlantCount];
        var mats = new Material[PlantCount];
        foreach (TerrainLayer l in Resources.FindObjectsOfTypeAll<TerrainLayer>()) {
            if (l == null || l.name == null || !l.name.StartsWith(LayerPrefix, StringComparison.Ordinal)) continue;
            if (!l.name.EndsWith(LayerVersion, StringComparison.Ordinal)) continue;
            if (int.TryParse(IndexOf(l.name, LayerPrefix), out int i) && i >= 0 && i < 13) layers[i] = l;
        }
        foreach (GameObject g in Resources.FindObjectsOfTypeAll<GameObject>()) {
            if (g == null || g.name == null || !g.name.StartsWith(PlantPrefix, StringComparison.Ordinal)) continue;
            if (!int.TryParse(IndexOf(g.name, PlantPrefix), out int i) || i < 0 || i >= PlantCount) continue;
            plants[i] = g;
            var mf = g.GetComponent<MeshFilter>();
            var mr = g.GetComponent<MeshRenderer>();
            if (mf != null) meshes[i] = mf.sharedMesh;
            if (mr != null) mats[i] = mr.sharedMaterial;
        }
        for (int i = 0; i < layers.Length; i++) if (layers[i] == null) return false;
        for (int i = 0; i < plants.Length; i++) if (plants[i] == null) return false;
        Layers = layers; Plants = plants; PlantMeshes = meshes; PlantMaterials = mats;
        return true;
    }

    internal static string GamePath() {
        return BigWalkGameModels.Resolve(BigWalkGameModels.SavedOrDefaultPath()) ?? BigWalkGameModels.AutoDetect();
    }

    // Reads the ground layers and plants (and the world's heights, when readWorld and they aren't cached). Returns false (and LastError) if it can't.
    internal static bool Load(bool readWorld) {
        if (Restore() && (!readWorld || EnsureWorldCached())) return true;
        LastError = "";
        string game = GamePath();
        if (game == null) { LastError = "Big Walk wasn't found. Point the Setup window at the game's data.unity3d first."; return false; }
        try {
            EditorUtility.DisplayProgressBar("Terrain assets", "Opening the game's data...", 0f);
            using (var assets = new GameAssets(game, (what, p) => EditorUtility.DisplayProgressBar("Terrain assets", what, p * 0.3f))) {
                if (!Loaded) {
                    EditorUtility.DisplayProgressBar("Terrain assets", "Reading the ground layers...", 0.32f);
                    ReadLayers(assets);
                    ReadPlants(assets);
                }
                if (readWorld && World == null && !LoadHeightCache()) {
                    List<WorldTerrain> terrains; List<WorldMeshObject> objects; Dictionary<long, WorldNode> nodes;
                    Func<string, Color> materialColor; Func<string, Texture2D> materialTexture;
                    BigWalkWorld.Read(assets, (what, p) => EditorUtility.DisplayProgressBar("Terrain assets", what, 0.7f + p * 0.28f), out terrains, out objects, out nodes, out materialColor, out materialTexture);
                    World = terrains.ToArray();
                    SaveHeightCache();
                }
            }
            return true;
        } catch (Exception ex) {
            LastError = ex.Message;
            Debug.LogWarning("[Terrain Patch] Could not read the game's terrain assets: " + ex);
            return false;
        } finally {
            EditorUtility.ClearProgressBar();
        }
    }

    private static bool EnsureWorldCached() {
        if (World != null) return true;
        return LoadHeightCache();
    }

    // ---- ground layers ----

    private static void ReadLayers(GameAssets assets) {
        var found = new Dictionary<string, KeyValuePair<SerializedFile, SerializedFile.ObjectInfo>>();
        foreach (SerializedFile f in assets.files)
            foreach (SerializedFile.ObjectInfo o in f.objects) {
                if (o.classId != TerrainLayerClass) continue;
                string name = f.PeekName(o);
                if (name != null && !found.ContainsKey(name)) found[name] = new KeyValuePair<SerializedFile, SerializedFile.ObjectInfo>(f, o);
            }
        var textures = new Dictionary<string, AssetEntry>();
        foreach (List<AssetEntry> list in assets.textures.Values) foreach (AssetEntry e in list) textures[e.file.name + "#" + e.pathId] = e;

        var layers = new TerrainLayer[13];
        layers[0] = new TerrainLayer { name = LayerPrefix + "0 Keep the game's ground" + LayerVersion, diffuseTexture = KeepPicture(), tileSize = new Vector2(4f, 4f), smoothness = 0f, metallic = 0f, hideFlags = HideFlags.HideAndDontSave };
        TreeNode tree = TreeNode.Parse(WorldLayouts.TerrainLayer);
        for (int i = 0; i < LayerObjectNames.Length; i++) {
            var layer = new TerrainLayer { name = LayerPrefix + (i + 1) + " " + LayerTitles[i] + LayerVersion, hideFlags = HideFlags.HideAndDontSave, tileSize = new Vector2(6f, 6f), smoothness = 0f, metallic = 0f };
            if (found.TryGetValue(LayerObjectNames[i], out var obj)) {
                try {
                    byte[] raw = obj.Key.ReadObject(obj.Value.byteStart, obj.Value.byteSize);
                    var d = (Dictionary<string, object>)TreeReader.Read(tree, new DataReader(raw, obj.Key.bigEndian));
                    layer.diffuseTexture = PictureOf(assets, textures, obj.Key, d, "m_DiffuseTexture", false);
                    layer.normalMapTexture = PictureOf(assets, textures, obj.Key, d, "m_NormalMapTexture", true);
                    if (d.TryGetValue("m_NormalScale", out object ns)) layer.normalScale = Convert.ToSingle(ns);
                    if (i == 0) layer.normalMapTexture = null; else if (i == 1) layer.normalScale *= 1.2f;    // the sand ripples are fainter here than in the game
                    if (d.TryGetValue("m_TileSize", out object ts) && ts is Dictionary<string, object> tsd) {
                        float x = Convert.ToSingle(tsd["x"]);
                        if (x > 0.5f && x < 20f) layer.tileSize = new Vector2(x, x);    // the game's 500 m "sizes" belong to its own shader; those layers keep 6 m
                    }
                } catch (Exception ex) { Debug.LogWarning("[Terrain Patch] Could not read ground layer " + LayerObjectNames[i] + ": " + ex.Message); }
            }
            if (layer.diffuseTexture == null) layer.diffuseTexture = KeepPicture();
            if (i < 2) layer.tileSize = new Vector2(40f, 40f);    // the game's sand ripples are bigger than the picture's own scale here gives
            if (!GameTint.TryGetValue(LayerObjectNames[i], out Color tint)) tint = Color.white;
            try { layer.diffuseTexture = Tinted(layer.diffuseTexture, tint, i == 1 ? layer.normalMapTexture : null, 1f); } catch (Exception ex) { Debug.LogWarning("[Terrain Patch] Could not read the picture of " + LayerObjectNames[i] + ": " + ex.Message); }
            layers[i + 1] = layer;
        }
        Layers = layers;
    }

    private static Texture2D keepPicture;

    // The stand-in for "the game's ground is kept here": a soft checker, so it's obvious nothing is painted
    private static Texture2D KeepPicture() {
        if (keepPicture != null) return keepPicture;
        var t = new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = "BigWalk Ground: keep", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        var px = new Color32[64 * 64];
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) {
            bool a = ((x / 16) + (y / 16)) % 2 == 0;
            px[y * 64 + x] = a ? new Color32(120, 130, 120, 255) : new Color32(100, 110, 100, 255);
        }
        t.SetPixels32(px); t.Apply(true, false);
        keepPicture = t;
        return t;
    }

    // The picture a PPtr field points to, as a Unity texture
    private static Texture2D PictureOf(GameAssets assets, Dictionary<string, AssetEntry> textures, SerializedFile from, Dictionary<string, object> d, string field, bool linear) {
        if (!d.TryGetValue(field, out object p) || !(p is Dictionary<string, object> ptr)) return null;
        return PictureOfPtr(assets, textures, from, ptr, linear);
    }

    private static readonly Dictionary<string, Texture2D> pictureCache = new Dictionary<string, Texture2D>();

    private static Texture2D PictureOfPtr(GameAssets assets, Dictionary<string, AssetEntry> textures, SerializedFile from, Dictionary<string, object> ptr, bool linear = false) {
        long id = Convert.ToInt64(ptr["m_PathID"]);
        if (id == 0) return null;
        int fileId = (int)Convert.ToInt64(ptr["m_FileID"]);
        string fileName = fileId == 0 ? from.name : (fileId - 1 < from.externals.Count ? Path.GetFileName(from.externals[fileId - 1]) : null);
        if (fileName == null) return null;
        string key = fileName + "#" + id;
        string cacheKey = key + (linear ? "L" : "");
        if (pictureCache.TryGetValue(cacheKey, out Texture2D cached) && cached != null) return cached;
        if (!textures.TryGetValue(key, out AssetEntry e)) { Debug.LogWarning("[Terrain Patch] A ground picture is not in the game's files: " + key); return null; }
        try {
            RippedTexture r = TextureReader.Read(e);
            if (r.data == null || r.data.Length == 0 || r.width <= 0 || r.height <= 0) { Debug.LogWarning("[Terrain Patch] Could not read the ground picture " + key + " (format " + r.format + ")"); return null; }
            Texture2D tex = BigWalkGameModels.ToUnity(r, linear);
            tex.wrapMode = TextureWrapMode.Repeat;
            pictureCache[cacheKey] = tex;
            return tex;
        } catch (Exception ex) { Debug.LogWarning("[Terrain Patch] Could not load the ground picture " + key + ": " + ex.Message); return null; }
    }

    // ---- plants ----

    private static void ReadPlants(GameAssets assets) {
        var materials = new Dictionary<string, KeyValuePair<SerializedFile, SerializedFile.ObjectInfo>>();
        foreach (SerializedFile f in assets.files)
            foreach (SerializedFile.ObjectInfo o in f.objects) {
                if (o.classId != MaterialClass) continue;
                string name = f.PeekName(o);
                if (name != null && name.Contains("(TVE Material)") && !materials.ContainsKey(name)) materials[name] = new KeyValuePair<SerializedFile, SerializedFile.ObjectInfo>(f, o);
            }
        var textures = new Dictionary<string, AssetEntry>();
        foreach (List<AssetEntry> list in assets.textures.Values) foreach (AssetEntry e in list) textures[e.file.name + "#" + e.pathId] = e;
        TreeNode materialTree = TreeNode.Parse(WorldLayouts.Material);
        Shader shader = Shader.Find("Hidden/BigPuzzleSDK/TerrainPlant");

        int n = PlantCount;
        Plants = new GameObject[n]; PlantMeshes = new Mesh[n]; PlantMaterials = new Material[n];
        var tints = new Dictionary<string, Texture2D>();
        for (int i = 0; i < n; i++) {
            string[] row = TerrainPlantTable.Plants[i];
            EditorUtility.DisplayProgressBar("Terrain assets", "Reading plants (" + (i + 1) + " of " + n + "): " + row[0], 0.4f + 0.3f * i / n);
            Mesh mesh = null;
            try {
                int verts = int.Parse(row[2]);
                RippedMesh rm = assets.ReadMesh(row[1], verts);
                if (rm == null) {
                    foreach (var kv in assets.meshes) if (kv.Key.StartsWith(row[0] + "_LOD0", StringComparison.Ordinal)) { rm = assets.ReadMesh(kv.Key, verts); break; }
                }
                if (rm != null) mesh = BigWalkGameModels.ToUnity(rm);
            } catch (Exception ex) { Debug.LogWarning("[Terrain Patch] Could not read the model of " + row[0] + ": " + ex.Message); }

            Texture2D picture = null;
            if (materials.TryGetValue(row[3], out var m)) {
                try {
                    byte[] raw = m.Key.ReadObject(m.Value.byteStart, m.Value.byteSize);
                    var d = (Dictionary<string, object>)TreeReader.Read(materialTree, new DataReader(raw, m.Key.bigEndian));
                    var props = (Dictionary<string, object>)d["m_SavedProperties"];
                    foreach (string wanted in new[] { "_MainAlbedoTex", "_MainTex", "_BaseMap", "_AlbedoMap", "_Albedo" }) {
                        foreach (object o in (List<object>)props["m_TexEnvs"]) {
                            string first; Dictionary<string, object> second;
                            if (o is Dictionary<string, object> pd) { first = (string)pd["first"]; second = (Dictionary<string, object>)pd["second"]; }
                            else { var l = (List<object>)o; first = (string)l[0]; second = (Dictionary<string, object>)l[1]; }
                            if (first != wanted) continue;
                            picture = PictureOfPtr(assets, textures, m.Key, (Dictionary<string, object>)second["m_Texture"]);
                            if (picture != null) break;
                        }
                        if (picture != null) break;
                    }
                } catch (Exception ex) { Debug.LogWarning("[Terrain Patch] Could not read the material of " + row[0] + ": " + ex.Message); }
            }
            var mat = new Material(shader) { name = PlantPrefix + i + " " + TerrainPlantTable.Plants[i][0], hideFlags = HideFlags.HideAndDontSave, enableInstancing = true };
            if (picture != null) mat.mainTexture = picture; else mat.color = new Color(0.35f, 0.5f, 0.3f);
            float cutoff;
            mat.SetFloat("_Cutoff", float.TryParse(row[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out cutoff) ? cutoff : 0.3f);

            var go = new GameObject(PlantPrefix + i + " " + TerrainPlantTable.Plants[i][0]) { hideFlags = HideFlags.HideAndDontSave };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            Plants[i] = go; PlantMeshes[i] = mesh; PlantMaterials[i] = mat;
        }
    }

    // ---- the world's ground height ----

    internal static bool HasWorld => World != null || LoadHeightCache();

    // The height of the game's ground at a world position (null if the world isn't read or nothing is there)
    internal static float? GroundAt(float x, float z) {
        if (World == null) return null;
        foreach (WorldTerrain t in World) {
            if (t.heights == null || t.resolution < 2) continue;
            float fx = (x - t.position.x) / t.scale.x, fz = (z - t.position.z) / t.scale.z;
            if (fx < 0f || fz < 0f || fx > t.resolution - 1 || fz > t.resolution - 1) continue;
            int x0 = Mathf.Min(t.resolution - 2, (int)fx), z0 = Mathf.Min(t.resolution - 2, (int)fz);
            float tx = fx - x0, tz = fz - z0;
            float h00 = H(t, x0, z0), h10 = H(t, x0 + 1, z0), h01 = H(t, x0, z0 + 1), h11 = H(t, x0 + 1, z0 + 1);
            return Mathf.Lerp(Mathf.Lerp(h00, h10, tx), Mathf.Lerp(h01, h11, tx), tz);
        }
        return null;
    }

    private static float H(WorldTerrain t, int x, int z) {
        return t.position.y + t.heights[z * t.resolution + x] * t.scale.y / 32766f;
    }

    private static void SaveHeightCache() {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(HeightCache));
            using (var w = new BinaryWriter(File.Create(HeightCache))) {
                w.Write("BPSDK-WH1");
                w.Write(World.Length);
                foreach (WorldTerrain t in World) {
                    w.Write(t.name ?? ""); w.Write(t.position.x); w.Write(t.position.y); w.Write(t.position.z);
                    w.Write(t.resolution); w.Write(t.scale.x); w.Write(t.scale.y); w.Write(t.scale.z);
                    w.Write(t.heights.Length);
                    byte[] bytes = new byte[t.heights.Length * 2];
                    Buffer.BlockCopy(t.heights, 0, bytes, 0, bytes.Length);
                    w.Write(bytes);
                }
            }
        } catch (Exception) { /* it just gets read from the game again next time */ }
    }

    private static bool LoadHeightCache() {
        try {
            if (!File.Exists(HeightCache)) return false;
            using (var r = new BinaryReader(File.OpenRead(HeightCache))) {
                if (r.ReadString() != "BPSDK-WH1") return false;
                int n = r.ReadInt32();
                var list = new WorldTerrain[n];
                for (int i = 0; i < n; i++) {
                    var t = new WorldTerrain { name = r.ReadString() };
                    t.position = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    t.resolution = r.ReadInt32();
                    t.scale = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    int count = r.ReadInt32();
                    byte[] bytes = r.ReadBytes(count * 2);
                    t.heights = new short[count];
                    Buffer.BlockCopy(bytes, 0, t.heights, 0, bytes.Length);
                    list[i] = t;
                }
                World = list;
                return true;
            }
        } catch (Exception) { return false; }
    }
}

} // namespace BigPuzzleSDK.GameAssets
