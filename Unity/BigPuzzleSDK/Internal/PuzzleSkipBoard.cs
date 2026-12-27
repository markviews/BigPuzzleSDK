// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;
using UnityEngine.Events;

namespace BigPuzzleSDK {

// The game's "Skip this one?" board: two players hold its two buttons at once to skip the puzzle.
[PuzzleInfo("Two players hold its two buttons at once to skip the puzzle: it counts as won (On Win fires, without confetti) and the gourd appears on the Pillow.\nLike the game's own boards, players only see it when skip boards are switched on in their game.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleSkipBoard : MonoBehaviour {
    [Tooltip("The puzzle was skipped. Fires after the puzzle's On Win.")]
    [SerializeField] private UnityEvent onSkipped;

    private void OnDrawGizmos() {
        // About the size of the board, facing the way it stands in the game
        Gizmos.color = new Color(0.9f, 0.7f, 0.3f, 0.8f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(new Vector3(0f, 0.9f, 0f), new Vector3(1.2f, 1.8f, 0.2f));
        Gizmos.DrawLine(new Vector3(0f, 0.9f, 0f), new Vector3(0f, 0.9f, 0.5f));
    }
}

}
