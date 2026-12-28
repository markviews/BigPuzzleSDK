using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// Plays one of the game's own particle effects at this object, for every player.
public class PuzzleParticle : MonoBehaviour {
    public PuzzleParticle(IntPtr ptr) : base(ptr) { }

    private string particle = "";   // the game's name for it (its object's name, or the end of its path); set in the Inspector

    private readonly SyncedEvent<string> played = new SyncedEvent<string>("particle");   // "" stops
    private readonly Dictionary<string, ParticleSystem> copies = new Dictionary<string, ParticleSystem>();
    private static readonly Dictionary<string, ParticleSystem> effects = new Dictionary<string, ParticleSystem>();

    public string Particle => particle;

    // Host only
    public void SetParticle(string name) { if (PuzzleSDK.IsHost) particle = name ?? ""; }
    public void Play() { if (PuzzleSDK.IsHost && particle != "") played.Fire(particle); }
    public void Stop() { if (PuzzleSDK.IsHost) played.Fire(""); }

    private void Awake() { played.Fired += OnPlayed; }

    private void OnPlayed(string name) {
        if (this == null) return;
        if (name == "") {
            foreach (ParticleSystem p in copies.Values) if (p != null) p.Stop(true);
            return;
        }
        if (!copies.TryGetValue(name, out ParticleSystem copy) || copy == null) {
            ParticleSystem effect = Find(name);
            if (effect == null) {
                Plugin.log.LogWarning($"[PuzzleParticle] '{this.name}': the game has no particle effect called '{name}'.");
                return;
            }
            copy = copies[name] = Copy(effect);
        }
        copy.Stop(true);   // or Play does nothing while the last one is still going
        copy.Play(true);
    }

    // Only the effect itself: no scripts or colliders. It keeps the game's own size, whatever this object is scaled to
    private ParticleSystem Copy(ParticleSystem effect) {
        var holder = new GameObject(effect.name);
        holder.SetActive(false);   // so the scripts never wake
        holder.transform.SetParent(transform, false);
        Vector3 s = transform.lossyScale;
        holder.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
        GameObject copy = Templates.Clone(effect.gameObject, holder.transform);
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localScale = effect.transform.lossyScale;
        foreach (MonoBehaviour script in copy.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(script);
        foreach (Collider c in copy.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
        foreach (ParticleSystemRenderer r in copy.GetComponentsInChildren<ParticleSystemRenderer>(true)) { r.enabled = true; r.gameObject.layer = gameObject.layer; }
        copy.SetActive(true);
        holder.SetActive(true);
        return copy.GetComponent<ParticleSystem>();
    }

    // By the object's name, or the end of its path. When there are several, every PC has to pick the same one:
    // the Secret Zone's (no player ever touched those), else the first by path
    private static ParticleSystem Find(string name) {
        if (effects.TryGetValue(name, out ParticleSystem known) && known != null) return known;
        ParticleSystem best = null;
        string bestKey = null;
        foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<ParticleSystem>())) {
            ParticleSystem p = o != null ? o.TryCast<ParticleSystem>() : null;
            if (p == null || p.name != name.Substring(name.LastIndexOf('/') + 1) || p.GetComponentInParent<PuzzleSDK>(true) != null) continue;
            string path = "/" + Templates.FullPath(p.transform);
            if (!path.EndsWith("/" + name)) continue;
            string key = (path.Contains("/SecretZone/") ? "0" : "1") + path;
            if (best == null || string.CompareOrdinal(key, bestKey) < 0) { best = p; bestKey = key; }
        }
        return effects[name] = best;
    }
}

} // namespace BigPuzzleSDK
