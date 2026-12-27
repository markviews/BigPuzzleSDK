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
    private bool gourdBorrowed, gourdPinTried;   // the gourd came from the valet, so it still has to be pinned in the parcel's holder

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
        // The vanilla parcel is empty once its gourd has been taken (the save has Kick Up Pits' gourd, or someone opened it): the
        // puzzle's parcel then gets a copy of one of the game's spare gourds
        if (gourd == null && ShouldHoldGourd()) {
            GameObject source = PuzzleGourdVice.FindAnyGourd();
            Transform gourdHome = null;
            foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Transform>(), true))
                if (c != null && c.name == "GourdHome") { gourdHome = c.TryCast<Transform>(); break; }
            if (source != null && gourdHome != null) {
                gourd = UnityEngine.Object.Instantiate((UnityEngine.Object)source, gourdHome).Cast<GameObject>();
                PuzzleGourdVice.ResetIdentity(gourd);
                PuzzleGourdVice.DetachFromVanillaHome(gourd);
                PuzzleGourdVice.ShowMesh(gourd);
                gourd.SetActive(true);
                gourd.transform.localPosition = Vector3.zero;
                gourd.transform.localRotation = Quaternion.identity;
                gourdBorrowed = true;
                parcelSpot = gourdHome;   // the holder moves with the parcel (the parcel's body is carried about outside this object)
                Plugin.log.LogInfo($"[PuzzleVanillaItem] '{name}': the vanilla parcel was empty, so its gourd is a copy of a spare gourd.");
            }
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

    // A gourd borrowed from the valet isn't pinned in the parcel's holder like the parcel's own gourd, so on its own it would roll out of
    // the closed parcel (and the parcel can be carried about). Host: it is kept at the holder every frame until the parcel opens.
    private Transform parcelSpot;
    private readonly List<Collider> heldOff = new List<Collider>();   // the gourd's colliders, off while it is shut in the parcel
    private void HoldBorrowedGourd() {
        if (!gourdBorrowed || !PuzzleSDK.IsHost || !NetworkServer.active || parcelGourd == null || !parcelGourd.activeInHierarchy || parcelSpot == null) return;
        try {
            if (parcelGourdTaken) { ReleaseBorrowed(true); return; }
            bool shut = !ParcelIsOpen;
            Rigidbody body = parcelGourd.GetComponent<Rigidbody>();
            if (shut) {
                // Shut in: no body at all. Its colliders sit inside the parcel's own, and a body that is put back into a carried, falling parcel
                // every frame shoves it, which sent the parcel flying. So the colliders are off and it is only carried along.
                if (heldOff.Count == 0) {
                    foreach (Component c in parcelGourd.GetComponentsInChildren(Il2CppType.Of<Collider>(), true)) {
                        Collider col = c != null ? c.TryCast<Collider>() : null;
                        if (col != null && col.enabled) { col.enabled = false; heldOff.Add(col); }
                    }
                }
            } else {
                // Open: it can be seen and grabbed (colliders back), but it stays where it lies in the parcel, as the parcel's own gourd does
                // (pinned), until someone takes it. It must not drop out the moment the parcel opens.
                if (heldOff.Count > 0) { foreach (Collider col in heldOff) if (col != null) col.enabled = true; heldOff.Clear(); }
                // Someone has picked it up (asked of the game, not guessed from where it is: the holder jumps about when the parcel is put in
                // its goal or knocked about)
                if (PuzzleSave.WhereIs(parcelGourd) != PuzzleSave.Lost) { parcelGourdTaken = true; ReleaseBorrowed(true); return; }
            }
            if (body != null) {
                // Velocity can only be set on a body that still moves (Unity warns for a kinematic one, every frame): stop it, then hold it
                if (!body.isKinematic) { body.velocity = Vector3.zero; body.angularVelocity = Vector3.zero; body.isKinematic = true; }
            }
            parcelGourd.transform.SetPositionAndRotation(parcelSpot.position, parcelSpot.rotation);
            heldAt = parcelGourd.transform.position;
        } catch (Exception) { }
    }
    private Vector3 heldAt;

    // The gourd is a normal gourd again (taken out, or pulled away from its holder)
    private void ReleaseBorrowed(bool keepBody) {
        Plugin.log.LogInfo($"[PuzzleVanillaItem] '{name}': the borrowed gourd is let go (taken: {parcelGourdTaken}, open: {ParcelIsOpen}, gourd at {parcelGourd.transform.position}, put at {heldAt}, holder at {(parcelSpot != null ? parcelSpot.position.ToString() : "?")}, t={Time.time:F1})");
        if (heldOff.Count > 0) { foreach (Collider col in heldOff) if (col != null) col.enabled = true; heldOff.Clear(); }
        if (!keepBody) {
            Rigidbody body = parcelGourd.GetComponent<Rigidbody>();
            if (body != null && body.isKinematic && !gourdFreed) { body.isKinematic = false; body.WakeUp(); }
        }
        gourdFreed = true;
        gourdBorrowed = false;
    }
    private bool gourdFreed;

    // Called from Update a few times a second
    internal void WatchParcel() {
        if (itemType != PuzzleVanillaItemType.GourdParcel) return;
        HoldBorrowedGourd();
        if (Time.time < parcelNextCheck) return;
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

    // Host only: shuts the parcel again (a goal that doesn't open parcels: the game's own cradle opens them on its own)
    internal void ParcelShut() {
        if (!PuzzleSDK.IsHost || parcelState == null) return;
        try {
            if (PeckValue.TryRead(parcelState, out int now) && now == 1) parcelState.SetState(0);
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleVanillaItem] '{name}' could not shut the parcel: {ex.GetType().Name}: {ex.Message}");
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
        PuzzleGourdVice.ShowMesh(parcelGourd);
        parcelGourd.transform.position = position;
        Rigidbody body = parcelGourd.GetComponent<Rigidbody>();   // or physics puts it back beside the parcel
        if (body != null) { body.isKinematic = false; body.position = position; body.rotation = Quaternion.identity; body.velocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
        return true;
    }

    // Host: a gourd that was already taken goes straight into a plinth's slot (the tower)
    internal bool ParcelPlaceGourdIn(PuzzleGourdPlinth plinth, int slot = 0) {
        PropHome home = plinth != null ? plinth.HomeAt(slot) : null;
        if (home == null || !ParcelTakeOut()) return false;
        parcelGourdTaken = true;
        try {
            Prop gourdProp = parcelGourd.GetComponent<Prop>();
            plinth.MarkFilledAt(slot);   // before pinning, so the plinth doesn't fire onGourdPlaced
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
    private bool lockOpenerSet;

    // Set from the pack by name
    private bool winOnInsert = true;        // a parcel put in opens and wins the puzzle (and the game's lock opener shows)
    private PuzzleEvent onInsert;
    private PuzzleEvent onRemove;

    // Shows the game's lock opener when a parcel going in wins, hides it otherwise
    private void ApplyLockOpener() {
        if (lockOpenerSet) return;
        lockOpenerSet = true;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t != null && t.name == "GourdParcel_LockOpener") t.gameObject.SetActive(winOnInsert);
        // The game's cradle doesn't let the parcel be grabbed again: without the win it has to come out like from any other holder
        if (!winOnInsert) {
            try { foreach (PropHome home in Homes) if (home != null) home.blockGrabbing = false; }
            catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleGourdParcelGoal] '{name}' could not allow grabbing the parcel: {ex.Message}"); }
        }
    }

    // The game's plinth under the cradle is part of the Kick Up Pits' combined scenery mesh, whose points sit at the original's
    // place in the world: a copy of it draws the wrong bits of the scenery in the wrong place. The copy is left without it.
    internal void RemoveBatchedScenery(GameObject copy) {
        foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
            if (t != null && t.name == "GourdParcel_LockOpener") t.gameObject.SetActive(winOnInsert);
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
        ApplyLockOpener();
        Prop pinned = null;
        try {
            foreach (PropHome home in Homes)
                if (home != null && home.pinnedProp != null) { pinned = home.pinnedProp; break; }
        } catch (Exception) { }
        bool now = pinned != null;
        // A goal that doesn't open parcels keeps the one in it shut (the game's cradle would open it)
        if (now && !winOnInsert && PuzzleSDK.IsHost && hasParcel && placed != null) placed.ParcelShut();
        if (now == hasParcel) return;
        hasParcel = now;
        placed = now ? PuzzleVanillaItem.ParcelOfProp(pinned) : null;
        if (!PuzzleSDK.IsHost) return;
        if (!now) {
            if (onRemove != null) onRemove.Invoke();
            return;
        }
        if (onInsert != null) onInsert.Invoke();
        if (placed == null) return;
        if (!winOnInsert) { placed.ParcelShut(); return; }
        // The game's own cradle may open the parcel before this check runs, so whether it is open says nothing:
        // a parcel going in wins the puzzle. Win does nothing if the puzzle was won already (a reload restores that first).
        if (!placed.ParcelIsOpen) placed.ParcelOpen();
        PuzzleSDK sdk = transform.root.GetComponentInChildren<PuzzleSDK>(true);
        if (sdk != null) sdk.Win();
    }
}

} // namespace BigPuzzleSDK
