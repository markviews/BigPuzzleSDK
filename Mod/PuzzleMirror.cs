using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BigPuzzleSDK {

// Makes one side of this object's flat mesh a mirror, at any size.
// The game's own mirrors show a fixed picture, which only looks right at their size. Here the game's MirrorCamera
// stands where the viewer's reflection would be and looks out through the mesh, as through a window.
public class PuzzleMirror : MonoBehaviour {
    public PuzzleMirror(IntPtr ptr) : base(ptr) { }

    private const float PixelsPerMetre = 760f;   // the Salon mirror's
    private const float MaxPixels = 4096f;
    private const float Reach = 20f;             // metres in front of the mirror, like the Salon's (as far as the player sees, with World on)

    // The game's layers besides players and items: Default, TransparentFX, Water, Vegetation, World, Glass, WorldDynamic,
    // WorldTerrain and WorldReservedB. Not WorldUI (7): that is the pause menu.
    private const int WorldLayers = 1 << 0 | 1 << 1 | 1 << 4 | 1 << 6 | 1 << 10 | 1 << 17 | 1 << 27 | 1 << 28 | 1 << 29;

    // Set in the Inspector; the names must match the Unity-side fields
    internal bool playersAndItems = true;
    internal bool world;
    internal bool skybox;

    private MirrorCamera mirror;
    private Camera eye;
    private RenderTexture picture;
    private Vector3 center, normal, up, right;   // the mirror's face, in this object's own space

    private void Awake() {
        GameObject template = Templates.Find(PuzzleVanillaCopy.AllTemplatePaths["PuzzleMirror"]);
        if (template == null) { Plugin.log.LogWarning($"[PuzzleMirror] the game's mirror wasn't found; '{name}' stays as it is."); return; }

        MeshFilter filter = GetComponent<MeshFilter>();
        if (filter == null) filter = gameObject.AddComponent<MeshFilter>();
        filter.sharedMesh = Face(filter.sharedMesh != null ? filter.sharedMesh.bounds : new Bounds(Vector3.zero, new Vector3(1f, 1f, 0f)));
        MeshRenderer surface = GetComponent<MeshRenderer>();
        if (surface == null) surface = gameObject.AddComponent<MeshRenderer>();
        surface.sharedMaterials = new[] { template.transform.Find("salonmirror").GetComponent<MeshRenderer>().sharedMaterials[1] };

        // Sounds like glass when touched, with or without the board
        PhysicsMaterial glass = PuzzleSurfaceMaterial.Find("audio glass");
        foreach (Collider c in GetComponents<Collider>()) if (glass != null && c.sharedMaterial == null) c.sharedMaterial = glass;

        // Copied asleep: it must not wake while it still draws on the Salon's mirror
        var holder = new GameObject("PuzzleMirror camera");
        holder.SetActive(false);
        holder.transform.SetParent(transform, false);
        GameObject copy = Templates.Clone(template.transform.Find("MirrorCamera").gameObject, holder.transform);
        mirror = copy.GetComponent<MirrorCamera>();
        mirror.targetRenderer = surface;
        mirror.targetSubmesh = 0;
        eye = copy.GetComponent<Camera>();
        if (!playersAndItems) eye.cullingMask = 0;   // it comes with the layers of players and items
        if (world) {
            eye.cullingMask |= WorldLayers;
            eye.useOcclusionCulling = false;   // it stands behind the wall
            copy.GetComponent<UniversalAdditionalCameraData>().renderShadows = true;   // or the sun shines into rooms
        }
        if (skybox) eye.clearFlags = CameraClearFlags.Skybox;
        copy.transform.SetPositionAndRotation(transform.TransformPoint(center), Quaternion.LookRotation(transform.TransformDirection(normal), transform.TransformVector(up)));   // the game switches it off for a viewer behind it
        holder.SetActive(true);
        gameObject.AddComponent<MirrorVisibilityController>().target = copy;   // off while nobody sees the mirror

        float width = transform.TransformVector(right).magnitude, height = transform.TransformVector(up).magnitude;
        float pixels = Mathf.Min(PixelsPerMetre, MaxPixels / Mathf.Max(width, height));
        // The sky writes odd values as transparency, which would make it far too bright. With it, nothing is see-through anyway
        RenderTextureFormat format = skybox ? RenderTextureFormat.RGB111110Float : eye.targetTexture.format;
        picture = new RenderTexture(Mathf.Max(16, (int)(width * pixels)), Mathf.Max(16, (int)(height * pixels)), 24, format);
        eye.targetTexture = picture;
        surface.sharedMaterial.SetTexture(mirror.targetMaterialProperty, picture);
    }

    // A rectangle over the side the mesh shows: a Quad's faces away from Z, a Plane's faces Y
    private Mesh Face(Bounds b) {
        Vector3 size = Vector3.Scale(b.size, transform.lossyScale);
        int thin = size.x <= size.y && size.x <= size.z ? 0 : (size.y <= size.z ? 1 : 2);
        normal = Vector3.zero;
        normal[thin] = thin == 2 ? -1f : 1f;
        up = thin == 1 ? new Vector3(0f, 0f, b.size.z) : new Vector3(0f, b.size.y, 0f);
        right = Vector3.Scale(Vector3.Cross(up.normalized, -normal), b.size);
        center = b.center + Vector3.Scale(normal, b.extents);

        Vector3 r = right * 0.5f, u = up * 0.5f;
        var mesh = new Mesh { name = "PuzzleMirror" };
        mesh.vertices = new[] { center - r - u, center - r + u, center + r + u, center + r - u };
        mesh.normals = new[] { normal, normal, normal, normal };
        mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
        return mesh;
    }

    // Just before the mirror is drawn, once the game has set its fixed view
    private void Aim() {
        Camera viewer = eye != null ? Camera.main : null;
        if (viewer == null) return;
        Vector3 at = transform.TransformPoint(center), n = transform.TransformDirection(normal), u = transform.TransformVector(up);
        float distance = Vector3.Dot(viewer.transform.position - at, n);
        if (distance < 0.02f) return;   // behind the mirror

        float width = transform.TransformVector(right).magnitude, height = u.magnitude;
        Transform t = eye.transform;
        t.SetPositionAndRotation(viewer.transform.position - 2f * distance * n, Quaternion.LookRotation(n, u));
        Vector3 window = at - t.position;
        float x = Vector3.Dot(window, t.right), y = Vector3.Dot(window, t.up);
        float near = distance + 0.005f, far = world ? Mathf.Max(viewer.farClipPlane, distance + Reach) : distance + Reach;   // just past the mirror itself
        float scale = near / distance;
        eye.nearClipPlane = near;
        eye.farClipPlane = far;
        eye.projectionMatrix = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f)) *   // the game draws its mirrors flipped
            Matrix4x4.Frustum((x - width * 0.5f) * scale, (x + width * 0.5f) * scale, (y - height * 0.5f) * scale, (y + height * 0.5f) * scale, near, far);
    }

    [HarmonyPatch(typeof(MirrorCamera), nameof(MirrorCamera.CustomPreRender))]
    private static class AimPatch {
        private static void Postfix(MirrorCamera __instance, Camera eventCamera) {
            if (eventCamera != __instance.cameraObject) return;   // called for every camera
            PuzzleMirror mine = __instance.GetComponentInParent<PuzzleMirror>();
            if (mine != null) mine.Aim();
        }
    }

    private void OnDestroy() {
        if (picture != null) { picture.Release(); Destroy(picture); }
    }
}

} // namespace BigPuzzleSDK
