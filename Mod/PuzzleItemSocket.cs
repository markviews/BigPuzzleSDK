using System;
using System.Collections.Generic;
using UnityEngine;

namespace BigPuzzleSDK {

// Where a Custom Item can be worn. Must stay identical, in the same order, to the Unity SDK's enum
public enum PuzzleWornOn { None, Head, Back, Hips }

// Whether a Custom Item holds another item while worn, and which ones. Must stay identical, in the same order, to the Unity SDK's enum
public enum PuzzleItemSocket { None, Backpack, Belt, Both }

// A Custom Item while a player wears it, and its Item Socket: a copy of the holder inside the game's backpack, at the spot the creator chose.
// While a player wears the item, clicking it with something in hand puts that in.
public partial class PuzzleItem {
    private PuzzleItemSocket itemSocket = PuzzleItemSocket.None;   // takes items that fit in a backpack, on a belt, or either
    private Transform socketPivot;   // optional: where the held item sits, and which way it faces (none: this object's own origin)

    private const int PropZoneLayer = 21;   // item sensors: these still notice it
    private readonly List<Collider> solid = new List<Collider>();   // the item's own colliders
    private PropHome socketHome;
    private bool worn;

    // Before the item wakes, so the holder gets its network id with the item's own parts
    private void SetupSocket() {
        if (itemSocket == PuzzleItemSocket.None || wornOn == PuzzleWornOn.None) return;
        GameObject template = Templates.Find(GameRefs.Item.SocketPaths);
        if (template == null) { Plugin.log.LogWarning($"[PuzzleItem] '{name}': the game's backpack isn't loaded, so its Item Socket does nothing."); return; }
        Transform body = prop.kernal != null ? prop.kernal : prop.transform;
        var clickable = new List<GameObject>();
        foreach (Collider c in solid)
            if (!clickable.Exists(g => g == c.gameObject)) clickable.Add(c.gameObject);

        GameObject part = Templates.Clone(template, body);
        part.name = "ItemSocket";
        Transform at = socketPivot != null ? socketPivot : transform;
        part.transform.SetPositionAndRotation(at.position, at.rotation);
        Vector3 s = body.lossyScale;
        part.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);

        // Only the holder stays. Its click area goes on the item's own colliders
        socketHome = part.GetComponentInChildren<PropHome>(true);
        var kinds = new List<CastableOutcome>();
        if (itemSocket != PuzzleItemSocket.Belt) kinds.Add(Takes(PropGroup.GoesInBackpack));
        if (itemSocket != PuzzleItemSocket.Backpack) kinds.Add(Takes(PropGroup.GoesInHolster));
        if (itemSocket == PuzzleItemSocket.Belt) socketHome.pinGroup = socketHome.positionGroup = PropGroup.GoesInHolster;
        foreach (GameObject go in clickable) {
            CastableTarget target = go.AddComponent<CastableTarget>();
            target.customCrosshairPoint = socketHome.transform;
            target.outcomes = kinds.ToArray();
        }
        for (int i = part.transform.childCount - 1; i >= 0; i--) {
            GameObject child = part.transform.GetChild(i).gameObject;
            if (child != socketHome.gameObject) DestroyImmediate(child);
        }
        DestroyImmediate(part.GetComponent<PropKernal>());
        DestroyImmediate(socketHome.GetComponent<PeckEffectPropSettings>());
        socketHome.parentProp = prop;
        socketHome.pinDirectControlSystem = null;
        socketHome.blockPlacing = true;   // until it is worn
    }

    // A holder has one group; a socket that takes both kinds switches to the one the item has
    private static void PrepareSocket(Prop item, PropHome home) {
        if (home.pinnedProp != null && home.pinnedProp.Pointer != item.Pointer) return;
        foreach (PuzzleItem i in Items()) {
            if (i.socketHome == null || i.socketHome.Pointer != home.Pointer) continue;
            if (i.itemSocket == PuzzleItemSocket.Both)
                home.pinGroup = home.positionGroup = item.MatchesGroup(PropGroup.GoesInBackpack) ? PropGroup.GoesInBackpack : PropGroup.GoesInHolster;
            return;
        }
    }

    private CastableOutcome Takes(PropGroup group) {
        return new CastableOutcome { propHome = socketHome, needsKey = true, keyType = group };
    }

    // Like the game's backpack: with something in it, it doesn't fit in a backpack or on a belt
    internal static bool SocketIsFull(Prop item) {
        foreach (PuzzleItem i in Items())
            if (i.socketHome != null && i.prop.Pointer == item.Pointer) return i.socketHome.pinnedProp != null;
        return false;
    }

    // ---- Saved progress ----

    // The Custom Item whose socket this item is in, or null
    internal static PuzzleItem SocketHolding(Prop item) {
        PropHome at = item != null ? item.currentHome : null;
        if (at == null) return null;
        foreach (PuzzleItem i in Items()) if (i.socketHome != null && i.socketHome.Pointer == at.Pointer) return i;
        return null;
    }

    // What is in the socket saves only while this item saves and a player wears it
    internal bool SocketSaves => savesOnReload && IsWorn;

    private bool IsWorn { get { PropHome at = prop.currentHome; return at != null && at.parentCharacter != null; } }

    // Host: a player is back. The game gives them what their body wears, except what is on the head, which it lets go of.
    // The new player has no id yet at that moment, so the item goes back on once they do. It also stays on for the first
    // seconds: a hard landing knocks it off, and they may fall through a puzzle that isn't built yet
    private string backTo;
    private float backUntil;

    internal static void PlayerIsBack(Corpse body) {
        Prop hat = body.blindfoldHome != null ? body.blindfoldHome.pinnedProp : null;
        if (hat == null || string.IsNullOrEmpty(body.identifier)) return;
        foreach (PuzzleItem i in Items()) {
            if (i.prop.Pointer != hat.Pointer || i.removeOnRejoin) continue;
            i.backTo = body.identifier;
            i.backUntil = Time.time + 20f;
        }
    }

    private void PutBackOn() {
        if (Time.time > backUntil || prop.exclusiveHolder != null) { backTo = null; return; }   // or someone took it
        if (prop.currentHome != null) return;
        var homes = PropHome.allPropHomes;
        for (int i = 0; i < homes.Count; i++) {
            PropHome home = homes[i];
            if (home == null || home.pinGroup != PropGroup.Blindfold || home.parentCharacter == null || home.parentCharacter.playerNetworking == null) continue;
            if (home.parentCharacter.playerNetworking.identifier != backTo) continue;
            if (home.pinnedProp == null) prop.ServerSetPinned(home);
            return;
        }
    }

    // Every PC. While worn: the item touches nothing (it stays clickable, to take it off), the socket takes things, and the item
    // only comes off once the socket is empty
    private void WatchWorn() {
        if (wornOn == PuzzleWornOn.None || prop == null) return;
        if (backTo != null) PutBackOn();
        bool now = IsWorn;
        if (socketHome != null) {
            socketHome.blockPlacing = !now;
            prop.blockRemovingFromHomes = now && socketHome.pinnedProp != null;
        }
        if (now == worn) return;
        worn = now;
        if (disableCollidersWhileWorn)
            foreach (Collider c in solid) if (c != null) c.excludeLayers = now ? ~(1 << PropZoneLayer) : 0;
        if (!PuzzleSDK.IsHost) return;
        PuzzleEvent e = now ? onPutOn : onTakenOff;
        if (e != null) e.Invoke();
    }
}

} // namespace BigPuzzleSDK
