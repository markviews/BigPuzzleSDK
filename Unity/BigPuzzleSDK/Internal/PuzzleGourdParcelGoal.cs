// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;
using UnityEngine.Events;

namespace BigPuzzleSDK {

[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleGourdParcelGoal : MonoBehaviour {
    [Tooltip("On: a parcel put in the cradle opens and wins the puzzle, and the game's lock opener shows. Off: the lock opener is hidden, and putting a parcel in does not open it or win the puzzle (use On Insert for your own reaction).")]
    [SerializeField] private bool winOnInsert = true;

    [Tooltip("A parcel was put in the cradle.")]
    [SerializeField] private UnityEvent onInsert;

    [Tooltip("The parcel was taken out of the cradle.")]
    [SerializeField] private UnityEvent onRemove;
}

}
