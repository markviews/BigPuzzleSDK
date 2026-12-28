// BigPuzzleSDK: the parts of the previewed models that get their look from one of the game's textures, or
// from a colour of their own, instead of from vertex colours. Only names and numbers are here: the
// textures are read from the creator's own game (BigWalkGameModels).
using System.Collections.Generic;
using UnityEngine;

namespace BigPuzzleSDK.GameAssets {

internal static class PreviewSkins {
    private sealed class Skin {
        public string texture, mask;       // mask: where 'masked' colours the texture (its red channel)
        public Color color = Color.white, masked = Color.white;
        public Vector2 tile = Vector2.one, offset = Vector2.zero;
        public float cutoff;               // > 0: the texture's alpha cuts holes
        public bool vertex;                // also multiplied with the vertex colours
        public bool tinted, maskTinted;    // the creator's colour replaces 'color' / 'masked' (white keeps the game's own)
    }

    private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
    private static readonly Color Cord = C(0.145f, 0.184f, 0.11f), Grille = C(0.132f, 0.132f, 0.132f);
    private static readonly Color IconGreen = C(0.137f, 0.557f, 0.357f), IconRed = C(0.774f, 0.091f, 0.119f);

    private static readonly Skin Camo = new Skin { texture = "camouflage" };

    // Model + "/" + submesh, or component label + ":" + model + "/" + submesh where components differ
    private static readonly Dictionary<string, Skin> Skins = new Dictionary<string, Skin> {
        ["counter_button_minus/0"] = new Skin { texture = "counter_numbers" },
        ["counter_button_plus/0"] = new Skin { texture = "counter_numbers" },
        ["counter_dial_ones/0"] = new Skin { texture = "counter_numbers" },
        ["PulseFlasher_barrel/0"] = new Skin { texture = "pulseflasheratlas" },
        ["ClockFace/1"] = new Skin { texture = "ClockFace" },
        ["laserpointer_LOD0/1"] = new Skin { texture = "lasersticker" },
        ["FurledMap/1"] = new Skin { texture = "FoldingMapBack" },
        ["compass_base/1"] = new Skin { texture = "compasstexture", vertex = true, cutoff = 0.5f },
        ["ball_bottom/1"] = new Skin { texture = "pomodoro", cutoff = 0.5f },
        ["ball_top/1"] = new Skin { texture = "pomodoro", cutoff = 0.5f },
        ["chair/1"] = new Skin { texture = "foldingchair_Alpha", mask = "foldingchair", masked = C(0.259f, 0.373f, 0.655f), maskTinted = true, cutoff = 0.5f },
        ["pegtile_round/1"] = new Skin { color = C(0.718f, 0.18f, 0f), tinted = true },
        ["BrakeLeverStand/2"] = new Skin { texture = "TrainAtlas", color = C(0.094f, 0.086f, 0.086f), cutoff = 0.5f },
        ["turnstile_plaque/1"] = new Skin { texture = "TurnstileIcons", color = IconGreen, cutoff = 0.45f },
        ["PuzzleNoItemsGate:turnstile_plaque/1"] = new Skin { texture = "TurnstileIcons", color = IconGreen, offset = new Vector2(0.5f, 0f), cutoff = 0.45f },
        ["PuzzleNoItemsGate BlindMask:turnstile_plaque/1"] = new Skin { texture = "TurnstileIcons", color = IconRed, offset = new Vector2(0.5f, 0f), cutoff = 0.45f },
        ["fireworkslauncherModel/2"] = new Skin { texture = "TurnstileIcons", cutoff = 0.45f },
        // Radios and speakers
        ["Speaker-wallmounted/1"] = new Skin { texture = "DotGrille", color = Grille, cutoff = 0.5f },
        ["megaphone_body/1"] = new Skin { texture = "DotGrille", color = Grille, cutoff = 0.5f },
        ["radio_body/1"] = new Skin { texture = "DotGrille", color = Grille, cutoff = 0.5f },
        ["radio_body/2"] = new Skin { texture = "RadioTuner2", cutoff = 0.5f },
        ["WalkieTalkie/2"] = new Skin { texture = "WalkieAtlas", vertex = true, cutoff = 0.5f },
        ["WalkieTalkie/7"] = new Skin { texture = "WalkieAtlas", vertex = true, color = C(0.216f, 0.518f, 0.757f), tinted = true, cutoff = 0.5f },
        ["FixedRadio_microphone/2"] = new Skin { texture = "WalkieAtlas", vertex = true, cutoff = 0.5f },
        ["FixedRadio_speaker/1"] = new Skin { vertex = true, color = C(0.365f, 0.275f, 0.204f), tinted = true },
        ["FixedRadio_speaker/3"] = new Skin { texture = "FixedRadioAtlas", vertex = true, cutoff = 0.5f },
        ["pegtile_speaker/2"] = new Skin { color = C(0.07f, 0.07f, 0.07f) },
        ["MasterSequenceSpeaker/1"] = new Skin { color = C(0.07f, 0.07f, 0.07f) },
        // Cords, and the flare launcher in the same dark green
        ["headphonestand_cord/0"] = new Skin { color = Cord },
        ["MicStand/1"] = new Skin { color = Cord },
        ["FixedRadio_cables/0"] = new Skin { color = Cord },
        ["PuzzleFireworkLauncher:flaregun/0"] = new Skin { color = Cord },
        ["PuzzleFireworkLauncher:flaregun/1"] = new Skin { color = Cord },
        ["PuzzleFireworkLauncher:flaregun/2"] = new Skin { color = Cord },
        ["PuzzleFireworkLauncher:flaregunbarrel/0"] = new Skin { color = Cord },
        ["PuzzleVanillaItem FlareGun:flaregun/1"] = new Skin { color = C(0.16f, 0.25f, 0.5f) },
        // The bases of the gourd towers
        ["GourdMonument_tower_4slot/2"] = new Skin { vertex = true, color = C(0.918f, 0.855f, 0.729f), tinted = true },
        ["GourdMonument_tower_5slot/2"] = new Skin { vertex = true, color = C(0.976f, 0.851f, 0.137f), tinted = true },
        ["GourdCarton/0"] = new Skin { vertex = true, color = C(0.6f, 0.6f, 0.6f) },   // dark foam
        // Just the vertex colours
        ["salonbrush/0"] = new Skin { vertex = true },
        ["hook/0"] = new Skin { vertex = true },
    };

    // Every texture the skins use
    internal static IEnumerable<string> Textures() {
        yield return Camo.texture;
        foreach (Skin s in Skins.Values) {
            if (s.texture != null) yield return s.texture;
            if (s.mask != null) yield return s.mask;
        }
    }

    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

    internal static void Clear() {
        foreach (Material m in materials.Values) if (m != null) Object.DestroyImmediate(m);
        materials.Clear();
    }

    // The material for one submesh of a component's model, or null if it has no skin (or its texture couldn't be read)
    internal static Material For(string label, string mesh, int submesh, Color tint) {
        string part = mesh + "/" + submesh;
        Skin skin = label.EndsWith(" Camo") ? Camo : Skins.TryGetValue(label + ":" + part, out Skin own) ? own : Skins.TryGetValue(part, out Skin any) ? any : null;
        if (skin == null) return null;
        Texture2D texture = skin.texture != null ? BigWalkGameModels.GetTexture(skin.texture) : null;
        Texture2D mask = skin.mask != null ? BigWalkGameModels.GetTexture(skin.mask) : null;
        if (skin.texture != null && texture == null) return null;

        bool chosen = !GameMaterialLooks.IsWhite(tint);
        Color color = skin.tinted && chosen ? tint : skin.color, masked = skin.maskTinted && chosen ? tint : skin.masked;
        string key = (skin == Camo ? "camo" : label + ":" + part) + "|" + color + masked;
        if (materials.TryGetValue(key, out Material known) && known != null) return known;
        Material m = GamePreviews.Make(GamePreviews.MaterialFor(Kind.VertexColor).shader, color, skin.vertex, false);
        if (texture != null) {
            m.SetFloat("_UseTexture", 1f);
            texture.wrapMode = TextureWrapMode.Repeat;
            m.SetTexture("_MainTex", texture);
            m.SetTextureScale("_MainTex", skin.tile);
            m.SetTextureOffset("_MainTex", skin.offset);
            m.SetFloat("_Cutoff", skin.cutoff);
        }
        if (mask != null) { m.SetTexture("_Mask", mask); m.SetColor("_MaskColor", masked); }
        materials[key] = m;
        return m;
    }
}

} // namespace BigPuzzleSDK.GameAssets
