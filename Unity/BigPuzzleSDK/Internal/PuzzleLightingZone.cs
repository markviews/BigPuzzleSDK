// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

// In the order of the game's own list. The names are the places the game uses each look in.
public enum PuzzleLightingLook {
    [InspectorName("Tunnel (dark)")] Tunnel,
    [InspectorName("Silent Gauntlet (dim blue-grey)")] Gauntlet,
    [InspectorName("Bell Room (pitch black)")] BellRoom,
    [InspectorName("Goodbye Chapel (dim, warm)")] GoodbyeChapel,
    [InspectorName("Dream (orange and white)")] Dream,
    [InspectorName("Goodbye Void (white)")] GoodbyeVoid,
}

// Changes the sun, sky light and fog for a player whose camera is inside the collider(s) on this object.
[PuzzleInfo("While a player is inside its collider(s), their sun, sky light and fog change to one of the game's own looks, like in its tunnels. Lamps still light things up, so it can make a room truly dark.\nIt changes everything that player sees, also what's outside the zone, and nothing for players outside it.")]
[RequireComponent(typeof(Collider))]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleLightingZone : MonoBehaviour {
    [Tooltip("Which of the game's looks to use.")]
    [SerializeField] private PuzzleLightingLook look;

    [Range(0f, 1f), Tooltip("0 = no change, 1 = the full look.")]
    [SerializeField] private float strength = 1f;

    [Min(0f), Tooltip("Seconds to fade in when a player enters, and out when they leave.")]
    [SerializeField] private float fadeSeconds = 1f;

    private void OnDrawGizmos() {
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.2f);
        PuzzleZoneGizmo.Draw(this);
    }
}

}
