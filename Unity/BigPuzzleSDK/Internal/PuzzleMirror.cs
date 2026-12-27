// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

// Makes one side of this object's flat mesh a mirror, at any size.
[PuzzleInfo("Turns this flat mesh into a mirror on one side, like the game's Salon mirror. Stretch it to any size.\nThe wooden board is a separate object under it: delete it to use the mirror on its own.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleMirror : MonoBehaviour {
    [Header("Reflects")]
    [Tooltip("Players and everything they can pick up, with their effects, like the laser pointer's beam. The game's own mirrors show only this.")]
    [SerializeField] private bool playersAndItems = true;

    [Tooltip("The room, the landscape and your puzzle's own objects, with their particles, like confetti. The world is drawn a second time while the mirror is in view, so this costs frame rate.")]
    [SerializeField] private bool world = false;

    [Tooltip("The sky. When off, the mirror is light silver wherever there is nothing else to show.")]
    [SerializeField] private bool skybox = false;
}

}
