using System;
using System.Collections.Generic;
using HarmonyLib;
using Mirror;
using UnityEngine;
using WaveHarmonic.Crest;
using WaveHarmonic.Crest.Splines;

namespace BigPuzzleSDK {

// Runtime (mod) version of PuzzleWaterWaves: copies the game's rolling-wave object (Ocean/BeachSplines/RollingWaves)
// and runs it along this object's child points. Built locally on each PC.
public class PuzzleWaterWaves : MonoBehaviour {
    public PuzzleWaterWaves(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector; the names must match the Unity-side fields
    internal float waveDistance = 70f;      // metres from the line (the game's own waves reach 70)
    internal bool reverse;
    internal float waveStrength = 0.5f;     // 1 = the game's full strength, which folds over on small islands
    internal float pushDistance;            // 0 = the game's own push is left alone
    internal float noPushDistance = 5f;
    internal float tintWidth = 25f;         // shallow-water tint out from the line, in metres (0 = none)
    internal Color tintColor = new Color(0.1f, 0.65f, 0.6f, 0.6f);
    internal float foamWidth;               // foam out from the line, in metres (0 = none)

    private const string TemplatePath = "Ocean/BeachSplines/RollingWaves";
    private GameObject holder, copy, tintQuad;
    private Material tintMaterial;
    private Texture2D tintTexture;
    private GameObject foam;
    private TextureLodInputData foamData;
    private Texture2D foamTexture;
    private bool built;
    private float nextTry;
    private int tries;
    private const int MaxTries = 30;

    private void Update() {
        if (pushDistance > 0f) {
            if (!listed) { listed = true; Active.Add(this); }
            UpdatePush();
        }
        if (foam != null && WaterRenderer.Instance != null)      // comes and goes a little, like the sea
            PuzzleWaterFoam.SetAmount(foamData, 1.2f + 0.3f * Mathf.Sin(Time.time * 0.8f));
        if (built || Time.unscaledTime < nextTry) return;
        if (waveDistance <= 0f && tintWidth <= 0f && foamWidth <= 0f) { built = true; return; }      // 0: no waves, only the push
        nextTry = Time.unscaledTime + 1f;
        tries++;
        try {
            GameObject template = waveDistance > 0f ? GameObject.Find(TemplatePath) : null;
            if (waveDistance > 0f && template == null) {
                if (tries >= MaxTries) { built = true; Plugin.log.LogWarning($"[PuzzleWaterWaves] '{name}': the game's wave object ({TemplatePath}) was not found."); }
                return;
            }
            built = true;
            if (template != null) Build(template);
            BuildShore();
            BuildFoam();
        } catch (Exception ex) {
            built = true;
            Plugin.log.LogWarning($"[PuzzleWaterWaves] '{name}' failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    const float VanillaRadius = 0.49f;      // the game's own points use about half the spline radius; full radius folds the waves on tight lines

    // Rounds the corners (Chaikin): sharp corners make the waves of the two segments cross and fold
    private static List<Vector3> Smooth(List<Vector3> pts, int rounds) {
        for (int r = 0; r < rounds && pts.Count > 2; r++) {
            var o = new List<Vector3> { pts[0] };
            for (int i = 0; i < pts.Count - 1; i++) {
                o.Add(Vector3.Lerp(pts[i], pts[i + 1], 0.25f));
                o.Add(Vector3.Lerp(pts[i], pts[i + 1], 0.75f));
            }
            o.Add(pts[pts.Count - 1]);
            pts = o;
        }
        return pts;
    }

    // The line the waves run along: this object's children (the waves are on its right, reverse flips that), corners rounded
    private List<Vector3> LinePoints() {
        var points = new List<Vector3>();
        for (int i = 0; i < transform.childCount; i++) points.Add(transform.GetChild(i).position);
        if (reverse) points.Reverse();
        return Smooth(points, 3);
    }

    private const string AlbedoTemplate = "Ocean/Input Override Set/Crest-RiverAlbedo";

    // Shallow-water tint on the sea side of the line: a mask texture fed to a copy of the game's river colour input.
    private void BuildShore() {
        List<Vector3> line = LinePoints();
        if (line.Count < 2 || tintWidth <= 0f) return;
        GameObject albedoT = GameObject.Find(AlbedoTemplate);
        float reach = tintWidth + 4f;
        float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
        foreach (Vector3 p in line) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); }
        x0 -= reach; z0 -= reach; x1 += reach; z1 += reach;
        float size = Mathf.Max(x1 - x0, z1 - z0);
        float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
        int res = Mathf.Clamp(Mathf.CeilToInt(size / 0.75f), 64, 512);
        var tint = new Color32[res * res];
        for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++) {
                float wx = cx - size * 0.5f + (i + 0.5f) / res * size, wz = cz - size * 0.5f + (j + 0.5f) / res * size;
                float d = float.MaxValue; bool sea = false;
                for (int k = 0; k < line.Count - 1; k++) {
                    Vector3 a = line[k], b = line[k + 1];
                    float dx = b.x - a.x, dz = b.z - a.z, l2 = dx * dx + dz * dz;
                    float t = l2 > 1e-6f ? Mathf.Clamp01(((wx - a.x) * dx + (wz - a.z) * dz) / l2) : 0f;
                    float px = a.x + dx * t - wx, pz = a.z + dz * t - wz, dd = Mathf.Sqrt(px * px + pz * pz);
                    if (dd < d) { d = dd; sea = (wx - a.x) * dz - (wz - a.z) * dx > 0f; }
                }
                float ta = 0f;
                if (sea) {
                    float u = Mathf.Clamp01(1f - d / tintWidth); ta = u * u * (3f - 2f * u);
                }
                float amt = ta * tintColor.a;
                tint[j * res + i] = new Color32((byte)(tintColor.r * amt * 255f), (byte)(tintColor.g * amt * 255f), (byte)(tintColor.b * amt * 255f), (byte)(amt * 255f));
            }
        Vector3 centre = new Vector3(cx, 0f, cz);
        if (albedoT != null) {
            tintTexture = MakeMask(tint, res, "ShoreTint");
            tintQuad = PuzzleWaterPatch.Place(albedoT, "ShoreTint (" + name + ")", size, size, 0f, centre, g => {
                MeshRenderer r = g.GetComponent<MeshRenderer>();
                if (r == null) return;
                tintMaterial = new Material(r.sharedMaterial);
                tintMaterial.SetColor("_Crest_Color", Color.white);
                tintMaterial.SetTexture("_Crest_Texture", tintTexture);
                r.sharedMaterial = tintMaterial;
            });
        }
        Plugin.log.LogInfo($"[PuzzleWaterWaves] '{name}': shore look {size:0}x{size:0} m, tint {(albedoT != null ? tintWidth + " m" : "off")}.");
    }

    // Foam on the sea side of the line, thickest at the line, painted into the game's own foam like Water Foam's
    private void BuildFoam() {
        if (foamWidth <= 0f) return;
        List<Vector3> line = LinePoints();
        if (line.Count < 2) return;
        GameObject template = GameObject.Find(PuzzleWaterFoam.TemplatePath);
        if (template == null) { Plugin.log.LogWarning($"[PuzzleWaterWaves] '{name}': the game's foam object ({PuzzleWaterFoam.TemplatePath}) was not found."); return; }
        float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
        foreach (Vector3 p in line) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); }
        float size = Mathf.Max(x1 - x0, z1 - z0) + (foamWidth + 1f) * 2f;
        float left = (x0 + x1 - size) * 0.5f, bottom = (z0 + z1 - size) * 0.5f;
        int res = Mathf.Clamp((int)(size / 0.15f), 64, 1024);
        float cell = size / res;

        // Each pixel's distance to the line, below 0 on the land side. Only the pixels near each stretch are looked at
        var near = new float[res * res];
        for (int i = 0; i < near.Length; i++) near[i] = float.MaxValue;
        for (int k = 0; k < line.Count - 1; k++) {
            Vector3 a = line[k], b = line[k + 1];
            float dx = b.x - a.x, dz = b.z - a.z, l2 = dx * dx + dz * dz;
            if (l2 < 1e-6f) continue;
            int i0 = Math.Max(0, (int)((Math.Min(a.x, b.x) - foamWidth - left) / cell)), i1 = Math.Min(res - 1, (int)((Math.Max(a.x, b.x) + foamWidth - left) / cell));
            int j0 = Math.Max(0, (int)((Math.Min(a.z, b.z) - foamWidth - bottom) / cell)), j1 = Math.Min(res - 1, (int)((Math.Max(a.z, b.z) + foamWidth - bottom) / cell));
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++) {
                    float wx = left + (i + 0.5f) * cell, wz = bottom + (j + 0.5f) * cell;
                    float t = Math.Max(0f, Math.Min(1f, ((wx - a.x) * dx + (wz - a.z) * dz) / l2));
                    float px = a.x + dx * t - wx, pz = a.z + dz * t - wz, d = (float)Math.Sqrt(px * px + pz * pz);
                    if (d < Math.Abs(near[j * res + i])) near[j * res + i] = (wx - a.x) * dz - (wz - a.z) * dx > 0f ? d : -d;
                }
        }

        Vector3 first = Flat(line[0]), last = Flat(line[line.Count - 1]);
        bool closed = (last - first).magnitude < 2f;        // all the way round an island: no ends to fade
        var pixels = new Color32[res * res];
        for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++) {
                float d = near[j * res + i];
                if (d < -1f || d >= foamWidth) continue;
                float wx = left + (i + 0.5f) * cell, wz = bottom + (j + 0.5f) * cell;
                float noise = Mathf.PerlinNoise(wx * 0.45f + 500f, wz * 0.45f + 500f) * 0.4f + Mathf.PerlinNoise(wx * 1.7f + 900f, wz * 1.7f + 900f) * 0.35f + Mathf.PerlinNoise(wx * 4f + 700f, wz * 4f + 700f) * 0.25f;
                float amount = Mathf.Clamp01(noise * 2.6f - 0.6f) * (d < 0f ? 1f + d : 1f - d / foamWidth);
                if (!closed) {
                    var p = new Vector3(wx, 0f, wz);
                    amount *= Mathf.Clamp01(Mathf.Min((p - first).magnitude, (p - last).magnitude) / 5f);
                }
                byte v = (byte)(255f * amount);
                pixels[j * res + i] = new Color32(v, v, v, v);
            }
        foamTexture = MakeMask(pixels, res, "ShoreFoam", true);
        foam = PuzzleWaterFoam.PlaceFoam(template, "ShoreFoam (" + name + ")", foamTexture, new Vector3(left + size * 0.5f, 0f, bottom + size * 0.5f), size);
        foamData = PuzzleWaterFoam.DataOf(foam);
        Plugin.log.LogInfo($"[PuzzleWaterWaves] '{name}': foam {foamWidth} m wide, {res}x{res}{(closed ? ", closed" : "")}.");
    }

    private static Texture2D MakeMask(Color32[] px, int res, string label, bool linear = false) {
        var t = new Texture2D(res, res, TextureFormat.RGBA32, false, linear) { wrapMode = TextureWrapMode.Clamp, name = label };
        t.SetPixels32(px);
        t.Apply(false, false);
        return t;
    }

    private void Build(GameObject template) {
        List<Vector3> points = LinePoints();
        if (points.Count < 2) {
            Plugin.log.LogWarning($"[PuzzleWaterWaves] '{name}' needs at least 2 child points (the line the waves follow), found {points.Count}.");
            return;
        }

        // Made inactive under a holder, so none of the copy's scripts start until the new points are in
        holder = new GameObject("WavesHolder");
        holder.SetActive(false);
        holder.transform.SetParent(template.transform.parent, false);
        copy = UnityEngine.Object.Instantiate(template, holder.transform);
        copy.name = "Waves (" + name + ")";
        for (int i = copy.transform.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(copy.transform.GetChild(i).gameObject);

        var gerstner = copy.GetComponent<ShapeGerstner>();
        if (gerstner != null) gerstner.Weight = waveStrength;
        Spline baseSpline = copy.GetComponent<Spline>();
        float baseRadius = baseSpline != null && baseSpline.Radius > 0.1f ? baseSpline.Radius : 70f;
        for (int i = 0; i < points.Count; i++) {
            var go = new GameObject("SplinePoint");
            go.transform.SetParent(copy.transform, false);
            go.transform.position = new Vector3(points[i].x, 0f, points[i].z);   // the sea is at height 0
            SplinePoint sp = go.AddComponent<SplinePoint>();
            sp.RadiusMultiplier = VanillaRadius * waveDistance / baseRadius;
        }

        copy.transform.SetParent(template.transform.parent, true);
        holder.SetActive(true);
        Plugin.log.LogInfo($"[PuzzleWaterWaves] '{name}': {points.Count} points, wave distance {waveDistance} m, copy of {TemplatePath}.");
    }

    // Within pushDistance of the line of points (on the flat) the game's ocean push is changed for the local player
    private void UpdatePush() {
        try {
            NetworkIdentity player = NetworkClient.localPlayer;
            if (player == null || transform.childCount < 2) return;
            Vector3 feet = player.transform.position;
            float best = Nearest(feet, out Vector3 nearest);
            if (best > pushDistance) { OceanPushControl.Release(this); return; }
            if (OceanPushControl.Taken(this)) return;
            Vector3 target = new Vector3(nearest.x, feet.y, nearest.z);
            OceanPushControl.Apply(this, best < noPushDistance, target);
        } catch (Exception ex) {
            if (!pushWarned) { pushWarned = true; Plugin.log.LogWarning($"[PuzzleWaterWaves] '{name}' could not change the push: {ex.GetType().Name}: {ex.Message}"); }
        }
    }

    private float Nearest(Vector3 p, out Vector3 nearest) {
        nearest = default;
        float best = float.MaxValue;
        if (transform.childCount < 2) return best;
        Vector3 previous = Flat(transform.GetChild(0).position);
        for (int i = 1; i < transform.childCount; i++) {
            Vector3 q = Flat(transform.GetChild(i).position);
            Vector3 ab = q - previous;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(Flat(p) - previous, ab) / ab.sqrMagnitude) : 0f;
            Vector3 c = previous + ab * t;
            float d = (Flat(p) - c).magnitude;
            if (d < best) { best = d; nearest = c; }
            previous = q;
        }
        return best;
    }

    // The swim limit: between No Push Distance and Push Distance from the line a swimmer may only move towards it (1 = limited, with
    // the direction); within No Push Distance they swim freely (2); further out, or with Push Distance 0, the game's own rules (0)
    internal int SwimZone(Vector3 p, out Vector3 towardShore) {
        towardShore = default;
        if (pushDistance <= 0f) return 0;
        float d = Nearest(p, out Vector3 nearest);
        if (d > pushDistance) return 0;
        if (d <= noPushDistance) return 2;
        Vector3 v = nearest - Flat(p);
        if (v.sqrMagnitude < 0.0001f) return 2;
        towardShore = v.normalized;
        return 1;
    }

    internal static readonly List<PuzzleWaterWaves> Active = new List<PuzzleWaterWaves>();
    private bool listed;

    private static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }
    private bool pushWarned;

    private void OnDestroy() {
        Active.Remove(this);
        OceanPushControl.Release(this);
        try {
            if (copy != null) UnityEngine.Object.Destroy(copy);
            if (holder != null) UnityEngine.Object.Destroy(holder);
            if (foam != null) UnityEngine.Object.Destroy(foam);
            if (foamTexture != null) UnityEngine.Object.Destroy(foamTexture);
            if (tintQuad != null) UnityEngine.Object.Destroy(tintQuad);
            if (tintMaterial != null) UnityEngine.Object.Destroy(tintMaterial);
            if (tintTexture != null) UnityEngine.Object.Destroy(tintTexture);
        } catch (Exception) { }
    }
}


// In deep water a swimmer can only move uphill along the sea floor (PlayerGround.GetSlopedMoveForce). Over a Water Waves zone
// the water is reported deep and the floor rising towards the line, so they can only move towards it; next to the line it is
// reported shallow, so they swim freely.
internal static class SwimPush {
    // 0 = the game's own rules here, 1 = may only move towards the line (toward), 2 = swims freely
    private static int Zone(PlayerCharacter pc, Vector3 p, out Vector3 toward) {
        toward = default;
        if (PuzzleWaterWaves.Active.Count == 0 || pc == null) return 0;
        Collider ground = pc.ground != null ? pc.ground.groundCollider : null;
        if (ground == null || ground.name != "FloatFloorCollider") return 0;      // only while floating on the game's water floor
        int found = 0;
        foreach (PuzzleWaterWaves w in PuzzleWaterWaves.Active) {
            if (w == null) continue;
            int z = w.SwimZone(p, out Vector3 t);
            if (z == 2) return 2;
            if (z == 1 && found == 0) { found = 1; toward = t; }
        }
        return found;
    }

    private static bool failed;
    private static void Fail(Exception ex) {
        if (!failed) { failed = true; Plugin.log.LogWarning($"[PuzzleWaterWaves] swim push hook failed: {ex.GetType().Name}: {ex.Message}"); }
    }

    // the sea floor tilts down away from the line, so "uphill" is towards it
    [HarmonyPatch(typeof(PlayerGrease), nameof(PlayerGrease.TerrainNormal))]
    internal static class NormalPatch {
        private static void Postfix(PlayerGrease __instance, Vector3 worldPos, ref Vector3 __result) {
            if (PuzzleWaterWaves.Active.Count == 0) return;
            try {
                if (Zone(__instance.playerCharacter, worldPos, out Vector3 toward) == 1)
                    __result = new Vector3(-toward.x * 0.5f, 1f, -toward.z * 0.5f).normalized;
            } catch (Exception ex) { Fail(ex); }
        }
    }

    [HarmonyPatch(typeof(PlayerGround), "FixedUpdate")]
    internal static class DepthPatch {
        private static void Postfix(PlayerGround __instance) {
            if (PuzzleWaterWaves.Active.Count == 0) return;
            try {
                PlayerCharacter pc = __instance.playerCharacter;
                if (pc == null) return;
                int z = Zone(pc, pc.transform.position, out Vector3 _);
                if (z == 1) __instance.distanceToTerrain = -50f;          // deep: only towards the line
                else if (z == 2) __instance.distanceToTerrain = -1f;      // shallow: free
            } catch (Exception ex) { Fail(ex); }
        }
    }
}

}
