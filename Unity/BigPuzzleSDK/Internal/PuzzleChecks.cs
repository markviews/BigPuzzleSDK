#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace BigPuzzleSDK {

// Problems with how SDK components are set up. Shown as warnings in each component's Inspector,
// and listed (with a choice to export anyway) when a puzzle is exported.
internal static class PuzzleChecks {
    // Set by the editor assembly: extra controls at the bottom of the PuzzleSDK Inspector
    internal static System.Action<PuzzleSDK> ExtraInspector;
    internal struct Issue {
        public string message;
        public Object context;   // the object to select in the Console
    }

    private const float LargeAudioDistance = 500f;
    private static readonly Assembly SdkAssembly = typeof(PuzzleSDK).Assembly;

    private static bool IsSdkComponent(Component c) {
        if (c == null || !(c is MonoBehaviour)) return false;
        System.Type t = c.GetType();
        return t.Assembly == SdkAssembly && t.Namespace == "BigPuzzleSDK";
    }

    // In an open scene, not a prefab asset (Project window) or a prefab being edited on its own:
    // a prefab of one component isn't meant to be a puzzle by itself
    private static bool InScene(Component c) {
        if (EditorUtility.IsPersistent(c) || !c.gameObject.scene.IsValid()) return false;
        return UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(c.gameObject) == null;
    }

    // The puzzle this object belongs to: the nearest PuzzleSDK on it or above it
    private static PuzzleSDK PuzzleOf(Component c) => c.GetComponentInParent<PuzzleSDK>(true);

    // ---- One component (Inspector and export) ----
    internal static List<string> For(Component c) {
        var list = new List<string>();
        if (c == null) return list;

        if (IsSdkComponent(c) && InScene(c) && PuzzleOf(c) == null)
            list.Add("This isn't inside any puzzle (no PuzzleSDK on it or above it), so it won't be exported with one.");

        if (c is PuzzleFireworkLauncher fw && PuzzleOf(c) != null) {
            SerializedProperty kind = new SerializedObject(fw).FindProperty("launcherType");
            if (kind != null && kind.enumValueIndex == 1) {
                foreach (PuzzlePokeButton pb in PuzzleOf(c).GetComponentsInChildren<PuzzlePokeButton>(true)) {
                    float reset = new SerializedObject(pb).FindProperty("autoEnableSeconds").floatValue;
                    if (reset <= 0f || reset >= 50f) continue;
                    foreach (var call in Calls(pb, "onPressed"))
                        if (call.target == fw && call.method == "Fire") { list.Add($"'{pb.name}' can be pressed again after {reset:0.#} s, but the Firework launcher needs 50 s to be ready. Set its Auto Enable Seconds to 50."); break; }
                }
            }
        }

        if (c is PuzzleSDK sdk && sdk.transform.parent != null) {
            PuzzleSDK outer = sdk.transform.parent.GetComponentInParent<PuzzleSDK>(true);
            if (outer != null)
                list.Add($"This puzzle is inside another puzzle ('{outer.name}'). Use one PuzzleSDK per puzzle.");
        }

        if (c is PuzzleHider) {
            var so = new SerializedObject(c);
            bool s2 = Bool(so, "show2"), s3 = Bool(so, "show3"), s4 = Bool(so, "show4"), on = Bool(so, "accessibilityModeOn"), off = Bool(so, "accessibilityModeOff");
            if ((!s2 && !s3 && !s4) || (!on && !off)) list.Add("This will always be hidden. This script is not needed.");
            else if (s2 && s3 && s4 && on && off) list.Add("This will always be shown. This script is not needed.");
        }

        if (c is PuzzleWaterWaves && c.transform.childCount < 2)
            list.Add("Needs at least 2 child objects: the points of the line the waves (or the push) follow.");
        if (c is PuzzleTerrainHole && c.GetComponents<Collider>().Length == 0)
            list.Add("No collider, so it cuts nothing. Add a Box (or other) Collider sized to the hole.");
        if (c is PuzzleGourdParcelGoal && ParcelCount(c.transform.root.GetComponentsInChildren<PuzzleVanillaItem>(true)) == 0)
            list.Add("There is no Gourd Parcel in this puzzle, so nothing fits in this cradle.");
        if (c is PuzzleMine && c.GetComponentInChildren<PuzzlePokeButton>(true) == null)
            list.Add("No Poke Button under this Mine, so nothing opens it unless your own code calls Open().");
        if (c is PuzzleCounter counter) {
            var so = new SerializedObject(counter);
            SerializedProperty cmin = so.FindProperty("min"), cmax = so.FindProperty("max");
            if (cmin != null && cmax != null && cmin.intValue > cmax.intValue) list.Add("Min is above Max, so Max is used for both.");
            SerializedProperty csec = so.FindProperty("countSeconds");
            if (cmax != null && csec != null) {
                int fits = (Mathf.RoundToInt(Mathf.Clamp(csec.floatValue, 5f, 120f) / 0.5f) - 1) / 3 + 1;
                if (cmax.intValue > fits) list.Add("Max is " + cmax.intValue + " but only " + fits + " blinks fit in " + csec.floatValue.ToString("0.#") + " seconds (they are at least 1.5 s apart), so it is cut to " + fits + ". Raise Count Seconds or lower Max.");
            }
        }
        if (c is PuzzleCountValidator cvCopy && new SerializedObject(cvCopy).FindProperty("copyValidator")?.objectReferenceValue is PuzzleCountValidator cvSource) {
            if (cvSource == cvCopy) list.Add("Copy Validator is set to self. This does nothing.");
            else if (CountValidatorCopyLoops(cvCopy)) list.Add("Copy Validator leads back to this validator, so the link is cut in the game.");
            else if (PuzzleOf(cvSource) != PuzzleOf(c)) list.Add($"Copy Validator '{cvSource.name}' is in another puzzle, so it can't win this one.");
        }
        if (c is PuzzleCountValidator validator && new SerializedObject(validator).FindProperty("copyValidator")?.objectReferenceValue == null) {
            var so = new SerializedObject(validator);
            SerializedProperty total = so.FindProperty("useCounterTotal");
            if (total != null && total.boolValue) {
                PuzzleCounter[] counters = c.transform.root.GetComponentsInChildren<PuzzleCounter>(true);
                if (counters.Length == 0) list.Add("Use Counter Total is on but there are no Counters in this puzzle, so the answer is never set.");
                else {
                    int sumMax = 0;
                    foreach (PuzzleCounter k in counters) { var kso = new SerializedObject(k); SerializedProperty m = kso.FindProperty("max"); if (m != null) sumMax += Mathf.Max(0, m.intValue); }
                    if (sumMax > 99) list.Add("The Counters' Max values add up to " + sumMax + ", which is more than the 99 this screen can show.");
                }
            }
        }
        if (c is PuzzleMine && c.GetComponentInParent<PuzzleMineField>(true) == null)
            list.Add("This Mine isn't inside a Mine Field, so nothing picks whether it is a mine for you and it never counts toward a win. Put it inside one, or call SetMine() yourself.");
        if (c is PuzzleMineField && c.GetComponentsInChildren<PuzzleMine>(true).Length == 0)
            list.Add("No Mines under this Mine Field, so it picks no mines. Put the Mines inside it (as children, at any depth).");

        if (c is PuzzleGourdPlinth plinth) {
            var gso = new SerializedObject(plinth);
            SerializedProperty gsize = gso.FindProperty("size"), gcolor = gso.FindProperty("baseColor");
            if (gsize != null && gcolor != null && gsize.propertyType == SerializedPropertyType.Enum && gcolor.propertyType == SerializedPropertyType.Color
                && (PuzzleGourdPlinthSize)gsize.enumValueIndex == PuzzleGourdPlinthSize.One) {
                Color gc = gcolor.colorValue;
                if (gc.r < 0.998f || gc.g < 0.998f || gc.b < 0.998f)
                    list.Add("The vanilla game does not color size 1 gourd plinths. Set Base Color back to #FFFFFF to use default color.");
            }
        }
        if (c is PuzzleSoundEffect effect && string.IsNullOrWhiteSpace(effect.Sound))
            list.Add("No sound picked, so Play does nothing.");
        if (c is PuzzleRadioDeadZone && c.GetComponents<Collider>().Length == 0)
            list.Add("No collider, so the dead zone covers nothing. Add a Box (or other) Collider sized to the area.");
        if (c is PuzzlePickupBlocker && c.GetComponents<Collider>().Length == 0)
            list.Add("No collider, so it blocks nothing. Add a Box (or other) Collider that fills the opening.");
        if (c is PuzzlePresenceSensor && c.GetComponents<Collider>().Length == 0)
            list.Add("No collider, so it never detects anyone. Add a Box (or other) Collider sized to the area.");
        if (c is PuzzleLightingZone) {
            foreach (Collider zc in c.GetComponents<Collider>())
                if (!zc.isTrigger) list.Add("The collider isn't a trigger, so players bump into it instead of walking in. Tick Is Trigger.");
            foreach (MeshCollider mc in c.GetComponents<MeshCollider>())
                if (!mc.convex) list.Add("The Mesh Collider isn't Convex, so it can't tell who is inside. Tick Convex, or use a Box Collider.");
        }
        if (c is PuzzlePresenceSensor) {
            foreach (MeshCollider mc in c.GetComponents<MeshCollider>())
                if (!mc.convex) list.Add("The Mesh Collider isn't Convex, so it can't tell who is inside. Tick Convex, or use a Box Collider.");
        }
        if (c is PuzzleParticle particle && string.IsNullOrWhiteSpace(particle.Particle))
            list.Add("No particle effect picked, so Play does nothing.");
        if (c is PuzzleSoundProof && c.GetComponentsInChildren<Collider>(true).Length == 0)
            list.Add("No collider on this object or its children, so it blocks nothing. Add colliders that cover the walls.");
        if (c is PuzzleMirror) {
            var mirrorSo = new SerializedObject(c);
            if (!Bool(mirrorSo, "playersAndItems") && !Bool(mirrorSo, "world") && !Bool(mirrorSo, "skybox"))
                list.Add("Nothing is ticked under Reflects, so the mirror stays empty.");
            MeshFilter flat = c.GetComponent<MeshFilter>();
            if (flat == null || flat.sharedMesh == null || c.GetComponent<MeshRenderer>() == null)
                list.Add("No mesh on this object, so the mirror can't be seen here in the editor. Add a Mesh Filter with a Quad, and a Mesh Renderer.");
        }
        if ((c is PuzzleGlass || c is PuzzleMirror) && c.GetComponents<Collider>().Length == 0)
            list.Add("No collider on this object, so players walk straight through. Add a Box Collider to it.");
        if (c is PuzzleGlass) {
            var glassSo = new SerializedObject(c);
            SerializedProperty width = glassSo.FindProperty("frameWidth");
            bool painted = glassSo.FindProperty("frameStyle").enumValueIndex == (int)PuzzleGlassFrame.Painted;
            if (Bool(glassSo, "frame") && painted && width != null && width.floatValue <= 0f)
                list.Add("Frame is on, but Frame Width is 0, so there is no frame.");
        }
        if (c is Renderer renderer) CheckGameMaterials(renderer, list);

        if (c is PuzzleTimer) {
            var so = new SerializedObject(c);
            SerializedProperty d = so.FindProperty("duration");
            if (d != null && d.floatValue <= 0f) list.Add("Duration is 0, so the timer finishes as soon as it starts.");
        }
        if (c is PuzzleProgressBar) {
            var so = new SerializedObject(c);
            SerializedProperty t = so.FindProperty("total");
            if (t != null && t.intValue <= 0) list.Add("Total is 0, so the bar can never fill.");
        }

        if (c is PuzzlePressInOrder) CheckPressInOrder(c, list);

        if (c is PuzzleSDK puzzleSdk) {
            CheckStartStop(puzzleSdk, list);
            CheckPuzzleType(puzzleSdk, list);
        }
        if (c is PuzzleButton button) CheckHoldButton(button, list);
        if (c is PuzzleButtonNHold nhold) {
            string g = new SerializedObject(nhold).FindProperty("group")?.stringValue ?? "";
            PuzzleSDK puzzle = PuzzleOf(nhold);
            int count = 0;
            if (puzzle != null)
                foreach (PuzzleButtonNHold other in puzzle.GetComponentsInChildren<PuzzleButtonNHold>(false))   // switched-off ones don't count
                    if ((new SerializedObject(other).FindProperty("group")?.stringValue ?? "") == g) count++;
            if (puzzle != null && count < 2) list.Add("It's the only button in its group, so holding it alone triggers it. Give other buttons the same Group.");
        }
        if (c is PuzzlePegBoard) {
            var so = new SerializedObject(c);
            SerializedProperty size = so.FindProperty("size");
            SerializedProperty from = so.FindProperty("answerFrom");
            if (size != null && from != null) {
                int slots = PuzzlePegBoardEditor.SlotsOf(size);
                SerializedProperty flapProp = so.FindProperty("answerFromFlap");
                var usedBy = new Dictionary<string, List<int>>();   // which slots use each display flap or speaker
                var usedName = new Dictionary<string, string>();
                var unset = new List<int>();                       // slots with no Answer From
                for (int i = 0; i < slots; i++) {
                    Object picked = i < from.arraySize ? from.GetArrayElementAtIndex(i).objectReferenceValue : null;
                    if (picked == null) { unset.Add(i + 1); continue; }
                    int flap = picked is PuzzleDisplay && flapProp != null && i < flapProp.arraySize ? Mathf.Max(1, flapProp.GetArrayElementAtIndex(i).intValue) : 1;
                    string key = picked.GetInstanceID() + "/" + flap;
                    if (!usedBy.TryGetValue(key, out List<int> users)) { usedBy[key] = users = new List<int>(); usedName[key] = picked is PuzzleDisplay ? picked.name + " flap " + flap : picked.name; }
                    users.Add(i + 1);
                }
                if (unset.Count > 0 && AutoAnswerDisplay(so, PuzzleOf(c)) == null)   // an empty Answer From that links itself is fine
                    list.Add($"Slot {string.Join(", ", unset)} {(unset.Count == 1 ? "has" : "have")} no Answer From, so the board can never be correct. Pick a Display or Sound Peg Answer for {(unset.Count == 1 ? "it" : "each")}.");
                foreach (var pair in usedBy)
                    if (pair.Value.Count > 1)
                        list.Add($"Slots {string.Join(", ", pair.Value)} all use '{usedName[pair.Key]}' in Answer From, so they will always need the same peg.");
            }
        }
        if (c is PuzzleCountValidator && new SerializedObject(c).FindProperty("copyValidator")?.objectReferenceValue == null) {
            var so = new SerializedObject(c);
            SerializedProperty inp = so.FindProperty("input");
            PuzzleSDK owner = PuzzleOf(c);
            int inputs = owner != null ? owner.GetComponentsInChildren<PuzzleCountInput>(true).Length : 0;
            if (inp != null && inp.objectReferenceValue == null && inputs != 1)
                list.Add(inputs == 0 ? "No input set, and there is no Count Input in the puzzle, so it will always be incorrect."
                                     : "No input set, and the puzzle has more than one Count Input, so pick one in Input or it will always be incorrect.");
        }
        if (c is PuzzleDisplay || c is PuzzlePegBoard || c is PuzzleSoundPegAnswer) CheckPile(c, list);
        if (c is PuzzleDisplay) {
            var so = new SerializedObject(c);
            SerializedProperty copy = so.FindProperty("copyDisplay");
            var source = copy != null ? copy.objectReferenceValue as PuzzleDisplay : null;
            if (source != null) {
                if (CopyLoops((PuzzleDisplay)c)) list.Add("Copy Display leads back to this display, so it will stay blank.");
                else if (PuzzleOf(source) != PuzzleOf(c)) list.Add($"Copy Display '{source.name}' is in another puzzle, so this display can't follow it.");
            }
        }
        if (c is PuzzleValidator vd) {
            var source = new SerializedObject(vd).FindProperty("copyValidator")?.objectReferenceValue as PuzzleValidator;
            if (source != null) {
                if (source == vd) list.Add("Copy Validator is set to self. This does nothing.");
                else if (ValidatorCopyLoops(vd)) list.Add("Copy Validator leads back to this validator, so the link is cut in the game.");
                else if (PuzzleOf(source) != PuzzleOf(c)) list.Add($"Copy Validator '{source.name}' is in another puzzle, so it can't win this one.");
            }
        }
        if (c is PuzzleKeyDispenser) {
            var so = new SerializedObject(c);
            SerializedProperty kind = so.FindProperty("keyType");
            if (kind != null && kind.enumValueIndex == (int)PuzzleKeyType.Normal) {
                int count = 0;
                var seen = new HashSet<PuzzleKeyCutter>();
                PuzzleKeyCutter at = so.FindProperty("firstCutter").objectReferenceValue as PuzzleKeyCutter;
                while (at != null && seen.Add(at)) {
                    count++;
                    SerializedProperty next = new SerializedObject(at).FindProperty("nextCutter");
                    at = next != null ? next.objectReferenceValue as PuzzleKeyCutter : null;
                }
                if (count != 5)
                    list.Add("A Normal key needs exactly 5 Key Cutters in a row (First Cutter, then each cutter's Next Cutter), but " + count + " are linked. The key won't work unless it is fully cut.");
            }
        }
        if (c is PuzzleCueCardPrinter) {
            SerializedProperty cards = new SerializedObject(c).FindProperty("cards");
            for (int i = 0; i < cards.arraySize; i++) {
                Component card = cards.GetArrayElementAtIndex(i).objectReferenceValue as Component;
                if (card == null) continue;
                if (new SerializedObject(card).FindProperty("itemType").intValue != (int)PuzzleVanillaItemType.CueCard) list.Add("'" + card.name + "' isn't a Cue Card. Set its Item to Cue Card, other items don't fit in the printer.");
                else if (PuzzleOf(c) != PuzzleOf(card)) list.Add("Card '" + card.name + "' is in another puzzle, so it can't be printed here.");
            }
        }

        if (c is PuzzleHook) {
            var so = new SerializedObject(c);
            SerializedProperty hung = so.FindProperty("defaultItem");
            UnityEngine.Object given = hung != null ? hung.objectReferenceValue : null;
            if (given != null && !(given is PuzzleVanillaItem) && !(given is PuzzleItem))
                list.Add("Default Item must be a Vanilla Item or a Custom Item. '" + given.name + "' is neither, so the hook will start empty.");
            else if (given != null && PuzzleOf(c) != PuzzleOf((Component)given))
                list.Add("Default Item '" + given.name + "' is in another puzzle, so it can't be hung on this hook.");
        }
        if (c is PuzzleSwitch toggle) CheckPair(toggle, "onTurnedOn", "On Turned On", "onTurnedOff", "On Turned Off", list, IsTwoState);

        if (c is AudioSource audio && audio.maxDistance > LargeAudioDistance)
            list.Add($"Max Distance is {audio.maxDistance:0} m, which is very large. Puzzle sounds are 3D in-game, so this carries far across the map.");

        return list;
    }

    // A Puzzle rewards one gourd (one vice or one box, one pillow) in each lobby size; a Tower holds gourds (1+ plinths).
    // The counts leave out what a PuzzleHider switches off in that size, so a puzzle can hold one version per lobby size.
    // Checked with accessibility mode off and on, since a Hider can leave things out when it is on.
    private static void CheckPuzzleType(PuzzleSDK sdk, List<string> list) {
        SerializedProperty type = new SerializedObject(sdk).FindProperty("puzzleType");
        if (type == null) return;
        if (type.enumValueIndex == (int)PuzzleType.Puzzle) {
            List<string> off = GourdProblems(sdk, false), on = GourdProblems(sdk, true);
            foreach (string problem in off) list.Add(on.Contains(problem) ? problem : "With accessibility mode off: " + problem);
            foreach (string problem in on) if (!off.Contains(problem)) list.Add("With accessibility mode on: " + problem);
        } else if (type.enumValueIndex == (int)PuzzleType.Tower) {
            int plinths = 0;
            foreach (PuzzleGourdPlinth gp in sdk.GetComponentsInChildren<PuzzleGourdPlinth>(true)) {
                SerializedProperty sz = new SerializedObject(gp).FindProperty("size");
                plinths += PuzzleGourdPlinth.SlotsFor(sz != null && sz.propertyType == SerializedPropertyType.Enum ? (PuzzleGourdPlinthSize)sz.enumValueIndex : PuzzleGourdPlinthSize.One);
            }
            if (plinths < 1) list.Add("Puzzle Type is Tower, so it needs at least one gourd plinth.");
        }
    }

    // The gourd problems of a puzzle with accessibility mode on or off, each with the lobby sizes that have it
    private static List<string> GourdProblems(PuzzleSDK sdk, bool accessibilityOn) {
        var list = new List<string>();
        var sizesOf = new Dictionary<string, List<int>>();   // each problem, and the lobby sizes that have it
        for (int n = 2; n <= 4; n++) {
            int vices = ShownIn<PuzzleGourdVice>(sdk, n, accessibilityOn);
            int pillows = ShownIn<PuzzlePillow>(sdk, n, accessibilityOn);
            int boxes = ShownIn<PuzzleBox>(sdk, n, accessibilityOn);
            int parcels = ParcelsShownIn(sdk, n, accessibilityOn);
            var problems = new List<string>();
            if (vices == 0 && boxes == 0 && parcels == 0) problems.Add("Puzzle Type is Puzzle, so it needs a PuzzleGourdVice, a PuzzleBox or a Gourd Parcel (a Vanilla Item) to hold its gourd.");
            else if (vices > 0 && boxes > 0) problems.Add("This puzzle has both a PuzzleGourdVice and a PuzzleBox. A puzzle only has one gourd, so only the vice's gourd is used and the box stays empty. Remove one of them.");
            else if (vices > 0 && parcels > 0) problems.Add("This puzzle has both a PuzzleGourdVice and a Gourd Parcel. A puzzle only has one gourd, so only the vice's gourd is used and the parcel stays empty.");
            else if (boxes > 0 && parcels > 0) problems.Add("This puzzle has both a PuzzleBox and a Gourd Parcel. A puzzle only has one gourd, so only the box holds it and the parcel stays empty.");
            else if (vices > 1) problems.Add($"This puzzle has {vices} PuzzleGourdVices, but a puzzle only has one gourd. Keep one.");
            else if (parcels > 1) problems.Add($"This puzzle has {parcels} Gourd Parcels, but a puzzle only has one gourd, so only the first parcel holds it and the others are empty.");
            if (pillows != 1) problems.Add($"Puzzle Type is Puzzle, so it needs exactly one PuzzlePillow (it has {pillows}).");
            foreach (string problem in problems) {
                if (!sizesOf.TryGetValue(problem, out List<int> sizes)) sizesOf[problem] = sizes = new List<int>();
                sizes.Add(n);
            }
        }
        foreach (var pair in sizesOf)
            list.Add(pair.Value.Count == 3 ? pair.Key : $"In {string.Join(" and ", pair.Value)}-player lobbies: {pair.Key}");
        return list;
    }

    // How many T of the puzzle a lobby of n players keeps: no PuzzleHider on them or above them hides it there
    // Vanilla Items set to Gourd Parcel
    private static int ParcelCount(PuzzleVanillaItem[] items) {
        int count = 0;
        foreach (PuzzleVanillaItem item in items) {
            SerializedProperty type = new SerializedObject(item).FindProperty("itemType");
            if (type != null && type.enumValueIndex >= 0 && type.enumValueIndex < type.enumNames.Length && type.enumNames[type.enumValueIndex] == "GourdParcel") count++;
        }
        return count;
    }

    private static int ParcelsShownIn(PuzzleSDK sdk, int n, bool accessibilityOn) {
        int count = 0;
        foreach (PuzzleVanillaItem item in sdk.GetComponentsInChildren<PuzzleVanillaItem>(true)) {
            SerializedProperty type = new SerializedObject(item).FindProperty("itemType");
            if (type == null || type.enumValueIndex < 0 || type.enumValueIndex >= type.enumNames.Length || type.enumNames[type.enumValueIndex] != "GourdParcel") continue;
            bool shown = true;
            foreach (PuzzleHider h in item.GetComponentsInParent<PuzzleHider>(true))
                if (!h.ShowsIn(n, accessibilityOn)) shown = false;
            if (shown) count++;
        }
        return count;
    }

    private static int ShownIn<T>(PuzzleSDK sdk, int n, bool accessibilityOn) where T : Component {
        int count = 0;
        foreach (T c in sdk.GetComponentsInChildren<T>(true)) {
            bool shown = true;
            foreach (PuzzleHider h in c.GetComponentsInParent<PuzzleHider>(true))
                if (!h.ShowsIn(n, accessibilityOn)) shown = false;
            if (shown) count++;
        }
        return count;
    }

    // ---- Event wiring ----
    // The persistent calls of a UnityEvent field: (target, method name)
    private static List<(Object target, string method)> Calls(Component c, string eventField) {
        var list = new List<(Object, string)>();
        var so = new SerializedObject(c);
        SerializedProperty calls = so.FindProperty(eventField + ".m_PersistentCalls.m_Calls");
        if (calls == null || !calls.isArray) return list;
        for (int i = 0; i < calls.arraySize; i++) {
            SerializedProperty call = calls.GetArrayElementAtIndex(i);
            Object target = call.FindPropertyRelative("m_Target")?.objectReferenceValue;
            string method = call.FindPropertyRelative("m_MethodName")?.stringValue;
            if (target != null && !string.IsNullOrEmpty(method)) list.Add((target, method + ArgumentOf(call)));
        }
        return list;
    }

    // The call's argument, so SetColor(red) and SetColor(blue) count as different calls
    private static string ArgumentOf(SerializedProperty call) {
        SerializedProperty args = call.FindPropertyRelative("m_Arguments");
        SerializedProperty mode = call.FindPropertyRelative("m_Mode");
        if (args == null || mode == null) return "";
        switch (mode.intValue) {
            case 2: return "(" + args.FindPropertyRelative("m_ObjectArgument")?.objectReferenceValue + ")";   // object
            case 3: return "(" + args.FindPropertyRelative("m_IntArgument")?.intValue + ")";
            case 4: return "(" + args.FindPropertyRelative("m_FloatArgument")?.floatValue + ")";
            case 5: return "(" + args.FindPropertyRelative("m_StringArgument")?.stringValue + ")";
            case 6: return "(" + args.FindPropertyRelative("m_BoolArgument")?.boolValue + ")";
            default: return "";
        }
    }

    private static string Label(Object o) => o is Component comp ? $"'{comp.name}' ({comp.GetType().Name})" : $"'{o.name}'";

    private static bool CountValidatorCopyLoops(PuzzleCountValidator start) {
        var seen = new HashSet<PuzzleCountValidator> { start };
        PuzzleCountValidator cur = start;
        while (true) {
            var next = new SerializedObject(cur).FindProperty("copyValidator")?.objectReferenceValue as PuzzleCountValidator;
            if (next == null) return false;
            if (!seen.Add(next)) return true;
            cur = next;
        }
    }

    private static bool ValidatorCopyLoops(PuzzleValidator start) {
        var seen = new HashSet<PuzzleValidator> { start };
        PuzzleValidator cur = start;
        while (true) {
            var next = new SerializedObject(cur).FindProperty("copyValidator")?.objectReferenceValue as PuzzleValidator;
            if (next == null) return false;
            if (!seen.Add(next)) return true;
            cur = next;
        }
    }

    // Follows Copy Display from this display; true if it comes back to the start (or never ends)
    private static bool CopyLoops(PuzzleDisplay start) {
        var seen = new HashSet<PuzzleDisplay> { start };
        PuzzleDisplay cur = start;
        while (true) {
            SerializedProperty copy = new SerializedObject(cur).FindProperty("copyDisplay");
            var next = copy != null ? copy.objectReferenceValue as PuzzleDisplay : null;
            if (next == null) return false;
            if (!seen.Add(next)) return true;
            cur = next;
        }
    }

    // Displays and sound answers each take a different tile from the puzzle's pile when it starts. With a Peg Board
    // that is only solvable if the puzzle has at least one tile for each (displays that copy another don't count).
    private static void CheckPile(Component c, List<string> list) {
        PuzzleSDK puzzle = PuzzleOf(c);
        if (puzzle == null || puzzle.GetComponentInChildren<PuzzlePegBoard>(true) == null) return;

        int displays = 0;   // flaps: a display with three flaps takes three tiles
        foreach (PuzzleDisplay d in puzzle.GetComponentsInChildren<PuzzleDisplay>(true)) {
            var dso = new SerializedObject(d);
            if (dso.FindProperty("copyDisplay")?.objectReferenceValue == null) displays += PuzzleDisplayEditor.FlapsOf(dso.FindProperty("size"));
        }
        int tiles = puzzle.GetComponentsInChildren<PuzzlePegTile>(true).Length;
        if (!(c is PuzzleSoundPegAnswer) && tiles < displays)
            list.Add($"{tiles} tile{(tiles == 1 ? "" : "s")} for {displays} display flap{(displays == 1 ? "" : "s")}: {displays - tiles} flap{(displays - tiles == 1 ? "" : "s")} will be blank and the puzzle can't be solved. Add more Peg Tiles, or make a display copy another.");

        int speakers = puzzle.GetComponentsInChildren<PuzzleSoundPegAnswer>(true).Length;
        int pegs = puzzle.GetComponentsInChildren<PuzzleSoundPeg>(true).Length;
        if (!(c is PuzzleDisplay) && speakers > 0 && pegs < speakers)
            list.Add($"{pegs} sound peg{(pegs == 1 ? "" : "s")} for {speakers} answer speaker{(speakers == 1 ? "" : "s")}: {speakers - pegs} speaker{(speakers - pegs == 1 ? "" : "s")} will stay silent and the puzzle can't be solved. Add more Sound Pegs.");
    }

    // A door or light set in On Puzzle Start should be put back in On Puzzle Stop (which also runs
    // at spawn), and the other way round; otherwise it keeps the other state after a restart.
    private static void CheckStartStop(PuzzleSDK sdk, List<string> list) {
        var start = new Dictionary<Object, HashSet<string>>();
        var stop = new Dictionary<Object, HashSet<string>>();
        System.Func<Object, bool> doorOrLight = o => o is PuzzleDoor || o is PuzzleLight;
        Collect(sdk, "onPuzzleStart", doorOrLight, start);
        Collect(sdk, "onPuzzleStop", doorOrLight, stop);
        foreach (var kv in start) {
            if (!stop.TryGetValue(kv.Key, out HashSet<string> other))
                list.Add($"On Puzzle Start changes {Label(kv.Key)}, but On Puzzle Stop never sets it back, so it stays that way after the puzzle stops.");
            else if (kv.Value.SetEquals(other) && !kv.Value.Contains("Toggle"))
                list.Add($"On Puzzle Start and On Puzzle Stop both call {string.Join(", ", kv.Value)} on {Label(kv.Key)}, so it never changes. One of them probably needs the opposite call.");
        }
        foreach (Object t in stop.Keys)
            if (!start.ContainsKey(t))
                list.Add($"On Puzzle Stop sets {Label(t)}, but On Puzzle Start never changes it. If it should change while the puzzle runs, add it to On Puzzle Start too.");
    }

    // Objects with an on/off (or open/closed) state that events usually set both ways
    private static bool IsTwoState(Object o) =>
        o is PuzzleDoor || o is PuzzleLight || o is PuzzleBox || o is PuzzleGourdPlinth || o is PuzzleSoundProof;

    // Two events that undo each other (on/off, pressed/released): an object changed by one of
    // them should be set back by the other
    private static void CheckPair(Component c, string eventA, string labelA, string eventB, string labelB,
                                  List<string> list, System.Func<Object, bool> include) {
        var a = new Dictionary<Object, HashSet<string>>();
        var b = new Dictionary<Object, HashSet<string>>();
        Collect(c, eventA, include, a);
        Collect(c, eventB, include, b);
        foreach (var kv in a) {
            if (!b.TryGetValue(kv.Key, out HashSet<string> other))
                list.Add($"{labelA} changes {Label(kv.Key)}, but {labelB} never sets it back.");
            else if (kv.Value.SetEquals(other) && !kv.Value.Contains("Toggle"))
                list.Add($"{labelA} and {labelB} both call {string.Join(", ", kv.Value)} on {Label(kv.Key)}, so it never changes back. One of them probably needs the opposite call.");
        }
        foreach (var kv in b)
            if (!a.ContainsKey(kv.Key)) list.Add($"{labelB} changes {Label(kv.Key)}, but {labelA} never sets it back.");
    }

    private static void Collect(Component c, string eventField, System.Func<Object, bool> include, Dictionary<Object, HashSet<string>> into) {
        foreach (var call in Calls(c, eventField)) {
            if (!include(call.target) || call.method == "HoldToOpen") continue;
            if (!into.TryGetValue(call.target, out HashSet<string> set)) into[call.target] = set = new HashSet<string>();
            set.Add(call.method);
        }
    }

    // A hold button that calls Open() leaves the door/box/plinth open after it is let go, unless
    // On Released closes it
    private static void CheckHoldButton(PuzzleButton button, List<string> list) {
        var closed = new HashSet<Object>();
        foreach (var call in Calls(button, "onReleased")) if (call.method == "Close") closed.Add(call.target);
        var warned = new HashSet<Object>();
        foreach (var call in Calls(button, "onPressed")) {
            if (call.method != "Open" || closed.Contains(call.target) || !warned.Add(call.target)) continue;
            if (call.target is PuzzleBox || call.target is PuzzleGourdPlinth)
                list.Add($"On Pressed calls Open() on {Label(call.target)}, which stays open after the button is let go. Use HoldToOpen() instead, or add Close() to On Released.");
            else if (call.target is PuzzleDoor)
                list.Add($"On Pressed calls Open() on {Label(call.target)}, which stays open after the button is let go. Add Close() to On Released if it should close again.");
        }
        // Lights and soundproof walls switched while held should switch back on release
        CheckPair(button, "onPressed", "On Pressed", "onReleased", "On Released", list,
                  o => o is PuzzleLight || o is PuzzleSoundProof);
    }

    // A renderer with Game Materials (BigPuzzleSDK/Materials). In-game the mod paints its mesh for each one
    // that isn't glass, as GameMaterials.ApplyTo does: so the renderer needs a readable mesh.
    private static void CheckGameMaterials(Renderer r, List<string> list) {
        Material[] mats = r.sharedMaterials;
        var looks = new string[mats.Length];   // per slot: what the mod paints its submesh with, or null
        bool paints = false;
        for (int i = 0; i < mats.Length; i++) {
            if (!GameMaterialLooks.TryGetType(mats[i], out GameMaterialType type)) continue;
            GameMaterialLook look = GameMaterialLooks.Of(type);
            if (!look.paints) continue;
            looks[i] = type + " " + GameMaterialLooks.PaintFor(look, mats[i].GetColor(GameMaterialLooks.ColorProperty));
            paints = true;
        }
        if (!paints) return;
        MeshFilter filter = r is MeshRenderer ? r.GetComponent<MeshFilter>() : null;
        Mesh mesh = filter != null ? filter.sharedMesh : null;
        if (mesh == null) {
            list.Add("Game Materials other than glass need a Mesh Renderer with a mesh. In-game this renderer keeps the SDK's materials.");
            return;
        }
        if (!mesh.isReadable) {
            list.Add($"The mesh '{mesh.name}' isn't readable, so in-game it keeps the SDK's materials. Turn on Read/Write in its model's import settings.");
            return;
        }
        // The mod paints each vertex once: a vertex that two submeshes with different paint share gets one of them
        var owner = new string[mesh.vertexCount];
        for (int s = 0; s < mats.Length && s < mesh.subMeshCount; s++) {
            if (looks[s] == null) continue;
            foreach (int v in mesh.GetIndices(s)) {
                if (owner[v] != null && owner[v] != looks[s]) {
                    list.Add($"The mesh '{mesh.name}' shares vertices between submeshes with different Game Materials, so their edges blend in-game. Turn off Weld Vertices in its model's import settings.");
                    return;
                }
                owner[v] = looks[s];
            }
        }
    }

    private static bool Bool(SerializedObject so, string name) {
        SerializedProperty p = so.FindProperty(name);
        return p != null && p.boolValue;
    }

    // ---- A whole puzzle (export) ----
    // Everything inside the puzzle, plus SDK components in the same scene that are outside every puzzle
    internal static List<Issue> ForPuzzle(PuzzleSDK puzzle) {
        var issues = new List<Issue>();
        if (puzzle == null) return issues;
        GameObject root = puzzle.gameObject;

        foreach (PuzzleSDK other in root.GetComponentsInChildren<PuzzleSDK>(true))
            if (other != puzzle)
                issues.Add(new Issue { context = other, message = $"'{other.name}' has a second PuzzleSDK inside this puzzle. Use one PuzzleSDK per puzzle." });

        foreach (Component c in root.GetComponentsInChildren<Component>(true)) {
            if (c == null || (c is PuzzleSDK && c != puzzle)) continue;   // nested puzzles are reported above
            foreach (string m in For(c)) issues.Add(new Issue { context = c, message = $"'{c.name}' ({c.GetType().Name}): {m}" });
        }

        if (root.scene.IsValid()) {
            foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (mb == null || mb.gameObject.scene != root.scene || !IsSdkComponent(mb) || PuzzleOf(mb) != null) continue;
                issues.Add(new Issue { context = mb, message = $"'{mb.name}' ({mb.GetType().Name}) is outside every puzzle in the scene, so it won't be exported." });
            }
        }
        return issues;
    }

    private static void CheckPressInOrder(Component c, List<string> list) {
        var so = new SerializedObject(c);
        SerializedProperty lights = so.FindProperty("lights"), buttons = so.FindProperty("buttons"), bars = so.FindProperty("progressBars");
        int n = Mathf.Max(lights.arraySize, buttons.arraySize);
        if (n == 0) list.Add("No pairs. Add at least one Light and Button.");
        SerializedProperty timed = so.FindProperty("holdAtEnd");
        for (int i = 0; i < n; i++) {
            Object l = i < lights.arraySize ? lights.GetArrayElementAtIndex(i).objectReferenceValue : null;
            Object b = i < buttons.arraySize ? buttons.GetArrayElementAtIndex(i).objectReferenceValue : null;
            if (l == null && b == null) list.Add($"Pair {i + 1} is empty.");
            else if (l == null) list.Add($"Pair {i + 1} has no Light.");
            else if (b == null) list.Add($"Pair {i + 1} has no Button.");
            if (timed != null && timed.boolValue && b is PuzzlePokeButton) list.Add($"Pair {i + 1} uses a Poke Button, which can't be held. Use a Hold Button or Presence Sensor in Hold At End mode.");
            for (int j = 0; j < i; j++) {
                Object l2 = j < lights.arraySize ? lights.GetArrayElementAtIndex(j).objectReferenceValue : null;
                Object b2 = j < buttons.arraySize ? buttons.GetArrayElementAtIndex(j).objectReferenceValue : null;
                if (l != null && l == l2) list.Add($"Pairs {j + 1} and {i + 1} use the same Light.");
                if (b != null && b == b2) list.Add($"Pairs {j + 1} and {i + 1} use the same Button, so one press counts for both.");
            }
        }
        bool anyBar = false;
        for (int i = 0; i < bars.arraySize; i++) if (bars.GetArrayElementAtIndex(i).objectReferenceValue != null) anyBar = true;
        if (!anyBar) list.Add("No Progress Bar, so presses fill nothing and it can never finish. Add at least one.");
    }

    // ---- Inspector ----
    // The component's [PuzzleInfo] description, as an info box
    internal static void DrawInfo(Component c) {
        if (c == null) return;
        var info = (PuzzleInfoAttribute)System.Attribute.GetCustomAttribute(c.GetType(), typeof(PuzzleInfoAttribute));
        if (info != null && !string.IsNullOrEmpty(info.text)) EditorGUILayout.HelpBox(info.text, MessageType.Info);
    }

    // ---- Links that fill themselves in ----
    // A reference left empty is filled in by the mod when the puzzle has exactly one possible target.
    // Each entry says what a field was linked to; shown with a green tick. (Keep in step with AutoLink in the mod's Plugin.cs.)
    internal static List<string> AutoLinks(Component c) {
        var list = new List<string>();
        if (c == null) return list;
        PuzzleSDK puzzle = PuzzleOf(c);
        if (puzzle == null) return list;
        var so = new SerializedObject(c);

        if (c is PuzzleCountValidator && IsEmpty(so, "input")) {
            PuzzleCountInput[] inputs = puzzle.GetComponentsInChildren<PuzzleCountInput>(true);
            if (inputs.Length == 1) list.Add($"Input is linked to Count Input '{inputs[0].name}' automatically.");
        }
        if (c is PuzzlePegBoard && IsEmpty(so, "validator")) {
            var validators = new List<PuzzleValidator>();
            foreach (PuzzleValidator v in puzzle.GetComponentsInChildren<PuzzleValidator>(true))
                if (new SerializedObject(v).FindProperty("copyValidator")?.objectReferenceValue == null) validators.Add(v);
            if (validators.Count == 1) list.Add($"Validator is linked to '{validators[0].name}' automatically.");
        }
        if (c is PuzzlePegBoard) {
            PuzzleDisplay match = AutoAnswerDisplay(so, puzzle);
            if (match != null) list.Add($"Answer From is linked to Display '{match.name}' automatically (slot 1 follows flap 1, and so on).");
        }
        return list;
    }

    // The Display a Peg Board's empty Answer From is linked to automatically in-game (null: none).
    // Must match the rule in Plugin.cs: one Peg Board, and exactly one Display with as many flaps as slots.
    private static PuzzleDisplay AutoAnswerDisplay(SerializedObject boardSo, PuzzleSDK puzzle) {
        if (puzzle == null || !PuzzlePegBoardEditor.AnswerFromEmpty(boardSo)) return null;
        if (puzzle.GetComponentsInChildren<PuzzlePegBoard>(true).Length != 1) return null;
        int slots = PuzzlePegBoardEditor.SlotsOf(boardSo.FindProperty("size"));
        PuzzleDisplay match = null;
        int matches = 0;
        foreach (PuzzleDisplay d in puzzle.GetComponentsInChildren<PuzzleDisplay>(true))
            if (PuzzleDisplayEditor.EffectiveFlaps(d) == slots) { match = d; matches++; }
        return matches == 1 ? match : null;
    }

    private static bool IsEmpty(SerializedObject so, string field) {
        SerializedProperty p = so.FindProperty(field);
        return p != null && p.objectReferenceValue == null;
    }

    // An info box with a green tick
    internal static void DrawLinked(string message) {
        var content = new GUIContent(" " + message, EditorGUIUtility.IconContent("TestPassed").image);
        GUIStyle style = new GUIStyle(EditorStyles.helpBox) { wordWrap = true, richText = false, fontSize = EditorStyles.label.fontSize };
        EditorGUILayout.LabelField(content, style);
    }

    // Known limits and bugs of a component. Shown on the component only, never in the export list.
    internal static List<string> Notices(Component c) {
        var list = new List<string>();
        if (c == null) return list;
        const string issue = " Submit an issue on GitHub if you want this changed.";
        if (c is PuzzleFireworkLauncher fireworkNotice) {
            SerializedProperty launcherKind = new SerializedObject(fireworkNotice).FindProperty("launcherType");
            if (launcherKind == null || launcherKind.enumValueIndex == 0) list.Add("Known bug: incorrect particles spawn. (The Firework type is a different launcher.)");
        }
        if (c is PuzzleSoundPeg)
            list.Add("Not accepted by vanilla peg boards.");
        if (c is PuzzleVanillaItem) {
            SerializedProperty type = new SerializedObject(c).FindProperty("itemType");
            string kind = type != null && type.enumValueIndex >= 0 && type.enumValueIndex < type.enumNames.Length ? type.enumNames[type.enumValueIndex] : "";
            if (kind == "FlareGun") list.Add("Known bug: incorrect particles spawn.");
            if (kind == "Torch") list.Add("Known bug: late joiners see an incorrect state in rare cases.");
            if (kind == "CannonBall") list.Add("Does not work in vanilla goals." + issue);
        }
        if (c is PuzzleLight) {
            var so = new SerializedObject(c);
            SerializedProperty type = so.FindProperty("type");
            SerializedProperty color = so.FindProperty("color");
            bool spotlightBlack = type != null && type.enumValueIndex >= 0 && type.enumValueIndex < type.enumNames.Length && type.enumNames[type.enumValueIndex] == "Spotlight_Black";
            if (!spotlightBlack && color != null && color.colorValue != Color.white)
                list.Add("The colour option is only optimized for Spotlight_Black.");
        }
        return list;
    }

    internal static void DrawHelpBoxes(Component c) {
        foreach (string m in AutoLinks(c)) DrawLinked(m);
        foreach (string m in For(c)) EditorGUILayout.HelpBox(m, MessageType.Warning);
        foreach (string m in Notices(c)) EditorGUILayout.HelpBox(m, MessageType.Warning);
    }
}

// Default Inspector plus the warnings above, for every SDK component without its own Inspector
internal class PuzzleComponentEditor : Editor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        DrawDefaultInspector();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}

[CustomEditor(typeof(PuzzleSDK))] internal class PuzzleSDKEditor : PuzzleComponentEditor {
    public override void OnInspectorGUI() {
        base.OnInspectorGUI();
        if (PuzzleChecks.ExtraInspector != null) { EditorGUILayout.Space(); PuzzleChecks.ExtraInspector((PuzzleSDK)target); }
    }
}
[CustomEditor(typeof(PuzzleStartSwitch))] internal class PuzzleStartSwitchEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleLiveSignal))] internal class PuzzleLiveSignalEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleVanillaObject))] internal class PuzzleVanillaObjectEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleButton))] internal class PuzzleButtonEditor : PuzzleComponentEditor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty style = serializedObject.FindProperty("style");
        EditorGUILayout.PropertyField(style);
        if (style.enumValueIndex == (int)PuzzleButtonStyle.BrakeLever) {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("standColor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("handleColor"));
        } else {
            SerializedProperty color = serializedObject.FindProperty("buttonColor");
            EditorGUILayout.PropertyField(color, new GUIContent("Color", color.tooltip));
        }
        DrawPropertiesExcluding(serializedObject, "m_Script", "style", "buttonColor", "standColor", "handleColor");
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}
// Shows which screens use this button as their Poke Button (they call Check() on a press and switch it on and off)
[CustomEditor(typeof(PuzzlePokeButton))] internal class PuzzlePokeButtonEditor : PuzzleComponentEditor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        var notes = new System.Collections.Generic.List<string>();
        foreach (MonoBehaviour screen in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) {
            if (!(screen is PuzzleValidator) && !(screen is PuzzleCountValidator)) continue;
            SerializedProperty p = new SerializedObject(screen).FindProperty("pokeButton");
            if (p == null || p.objectReferenceValue != target) continue;
            notes.Add("Linked to " + screen.GetType().Name.Replace("Puzzle", "") + " '" + screen.name + "': pressing this calls its Check() (no event needed), and the button turns on and off with that screen. Auto Enable Seconds is locked at 0 because the screen re-arms the button itself.");
        }
        bool linked = notes.Count > 0;

        serializedObject.Update();
        SerializedProperty it = serializedObject.GetIterator();
        // Saves On Reload needs Auto Enable Seconds at 0, so turning it on locks Auto Enable Seconds at 0. A button linked to a screen can't save (the screen re-arms it).
        bool saves = !linked && serializedObject.FindProperty("savesOnReload").boolValue;
        for (bool enter = true; it.NextVisible(enter); enter = false) {
            bool locked = it.propertyPath == "m_Script" || ((linked || saves) && it.propertyPath == "autoEnableSeconds") || (linked && it.propertyPath == "savesOnReload");
            if ((linked || saves) && it.propertyPath == "autoEnableSeconds") it.floatValue = 0f;
            if (linked && it.propertyPath == "savesOnReload") it.boolValue = false;
            using (new EditorGUI.DisabledScope(locked)) EditorGUILayout.PropertyField(it, true);
        }
        serializedObject.ApplyModifiedProperties();
        if (saves) EditorGUILayout.HelpBox("Auto enable seconds must be 0 (disabled) if saves on reload is enabled", MessageType.Info);
        foreach (string n in notes) EditorGUILayout.HelpBox(n, MessageType.Info);
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}
[CustomEditor(typeof(PuzzleSwitch))] internal class PuzzleSwitchEditor : PuzzleComponentEditor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty style = serializedObject.FindProperty("style"), color = serializedObject.FindProperty("trainColor");
        EditorGUILayout.PropertyField(style);
        if (style.enumValueIndex == (int)PuzzleSwitchStyle.TrainSwitch) EditorGUILayout.PropertyField(color, new GUIContent("Color", color.tooltip));
        DrawPropertiesExcluding(serializedObject, "m_Script", "style", "trainColor");
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}
[CustomEditor(typeof(PuzzleSimPressSwitch))] internal class PuzzleSimPressSwitchEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleDoor))] internal class PuzzleDoorEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleBox))] internal class PuzzleBoxEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleGourdPlinth))] internal class PuzzleGourdPlinthEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleGourdVice))] internal class PuzzleGourdViceEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleMine))] internal class PuzzleMineEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleCounter))] internal class PuzzleCounterEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleMineField))] internal class PuzzleMineFieldEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleConfetti))] internal class PuzzleConfettiEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzlePillow))] internal class PuzzlePillowEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleSkipBoard))] internal class PuzzleSkipBoardEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleTelescope))] internal class PuzzleTelescopeEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleSeat))] internal class PuzzleSeatEditor : PuzzleComponentEditor { }
// The wear settings only show while Worn On is set, Remove On Rejoin only for the head, and Socket Pivot only with an Item Socket
[CustomEditor(typeof(PuzzleItem))] internal class PuzzleItemEditor : PuzzleComponentEditor {
    // Set by Editor/ItemPoser.cs. The last text is the pivot's field name
    internal static System.Action<PuzzleItem, string> TogglePose;
    internal static System.Func<PuzzleItem, string, bool> IsPosing;
    private string asked;

    // A pivot on one line: its name, the button, then the slot
    private void PivotLine(SerializedProperty it, GUIContent label) {
        var item = (PuzzleItem)target;
        string pivot = it.propertyPath;
        Rect line = EditorGUILayout.GetControlRect();
        label = EditorGUI.BeginProperty(line, label, it);
        Rect slot = EditorGUI.PrefixLabel(line, label);
        int indent = EditorGUI.indentLevel;
        EditorGUI.indentLevel = 0;
        if (TogglePose != null && !EditorUtility.IsPersistent(item)) {
            bool socket = pivot == "socketPivot";
            string text = IsPosing(item, pivot) ? "Done" : socket ? "Adjust Socket Pivot" : pivot == "wearPivot" ? "Adjust Wear Pivot" : "Adjust Held Pivot";
            string tip = socket ? "Shows a player in the Scene view wearing this item, with a walkie talkie in its socket: move and turn the walkie talkie until it looks right."
                : "Shows a player in the Scene view with this item on them: move and turn the item until it looks right.";
            if (GUI.Button(new Rect(slot.x, slot.y, 130f, slot.height), new GUIContent(text, tip))) asked = pivot;
            slot.xMin += 134f;
        }
        EditorGUI.PropertyField(slot, it, GUIContent.none);
        EditorGUI.indentLevel = indent;
        EditorGUI.EndProperty();
    }

    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty it = serializedObject.GetIterator();
        for (bool enter = true; it.NextVisible(enter); enter = false) {
            string p = it.propertyPath;
            bool nested = p == "wearPivot" || p == "disableCollidersWhileWorn" || p == "removeOnRejoin" || p == "itemSocket" || p == "socketPivot";
            if ((nested || p == "onPutOn" || p == "onTakenOff") && serializedObject.FindProperty("wornOn").enumValueIndex == 0) continue;
            if (p == "removeOnRejoin" && serializedObject.FindProperty("wornOn").enumValueIndex != 1) continue;
            if (p == "socketPivot" && serializedObject.FindProperty("itemSocket").enumValueIndex == 0) continue;
            int indent = EditorGUI.indentLevel;
            if (nested) EditorGUI.indentLevel += p == "socketPivot" ? 2 : 1;
            // The fields keep their names: old puzzles use them
            var label = new GUIContent(p == "pivot" ? "Held Pivot" : p == "useAnimation" ? "Animations" : it.displayName, it.tooltip);
            if (p == "pivot" || p == "wearPivot" || p == "socketPivot") PivotLine(it, label);
            else using (new EditorGUI.DisabledScope(p == "m_Script")) EditorGUILayout.PropertyField(it, label, true);
            EditorGUI.indentLevel = indent;
        }
        serializedObject.ApplyModifiedProperties();
        if (asked != null) { string pivot = asked; asked = null; TogglePose((PuzzleItem)target, pivot); }
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}
[CustomEditor(typeof(PuzzleHook))] internal class PuzzleHookEditor : PuzzleComponentEditor { }
// The sign's text keeps up with the board: when Size changes, the text box (the TextMeshPro child) is resized and moved to match,
// if it still sits where the editor put it. "Fix text to board" does it by hand whatever the box was.
[CustomEditor(typeof(PuzzleSign))]
internal class PuzzleSignEditor : PuzzleComponentEditor {
    // Where the text box sits on a board of this size: the game's box (0.70 x 1.00) at the game's spot, stretched with the board
    private static void BoxFor(Vector2 size, out Vector2 box, out Vector3 position) {
        box = new Vector2(0.70f * Mathf.Abs(size.x), 1.00f * Mathf.Abs(size.y));
        position = new Vector3(0.01f * size.x, 0.05f * size.y, -0.025f);
    }

    // The sign's text: its first TextMeshPro child (found by name: this assembly doesn't reference TextMesh Pro)
    private static RectTransform TextOf(Component sign) {
        foreach (Transform t in sign.GetComponentsInChildren<Transform>(true))
            if (t != sign.transform && t.GetComponent("TextMeshPro") != null) return t as RectTransform;
        return null;
    }

    // Moves the text from the box that fitted 'from' to the one that fits 'to'. Unless 'force', only if it is still where the editor put it.
    private static bool Fit(Component sign, Vector2 from, Vector2 to, bool force) {
        RectTransform rt = TextOf(sign);
        if (rt == null) return false;
        BoxFor(from, out Vector2 oldBox, out Vector3 oldPosition);
        if (!force && ((rt.sizeDelta - oldBox).sqrMagnitude > 0.0001f || (rt.localPosition - oldPosition).sqrMagnitude > 0.0001f)) return false;
        BoxFor(to, out Vector2 box, out Vector3 position);
        Undo.RecordObject(rt, "Fit sign text");
        rt.sizeDelta = box;
        rt.localPosition = position;
        EditorUtility.SetDirty(rt);
        return true;
    }

    public override void OnInspectorGUI() {
        serializedObject.Update();
        SerializedProperty sizeProp = serializedObject.FindProperty("size");
        Vector2 before = sizeProp != null ? sizeProp.vector2Value : Vector2.one;
        base.OnInspectorGUI();
        serializedObject.Update();
        Vector2 after = sizeProp != null ? sizeProp.vector2Value : Vector2.one;
        if (after != before) Fit((Component)target, before, after, false);
        EditorGUILayout.Space(2);
        bool hasText = TextOf((Component)target) != null;
        using (new EditorGUI.DisabledScope(!hasText)) {
            if (GUILayout.Button(new GUIContent("Fix text to board", "Moves and resizes the text box (the TextMeshPro child) to cover the board again, with the game's margins."))) Fit((Component)target, after, after, true);
        }
        if (!hasText) EditorGUILayout.HelpBox("No TextMeshPro child found: nothing to fit.", MessageType.None);
    }
}
// Says where a display's picture comes from
[CustomEditor(typeof(PuzzleDisplay))]
internal class PuzzleDisplayEditor : PuzzleComponentEditor {
    private static readonly int[] FlapTotals = { 1, 2, 3, 5, 1, 4, 5 };
    // How many flaps a display's Size has (1, 2, 3 or 5)
    internal static int FlapsOf(SerializedProperty size) => size == null ? 1 : FlapTotals[Mathf.Clamp(size.enumValueIndex, 0, FlapTotals.Length - 1)];

    // The display at the end of a chain of copies (the display itself if it copies nothing, or the copies loop)
    internal static PuzzleDisplay FinalSource(PuzzleDisplay d) {
        var seen = new HashSet<PuzzleDisplay>();
        PuzzleDisplay cur = d;
        while (cur != null && seen.Add(cur)) {
            var next = new SerializedObject(cur).FindProperty("copyDisplay")?.objectReferenceValue as PuzzleDisplay;
            if (next == null) return cur;
            cur = next;
        }
        return d;
    }

    // How many flaps a display really has: its Size, or the size of the display it copies (through any chain of copies)
    internal static int EffectiveFlaps(Object o) {
        var d = o as PuzzleDisplay;
        var seen = new HashSet<PuzzleDisplay>();
        while (d != null && seen.Add(d)) {
            var so = new SerializedObject(d);
            var next = so.FindProperty("copyDisplay")?.objectReferenceValue as PuzzleDisplay;
            if (next == null) return FlapsOf(so.FindProperty("size"));
            d = next;
        }
        return 1;
    }

    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        var source = serializedObject.FindProperty("copyDisplay")?.objectReferenceValue as PuzzleDisplay;
        SerializedProperty sizeProp = serializedObject.FindProperty("size");
        if (source != null && sizeProp != null) {   // a copy is a frame with as many flaps as the display it finally follows (One or Static One, Five or Static Five)
            int flapsWanted = EffectiveFlaps(source);
            if (FlapsOf(sizeProp) != flapsWanted) sizeProp.enumValueIndex = new SerializedObject(FinalSource(source)).FindProperty("size").enumValueIndex;
        }
        SerializedProperty it = serializedObject.GetIterator();
        bool enter = true;
        while (it.NextVisible(enter)) {
            enter = false;
            if (it.propertyPath == "startMarker" && (sizeProp == null || sizeProp.enumValueIndex < 4)) continue;   // only for the static frames (a copy of one has its own)
            if (it.propertyPath == "copyDisplay") {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Copy Display", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("If set, this display will always copy what the other display shows.", EditorStyles.wordWrappedLabel);
            }
            if (it.propertyPath == "size" && source != null) {
                var allowed = new List<int>();
                for (int k = 0; k < FlapTotals.Length; k++) if (FlapTotals[k] == EffectiveFlaps(source)) allowed.Add(k);
                var labels = new string[allowed.Count];
                for (int k = 0; k < labels.Length; k++) labels[k] = it.enumDisplayNames[allowed[k]];
                int shown = Mathf.Max(0, allowed.IndexOf(it.enumValueIndex));
                using (new EditorGUI.DisabledScope(allowed.Count < 2)) shown = EditorGUILayout.Popup(it.displayName, shown, labels);
                it.enumValueIndex = allowed[shown];
                continue;
            }
            if (it.propertyPath == "m_Script" || (source != null && (it.propertyPath == "randomOnStart" || it.propertyPath == "clearOnStop"))) {
                using (new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(it);
            } else EditorGUILayout.PropertyField(it, true);
        }
        serializedObject.ApplyModifiedProperties();
        SerializedProperty clearProp = serializedObject.FindProperty("clearOnStop");
        if (source == null && sizeProp != null && sizeProp.enumValueIndex >= 4 && clearProp != null && clearProp.boolValue)
            EditorGUILayout.HelpBox("You probably don't want to clear this on Stop() for a static display", MessageType.Warning);
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}
// The Custom sheet's picture as the game prints it: on a Peg Tile (light face) and on a Puzzle Display (dark face), side by side
internal static class CustomSheetPreview {
    private static readonly Color TileFace = new Color(0.90f, 0.88f, 0.85f), DisplayFace = new Color(0.05f, 0.05f, 0.06f), DisplayInk = new Color(0.93f, 0.93f, 0.90f);
    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> cache = new System.Collections.Generic.Dictionary<string, Texture2D>();
    private const int Size = 96;

    private static readonly System.Collections.Generic.Dictionary<string, int> lastFilled = new System.Collections.Generic.Dictionary<string, int>();

    // The highest cell (1 to the last) that has anything in it; a cell with nothing is completely black or completely transparent. The mod
    // finds it the same way, and a display's flap stops after it. 0 when only the top-left cell (or nothing) is filled.
    internal static int LastFilledCell(Texture2D sheet, int grid) {
        int cells = grid * grid;
        if (sheet == null) return cells - 1;
        string key = sheet.GetInstanceID() + "|" + sheet.imageContentsHash + "|" + grid;
        if (lastFilled.TryGetValue(key, out int known)) return known;
        int last = cells - 1;
        RenderTexture previous = RenderTexture.active;
        int w = Mathf.Min(sheet.width, 1020) / grid * grid, h = Mathf.Min(sheet.height, 1020) / grid * grid;
        if (w >= grid && h >= grid) {
            RenderTexture target = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            try {
                Graphics.Blit(sheet, target);
                RenderTexture.active = target;
                var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                Color32[] pixels = read.GetPixels32();
                Object.DestroyImmediate(read);
                int cw = w / grid, ch = h / grid;
                last = 0;
                for (int image = 1; image < cells; image++) {
                    int x0 = (image % grid) * cw, y0 = (grid - 1 - image / grid) * ch;   // pixel rows run from the bottom; cells count from the top
                    bool filled = false;
                    for (int y = y0; y < y0 + ch && !filled; y++)
                        for (int x = x0; x < x0 + cw; x++) {
                            Color32 c = pixels[y * w + x];
                            if (c.a != 0 && (c.r > 4 || c.g > 4 || c.b > 4)) { filled = true; break; }
                        }
                    if (filled) last = image;
                }
            } finally {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }
        lastFilled[key] = last;
        return last;
    }

    private static readonly System.Collections.Generic.Dictionary<string, bool> transparency = new System.Collections.Generic.Dictionary<string, bool>();

    // Whether any pixel of the sheet is see-through (a format without an alpha channel has none)
    internal static bool HasTransparency(Texture2D sheet) {
        if (sheet == null) return false;
        string key = sheet.GetInstanceID() + "|" + sheet.imageContentsHash;
        if (transparency.TryGetValue(key, out bool known)) return known;
        bool found = false;
        if (UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(sheet.graphicsFormat)) {
            RenderTexture previous = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(256, 256, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            try {
                Graphics.Blit(sheet, target);
                RenderTexture.active = target;
                var read = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
                foreach (Color32 c in read.GetPixels32()) if (c.a < 250) { found = true; break; }
                Object.DestroyImmediate(read);
            } finally {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }
        transparency[key] = found;
        return found;
    }

    // The sheet's size as it was authored (before the import's Max Size shrinks it)
    private static void SourceSize(Texture2D sheet, TextureImporter importer, out int w, out int h) {
        w = sheet.width; h = sheet.height;
        if (importer == null) return;
        MethodInfo m = typeof(TextureImporter).GetMethod("GetWidthAndHeight", BindingFlags.NonPublic | BindingFlags.Instance);
        if (m == null) return;
        var args = new object[] { 0, 0 };
        try { m.Invoke(importer, args); } catch (System.Exception) { return; }
        if ((int)args[0] > 0 && (int)args[1] > 0) { w = (int)args[0]; h = (int)args[1]; }
    }

    // A warning with a Fix button beside it (no button when fix is null)
    private static void Warn(string text, System.Action fix) {
        using (new EditorGUILayout.HorizontalScope()) {
            EditorGUILayout.HelpBox(text, MessageType.Warning);
            if (fix != null && GUILayout.Button("Fix", GUILayout.Width(40f), GUILayout.Height(EditorGUIUtility.singleLineHeight * 2f))) fix();
        }
    }

    // Tips for making the sheet look good: its shape and size, and the import settings that spoil it
    internal static void DrawWarnings(Texture2D sheet, int grid) {
        if (sheet == null) return;
        string path = AssetDatabase.GetAssetPath(sheet);
        var importer = string.IsNullOrEmpty(path) ? null : AssetImporter.GetAtPath(path) as TextureImporter;
        SourceSize(sheet, importer, out int w, out int h);

        if (w != h) Warn("Custom sheet is not square. Cells will be stretched", null);
        if (w % grid != 0 || h % grid != 0) Warn("Custom sheet pixel count is not divisible by " + grid + ". Cells will be cut off.", null);
        int cell = Mathf.Min(w, h) / grid;
        if (cell < 128) Warn("Low resolution. At least 128px per cell recommended (" + (128 * grid) + "x" + (128 * grid) + " for " + grid + "x" + grid + " image size)", null);

        if (importer == null) return;
        if (importer.textureType != TextureImporterType.Default)
            Warn("Texture Type is " + importer.textureType + ". It should be Default.", () => { importer.textureType = TextureImporterType.Default; importer.SaveAndReimport(); });
        if (importer.filterMode == FilterMode.Point)
            Warn("Filter mode should not be set to Point.", () => { importer.filterMode = FilterMode.Bilinear; importer.SaveAndReimport(); });
        if (importer.maxTextureSize < Mathf.Max(w, h))
            Warn("Max Size (" + importer.maxTextureSize + ") is smaller than the image (" + w + "x" + h + "). The sheet is shrunk on import.", () => { importer.maxTextureSize = Mathf.Min(16384, Mathf.NextPowerOfTwo(Mathf.Max(w, h))); importer.SaveAndReimport(); });
    }

    internal static void Draw(Texture2D sheet, int grid, int image, bool colour) {
        if (sheet == null) return;
        int cells = grid * grid;
        if (image < 0 || image >= cells) image = 0;
        Texture2D onTile = Make(sheet, grid, image, colour, true), onDisplay = Make(sheet, grid, image, colour, false);
        EditorGUILayout.Space(2);
        EditorGUILayout.LabelField("Preview", EditorStyles.miniBoldLabel);
        Rect row = GUILayoutUtility.GetRect(0f, Size + 16f);
        float x = row.x + EditorGUIUtility.labelWidth;
        if (onTile != null) GUI.DrawTexture(new Rect(x, row.y, Size, Size), onTile, ScaleMode.ScaleToFit, false);
        if (onDisplay != null) GUI.DrawTexture(new Rect(x + Size + 12f, row.y, Size, Size), onDisplay, ScaleMode.ScaleToFit, false);
        GUI.Label(new Rect(x, row.y + Size, Size, 16f), "Peg Tile", EditorStyles.miniLabel);
        GUI.Label(new Rect(x + Size + 12f, row.y + Size, Size, 16f), "Puzzle Display", EditorStyles.miniLabel);
    }

    private static Texture2D Make(Texture2D sheet, int grid, int image, bool colour, bool onTile) {
        string key = sheet.GetInstanceID() + "|" + sheet.imageContentsHash + "|" + grid + "|" + image + "|" + colour + "|" + onTile;
        if (cache.TryGetValue(key, out Texture2D known) && known != null) return known;
        RenderTexture previous = RenderTexture.active;
        RenderTexture target = RenderTexture.GetTemporary(grid * 128, grid * 128, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
        Texture2D result = null;
        try {
            Graphics.Blit(sheet, target);
            RenderTexture.active = target;
            int w = target.width, h = target.height, cw = w / grid, ch = h / grid;
            var whole = new Texture2D(w, h, TextureFormat.RGBA32, false);
            whole.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            int x0 = (image % grid) * cw, y0 = (grid - 1 - image / grid) * ch;   // pixel rows run from the bottom; cells count from the top
            Color[] cell = whole.GetPixels(x0, y0, cw, ch);
            Object.DestroyImmediate(whole);
            result = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
            Color face = onTile ? TileFace : DisplayFace;
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++) {
                for (int xx = 0; xx < Size; xx++) {
                    Color t = cell[Mathf.Min(y * ch / Size, ch - 1) * cw + Mathf.Min(xx * cw / Size, cw - 1)];
                    Color c;
                    if (colour) c = Color.Lerp(face, new Color(t.r, t.g, t.b), t.a);   // a see-through pixel shows the face's own colour
                    else {
                        float ink = Mathf.Max(t.r, Mathf.Max(t.g, t.b)) * t.a;   // brighter = more ink; see-through = none
                        c = onTile ? face * (1f - ink * 0.92f) : Color.Lerp(face, DisplayInk, ink);   // dark ink on a tile, light ink on a display
                    }
                    c.a = 1f;
                    pixels[y * Size + xx] = c;
                }
            }
            result.SetPixels(pixels);
            result.Apply();
            cache[key] = result;
        } finally {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
        }
        return result;
    }
}

// The Custom image set's own fields (grid size and sheet) sit under a header that shows only when a Custom set is picked
[CustomEditor(typeof(PuzzlePegTile))]
internal class PuzzlePegTileEditor : PuzzleComponentEditor {
    // The highest picture number of an image set (PuzzlePegSet's numbers; a Custom sheet has one picture per cell)
    private static int MaxImage(int imageSet, int gridSize, Texture2D sheet) {
        switch (imageSet) {
            case (int)PuzzlePegSet.Shapes: return 9;
            case (int)PuzzlePegSet.Peg: return 2;
            case (int)PuzzlePegSet.Emotes: return 9;
            case (int)PuzzlePegSet.Scribbles: return 36;
            default:   // Custom sets: the last cell that has something in it (the whole grid until a sheet is set)
                int grid = 4 + Mathf.Clamp(gridSize, 0, 2);
                return sheet == null ? grid * grid - 1 : Mathf.Max(1, CustomSheetPreview.LastFilledCell(sheet, grid));
        }
    }

    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty set = serializedObject.FindProperty("imageSet");
        bool bw = set != null && set.intValue == (int)PuzzlePegSet.Custom4x4;
        bool colour = set != null && set.intValue == (int)PuzzlePegSet.Custom4x4Color;
        SerializedProperty it = serializedObject.GetIterator();
        for (bool enter = true; it.NextVisible(enter); enter = false) {
            if (it.propertyPath == "gridSize" || it.propertyPath == "customSheet") continue;   // drawn under the header below
            if (it.propertyPath == "image" && set != null) {
                // A slider from the first picture (1 for the game's sets; 0 is a Custom sheet's top-left cell) to the set's last picture
                bool custom = set.intValue == (int)PuzzlePegSet.Custom4x4 || set.intValue == (int)PuzzlePegSet.Custom4x4Color;
                int min = custom ? 0 : 1;
                int max = MaxImage(set.intValue, serializedObject.FindProperty("gridSize").intValue, serializedObject.FindProperty("customSheet").objectReferenceValue as Texture2D);
                EditorGUILayout.IntSlider(it, min, max, new GUIContent(it.displayName, it.tooltip));
                // The slider only limits dragging: a value left over from a bigger set (or typed too high) is brought down to the new max
                if (it.intValue > max) it.intValue = max;
                else if (it.intValue < min) it.intValue = min;   // a 0 left from a Custom sheet becomes 1 on a game set
            } else using (new EditorGUI.DisabledScope(it.propertyPath == "m_Script")) EditorGUILayout.PropertyField(it, true);
            if (it.propertyPath == "invisibleInkView" && (bw || colour)) {
                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Custom image set", EditorStyles.boldLabel);
                Texture2D hintSheet = serializedObject.FindProperty("customSheet").objectReferenceValue as Texture2D;
                if (hintSheet == null) {
                    int g = 4 + serializedObject.FindProperty("gridSize").intValue;
                    EditorGUILayout.HelpBox((bw ? "Use black or transparent for the background, color with white. At least 128px per cell, so " : "Use transparent for the background. At least 128px per cell, so ") + (128 * g) + "x" + (128 * g) + " image size recommended.", MessageType.Info);
                }
                else if (bw) EditorGUILayout.HelpBox("Use black or transparent for the background, color with white.", MessageType.Info);
                else if (hintSheet != null && !CustomSheetPreview.HasTransparency(hintSheet)) EditorGUILayout.HelpBox("Use transparent for the background. This sheet has no transparency, so its background draws as painted.", MessageType.Warning);
                else EditorGUILayout.HelpBox("Use transparent for the background.", MessageType.Info);
                EditorGUILayout.PropertyField(serializedObject.FindProperty("gridSize"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("customSheet"));
                SerializedProperty sheetProp = serializedObject.FindProperty("customSheet");
                CustomSheetPreview.DrawWarnings(sheetProp.objectReferenceValue as Texture2D, 4 + Mathf.Clamp(serializedObject.FindProperty("gridSize").intValue, 0, 2));
                SerializedProperty gridProp = serializedObject.FindProperty("gridSize");
                SerializedProperty imageProp = serializedObject.FindProperty("image");
                CustomSheetPreview.Draw(sheetProp.objectReferenceValue as Texture2D, 4 + Mathf.Clamp(gridProp.intValue, 0, 2), imageProp.intValue, colour);
                EditorGUILayout.Space(4);
            }
        }
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}

// The peg board shows Answer From as one dropdown per slot, listing the displays and speakers in the puzzle
[CustomEditor(typeof(PuzzlePegBoard))]
internal class PuzzlePegBoardEditor : PuzzleComponentEditor {
    private static readonly int[] SlotTotals = { 1, 2, 3, 4, 5, 6, 12, 12 };
    internal static int SlotsOf(SerializedProperty size) => SlotTotals[Mathf.Clamp(size.enumValueIndex, 0, SlotTotals.Length - 1)];

    // True if no slot has an Answer From yet
    internal static bool AnswerFromEmpty(SerializedObject so) {
        SerializedProperty from = so.FindProperty("answerFrom");
        if (from == null) return true;
        for (int i = 0; i < from.arraySize; i++) if (from.GetArrayElementAtIndex(i).objectReferenceValue != null) return false;
        return true;
    }

    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty it = serializedObject.GetIterator();
        bool enter = true;
        while (it.NextVisible(enter)) {
            enter = false;
            if (it.propertyPath == "m_Script") { using (new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(it); }
            else if (it.propertyPath == "answerFrom") DrawAnswerFrom(it);
            else EditorGUILayout.PropertyField(it, true);
        }
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }

    private void DrawAnswerFrom(SerializedProperty list) {
        int slots = SlotsOf(serializedObject.FindProperty("size"));

        // Every display and speaker in this puzzle (or in the scene, outside a puzzle), plus anything already picked
        var sources = new List<MonoBehaviour>();
        Component board = (Component)target;
        PuzzleSDK puzzle = board.GetComponentInParent<PuzzleSDK>(true);
        if (puzzle != null) {
            sources.AddRange(puzzle.GetComponentsInChildren<PuzzleDisplay>(true));
            sources.AddRange(puzzle.GetComponentsInChildren<PuzzleSoundPegAnswer>(true));
        } else foreach (GameObject root in board.gameObject.scene.GetRootGameObjects()) {
            sources.AddRange(root.GetComponentsInChildren<PuzzleDisplay>(true));
            sources.AddRange(root.GetComponentsInChildren<PuzzleSoundPegAnswer>(true));
        }
        for (int i = 0; i < slots && i < list.arraySize; i++) {
            var picked = list.GetArrayElementAtIndex(i).objectReferenceValue as MonoBehaviour;
            if (picked != null && !sources.Contains(picked)) sources.Add(picked);
        }

        // Names are shown as "Name (Display)"; the path is added when two would look the same
        var names = new List<string>();
        foreach (MonoBehaviour source in sources) {
            string kind = source is PuzzleDisplay ? "Display" : source is PuzzleSoundPegAnswer ? "Sound Peg Answer" : source.GetType().Name;
            int flapsOf = source is PuzzleDisplay ? PuzzleDisplayEditor.EffectiveFlaps(source) : 1;
            names.Add(source.name + " (" + kind + (flapsOf > 1 ? ", " + flapsOf + " flaps" : "") + ")");
        }
        var labels = new string[sources.Count + 1];
        labels[0] = "None";
        for (int k = 0; k < sources.Count; k++) {
            labels[k + 1] = names[k];
            if (names.FindAll(n => n == names[k]).Count > 1) labels[k + 1] += "  " + PathOf(sources[k].transform).Replace('/', '>');
        }

        list.isExpanded = EditorGUILayout.Foldout(list.isExpanded, new GUIContent("Answer From", "Per slot: a Display (and which of its flaps) or Sound Peg Answer whose picture or sound is that slot's answer. A slot left on None can never be correct."), true);
        if (!list.isExpanded) return;
        EditorGUI.indentLevel++;
        SerializedProperty flapList = serializedObject.FindProperty("answerFromFlap");
        for (int i = 0; i < slots; i++) {
            var current = i < list.arraySize ? list.GetArrayElementAtIndex(i).objectReferenceValue as MonoBehaviour : null;
            int index = current == null ? 0 : sources.IndexOf(current) + 1;
            EditorGUILayout.BeginHorizontal();
            int chosen = EditorGUILayout.Popup("Slot " + (i + 1), index, labels);
            if (chosen != index) {
                if (list.arraySize <= i) list.arraySize = i + 1;
                list.GetArrayElementAtIndex(i).objectReferenceValue = chosen == 0 ? null : sources[chosen - 1];
                current = chosen == 0 ? null : sources[chosen - 1];
            }
            // A display with several flaps: which flap (1 is the far left)
            int flaps = current is PuzzleDisplay ? PuzzleDisplayEditor.EffectiveFlaps(current) : 1;
            if (flapList != null) {
                int stored = i < flapList.arraySize ? Mathf.Max(1, flapList.GetArrayElementAtIndex(i).intValue) : 1;
                int shown = Mathf.Clamp(stored, 1, flaps);
                if (flaps > 1) {
                    var flapLabels = new string[flaps];
                    for (int f = 0; f < flaps; f++) flapLabels[f] = "Flap " + (f + 1);
                    shown = EditorGUILayout.Popup(shown - 1, flapLabels, GUILayout.Width(80)) + 1;
                }
                if (shown != stored || flapList.arraySize <= i) {
                    if (flapList.arraySize <= i) flapList.arraySize = i + 1;
                    flapList.GetArrayElementAtIndex(i).intValue = shown;
                }
            }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUI.indentLevel--;
    }

    private static string PathOf(Transform t) {
        string path = t.name;
        for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
        return path;
    }
}
[CustomEditor(typeof(PuzzlePressInOrder))]
internal class PuzzlePressInOrderEditor : PuzzleComponentEditor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty it = serializedObject.GetIterator();
        bool enter = true;
        while (it.NextVisible(enter)) {
            enter = false;
            if (it.propertyPath == "m_Script") { using (new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(it); }
            else if (it.propertyPath == "lights") DrawPairs(it, serializedObject.FindProperty("buttons"));
            else if (it.propertyPath == "buttons") continue;
            else if (it.propertyPath == "holdAtEnd" || it.propertyPath == "phaseSeconds" || it.propertyPath == "phaseBars") continue;
            else {
                if (it.propertyPath == "onEnd") EditorGUILayout.HelpBox("Runs when the game ends, however it ended: after the last right press, on End(), and after On Fail.", MessageType.Info);
                EditorGUILayout.PropertyField(it, true);
            }
        }
        DrawAdvanced();
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }

    // The timed mode sits in a folded "Advanced" section at the bottom
    private void DrawAdvanced() {
        SerializedProperty hold = serializedObject.FindProperty("holdAtEnd");
        SerializedProperty seconds = serializedObject.FindProperty("phaseSeconds"), bars = serializedObject.FindProperty("phaseBars");
        string key = "BigPuzzleSDK.PressInOrder.Advanced." + target.GetInstanceID();
        bool open = SessionState.GetBool(key, false);
        bool now = EditorGUILayout.Foldout(open, "Advanced", true);
        if (now != open) SessionState.SetBool(key, now);
        if (!now) return;
        EditorGUI.indentLevel++;
        EditorGUILayout.PropertyField(hold);
        EditorGUILayout.PropertyField(seconds);
        EditorGUILayout.PropertyField(bars, true);
        EditorGUI.indentLevel--;
    }

    // One row per pair: a light and a button, both drag and drop
    private void DrawPairs(SerializedProperty lights, SerializedProperty buttons) {
        int n = Mathf.Max(lights.arraySize, buttons.arraySize);
        if (lights.arraySize != n) lights.arraySize = n;
        if (buttons.arraySize != n) buttons.arraySize = n;

        EditorGUILayout.LabelField("Pairs", EditorStyles.boldLabel);
        if (n > 0) {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(24);
            EditorGUILayout.LabelField("Light", GUILayout.MinWidth(40));
            EditorGUILayout.LabelField("Button", GUILayout.MinWidth(40));
            EditorGUILayout.EndHorizontal();
        }
        for (int i = 0; i < n; i++) {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField((i + 1).ToString(), GUILayout.Width(20));
            SerializedProperty lp = lights.GetArrayElementAtIndex(i);
            lp.objectReferenceValue = EditorGUILayout.ObjectField(lp.objectReferenceValue, typeof(PuzzleLight), true, GUILayout.MinWidth(40));
            SerializedProperty bp = buttons.GetArrayElementAtIndex(i);
            bp.objectReferenceValue = EditorGUILayout.ObjectField(bp.objectReferenceValue, typeof(PuzzleButtonBase), true, GUILayout.MinWidth(40));
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Add Pair")) { lights.arraySize = n + 1; buttons.arraySize = n + 1; }
        using (new EditorGUI.DisabledScope(n == 0))
            if (GUILayout.Button("Remove Last")) { lights.arraySize = n - 1; buttons.arraySize = n - 1; }
        EditorGUILayout.EndHorizontal();
    }
}
// Shows only the fields that apply to the chosen Type (a hidden field that already has something wired or set stays visible)
[CustomEditor(typeof(PuzzlePresenceSensor))]
internal class PuzzlePresenceSensorEditor : PuzzleComponentEditor {
    private static bool HasCalls(SerializedProperty p) {
        SerializedProperty calls = p.FindPropertyRelative("m_PersistentCalls.m_Calls");
        return calls != null && calls.arraySize > 0;
    }

    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty type = serializedObject.FindProperty("type");
        int kind = type != null ? type.enumValueIndex : 0;   // 0 Player, 1 AnyItem, 2 SpecificItem
        SerializedProperty it = serializedObject.GetIterator();
        for (bool enter = true; it.NextVisible(enter); enter = false) {
            string path = it.propertyPath;
            if (path == "m_Script") {
                using (new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(it, true);
                continue;
            }
            bool hide = false;
            if (kind != 2 && path == "acceptedVanilla") hide = it.enumValueFlag == 0;
            if (kind != 2 && path == "acceptedCustom") hide = it.arraySize == 0;
            if (kind != 0 && (path == "onPlayerEntered" || path == "onPlayerLeft")) hide = !HasCalls(it);
            if (kind == 0 && (path == "onItemEntered" || path == "onItemLeft")) hide = !HasCalls(it);
            if (hide) continue;
            // Only the label changes: the field is still called requiredPlayers, because that name is what packs save and the mod reads
            if (path == "requiredPlayers")
                EditorGUILayout.PropertyField(it, new GUIContent("Num Required", "Number of players or items required in the collider for OnPressed to run."), true);
            else
                EditorGUILayout.PropertyField(it, true);
        }
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}
[CustomEditor(typeof(PuzzleValidator))] internal class PuzzleValidatorEditor : PuzzleComponentEditor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        bool copying = serializedObject.FindProperty("copyValidator")?.objectReferenceValue != null;
        SerializedProperty it = serializedObject.GetIterator();
        bool enter = true;
        while (it.NextVisible(enter)) {
            enter = false;
            if (it.propertyPath == "m_Script" || (copying && it.propertyPath == "onIncorrect")) {
                using (new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(it, true);
            } else EditorGUILayout.PropertyField(it, true);
        }
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}
[CustomEditor(typeof(PuzzleLight))] internal class PuzzleLightEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleTimer))] internal class PuzzleTimerEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleProgressBar))] internal class PuzzleProgressBarEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleButtonNHold))] internal class PuzzleButtonNHoldEditor : PuzzleComponentEditor { }
// Batch scan
[CustomEditor(typeof(PuzzleVanillaItem))] internal class PuzzleVanillaItemEditor : Editor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty type = serializedObject.FindProperty("itemType");
        EditorGUILayout.PropertyField(type);
        // Default Text only means something for the two signs
        string kind = type.enumValueIndex >= 0 && type.enumValueIndex < type.enumNames.Length ? type.enumNames[type.enumValueIndex] : "";
        if (kind == "SpareSign" || kind == "PermoSign" || kind == "CueCard") EditorGUILayout.PropertyField(serializedObject.FindProperty("defaultText"));
        if (kind == "Kettle" || kind == "WalkieTalkie" || kind == "Backpack" || kind == "Belt" || kind == "FlareGun" || kind == "FoldingChair") EditorGUILayout.PropertyField(serializedObject.FindProperty("itemColor"));
        if (kind == "FlareGun") EditorGUILayout.PropertyField(serializedObject.FindProperty("flareColor"));
        if (kind == "Paintbrush") {
            SerializedProperty brush = serializedObject.FindProperty("brushColor");
            EditorGUILayout.PropertyField(brush, new GUIContent("Color", brush.tooltip));
            if (brush.enumValueIndex == (int)BrushColor.Custom) EditorGUILayout.PropertyField(serializedObject.FindProperty("customBrushColor"), new GUIContent("Custom Color"));
        }
        if (kind == "Buoy" || kind == "BuoyRed") EditorGUILayout.PropertyField(serializedObject.FindProperty("includeBase"));
        if (kind == "Corpse") {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("corpseHeadColor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("corpseTorsoColor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("corpseLegsColor"));
        }
        EditorGUILayout.PropertyField(serializedObject.FindProperty("savesOnReload"));
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}
[CustomEditor(typeof(PuzzleCountInput))] internal class PuzzleCountInputEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleCountValidator))] internal class PuzzleCountValidatorEditor : PuzzleComponentEditor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        bool copying = serializedObject.FindProperty("copyValidator")?.objectReferenceValue != null;
        SerializedProperty it = serializedObject.GetIterator();
        bool enter = true;
        while (it.NextVisible(enter)) {
            enter = false;
            bool off = it.propertyPath == "m_Script" || (copying && (it.propertyPath == "onIncorrect" || it.propertyPath == "input" || it.propertyPath == "useCounterTotal"));
            if (off) { using (new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(it, true); }
            else EditorGUILayout.PropertyField(it, true);
        }
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}
[CustomEditor(typeof(PuzzleIntercom))] internal class PuzzleIntercomEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleIntercomSpeaker))] internal class PuzzleIntercomSpeakerEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzlePaintSwatch))] internal class PuzzlePaintSwatchEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleRadioStation))] internal class PuzzleRadioStationEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleListeningChair))] internal class PuzzleListeningChairEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleMirror))] internal class PuzzleMirrorEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleRadioDock))] internal class PuzzleRadioDockEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleCueCardPrinter))] internal class PuzzleCueCardPrinterEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleDirectionalMic))] internal class PuzzleDirectionalMicEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleSoundPeg))] internal class PuzzleSoundPegEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleSoundPegAnswer))] internal class PuzzleSoundPegAnswerEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleNoItemsGate))] internal class PuzzleNoItemsGateEditor : PuzzleComponentEditor { }
// The key colour only matters for the White type
[CustomEditor(typeof(PuzzleKeyDispenser))] internal class PuzzleKeyDispenserEditor : PuzzleComponentEditor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty type = serializedObject.FindProperty("keyType");
        bool normal = type != null && type.enumValueIndex == (int)PuzzleKeyType.Normal;
        SerializedProperty holder = serializedObject.FindProperty("holderType");
        bool big = holder == null || holder.enumValueIndex == (int)PuzzleKeyHolder.Big;
        var hidden = new System.Collections.Generic.List<string>();
        if (normal) hidden.Add("keyColor");
        hidden.Add(normal ? "keyGoal" : "firstCutter");   // a Normal key goes through the cutters; a Big key is already cut and just names its goal
        if (!big) hidden.Add("baseColor");   // only the big stone has a coloured base
        DrawPropertiesExcluding(serializedObject, hidden.ToArray());
        serializedObject.ApplyModifiedProperties();
        if (holder != null && holder.enumValueIndex != (int)PuzzleKeyHolder.Screw) DrawAlignButtons((PuzzleKeyDispenser)target, big);
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }

    // The game's own buttons on a key stone sit on its curved front face, measured on the game's own stones (in the stone's mesh space: x along it, y out from its
    // pivot, z up): in an arc, centred on the stone, each turned to face along the arc and tilted back. The big stone's (the red cone lookout's) arc is 2 m wide,
    // centred 0.5 m out, 0.9 m up, 10 degrees apart, tilted back 31 degrees. The small stone's (the black tower's) is 1.58 m wide, centred on the pivot, 0.72 m up,
    // 8 degrees apart, tilted back 30 degrees. The stone's pivot and mesh turn are the ones the preview uses, in the dispenser's own frame.
    private struct StoneArc {
        public Vector3 pivot; public float centreOut, radius, height, step, tilt;
        public StoneArc(Vector3 pivot, float centreOut, float radius, float height, float step, float tilt) {
            this.pivot = pivot; this.centreOut = centreOut; this.radius = radius; this.height = height; this.step = step; this.tilt = tilt;
        }
        // Closest two buttons may be (a button is about 13 cm across)
        public float MinStep { get { return Mathf.Rad2Deg * 0.13f / radius; } }
    }
    private static readonly StoneArc BigArc = new StoneArc(new Vector3(3.2f, -0.5f, 0f), 0.5f, 2f, 0.9f, 10f, 31f);
    private static readonly StoneArc SmallArc = new StoneArc(new Vector3(2.345f, -0.65f, 0f), 0f, 1.58f, 0.72f, 8f, 30f);
    private static readonly Quaternion StoneTurn = new Quaternion(0.5f, -0.5f, -0.5f, -0.5f);
    private const float ArcHalfSpan = 20f;

    private static void DrawAlignButtons(PuzzleKeyDispenser dispenser, bool big) {
        var buttons = new System.Collections.Generic.List<PuzzleButton>();
        foreach (PuzzleButton b in dispenser.GetComponentsInChildren<PuzzleButton>(true)) if (b.GetType() == typeof(PuzzleButton)) buttons.Add(b);
        if (buttons.Count == 0) return;
        int most = big ? 10 : 8;
        bool fits = buttons.Count <= most;
        EditorGUILayout.Space();
        if (GUILayout.Button("Align Buttons (" + buttons.Count + ")")) AlignButtons(dispenser, buttons, big);
        if (!fits) EditorGUILayout.HelpBox("Too many buttons.. They will overlap each other if auto aligned.", MessageType.Warning);
    }

    private static void AlignButtons(PuzzleKeyDispenser dispenser, System.Collections.Generic.List<PuzzleButton> buttons, bool big) {
        StoneArc arc = big ? BigArc : SmallArc;
        // Keep the order the creator has them in, along the stone
        buttons.Sort((a, b) => dispenser.transform.InverseTransformPoint(b.transform.position).z.CompareTo(dispenser.transform.InverseTransformPoint(a.transform.position).z));
        int n = buttons.Count;
        float step = n <= 1 ? 0f : Mathf.Min(arc.step, 2f * ArcHalfSpan / (n - 1));
        Undo.SetCurrentGroupName("Align Buttons");
        for (int i = 0; i < n; i++) {
            float angle = (i - (n - 1) * 0.5f) * step;
            float r = angle * Mathf.Deg2Rad;
            Vector3 inStone = new Vector3(-arc.radius * Mathf.Sin(r), arc.centreOut + arc.radius * Mathf.Cos(r), arc.height);
            Quaternion turn = Quaternion.AngleAxis(angle, Vector3.forward) * Quaternion.AngleAxis(arc.tilt, Vector3.right);
            Transform t = buttons[i].transform;
            Undo.RecordObject(t, "Align Buttons");
            t.position = dispenser.transform.TransformPoint(arc.pivot + StoneTurn * inStone);
            t.rotation = dispenser.transform.rotation * (StoneTurn * turn);
            EditorUtility.SetDirty(t);
        }
    }
}
[CustomEditor(typeof(PuzzleKeyCutter))] internal class PuzzleKeyCutterEditor : PuzzleComponentEditor { }
// Goal Type only matters for the White key type
[CustomEditor(typeof(PuzzleKeyGoal))] internal class PuzzleKeyGoalEditor : PuzzleComponentEditor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty type = serializedObject.FindProperty("keyType");
        bool normal = type != null && type.enumValueIndex == (int)PuzzleKeyType.Normal;
        DrawPropertiesExcluding(serializedObject, normal ? new[] { "goalType" } : new string[0]);
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}
[CustomEditor(typeof(PuzzlePlayerPicker))] internal class PuzzlePlayerPickerEditor : PuzzleComponentEditor { }
// Throw Strength only matters for the Cannon, so it is hidden while Style is Obby
[CustomEditor(typeof(PuzzleTimerSpawner))] internal class PuzzleTimerSpawnerEditor : PuzzleComponentEditor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        SerializedProperty style = serializedObject.FindProperty("style");
        bool obby = style != null && style.propertyType == SerializedPropertyType.Enum && style.enumValueIndex == 0;
        SerializedProperty it = serializedObject.GetIterator();
        for (bool enter = true; it.NextVisible(enter); enter = false) {
            if (obby && it.propertyPath == "throwStrength") continue;
            using (new EditorGUI.DisabledScope(it.propertyPath == "m_Script")) EditorGUILayout.PropertyField(it, true);
        }
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}
[CustomEditor(typeof(PuzzleTimerGoal))] internal class PuzzleTimerGoalEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleGourdParcelGoal))] internal class PuzzleGourdParcelGoalEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleFireworkLauncher))] internal class PuzzleFireworkLauncherEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleCirclePeg))] internal class PuzzleCirclePegEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleCirclePegBoard))] internal class PuzzleCirclePegBoardEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleRadioDeadZone))] internal class PuzzleRadioDeadZoneEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzlePickupBlocker))] internal class PuzzlePickupBlockerEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleSilentZone))] internal class PuzzleSilentZoneEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleReverbZone))] internal class PuzzleReverbZoneEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleLightingZone))] internal class PuzzleLightingZoneEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleSurfaceMaterial))] internal class PuzzleSurfaceMaterialEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleTerrainHole))] internal class PuzzleTerrainHoleEditor : PuzzleComponentEditor { }
[CustomEditor(typeof(PuzzleWaterWaves))] internal class PuzzleWaterWavesEditor : PuzzleComponentEditor { }
// Width is only for a river, so it is hidden while the type is Pond
[CustomEditor(typeof(PuzzleWaterFoam))] internal class PuzzleWaterFoamEditor : PuzzleComponentEditor { }

[CustomEditor(typeof(PuzzleWaterPatch))] internal class PuzzleWaterPatchEditor : PuzzleComponentEditor {
    public override void OnInspectorGUI() {
        PuzzleChecks.DrawInfo((Component)target);
        serializedObject.Update();
        bool pond = serializedObject.FindProperty("waterType").enumValueIndex == (int)WaterType.Pond;
        SerializedProperty it = serializedObject.GetIterator();
        for (bool enter = true; it.NextVisible(enter); enter = false) {
            if (pond && it.propertyPath == "width") continue;
            using (new EditorGUI.DisabledScope(it.propertyPath == "m_Script")) EditorGUILayout.PropertyField(it, true);
        }
        serializedObject.ApplyModifiedProperties();
        PuzzleChecks.DrawHelpBoxes((Component)target);
    }
}

}
#endif
