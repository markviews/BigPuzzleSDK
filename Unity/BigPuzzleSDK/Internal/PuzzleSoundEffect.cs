// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

// Plays one of the game's own sounds at this object, for every player.
[PuzzleInfo("Plays one of the game's own sounds here when an event or script calls Play(). Every player hears it.\nTo change the sound while playing, call SetSound with a Game Name, then Play.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleSoundEffect : MonoBehaviour {
    [Tooltip("The game's own name for the sound. The list above fills it in, but any sound in the game works.")]
    [SerializeField] private string sound = "sfx_progressBar_complete_cue";

    // Read-only for scripts
    public string Sound => sound;

    // Host only
    public void SetSound(string name) { }
    public void Play() { }
    public void Stop() { }

    private void OnDrawGizmos() {
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, 0.2f);
    }
}

}
