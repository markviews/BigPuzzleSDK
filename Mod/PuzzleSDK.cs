using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// What a puzzle is, for the modded gourd tower. Must stay identical, in the same order, to the
// enum in the Unity SDK.
public enum PuzzleType { Puzzle, Tower, None }

// Runtime (mod) version of the puzzle's main class. Goes on the puzzle's root object.
// Runs the puzzle's start/stop (driven by the start switches), Win(), and the creator's Log().
public class PuzzleSDK : MonoBehaviour {
    public PuzzleSDK(IntPtr ptr) : base(ptr) { }

    // The exporter adds a plugin class to every puzzle code DLL; its Load() calls this with itself,
    // which registers the DLL it is in.
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public static void RegisterAssemblyOf(object anyObject) { if (anyObject != null) PuzzleLoader.RegisterAssembly(anyObject.GetType().Assembly); }

    // Every player of the lobby, read-only: the host first, then by when they joined; the same order on every PC.
    // A player who leaves stays in their place with isOnline false (and comes back to it if they rejoin).
    public static IReadOnlyList<PuzzlePlayer> players { [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp] get { return PlayerRoster.View; } }

    internal bool won;     // true once Win() has been called
    internal bool running; // true between StartPuzzle() and StopPuzzle()

    // Read-only for scripts
    public bool IsWon => won;
    public bool IsRunning => running;

    // Set in the Inspector; the names must match the Unity-side fields.
    // Packs made before the root object's own position was used only; new puzzles spawn where the root sits in Unity
    internal Vector3 spawnPuzzleLocation;   // world position the puzzle's root is placed at
    internal Vector3 spawnPuzzleRotation;   // world rotation of the puzzle's root, in degrees (x, y, z)
    internal Transform debugTeleport;    // F1 teleports the local player here (testing only)
    internal List<Transform> testSpawns = new List<Transform>();   // test sessions: test player n starts at entry n (see TestSession)

    // Set in the Inspector: what this puzzle is (not used yet: for the modded gourd tower)
    internal PuzzleType puzzleType = PuzzleType.Puzzle;

    // Set in the Inspector: the colour of this puzzle's gourd (teal unless the creator picked another)
    internal Color gourdColor = ModGourd.Teal;

    // The gourd colour of the puzzle that owns this object. Looked up through the root (not PuzzleSDK.all), because the
    // gourd is set up while the puzzle is still asleep, before any PuzzleSDK has run Awake.
    internal static Color GourdColorOf(Transform t) {
        try {
            Component c = t != null ? t.root.GetComponentInChildren(Il2CppType.Of<PuzzleSDK>(), true) : null;
            PuzzleSDK p = c != null ? c.TryCast<PuzzleSDK>() : null;
            if (p != null) { Color color = p.gourdColor; color.a = 1f; return color; }
        } catch (Exception) { }
        return ModGourd.Teal;
    }

    // The puzzle's permanent id (from its pack), set by the loader: what the save file is keyed by
    internal string packId;

    // A save says this puzzle was won before: IsWon is true from the start, with no events
    internal void RestoreWon() { won = true; }

    // Filled in by the loader from the UnityEvents wired up in the Inspector (optional)
    private PuzzleEvent onPuzzleStart;
    private PuzzleEvent onPuzzleStop;
    private PuzzleEvent onWin;

    internal static readonly List<PuzzleSDK> all = new List<PuzzleSDK>();
    private void Awake() { all.Add(this); }

    // At spawn the puzzle is stopped, so onPuzzleStop fires once on the first frame: everything
    // wired to it starts in its "stopped" state. (Switches fire their own starting events too.)
    // Every PC fires this one for itself, so players who join later start the same way.
    private bool spawnEventFired;
    private bool dealt;   // a puzzle with no start switch has dealt its tiles
    private bool loadDealt;   // the displays with Clear On Stop off have been filled in
    private void Update() {
        // A puzzle with no start switch never "starts": it deals its tiles once, as soon as everything can sync
        if (!dealt && IsHost && !HasStartSwitch(transform) && PuzzlePile.AllReady(transform)) {
            dealt = true;
            PuzzlePile.Deal(transform);
        }
        // Displays that keep their picture when the puzzle stops (Clear On Stop off) are filled in at load, before any start
        if (!loadDealt && IsHost && PuzzlePile.AllReady(transform)) {
            loadDealt = true;
            if (HasStartSwitch(transform)) PuzzlePile.DealDisplays(transform, d => !d.ClearOnStop);
        }
        if (spawnEventFired) return;
        spawnEventFired = true;
        if (onPuzzleStop != null) onPuzzleStop.InvokeLocal();
    }
    private void OnDestroy() {
        all.Remove(this);
    }

    // Whether the puzzle that owns this object is switched on. A puzzle with no start switch is always
    // on; with one, it is on between StartPuzzle() and StopPuzzle() (Win() does not stop it).
    // The puzzle (PuzzleSDK) that owns this object, or null
    public static PuzzleSDK Of(Transform t) {
        if (t == null) return null;
        int root = t.root.GetInstanceID();
        foreach (PuzzleSDK p in all)
            if (p != null && p.transform.root.GetInstanceID() == root) return p;
        return null;
    }

    internal static bool HasStartSwitch(Transform t) {
        if (t == null) return false;
        int root = t.root.GetInstanceID();
        foreach (PuzzleStartSwitch s in PuzzleStartSwitch.all)
            if (s != null && s.TogglesPuzzle && s.transform.root.GetInstanceID() == root) return true;
        return false;
    }

    internal static bool IsOnFor(Transform t) {
        if (t == null) return true;
        int root = t.root.GetInstanceID();
        if (!HasStartSwitch(t)) return true;
        foreach (PuzzleSDK p in all)
            if (p != null && p.transform.root.GetInstanceID() == root) return p.running;
        return true;
    }

    // Starts the puzzle, as if a player had flipped the Start Switch on: every Start Switch in this puzzle is moved in the
    // world (for every player) and onPuzzleStart fires on every PC. Host only. Does nothing if it is already running. A puzzle
    // needs a Start Switch for this; without one it never starts or stops.
    public void StartPuzzle() { SetRunning(true); }

    // Stops the puzzle, as if a player had flipped the Start Switch back: the switches move and onPuzzleStop fires on every PC.
    // Host only. Does nothing if it is not running.
    public void StopPuzzle() { SetRunning(false); }

    internal void SetRunning(bool want, bool callSwitchEvents = true) {
        if (!IsHost) return;   // the host decides for everyone
        if (running == want) return;
        int myRoot = transform.root.GetInstanceID();
        var mine = new List<PuzzleStartSwitch>();
        foreach (PuzzleStartSwitch s in PuzzleStartSwitch.all.ToArray())
            if (s != null && s.TogglesPuzzle && s.transform.root.GetInstanceID() == myRoot) mine.Add(s);
        if (mine.Count == 0) return;   // no Start Switch: nothing to move or sync, so nothing happens
        foreach (PuzzleStartSwitch s in mine)
            if (!s.CanFlip) return;   // not ready yet (it reads its default position half a second after spawning)

        // The switches move in the world first, so what players see matches the state; the other players' own switches
        // then start or stop their PCs. The host does it here, since its own switches were moved by this call.
        foreach (PuzzleStartSwitch s in mine) s.FlipFromScript(want, callSwitchEvents);
        if (want) RunStart(); else RunStop();
    }

    // Starts the puzzle on this PC. The start switch calls this on every PC; creators react through onPuzzleStart.
    internal void RunStart() {
        if (running) return;
        running = true;
        SetLiveSignals(true);
        // Each display and answer speaker takes a different tile from the puzzle (the host deals; it reaches everyone)
        PuzzlePile.Deal(transform);
        PuzzleCounter.PuzzleStarted(transform);   // counters pick their numbers and blink
        if (onPuzzleStart != null) onPuzzleStart.Invoke();
    }

    // Every live signal in this puzzle is lit while the puzzle is running
    private void SetLiveSignals(bool lit) {
        int myRoot = transform.root.GetInstanceID();
        foreach (PuzzleLiveSignal signal in PuzzleLiveSignal.all.ToArray())
            if (signal != null && signal.FollowsPuzzle && signal.transform.root.GetInstanceID() == myRoot) signal.SetOn(lit);
    }

    // Stops the puzzle on this PC. Called by the start switch on every PC when it is flipped back.
    internal void RunStop() {
        if (!running) return;
        running = false;
        SetLiveSignals(false);
        PuzzlePile.Clear(transform);   // displays go blank, answer speakers go quiet
        PuzzleCounter.PuzzleStopped(transform);   // counters stop blinking
        if (onPuzzleStop != null) onPuzzleStop.Invoke();
    }

    // True on the PC that runs the puzzle: the host, or a single-player game. Every player runs
    // the puzzle's events, but only the host's calls to SDK functions that change the puzzle
    // count (they reach everyone through the SDK's sync); on other players' PCs those calls are
    // ignored. Check this in your own code before deciding anything (e.g. with Random) that
    // every player has to agree on.
    public static bool IsHost { get { return PuzzleEvent.RunsHere; } }

    // The puzzle is solved: release every gourd vice and fire every confetti in this puzzle,
    // then fire onWin. The puzzle keeps running: players stop it themselves by flipping the start switch back.
    public void Win() { Win(true); }

    internal void Win(bool celebrate) {   // without confetti: a skipped puzzle
        if (!IsHost) return;   // the host wins for everyone
        if (won) return;
        won = true;

        int myRoot = transform.root.GetInstanceID();
        int count = 0;
        foreach (PuzzleGourdVice vice in PuzzleGourdVice.all.ToArray()) {
            if (vice == null || vice.transform.root.GetInstanceID() != myRoot) continue;
            vice.Release();
            count++;
        }
        if (celebrate) foreach (PuzzleConfetti confetti in PuzzleConfetti.all.ToArray()) {
            if (confetti == null || confetti.transform.root.GetInstanceID() != myRoot) continue;
            confetti.Fire();
        }

        if (onWin != null) onWin.Invoke();
    }
}

} // namespace BigPuzzleSDK
