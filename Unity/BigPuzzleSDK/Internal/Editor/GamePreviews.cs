// BigPuzzleSDK: shows the real game model on each SDK component in the editor (button, door,
// lights, ...), placed exactly where the mod will put its copy in the game.
//
// The previews are hidden, never-saved objects (HideFlags.HideAndDontSave) that are NOT children
// of the puzzle: they just follow their component around. They use in-memory meshes, so they
// can never end up in a scene, prefab or .puzzlepack. The exporter also removes them before
// building, as a second safety net.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace BigPuzzleSDK.GameAssets {

[InitializeOnLoad]
public static class GamePreviews {
    internal const string Prefix = "__BigWalkPreview";
    private const double Interval = 0.3;

    // SDK components that copy a vanilla object (PuzzleLight picks its template by its 'type')
    private static readonly HashSet<string> Components = new HashSet<string> {
        "PuzzleButton", "PuzzleSwitch", "PuzzleBox", "PuzzleDoor", "PuzzleGourdPlinth", "PuzzleGourdVice", "PuzzleMapMarker",
        "PuzzleLiveSignal", "PuzzlePegBoard", "PuzzlePegCase", "PuzzlePegTile", "PuzzleStartSwitch", "PuzzleValidator",
        "PuzzleDisplay", "PuzzlePokeButton", "PuzzleProgressBar", "PuzzleSimPressSwitch", "PuzzleLight", "PuzzleTimer", "PuzzleConfetti",
        "PuzzleGlass", "PuzzlePillow", "PuzzleSkipBoard", "PuzzleTelescope", "PuzzleMine", "PuzzleCounter",
        // Batch scan (low-priority components)
        "PuzzleVanillaItem", "PuzzleCountInput", "PuzzleCountValidator", "PuzzleIntercom", "PuzzleIntercomSpeaker", "PuzzleListeningChair", "PuzzleMirror", "PuzzleRadioDock", "PuzzleCueCardPrinter", "PuzzleDirectionalMic",
        "PuzzleSoundPeg", "PuzzleSoundPegAnswer", "PuzzleNoItemsGate", "PuzzleCirclePeg",
        "PuzzleCirclePegBoard", "PuzzleTimerSpawner", "PuzzleTimerGoal", "PuzzleGourdParcelGoal",
        "PuzzleFireworkLauncher", "PuzzleButtonNHold", "PuzzleHook", "PuzzleSign", "PuzzleKeyDispenser", "PuzzleKeyCutter", "PuzzleKeyGoal", "PuzzlePlayerPicker", "PuzzleVanillaObject", "PuzzleRadioStation", "PuzzlePaintSwatch",
    };

    // One preview: a hidden, unparented object that follows its SDK component around
    private sealed class Preview {
        public GameObject root; public string key; public Vector3 worldScale; public bool followsScale; public Renderer placeholder;
        public Quaternion turn = Quaternion.identity;   // how the game turns this template before the creator's rotation (the confetti is flipped to pour down)
        // PuzzleGlass: one glass copy per renderer, each following its own object (null for the others)
        public List<(Transform copy, Transform target)> followers;
        public List<Renderer> hidden;
        public List<UnityEngine.Object> made;   // meshes and materials made for this preview only
    }

    // Components whose copy follows the creator's scale; all others keep the game's own size
    internal static readonly HashSet<string> Scalable = new HashSet<string> { "PuzzleTimer", "PuzzleProgressBar", "PuzzleGlass", "PuzzleMirror", "PuzzleVanillaObject" };
    private static readonly Dictionary<MonoBehaviour, Preview> previews = new Dictionary<MonoBehaviour, Preview>();

    private static double nextTick;
    private static Material vertexColor, glass, screen, plain, redTint, cannonball;
    private static bool cannonballHasSkin;
    private static bool warnedShader;

    // Previews are always on once the game models are imported
    public static bool Enabled => true;

    static GamePreviews() {
        EditorApplication.update += Tick;
        SceneView.beforeSceneGui += _ => Follow();
        AssemblyReloadEvents.beforeAssemblyReload += RemoveAll;
        EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.ExitingEditMode) RemoveAll(); };
        EditorApplication.quitting += RemoveAll;
        EditorSceneManager.sceneClosing += (scene, removing) => RemoveAll();
        PrefabStage.prefabStageClosing += _ => RemoveAll();
        BigWalkGameModels.Changed += () => {   // rebuilt with the new meshes and sheets on the next tick
            RemoveAll();
            foreach (Material m in tileMaterials.Values) if (m != null) UnityEngine.Object.DestroyImmediate(m);
            tileMaterials.Clear();
            foreach (Material m in tintMaterials.Values) if (m != null) UnityEngine.Object.DestroyImmediate(m);
            tintMaterials.Clear();
            foreach (Material m in corpseMaterials.Values) if (m != null) UnityEngine.Object.DestroyImmediate(m);
            corpseMaterials.Clear();
            PreviewSkins.Clear();
            pickMeshes.Clear();
        };
        Selection.selectionChanged += RedirectSelection;
        Selection.selectionChanged += () => nextTick = 0;   // the player on a wear pivot shows at once
        SceneView.duringSceneGui += HandleClicks;
    }

    // ---- Keeping previews up to date ----
    private static void Tick() {
        Follow();
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
            foreach (MonoBehaviour c in previews.Keys) KeepUnscaled(c);   // every frame, so a scale drag snaps straight back
        if (EditorApplication.timeSinceStartup < nextTick) return;
        nextTick = EditorApplication.timeSinceStartup + Interval;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (MonoBehaviour c in SdkComponents()) KeepUnscaled(c);   // also when previews are off
        if (!Enabled) { if (previews.Count > 0) RemoveAll(); return; }   // (PuzzleGlass needs no game models; the others check in Refresh)

        var seen = new HashSet<MonoBehaviour>();
        foreach (MonoBehaviour c in SdkComponents()) {
            seen.Add(c);
            try { Refresh(c); }
            catch (Exception ex) { Debug.LogWarning($"[PuzzleSDK] Preview for '{c.name}' failed: {ex.Message}"); }
        }
        // Components that were deleted, disabled or unloaded
        var gone = new List<MonoBehaviour>();
        foreach (var kv in previews) if (kv.Key == null || !seen.Contains(kv.Key)) gone.Add(kv.Key);
        foreach (MonoBehaviour c in gone) Remove(c);
        RefreshWearer();
    }

    // ---- The player on a Custom Item's Wear Pivot while that pivot is selected ----
    // Where the pivot goes on the corpse's template, by Worn On (measured in game)
    internal static readonly Vector3[] WearSpots = { Vector3.zero, new Vector3(0f, 0.584f, 0f), new Vector3(0f, 0.321f, -0.128f), new Vector3(0f, -0.036f, 0f) };
    private static GameObject wearer;
    private static Transform wearerAt;
    private static Vector3 wearerSpot;

    private static void RefreshWearer() {
        Transform at = BigWalkGameModels.Ready ? Selection.activeTransform : null;
        if (at != null && !IsWearPivot(at, out wearerSpot)) at = null;
        if (at != null && at == wearerAt && wearer != null) { FollowWearer(); return; }
        if (wearer != null) { UnityEngine.Object.DestroyImmediate(wearer); SceneView.RepaintAll(); }
        wearerAt = at;
        wearer = at != null ? MakePlayer(at.gameObject, " wearer") : null;
        if (wearer == null) return;
        FollowWearer();
        SceneView.RepaintAll();
    }

    // A player standing in this object's scene (null until the game models are imported)
    internal static GameObject MakePlayer(GameObject near, string name) => MakeModel("PuzzleVanillaItem Corpse", near, name);

    internal static GameObject MakeModel(string model, GameObject near, string name) {
        Template template = BigWalkGameModels.Ready ? PreviewTable.Find(model) : null;
        if (template == null) return null;
        var root = new GameObject(Prefix + name) { hideFlags = HideFlags.HideAndDontSave };
        SceneManager.MoveGameObjectToScene(root, near.scene);
        foreach (Part part in template.parts) {
            Mesh mesh = BigWalkGameModels.Get(part.mesh, part.vertices);
            if (mesh == null) continue;
            GameObject go = MakePart(root.transform, part, near.layer);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mats = new Material[mesh.subMeshCount];
            for (int i = 0; i < mats.Length; i++) {
                Kind kind = i < part.kinds.Length ? part.kinds[i] : Kind.VertexColor;
                mats[i] = kind == Kind.CorpseHead ? CorpseMaterial(CorpseOwn[0]) : kind == Kind.CorpseTorso ? CorpseMaterial(CorpseOwn[1]) : kind == Kind.CorpseLegs ? CorpseMaterial(CorpseOwn[2])
                    : kind == Kind.Tinted ? TintMaterial(new Color(1f, 0.78f, 0.1f)) : MaterialFor(kind);
            }
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
        }
        return root;
    }

    private static void FollowWearer() {
        if (wearer != null && wearerAt != null)
            wearer.transform.SetPositionAndRotation(wearerAt.position - wearerAt.rotation * wearerSpot, wearerAt.rotation);
    }

    private static bool IsWearPivot(Transform at, out Vector3 spot) {
        spot = Vector3.zero;
        foreach (PuzzleItem item in at.root.GetComponentsInChildren<PuzzleItem>(true)) {
            var so = new SerializedObject(item);
            int on = so.FindProperty("wornOn").enumValueIndex;
            if (on > 0 && so.FindProperty("wearPivot").objectReferenceValue == at) { spot = WearSpots[on]; return true; }
        }
        return false;
    }

    // Most components always use the game's own size in-game, so their object's scale is kept
    // at 1,1,1 to avoid a placeholder that looks bigger or smaller than what players will see.
    // Only the timer, the progress bar, the glass and the mirror can be scaled.
    private static readonly HashSet<int> toldAboutScale = new HashSet<int>();

    private static void KeepUnscaled(MonoBehaviour c) {
        if (c == null || Scalable.Contains(c.GetType().Name)) return;
        Transform t = c.transform;
        if (t.localScale == Vector3.one) return;
        t.localScale = Vector3.one;
        EditorUtility.SetDirty(t);
        if (toldAboutScale.Add(c.GetInstanceID()))
            Debug.Log($"[PuzzleSDK] '{c.name}': {c.GetType().Name} always uses the game's own size, so its scale stays at 1,1,1. " +
                      "(Only PuzzleTimer, PuzzleProgressBar, PuzzleGlass and PuzzleMirror can be scaled; the Puzzle Sign has a Size field.)", c);
    }

    // Moves every preview to where its component is now
    private static void Follow() {
        FollowWearer();
        foreach (var kv in previews) {
            MonoBehaviour c = kv.Key;
            Preview p = kv.Value;
            if (c == null || p.root == null) continue;
            if (p.followers != null) {
                foreach (var f in p.followers) {
                    if (f.copy == null || f.target == null) continue;
                    f.copy.SetPositionAndRotation(f.target.position, f.target.rotation);
                    f.copy.localScale = f.target.lossyScale;
                }
                continue;
            }
            Transform t = c.transform;
            p.root.transform.SetPositionAndRotation(t.position, t.rotation * p.turn);
            p.root.transform.localScale = p.followsScale ? Vector3.Scale(p.worldScale, t.lossyScale) : p.worldScale;
        }
    }

    private static IEnumerable<MonoBehaviour> SdkComponents() {
        var stage = PrefabStageUtility.GetCurrentPrefabStage();
        if (stage != null) {
            // In prefab mode only the prefab being edited is shown
            if (stage.prefabContentsRoot != null)
                foreach (MonoBehaviour c in stage.prefabContentsRoot.GetComponentsInChildren<MonoBehaviour>(false))
                    if (IsSdkComponent(c)) yield return c;
            yield break;
        }
        foreach (MonoBehaviour c in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (IsSdkComponent(c) && c.isActiveAndEnabled) yield return c;
    }

    internal static bool IsSdkComponent(MonoBehaviour c) {
        if (c == null) return false;
        Type t = c.GetType();
        return t.Namespace == "BigPuzzleSDK" && Components.Contains(t.Name);
    }

    // A PuzzleHider on the object or above it that hides it in 4-player lobbies (the editor shows
    // the 4-player layout)
    private static bool HiddenByHider(Component c) {
        for (Transform t = c.transform; t != null; t = t.parent)
            foreach (MonoBehaviour mb in t.GetComponents<MonoBehaviour>())
                if (mb != null && mb.GetType().Name == "PuzzleHider") {
                    SerializedProperty show4 = new SerializedObject(mb).FindProperty("show4");
                    if (show4 != null && !show4.boolValue) return true;
                }
        return false;
    }

    // Which vanilla template a component copies
    internal static string LabelFor(MonoBehaviour c) {
        string type = c.GetType().Name;
        if (type == "PuzzleHook") {   // Hook Type: the wall hook, the backpack hanger, or nothing (Invisible has no template)
            SerializedProperty ht = new SerializedObject(c).FindProperty("hookType");
            int hi = ht != null && ht.propertyType == SerializedPropertyType.Enum ? ht.enumValueIndex : 0;
            return hi == 1 ? "PuzzleHook PackHanger" : hi == 2 ? "PuzzleHook Invisible" : "PuzzleHook WallHook";
        }
        if (type == "PuzzleGourdParcelGoal") {   // Win On Insert off: no lock opener
            SerializedProperty wi = new SerializedObject(c).FindProperty("winOnInsert");
            return wi != null && wi.propertyType == SerializedPropertyType.Boolean && !wi.boolValue ? "PuzzleGourdParcelGoal NoLockOpener" : type;
        }
        if (type == "PuzzleButton") {   // Style: the push button, or the train's brake lever
            SerializedProperty st = new SerializedObject(c).FindProperty("style");
            return st != null && st.propertyType == SerializedPropertyType.Enum && st.enumValueIndex == 1 ? "PuzzleButton BrakeLever" : type;
        }
        if (type == "PuzzleSwitch") {   // Style: the light switch, or the train's
            SerializedProperty st = new SerializedObject(c).FindProperty("style");
            return st != null && st.enumValueIndex == 1 ? "PuzzleSwitch Train" : type;
        }
        if (type == "PuzzleRadioDock") {   // Show Cable
            SerializedProperty cable = new SerializedObject(c).FindProperty("showCable");
            return cable != null && !cable.boolValue ? "PuzzleRadioDock NoCable" : type;
        }
        if (type == "PuzzleBox") {   // Box Type: the glass box, or the camouflaged one
            SerializedProperty bt = new SerializedObject(c).FindProperty("boxType");
            return bt != null && bt.propertyType == SerializedPropertyType.Enum && bt.enumValueIndex == 1 ? "PuzzleBox Camo" : type;
        }
        if (type == "PuzzleGourdPlinth") {   // Size: the single plinth, or the 4, 5 or 6 slot tower
            SerializedProperty gs = new SerializedObject(c).FindProperty("size");
            int gi = gs != null && gs.propertyType == SerializedPropertyType.Enum ? gs.enumValueIndex : 0;
            return gi == 1 ? "PuzzleGourdPlinth Four" : gi == 2 ? "PuzzleGourdPlinth Five" : gi == 3 ? "PuzzleGourdPlinth Six" : type;
        }
        if (type == "PuzzlePaintSwatch") {   // Tile: Plain has no model (the gizmo box shows); the Cracked ones are the game's own tiles
            SerializedProperty tp = new SerializedObject(c).FindProperty("tile");
            int ti = tp != null && tp.propertyType == SerializedPropertyType.Enum ? tp.enumValueIndex : 0;
            return ti > 0 ? "PuzzlePaintSwatch Tile" + (ti - 1) : type;
        }
        if (type == "PuzzleVanillaObject") {   // the object is chosen by the prefab
            SerializedProperty kind = new SerializedObject(c).FindProperty("objectKind");
            string objectName = kind != null ? kind.stringValue : "";
            if (objectName == "PegtileRack" || objectName == "PegtileRack_semiwide" || objectName == "PegtileRack_wide") {   // a rack's model follows its Peg Rack's Size
                Component rack = c.GetComponent("PuzzlePegRack");
                SerializedProperty rackSize = rack != null ? new SerializedObject(rack).FindProperty("size") : null;
                if (rackSize != null && rackSize.propertyType == SerializedPropertyType.Enum)
                    objectName = rackSize.enumValueIndex == 2 ? "PegtileRack_wide" : rackSize.enumValueIndex == 1 ? "PegtileRack_semiwide" : "PegtileRack";
            }
            return "PuzzleVanillaObject " + objectName;
        }
        if (type == "PuzzleKeyDispenser") {   // Holder Type (Big / Small / Screw) and Key Type (Normal / Big)
            var keySo = new SerializedObject(c);
            SerializedProperty holder = keySo.FindProperty("holderType");
            SerializedProperty keyType = keySo.FindProperty("keyType");
            int hIndex = holder != null && holder.propertyType == SerializedPropertyType.Enum ? holder.enumValueIndex : 0;
            bool isBig = keyType != null && keyType.propertyType == SerializedPropertyType.Enum && keyType.enumValueIndex == 1;
            return type + (hIndex == 1 ? " Small" : hIndex == 2 ? " Screw" : "") + (isBig ? " Big" : "");
        }
        if (type == "PuzzleKeyGoal") {   // a big key's plinth: the ending gate's, or the wall one (Goal Type)
            var goalSo = new SerializedObject(c);
            SerializedProperty goalKey = goalSo.FindProperty("keyType");
            SerializedProperty goalKind = goalSo.FindProperty("goalType");
            bool bigGoal = goalKey != null && goalKey.propertyType == SerializedPropertyType.Enum && goalKey.enumValueIndex == 1;
            bool wall = goalKind != null && goalKind.propertyType == SerializedPropertyType.Enum && goalKind.enumValueIndex == 1;
            return bigGoal ? (wall ? "PuzzleKeyGoal Big Wall" : "PuzzleKeyGoal Big") : type;
        }
        if (type == "PuzzleTelescope") {   // the plain telescope when Invisible Ink View is off
            SerializedProperty lv = new SerializedObject(c).FindProperty("invisibleInkView");
            return lv != null && !lv.boolValue ? "PuzzleTelescope Normal" : type;
        }
        if (type == "PuzzleButtonNHold") {   // 2, 3 or 4 dots: the buttons in its group (same puzzle, same Group)
            string g = new SerializedObject(c).FindProperty("group")?.stringValue ?? "";
            Component root = c.GetComponentInParent(c.GetType().Assembly.GetType("BigPuzzleSDK.PuzzleSDK"), true);
            int count = 0;
            if (root != null)
                foreach (Component other in root.GetComponentsInChildren(c.GetType(), false))   // switched-off ones don't count
                    if (!HiddenByHider(other) && (new SerializedObject(other).FindProperty("group")?.stringValue ?? "") == g) count++;
            return "PuzzleButtonNHold " + (count >= 4 ? 4 : count == 3 ? 3 : 2);
        }
        if (type == "PuzzlePegBoard") {   // Size and Start Marker pick the board model
            var boardSo = new SerializedObject(c);
            SerializedProperty size = boardSo.FindProperty("size");
            SerializedProperty marker = boardSo.FindProperty("startMarker");
            string[] sizes = { "1", "2", "3", "4", "5", "6", "12", "Hoister" };
            int sizeIndex = size != null && size.propertyType == SerializedPropertyType.Enum ? size.enumValueIndex : 4;
            return "PuzzlePegBoard " + sizes[Mathf.Clamp(sizeIndex, 0, sizes.Length - 1)] + (sizeIndex != 7 && marker != null && marker.boolValue ? " Marker" : "");   // the hoister has no marker
        }
        if (type == "PuzzleNoItemsGate") {   // the blindfold catwalk's gate when Blind Mask is on
            SerializedProperty bm = new SerializedObject(c).FindProperty("blindMask");
            return bm != null && bm.boolValue ? "PuzzleNoItemsGate BlindMask" : type;
        }
        if (type == "PuzzleVanillaItem") {   // Item: which of the game's items
            SerializedProperty it = new SerializedObject(c).FindProperty("itemType");
            string itemName = it != null && it.propertyType == SerializedPropertyType.Enum && it.enumValueIndex >= 0 && it.enumValueIndex < it.enumNames.Length ? it.enumNames[it.enumValueIndex] : "Blindfold";
            if (itemName == "CowbellBig") itemName = "Cowbell";   // (the big cowbell's template is just "Cowbell")
            if (itemName == "Buoy" || itemName == "BuoyRed") {   // the buoy light on its pedestal (Include Base off: the buoy alone)
                SerializedProperty bas = new SerializedObject(c).FindProperty("includeBase");
                return (itemName == "BuoyRed" ? "PuzzleBuoyLight Red" : "PuzzleBuoyLight") + (bas != null && !bas.boolValue ? " NoBase" : "");
            }
            return "PuzzleVanillaItem " + itemName;
        }
        if (type == "PuzzleFireworkLauncher") {   // Launcher Type: the flare gun or the straight-up firework launcher
            SerializedProperty lt = new SerializedObject(c).FindProperty("launcherType");
            return lt != null && lt.propertyType == SerializedPropertyType.Enum && lt.enumValueIndex == 1 ? "PuzzleFireworkLauncher Firework" : type;
        }
        if (type == "PuzzleTimerSpawner") {   // Style: Obby dispenser or Cannon
            SerializedProperty st = new SerializedObject(c).FindProperty("style");
            return st != null && st.propertyType == SerializedPropertyType.Enum && st.enumValueIndex == 1 ? "PuzzleTimerSpawner Cannon" : type;
        }
        if (type == "PuzzleDoor") {   // Soundproof: the game's own soundproof door look
            SerializedProperty sp = new SerializedObject(c).FindProperty("soundproof");
            return sp != null && sp.propertyType == SerializedPropertyType.Boolean && sp.boolValue ? "PuzzleDoor Soundproof" : type;
        }
        if (type == "PuzzleDisplay") {   // Size: 1, 2, 3 or 5 flaps
            SerializedProperty sz = new SerializedObject(c).FindProperty("size");
            string[] frames = { "PuzzleDisplay", "PuzzleDisplay Two", "PuzzleDisplay Three", "PuzzleDisplay Five", "PuzzleDisplay StaticOne", "PuzzleDisplay StaticFour", "PuzzleDisplay StaticFive" };
            string frame = sz != null && sz.propertyType == SerializedPropertyType.Enum && sz.enumValueIndex > 0 && sz.enumValueIndex < frames.Length ? frames[sz.enumValueIndex] : type;
            SerializedProperty marker = new SerializedObject(c).FindProperty("startMarker");
            return frame.Contains("Static") && marker != null && marker.boolValue ? frame + " Marker" : frame;
        }
        if (type == "PuzzleProgressBar") {   // Style: Straight or Spiral
            SerializedProperty st = new SerializedObject(c).FindProperty("style");
            return st != null && st.propertyType == SerializedPropertyType.Enum && st.enumValueIndex == 1 ? "PuzzleProgressBar Spiral" : type;
        }
        if (type != "PuzzleLight") return type;
        var so = new SerializedObject(c);
        SerializedProperty p = so.FindProperty("type");
        if (p == null || p.propertyType != SerializedPropertyType.Enum) return "PuzzleLight TableRed";
        int i = p.enumValueIndex;
        return "PuzzleLight " + (i >= 0 && i < p.enumNames.Length ? p.enumNames[i] : "TableRed");
    }

    private static void Refresh(MonoBehaviour c) {
        if (c is PuzzleGlass glass) { RefreshGlass(glass); return; }
        if (c is PuzzleMirror mirror) { RefreshMirror(mirror); return; }
        if (!BigWalkGameModels.Ready) { Remove(c); return; }
        string label = LabelFor(c);
        string key = label;
        TileImage tileImage = null;
        if (c.GetType().Name == "PuzzlePegTile") {
            tileImage = TileImageOf(c);
            key += "|" + tileImage.Key;
        }
        Color tint = Color.white;
        if (c.GetType().Name == "PuzzleSign") key += "|" + SignSize(c);   // Size is the board's: rebuilt when it changes
        if (c.GetType().Name == "PuzzleVanillaItem" && (label.EndsWith("PermoSign") || label.EndsWith("SpareSign"))) key += "|" + DefaultText(c);
        if (c.GetType().Name == "PuzzleVanillaItem") {   // Kettle and Walkie Talkie: the chosen colour
            tint = ItemTint(c, label);
            key += "|" + ColorUtility.ToHtmlStringRGB(tint);
            if (label.EndsWith("CannonBall") && BigWalkGameModels.GetTexture("Cannonball_BaseColor") != null) key += "|skin";   // rebuilt once the skin has loaded
        }
        if (c.GetType().Name == "PuzzleVanillaItem" && label.EndsWith("GourdParcel")) {   // the gourd inside: the puzzle's Gourd Color (PuzzleSDK)
            tint = PuzzleGourdColor(c);
            key += "|" + ColorUtility.ToHtmlStringRGB(tint);
        }
        if (c.GetType().Name == "PuzzleCirclePeg") {   // the face: the chosen Color (white = the game's own red)
            Color chosen = new SerializedObject(c).FindProperty("color").colorValue;
            tint = new Color(chosen.r, chosen.g, chosen.b, 1f);
            key += "|" + ColorUtility.ToHtmlStringRGB(tint);
        }
        if (c.GetType().Name == "PuzzleMapMarker") {   // the gourd: the puzzle's Gourd Color (PuzzleSDK)
            tint = PuzzleGourdColor(c);
            key += "|" + ColorUtility.ToHtmlStringRGB(tint);
        }
        if (label == "PuzzleButton BrakeLever") {   // the stand and the handle
            Color chosen = new SerializedObject(c).FindProperty("standColor").colorValue;
            tint = new Color(chosen.r, chosen.g, chosen.b, 1f);
            key += "|" + ColorUtility.ToHtmlStringRGB(tint);
            Color handle = new SerializedObject(c).FindProperty("handleColor").colorValue;
            keyTint = new Color(handle.r, handle.g, handle.b, 1f);
            key += "|" + ColorUtility.ToHtmlStringRGB(keyTint);
        }
        if (label == "PuzzleButton" || label == "PuzzleSwitch Train") {   // the button or switch itself
            Color chosen = new SerializedObject(c).FindProperty(label == "PuzzleButton" ? "buttonColor" : "trainColor").colorValue;
            tint = new Color(chosen.r, chosen.g, chosen.b, 1f);
            key += "|" + ColorUtility.ToHtmlStringRGB(tint);
        }
        if (c.GetType().Name == "PuzzleCounter") {   // the case and pole: the chosen Color
            SerializedProperty cc = new SerializedObject(c).FindProperty("color");
            tint = cc != null && cc.propertyType == SerializedPropertyType.Color ? new Color(cc.colorValue.r, cc.colorValue.g, cc.colorValue.b, 1f) : CounterOwn;
            SerializedProperty sc = new SerializedObject(c).FindProperty("stripeColor");
            counterStripe = sc != null && sc.propertyType == SerializedPropertyType.Color ? new Color(sc.colorValue.r, sc.colorValue.g, sc.colorValue.b, 1f) : CounterBandOwn;
            key += "|" + ColorUtility.ToHtmlStringRGB(tint) + "|" + ColorUtility.ToHtmlStringRGB(counterStripe);
        }
        if (c.GetType().Name == "PuzzleFireworkLauncher" && label.EndsWith("Firework")) {   // the launcher's body: the chosen Color (white = the game's own red)
            SerializedProperty lc = new SerializedObject(c).FindProperty("color");
            Color chosen = lc != null && lc.propertyType == SerializedPropertyType.Color ? lc.colorValue : Color.white;
            bool own = Mathf.Abs(chosen.r - 1f) < 0.002f && Mathf.Abs(chosen.g - 1f) < 0.002f && Mathf.Abs(chosen.b - 1f) < 0.002f;
            tint = own ? LauncherOwn : new Color(chosen.r, chosen.g, chosen.b, 1f);
            key += "|" + ColorUtility.ToHtmlStringRGB(tint);
        }
        if (c.GetType().Name == "PuzzleKeyDispenser" || c.GetType().Name == "PuzzleKeyCutter") {   // the stone's and the cutter's base colour
            SerializedProperty bc = new SerializedObject(c).FindProperty("baseColor");
            tint = bc != null && bc.propertyType == SerializedPropertyType.Color ? new Color(bc.colorValue.r, bc.colorValue.g, bc.colorValue.b, 1f) : KeyBaseOwn;
            key += "|" + ColorUtility.ToHtmlStringRGB(tint);
            SerializedProperty kc = new SerializedObject(c).FindProperty("keyColor");   // the Big key's colour
            keyTint = kc != null && kc.propertyType == SerializedPropertyType.Color ? new Color(kc.colorValue.r, kc.colorValue.g, kc.colorValue.b, 1f) : Color.white;
            key += "|" + ColorUtility.ToHtmlStringRGB(keyTint);
        }
        if (c.GetType().Name == "PuzzleRadioStation") {   // the case's wood and the microphone: the chosen colour (the game's brown = the game's own look)
            SerializedProperty rc = new SerializedObject(c).FindProperty("color");
            Color chosen = rc != null && rc.propertyType == SerializedPropertyType.Color ? rc.colorValue : RadioOwn;
            bool own = Mathf.Abs(chosen.r - RadioOwn.r) < 0.004f && Mathf.Abs(chosen.g - RadioOwn.g) < 0.004f && Mathf.Abs(chosen.b - RadioOwn.b) < 0.004f;
            tint = own ? Color.white : new Color(chosen.r, chosen.g, chosen.b, 1f);
            keyTint = tint;
            key += "|" + ColorUtility.ToHtmlStringRGB(tint);
        }
        if (c.GetType().Name == "PuzzleGourdPlinth") {   // the tower's concrete: the chosen Base Color (white = the game's own)
            SerializedProperty gc = new SerializedObject(c).FindProperty("baseColor");
            tint = gc != null && gc.propertyType == SerializedPropertyType.Color ? new Color(gc.colorValue.r, gc.colorValue.g, gc.colorValue.b, 1f) : Color.white;
            key += "|" + ColorUtility.ToHtmlStringRGB(tint);
        }
        if (c.GetType().Name == "PuzzlePaintSwatch") {   // the tile is the swatch's own colour
            SerializedProperty sc = new SerializedObject(c).FindProperty("color");
            tint = sc != null && sc.propertyType == SerializedPropertyType.Color ? new Color(sc.colorValue.r, sc.colorValue.g, sc.colorValue.b, 1f) : Color.white;
            key += "|" + ColorUtility.ToHtmlStringRGB(tint);
        }
        if (c.GetType().Name == "PuzzleVanillaItem" && label.EndsWith("Corpse")) {   // head, body and legs: the chosen colours (white = the game's own)
            var so = new SerializedObject(c);
            for (int i = 0; i < 3; i++) {
                SerializedProperty cp = so.FindProperty(CorpseFields[i]);
                Color chosen = cp != null && cp.propertyType == SerializedPropertyType.Color ? cp.colorValue : Color.white;
                bool own = Mathf.Abs(chosen.r - 1f) < 0.002f && Mathf.Abs(chosen.g - 1f) < 0.002f && Mathf.Abs(chosen.b - 1f) < 0.002f;
                corpseColors[i] = own ? CorpseOwn[i] : new Color(chosen.r, chosen.g, chosen.b, 1f);
                key += "|" + ColorUtility.ToHtmlStringRGB(corpseColors[i]);
            }
        }
        if (c.GetType().Name == "PuzzleVanillaObject") {   // the creator's own materials (the Mesh Renderer's slots)
            Renderer own = c.GetComponent<Renderer>();
            if (own != null) { Material[] ms = own.sharedMaterials; for (int i = 0; i < ms.Length; i++) key += "|" + (ms[i] != null ? ms[i].GetInstanceID() : 0); }
        }
        if (previews.TryGetValue(c, out Preview existing)) {
            if (existing.key == key && existing.root != null) return;
            Remove(c);
        }
        Template template = PreviewTable.Find(label);
        if (template == null || template.parts.Length == 0) return;   // nothing to show: the placeholder stays
        Build(c, template, key, tileImage, tint);
    }

    // The red tower's stone and cutters (the Concrete shader's _RColor)
    // The game's own colours: the Counter's blue and the firework launcher's red (its Color left white)
    internal static readonly Color CounterOwn = new Color(0.196f, 0.345f, 0.769f, 1f);
    internal static readonly Color LauncherOwn = new Color(0.69f, 0.271f, 0.227f, 1f);
    internal static readonly Color CounterBandOwn = new Color(0.376f, 0.212f, 0.114f, 1f);   // the game's brown stripe round the Counter's pole
    private static Color counterStripe = CounterBandOwn;

    // The puzzle's Gourd Color (on its PuzzleSDK); the SDK's teal if there is none
    internal static Color PuzzleGourdColor(MonoBehaviour c) {
        foreach (MonoBehaviour m in c.transform.root.GetComponentsInChildren<MonoBehaviour>(true)) {
            if (m == null || m.GetType().Name != "PuzzleSDK") continue;
            SerializedProperty gc = new SerializedObject(m).FindProperty("gourdColor");
            if (gc != null && gc.propertyType == SerializedPropertyType.Color) return new Color(gc.colorValue.r, gc.colorValue.g, gc.colorValue.b, 1f);
        }
        return new Color(0.15f, 0.75f, 0.7f, 1f);
    }

    private static Color keyTint = Color.white;
    private static readonly Color RadioOwn = new Color(0.365f, 0.275f, 0.204f, 1f);   // the game's radio wood
    internal static readonly Color KeyBaseOwn = new Color(0.765f, 0.286f, 0.255f, 1f);

    // The game's brush colours, in the order of BrushColor
    private static readonly int[] BrushColors = { 0x4B72AF, 0xBB3102, 0xF4CC48, 0x4895A8, 0x264186, 0xFF2C2B, 0xEAAA32, 0x295B35, 0x4A1538, 0x2B2B2B, 0xD55701, 0xF9B8BE, 0xCFE190, 0x8F8A84, 0x962550, 0x1C9063, 0x60361D, 0x7A021B, 0xEDE3D9, 0x00A996, 0xB29672, 0xFFA300, 0xECFAFF, 0x9F500E };

    internal static Color BrushTint(MonoBehaviour c) {
        var so = new SerializedObject(c);
        int i = so.FindProperty("brushColor").enumValueIndex;
        if (i >= 0 && i < BrushColors.Length) return new Color32((byte)(BrushColors[i] >> 16), (byte)(BrushColors[i] >> 8), (byte)BrushColors[i], 255);
        Color custom = so.FindProperty("customBrushColor").colorValue;
        return new Color(custom.r, custom.g, custom.b, 1f);
    }

    // White keeps the game's own colour: a yellow kettle, a blue walkie talkie
    private static Color ItemTint(MonoBehaviour c, string label) {
        if (label.EndsWith("Paintbrush")) return BrushTint(c);
        Color own = label.EndsWith("Kettle") ? new Color(1f, 0.786f, 0.089f) : label.EndsWith("WalkieTalkie") ? new Color(0.251f, 0.6f, 0.878f)
            : label.EndsWith("Backpack") ? new Color(0f, 0.663f, 0.588f)
            : label.EndsWith("Belt") ? new Color(0.29f, 0.082f, 0.22f) : label.EndsWith("FlareGun") ? new Color(0.745f, 0.278f, 0.193f) : Color.white;
        SerializedProperty p = new SerializedObject(c).FindProperty("itemColor");
        if (p == null || p.propertyType != SerializedPropertyType.Color) return own;
        Color chosen = p.colorValue;
        return Mathf.Abs(chosen.r - 1f) < 0.002f && Mathf.Abs(chosen.g - 1f) < 0.002f && Mathf.Abs(chosen.b - 1f) < 0.002f ? own : new Color(chosen.r, chosen.g, chosen.b, 1f);
    }

    // The corpse: its head, body (torso and arms) and legs (legs and hips) colours; the game's own are the red, green and blue it is dressed in
    private static readonly string[] CorpseFields = { "corpseHeadColor", "corpseTorsoColor", "corpseLegsColor" };
    internal static readonly Color[] CorpseOwn = { new Color(0.9f, 0.13f, 0.13f), new Color(0.2f, 0.78f, 0.2f), new Color(0.12f, 0.43f, 0.86f) };
    private static readonly Color[] corpseColors = { CorpseOwn[0], CorpseOwn[1], CorpseOwn[2] };

    private static readonly Dictionary<Color, Material> corpseMaterials = new Dictionary<Color, Material>();
    internal static Material CorpseMaterial(Color color) {
        MaterialFor(Kind.VertexColor);
        if (corpseMaterials.TryGetValue(color, out Material known) && known != null) return known;
        Material m = Make(vertexColor.shader, color, false, false);
        corpseMaterials[color] = m;
        return m;
    }

    // A Plain paint swatch has no game model (the scene shows a coloured box): its thumbnail draws that box in the swatch's colour
    internal static bool PlainSwatchColor(MonoBehaviour c, out Color color) {
        color = Color.white;
        if (c.GetType().Name != "PuzzlePaintSwatch") return false;
        var so = new SerializedObject(c);
        SerializedProperty tp = so.FindProperty("tile");
        if (tp != null && tp.propertyType == SerializedPropertyType.Enum && tp.enumValueIndex > 0) return false;
        SerializedProperty cp = so.FindProperty("color");
        if (cp != null && cp.propertyType == SerializedPropertyType.Color) color = new Color(cp.colorValue.r, cp.colorValue.g, cp.colorValue.b, 1f);
        return true;
    }
    internal static Material SwatchMaterial(Color color) { return TintMaterial(color); }

    private static readonly Dictionary<Color, Material> tintMaterials = new Dictionary<Color, Material>();
    // Stands in for the game's camouflage texture (the game's own texture isn't part of the SDK)
    private static readonly Color CamoColor = new Color(0.33f, 0.40f, 0.26f);

    private static Material TintMaterial(Color tint) {
        MaterialFor(Kind.VertexColor);
        if (tintMaterials.TryGetValue(tint, out Material known) && known != null) return known;
        Material m = Make(vertexColor.shader, tint, true, false);
        tintMaterials[tint] = m;
        return m;
    }

    // The picture a peg tile is set to show (its imageSet, image and customSheet fields)
    internal sealed class TileImage {
        public string set = "A";
        public int image = 1;
        public Texture2D custom;
        public int grid = 4;   // cells across and down of a Custom sheet
        public string Key => set + "|" + image + "|" + (custom != null ? custom.GetInstanceID() : 0) + "|" + grid;
    }

    // The game's image set names, by PuzzleImageSet number
    private static readonly string[] GameSetNames = { "A", "B", "C", "D", "Scout", "Circle", "Pontiff", "Camo", "LargeA", "Custom4x4", "Custom4x4Color" };

    internal static TileImage TileImageOf(MonoBehaviour c) {
        var result = new TileImage();
        var so = new SerializedObject(c);
        SerializedProperty set = so.FindProperty("imageSet");
        // By number, so PuzzlePegSet (Shapes = 0 ...) and PuzzleImageSet (A = 0 ...) both work
        if (set != null && set.propertyType == SerializedPropertyType.Enum && set.intValue >= 0 && set.intValue < GameSetNames.Length)
            result.set = GameSetNames[set.intValue];
        SerializedProperty image = so.FindProperty("image");
        if (image != null && image.propertyType == SerializedPropertyType.Integer) result.image = image.intValue;
        SerializedProperty custom = so.FindProperty("customSheet");
        if (custom != null && custom.propertyType == SerializedPropertyType.ObjectReference) result.custom = custom.objectReferenceValue as Texture2D;
        SerializedProperty grid = so.FindProperty("gridSize");
        if (grid != null && grid.propertyType == SerializedPropertyType.Enum) result.grid = 4 + Mathf.Clamp(grid.intValue, 0, 2);   // 4x4, 5x5, 6x6
        return result;
    }

    private static void Build(MonoBehaviour owner, Template template, string key, TileImage tileImage, Color tint) {
        var root = new GameObject(Prefix + " " + key) { hideFlags = HideFlags.HideAndDontSave };
        var stage = PrefabStageUtility.GetCurrentPrefabStage();
        if (stage != null) SceneManager.MoveGameObjectToScene(root, stage.scene);
        else if (owner.gameObject.scene.IsValid()) SceneManager.MoveGameObjectToScene(root, owner.gameObject.scene);
        root.layer = owner.gameObject.layer;

        int built = 0;
        GameObject firstPart = null;
        foreach (Part part in template.parts) {
            if (part.mesh == "#text") {
                MakeText(root.transform, part, owner.gameObject.layer);
                continue;
            }
            Mesh mesh = part.mesh == "#cube" ? BuiltinCube() : part.mesh == "#sphere" ? BuiltinSphere() : BigWalkGameModels.Get(part.mesh, part.vertices);
            if (mesh == null) continue;
            GameObject go = MakePart(root.transform, part, owner.gameObject.layer);
            if (built == 0) firstPart = go;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            var mats = new Material[mesh.subMeshCount];
            for (int s = 0; s < mats.Length; s++) {
                Kind kind = s < part.kinds.Length ? part.kinds[s] : Kind.VertexColor;
                mats[s] = kind == Kind.PegTileFace ? TileMaterial(tileImage) : kind == Kind.Tinted ? TintMaterial(tint) : kind == Kind.KeyTinted ? TintMaterial(keyTint) : kind == Kind.BrushPaint ? CorpseMaterial(tint)   // without the vertex colours: the bristles' are nearly black
                    : kind == Kind.CorpseHead ? CorpseMaterial(corpseColors[0]) : kind == Kind.CorpseTorso ? CorpseMaterial(corpseColors[1]) : kind == Kind.CorpseLegs ? CorpseMaterial(corpseColors[2]) : MaterialFor(kind);
            }
            if (key.EndsWith(" Camo")) for (int s = 0; s < mats.Length; s++) mats[s] = TintMaterial(CamoColor);   // the camo box has no glass: every part is the camouflage
            for (int s = 0; s < mats.Length; s++) mats[s] = PreviewSkins.For(key.Split('|')[0], part.mesh, s, tint) ?? mats[s];
            string ownerType = owner.GetType().Name;
            // Without the vertex colours: these have the game's own colour there
            if (ownerType == "PuzzleButton" && part.mesh == "BasicPushButton" || part.mesh == "TrainSwitchBlue") mats[0] = CorpseMaterial(tint);
            if (part.mesh == "BrakeLeverHandle") mats[0] = CorpseMaterial(keyTint);
            if (ownerType == "PuzzleCounter" && part.mesh == "PulseFlasher_case" && mats.Length > 0) mats[0] = TintMaterial(tint);
            if (ownerType == "PuzzleCounter" && part.mesh == "PulseFlasher_pole" && mats.Length > 0) {
                bool bodyOwn = Mathf.Abs(tint.r - CounterOwn.r) < 0.004f && Mathf.Abs(tint.g - CounterOwn.g) < 0.004f && Mathf.Abs(tint.b - CounterOwn.b) < 0.004f;
                mats[0] = TintMaterial(bodyOwn ? tint : new Color(tint.r * 0.6f, tint.g * 0.6f, tint.b * 0.6f, 1f));   // the pole is a darker shade of the box (as in game)
                if (mats.Length > 1) mats[1] = TintMaterial(counterStripe);
            }
            if (ownerType == "PuzzleFireworkLauncher" && part.mesh == "fireworkslauncherModel" && mats.Length > 0) mats[0] = TintMaterial(tint);
            if (ownerType == "PuzzleVanillaItem" && key.StartsWith("PuzzleVanillaItem GourdParcel") && part.mesh == "gourd" && mats.Length > 0) mats[0] = TintMaterial(tint);
            if (ownerType == "PuzzleMapMarker" && part.mesh == "gourd_locked") if (mats.Length > 1) mats[1] = TintMaterial(tint);   // the gourd; the base and pole keep their own colours
            if (owner.GetType().Name == "PuzzleGourdPlinth" && mats.Length >= 3)
                mats[0] = TintMaterial(new Color(0.92f, 0.91f, 0.88f, 1f));
            if (owner.GetType().Name == "PuzzleVanillaObject") {   // the creator's own materials replace the game's, slot by slot
                Renderer own = owner.GetComponent<Renderer>();
                if (own != null) { Material[] ms = own.sharedMaterials; for (int s = 0; s < mats.Length && s < ms.Length; s++) if (ms[s] != null) mats[s] = ms[s]; }
            }
            renderer.sharedMaterials = mats;
            built++;
        }

        // A gourd tower's own origin is far from its middle: the pivot sits at the middle of its base (the mod does the same, in game)
        if (owner.GetType().Name == "PuzzleGourdPlinth" && key.StartsWith("PuzzleGourdPlinth ") && firstPart != null) {
            Mesh towerMesh = firstPart.GetComponent<MeshFilter>().sharedMesh;
            Matrix4x4 toRoot = Matrix4x4.TRS(firstPart.transform.localPosition, firstPart.transform.localRotation, firstPart.transform.localScale);
            Bounds mb = towerMesh.bounds;
            Bounds all = new Bounds();
            bool first = true;
            for (int cx = -1; cx <= 1; cx += 2) for (int cy = -1; cy <= 1; cy += 2) for (int cz = -1; cz <= 1; cz += 2) {
                Vector3 p = toRoot.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3(cx, cy, cz)));
                if (first) { all = new Bounds(p, Vector3.zero); first = false; } else all.Encapsulate(p);
            }
            Vector3 shift = new Vector3(-all.center.x, -all.min.y, -all.center.z);
            foreach (Transform child in root.transform) child.localPosition += shift;
        }

        if (owner.GetType().Name == "PuzzleVanillaItem" && (key.StartsWith("PuzzleVanillaItem PermoSign") || key.StartsWith("PuzzleVanillaItem SpareSign")))
            MakeItemSignText(root.transform, DefaultText(owner), owner.gameObject.layer, key.StartsWith("PuzzleVanillaItem PermoSign"));
        if (owner.GetType().Name == "PuzzleSign") {   // Size resizes the board (its own axes: width, thickness, height; the thickness stays); the TextMeshPro is the creator's own
            Transform board = root.transform.Find(Prefix + " board_fineprint");
            Vector2 size = SignSize(owner);
            if (board != null) board.localScale = new Vector3(size.x, 1f, size.y);
        }

        var preview = new Preview {
            root = root, key = key,
            turn = owner.GetType().Name == "PuzzleConfetti" ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity,
            worldScale = new Vector3(template.worldScale.x, template.worldScale.y, template.worldScale.z),
            followsScale = Scalable.Contains(owner.GetType().Name),
        };
        // Hide the creator's placeholder shape while the real model shows (editor only, not saved)
        if (built > 0) {
            Renderer placeholder = owner.GetComponent<Renderer>();
            if (placeholder != null && !placeholder.forceRenderingOff) {
                placeholder.forceRenderingOff = true;
                preview.placeholder = placeholder;
            }
        }
        previews[owner] = preview;
        Follow();
    }

    // ---- PuzzleGlass: drawn over the creator's own meshes (no game model needed) ----
    // The Scene view shows this as the preview, and ProjectThumbnails draws the same in a prefab's thumbnail.

    // A mesh drawn over one of the creator's meshes, in that mesh's own space
    internal struct CoverDraw {
        public Mesh mesh; public Material[] materials; public Vector3 localPosition, localScale; public Quaternion localRotation;
        public CoverDraw(Mesh mesh, Material[] materials) { this.mesh = mesh; this.materials = materials; localPosition = Vector3.zero; localScale = Vector3.one; localRotation = Quaternion.identity; }
    }

    // One of the creator's meshes that a Glass changes in-game, and what it looks like then
    internal sealed class Cover {
        public readonly MeshFilter target;
        public readonly List<CoverDraw> draws = new List<CoverDraw>();
        public Cover(MeshFilter target) { this.target = target; }
    }

    // The creator's meshes the Glass changes in-game (the active ones: the editor shows no others)
    internal static List<MeshFilter> GlassMeshes(MonoBehaviour glass) {
        var list = new List<MeshFilter>();
        foreach (MeshFilter mf in glass.GetComponents<MeshFilter>())
            if (mf.sharedMesh != null && mf.GetComponent<Renderer>() != null) list.Add(mf);
        return list;
    }

    private const float WireTilesPerMetre = 6f;   // wire squares per metre, the same as the mod

    // The Glass settings the preview shows
    private readonly struct GlassLook {
        public readonly bool wire, frame, oneWay;
        public readonly PuzzleGlassFrame frameStyle;
        public readonly float frameWidth;
        public readonly Color frameColor;

        public GlassLook(PuzzleGlass glass) {
            var so = new SerializedObject(glass);
            SerializedProperty wireProp = so.FindProperty("wire");
            wire = wireProp != null && wireProp.boolValue;
            SerializedProperty oneProp = so.FindProperty("oneWay");
            oneWay = oneProp != null && oneProp.boolValue;
            frameStyle = (PuzzleGlassFrame)so.FindProperty("frameStyle").enumValueIndex;
            frameWidth = so.FindProperty("frameWidth").floatValue;
            frameColor = so.FindProperty("frameColor").colorValue;
            frame = so.FindProperty("frame").boolValue && (frameStyle != PuzzleGlassFrame.Painted || frameWidth > 0f);   // no bars, as in-game
        }

        public string Key => (wire ? "|wire" : "") + (oneWay ? "|oneway" : "") + (frame ? "|frame " + frameStyle + " " + frameWidth.ToString("F4") + " " + ColorUtility.ToHtmlStringRGB(frameColor) : "");
    }

    // Changes whenever what GlassCovers draws changes
    private static string GlassKey(GlassLook glass, List<MeshFilter> meshes) {
        string key = "PuzzleGlass" + glass.Key;
        foreach (MeshFilter mf in meshes) {
            key += "|" + mf.GetInstanceID() + ":" + mf.sharedMesh.GetInstanceID() + ":" + mf.sharedMesh.subMeshCount;
            if (glass.wire || glass.frame || glass.oneWay) key += ":" + mf.transform.lossyScale.ToString("F3");   // the wire's tiling and the frame follow the size
        }
        return key;
    }

    // What each of the Glass's meshes looks like in-game, as the mod makes it. Meshes and materials made for
    // it go into 'made', and the caller destroys them.
    internal static List<Cover> GlassCovers(PuzzleGlass glass, List<MeshFilter> meshes, List<UnityEngine.Object> made) {
        var look = new GlassLook(glass);
        var covers = new List<Cover>();
        foreach (MeshFilter mf in meshes) {
            var cover = new Cover(mf);
            cover.draws.Add(new CoverDraw(mf.sharedMesh, Fill(MaterialFor(Kind.Glass), mf.sharedMesh)));
            if (look.wire) cover.draws.Add(WireDraw(mf, made));
            if (look.oneWay) cover.draws.Add(OneWayDraw(mf));
            if (look.frame) {
                Mesh frame = GlassFrames.Build(look.frameStyle, mf.sharedMesh.bounds, mf.transform.lossyScale, look.frameWidth, look.frameColor);
                frame.hideFlags = HideFlags.HideAndDontSave;
                made.Add(frame);
                cover.draws.Add(new CoverDraw(frame, new[] { MaterialFor(Kind.VertexColor) }));
            }
            covers.Add(cover);
        }
        return covers;
    }

    private static Material[] Fill(Material m, Mesh mesh) {
        var mats = new Material[Mathf.Max(1, mesh.subMeshCount)];
        for (int i = 0; i < mats.Length; i++) mats[i] = m;
        return mats;
    }

    private static void RefreshGlass(PuzzleGlass c) {
        List<MeshFilter> meshes = GlassMeshes(c);
        ShowCovers(c, GlassKey(new GlassLook(c), meshes), meshes, made => GlassCovers(c, meshes, made));
    }

    private static void RefreshMirror(PuzzleMirror c) {
        List<MeshFilter> meshes = GlassMeshes(c);
        string key = "PuzzleMirror";
        foreach (MeshFilter mf in meshes) key += "|" + mf.sharedMesh.GetInstanceID() + ":" + mf.transform.lossyScale.ToString("F3");
        ShowCovers(c, key, meshes, made => MirrorCovers(meshes));
    }

    // Same as the mod: only the side the mesh shows is a mirror (a Quad's faces away from Z, a Plane's faces Y)
    internal static List<Cover> MirrorCovers(List<MeshFilter> meshes) {
        var covers = new List<Cover>();
        foreach (MeshFilter mf in meshes) {
            var cover = new Cover(mf);
            cover.draws.Add(FaceDraw(mf, thin => thin == 2 ? -1f : 1f, 0f, TintMaterial(new Color(0.8f, 0.78f, 0.72f, 1f))));
            covers.Add(cover);
        }
        return covers;
    }

    private static void ShowCovers(MonoBehaviour c, string key, List<MeshFilter> meshes, Func<List<UnityEngine.Object>, List<Cover>> covers) {
        if (previews.TryGetValue(c, out Preview existing)) {
            if (existing.key == key && existing.root != null) return;
            Remove(c);
        }
        if (meshes.Count == 0) return;

        var root = new GameObject(Prefix + " " + c.GetType().Name) { hideFlags = HideFlags.HideAndDontSave };
        var stage = PrefabStageUtility.GetCurrentPrefabStage();
        if (stage != null) SceneManager.MoveGameObjectToScene(root, stage.scene);
        else if (c.gameObject.scene.IsValid()) SceneManager.MoveGameObjectToScene(root, c.gameObject.scene);
        var preview = new Preview { root = root, key = key, worldScale = Vector3.one,
            followers = new List<(Transform, Transform)>(), hidden = new List<Renderer>(), made = new List<UnityEngine.Object>() };
        foreach (Cover cover in covers(preview.made)) {
            var copy = new GameObject(Prefix + " " + cover.target.name) { hideFlags = HideFlags.HideAndDontSave, layer = cover.target.gameObject.layer };
            copy.transform.SetParent(root.transform, false);
            foreach (CoverDraw draw in cover.draws) {
                var go = new GameObject(Prefix + " " + draw.mesh.name) { hideFlags = HideFlags.HideAndDontSave, layer = copy.layer };
                go.transform.SetParent(copy.transform, false);
                go.transform.localPosition = draw.localPosition;
                go.transform.localRotation = draw.localRotation;
                go.transform.localScale = draw.localScale;
                go.AddComponent<MeshFilter>().sharedMesh = draw.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = draw.materials;
            }
            preview.followers.Add((copy.transform, cover.target.transform));
            // The creator's own material is replaced in-game: hide it here (editor only, not saved)
            Renderer own = cover.target.GetComponent<Renderer>();
            if (!own.forceRenderingOff) { own.forceRenderingOff = true; preview.hidden.Add(own); }
        }
        previews[c] = preview;
        Follow();
    }

    // Same as the mod: a copy of the mesh squashed to half its thickness, inside the pane
    private static CoverDraw WireDraw(MeshFilter mf, List<UnityEngine.Object> made) {
        Mesh mesh = mf.sharedMesh;
        Bounds b = mesh.bounds;
        Vector3 world = Vector3.Scale(b.size, mf.transform.lossyScale);
        world = new Vector3(Mathf.Abs(world.x), Mathf.Abs(world.y), Mathf.Abs(world.z));
        int thin = world.x <= world.y && world.x <= world.z ? 0 : (world.y <= world.z ? 1 : 2);
        Vector3 squash = Vector3.one;
        squash[thin] = 0.5f;

        float u = thin == 0 ? world.z : world.x;
        float v = thin == 1 ? world.z : world.y;
        MaterialFor(Kind.VertexColor);
        Material m = Make(vertexColor.shader, Color.white, false, true);
        m.SetFloat("_UseTexture", 1f);
        m.SetTexture("_MainTex", WireTexture());
        m.SetTextureScale("_MainTex", new Vector2(u * WireTilesPerMetre, v * WireTilesPerMetre));
        m.renderQueue = 2999;   // before the glass
        made.Add(m);
        return new CoverDraw(mesh, Fill(m, mesh)) { localPosition = b.center - Vector3.Scale(b.center, squash), localScale = squash };
    }

    // Same as the mod: the game's black mirror plane against one face of the pane (single-sided: seen from the face it looks out of)
    private static CoverDraw OneWayDraw(MeshFilter mf) {
        return FaceDraw(mf, thin => 1f, 0.002f, TintMaterial(new Color(0.03f, 0.03f, 0.035f, 1f)));
    }

    // A rectangle over one big face of a flat mesh; 'side' says which, from the axis it is thin along
    private static CoverDraw FaceDraw(MeshFilter mf, Func<int, float> side, float gap, Material m) {
        Bounds b = mf.sharedMesh.bounds;
        Vector3 world = Vector3.Scale(b.size, mf.transform.lossyScale);
        world = new Vector3(Mathf.Abs(world.x), Mathf.Abs(world.y), Mathf.Abs(world.z));
        int thin = world.x <= world.y && world.x <= world.z ? 0 : (world.y <= world.z ? 1 : 2);
        int a = (thin + 1) % 3, c = (thin + 2) % 3;
        Vector3 normal = Vector3.zero; normal[thin] = side(thin);
        Vector3 up = Vector3.zero; up[a] = 1f;
        float scale = Mathf.Max(0.0001f, Mathf.Abs(mf.transform.lossyScale[thin]));
        return new CoverDraw(BuiltinQuad(), new[] { m }) {
            localPosition = b.center + normal * (b.extents[thin] + gap / scale),
            localRotation = Quaternion.LookRotation(-normal, up),
            localScale = new Vector3(b.size[c], b.size[a], 1f),
        };
    }
    private static Mesh BuiltinQuad() { return Resources.GetBuiltinResource<Mesh>("Quad.fbx"); }

    // One wire square: black lines on the edges, see-through inside
    private static Texture2D wireTexture;
    private static Texture2D WireTexture() {
        if (wireTexture != null) return wireTexture;
        const int size = 64, line = 3;
        wireTexture = new Texture2D(size, size, TextureFormat.RGBA32, true) {
            name = "BigPuzzleSDK wire", hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear,
        };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) {
                bool edge = x < line || x >= size - line || y < line || y >= size - line;
                pixels[y * size + x] = edge ? new Color(0.02f, 0.02f, 0.02f, 1f) : new Color(0f, 0f, 0f, 0f);
            }
        wireTexture.SetPixels(pixels);
        wireTexture.Apply(true, true);
        return wireTexture;
    }

    private static GameObject MakePart(Transform root, Part part, int layer) {
        var go = new GameObject(Prefix + " " + part.mesh) { hideFlags = HideFlags.HideAndDontSave };
        go.layer = layer;
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(part.position.x, part.position.y, part.position.z);
        go.transform.localRotation = new Quaternion(part.rotation.x, part.rotation.y, part.rotation.z, part.rotation.w);
        go.transform.localScale = new Vector3(part.scale.x, part.scale.y, part.scale.z);
        return go;
    }

    private static Mesh cube;
    private static Mesh sphere;
    internal static Mesh BuiltinSphere() {
        if (sphere == null) sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        return sphere;
    }

    internal static Mesh BuiltinCube() {
        if (cube == null) cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        return cube;
    }

    // The timer's face, as the game shows it: a dot-matrix of dim grey dots with the lit time on
    // top. The game draws the dots with its own dot-matrix font; here they are a tiled dot texture.
    private static void MakeText(Transform root, Part part, int layer) {
        // Dot grid: 23 x 8 square cells filling the black face (0.831 x 0.332) with a small border
        GameObject dots = MakePart(root, part, layer);
        dots.name = Prefix + " timer dots";
        dots.transform.localScale = Vector3.Scale(dots.transform.localScale, new Vector3(0.80f, 0.278f, 1f));
        dots.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        dots.AddComponent<MeshRenderer>().sharedMaterial = DotMaterial();

        TMP_FontAsset font = DefaultFont;
        if (font == null) {
            if (!warnedFont) Debug.LogWarning("[PuzzleSDK] Timer preview: no TextMesh Pro font found (Window > TextMeshPro > Import TMP Essential Resources).");
            warnedFont = true;
            return;
        }
        GameObject go = MakePart(root, part, layer);
        go.transform.localPosition += go.transform.localRotation * new Vector3(0f, 0f, -0.0005f);   // a hair in front of the dots
        var text = go.AddComponent<TextMeshPro>();
        text.font = font;
        text.text = "00:00";
        text.fontSize = 3f;
        text.color = new Color(0.8302f, 0.2693f, 0.1063f, 1f);
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.rectTransform.sizeDelta = new Vector2(0.81f, 0.32f);   // the game's text box on the timer face
        foreach (Transform child in go.transform) child.gameObject.hideFlags = HideFlags.HideAndDontSave;   // TMP sub-meshes
    }
    private static bool warnedFont;
    // (without the imported TMP Essential Resources, defaultFontAsset throws)
    internal static TMP_FontAsset DefaultFont => Resources.Load("TMP Settings") != null ? TMP_Settings.defaultFontAsset : null;

    private static string DefaultText(MonoBehaviour item) {
        SerializedProperty p = new SerializedObject(item).FindProperty("defaultText");
        return p != null ? p.stringValue ?? "" : "";
    }

    // The Default Text on a Permo Sign (white, centred, one line per line) or a Spare Sign (black, centred, wrapped), with the game's box,
    // size, spacing and place. The game's fonts (Manrope, Courier Prime Sans) aren't here, so the letter widths differ a little.
    private static void MakeItemSignText(Transform root, string content, int layer, bool permo) {
        if (string.IsNullOrEmpty(content)) return;
        TMP_FontAsset font = DefaultFont;
        if (font == null) {
            if (!warnedFont) Debug.LogWarning("[PuzzleSDK] Sign preview: no TextMesh Pro font found (Window > TextMeshPro > Import TMP Essential Resources).");
            warnedFont = true;
            return;
        }
        var go = new GameObject(Prefix + " sign text") { hideFlags = HideFlags.HideAndDontSave, layer = layer };
        go.transform.SetParent(root, false);
        go.transform.localPosition = permo ? new Vector3(0f, -0.02f, 0.025f) : new Vector3(0f, 0f, 0.013f);
        go.transform.localRotation = new Quaternion(0f, 1f, 0f, 0f);   // faces the front of the sign
        var text = go.AddComponent<TextMeshPro>();
        text.font = font;
        text.text = permo ? System.Text.RegularExpressions.Regex.Replace(content, "<font=[^>]*>", "") : content;
        text.alignment = TextAlignmentOptions.Center;
        text.margin = Vector4.zero;
        if (permo) {
            text.color = Color.white;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.01f;
            text.fontSizeMax = 1.5f;
            text.fontSize = 1.15f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.lineSpacing = 20f;
            text.richText = true;
            text.rectTransform.sizeDelta = new Vector2(1.00f, 0.35f);
        } else {
            text.color = Color.black;
            text.enableAutoSizing = false;
            text.fontSize = 1f;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            text.lineSpacing = -15f;
            text.richText = false;
            text.rectTransform.sizeDelta = new Vector2(1.00f, 0.72f);
        }
        foreach (Transform child in go.transform) child.gameObject.hideFlags = HideFlags.HideAndDontSave;   // TMP sub-meshes
    }

    private static Vector2 SignSize(MonoBehaviour sign) {
        SerializedProperty p = new SerializedObject(sign).FindProperty("size");
        return p != null && p.propertyType == SerializedPropertyType.Vector2 ? p.vector2Value : Vector2.one;
    }

    private static Material dotMaterial;
    internal static Material DotMaterial() {
        if (dotMaterial != null) return dotMaterial;
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) {
            name = "BigPuzzleSDK timer dot", hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear,
        };
        var pixels = new Color[size * size];
        var grey = new Color(0.3f, 0.3f, 0.3f, 1f);
        var black = new Color(0.02f, 0.02f, 0.02f, 1f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) {
                float dx = (x + 0.5f) / size - 0.5f, dy = (y + 0.5f) / size - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                pixels[y * size + x] = Color.Lerp(grey, black, Mathf.Clamp01((d - 0.38f) / 0.06f));   // soft-edged circle
            }
        tex.SetPixels(pixels);
        tex.Apply(true, true);
        MaterialFor(Kind.VertexColor);
        dotMaterial = Make(vertexColor.shader, Color.white, false, false);
        dotMaterial.SetFloat("_UseTexture", 1f);
        dotMaterial.SetTexture("_MainTex", tex);
        dotMaterial.SetTextureScale("_MainTex", new Vector2(23f, 8f));
        return dotMaterial;
    }

    // ---- Removing ----
    private static void Remove(MonoBehaviour c) {
        if (!previews.TryGetValue(c, out Preview p)) return;
        if (p.root != null) UnityEngine.Object.DestroyImmediate(p.root);
        if (p.placeholder != null) p.placeholder.forceRenderingOff = false;
        if (p.hidden != null) foreach (Renderer r in p.hidden) if (r != null) r.forceRenderingOff = false;
        if (p.made != null) foreach (UnityEngine.Object o in p.made) if (o != null) UnityEngine.Object.DestroyImmediate(o);
        previews.Remove(c);
    }

    // Removes every preview (also called by the exporter before it builds a pack)
    public static void RemoveAll() {
        foreach (MonoBehaviour c in new List<MonoBehaviour>(previews.Keys)) Remove(c);
        previews.Clear();
        // Any left over from before a script reload
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go != null && go.name.StartsWith(Prefix) && go.transform.parent == null) UnityEngine.Object.DestroyImmediate(go);
        nextTick = 0;
    }

    // Removes previews from a copy of a puzzle (the exporter's temporary copy). Previews are
    // never inside a puzzle, so this is only a safety net.
    public static void StripFrom(GameObject root) {
        var doomed = new List<GameObject>();
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith(Prefix)) doomed.Add(t.gameObject);
        foreach (GameObject go in doomed) if (go != null) UnityEngine.Object.DestroyImmediate(go);
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
    }

    // Clicking a preview in the Scene view selects the SDK object it belongs to
    private static void RedirectSelection() {
        GameObject picked = Selection.activeGameObject;
        if (picked == null || !picked.name.StartsWith(Prefix)) return;
        GameObject root = picked.transform.root.gameObject;
        foreach (var kv in previews)
            if (kv.Value.root == root && kv.Key != null) { Selection.activeGameObject = kv.Key.gameObject; return; }
    }

    // ---- Clicking a preview in the Scene view selects its SDK object ----
    // The previews are hidden objects, which Unity's own click-to-select never picks, so clicks
    // are watched here: a click (no drag) on a preview selects the SDK object it belongs to,
    // unless one of the scene's own objects is in front of it. Shift/Ctrl add or remove.
    private static Vector2 downAt;
    private static bool downPending;
    private static readonly Dictionary<Mesh, (Vector3[] v, int[] t)> pickMeshes = new Dictionary<Mesh, (Vector3[], int[])>();

    private static void HandleClicks(SceneView view) {
        Event e = Event.current;
        if (e.button != 0 || e.alt || PuzzleItem.posing) return;
        if (e.rawType == EventType.MouseDown) {
            downAt = e.mousePosition;
            downPending = GUIUtility.hotControl == 0;   // not on a move/rotate/scale handle
            return;
        }
        if (e.rawType != EventType.MouseUp || !downPending) return;
        downPending = false;
        if ((e.mousePosition - downAt).sqrMagnitude > 16f) return;   // a drag, not a click
        if (previews.Count == 0) return;

        GameObject owner = PreviewUnder(e.mousePosition, out float distance);
        if (owner == null) return;

        // Something of the scene's own in front of the preview wins
        GameObject normal = HandleUtility.PickGameObject(e.mousePosition, false);
        if (normal != null && normal != owner) {
            Renderer r = normal.GetComponent<Renderer>();
            if (r != null && r.bounds.IntersectRay(HandleUtility.GUIPointToWorldRay(e.mousePosition), out float d) && d < distance) return;
        }

        if (e.shift || EditorGUI.actionKey) {
            var list = new List<UnityEngine.Object>(Selection.objects);
            if (list.Contains(owner)) list.Remove(owner); else list.Add(owner);
            Selection.objects = list.ToArray();
        } else {
            Selection.activeGameObject = owner;
        }
        e.Use();
    }

    // The SDK object whose preview is under this Scene view point, and how far away it is
    private static GameObject PreviewUnder(Vector2 position, out float best) {
        Ray ray = HandleUtility.GUIPointToWorldRay(position);
        GameObject owner = null;
        best = float.MaxValue;
        foreach (var kv in previews) {
            MonoBehaviour c = kv.Key;
            if (c == null || kv.Value.root == null) continue;
            foreach (MeshFilter mf in kv.Value.root.GetComponentsInChildren<MeshFilter>(true)) {
                if (mf.sharedMesh == null) continue;
                Renderer r = mf.GetComponent<Renderer>();
                if (r == null || !r.bounds.IntersectRay(ray, out float boundsHit) || boundsHit > best) continue;
                if (!mf.sharedMesh.isReadable) {   // a creator's mesh that can't be read: its bounds will do
                    if (boundsHit < best) { best = boundsHit; owner = c.gameObject; }
                    continue;
                }
                if (HitMesh(ray, mf, out float hit) && hit < best) { best = hit; owner = c.gameObject; }
            }
        }
        return owner;
    }

    // Ray against a mesh's triangles; distance in world units
    private static bool HitMesh(Ray ray, MeshFilter mf, out float distance) {
        distance = float.MaxValue;
        Mesh mesh = mf.sharedMesh;
        if (!pickMeshes.TryGetValue(mesh, out var data)) {
            if (!mesh.isReadable) return false;
            data = (mesh.vertices, mesh.triangles);
            pickMeshes[mesh] = data;
        }
        Matrix4x4 toLocal = mf.transform.worldToLocalMatrix;
        Vector3 o = toLocal.MultiplyPoint3x4(ray.origin);
        Vector3 dir = toLocal.MultiplyVector(ray.direction);
        Vector3[] v = data.v; int[] t = data.t;
        float bestT = float.MaxValue;
        for (int i = 0; i + 2 < t.Length; i += 3) {
            Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
            Vector3 e1 = b - a, e2 = c - a;
            Vector3 p = Vector3.Cross(dir, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-12f) continue;          // parallel; both sides count
            float inv = 1f / det;
            Vector3 s = o - a;
            float u = Vector3.Dot(s, p) * inv;
            if (u < 0f || u > 1f) continue;
            Vector3 q = Vector3.Cross(s, e1);
            float w = Vector3.Dot(dir, q) * inv;
            if (w < 0f || u + w > 1f) continue;
            float tt = Vector3.Dot(e2, q) * inv;
            if (tt > 0f && tt < bestT) bestT = tt;
        }
        if (bestT == float.MaxValue) return false;
        Vector3 world = mf.transform.localToWorldMatrix.MultiplyPoint3x4(o + dir * bestT);
        distance = Vector3.Distance(ray.origin, world);
        return true;
    }

    // ---- Materials (in memory only) ----
    // The SDK's own Rock game material (BigPuzzleSDK/Materials/Rock.mat), for the rocks' previews
    private static Material rockMaterial;
    private static Material RockMaterial() {
        if (rockMaterial != null) return rockMaterial;
        foreach (string guid in AssetDatabase.FindAssets("Rock t:Material")) {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith("BigPuzzleSDK/Materials/Rock.mat")) { rockMaterial = AssetDatabase.LoadAssetAtPath<Material>(path); break; }
        }
        return rockMaterial;
    }

    internal static Material MaterialFor(Kind kind) {
        if (vertexColor == null) {
            Shader shader = Shader.Find("Hidden/BigPuzzleSDK/GamePreview");
            if (shader == null) {
                if (!warnedShader) Debug.LogWarning("[PuzzleSDK] The preview shader (GamePreview.shader) is missing; previews use a plain material.");
                warnedShader = true;
                shader = Shader.Find("Unlit/Color") ?? Shader.Find("Hidden/InternalErrorShader");
            }
            vertexColor = Make(shader, Color.white, true, false);
            glass = Make(shader, new Color(0.865f, 0.898f, 0.961f, 0.22f), false, true);
            screen = Make(shader, new Color(0.035f, 0.035f, 0.04f, 1f), false, false);
            plain = Make(shader, new Color(0.92f, 0.91f, 0.88f, 1f), false, false);
            redTint = Make(shader, new Color(0.95f, 0.45f, 0.8f, 1f), true, false);   // the red buoy: orange vertex colours, pushed to red
        }
        if (kind == Kind.Cannonball) {
            Texture2D skin = BigWalkGameModels.GetTexture("Cannonball_BaseColor");
            if (cannonball == null || (skin != null && cannonball.GetTexture("_MainTex") != skin) || (skin == null && cannonballHasSkin)) {
                cannonball = Make(vertexColor.shader, skin != null ? Color.white : new Color(0.3f, 0.32f, 0.36f, 1f), false, false);
                if (skin != null) { cannonball.SetFloat("_UseTexture", 1f); cannonball.SetTexture("_MainTex", skin); }
                cannonballHasSkin = skin != null;
            }
            return cannonball;
        }
        switch (kind) {
            case Kind.Glass: return glass;
            case Kind.Plain: return plain;
            case Kind.Screen: return screen;
            case Kind.RedTint: return redTint;
            case Kind.Rock: return RockMaterial() ?? plain;
            case Kind.BrushPaint: return CorpseMaterial(new Color32(0x4B, 0x72, 0xAF, 255));
            case Kind.CorpseEye: return CorpseMaterial(Color.white);
            case Kind.CorpseHead: return CorpseMaterial(CorpseOwn[0]);
            case Kind.CorpseTorso: return CorpseMaterial(CorpseOwn[1]);
            case Kind.CorpseLegs: return CorpseMaterial(CorpseOwn[2]);
            default: return vertexColor;
        }
    }

    // A peg tile's picture: one cell of an image sheet (shared by every tile showing that picture)
    private static readonly Dictionary<string, Material> tileMaterials = new Dictionary<string, Material>();

    internal static Material TileMaterial(TileImage image) {
        MaterialFor(Kind.VertexColor);   // makes sure the shared materials exist
        if (image == null || !PreviewTable.CellFor(image.set, image.image, out TileCell cell, image.grid)) return vertexColor;   // blank face
        Texture2D sheet = cell.texture == null ? image.custom : BigWalkGameModels.GetTexture(cell.texture);
        if (sheet == null) return vertexColor;
        bool colour = image.set == "Custom4x4Color";
        string key = sheet.GetInstanceID() + "|" + cell.x + "," + cell.y + "|" + cell.columns + "x" + cell.rows + (colour ? "|colour" : "");
        if (tileMaterials.TryGetValue(key, out Material known) && known != null) return known;
        // Custom 4x4 Color: the sheet is the whole face, in its own colours. Otherwise the sheet is a mask: printed as dark ink on the tile face's own light colour
        Material m = Make(vertexColor.shader, Color.white, !colour, false);
        m.SetFloat("_UseTexture", colour ? 3f : 2f);
        m.SetTexture("_MainTex", sheet);
        // The face's UVs cover 0..1; show only this cell (cells count from the top-left)
        m.SetTextureScale("_MainTex", new Vector2(1f / cell.columns, 1f / cell.rows));
        m.SetTextureOffset("_MainTex", new Vector2((float)cell.x / cell.columns, 1f - (cell.y + 1f) / cell.rows));
        tileMaterials[key] = m;
        return m;
    }

    internal static Material Make(Shader shader, Color color, bool useVertexColor, bool transparent) {
        var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        m.SetColor("_Color", color);
        m.SetFloat("_VertexColor", useVertexColor ? 1f : 0f);
        if (transparent) {
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);   // glass is seen from both sides in-game, so it is here too
            m.renderQueue = 3000;
        }
        return m;
    }
}

} // namespace BigPuzzleSDK.GameAssets
