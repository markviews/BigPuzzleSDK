// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

namespace BigPuzzleSDK {

public enum PuzzleButtonStyle { Button, BrakeLever }

// The game's hold button, or the train's brake lever: onPressed when pushed in, onReleased when let go.
// Wire onPressed to PuzzleBox/PuzzleGourdPlinth.HoldToOpen() for "open while held".
[PuzzleInfo("On Pressed fires when it's pushed in or pulled, On Released when it's let go.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleButton : PuzzleButtonBase {
    [Tooltip("Button: the game's push button.\nBrake Lever: the lever that stops the train. It comes with its stand and is pulled towards the blue arrow.")]
    [SerializeField] private PuzzleButtonStyle style;

    [Tooltip("The colour of the Button. The game's buttons are red (#E7654F), the train's are green (#499938).")]
    [SerializeField] private Color buttonColor = new Color(0.906f, 0.396f, 0.31f, 1f);

    [Tooltip("The colour of the Brake Lever's stand. The game's trains use yellow (#FFD23A), red (#BA3103) and green (#497737).")]
    [SerializeField] private Color standColor = new Color(1f, 0.824f, 0.227f, 1f);

    [Tooltip("The colour of the Brake Lever's handle. The game's is blue (#2258B8).")]
    [SerializeField] private Color handleColor = new Color(0.132f, 0.346f, 0.721f, 1f);

    [SerializeField] private UnityEvent onPressed;
    [SerializeField] private UnityEvent onReleased;

    // Read-only for scripts
    public bool IsHeld => false;     // a player is holding it
}

}
