using System;
using UnityEngine;

namespace BigPuzzleSDK {

// Stops players being picked up through this object's collider(s). Items and buttons behind it still work.
public class PuzzlePickupBlocker : MonoBehaviour {
    public PuzzlePickupBlocker(IntPtr ptr) : base(ptr) { }

    private void Awake() {
        gameObject.layer = LayerHelper.BlocksPlayerCastLayer;
    }
}

} // namespace BigPuzzleSDK
