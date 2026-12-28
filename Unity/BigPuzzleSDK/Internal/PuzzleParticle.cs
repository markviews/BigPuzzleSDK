// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

// Plays one of the game's own particle effects at this object, for every player.
[PuzzleInfo("Plays one of the game's own particle effects here when an event or script calls Play(). Every player sees it. It makes no sound.\nTo change the effect while playing, call SetParticle with a Game Name, then Play.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleParticle : MonoBehaviour {
    [Tooltip("The game's own name for the effect. The list above fills it in, but any Particle System in the game works: its object's name, or the end of its path when several share a name.")]
    [SerializeField] private string particle = "ApparitionPuff";

    // Read-only for scripts
    public string Particle => particle;

    // Host only
    public void SetParticle(string name) { }
    public void Play() { }
    public void Stop() { }

    private void OnDrawGizmos() {
        Gizmos.color = new Color(0.8f, 0.75f, 0.6f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, 0.3f);
    }
}

}
