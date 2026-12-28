// "Adjust Held / Wear / Socket Pivot" on a Custom Item: a player stands in the Scene view with the item on them, and you move the
// item itself (for the socket: a walkie talkie in it). The pivot is worked out from where it ends up. Only the pivot is changed or saved.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BigPuzzleSDK.GameAssets {

[InitializeOnLoad]
internal static class ItemPoser {
    // Where the game holds an item (its pivot) in front of a player who looks straight ahead: the cowbell's pose, which every Custom Item uses
    private static readonly Vector3 HeldSpot = new Vector3(0f, 0.18f, 0.55f);
    private static readonly Quaternion HeldTurn = Quaternion.Euler(-125.56f, 0f, 0f);

    private static PuzzleItem item;
    private static string field;   // the pivot being adjusted: pivot, wearPivot or socketPivot
    private static GameObject player, ghost, example;
    private static Vector3 playerAt, middle, exampleMiddle;   // middle: the model's centre, from its origin
    private static Quaternion playerTurn;
    private static readonly List<Renderer> hidden = new List<Renderer>();
    private static readonly List<Mesh> arms = new List<Mesh>();

    private static bool Worn => field != "pivot";   // a socket only works on a worn item
    private static bool Socket => field == "socketPivot";

    static ItemPoser() {
        PuzzleItemEditor.TogglePose = (i, f) => { if (Posing(i, f)) Stop(); else Start(i, f); };
        PuzzleItemEditor.IsPosing = Posing;
        EditorApplication.update += () => { if (PuzzleItem.posing && !Valid()) Stop(); };
        SceneView.beforeSceneGui += _ => { if (PuzzleItem.posing && Valid()) Place(); };
        SceneView.duringSceneGui += OnScene;
        AssemblyReloadEvents.beforeAssemblyReload += Stop;
        EditorApplication.playModeStateChanged += _ => Stop();
        EditorSceneManager.sceneClosing += (scene, removing) => Stop();
        PrefabStage.prefabStageClosing += _ => Stop();
    }

    private static bool Posing(PuzzleItem i, string f) => PuzzleItem.posing && item == i && field == f;
    private static bool Valid() => item != null && Selection.activeGameObject == item.gameObject && (!Worn || WornOn() > 0) && (!Socket || (Accepts() != PuzzleItemSocket.None && Field(field) != null));
    private static PuzzleItemSocket Accepts() => (PuzzleItemSocket)new SerializedObject(item).FindProperty("itemSocket").enumValueIndex;
    private static int WornOn() => new SerializedObject(item).FindProperty("wornOn").enumValueIndex;
    private static Transform Field(string name) => new SerializedObject(item).FindProperty(name).objectReferenceValue as Transform;

    private static void Start(PuzzleItem target, string pivot) {
        Stop();
        item = target;
        field = pivot;
        PuzzleItem.posing = true;
        Tools.hidden = true;
        // The player stands where the item is, upright
        Vector3 ahead = Vector3.ProjectOnPlane(item.transform.forward, Vector3.up);
        playerTurn = ahead.sqrMagnitude > 0.001f ? Quaternion.LookRotation(ahead, Vector3.up) : Quaternion.identity;
        playerAt = item.transform.position + Vector3.up * 0.75f;
        foreach (Renderer r in item.GetComponentsInChildren<Renderer>(true))
            if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); }
        MakeGhost();
        if (Socket && Field(field) == null) {   // a new one starts in the middle of the item, facing away from a player's back
            Pose(out Vector3 position, out Quaternion rotation);
            SetSocket(position + rotation * middle, playerTurn * Quaternion.Euler(0f, WornOn() == 2 ? 180f : 0f, 0f));
        }
        Place();
        SceneView view = SceneView.lastActiveSceneView;
        if (view != null) view.Frame(new Bounds(playerAt, Vector3.one * 1.6f), false);
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    private static void Stop() {
        if (!PuzzleItem.posing) return;
        PuzzleItem.posing = false;
        Tools.hidden = false;
        foreach (Renderer r in hidden) if (r != null) r.forceRenderingOff = false;
        hidden.Clear();
        if (player != null) Object.DestroyImmediate(player);
        if (ghost != null) Object.DestroyImmediate(ghost);
        if (example != null) Object.DestroyImmediate(example);
        foreach (Mesh m in arms) if (m != null) Object.DestroyImmediate(m);
        arms.Clear();
        item = null;
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    // The place on the player that the pivot goes to
    private static void Spot(out Vector3 position, out Quaternion rotation) {
        position = playerAt + playerTurn * (Worn ? GamePreviews.WearSpots[WornOn()] : HeldSpot);
        rotation = Worn ? playerTurn : playerTurn * HeldTurn;
    }

    // The item's place on the player, from its pivot (the same sum as the mod's)
    private static void Pose(out Vector3 position, out Quaternion rotation) {
        Transform t = item.transform, at = Worn ? Field("wearPivot") : null;
        if (at == null) at = Field("pivot");
        if (at == null) at = t;
        Quaternion back = Quaternion.Inverse(t.rotation);
        Spot(out Vector3 spot, out Quaternion turn);
        rotation = turn * Quaternion.Inverse(back * at.rotation);
        position = spot - rotation * (back * (at.position - t.position));
    }

    // The other way round: the pivot that puts the item there
    private static void SetPose(Vector3 position, Quaternion rotation) {
        Transform t = item.transform, at = Field(field);
        if (at == t || (Worn && at == Field("pivot"))) at = null;   // needs one of its own
        if (at == null) at = NewPivot(Worn ? "Wear Pivot" : "Held Pivot");
        Undo.RecordObject(at, "Adjust item");
        Quaternion back = Quaternion.Inverse(rotation);
        Spot(out Vector3 spot, out Quaternion turn);
        at.SetPositionAndRotation(t.position + t.rotation * (back * (spot - position)), Quaternion.Normalize(t.rotation * (back * turn)));
    }

    private static Transform NewPivot(string name) {
        var go = new GameObject(name);
        go.transform.SetParent(item.transform, false);
        Undo.RegisterCreatedObjectUndo(go, "Adjust item");
        var so = new SerializedObject(item);
        so.FindProperty(field).objectReferenceValue = go.transform;
        so.ApplyModifiedProperties();
        return go.transform;
    }

    // The socket on the item the player wears: the real one, moved along with the item
    private static void SocketPose(out Vector3 position, out Quaternion rotation) {
        Transform t = item.transform, at = Field("socketPivot");
        Pose(out Vector3 itemAt, out Quaternion itemTurn);
        Quaternion moved = itemTurn * Quaternion.Inverse(t.rotation);
        position = itemAt + moved * (at.position - t.position);
        rotation = moved * at.rotation;
    }

    private static void SetSocket(Vector3 position, Quaternion rotation) {
        Transform t = item.transform, at = Field("socketPivot");
        if (at == null || at == t) at = NewPivot("Socket Pivot");
        Pose(out Vector3 itemAt, out Quaternion itemTurn);
        Quaternion back = t.rotation * Quaternion.Inverse(itemTurn);
        Undo.RecordObject(at, "Adjust item");
        at.SetPositionAndRotation(t.position + back * (position - itemAt), Quaternion.Normalize(back * rotation));
    }

    // Where the game puts a walkie talkie in a holder: a belt's, or a backpack's (also when the socket takes both)
    private static Vector3 ExampleSpot() => Accepts() == PuzzleItemSocket.Belt ? new Vector3(0f, -0.167f, 0.06f) : new Vector3(0f, -0.13f, 0.075f);

    private static void Place() {
        if (player == null) {
            player = GamePreviews.MakePlayer(item.gameObject, " holder");
            if (player != null && !Worn) { Reach("left", -1f); Reach("right", 1f); }
        }
        if (player != null) player.transform.SetPositionAndRotation(playerAt, playerTurn);
        if (ghost == null) MakeGhost();
        Pose(out Vector3 position, out Quaternion rotation);
        ghost.transform.SetPositionAndRotation(position, rotation);
        if (!Socket) return;
        if (example == null) {
            example = GamePreviews.MakeModel("PuzzleVanillaItem WalkieTalkie", item.gameObject, " socket example");
            exampleMiddle = example != null ? Middle(example) : Vector3.zero;
        }
        if (example == null) return;
        SocketPose(out position, out rotation);
        example.transform.SetPositionAndRotation(position + rotation * ExampleSpot(), rotation);
    }

    // Puts a hand where the cowbell is gripped (0.15 m to each side of the pivot) and bends a new arm to it, like the game's own limbs
    private static void Reach(string side, float x) {
        Transform hand = player.transform.Find(GamePreviews.Prefix + " " + side + "_hand_mesh"), arm = player.transform.Find(GamePreviews.Prefix + " " + side + "_arm_visualiser");
        if (hand == null || arm == null) return;
        Vector3 start = new Vector3(0f, 0.299f, 0f), end = HeldSpot + new Vector3(0.15f * x, 0f, 0f), elbow = new Vector3(0.36f * x, 0.2f, 0.2f);
        hand.localPosition = end;

        const int rings = 16, sides = 12;
        const float thickness = 0.026f;
        var points = new Vector3[(rings + 1) * sides];
        var normals = new Vector3[points.Length];
        var triangles = new int[rings * sides * 6];
        Vector3 across = Vector3.Cross(elbow - start, end - start).normalized;   // at right angles to the whole curve
        for (int i = 0, n = 0; i <= rings; i++) {
            float t = i / (float)rings;
            Vector3 centre = Vector3.Lerp(Vector3.Lerp(start, elbow, t), Vector3.Lerp(elbow, end, t), t);
            Vector3 other = Vector3.Cross(Vector3.Lerp(elbow - start, end - elbow, t).normalized, across);
            for (int k = 0; k < sides; k++) {
                float angle = k * 2f * Mathf.PI / sides;
                int a = i * sides + k, b = i * sides + (k + 1) % sides;
                normals[a] = Mathf.Cos(angle) * across + Mathf.Sin(angle) * other;
                points[a] = centre + normals[a] * thickness;
                if (i == rings) continue;
                triangles[n++] = a; triangles[n++] = b; triangles[n++] = a + sides;
                triangles[n++] = b; triangles[n++] = b + sides; triangles[n++] = a + sides;
            }
        }
        MeshFilter filter = arm.GetComponent<MeshFilter>();
        Color[] own = filter.sharedMesh.colors;
        var mesh = new Mesh { name = side + " arm", hideFlags = HideFlags.HideAndDontSave, vertices = points, normals = normals, triangles = triangles };
        if (own.Length > 0) {
            var colors = new Color[points.Length];
            for (int i = 0; i < colors.Length; i++) colors[i] = own[0];
            mesh.colors = colors;
        }
        mesh.RecalculateBounds();
        arms.Add(mesh);
        filter.sharedMesh = mesh;
        arm.localPosition = Vector3.zero;
        arm.localRotation = Quaternion.identity;
        arm.localScale = Vector3.one;
    }

    // A copy of the item's model
    private static void MakeGhost() {
        ghost = new GameObject(GamePreviews.Prefix + " posed item") { hideFlags = HideFlags.HideAndDontSave };
        SceneManager.MoveGameObjectToScene(ghost, item.gameObject.scene);
        Transform t = item.transform;
        Quaternion back = Quaternion.Inverse(t.rotation);
        foreach (MeshFilter mf in item.GetComponentsInChildren<MeshFilter>(false)) {
            MeshRenderer from = mf.GetComponent<MeshRenderer>();
            if (from == null || !from.enabled || mf.sharedMesh == null) continue;
            var go = new GameObject(GamePreviews.Prefix + " " + mf.name) { hideFlags = HideFlags.HideAndDontSave, layer = mf.gameObject.layer };
            go.transform.SetParent(ghost.transform, false);
            go.transform.localPosition = back * (mf.transform.position - t.position);
            go.transform.localRotation = back * mf.transform.rotation;
            go.transform.localScale = mf.transform.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var to = go.AddComponent<MeshRenderer>();
            to.sharedMaterials = from.sharedMaterials;
        }
        middle = Middle(ghost);
    }

    // The centre of a model that is still at the world's origin
    private static Vector3 Middle(GameObject model) {
        Bounds? all = null;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) {
            if (all == null) all = r.bounds;
            else { Bounds b = all.Value; b.Encapsulate(r.bounds); all = b; }
        }
        return all != null ? all.Value.center : Vector3.zero;
    }

    private static void OnScene(SceneView view) {
        if (!PuzzleItem.posing || !Valid()) return;
        Event e = Event.current;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { e.Use(); Stop(); return; }

        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));   // a click beside the handle keeps the item selected
        Vector3 position, centre = Socket ? exampleMiddle : middle;
        Quaternion rotation;
        if (Socket) { SocketPose(out position, out rotation); position += rotation * ExampleSpot(); }
        else Pose(out position, out rotation);
        Vector3 at = position + rotation * centre;
        EditorGUI.BeginChangeCheck();
        Handles.TransformHandle(ref at, ref rotation);
        if (!EditorGUI.EndChangeCheck()) return;
        position = at - rotation * centre;
        if (Socket) SetSocket(position - rotation * ExampleSpot(), rotation);
        else SetPose(position, rotation);
        Place();
        view.Repaint();
    }
}

}
