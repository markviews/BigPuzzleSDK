// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

[PuzzleInfo("Keeps this object's Animator in sync for every player")]
[AddComponentMenu("Big Puzzle SDK/Animation Sync")]
[RequireComponent(typeof(Animator))]
public class PuzzleAnimationSync : MonoBehaviour {
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(PuzzleAnimationSync))]
internal class PuzzleAnimationSyncEditor : UnityEditor.Editor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        var sync = (PuzzleAnimationSync)target;
        Animator animator = sync.GetComponent<Animator>();
        if (animator == null)
            UnityEditor.EditorGUILayout.HelpBox("There is no Animator on this object. Put this script on the same object as the Animator.", UnityEditor.MessageType.Warning);
        else if (animator.runtimeAnimatorController == null)
            UnityEditor.EditorGUILayout.HelpBox("The Animator has no Controller, so there is nothing to sync.", UnityEditor.MessageType.Warning);
        if (sync.GetComponent<Animation>() != null)
            UnityEditor.EditorGUILayout.HelpBox("Only the Animator is synced, not the older Animation component.", UnityEditor.MessageType.Warning);
        PuzzleChecks.DrawHelpBoxes(sync);
    }
}
#endif

}
