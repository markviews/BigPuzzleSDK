using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// Must stay identical, in the same order, to the enum in the Unity SDK
public enum PuzzleGourdPlinthSize { One, Four, Five, Six }

// Runtime (mod) version of the SDK's PuzzleGourdPlinth: copies a vanilla gourd plinth (one slot of
// a gourd tower, or a whole 4, 5 or 6 slot tower) into place. Like PuzzleBox: Open() stays open until Close(); HoldToOpen() from a
// hold button's onPressed stays open only while that button is held. Once its flap is fully open, players can place a gourd in
// it; onGourdPlaced fires when one goes in (a placed gourd can't be taken back out).
public class PuzzleGourdPlinth : MonoBehaviour {
    public PuzzleGourdPlinth(IntPtr ptr) : base(ptr) { }

    // Where the vanilla template sits (found from the game; see Templates in Plugin.cs)
    private const string ExactPath = GameRefs.GourdPlinth.ExactPath;

    // The towers with more than one slot (the game's intro, lookout and black towers): found by path
    private static string[] TowerPaths(PuzzleGourdPlinthSize s) {
        return s == PuzzleGourdPlinthSize.Four ? new[] { GameRefs.GourdPlinth.FourPath } : s == PuzzleGourdPlinthSize.Five ? new[] { GameRefs.GourdPlinth.FivePath }
            : new[] { GameRefs.GourdPlinth.SixPath, GameRefs.GourdPlinth.SixPathTwo };   // the black tower is a different object for each player count
    }
    private static int TowerSlots(PuzzleGourdPlinthSize s) { return s == PuzzleGourdPlinthSize.Four ? 4 : s == PuzzleGourdPlinthSize.Five ? 5 : s == PuzzleGourdPlinthSize.Six ? 6 : 1; }
    private static string TowerPath(PuzzleGourdPlinthSize s) { return TowerPaths(s)[0]; }
    // Parts of a vanilla tower that belong to the game's own tower: its buttons, reward and booth
    private static bool IsTowerExtra(string n) {
        return n == "Buttons" || n.StartsWith("Button") || n == "GourdMonumentRewardSystem" || n == "gourdholderX4";
    }

    private const string CopyName = "VanillaGourdPlinth";
    private const string TemplatePrefix = GameRefs.GourdPlinth.TemplatePrefix;
    private const string PinName = GameRefs.GourdPlinth.PinName;

    // The flap's states, under GourdPin. 'Buttoned' is what the vanilla hold button drives (the
    // flap then opens by itself and the slot accepts a gourd once it is fully open); 'open' is the
    // flap itself, used only if the first is missing.
    private const string ButtonedStateName = GameRefs.GourdPlinth.ButtonedStateName;
    private const string OpenStateName = GameRefs.GourdPlinth.OpenStateName;

    // Parts of the vanilla plinth that report to the game's own progress (the gourd map / tower
    // count). Removed from the copy so a gourd placed here never counts as a vanilla tower gourd.
    private static readonly string[] RemovedComponents = GameRefs.GourdPlinth.RemovedComponents;

    // Set in the Inspector (filled in by the loader); the name must match the Unity-side field
    internal PuzzleGourdPlinthSize size = PuzzleGourdPlinthSize.One;
    internal Color baseColor = Color.white;   // the base's colour (white: the game's own)
    public int SlotCount { get { return homes.Count > 0 ? homes.Count : 1; } }
    public int GourdCount { get { int n = 0; foreach (bool b in filled) if (b) n++; return n; } }

    internal static readonly List<PuzzleGourdPlinth> all = new List<PuzzleGourdPlinth>();

    // Whether each slot's flap should be open; changed only through the Open / HoldToOpen / Close functions
    private readonly List<bool> slotOpen = new List<bool>();
    private readonly List<bool> slotApplied = new List<bool>();
    private readonly List<global::PuzzleButton> slotHeldBy = new List<global::PuzzleButton>();   // the hold button that opened it; closes when let go
    private readonly List<bool> slotAppliedOpen = new List<bool>();
    private bool EnsureSlots() {
        int n = SlotCount;
        while (slotOpen.Count < n) { slotOpen.Add(false); slotApplied.Add(false); slotAppliedOpen.Add(false); slotHeldBy.Add(null); }
        return n > 0;
    }

    // Whether every slot has a gourd right now (the only slot, for a single plinth)
    private bool hasGourd;
    private readonly List<bool> filled = new List<bool>();

    // Read-only for scripts
    public bool IsOpen { get { foreach (bool b in slotOpen) if (b) return true; return false; } }   // any slot open
    public bool IsSlotOpen(int slot) { return slot >= 1 && slot <= slotOpen.Count && slotOpen[slot - 1]; }
    public bool IsSlotFilled(int slot) { return slot >= 1 && slot <= filled.Count && filled[slot - 1]; }
    public bool HasGourd => hasGourd;

    // Filled in by the loader from the UnityEvents wired up in the Inspector
    private PuzzleEvent onGourdPlaced;     // any slot: passes the slot number (from 1)
    private PuzzleEvent onFull;            // every slot has a gourd (towers)

    private readonly List<TrackedPeckState> buttonedStates = new List<TrackedPeckState>();   // one flap per slot
    private readonly List<TrackedPeckState> flapStates = new List<TrackedPeckState>();
    private readonly List<PropHome> homes = new List<PropHome>();
    private PropHome home;   // the slot of a single plinth (null for a tower)
    private readonly List<PeckSwitch> switches = new List<PeckSwitch>();
    private readonly List<TrackedPeckState> states = new List<TrackedPeckState>();
    private List<ushort> ticketIds = new List<ushort>();   // this copy's network ids (see Tickets in Plugin.cs)
    private float nextCheck;

    // Called by the loader while the puzzle is still inactive
    internal void SetupPlinth(int index) {
        var log = Plugin.log;

        bool tower = size != PuzzleGourdPlinthSize.One;
        GameObject template = Templates.Find(tower ? TowerPaths(size) : new[] { ExactPath });
        if (tower && template == null) {
            log.LogWarning($"[PuzzleGourdPlinth] '{name}': the game's {size}-slot tower wasn't found ({TowerPath(size)}), so there is nothing to copy.");
            return;
        }
        if (template == null) {
            // Not at its known path: search every loaded object instead (slow). A plinth is the
            // object above a 'GourdPin' that holds a gourd home.
            foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<PropHome>())) {
                PropHome candidate = obj.TryCast<PropHome>();
                if (candidate == null) continue;
                Transform pin = candidate.transform.parent;
                Transform plinth = pin != null ? pin.parent : null;
                if (pin == null || pin.name != PinName || plinth == null || !plinth.name.StartsWith(TemplatePrefix)) continue;
                if (Templates.FullPath(plinth).Contains(CopyName)) continue;   // skip our own copies
                template = plinth.gameObject;
                break;
            }
            Templates.FoundBySearch(this, null, ExactPath, template);
        }
        if (template == null) {
            log.LogWarning($"[PuzzleGourdPlinth] No vanilla gourd plinth is loaded, so '{name}' has nothing to copy.");
            return;
        }

        Vector3 templateScale = template.transform.lossyScale;
        GameObject copy = Templates.Clone(template, transform);
        copy.name = CopyName;
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = Quaternion.identity;
        copy.SetActive(true);
        // A tower's own origin is far from its middle (it differs for every size): put the pivot at the middle of the base.
        // The editor preview (GamePreviews) uses the same rule on the same mesh, so the two always agree.
        Vector3 pivotShift = Vector3.zero;
        if (tower) {
            try {
                bool have = false; Bounds all = new Bounds();
                foreach (Component rc in copy.GetComponentsInChildren(Il2CppType.Of<Renderer>(), true)) {
                    Renderer rr = rc != null ? rc.TryCast<Renderer>() : null;
                    // The chosen size's own tower mesh (the template also holds the 1, 4, 5 and 6 slot ones, most of them switched off)
                    if (rr == null || rr.name != "GourdMonument_tower_" + TowerSlots(size) + "slot") continue;
                    MeshFilter mfi = rr.GetComponent<MeshFilter>();
                    if (mfi == null || mfi.sharedMesh == null) continue;
                    Bounds mb = mfi.sharedMesh.bounds;
                    for (int cx = -1; cx <= 1; cx += 2) for (int cy = -1; cy <= 1; cy += 2) for (int cz = -1; cz <= 1; cz += 2) {
                        Vector3 wp = rr.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents, new Vector3(cx, cy, cz)));
                        Vector3 lp = copy.transform.InverseTransformPoint(wp);
                        if (!have) { all = new Bounds(lp, Vector3.zero); have = true; } else all.Encapsulate(lp);
                    }
                    break;   // that tower mesh, the one the editor measures
                }
                if (have) pivotShift = new Vector3(-all.center.x, -all.min.y, -all.center.z);
            } catch (Exception ex) { log.LogWarning("[PuzzleGourdPlinth] pivot: " + ex.Message); }
        }

        PuzzleKeyColors.ApplyPlinth(copy, baseColor, name);
        paintedCopy = copy;

        // A tower brings its own buttons, reward system and booth: leave only the tower and its slots
        if (tower) {
            var extras = new List<GameObject>();
            foreach (Transform child in copy.transform) if (child != null && IsTowerExtra(child.name)) extras.Add(child.gameObject);
            foreach (GameObject extra in extras) UnityEngine.Object.DestroyImmediate(extra);
            foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Transform>(), true)) {
                Transform t = c != null ? c.TryCast<Transform>() : null;
                if (t != null && t.name.EndsWith("booth")) t.gameObject.SetActive(false);   // intro, black tower and plain booths
            }
        }

        // Keep the vanilla plinth's own world size whatever the creator's objects are scaled to
        Vector3 parentScale = transform.lossyScale;
        copy.transform.localScale = new Vector3(
            Mathf.Approximately(parentScale.x, 0f) ? templateScale.x : templateScale.x / parentScale.x,
            Mathf.Approximately(parentScale.y, 0f) ? templateScale.y : templateScale.y / parentScale.y,
            Mathf.Approximately(parentScale.z, 0f) ? templateScale.z : templateScale.z / parentScale.z);
        copy.transform.localPosition = Vector3.Scale(pivotShift, copy.transform.localScale);

        // Cut the copy off from the game's own gourd progress before it wakes
        var doomed = new List<Component>();
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Component>(), true))
            if (c != null && Array.IndexOf(RemovedComponents, c.GetIl2CppType().Name) >= 0) doomed.Add(c);
        foreach (Component c in doomed) UnityEngine.Object.DestroyImmediate(c);
        // The block stays (the plinth's placement sound reads it) but no longer drives the game's own "full" state
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<PropHomeBlock>(), true)) {
            PropHomeBlock block = c != null ? c.TryCast<PropHomeBlock>() : null;
            if (block != null) block.isFullDirectControlSystem = null;
        }

        // The game switches off renderers of far-away objects; the copy inherits that
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Renderer>(), true)) {
            Renderer r = c != null ? c.TryCast<Renderer>() : null;
            if (r != null) r.enabled = true;
        }

        // Hide the creator's placeholder
        Renderer placeholder = GetComponent<Renderer>();
        if (placeholder != null) placeholder.enabled = false;
        Collider placeholderCollider = GetComponent<Collider>();
        if (placeholderCollider != null) placeholderCollider.enabled = false;

        // Everything that carries a network id gets its own, so the copy never acts on the vanilla
        // plinth it was copied from. The gourd slot comes last.
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<PeckSwitch>(), true)) {
            PeckSwitch sw = c != null ? c.TryCast<PeckSwitch>() : null;
            if (sw != null) switches.Add(sw);
        }
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<TrackedPeckState>(), true)) {
            TrackedPeckState st = c != null ? c.TryCast<TrackedPeckState>() : null;
            if (st == null) continue;
            states.Add(st);
            if (st.name == ButtonedStateName) buttonedStates.Add(st);
            if (st.name == OpenStateName) flapStates.Add(st);
        }
        foreach (Component hc in copy.GetComponentsInChildren(Il2CppType.Of<PropHome>(), true)) {
            PropHome ph = hc != null ? hc.TryCast<PropHome>() : null;
            if (ph != null) homes.Add(ph);
        }
        home = !tower && homes.Count > 0 ? homes[0] : null;

        ticketIds = Tickets.Allocate(switches.Count + states.Count + homes.Count);
        for (int h = 0; h < homes.Count; h++) {
            PropHome slot = homes[h];
            filled.Add(false);
            try {
                // Its own id, empty, and never saved as the vanilla tower's slot
                ushort homeTicket = ticketIds[switches.Count + states.Count + h];
                slot._ticket_k__BackingField = homeTicket;
                slot.shellReference = new SeaShell.ShellReference(homeTicket);
                slot.pinnedProp = null;
                slot.saveableHomeName = default(SaveableHomeName);
                slot.keepSavedWhenLeavingHome = false;
                ModGourd.MakeModdedHome(slot);   // modded gourds only (a vanilla one would save a modded location)
            } catch (Exception ex) { log.LogWarning($"[PuzzleGourdPlinth] '{name}': slot setup failed: {ex.GetType().Name}: {ex.Message}"); }
        }
        if (homes.Count == 0) {
            log.LogWarning($"[PuzzleGourdPlinth] '{name}': the copy has no gourd slot.");
        }
        AssignTickets(false);

        if (buttonedStates.Count == 0 && flapStates.Count == 0)
            log.LogWarning($"[PuzzleGourdPlinth] '{name}': no flap state found, so it cannot open.");
    }

    // Gives every switch and state its own id; after enable, also fixes the registry
    private void AssignTickets(bool register) {
        int slot = 0;
        foreach (PeckSwitch sw in switches) {
            if (register) Register(sw.Cast<LobbyNetworking.ITicketed>(), sw.ticket, ticketIds[slot]);
            sw.useTicket = true;
            sw.ticket = ticketIds[slot];
            sw.shellReference = new SeaShell.ShellReference(ticketIds[slot]);
            slot++;
        }
        foreach (TrackedPeckState st in states) {
            if (register) Register(st.Cast<LobbyNetworking.ITicketed>(), st.ticket, ticketIds[slot]);
            st.ticket = ticketIds[slot];
            st.shellReference = new SeaShell.ShellReference(ticketIds[slot]);
            slot++;
        }
    }

    private static void Register(LobbyNetworking.ITicketed item, ushort current, ushort wanted) {
        var office = LobbyNetworking.TicketOffice.instance;
        if (office == null) return;
        try {
            var tickets = office.tickets;
            // Only remove an old entry if it really is this object (never the vanilla original)
            if (current != wanted && tickets.ContainsKey(current) && tickets[current].Pointer == item.Pointer)
                tickets.Remove(current);
            tickets[wanted] = item;
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleGourdPlinth] id registration failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private GameObject paintedCopy;
    private float paintUntil, nextPaint;

    private void Start() {
        all.Add(this);
        AssignTickets(true);
        paintUntil = Time.time + 8f;
    }

    private void Update() {
        // The game's own parts can put the tower's colours back when they wake: for a few seconds the chosen colour is checked and put back
        if (paintedCopy != null && Time.time < paintUntil && Time.time >= nextPaint) {
            nextPaint = Time.time + 0.5f;
            try { PuzzleKeyColors.ApplyPlinth(paintedCopy, baseColor, name); } catch (Exception) { }
        }
        if (buttonedStates.Count == 0 && flapStates.Count == 0) return;

        // Per slot: closed again as soon as the hold button that opened it is let go, then open or close its flap
        // when its state changes. Nothing to do on the first frame if it starts closed.
        EnsureSlots();
        for (int i = 0; i < slotOpen.Count; i++) {
            if (slotHeldBy[i] != null && (!slotOpen[i] || !slotHeldBy[i].IsHeld)) { slotOpen[i] = false; slotHeldBy[i] = null; }
            if (!slotApplied[i] || slotOpen[i] != slotAppliedOpen[i]) {
                bool first = !slotApplied[i];
                slotApplied[i] = true;
                slotAppliedOpen[i] = slotOpen[i];
                if (!(first && !slotOpen[i])) Apply(i, slotOpen[i]);
            }
        }

        // Watch the slots a few times a second until every one has a gourd
        if (hasGourd || homes.Count == 0 || Time.time < nextCheck) return;
        nextCheck = Time.time + 0.2f;
        for (int i = 0; i < homes.Count; i++) {
            bool now = false;
            try { now = homes[i].pinnedProp != null; } catch (Exception) { }
            if (now && !filled[i]) {
                filled[i] = true;
                // The single plinth's slot can also be filled by MarkFilled (a saved gourd put back): that doesn't fire the events
                if (onGourdPlaced != null) onGourdPlaced.Invoke(i + 1);
            }
        }
        bool all = true;
        foreach (bool b in filled) if (!b) all = false;
        if (all && !hasGourd) {
            hasGourd = true;
            if (homes.Count > 1 && onFull != null) onFull.Invoke();
        }
    }

    // Opens or closes one slot's flap through the game's own states, so the animation, sounds and the
    // "slot accepts a gourd once fully open" rule all come from the vanilla plinth
    private void Apply(int index, bool wantOpen) {
        List<TrackedPeckState> targets = buttonedStates.Count > 0 ? buttonedStates : flapStates;
        if (index >= targets.Count) return;
        try {
            if (PuzzleSDK.IsHost) targets[index].SetState(wantOpen ? 1 : 0);   // other players: arrives from the host
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleGourdPlinth] '{name}' could not {(wantOpen ? "open" : "close")} slot {index + 1}: {ex.GetType().Name}: {ex.Message}");
        }
    }

    // ---- Callable from code or from an Inspector event ----
    // Slots are numbered from 1. Host only: the flaps reach everyone from the host.

    // Opens every slot and keeps them open until Close()
    public void Open() { SetAll(true, null); }

    // For a hold button's onPressed: opens every slot while the button is held, closed again when let go
    // (no Close() wiring needed). Called from anything else it acts like Open().
    public void HoldToOpen() { SetAll(true, HeldNow()); }

    public void Close() { SetAll(false, null); }

    // The same for one slot of a tower (1 for a single plinth)
    public void OpenSlot(int slot) { SetSlot(slot, true, null); }
    public void HoldSlotOpen(int slot) { SetSlot(slot, true, HeldNow()); }
    public void CloseSlot(int slot) { SetSlot(slot, false, null); }

    private global::PuzzleButton HeldNow() {
        global::PuzzleButton by = global::PuzzleButton.pressing;
        if (by == null && !warnedHold) {
            warnedHold = true;
            Plugin.log.LogWarning($"[PuzzleGourdPlinth] '{name}': a hold function was not called from a hold button's onPressed, so it stays open until closed.");
        }
        return by;
    }
    private bool warnedHold;

    private void SetAll(bool want, global::PuzzleButton by) {
        if (!PuzzleSDK.IsHost || !EnsureSlots()) return;
        for (int i = 0; i < slotOpen.Count; i++) { slotOpen[i] = want; slotHeldBy[i] = want ? by : null; }
    }

    private void SetSlot(int slot, bool want, global::PuzzleButton by) {
        if (!PuzzleSDK.IsHost || !EnsureSlots()) return;
        if (slot < 1 || slot > slotOpen.Count) {
            Plugin.log.LogWarning($"[PuzzleGourdPlinth] '{name}': there is no slot {slot} (this plinth has {slotOpen.Count}).");
            return;
        }
        slotOpen[slot - 1] = want;
        slotHeldBy[slot - 1] = want ? by : null;
    }

    // The gourd slot, and marking it filled without onGourdPlaced (a save putting a gourd back)
    internal PropHome Home => home;
    internal void MarkFilled() { MarkFilledAt(0); }

    // A tower's slots (numbered from 0 here): its gourd homes, and marking one filled without onGourdPlaced
    internal int HomeCount => homes.Count;
    internal PropHome HomeAt(int slot) { return slot >= 0 && slot < homes.Count ? homes[slot] : null; }
    internal int SlotOfHome(PropHome h) {
        if (h == null) return -1;
        for (int i = 0; i < homes.Count; i++) if (homes[i] != null && homes[i].Pointer == h.Pointer) return i;
        return -1;
    }
    internal bool SlotFree(int slot) { return slot >= 0 && slot < filled.Count && !filled[slot]; }
    internal void MarkFilledAt(int slot) {
        if (slot >= 0 && slot < filled.Count) filled[slot] = true;
        bool all = filled.Count > 0;
        foreach (bool b in filled) if (!b) all = false;
        if (all) hasGourd = true;
    }

    private void OnDestroy() { all.Remove(this); }
}

} // namespace BigPuzzleSDK
