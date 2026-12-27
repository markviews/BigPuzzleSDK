// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BigPuzzleSDK {

// The Second Goodbye's printer: slides out cue cards one at a time.
[PuzzleInfo("Prints Cue Cards (Vanilla Items in your puzzle) one at a time. The first one is waiting when the puzzle loads. A card stays hidden until it is printed, so it doesn't matter where you place it.\nIf a card is still in the slot, the next one waits until it is taken.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleCueCardPrinter : MonoBehaviour {
    [Tooltip("The cards it prints, in this order. Each is a Vanilla Item set to Cue Card, with its own Default Text.")]
    [SerializeField] private List<PuzzleVanillaItem> cards = new List<PuzzleVanillaItem>();

    [Min(0f), Tooltip("Seconds after a card is taken until the next one is printed by itself. 0 = only Print() prints the next one. The first card is always printed when the puzzle loads.")]
    [SerializeField] private float autoPrintSeconds = 30f;

    // Unity only shows its "Dynamic int" functions for a concrete class like this one
    [System.Serializable] public class PuzzleCardTakenEvent : UnityEvent<int> { }

    [Tooltip("A player took a card. Pick a \"Dynamic int\" function to get its number: 1 = the first in the list.")]
    [SerializeField] private PuzzleCardTakenEvent onTake;

    [Tooltip("The last card was taken: every card in the list is out. Runs right after On Take, and not again for a card that was reprinted.")]
    [SerializeField] private UnityEvent onTakeLast;

    // Read-only for scripts: a card is in the slot
    public bool HasCard => false;

    // Host only. Prints the next card that hasn't been printed yet. Does nothing after the last one.
    public void Print() { }

    // Host only. Prints a certain card: 1 = the first in the list. One that was printed before comes back to the printer (unless a player carries it).
    public void PrintCard(int number) { }
}

}
