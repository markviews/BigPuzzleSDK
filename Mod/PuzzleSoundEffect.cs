using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// Plays one of the game's own sounds at this object, for every player.
public class PuzzleSoundEffect : MonoBehaviour {
    public PuzzleSoundEffect(IntPtr ptr) : base(ptr) { }

    private string sound = "";   // the game's name for it (an AudioAsset); set in the Inspector

    private readonly SyncedEvent<string> played = new SyncedEvent<string>("sound effect");   // "" stops
    private readonly Dictionary<string, AudioPlayer> players = new Dictionary<string, AudioPlayer>();
    private static readonly Dictionary<string, AudioAsset> assets = new Dictionary<string, AudioAsset>();

    public string Sound => sound;

    // Host only
    public void SetSound(string name) { if (PuzzleSDK.IsHost) sound = name ?? ""; }
    public void Play() { if (PuzzleSDK.IsHost && sound != "") played.Fire(sound); }
    public void Stop() { if (PuzzleSDK.IsHost) played.Fire(""); }

    private void Awake() { played.Fired += OnPlayed; }

    private void OnPlayed(string name) {
        if (this == null) return;
        if (name == "") {
            foreach (AudioPlayer p in players.Values) p.Stop();
            return;
        }
        if (!players.TryGetValue(name, out AudioPlayer player)) {
            AudioAsset asset = Find(name);
            if (asset == null) {
                Plugin.log.LogWarning($"[PuzzleSoundEffect] '{this.name}': the game has no sound called '{name}'.");
                return;
            }
            var go = new GameObject(name);
            go.SetActive(false);   // so the sound is set before it wakes
            go.transform.SetParent(transform, false);
            player = players[name] = go.AddComponent<AudioPlayer>();
            player.Asset = asset;
            player.PlayOnEnable = false;
            player.StopOnDisable = true;
            player.FollowTransform = true;
            player.CancelTail = false;   // Stop plays the sound's own end, like the horn's (the default skips it)
            player.StopBeforePlay = Loops(asset);   // as the train's horn: pressed again, the last one goes first
            go.SetActive(true);
        }
        player.Play();
    }

    private static bool Loops(AudioAsset asset) {
        SoundCue cue = asset.TryCast<SoundCue>();
        if (cue != null) return cue.Loop;
        AudioLayerContainer layers = asset.TryCast<AudioLayerContainer>();
        return layers != null && layers.Loops != null && layers.Loops.Length > 0;
    }

    private static AudioAsset Find(string name) {
        if (assets.TryGetValue(name, out AudioAsset known) && known != null) return known;
        foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<AudioAsset>()))
            if (o != null) assets[o.name] = o.Cast<AudioAsset>();
        return assets.TryGetValue(name, out known) ? known : null;
    }
}

} // namespace BigPuzzleSDK
