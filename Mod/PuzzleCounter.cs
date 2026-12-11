using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using static PropertyBlockHelper;

namespace BigPuzzleSDK {

// Runtime (mod) version of the SDK's PuzzleCounter: one of the blinking boxes on a pole from the game's Perspective Counting puzzle.
// It copies the game's own box and pole, but not the game's controller, so nothing blinks until this component says so.
//
// The box is run by two of the game's synced states, so every player sees the same thing:
//   the light state: 0 off, 1 warmup light, 2 playback light (and its humming sound)
//   the pulse state: flipped between 0 and 1 for each blink (each change plays the game's own animation once)
// The host decides the number of blinks and when they happen; other players get the states from the host.
public class PuzzleCounter : PuzzleVanillaCopy {
    public PuzzleCounter(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector (filled in by the loader); the names must match the Unity-side fields
    internal int min = 1;
    internal int max = 5;
    internal float countSeconds = 30f;   // how long the whole count lasts (the game's own is 30 s)
    internal bool runOnPuzzleStart = true;   // picks a number, blinks, and stops with the puzzle
    internal Color color = new Color(0.196f, 0.345f, 0.769f, 1f);
    internal Color stripeColor = new Color(0.376f, 0.212f, 0.114f, 1f);   // the stripe round the pole

    private static readonly Color gameBlue = new Color(0.196f, 0.345f, 0.769f, 1f);
    private static readonly Color gameBrown = new Color(0.376f, 0.212f, 0.114f, 1f);

    private static bool Same(Color a, Color b) { return Mathf.Abs(a.r - b.r) < 0.004f && Mathf.Abs(a.g - b.g) < 0.004f && Mathf.Abs(a.b - b.b) < 0.004f; }

    // The game's counters share one 30 s playback: 60 slots of 0.5 s, starting 3 s after they are told to. Each one blinks in a few random slots
    // of it, and they all go dark together when it ends. Ours do the same.
    private const float FirstDelay = 3.0f;    // wait before the first slot
    private const float SlotLength = 0.5f;    // one slot
    private const int MinGapSlots = 3;        // blinks are at least this many slots apart, so each one can be counted
    private const float LastDelay = 0.0f;     // the light goes off when the last slot ends

    private TrackedPeckState pulseState, lightState;
    private SyncedValue syncCount;
    private int count;
    private bool blinking;
    private int remaining;
    private int pulseValue;     // the pulse state flips between 0 and 1 and every change is one blink, so it is never set back by itself
    private float startedAt;
    private float[] blinkTimes = new float[0];
    private int nextBlink;
    private int phase;          // 0: a blink is next, 1: the pulse is up and goes down next
    private float nextAt;
    private bool startRequested, stopRequested, startedOnce;
    private float bornAt;

    // Read-only for scripts
    public int Count => count;
    public int Min => Mathf.Clamp(min, 0, 80);
    public float CountSeconds => Mathf.Clamp(countSeconds, 5f, 120f);
    private int Slots => Mathf.Max(1, Mathf.RoundToInt(CountSeconds / SlotLength));
    private int MostThatFit => (Slots - 1) / MinGapSlots + 1;   // 20 in the game's 30 s
    public int Max => Mathf.Clamp(max, Min, Mathf.Max(Min, MostThatFit));
    public bool IsBlinking => blinking;

    // Called while the copy is still asleep
    internal void SetupCounter(GameObject copy) {
        pulseState = StateOn(FindDeep(copy.transform, "PulseFlasherLogic"));
        lightState = StateOn(FindDeep(copy.transform, "PulseFlasherActiveLogic"));
        if (pulseState == null || lightState == null)
            Plugin.log.LogWarning($"[PuzzleCounter] The copy for '{name}' is missing its {(pulseState == null ? "PulseFlasherLogic" : "PulseFlasherActiveLogic")}, so it cannot blink.");
        ApplyColor(copy);
        syncCount = new SyncedValue(transform, "counter count " + name);
    }

    internal void StartCounter() {
        bornAt = Time.time;
        if (syncCount == null) return;
        syncCount.onChanged = v => { count = v; };   // other players: the host's number
        syncCount.Register();
    }

    private static TrackedPeckState StateOn(Transform t) {
        if (t == null) return null;
        Component c = t.GetComponent(Il2CppType.Of<TrackedPeckState>());
        return c != null ? c.TryCast<TrackedPeckState>() : null;
    }

    private static Transform FindDeep(Transform parent, string childName) {
        for (int i = 0; i < parent.childCount; i++) {
            Transform child = parent.GetChild(i);
            if (child.name == childName) return child;
            Transform deeper = FindDeep(child, childName);
            if (deeper != null) return deeper;
        }
        return null;
    }

    // The box gets the colour, the pole a darker shade of it, and the stripe round the pole its own colour
    private void ApplyColor(GameObject copy) {
        bool bodyOwn = Same(color, gameBlue), stripeOwn = Same(stripeColor, gameBrown);
        if (bodyOwn && stripeOwn) return;
        int changedCount = 0;
        string seen = "";
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<PropertyBlockHelper>(), true)) {
            PropertyBlockHelper h = c != null ? c.TryCast<PropertyBlockHelper>() : null;
            if (h == null || h.targetRenderer == null) continue;
            bool pole = h.targetRenderer.name.Contains("pole");
            bool box = h.targetRenderer.name.Contains("case");
            if (!pole && !box) continue;
            bool stripe = pole && h.targetSubmesh == 1;   // the pole's second part is the stripe
            if (stripe ? stripeOwn : bodyOwn) continue;
            float shade = pole ? 0.6f : 1f;
            Color wanted = stripe ? stripeColor : new Color(color.r * shade, color.g * shade, color.b * shade, 1f);
            try {
                var cols = h.colorSettings;
                bool changed = false;
                for (int i = 0; cols != null && i < cols.Count; i++) {
                    ColorSetting cs = cols[i];
                    string prop = cs.propertyName ?? "";
                    seen += prop + " ";
                    if (prop == "_RColor" || prop == "_Color" || prop == "_TintColor") {
                        cs.color = new Color(wanted.r, wanted.g, wanted.b, cs.color.a);
                        cols[i] = cs;
                        changed = true;
                    }
                }
                if (changed) { h.Refresh(); changedCount++; }
            } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleCounter] '{name}': could not colour '{h.name}' ({ex.GetType().Name}: {ex.Message})."); }
        }
        if (changedCount == 0) Plugin.log.LogWarning($"[PuzzleCounter] '{name}': found no colour to change, so Color does nothing (the game's colour settings are: {seen.Trim()}).");
    }

    // Called by the puzzle on every PC when it starts / stops; the host acts on it in Watch()
    internal static void PuzzleStarted(Transform root) { Signal(root, true); }
    internal static void PuzzleStopped(Transform root) { Signal(root, false); }
    private static void Signal(Transform t, bool start) {
        if (t == null) return;
        int id = t.root.GetInstanceID();
        Plugin.log.LogInfo($"[PuzzleCounter] puzzle '{t.root.name}' {(start ? "started" : "stopped")}.");
        foreach (PuzzleVanillaCopy c in all.ToArray()) {
            PuzzleCounter counter = c as PuzzleCounter;
            if (counter == null || counter.transform.root.GetInstanceID() != id) continue;
            if (start) { counter.startRequested = true; counter.startedOnce = true; }
            else counter.stopRequested = true;
        }
    }

    // The total of every Counter in the puzzle (not hidden ones); false when there are none
    internal static bool TotalFor(Transform t, out int total) {
        total = 0;
        if (t == null) return false;
        int id = t.root.GetInstanceID();
        bool any = false;
        foreach (PuzzleVanillaCopy c in all.ToArray()) {
            PuzzleCounter counter = c as PuzzleCounter;
            if (counter == null || counter.transform.root.GetInstanceID() != id || PuzzleHider.IsHidden(counter.transform)) continue;
            total += counter.count;
            any = true;
        }
        return any;
    }

    // Called from Update every frame, on every PC
    internal void Watch() {
        if (!PuzzleSDK.IsHost || pulseState == null || lightState == null) return;

        // Nothing starts just because it loaded: it blinks when the puzzle starts or when a script/event tells it to
        if (stopRequested) {
            stopRequested = false;
            if (runOnPuzzleStart) StopBlink();
        }
        if (startRequested) {
            startRequested = false;
            if (runOnPuzzleStart) BlinkRandom();
        }

        if (!blinking) return;
        float since = Time.time - startedAt;
        if (nextBlink < blinkTimes.Length && since >= blinkTimes[nextBlink]) {
            nextBlink++;
            remaining = blinkTimes.Length - nextBlink;
            pulseValue = 1 - pulseValue;   // every change of the state is one blink of the game's pulse
            Apply(pulseState, pulseValue);
        }
        if (since >= FirstDelay + Slots * SlotLength + LastDelay) {
            Apply(lightState, 0);
            blinking = false;
        }
    }

    private void Apply(TrackedPeckState state, int value) {
        try { state.SetState(value); }
        catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleCounter] '{name}' could not change its state ({ex.GetType().Name}: {ex.Message})."); }
    }

    // ---- Callable from code or from an Inspector event ----

    // Host only. Blinks that many times (kept at 0 or more) and sets Count to it. Starts again if it is already blinking.
    public void Blink(int times) {
        if (!PuzzleSDK.IsHost) return;
        count = Mathf.Max(0, times);
        if (syncCount != null) syncCount.Push(count);
        StartBlinking();
    }

    // Host only. Picks a number from Min to Max (both included), sets Count to it and blinks that many times.
    public void BlinkRandom() {
        int picked = UnityEngine.Random.Range(Min, Max + 1);
        Plugin.log.LogInfo($"[PuzzleCounter] '{name}' (puzzle '{transform.root.name}') picked {picked} from {Min} to {Max}. Asked by: {Caller()}");
        Blink(picked);
    }

    // Host only. Blinks Count times again (the number of the last blink).
    public void BlinkSame() {
        Blink(count);
    }

    private static string Caller() {
        try {
            string[] lines = new System.Diagnostics.StackTrace(2, false).ToString().Split('\n');
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < lines.Length && i < 5; i++) sb.Append(lines[i].Trim()).Append(" < ");
            return sb.ToString();
        } catch (Exception) { return "?"; }
    }

    private void StartBlinking() {
        if (pulseState == null || lightState == null) return;
        Apply(lightState, 2);
        remaining = count;
        blinkTimes = PickTimes(count);
        nextBlink = 0;
        startedAt = Time.time;
        Plugin.log.LogInfo($"[PuzzleCounter] '{name}' starts: blinking {count} time(s) (Min {Min}, Max {Max}, Count is also what the puzzle's total uses).");
        phase = 0;
        blinking = true;
    }

    // Random slots of the playback, at least MinGapSlots apart, in time order
    private float[] PickTimes(int n) {
        int slots = Slots;
        n = Mathf.Min(n, MostThatFit);
        // Pick n slots from the room left after reserving the gaps, then spread them back out
        int room = slots - (n - 1) * (MinGapSlots - 1);
        var picks = new List<int>();
        while (picks.Count < n) { int s = UnityEngine.Random.Range(0, room); if (!picks.Contains(s)) picks.Add(s); }
        picks.Sort();
        var times = new float[n];
        for (int i = 0; i < n; i++) times[i] = FirstDelay + (picks[i] + i * (MinGapSlots - 1)) * SlotLength;
        return times;
    }

    // Host only. Stops blinking and turns the light off.
    public void StopBlink() {
        if (!PuzzleSDK.IsHost) return;
        blinking = false;
        remaining = 0;
        phase = 0;
        if (lightState != null) Apply(lightState, 0);
    }
}

} // namespace BigPuzzleSDK
