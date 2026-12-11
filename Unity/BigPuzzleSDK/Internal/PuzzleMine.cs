// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

// A capsule from the game's memory bombs puzzle: it holds a mine or a harmless bubble, and Open() shows which.
[PuzzleInfo("The Poke Button under it calls Open()")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleMine : MonoBehaviour {
    // Read-only for scripts
    public bool IsMine => false;   // what is inside
    public bool IsOpen => false;   // the capsule is open (a mine has gone off, or the bubble is out)

    // Host only. Sets what is inside. Can be called any time (for example from On Puzzle Start to scramble the puzzle).
    public void SetMine(bool value) { }

    // Host only. Opens the capsule. The Poke Button under this object calls it when it is pressed.
    public void Open() { }

    // Host only. Closes the capsule and makes the Poke Button pressable again.
    public void Close() { }
}

}
