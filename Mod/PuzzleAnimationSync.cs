using System;
using System.Globalization;
using System.Text;
using Il2CppInterop.Runtime.Attributes;
using Mirror;
using UnityEngine;

namespace BigPuzzleSDK {

// Keeps this object's Animator in step with the host's.
// The host sends a snapshot (parameters, and each layer's state and progress) on change and about once a second.
// It is a SyncedString, so late joiners get the latest. Others work out where the host's animation is now from the
// snapshot's age and only move their Animator if it is in another state or noticeably out, so animations every PC
// starts for itself aren't interrupted.
public class PuzzleAnimationSync : MonoBehaviour {
    public PuzzleAnimationSync(IntPtr ptr) : base(ptr) { }

    private const float ChangeSendGap = 0.1f;     // quickest resend on change
    private const float ResendSeconds = 1f;       // resend even if unchanged
    private const float MaxAgeSeconds = 4f;       // older means the host's Animator was switched off
    private const float DriftSeconds = 0.2f;      // allowed drift in the right state
    private const int FloatType = 1, IntType = 3, BoolType = 4, TriggerType = 9;   // AnimatorControllerParameterType

    private readonly SyncedString snapshot = new SyncedString("animation sync");

    private Animator animator;
    private bool ready;
    private bool warned;
    private string pending;            // received, not applied yet
    private string newest = "";        // reapplied when this object is switched back on
    private string lastKey;            // host: last snapshot's content, ignoring times
    private float lastSend;

    internal string Current => snapshot.Value;   // for tests

    private void Awake() {
        animator = GetComponent<Animator>();
        snapshot.Changed += OnSnapshot;
    }

    private void OnEnable() {
        // A re-enabled Animator restarts, so take the host's state again
        if (!string.IsNullOrEmpty(newest)) pending = newest;
        lastKey = null;
    }

    private bool Setup() {
        if (ready) return true;
        if (animator == null) animator = GetComponent<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null) {
            if (!warned) {
                warned = true;
                Plugin.log.LogWarning($"[PuzzleAnimationSync] '{name}': there is no Animator with a controller on this object, so there is nothing to sync.");
            }
            return false;
        }
        // An off-screen Animator would stop and fall out of step
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        ready = true;
        return true;
    }

    private static double Now() {
        try { return NetworkTime.time; } catch (Exception) { return Time.unscaledTimeAsDouble; }
    }

    private static string F(float value) { return float.IsNaN(value) || float.IsInfinity(value) ? "0" : value.ToString("R", CultureInfo.InvariantCulture); }

    private void Update() {
        if (!Setup()) return;
        if (PuzzleSDK.IsHost) HostSend();
        else if (pending != null) {
            string text = pending;
            pending = null;
            Apply(text);
        }
    }

    // ---------------------------------------------------------------- host

    private void HostSend() {
        float now = Time.unscaledTime;
        if (now - lastSend < ChangeSendGap) return;

        var key = new StringBuilder();
        var layers = new StringBuilder();
        int layerCount = animator.layerCount;
        for (int l = 0; l < layerCount; l++) {
            bool moving = animator.IsInTransition(l);
            AnimatorStateInfo info = moving ? animator.GetNextAnimatorStateInfo(l) : animator.GetCurrentAnimatorStateInfo(l);
            float weight = animator.GetLayerWeight(l);
            float rate = info.length > 0.0001f && !float.IsInfinity(info.length) ? info.speed * info.speedMultiplier / info.length : 0f;   // info.speed already includes the Animator's speed
            if (l > 0) layers.Append('/');
            layers.Append(info.fullPathHash).Append(',').Append(F(info.normalizedTime)).Append(',').Append(F(rate)).Append(',').Append(F(weight)).Append(',').Append(moving ? 1 : 0);
            key.Append(info.fullPathHash).Append(',').Append(weight.ToString("0.##", CultureInfo.InvariantCulture)).Append(',').Append(moving ? 1 : 0).Append(';');
        }

        var parameters = new StringBuilder();
        int count = animator.parameterCount;
        for (int i = 0; i < count; i++) {
            AnimatorControllerParameter p = animator.GetParameter(i);
            int type = (int)p.type;
            if (type == TriggerType) continue;   // gone once used; the state it led to is synced instead
            string value;
            if (type == FloatType) value = F(animator.GetFloat(p.nameHash));
            else if (type == IntType) value = animator.GetInteger(p.nameHash).ToString(CultureInfo.InvariantCulture);
            else value = animator.GetBool(p.nameHash) ? "1" : "0";
            if (parameters.Length > 0) parameters.Append('/');
            parameters.Append(p.nameHash).Append(':').Append(type).Append(':').Append(value);
            key.Append(value).Append(';');
        }
        key.Append(F(animator.speed)).Append(animator.enabled ? 'e' : 'd');

        string keyText = key.ToString();
        bool changed = keyText != lastKey;
        if (!changed && now - lastSend < ResendSeconds) return;
        lastKey = keyText;
        lastSend = now;

        // time ; Animator on/off ; speed ; layers ; parameters
        snapshot.Set(Now().ToString("R", CultureInfo.InvariantCulture) + ";" + (animator.enabled ? "1" : "0") + ";" + F(animator.speed) + ";" + layers + ";" + parameters);
    }

    // ---------------------------------------------------------------- other players

    private void OnSnapshot(string text) {
        if (string.IsNullOrEmpty(text) || PuzzleSDK.IsHost) return;
        newest = text;
        pending = text;
    }

    // Returns what it did (for tests)
    internal string Apply(string text) {
        var did = new StringBuilder();
        string[] part = text.Split(';');
        if (part.Length < 5) return "bad snapshot";
        double sentAt;
        float animatorSpeed;
        if (!double.TryParse(part[0], NumberStyles.Float, CultureInfo.InvariantCulture, out sentAt)) return "bad time";
        if (!float.TryParse(part[2], NumberStyles.Float, CultureInfo.InvariantCulture, out animatorSpeed)) return "bad speed";
        float age = (float)(Now() - sentAt);
        if (age > MaxAgeSeconds) return "too old (" + F(age) + " s)";
        if (age < 0f) age = 0f;

        bool enabled = part[1] == "1";
        if (animator.enabled != enabled) { animator.enabled = enabled; did.Append("enabled=" + enabled + "; "); }
        if (!enabled) return did.ToString();
        if (Mathf.Abs(animator.speed - animatorSpeed) > 0.0001f) { animator.speed = animatorSpeed; did.Append("speed=" + F(animatorSpeed) + "; "); }

        // Parameters first so an entered state reads the right values
        if (part[4].Length > 0) {
            foreach (string item in part[4].Split('/')) {
                string[] p = item.Split(':');
                if (p.Length != 3) continue;
                int id, type;
                if (!int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out type)) continue;
                if (!HasParameter(id, type)) continue;
                if (type == FloatType) {
                    float f;
                    if (float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out f) && Mathf.Abs(animator.GetFloat(id) - f) > 0.0001f) { animator.SetFloat(id, f); did.Append("float " + id + "=" + F(f) + "; "); }
                } else if (type == IntType) {
                    int n;
                    if (int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && animator.GetInteger(id) != n) { animator.SetInteger(id, n); did.Append("int " + id + "=" + n + "; "); }
                } else if (type == BoolType) {
                    bool b = p[2] == "1";
                    if (animator.GetBool(id) != b) { animator.SetBool(id, b); did.Append("bool " + id + "=" + b + "; "); }
                }
            }
        }

        string[] layers = part[3].Length > 0 ? part[3].Split('/') : new string[0];
        for (int l = 0; l < layers.Length && l < animator.layerCount; l++) {
            string[] v = layers[l].Split(',');
            if (v.Length != 5) continue;
            int hash;
            float time, rate, weight;
            if (!int.TryParse(v[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out hash)
                || !float.TryParse(v[1], NumberStyles.Float, CultureInfo.InvariantCulture, out time)
                || !float.TryParse(v[2], NumberStyles.Float, CultureInfo.InvariantCulture, out rate)
                || !float.TryParse(v[3], NumberStyles.Float, CultureInfo.InvariantCulture, out weight)) continue;
            if (l > 0 && Mathf.Abs(animator.GetLayerWeight(l) - weight) > 0.001f) { animator.SetLayerWeight(l, weight); did.Append("weight " + l + "=" + F(weight) + "; "); }

            float wanted = time + age * rate;   // host's progress now
            bool moving = animator.IsInTransition(l);
            AnimatorStateInfo have = moving ? animator.GetNextAnimatorStateInfo(l) : animator.GetCurrentAnimatorStateInfo(l);
            if (!animator.HasState(l, hash)) continue;
            bool move;
            if (have.fullPathHash != hash) move = true;
            else if (moving) move = false;   // already moving into that state
            else {
                float off = Mathf.Abs(have.normalizedTime - wanted);
                if (have.loop) { off = off % 1f; if (off > 0.5f) off = 1f - off; }
                else if (have.normalizedTime >= 1f && wanted >= 1f) off = 0f;   // both at the end
                move = off * have.length > DriftSeconds;
            }
            if (move) { animator.Play(hash, l, wanted); did.Append("layer " + l + " " + (have.fullPathHash != hash ? "state " + have.fullPathHash + " -> " + hash : "time " + F(have.normalizedTime)) + " -> " + F(wanted) + " (age " + F(age) + "); "); }
        }
        return did.Length == 0 ? "already in step (age " + F(age) + ")" : did.ToString();
    }

    private bool HasParameter(int id, int type) {
        int count = animator.parameterCount;
        for (int i = 0; i < count; i++) {
            AnimatorControllerParameter p = animator.GetParameter(i);
            if (p.nameHash == id) return (int)p.type == type;
        }
        return false;
    }
}

}
