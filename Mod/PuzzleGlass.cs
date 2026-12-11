using System;
using UnityEngine;

namespace BigPuzzleSDK {

// Must stay identical, in the same order, to the enums in the Unity SDK
public enum PuzzleGlassStyle { Window, Rippled, Clear }
public enum PuzzleGlassSound { Muffles, Thick, Soundproof }

// Runtime (mod) version of the SDK's PuzzleGlass: the creator's own mesh (any shape or size)
// becomes the game's puzzle glass. Nothing of the game's is in the puzzlepack: the glass
// material is looked up in the player's own game when the puzzle loads.
//
// How the game does it: glass panes use the 'hhGlass' materials (shader househouse/Glass; the
// three differ only in how much they distort what's behind them) and solid colliders on the
// "Glass" layer with an "audio glass" physics material, which muffles voices through it.
public class PuzzleGlass : MonoBehaviour {
    public PuzzleGlass(IntPtr ptr) : base(ptr) { }

    private const int GlassLayer = 17;
    private const int WorldLayer = 10;   // where the exporter puts the creator's own objects
    private const float MetresPerGrainTile = 30.04f;

    // Set in the Inspector; the names must match the Unity-side fields
    internal PuzzleGlassStyle style;
    internal PuzzleGlassSound sound;
    internal bool wire;                      // the black wire mesh of the game's soundproof windows
    private const float WireTilesPerMeter = 6f;   // how many times the wire picture repeats per metre
    internal bool oneWay;                    // the Observation Room's one-way mirror: the game's black mirror plane against one face
    internal bool frame;                     // a frame around the pane (GlassFrames builds it)
    internal PuzzleGlassFrame frameStyle;
    internal float frameWidth;               // metres, Painted only
    internal Color frameColor;               // white = the style's usual colour

    private const string WireMaterialName = GameRefs.Glass.WireMaterialName;

    private bool set;

    private static string LookName(PuzzleGlassStyle s) {
        switch (s) {
            case PuzzleGlassStyle.Rippled: return GameMaterialLooks.Of(GameMaterialType.GlassRippled).material;
            case PuzzleGlassStyle.Clear: return GameMaterialLooks.Of(GameMaterialType.GlassClear).material;
            default: return GameMaterialLooks.Of(GameMaterialType.GlassWindow).material;
        }
    }

    private static string SoundName(PuzzleGlassSound s) {
        switch (s) {
            case PuzzleGlassSound.Thick: return "audio glass thick";
            case PuzzleGlassSound.Soundproof: return "audio voiceblocking glass";
            default: return "audio glass";
        }
    }

    private void Awake() {
        if (set) return;
        set = true;
        var log = Plugin.log;
        try {
            // Looks
            string lookName = LookName(style);
            Material look = GameMaterials.Find(lookName);
            if (look == null) log.LogWarning($"[PuzzleGlass] the game's '{lookName}' material wasn't found; '{name}' keeps its own material.");
            int renderers = 0;
            foreach (Renderer r in GetComponents<Renderer>()) {   // only this object's own mesh (not its children)
                if (look != null) {
                    int slots = Math.Max(1, r.sharedMaterials.Length);
                    var mats = new Material[slots];
                    for (int i = 0; i < slots; i++) mats[i] = look;
                    r.sharedMaterials = mats;
                }
                r.gameObject.layer = GlassLayer;
                if (wire) AddWire(r);
                if (oneWay) AddOneWay(r);
                if (frame) AddFrame(r);
                renderers++;
            }
            if (renderers == 0) log.LogWarning($"[PuzzleGlass] '{name}' has no renderer, so there is no glass to see.");

            // Solid, and muffles (or blocks) voices like the game's glass
            string soundName = SoundName(sound);
            PhysicsMaterial physics = PuzzleSoundProof.FindMaterial(soundName);
            if (physics == null) log.LogWarning($"[PuzzleGlass] the game's '{soundName}' material wasn't found; '{name}' won't affect voices.");
            int colliders = 0;
            foreach (Collider c in GetComponents<Collider>()) {
                if (c.isTrigger) {
                    log.LogWarning($"[PuzzleGlass] '{c.name}' is a trigger; glass is solid, so it was made solid.");
                    c.isTrigger = false;
                }
                c.gameObject.layer = GlassLayer;
                if (physics != null) c.sharedMaterial = physics;
                colliders++;
            }
            if (colliders == 0) log.LogWarning($"[PuzzleGlass] '{name}' has no collider, so players walk straight through it. Add a Box Collider.");
        } catch (Exception ex) {
            log.LogWarning($"[PuzzleGlass] '{name}' could not be set up: {ex.GetType().Name}: {ex.Message}");
        }
    }

    // The game's windows have the wire as a separate surface just behind the glass, so the glass
    // ripples it. Same here: a copy of the mesh, flattened to half its thickness along its
    // thinnest side (it sits inside the pane), drawn with the game's wire material.
    private void AddWire(Renderer glass) {
        MeshFilter filter = glass.GetComponent<MeshFilter>();
        Mesh mesh = filter != null ? filter.sharedMesh : null;
        if (mesh == null) return;
        Material source = GameMaterials.Find(WireMaterialName);
        if (source == null) {
            Plugin.log.LogWarning($"[PuzzleGlass] the game's '{WireMaterialName}' material wasn't found; '{name}' has no wire.");
            return;
        }

        Bounds b = mesh.bounds;
        Vector3 world = Vector3.Scale(b.size, glass.transform.lossyScale);
        world = new Vector3(Mathf.Abs(world.x), Mathf.Abs(world.y), Mathf.Abs(world.z));
        int thin = world.x <= world.y && world.x <= world.z ? 0 : (world.y <= world.z ? 1 : 2);
        Vector3 squash = Vector3.one;
        squash[thin] = 0.5f;

        var go = new GameObject("PuzzleGlass wire");
        go.layer = glass.gameObject.layer;
        go.transform.SetParent(glass.transform, false);
        go.transform.localScale = squash;
        go.transform.localPosition = b.center - Vector3.Scale(b.center, squash);   // squashed around the mesh's centre
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();

        // Tiles across the pane's two big sides, so the cells stay square at any size
        float u = thin == 0 ? world.z : world.x;
        float v = thin == 1 ? world.z : world.y;
        var mat = new Material(source) { name = WireMaterialName + " (PuzzleGlass)" };
        float tiles = WireTilesPerMeter;
        mat.SetTextureScale("_AlbedoMap", new Vector2(u * tiles, v * tiles));
        mat.SetTextureScale("_MainTex", new Vector2(u * tiles, v * tiles));

        int slots = Mathf.Max(1, mesh.subMeshCount);
        var mats = new Material[slots];
        for (int i = 0; i < slots; i++) mats[i] = mat;
        renderer.sharedMaterials = mats;
    }

    // The game's one-way window (the Observation Room's): a separate plane against one face of the pane with the
    // 'Mirror_OneWay_Black' material. The plane is single-sided, so it is a black mirror from the side it faces and
    // not there from the other side. Like the wire, it is made from the pane's own mesh bounds, so it fits any size.
    private void AddOneWay(Renderer glass) {
        MeshFilter filter = glass.GetComponent<MeshFilter>();
        Mesh mesh = filter != null ? filter.sharedMesh : null;
        if (mesh == null) return;
        Material source = GameMaterials.Find(GameRefs.Glass.OneWayMaterialName);
        if (source == null) {
            Plugin.log.LogWarning($"[PuzzleGlass] the game's '{GameRefs.Glass.OneWayMaterialName}' material wasn't found; '{name}' is not one way.");
            return;
        }
        Bounds b = mesh.bounds;
        Vector3 world = Vector3.Scale(b.size, glass.transform.lossyScale);
        world = new Vector3(Mathf.Abs(world.x), Mathf.Abs(world.y), Mathf.Abs(world.z));
        int thin = world.x <= world.y && world.x <= world.z ? 0 : (world.y <= world.z ? 1 : 2);   // the pane's thickness
        int a = (thin + 1) % 3, c = (thin + 2) % 3;   // its two big sides

        Vector3 normal = Vector3.zero;
        normal[thin] = 1f;   // the face the mirror looks out of (rotate the glass to put it on the other side)
        Vector3 up = Vector3.zero;
        up[a] = 1f;
        Vector3 size = Vector3.one;
        size[a] = b.size[a];
        size[c] = b.size[c];
        Vector3 at = b.center + normal * (b.extents[thin] + 0.002f / Mathf.Max(0.0001f, Mathf.Abs(glass.transform.lossyScale[thin])));

        var go = new GameObject("PuzzleGlass one way");
        go.layer = WorldLayer;   // vanilla's one-way plane is on the world layer; the Glass layer lights/renders it differently
        go.transform.SetParent(glass.transform, false);
        go.transform.localPosition = at;
        go.transform.localRotation = Quaternion.LookRotation(-normal, up);   // a quad shows its face to -forward
        // x of the quad is 'up' crossed with forward, which is the pane's other big side; y is 'up'
        go.transform.localScale = new Vector3(size[c], size[a], 1f);
        go.AddComponent<MeshFilter>().sharedMesh = QuadMesh(world[c], world[a]);
        var renderer = go.AddComponent<MeshRenderer>();

        var mat = new Material(source) { name = GameRefs.Glass.OneWayMaterialName + " (PuzzleGlass)" };
        renderer.sharedMaterial = mat;
    }

    private static Mesh QuadMesh(float across, float up) {
        var quad = new Mesh { name = "PuzzleGlass one way quad" };
        float du = up / MetresPerGrainTile, dv = across / MetresPerGrainTile;
        quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
        quad.uv = new[] { new Vector2(du, dv), new Vector2(du, 0f), new Vector2(0f, dv), new Vector2(0f, 0f) };
        quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        quad.RecalculateNormals();
        quad.RecalculateBounds();
        return quad;
    }

    // The frame around the pane, painted and textured like the game's structures (see GlassFrames)
    private void AddFrame(Renderer glass) {
        MeshFilter filter = glass.GetComponent<MeshFilter>();
        Mesh paneMesh = filter != null ? filter.sharedMesh : null;
        if (paneMesh == null) return;
        string lookName = GameMaterialLooks.Of(GlassFrames.MaterialOf(frameStyle)).material;
        Material material = GameMaterials.Find(lookName);
        if (material == null) {
            Plugin.log.LogWarning($"[PuzzleGlass] the game's '{lookName}' material wasn't found; '{name}' has no frame.");
            return;
        }

        Mesh mesh = GlassFrames.Build(frameStyle, paneMesh.bounds, glass.transform.lossyScale, frameWidth, frameColor);
        var go = new GameObject("PuzzleGlass frame");
        go.layer = WorldLayer;
        go.transform.SetParent(glass.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
    }
}

} // namespace BigPuzzleSDK
