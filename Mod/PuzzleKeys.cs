using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// Which key the dispenser holds. Normal is the tower keys' look and has to be cut at 5 cutters before it opens anything.
// Big comes already cut (and can be any colour, black included).
public enum PuzzleKeyType { Normal, Big }

// Which big-key plinth (a Normal key always uses the usual one). The order must match the Unity-side enum.
public enum PuzzleKeyGoalType { Normal, Wall }

// What the key is lodged in (the game's big stone, the small stone of the black tower, or the screw of the overflow monument)
public enum PuzzleKeyHolder { Big, Small, Screw }

// Runtime (mod) version of the SDK's PuzzleKeyDispenser: the game's key stone (the key sits in it, held until Release() is called).
public class PuzzleKeyDispenser : PuzzleVanillaCopy {
    public PuzzleKeyDispenser(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector (filled in by the loader); the names must match the Unity-side fields
    internal PuzzleKeyHolder holderType = PuzzleKeyHolder.Big;
    internal PuzzleKeyType keyType = PuzzleKeyType.Normal;
    internal Color baseColor = new Color(0.765f, 0.286f, 0.255f, 1f);
    internal Color keyColor = Color.white;
    internal PuzzleKeyCutter firstCutter;
    internal PuzzleKeyGoal keyGoal;   // Big key: where it belongs

    private const int CutsNeeded = 5;
    private TrackedPeckState logic;
    private bool chainDone;
    private bool keyPrepared;

    // What the key is lodged in. The big stone and the small stone are the gourd plinths' towers on the roofs, not part of the key's own object;
    // the screw is part of its own. The stones' places are relative to the key (as the game has them).
    private const string BigStonePath = "LandmarksNonChallenge/Lookouts/Lookout_RedCone/RoofStuff/GourdPlinth X5/GourdMonument/GourdMonument_tower_booth";
    private const string SmallStonePath = "LandmarksPlayerCount3/Contents/BlackTower PlayerCount3/Positioner/GourdPlinth X6/GourdMonument/GourdMonument_blacktower_booth";
    // The black tower is a different object in a game for 4 players, which a lobby of 1 or 2 gets instead
    private const string SmallStonePathAlt = "LandmarksPlayerCount4/Contents/BlackTower/Positioner/GourdPlinth X6/GourdMonument/GourdMonument_blacktower_booth";
    private const string SmallStonePathTwo = "LandmarksPlayerCount2/Contents/BlackTower PlayerCount2/Positioner/GourdPlinth X6/GourdMonument/GourdMonument_blacktower_booth";
    // The big key's model (the screw's key): the other holders' keys don't have one
    private const string BigKeyPath = "LandmarksPlayerCount4/Contents/BlackTower/Positioner/BigKeyInStoneEnding/KeyStoneAnimator/KeyStoneHome/KeyBigProp Ending/Kernal/keyBigBlackProp";
    // (the black tower differs by lobby size; the secret zone's copy is always loaded)
    private const string BigKeyPathTwo = "LandmarksPlayerCount2/Contents/BlackTower PlayerCount2/Positioner/BigKeyInStoneEnding/KeyStoneAnimator/KeyStoneHome/KeyBigProp Ending/Kernal/keyBigBlackProp";
    private const string BigKeyPathAny = "LandmarksNonChallenge/SecretZone/Positioner/BigKeyGroup/KeyBigProp Ending/Kernal/keyBigBlackProp";

    internal void SetupKeyDispenser(GameObject copy) {
        // The game has each holder tilted; turning the whole copy back that way is what makes the key stand as it does there
        copy.transform.localRotation = Quaternion.Euler(0f, 0f, holderType == PuzzleKeyHolder.Screw ? 0f : -135f);
        if (holderType == PuzzleKeyHolder.Screw) copy.transform.localPosition = new Vector3(0f, 4.3f, 0f);   // the key (not the screw) is at the object's origin
        if (holderType == PuzzleKeyHolder.Big) AddStone(copy, BigStonePath, null, new Vector3(-1.909189f, 2.616295f, 0f), new Quaternion(0.653282f, 0.270598f, -0.653282f, 0.270598f));
        // The small stone uses the big stone's key and logic: only the stone differs (its place turned into the big stone's key frame)
        if (holderType == PuzzleKeyHolder.Small) AddStone(copy, SmallStonePath, new[] { SmallStonePathAlt, SmallStonePathTwo }, new Vector3(-1.198538f, 2.117792f, 0f), new Quaternion(0.653282f, 0.270598f, -0.653282f, 0.270598f));
        if (holderType == PuzzleKeyHolder.Big) PuzzleKeyColors.Apply(copy, baseColor, name);
        ShapeKey(copy);
        // The game opens the stone from a gourd reward far away: cut that link
        var relays = new List<Component>();
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<PeckRelay>(), true)) if (c != null) relays.Add(c);
        foreach (Component c in relays) UnityEngine.Object.DestroyImmediate(c);
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<TrackedPeckState>(), true)) {
            TrackedPeckState st = c != null ? c.TryCast<TrackedPeckState>() : null;
            if (st != null && (st.gameObject.name == "KeyStoneLogic" || st.gameObject.name == "KeyScrewLogic")) { logic = st; break; }
        }
        if (logic == null) Plugin.log.LogWarning($"[PuzzleKeyDispenser] '{name}': the copy has no key stone logic, so Release() will do nothing.");
    }

    private void AddStone(GameObject copy, string path, string[] alts, Vector3 position, Quaternion rotation) {
        GameObject stoneT = Templates.Find(path);
        for (int a = 0; stoneT == null && alts != null && a < alts.Length; a++) stoneT = Templates.Find(alts[a]);
        if (stoneT == null) {
            Plugin.log.LogWarning($"[PuzzleKeyDispenser] '{name}': the game's key stone wasn't found, so the key has nothing to stick out of.");
            return;
        }
        GameObject stone = Templates.Clone(stoneT, copy.transform);
        stone.name = "KeyStone";
        stone.transform.localPosition = position;
        stone.transform.localRotation = rotation;
        stone.transform.localScale = Vector3.one;
        stone.SetActive(true);
    }

    // Normal: the cut-at-5-stations look. Big: the solid key model (which only the screw's key has; the others get a copy of it).
    // The big stone's key already is a Normal one; the screw's and the small stone's are Big ones, so those get turned round.
    private void ShapeKey(GameObject copy, bool quiet = false) {
        Transform kernal = null;
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<PropKernal>(), true)) {
            Transform t = c != null ? c.transform : null;
            if (t != null && (t.Find("keyBigProp") != null || t.Find("keyBigBlackProp") != null)) { kernal = t; break; }
        }
        if (kernal == null) { if (!quiet) Plugin.log.LogWarning($"[PuzzleKeyDispenser] '{name}': the copy has no key, so Key Type does nothing."); return; }
        Transform normal = kernal.Find("keyBigProp");
        Transform black = kernal.Find("keyBigBlackProp");
        var covers = new List<Transform>();
        for (int i = 0; i < kernal.childCount; i++) { Transform ch = kernal.GetChild(i); if (ch.name.StartsWith("KeyBlankCover")) covers.Add(ch); }
        Transform logicObject = kernal.parent != null ? kernal.parent.Find("KeyBlankLogic") : null;
        if (logicObject != null) logicObject.gameObject.SetActive(true);   // the screw's key has it switched off (its key needs no cutting)

        if (keyType == PuzzleKeyType.Big) {
            if (black == null) {
                GameObject modelT = Templates.Find(BigKeyPath, BigKeyPathTwo, BigKeyPathAny);
                if (modelT == null) { Plugin.log.LogWarning($"[PuzzleKeyDispenser] '{name}': the game's big key model wasn't found."); return; }
                GameObject model = Templates.Clone(modelT, kernal);
                model.name = "keyBigBlackProp";
                if (normal != null) {
                    model.transform.localPosition = normal.localPosition;
                    model.transform.localRotation = Quaternion.Euler(90f, 270f, 0f);   // the model was made for the small stone's key frame; this turns it to the big stone's
                    model.transform.localScale = normal.localScale;
                }
                black = model.transform;
            }
            black.gameObject.SetActive(true);
            // The cut-key look must never show (cutting it later or marking it cut would bring it up): its renderers go
            if (normal != null) { DestroyRenderers(normal); normal.gameObject.SetActive(false); }
            foreach (Transform cover in covers) { DestroyRenderers(cover); cover.gameObject.SetActive(false); }
        } else if (black != null) {
            // The screw's and the small stone's keys come as white ones: switch them to the cut-at-5 look, as the big stone's key is
            // Its renderers go (switching it off is not enough: the game's own scripts switch it back on)
            DestroyRenderers(black);
            black.gameObject.SetActive(false);
            if (normal != null) {
                // The screw's cut-key look is built for a key standing upright (like its display key), not for the big key's turned frame
                // The group keeps the big key's turn (its colliders make the dropped key lie flat); its parts are turned back inside it
                Quaternion g = black.localRotation;
                normal.localPosition = black.localPosition;
                normal.localRotation = g;
                normal.localScale = black.localScale;
                Transform basePart = normal.Find("Key_Base");
                if (basePart != null && Quaternion.Angle(basePart.localRotation, Quaternion.identity) > 1f) {
                    Quaternion gi = Quaternion.Inverse(g);
                    for (int i = 0; i < normal.childCount; i++) {
                        Transform part = normal.GetChild(i);
                        part.localPosition = gi * part.localPosition;
                        part.localRotation = gi * part.localRotation;
                    }
                }
                normal.gameObject.SetActive(true);
                for (int i = 0; i < normal.childCount; i++) {
                    Transform part = normal.GetChild(i);
                    part.gameObject.SetActive(part.name == "Key_Base");
                }
            }
            // The uncut bits (the covers) show until each cut is made; they get the key's own colour instead of the black the game gives them
            Material keyMaterial = null;
            Transform keyBase = normal != null ? normal.Find("Key_Base") : null;
            if (keyBase != null) {
                Component rc = keyBase.GetComponent(Il2CppType.Of<Renderer>());
                Renderer baseRenderer = rc != null ? rc.TryCast<Renderer>() : null;
                if (baseRenderer != null && baseRenderer.sharedMaterial != null) keyMaterial = baseRenderer.sharedMaterial;
            }
            for (int i = 0; i < covers.Count; i++) {
                covers[i].gameObject.SetActive(i < 5);
                if (keyMaterial == null) continue;
                foreach (Component c in covers[i].GetComponentsInChildren(Il2CppType.Of<Renderer>(), true)) {
                    Renderer r = c != null ? c.TryCast<Renderer>() : null;
                    if (r == null) continue;
                    var slots = new Material[r.sharedMaterials.Length];
                    for (int m = 0; m < slots.Length; m++) slots[m] = keyMaterial;
                    r.sharedMaterials = slots;
                }
            }
        }
        // The normal key sits a little deeper in the small stone's slot
        if (holderType == PuzzleKeyHolder.Small && keyType == PuzzleKeyType.Normal) {
            var sink = new Vector3(0f, -0.18f, 0f);
            if (normal != null) normal.localPosition = sink;
            foreach (Transform cover in covers) {
                int id = cover.GetInstanceID();
                if (!coverBase.TryGetValue(id, out Vector3 start)) { start = cover.localPosition; coverBase[id] = start; }
                cover.localPosition = start + sink;
            }
        }
    }
    private readonly Dictionary<int, Vector3> coverBase = new Dictionary<int, Vector3>();

    internal static void DestroyRenderers(Transform root) {
        var doomed = new List<Component>();
        foreach (Component c in root.GetComponentsInChildren(Il2CppType.Of<Renderer>(), true)) if (c != null) doomed.Add(c);
        foreach (Component c in doomed) UnityEngine.Object.DestroyImmediate(c);
    }

    // Host only: the stone lets go of the key (uncut). It is launched out and players can pick it up.
    public void Release() {
        if (!PuzzleSDK.IsHost || logic == null) return;
        try { logic.SetState(1); released = true; }
        catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleKeyDispenser] '{name}' could not release the key ({ex.GetType().Name}: {ex.Message})."); }
    }

    // ---- Saving (PuzzleSave): one value for the whole key system of a puzzle, "goal", "held" or "released" ----
    private bool released;   // the stone let go of the key
    internal const string InGoal = "goal", Held = "held", Out = "released";

    // Where the key is now: in a goal, held by a player (hand, belt or backpack), or released and lying somewhere. Null while it
    // is still in the stone (nothing to save).
    internal string SaveState(List<PuzzleKeyGoal> goals) {
        if (!released) return null;
        if (keyType == PuzzleKeyType.Big && keyGoal != null) { if (keyGoal.KeyIsIn) return InGoal; }
        else foreach (PuzzleKeyGoal g in goals) if (g != null && g.KeyIsIn) return InGoal;
        GameObject key = FirstPropObject();
        if (key != null && key.activeInHierarchy && PuzzleSave.WhereIs(key) == PuzzleSave.Held) return Held;
        return Out;
    }

    // What a load does with the key, once it exists after the release: a goal gets it back, a held key is laid at the spawn area
    // (like other saved items), a released one is just let go
    private string restoreWhere;
    private PuzzleKeyGoal restoreGoal;
    private Vector3 restoreSpot;
    private float restoreUntil;

    // Host: lets go of the key now and puts it where the save says as soon as it is out
    internal void RestoreKey(string where, PuzzleKeyGoal goal, Vector3 spot) {
        if (!PuzzleSDK.IsHost || logic == null) return;
        if (where == InGoal && (goal == null || goal.Homes.Count == 0)) where = Held;   // no goal to go back to: the spawn area
        restoreWhere = where; restoreGoal = goal; restoreSpot = spot;
        restoreUntil = Time.time + 20f;
        Release();
    }

    private void ApplyRestore() {
        if (restoreWhere == null || !PuzzleSDK.IsHost) return;
        if (Time.time > restoreUntil) { restoreWhere = null; return; }
        GameObject key = FirstPropObject();
        if (key == null || !key.activeInHierarchy) return;   // not out yet
        string where = restoreWhere;
        restoreWhere = null;
        if (where == Out) return;
        try {
            Prop prop = key.GetComponent<Prop>();
            if (prop == null) return;
            if (where == InGoal) {
                if (keyType == PuzzleKeyType.Normal) MarkCut(key);   // a key that was turned in was cut
                prop.ServerSetPinned(restoreGoal.Homes[0]);
            } else {
                try { prop.ServerSetUnpinned(); } catch (Exception) { }
                key.transform.position = restoreSpot;
                Rigidbody body = prop.rb;
                if (body != null) { body.position = restoreSpot; body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
            }
        } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleKeyDispenser] '{name}': could not put the saved key back ({ex.GetType().Name}: {ex.Message})."); }
    }

    private static void MarkCut(GameObject key) {
        foreach (Component c in key.GetComponentsInChildren(Il2CppType.Of<KeyBlank>(), true)) {
            KeyBlank blank = c != null ? c.TryCast<KeyBlank>() : null;
            if (blank == null) continue;
            for (int i = 0; i < blank.cuts.Count; i++) blank.cuts[i] = true;
        }
        // The covers are the uncut bits: a key that is already cut has none (the game switches hidden ones back on, so they are deleted)
        var covers = new List<GameObject>();
        foreach (Component c in key.GetComponentsInChildren(Il2CppType.Of<Transform>(), true)) {
            if (c != null && c.name.StartsWith("KeyBlankCover")) covers.Add(c.gameObject);
        }
        foreach (GameObject cover in covers) if (cover != null) UnityEngine.Object.DestroyImmediate(cover);
    }

    internal void Watch() {
        if (!chainDone && NumberChain()) chainDone = true;
        // The key that actually exists in the world is what must look right: the game's own scripts and animations can switch parts back
        GameObject live = FirstPropObject();
        if (live != null && live.activeInHierarchy && Time.time >= nextShape) {
            nextShape = Time.time + 0.5f;
            // The game's own scripts put the screw's key back at 0 while it is still in the screw: keep it at the height the cut-key look needs
            if (holderType == PuzzleKeyHolder.Screw && keyType == PuzzleKeyType.Normal) RaiseScrewKey(live);
            try { ShapeKey(live, true); } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleKeyDispenser] '{name}': could not shape the key ({ex.GetType().Name}: {ex.Message})."); }
        }
        // Once: where the key sits in its holder (the whole key object, as the creator tuned it in game)
        if (!rootAdjusted && live != null && live.activeInHierarchy) {
            rootAdjusted = true;
            if (holderType == PuzzleKeyHolder.Screw) {
                if (keyType == PuzzleKeyType.Normal) RaiseScrewKey(live);
            }
            else if (keyType == PuzzleKeyType.Big) live.transform.localEulerAngles = new Vector3(0f, 90f, 180f);
            else if (holderType == PuzzleKeyHolder.Small) live.transform.localPosition = new Vector3(0f, 0.3355f, 0f);
        }
        if (!keyPrepared && PuzzleSDK.IsHost) PrepareKey();
        ApplyRestore();
    }
    private float nextShape;

    // The screw's Normal (cut-at-5) key sits a little higher than the Big one it comes as: the key object's parent ("Kernal") is moved up, only while it is still in the screw
    private static void RaiseScrewKey(GameObject key) {
        Transform kernal = key.transform.parent;
        if (kernal == null || kernal.name != "Kernal" || kernal.parent == null || kernal.parent.name != "KeyStoneHome") return;
        if (Mathf.Abs(kernal.localPosition.y - 0.113f) > 0.0005f) kernal.localPosition = new Vector3(0f, 0.113f, 0f);
    }
    private bool rootAdjusted;

    // The first cutter's number is 0, the next one's 1, and so on; the last one points at the key goal
    // Returns false while a cutter in the chain hasn't been set up yet (its station is what gets the number), so it is tried again next frame
    private int numberTries;
    private bool NumberChain() {
        if (keyType != PuzzleKeyType.Normal) return true;
        var seen = new List<PuzzleKeyCutter>();
        PuzzleKeyCutter at = firstCutter;
        Transform aim = null;
        while (at != null && !seen.Contains(at)) { seen.Add(at); at = at.nextCutter; }
        bool waiting = false;
        foreach (PuzzleKeyCutter cutter in seen) if (!cutter.IsReady) waiting = true;
        if (waiting && ++numberTries < 600) return false;
        if (at != null) Plugin.log.LogWarning($"[PuzzleKeyDispenser] '{name}': the cutters lead back to '{at.name}' (a loop).");
        if (seen.Count != CutsNeeded)
            Plugin.log.LogWarning($"[PuzzleKeyDispenser] '{name}': a normal key needs exactly {CutsNeeded} cutters in a row, but {seen.Count} are linked from this dispenser. The key won't open anything unless every cut is made.");
        for (int i = 0; i < seen.Count; i++) {
            PuzzleKeyCutter cutter = seen[i];
            aim = cutter.nextCutter != null ? cutter.nextCutter.transform : (cutter.keyGoal != null ? cutter.keyGoal.transform : null);
            cutter.Number(i, aim);
        }
        return true;
    }

    private void UncutKey(GameObject key) {
        try {
            bool changed = false;
            foreach (Component c in key.GetComponentsInChildren(Il2CppType.Of<KeyBlank>(), true)) {
                KeyBlank blank = c != null ? c.TryCast<KeyBlank>() : null;
                if (blank == null) continue;
                if (blank.startFinished) { blank.startFinished = false; changed = true; }
                for (int i = 0; i < blank.cuts.Count; i++) if (blank.cuts[i]) { blank.cuts[i] = false; changed = true; }
                Prop prop = blank.prop != null ? blank.prop : key.GetComponent<Prop>();
                if (prop != null && prop.propGroups != null) {
                    while (prop.propGroups.Contains(blank.finishedPropGroup)) { prop.propGroups.Remove(blank.finishedPropGroup); changed = true; }
                }
            }
        } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleKeyDispenser] '{name}': could not reset the key to uncut ({ex.GetType().Name}: {ex.Message})."); }
    }

    // Big and black keys are already cut; they are also coloured here
    private void PrepareKey() {
        GameObject key = FirstPropObject();
        if (key == null || !key.activeInHierarchy) return;   // not spawned yet
        keyPrepared = true;
        if (keyType == PuzzleKeyType.Normal) { UncutKey(key); return; }
        try {
            foreach (Component c in key.GetComponentsInChildren(Il2CppType.Of<KeyBlank>(), true)) {
                KeyBlank blank = c != null ? c.TryCast<KeyBlank>() : null;
                if (blank == null) continue;
                for (int i = 0; i < blank.cuts.Count; i++) blank.cuts[i] = true;
            }
        } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleKeyDispenser] '{name}': could not mark the key as cut ({ex.GetType().Name}: {ex.Message})."); }
        ModGourd.Tint(key, keyColor);
        PuzzleKeyColors.Paint(key, keyColor);   // keys without a colour helper (the screw's) are painted on their materials
    }
}

// Runtime (mod) version of the SDK's PuzzleKeyCutter: one of the towers' cutting stations. A key placed in it is cut once.
public class PuzzleKeyCutter : PuzzleVanillaCopy {
    public PuzzleKeyCutter(IntPtr ptr) : base(ptr) { }

    internal PuzzleKeyCutter nextCutter;
    internal Color baseColor = new Color(0.765f, 0.286f, 0.255f, 1f);
    internal PuzzleKeyGoal keyGoal;

    private UnlockTrailStation station;
    private Transform arrowParent;
    private Transform arrowAfter;   // the arrow mesh that shows the way to the next station: its way is its world yaw plus its roll
    private Transform arrowGuide;   // the game's aim object for the arrow: the arrow follows it (its yaw is the way to the next station)
    internal bool IsReady => station != null;

    internal void SetupKeyCutter(GameObject copy) {
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<UnlockTrailStation>(), true)) {
            station = c != null ? c.TryCast<UnlockTrailStation>() : null;
            if (station != null) break;
        }
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Transform>(), true)) {
            Transform t = c != null ? c.TryCast<Transform>() : null;
            if (t != null && t.name == "ArrowPivotParent") { arrowParent = t; break; }
        }
        if (arrowParent != null) {
            foreach (Component c in arrowParent.GetComponentsInChildren(Il2CppType.Of<Transform>(), true)) {
                Transform t = c != null ? c.TryCast<Transform>() : null;
                if (t == null) continue;
                if (t.name == "ArrowPivot - Guide") arrowGuide = t;
                else if (t.name == "CuttingStation_arrow After") arrowAfter = t;
            }
        }
        paintedCopy = copy;
        PuzzleKeyColors.Apply(copy, baseColor, name);
        if (station == null) Plugin.log.LogWarning($"[PuzzleKeyCutter] '{name}': the copy has no cutting station part, so it can't cut.");
    }

    private GameObject paintedCopy;

    // Paints the base colour again once the copy has woken up (called from Start): the game's own parts can put their materials back
    // when they wake, and the colour chosen in Unity would be lost
    internal void RepaintCutter() {
        if (paintedCopy != null) PuzzleKeyColors.Apply(paintedCopy, baseColor, name);
    }

    // Which cut this station makes (0 = the first), and where its arrow points (the next cutter or the key goal)
    internal void Number(int index, Transform aim) {
        try {
            if (station != null) {
                // move saw
                station.stationIndex = index;
                Transform saw = station.cuttingPositioner;
                if (saw != null) {
                    Vector3 fwd = station.transform.forward;
                    float sawAt = Vector3.Dot(saw.position - station.transform.position, fwd);
                    saw.position += fwd * (station.startPosition + station.gap * index - sawAt);
                }
            }
        }
        catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleKeyCutter] '{name}': could not set its number ({ex.GetType().Name}: {ex.Message})."); }
        if (arrowParent == null) return;
        if (aim == null) { arrowParent.gameObject.SetActive(false); return; }
        Vector3 d = aim.position - arrowParent.position;
        d.y = 0f;
        if (d.sqrMagnitude <= 0.001f) return;
        // Measured on the game's stations: the guide's yaw is exactly the way to the next station, and the arrow follows the guide
        // (turning the arrow mesh or the pivot itself gets overridden). So the guide is turned to face the target
        // The arrow mesh is a child of the guide and lies on the pivot's tilted plate (the plate leans 10 degrees; a flat arrow would cut
        // into it). Its way is the plate's yaw plus its roll about the plate's normal, so: build the arrow's world turn from the pivot's
        // turn and that roll, then turn the guide so the arrow ends up there
        float heading = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float roll = Mathf.Repeat(heading - arrowParent.eulerAngles.y, 360f);
        if (arrowGuide != null && arrowAfter != null && arrowAfter.parent == arrowGuide) {
            Quaternion arrowWorld = arrowParent.rotation * Quaternion.Euler(270f, 0f, roll);
            arrowGuide.rotation = arrowWorld * Quaternion.Inverse(arrowAfter.localRotation);
            return;
        }
        if (arrowGuide != null) arrowGuide.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        if (arrowAfter != null) {
            Vector3 e = arrowAfter.eulerAngles;
            arrowAfter.rotation = Quaternion.Euler(e.x, e.y, roll);
        }
        if (arrowGuide != null || arrowAfter != null) return;
        Vector3 now = arrowParent.right; now.y = 0f;
        if (now.sqrMagnitude < 0.001f) return;
        float turn = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - Mathf.Atan2(now.x, now.z) * Mathf.Rad2Deg;
        arrowParent.rotation = Quaternion.AngleAxis(turn, Vector3.up) * arrowParent.rotation;
    }
}

// Runtime (mod) version of the SDK's PuzzleKeyGoal: the key plinth. It only takes a fully cut key.
public class PuzzleKeyGoal : PuzzleVanillaCopy {
    public PuzzleKeyGoal(IntPtr ptr) : base(ptr) { }

    private PuzzleEvent onKeyInserted;
    internal PuzzleKeyGoalType goalType = PuzzleKeyGoalType.Normal;   // set in the Inspector (filled in by the loader). Big keys only: the ending gate's plinth or the wall's

    internal PuzzleKeyType keyType = PuzzleKeyType.Normal;   // set in the Inspector: match the Key Dispenser's Key Type
    internal bool TakesBigKey { get { return keyType == PuzzleKeyType.Big; } }

    private bool wasIn;
    private SyncedValue insertedSync;      // the host's word on whether a key is in, for every PC (late joiners get it too)
    private bool insertedRegistered, insertedRemote;

    // A key is in the goal: the same everywhere. The host reads the plinth; the others get the host's value.
    public bool HasKey { get { return SyncedValue.IsHost || !Mirror.NetworkClient.active ? KeyIsIn : insertedRemote; } }

    // The plinth as this PC sees it right now (the host's own check)
    internal bool KeyIsIn {
        get {
            foreach (PropHome h in Homes) { try { if (h != null && h.pinnedProp != null) return true; } catch (Exception) { } }
            return false;
        }
    }

    internal void SetupKeyGoal(GameObject copy) {
        insertedSync = new SyncedValue(transform, "key goal inserted " + name);   // made during setup, so every PC hands out the same network ids
        // The plinth belongs to the game's ending gate: its lamp panel and cheat switch aren't wanted
        var doomed = new List<GameObject>();
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Transform>(), true)) {
            Transform t = c != null ? c.TryCast<Transform>() : null;
            if (t != null && (t.name == "EndingGateIndicator" || t.name == "DevCheatUnlockSwitch")) doomed.Add(t.gameObject);
        }
        foreach (GameObject go in doomed) UnityEngine.Object.DestroyImmediate(go);
    }

    // A key that sits in the goal has had every cut made, so its uncut bits (the covers) must not show. The game switches hidden parts back
    // on, so their renderers are removed (a key put back from a save, or seen by a late joiner, comes with them showing).
    private float nextClean;
    private void CleanKeyInGoal() {
        if (Time.time < nextClean) return;
        nextClean = Time.time + 0.5f;
        foreach (PropHome h in Homes) {
            Prop key = null;
            try { key = h != null ? h.pinnedProp : null; } catch (Exception) { }
            if (key == null) continue;
            var covers = new List<Transform>();
            foreach (Component c in key.GetComponentsInChildren(Il2CppType.Of<Transform>(), true)) {
                Transform tr = c != null ? c.TryCast<Transform>() : null;
                if (tr != null && tr.name.StartsWith("KeyBlankCover", StringComparison.Ordinal)) covers.Add(tr);
            }
            foreach (Transform cover in covers) {
                if (cover == null) continue;
                PuzzleKeyDispenser.DestroyRenderers(cover);
                cover.gameObject.SetActive(false);
            }
        }
    }

    internal void Watch() {
        try { if (KeyIsIn) CleanKeyInGoal(); } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleKeyGoal] '{name}': could not clean the key ({ex.GetType().Name}: {ex.Message})."); }
        if (insertedSync != null && !insertedRegistered) {
            insertedRegistered = true;
            insertedSync.onChanged = v => insertedRemote = v == 1;
            insertedSync.Register();
        }
        if (!PuzzleSDK.IsHost) return;
        bool now = KeyIsIn;
        if (now == wasIn) return;
        wasIn = now;
        if (insertedSync != null) insertedSync.Push(now ? 1 : 0);
        if (now && onKeyInserted != null) onKeyInserted.Invoke();   // a key can't be taken out again: the game doesn't allow it
    }
}

// The red tower's stone and cutters get their red from the Concrete shader's _RColor (the vertex colours say where): a copy gets its own materials with the chosen colour
internal static class PuzzleKeyColors {
    // Paints every material of the key that has no colour helper doing it
    internal static void Paint(GameObject key, Color color) {
        foreach (Component c in key.GetComponentsInChildren(Il2CppType.Of<Renderer>(), false)) {
            Renderer r = c != null ? c.TryCast<Renderer>() : null;
            if (r == null || !r.enabled) continue;
            try {
                foreach (Material m in r.materials) {
                    if (m == null) continue;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
                    if (m.HasProperty("_Color")) m.SetColor("_Color", color);
                }
            } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleKeyDispenser] could not paint '{r.name}': {ex.GetType().Name}"); }
        }
    }

    private static readonly Color own = new Color(0.765f, 0.286f, 0.255f, 1f);

    // A gourd plinth's base: white is the game's own. The coloured part is the concrete material that has a colour of its own;
    // a plinth whose concrete is all white (the single plinth) has its concrete tinted instead.
    internal static void ApplyPlinth(GameObject copy, Color color, string who) {
        if (color.r > 0.998f && color.g > 0.998f && color.b > 0.998f) return;
        string mark = " (" + who + ")";
        var made = new Dictionary<int, Material>();
        int tinted = 0;
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Renderer>(), true)) {
            Renderer r = c != null ? c.TryCast<Renderer>() : null;
            if (r == null) continue;
            bool tower = r.name.StartsWith("GourdMonument_tower_") && !r.name.EndsWith("meshcol") && !r.name.Contains("booth");
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; mats != null && i < mats.Length; i++) {
                Material m = mats[i];
                if (m == null || !m.HasProperty("_RColor")) continue;
                Color current = m.GetColor("_RColor");
                if (tower) {
                    if (!m.name.StartsWith("Concrete_Mottle")) continue;
                    if (i != (mats.Length >= 3 ? 2 : 0)) continue;   // the bottom half; the top half is never coloured
                } else if (current.r > 0.99f && current.g > 0.99f && current.b > 0.99f) {
                    continue;   // not a coloured part
                }
                Color wanted = new Color(color.r, color.g, color.b, current.a);
                if (m.name.EndsWith(mark)) {   // already this copy's own
                    if (current != wanted) m.SetColor("_RColor", wanted);
                    tinted++;
                    continue;
                }
                if (!made.TryGetValue(m.GetInstanceID(), out Material mine)) {
                    mine = new Material(m);
                    mine.name = m.name + mark;
                    mine.SetColor("_RColor", wanted);
                    made[m.GetInstanceID()] = mine;
                }
                mats[i] = mine;
                changed = true;
                tinted++;
            }
            if (changed) r.sharedMaterials = mats;
        }
        if (tinted == 0) Plugin.log.LogWarning($"[PuzzleGourdPlinth] '{who}': found no coloured part, so Base Color does nothing.");
    }

    internal static void Apply(GameObject copy, Color color, string who) {
        if (Mathf.Abs(color.r - own.r) < 0.002f && Mathf.Abs(color.g - own.g) < 0.002f && Mathf.Abs(color.b - own.b) < 0.002f) return;
        var made = new Dictionary<int, Material>();
        int count = 0;
        try {
            foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Renderer>(), true)) {
                Renderer r = c != null ? c.TryCast<Renderer>() : null;
                if (r == null) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; mats != null && i < mats.Length; i++) {
                    Material m = mats[i];
                    if (m == null || !m.HasProperty("_RColor")) continue;
                    Color current = m.GetColor("_RColor");
                    if (current.r > 0.99f && current.g > 0.99f && current.b > 0.99f) continue;   // not the coloured part
                    if (!made.TryGetValue(m.GetInstanceID(), out Material mine)) {
                        mine = new Material(m);
                        mine.name = m.name + " (" + who + ")";
                        mine.SetColor("_RColor", new Color(color.r, color.g, color.b, current.a));
                        made[m.GetInstanceID()] = mine;
                    }
                    mats[i] = mine;
                    changed = true;
                    count++;
                }
                if (changed) r.sharedMaterials = mats;
            }
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleKeys] '{who}' could not apply its base colour ({ex.GetType().Name}: {ex.Message}).");
        }
        if (count == 0) Plugin.log.LogWarning($"[PuzzleKeys] '{who}': found no coloured part, so Base Color does nothing.");
    }
}

}
