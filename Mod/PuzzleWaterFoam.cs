using System;
using UnityEngine;
using WaveHarmonic.Crest;

namespace BigPuzzleSDK {

// Runtime (mod) version of the SDK's PuzzleWaterFoam: foam round an object in the water, and the trail it leaves when it moves.
// The foam is painted into the game's own foam simulation, which draws it and lets it fade. Built locally on each PC.
public class PuzzleWaterFoam : MonoBehaviour {
    public PuzzleWaterFoam(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector; the names must match the Unity-side fields
    internal float width = 3f;
    internal float length = 8f;
    internal float trailSeconds = 5f;

    internal const string TemplatePath = "Ocean/Input Override Set/Crest-RiverFoam";
    private const float Reach = 2f;         // metres above or below the water's surface, or as far as the object's mesh goes
    private const float FullSpeed = 4f;     // metres a second for the longest trail
    private Stamp edge, stern;
    private readonly SampleCollisionHelper height = new SampleCollisionHelper(), sway = new SampleCollisionHelper();
    private Vector3 last, shift, velocity, heading;     // heading: the way it moves, or moved last
    private float nextTry;
    private bool inWater;
    private float low = -Reach, high = Reach;
    private int tries;

    // Foam painted at one spot. The game paints these without their rotation, so the picture itself is turned instead
    private class Stamp {
        internal GameObject go;
        internal TextureLodInputData data;
        internal byte[] shape;          // the picture before it is turned: nx x ny, for w x l metres
        internal int nx, ny;
        internal float w, l;
        internal Texture2D texture;
        private float yaw = float.NaN, nextTurn;
        private Color32[] px;

        // Turned again when it is 3 degrees off, at most ten times a second
        internal void Turn(float to) {
            if (!float.IsNaN(yaw) && (Time.time < nextTurn || Mathf.Abs(Mathf.DeltaAngle(yaw, to)) < 3f)) return;
            yaw = to;
            nextTurn = Time.time + 0.1f;
            int n = texture.width;
            if (px == null) px = new Color32[n * n];
            float size = Size, cos = Mathf.Cos(to * Mathf.Deg2Rad), sin = Mathf.Sin(to * Mathf.Deg2Rad);
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++) {
                    float x = ((i + 0.5f) / n - 0.5f) * size, z = ((j + 0.5f) / n - 0.5f) * size;
                    float a = ((x * cos - z * sin) / w + 0.5f) * nx, b = ((x * sin + z * cos) / l + 0.5f) * ny;
                    byte v = a < 0f || b < 0f || a >= nx || b >= ny ? (byte)0 : shape[(int)b * nx + (int)a];
                    px[j * n + i] = new Color32(v, v, v, v);
                }
            texture.SetPixels32(px);
            texture.Apply(false, false);
        }

        internal float Size => Mathf.Sqrt(w * w + l * l);   // fits it at any angle
    }

    private void Update() {
        if (edge == null) {
            if (tries >= 30 || Time.unscaledTime < nextTry) return;
            nextTry = Time.unscaledTime + 1f;
            GameObject template = GameObject.Find(TemplatePath);
            if (template != null) { tries = 30; Build(template); }
            else if (++tries == 30) Plugin.log.LogWarning($"[PuzzleWaterFoam] '{name}': the game's foam object ({TemplatePath}) was not found.");
            return;
        }
        if (WaterRenderer.Instance == null || edge.go == null || stern.go == null) return;
        Vector3 pos = transform.position;
        if (Time.deltaTime > 0f) velocity = Vector3.Lerp(velocity, new Vector3(pos.x - last.x, 0f, pos.z - last.z) / Time.deltaTime, Mathf.Min(1f, Time.deltaTime * 4f));
        last = pos;
        float speed = velocity.magnitude;
        if (speed > 0.3f) heading = velocity / speed;
        if (height.SampleHeight(pos, out float y, 0f, CollisionLayer.Everything)) inWater = y > pos.y + low && y < pos.y + high;
        // Waves push the water sideways too, and the foam with it: paint that much to the other side
        if (sway.SampleDisplacement(pos, out Vector3 d, 0f, CollisionLayer.Everything)) shift = new Vector3(d.x, 0f, d.z);
        edge.go.transform.position = pos - shift;
        edge.Turn(transform.eulerAngles.y);

        // The trail starts at the end that is behind as it moves, also in reverse or sideways. It swings and comes in bursts, so it is uneven
        float t = Time.time * Mathf.Max(1f, speed);
        Vector3 aside = new Vector3(heading.z, 0f, -heading.x);
        float half = Mathf.Abs(Vector3.Dot(heading, transform.right)) * width * 0.5f + Mathf.Abs(Vector3.Dot(heading, transform.forward)) * length * 0.5f;
        stern.go.transform.position = pos - heading * half + aside * ((Mathf.PerlinNoise(t * 0.6f, 0f) - 0.5f) * width * 0.5f) - shift;
        stern.Turn(Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg);
        SetAmount(edge.data, inWater ? 1f : 0f);
        SetAmount(stern.data, !inWater ? 0f : trailSeconds * Mathf.Clamp01(speed / FullSpeed) * Mathf.Clamp01(Mathf.PerlinNoise(t * 0.9f, 5f) * 1.6f));
    }

    // How much foam is how many seconds it lasts. The simulation multiplies what it is given by its time step, so that is divided out
    internal static void SetAmount(TextureLodInputData data, float seconds) {
        FoamLod foam = WaterRenderer.Instance.FoamLod;
        data.Multiplier = Vector4.one * (seconds * foam.Settings.FoamFadeRate * foam.SimulationFrequency);
    }

    private void Build(GameObject template) {
        foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>()) {   // (a model's origin can be well below the surface)
            low = Mathf.Min(low, r.bounds.min.y - transform.position.y);
            high = Mathf.Max(high, r.bounds.max.y - transform.position.y);
        }
        float band = 0.4f + Mathf.Min(width, length) * 0.15f;      // how far the foam reaches out from the edge, in metres
        edge = MakeStamp(template, width + band * 2f, length + band * 2f, band, width, length);
        float wake = width * 1.5f, size = 1f + width * 0.2f;       // (short, or the patches in it would smear into one band)
        stern = MakeStamp(template, wake, size, wake * 0.5f, 0f, 0f);
        last = transform.position;
        heading = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (heading == Vector3.zero) heading = Vector3.forward;
    }

    internal static TextureLodInputData DataOf(GameObject copy) { return copy.GetComponent<FoamLodInput>().Data.Cast<TextureLodInputData>(); }

    // A picture of foam painted into the water, size x size metres (no foam until SetAmount). Water Waves uses it too
    internal static GameObject PlaceFoam(GameObject template, string copyName, Texture2D texture, Vector3 position, float size) {
        return PuzzleWaterPatch.Place(template, copyName, 1f, 1f, 0f, position, g => {
            g.GetComponent<FoamLodInput>().Blend = LodInputBlend.Maximum;
            TextureLodInputData data = DataOf(g);
            data.Texture = texture;
            data.Multiplier = Vector4.zero;     // (the game's own is negative: it takes foam away)
            g.transform.rotation = Quaternion.identity;
            g.transform.localScale = new Vector3(size, 1f, size);     // (Crest takes the size from x and z)
        });
    }

    // On its own rather than under the object, so the object's scale and rotation don't change it
    private Stamp MakeStamp(GameObject template, float w, float l, float band, float boxW, float boxL) {
        var s = new Stamp { w = w, l = l, nx = Mathf.Clamp(Mathf.CeilToInt(w / 0.06f), 32, 256), ny = Mathf.Clamp(Mathf.CeilToInt(l / 0.06f), 32, 256) };
        s.shape = MakeShape(s.nx, s.ny, w, l, band, boxW, boxL);
        int n = Mathf.Clamp(Mathf.CeilToInt(s.Size / 0.1f), 32, 192);
        s.texture = new Texture2D(n, n, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, name = "WaterFoam" };
        s.Turn(transform.eulerAngles.y);
        s.go = PlaceFoam(template, "WaterFoam (" + name + ")", s.texture, transform.position, s.Size);
        s.data = DataOf(s.go);
        return s;
    }

    // How much foam, 0 to 1, for an area of w x l metres: a patchy band round a box of boxW x boxL
    private static byte[] MakeShape(int nx, int ny, float w, float l, float band, float boxW, float boxL) {
        float round = Mathf.Min(boxW, boxL) * 0.4f;
        var shape = new byte[nx * ny];
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++) {
                float x = ((i + 0.5f) / nx - 0.5f) * w, z = ((j + 0.5f) / ny - 0.5f) * l;
                float dx = Mathf.Abs(x) - boxW * 0.5f + round, dz = Mathf.Abs(z) - boxL * 0.5f + round;
                float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dz, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dz), 0f) - round;     // metres from the box's edge
                float noise = Mathf.PerlinNoise(x * 1.7f + 50f, z * 1.7f + 50f) * 0.6f + Mathf.PerlinNoise(x * 4f + 90f, z * 4f + 90f) * 0.4f;
                float amount = Mathf.Clamp01(1f - Mathf.Abs(outside) / band) * Mathf.Clamp01(noise * 2.6f - 0.6f);
                shape[j * nx + i] = (byte)(255f * amount);
            }
        return shape;
    }

    private void OnEnable() { Show(true); }
    private void OnDisable() { Show(false); }

    private void Show(bool on) {
        if (edge != null && edge.go != null) edge.go.SetActive(on);
        if (stern != null && stern.go != null) stern.go.SetActive(on);
        last = transform.position;      // it may have been moved while it was off
    }

    private void OnDestroy() {
        foreach (Stamp s in new[] { edge, stern }) {
            if (s == null) continue;
            if (s.go != null) Destroy(s.go);
            if (s.texture != null) Destroy(s.texture);
        }
    }
}

}
