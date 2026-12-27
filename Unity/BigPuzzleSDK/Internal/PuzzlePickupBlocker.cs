using UnityEngine;

namespace BigPuzzleSDK {

[PuzzleInfo("Players can't pick each other up through this object's collider(s). Items and buttons still work through it, and nobody bumps into it. It works like a window: it does nothing for two players who are both inside it.")]
[RequireComponent(typeof(Collider))]
[AddComponentMenu("")]
public class PuzzlePickupBlocker : MonoBehaviour {
    private void OnDrawGizmos() {
        Gizmos.color = new Color(0.9f, 0.2f, 0.6f, 0.25f);
        PuzzleZoneGizmo.Draw(this);
    }
}

}
