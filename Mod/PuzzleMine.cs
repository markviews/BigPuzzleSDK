using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// Runtime (mod) version of the SDK's PuzzleMine: a capsule from the game's memory bombs puzzle. It holds either a mine or a
// harmless bubble; Open() cracks the capsule and shows which. Close() closes it and re-arms the poke button, so the puzzle can start over.
// The game's own capsule, lights and sounds are used. Its own poke button is left out: the PuzzlePokeButton under this object is the button.
//
// The capsule is run by two of the game's synced states, so every player sees the same thing:
//   the mine's state:   0 inactive, 1 primed (closed, yellow light), 2 safe (open), 3 exploded (open)
//   the contents state: 0 safe, 1 mine
public class PuzzleMine : MonoBehaviour {
    public PuzzleMine(IntPtr ptr) : base(ptr) { }

    private const string ExactPath = GameRefs.Mine.ExactPath;
    private const string TemplateName = GameRefs.Mine.TemplateName;
    private const string PreferredPath = GameRefs.Mine.PreferredPath;
    private const string CopyName = "VanillaMine";
    private static readonly string[] DisabledChildren = GameRefs.Mine.DisabledChildren;

    private const int Primed = 1, Safe = 2, Exploded = 3;

    internal static readonly List<PuzzleMine> all = new List<PuzzleMine>();

    private TrackedPeckState mineState;       // the capsule: closed / open
    private TrackedPeckState contentsState;   // what is inside: bubble / mine
    private readonly List<PeckSwitch> switches = new List<PeckSwitch>();
    private readonly List<TrackedPeckState> states = new List<TrackedPeckState>();
    private List<ushort> ticketIds = new List<ushort>();   // this copy's network ids (see Tickets in Plugin.cs)

    // What the host wants; applied to the game's states in Update, once everything is awake
    private bool mine;
    private int wantMine = Primed;
    private int appliedMine = -1, appliedContents = -1;

    // Read-only for scripts
    // Read from the game's own synced states, so they are right on every PC (not only the one that called SetMine() / Open())
    public bool IsMine {
        get {
            if (PeckValue.TryRead(contentsState, out int v)) return v == 1;
            return mine;
        }
    }
    public bool IsOpen {
        get {
            if (PeckValue.TryRead(mineState, out int v)) return v == Safe || v == Exploded;
            return wantMine != Primed;
        }
    }

    internal bool IsReady => mineState != null && contentsState != null;

    // Called by the loader while the puzzle is still inactive
    internal void SetupMine(int index) {
        var log = Plugin.log;

        if (GetComponentInParent(Il2CppType.Of<PuzzleMineField>(), true) == null)
            log.LogWarning($"[PuzzleMine] '{name}' isn't inside a Mine Field, so nothing picks whether it is a mine for you and it never counts toward a win. Put it inside one, or call SetMine() yourself.");
        GameObject template = Templates.Find(ExactPath);
        if (template == null) {
            // Not at its known path: search every loaded object instead (slow)
            foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<CapsuleBomb>())) {
                CapsuleBomb candidate = obj.TryCast<CapsuleBomb>();
                if (candidate == null || !candidate.gameObject.scene.IsValid()) continue;   // a prefab, not in the world
                string path = PathOf(candidate.transform);
                if (path.Contains(CopyName)) continue;   // skip our own copies
                if (template == null) template = candidate.gameObject;
                if (path.Contains(PreferredPath)) { template = candidate.gameObject; break; }
            }
            Templates.FoundBySearch(this, null, ExactPath, template);
        }
        if (template == null) {
            log.LogWarning($"[PuzzleMine] No vanilla '{TemplateName}' is loaded, so '{name}' has nothing to copy.");
            return;
        }

        Vector3 templateScale = template.transform.lossyScale;

        GameObject copy = Templates.Clone(template, transform);
        copy.name = CopyName;
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = Quaternion.identity;

        // Keep the vanilla mine's own world size whatever the creator's objects are scaled to
        Vector3 parentScale = transform.lossyScale;
        copy.transform.localScale = new Vector3(
            Mathf.Approximately(parentScale.x, 0f) ? templateScale.x : templateScale.x / parentScale.x,
            Mathf.Approximately(parentScale.y, 0f) ? templateScale.y : templateScale.y / parentScale.y,
            Mathf.Approximately(parentScale.z, 0f) ? templateScale.z : templateScale.z / parentScale.z);

        // Switch off the game's own poke button (and the relays that drive it) before the copy wakes up, so they never register
        foreach (string childName in DisabledChildren) {
            Transform child = FindDeep(copy.transform, childName);
            if (child != null) child.gameObject.SetActive(false);
        }
        copy.SetActive(true);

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

        Transform mineT = FindDeep(copy.transform, "MineSystem");
        Transform contentsT = FindDeep(copy.transform, "ContentsSystem");
        mineState = StateOn(mineT);
        contentsState = StateOn(contentsT);
        if (mineState == null || contentsState == null) {
            log.LogWarning($"[PuzzleMine] The copy for '{name}' has no {(mineState == null ? "MineSystem" : "ContentsSystem")}.");
            return;
        }

        // Everything that carries a network id must get its own, or the copy would act on the vanilla mine it was copied from.
        // Only parts that are still active are collected (the game's own poke button is off).
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<PeckSwitch>(), false)) {
            PeckSwitch sw = c != null ? c.TryCast<PeckSwitch>() : null;
            if (sw != null) switches.Add(sw);
        }
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<TrackedPeckState>(), false)) {
            TrackedPeckState st = c != null ? c.TryCast<TrackedPeckState>() : null;
            if (st != null) states.Add(st);
        }
        ticketIds = Tickets.Allocate(switches.Count + states.Count);
        AssignTickets(false);
    }

    private static TrackedPeckState StateOn(Transform t) {
        if (t == null) return null;
        Component c = t.GetComponent(Il2CppType.Of<TrackedPeckState>());
        return c != null ? c.TryCast<TrackedPeckState>() : null;
    }

    // Finds a child by name at any depth (Transform.Find only looks at direct children)
    private static Transform FindDeep(Transform parent, string childName) {
        for (int i = 0; i < parent.childCount; i++) {
            Transform child = parent.GetChild(i);
            if (child.name == childName) return child;
            Transform deeper = FindDeep(child, childName);
            if (deeper != null) return deeper;
        }
        return null;
    }

    private static string PathOf(Transform t) {
        string path = t.name;
        for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
        return path;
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
            Plugin.log.LogWarning($"[PuzzleMine] id registration failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private void Start() {
        all.Add(this);
        AssignTickets(true);
    }

    private void OnDestroy() { all.Remove(this); }

    // The host puts the game's states where it wants them (contents first, so an opening capsule already shows the right thing);
    // other players get them from the host
    private void Update() {
        if (!IsReady || !PuzzleSDK.IsHost) return;
        int contents = mine ? 1 : 0;
        if (appliedContents != contents) {
            appliedContents = contents;
            Apply(contentsState, contents, "contents");
        }
        if (appliedMine != wantMine) {
            appliedMine = wantMine;
            Apply(mineState, wantMine, "capsule");
        }
    }

    private void Apply(TrackedPeckState state, int value, string what) {
        try { state.SetState(value); }
        catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleMine] '{name}' could not set its {what} ({ex.GetType().Name}: {ex.Message})."); }
    }

    // ---- Callable from code or from an Inspector event ----

    // Host only: what is inside reaches everyone from the host. Can be called any time; a capsule that is already open shows the change.
    public void SetMine(bool value) {
        if (!PuzzleSDK.IsHost) return;
        mine = value;
    }

    // Host only. Opens the capsule: a mine goes off, a harmless bubble pops out. Call it from the PuzzlePokeButton's On Pressed (the prefab does).
    public void Open() {
        if (!PuzzleSDK.IsHost) return;
        wantMine = mine ? Exploded : Safe;
    }

    // Host only. Closes the capsule and makes its poke button pressable again.
    public void Close() {
        if (!PuzzleSDK.IsHost) return;
        wantMine = Primed;
        PuzzlePokeButton button = GetComponentInChildren<PuzzlePokeButton>(true);
        if (button != null) button.SetClickable(true);
    }
}

// Runtime (mod) version of the SDK's PuzzleMineField: picks which of the Mines under it are mines, so the creator doesn't have to.
// Exactly that share of them (rounded) is chosen at random, when the puzzle starts, and again on every Scramble().
public class PuzzleMineField : MonoBehaviour {
    public PuzzleMineField(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector (filled in by the loader); the name must match the Unity-side field
    internal float minePercent = 25f;

    private List<PuzzleProgressBar> progressBars;   // safe mines opened out of all safe mines
    private PuzzleEvent onSuccess;                  // every safe mine is open
    private PuzzleEvent onFail;                     // a mine was opened

    private bool started;
    private bool ended;           // this round already succeeded or failed
    private int lastOpenSafe = -1;

    private void Update() {
        if (!PuzzleSDK.IsHost) return;   // other players get the result from the host
        var mines = MinesUnder();
        if (!started) {
            foreach (PuzzleMine m in mines) if (!m.IsReady) return;   // wait until every mine is set up
            started = true;
            Scramble();
            return;
        }
        Watch(mines);
    }

    // Counts the safe mines that are open and reports the round's result once
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void Watch(List<PuzzleMine> mines) {
        int safe = 0, openSafe = 0;
        bool mineOpen = false;
        foreach (PuzzleMine m in mines) {
            if (m.IsMine) { if (m.IsOpen) mineOpen = true; }
            else { safe++; if (m.IsOpen) openSafe++; }
        }
        if (openSafe != lastOpenSafe) {
            lastOpenSafe = openSafe;
            if (progressBars != null) foreach (PuzzleProgressBar bar in progressBars) if (bar != null) bar.SetProgress(openSafe);
        }
        if (mineOpen == false && openSafe == 0) ended = false;   // everything was closed again: a new round
        if (ended) return;
        if (mineOpen) {
            ended = true;
            if (progressBars != null) foreach (PuzzleProgressBar bar in progressBars) if (bar != null) bar.Fail();
            if (onFail != null) onFail.Invoke();
        } else if (safe > 0 && openSafe >= safe) {
            ended = true;
            if (onSuccess != null) onSuccess.Invoke();
        }
    }

    private void ResetBars(int safe) {
        lastOpenSafe = -1;
        ended = false;
        if (progressBars != null) foreach (PuzzleProgressBar bar in progressBars) if (bar != null) { bar.SetTotal(Math.Max(1, safe)); bar.Reset(); }
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private List<PuzzleMine> MinesUnder() {
        var list = new List<PuzzleMine>();
        foreach (PuzzleMine m in GetComponentsInChildren<PuzzleMine>(true)) {
            if (m == null || PuzzleHider.IsHidden(m.transform)) continue;
            list.Add(m);
        }
        return list;
    }

    // ---- Callable from code or from an Inspector event ----

    // Host only. Picks the mines again, at random.
    public void Scramble() {
        if (!PuzzleSDK.IsHost) return;
        var mines = MinesUnder();
        int mineCount = Mathf.Clamp(Mathf.RoundToInt(mines.Count * Mathf.Clamp(minePercent, 0f, 100f) / 100f), 0, mines.Count);
        // Shuffle, then the first few are mines
        for (int i = mines.Count - 1; i > 0; i--) {
            int j = UnityEngine.Random.Range(0, i + 1);
            PuzzleMine swap = mines[i]; mines[i] = mines[j]; mines[j] = swap;
        }
        for (int i = 0; i < mines.Count; i++) mines[i].SetMine(i < mineCount);
        ResetBars(mines.Count - mineCount);
    }
}

} // namespace BigPuzzleSDK
