// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

namespace BigPuzzleSDK {

// The peg tile picture sets. The numbers match PuzzleImageSet's (A = 0, B = 1, D = 3,
// Pontiff = 6, Custom Black and White = 9, Custom Color = 10), so the game's set is found by the same number and older tiles keep
// their setting.
public enum PuzzlePegSet {
    Shapes = 0, Peg = 1, Emotes = 3, Scribbles = 6,
    [InspectorName("Custom Black and White")] Custom4x4 = 9,
    [InspectorName("Custom Color")] Custom4x4Color = 10
}

// How many cells a Custom sheet has across and down (the number 0 is the older, 4 x 4 sheet)
public enum PuzzleGridSize {
    [InspectorName("4x4")] Grid4x4 = 0,
    [InspectorName("5x5")] Grid5x5 = 1,
    [InspectorName("6x6")] Grid6x6 = 2
}

// A game peg tile showing one picture. Players carry it and hang it on a PuzzlePegBoard.
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzlePegTile : MonoBehaviour {
    [SerializeField] private PuzzlePegSet imageSet;

    [Tooltip("Picture number in the set. Custom sets start at 0; Vanilla sets start at 1 due to compatibility with old SDK versions")]
    [SerializeField] private int image = 1;

    [Tooltip("Only shows through Invisible Ink View telescope")]
    [SerializeField] private bool invisibleInkView;

    [Tooltip("How many cells the custom sheet has across and down")]
    [SerializeField] private PuzzleGridSize gridSize;

    [Tooltip("The texture for the custom image set")]
    [SerializeField] private Texture2D customSheet;

    // Read-only for scripts
    public PuzzlePegSet ImageSet => imageSet;
    public int Image => image;
}

}
