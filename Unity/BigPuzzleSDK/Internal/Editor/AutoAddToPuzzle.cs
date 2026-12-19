using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BigPuzzleSDK {

// Option (off by default): a new object dropped in the scene becomes the last child of the chosen puzzle.
// The chosen puzzle is remembered per project.
[InitializeOnLoad]
internal static class AutoAddToPuzzle {
    private static string Pref { get { return "BigPuzzleSDK.AutoAddTarget." + Hash128.Compute(Application.dataPath); } }
    private static PuzzleSDK cached;
    private static string cachedId;
    private static double nextLookup;

    static AutoAddToPuzzle() {
        PuzzleChecks.ExtraInspector = DrawInspector;
#if UNITY_2021_2_OR_NEWER
        ObjectChangeEvents.changesPublished += OnChanges;
#endif
        EditorApplication.update += Tick;
        Undo.undoRedoPerformed += () => { quietUntil = EditorApplication.timeSinceStartup + 1.0; pending.Clear(); Reseed(); };
        UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += (scene, mode) => Reseed();
        UnityEditor.SceneManagement.EditorSceneManager.newSceneCreated += (scene, setup, mode) => Reseed();
        UnityEditor.SceneManagement.EditorSceneManager.sceneClosed += scene => Reseed();
        EditorApplication.delayCall += Reseed;
    }

    // The objects at the top of the scene the last time we looked: one that appears is new
    private static System.Collections.Generic.HashSet<int> roots = new System.Collections.Generic.HashSet<int>();
    private static double quietUntil;

    private static System.Collections.Generic.HashSet<int> CurrentRoots() {
        var set = new System.Collections.Generic.HashSet<int>();
        PuzzleSDK t = Target;
        if (t == null || !t.gameObject.scene.IsValid()) return set;
        foreach (GameObject g in t.gameObject.scene.GetRootGameObjects()) set.Add(g.GetInstanceID());
        return set;
    }

    private static void Reseed() { roots = CurrentRoots(); }

    // A new object is tried on every editor frame for a couple of seconds: Unity can still reparent or recreate a
    // dropped object right after its creation event, so one try is not enough. Objects that show up at the top of
    // the scene during that time count too (a recreated one has a new id).
    private static readonly System.Collections.Generic.Dictionary<int, double> pending = new System.Collections.Generic.Dictionary<int, double>();
    private const double Watch = 2.0;
    private static double watchUntil;

    private static void Tick() {
        double time = EditorApplication.timeSinceStartup;
        if (time > watchUntil) { if (pending.Count > 0) pending.Clear(); return; }
        if (!Enabled || EditorApplication.isPlayingOrWillChangePlaymode || time < quietUntil) return;
        var now = CurrentRoots();
        foreach (int id in now) if (!roots.Contains(id) && !pending.ContainsKey(id)) pending[id] = watchUntil;
        roots = now;
        foreach (int id in new System.Collections.Generic.List<int>(pending.Keys)) Move(id);
    }

    internal static bool Enabled { get { return !string.IsNullOrEmpty(EditorPrefs.GetString(Pref, "")); } }

    internal static PuzzleSDK Target {
        get {
            string id = EditorPrefs.GetString(Pref, "");
            if (string.IsNullOrEmpty(id)) { cached = null; cachedId = null; return null; }
            if (cached != null && id == cachedId) return cached;
            if (id == cachedId && EditorApplication.timeSinceStartup < nextLookup) return null;
            nextLookup = EditorApplication.timeSinceStartup + 2.0;
            cachedId = id;
            cached = GlobalObjectId.TryParse(id, out GlobalObjectId gid) ? GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) as PuzzleSDK : null;
            return cached;
        }
    }

    internal static bool IsTarget(PuzzleSDK p) { return p != null && Target == p; }

    internal static void SetTarget(PuzzleSDK p) {
        cached = p;
        if (p == null) { cachedId = null; EditorPrefs.DeleteKey(Pref); return; }
        cachedId = GlobalObjectId.GetGlobalObjectIdSlow(p).ToString();
        EditorPrefs.SetString(Pref, cachedId);
        Reseed();
    }

    private const string Tip = "New objects you drag into the scene become the last child of the selected puzzle";

    // The same dropdown in the Setup window and the PuzzleSDK Inspector
    private static void DrawDropdown() {
        var puzzles = new System.Collections.Generic.List<PuzzleSDK>();
        foreach (PuzzleSDK p in Object.FindObjectsByType<PuzzleSDK>(FindObjectsSortMode.None))
            if (p != null && !EditorUtility.IsPersistent(p)) puzzles.Add(p);
        puzzles.Sort((x, y) => string.Compare(x.gameObject.name, y.gameObject.name, System.StringComparison.OrdinalIgnoreCase));
        PuzzleSDK current = Target;
        var names = new string[puzzles.Count + 1];
        names[0] = "None";
        int index = 0;
        for (int i = 0; i < puzzles.Count; i++) {
            names[i + 1] = puzzles[i].gameObject.name + (puzzles[i].gameObject.scene.IsValid() ? "  (" + puzzles[i].gameObject.scene.name + ")" : "");
            if (puzzles[i] == current) index = i + 1;
        }
        int now = EditorGUILayout.Popup(new GUIContent("Add new objects to", Tip), index, names);
        if (now != index) SetTarget(now == 0 ? null : puzzles[now - 1]);
    }

    internal static void DrawSetup() {
        DrawDropdown();
        EditorGUILayout.LabelField(Tip, EditorStyles.wordWrappedMiniLabel);
    }

    private static void DrawInspector(PuzzleSDK puzzle) {
        GUILayout.Label("New objects", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(Tip, EditorStyles.wordWrappedMiniLabel);
        DrawDropdown();
        if (IsTarget(puzzle)) EditorGUILayout.LabelField("This puzzle is selected");
        else {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("This puzzle is not selected");
            if (GUILayout.Button(new GUIContent("Select", Tip), GUILayout.Width(70))) SetTarget(puzzle);
            EditorGUILayout.EndHorizontal();
        }
    }

#if UNITY_2021_2_OR_NEWER
    private static void OnChanges(ref ObjectChangeEventStream stream) {
        if (!Enabled || EditorApplication.isPlayingOrWillChangePlaymode) return;
        for (int i = 0; i < stream.length; i++) {
            if (stream.GetEventType(i) != ObjectChangeKind.CreateGameObjectHierarchy) continue;
            stream.GetCreateGameObjectHierarchyEvent(i, out CreateGameObjectHierarchyEventArgs e);
            pending[e.instanceId] = EditorApplication.timeSinceStartup + Watch;
            watchUntil = EditorApplication.timeSinceStartup + Watch;
        }
    }

    private static void Move(int instanceId) {
        if (EditorApplication.timeSinceStartup < quietUntil) return;
        PuzzleSDK target = Target;
        GameObject go = EditorUtility.InstanceIDToObject(instanceId) as GameObject;
        if (target == null || go == null || go.transform.parent != null || go == target.gameObject) return;
        if ((go.hideFlags & (HideFlags.HideInHierarchy | HideFlags.DontSave | HideFlags.NotEditable)) != 0) return;
        if (!go.scene.IsValid() || go.scene != target.gameObject.scene || EditorUtility.IsPersistent(go)) return;
        if (go.GetComponentInChildren<PuzzleSDK>(true) != null) return;
        Vector3 pos = go.transform.position; Quaternion rot = go.transform.rotation;
        Undo.SetTransformParent(go.transform, target.transform, "Add to puzzle");
        go.transform.SetAsLastSibling();
        go.transform.SetPositionAndRotation(pos, rot);
        Reseed();
    }
#endif
}

}
