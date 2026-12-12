using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Mirror;
using UnityEngine;

namespace BigPuzzleSDK {

// The game's gourd parcel (Kick Up Pits) is a Vanilla Item type (GourdParcel): a box with a gourd trapped inside. It is a
// prop, so players carry it; it opens (the lid animation and sound are the game's own) when it is put in a Gourd Parcel
// Goal. In a Puzzle with no Gourd Vice and no Box, the parcel holds the puzzle's gourd, like a Box does: it comes out
// when the parcel opens, picking it up counts as the puzzle's gourd being taken (saved as held), and it is never put
// back in the parcel. The parcel has no events of its own: the goal has them and saves whether the parcel was opened.
public partial class PuzzleVanillaItem {
    private TrackedPeckState parcelState;   // the parcel's own state: 0 closed, 1 open
    private GameObject parcelGourd;         // the puzzle's gourd inside (null: this parcel holds none)
    private bool parcelHolds;               // this parcel is the puzzle's gourd holder
    private bool parcelGourdTaken;          // host: someone has held the gourd (once true, always true)
    private float parcelNextCheck;

    internal GameObject ParcelGourd => parcelGourd;
    internal bool ParcelGourdTaken => parcelGourdTaken;

    // Whether the parcel is open. The same on every player's PC.
    internal bool ParcelIsOpen {
        get {
            try { return parcelState != null && PeckValue.TryRead(parcelState, out int v) && v == 1; } catch (Exception) { return false; }
        }
    }

    // The parcel that holds the gourd of the puzzle with this root (null: that puzzle's gourd isn't in a parcel)
    internal static PuzzleVanillaItem ParcelHolderOf(Transform root) {
        int id = root.GetInstanceID();
        foreach (PuzzleVanillaCopy c in all) {
            PuzzleVanillaItem item = c as PuzzleVanillaItem;
            if (item != null && item.parcelHolds && item.transform.root.GetInstanceID() == id) return item;
        }
        return null;
    }

    // The parcel whose box is this prop (the goal asks when a prop is put in it)
    internal static PuzzleVanillaItem ParcelOfProp(Prop prop) {
        if (prop == null) return null;
        foreach (PuzzleVanillaCopy c in all) {
            PuzzleVanillaItem item = c as PuzzleVanillaItem;
            if (item == null || item.itemType != PuzzleVanillaItemType.GourdParcel) continue;
            Prop own = item.FirstProp(out ulong id);
            if (own != null && own.Pointer == prop.Pointer) return item;
        }
        return null;
    }

    // Called from SetupItem while the copy is still asleep (before its props are collected)
    private void SetupParcel(GameObject copy) {
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<TrackedPeckState>(), true)) {
            TrackedPeckState st = c != null ? c.TryCast<TrackedPeckState>() : null;
            if (st != null && st.gameObject.name == "OpeningSystem") { parcelState = st; break; }
        }
        if (parcelState == null) Plugin.log.LogWarning($"[PuzzleVanillaItem] '{name}': the parcel's opening part wasn't found, so it can't open.");
        else {
            // The clone inherits the original's state: always start closed
            try {
                PeckContext ctx = parcelState.currentPeckContext;
                ctx.state = 0;
                parcelState.currentPeckContext = ctx;
                PeckContext predicted = parcelState.peckContextForPrediction;
                predicted.state = 0;
                parcelState.peckContextForPrediction = predicted;
            } catch (Exception ex) {
                Plugin.log.LogWarning($"[PuzzleVanillaItem] '{name}': could not reset the parcel: {ex.GetType().Name}: {ex.Message.Split('\n')[0]}");
            }
        }

        GameObject gourd = null;
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Prop>(), true)) {
            if (c != null && c.gameObject.name == "GourdProp") { gourd = c.gameObject; break; }
        }
        if (gourd == null) { Plugin.log.LogWarning($"[PuzzleVanillaItem] '{name}': the parcel's gourd wasn't found."); return; }

        if (!ShouldHoldGourd()) {
            // This parcel holds no gourd (the puzzle's gourd is somewhere else): an empty parcel
            RemoveParcelGourd(gourd);
            return;
        }
        parcelHolds = true;
        parcelGourd = gourd;
        gourd.name = "PuzzleGourd";
        Color gourdColor = PuzzleSDK.GourdColorOf(transform);   // the puzzle's gourd colour (teal unless set)
        ModGourd.Tint(gourd, gourdColor);
        // The gourd-shaped models that sit beside the prop in the closed parcel (what you see through the lid) are coloured too
        Transform kernal = gourd.transform.parent;
        foreach (Transform scope in new[] { kernal, kernal != null ? kernal.parent : null }) {
            if (scope == null) continue;
            foreach (Component c in scope.GetComponentsInChildren(Il2CppType.Of<Transform>(), true)) {
                Transform t = c != null ? c.TryCast<Transform>() : null;
                if (t != null && t.name == "gourd" && !t.IsChildOf(gourd.transform)) ModGourd.Tint(t.gameObject, gourdColor);
            }
        }
    }

    // Only a Puzzle with no Gourd Vice and no Box gets its gourd in a parcel, and only the first parcel
    private bool ShouldHoldGourd() {
        Transform root = transform.root;
        PuzzleSDK sdk = root.GetComponentInChildren<PuzzleSDK>(true);
        if (sdk == null || sdk.puzzleType != PuzzleType.Puzzle) return false;
        if (root.GetComponentsInChildren<PuzzleGourdVice>(true).Length > 0) return false;
        if (root.GetComponentsInChildren<PuzzleBox>(true).Length > 0) return false;
        foreach (PuzzleVanillaItem item in root.GetComponentsInChildren<PuzzleVanillaItem>(true))
            if (item.itemType == PuzzleVanillaItemType.GourdParcel) return item.Pointer == Pointer;
        return false;
    }

    // The gourd, and the gourd-shaped model that sits next to it in the parcel, go
    private static void RemoveParcelGourd(GameObject gourd) {
        try {
            Transform kernal = gourd.transform.parent;   // the holder's kernal: the gourd's model is in it too
            UnityEngine.Object.DestroyImmediate(gourd);
            if (kernal != null) {
                var models = new List<GameObject>();
                foreach (Component c in kernal.GetComponentsInChildren(Il2CppType.Of<Transform>(), true)) {
                    Transform t = c != null ? c.TryCast<Transform>() : null;
                    if (t != null && t != kernal && t.name == "gourd") models.Add(t.gameObject);
                }
                foreach (GameObject model in models) UnityEngine.Object.DestroyImmediate(model);
            }
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleVanillaItem] could not take the gourd out of an empty parcel: {ex.GetType().Name}: {ex.Message.Split('\n')[0]}");
        }
    }

    // Called from Update a few times a second
    internal void WatchParcel() {
        if (itemType != PuzzleVanillaItemType.GourdParcel || Time.time < parcelNextCheck) return;
        parcelNextCheck = Time.time + 0.2f;
        try {
            // Host: held once means taken for good
            if (parcelHolds && !parcelGourdTaken && parcelGourd != null && parcelGourd.activeSelf && PuzzleSDK.IsHost
                && PuzzleSave.WhereIs(parcelGourd) != PuzzleSave.Lost) parcelGourdTaken = true;
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleVanillaItem] '{name}': {ex.GetType().Name}: {ex.Message.Split('\n')[0]}");
            parcelNextCheck = Time.time + 5f;
        }
    }

    // Host only: opens the parcel; the gourd inside can then be taken. (A parcel stays open.)
    internal void ParcelOpen() {
        if (!PuzzleSDK.IsHost || parcelState == null) return;
        try {
            if (!PeckValue.TryRead(parcelState, out int now) || now != 1) parcelState.SetState(1);
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleVanillaItem] '{name}' could not open the parcel: {ex.GetType().Name}: {ex.Message}");
        }
    }

    // ---- The puzzle's gourd (used by the save, like the Box's) ----

    // Host: a gourd that was already taken lies at a spot (a pillow, the spawn area); the parcel is open
    internal bool ParcelPlaceGourdAt(Vector3 position) {
        if (!ParcelTakeOut()) return false;
        parcelGourdTaken = true;
        parcelGourd.transform.position = position;
        parcelGourd.transform.rotation = Quaternion.identity;
        PuzzleGourdVice.FreeGourd(parcelGourd);
        parcelGourd.transform.position = position;
        return true;
    }

    // Host: a gourd that was already taken goes straight into a plinth's slot (the tower)
    internal bool ParcelPlaceGourdIn(PuzzleGourdPlinth plinth) {
        PropHome home = plinth != null ? plinth.Home : null;
        if (home == null || !ParcelTakeOut()) return false;
        parcelGourdTaken = true;
        try {
            Prop gourdProp = parcelGourd.GetComponent<Prop>();
            plinth.MarkFilled();   // before pinning, so the plinth doesn't fire onGourdPlaced
            parcelGourd.transform.position = home.transform.position;
            parcelGourd.transform.rotation = home.transform.rotation;
            gourdProp.ServerSetPinned(home);
            return true;
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleVanillaItem] '{name}' could not put its gourd in '{plinth.name}': {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    // The gourd leaves the parcel for good: open, and out of its holder
    private bool ParcelTakeOut() {
        if (!NetworkServer.active || parcelGourd == null || !parcelGourd.activeSelf) return false;
        ParcelOpen();
        try { parcelGourd.GetComponent<Prop>().ServerSetUnpinned(); } catch (Exception) { }
        return true;
    }
}

// The cradle the parcel goes in (the Kick Up Pits parcel opener). Opens the parcel put in it: the gourd inside is
// released, and the puzzle is won (like a Gourd Vice: hook into the puzzle's On Win). The win is saved with the
// puzzle, and after a reload the parcel is open again.
public class PuzzleGourdParcelGoal : PuzzleVanillaCopy {
    public PuzzleGourdParcelGoal(IntPtr ptr) : base(ptr) { }

    private bool hasParcel;
    private PuzzleVanillaItem placed;       // the parcel in the cradle
    private float nextCheck;

    // The game's plinth under the cradle is part of the Kick Up Pits' combined scenery mesh, whose points sit at the original's
    // place in the world: a copy of it draws the wrong bits of the scenery in the wrong place. The copy is left without it.
    internal void RemoveBatchedScenery(GameObject copy) {
        // The plinth is gone, so its collision goes too (it is a big slab under and behind the cradle, which would be solid with nothing to see)
        var ghosts = new List<Component>();
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Collider>(), true))
            if (c != null && c.name.StartsWith("KUP_cradleplinth")) ghosts.Add(c);
        foreach (Component c in ghosts) UnityEngine.Object.DestroyImmediate(c);
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<MeshRenderer>(), true)) {
            MeshRenderer renderer = c != null ? c.TryCast<MeshRenderer>() : null;
            if (renderer == null) continue;
            MeshFilter filter = renderer.gameObject.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null || !mesh.name.StartsWith("Combined Mesh")) continue;
            renderer.enabled = false;
            UnityEngine.Object.Destroy(renderer);
        }
    }

    // Called from Update a few times a second: has a parcel gone in (or come out)?
    internal void Watch() {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 0.2f;
        Prop pinned = null;
        try {
            foreach (PropHome home in Homes)
                if (home != null && home.pinnedProp != null) { pinned = home.pinnedProp; break; }
        } catch (Exception) { }
        bool now = pinned != null;
        if (now == hasParcel) return;
        hasParcel = now;
        placed = now ? PuzzleVanillaItem.ParcelOfProp(pinned) : null;
        if (placed == null || !PuzzleSDK.IsHost) return;
        // The game's own cradle may open the parcel before this check runs, so whether it is open says nothing:
        // a parcel going in wins the puzzle. Win does nothing if the puzzle was won already (a reload restores that first).
        if (!placed.ParcelIsOpen) placed.ParcelOpen();
        PuzzleSDK sdk = transform.root.GetComponentInChildren<PuzzleSDK>(true);
        if (sdk != null) sdk.Win();
    }
}

} // namespace BigPuzzleSDK
