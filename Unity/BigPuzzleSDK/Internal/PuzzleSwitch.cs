// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

namespace BigPuzzleSDK {

public enum PuzzleSwitchStyle { LightSwitch, TrainSwitch }

// The game's light switch, or the blue one that turns the train's lights on and off.
[PuzzleInfo("A switch to toggle things. On or Off event is ran based on state on load.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleSwitch : MonoBehaviour {
    [Tooltip("Light Switch: the game's light switch.\nTrain Switch: the blue switch for the train's lights.")]
    [SerializeField] private PuzzleSwitchStyle style;

    [Tooltip("The colour of the Train Switch. The game's is blue (#4578E3).")]
    [SerializeField] private Color trainColor = new Color(0.269f, 0.471f, 0.89f, 1f);

    [Tooltip("Saves / Loads state between game restarts.")]
    [SerializeField] private bool savesOnReload = false;

    [Tooltip("State the switch starts in. true = on")]
    [SerializeField] private bool defaultState = false;

    [SerializeField] private UnityEvent onTurnedOn;
    [SerializeField] private UnityEvent onTurnedOff;

    // Flips the switch from a script. Host only: it moves for every player. callFunc: also fire On Turned On / On Turned Off.
    public void TurnOn(bool callFunc = true) { }
    public void TurnOff(bool callFunc = true) { }

    // Read-only for scripts
    public bool IsOn => false;
}

}
