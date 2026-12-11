// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

public enum PuzzleGlassStyle { Window, Rippled, Clear }
public enum PuzzleGlassSound { Muffles, Thick, Soundproof }

// Turns this object's mesh into the game's puzzle glass. Use any mesh, at any size or shape (a
// scaled cube makes a pane). In-game it gets the game's glass material and becomes a solid
// glass wall that muffles (or fully blocks) voices, like the game's own windows.
// The material set here doesn't matter: it's replaced in-game, and the editor shows a preview.
// Only the mesh and colliders on this same object become glass, not its children: put the script on each mesh.
[PuzzleInfo("Turns this mesh into the game's glass. Any shape or size.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleGlass : MonoBehaviour {
    [Tooltip("Window: most of the game's windows. Rippled: the wavier glass of the gourd boxes. Clear: barely distorts.")]
    [SerializeField] private PuzzleGlassStyle style;

    [Tooltip("Muffles: voices come through quieter, like the game's windows. Thick: more muffled. Soundproof: blocks voices completely.")]
    [SerializeField] private PuzzleGlassSound sound;

    [Tooltip("Adds the black wire mesh the game's soundproof windows have, just inside the glass.")]
    [SerializeField] private bool wire;

    [Tooltip("A one-way mirror, like the game's Observation Room window: from one side it is a black mirror, from the other you see straight through. Adds the game's black mirror plane against one face of the pane; rotate the glass to put the mirror on the other side.")]
    [SerializeField] private bool oneWay;

    [Tooltip("Adds a frame around the pane. Frame Style picks which.")]
    [SerializeField] private bool frame;

    [Tooltip("Painted: four bars over the edges, like the game's window frames. Rods: a metal band around the edges, held by rods to strips 30 cm out from each edge, like the glass wall of the game's Blindfold Catwalk.")]
    [SerializeField] private PuzzleGlassFrame frameStyle;

    [Tooltip("Painted frame only: how wide each bar is, in metres.")]
    [SerializeField] private float frameWidth = 0.05f;

    [Tooltip("The frame's colour. White (#FFFFFF) keeps the game's usual colour: nearly black for Painted, orange-yellow for Rods.")]
    [SerializeField] private Color frameColor = Color.white;
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(PuzzleGlass))]
internal class PuzzleGlassEditor : UnityEditor.Editor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        DrawDefaultInspector();
        var glass = (PuzzleGlass)target;
        if (glass.GetComponents<Renderer>().Length == 0)
            UnityEditor.EditorGUILayout.HelpBox("No renderer on this object, so there's no glass to see. Put the script on the mesh itself (a Cube or any mesh); children are not turned into glass.", UnityEditor.MessageType.Warning);
        PuzzleChecks.DrawHelpBoxes(glass);
        Collider[] colliders = glass.GetComponents<Collider>();
        if (colliders.Length > 0) {
            int triggers = 0;
            foreach (Collider c in colliders) if (c.isTrigger) triggers++;
            if (triggers > 0)
                UnityEditor.EditorGUILayout.HelpBox($"{triggers} collider(s) are triggers; they will be made solid in-game.", UnityEditor.MessageType.Warning);
        }
    }
}
#endif

}
