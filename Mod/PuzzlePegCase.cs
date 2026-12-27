using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Mirror;
using UnityEngine;

namespace BigPuzzleSDK {

// The game's peg tile case (the Trap Room's): nine tiles on a wall behind folding glass doors. While it is shut nobody
// can take a tile or put one in; that, the doors and their sound are the game's own. The game's tiles are left out: it
// holds the Peg Tiles in its list.
public class PuzzlePegCase : PuzzleVanillaCopy {
    public PuzzlePegCase(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector (filled in by the loader); the names must match the Unity-side fields
    internal List<PuzzlePegTile> tiles = new List<PuzzlePegTile>();

    private const int Slots = 9;
    private TrackedPeckState door;   // 1 = open
    private readonly List<PropHome> slots = new List<PropHome>();
    private readonly HashSet<int> pinned = new HashSet<int>();
    private bool started;

    public bool IsOpen => door != null && PeckValue.TryRead(door, out int v) && v == 1;

    internal void SetupCase(GameObject copy) {
        Transform gameTiles = copy.transform.Find("PegTileSet");
        if (gameTiles != null) UnityEngine.Object.DestroyImmediate(gameTiles.gameObject);
        Transform logic = copy.transform.Find("CaseLogic");
        door = logic != null ? logic.GetComponent<TrackedPeckState>() : null;
        if (door == null) Plugin.log.LogWarning($"[PuzzlePegCase] '{name}': the case's doors weren't found, so it can't open.");

        // Left to right, top row first, seen from the front
        for (int i = 0; i < Slots; i++) {
            Transform slot = copy.transform.Find("Slots/PegSlot" + (i == 0 ? "" : " (" + i + ")") + "/PegSlotHome");
            slots.Add(slot != null ? slot.GetComponent<PropHome>() : null);
        }
        for (int i = 0; i < tiles.Count; i++) {
            if (tiles[i] == null) continue;
            if (i >= Slots) { Plugin.log.LogWarning($"[PuzzlePegCase] '{name}': tile '{tiles[i].name}' is entry {i + 1} but the case has {Slots} slots; it was left where it is."); continue; }
            if (slots[i] == null) continue;
            tiles[i].transform.position = slots[i].transform.position;   // each tile spawns where its placeholder is
            tiles[i].transform.rotation = slots[i].transform.rotation;
        }
    }

    // Host: each tile goes in its slot as soon as it is in the world
    internal void Watch() {
        if (!NetworkServer.active) return;
        if (!started) { started = true; Close(); }   // starts shut, even if the case it was copied from is open
        if (pinned.Count >= Slots) return;
        for (int i = 0; i < Slots; i++) {
            if (pinned.Contains(i)) continue;
            if (i >= tiles.Count || tiles[i] == null || slots[i] == null) { pinned.Add(i); continue; }
            Prop prop = tiles[i].SpawnedProp;
            if (prop == null) continue;   // not awake yet
            pinned.Add(i);
            try { prop.ServerSetPinned(slots[i]); }
            catch (Exception ex) { Plugin.log.LogWarning($"[PuzzlePegCase] '{name}' could not put '{tiles[i].name}' in its slot: {ex.GetType().Name}: {ex.Message}"); }
        }
    }

    // ---- Callable from code or from an Inspector event ----
    // Host only: it reaches everyone from the host
    public void Open() { SetOpen(true); }
    public void Close() { SetOpen(false); }

    private void SetOpen(bool open) {
        if (!PuzzleSDK.IsHost || door == null || IsOpen == open) return;
        try { door.SetState(open ? 1 : 0); }
        catch (Exception ex) { Plugin.log.LogWarning($"[PuzzlePegCase] '{name}' could not {(open ? "open" : "close")}: {ex.GetType().Name}: {ex.Message}"); }
    }
}

} // namespace BigPuzzleSDK
