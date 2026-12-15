using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace BigPuzzleSDK {

// The image sets a display can show. Each name is the game's PegTileSet name without the
// "PegTileSet" prefix. This list must be identical, in the same order, to the one in the
// Unity SDK, because the choice travels in the pack as a position in the list.
// "Custom Black and White" and "Custom Color" are not game sets: they show the creator's own sheet of images (customSheet). Custom Black and White is the
// game's own look (the sheet is a mask drawn in the tile's one colour); Custom Color draws the sheet's own colours. The numbers
// are saved in puzzles, so the order must not change (Custom Black and White used to be called Custom).
public enum PuzzleImageSet { A, B, C, D, Scout, Circle, Pontiff, Camo, LargeA, Custom4x4, Custom4x4Color }

// How many flaps a display has (the game's 1-, 2-, 3- and 5-slot frames). Same names, same order as the Unity SDK.
internal enum PuzzleDisplaySize { One, Two, Three, Five, StaticOne, StaticFour, StaticFive }

// Runtime (mod) version of the SDK's PuzzleDisplay: copies a vanilla split-flap display into
// place and lets code or Inspector events choose which image it shows. The game's own
// SplitFlapGlyph does the flipping animation and sound.
// A display has 1, 2, 3 or 5 flaps in one frame, numbered from the left (flap 1). Each flap is
// its own picture: it takes its own tile from the puzzle's pile, and a Peg Board follows one flap per slot.
public class PuzzleDisplay : MonoBehaviour {
    // A custom sheet is a 4 x 4 grid: 16 cells, cell 0 blank and cell N the picture N, so the pictures run 0 to 15
    // A custom sheet is a square grid of 4, 5 or 6 cells across (the tile's gridSize setting: 0, 1, 2). Older sheets are 4 x 4.
    internal const int CustomLastImage = 15;   // the last picture of a 4 x 4 sheet (what a table counts when it isn't a custom one)
    internal static int GridOf(int gridSize) { return 4 + (gridSize < 0 ? 0 : gridSize > 2 ? 2 : gridSize); }
    // The large set's pictures in the game's order (A1 to A9, B1 to B9, C1 to C9, D1 to D9). Picture N of a custom sheet is the large set's
    // picture N, so the flap's index N lands on it.
    internal static string SlotName(int position) {
        return position < 9 ? "PegTileA" + (position + 1) : position < 18 ? "PegTileB" + (position - 8) : position < 27 ? "PegTileC" + (position - 17) : "PegTileD" + (position - 26);
    }

    internal static bool IsCustom(PuzzleImageSet set) { return set == PuzzleImageSet.Custom4x4 || set == PuzzleImageSet.Custom4x4Color; }
    // The number a flap with a Custom sheet carries while it is blank: 0 is the sheet's top-left cell there, so blank needs a number of its own
    // (the host sends it to the other players like any picture number)
    internal const int BlankImage = 100;
    // A blank custom flap shows the picture just after the sheet's last filled cell (see LastPicture): that cell is empty, or the table's empty one
    private static readonly Dictionary<IntPtr, int> lastImages = new Dictionary<IntPtr, int>();
    // The highest picture of a custom table whose cell is not empty (image 0, the top-left cell, is always counted)
    internal static int LastImageOf(PegTileDataSet table) {
        return table != null && lastImages.TryGetValue(table.Pointer, out int last) ? last : CustomLastImage;
    }
    // The flap index of a custom table's blank picture, and the large-set picture it uses
    internal static int BlankIndexOf(PegTileDataSet table) { return LastImageOf(table) + 1; }
    internal static string BlankGroupNameOf(PegTileDataSet table) {
        return SlotName(LastImageOf(table));   // list position n is flap index n + 1
    }
    internal static bool IsColour(PuzzleImageSet set) { return set == PuzzleImageSet.Custom4x4Color; }

    public PuzzleDisplay(IntPtr ptr) : base(ptr) { }

    // Where the vanilla template sits (found from the game; see Templates in Plugin.cs)
    private const string ExactPath = GameRefs.Display.ExactPath;
    // The same object in 3- and 2-player lobbies (the 4-player challenges aren't loaded there)
    private const string ExactPath3 = GameRefs.Display.ExactPath3;
    private const string ExactPath2 = GameRefs.Display.ExactPath2;

    // Name of the vanilla object that gets copied (the parent of its SplitFlapGlyph)
    private const string TemplateName = GameRefs.Display.TemplateName;
    private const string CopyName = "VanillaDisplay";

    // How far apart single-slot frames are placed when a bigger frame isn't loaded (the frame's width)
    private const float SingleFrameWidth = 0.6f;

    internal static readonly List<PuzzleDisplay> all = new List<PuzzleDisplay>();

    // Set in the Inspector (filled in by the loader); the names must match the Unity-side fields.
    // Changes only through the SDK (the puzzle deals out tiles when it starts); scripts read it with Image.
    // Optional: shows exactly what this other display shows (same picture, set and flip), on every PC.
    private PuzzleDisplay copyDisplay;

    // Whether the puzzle deals this display random pictures on start. Stays true for packs from older SDK builds
    // (the loader only sets fields a pack has).
    private bool randomOnStart = true;
    internal bool RandomOnStart { get { return randomOnStart; } }

    // Whether the puzzle blanks this display when it stops (also true for packs from older SDK builds)
    private bool clearOnStop = true;
    internal bool ClearOnStop { get { return clearOnStop; } }

    // How many flaps (1, 2, 3 or 5)
    internal PuzzleDisplaySize size = PuzzleDisplaySize.One;

    // The fixed (non-flipping) frames: a picture on a peg tile stuck into the frame
    internal static bool IsStatic(PuzzleDisplaySize s) { return s == PuzzleDisplaySize.StaticOne || s == PuzzleDisplaySize.StaticFour || s == PuzzleDisplaySize.StaticFive; }

    private bool startMarker;   // set in the Inspector (filled in by the loader): show the frame's start marker (static frames only)

    private Flap[] flaps = new Flap[0];
    private bool followLoopLogged;   // a Copy Display loop has been reported

    internal static int FlapsOf(PuzzleDisplaySize s) {
        switch (s) {
            case PuzzleDisplaySize.Two: return 2;
            case PuzzleDisplaySize.Three: return 3;
            case PuzzleDisplaySize.Five: return 5;
            case PuzzleDisplaySize.StaticFour: return 4;   // the game fills only three of the four-slot frame's places; the fourth tile is added
            case PuzzleDisplaySize.StaticFive: return 5;
            default: return 1;
        }
    }

    // How many flaps this display will have (before the frame is built): the chosen Size, or the size of the display it
    // copies (through any chain of copies), so a copy can always show every flap of its source
    internal int ConfiguredFlaps {
        get {
            PuzzleDisplay cur = this;
            for (int hops = 0; cur != null && hops < 8; hops++) {
                if (cur.copyDisplay == null) return FlapsOf(cur.size);
                cur = cur.copyDisplay;
            }
            return FlapsOf(size);   // a loop of copies: it stays blank anyway
        }
    }

    // The display this one finally copies through any chain of copies (itself when it copies nothing, or when the copies loop):
    // a copy is built the same as it, so a static source makes a static copy of the same size
    internal PuzzleDisplay Source {
        get {
            PuzzleDisplay cur = this;
            for (int hops = 0; cur != null && hops < 8; hops++) {
                if (cur.copyDisplay == null) return cur;
                cur = cur.copyDisplay;
            }
            return this;
        }
    }

    // The frame this display is built as: its own Size, except a copy whose Size has a different number of flaps than the display
    // it copies (e.g. an old pack) takes that display's frame. A copy of a One can be a Static One, a copy of a Five a Static Five.
    internal PuzzleDisplaySize FrameSize {
        get {
            if (copyDisplay == null) return size;
            return FlapsOf(size) == ConfiguredFlaps ? size : Source.size;
        }
    }

    // Read-only for scripts: the image number being shown on flap 1 (or flipped towards); 0 is blank
    public int Image => flaps.Length > 0 ? flaps[0].image : 0;

    // Read-only for scripts: the image number on a flap (1 is the far left); 0 is blank
    public int GetImage(int flap) {
        return flap >= 1 && flap <= flaps.Length ? flaps[flap - 1].image : 0;
    }

    // How many flaps this display really has (1, 2, 3 or 5; 0 if there was no frame to copy)
    public int FlapCount => flaps.Length;

    // Read-only for scripts: flap 1's set
    public PuzzleImageSet ImageSet { [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp] get { return flaps.Length > 0 ? flaps[0].imageSet : PuzzleImageSet.A; } }

    // Read-only for scripts: the set shown on a flap (1 is the far left); A when there is no such flap
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public PuzzleImageSet GetImageSet(int flap) { return flap >= 1 && flap <= flaps.Length ? flaps[flap - 1].imageSet : PuzzleImageSet.A; }

    // Host only. Flips a flap (1 is the far left) to an image number of the set it already shows (0 = blank). The flap flips in the
    // world for every player. A display that copies another does nothing (it follows its source); the puzzle's start deals
    // new pictures and its stop blanks them, replacing what you set here.
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void SetImage(int flap, int image) {
        if (!PuzzleSDK.IsHost || copyDisplay != null) return;
        if (flap < 1 || flap > flaps.Length) { BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] '{name}' has no flap {flap} (it has {flaps.Length})."); return; }
        flaps[flap - 1].SetImage(image);
    }

    // Host only. As above, but also switches the flap to another of the game's image sets. Custom is not allowed
    // (a custom sheet comes from a Peg Tile).
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void SetImage(int flap, PuzzleImageSet set, int image) {
        if (!PuzzleSDK.IsHost || copyDisplay != null) return;
        if (flap < 1 || flap > flaps.Length) { BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] '{name}' has no flap {flap} (it has {flaps.Length})."); return; }
        if (IsCustom(set)) { BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] '{name}': a script cannot choose a Custom set."); return; }
        flaps[flap - 1].SetSetAndImage(set, image);
    }

    // Host only. This display's flaps flip to new random pictures from the puzzle's Peg Tiles, leaving out the pictures the puzzle's
    // other displays show now (never the same tile twice). Works whether or not the puzzle is running. A display that copies another does nothing.
    public void Randomize() { PuzzlePile.DealDisplay(this); }

    // Host only. Every flap goes blank.
    public void Clear() { ShowBlank(); }

    // Host only. One flap (1 is the far left) goes blank; the others keep their picture.
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void Clear(int flap) { ShowBlank(flap - 1); }

    // The picture on a flap (0 is the first) and its set; 0 / A when there is no such flap
    internal int ImageAt(int flap) { return flap >= 0 && flap < flaps.Length ? flaps[flap].image : 0; }
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    internal PuzzleImageSet ImageSetAt(int flap) { return flap >= 0 && flap < flaps.Length ? flaps[flap].imageSet : PuzzleImageSet.A; }

    // The glyph of any flap (for looking up the game's picture names)
    internal SplitFlapGlyph AnyGlyph { get { return flaps.Length > 0 ? flaps[0].glyph : null; } }

    // ---- Finding the frame to copy ----

    // The 1-slot frame
    private static GameObject FindSingle() {
        // The display sits under "PlayerCountToggledContents", which may be switched off;
        // the exact-path lookup and the search both find inactive objects.
        GameObject template = Templates.Find(ExactPath, ExactPath3, ExactPath2);
        if (template != null) return template;
        // Not at its known path: search every loaded object instead (slow)
        foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<SplitFlapGlyph>())) {
            SplitFlapGlyph candidate = obj.TryCast<SplitFlapGlyph>();
            if (candidate == null) continue;
            Transform parent = candidate.transform.parent;
            if (parent != null && parent.name == TemplateName) { template = parent.gameObject; break; }
        }
        Templates.FoundBySearch(null, null, ExactPath, template);
        return template;
    }

    // The 2-, 3- or 5-slot frame (horizontal), or null if none is loaded in this lobby
    private static GameObject FindFrame(int flapCount) {
        string exact = flapCount == 2 ? GameRefs.Display.ExactPathTwo : flapCount == 3 ? GameRefs.Display.ExactPathThree : GameRefs.Display.ExactPathFive;
        GameObject template = Templates.Find(exact);
        if (template != null) return template;
        string wanted = "MasterSequenceSplitFlap" + flapCount + "Slot";
        foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Transform>())) {
            Transform t = obj != null ? obj.TryCast<Transform>() : null;
            if (t == null || !t.gameObject.scene.IsValid()) continue;
            if (t.name != wanted && !t.name.StartsWith(wanted + " (")) continue;
            string path = Templates.FullPath(t);
            if (path.Contains("BigPuzzleSDK") || path.Contains(CopyName)) continue;
            if (GlyphChildren(t) != flapCount || IsVertical(t)) continue;
            Templates.FoundBySearch(null, null, exact, t.gameObject);
            return t.gameObject;
        }
        return null;
    }

    private static int GlyphChildren(Transform frame) {
        int n = 0;
        for (int i = 0; i < frame.childCount; i++) {
            Transform child = frame.GetChild(i);
            if (child != null && child.name.StartsWith("SplitFlapGlyph")) n++;
        }
        return n;
    }

    // The game's upright 3-slot frame (the goodbye gate's) is not offered
    private static bool IsVertical(Transform frame) {
        for (int i = 0; i < frame.childCount; i++) {
            Transform child = frame.GetChild(i);
            if (child == null || !child.name.StartsWith("splitflap_case")) continue;
            MeshFilter filter = child.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh != null && mesh.name.Contains("vertical")) return true;
        }
        return false;
    }

    // Called by the loader while the puzzle is still inactive
    internal void SetupDisplay() {
        var log = BigPuzzleSDK.Plugin.log;
        int wanted = ConfiguredFlaps;
        if (IsStatic(FrameSize)) { SetupStatic(); return; }

        // The 1-slot frame sets the size: the bigger frames sit at a bigger scale in the game, so they are brought to the
        // same world scale as the 1-slot one (0.7), or the flaps would come out too large
        GameObject single = FindSingle();
        Vector3 worldScale = single != null ? single.transform.lossyScale : new Vector3(0.7f, 0.7f, 0.7f);

        GameObject frame = wanted > 1 ? FindFrame(wanted) : null;
        var copies = new List<GameObject>();
        if (frame != null) {
            copies.Add(CloneFrame(frame, 0f, worldScale));
        } else {
            if (wanted > 1)
                log.LogWarning($"[PuzzleDisplay] No {wanted}-slot frame is loaded in this lobby, so '{name}' uses {wanted} single frames side by side.");
            if (single == null) {
                log.LogWarning($"[PuzzleDisplay] No vanilla '{TemplateName}' is loaded, so '{name}' has nothing to copy.");
                return;
            }
            for (int i = 0; i < wanted; i++) copies.Add(CloneFrame(single, (i - (wanted - 1) / 2f) * SingleFrameWidth * worldScale.x, worldScale));
        }

        // Hide the creator's placeholder
        Renderer placeholder = GetComponent<Renderer>();
        if (placeholder != null) placeholder.enabled = false;
        Collider placeholderCollider = GetComponent<Collider>();
        if (placeholderCollider != null) placeholderCollider.enabled = false;

        // Every flap, in the game's own order: the frame's first SplitFlapGlyph is flap 1, then (1), (2)... (the game lays them out in a row from there)
        var glyphs = new List<SplitFlapGlyph>();
        foreach (GameObject copy in copies) {
            var inFrame = new List<SplitFlapGlyph>();
            foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<SplitFlapGlyph>(), true)) {
                SplitFlapGlyph g = c != null ? c.TryCast<SplitFlapGlyph>() : null;
                if (g != null) inFrame.Add(g);
            }
            glyphs.AddRange(inFrame);
        }
        if (glyphs.Count != wanted)
            log.LogWarning($"[PuzzleDisplay] '{name}' wanted {wanted} flap(s) but the copy has {glyphs.Count}.");
        int count = Math.Min(wanted, glyphs.Count);
        if (count == 0) {
            log.LogWarning($"[PuzzleDisplay] The copy for '{name}' has no SplitFlapGlyph.");
            return;
        }
        // A frame with too many flaps: the extra flaps are switched off
        for (int i = count; i < glyphs.Count; i++) glyphs[i].gameObject.SetActive(false);

        flaps = new Flap[count];
        for (int i = 0; i < count; i++) {
            var flap = new Flap(this, i, glyphs[i]);
            flaps[i] = flap;
            // Choose the image set before the display wakes up
            flap.ApplyImageSet("before wake-up");
            // Must be made here, during setup, so every PC hands out the same network ids in order
            string label = name + (count > 1 ? " flap " + (i + 1) : "");
            flap.sync = new SyncedValue(transform, "display " + label);
            flap.syncSet = new SyncedValue(transform, "display set " + label);
        }
    }

    // The game's fixed frames ("MasterSequenceFixed<n>Slot"): a frame with peg tiles stuck into it that can never be picked up.
    // Each tile is one flap, numbered from the first MasterSequenceTile; the picture changes at once (no flip).
    private void SetupStatic() {
        var log = BigPuzzleSDK.Plugin.log;
        PuzzleDisplaySize kind = FrameSize;   // a copy can be a different frame with as many flaps as its source
        string[] paths = kind == PuzzleDisplaySize.StaticOne ? GameRefs.Display.StaticOnePaths : kind == PuzzleDisplaySize.StaticFour ? GameRefs.Display.StaticFourPaths : GameRefs.Display.StaticFivePaths;
        string wantedName = kind == PuzzleDisplaySize.StaticOne ? "MasterSequenceFixed1Slot" : kind == PuzzleDisplaySize.StaticFour ? "MasterSequenceFixed3Slot" : "MasterSequenceFixed5Slot";
        GameObject template = Templates.Find(paths);
        if (template == null) {
            foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<PegTileRenderer>())) {
                PegTileRenderer candidate = obj != null ? obj.TryCast<PegTileRenderer>() : null;
                if (candidate == null || !candidate.gameObject.scene.IsValid()) continue;
                Transform frame = candidate.transform.parent != null ? candidate.transform.parent.parent : null;   // pegtile < MasterSequenceTile < frame
                if (frame == null || (frame.name != wantedName && !frame.name.StartsWith(wantedName + " ("))) continue;
                string path = Templates.FullPath(frame);
                if (path.Contains("BigPuzzleSDK") || path.Contains(CopyName)) continue;
                template = frame.gameObject;
                break;
            }
            Templates.FoundBySearch(null, null, paths[0], template);
        }
        if (template == null) {
            log.LogWarning($"[PuzzleDisplay] No vanilla '{wantedName}' is loaded, so '{name}' has nothing to copy.");
            return;
        }

        GameObject copy = CloneFrame(template, 0f, template.transform.lossyScale);

        Renderer placeholder = GetComponent<Renderer>();
        if (placeholder != null) placeholder.enabled = false;
        Collider placeholderCollider = GetComponent<Collider>();
        if (placeholderCollider != null) placeholderCollider.enabled = false;

        // The tiles, in order: "MasterSequenceTile", "MasterSequenceTile (1)", ...
        var tiles = new List<KeyValuePair<int, PegTileRenderer>>();
        for (int i = 0; i < copy.transform.childCount; i++) {
            Transform child = copy.transform.GetChild(i);
            if (child == null || !child.name.StartsWith("MasterSequenceTile")) continue;
            PegTileRenderer face = child.GetComponentInChildren<PegTileRenderer>(true);
            if (face == null) continue;
            int number = 0;
            int open = child.name.IndexOf('(');
            if (open >= 0) int.TryParse(child.name.Substring(open + 1).TrimEnd(')'), out number);
            tiles.Add(new KeyValuePair<int, PegTileRenderer>(number, face));
        }
        tiles.Sort((a, b) => a.Key.CompareTo(b.Key));
        // The game only fills three of the four-slot frame's places: one more tile, the same distance on from the last two
        if (kind == PuzzleDisplaySize.StaticFour && tiles.Count == 3) {
            Transform last = tiles[2].Value.transform.parent, before = tiles[1].Value.transform.parent;
            if (last != null && before != null && last.parent != null) {
                GameObject extra = UnityEngine.Object.Instantiate(last.gameObject, last.parent);
                extra.name = "MasterSequenceTile (3)";
                extra.transform.localPosition = last.localPosition * 2f - before.localPosition;
                extra.transform.localRotation = last.localRotation;
                extra.transform.localScale = last.localScale;
                extra.SetActive(true);
                PegTileRenderer extraFace = extra.GetComponentInChildren<PegTileRenderer>(true);
                if (extraFace != null) tiles.Add(new KeyValuePair<int, PegTileRenderer>(3, extraFace));
            }
        }
        // The little marker at the start of the frame: off unless the creator ticked Start Marker
        for (int i = 0; i < copy.transform.childCount; i++) {
            Transform child = copy.transform.GetChild(i);
            if (child != null && child.name == "StartMarker") child.gameObject.SetActive(startMarker);
        }
        int wanted = FlapsOf(kind);
        if (tiles.Count != wanted) log.LogWarning($"[PuzzleDisplay] '{name}' wanted {wanted} flap(s) but the frame has {tiles.Count} tile(s).");
        int count = Math.Min(wanted, tiles.Count);
        if (count == 0) { log.LogWarning($"[PuzzleDisplay] The copy for '{name}' has no tiles."); return; }

        flaps = new Flap[count];
        for (int i = 0; i < count; i++) {
            var flap = new Flap(this, i, null, tiles[i].Value);
            flaps[i] = flap;
            flap.ApplyImageSet("before wake-up");
            string label = name + (count > 1 ? " flap " + (i + 1) : "");
            flap.sync = new SyncedValue(transform, "display " + label);   // same network ids as the flipping displays
            flap.syncSet = new SyncedValue(transform, "display set " + label);
        }
    }

    // One copy of a frame under this object, at the given world scale. 'offset' moves it sideways (in metres) when several single frames make a row.
    private GameObject CloneFrame(GameObject template, float offset, Vector3 templateScale) {

        GameObject copy = Templates.Clone(template, transform);
        copy.name = CopyName;
        Vector3 parentScale = transform.lossyScale;
        copy.transform.localPosition = new Vector3(Mathf.Approximately(parentScale.x, 0f) ? offset : offset / parentScale.x, 0f, 0f);
        copy.transform.localRotation = Quaternion.identity;
        copy.SetActive(true);

        // Keep the vanilla display's own world size whatever the creator's objects are scaled to
        copy.transform.localScale = new Vector3(
            Mathf.Approximately(parentScale.x, 0f) ? templateScale.x : templateScale.x / parentScale.x,
            Mathf.Approximately(parentScale.y, 0f) ? templateScale.y : templateScale.y / parentScale.y,
            Mathf.Approximately(parentScale.z, 0f) ? templateScale.z : templateScale.z / parentScale.z);

        // The game switches off the renderers of displays the player is far away from, and the
        // copy inherits that. Nothing manages the copy, so switch them back on for good.
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Renderer>(), true)) {
            Renderer r = c != null ? c.TryCast<Renderer>() : null;
            if (r == null || r.enabled) continue;
            r.enabled = true;
        }

        // The game's own puzzle wiring for this display: switch it off so only the mod
        // decides what is shown.
        Transform logic = copy.transform.Find("masterSequenceLogic");
        if (logic != null) logic.gameObject.SetActive(false);
        return copy;
    }

    // Which of the game's tile pictures is image number 'image' of a set. The game works this
    // out on its split-flap displays, so one is borrowed for the lookup and put back as it was.
    private static SplitFlapGlyph lookupGlyph;
    internal static PropGroup GroupFor(PuzzleImageSet set, int image) {
        // A custom sheet's image 0 is its top-left cell. It is drawn as the Pontiff set's first picture (PriestA1), so it goes the same way as every
        // other picture (the game's own blank picture is hidden by the game itself)
        if (image <= 0) {
            if (IsCustom(set) && Enum.TryParse("PegTilePriestA1", out PropGroup cellZero)) return cellZero;
            return Enum.TryParse("PegTileBlank", out PropGroup blank) ? blank : default;
        }
        if (IsCustom(set)) set = PuzzleImageSet.LargeA;   // custom sheets use the large set's slots (A1 to A9, then B1 to B9: the first nine are set A's)
        SplitFlapGlyph glyph = null;
        foreach (PuzzleDisplay display in all) if (display != null && display.AnyGlyph != null) { glyph = display.AnyGlyph; break; }
        if (glyph == null && lookupGlyph != null) glyph = lookupGlyph;   // fixed frames have no glyph of their own: borrow one of the game's
        if (glyph == null) {
            foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<SplitFlapGlyph>())) {
                glyph = obj.TryCast<SplitFlapGlyph>();
                if (glyph != null) break;
            }
            lookupGlyph = glyph;
        }
        if (glyph == null || !Enum.TryParse("PegTileSet" + set, out PegTileSet wanted)) return default;
        PegTileSet before = glyph.tileSet;
        try {
            glyph.tileSet = wanted;
            return glyph.GetPropGroupByIndex(image);
        } finally {
            glyph.tileSet = before;
        }
    }

    // Copies the game's artwork table, adds customSheet as an extra 4 x 4 sheet, and points
    // set A's images at its cells. Cells are numbered reading across then down from the
    // top-left; cell 0 is blank and image N shows cell N (images 1 to 8 are used).
    // The grid is 4 x 4, not 3 x 3, so that the exact centre of the sheet falls on a corner
    // between cells and is always empty, as it is on the game's own 6 x 6 sheets.
    // One custom table per (game table, sheet) pair, shared by every display and tile using it
    private static readonly Dictionary<string, PegTileDataSet> customTables = new Dictionary<string, PegTileDataSet>();

    // Colour tables (Custom Color): their sheet is drawn by the game's Better Lit/Lit shader, not the tile shader, which paints the sheet
    // as a mask in one colour. See PegTileColourPatch.
    internal static readonly HashSet<IntPtr> colourTables = new HashSet<IntPtr>();
    // Every custom table (mask and colour): the game draws the blank picture off the sheet, which would hide image 0. See PegTileColourPatch.
    internal static readonly HashSet<IntPtr> customTablePointers = new HashSet<IntPtr>();

    // The tile shader reads a mask sheet by brightness and ignores transparency, so a see-through pixel that is white underneath (an
    // editor often leaves the colour under transparent pixels white, or smears the picture's colour into them) would print as ink. This
    // makes a copy where each pixel's colour is scaled by its alpha: see-through is black, which is no ink. Opaque pixels are unchanged,
    // so sheets without transparency (and old puzzles) look exactly as before. A sheet that can't be read keeps the original.
    private static readonly Dictionary<IntPtr, Texture2D> maskSheets = new Dictionary<IntPtr, Texture2D>();

    private static Texture2D MaskSheet(Texture2D source) {
        if (maskSheets.TryGetValue(source.Pointer, out Texture2D known) && known != null) return known;
        Texture2D result = source;
        RenderTexture previous = RenderTexture.active;
        RenderTexture target = null;
        try {
            TextureFormat format = source.format;
            bool hasAlpha = !(format == TextureFormat.RGB24 || format == TextureFormat.DXT1 || format == TextureFormat.DXT1Crunched
                || format == TextureFormat.ETC_RGB4 || format == TextureFormat.ETC2_RGB || format == TextureFormat.R8 || format == TextureFormat.R16);
            if (hasAlpha) {
                int w = Math.Min(source.width, 2048), h = Math.Min(source.height, 2048);
                target = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, true, true);
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                var pixels = copy.GetPixels32();
                for (int i = 0; i < pixels.Length; i++) {
                    Color32 c = pixels[i];
                    if (c.a == 255) continue;
                    c.r = (byte)(c.r * c.a / 255); c.g = (byte)(c.g * c.a / 255); c.b = (byte)(c.b * c.a / 255);
                    pixels[i] = c;
                }
                copy.SetPixels32(pixels);
                copy.Apply(true);
                copy.name = source.name + " (mask)";
                copy.filterMode = source.filterMode;
                copy.wrapMode = source.wrapMode;
                result = copy;
            }
        } catch (Exception ex) {
            BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] could not prepare the Custom Black and White sheet '{source.name}' (transparent areas may print as ink): {ex.GetType().Name}: {ex.Message}");
            result = source;
        } finally {
            RenderTexture.active = previous;
            if (target != null) RenderTexture.ReleaseTemporary(target);
        }
        maskSheets[source.Pointer] = result;
        return result;
    }

    // Custom Color: a see-through pixel shows the face's own colour, the way black does in Custom Black and White (white on a tile's light face, black
    // on a display's dark face). Better Lit/Lit would draw the colour under the transparency, so this makes a copy with each pixel blended
    // over that backdrop. Fully opaque sheets are unchanged. A sheet that can't be read keeps the original.
    private static readonly Dictionary<string, Texture2D> colourSheets = new Dictionary<string, Texture2D>();

    private static Texture2D ColourSheet(Texture2D source, bool onLightFace) {
        string key = source.Pointer.ToString() + (onLightFace ? "|light" : "|dark");
        if (colourSheets.TryGetValue(key, out Texture2D known) && known != null) return known;
        Texture2D result = source;
        RenderTexture previous = RenderTexture.active;
        RenderTexture target = null;
        try {
            TextureFormat format = source.format;
            bool hasAlpha = !(format == TextureFormat.RGB24 || format == TextureFormat.DXT1 || format == TextureFormat.DXT1Crunched
                || format == TextureFormat.ETC_RGB4 || format == TextureFormat.ETC2_RGB || format == TextureFormat.R8 || format == TextureFormat.R16);
            if (hasAlpha) {
                int w = Math.Min(source.width, 2048), h = Math.Min(source.height, 2048);
                target = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);   // colour: keep the colours as stored (the picture is read as sRGB)
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, true, false);
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                var pixels = copy.GetPixels32();
                int back = onLightFace ? 255 : 0;
                for (int i = 0; i < pixels.Length; i++) {
                    Color32 c = pixels[i];
                    if (c.a == 255) continue;
                    c.r = (byte)((c.r * c.a + back * (255 - c.a)) / 255);
                    c.g = (byte)((c.g * c.a + back * (255 - c.a)) / 255);
                    c.b = (byte)((c.b * c.a + back * (255 - c.a)) / 255);
                    c.a = 255;
                    pixels[i] = c;
                }
                copy.SetPixels32(pixels);
                copy.Apply(true);
                copy.name = source.name + (onLightFace ? " (colour, light)" : " (colour, dark)");
                copy.filterMode = source.filterMode;
                copy.wrapMode = source.wrapMode;
                result = copy;
            }
        } catch (Exception ex) {
            BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] could not prepare the Custom Color sheet '{source.name}' (transparent areas may show their hidden colour): {ex.GetType().Name}: {ex.Message}");
            result = source;
        } finally {
            RenderTexture.active = previous;
            if (target != null) RenderTexture.ReleaseTemporary(target);
        }
        colourSheets[key] = result;
        return result;
    }

    // The highest picture (1 to 15) of a 4 x 4 sheet whose cell has anything in it. A cell with nothing in it is completely transparent or
    // completely black. The flap's round stops after the last filled cell, so a sheet that uses only some of its cells does not flip through
    // the empty ones. Pictures are not renumbered: an empty cell in the middle is still its own picture. A sheet that can't be read counts as full.
    private static readonly Dictionary<string, int> lastPictures = new Dictionary<string, int>();

    private static int LastPicture(Texture2D source, int grid) {
        string cacheKey = source.Pointer.ToString() + "|" + grid;
        if (lastPictures.TryGetValue(cacheKey, out int known)) return known;
        int cells = grid * grid;
        int last = cells - 1;
        RenderTexture previous = RenderTexture.active;
        RenderTexture target = null;
        try {
            int w = Math.Min(source.width, 1020) / grid * grid, h = Math.Min(source.height, 1020) / grid * grid;
            if (w >= grid && h >= grid) {
                target = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                var pixels = copy.GetPixels32();
                UnityEngine.Object.Destroy(copy);
                int cw = w / grid, ch = h / grid;
                last = 0;
                for (int image = 1; image < cells; image++) {
                    int column = image % grid, rowFromTop = image / grid;
                    int x0 = column * cw, y0 = (grid - 1 - rowFromTop) * ch;   // pixel rows run from the bottom
                    bool filled = false;
                    for (int y = y0; y < y0 + ch && !filled; y++) {
                        int row = y * w;
                        for (int x = x0; x < x0 + cw; x++) {
                            Color32 c = pixels[row + x];
                            if (c.a != 0 && (c.r > 4 || c.g > 4 || c.b > 4)) { filled = true; break; }
                        }
                    }
                    if (filled) last = image;
                }
            }
        } catch (Exception ex) {
            BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] could not look for empty cells in the sheet '{source.name}': {ex.GetType().Name}: {ex.Message}");
            last = cells - 1;
        } finally {
            RenderTexture.active = previous;
            if (target != null) RenderTexture.ReleaseTemporary(target);
        }
        lastPictures[cacheKey] = last;
        return last;
    }

    internal static PegTileDataSet BuildCustomData(PegTileDataSet originalData, Texture2D customSheet, string name, bool colour = false, bool onLightFace = false, int grid = 4) {
        grid = grid < 4 ? 4 : grid > 6 ? 6 : grid;
        int cells = grid * grid;
        string key = originalData.Pointer.ToString() + "|" + customSheet.Pointer.ToString() + (colour ? (onLightFace ? "|colour-light" : "|colour") : "") + "|" + grid;
        if (customTables.TryGetValue(key, out PegTileDataSet cached) && cached != null) return cached;
        int Columns = grid, Rows = grid;

        PegTileDataSet copy = UnityEngine.Object.Instantiate((UnityEngine.Object)originalData).Cast<PegTileDataSet>();
        copy.name = "PegTileData (custom for " + name + ")";

        var materials = originalData.materialPerTextureIndex;
        var sizes = originalData.sizePerTextureIndex;
        int sheet = materials.Length; // number of the new sheet
        int lastImage = LastPicture(customSheet, grid);

        Material material = null;
        if (colour) {
            Shader lit = Shader.Find("Better Lit/Lit");
            if (lit == null) {
                BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] The game has no 'Better Lit/Lit' shader, so '{name}' draws its Custom Color sheet as a one-colour mask.");
                colour = false;
            } else {
                material = new Material(lit);
                material.name = "PegTile Custom Color";
                material.SetTexture("_AlbedoMap", ColourSheet(customSheet, onLightFace));
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0f);
            }
        }
        if (material == null) {
            material = UnityEngine.Object.Instantiate((UnityEngine.Object)materials[0]).Cast<Material>();
            material.name = "PegTile Custom";
            material.SetTexture("_MainTex", MaskSheet(customSheet));
        }

        // An empty sheet (one cell) for the flaps' other pictures: the blank one and every large-set picture the sheet has no cell for. A flap
        // flips through all of them on its way round, so they must show nothing (no ink on a tile or display; the face's own colour in colour).
        Material emptyMaterial;
        if (colour) {
            var emptyTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false, false);
            emptyTexture.SetPixel(0, 0, onLightFace ? Color.white : Color.black);
            emptyTexture.Apply();
            emptyTexture.name = "Custom empty";
            emptyMaterial = new Material(material);
            emptyMaterial.name = "PegTile Custom Empty";
            emptyMaterial.SetTexture("_AlbedoMap", emptyTexture);
        } else {
            emptyMaterial = UnityEngine.Object.Instantiate((UnityEngine.Object)material).Cast<Material>();
            emptyMaterial.name = "PegTile Custom Empty";
            emptyMaterial.SetTexture("_MainTex", Texture2D.blackTexture);
        }
        int emptySheet = sheet + 1;

        var newMaterials = new Il2CppReferenceArray<Material>(sheet + 2);
        for (int i = 0; i < sheet; i++) newMaterials[i] = materials[i];
        newMaterials[sheet] = material;
        newMaterials[emptySheet] = emptyMaterial;

        var newSizes = new Il2CppStructArray<PegTileDataSet.Int2>(sheet + 2);
        for (int i = 0; i < sheet && i < sizes.Length; i++) newSizes[i] = sizes[i];
        newSizes[sheet] = new PegTileDataSet.Int2 { x = Columns, y = Rows };
        newSizes[emptySheet] = new PegTileDataSet.Int2 { x = 1, y = 1 };

        copy.materialPerTextureIndex = newMaterials;
        copy.sizePerTextureIndex = newSizes;

        var entries = copy.indexDatas;
        int moved = 0;
        // Pictures 1 to the last cell borrow the large set's first slots (A1, A2 ...); picture 0 borrows PriestA1
        for (int image = 0; image < cells; image++) {
            if (!Enum.TryParse(image == 0 ? "PegTilePriestA1" : SlotName(image - 1), out PropGroup group)) continue;
            for (int e = 0; e < entries.Length; e++) {
                PegTileDataSet.TileIndexData entry = entries[e];
                if (entry.propGroup != group) continue;
                entry.textureIndex = sheet;
                // The sheet's top-left cell is cell 0 and is left blank, so image N is cell N
                entry.xIndex = image % Columns;
                entry.yIndex = image / Columns;
                entries[e] = entry;
                moved++;
                break;
            }
        }

        // Every other picture of the large set (A1 to D9, 36 in all) points at the empty cell
        for (int e = 0; e < entries.Length; e++) {
            PegTileDataSet.TileIndexData entry = entries[e];
            if (entry.textureIndex == sheet) continue;   // a picture of the sheet
            string groupName = entry.propGroup.ToString();
            if (groupName.Length != 9 || !groupName.StartsWith("PegTile") || "ABCD".IndexOf(groupName[7]) < 0 || !char.IsDigit(groupName[8])) continue;
            entry.textureIndex = emptySheet; entry.xIndex = 0; entry.yIndex = 0;
            entries[e] = entry;
        }

        // The large set this sheet borrows lists 36 pictures, and a flap flips through every one of them on its way round. Cut the copy's
        // list to the sheet's own: pictures 1 to 15, then the blank one (B7), so a flap's round is 0 to 15 and blank and nothing else.
        try {
            var collections = copy.collections;
            for (int c = 0; c < collections.Length; c++) {
                PegTileSetCollection collection = collections[c];
                if (collection.pegTileSet.ToString() != "PegTileSetLargeA") continue;
                // pictures 1 to lastImage, then one more: the blank one (an empty cell, or B7's empty cell when the sheet is full)
                var groups = new Il2CppStructArray<PropGroup>(lastImage + 1);
                bool ok = true;
                for (int n = 0; n <= lastImage; n++) {
                    string groupName = SlotName(n);
                    if (!Enum.TryParse(groupName, out PropGroup g)) { ok = false; break; }
                    groups[n] = g;
                }
                if (!ok) break;
                collection.propGroups = groups;
                collections[c] = collection;
                break;
            }
        } catch (Exception ex) {
            BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] could not shorten the custom picture list for '{name}': {ex.GetType().Name}: {ex.Message}");
        }

        // The blank image has no entry of its own in the game's table. Give it one that points
        // at the sheet's blank top-left cell, so image 0 is drawn from the custom sheet too.
        if (Enum.TryParse("PegTileBlank", out PropGroup blank)) {
            bool hasBlank = false;
            for (int e = 0; e < entries.Length; e++) {
                PegTileDataSet.TileIndexData entry = entries[e];
                if (entry.propGroup != blank) continue;
                entry.textureIndex = sheet; entry.xIndex = 0; entry.yIndex = 0;
                entries[e] = entry;
                hasBlank = true;
                break;
            }
            if (!hasBlank) {
                var longer = new Il2CppStructArray<PegTileDataSet.TileIndexData>(entries.Length + 1);
                for (int e = 0; e < entries.Length; e++) longer[e] = entries[e];
                longer[entries.Length] = new PegTileDataSet.TileIndexData { propGroup = blank, xIndex = 0, yIndex = 0, textureIndex = sheet };
                copy.indexDatas = longer;
            }
        }

        customTablePointers.Add(copy.Pointer);
        lastImages[copy.Pointer] = lastImage;
        if (colour) colourTables.Add(copy.Pointer);
        customTables[key] = copy;
        return copy;
    }

    private void Start() {
        all.Add(this);
        foreach (Flap flap in flaps) flap.Start();
    }

    private void Update() {
        foreach (Flap flap in flaps) flap.Tick();
    }

    // Whether the host can already send this display's pictures (the puzzle deals tiles out once this is true)
    internal bool Ready {
        get {
            if (copyDisplay != null) return true;
            foreach (Flap flap in flaps) if (flap.sync == null || !flap.sync.Ready) return false;
            return true;
        }
    }
    internal bool CopiesAnother { get { return copyDisplay != null; } }

    // Host only. Shows this tile's picture on a flap (0 is the first): its image set, its number and, for Custom, its sheet.
    internal void ShowTile(PuzzlePegTile tile, int flap) {
        if (!PuzzleSDK.IsHost || copyDisplay != null || tile == null || flap < 0 || flap >= flaps.Length) return;
        flaps[flap].ShowTile(tile);
    }

    // Host only. Every flap goes blank (when the puzzle stops).
    internal void ShowBlank() {
        if (!PuzzleSDK.IsHost || copyDisplay != null) return;
        foreach (Flap flap in flaps) flap.ShowBlankFace();
    }

    // Host only. One flap (0 is the first) goes blank: there is no tile left for it. The others keep their picture.
    internal void ShowBlank(int flap) {
        if (!PuzzleSDK.IsHost || copyDisplay != null || flap < 0 || flap >= flaps.Length) return;
        flaps[flap].ShowBlankFace();
    }

    // The display this one finally follows (through other copying displays), or null: nothing to follow, or a loop
    private PuzzleDisplay FollowedSource() {
        var seen = new HashSet<IntPtr> { Pointer };
        PuzzleDisplay cur = copyDisplay;
        for (int hops = 0; cur != null && hops < 8; hops++) {
            if (cur.copyDisplay == null) return cur;
            if (!seen.Add(cur.Pointer)) break;
            cur = cur.copyDisplay;
        }
        if (!followLoopLogged) {
            followLoopLogged = true;
            BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] '{name}': Copy Display leads back to a display already followed (or is too long), so it stays blank.");
        }
        return null;
    }

    private void OnDestroy() { all.Remove(this); }

    // One flap: its own picture, image set, custom sheet and network values.
    // (Plain C#, not part of the injected component, so nothing here is seen by the game.)
    private sealed class Flap {
        private readonly PuzzleDisplay owner;
        private readonly int index;
        internal readonly SplitFlapGlyph glyph;      // null on a fixed frame
        internal readonly PegTileRenderer face;      // the peg tile's picture on a fixed frame
        private float nextReapply;

        internal int image;               // number of the image being shown (or flipped towards); 0 is blank
        internal PuzzleImageSet imageSet; // which of the game's image sets to show
        private int customGrid = 4;       // cells across and down of the custom sheet (4, 5 or 6)
        private Texture2D customSheet;    // for the Custom sets: one square texture cut into a grid: image 0 is the top-left cell, then the images run across and down
        private int imageCount = -1;      // number of images in the set; -1 until counted

        private int appliedImage = -1;    // the last image number actually sent to the game's display (BlankImage: a Custom flap that is blank)
        private bool blank;               // a Custom flap that was cleared: it uses the game's own table, whose blank picture is really blank
        private bool setApplied;          // has appliedSet been set yet
        private PuzzleImageSet appliedSet;
        private PegTileDataSet originalData;   // the game's own artwork table
        private PegTileDataSet customData;     // private copy that points set A at customSheet

        // The host's image and set, sent to every other player (see SyncedValue in Plugin.cs). On other
        // players' PCs the flap shows only what the host shows; their own calls are ignored.
        internal SyncedValue sync, syncSet;
        private bool applyingFromHost;
        private bool mirroring;           // this flap is copying another right now (so SetImage is allowed)

        internal Flap(PuzzleDisplay owner, int index, SplitFlapGlyph glyph, PegTileRenderer face = null) {
            this.owner = owner; this.index = index; this.glyph = glyph; this.face = face;
        }

        // A fixed frame: draw the picture on the stuck-in tile at once
        private void ShowStatic(int number) {
            try {
                ApplyDataSet();
                if (number == BlankImage && IsCustom(imageSet) && Enum.TryParse(BlankGroupNameOf(customData), out PropGroup emptyGroup)) face.SetAndRefresh(emptyGroup);
                else face.SetAndRefresh(PuzzleDisplay.GroupFor(imageSet, number));
            } catch (Exception ex) {
                BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] '{Label}' could not show image {number}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        private string Label { get { return owner.name + (owner.flaps.Length > 1 ? " flap " + (index + 1) : ""); } }

        // Sets the game's image set from the creator's choice. Matched by name, so the game's own numbering does not matter.
        internal void ApplyImageSet(string when) {
            var log = BigPuzzleSDK.Plugin.log;
            setApplied = true;
            appliedSet = imageSet;
            ApplyDataSet();
            if (glyph == null) return;   // a fixed frame has no set of its own: the picture is looked up when it is drawn

            string setName = "PegTileSet" + (IsCustom(imageSet) ? (customSheet != null ? PuzzleImageSet.LargeA : PuzzleImageSet.A) : imageSet);   // a custom set borrows the large set's slots (a sheet-less one shows set A)
            PegTileSet before = glyph.tileSet;
            if (Enum.TryParse(setName, out PegTileSet chosen) && Enum.IsDefined(typeof(PegTileSet), chosen)) {
                glyph.tileSet = chosen;
            } else {
                log.LogWarning($"[PuzzleDisplay] '{Label}': the game has no image set called {setName}, keeping {before}.");
            }
        }

        // Gives the flap and its six faces either the game's artwork table or the custom one
        private void ApplyDataSet() {
            var log = BigPuzzleSDK.Plugin.log;
            try {
                if (glyph == null) {   // a fixed frame: the tile's own artwork table
                    if (face == null) return;
                    if (originalData == null) originalData = face.pegTileDataSet;
                    PegTileDataSet tileWanted = originalData;
                    if (IsCustom(imageSet) && customSheet != null) {
                        if (customData == null) customData = BuildCustomData(originalData, customSheet, owner.name, IsColour(imageSet), true, customGrid);
                        if (customData != null) tileWanted = customData;
                    }
                    if (tileWanted != null && (face.pegTileDataSet == null || face.pegTileDataSet.Pointer != tileWanted.Pointer)) face.pegTileDataSet = tileWanted;
                    return;
                }
                if (originalData == null) originalData = glyph.pegTileDataSet;

                PegTileDataSet wanted = originalData;
                if (IsCustom(imageSet)) {
                    if (customSheet == null) {
                        log.LogWarning($"[PuzzleDisplay] '{Label}' is set to a Custom set but has no customSheet; showing set A.");
                    } else {
                        if (customData == null) customData = BuildCustomData(originalData, customSheet, owner.name, IsColour(imageSet), false, customGrid);
                        if (customData != null) wanted = customData;
                    }
                }
                if (wanted == null || (glyph.pegTileDataSet != null && glyph.pegTileDataSet.Pointer == wanted.Pointer)) return;

                glyph.pegTileDataSet = wanted;
                foreach (PegTileRenderer face in new[] { glyph.upperFlapTop, glyph.upperFlapBottom, glyph.lowerFlapTop, glyph.lowerFlapBottom, glyph.rearFlapTop, glyph.rearFlapBottom }) {
                    if (face == null) continue;
                    face.pegTileDataSet = wanted;
                    face.Refresh();
                }
            } catch (Exception ex) {
                log.LogWarning($"[PuzzleDisplay] '{Label}' could not switch artwork table: {ex.GetType().Name}: {ex.Message}");
            }
        }

        internal void Start() {
            if (sync != null) {
                sync.onChanged = OnHostImage;
                sync.Register();
            }
            if (syncSet != null) {
                syncSet.onChanged = v => { if (Enum.IsDefined(typeof(PuzzleImageSet), v)) { imageSet = (PuzzleImageSet)v; AdoptCustomSheet(image); } };
                syncSet.Register();
            }

            // Again after the display has woken up, in case its own start-up put the set back
            ApplyImageSet("after wake-up");

            CountImages();
            // The starting image, on every PC (later changes come from the host)
            applyingFromHost = true;
            try { SetImage(image); } finally { applyingFromHost = false; }
        }

        // Notices when 'image' or 'imageSet' was changed directly and passes it on
        internal void Tick() {
            SyncImageSet();
            KeepCustomTable();
            // A fixed frame has no flip to finish: draw its picture again now and then, in case the game's own scripts reset the tile
            if (glyph == null && appliedImage >= 0 && Time.time >= nextReapply) { nextReapply = Time.time + 1f; ShowStatic(appliedImage); }

            // A display that copies another follows it on every PC; nothing is sent over the network for it
            if (owner.copyDisplay != null) { Mirror(); return; }

            // Other players: the host's image arrives through OnHostImage; nothing to do here
            if (sync != null && sync.Ready && !SyncedValue.IsHost) return;

            if (image != (blank ? 0 : appliedImage)) SetImage(image);

            // Host: send what is showing
            if (sync != null && sync.Ready && SyncedValue.IsHost && appliedImage >= 0) sync.Push(appliedImage);
            if (syncSet != null && syncSet.Ready && SyncedValue.IsHost) syncSet.Push((int)imageSet);
        }

        // The game's own flap code puts a face back on its normal table when it draws the blank picture (index 0), which showed image 0 of a
        // Custom sheet as blank. Any face of a flap on a custom table that has lost the table is given it back and drawn again.
        private void KeepCustomTable() {
            if (glyph == null || customData == null || !IsCustom(imageSet)) return;
            try {
                foreach (PegTileRenderer f in new[] { glyph.upperFlapTop, glyph.upperFlapBottom, glyph.lowerFlapTop, glyph.lowerFlapBottom, glyph.rearFlapTop, glyph.rearFlapBottom }) {
                    if (f == null || f.pegTileDataSet == null) continue;
                    bool lost = f.pegTileDataSet.Pointer != customData.Pointer;
                    if (lost) f.pegTileDataSet = customData;
                    // The game's blank picture (index 0) is drawn off the sheet; the sheet's cell 0 is wanted instead
                    if (f.propGroup.ToString() == "PegTileBlank") f.SetAndRefresh(GroupFor(imageSet, 0));
                    else if (lost) f.Refresh();
                }
            } catch (Exception) { /* the next tick tries again */ }
        }

        // Counts the images the flap's set has
        private void CountImages() {
            // The game does not check the number, so asking past the last image returns junk.
            // Stop at the first answer that is not a real image.
            int count = 0;
            try {
                for (int i = 0; i < 64; i++) {
                    PropGroup group = glyph != null ? glyph.GetPropGroupByIndex(i) : PuzzleDisplay.GroupFor(imageSet, i);
                    if (group == PropGroup.NoPropGroup || !Enum.IsDefined(typeof(PropGroup), group)) break;
                    count++;
                }
            } catch (Exception) {
                // ran past the last image
            }
            imageCount = count;
            // A custom sheet is a 4 x 4 grid, so images run 0 to 15 (the large set the sheet borrows has more)
            if (IsCustom(imageSet) && customData != null && imageCount > LastImageOf(customData) + 1) imageCount = LastImageOf(customData) + 1;
        }

        // Picks up a change to imageSet made after loading: passes it on to the game's display,
        // recounts the images and redraws the current one.
        private void SyncImageSet() {
            if (setApplied && appliedSet == imageSet) return;
            ApplyImageSet("changed");
            CountImages();
            try {
                if (glyph != null) glyph.SetFlaps(glyph.currentIndex, glyph.currentIndex); // redraw with the new set
                else ShowStatic(Mathf.Max(appliedImage, 0));
            } catch (Exception ex) {
                BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] '{Label}' could not redraw after changing set: {ex.GetType().Name}: {ex.Message}");
            }
        }

        // Flip to the image with this number. Not for creators: the puzzle deals the pictures out (see PuzzlePile).
        internal void SetImage(int number) {
            if (owner.copyDisplay != null && !mirroring) return;   // a copying display only shows what it follows
            if (!applyingFromHost && !mirroring && !PuzzleSDK.IsHost) return;   // other players: the host decides
            SyncImageSet();
            bool wantBlank = number == BlankImage && IsCustom(imageSet);
            if (!wantBlank && (number < 0 || (imageCount > 0 && number >= imageCount))) {
                BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] '{Label}': image {number} does not exist (valid: 0 to {imageCount - 1}).");
                image = Mathf.Max(blank ? 0 : appliedImage, 0); // put the variable back to what is really showing
                return;
            }
            blank = wantBlank;
            image = wantBlank ? 0 : number;
            appliedImage = number;
            try {
                // Blank is the custom set's last picture (BlankIndexOf): the flap flips through the sheet's pictures to it, never through the game's
                if (glyph != null) glyph.SetAimIndex(wantBlank ? BlankIndexOf(customData) : number);
                else ShowStatic(number);
            } catch (Exception ex) {
                BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] '{Label}' could not show image {number}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        // Host only. Clears the flap. A Custom flap is made really blank (its image 0 is the sheet's top-left cell, so SetImage(0) is not blank).
        internal void ShowBlankFace() {
            SetImage(IsCustom(imageSet) ? BlankImage : 0);
        }

        // Host only. Switches to one of the game's own sets and flips to an image of it
        internal void SetSetAndImage(PuzzleImageSet set, int number) {
            if (imageSet != set) {
                imageSet = set;
                setApplied = false;   // SetImage passes the new set on to the game
            }
            SetImage(number);
        }

        // Host only. Shows this tile's picture (its image set, its number and, for Custom, its sheet).
        internal void ShowTile(PuzzlePegTile tile) {
            var set = (PuzzleImageSet)(int)tile.ImageSet;
            if (set != imageSet || (IsCustom(set) && !SameSheet(tile.CustomSheet, tile.Grid))) {
                imageSet = set;
                if (IsCustom(set) && tile.CustomSheet != null) { customSheet = tile.CustomSheet; customGrid = tile.Grid; customData = null; }
                setApplied = false;   // SetImage passes the new set on to the game
            }
            SetImage(tile.Image);
        }

        // Shows what the same flap of the followed display shows, flipping to it the same way (every PC does this itself)
        private void Mirror() {
            PuzzleDisplay source = owner.FollowedSource();
            Flap followed = source != null && index < source.flaps.Length ? source.flaps[index] : null;
            int wantImage = 0;
            if (followed != null) {
                wantImage = followed.blank ? BlankImage : followed.image;
                if (followed.imageSet != imageSet || (IsCustom(followed.imageSet) && !SameSheet(followed.customSheet, followed.customGrid))) {
                    imageSet = followed.imageSet;
                    if (IsCustom(imageSet) && followed.customSheet != null) { customSheet = followed.customSheet; customGrid = followed.customGrid; customData = null; }
                    setApplied = false;
                }
            }
            if (wantImage == appliedImage && setApplied) return;
            mirroring = true;
            try { SetImage(wantImage); } finally { mirroring = false; }
        }

        private bool SameSheet(Texture2D sheet, int grid) {
            return sheet == null || (customSheet != null && sheet.Pointer == customSheet.Pointer && grid == customGrid);
        }

        // Other players: a Custom picture uses the sheet of the puzzle's tile that shows it
        private void AdoptCustomSheet(int img) {
            if (!IsCustom(imageSet)) return;
            int myRoot = owner.transform.root.GetInstanceID();
            foreach (PuzzlePegTile tile in PuzzlePegTile.all) {
                if (tile == null || tile.transform.root.GetInstanceID() != myRoot) continue;
                if (!IsCustom((PuzzleImageSet)(int)tile.ImageSet) || tile.Image != img || tile.CustomSheet == null) continue;
                if (SameSheet(tile.CustomSheet, tile.Grid)) return;
                customSheet = tile.CustomSheet;
                customGrid = tile.Grid;
                customData = null;
                setApplied = false;
                return;
            }
        }

        // Other players: the host showed a new image
        private void OnHostImage(int value) {
            AdoptCustomSheet(value);
            if (appliedImage == value) return;
            applyingFromHost = true;
            try { SetImage(value); } finally { applyingFromHost = false; }
        }
    }
}

// A face keeps the tile shader whatever its table says: Refresh makes the face's own copy of the tile material and only copies the table's
// material values onto it, so a colour table's Better Lit/Lit never reaches the face by itself. After every Refresh of a face that uses a
// colour table, this puts Better Lit/Lit on the face's material and sets the picture's cell as the sheet's scale and offset (the tile shader
// picks a cell with two vectors the game sets, _tiling and _offset; Better Lit/Lit has no such vectors). A face that goes back to a normal
// table gets the tile shader back.
[HarmonyLib.HarmonyPatch(typeof(PegTileRenderer), nameof(PegTileRenderer.Refresh))]
internal static class PegTileColourPatch {
    private static Shader lit;

    private static void Postfix(PegTileRenderer __instance) {
        if (PuzzleDisplay.customTablePointers.Count == 0) return;   // no custom sheet was ever made: nothing to do
        try {
            PegTileDataSet data = __instance.pegTileDataSet;
            if (data == null) return;
            Renderer renderer = __instance.targetRenderer;
            if (renderer == null) return;
            var materials = renderer.sharedMaterials;
            int sub = __instance.targetSubmesh;
            if (sub < 0 || sub >= materials.Length) return;
            Material material = materials[sub];
            if (material == null) return;
            if (lit == null) lit = Shader.Find("Better Lit/Lit");
            if (lit == null) return;

            if (!PuzzleDisplay.colourTables.Contains(data.Pointer)) {
                // A normal table: if this face was a colour one before, give it the tile shader back
                if (material.shader != null && material.shader.Pointer == lit.Pointer && data.materialPerTextureIndex.Length > 0 && data.materialPerTextureIndex[0] != null)
                    material.shader = data.materialPerTextureIndex[0].shader;
                return;
            }

            if (material.shader == null || material.shader.Pointer != lit.Pointer) material.shader = lit;
            // A hidden face (Invisible Ink View with the telescope off) shows the table's empty cell, which is the face's own colour
            if (__instance.hidden && data.materialPerTextureIndex.Length > 0) {
                Material emptyMaterial = data.materialPerTextureIndex[data.materialPerTextureIndex.Length - 1];
                Texture emptyTexture = emptyMaterial != null ? emptyMaterial.GetTexture("_AlbedoMap") : null;
                if (emptyTexture != null) {
                    material.SetTexture("_AlbedoMap", emptyTexture);
                    material.SetTextureScale("_AlbedoMap", Vector2.one);
                    material.SetTextureOffset("_AlbedoMap", Vector2.zero);
                    return;
                }
            }
            Vector2 position = data.GetPosition(__instance.propGroup, out Vector2 tiling, out int textureIndex);
            Material source = textureIndex >= 0 && textureIndex < data.materialPerTextureIndex.Length ? data.materialPerTextureIndex[textureIndex] : null;
            if (source != null) material.SetTexture("_AlbedoMap", source.GetTexture("_AlbedoMap"));   // (every time: a hidden face had the empty cell)
            // The game's tiling is the number of cells across; the new shader's scale is the size of one cell
            material.SetTextureScale("_AlbedoMap", new Vector2(tiling.x >= 1f ? 1f / tiling.x : tiling.x, tiling.y >= 1f ? 1f / tiling.y : tiling.y));
            material.SetTextureOffset("_AlbedoMap", position);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0f);
        } catch (Exception ex) {
            BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleDisplay] could not set a colour sheet's cell: {ex.GetType().Name}: {ex.Message}");
        }
    }
}

} // namespace BigPuzzleSDK
