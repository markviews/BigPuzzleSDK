// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;
using UnityEngine.Serialization;

namespace BigPuzzleSDK {

// Ocean waves along a coast you build: put this on an empty object with one child per point of the shore line, in order.
// The waves are on the right of the line (first point to last, from above; the orange arrows show it): land on the left, or tick Reverse.
[PuzzleInfo("Place empty child objects along the shore. Arrows should point AWAY from land.")]
[AddComponentMenu("Big Puzzle SDK/Water/Waves")]
public class PuzzleWaterWaves : MonoBehaviour {
    [Header("Waves")]
    [Min(0f), Tooltip("How far out from the shore line the waves reach, in metres. 70 = like the game's own shore. 0 = no waves at all, only the push (for a boat: the points follow it, the waves can't).")]
    [SerializeField] private float waveDistance = 70f;

    [Tooltip("Flips which side of the line the waves come in on. The orange arrows in the Scene view point the way the waves go: away from the land.")]
    [SerializeField] private bool reverse;

    [Range(0f, 1f), Tooltip("How big the waves are. 1 is the game's full strength, which can fold over on small islands; 0.5 looks good on most.")]
    [SerializeField] private float waveStrength = 0.5f;

    [Header("Shore look")]
    [Min(0f), Tooltip("How far out from the line the water is tinted like shallow water, in metres, on the same side as the waves. 0 = no tint.")]
    [SerializeField] private float tintWidth = 25f;

    [Tooltip("The shallow-water colour. Alpha is how strong it is.")]
    [SerializeField] private Color tintColor = new Color(0.1f, 0.65f, 0.6f, 0.6f);

    [Min(0f), Tooltip("How far out from the line there is foam on the water, in metres, on the same side as the waves. It is thickest at the line. 0 = no foam.")]
    [SerializeField] private float foamWidth;

    [Header("Ocean push")]
    [Min(0f), Tooltip("Within this many metres of the shore line (on either side) a swimmer can only move towards it, the way the game keeps swimmers near land. 0 = off: the game's own rules are left alone. Select this object to see the area in the Scene view.")]
    [SerializeField] private float pushDistance;

    [Min(0f), Tooltip("Only used when Push Distance is above 0. Within this many metres of the shore line swimmers move freely, so they can float near the shore (or around a boat). Further out, up to Push Distance, they can only move towards the line. Set it equal to Push Distance for no limit at all.")]
    [SerializeField, FormerlySerializedAs("bufferDistance")] private float noPushDistance = 5f;

    private void OnDrawGizmos() {
        Gizmos.color = new Color(0.2f, 0.7f, 1f, 1f);
        Vector3 previous = default;
        for (int i = 0; i < transform.childCount; i++) {
            Vector3 p = transform.GetChild(i).position;
            Gizmos.DrawWireSphere(p, 1.5f);
            if (i > 0) Gizmos.DrawLine(previous, p);
            previous = p;
        }
        DrawArrows();
        DrawEdge(waveDistance, new Color(0.4f, 0.9f, 1f, 0.9f));
        DrawEdge(foamWidth, Color.white);
    }

    // A line this far out from the shore line on the wave side: where the waves (light blue) or the foam (white) end
    private void DrawEdge(float distance, Color color) {
        int n = transform.childCount;
        if (distance <= 0f || n < 2) return;
        var pts = new Vector3[n];
        for (int i = 0; i < n; i++) { Vector3 q = transform.GetChild(reverse ? n - 1 - i : i).position; pts[i] = new Vector3(q.x, 0f, q.z); }
        Vector3[] edge = new Vector3[n];
        for (int i = 0; i < n; i++) {
            Vector3 normal = Vector3.zero, first = Vector3.zero;
            if (i > 0) { first = RightOf(pts[i] - pts[i - 1]); normal += first; }
            if (i < n - 1) { Vector3 next = RightOf(pts[i + 1] - pts[i]); normal += next; if (i == 0) first = next; }
            if (normal.sqrMagnitude < 0.0001f) { edge[i] = pts[i]; continue; }
            normal.Normalize();
            float miter = Mathf.Min(2f, 1f / Mathf.Max(0.5f, Vector3.Dot(normal, first)));
            edge[i] = pts[i] + normal * distance * miter + Vector3.up * 0.1f;
        }
        Gizmos.color = color;
        for (int i = 1; i < n; i++) Gizmos.DrawLine(edge[i - 1], edge[i]);
        Gizmos.DrawLine(pts[0] + Vector3.up * 0.1f, edge[0]);
        Gizmos.DrawLine(pts[n - 1] + Vector3.up * 0.1f, edge[n - 1]);
    }

    private static Vector3 RightOf(Vector3 along) {
        along.y = 0f;
        return along.sqrMagnitude < 0.0001f ? Vector3.zero : new Vector3(along.z, 0f, -along.x).normalized;
    }

    private void DrawArrows() {
        Gizmos.color = new Color(1f, 0.55f, 0.1f, 1f);
        int n = transform.childCount;
        for (int k = 0; k + 1 < n; k++) {
            int a = reverse ? n - 1 - k : k, b = reverse ? n - 2 - k : k + 1;
            Vector3 from = transform.GetChild(a).position, to = transform.GetChild(b).position;
            Vector3 along = to - from; along.y = 0f;
            float len = along.magnitude;
            if (len < 0.01f) continue;
            along /= len;
            Vector3 side = new Vector3(along.z, 0f, -along.x);      // the right-hand side
            Vector3 mid = (from + to) * 0.5f;
            float size = Mathf.Clamp(len * 0.2f, 1f, 4f);
            Vector3 tip = mid + side * size;
            Gizmos.DrawLine(mid, tip);
            Gizmos.DrawLine(tip, tip - side * size * 0.3f + along * size * 0.2f);
            Gizmos.DrawLine(tip, tip - side * size * 0.3f - along * size * 0.2f);
        }
    }
}

}
