// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

// Foam round an object that floats in the water, and a trail behind it when it moves. It is the game's own foam, painted into the water.
[PuzzleInfo("Foam round something that floats, like a boat, and a trail behind it when it moves. Put it at the water's surface.")]
[AddComponentMenu("Big Puzzle SDK/Water/Water Foam")]
public class PuzzleWaterFoam : MonoBehaviour {
    [Min(0.5f), Tooltip("How wide the object is at the water's surface, in metres (left to right).")]
    [SerializeField] private float width = 3f;

    [Min(0.5f), Tooltip("How long the object is at the water's surface, in metres (front to back). The blue arrow is the front.")]
    [SerializeField] private float length = 8f;

    [Range(0f, 10f), Tooltip("How many seconds the trail stays on the water when the object moves at 4 metres a second or faster. Slower objects leave a shorter trail. 0 is no trail.")]
    [SerializeField] private float trailSeconds = 5f;

    private void OnDrawGizmos() {
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);   // real metres, whatever the object's scale
        float x = width * 0.5f, z = length * 0.5f;
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(width, 0f, length));
        float band = 0.4f + Mathf.Min(width, length) * 0.15f;     // how far out the foam round it goes
        Gizmos.color = new Color(1f, 1f, 1f, 0.4f);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(width + band * 2f, 0f, length + band * 2f));
        // the trail it leaves at 4 metres a second, fading out
        const int steps = 10;
        for (int i = 0; i < steps && trailSeconds > 0f; i++) {
            float a = -z - i * trailSeconds * 4f / steps, b = -z - (i + 1) * trailSeconds * 4f / steps, half = x * 1.5f;
            Gizmos.color = new Color(1f, 1f, 1f, 0.8f * (1f - (float)i / steps));
            Gizmos.DrawLine(new Vector3(-half, 0f, a), new Vector3(-half, 0f, b));
            Gizmos.DrawLine(new Vector3(half, 0f, a), new Vector3(half, 0f, b));
            Gizmos.DrawLine(new Vector3(-half, 0f, a), new Vector3(half, 0f, a));
        }
        Gizmos.color = new Color(0.3f, 0.6f, 1f);
        float tip = z + Mathf.Max(1f, width * 0.4f);
        Gizmos.DrawLine(new Vector3(0f, 0f, z), new Vector3(0f, 0f, tip));
        Gizmos.DrawLine(new Vector3(0f, 0f, tip), new Vector3(-0.4f, 0f, tip - 0.5f));
        Gizmos.DrawLine(new Vector3(0f, 0f, tip), new Vector3(0.4f, 0f, tip - 0.5f));
    }
}

}
