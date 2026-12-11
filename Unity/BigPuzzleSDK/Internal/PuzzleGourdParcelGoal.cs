// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

// The cradle a Gourd Parcel goes in (the Kick Up Pits parcel opener).
[PuzzleInfo("The cradle for a Gourd Parcel (a Vanilla Item type). A parcel put in it opens, releasing its gourd, and the puzzle is won: use the puzzle's On Win. The parcel is open again after a reload. It has no events or functions of its own.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleGourdParcelGoal : MonoBehaviour {}

}
