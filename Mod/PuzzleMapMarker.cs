using System;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace BigPuzzleSDK {

// Runtime (mod) version of PuzzleMapMarker: the map room's gourd marker, in three states.
public class PuzzleMapMarker : MonoBehaviour {
    public PuzzleMapMarker(IntPtr ptr) : base(ptr) { }

    // A live marker (it has the colour helper); the unused template next to the map has none
    private const string TemplatePath = "LandmarksNonChallenge/MapRoom/Positioner/Map-Relief/GourdMap/gourdFlareRun/GourdMapFlag";
    private const string SpareTemplatePath = "LandmarksNonChallenge/MapRoom/Positioner/Map-Relief/MonumentMapFlag Overflow/GourdMapFlag";
    private const string CopyName = "VanillaMapMarker";

    // Set in the Inspector: shown only once the gourd is turned in
    internal GameObject miniature;
    internal float miniatureSize;   // editor only: used by the Generate Miniature button

    private GameObject locked, loose, stashed;
    private int shown = -1;
    private bool tinted;
    private GameObject markerCopy;
    private float nextCheck;

    private void Update() {
        if (locked == null || Time.time < nextCheck) return;
        nextCheck = Time.time + 0.5f;
        if (!tinted) { tinted = true; ModGourd.Tint(markerCopy, PuzzleSDK.GourdColorOf(transform)); }
        int state = StateNow();
        if (state == shown) return;
        shown = state;
        Apply(state);
    }

    // 0 not won, 1 won but gourd not turned in, 2 turned in
    private int StateNow() {
        PuzzleSDK sdk = PuzzleSDK.Of(transform);
        if (sdk == null || !sdk.IsWon) return 0;
        Transform root = transform.root;
        GameObject gourd = null;
        PuzzleGourdVice vice = null;
        foreach (PuzzleGourdVice v in PuzzleGourdVice.all)
            if (v != null && v.transform.root.GetInstanceID() == root.GetInstanceID()) { vice = v; break; }
        if (vice != null) gourd = vice.Gourd;
        PuzzleBox box = PuzzleBox.HolderOf(root);
        if (gourd == null && box != null) gourd = box.Gourd;
        PuzzleVanillaItem parcel = PuzzleVanillaItem.ParcelHolderOf(root);
        if (gourd == null && parcel != null) gourd = parcel.ParcelGourd;
        return PuzzleSave.WhereIs(gourd) == PuzzleSave.Tower ? 2 : 1;
    }

    private void Apply(int state) {
        locked.SetActive(state == 0);
        loose.SetActive(state == 1);
        stashed.SetActive(state == 2);
        if (miniature != null) miniature.SetActive(state == 2);
    }

    // Called by the loader while the puzzle is still inactive
    internal void SetupMarker() {
        if (miniature != null) miniature.SetActive(false);
        GameObject template = Templates.Find(TemplatePath, SpareTemplatePath);
        if (template == null) {
            Plugin.log.LogWarning($"[PuzzleMapMarker] No vanilla map marker is loaded, so '{name}' has nothing to copy.");
            return;
        }
        Vector3 templateScale = template.transform.lossyScale;
        GameObject copy = Templates.Clone(template, transform);
        copy.name = CopyName;
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = Quaternion.identity;
        Vector3 p = transform.lossyScale;
        copy.transform.localScale = new Vector3(
            Mathf.Approximately(p.x, 0f) ? templateScale.x : templateScale.x / p.x,
            Mathf.Approximately(p.y, 0f) ? templateScale.y : templateScale.y / p.y,
            Mathf.Approximately(p.z, 0f) ? templateScale.z : templateScale.z / p.z);

        // Model only: drop the game's scripts (keep the colour helper) and its distance culling
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<MonoBehaviour>(), true)) {
            if (c == null) continue;
            if (c.TryCast<PropertyBlockHelper>() != null) continue;
            UnityEngine.Object.DestroyImmediate(c);
        }
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<LODGroup>(), true)) {
            LODGroup g = c != null ? c.TryCast<LODGroup>() : null;
            if (g != null) g.enabled = false;
        }
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<Renderer>(), true)) {
            Renderer r = c != null ? c.TryCast<Renderer>() : null;
            if (r != null) r.enabled = true;
        }
        copy.SetActive(true);
        markerCopy = copy;
        locked = Child(copy, "gourd_locked");
        loose = Child(copy, "gourd_loose");
        stashed = Child(copy, "gourd_stashed");
        foreach (string n in new[] { "tower_empty", "tower_flag" }) {
            GameObject o = Child(copy, n);
            if (o != null) o.SetActive(false);
        }
        if (locked == null || loose == null || stashed == null) {
            Plugin.log.LogWarning($"[PuzzleMapMarker] The map marker copy is missing a gourd model; '{name}' shows nothing.");
            locked = null;
            return;
        }
        Apply(0);
        shown = 0;
        // The model's own placeholder, if the creator left one
        Renderer placeholder = GetComponent<Renderer>();
        if (placeholder != null) placeholder.enabled = false;
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
    }

    private static GameObject Child(GameObject root, string name) {
        Transform t = root.transform.Find(name);
        return t != null ? t.gameObject : null;
    }
}

} // namespace BigPuzzleSDK
