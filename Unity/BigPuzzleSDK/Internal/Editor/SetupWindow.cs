// BigPuzzleSDK: Tools > Big Puzzle SDK > Setup. Import Big Walk's models (the editor previews use them,
// read from your own copy of the game into this project's Library folder, never into Assets), and set up
// the folder your puzzle's own scripts go in.
using UnityEditor;
using UnityEngine;

namespace BigPuzzleSDK.GameAssets {

public class SetupWindow : EditorWindow {
    private string path;
    private bool importingModels;

    [MenuItem("Tools/Big Puzzle SDK/Setup", false, 1)]
    public static void Open() {
        var window = GetWindow<SetupWindow>(true, "Setup");
        window.minSize = new Vector2(460, 400);
    }

    private void OnEnable() {
        path = BigWalkGameModels.SavedOrDefaultPath();
    }

    private void OnGUI() {
        GUILayout.Label("Setup", new GUIStyle(EditorStyles.boldLabel) { fontSize = 18 });
        EditorGUILayout.Space();
        GUILayout.Label("Import models", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(
            "Shows the game's models in editor and builds a reference copy of its world to place puzzles against. They're read from your own copy of Big Walk and are not exported with your puzzles.",
            EditorStyles.wordWrappedMiniLabel);
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Big Walk's data.unity3d");
        EditorGUILayout.BeginHorizontal();
        path = EditorGUILayout.TextField(path);
        if (GUILayout.Button("Browse...", GUILayout.Width(80))) {
            string picked = BigWalkGameModels.Browse(path);
            if (picked != null) { path = picked; GUI.FocusControl(null); }
        }
        EditorGUILayout.EndHorizontal();
        if (GUILayout.Button("Reset to Steam default", EditorStyles.miniButton, GUILayout.Width(150))) {
            path = BigWalkGameModels.DefaultGamePath;
            GUI.FocusControl(null);
        }

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(importingModels)) {
            if (GUILayout.Button(importingModels ? "Importing..." : "Import Components", GUILayout.Height(30))) {
                importingModels = true;
                Repaint();
                EditorApplication.delayCall += () => {
                    try {
                        DoImport();
                        if (BigWalkGameModels.Ready) ObjectPrefabs.Generate();   // the Objects folders (names only: the models are never saved)
                        if (BigWalkGameModels.Ready) BigWalkMapImporter.Import(path);                  // the reference map is rebuilt along with the models
                        if (BigWalkGameModels.Ready) ImportTerrain();                               // the ground textures, plants and heights of the Terrain tools
                    }
                    finally { importingModels = false; Repaint(); }
                };   // delayed so "Importing..." is drawn first
            }
        }

        EditorGUILayout.Space(14);
        GUILayout.Label("New objects", EditorStyles.boldLabel);
        AutoAddToPuzzle.DrawSetup();

        EditorGUILayout.Space(14);
        GUILayout.Label("Setup scripts folder", EditorStyles.boldLabel);
        bool exists = ScriptsFolderSetup.Exists;
        using (new EditorGUI.DisabledScope(exists)) {
            if (GUILayout.Button(exists ? "Scripts folder is set up" : "Set up scripts folder", GUILayout.Height(30)))
                ScriptsFolderSetup.Create(true);
        }
        EditorGUILayout.LabelField(
            "Custom scripts go in " + ScriptsFolderSetup.FolderPath + " with an assembly definition.",
            EditorStyles.wordWrappedMiniLabel);
    }

    // The game's ground textures, plants and ground heights, read into memory for the Terrain Patch tools (never saved or exported)
    private static void ImportTerrain() {
        if (TerrainPatchGame.Load(true)) foreach (PuzzleTerrainPatch p in TerrainPatchBuilder.AllPatches()) TerrainPatchBuilder.Rebuild(p);
        else UnityEngine.Debug.LogWarning("[Setup] The terrain tools' ground textures and plants could not be read: " + TerrainPatchGame.LastError);
    }

    private void DoImport() {
        if (BigWalkGameModels.Import(path)) return;
        // Not there (or not readable): ask where it is
        bool found = BigWalkGameModels.Resolve(path) != null;
        string message = found
            ? "Big Walk's models couldn't be read from:\n" + path + "\n\nSee the Console for details. Pick a different data.unity3d?"
            : "Big Walk wasn't found at:\n" + path + "\n\nPick its data.unity3d file (in the 'Big Walk_Data' folder of the game).";
        if (!EditorUtility.DisplayDialog("Setup", message, "Locate...", "Cancel")) return;
        string picked = BigWalkGameModels.Browse(path);
        if (picked == null) return;
        path = picked;
        if (!BigWalkGameModels.Import(path))
            EditorUtility.DisplayDialog("Setup", "That isn't Big Walk's data.unity3d, or it couldn't be read. See the Console for details.", "OK");
    }
}

}
