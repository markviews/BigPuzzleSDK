using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace BigPuzzleSDK {

public enum PuzzleRadioDockSound { Stage, Room }

// The Speaker Stage's table that an FM Radio plugs into. The game's own parts do the work (the dock copies the radio's
// station into a radio player on every PC); only where that player's sound comes from is ours.
public class PuzzleRadioDock : PuzzleVanillaCopy {
    public PuzzleRadioDock(IntPtr ptr) : base(ptr) { }

    // Set in the Inspector; the names must match the Unity-side fields
    private List<Transform> speakers = new List<Transform>();
    private PuzzleRadioDockSound sound;
    private bool showCable = true;
    private PuzzleEvent onDocked;
    private PuzzleEvent onUndocked;

    private TrackedPeckState dock, station;
    private bool wasDocked;

    public bool IsDocked => PeckValue.TryRead(dock, out int v) && v == 1;
    public int Station => PeckValue.TryRead(station, out int v) ? v : 0;   // 0 = off or nothing docked

    // Called from SetupCopy, before anything wakes
    internal void SetupDock(GameObject copy) {
        Transform root = copy.transform;
        dock = root.Find("SpeakerStageLogic").GetComponent<TrackedPeckState>();
        station = root.Find("SpeakerStageLogic/RadioSystem").GetComponent<TrackedPeckState>();
        PlaceSpeakers(root);

        // The rest of the stage goes; what stays moves so the table stands on this object, with the radio's dial to the front (Z)
        RemoveOthers(root, "SpeakerStage", "FmRadioDockPropHome", "SpeakerStageLogic");
        RemoveOthers(root.Find("SpeakerStage"), "SpeakerStage_table", "SpeakerStage_cord_aux_in", "SpeakerStage_cord_aux_out");
        Quaternion turn = Quaternion.Euler(0f, 180f, 0f);
        for (int i = 0; i < root.childCount; i++) {
            Transform part = root.GetChild(i);
            part.localPosition = turn * (part.localPosition - new Vector3(0f, 1f, 1f));
            part.localRotation = turn * part.localRotation;
        }
        if (!showCable)
            foreach (string cord in new[] { "in", "out" })
                DestroyImmediate(root.Find("SpeakerStage/SpeakerStage_cord_aux_" + cord).GetComponent<MeshRenderer>());
    }

    private static void RemoveOthers(Transform parent, params string[] keep) {
        for (int i = parent.childCount - 1; i >= 0; i--)
            if (Array.IndexOf(keep, parent.GetChild(i).name) < 0) DestroyImmediate(parent.GetChild(i).gameObject);
    }

    // Copies the stage speakers' sound sources (left and right, each with an echo) to every speaker
    private void PlaceSpeakers(Transform root) {
        var spots = new List<Transform>();
        foreach (Transform t in speakers) if (t != null) spots.Add(t);
        if (spots.Count == 0) spots.Add(transform);

        var players = new List<FmRadioPlayer.MusicPlayerData>();
        for (int i = 0; i < spots.Count; i++) {
            if (sound == PuzzleRadioDockSound.Room) { AddPlayer(root, spots[i], "SpeakerStage_Speaker/MusicPlayer", -1, players); continue; }
            foreach (bool right in new[] { false, true }) {
                if (spots.Count > 1 && right != (i % 2 == 1)) continue;   // left and right in turn; a single speaker plays both
                string from = right ? "SpeakerStage_Speaker (1)/" : "SpeakerStage_Speaker/";
                AddPlayer(root, spots[i], from + "MusicPlayer", right ? 10 : 9, players);
                AddPlayer(root, spots[i], from + "MusicPlayer reverb", right ? 12 : 11, players);
            }
        }
        station.GetComponent<FmRadioPlayer>().musicPlayers = new Il2CppReferenceArray<FmRadioPlayer.MusicPlayerData>(players.ToArray());
    }

    // index: which of a station's recordings it plays (-1 = the mix a hand radio plays)
    private static void AddPlayer(Transform root, Transform spot, string from, int index, List<FmRadioPlayer.MusicPlayerData> players) {
        GameObject go = Instantiate(root.Find(from).gameObject, spot);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        MusicPlayer player = go.GetComponent<MusicPlayer>();
        player.Index = index;
        player.directionalEffect = 0f;   // the same in every direction: a speaker can be any object, turned any way
        if (index < 0) {
            player.FilterDistance = 50f;   // as on the hand radio
            DestroyImmediate(go.GetComponent<AudioPlayer>());   // the big speakers' hum
        }
        players.Add(new FmRadioPlayer.MusicPlayerData { musicPlayer = player, musicIndex = index });
    }

    // Called every frame by PuzzleVanillaCopy.Update
    internal void Watch() {
        if (!PuzzleSDK.IsHost || IsDocked == wasDocked) return;
        wasDocked = !wasDocked;
        (wasDocked ? onDocked : onUndocked)?.Invoke();
    }
}

} // namespace BigPuzzleSDK
