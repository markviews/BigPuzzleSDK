// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

namespace BigPuzzleSDK {

// The game's image sets.
public enum PuzzleImageSet {
    A, B, C, D, Scout, Circle, Pontiff, Camo, LargeA,
    [UnityEngine.InspectorName("Custom Black and White")] Custom4x4,
    [UnityEngine.InspectorName("Custom Color")] Custom4x4Color
}

// How many flaps the display has (the game's 1-, 2-, 3- and 5-slot frames)
internal enum PuzzleDisplaySize { One, Two, Three, Five, StaticOne, StaticFour, StaticFive }

// The game's split-flap image display.
[PuzzleInfo("Display a tile")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleDisplay : MonoBehaviour {
    [Tooltip("The frame: 1, 2, 3 or 5 flaps, or a Static one (One, Four or Five): a fixed frame with a peg tile stuck into it that can never be picked up. A static frame doesn't flip: its pictures change at once. Four has four tiles. Everything else works the same. Each flap shows its own picture, numbered from the left (flap 1 is the far left). A Peg Board picks which flap each of its slots follows. With Copy Display set, only the frames with as many flaps as the display it follows are offered (One or Static One, Five or Static Five).")]
    [SerializeField] private PuzzleDisplaySize size = PuzzleDisplaySize.One;

    [Tooltip("Static frames only (a copy of one too): show the little marker at the start of the frame. Off by default.")]
    [SerializeField] private bool startMarker = false;

    [Tooltip("On (the default): when the puzzle starts, each flap takes a random Peg Tile. Off: the display takes no tile, and only SetImage / Randomize change it. A display that copies another ignores this.")]
    [SerializeField] private bool randomOnStart = true;

    [Tooltip("On (the default): the display goes blank when the puzzle stops. Off: it keeps its picture, and (with Random On Start on) takes its random picture when the puzzle loads, before any start, so a static panel is filled in. A display that copies another ignores this.")]
    [SerializeField] private bool clearOnStop = true;

    [Tooltip("Optional. Always shows whatever the other display shows, with the same flip. It doesn't take a tile of its own.")]
    [SerializeField] private PuzzleDisplay copyDisplay;

    // Read-only for scripts: the image number being shown on flap 1 (0 = blank)
    public int Image => 0;

    // Read-only for scripts: the image number being shown on a flap (1 is the far left; 0 = blank)
    public int GetImage(int flap) { return 0; }

    // Read-only for scripts: the set being shown
    public PuzzleImageSet ImageSet => PuzzleImageSet.A;

    // Read-only for scripts: how many flaps the display has (1, 2, 3 or 5)
    public int FlapCount => size == PuzzleDisplaySize.Two ? 2 : size == PuzzleDisplaySize.Three ? 3 : size == PuzzleDisplaySize.StaticFour ? 4 : size == PuzzleDisplaySize.Five || size == PuzzleDisplaySize.StaticFive ? 5 : 1;

    // Read-only for scripts: the set shown on a flap (1 is the far left)
    public PuzzleImageSet GetImageSet(int flap) { return PuzzleImageSet.A; }

    // Host only. Flips a flap (1 is the far left) to an image of the set it shows (0 = blank). It flips in the world for every player. A display with Copy Display set does nothing. The puzzle's start deals new pictures and its stop blanks them.
    public void SetImage(int flap, int image) { }

    // Host only. As above, and switches the flap to another of the game's sets (not Custom).
    public void SetImage(int flap, PuzzleImageSet set, int image) { }

    // Host only. This display's flaps flip to new random pictures from the puzzle's Peg Tiles, leaving out the pictures the puzzle's other displays show now (never the same tile twice). Works whether or not the puzzle is running. A display with Copy Display set does nothing.
    public void Randomize() { }

    // Host only. Every flap goes blank.
    public void Clear() { }

    // Host only. One flap (1 is the far left) goes blank.
    public void Clear(int flap) { }

}

}
