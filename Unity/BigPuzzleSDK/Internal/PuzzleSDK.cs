// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

namespace BigPuzzleSDK {

// What a puzzle is, for the modded gourd tower. Must match the mod's enum, in the same order.
public enum PuzzleType { Puzzle, Tower, None }

// The puzzle's main component: one on the puzzle's root object.
// Inspector fields set where the puzzle spawns; the events tell you when it starts, stops and is won.
[PuzzleInfo("The puzzle's main component: one on the puzzle's root object. The puzzle spawns in-game exactly where this object sits in your scene (position and rotation). OnPuzzleStop fires once when the puzzle spawns, so set up the starting look there.")]
[AddComponentMenu("Big Puzzle SDK/Puzzle SDK")]
public class PuzzleSDK : MonoBehaviour {
    [Tooltip("Ctrl+F1 (creator keys on) teleports you here. For testing.")]
    [SerializeField] private Transform debugTeleport;

    [Tooltip("Test sessions (Host > Puzzle SDK) put test player 1 at the first of these, player 2 at the second, and so on. A test player without one stands in a row beside Debug Teleport, where you start.")]
    [SerializeField] private List<Transform> testSpawns;

    [Tooltip("Puzzle: a challenge that rewards a gourd (needs one PuzzleGourdVice or one PuzzleBox to hold the gourd, and one PuzzlePillow). Tower: a gourd tower (needs at least one PuzzleGourdPlinth). None: anything else.")]
    [SerializeField] private PuzzleType puzzleType = PuzzleType.Puzzle;

    [Tooltip("The colour of this puzzle's gourd (Vice or Box). Only used when Puzzle Type is Puzzle. The default is the usual modded teal.")]
    [ColorUsage(false)]
    [SerializeField] private Color gourdColor = new Color(0.15f, 0.75f, 0.7f, 1f);

    [Tooltip("A start switch was flipped on.")]
    [SerializeField] private UnityEvent onPuzzleStart;

    [Tooltip("The puzzle stopped. Also fires once when the puzzle spawns: set up its starting look here.")]
    [SerializeField] private UnityEvent onPuzzleStop;

    [SerializeField] private UnityEvent onWin;

    // Read-only for scripts
    public bool IsWon => false;
    public bool IsRunning => false;

    // True on the host (and in single player). SDK functions only take effect on the host.
    public static bool IsHost => true;

    // Every player of the lobby, read-only: the host first, then by when they joined; the same order on every PC.
    // A player who leaves stays in their place with isOnline false (and comes back to it if they rejoin).
    public static IReadOnlyList<PuzzlePlayer> players => System.Array.Empty<PuzzlePlayer>();

    // The puzzle (PuzzleSDK) that owns this object, or null. Handy for a script that has no reference to it.
    public static PuzzleSDK Of(Transform t) { return t == null ? null : t.root.GetComponentInChildren<PuzzleSDK>(true); }

    // Called by the plugin class the exporter adds to your scripts DLL. Not for your own code.
    public static void RegisterAssemblyOf(object anyObject) { }

    // Host only. Does what a player flipping the Start Switch on does: every Start Switch in this puzzle moves in the world (for every player) and OnPuzzleStart fires. Does nothing if already running, or if the puzzle has no Start Switch.
    public void StartPuzzle() { }

    // Host only. Does what a player flipping the Start Switch back does: the switches move and OnPuzzleStop fires. Does nothing if not running.
    public void StopPuzzle() { }

    // Host only. Fires every PuzzleConfetti and releases every PuzzleGourdVice, then onWin. Does not stop the puzzle: players flip the Start Switch back for that.
    public void Win() { }
}

}
