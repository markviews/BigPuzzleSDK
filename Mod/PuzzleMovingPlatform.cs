using System;
using Il2CppInterop.Runtime;
using Mirror;
using UnityEngine;

namespace BigPuzzleSDK {

// Carries the players standing on this object's colliders while it moves, like the game's trains.
// The game moves a player by the platform's movement each physics step, but only if the platform is a kinematic
// Rigidbody with a PlatformingBody and StickyPlatform.
public class PuzzleMovingPlatform : MonoBehaviour {
    public PuzzleMovingPlatform(IntPtr ptr) : base(ptr) { }

    private bool set;
    private GameObject proxy;       // invisible physics body that follows this object
    private Rigidbody body;
    private StickyPlatform sticky;
    private ushort ticketId;
    private Collider[] colliders;   // the proxy's
    private Vector3 lastPosition;
    private Quaternion lastRotation;
    private bool carrying;          // the local player jumped off and is in the air
    private bool wasOn;
    private float leftAt;
    private float standHeight;      // player's height above the top while standing
    private Vector3 previousMove;   // platform movement in the last step the player stood on it
    private Vector3 takeoffMove;    // ...and when they left it

    private const float JumpGraceSeconds = 0.25f;   // the game still reports "grounded" just after a jump
    private const float MaxAirSeconds = 6f;
    private const float EdgeMargin = 0.4f;          // carried this far past the edge

    // Moving an object by its Transform gives its body no velocity, and players slip backwards off it. So its colliders
    // are copied onto a body moved with MovePosition instead, and the originals are switched off.
    private void Awake() {
        if (set) return;
        set = true;

        ticketId = Tickets.Allocate(1)[0];   // taken even if the build fails below, so ids stay aligned between players

        var originals = new System.Collections.Generic.List<Collider>();
        foreach (Collider c in GetComponentsInChildren<Collider>(true))
            if (c != null && !c.isTrigger) originals.Add(c);
        if (originals.Count == 0) {
            Plugin.log.LogWarning($"[PuzzleMovingPlatform] '{name}': no collider on this object or under it, so there is nothing to stand on.");
            return;
        }

        proxy = new GameObject(name + " (platform body)");
        proxy.layer = originals[0].gameObject.layer;
        proxy.transform.SetPositionAndRotation(transform.position, transform.rotation);

        var copies = new System.Collections.Generic.List<Collider>();
        foreach (Collider original in originals) {
            Collider copy = CopyCollider(original);
            if (copy == null) { Plugin.log.LogWarning($"[PuzzleMovingPlatform] '{name}': a {original.GetIl2CppType().Name} collider can't be copied, so it stays where it is."); continue; }
            original.enabled = false;
            copies.Add(copy);
        }
        colliders = copies.ToArray();

        body = proxy.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;   // smooth between physics steps

        PlatformingBody platforming = proxy.AddComponent(Il2CppType.Of<PlatformingBody>()).Cast<PlatformingBody>();
        sticky = proxy.AddComponent(Il2CppType.Of<StickyPlatform>()).Cast<StickyPlatform>();
        platforming.hasPlatform = sticky;
        sticky.platformingBody = platforming;
        Register();
        lastPosition = body.position;
        lastRotation = body.rotation;
    }

    // Other players need an id to find this platform when someone stands on it
    private void Register() {
        if (sticky == null) return;
        sticky.ticket = ticketId;
        var office = LobbyNetworking.TicketOffice.instance;
        if (office == null) return;
        try { office.tickets[ticketId] = sticky.Cast<LobbyNetworking.ITicketed>(); }
        catch (System.Exception ex) { Plugin.log.LogWarning($"[PuzzleMovingPlatform] id registration failed: {ex.GetType().Name}: {ex.Message}"); }
    }
    private void Start() { Register(); }

    private void OnEnable() { if (proxy != null) { proxy.transform.SetPositionAndRotation(transform.position, transform.rotation); proxy.SetActive(true); lastPosition = transform.position; lastRotation = transform.rotation; } }
    private void OnDisable() { if (proxy != null) proxy.SetActive(false); }
    private void OnDestroy() { if (proxy != null) UnityEngine.Object.Destroy(proxy); }

    // Copy of a collider on its own child of the proxy, same world pose and layer
    private Collider CopyCollider(Collider original) {
        var holder = new GameObject(original.name);
        holder.layer = original.gameObject.layer;
        holder.transform.SetParent(proxy.transform, false);
        holder.transform.SetPositionAndRotation(original.transform.position, original.transform.rotation);
        holder.transform.localScale = original.transform.lossyScale;
        Collider copy = null;
        BoxCollider box = original.TryCast<BoxCollider>();
        SphereCollider sphere = original.TryCast<SphereCollider>();
        CapsuleCollider capsule = original.TryCast<CapsuleCollider>();
        MeshCollider mesh = original.TryCast<MeshCollider>();
        if (box != null) { BoxCollider c = holder.AddComponent<BoxCollider>(); c.center = box.center; c.size = box.size; copy = c; }
        else if (sphere != null) { SphereCollider c = holder.AddComponent<SphereCollider>(); c.center = sphere.center; c.radius = sphere.radius; copy = c; }
        else if (capsule != null) { CapsuleCollider c = holder.AddComponent<CapsuleCollider>(); c.center = capsule.center; c.radius = capsule.radius; c.height = capsule.height; c.direction = capsule.direction; copy = c; }
        else if (mesh != null) { MeshCollider c = holder.AddComponent<MeshCollider>(); c.sharedMesh = mesh.sharedMesh; c.convex = mesh.convex; copy = c; }
        if (copy == null) { UnityEngine.Object.Destroy(holder); return null; }
        copy.sharedMaterial = original.sharedMaterial;
        copy.contactOffset = original.contactOffset;
        return copy;
    }

    // The game only carries a player standing on a platform, so a jump would leave them behind. Keep carrying them
    // until they land or leave over the edge.
    private void FixedUpdate() {
        if (body == null) return;
        body.MovePosition(transform.position);
        body.MoveRotation(transform.rotation);
        Vector3 position = transform.position;
        Quaternion rotation = transform.rotation;
        Vector3 before = lastPosition;
        Quaternion turn = rotation * Quaternion.Inverse(lastRotation);
        lastPosition = position;
        lastRotation = rotation;
        Vector3 move = position - before;

        NetworkIdentity player = NetworkClient.localPlayer;
        PlayerCharacter pc = player != null ? player.GetComponent<PlayerCharacter>() : null;
        if (pc == null || pc.rb == null || pc.platformer == null) return;

        StickyPlatformer carrier = pc.platformer.stickyPlatformer;
        if (carrier == null) return;

        if (pc.platformer.stickyPlatform == sticky) { wasOn = true; carrying = false; previousMove = move; standHeight = pc.rb.position.y - TopAt(pc.rb.position); return; }
        if (wasOn) { wasOn = false; carrying = true; leftAt = Time.time; takeoffMove = previousMove; }
        if (!carrying) return;

        float airTime = Time.time - leftAt;
        bool grounded = pc.ground != null && pc.ground.isGrounded;
        if (airTime > MaxAirSeconds || (airTime > JumpGraceSeconds && grounded) || !OverPlatform(pc.rb.position)) {
            carrying = false;
            carrier.positionMovement = Vector3.zero;
            carrier.rotationMovement = Quaternion.identity;
            return;
        }

        // Landing this step: stop early so a stale carry isn't applied once more on touchdown
        if (pc.rb.linearVelocity.y < 0f && pc.rb.position.y + pc.rb.linearVelocity.y * Time.fixedDeltaTime - TopAt(pc.rb.position) <= standHeight + 0.02f) {
            carrying = false;
            carrier.positionMovement = Vector3.zero;
            carrier.rotationMovement = Quaternion.identity;
            return;
        }

        // The player already keeps the platform's speed from takeoff, so only the change in speed is added
        carrier.positionMovement = move - takeoffMove;
        carrier.rotationMovement = turn;
    }

    private float TopAt(Vector3 point) {
        float top = float.NegativeInfinity;
        foreach (Collider c in colliders) {
            if (c == null || c.isTrigger) continue;
            Bounds b = c.bounds;
            if (point.x > b.min.x && point.x < b.max.x && point.z > b.min.z && point.z < b.max.z && b.max.y > top) top = b.max.y;
        }
        return top;
    }

    private bool OverPlatform(Vector3 point) {
        foreach (Collider c in colliders) {
            if (c == null || c.isTrigger) continue;
            Bounds b = c.bounds;
            if (point.x > b.min.x - EdgeMargin && point.x < b.max.x + EdgeMargin && point.z > b.min.z - EdgeMargin && point.z < b.max.z + EdgeMargin) return true;
        }
        return false;
    }
}

}
