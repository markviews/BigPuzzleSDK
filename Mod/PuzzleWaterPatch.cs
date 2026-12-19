using System;
using System.Collections.Generic;
using UnityEngine;
using WaveHarmonic.Crest;

namespace BigPuzzleSDK {

// Runtime (mod) version of PuzzleWaterPatch: copies the game's river level quads into a pond outline or a river line,
// and colours them with a copy of the game's river albedo input. Built locally on each PC.
public class PuzzleWaterPatch : MonoBehaviour {
    public PuzzleWaterPatch(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector; the names must match the Unity-side fields
    internal int waterType;          // 0 = Pond, 1 = River
    internal float width;
    internal bool tintWater;
    internal Color tint;

    private const string LevelTemplate = "Ocean/RiverChunks/Intro - Crest stuff/Wetland waterlevel (2)";
    private const string AlbedoTemplate = "Ocean/Input Override Set/Crest-RiverAlbedo";
    private GameObject albedo;
    private Material material;
    private Texture2D tintTexture;
    private readonly List<GameObject> steps = new List<GameObject>();
    private bool built;
    private float nextTry;
    private int tries;
    private const int MaxTries = 30;

    private void Update() {
        if (built || Time.unscaledTime < nextTry) return;
        nextTry = Time.unscaledTime + 1f;
        tries++;
        try {
            GameObject lt = GameObject.Find(LevelTemplate);
            GameObject at = tintWater ? GameObject.Find(AlbedoTemplate) : null;
            if (lt == null || (tintWater && at == null)) {
                if (tries >= MaxTries) { built = true; Plugin.log.LogWarning($"[PuzzleWaterPatch] '{name}': the game's river objects were not found."); }
                return;
            }
            built = true;
            Build(lt, at);
        } catch (Exception ex) {
            built = true;
            Plugin.log.LogWarning($"[PuzzleWaterPatch] '{name}' failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private List<Vector3> Points() {
        var l = new List<Vector3>();
        for (int i = 0; i < transform.childCount; i++) l.Add(transform.GetChild(i).position);
        return l;
    }

    private void Build(GameObject levelTemplate, GameObject albedoTemplate) {
        List<Vector3> pts = Points();
        Func<float, float, float> inside;     // metres inside the water's edge at a spot (negative = outside); used for the colour
        float x0, x1, z0, z1;
        string what;

        if (waterType == 1) {
            if (pts.Count < 2) { Plugin.log.LogWarning($"[PuzzleWaterPatch] '{name}': a river needs at least two child objects as its points."); return; }
            BuildRiver(levelTemplate, pts);
            float half = width * 0.5f;
            inside = (x, z) => half - DistToLine(pts, x, z);
            Bounds(pts, out x0, out x1, out z0, out z1);
            x0 -= half; x1 += half; z0 -= half; z1 += half;
            what = $"river, {pts.Count} points, {width} m wide";
        } else if (pts.Count >= 3) {
            BuildPolygon(levelTemplate, pts);
            inside = (x, z) => InsidePolygon(pts, x, z) ? DistToRing(pts, x, z) : -DistToRing(pts, x, z);
            Bounds(pts, out x0, out x1, out z0, out z1);
            what = $"pond, {pts.Count} points";
        } else {
            Plugin.log.LogWarning($"[PuzzleWaterPatch] '{name}': a pond needs at least three child objects as its outline, so no water is drawn.");
            return;
        }

        if (albedoTemplate != null) BuildTint(albedoTemplate, inside, x0, x1, z0, z1);
        Plugin.log.LogInfo($"[PuzzleWaterPatch] '{name}': {what}, height {transform.position.y:0.##}{(tintWater ? ", tinted" : "")}.");
    }

    private int Layers(float soft, float top, int max) {
        return soft < 0.5f ? 1 : Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(top) / 0.25f), 1, max);
    }

    private void BuildRiver(GameObject levelTemplate, List<Vector3> pts) {
        for (int i = 0; i + 1 < pts.Count; i++) {
            Vector3 a = pts[i], b = pts[i + 1];
            Vector3 flat = new Vector3(b.x - a.x, 0f, b.z - a.z);
            float len = flat.magnitude;
            if (len < 0.1f) continue;
            float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            // a little longer than the stretch, so bends and joins leave no gaps
            steps.Add(Place(levelTemplate, "WaterRiver (" + name + ") " + i, width, len + width * 0.5f, yaw, (a + b) * 0.5f));
        }
    }

    // Fills the outline with as few rectangles as possible
    private void BuildPolygon(GameObject levelTemplate, List<Vector3> pts) {
        float x0, x1, z0, z1;
        Bounds(pts, out x0, out x1, out z0, out z1);
        float cell = Mathf.Max(1f, Mathf.Max(x1 - x0, z1 - z0) / 64f);
        int nx = Mathf.CeilToInt((x1 - x0) / cell), nz = Mathf.CeilToInt((z1 - z0) / cell);
        float top = transform.position.y;
        const float soft = 0f;
        int layers = Layers(soft, top, 8);
        var depth = new float[nx * nz];
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++) {
                float x = x0 + (i + 0.5f) * cell, z = z0 + (j + 0.5f) * cell;
                depth[j * nx + i] = InsidePolygon(pts, x, z) ? DistToRing(pts, x, z) : -1f;
            }
        int count = 0;
        for (int k = 1; k <= layers; k++) {
            float inset = soft * (k - 1) / layers;
            float y = top * k / layers;
            var open = new Dictionary<long, int[]>();
            var done = new List<int[]>();
            for (int j = 0; j < nz; j++) {
                var seen = new HashSet<long>();
                int i = 0;
                while (i < nx) {
                    if (depth[j * nx + i] < inset || depth[j * nx + i] < 0f) { i++; continue; }
                    int s = i;
                    while (i < nx && depth[j * nx + i] >= inset && depth[j * nx + i] >= 0f) i++;
                    long key = ((long)s << 20) | (long)(i - 1);
                    seen.Add(key);
                    int[] r;
                    if (open.TryGetValue(key, out r) && r[3] == j - 1) r[3] = j;
                    else open[key] = new[] { s, i - 1, j, j };
                }
                var drop = new List<long>();
                foreach (var kv in open) if (!seen.Contains(kv.Key)) drop.Add(kv.Key);
                foreach (long key in drop) { done.Add(open[key]); open.Remove(key); }
            }
            foreach (var kv in open) done.Add(kv.Value);
            foreach (int[] r in done) {
                float w = (r[1] - r[0] + 1) * cell, l = (r[3] - r[2] + 1) * cell;
                float cx = x0 + (r[0] + r[1] + 1) * 0.5f * cell, cz = z0 + (r[2] + r[3] + 1) * 0.5f * cell;
                // a hair bigger, so neighbouring quads leave no seam
                steps.Add(Place(levelTemplate, "WaterPond (" + name + ") " + k + "." + (count++), w + 0.06f, l + 0.06f, 0f, new Vector3(cx, y, cz)));
            }
        }
    }


    // The colour is painted into one texture over the water's shape (full inside, fading out over 2 m past the edge) on one quad
    private void BuildTint(GameObject albedoTemplate, Func<float, float, float> inside, float x0, float x1, float z0, float z1) {
        const float fade = 2f;
        x0 -= fade + 1f; z0 -= fade + 1f; x1 += fade + 1f; z1 += fade + 1f;
        float size = Mathf.Max(x1 - x0, z1 - z0);
        float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
        int res = Mathf.Clamp(Mathf.CeilToInt(size / 0.75f), 32, 512);
        var px = new Color32[res * res];
        for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++) {
                float wx = cx - size * 0.5f + (i + 0.5f) / res * size, wz = cz - size * 0.5f + (j + 0.5f) / res * size;
                float amt = Mathf.Clamp01(1f + inside(wx, wz) / fade) * tint.a;
                px[j * res + i] = new Color32((byte)(tint.r * amt * 255f), (byte)(tint.g * amt * 255f), (byte)(tint.b * amt * 255f), (byte)(amt * 255f));
            }
        tintTexture = new Texture2D(res, res, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "WaterTint" };
        tintTexture.SetPixels32(px);
        tintTexture.Apply(false, false);
        albedo = Place(albedoTemplate, "WaterTint (" + name + ")", size, size, 0f, new Vector3(cx, 0f, cz), g => {
            MeshRenderer r = g.GetComponent<MeshRenderer>();
            if (r == null) return;
            material = new Material(r.sharedMaterial);
            material.SetColor("_Crest_Color", Color.white);
            material.SetTexture("_Crest_Texture", tintTexture);
            r.sharedMaterial = material;
        });
    }


    private static void Bounds(List<Vector3> pts, out float x0, out float x1, out float z0, out float z1) {
        x0 = z0 = float.MaxValue; x1 = z1 = float.MinValue;
        foreach (Vector3 p in pts) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); }
    }

    private static float DistToSegment(Vector3 a, Vector3 b, float x, float z) {
        float dx = b.x - a.x, dz = b.z - a.z, l2 = dx * dx + dz * dz;
        float t = l2 > 1e-6f ? Mathf.Clamp01(((x - a.x) * dx + (z - a.z) * dz) / l2) : 0f;
        float px = a.x + dx * t - x, pz = a.z + dz * t - z;
        return Mathf.Sqrt(px * px + pz * pz);
    }

    private static float DistToLine(List<Vector3> pts, float x, float z) {
        float d = float.MaxValue;
        for (int i = 0; i + 1 < pts.Count; i++) d = Mathf.Min(d, DistToSegment(pts[i], pts[i + 1], x, z));
        return d;
    }

    private static float DistToRing(List<Vector3> pts, float x, float z) {
        float d = DistToLine(pts, x, z);
        return Mathf.Min(d, DistToSegment(pts[pts.Count - 1], pts[0], x, z));
    }

    private static bool InsidePolygon(List<Vector3> pts, float x, float z) {
        bool inside = false;
        for (int i = 0, j = pts.Count - 1; i < pts.Count; j = i++) {
            Vector3 a = pts[i], b = pts[j];
            if ((a.z > z) != (b.z > z) && x < (b.x - a.x) * (z - a.z) / (b.z - a.z) + a.x) inside = !inside;
        }
        return inside;
    }

    // A copy of a game quad (made inactive first, so nothing in it starts before it's placed)
    internal static GameObject Place(GameObject template, string copyName, float w, float l, float yaw, Vector3 position, Action<GameObject> prepare = null) {
        var holder = new GameObject("WaterPatchHolder");
        holder.SetActive(false);
        holder.transform.SetParent(template.transform.parent, false);
        GameObject copy = UnityEngine.Object.Instantiate(template, holder.transform);
        copy.name = copyName;
        copy.transform.SetParent(null, false);
        copy.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, yaw, 0f));
        copy.transform.localScale = new Vector3(w, l, 1f);
        if (prepare != null) prepare(copy);      // while it is still inactive: the game's scripts read their material and texture when they start
        copy.SetActive(true);
        UnityEngine.Object.Destroy(holder);
        return copy;
    }

    private void OnDestroy() {
        try {
            if (albedo != null) UnityEngine.Object.Destroy(albedo);
            if (material != null) UnityEngine.Object.Destroy(material);
            if (tintTexture != null) UnityEngine.Object.Destroy(tintTexture);
            foreach (GameObject g in steps) if (g != null) UnityEngine.Object.Destroy(g);
        } catch (Exception) { }
    }
}

}
