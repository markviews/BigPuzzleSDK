// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;
using UnityEngine.Events;

namespace BigPuzzleSDK {

// Players can paint this object with the game's paintbrush.
[PuzzleInfo("Players can paint this object: click it while holding a paintbrush with paint on it, and it takes the brush's colour.\nIt needs a collider, here or on a child. Use a Vanilla Item (Paintbrush) for the brush and Paint Swatches for the colours.")]
[AddComponentMenu("Big Puzzle SDK/Paintable")]
[DisallowMultipleComponent]
public class PuzzlePaintable : MonoBehaviour {
    [Tooltip("Also paint the models on child objects. Off paints only the model on this object.")]
    [SerializeField] private bool paintChildren = true;

    [Tooltip("Saved with the game: the paint comes back after a reload, and On Painted fires for it again.")]
    [SerializeField] private bool savesOnReload = false;

    [Tooltip("A player painted it, or painted it another colour. Fires for every player.")]
    [SerializeField] private UnityEvent onPainted;

    // Host only. Takes the paint off, for every player.
    public void Clear() { }

    // Whether it has paint on it, and the paint's colour (clear when it has none). The mod answers these in-game.
    public bool IsPainted => false;
    public Color PaintColor => Color.clear;
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(PuzzlePaintable))]
internal class PuzzlePaintableEditor : UnityEditor.Editor {
    public override void OnInspectorGUI() {
        var paintable = (PuzzlePaintable)target;
        PuzzleChecks.DrawInfo(paintable);
        DrawDefaultInspector();
        if (paintable.GetComponentInChildren<Collider>(true) == null)
            UnityEditor.EditorGUILayout.HelpBox("There is no collider here or on a child, so players can't click it. Add one, such as a Box Collider.", UnityEditor.MessageType.Warning);
        PuzzleChecks.DrawHelpBoxes(paintable);
    }
}
#endif

}
