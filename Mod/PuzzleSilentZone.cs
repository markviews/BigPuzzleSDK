using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// Runtime (mod) version of the SDK's PuzzleSilentZone: a copy of the game's own speechless field (the bell at the top of the Silent
// Gauntlet and in the Ending Gate). Players inside can't be heard and the world changes colour around them, exactly like the game's,
// because it is the game's: each player's own PlayerSpeechless reads the zone it stands in. Nothing is sent over the network except
// the zone's on/off state, which the game already syncs.
public class PuzzleSilentZone : PuzzleVanillaCopy {
    public PuzzleSilentZone(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector (filled in by the loader); the names must match the Unity-side fields
    private float outerRadius = 15f;
    private float innerRadius = 10f;
    private bool startOn = true;

    private TrackedPeckState state;
    private const int OffValue = 0, OnValue = 1;   // the game's own state labels: 0 off, 1 on, 2 animating (switching on)
    private SpeechlessZone speechZone;
    private static readonly List<PuzzleSilentZone> zones = new List<PuzzleSilentZone>();

    // Read-only for scripts
    public float OuterRadius => outerRadius;
    public float InnerRadius => innerRadius;
    public bool IsOn { get { try { return state != null && state.currentPeckContext != null && state.currentPeckContext.state != OffValue; } catch (Exception) { return startOn; } } }

    // Called from SetupCopy on the fresh copy, before anything wakes
    internal void SetupZone(GameObject copy) {
        try {
            float outer = Mathf.Max(outerRadius, 0.5f);
            float inner = Mathf.Clamp(innerRadius, 0f, outer);

            // The game measures how deep a player is from the zone's centre: full effect inside the inner radius, fading out to the outer
            foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<SpeechlessZone>(), true)) {
                SpeechlessZone zone = c != null ? c.TryCast<SpeechlessZone>() : null;
                if (zone == null) continue;
                if (speechZone == null) { speechZone = zone; zones.Add(this); }
                zone.outerRadius = outer;
                zone.innerRadius = inner;
                // The distorting camera effect is the game's post-processing, which it skips for players standing in a "no visuals" zone.
                // The gauntlet's own one is a box around its building (removed below); here the whole zone counts, so only the silence stays
                zone.noVisualZone = zone.playerZone;
                // The zone listens to its areas when it wakes, so if it already has, make it listen again with the new one
                if (zone.enabled) { zone.enabled = false; zone.enabled = true; }
            }

            // The trigger that tells the zone who is inside: as wide as the outer radius, whatever the copy's own scale is
            SphereCollider sphere = copy.GetComponent<SphereCollider>();
            if (sphere != null) {
                Vector3 s = copy.transform.lossyScale;
                float scale = Mathf.Max(0.0001f, Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z))));
                sphere.isTrigger = true;
                sphere.radius = outer / scale;
            }

            // The gauntlet's own no-visuals area (a box around its building) isn't wanted here
            foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Transform>(), true)) {
                Transform t = c != null ? c.TryCast<Transform>() : null;
                if (t != null && t.name == "NoSpeechlessVisualsZone") UnityEngine.Object.DestroyImmediate(t.gameObject);
            }

            // The game's speechless sound (the field's hum, the emitter and orb loops, the sound it makes switching off) is only audio: what silences
            // players is the zone and each player's own PlayerSpeechless. The Silent Gauntlet only has these sounds at its very end, so the copy has none
            foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<SpeechlessSound>(), true)) {
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }

            // The bell itself (the glowing ball that wobbles at the Silent Gauntlet's entrance) and its lights are not part of the effect
            foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Transform>(), true)) {
                Transform t = c != null ? c.TryCast<Transform>() : null;
                if (t != null && (t.name == "BellPivot" || t.name == "Lights")) UnityEngine.Object.DestroyImmediate(t.gameObject);
            }

            foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<TrackedPeckState>(), true)) {
                TrackedPeckState st = c != null ? c.TryCast<TrackedPeckState>() : null;
                if (st == null || st.name != "SpeechlessFieldLogic") continue;
                state = st;
                st.hasInitialState = true;
                st.initialState = startOn ? OnValue : OffValue;
            }
            if (state == null) Plugin.log.LogWarning($"[PuzzleSilentZone] '{name}': the copy has no on/off state, so it can't be switched.");
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleSilentZone] '{name}': could not set up the zone: {ex.GetType().Name}: {ex.Message}");
        }
    }

    // The game gives each player one zone: entering a second one replaces the first, and leaving that one then
    // leaves the player in none, even though they are still inside the first. So after a player enters or leaves
    // one of our zones, they are put in the deepest of our zones they are inside (see SilentZoneSettlePatch).
    internal static void Settle(SpeechlessZone changedZone, PlayerCharacter pc) {
        zones.RemoveAll(z => z == null);
        if (!zones.Exists(z => z.speechZone.Pointer == changedZone.Pointer)) return;   // not one of ours
        PlayerSpeechless speech = pc != null ? pc.speechless : null;
        if (speech == null) return;
        SpeechlessZone current = speech.speechlessZone;
        if (current != null && !zones.Exists(z => z.speechZone.Pointer == current.Pointer)) return;   // one of the game's own zones: leave it
        SpeechlessZone deepest = null;
        float best = 0f;
        foreach (PuzzleSilentZone z in zones) {
            if (!z.speechZone.isActiveAndEnabled || !z.IsOn) continue;
            float d = Vector3.Distance(z.speechZone.transform.position, pc.transform.position);
            float depth = d >= z.speechZone.outerRadius ? 0f : d <= z.speechZone.innerRadius ? 1f
                : (z.speechZone.outerRadius - d) / (z.speechZone.outerRadius - z.speechZone.innerRadius);
            if (depth > best) { best = depth; deepest = z.speechZone; }
        }
        if (deepest != null && (current == null || deepest.Pointer != current.Pointer)) speech.speechlessZone = deepest;
        speech.isInNoVisualZone = deepest != null;   // the game turns this off when any zone is left, even while still inside another
    }

    // Host: players inside go quiet and the colours change (the bell rings in)
    public void TurnOn() { Set(OnValue); }

    // Host: players are heard again
    public void TurnOff() { Set(OffValue); }

    public void Toggle() { Set(IsOn ? OffValue : OnValue); }

    private void Set(int value) {
        if (!PuzzleSDK.IsHost || state == null) return;
        try { state.SetState(value); }
        catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleSilentZone] '{name}': could not switch: {ex.GetType().Name}: {ex.Message}"); }
    }
}

// After the game's enter and exit handlers, including the ones that switch the camera effect on and off
[HarmonyLib.HarmonyPatch]
internal static class SilentZoneSettlePatch {
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods() {
        foreach (string n in new[] { "OnEnter", "OnExit", "OnEnterNoVisualZone", "OnExitNoVisualZone" })
            yield return HarmonyLib.AccessTools.Method(typeof(SpeechlessZone), n);
    }

    private static void Postfix(SpeechlessZone __instance, PlayerCharacter playerCharacter) {
        try { PuzzleSilentZone.Settle(__instance, playerCharacter); } catch (Exception) { }
    }
}

}
