// Scene view overlay for the ocean push. Editor only.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BigPuzzleSDK {

[InitializeOnLoad]
internal static class OceanPushPreview {
    // The game's push comes from Ocean/FloatFloorCollider (2500 x 2500 m, top at y = -0.8), only where the ground is below it.
    // Ground is the reference map's terrain only.
    private const float FloorHalf = 1250f, FloorTop = -0.8f, Cell = 4f;
    private static readonly Vector3 VanillaMagnet = new Vector3(50f, 0f, -350f);
    private const string ShowPref = "BigPuzzleSDK.ShowVanillaOceanPush";

    private static float[] ground;            // height per cell (float.NaN where the terrain has nothing), row = z
    private static int groundSize, groundRoot, groundVersion;

    static OceanPushPreview() { SceneView.duringSceneGui += OnScene; }

    [MenuItem("Tools/Big Puzzle SDK/Show Vanilla Ocean Push")]
    private static void Toggle() { EditorPrefs.SetBool(ShowPref, !EditorPrefs.GetBool(ShowPref, false)); SceneView.RepaintAll(); }

    [MenuItem("Tools/Big Puzzle SDK/Show Vanilla Ocean Push", true)]
    private static bool ToggleCheck() { Menu.SetChecked("Tools/Big Puzzle SDK/Show Vanilla Ocean Push", EditorPrefs.GetBool(ShowPref, false)); return true; }


    private static bool BuildGround() {
        GameObject root = BigWalkMapImporter.MapRootOrNull();
        if (root == null) { ground = null; return false; }
        var meshes = new List<KeyValuePair<Mesh, Matrix4x4>>();
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith(BigWalkMapImporter.MeshPrefix) && mf.sharedMesh.vertexCount > 100000)
                meshes.Add(new KeyValuePair<Mesh, Matrix4x4>(mf.sharedMesh, mf.transform.localToWorldMatrix));
        int version = 0;
        foreach (var m in meshes) version += m.Key.vertexCount;
        if (ground != null && groundRoot == root.GetInstanceID() && groundVersion == version) return true;
        if (meshes.Count == 0) { ground = null; return false; }

        groundSize = Mathf.CeilToInt(FloorHalf * 2f / Cell);
        var sum = new float[groundSize * groundSize];
        var count = new int[groundSize * groundSize];
        foreach (var m in meshes) {
            Vector3[] v = m.Key.vertices;
            for (int i = 0; i < v.Length; i++) {
                Vector3 w = m.Value.MultiplyPoint3x4(v[i]);
                int x = Mathf.FloorToInt((w.x + FloorHalf) / Cell), z = Mathf.FloorToInt((w.z + FloorHalf) / Cell);
                if (x < 0 || z < 0 || x >= groundSize || z >= groundSize) continue;
                sum[z * groundSize + x] += w.y; count[z * groundSize + x]++;
            }
        }
        ground = new float[sum.Length];
        for (int i = 0; i < sum.Length; i++) ground[i] = count[i] > 0 ? sum[i] / count[i] : float.NaN;
        groundRoot = root.GetInstanceID(); groundVersion = version;
        return true;
    }

    private static bool VanillaPushes(float x, float z) {
        if (Mathf.Abs(x) > FloorHalf || Mathf.Abs(z) > FloorHalf) return false;
        foreach (Terrain t in Terrain.activeTerrains) {      // your own land (a Terrain Patch) is dry ground: nothing pushes on it
            Vector3 o = t.GetPosition(), size = t.terrainData.size;
            if (x < o.x || z < o.z || x > o.x + size.x || z > o.z + size.z) continue;
            if (o.y + t.SampleHeight(new Vector3(x, 0f, z)) > FloorTop) return false;
        }
        if (ground == null) return true;       // no map: unknown, so shown as pushing
        float h = ground[Mathf.Clamp(Mathf.FloorToInt((z + FloorHalf) / Cell), 0, groundSize - 1) * groundSize + Mathf.Clamp(Mathf.FloorToInt((x + FloorHalf) / Cell), 0, groundSize - 1)];
        return float.IsNaN(h) || h < FloorTop;       // no terrain at all there: open sea
    }


    private sealed class Zone {
        public PuzzleWaterWaves shore;
        public List<Vector3> line;
        public float distance;
        public float buffer;                   // shore, towards: no push this close to the line
        public Bounds area;
    }

    private static List<Zone> Zones(bool everything) {
        var list = new List<Zone>();
        IEnumerable<PuzzleWaterWaves> shores = everything ? Object.FindObjectsOfType<PuzzleWaterWaves>() : GetSelected<PuzzleWaterWaves>();
        foreach (PuzzleWaterWaves s in shores) {
            var so = new SerializedObject(s);
            if (so.FindProperty("pushDistance").floatValue <= 0f || s.transform.childCount < 2) continue;
            var z = new Zone { shore = s, line = new List<Vector3>(), distance = so.FindProperty("pushDistance").floatValue, buffer = so.FindProperty("noPushDistance").floatValue };
            for (int i = 0; i < s.transform.childCount; i++) z.line.Add(s.transform.GetChild(i).position);
            z.area = new Bounds(z.line[0], Vector3.zero);
            foreach (Vector3 p in z.line) z.area.Encapsulate(p);
            z.area.Expand(new Vector3(z.distance * 2f, 0f, z.distance * 2f));
            list.Add(z);
        }
        return list;
    }

    private static IEnumerable<T> GetSelected<T>() where T : Component {
        foreach (GameObject go in Selection.gameObjects) { T c = go.GetComponent<T>(); if (c != null) yield return c; }
    }

    private static Vector3 Nearest(List<Vector3> line, Vector3 p) {
        Vector3 best = default; float bestD = float.MaxValue;
        for (int i = 1; i < line.Count; i++) {
            Vector3 a = new Vector3(line[i - 1].x, 0f, line[i - 1].z), b = new Vector3(line[i].x, 0f, line[i].z), ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            Vector3 c = a + ab * t;
            float d = (c - p).sqrMagnitude;
            if (d < bestD) { bestD = d; best = c; }
        }
        return best;
    }

    // The first zone that covers the spot (the game uses the first too), or null
    private static bool lastBuffer;       // set by Covering: the spot is in a Waves' calm strip
    private static Zone Covering(List<Zone> zones, Vector3 p, out Vector3 target) {
        target = VanillaMagnet;
        lastBuffer = false;
        foreach (Zone z in zones) {
            Vector3 n = Nearest(z.line, p);
            float away = (n - p).magnitude;
            if (away > z.distance) continue;
            target = n;
            lastBuffer = away < z.buffer;
            return z;
        }
        return null;
    }


    // Squares are recomputed only when the selection, points or view change
    private struct Quad { public float xa, xb, za, zb; public int kind; }
    private static readonly List<Quad> cachedQuads = new List<Quad>();
    private static readonly List<KeyValuePair<Vector3, Vector3>> cachedArrows = new List<KeyValuePair<Vector3, Vector3>>();
    private static int cachedKey;
    private static double cachedAt;
    private static float cachedCell;

    private static int KeyOf(List<Zone> zones, Vector3 centre, float radius, float cell) {
        unchecked {
            int h = 17;
            h = h * 31 + Mathf.RoundToInt(centre.x / 2f); h = h * 31 + Mathf.RoundToInt(centre.z / 2f);
            h = h * 31 + radius.GetHashCode(); h = h * 31 + cell.GetHashCode(); h = h * 31 + Terrain.activeTerrains.Length;
            foreach (Zone z in zones) {
                h = h * 31 + z.distance.GetHashCode(); h = h * 31 + z.buffer.GetHashCode();
                h = h * 31 + z.area.center.GetHashCode(); h = h * 31 + z.area.size.GetHashCode();
                if (z.line != null) foreach (Vector3 q in z.line) h = h * 31 + q.GetHashCode();
            }
            return h;
        }
    }

    private static void OnScene(SceneView view) {
        if (Event.current.type != EventType.Repaint) return;
        bool always = EditorPrefs.GetBool(ShowPref, false);
        List<Zone> selected = Zones(false);
        if (!always && selected.Count == 0) return;
        List<Zone> zones = selected.Count > 0 ? selected : Zones(true);
        bool haveMap = BuildGround();

        Vector3 centre; float radius;
        if (selected.Count > 0) {
            Bounds b = selected[0].area;
            foreach (Zone z in selected) b.Encapsulate(z.area);
            centre = b.center; radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) + 80f, 120f, 600f);
        } else { centre = view.pivot; radius = Mathf.Clamp(view.size * 3f, 150f, 600f); }
        float cell = Mathf.Max(1.5f, radius * 2f / 220f);       // small squares, so the edges are smooth (at most about 220 a side)
        float y = 0.1f;

        int key = KeyOf(zones, centre, radius, cell);
        if (key != cachedKey || EditorApplication.timeSinceStartup - cachedAt > 2.0) {
            cachedKey = key; cachedAt = EditorApplication.timeSinceStartup; cachedCell = cell;
            cachedQuads.Clear(); cachedArrows.Clear();
            float x0 = Mathf.Floor((centre.x - radius) / cell) * cell, z0 = Mathf.Floor((centre.z - radius) / cell) * cell;
            int n = Mathf.CeilToInt(radius * 2f / cell);
            int step = Mathf.Max(1, Mathf.RoundToInt(48f / cell));      // an arrow about every 48 m
            for (int j = 0; j < n; j++) {
                int runStart = -1, runKind = 0;
                for (int i = 0; i <= n; i++) {
                    int kind = 0;
                    if (i < n) {
                        Vector3 p = new Vector3(x0 + (i + 0.5f) * cell, 0f, z0 + (j + 0.5f) * cell);
                        bool v = VanillaPushes(p.x, p.z);
                        Vector3 target;
                        Zone zone = Covering(zones, p, out target);
                        if (zone == null) kind = v ? 1 : 0;
                        else kind = !v || lastBuffer ? 0 : 3;
                        if ((kind == 1 || kind == 3) && (i % step == step / 2) && (j % step == step / 2)) cachedArrows.Add(new KeyValuePair<Vector3, Vector3>(p, target));
                    }
                    if (kind != runKind) {
                        if (runKind != 0) cachedQuads.Add(new Quad { xa = x0 + runStart * cell, xb = x0 + i * cell, za = z0 + j * cell, zb = z0 + (j + 1) * cell, kind = runKind });
                        runStart = i; runKind = kind;
                    }
                }
            }
        }

        Color vanilla = new Color(1f, 0.25f, 0.2f, 0.28f), dir = new Color(1f, 0.65f, 0.1f, 0.4f);
        foreach (Quad q in cachedQuads)
            Handles.DrawSolidRectangleWithOutline(new[] { new Vector3(q.xa, y, q.za), new Vector3(q.xa, y, q.zb), new Vector3(q.xb, y, q.zb), new Vector3(q.xb, y, q.za) }, q.kind == 1 ? vanilla : dir, Color.clear);
        Handles.color = new Color(1f, 1f, 1f, 0.9f);
        float unit = Cell;
        foreach (var a in cachedArrows) {
            Vector3 d = a.Value - a.Key; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) continue;
            d = d.normalized * unit * 3f;
            Vector3 tip = a.Key + d, side = Vector3.Cross(Vector3.up, d.normalized) * unit * 0.8f;
            Handles.DrawLine(a.Key + Vector3.up * y, tip + Vector3.up * y);
            Handles.DrawLine(tip + Vector3.up * y, tip - d.normalized * unit * 1.2f + side + Vector3.up * y);
            Handles.DrawLine(tip + Vector3.up * y, tip - d.normalized * unit * 1.2f - side + Vector3.up * y);
        }

        Handles.BeginGUI();
        var box = new Rect(10f, view.position.height - 20f - 18f * 3f - 40f, 400f, 20f + 18f * 3f);
        GUI.color = new Color(0f, 0f, 0f, 0.55f); GUI.DrawTexture(box, Texture2D.whiteTexture); GUI.color = Color.white;
        Legend(box.x + 8f, box.y + 6f, vanilla, "The game's ocean push (arrows: where it pushes to)");
        Legend(box.x + 8f, box.y + 24f, dir, "Push changed by your zone (arrows: new direction)");
        GUI.Label(new Rect(box.x + 8f, box.y + 42f, 320f, 18f), haveMap ? "Ground: reference map terrain (approximate)" : "No BigWalk map: showing the game as pushing everywhere");
        Handles.EndGUI();
    }

    private static void Legend(float x, float y, Color c, string text) {
        GUI.color = new Color(c.r, c.g, c.b, 1f); GUI.DrawTexture(new Rect(x, y + 3f, 12f, 12f), Texture2D.whiteTexture);
        GUI.color = Color.white; GUI.Label(new Rect(x + 18f, y, 380f, 18f), text);
    }
}

}
