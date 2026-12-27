// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

// Keeps this object, and everything under it, only in the lobby sizes ticked below. When the puzzle
// loads, it is switched on in those sizes, even if it is off in the editor. In the others it is switched
// off, and SDK components under it aren't built.
// Use it for player-count versions of a room, e.g. a 2-player wall and a 4-player wall.
[PuzzleInfo("Keeps this object only in the lobby sizes selected below. When the puzzle loads, it is switched on in those sizes, even if it is off in the editor, and switched off in the others.")]
[AddComponentMenu("Big Puzzle SDK/Hider")]
public class PuzzleHider : MonoBehaviour {
    [Tooltip("Show in 2-player lobbies.")]
    [SerializeField] private bool show2 = true;

    [Tooltip("Show in 3-player lobbies.")]
    [SerializeField] private bool show3 = true;

    [Tooltip("Show in 4-player lobbies (and larger).")]
    [SerializeField] private bool show4 = true;

    [Tooltip("Show in lobbies with accessibility mode on (the host's \"Enable challenge skipping\" setting). Untick to hide it in those.")]
    [SerializeField] private bool showAccessibility = true;

    [Tooltip("Leave this object and everything under it out of the map miniature.")]
    [SerializeField] private bool excludeFromMiniature = false;

    internal bool ExcludedFromMiniature => excludeFromMiniature;

    // Does a lobby of this size (2, 3 or 4), with accessibility mode on or off, keep this object?
    internal bool ShowsIn(int players, bool accessibilityOn) {
        return (players == 2 ? show2 : players == 3 ? show3 : show4) && (showAccessibility || !accessibilityOn);
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(PuzzleHider))]
internal class PuzzleHiderEditor : UnityEditor.Editor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        UnityEditor.EditorGUILayout.LabelField("Show this object in", UnityEditor.EditorStyles.boldLabel);
        UnityEditor.SerializedProperty p2 = serializedObject.FindProperty("show2");
        UnityEditor.SerializedProperty p3 = serializedObject.FindProperty("show3");
        UnityEditor.SerializedProperty p4 = serializedObject.FindProperty("show4");
        UnityEditor.EditorGUILayout.PropertyField(p2, new GUIContent("2 players", p2.tooltip));
        UnityEditor.EditorGUILayout.PropertyField(p3, new GUIContent("3 players", p3.tooltip));
        UnityEditor.EditorGUILayout.PropertyField(p4, new GUIContent("4+ players", p4.tooltip));
        UnityEditor.SerializedProperty pa = serializedObject.FindProperty("showAccessibility");
        UnityEditor.EditorGUILayout.PropertyField(pa, new GUIContent("Accessibility mode", pa.tooltip));
        UnityEditor.SerializedProperty px = serializedObject.FindProperty("excludeFromMiniature");
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.PropertyField(px, new GUIContent("Exclude from miniature", px.tooltip));
        serializedObject.ApplyModifiedProperties();

        PuzzleChecks.DrawHelpBoxes((PuzzleHider)target);
        if (((PuzzleHider)target).GetComponent<PuzzleSDK>() != null)
            UnityEditor.EditorGUILayout.HelpBox("This is the puzzle's root: unticked lobby sizes won't get the puzzle at all.", UnityEditor.MessageType.Info);
    }
}
#endif

}
