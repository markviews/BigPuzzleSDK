using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using BepInEx;
using HarmonyLib;
using Mirror;
using UnityEngine;

namespace BigPuzzleSDK {

// One puzzle's entry in the save file
public class SavedPuzzle {
    public string name { get; set; }    // the puzzle's name, to make the file readable (not used to match)
    public bool won { get; set; }
    public string gourd { get; set; }   // "held", "tower" or "lost": won puzzles with a vice, or a box puzzle whose gourd has been held
    public string slot { get; set; }    // for "tower": the tower's puzzle id and the plinth's number in it, "<id>:<n>"
    public Dictionary<string, string> items { get; set; }   // Grabbable Items that save: "name [id]" -> "held"
    public Dictionary<string, string> texts { get; set; }   // Spare Signs a player wrote on: "name [id]" -> the text
    public Dictionary<string, string> switches { get; set; }   // Switches: where each is in the hierarchy -> "on" or "off"
    public Dictionary<string, string> paints { get; set; }   // Paintables: where each is in the hierarchy -> its paint's colour
    public string key { get; set; }     // the puzzle's key system: "goal" (turned in), "held" (a player had it) or "released" (out of the stone, lying somewhere); one word per Key Dispenser, comma separated
}

public class PuzzleSaveData {
    public int formatVersion { get; set; }
    public Dictionary<string, SavedPuzzle> puzzles { get; set; }   // by puzzle id
}

// Saves which modded puzzles are won and where their gourds are, next to the game's own save.
// Host only: the host's game owns the save; other players see the result through the network.
//
//   <the game's save folder>/../BigPuzzleSDK/<the game save's file id>.json
//   (Windows: %USERPROFILE%/AppData/LocalLow/House House/Big Walk/user_data/BigPuzzleSDK, next to the
//   game's own save_games folder, so it is the same whichever mod loader started the game)
//
// Written every time the game writes its save, deleted with it. Puzzles that aren't installed
// keep their entries, so reinstalling one brings its progress back.
//
// Loading, once the puzzles are built:
//   won   -> IsWon is true, the vice is open and empty, nothing fires (default puzzle state)
//   held  -> the gourd is at the spawn area (held in hands or in a backpack when saved)
//   lost  -> the gourd is on its puzzle's pillow (no pillow: the vice releases it as on a win)
//   tower -> the gourd goes back to the exact plinth it was in (else the next free one); when there are none left, the spawn area
//
// Switches and Start Switches with Saves On Reload ticked save "on" or "off" and start that way (otherwise they start off).
// A saved-on Start Switch that toggles the puzzle state starts the puzzle again. A switch
// is found again by its place in the hierarchy under the puzzle root, so moving it loses its position.
//
// A Buoy Light also saves its light: "on" or "off" ("held on" / "held off" while it is held).
//
// Grabbable Items with Saves On Reload are saved like gourds: only "held" (hand, belt or backpack)
// is written, never a position. On load a held item is laid at the spawn area; any other item
// starts where the puzzle puts it. An item loaded this way stays "held" while it lies at the spawn
// area (picking it up and putting it back there changes nothing); once it has been taken away and
// put down elsewhere it only saves while someone is holding it.
internal static class PuzzleSave {
    private const int FormatVersion = 1;
    internal const string Held = "held", Tower = "tower", Lost = "lost";

    // Next to the game's own save_games folder (not inside it, which the game reads), so every way of
    // launching the game, r2modman, the Thunderstore app or a manual BepInEx install, finds the same files
    private static string Folder => Path.Combine(UnityEngine.Application.persistentDataPath, "user_data", "BigPuzzleSDK");

    // Where this SDK used to keep them: inside the BepInEx profile, so a different profile had its own
    private static string OldFolder => Path.Combine(Paths.PluginPath, "BigPuzzleSDK", "saves");

    private static Dictionary<string, SavedPuzzle> entries;   // every puzzle in the file, installed or not
    private static string entriesUid;                         // the game save they belong to
    private static Dictionary<string, SavedPuzzle> reloadSnapshot;   // Ctrl+F2: the state just before
    private static bool applied;      // won puzzles are restored (step 1)
    private static bool gourdsPlaced; // and their gourds put back (step 2): saving may now update the entries

    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    // ---- Hooks on the game's save ----
    internal static void InstallHooks(Harmony harmony) {
        try {
            MethodInfo write = AccessTools.Method(typeof(SaveManager), GameRefs.Hooks.WriteCurrentSaveData);
            if (write == null) throw new MissingMethodException("SaveManager.WriteCurrentSaveData not found");
            harmony.Patch(write, postfix: new HarmonyMethod(typeof(PuzzleSave).GetMethod(nameof(AfterGameSaved), BindingFlags.Static | BindingFlags.NonPublic)));
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[Save] could not hook the game's save ({ex.GetType().Name}: {ex.Message}); modded puzzle progress will not be saved");
        }
        try {
            MethodInfo delete = AccessTools.Method(typeof(SaveManager), GameRefs.Hooks.DeleteSave);
            if (delete == null) throw new MissingMethodException("SaveManager.Delete not found");
            harmony.Patch(delete, prefix: new HarmonyMethod(typeof(PuzzleSave).GetMethod(nameof(BeforeGameDeleted), BindingFlags.Static | BindingFlags.NonPublic)));
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[Save] could not hook save deletion ({ex.GetType().Name}: {ex.Message}); deleted saves leave their puzzle file behind");
        }
    }

    private static void AfterGameSaved() {
        try {
            if (!NetworkServer.active || !gourdsPlaced) return;   // host only, and only once our state is loaded
            string uid = CurrentUid();
            if (uid == null || uid != entriesUid) return;   // a different save than the one loaded
            entries = Capture();
            Write(uid, entries);
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[Save] could not save modded puzzle progress: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static void BeforeGameDeleted(SaveData __0) {
        try {
            string uid = __0 != null ? __0.filenameUid : null;
            if (string.IsNullOrEmpty(uid)) return;
            string file = FileFor(uid);
            if (File.Exists(file)) {
                File.Delete(file);
                Plugin.log.LogInfo($"[Save] the game deleted a save; removed its puzzle progress ({Path.GetFileName(file)})");
            }
            if (uid == entriesUid) { entries = null; entriesUid = null; applied = false; gourdsPlaced = false; }
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[Save] could not remove the deleted save's puzzle progress: {ex.GetType().Name}: {ex.Message}");
        }
    }

    // ---- Loading (called by the loader, host only) ----

    // Every (re)build of the puzzles: what was loaded no longer describes the world until applied again
    // True from the moment the saved puzzles are restored until their gourds are put back
    internal static bool GourdsPending => applied && !gourdsPlaced;

    internal static void BeforeBuild() { applied = false; gourdsPlaced = false; }

    // Ctrl+F2: keep the progress of the puzzles being torn down, to put back after the rebuild
    internal static void SnapshotForReload() {
        if (!NetworkServer.active || !gourdsPlaced) return;
        reloadSnapshot = Capture();
    }

    // Ctrl+F3: forget everything saved for the puzzles of this game save (the file too), so the next build starts them fresh
    internal static void ClearSaved() {
        try {
            string uid = CurrentUid();
            if (uid != null) {
                string file = FileFor(uid);
                if (File.Exists(file)) File.Delete(file);
            }
            reloadSnapshot = null;
            entries = null;
            entriesUid = null;
            Plugin.log.LogInfo("[Save] cleared the saved puzzle progress");
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[Save] could not clear the saved puzzle progress: {ex.GetType().Name}: {ex.Message}");
        }
    }

    // Step 1, straight after the puzzles are built (before their first frame): won puzzles start
    // won, their vices open and empty
    internal static void ApplyBuilt() {
        if (!NetworkServer.active) return;
        string uid = CurrentUid();
        if (uid == null) {
            Plugin.log.LogWarning("[Save] no game save is loaded, so modded puzzle progress isn't loaded or saved");
            return;
        }
        if (reloadSnapshot != null && uid == entriesUid) entries = reloadSnapshot;   // Ctrl+F2: as it was a moment ago
        else { entries = Read(uid); entriesUid = uid; }
        reloadSnapshot = null;

        foreach (PuzzleSDK sdk in LoadedPuzzles()) {
            if (!entries.TryGetValue(sdk.packId, out SavedPuzzle saved) || saved == null || !saved.won) continue;
            sdk.RestoreWon();
            PuzzleGourdVice vice = ViceOf(sdk);
            if (vice == null) continue;
            // A lost gourd with no pillow to go to: the vice releases it as on a win (step 2)
            if (GourdOf(saved) == Lost && PillowOf(sdk) == null) continue;
            vice.StartEmpty();
        }
        applied = true;
    }

    // Step 2, a moment later (the gourds can be woken, the tower has its plinths): the gourds
    internal static void ApplyGourds() {
        if (!NetworkServer.active || !applied || entries == null) return;
        var picker = new SlotPicker(TowerSlots(), entries);
        int placed = 0, won = 0;
        foreach (PuzzleSDK sdk in LoadedPuzzles()) {
            if (!entries.TryGetValue(sdk.packId, out SavedPuzzle saved) || saved == null || !saved.won) continue;
            won++;
            PuzzleGourdVice vice = ViceOf(sdk);
            if (vice == null || vice.Gourd == null) continue;
            string where = GourdOf(saved);
            bool ok;
            TowerSlot plinth = where == Tower ? picker.Take(saved) : null;
            if (where == Tower && plinth == null)
                Plugin.log.LogInfo($"[Save] '{sdk.transform.root.name}': its gourd was in the tower, but {TowerReport(picker.Count, picker.Used)}; it goes to the spawn area");
            if (plinth != null) ok = vice.PlaceGourdIn(plinth.plinth, plinth.index);
            else if (where == Tower || where == Held) ok = vice.PlaceGourdAt(SpawnSpot());
            else {
                PuzzlePillow pillow = PillowOf(sdk);
                if (pillow != null) { pillow.Show(); ok = vice.PlaceGourdAt(pillow.transform.position + Vector3.up * 0.5f); }
                else { vice.Release(); ok = true; }   // rolls out of the vice
            }
            if (ok) placed++;
            else Plugin.log.LogWarning($"[Save] could not put back the gourd of '{sdk.transform.root.name}' ({where})");
        }
        // Puzzles whose gourd sits in a box: no gourd entry means nobody has held it yet, so it goes in the box.
        // Once it has been held it is never put back in the box.
        foreach (PuzzleSDK sdk in LoadedPuzzles()) {
            PuzzleBox box = PuzzleBox.HolderOf(sdk.transform.root);
            if (box == null || box.Gourd == null) continue;
            string where = null;
            TowerSlot boxPlinth = null;
            if (entries.TryGetValue(sdk.packId, out SavedPuzzle boxSaved) && boxSaved != null && !string.IsNullOrEmpty(boxSaved.gourd))
                where = GourdOf(boxSaved);
            bool ok;
            if (where == null) ok = box.PlaceInBox();
            else if (where == Tower && (boxPlinth = picker.Take(boxSaved)) != null) ok = box.PlaceGourdIn(boxPlinth.plinth, boxPlinth.index);
            else if (where == Tower || where == Held) ok = box.PlaceGourdAt(SpawnSpot());
            else {
                PuzzlePillow pillow = PillowOf(sdk);
                ok = box.PlaceGourdAt(pillow != null ? pillow.transform.position + Vector3.up * 0.5f : SpawnSpot());
                if (pillow != null) pillow.Show();
            }
            if (ok) placed++;
            else Plugin.log.LogWarning($"[Save] could not put back the gourd of '{sdk.transform.root.name}' ({where ?? "in its box"})");
        }

        // The same for a gourd in a parcel (it goes in the parcel when the puzzle starts, so only a taken one is moved).
        // A won puzzle's parcel loads open (opening it is the win), whether or not its gourd was taken.
        foreach (PuzzleSDK sdk in LoadedPuzzles()) {
            if (!entries.TryGetValue(sdk.packId, out SavedPuzzle parcelSaved) || parcelSaved == null) continue;
            PuzzleVanillaItem parcel = PuzzleVanillaItem.ParcelHolderOf(sdk.transform.root);
            if (parcel == null || parcel.ParcelGourd == null || string.IsNullOrEmpty(parcelSaved.gourd)) continue;
            string where = GourdOf(parcelSaved);
            bool ok;
            TowerSlot parcelPlinth = where == Tower ? picker.Take(parcelSaved) : null;
            if (parcelPlinth != null) ok = parcel.ParcelPlaceGourdIn(parcelPlinth.plinth, parcelPlinth.index);
            else if (where == Tower || where == Held) ok = parcel.ParcelPlaceGourdAt(SpawnSpot());
            else {
                PuzzlePillow pillow = PillowOf(sdk);
                ok = parcel.ParcelPlaceGourdAt(pillow != null ? pillow.transform.position + Vector3.up * 0.5f : SpawnSpot());
                if (pillow != null) pillow.Show();
            }
            if (ok) placed++;
            else Plugin.log.LogWarning($"[Save] could not put back the gourd of '{sdk.transform.root.name}' ({where})");
        }

        int itemsBack = PlaceHeldItems();
        int keysBack = PlaceKeys();
        if (keysBack > 0) Plugin.log.LogInfo($"[Save] {keysBack} key(s) let go of the stone");
        gourdsPlaced = true;
        if (itemsBack > 0) Plugin.log.LogInfo($"[Save] {itemsBack} held item(s) put at the spawn area");
        if (won > 0 || entries.Count > 0)
            Plugin.log.LogInfo($"[Save] modded puzzle progress loaded: {won} won puzzle(s), {placed} gourd(s) put back");
    }

    // Items that were held when saved: laid at the spawn area
    private static int PlaceHeldItems() {
        int count = 0;
        foreach (PuzzleSDK sdk in LoadedPuzzles()) {
            if (!entries.TryGetValue(sdk.packId, out SavedPuzzle saved) || saved == null || saved.items == null) continue;
            int root = sdk.transform.root.GetInstanceID();
            foreach (KeyValuePair<string, string> entry in saved.items) {
                // "held", or for a buoy: "on", "off", "held on", "held off"
                string value = entry.Value ?? "";
                bool held = value == Held || value.StartsWith(Held + " ");
                bool lightOn = value == "on" || value.EndsWith(" on");
                bool lightKnown = lightOn || value == "off" || value.EndsWith(" off");
                ulong id = IdOf(entry.Key);
                foreach (ISavedHeld item in SavedHeldItems()) {
                    if (item.ItemId != id || item.Owner.transform.root.GetInstanceID() != root) continue;
                    PuzzleVanillaItem buoy = BuoyOf(item);
                    if (buoy != null && lightKnown) buoy.RestoreLight(lightOn);
                    if (held && item.SavesOnReload) { item.SendTo(SpawnSpot()); count++; }
                    break;
                }
            }
        }
        // Spare Signs a player had written on
        foreach (PuzzleSDK sdk in LoadedPuzzles()) {
            if (!entries.TryGetValue(sdk.packId, out SavedPuzzle saved) || saved == null || saved.texts == null) continue;
            int root = sdk.transform.root.GetInstanceID();
            foreach (KeyValuePair<string, string> entry in saved.texts) {
                ulong id = IdOf(entry.Key);
                foreach (ISavedHeld item in SavedHeldItems()) {
                    PuzzleVanillaItem sign = item as PuzzleVanillaItem;
                    if (sign == null || sign.ItemId != id || sign.Owner.transform.root.GetInstanceID() != root) continue;
                    sign.RestoreText(entry.Value);
                    break;
                }
            }
        }
        return count;
    }

    // ---- Keys: one value for a puzzle's key system ----
    // A puzzle with one Key Dispenser saves one word: "goal", "held" or "released". With several dispensers the words are
    // listed in the dispensers' order in the hierarchy, separated by commas, with "-" for a key still in its stone.
    private static List<PuzzleKeyDispenser> KeyDispensersOf(int root) {
        var list = new List<PuzzleKeyDispenser>();
        foreach (PuzzleVanillaCopy c in PuzzleVanillaCopy.all) {
            PuzzleKeyDispenser d = c as PuzzleKeyDispenser;
            if (d != null && d.transform.root.GetInstanceID() == root) list.Add(d);
        }
        list.Sort((x, y) => string.CompareOrdinal(SwitchKey(x.transform), SwitchKey(y.transform)));
        return list;
    }

    private static List<PuzzleKeyGoal> KeyGoalsOf(int root) {
        var goals = new List<PuzzleKeyGoal>();
        foreach (PuzzleVanillaCopy c in PuzzleVanillaCopy.all) {
            PuzzleKeyGoal g = c as PuzzleKeyGoal;
            if (g != null && g.transform.root.GetInstanceID() == root) goals.Add(g);
        }
        goals.Sort((x, y) => string.CompareOrdinal(SwitchKey(x.transform), SwitchKey(y.transform)));
        return goals;
    }

    private static string KeyStateOf(int root) {
        List<PuzzleKeyDispenser> dispensers = KeyDispensersOf(root);
        if (dispensers.Count == 0) return null;
        List<PuzzleKeyGoal> goals = KeyGoalsOf(root);
        var states = new List<string>();
        bool any = false;
        foreach (PuzzleKeyDispenser d in dispensers) {
            string state = d.SaveState(goals);
            if (state != null) any = true;
            states.Add(state ?? "-");
        }
        return any ? string.Join(",", states) : null;
    }

    // Loading: each key is let go of, and goes back to its goal or to the spawn area. A key that was out of the stone but neither
    // turned in nor held is only let go of.
    private static int PlaceKeys() {
        int count = 0;
        foreach (PuzzleSDK sdk in LoadedPuzzles()) {
            if (!entries.TryGetValue(sdk.packId, out SavedPuzzle saved) || saved == null || string.IsNullOrEmpty(saved.key)) continue;
            int root = sdk.transform.root.GetInstanceID();
            List<PuzzleKeyDispenser> dispensers = KeyDispensersOf(root);
            var goalsLeft = KeyGoalsOf(root);
            string[] states = saved.key.Split(',');
            for (int i = 0; i < dispensers.Count && i < states.Length; i++) {
                string state = states[i].Trim();
                if (state != PuzzleKeyDispenser.InGoal && state != PuzzleKeyDispenser.Held && state != PuzzleKeyDispenser.Out) continue;
                PuzzleKeyGoal goal = null;
                if (state == PuzzleKeyDispenser.InGoal) {
                    bool big = dispensers[i].keyType == PuzzleKeyType.Big;
                    if (big && dispensers[i].keyGoal != null && goalsLeft.Contains(dispensers[i].keyGoal)) goal = dispensers[i].keyGoal;   // the one it names
                    else foreach (PuzzleKeyGoal g in goalsLeft) if (g.TakesBigKey == big) { goal = g; break; }   // each goal takes one key
                    if (goal != null) goalsLeft.Remove(goal);
                }
                dispensers[i].RestoreKey(state, goal, SpawnSpot());
                count++;
            }
        }
        return count;
    }

    // Where a Switch is under its puzzle root, by name and sibling number: "Room#0/Lights#2/Switch#1"
    private static string SwitchKey(PuzzleSwitch s) { return SwitchKey(s.transform); }
    private static string StartSwitchKey(PuzzleStartSwitch s) { return "start " + SwitchKey(s.transform); }
    private static string PokeKey(PuzzlePokeButton b) { return "poke " + SwitchKey(b.transform); }

    private static string SwitchKey(Transform t) {
        string path = t.name + "#" + t.GetSiblingIndex();
        for (Transform p = t.parent; p != null && p != t.root; p = p.parent)
            path = p.name + "#" + p.GetSiblingIndex() + "/" + path;
        return path;
    }

    // What the save says about this switch: true = left on, false = left off, null = nothing saved (or not the host: the others
    // follow the host's value). A saved position takes priority over the switch's Default State.
    internal static bool? SavedSwitch(PuzzleSwitch s) { return SavedPosition(s.transform, SwitchKey(s)); }

    // The same for a Start Switch that saves on reload
    internal static bool? SavedStartSwitch(PuzzleStartSwitch s) { return SavedPosition(s.transform, StartSwitchKey(s)); }

    // The same for a Poke Button that saves on reload: true = it had been pressed (and not re-armed)
    internal static bool? SavedPokeButton(PuzzlePokeButton b) { return SavedPosition(b.transform, PokeKey(b)); }

    // The paint a Paintable that saves on reload had on it, null = none
    internal static string SavedPaint(PuzzlePaintable p) {
        if (!NetworkServer.active || !applied || entries == null) return null;
        int root = p.transform.root.GetInstanceID();
        foreach (PuzzleSDK sdk in LoadedPuzzles())
            if (sdk.transform.root.GetInstanceID() == root && entries.TryGetValue(sdk.packId, out SavedPuzzle saved)
                && saved?.paints != null && saved.paints.TryGetValue(SwitchKey(p.transform), out string paint)) return paint;
        return null;
    }

    private static bool? SavedPosition(Transform t, string key) {
        if (!NetworkServer.active || !applied || entries == null) return null;
        try {
            int root = t.root.GetInstanceID();
            foreach (PuzzleSDK sdk in LoadedPuzzles()) {
                if (sdk.transform.root.GetInstanceID() != root) continue;
                if (entries.TryGetValue(sdk.packId, out SavedPuzzle saved) && saved != null && saved.switches != null
                    && saved.switches.TryGetValue(key, out string value)) return value == "on";
                return null;
            }
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[Save] could not read the saved position of switch '{t.name}': {ex.GetType().Name}: {ex.Message}");
        }
        return null;
    }

    private static string KeyOf(ISavedHeld item) => item.Owner.name + " [" + item.ItemId + "]";

    // The Vanilla Item if it is a buoy (a buoy also saves whether its light is on)
    private static PuzzleVanillaItem BuoyOf(ISavedHeld item) {
        PuzzleVanillaItem vanilla = item as PuzzleVanillaItem;
        return vanilla != null && vanilla.IsBuoy ? vanilla : null;
    }

    // Grabbable Items and Vanilla Items
    private static IEnumerable<ISavedHeld> SavedHeldItems() {
        foreach (PuzzleItem item in PuzzleItem.Items()) yield return item;
        foreach (PuzzleVanillaCopy c in PuzzleVanillaCopy.all) {
            PuzzleVanillaItem vanilla = c as PuzzleVanillaItem;
            if (vanilla != null) yield return vanilla;
        }
    }

    // The id between the brackets (the name is only there to make the file readable)
    private static ulong IdOf(string key) {
        int a = key.LastIndexOf('['), b = key.LastIndexOf(']');
        return a >= 0 && b > a && ulong.TryParse(key.Substring(a + 1, b - a - 1), out ulong id) ? id : 0UL;
    }

    // ---- Reading the world ----

    // Every loaded puzzle that can be won (not the tower), with an id
    private static List<PuzzleSDK> LoadedPuzzles() {
        var list = new List<PuzzleSDK>();
        foreach (PuzzleSDK sdk in PuzzleSDK.all.ToArray()) {
            if (sdk == null || string.IsNullOrEmpty(sdk.packId) || sdk.puzzleType == PuzzleType.Tower) continue;
            if (!sdk.gameObject.activeInHierarchy) continue;   // switched off by a PuzzleHider
            list.Add(sdk);
        }
        list.Sort((a, b) => string.CompareOrdinal(a.packId, b.packId));   // the same tower order every time
        return list;
    }

    // The file's entries with the loaded puzzles' current state written over them
    private static Dictionary<string, SavedPuzzle> Capture() {
        var result = new Dictionary<string, SavedPuzzle>(entries ?? new Dictionary<string, SavedPuzzle>());
        foreach (PuzzleSDK sdk in LoadedPuzzles()) {
            var saved = new SavedPuzzle { name = sdk.transform.root.name, won = sdk.IsWon };
            if (sdk.IsWon) {
                PuzzleGourdVice vice = ViceOf(sdk);
                if (vice != null) { saved.gourd = WhereIs(vice.Gourd); saved.slot = SlotOf(vice.Gourd, saved.gourd); }
            }
            // A gourd in a box: only saved once someone has held it (no entry = still in the box)
            PuzzleBox box = PuzzleBox.HolderOf(sdk.transform.root);
            if (box != null && box.GourdTaken) { saved.gourd = WhereIs(box.Gourd); saved.slot = SlotOf(box.Gourd, saved.gourd); }
            PuzzleVanillaItem parcel = PuzzleVanillaItem.ParcelHolderOf(sdk.transform.root);
            if (parcel != null && parcel.ParcelGourdTaken) { saved.gourd = WhereIs(parcel.ParcelGourd); saved.slot = SlotOf(parcel.ParcelGourd, saved.gourd); }
            if (sdk.IsWon && (box != null || parcel != null) && string.IsNullOrEmpty(saved.gourd)) saved.gourd = Lost;
            int root = sdk.transform.root.GetInstanceID();
            foreach (ISavedHeld item in SavedHeldItems()) {
                if (item.Owner.transform.root.GetInstanceID() != root) continue;
                bool held = item.SavesOnReload && item.CountsAsHeld();
                PuzzleVanillaItem buoy = BuoyOf(item);
                PuzzleVanillaItem vanilla = item as PuzzleVanillaItem;
                if (vanilla != null && vanilla.TryGetWrittenText(out string written)) {
                    if (saved.texts == null) saved.texts = new Dictionary<string, string>();
                    saved.texts[KeyOf(item)] = written;
                }
                if (buoy == null && !held) continue;
                if (saved.items == null) saved.items = new Dictionary<string, string>();
                // A buoy also saves whether its light is on: "on" / "off", with "held " in front when held
                saved.items[KeyOf(item)] = buoy == null ? Held : (held ? Held + " " : "") + (buoy.LightOn ? "on" : "off");
            }
            // Switches. One that hasn't settled yet keeps the position the file already had for it
            Dictionary<string, string> before = null;
            if (result.TryGetValue(sdk.packId, out SavedPuzzle old) && old != null) before = old.switches;
            foreach (PuzzleSwitch sw in PuzzleSwitch.all.ToArray()) {
                if (sw == null || !sw.SavesOnReload || sw.transform.root.GetInstanceID() != root) continue;
                string key = SwitchKey(sw), value = sw.IsOn ? "on" : "off";
                if (!sw.Settled) { if (before == null || !before.TryGetValue(key, out value)) continue; }
                if (saved.switches == null) saved.switches = new Dictionary<string, string>();
                saved.switches[key] = value;
            }
            foreach (PuzzleStartSwitch sw in PuzzleStartSwitch.all.ToArray()) {
                if (sw == null || !sw.SavesOnReload || sw.transform.root.GetInstanceID() != root) continue;
                string key = StartSwitchKey(sw), value = sw.IsOn ? "on" : "off";
                if (!sw.Settled) { if (before == null || !before.TryGetValue(key, out value)) continue; }
                if (saved.switches == null) saved.switches = new Dictionary<string, string>();
                saved.switches[key] = value;
            }
            foreach (PuzzlePokeButton button in PuzzlePokeButton.all.ToArray()) {
                if (button == null || !button.Saves || button.transform.root.GetInstanceID() != root) continue;
                string key = PokeKey(button), value = button.WasPressed ? "on" : "off";
                if (!button.Settled) { if (before == null || !before.TryGetValue(key, out value)) continue; }
                if (saved.switches == null) saved.switches = new Dictionary<string, string>();
                saved.switches[key] = value;
            }
            foreach (PuzzleVanillaCopy c in PuzzleVanillaCopy.all) {
                PuzzlePaintable paintable = c as PuzzlePaintable;
                if (paintable == null || !paintable.SavesOnReload || paintable.transform.root.GetInstanceID() != root) continue;
                string key = SwitchKey(paintable.transform), paint = paintable.SavedText;
                if (!paintable.Settled) old?.paints?.TryGetValue(key, out paint);
                if (paint == null) continue;
                if (saved.paints == null) saved.paints = new Dictionary<string, string>();
                saved.paints[key] = paint;
            }
            saved.key = KeyStateOf(root);
            result[sdk.packId] = saved;
        }
        return result;
    }

    // Where a puzzle's gourd is now. Not out yet (the vice still opening) or anywhere else: lost.
    internal static string WhereIs(GameObject gourd) {
        if (gourd == null || !gourd.activeInHierarchy) return Lost;
        Prop prop = gourd.GetComponent<Prop>();
        if (prop == null) return Lost;
        try {
            if (prop.exclusiveHolder != null) return Held;   // in someone's hands
            PuzzleItem holder = PuzzleItem.SocketHolding(prop);
            if (holder != null) return holder.SocketSaves ? Held : Lost;
            if (prop.isInInventory) return Held;
            PropHome home = prop.currentHome;
            if (home == null) return Lost;
            if (home.parentCharacter != null || home.isInventory) return Held;   // a backpack or pocket
            foreach (PuzzleGourdPlinth plinth in PuzzleGourdPlinth.all) {
                if (plinth == null || plinth.SlotOfHome(home) < 0) continue;
                PuzzleSDK owner = plinth.GetComponentInParent<PuzzleSDK>();
                if (owner != null && owner.puzzleType == PuzzleType.Tower) return Tower;
            }
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[Save] could not tell where a gourd is: {ex.GetType().Name}: {ex.Message}");
        }
        return Lost;
    }

    // One gourd slot of a tower: a single plinth has slot 0, a 4, 5 or 6 slot tower has several
    private sealed class TowerSlot {
        internal PuzzleGourdPlinth plinth;
        internal int index;
    }

    // "<tower id>:<plinth number>.<slot number>"; a saved value without ".<slot>" is slot 0
    private static string SlotKey(string packId, int plinthNumber, int slot) { return packId + ":" + plinthNumber + "." + slot; }
    private static string Normal(string key) { return key.IndexOf('.') >= 0 ? key : key + ".0"; }

    // The slot a tower gourd sits in: its tower's puzzle id, the plinth's number among that tower's plinths, the slot in it
    private static string SlotOf(GameObject gourd, string where) {
        if (where != Tower || gourd == null) return null;
        try {
            PropHome home = gourd.GetComponent<Prop>().currentHome;
            foreach (PuzzleGourdPlinth plinth in PuzzleGourdPlinth.all) {
                int slot = plinth == null ? -1 : plinth.SlotOfHome(home);
                if (slot < 0) continue;
                PuzzleSDK owner = plinth.GetComponentInParent<PuzzleSDK>();
                if (owner == null || owner.puzzleType != PuzzleType.Tower) continue;
                int n = 0;
                foreach (PuzzleGourdPlinth p in owner.GetComponentsInChildren<PuzzleGourdPlinth>(true)) {
                    if (p.GetInstanceID() == plinth.GetInstanceID()) return SlotKey(owner.packId, n, slot);
                    n++;
                }
            }
        } catch (Exception) { }
        return null;
    }

    // Hands out slots: the exact one a gourd was saved in if it is still free, else the next free one in order
    private sealed class SlotPicker {
        private readonly Dictionary<string, TowerSlot> exact = new Dictionary<string, TowerSlot>();
        private readonly HashSet<string> reserved = new HashSet<string>();
        private readonly List<TowerSlot> free;
        private int next;
        internal int Count => free.Count;
        internal int Used => next;

        internal SlotPicker(List<TowerSlot> free, Dictionary<string, SavedPuzzle> entries) {
            this.free = free;
            foreach (PuzzleSDK tower in PuzzleSDK.all.ToArray()) {
                if (tower == null || tower.puzzleType != PuzzleType.Tower || !tower.gameObject.activeInHierarchy) continue;
                int n = 0;
                foreach (PuzzleGourdPlinth p in tower.GetComponentsInChildren<PuzzleGourdPlinth>(true)) {
                    for (int i = 0; p != null && i < p.HomeCount; i++)
                        if (p.SlotFree(i)) exact[SlotKey(tower.packId, n, i)] = new TowerSlot { plinth = p, index = i };
                    n++;
                }
            }
            foreach (SavedPuzzle saved in entries.Values)
                if (saved != null && saved.gourd == Tower && saved.slot != null && exact.ContainsKey(Normal(saved.slot)))
                    reserved.Add(Normal(saved.slot));
        }

        internal TowerSlot Take(SavedPuzzle saved) {
            if (saved != null && saved.slot != null && exact.TryGetValue(Normal(saved.slot), out TowerSlot slot)) {
                exact.Remove(Normal(saved.slot));
                reserved.Remove(Normal(saved.slot));
                return slot;
            }
            while (next < free.Count && IsReserved(free[next])) next++;
            return next < free.Count ? free[next++] : null;
        }

        private bool IsReserved(TowerSlot slot) {
            foreach (string key in reserved)
                if (exact.TryGetValue(key, out TowerSlot s) && s.plinth == slot.plinth && s.index == slot.index) return true;
            return false;
        }
    }

    private static string GourdOf(SavedPuzzle saved) {
        string g = saved.gourd;
        return g == Held || g == Tower ? g : Lost;
    }

    private static PuzzleGourdVice ViceOf(PuzzleSDK sdk) {
        int root = sdk.transform.root.GetInstanceID();
        foreach (PuzzleGourdVice vice in PuzzleGourdVice.all)
            if (vice != null && vice.transform.root.GetInstanceID() == root) return vice;
        return PuzzleHider.FirstShown<PuzzleGourdVice>(sdk);   // before its Start (step 1)
    }

    private static PuzzlePillow PillowOf(PuzzleSDK sdk) { return PuzzleHider.FirstShown<PuzzlePillow>(sdk); }

    // Why a tower gourd found no plinth, for the log
    private static string TowerReport(int slots, int used) {
        int towers = 0, plinths = 0;
        foreach (PuzzleSDK sdk in PuzzleSDK.all)
            if (sdk != null && sdk.puzzleType == PuzzleType.Tower && sdk.gameObject.activeInHierarchy) {
                towers++;
                plinths += sdk.GetComponentsInChildren<PuzzleGourdPlinth>(true).Length;
            }
        int puzzles = 0;
        foreach (PuzzleSDK sdk in PuzzleSDK.all)
            if (sdk != null && sdk.puzzleType == PuzzleType.Puzzle && sdk.gameObject.activeInHierarchy) puzzles++;
        if (towers == 0) return "no puzzle with Puzzle Type = Tower is loaded";
        return $"the tower has no free plinth ({used} of {slots} in use filled; tower plinths {plinths}, modded puzzles of type Puzzle {puzzles})";
    }

    // The loaded towers' free slots in fill order: tower by tower, plinth by plinth in hierarchy order
    private static List<TowerSlot> TowerSlots() {
        var list = new List<TowerSlot>();
        foreach (PuzzleSDK sdk in PuzzleSDK.all) {
            if (sdk == null || sdk.puzzleType != PuzzleType.Tower || !sdk.gameObject.activeInHierarchy) continue;
            foreach (PuzzleGourdPlinth p in sdk.GetComponentsInChildren<PuzzleGourdPlinth>(false))
                for (int i = 0; p != null && i < p.HomeCount; i++)
                    if (p.SlotFree(i)) list.Add(new TowerSlot { plinth = p, index = i });
        }
        return list;
    }

    // Where held gourds come back: the game's own spawn spot for items, else beside the host
    private static Vector3 SpawnSpot() {
        try {
            InventorySpawn spawn = UnityEngine.Object.FindObjectOfType<InventorySpawn>();
            if (spawn != null) return spawn.GetNextSpawnPosition() + Vector3.up * 0.5f;
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[Save] could not find the item spawn spot: {ex.GetType().Name}: {ex.Message}");
        }
        NetworkIdentity player = NetworkClient.localPlayer;
        if (player != null) return player.transform.position + player.transform.forward * 1.5f + Vector3.up;
        return Vector3.zero;
    }

    // ---- The file ----

    private static string CurrentUid() {
        try {
            SaveManager manager = SaveManager.instance;
            SaveData data = manager != null ? manager.currentData : null;
            string uid = data != null ? data.filenameUid : null;
            if (string.IsNullOrEmpty(uid)) return null;
            foreach (char ch in Path.GetInvalidFileNameChars()) uid = uid.Replace(ch, '_');
            return uid;
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[Save] could not read which game save is loaded: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    private static string FileFor(string uid) => Path.Combine(Folder, uid + ".json");

    private static Dictionary<string, SavedPuzzle> Read(string uid) {
        string file = FileFor(uid);
        var empty = new Dictionary<string, SavedPuzzle>();
        if (!File.Exists(file)) {
            // Progress saved by an older version, in this profile's plugins folder: bring it over (the old file stays)
            string old = Path.Combine(OldFolder, uid + ".json");
            try {
                if (File.Exists(old)) {
                    Directory.CreateDirectory(Folder);
                    File.Copy(old, file);
                    Plugin.log.LogInfo($"[Save] copied {Path.GetFileName(old)} from the old save folder to {Folder}");
                }
            } catch (Exception ex) {
                Plugin.log.LogWarning($"[Save] could not copy the old save file: {ex.GetType().Name}: {ex.Message}");
            }
            if (!File.Exists(file)) return empty;
        }
        try {
            PuzzleSaveData data = JsonSerializer.Deserialize<PuzzleSaveData>(File.ReadAllText(file));
            if (data != null && data.formatVersion > FormatVersion)
                Plugin.log.LogWarning($"[Save] {Path.GetFileName(file)} was written by a newer BigPuzzleSDK; reading what this version understands");
            return data?.puzzles ?? empty;
        } catch (Exception ex) {
            // Keep the unreadable file for the player, and start this save's progress fresh
            string broken = Path.Combine(Folder, uid + ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
            try { File.Move(file, broken); } catch (Exception) { }
            Plugin.log.LogError($"[Save] {Path.GetFileName(file)} could not be read ({ex.GetType().Name}: {ex.Message}); moved it to {Path.GetFileName(broken)} and starting fresh");
            return empty;
        }
    }

    // Written to a temporary file first, then swapped in, so a crash mid-write can't break the save
    private static void Write(string uid, Dictionary<string, SavedPuzzle> puzzles) {
        Directory.CreateDirectory(Folder);
        string file = FileFor(uid), temp = file + ".tmp";
        var data = new PuzzleSaveData { formatVersion = FormatVersion, puzzles = puzzles };
        File.WriteAllText(temp, JsonSerializer.Serialize(data, JsonOptions));
        File.Move(temp, file, true);
    }
}

} // namespace BigPuzzleSDK
