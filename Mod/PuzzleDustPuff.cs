using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// Runtime (mod) version of the SDK's PuzzleDustPuff: the dust that puffs up, with its sound, when a skipped puzzle's gourd
// appears on its pillow. Fires for every player, as often as you like.
public class PuzzleDustPuff : MonoBehaviour {
    public PuzzleDustPuff(IntPtr ptr) : base(ptr) { }

    private const string CopyName = "VanillaDustPuff";

    private ParticleSystem puff;
    private AudioSource source;
    private readonly List<AudioClip> clips = new List<AudioClip>();
    private SyncedValue syncFired;
    private int fireCount;   // host: counts 1 to 100 and round again; every other player fires once per step that arrives

    // Called by the loader while the puzzle is still inactive
    internal void SetupPuff() {
        var log = Plugin.log;
        // Made here, during setup, so every PC hands out the same network ids in order
        syncFired = new SyncedValue(transform, "dust puff " + name, oneShot: true);

        GameObject template = Templates.Find(GameRefs.DustPuff.ExactPath);
        if (template == null) {
            // Not at its known path: search every loaded object by name (slow)
            foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<ParticleSystem>())) {
                ParticleSystem ps = obj.TryCast<ParticleSystem>();
                if (ps == null || ps.name != GameRefs.DustPuff.TemplateName || !ps.gameObject.scene.IsValid()) continue;
                template = ps.gameObject;
                break;
            }
            Templates.FoundBySearch(this, null, GameRefs.DustPuff.ExactPath, template);
        }
        if (template == null) {
            log.LogWarning($"[PuzzleDustPuff] No vanilla '{GameRefs.DustPuff.TemplateName}' is loaded, so '{name}' has nothing to copy.");
            return;
        }

        GameObject copy = Templates.Clone(template, transform);
        copy.name = CopyName;
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = template.transform.localRotation;
        Vector3 size = template.transform.lossyScale, parent = transform.lossyScale;   // the game's own size, whatever this object is scaled to
        copy.transform.localScale = new Vector3(
            Mathf.Approximately(parent.x, 0f) ? size.x : size.x / parent.x,
            Mathf.Approximately(parent.y, 0f) ? size.y : size.y / parent.y,
            Mathf.Approximately(parent.z, 0f) ? size.z : size.z / parent.z);
        puff = copy.GetComponent<ParticleSystem>();
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Renderer>(), true)) {
            Renderer r = c != null ? c.TryCast<Renderer>() : null;
            if (r != null) r.enabled = true;
        }
        // Between puffs it has no size, which the culler would take for tiny
        copy.AddComponent<PuzzleCulling>().mode = PuzzleCullMode.NeverCull;
        copy.SetActive(true);

        FindSound(template);
        source = copy.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 1f;   // fully 3D
        source.minDistance = 1f;
        source.maxDistance = 30f;

        Renderer placeholder = GetComponent<Renderer>();
        if (placeholder != null) placeholder.enabled = false;
        Collider placeholderCollider = GetComponent<Collider>();
        if (placeholderCollider != null) placeholderCollider.enabled = false;
    }

    // The sound sits on the game object that plays the puff, next to it
    private void FindSound(GameObject template) {
        try {
            foreach (Component c in template.transform.parent.GetComponentsInChildren(Il2CppType.Of<PeckEffectParticle>(), true)) {
                PeckEffectParticle effect = c != null ? c.TryCast<PeckEffectParticle>() : null;
                if (effect == null || effect.sound == null || effect.targetParticleSystem == null || effect.targetParticleSystem.gameObject != template) continue;
                PuzzleConfetti.CollectClips(effect.sound, effect.sound.name, clips);
                break;
            }
        } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleDustPuff] '{name}': looking for its sound: {ex.GetType().Name}: {ex.Message}"); }
        if (clips.Count == 0) Plugin.log.LogWarning($"[PuzzleDustPuff] '{name}': the puff's sound wasn't found, so it is silent.");
    }

    private void Start() {
        if (puff != null) puff.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // it may be set to play as soon as it wakes
        if (syncFired == null) return;
        syncFired.onChanged = v => FireNow();   // other players: the host fired it (one-shot: players who join later don't replay it)
        syncFired.Register();
    }

    // Host only. Puffs for every player.
    public void Fire() {
        if (!PuzzleSDK.IsHost || syncFired == null) return;
        fireCount = fireCount % 100 + 1;
        syncFired.Push(fireCount);
        FireNow();
    }

    private void FireNow() {
        try {
            if (puff != null) puff.Play(true);
            if (source != null && clips.Count > 0) {
                source.clip = clips[UnityEngine.Random.Range(0, clips.Count)];
                source.Play();
            }
        } catch (Exception ex) { Plugin.log.LogWarning($"[PuzzleDustPuff] '{name}' could not fire: {ex.GetType().Name}: {ex.Message}"); }
    }
}

} // namespace BigPuzzleSDK
