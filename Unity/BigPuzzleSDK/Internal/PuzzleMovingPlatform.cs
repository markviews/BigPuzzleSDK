// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

[PuzzleInfo("Carries the players standing on this object while it moves. Can be moved using an animator or a script. Script needs to move using physics not transform.")]
[AddComponentMenu("Big Puzzle SDK/Moving Platform")]
public class PuzzleMovingPlatform : MonoBehaviour {
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(PuzzleMovingPlatform))]
internal class PuzzleMovingPlatformEditor : UnityEditor.Editor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        var platform = (PuzzleMovingPlatform)target;
        if (platform.GetComponentsInChildren<Collider>(true).Length == 0)
            UnityEditor.EditorGUILayout.HelpBox("No collider on this object or under it, so there is nothing for players to stand on.", UnityEditor.MessageType.Warning);
        PuzzleChecks.DrawHelpBoxes(platform);
    }
}
#endif

}
