using System;
using System.Collections.Generic;
using UnityEngine;

namespace BigPuzzleSDK {

// Shared owner of the game's ocean push (used by PuzzleWaterWaves). One owner at a time.
internal static class OceanPushControl {
    private const string PusherPath = "Ocean/FloatFloorCollider";
    private static object owner;
    private static OceanPusher pusher;
    private static float gameSpeed;
    private static Vector3 gameMagnet;
    private static bool saved;
    private static readonly Dictionary<int, bool> muted = new Dictionary<int, bool>();

    // False if another owner has it or the game's pusher isn't there. calm = nothing pushes the player.
    // Speed 0 would make the player stick to the water, so the pusher's targets are skipped instead.
    internal static bool Apply(object who, bool calm, Vector3 magnet) {
        if (owner != null && owner != who) return false;
        if (pusher == null) {
            GameObject go = GameObject.Find(PusherPath);
            if (go == null) return false;
            pusher = go.GetComponent<OceanPusher>();
            if (pusher == null) return false;
            saved = false;
        }
        if (!saved) { gameSpeed = pusher.speed; gameMagnet = pusher.magnetPoint; saved = true; }
        owner = who;
        pusher.speed = gameSpeed;
        pusher.magnetPoint = magnet;
        if (calm) Mute(); else Unmute();
        return true;
    }

    private static void Mute() {
        var targets = pusher.validTargets;
        if (targets == null) return;
        var keys = new List<int>();
        foreach (int k in targets.Keys) keys.Add(k);
        foreach (int k in keys) {
            if (targets[k]) { muted[k] = true; targets[k] = false; }
        }
    }

    private static void Unmute() {
        if (muted.Count == 0) return;
        var targets = pusher != null ? pusher.validTargets : null;
        if (targets != null) {
            foreach (int k in muted.Keys) {
                if (targets.ContainsKey(k)) targets[k] = true;
            }
        }
        muted.Clear();
    }

    internal static void Release(object who) {
        if (owner != who) return;
        try { Unmute(); if (pusher != null && saved) { pusher.speed = gameSpeed; pusher.magnetPoint = gameMagnet; } } catch (Exception) { }
        owner = null;
        saved = false;
    }

    internal static bool Owns(object who) { return owner == who; }
    internal static bool Taken(object who) { return owner != null && owner != who; }
}

}
