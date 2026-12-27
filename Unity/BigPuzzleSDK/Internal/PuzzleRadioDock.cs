// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BigPuzzleSDK {

// Must stay in the same order as the mod's enum
public enum PuzzleRadioDockSound {
    [InspectorName("Stage (loud, carries about 250 m)")] Stage,
    [InspectorName("Room (carries about 40 m)")] Room,
}

// The table on the game's Speaker Stage: plug an FM Radio in and it plays on the speakers.
[PuzzleInfo("Players put an FM Radio (a Vanilla Item) on it, and what the radio is tuned to plays from the Speakers. A radio that is off plays nothing. It can only be tuned while held, not while docked.\nStations the lobby hasn't found yet play static, like on the radio itself. The game's own radios don't fit, only ones from your puzzle.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleRadioDock : MonoBehaviour {
    [Tooltip("Where the sound comes from. Any object works: an Intercom Speaker, a speaker model or an empty object. Left and right play from them in turn. Empty = it comes from the dock.")]
    [SerializeField] private List<Transform> speakers = new List<Transform>();

    [Tooltip("Stage: the Speaker Stage's big speakers, with their echo and hum. Room: as loud as a hand radio.")]
    [SerializeField] private PuzzleRadioDockSound sound = PuzzleRadioDockSound.Stage;

    [Tooltip("Shows the cable with the plug. It runs over the floor in front of the table and ends about 4.6 m to one side.")]
    [SerializeField] private bool showCable = true;

    [Tooltip("A radio was put on the dock.")]
    [SerializeField] private UnityEvent onDocked;

    [Tooltip("The radio was taken off the dock.")]
    [SerializeField] private UnityEvent onUndocked;

    // Read-only for scripts
    public bool IsDocked => false;
    public int Station => 0;   // 1 to 7, or 0 while no radio is docked or it's off

    private void OnDrawGizmosSelected() {
        Gizmos.color = new Color(0.3f, 0.8f, 1f);
        foreach (Transform t in speakers) {
            if (t == null) continue;
            Gizmos.DrawLine(transform.position, t.position);
            Gizmos.DrawWireSphere(t.position, 0.15f);
        }
    }
}

}
