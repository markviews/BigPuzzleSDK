// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

// The game's gourd marker from the map room. It does not position itself.
[PuzzleInfo("The map room's little gourd marker, in three states: puzzle not won (gourd upright), won but the gourd not turned in (gourd on its side), gourd turned in (flag sticking out of it). The Miniature shows once the puzzle is won. Place it yourself; it does not move to the game's map.")]
[AddComponentMenu("Big Puzzle SDK/Map Marker")]
public class PuzzleMapMarker : MonoBehaviour {
    [Tooltip("Optional: a small model of the puzzle. Shown once the puzzle is won. Make it a child of this object or anywhere in the puzzle.")]
    [SerializeField] private GameObject miniature;

    [Tooltip("The longest side of the miniature the Generate Miniature button makes, in metres. The game's own map miniatures are about 0.2 to 1.5 m.")]
    [SerializeField, Range(0.05f, 2f)] private float miniatureSize = 0.3f;
}

}
