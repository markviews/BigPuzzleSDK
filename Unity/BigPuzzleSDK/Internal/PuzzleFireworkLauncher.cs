// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

public enum PuzzleFireworkLauncherType { FlareGun, Firework }

// One of the game's launchers, without its button: call Fire() to launch.
[PuzzleInfo("Flare Gun: the game's flare launcher from the Flare Run. Firework: the game's stationary firework launcher (the lookouts, the hub, the peaks) that shoots straight up. Call Fire() to launch.")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleFireworkLauncher : MonoBehaviour {
    [Tooltip("Flare Gun: the Flare Run's flare launcher. Firework: the game's stationary launcher that shoots straight up (it cools down for 50 seconds after each launch).")]
    [SerializeField] private PuzzleFireworkLauncherType launcherType = PuzzleFireworkLauncherType.FlareGun;

    [Tooltip("The colour of the sparks and the light. White = the game's own colours.")]
    [SerializeField] private Color color = Color.white;

    // Host only. Launches the flare for everyone (ignored while it is still cooling down).
    public void Fire() { }
}

}
