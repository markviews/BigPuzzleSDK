using System;
using System.Collections.Generic;
using UnityEngine;
using Il2CppInterop.Runtime;

namespace BigPuzzleSDK {

// Runtime (mod) version of the SDK's PuzzleVanillaObject: one of the game's plain scenery objects.
// The object's own size and turn are baked into the prefab's Transform, so the mesh, materials and
// colliders go straight onto this object (nothing is cloned under it).
public class PuzzleVanillaObject : PuzzleVanillaCopy {
    public PuzzleVanillaObject(IntPtr ptr) : base(ptr) { }

    public string objectKind;

    // The game's chairs, couches, benches and stumps are more than a model: each has a seat (pose + click area) next to it.
    // Measured in the game, in the frame of the group the model sits in (the model's own frame turned back up, see AddSeats).
    // Each seat gets a network id of its own (see PuzzleSeat), so sitting never acts on the game's chair.
    private struct SeatSpec {
        public PuzzleSeatPose pose; public Vector3 offset; public float turn; public Vector3 center, size;
        public SeatSpec(PuzzleSeatPose pose, float ox, float oy, float oz, float cx, float cy, float cz, float sx, float sy, float sz) {
            this.pose = pose; offset = new Vector3(ox, oy, oz); turn = 0f; center = new Vector3(cx, cy, cz); size = new Vector3(sx, sy, sz);
        }
    }
    private static readonly Dictionary<string, SeatSpec[]> SeatKinds = new Dictionary<string, SeatSpec[]> {
        ["chair_short"] = new[] { new SeatSpec(PuzzleSeatPose.MidcenturyChair, 0f, 0.75f, 0.309f, 0f, 0.369f, 0.068f, 0.528f, 0.068f, 0.527f) },
        ["chair_tall"] = new[] { new SeatSpec(PuzzleSeatPose.ListeningChair, 0f, 0.761f, 0.354f, 0f, 0.671f, -0.271f, 0.54f, 0.674f, 0.096f) },
        ["chair_wooden"] = new[] { new SeatSpec(PuzzleSeatPose.WoodenChair, 0f, 0.73f, 0.31f, 0f, 0.409f, -0.011f, 0.53f, 0.045f, 0.469f) },
        ["TrainChair"] = new[] { new SeatSpec(PuzzleSeatPose.CouchMiddle, 0f, 0.781f, 0.31f, 0f, 0.452f, -0.011f, 0.53f, 0.045f, 0.469f) },
        ["couch-single"] = new[] { new SeatSpec(PuzzleSeatPose.MidcenturyChair, 0f, 0.78f, 0.318f, 0f, 0.385f, 0.008f, 0.95f, 0.101f, 0.77f) },
        ["chair_couch"] = new[] {
            new SeatSpec(PuzzleSeatPose.CouchRight, 0.686f, 0.74f, 0.31f, 0.67f, 0.366f, 0.05f, 0.5f, 0.134f, 0.5f),
            new SeatSpec(PuzzleSeatPose.CouchLeft, -0.69f, 0.75f, 0.36f, -0.67f, 0.366f, 0.05f, 0.5f, 0.134f, 0.5f),
            new SeatSpec(PuzzleSeatPose.CouchMiddle, -0.011f, 0.75f, 0.34f, -0.001f, 0.367f, 0.05f, 0.5f, 0.136f, 0.5f) },
        ["couch-long"] = new[] {
            new SeatSpec(PuzzleSeatPose.CouchRight, 0.686f, 0.74f, 0.318f, 0.67f, 0.366f, 0.058f, 0.5f, 0.134f, 0.5f),
            new SeatSpec(PuzzleSeatPose.CouchLeft, -0.59f, 0.75f, 0.348f, -0.67f, 0.366f, 0.058f, 0.5f, 0.134f, 0.5f),
            new SeatSpec(PuzzleSeatPose.CouchMiddle, -0.011f, 0.79f, 0.348f, 0f, 0.367f, 0.058f, 0.5f, 0.136f, 0.5f) },
        ["OutdoorBench"] = new[] {
            new SeatSpec(PuzzleSeatPose.BenchB, 0.601f, 0.75f, 0.35f, 0.601f, 0.515f, 0.003f, 0.436f, 0.203f, 0.412f),
            new SeatSpec(PuzzleSeatPose.Stump, 0f, 0.725f, 0.31f, 0.001f, 0.515f, 0.003f, 0.436f, 0.203f, 0.412f),
            new SeatSpec(PuzzleSeatPose.BenchC, -0.6f, 0.75f, 0.35f, -0.599f, 0.515f, 0.003f, 0.436f, 0.203f, 0.412f) },
        ["mushroom"] = new[] { new SeatSpec(PuzzleSeatPose.Stump, 0f, 0.725f, 0.31f, 0f, 0.472f, -0.003f, 0.5f, 0.25f, 0.5f) },
        ["bulb bulb"] = new[] { new SeatSpec(PuzzleSeatPose.Stump, 0f, 0.725f, 0.31f, 0f, 0.472f, -0.004f, 0.5f, 0.25f, 0.5f) },
        ["CarouselPony"] = new[] { new SeatSpec(PuzzleSeatPose.CarouselPony, 0f, -3.05f, -0.12f, 0f, -3.314f, -0.385f, 0.56f, 0.56f, 0.56f) },
        ["chairlift_railconnector"] = new[] {
            new SeatSpec(PuzzleSeatPose.ChairliftLeft, -0.42f, -3.71f, 0.093f, -0.42f, -3.7f, 0.05f, 0.78f, 0.6f, 0.8f),
            new SeatSpec(PuzzleSeatPose.ChairliftRight, 0.42f, -3.71f, 0.093f, 0.42f, -3.7f, 0.05f, 0.78f, 0.6f, 0.8f) },
        ["bone"] = new[] {
            new SeatSpec(PuzzleSeatPose.Stump, 0.278f, 0.725f, 0.31f, 0.278f, 0.472f, -0.004f, 0.5f, 0.25f, 0.5f),
            new SeatSpec(PuzzleSeatPose.Stump, -0.311f, 0.725f, 0.31f, -0.324f, 0.472f, -0.003f, 0.5f, 0.25f, 0.5f) },
    };

    // Gives a seat-type model its seats. The model is stood up by a baked -90 degree turn about X, so the seats (measured in
    // the game's own group, which is the model turned back up) sit on a child turned +90.
    private void AddSeats() {
        if (objectKind == null || !SeatKinds.TryGetValue(objectKind, out SeatSpec[] seats)) return;
        if (GetComponentInChildren<PuzzleSeat>(true) != null) return;   // the creator already gave it a seat
        for (int i = 0; i < seats.Length; i++) {
            var holder = new GameObject("Seat " + (i + 1));
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            holder.transform.localScale = Vector3.one;
            PuzzleSeat seat = holder.AddComponent<PuzzleSeat>();
            seat.Configure(seats[i].pose, seats[i].offset, seats[i].turn, seats[i].center, seats[i].size);
            seat.SetupSeat(i);
        }
    }

    internal void BuildOnSelf(GameObject template) {
        try {
            GameObject host = gameObject;
            MeshFilter srcFilter = template.GetComponent<MeshFilter>();
            MeshRenderer srcRenderer = template.GetComponent<MeshRenderer>();
            if (srcFilter == null || srcRenderer == null) { Plugin.log.LogWarning($"[PuzzleVanillaObject] '{name}': the game object has no mesh to copy."); return; }

            MeshFilter filter = host.GetComponent<MeshFilter>();
            if (filter == null) filter = host.AddComponent<MeshFilter>();
            filter.sharedMesh = srcFilter.sharedMesh;
            MeshRenderer renderer = host.GetComponent<MeshRenderer>();
            if (renderer == null) renderer = host.AddComponent<MeshRenderer>();
            // The creator's own materials (a Mesh Renderer on the prefab) replace the game's, slot by slot; an empty slot keeps the game's
            Material[] chosen = renderer.sharedMaterials;
            Material[] mats = srcRenderer.sharedMaterials;
            bool custom = false;
            for (int i = 0; i < mats.Length && i < chosen.Length; i++)
                if (chosen[i] != null) { mats[i] = chosen[i]; custom = true; }
            renderer.sharedMaterials = mats;
            renderer.shadowCastingMode = srcRenderer.shadowCastingMode;
            renderer.receiveShadows = srcRenderer.receiveShadows;
            renderer.enabled = true;
            try {
                var block = new MaterialPropertyBlock();
                srcRenderer.GetPropertyBlock(block);
                if (!block.isEmpty) renderer.SetPropertyBlock(block);
            } catch (Exception) { }
            host.layer = template.layer;

            // Its colliders (the footstep and touch sounds come from each collider's physics material)
            bool any = false;
            foreach (Component c in template.GetComponents(Il2CppType.Of<Collider>())) {
                Collider src = c != null ? c.TryCast<Collider>() : null;
                if (src != null && CopyCollider(src, host)) any = true;
            }
            foreach (Component c in template.GetComponentsInChildren(Il2CppType.Of<Collider>(), true)) {
                Collider src = c != null ? c.TryCast<Collider>() : null;
                if (src == null || src.gameObject == template) continue;
                if (AddColliderChild(src, template, host)) any = true;
            }
            if (!any) any = CopyNeighbourCollider(template, host);
            if (!any) any = CopySiblingColliders(template, host);
            AddSeats();
            if (objectKind == "FixedRadio_antenna") AddRadioLight(template);
            if (custom) GameMaterials.ApplyTo(host);   // a Game Material the creator picked becomes the game's own, now that there is a mesh to paint
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleVanillaObject] '{name}': {ex.GetType().Name}: {ex.Message}");
        }
    }

    // The radio's antenna carries the light at its top. In the game that light (RadioFlares, with its lights) hangs next to the antenna
    // rather than on it, so the antenna copy brings its own, placed where it sits on the game's antenna. It follows the display of the
    // puzzle's own Radio Station (it blinks when idle and changes colour when the radio is used), never the vanilla radio's: see RadioLinks.
    private void AddRadioLight(GameObject template) {
        try {
            Transform group = template.transform.parent;
            if (group == null) return;
            foreach (string part in new[] { "RadioFlares", "broadcastLight" }) {
                Transform src = group.Find(part);
                if (src == null) { Plugin.log.LogWarning($"[PuzzleVanillaObject] '{name}': the game's antenna has no '{part}' to copy."); continue; }
                GameObject light = Templates.Clone(src.gameObject, transform);
                light.name = part;
                light.transform.localPosition = template.transform.InverseTransformPoint(src.position);
                light.transform.localRotation = Quaternion.Inverse(template.transform.rotation) * src.rotation;
                Vector3 s = src.lossyScale, t = template.transform.lossyScale;
                light.transform.localScale = new Vector3(Mathf.Approximately(t.x, 0f) ? s.x : s.x / t.x, Mathf.Approximately(t.y, 0f) ? s.y : s.y / t.y, Mathf.Approximately(t.z, 0f) ? s.z : s.z / t.z);
                foreach (Component c in light.GetComponentsInChildren(Il2CppType.Of<RadioDisplay>(), true)) {
                    RadioDisplay display = c != null ? c.TryCast<RadioDisplay>() : null;
                    if (display == null) continue;
                    display.parentDisplay = null;   // not the vanilla radio's display: it is pointed at the puzzle's own radio below
                    RadioLinks.AddLight(transform.root, display);
                }
            }
        } catch (Exception ex) {
            Plugin.log.LogWarning($"[PuzzleVanillaObject] '{name}': could not add the antenna's light: {ex.GetType().Name}: {ex.Message.Split('\n')[0]}");
        }
    }

    // A collider that sits on another object of the game's (under the model, or next to it) goes on a child of this object, placed
    // where it is relative to the model: in the model's own frame, so it stays put however this object is turned or sized.
    private static bool AddColliderChild(Collider src, GameObject template, GameObject host) {
        var child = new GameObject(src.gameObject.name);
        child.transform.SetParent(host.transform, false);
        Transform t = template.transform, s = src.transform;
        child.transform.localPosition = t.InverseTransformPoint(s.position);
        child.transform.localRotation = Quaternion.Inverse(t.rotation) * s.rotation;
        Vector3 ls = s.lossyScale, lt = t.lossyScale;
        child.transform.localScale = new Vector3(Mathf.Approximately(lt.x, 0f) ? ls.x : ls.x / lt.x, Mathf.Approximately(lt.y, 0f) ? ls.y : ls.y / lt.y, Mathf.Approximately(lt.z, 0f) ? ls.z : ls.z / lt.z);
        child.layer = src.gameObject.layer;
        if (CopyCollider(src, child)) return true;
        UnityEngine.Object.Destroy(child);
        return false;
    }

    // A collision object is named for it ("collider", "colliders", "collision", "_meshcol"...)
    private static bool LooksLikeCollision(string objectName) {
        string n = objectName.ToLowerInvariant();
        return n.Contains("collider") || n.Contains("collision") || n.Contains("meshcol");
    }

    // True when the collider belongs to a model of its own: it, or an object above it up to the group's level, has a mesh
    private static bool HasMeshOwner(Transform t, Transform stopAt) {
        for (Transform up = t; up != null; up = up.parent) {
            MeshFilter mf = up.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) return true;
            if (up == stopAt) break;
        }
        return false;
    }

    // Where a collider is, and how far it reaches, worked out from its shape and transform alone (its "bounds" are empty while the
    // game has its object switched off, which it does to far-away scenery).
    private static void Reach(Collider col, out Vector3 center, out float reach) {
        Transform t = col.transform;
        Vector3 ls = t.lossyScale;
        float big = Mathf.Max(Mathf.Abs(ls.x), Mathf.Max(Mathf.Abs(ls.y), Mathf.Abs(ls.z)));
        center = t.position; reach = 0.5f;
        BoxCollider box = col.TryCast<BoxCollider>();
        if (box != null) { center = t.TransformPoint(box.center); reach = Vector3.Scale(box.size, new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z))).magnitude * 0.5f; return; }
        SphereCollider sphere = col.TryCast<SphereCollider>();
        if (sphere != null) { center = t.TransformPoint(sphere.center); reach = sphere.radius * big; return; }
        CapsuleCollider capsule = col.TryCast<CapsuleCollider>();
        if (capsule != null) { center = t.TransformPoint(capsule.center); reach = Mathf.Max(capsule.height * 0.5f, capsule.radius) * big; return; }
        MeshCollider mesh = col.TryCast<MeshCollider>();
        if (mesh != null && mesh.sharedMesh != null) {
            Bounds mb = mesh.sharedMesh.bounds;
            center = t.TransformPoint(mb.center);
            reach = Vector3.Scale(mb.size, new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z))).magnitude * 0.5f;
        }
    }

    // The game often keeps an object's collision on its own object next to the model rather than on it (a rock's "collider"
    // beside its meshes, under the same group). With none on the model, look up its groups (a few levels, as far as the one that
    // holds the model's level-of-detail group) for colliders that belong to other objects without a mesh of their own.
    private static bool CopySiblingColliders(GameObject template, GameObject host) {
        MeshFilter mf = template.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return false;
        Bounds mb = mf.sharedMesh.bounds;   // the model's own box (in its frame), grown a little and turned into a world box that holds it at any turn
        Vector3 ls0 = template.transform.lossyScale;
        float reach = Vector3.Scale(mb.size, new Vector3(Mathf.Abs(ls0.x), Mathf.Abs(ls0.y), Mathf.Abs(ls0.z))).magnitude * 0.5f + 0.25f;
        Vector3 nearCenter = template.transform.TransformPoint(mb.center);
        Transform level = template.transform.parent;
        for (int depth = 0; depth < 3 && level != null; depth++, level = level.parent) {
            bool any = false;
            foreach (Component c in level.GetComponentsInChildren(Il2CppType.Of<Collider>(), true)) {
                Collider src = c != null ? c.TryCast<Collider>() : null;
                if (src == null || !src.enabled || src.isTrigger || src.transform.IsChildOf(template.transform)) continue;
                if (!LooksLikeCollision(src.name) || HasMeshOwner(src.transform, level)) continue;   // another model's own collider, or just some other collider in the group
                Reach(src, out Vector3 center, out float colliderReach);
                if (Vector3.Distance(center, nearCenter) > reach + colliderReach) continue;   // belongs to something else in the group
                if (AddColliderChild(src, template, host)) any = true;
            }
            if (any) return true;
            if (level.GetComponent(Il2CppType.Of<LODGroup>()) != null) break;   // the model's group ends here
        }
        return false;
    }

    private static bool CopyCollider(Collider src, GameObject dst) {
        BoxCollider box = src.TryCast<BoxCollider>();
        if (box != null) { var b = dst.AddComponent<BoxCollider>(); b.center = box.center; b.size = box.size; Finish(b, src); return true; }
        SphereCollider sphere = src.TryCast<SphereCollider>();
        if (sphere != null) { var s = dst.AddComponent<SphereCollider>(); s.center = sphere.center; s.radius = sphere.radius; Finish(s, src); return true; }
        CapsuleCollider capsule = src.TryCast<CapsuleCollider>();
        if (capsule != null) { var k = dst.AddComponent<CapsuleCollider>(); k.center = capsule.center; k.radius = capsule.radius; k.height = capsule.height; k.direction = capsule.direction; Finish(k, src); return true; }
        MeshCollider mesh = src.TryCast<MeshCollider>();
        if (mesh != null && mesh.sharedMesh != null) { var m = dst.AddComponent<MeshCollider>(); m.sharedMesh = mesh.sharedMesh; m.convex = mesh.convex; Finish(m, src); return true; }
        return false;
    }

    private static void Finish(Collider mine, Collider src) {
        mine.isTrigger = src.isTrigger;
        mine.sharedMaterial = src.sharedMaterial;
    }

    // A collision mesh that the game keeps on a neighbouring object (a "_meshcol" mesh with the collider on its sibling)
    private static bool CopyNeighbourCollider(GameObject template, GameObject host) {
        MeshFilter mf = template.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return false;
        string meshName = mf.sharedMesh.name;
        Transform scope = template.transform.parent != null ? template.transform.parent : template.transform;
        foreach (Component c in scope.GetComponentsInChildren(Il2CppType.Of<Collider>(), true)) {
            MeshCollider mc = c != null ? c.TryCast<MeshCollider>() : null;
            if (mc == null || mc.gameObject == template || mc.sharedMesh == null || mc.sharedMesh.name != meshName) continue;
            return CopyCollider(mc, host);
        }
        return false;
    }
}

}
