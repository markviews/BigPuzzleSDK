// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

public enum WaterType { Pond, River }

// A pond, lake or river of the game's ocean water raised above the sea, optionally coloured.
//  Pond: three or more child objects are the outline; with fewer no water is drawn.
//  River: child objects in order from source to mouth are the centre line, Width wide. Each stretch is flat at the average height of its two points.
// The water has no current and players can walk through it: build the bed with Terrain Patch.
[PuzzleInfo("A pond, lake or river of the game's ocean water raised above the sea, with an optional colour. Pond fills an outline of child points, River follows a line of them.")]
[AddComponentMenu("Big Puzzle SDK/Water/Water Patch")]
public class PuzzleWaterPatch : MonoBehaviour {
    [Tooltip("Pond: water fills the shape made by the child points (none is drawn with fewer than three). River: water follows the line of the child points, Width wide.")]
    [SerializeField] private WaterType waterType = WaterType.Pond;

    [Min(1f), Tooltip("River only: how wide the river is, in metres.")]
    [SerializeField] private float width = 20f;

    [Tooltip("Colour the water (a river is often brown).")]
    [SerializeField] private bool tintWater = false;

    [Tooltip("The water colour. Its alpha is how strongly the colour covers the sea's own.")]
    [SerializeField] private Color tint = new Color(0.17f, 0.09f, 0.03f, 0.92f);

    private void OnDrawGizmos() {
        int n = transform.childCount;
        Color fill = new Color(0.2f, 0.6f, 1f, 0.3f), line = new Color(0.2f, 0.8f, 1f, 1f);
        if (waterType == WaterType.River) {
            for (int i = 0; i + 1 < n; i++) {
                Vector3 a = transform.GetChild(i).position, b = transform.GetChild(i + 1).position;
                Vector3 flat = new Vector3(b.x - a.x, 0f, b.z - a.z);
                if (flat.sqrMagnitude < 0.01f) continue;
                Gizmos.matrix = Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(flat), Vector3.one);
                Gizmos.color = fill;
                Gizmos.DrawCube(Vector3.zero, new Vector3(width, 0.05f, flat.magnitude + width * 0.5f));
                Gizmos.color = line;
                Gizmos.DrawWireCube(Vector3.zero, new Vector3(width, 0.05f, flat.magnitude + width * 0.5f));
                Gizmos.matrix = Matrix4x4.identity;
                Gizmos.DrawLine(a, b);
            }
        } else if (n >= 3) {
            float y = transform.position.y;
            Gizmos.color = line;
            for (int i = 0; i < n; i++) {
                Vector3 a = transform.GetChild(i).position, b = transform.GetChild((i + 1) % n).position;
                Gizmos.DrawLine(new Vector3(a.x, y, a.z), new Vector3(b.x, y, b.z));
            }
        }
        Gizmos.color = Color.white;
        for (int i = 0; i < n; i++) Gizmos.DrawWireSphere(transform.GetChild(i).position, 0.5f);
    }
}

}
