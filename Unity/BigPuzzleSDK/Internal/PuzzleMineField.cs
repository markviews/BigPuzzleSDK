// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BigPuzzleSDK {

// Picks which of the Mines under it are mines, so you don't have to set each one.
[PuzzleInfo("Put mines under this object")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleMineField : MonoBehaviour {
    [Tooltip("The share of the Mines under this object that are mines. 25 with 8 Mines makes exactly 2 mines.")]
    [Range(0f, 100f)]
    [SerializeField] private float minePercent = 25f;

    [Tooltip("Optional. Each bar's Total is set to the number of safe Mines and goes up as each one is opened. A mine opening calls Fail() on it.")]
    [SerializeField] private List<PuzzleProgressBar> progressBars = new List<PuzzleProgressBar>();

    [Tooltip("Every safe Mine (the ones that aren't mines) has been opened.")]
    [SerializeField] private UnityEvent onSuccess;

    [Tooltip("A mine Mine was opened. Fail() has already been called on the Progress Bars.")]
    [SerializeField] private UnityEvent onFail;

    // Host only. Picks the mines again, at random.
    public void Scramble() { }
}

}
