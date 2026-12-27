// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using System.Collections.Generic;
using UnityEngine;

namespace BigPuzzleSDK {

// The game's peg tile case (the Trap Room's): nine tiles on a wall behind folding glass doors. Starts shut.
[PuzzleInfo("The Trap Room's tile case: 9 peg tiles behind folding glass doors. While it is shut, players can't take tiles out or put them in. Call Open() and Close() to move the doors.\nThe center of this object is the center of the case.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzlePegCase : MonoBehaviour {
    [Tooltip("The tiles in the case, in slot order: left to right, top row first, seen from the front. Drag peg tiles from the scene into this list. An empty entry leaves its slot empty.")]
    [SerializeField] private List<PuzzlePegTile> tiles = new List<PuzzlePegTile>();

    internal const int Slots = 9;

    // Where slot i is from the middle of the case (measured from the game's; the front is z)
    internal static Vector3 SlotPosition(int i) { return new Vector3(0.5f - 0.5f * (i % 3), 0.5f - 0.5f * (i / 3), 0f); }

    // Host only. Opens or shuts the doors for every player.
    public void Open() { }
    public void Close() { }

    // Read-only for scripts
    public bool IsOpen => false;

    private void OnDrawGizmos() {
        Gizmos.color = new Color(0.3f, 0.5f, 0.9f, 0.8f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(1.6f, 1.6f, 0.27f));
        for (int i = 0; i < Slots; i++) Gizmos.DrawWireCube(SlotPosition(i), new Vector3(0.45f, 0.45f, 0.05f));
        Gizmos.DrawLine(Vector3.zero, new Vector3(0f, 0f, 0.6f));   // out of the front
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(PuzzlePegCase))]
internal class PuzzlePegCaseEditor : UnityEditor.Editor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        UnityEditor.EditorGUI.BeginChangeCheck();
        DrawDefaultInspector();
        bool changed = UnityEditor.EditorGUI.EndChangeCheck();
        var pegCase = (PuzzlePegCase)target;
        var list = new UnityEditor.SerializedObject(pegCase).FindProperty("tiles");
        if (list.arraySize > PuzzlePegCase.Slots)
            UnityEditor.EditorGUILayout.HelpBox($"The case has {PuzzlePegCase.Slots} slots, so the last {list.arraySize - PuzzlePegCase.Slots} tile(s) stay where they are.", UnityEditor.MessageType.Warning);
        if (GUILayout.Button("Snap Tiles To Case") || changed) {
            for (int i = 0; i < list.arraySize && i < PuzzlePegCase.Slots; i++) {
                var tile = list.GetArrayElementAtIndex(i).objectReferenceValue as PuzzlePegTile;
                if (tile == null) continue;
                UnityEditor.Undo.RecordObject(tile.transform, "Snap peg tile to case");
                tile.transform.position = pegCase.transform.position + pegCase.transform.rotation * PuzzlePegCase.SlotPosition(i);
                tile.transform.rotation = pegCase.transform.rotation;
            }
        }
        PuzzleChecks.DrawHelpBoxes(pegCase);
    }
}
#endif

}
