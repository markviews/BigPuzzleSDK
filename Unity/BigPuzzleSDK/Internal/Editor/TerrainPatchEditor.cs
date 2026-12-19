// BigPuzzleSDK: the Terrain Patch's Inspector and Scene view tools: a palette of the game's ground layers and plants, and brushes that
// paint them onto the patch's editor view (a Unity Terrain), which is baked into the patch for the mod to apply in game.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BigPuzzleSDK.GameAssets {

[CustomEditor(typeof(PuzzleTerrainPatch))]
internal class TerrainPatchEditor : Editor {
    private enum Tool { Off, Plants }

    private static Tool tool = Tool.Off;
    private static readonly HashSet<int> selected = new HashSet<int> { 53 };
    private static float radius = 6f, density = 0.5f, spacing = 1.5f, minScale = 0.8f, maxScale = 1.25f;
    private static bool randomRotation = true;
    private static string filter = "";
    private static Vector2 scroll;
    private static readonly Dictionary<int, Texture2D> thumbs = new Dictionary<int, Texture2D>();
    private static float plantCarry;
    private static bool stroke;

    public override void OnInspectorGUI() {
        var patch = (PuzzleTerrainPatch)target;
        if (!patch.Standalone) EditorGUILayout.HelpBox("Edit vanilla terrain. Select Standalone to create a new terrain.", MessageType.None);

        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("sizeX"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("sizeZ"));
        SerializedProperty standaloneProp = serializedObject.FindProperty("standalone");
        bool wasStandalone = standaloneProp.boolValue;
        EditorGUILayout.PropertyField(standaloneProp);
        bool baseChanged = false;
        if (standaloneProp.boolValue) {
            SerializedProperty bl = serializedObject.FindProperty("baseLayer");
            if (TerrainPatchGame.Loaded) {
                int now = EditorGUILayout.Popup("Base ground", bl.intValue, TerrainPatchGame.LayerTitles);
                if (now != bl.intValue) { bl.intValue = now; baseChanged = true; }
            }
        } else EditorGUILayout.PropertyField(serializedObject.FindProperty("clearGameTrees"));
        serializedObject.ApplyModifiedProperties();
        if ((wasStandalone != standaloneProp.boolValue || baseChanged) && TerrainPatchGame.Loaded) TerrainPatchBuilder.Rebuild(patch);

        if (!TerrainPatchGame.Loaded && !TerrainPatchGame.Restore()) {
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("The terrain tools need the game's ground textures and plants. Click Import Components in Tools > Big Puzzle SDK > Setup (they are read from your own copy of Big Walk and are never saved in your project or exported)." +
                                    (string.IsNullOrEmpty(TerrainPatchGame.LastError) ? "" : "\n\n" + TerrainPatchGame.LastError), MessageType.Info);
            return;
        }
        if (!patch.Standalone && !TerrainPatchGame.HasWorld) {
            EditorGUILayout.HelpBox("The game's ground heights haven't been read yet, so the patch is flat. Click Import Components in Tools > Big Puzzle SDK > Setup.", MessageType.Warning);
        }
        Terrain view = TerrainPatchBuilder.ViewOf(patch);
        if (view == null) {
            if (GUILayout.Button("Show the patch")) TerrainPatchBuilder.Build(patch);
            return;
        }

        EditorGUILayout.Space();
        if (!patch.Standalone && GUILayout.Button("Select the terrain", GUILayout.Height(26))) Selection.activeGameObject = view.gameObject;
        if (!patch.Standalone && GUILayout.Button("Reset to the game's ground heights")) {
            if (EditorUtility.DisplayDialog("Reset the shape", "Throw away every height change in this patch?", "Reset", "Cancel")) TerrainPatchBuilder.Rebuild(patch, false);
        }
    }

    // ---- palette ----

    private static string Short(string s) { return s.Length > 12 ? s.Substring(0, 11) + "." : s; }

    private void PlantPalette() {
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Plants (click to choose, Ctrl-click to add more)", EditorStyles.boldLabel);
        filter = EditorGUILayout.TextField("Search", filter);
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Height(260));
        int made = 0;
        for (int i = 0; i < TerrainPlantTable.Plants.Length; i++) {
            string name = TerrainPlantTable.Plants[i][0];
            if (!string.IsNullOrEmpty(filter) && name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Rect r = GUILayoutUtility.GetRect(10, 40, GUILayout.ExpandWidth(true));
            bool on = selected.Contains(i);
            if (on) EditorGUI.DrawRect(r, new Color(0.25f, 0.5f, 0.9f, 0.35f));
            Texture2D thumb = null;
            if (!thumbs.TryGetValue(i, out thumb) || thumb == null) {
                if (made < 8 && Event.current.type == EventType.Repaint) { thumb = Thumb(i); made++; }
            }
            if (thumb != null) GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, 36, 36), thumb, ScaleMode.ScaleToFit, false);
            GUI.Label(new Rect(r.x + 44, r.y + 2, r.width - 44, 18), name, EditorStyles.label);
            GUI.Label(new Rect(r.x + 44, r.y + 20, r.width - 44, 16), (i >= 78 ? "the game's underwater plant" : "in the game: " + TerrainPlantTable.Plants[i][5]), EditorStyles.miniLabel);
            if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) {
                if (Event.current.control || Event.current.command || Event.current.shift) { if (!selected.Remove(i)) selected.Add(i); }
                else { selected.Clear(); selected.Add(i); }
                Event.current.Use();
                Repaint();
            }
        }
        EditorGUILayout.EndScrollView();
        if (made > 0) Repaint();
    }

    private static Texture2D Thumb(int i) {
        Mesh mesh = TerrainPatchGame.PlantMeshes[i];
        Material mat = TerrainPatchGame.PlantMaterials[i];
        if (mesh == null || mat == null) return null;
        var pru = new PreviewRenderUtility();
        try {
            Camera cam = pru.camera;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.22f, 0.26f, 0.22f, 1f);
            cam.fieldOfView = 30f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1000f;
            Bounds b = mesh.bounds;
            float r = Mathf.Max(0.4f, b.extents.magnitude);
            cam.transform.position = b.center + new Vector3(0f, 0f, -r / Mathf.Sin(15f * Mathf.Deg2Rad) * 1.05f);
            cam.transform.rotation = Quaternion.identity;
            pru.BeginStaticPreview(new Rect(0, 0, 72, 72));
            pru.DrawMesh(mesh, Matrix4x4.identity, mat, 0);
            cam.Render();
            Texture2D t = pru.EndStaticPreview();
            if (t != null) t.hideFlags = HideFlags.HideAndDontSave;
            thumbs[i] = t;
            return t;
        } catch (Exception) {
            thumbs[i] = null;
            return null;
        } finally {
            pru.Cleanup();
        }
    }

    // ---- whole-patch actions ----

    private static void ClearPlants(PuzzleTerrainPatch patch) {
        TerrainData td = TerrainPatchBuilder.ViewOf(patch).terrainData;
        if (td.treeInstanceCount > 0 && !EditorUtility.DisplayDialog("Clear plants", "Remove all " + td.treeInstanceCount + " plants from this patch?", "Remove", "Cancel")) return;
        Undo.RegisterCompleteObjectUndo(td, "Clear terrain patch plants");
        td.SetTreeInstances(new TreeInstance[0], true);
        TerrainPatchBuilder.Bake(patch, true);
    }

    // ---- Scene view ----

    private void OnSceneGUI() {
        if (tool != Tool.Plants) return;
        var patch = (PuzzleTerrainPatch)target;
        Terrain terrain = TerrainPatchBuilder.ViewOf(patch);
        if (terrain == null || terrain.terrainData == null) return;
        Event e = Event.current;
        int id = GUIUtility.GetControlID(FocusType.Passive);
        if (e.type == EventType.Layout) HandleUtility.AddDefaultControl(id);

        TerrainCollider col = terrain.GetComponent<TerrainCollider>();
        RaycastHit hit = default;
        bool over = col != null && col.Raycast(HandleUtility.GUIPointToWorldRay(e.mousePosition), out hit, 100000f);
        if (over) DrawBrush(terrain, hit.point);
        if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag) SceneView.RepaintAll();
        if (e.alt || e.button != 0) return;

        if (e.type == EventType.MouseDown && over) {
            Undo.RegisterCompleteObjectUndo(terrain.terrainData, "Place terrain patch plants");
            stroke = true;
            plantCarry = 1f;
            PlacePlants(terrain.terrainData, hit.point - terrain.transform.position);
            e.Use();
        } else if (e.type == EventType.MouseDrag && stroke && over) {
            PlacePlants(terrain.terrainData, hit.point - terrain.transform.position);
            e.Use();
        } else if (e.type == EventType.MouseUp && stroke) {
            stroke = false;
            TerrainPatchBuilder.Bake(patch, true);
            e.Use();
        }
    }

    private static void DrawBrush(Terrain terrain, Vector3 center) {
        Handles.color = new Color(0.3f, 0.9f, 0.4f, 0.9f);
        const int steps = 48;
        var pts = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++) {
            float a = i * Mathf.PI * 2f / steps;
            float x = center.x + Mathf.Cos(a) * radius, z = center.z + Mathf.Sin(a) * radius;
            pts[i] = new Vector3(x, terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y + 0.1f, z);
        }
        Handles.DrawAAPolyLine(3f, pts);
    }

    private static void PlacePlants(TerrainData td, Vector3 local) {
        if (selected.Count == 0) return;
        var chosen = new List<int>(selected);
        TreeInstance[] existing = td.treeInstances;
        var list = new List<TreeInstance>(existing);
        Vector3 size = td.size;
        plantCarry += density * Mathf.PI * radius * radius * 0.04f;
        int count = Mathf.FloorToInt(plantCarry);
        plantCarry -= count;
        float minSq = spacing * spacing;
        int placed = 0;
        for (int n = 0; n < count * 3 && placed < count; n++) {
            float a = UnityEngine.Random.value * Mathf.PI * 2f, d = Mathf.Sqrt(UnityEngine.Random.value) * radius;
            float x = local.x + Mathf.Cos(a) * d, z = local.z + Mathf.Sin(a) * d;
            if (x < 0f || z < 0f || x > size.x || z > size.z) continue;
            bool tooClose = false;
            for (int i = 0; i < list.Count && !tooClose; i++) {
                float ex = list[i].position.x * size.x - x, ez = list[i].position.z * size.z - z;
                if (ex * ex + ez * ez < minSq) tooClose = true;
            }
            if (tooClose) continue;
            float nx = x / size.x, nz = z / size.z;
            float s = UnityEngine.Random.Range(minScale, maxScale);
            list.Add(new TreeInstance {
                position = new Vector3(nx, td.GetInterpolatedHeight(nx, nz) / size.y, nz),
                widthScale = s * UnityEngine.Random.Range(0.92f, 1.08f), heightScale = s,
                rotation = randomRotation ? UnityEngine.Random.value * Mathf.PI * 2f : 0f,
                prototypeIndex = chosen[UnityEngine.Random.Range(0, chosen.Count)],
                color = new Color32(255, 255, 255, 255), lightmapColor = new Color32(255, 255, 255, 255),
            });
            placed++;
        }
        if (placed > 0) td.SetTreeInstances(list.ToArray(), true);
    }
}

} // namespace BigPuzzleSDK.GameAssets
