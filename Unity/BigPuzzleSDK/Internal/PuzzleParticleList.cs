#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace BigPuzzleSDK {

// The effects a Puzzle Particle offers in its list: group, name shown, the game's name
internal static class PuzzleParticleList {
    internal static readonly (string group, string label, string particle)[] All = {
        ("Smoke and Dust", "Dust Puff", "ApparitionPuff"),
        ("Smoke and Dust", "Small Dust Puff", "ChestPuffParticle"),
        ("Smoke and Dust", "Kicked-Up Dust (until Stop)", "FeetParticles"),
        ("Smoke and Dust", "Salon Brush Puff", "puffParticle"),
        ("Smoke and Dust", "Smoke Burst", "FlareGunProp/FlareGunKernal/FlareGunFlare/FlareParticleSystem/FlashParticleSystem"),
        ("Smoke and Dust", "Smoke Machine (until Stop)", "TrainSteamParticles"),
        ("Fireworks and Sparks", "Firework (bursts 190 m up)", "FireworkLauncher/FlareParticleSystem"),
        ("Fireworks and Sparks", "Red Flare Burst (25 m wide)", "FlareGunProp/FlareGunKernal/FlareGunFlare/FlareParticleSystem/ExplosionParticleSystem"),
        ("Fireworks and Sparks", "Blue Flare Burst (25 m wide)", "FlareGunPropBlue/FlareGunKernal/FlareGunFlare/FlareParticleSystem/ExplosionParticleSystem"),
        ("Fireworks and Sparks", "Green Flare Burst (25 m wide)", "FlareGunPropGreen/FlareGunKernal/FlareGunFlare/FlareParticleSystem/ExplosionParticleSystem"),
        ("Fireworks and Sparks", "Yellow Flare Burst (25 m wide)", "FlareGunPropYellow/FlareGunKernal/FlareGunFlare/FlareParticleSystem/ExplosionParticleSystem"),
        ("Fireworks and Sparks", "Firework Lights Drift Down", "HangingSparks"),
        ("Fireworks and Sparks", "Falling Sparks (until Stop)", "SparkParticleSystem"),
        ("Other", "Confetti", "RewardConfettiParticle"),
        ("Other", "Key Cutter Shavings", "CuttingParticles"),
        ("Other", "Cannon Wind Lines", "Particles-Lines"),
        ("Other", "Kitchen Timer Pops Open", "PomodoroMainParticleSystem"),
        ("Other", "Sweat Drops (until Stop)", "SweatParticles"),
    };

    internal static string Label(string particle) {
        foreach (var s in All) if (s.particle == particle) return s.label;
        return string.IsNullOrEmpty(particle) ? "None" : "Other";
    }
}

internal class PuzzleParticleDropdown : AdvancedDropdown {
    private readonly Action<string> picked;

    private class Item : AdvancedDropdownItem {
        internal readonly string particle;
        internal Item(string label, string particle) : base(label) { this.particle = particle; }
    }

    internal PuzzleParticleDropdown(Action<string> picked) : base(new AdvancedDropdownState()) {
        this.picked = picked;
        minimumSize = new Vector2(260f, 320f);
    }

    protected override AdvancedDropdownItem BuildRoot() {
        var root = new AdvancedDropdownItem("Particle");
        AdvancedDropdownItem group = null;
        foreach (var s in PuzzleParticleList.All) {
            if (group == null || group.name != s.group) root.AddChild(group = new AdvancedDropdownItem(s.group));
            group.AddChild(new Item(s.label, s.particle));
        }
        return root;
    }

    protected override void ItemSelected(AdvancedDropdownItem item) {
        if (item is Item i) picked(i.particle);
    }
}

[CustomEditor(typeof(PuzzleParticle))]
internal class PuzzleParticleEditor : Editor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty particle = serializedObject.FindProperty("particle");
        Rect r = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), new GUIContent("Particle"));
        if (GUI.Button(r, PuzzleParticleList.Label(particle.stringValue), EditorStyles.popup))
            new PuzzleParticleDropdown(name => {
                serializedObject.Update();
                particle.stringValue = name;
                serializedObject.ApplyModifiedProperties();
            }).Show(r);
        EditorGUILayout.PropertyField(particle, new GUIContent("Game Name", particle.tooltip));
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}

}
#endif
