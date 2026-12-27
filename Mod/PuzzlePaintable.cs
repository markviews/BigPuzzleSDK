using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// Makes the creator's own object paintable: a player holding a brush with paint on it clicks the object, and it takes the
// brush's colour. The clicking, its brush check and its sound come from the game's salon swatch (the visible parts and the
// part that dips the brush are removed), a Game Material with a Paint setting is painted that way and keeps its texture, and
// anything else gets the material the game paints players with. The host reads the colour off
// the brush and sends it to everyone.
public class PuzzlePaintable : PuzzleVanillaCopy {
    public PuzzlePaintable(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector (filled in by the loader); the names must match the Unity-side fields
    private bool paintChildren = true;
    private bool savesOnReload = false;

    // Filled in by the loader from the UnityEvent wired up in the Inspector (optional)
    private PuzzleEvent onPainted;

    private const int MaxId = 253;   // what fits in a synced value (see Pack)

    private TrackedPeckState click;
    private PlayerLookSet look;
    private SyncedValue sync;
    private int value;   // synced: 0 = not painted, else the brush's colour id (see Pack)
    private Color color;
    private bool shiny;
    private bool started;
    private Material paint;
    private readonly List<Coat> coats = new List<Coat>();   // one per painted model, for recolouring and Clear()

    private class Coat {
        public Renderer renderer;
        public Material[] own;
        public MeshFilter filter;   // these three only when a Game Material is painted: its paint is in the mesh's vertex colours
        public Mesh ownMesh, mesh;
        public readonly List<int> vertices = new List<int>();   // which vertices take the paint
    }

    public bool IsPainted => value != 0;
    public Color PaintColor => value == 0 ? Color.clear : color;

    // A synced value goes from -128 to 127: ids from 0 become 1 to 127, then -1 down
    private static int Pack(int id) => id < 127 ? id + 1 : 126 - id;
    private static int Unpack(int v) => v > 0 ? v - 1 : 126 - v;

    internal void SetupPaintable(GameObject copy) {
        sync = new SyncedValue(transform, "paint " + name);   // here, so every PC hands out the same ids
        click = copy.GetComponent<TrackedPeckState>();
        PeckSwitch sw = copy.GetComponent<PeckSwitch>();
        CastableTarget from = copy.GetComponent<CastableTarget>();
        SalonSwatch swatch = copy.GetComponent<SalonSwatch>();
        if (click == null || sw == null || from == null || swatch == null) {
            Plugin.log.LogWarning($"[PuzzlePaintable] '{name}': the game's swatch isn't as expected, so it can't be painted.");
            click = null;
            return;
        }
        look = swatch.lookSet;
        sw.keyType = PropGroup.SalonBrushWithColor;   // a brush with nothing on it can't paint

        // Clicking any collider of this object uses the swatch's switch
        CastableTarget target = gameObject.GetComponent<CastableTarget>();
        if (target == null) target = gameObject.AddComponent<CastableTarget>();
        target.outcomes = from.outcomes;

        UnityEngine.Object.DestroyImmediate(from);
        UnityEngine.Object.DestroyImmediate(swatch);
        foreach (Type t in new[] { typeof(PeckEffectChangeBrushColor), typeof(LODGroup), typeof(MeshRenderer), typeof(MeshFilter), typeof(BoxCollider) }) {
            Component c = copy.GetComponent(Il2CppType.From(t));
            if (c != null) UnityEngine.Object.DestroyImmediate(c);
        }
    }

    internal void Watch() {
        if (started) return;
        started = true;
        if (GetComponentInChildren<Collider>() == null) Plugin.log.LogWarning($"[PuzzlePaintable] '{name}': it has no collider, so players can't click it.");
        sync.onChanged = Apply;
        sync.Register();
        if (click != null) SyncedValue.WatchOnHost(click, _ => Clicked());
        if (savesOnReload) Restore(PuzzleSave.SavedPaint(this));
    }

    internal bool SavesOnReload => savesOnReload;
    internal bool Settled => started;

    // "r g b" or "r g b shiny", null = not painted. Not the colour id: a custom colour's id can change between sessions
    internal string SavedText => value == 0 ? null : FormattableString.Invariant($"{color.r:0.####} {color.g:0.####} {color.b:0.####}{(shiny ? " shiny" : "")}");

    private void Restore(string saved) {
        if (saved == null || look == null) return;
        string[] p = saved.Split(' ');
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        if (p.Length < 3 || !float.TryParse(p[0], System.Globalization.NumberStyles.Float, inv, out float r) || !float.TryParse(p[1], System.Globalization.NumberStyles.Float, inv, out float g)
            || !float.TryParse(p[2], System.Globalization.NumberStyles.Float, inv, out float b)) return;
        for (int id = 0; id <= MaxId && PuzzlePaintSwatch.TryReadPalette(look, id, out Color c, out bool isShiny); id++) {
            if (isShiny != p.Length > 3 || Mathf.Abs(c.r - r) > 0.002f || Mathf.Abs(c.g - g) > 0.002f || Mathf.Abs(c.b - b) > 0.002f) continue;
            Set(Pack(id));
            return;
        }
    }

    // Host: someone clicked it with a brush
    private void Clicked() {
        var who = click.currentPeckContext.playerIdentity;
        PlayerNetworking player = who != null ? who.GetComponent<PlayerNetworking>() : null;
        var held = player != null ? player.playerHeldInformation.identity : null;
        SalonBrush brush = held != null ? held.GetComponent<SalonBrush>() : null;
        if (brush == null || look == null) return;
        int id = brush.currentColorId;
        if (id < 0 || id > MaxId) return;   // -1: nothing on the brush
        Set(Pack(id));
        brush.ClearColor();   // used up, as when the game paints a player
    }

    // Host only: back to its own look, for every player
    public void Clear() { if (PuzzleSDK.IsHost) Set(0); }

    private void Set(int next) {
        if (next == value) return;
        Apply(next);
        sync.Push(next);
    }

    // Every PC. Another colour also counts as painted.
    private void Apply(int next) {
        if (next == value) return;
        if (next != 0) {
            if (look == null || !PuzzlePaintSwatch.TryReadPalette(look, Unpack(next), out Color c, out shiny)) {
                Plugin.log.LogWarning($"[PuzzlePaintable] '{name}': this PC doesn't know brush colour {Unpack(next)}.");
                return;
            }
            color = new Color(c.r, c.g, c.b, 1f);
        }
        value = next;
        try { Show(); }
        catch (Exception ex) { Plugin.log.LogWarning($"[PuzzlePaintable] '{name}' could not show its paint: {ex.GetType().Name}: {ex.Message}"); }
        if (value != 0 && onPainted != null) onPainted.Invoke();
    }

    private void Show() {
        if (value == 0) {
            foreach (Coat coat in coats) {
                if (coat.renderer != null) coat.renderer.sharedMaterials = coat.own;
                if (coat.filter != null) coat.filter.sharedMesh = coat.ownMesh;
                if (coat.mesh != null) UnityEngine.Object.Destroy(coat.mesh);
            }
            coats.Clear();
            return;
        }
        if (paint == null) paint = new Material(look.defaultMaterial);
        paint.SetColor(look.colorPropertyName, PaintColor);
        paint.SetFloat("_Rewardness", shiny ? 1f : 0f);
        if (coats.Count == 0) PutOn();
        foreach (Coat coat in coats) if (coat.mesh != null) PaintVertices(coat);
    }

    private void PutOn() {
        foreach (Component c in paintChildren ? GetComponentsInChildren(Il2CppType.Of<Renderer>(), true) : GetComponents(Il2CppType.Of<Renderer>())) {
            Renderer r = c != null ? c.TryCast<Renderer>() : null;
            if (r == null || (r.TryCast<MeshRenderer>() == null && r.TryCast<SkinnedMeshRenderer>() == null) || r.GetComponent<TMPro.TMP_Text>() != null) continue;
            Material[] own = r.sharedMaterials;
            if (own == null || own.Length == 0) continue;
            var coat = new Coat { renderer = r, own = own };
            MeshFilter filter = r.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            bool canPaintMesh = mesh != null && mesh.isReadable && mesh.subMeshCount > 0;
            var worn = new Material[own.Length];
            for (int i = 0; i < own.Length; i++) {
                if (!canPaintMesh || !GameMaterials.HasPaint(own[i])) { worn[i] = paint; continue; }
                worn[i] = own[i];
                foreach (int v in mesh.GetIndices(Mathf.Min(i, mesh.subMeshCount - 1))) coat.vertices.Add(v);
            }
            if (coat.vertices.Count > 0) {
                coat.filter = filter;
                coat.ownMesh = mesh;
                coat.mesh = UnityEngine.Object.Instantiate(mesh).Cast<Mesh>();   // other objects may use the same mesh
                filter.sharedMesh = coat.mesh;
            }
            r.sharedMaterials = worn;
            coats.Add(coat);
        }
    }

    private void PaintVertices(Coat coat) {
        int count = coat.mesh.vertexCount;
        var old = coat.mesh.colors32;
        var colors = new Color32[count];
        for (int i = 0; i < count; i++) colors[i] = old.Length == count ? old[i] : new Color32(255, 255, 255, 255);
        Color32 to = PaintColor;
        foreach (int v in coat.vertices) colors[v] = to;
        coat.mesh.colors32 = colors;
    }

    // From the base class's OnDestroy: one of its own here would replace that one
    internal void DropPaint() {
        if (paint != null) UnityEngine.Object.Destroy(paint);
        foreach (Coat coat in coats) if (coat.mesh != null) UnityEngine.Object.Destroy(coat.mesh);
    }
}

} // namespace BigPuzzleSDK
