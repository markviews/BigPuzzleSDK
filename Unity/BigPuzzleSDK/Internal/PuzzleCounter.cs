// Inspector fields here are read by the BigPuzzleSDK mod in-game, not by this script
#pragma warning disable 0414

using UnityEngine;

namespace BigPuzzleSDK {

// One of the blinking boxes on a pole from the game's Perspective Counting puzzle. It blinks a set number of times.
[PuzzleInfo("A blinking box on a pole (the game's Perspective Counting puzzle). With Run On Puzzle Start on it picks a number of blinks between Min and Max when the puzzle starts and blinks that many times. Players add up the blinks of every box. Turn on Use Counter Total on a Count Validator to make the total its answer.\nWith Run On Puzzle Start off it stays dark until Blink(int) or BlinkRandom() is called, and only stops with StopBlink().")]
[AddComponentMenu("")]   // hidden from Add Component: comes from the prefab
public class PuzzleCounter : MonoBehaviour {
    [Tooltip("The fewest blinks it can pick. 0 to 99.")]
    [Range(0, 99)]
    [SerializeField] private int min = 1;

    [Tooltip("The most blinks it can pick, up to 99.")]
    [Range(0, 99)]
    [SerializeField] private int max = 5;

    [Tooltip("When the puzzle starts it blinks a random number of times between Min and Max (BlinkRandom). It stops when the puzzle stops. Turn it off to do that yourself with Blink(int), BlinkRandom(), BlinkSame() and StopBlink().")]
    [SerializeField] private bool runOnPuzzleStart = true;

    [Tooltip("The colour of the box. The pole gets a darker shade of it. The game's own blue is the default.")]
    [SerializeField] private Color color = new Color(0.196f, 0.345f, 0.769f, 1f);

    [Tooltip("The colour of the stripe round the pole. The game's own brown is the default.")]
    [SerializeField] private Color stripeColor = new Color(0.376f, 0.212f, 0.114f, 1f);

    // Read-only for scripts
    public int Count => 0;   // the number of blinks last started; 0 until the first blink
    public int Min => Mathf.Clamp(min, 0, 99);
    public int Max => Mathf.Clamp(max, Min, 99);
    public bool IsBlinking => false;

    // Host only. Blinks exactly that many times (0 or more) and sets Count to it. Starts again if it is already blinking.
    public void Blink(int times) { }
    // Host only. Picks a number from Min to Max (both included), sets Count to it and blinks that many times.
    public void BlinkRandom() { }
    // Host only. Blinks Count times again: the number of the last blink.
    public void BlinkSame() { }
    // Host only. Stops blinking and turns the light off.
    public void StopBlink() { }
}

}
