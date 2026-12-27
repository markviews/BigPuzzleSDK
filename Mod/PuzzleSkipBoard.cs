using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Mirror;
using UnityEngine;

namespace BigPuzzleSDK {

// The game's "Skip this one?" board. Two players hold its two buttons at once and the puzzle is skipped: it counts as
// won, and its gourd lies on the Pillow. Like the game's boards it only shows when the save has skip boards switched on
// (the game tells every player when they join). The buttons and their lights are the game's own.
public class PuzzleSkipBoard : PuzzleVanillaCopy {
    public PuzzleSkipBoard(IntPtr ptr) : base(ptr) { }

    // Filled in by the loader from the UnityEvent wired up in the Inspector (optional)
    private PuzzleEvent onSkipped;

    private readonly List<TrackedPeckState> buttons = new List<TrackedPeckState>();
    private Transform contents;      // everything you see of the board
    private bool started, shown;
    private float nextCheck;

    internal void SetupBoard(GameObject copy) {
        contents = copy.transform.Find("SkipAidContents");
        // This one sends the game's own gourd to the game's own pillow
        var doomed = new List<Component>();
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<PeckEffectPropToHome>(), true)) if (c != null) doomed.Add(c);
        foreach (Component c in doomed) UnityEngine.Object.DestroyImmediate(c);

        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<TrackedPeckState>(), true)) {
            TrackedPeckState st = c != null ? c.TryCast<TrackedPeckState>() : null;
            if (st == null || st.name != "ButtonSystem") continue;
            buttons.Add(st);
            StateMirrors.HoldStates.Add(st.Pointer);
        }
        if (buttons.Count != 2) Plugin.log.LogWarning($"[PuzzleSkipBoard] '{name}': expected 2 buttons on the game's skip board, found {buttons.Count}. It can't skip the puzzle.");
    }

    private void Show(bool on) {
        shown = on;
        if (contents != null) contents.gameObject.SetActive(on);
    }

    internal void Watch() {
        if (!started) {
            started = true;
            Show(SkipAidToggler.skipAidsActive);
        }
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 0.05f;
        if (SkipAidToggler.skipAidsActive != shown) Show(SkipAidToggler.skipAidsActive);
        if (!PuzzleSDK.IsHost || !shown || buttons.Count != 2) return;
        foreach (TrackedPeckState b in buttons)
            if (b == null || !PeckValue.TryRead(b, out int v) || v != 1) return;
        nextCheck = Time.time + 1f;
        Skip();
    }

    // Host: the gourd goes to the pillow first, then the puzzle is won without confetti
    private void Skip() {
        PuzzleSDK sdk = transform.root.GetComponentInChildren<PuzzleSDK>(true);
        if (sdk == null || sdk.IsWon) return;
        PuzzlePillow pillow = PuzzleHider.FirstShown<PuzzlePillow>(sdk);
        bool placed = pillow != null && GourdTo(sdk, pillow);
        Plugin.log.LogInfo($"[PuzzleSkipBoard] '{transform.root.name}' was skipped" + (placed ? ", its gourd is on the pillow" : ""));
        if (placed) pillow.Puff();
        sdk.Win(false);   // with no pillow, the vice lets its gourd go as on a win
        if (onSkipped != null) onSkipped.Invoke();
    }

    // False if there is no gourd to move, or players have already taken it out. The pillow comes first, so the gourd lands on it.
    private static bool GourdTo(PuzzleSDK sdk, PuzzlePillow pillow) {
        Vector3 spot = pillow.transform.position + Vector3.up * 0.5f;
        int root = sdk.transform.root.GetInstanceID();
        foreach (PuzzleGourdVice vice in PuzzleGourdVice.all) {
            if (vice == null || vice.transform.root.GetInstanceID() != root) continue;
            if (vice.HasLaunched) return false;
            pillow.Show();
            return vice.SkipTo(spot);
        }
        PuzzleBox box = PuzzleBox.HolderOf(sdk.transform.root);
        if (box != null) {
            if (box.GourdTaken) return false;
            pillow.Show();
            return box.SkipTo(spot);
        }
        PuzzleVanillaItem parcel = PuzzleVanillaItem.ParcelHolderOf(sdk.transform.root);
        if (parcel == null || parcel.ParcelGourdTaken) return false;
        pillow.Show();
        return parcel.ParcelPlaceGourdAt(spot);
    }
}

} // namespace BigPuzzleSDK
