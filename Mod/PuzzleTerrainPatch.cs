using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// Runtime (mod) version of the SDK's PuzzleTerrainPatch: applies the ground paint and the plants (trees,
// bushes, ferns, logs...) that the creator painted in Unity onto the game's own terrain, using the game's
// own ground layers and tree types. The world is left as it was wherever nothing was painted, and
// everything is put back when the puzzle unloads. Nothing is sent over the network: it is static scenery
// from the pack, so every PC does the same thing on its own.
//
// Ground: layer 0 of the paint is "keep the game's ground"; layers 1..12 are the game's 12 ground
// layers. Each game layer's weight becomes (old weight * keep) + painted weight, written back through
// the terrain's own alphamap textures.
public class PuzzleTerrainPatch : MonoBehaviour {
    public PuzzleTerrainPatch(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector; the names must match the Unity-side fields
    internal float sizeX = 50f;
    internal float sizeZ = 50f;
    internal int paintRes = 100;
    internal int paintLayers = 13;
    internal string paint = "";
    internal string baked = "";         // standalone: the finished ground map from the export (skips the blending at load)
    internal string trees = "";
    internal bool clearGameTrees = true;
    internal bool standalone;           // a new terrain of its own, instead of reshaping the game's ground
    internal int baseLayer = 5;         // standalone: the game ground layer (0..11) wherever nothing is painted
    internal int heightRes;             // the height grid is heightRes x heightRes samples over the area
    internal string heights = "";       // metres above the game's ground (standalone: above this object), centimetres as shorts

    private PatchApplier applier;
    private bool applied;
    private float nextTry, nextSeaweed;
    private int tries;
    private const int MaxTries = 12;      // the terrain may load a moment after the puzzle: try for ~12 s

    private void Awake() {
        try {
            applier = new PatchApplier(name, transform.position.x, transform.position.z, sizeX, sizeZ, paintRes, paintLayers,
                PatchApplier.Decode(paint), PatchApplier.Decode(trees), clearGameTrees);
            applier.baked = PatchApplier.Decode(baked);
            applier.standalone = standalone;
            applier.baseLayer = baseLayer;
            applier.oy = transform.position.y;
            applier.SetHeights(heightRes, PatchApplier.Decode(heights));
        } catch (Exception ex) {
            applied = true;
            Plugin.log.LogWarning($"[PuzzleTerrainPatch] '{name}' could not be set up: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private void Update() {
        if (applier != null && applier.SeaweedPending && Time.unscaledTime >= nextSeaweed) {
            nextSeaweed = Time.unscaledTime + 1f;
            try { applier.SpawnSeaweed(); } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleTerrainPatch] '{name}' seaweed failed: {ex.GetType().Name}: {ex.Message}"); }
        }
        if (applied || applier == null || Time.time < nextTry) return;
        nextTry = Time.time + 1f;
        tries++;
        try {
            string result = applier.Apply();
            if (result == null) { applied = true; return; }                     // done
            if (tries >= MaxTries) { applied = true; Plugin.log.LogWarning($"[PuzzleTerrainPatch] '{name}': {result}"); }
        } catch (Exception ex) {
            applied = true;
            Plugin.log.LogWarning($"[PuzzleTerrainPatch] '{name}' failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private void OnDestroy() {
        try { applier?.Restore(); }
        catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleTerrainPatch] '{name}' could not restore the terrain: {ex.GetType().Name}: {ex.Message}"); }
    }
}

// The work, kept apart from the MonoBehaviour
internal class PatchApplier {
    private readonly string label;
    private readonly float ox, oz, sizeX, sizeZ;
    private readonly int res, layers;
    private readonly byte[][] planes;        // paintLayers planes of res*res, row = z; null if there is no paint
    private readonly List<float[]> plants;   // x (0..1), z (0..1), width scale, height scale, rotation (radians), prototype
    private readonly bool clearTrees;
    public string Report = "";
    public bool standalone;
    public byte[] baked;                     // 4 textures of res x res RGBA, if the export made them
    public int baseLayer = 5;
    public float oy;
    private int hres;
    private float[] deltas;                  // metres, hres*hres, row = z
    private bool heightsEdited;
    private GameObject standaloneObject;
    private TerrainData standaloneData;
    private Terrain standaloneTerrain;
    private const string StandaloneName = "Puzzle standalone terrain";
    private class SavedHeights { public TerrainData data; public int x0, y0, w, h; public float[] values; }
    private readonly List<SavedHeights> savedHeights = new List<SavedHeights>();
    private readonly List<(TerrainData data, TreeInstance tree)> movedTrees = new List<(TerrainData, TreeInstance)>();

    public void SetHeights(int res, byte[] raw) {
        if (res < 2 || raw == null || raw.Length < res * res * 2) return;
        hres = res;
        deltas = new float[res * res];
        float max = 0f;
        for (int i = 0; i < deltas.Length; i++) { deltas[i] = BitConverter.ToInt16(raw, i * 2) / 100f; max = Mathf.Max(max, Mathf.Abs(deltas[i])); }
        heightsEdited = max > 0.001f;
    }

    // the height change at (u, v) in 0..1 of the area, bilinear
    private float Delta(float u, float v) {
        float fx = Mathf.Clamp(u * (hres - 1), 0f, hres - 1), fz = Mathf.Clamp(v * (hres - 1), 0f, hres - 1);
        int x0 = Mathf.Min(hres - 2, (int)fx), z0 = Mathf.Min(hres - 2, (int)fz);
        float tx = fx - x0, tz = fz - z0;
        float a = deltas[z0 * hres + x0], b = deltas[z0 * hres + x0 + 1], c = deltas[(z0 + 1) * hres + x0], d = deltas[(z0 + 1) * hres + x0 + 1];
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
    }

    private class SavedGround { public TerrainData data; public int tex, x0, y0, w, h; public Color32[] pixels; }
    private readonly List<SavedGround> savedGround = new List<SavedGround>();
    private readonly List<(TerrainData data, TreeInstance tree)> removedTrees = new List<(TerrainData, TreeInstance)>();
    private readonly List<(TerrainData data, TreeInstance tree)> addedTrees = new List<(TerrainData, TreeInstance)>();

    // Seaweed is not one of the terrain's tree types (the game paints it as terrain detail), so it is the game's own plant copied to each spot
    private const int SeaweedProto = 78;                  // the plant after the game's 78 tree types
    private const string SeaweedPath = "terrain-detail:SeaNymph_LOD0";
    private struct SeaweedSpot { public Vector3 pos; public float width, height, yaw; }
    private readonly List<SeaweedSpot> seaweedSpots = new List<SeaweedSpot>();
    private readonly List<GameObject> seaweed = new List<GameObject>();
    private int seaweedTries;
    public bool SeaweedPending => seaweedSpots.Count > 0;

    // Copies the game's seaweed to the spots; waits (and is called again) until the game's plant can be found
    public void SpawnSeaweed() {
        seaweedTries++;
        GameObject template = Templates.Find(SeaweedPath);
        if (template == null) {
            if (seaweedTries >= 30) { seaweedSpots.Clear(); Plugin.log.LogWarning($"[PuzzleTerrainPatch] '{label}': the game's seaweed ({SeaweedPath}) was not found."); }
            return;
        }
        foreach (SeaweedSpot s in seaweedSpots) {
            GameObject plant = UnityEngine.Object.Instantiate(template);
            plant.name = "Seaweed";
            foreach (Collider c in plant.GetComponentsInChildren<Collider>()) UnityEngine.Object.Destroy(c);
            plant.transform.SetPositionAndRotation(s.pos, Quaternion.Euler(0f, s.yaw, 0f));
            plant.transform.localScale = new Vector3(s.width, s.height, s.width);
            plant.SetActive(true);
            seaweed.Add(plant);
        }
        Plugin.log.LogInfo($"[PuzzleTerrainPatch] '{label}': {seaweedSpots.Count} seaweed plants.");
        seaweedSpots.Clear();
    }

    public PatchApplier(string label, float ox, float oz, float sizeX, float sizeZ, int res, int layers, byte[] paintBytes, byte[] treeBytes, bool clearTrees) {
        this.label = label; this.ox = ox; this.oz = oz; this.sizeX = sizeX; this.sizeZ = sizeZ; this.res = res; this.layers = layers; this.clearTrees = clearTrees;
        if (paintBytes != null && paintBytes.Length >= res * res * layers) {
            planes = new byte[layers][];
            for (int i = 0; i < layers; i++) { planes[i] = new byte[res * res]; Buffer.BlockCopy(paintBytes, i * res * res, planes[i], 0, res * res); }
        }
        plants = new List<float[]>();
        if (treeBytes != null && treeBytes.Length >= 4) {
            using (var r = new BinaryReader(new MemoryStream(treeBytes))) {
                int n = r.ReadInt32();
                for (int i = 0; i < n && r.BaseStream.Position + 24 <= r.BaseStream.Length; i++)
                    plants.Add(new[] { r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), (float)r.ReadInt32() });
            }
        }
    }

    // ---- packing (the same format the Unity side writes) ----

    public static byte[] Decode(string base64) {
        if (string.IsNullOrEmpty(base64)) return null;
        byte[] packed = Convert.FromBase64String(base64);
        using (var input = new MemoryStream(packed))
        using (var deflate = new DeflateStream(input, CompressionMode.Decompress))
        using (var output = new MemoryStream()) { deflate.CopyTo(output); return output.ToArray(); }
    }

    // ---- apply ----

    // null when it worked; otherwise why not (it can be tried again: the terrain may not have loaded yet)
    public string Apply() {
        if (standalone) return ApplyStandalone();
        Terrain[] terrains = Terrain.activeTerrains;
        if (terrains == null || terrains.Length == 0) return "no terrain found yet.";
        int groundDone = 0, treesDone = 0, heightBlocks = 0;
        foreach (Terrain t in terrains) {
            if (t == null || t.terrainData == null || t.name.StartsWith(StandaloneName, StringComparison.Ordinal)) continue;
            Vector3 org = t.transform.position, size = t.terrainData.size;
            if (ox + sizeX < org.x || ox > org.x + size.x || oz + sizeZ < org.z || oz > org.z + size.z) continue;
            if (heightsEdited) heightBlocks += ShapeGround(t);
            if (planes != null) { groundDone += PaintGround(t); ClearWetness(t); }
            treesDone += PlaceTrees(t);
        }
        Report = $"ground blocks {groundDone}, height blocks {heightBlocks}, trees placed {treesDone}, game trees removed {removedTrees.Count}";
        if (groundDone == 0 && treesDone == 0 && heightBlocks == 0 && (planes != null || plants.Count > 0 || heightsEdited)) return "the patch is outside every terrain.";
        Plugin.log.LogInfo($"[PuzzleTerrainPatch] '{label}': {Report}");
        return null;
    }

    // The game's ground is made shiny where its wetness map says it is wet (the map belongs to the old ground, e.g. the shore). Painted
    // ground should look like dry ground of its kind, so the wetness is faded out under the paint, on a copy of the map for this terrain only
    private class SavedWetness { public Terrain terrain; public Texture original; public Texture2D copy; }
    private readonly List<SavedWetness> savedWetness = new List<SavedWetness>();

    private void ClearWetness(Terrain t) {
        try {
            var mpb = new MaterialPropertyBlock();
            t.GetSplatMaterialPropertyBlock(mpb);
            Texture src = mpb.GetTexture("_StreamControl");
            if (src == null && t.materialTemplate != null) src = t.materialTemplate.GetTexture("_StreamControl");
            if (src == null) return;
            Texture from = src;
            foreach (SavedWetness w in savedWetness) if (w.terrain == t) { src = w.original; if (w.copy != null) from = w.copy; }   // keep this patch's own earlier fade
            int W = from.width, H = from.height;
            Color32[] px = ReadBlock(from, 0, 0, W, H);
            if (px == null) return;
            Vector3 org = t.transform.position, size = t.terrainData.size;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((ox - org.x) / size.x * W) - 1, 0, W - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((ox + sizeX - org.x) / size.x * W) + 1, 0, W - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt((oz - org.z) / size.z * H) - 1, 0, H - 1), y1 = Mathf.Clamp(Mathf.CeilToInt((oz + sizeZ - org.z) / size.z * H) + 1, 0, H - 1);
            for (int y = y0; y <= y1; y++) {
                for (int x = x0; x <= x1; x++) {
                    float u = ((x + 0.5f) / W * size.x + org.x - ox) / sizeX, v = ((y + 0.5f) / H * size.z + org.z - oz) / sizeZ;
                    if (u < 0f || u > 1f || v < 0f || v > 1f) continue;
                    float keep = Sample(0, u, v);
                    if (keep >= 0.999f) continue;
                    Color32 c = px[y * W + x];
                    c.r = (byte)(c.r * keep); c.g = (byte)(c.g * keep); c.b = (byte)(c.b * keep); c.a = (byte)(c.a * keep);
                    px[y * W + x] = c;
                }
            }
            var copy = new Texture2D(W, H, TextureFormat.RGBA32, false, true);
            var arr = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color32>(px.Length);
            for (int i = 0; i < px.Length; i++) arr[i] = px[i];
            copy.SetPixels32(arr);
            copy.Apply(false);
            copy.wrapMode = src.wrapMode; copy.filterMode = src.filterMode;
            copy.hideFlags = HideFlags.HideAndDontSave;
            mpb.SetTexture("_StreamControl", copy);
            t.SetSplatMaterialPropertyBlock(mpb);
            SavedWetness had = null;
            foreach (SavedWetness w in savedWetness) if (w.terrain == t) had = w;
            if (had != null) { if (had.copy != null) UnityEngine.Object.Destroy(had.copy); had.copy = copy; }
            else savedWetness.Add(new SavedWetness { terrain = t, original = src, copy = copy });
        } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleTerrainPatch] '{label}': could not fade the wetness under the paint ({ex.GetType().Name}: {ex.Message})."); }
    }

    // ---- shape (the game's ground) ----

    // Heights are the terrain's own R16 heightmap: h (metres) = round(v * 65535) * size.y / 32766
    private int ShapeGround(Terrain t) {
        TerrainData d = t.terrainData;
        Vector3 org = t.transform.position, size = d.size;
        int hr = d.heightmapResolution;
        float spX = size.x / (hr - 1), spZ = size.z / (hr - 1);
        int x0 = Mathf.Clamp(Mathf.FloorToInt((ox - org.x) / spX), 0, hr - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((ox + sizeX - org.x) / spX), 0, hr - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt((oz - org.z) / spZ), 0, hr - 1), y1 = Mathf.Clamp(Mathf.CeilToInt((oz + sizeZ - org.z) / spZ), 0, hr - 1);
        int w = x1 - x0 + 1, h = y1 - y0 + 1;
        if (w <= 0 || h <= 0) return 0;
        float[] old = ReadHeights(d.heightmapTexture, x0, y0, w, h);
        if (old == null) return 0;
        var neu = (float[])old.Clone();
        float feather = Mathf.Max(0.5f, Mathf.Min(4f, 0.25f * Mathf.Min(sizeX, sizeZ)));
        float toV = 32766f / (65535f * size.y);
        bool any = false;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                float wx = org.x + (x0 + x) * spX, wz = org.z + (y0 + y) * spZ;
                float u = (wx - ox) / sizeX, v = (wz - oz) / sizeZ;
                if (u < 0f || u > 1f || v < 0f || v > 1f) continue;
                float edge = Mathf.Min(Mathf.Min(u * sizeX, (1f - u) * sizeX), Mathf.Min(v * sizeZ, (1f - v) * sizeZ));
                float k = Mathf.Clamp01(edge / feather);
                k = k * k * (3f - 2f * k);
                float dh = Delta(u, v) * k;
                if (Mathf.Abs(dh) < 0.001f) continue;
                neu[y * w + x] = Mathf.Clamp(old[y * w + x] + dh * toV, 0f, 0.4999f);
                any = true;
            }
        if (!any) return 0;
        savedHeights.Add(new SavedHeights { data = d, x0 = x0, y0 = y0, w = w, h = h, values = old });
        return WriteHeights(d, x0, y0, w, h, neu) ? 1 : 0;
    }

    private static float[] ReadHeights(RenderTexture src, int x0, int y0, int w, int h) {
        if (src == null) return null;
        RenderTexture previous = RenderTexture.active;
        RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear);
        Texture2D tex = null;
        try {
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            tex = new Texture2D(w, h, TextureFormat.RFloat, false, true);
            tex.ReadPixels(new Rect(x0, y0, w, h), 0, 0);
            var px = tex.GetPixels();
            var result = new float[px.Length];
            for (int i = 0; i < px.Length; i++) result[i] = px[i].r;
            return result;
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleTerrainPatch] reading the terrain heights failed: {ex.GetType().Name}: {ex.Message}");
            return null;
        } finally {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            if (tex != null) UnityEngine.Object.Destroy(tex);
        }
    }

    private static bool WriteHeights(TerrainData d, int x0, int y0, int w, int h, float[] values) {
        RenderTexture previous = RenderTexture.active;
        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.R16, RenderTextureReadWrite.Linear);
        Texture2D src = null;
        try {
            src = new Texture2D(w, h, TextureFormat.RFloat, false, true);
            var arr = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color>(values.Length);
            for (int i = 0; i < values.Length; i++) arr[i] = new Color(values[i], 0f, 0f, 1f);
            src.SetPixels(arr);
            src.Apply(false);
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            d.CopyActiveRenderTextureToHeightmap(new RectInt(0, 0, w, h), new Vector2Int(x0, y0), TerrainHeightmapSyncControl.HeightAndLod);
            d.SyncHeightmap();
            return true;
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleTerrainPatch] writing the terrain heights failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        } finally {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            if (src != null) UnityEngine.Object.Destroy(src);
        }
    }

    // ---- a terrain of its own ----

    // Some of the game's property setters are stripped from its build: fall back to the internal ones
    private static void SetInt(TerrainData td, string publicName, string internalName, int value) {
        try { typeof(TerrainData).GetProperty(publicName).SetValue(td, value); return; }
        catch (Exception) { }
        var p = typeof(TerrainData).GetProperty(internalName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (p == null) throw new MissingMemberException("TerrainData." + internalName);
        p.SetValue(td, value);
    }

    private void Try(string what, Action a) {
        try { a(); } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleTerrainPatch] '{label}': {what} failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    private string stage = "";
    private string ApplyStandalone() {
        try { return ApplyStandaloneInner(); }
        catch (Exception ex) { throw new Exception("at '" + stage + "': " + ex.Message, ex); }
    }

    private string ApplyStandaloneInner() {
        if (standaloneObject != null) return null;
        Terrain game = null;
        foreach (Terrain t in Terrain.activeTerrains)
            if (t != null && t.terrainData != null && !t.name.StartsWith(StandaloneName, StringComparison.Ordinal)) { game = t; break; }
        if (game == null) return "no terrain found yet (the new terrain borrows the game's ground textures and material).";
        stage = "gd";
        TerrainData gd = game.terrainData;

        int hr = hres >= 33 ? hres : 129;
        float min = 0f, max = 0f;
        if (deltas != null) { min = float.MaxValue; max = float.MinValue; foreach (float v in deltas) { if (v < min) min = v; if (v > max) max = v; } }
        const float below = 5f;
        float range = Mathf.Max(30f, max - min + below + 60f), baseY = oy + min - below;

        stage = "new TerrainData";
        var td = new TerrainData { name = "Puzzle terrain data" };
        stage = "heightmapResolution";
        SetInt(td, "heightmapResolution", "internalHeightmapResolution", hr);
        stage = "size";
        Try("size", () => { td.size = new Vector3(sizeX, range, sizeZ); });
        stage = "terrainLayers";
        Try("terrainLayers", () => { td.terrainLayers = gd.terrainLayers; });
        stage = "alphamapResolution";
        SetInt(td, "alphamapResolution", "Internal_alphamapResolution", res);
        stage = "treePrototypes";
        Try("treePrototypes", () => { td.treePrototypes = gd.treePrototypes; });

        // heights: write the whole map through the terrain's own heightmap texture
        var values = new float[hr * hr];
        float toV = 32766f / 65535f;
        for (int y = 0; y < hr; y++)
            for (int x = 0; x < hr; x++) {
                float dh = deltas == null ? 0f : Delta(x / (float)(hr - 1), y / (float)(hr - 1));
                values[y * hr + x] = Mathf.Clamp01((dh - min + below) / range) * toV;
            }
        stage = "WriteHeights";
        WriteHeights(td, 0, 0, hr, hr, values);

        stage = "CreateTerrainGameObject";
        GameObject go = Terrain.CreateTerrainGameObject(td);
        go.name = StandaloneName + " (" + label + ")";
        go.transform.position = new Vector3(ox, baseY, oz);
        go.layer = game.gameObject.layer;
        Terrain nt = go.GetComponent<Terrain>();
        stage = "allowAutoConnect";
        Try("allowAutoConnect", () => { nt.allowAutoConnect = false; });
        // The game's own ground material (Unity's plain terrain shader isn't in the game build), shared, not copied. Its tint / wetness / normal
        // maps are made for the 1024 m game terrains and would be squeezed over this small one, so switch them off for this terrain only.
        Try("materialTemplate", () => { nt.materialTemplate = game.materialTemplate; });
        Try("splat overrides", () => {
            var mpb = new MaterialPropertyBlock();
            nt.GetSplatMaterialPropertyBlock(mpb);
            mpb.SetTexture("_GlobalTintTex", NeutralTex(Color.white, ref neutralWhite));
            mpb.SetTexture("_GlobalTintTex2", NeutralTex(Color.white, ref neutralWhite));
            mpb.SetTexture("_StreamControl", NeutralTex(new Color(0f, 0f, 0f, 0f), ref neutralBlack));
            // The game's other maps made for its whole 1024 m terrain (stretched over this one they show the island's shape): the global normal map,
            // and the per-pixel normal map, which is this terrain's own instead
            Texture flatNormal = NeutralTex(new Color(0.5f, 0.5f, 1f, 1f), ref neutralNormal);
            mpb.SetTexture("_GlobalNormalTex", flatNormal);
            Texture ownNormal = nt.normalmapTexture;
            mpb.SetTexture("_PerPixelNormal", ownNormal != null ? ownNormal : flatNormal);
            // The game's material still holds its own terrain's ground maps (_Control0..2) and vegetation map: bind this terrain's own
            for (int ci = 0; ci < 3 && ci < td.alphamapTextureCount; ci++) mpb.SetTexture("_Control" + ci, td.GetAlphamapTexture(ci));
            mpb.SetTexture("_VSGrassMap", NeutralTex(new Color(0f, 0f, 0f, 0f), ref neutralBlack));
            mpb.SetVector("_GlobalNormalFade", new Vector4(0f, 50f, 0f, 0f));
            nt.SetSplatMaterialPropertyBlock(mpb);
        });
        try {
            nt.drawInstanced = game.drawInstanced; nt.treeDistance = game.treeDistance; nt.treeBillboardDistance = game.treeBillboardDistance;
            nt.treeCrossFadeLength = game.treeCrossFadeLength; nt.treeMaximumFullLODCount = game.treeMaximumFullLODCount;
            nt.basemapDistance = game.basemapDistance; nt.heightmapPixelError = game.heightmapPixelError;
            nt.drawTreesAndFoliage = true;
        } catch (Exception) { }
        standaloneObject = go;
        standaloneData = td;
        standaloneTerrain = nt;
        TerrainAudio.Register(nt, this);

        stage = "PaintGround";
        var groundTimer = System.Diagnostics.Stopwatch.StartNew();
        int ground = planes != null ? (baked != null && baked.Length == 16 * res * res ? WriteBaked(nt) : PaintGround(nt)) : 0;
        long groundMs = groundTimer.ElapsedMilliseconds;
        stage = "Tint";
        Try("ground tint", () => ApplyTint(nt));
        stage = "PlaceTrees";
        int trees = PlaceTrees(nt);
        Report = $"standalone terrain {sizeX}x{sizeZ} m, ground blocks {ground} ({(baked != null ? "baked" : "blended")}, {groundMs} ms), trees placed {trees}";
        Plugin.log.LogInfo($"[PuzzleTerrainPatch] '{label}': {Report}");
        return null;
    }

    private static Texture2D neutralWhite, neutralBlack, neutralNormal;
    private static Texture2D NeutralTex(Color c, ref Texture2D cache) {
        if (cache != null) return cache;
        cache = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        cache.SetPixel(0, 0, c); cache.Apply(false, true);
        cache.hideFlags = HideFlags.HideAndDontSave;
        return cache;
    }

    // ---- ground tint (standalone) ----
    // The game colours its ground with two low-resolution tint maps laid over each 1024 m terrain. They can't be used on a small terrain, so this
    // one gets its own: for each of the game's ground layers, the average tint the game puts on that layer (read once from the game's terrains),
    // and then each point of this terrain gets the tints of the layers painted there, weighted by how much of each is there
    private static Color[] layerTint1, layerTint2;

    private static void LearnLayerTints() {
        if (layerTint1 != null) return;
        const int MaxLayers = 16;
        var sum1 = new Vector4[MaxLayers]; var sum2 = new Vector4[MaxLayers]; var cnt = new float[MaxLayers];
        foreach (Terrain t in Terrain.activeTerrains) {
            if (t == null || t.terrainData == null || t.name.StartsWith(StandaloneName, StringComparison.Ordinal)) continue;
            try {
                var mpb = new MaterialPropertyBlock();
                t.GetSplatMaterialPropertyBlock(mpb);
                Texture tex1 = mpb.GetTexture("_GlobalTintTex"), tex2 = mpb.GetTexture("_GlobalTintTex2");
                if (t.materialTemplate != null) {
                    if (tex1 == null) tex1 = t.materialTemplate.GetTexture("_GlobalTintTex");
                    if (tex2 == null) tex2 = t.materialTemplate.GetTexture("_GlobalTintTex2");
                }
                if (tex1 == null && tex2 == null) continue;
                Color32[] a1 = tex1 != null ? ReadBlock(tex1, 0, 0, tex1.width, tex1.height) : null;
                Color32[] a2 = tex2 != null ? ReadBlock(tex2, 0, 0, tex2.width, tex2.height) : null;
                TerrainData d = t.terrainData;
                int W = d.alphamapResolution, L = d.alphamapLayers, texCount = (L + 3) / 4;
                var maps = new Color32[texCount][];
                for (int i = 0; i < texCount; i++) { maps[i] = ReadBlock(d.GetAlphamapTexture(i), 0, 0, W, W); if (maps[i] == null) break; }
                if (maps[texCount - 1] == null) continue;
                int stride = Mathf.Max(1, W / 256);
                for (int y = 0; y < W; y += stride) {
                    for (int x = 0; x < W; x += stride) {
                        int p = y * W + x;
                        // only ground above the sea: the wet-sand layer is mostly sea floor, whose tint is near black, not the shore's
                        if (d.GetInterpolatedHeight((x + 0.5f) / W, (y + 0.5f) / W) + t.transform.position.y < 0.4f) continue;
                        for (int c = 0; c < L && c < MaxLayers; c++) {
                            Color32 px = maps[c / 4][p];
                            float w = ((c & 3) == 0 ? px.r : (c & 3) == 1 ? px.g : (c & 3) == 2 ? px.b : px.a) / 255f;
                            if (w < 0.5f) continue;
                            if (a1 != null) { Color32 q = a1[(int)((float)y / W * tex1.height) * tex1.width + (int)((float)x / W * tex1.width)]; sum1[c] += new Vector4(q.r, q.g, q.b, q.a) * (w / 255f); }
                            if (a2 != null) { Color32 q = a2[(int)((float)y / W * tex2.height) * tex2.width + (int)((float)x / W * tex2.width)]; sum2[c] += new Vector4(q.r, q.g, q.b, q.a) * (w / 255f); }
                            cnt[c] += w;
                        }
                    }
                }
            } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleTerrainPatch] reading the tint of '{t.name}' failed: {ex.GetType().Name}: {ex.Message}"); }
        }
        var r1 = new Color[MaxLayers]; var r2 = new Color[MaxLayers];
        for (int c = 0; c < MaxLayers; c++) {
            if (cnt[c] >= 20f) { Vector4 a = sum1[c] / cnt[c], b = sum2[c] / cnt[c]; r1[c] = new Color(a.x, a.y, a.z, a.w); r2[c] = new Color(b.x, b.y, b.z, b.w); }
            else { r1[c] = Color.white; r2[c] = Color.white; }
        }
        layerTint1 = r1; layerTint2 = r2;
    }

    private void ApplyTint(Terrain nt) {
        LearnLayerTints();
        TerrainData d = nt.terrainData;
        int W = d.alphamapResolution, L = d.alphamapLayers, texCount = (L + 3) / 4;
        var maps = new Color32[texCount][];
        for (int i = 0; i < texCount; i++) { maps[i] = ReadBlock(d.GetAlphamapTexture(i), 0, 0, W, W); if (maps[i] == null) return; }
        int S = Mathf.Min(W, 512);
        var out1 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color32>(S * S);
        var out2 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color32>(S * S);
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                int p = (y * W / S) * W + (x * W / S);
                Vector4 a = Vector4.zero, b = Vector4.zero; float total = 0f;
                for (int c = 0; c < L && c < layerTint1.Length; c++) {
                    Color32 px = maps[c / 4][p];
                    float w = ((c & 3) == 0 ? px.r : (c & 3) == 1 ? px.g : (c & 3) == 2 ? px.b : px.a) / 255f;
                    if (w <= 0f) continue;
                    a += (Vector4)layerTint1[c] * w; b += (Vector4)layerTint2[c] * w; total += w;
                }
                if (total <= 0.0001f) { a = Vector4.one; b = Vector4.one; total = 1f; }
                a /= total; b /= total;
                out1[y * S + x] = new Color32((byte)(Mathf.Clamp01(a.x) * 255f + 0.5f), (byte)(Mathf.Clamp01(a.y) * 255f + 0.5f), (byte)(Mathf.Clamp01(a.z) * 255f + 0.5f), (byte)(Mathf.Clamp01(a.w) * 255f + 0.5f));
                out2[y * S + x] = new Color32((byte)(Mathf.Clamp01(b.x) * 255f + 0.5f), (byte)(Mathf.Clamp01(b.y) * 255f + 0.5f), (byte)(Mathf.Clamp01(b.z) * 255f + 0.5f), (byte)(Mathf.Clamp01(b.w) * 255f + 0.5f));
            }
        }
        var t1 = new Texture2D(S, S, TextureFormat.RGBA32, false, true); t1.SetPixels32(out1); t1.Apply(false);
        var t2 = new Texture2D(S, S, TextureFormat.RGBA32, false, true); t2.SetPixels32(out2); t2.Apply(false);
        t1.wrapMode = TextureWrapMode.Clamp; t2.wrapMode = TextureWrapMode.Clamp;
        t1.hideFlags = HideFlags.HideAndDontSave; t2.hideFlags = HideFlags.HideAndDontSave;
        tintTextures = new[] { t1, t2 };
        var mpb = new MaterialPropertyBlock();
        nt.GetSplatMaterialPropertyBlock(mpb);
        mpb.SetTexture("_GlobalTintTex", t1);
        mpb.SetTexture("_GlobalTintTex2", t2);
        nt.SetSplatMaterialPropertyBlock(mpb);
    }
    private Texture2D[] tintTextures;

    // ---- ground ----

    private int PaintGround(Terrain t) {
        TerrainData d = t.terrainData;
        Vector3 org = t.transform.position, size = d.size;
        int tres = d.alphamapResolution, tl = d.alphamapLayers;
        float pxPerM = tres / size.x, pzPerM = tres / size.z;
        int x0 = Mathf.Clamp(Mathf.FloorToInt((ox - org.x) * pxPerM) - 1, 0, tres - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt((ox + sizeX - org.x) * pxPerM) + 1, 0, tres - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt((oz - org.z) * pzPerM) - 1, 0, tres - 1);
        int y1 = Mathf.Clamp(Mathf.CeilToInt((oz + sizeZ - org.z) * pzPerM) + 1, 0, tres - 1);
        int w = x1 - x0 + 1, h = y1 - y0 + 1;
        if (w <= 0 || h <= 0) return 0;
        int texCount = (tl + 3) / 4;

        // read every alphamap texture's block first, so the weights of all layers are known together
        var blocks = new Color32[texCount][];
        for (int i = 0; i < texCount; i++) {
            blocks[i] = standalone ? new Color32[w * h] : ReadBlock(d.GetAlphamapTexture(i), x0, y0, w, h);
            if (blocks[i] == null) { Plugin.log.LogWarning($"[PuzzleTerrainPatch] '{label}': could not read the terrain's ground map."); return 0; }
        }
        var neu = new Color32[texCount][];
        for (int i = 0; i < texCount; i++) neu[i] = (Color32[])blocks[i].Clone();

        var weights = new float[Mathf.Max(tl, 4 * texCount)];
        for (int y = 0; y < h; y++) {
            for (int x = 0; x < w; x++) {
                float u = ((x0 + x + 0.5f) / pxPerM + org.x - ox) / sizeX, v = ((y0 + y + 0.5f) / pzPerM + org.z - oz) / sizeZ;
                if (u < 0f || u > 1f || v < 0f || v > 1f) continue;
                float keep = Sample(0, u, v);
                if (keep >= 0.999f && !standalone) continue;
                int p = y * w + x;
                float total = 0f;
                for (int c = 0; c < weights.Length; c++) {
                    Color32 px = blocks[c / 4][p];
                    float old = standalone ? (c == baseLayer ? 1f : 0f) : ((c & 3) == 0 ? px.r : (c & 3) == 1 ? px.g : (c & 3) == 2 ? px.b : px.a) / 255f;
                    float painted = c < tl && c + 1 < layers && PlaneUsed(c + 1) ? Sample(c + 1, u, v) : 0f;
                    weights[c] = old * keep + painted;
                    total += weights[c];
                }
                if (total <= 0.0001f) continue;
                for (int c = 0; c < weights.Length; c++) {
                    int iv = (int)(weights[c] / total * 255f + 0.5f); byte b = (byte)(iv < 0 ? 0 : iv > 255 ? 255 : iv);
                    Color32 px = neu[c / 4][p];
                    switch (c & 3) { case 0: px.r = b; break; case 1: px.g = b; break; case 2: px.b = b; break; default: px.a = b; break; }
                    neu[c / 4][p] = px;
                }
            }
        }
        int written = 0;
        for (int i = 0; i < texCount; i++) {
            if (!standalone) savedGround.Add(new SavedGround { data = d, tex = i, x0 = x0, y0 = y0, w = w, h = h, pixels = blocks[i] });
            if (WriteBlock(d, i, x0, y0, w, h, neu[i])) written++;
        }
        if (!standalone) TerrainAudio.Forget(d);
        return written;
    }

    // the ground map as the export made it: straight into the terrain
    private int WriteBaked(Terrain t) {
        TerrainData d = t.terrainData;
        if (d.alphamapResolution != res) return PaintGround(t);
        int n = res * res, written = 0;
        int texCount = Mathf.Min(4, (d.alphamapLayers + 3) / 4);
        for (int i = 0; i < texCount; i++) {
            var px = new Color32[n];
            for (int k = 0; k < n; k++) { int o = i * n * 4 + k * 4; px[k] = new Color32(baked[o], baked[o + 1], baked[o + 2], baked[o + 3]); }
            if (WriteBlock(d, i, 0, 0, res, res, px)) written++;
        }
        return written;
    }

    // weight of one painted layer at (u, v) in 0..1, bilinear
    private float Sample(int layer, float u, float v) {
        // plain System maths on purpose: the Mathf calls cross into the game for every call, and this runs millions of times
        float fx = u * res - 0.5f, fy = v * res - 0.5f;
        int ix = (int)MathF.Floor(fx), iy = (int)MathF.Floor(fy);
        float tx = fx - ix, ty = fy - iy;
        float a = At(layer, ix, iy), b = At(layer, ix + 1, iy), c = At(layer, ix, iy + 1), d = At(layer, ix + 1, iy + 1);
        float top = a + (b - a) * tx, bottom = c + (d - c) * tx;
        return top + (bottom - top) * ty;
    }

    // Which painted layers have any paint at all (the others are skipped while painting)
    private bool[] usedPlanes;
    private bool PlaneUsed(int layer) {
        if (usedPlanes == null) {
            usedPlanes = new bool[planes.Length];
            for (int i = 0; i < planes.Length; i++) {
                byte[] plane = planes[i];
                if (plane == null) continue;
                for (int k = 0; k < plane.Length; k++) if (plane[k] != 0) { usedPlanes[i] = true; break; }
            }
        }
        return layer < usedPlanes.Length && usedPlanes[layer];
    }

    // The two strongest ground layers at a world position of this (standalone) area, as the footstep sounds want them
    public bool SampleLayers(float wx, float wz, out int first, out int second, out float firstShare, out float secondShare) {
        first = second = -1; firstShare = secondShare = 0f;
        float u = Mathf.Clamp01((wx - ox) / sizeX), v = Mathf.Clamp01((wz - oz) / sizeZ);
        float keep = planes != null ? Sample(0, u, v) : 1f;
        float total = 0f, best = -1f, next = -1f;
        for (int c = 0; c < 12; c++) {
            float w = (c == baseLayer ? keep : 0f) + (planes != null && c + 1 < layers ? Sample(c + 1, u, v) : 0f);
            total += w;
            if (w > best) { next = best; second = first; best = w; first = c; }
            else if (w > next) { next = w; second = c; }
        }
        if (total <= 0.0001f) return false;
        firstShare = best / total; secondShare = Mathf.Max(0f, next) / total;
        if (secondShare <= 0.0001f) second = first;
        return true;
    }

    private float At(int layer, int x, int y) {
        int last = res - 1;
        x = x < 0 ? 0 : x > last ? last : x; y = y < 0 ? 0 : y > last ? last : y;
        return planes[layer][y * res + x] / 255f;
    }

    private static Color32[] ReadBlock(Texture src, int x0, int y0, int w, int h) {
        if (src == null) return null;
        RenderTexture previous = RenderTexture.active;
        RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Texture2D tex = null;
        try {
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            tex.ReadPixels(new Rect(x0, y0, w, h), 0, 0);
            var px = tex.GetPixels32();
            var result = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++) result[i] = px[i];
            return result;
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleTerrainPatch] reading the ground map failed: {ex.GetType().Name}: {ex.Message}");
            return null;
        } finally {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            if (tex != null) UnityEngine.Object.Destroy(tex);
        }
    }

    private static bool WriteBlock(TerrainData d, int tex, int x0, int y0, int w, int h, Color32[] pixels) {
        RenderTexture previous = RenderTexture.active;
        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Texture2D src = null;
        try {
            src = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            // straight from memory (a Color32 is four bytes, R G B A, the layout of RGBA32); the element-by-element copy is the fallback
            bool raw = false;
            var pin = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);
            try { src.LoadRawTextureData(pin.AddrOfPinnedObject(), pixels.Length * 4); raw = true; }
            catch (Exception) { }
            finally { pin.Free(); }
            if (!raw) {
                var arr = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color32>(pixels.Length);
                for (int i = 0; i < pixels.Length; i++) arr[i] = pixels[i];
                src.SetPixels32(arr);
            }
            src.Apply(false);
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            d.CopyActiveRenderTextureToTexture(TerrainData.AlphamapTextureName, tex, new RectInt(0, 0, w, h), new Vector2Int(x0, y0), false);
            return true;
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleTerrainPatch] writing the ground map failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        } finally {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            if (src != null) UnityEngine.Object.Destroy(src);
        }
    }

    // ---- plants ----

    private int PlaceTrees(Terrain t) {
        TerrainData d = t.terrainData;
        Vector3 org = t.transform.position, size = d.size;
        var existing = d.treeInstances;
        var list = new List<TreeInstance>(existing == null ? 0 : existing.Length + plants.Count);
        if (existing != null)
            for (int i = 0; i < existing.Length; i++) {
                TreeInstance e = existing[i];
                float wx = org.x + e.position.x * size.x, wz = org.z + e.position.z * size.z;
                bool inside = wx >= ox && wx <= ox + sizeX && wz >= oz && wz <= oz + sizeZ;
                if (clearTrees && !standalone && inside) removedTrees.Add((d, e));
                else if (heightsEdited && inside && !standalone) {
                    movedTrees.Add((d, e));
                    e.position = new Vector3(e.position.x, Mathf.Clamp01(t.SampleHeight(new Vector3(wx, 0f, wz)) / size.y), e.position.z);
                    list.Add(e);
                } else list.Add(e);
            }
        int placed = 0, weeds = 0, protoCount = d.treePrototypes == null ? 0 : d.treePrototypes.Length;
        foreach (float[] p in plants) {
            float wx = ox + p[0] * sizeX, wz = oz + p[1] * sizeZ;
            if (wx < org.x || wx > org.x + size.x || wz < org.z || wz > org.z + size.z) continue;
            int proto = (int)p[5];
            float y = t.SampleHeight(new Vector3(wx, 0f, wz));
            if (proto == SeaweedProto) {
                seaweedSpots.Add(new SeaweedSpot { pos = new Vector3(wx, org.y + y, wz), width = p[2], height = p[3], yaw = p[4] * Mathf.Rad2Deg });
                weeds++;
                continue;
            }
            if (proto < 0 || proto >= protoCount) continue;
            var inst = new TreeInstance {
                position = new Vector3((wx - org.x) / size.x, Mathf.Clamp01(y / size.y), (wz - org.z) / size.z),
                widthScale = p[2], heightScale = p[3], rotation = p[4], prototypeIndex = proto,
                color = new Color32(255, 255, 255, 255), lightmapColor = new Color32(255, 255, 255, 255),
            };
            list.Add(inst);
            addedTrees.Add((d, inst));
            placed++;
        }
        if (placed == 0 && removedTrees.Count == 0 && movedTrees.Count == 0) return weeds;
        var arr = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<TreeInstance>(list.Count);
        for (int i = 0; i < list.Count; i++) arr[i] = list[i];
        d.SetTreeInstances(arr, true);
        RefreshCollider(d);
        return placed + weeds;
    }

    // The terrain's collider keeps its own copy of the trees' colliders: it has to be rebuilt after the trees changed
    internal static void RefreshCollider(TerrainData d) {
        try {
            foreach (Terrain t in Terrain.activeTerrains) {
                if (t == null || t.terrainData == null || t.terrainData.Pointer != d.Pointer) continue;
                TerrainCollider col = t.GetComponent<TerrainCollider>();
                if (col == null) continue;
                bool was = col.enabled;
                col.enabled = false;
                col.enabled = was;
                Physics.SyncTransforms();
            }
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleTerrainPatch] could not refresh the terrain collider: {ex.GetType().Name}: {ex.Message}");
        }
    }

    // ---- put it all back ----

    public void Restore() {
        if (standaloneTerrain != null) { TerrainAudio.Unregister(standaloneTerrain); standaloneTerrain = null; }
        if (standaloneObject != null) { UnityEngine.Object.Destroy(standaloneObject); standaloneObject = null; }
        if (standaloneData != null) { UnityEngine.Object.Destroy(standaloneData); standaloneData = null; }
        if (tintTextures != null) { foreach (Texture2D tt in tintTextures) if (tt != null) UnityEngine.Object.Destroy(tt); tintTextures = null; }
        foreach (SavedHeights s in savedHeights) if (s.data != null) WriteHeights(s.data, s.x0, s.y0, s.w, s.h, s.values);
        savedHeights.Clear();
        foreach (SavedGround s in savedGround) {
            if (s.data == null) continue;
            WriteBlock(s.data, s.tex, s.x0, s.y0, s.w, s.h, s.pixels);
            TerrainAudio.Forget(s.data);
        }
        savedGround.Clear();
        foreach (SavedWetness w in savedWetness) {
            try {
                if (w.terrain != null) {
                    var mpb = new MaterialPropertyBlock();
                    w.terrain.GetSplatMaterialPropertyBlock(mpb);
                    mpb.SetTexture("_StreamControl", w.original);
                    w.terrain.SetSplatMaterialPropertyBlock(mpb);
                }
            } catch (Exception) { }
            if (w.copy != null) UnityEngine.Object.Destroy(w.copy);
        }
        savedWetness.Clear();

        var datas = new Dictionary<IntPtr, TerrainData>();
        foreach (var a in addedTrees) if (a.data != null) datas[a.data.Pointer] = a.data;
        foreach (var r in removedTrees) if (r.data != null) datas[r.data.Pointer] = r.data;
        foreach (var r in movedTrees) if (r.data != null) datas[r.data.Pointer] = r.data;
        foreach (TerrainData d in datas.Values) {
            var now = d.treeInstances;
            var keep = new List<TreeInstance>();
            var mine = new List<TreeInstance>();
            foreach (var a in addedTrees) if (a.data != null && a.data.Pointer == d.Pointer) mine.Add(a.tree);
            if (now != null)
                for (int i = 0; i < now.Length; i++) {
                    TreeInstance n = now[i];
                    int back = movedTrees.FindIndex(m => m.data != null && m.data.Pointer == d.Pointer && m.tree.prototypeIndex == n.prototypeIndex && Mathf.Abs(m.tree.position.x - n.position.x) < 1e-5f && Mathf.Abs(m.tree.position.z - n.position.z) < 1e-5f);
                    if (back >= 0) { keep.Add(movedTrees[back].tree); movedTrees.RemoveAt(back); continue; }
                    int found = mine.FindIndex(m => m.prototypeIndex == n.prototypeIndex && Mathf.Abs(m.position.x - n.position.x) < 1e-5f && Mathf.Abs(m.position.z - n.position.z) < 1e-5f);
                    if (found >= 0) { mine.RemoveAt(found); continue; }
                    keep.Add(n);
                }
            foreach (var r in removedTrees) if (r.data != null && r.data.Pointer == d.Pointer) keep.Add(r.tree);
            var arr = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<TreeInstance>(keep.Count);
            for (int i = 0; i < keep.Count; i++) arr[i] = keep[i];
            d.SetTreeInstances(arr, true);
            RefreshCollider(d);
        }
        addedTrees.Clear();
        removedTrees.Clear();
        movedTrees.Clear();
        foreach (GameObject w in seaweed) if (w != null) UnityEngine.Object.Destroy(w);
        seaweed.Clear();
        seaweedSpots.Clear();
    }
}

// ---- footstep sounds ----
//
// The game picks the sound of the ground under a foot from the terrain's ground weights (AudioUtility.GetTerrainTexture), looking at
// the game's own terrain for that part of the world, and it keeps a copy of each terrain's ground weights. So:
//  * a standalone terrain is asked about instead of the game terrain under it, while the player is over it;
//  * the copy of a game terrain's weights is dropped after a patch repainted it, so the game reads them again.
internal static class TerrainAudio {
    private static readonly List<Terrain> standalone = new List<Terrain>();
    private static readonly Dictionary<IntPtr, PatchApplier> owners = new Dictionary<IntPtr, PatchApplier>();

    internal static void Register(Terrain t, PatchApplier owner) {
        if (t == null) return;
        if (!standalone.Contains(t)) standalone.Add(t);
        owners[t.Pointer] = owner;
    }
    internal static void Unregister(Terrain t) { standalone.Remove(t); if (t != null) owners.Remove(t.Pointer); }

    // the standalone terrain whose area (and height, roughly) the point is over
    internal static Terrain Under(Vector3 p) {
        for (int i = standalone.Count - 1; i >= 0; i--) {
            Terrain t = standalone[i];
            if (t == null || t.terrainData == null) { standalone.RemoveAt(i); continue; }
            Vector3 o = t.transform.position, s = t.terrainData.size;
            if (p.x >= o.x && p.x <= o.x + s.x && p.z >= o.z && p.z <= o.z + s.z && p.y >= o.y - 10f && p.y <= o.y + s.y + 10f) return t;
        }
        return null;
    }

    // Makes the game read a terrain's ground weights again (it keeps a copy per terrain data)
    internal static unsafe void Forget(TerrainData d) {
        try {
            if (d == null) return;
            IntPtr klass = IL2CPP.GetIl2CppClass("Assembly-CSharp.dll", "", "AudioUtility");
            IntPtr field = IL2CPP.il2cpp_class_get_field_from_name(klass, "s_alphaMapLookup");
            if (field == IntPtr.Zero) return;
            IntPtr dict = IntPtr.Zero;
            IL2CPP.il2cpp_field_static_get_value(field, &dict);
            if (dict == IntPtr.Zero) return;
            IntPtr remove = IL2CPP.il2cpp_class_get_method_from_name(IL2CPP.il2cpp_object_get_class(dict), "Remove", 1);
            if (remove == IntPtr.Zero) return;
            void** args = stackalloc void*[1];
            args[0] = (void*)d.Pointer;
            IntPtr exc = IntPtr.Zero;
            IL2CPP.il2cpp_runtime_invoke(remove, dict, args, ref exc);
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleTerrainPatch] could not refresh the footstep sounds: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static bool inHook, logged;

    [HarmonyPatch(typeof(AudioUtility), nameof(AudioUtility.GetTerrainTexture))]
    internal static class GroundPatch {
        // The game asks its own terrain about a spot that is really on ours, and its lookup throws (an uncaught error in native code crashes the game).
        // So answer for any spot on one of our terrains here and skip the game's lookup.
        private static bool Prefix(Terrain terrain, Vector3 testPos, ref int largestIndex, ref int secondLargestIndex, ref float largestProportion, ref float secondLargestProportion) {
            try {
                if (standalone.Count == 0) return true;
                Terrain mine = (terrain != null && owners.ContainsKey(terrain.Pointer)) ? terrain : Under(testPos);
                if (mine == null || !owners.TryGetValue(mine.Pointer, out PatchApplier owner)) return true;
                int a, b; float pa, pb;
                if (owner.SampleLayers(testPos.x, testPos.z, out a, out b, out pa, out pb)) {
                    largestIndex = a; secondLargestIndex = b; largestProportion = pa; secondLargestProportion = pb;
                } else { largestIndex = -1; secondLargestIndex = -1; largestProportion = 0f; secondLargestProportion = 0f; }
                return false;
            } catch (Exception) { return true; }
        }

        // never let the game's lookup throw into native code
        private static Exception Finalizer(Exception __exception, ref int largestIndex, ref int secondLargestIndex, ref float largestProportion, ref float secondLargestProportion) {
            if (__exception != null) { largestIndex = -1; secondLargestIndex = -1; largestProportion = 0f; secondLargestProportion = 0f; }
            return null;
        }

        private static void Postfix(Terrain terrain, Vector3 testPos, ref int largestIndex, ref int secondLargestIndex, ref float largestProportion, ref float secondLargestProportion) {
            if (inHook || standalone.Count == 0) return;
            try {
                Terrain mine = Under(testPos);
                if (mine == null || mine == terrain) return;
                inHook = true;
                if (!logged) { logged = true; Plugin.log.LogInfo("[PuzzleTerrainPatch] footsteps: using the standalone terrain's ground"); }
                int a, b; float pa, pb;
                if (owners.TryGetValue(mine.Pointer, out PatchApplier owner) && owner.SampleLayers(testPos.x, testPos.z, out a, out b, out pa, out pb)) {
                    largestIndex = a; secondLargestIndex = b; largestProportion = pa; secondLargestProportion = pb;
                }
            } catch (Exception) {
            } finally { inHook = false; }
        }
    }

    // The player's footsteps also look at the trees and bushes of "their" terrain: make it ours while the player is on it
    [HarmonyPatch(typeof(FootstepSound), nameof(FootstepSound.UpdateFootsteps))]
    internal static class PlayerPatch {
        private static void Prefix(FootstepSound __instance) {
            if (standalone.Count == 0) return;
            try {
                Terrain mine = Under(__instance.RootWorldPos);
                if (mine != null) __instance._cachedTerrain = mine;
            } catch (Exception) { }
        }
    }

    // The game works out how deep the water is under a swimmer from its own four terrains (PlayerGrease.bestTerrain), and a swimmer
    // can't move once that is deeper than about 5 m. Over a standalone terrain it would measure the sea floor far below it, so
    // swimming in the shallows of our island would be impossible. While the player floats over one of our terrains, measure that.
    // The game picks its best terrain again every physics step, so this is applied right after it does (and each step before it).
    private static Terrain SwimTerrain(PlayerCharacter pc) {
        if (standalone.Count == 0 || pc == null) return null;
        Collider ground = pc.ground != null ? pc.ground.groundCollider : null;
        if (ground == null || ground.name != "FloatFloorCollider") return null;      // only while floating on the game's water floor
        Vector3 p = pc.transform.position;
        Terrain mine = Under(p);
        if (mine != null && p.y < mine.transform.position.y + mine.SampleHeight(p) - 0.5f) return null;      // under its surface: leave it alone
        return mine;
    }

    private static bool swimSeen, swimFailed;
    private static void UseSwimTerrain(PlayerGrease grease, PlayerCharacter pc) {
        Terrain mine = SwimTerrain(pc);
        if (mine == null || grease.bestTerrain == mine) return;
        grease.bestTerrain = mine;
        if (!swimSeen) { swimSeen = true; Plugin.log.LogInfo("[PuzzleTerrainPatch] swim depth: measuring from the standalone terrain"); }
    }

    [HarmonyPatch(typeof(PlayerGrease), "RefreshBestTerrain")]
    internal static class SwimDepthPatch {
        private static void Postfix(PlayerGrease __instance) {
            if (standalone.Count == 0) return;
            try { UseSwimTerrain(__instance, __instance.playerCharacter); }
            catch (Exception ex) { if (!swimFailed) { swimFailed = true; Plugin.log.LogWarning($"[PuzzleTerrainPatch] swim depth hook failed: {ex.GetType().Name}: {ex.Message}"); } }
        }
    }

    // Back to the game's own terrain once the player leaves ours
    [HarmonyPatch(typeof(PlayerGround), "FixedUpdate")]
    internal static class SwimDepthResetPatch {
        private static void Prefix(PlayerGround __instance) {
            if (standalone.Count == 0) return;
            try {
                PlayerCharacter pc = __instance.playerCharacter;
                PlayerGrease grease = pc != null ? pc.grease : null;
                if (grease == null) return;
                Terrain best = grease.bestTerrain;
                if (best == null || !owners.ContainsKey(best.Pointer)) return;
                if (SwimTerrain(pc) == null) grease.RefreshBestTerrain();
            } catch (Exception ex) { if (!swimFailed) { swimFailed = true; Plugin.log.LogWarning($"[PuzzleTerrainPatch] swim depth hook failed: {ex.GetType().Name}: {ex.Message}"); } }
        }
    }
}

} // namespace BigPuzzleSDK
