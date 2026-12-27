using System;
using System.Collections.Generic;
using Enviro;
using HouseHouse.Lighting;
using UnityEngine;

namespace BigPuzzleSDK {

// In the order of the game's own list (LobbyLighting.AreaType), which has Default first
public enum PuzzleLightingLook { Tunnel, Gauntlet, BellRoom, GoodbyeChapel, Dream, GoodbyeVoid }

// While the local player's camera is inside this object's collider(s), their sun, sky light and fog take one of the
// game's area looks. Each PC does this for itself, so nothing is synced.
public class PuzzleLightingZone : MonoBehaviour {
    public PuzzleLightingZone(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector; the names must match the Unity-side fields
    private PuzzleLightingLook look;
    private float strength = 1f;
    private float fadeSeconds = 1f;

    private Collider[] colliders;
    private float now;   // this zone's strength on this PC at the moment

    private static readonly List<PuzzleLightingZone> zones = new List<PuzzleLightingZone>();
    // Per look: what the game itself wants (its tunnels use the same strengths), and what was last set here
    private static readonly float[] game = new float[7], written = new float[7];

    private void Awake() {
        colliders = GetComponents<Collider>();
        gameObject.layer = LayerHelper.PlayerZoneLayer;   // so it doesn't catch clicks aimed at things inside it
    }

    private void OnEnable() { zones.Add(this); }

    private void OnDisable() {
        zones.Remove(this);
        now = 0f;
        Apply();
    }

    private void Update() {
        float target = PlayerInside() ? Mathf.Clamp01(strength) : 0f;
        now = fadeSeconds <= 0f ? target : Mathf.MoveTowards(now, target, Time.deltaTime / fadeSeconds);
        Apply();
    }

    private bool PlayerInside() {
        LightingAgent agent = LightingAgent.Instance;   // on the local player's camera
        if (agent == null) return false;
        Vector3 eyes = agent.transform.position;
        foreach (Collider c in colliders)
            if (c != null && c.enabled && (c.ClosestPoint(eyes) - eyes).sqrMagnitude < 0.0001f) return true;
        return false;
    }

    // The strongest of the zones with this look and the game's own strength
    private void Apply() {
        int i = (int)look + 1;
        var area = (LobbyLighting.AreaType)i;
        float current = LobbyLighting.GetStrength(area);
        if (Mathf.Abs(current - written[i]) > 0.001f) game[i] = current;   // the game changed it
        float want = game[i];
        foreach (PuzzleLightingZone z in zones) if (z.look == look) want = Mathf.Max(want, z.now);
        if (want != current) LobbyLighting.SetStrength(want, area);
        written[i] = want;
    }
}

} // namespace BigPuzzleSDK
