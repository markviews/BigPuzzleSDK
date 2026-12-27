#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace BigPuzzleSDK {

// The sounds a Puzzle Sound Effect offers in its list: group, name shown, the game's name
internal static class PuzzleSoundList {
    internal static readonly (string group, string label, string sound)[] All = {
        ("Puzzle", "Progress Bar Complete", "sfx_progressBar_complete_cue"),
        ("Puzzle", "Progress Bar Fail", "sfx_progress_bar_fail_cue"),
        ("Puzzle", "Progress Bar Reset", "sfx_progress_bar_reset_cue"),
        ("Puzzle", "Correct (circle)", "sfx_validatorDisplay_circle_cue"),
        ("Puzzle", "Incorrect", "sfx_validatorDisplay_incorrect_cue"),
        ("Puzzle", "Validator Tick", "sfx_validatorDisplay_thinking_01_cue"),
        ("Puzzle", "Count Validator Guess", "sfx_validatorCounting_guess_random"),
        ("Puzzle", "Puzzle Won", "sfx_challengeWin_gourdVice_A_cue"),
        ("Puzzle", "Puzzle Won (short of the gourd)", "sfx_challengeWin_gourdVice_B_cue"),
        ("Puzzle", "Puzzle Skipped", "sfx_skipAid_skip_success_cue"),
        ("Puzzle", "Gourd Appears on Pillow", "sfx_skipAid_gourd_valet_appear_cue"),
        ("Puzzle", "Confetti", "sfx_challengeWin_confetti_random"),
        ("Puzzle", "Timer Start", "sfx_cabinFever_timer_start_cue"),
        ("Puzzle", "Timer Stop", "sfx_cabinFever_timer_stop_cue"),
        ("Puzzle", "Split-Flap Flip", "sfx_split_flap_flip_random"),
        ("Buttons and Switches", "Poke Button On", "sfx_button_poke_activate_random"),
        ("Buttons and Switches", "Poke Button Off", "sfx_button_poke_deactivate_random"),
        ("Buttons and Switches", "Hold Button Press", "sfx_button_push_activate_random"),
        ("Buttons and Switches", "Hold Button Release", "sfx_button_push_release_random"),
        ("Buttons and Switches", "Light Switch Up", "sfx_switch_lightSwitch_up_random"),
        ("Buttons and Switches", "Light Switch Down", "sfx_switch_lightSwitch_down_random"),
        ("Buttons and Switches", "Knob On", "sfx_switch_rotataryKnob_toggle_up_random"),
        ("Buttons and Switches", "Knob Off", "sfx_switch_rotataryKnob_toggle_down_random"),
        ("Buttons and Switches", "Lever Pull", "sfx_train_lever_pull_random"),
        ("Buttons and Switches", "Lever Release", "sfx_train_lever_release_random"),
        ("Buttons and Switches", "Motion Sensor On", "sfx_motionSensor_on_cue"),
        ("Buttons and Switches", "Motion Sensor Off", "sfx_motionSensor_off_cue"),
        ("Train", "Horn (until Stop)", "sfx_train0_horn"),
        ("Train", "Horn Start", "sfx_train0_horn_start_random"),
        ("Train", "Horn End", "sfx_train0_horn_stop_random"),
        ("Train", "Bell", "sfx_train0_bell_random"),
        ("Train", "Train Starts", "sfx_train_start_random"),
        ("Train", "Train Stops", "sfx_train_stop_random"),
        ("Train", "Tunnel Whoosh", "sfx_train_tunnel_whoosh_random"),
        ("Train", "Creak", "sfx_train_creak_scatter_01_cue"),
        ("Train", "Chairlift Start", "sfx_chairlift_start_cue"),
        ("Doors and Walls", "Door Opens", "sfx_door_basic_open_middle_random"),
        ("Doors and Walls", "Door Closes", "sfx_door_basic_close_middle_random"),
        ("Doors and Walls", "Door Shuts", "sfx_door_basic_close_tail_random"),
        ("Doors and Walls", "Soundproof Door Opens", "sfx_door_soundproof_open_middle_random"),
        ("Doors and Walls", "Soundproof Door Closes", "sfx_door_soundproof_close_tail_random"),
        ("Doors and Walls", "Turnstile Locks", "sfx_door_turnstile_lock_in_random"),
        ("Doors and Walls", "Turnstile Unlocks", "sfx_door_turnstile_unlock_random"),
        ("Doors and Walls", "Large Gate Starts to Open", "sfx_door_gate_large_open_head_cue"),
        ("Doors and Walls", "Large Gate Stops", "sfx_door_gate_large_open_tail_cue"),
        ("Doors and Walls", "Tunnel Door Starts to Open", "sfx_door_tunnel_open_head_cue"),
        ("Doors and Walls", "Tunnel Door Stops", "sfx_door_tunnel_open_tail_cue"),
        ("Doors and Walls", "Drawbridge", "sfx_walkway_drawbridge_activate_cue"),
        ("Doors and Walls", "Trap Room Wall Drops", "sfx_trap_room_wall_drop_cue"),
        ("Doors and Walls", "Trap Room Wall Opens", "sfx_trap_room_wall_open_cue"),
        ("Doors and Walls", "Map Room Roof Impact", "sfx_maproom_roof_open_impact_A_L_cue"),
        ("Doors and Walls", "Black Tower Outer Door Unlocks (same volume everywhere)", "sfx_finale_blackTower_unlock_outerDoor_cue"),
        ("Doors and Walls", "Black Tower Inner Door Unlocks (same volume everywhere)", "sfx_finale_blackTower_unlock_innerDoor_cue"),
        ("Doors and Walls", "Final Gate Unlocks", "sfx_finale_gate_unlock_door_cue"),
        ("Boxes, Gourds and Keys", "Glass Box Opens", "sfx_gourdBox_open_random"),
        ("Boxes, Gourds and Keys", "Glass Box Closes", "sfx_gourdBox_close_random"),
        ("Boxes, Gourds and Keys", "Peg Tile Case Opens", "sfx_pegTileCase_open"),
        ("Boxes, Gourds and Keys", "Plinth Starts to Open", "sfx_gourd_plinth_open_start_random"),
        ("Boxes, Gourds and Keys", "Plinth Opened", "sfx_gourd_plinth_open_end_random"),
        ("Boxes, Gourds and Keys", "Plinth Closed", "sfx_gourd_plinth_close_end_random"),
        ("Boxes, Gourds and Keys", "Gourd Placed", "sfx_prop_gourd_place_layer_1"),
        ("Boxes, Gourds and Keys", "Purple Gourd Placed", "sfx_prop_gourd_purple_place_layer_1"),
        ("Boxes, Gourds and Keys", "Key Cut", "sfx_prop_key_cut_random"),
        ("Boxes, Gourds and Keys", "Key Inserted", "sfx_prop_key_plinth_insert_random"),
        ("Boxes, Gourds and Keys", "Key Released", "sfx_gourd_plinth_key_open_layer"),
        ("Lights", "Table Lamp On", "sfx_light_tableLamp_on_cue"),
        ("Lights", "Table Lamp Off", "sfx_light_tableLamp_off_cue"),
        ("Lights", "Spotlight On", "sfx_light_spotlight_on_cue"),
        ("Lights", "Spotlight Off", "sfx_light_spotlight_off_cue"),
        ("Lights", "Conductor Light On", "sfx_conductor_light_on_cue"),
        ("Lights", "Conductor Light Off", "sfx_conductor_light_off_cue"),
        ("Lights", "Pulse Flasher On", "sfx_pulseFlasher_on_cue"),
        ("Lights", "Pulse Flasher Off", "sfx_pulseFlasher_off_cue"),
        ("Lights", "Buoy Light On", "sfx_prop_buoy_on_random"),
        ("Loud", "Firework", "sfx_fireworks_explode_random"),
        ("Loud", "Firework Launch", "sfx_fireworks_station_shoot_A_cue"),
        ("Loud", "Flare Shot", "sfx_flare_pedestal_shoot_random"),
        ("Loud", "Flare Bursts", "sfx_prop_flaregun_flare_explode_random"),
        ("Loud", "Flare Gun Misfires", "sfx_prop_flaregun_flare_misfire_random"),
        ("Loud", "Cannon", "sfx_pomodoroCannon_fire_random"),
        ("Loud", "Capsule Bomb Opens", "sfx_capsuleBomb_open_random"),
        ("Loud", "Capsule Bomb Closes", "sfx_capsuleBomb_close_random"),
        ("Loud", "Capsule Bomb Reset", "sfx_capsuleBomb_reset_cue"),
        ("Bells and Items", "Large Bell", "sfx_prop_cowbell_large_clang_random"),
        ("Bells and Items", "Medium Bell", "sfx_prop_cowbell_med_clang_random"),
        ("Bells and Items", "Small Bell", "sfx_prop_cowbell_small_clang_random"),
        ("Bells and Items", "Kitchen Timer Opens", "sfx_prop_pomodoro_open_random"),
        ("Bells and Items", "Peg Placed", "sfx_prop_peg_place_random"),
        ("Bells and Items", "Peg Removed", "sfx_prop_peg_remove_random"),
        ("Bells and Items", "Sign Written", "sfx_prop_sign_text_write_random"),
        ("Bells and Items", "Map Unfolds", "sfx_prop_foldingMap_fold_open_random"),
        ("Bells and Items", "Map Folds", "sfx_prop_foldingMap_fold_close_random"),
        ("Bells and Items", "Radio On", "sfx_prop_radio_on_random"),
        ("Bells and Items", "Radio Off", "sfx_prop_radio_off_random"),
        ("Bells and Items", "Radio Changes Station", "sfx_prop_radio_static_transition_random"),
        ("Bells and Items", "Radio Plugged In", "sfx_speaker_plug_radio_in_random"),
        ("Bells and Items", "Radio Unplugged", "sfx_speaker_plug_radio_out_random"),
        ("Bells and Items", "Walkie-Talkie On", "sfx_prop_walkieTalkie_transmission_on_random"),
        ("Bells and Items", "Walkie-Talkie Off", "sfx_prop_walkieTalkie_transmission_off_random"),
        ("Bells and Items", "Intercom Press", "sfx_intercom_press_random"),
        ("Bells and Items", "Intercom Release", "sfx_intercom_release_random"),
        ("Bells and Items", "Speaker Scramble", "sfx_masterSequence_speaker_scramble_random"),
        ("Bells and Items", "Torch Click", "sfx_prop_torch_click_random"),
        ("Bells and Items", "Keyboard", "sfx_prop_laptop_keystroke_random"),
        ("Players and Nature", "Player Dies", "fly_lobby_death_random"),
        ("Players and Nature", "Player Revives", "fly_lobby_death_revive_random"),
        ("Players and Nature", "Falls on Bum", "fly_lobby_fall_on_bum_random"),
        ("Players and Nature", "Kicked", "fly_lobby_release_kick_random"),
        ("Players and Nature", "Water Slap", "fly_lobby_swimming_water_slap_random"),
        ("Players and Nature", "Sits on Couch", "sfx_seating_couch_sit_random"),
        ("Players and Nature", "Twig Snaps", "sfx_foliage_twig_snap_random"),
        ("Finale", "Whoosh (same volume everywhere)", "sfx_goodbye2_whoosh_cue"),
        ("Finale", "Curtain Opens", "sfx_goodbye2_curtain_open_start_cue"),
        ("Finale", "Message", "sfx_goodbye2_message_activate_random"),
        ("Finale", "Dream Starts (same volume everywhere)", "sfx_finale_dream_start_cue"),
        ("Finale", "Dream Stops (same volume everywhere)", "sfx_finale_dream_stop_cue"),
        ("Finale", "Orb Switches Off", "sfx_finale_speechless_emitterOrb_turnOff_cue"),
    };

    internal static string Label(string sound) {
        foreach (var s in All) if (s.sound == sound) return s.group + " / " + s.label;
        return string.IsNullOrEmpty(sound) ? "None" : "Other";
    }
}

internal class PuzzleSoundDropdown : AdvancedDropdown {
    private readonly Action<string> picked;

    private class Item : AdvancedDropdownItem {
        internal readonly string sound;
        internal Item(string label, string sound) : base(label) { this.sound = sound; }
    }

    internal PuzzleSoundDropdown(Action<string> picked) : base(new AdvancedDropdownState()) {
        this.picked = picked;
        minimumSize = new Vector2(260f, 320f);
    }

    protected override AdvancedDropdownItem BuildRoot() {
        var root = new AdvancedDropdownItem("Sound");
        AdvancedDropdownItem group = null;
        foreach (var s in PuzzleSoundList.All) {
            if (group == null || group.name != s.group) root.AddChild(group = new AdvancedDropdownItem(s.group));
            group.AddChild(new Item(s.label, s.sound));
        }
        return root;
    }

    protected override void ItemSelected(AdvancedDropdownItem item) {
        if (item is Item i) picked(i.sound);
    }
}

[CustomEditor(typeof(PuzzleSoundEffect))]
internal class PuzzleSoundEffectEditor : Editor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty sound = serializedObject.FindProperty("sound");
        Rect r = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), new GUIContent("Sound"));
        if (GUI.Button(r, PuzzleSoundList.Label(sound.stringValue), EditorStyles.popup))
            new PuzzleSoundDropdown(name => {
                serializedObject.Update();
                sound.stringValue = name;
                serializedObject.ApplyModifiedProperties();
            }).Show(r);
        EditorGUILayout.PropertyField(sound, new GUIContent("Game Name", sound.tooltip));
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}

}
#endif
