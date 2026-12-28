using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

public enum PuzzleButtonStyle { Button, BrakeLever }

// Runtime (mod) version of the SDK's PuzzleButton. The Unity-side version only holds the
// Inspector fields; this one copies a vanilla button into place and reports press and release.
public class PuzzleButton : BigPuzzleSDK.PuzzleButtonBase {
    public PuzzleButton(IntPtr ptr) : base(ptr) { }

    private PuzzleButtonStyle style;
    private static readonly Color GameRed = new Color(0.906f, 0.396f, 0.31f, 1f);
    private Color buttonColor = GameRed;   // Button
    private static readonly Color GameBlue = new Color(0.132f, 0.346f, 0.721f, 1f);
    private Color handleColor = GameBlue;   // Brake Lever
    private Color standColor = new Color(1f, 0.824f, 0.227f, 1f);   // Brake Lever

    internal static readonly Dictionary<int, PuzzleButton> byTarget = new Dictionary<int, PuzzleButton>();

    // Filled in by the loader from the UnityEvents the creator wired up in the Inspector.
    // The names must match the Unity-side fields.
    private BigPuzzleSDK.PuzzleEvent onPressed;
    private BigPuzzleSDK.PuzzleEvent onReleased;

    private readonly List<PeckSwitch> switches = new List<PeckSwitch>();
    private readonly List<TrackedPeckState> states = new List<TrackedPeckState>();
    private PeckSwitch mainSwitch;
    private List<ushort> ticketIds = new List<ushort>();   // this copy's network ids (see Tickets in Plugin.cs)
    private int targetId;
    private bool wasHeld;
    private GameObject leverUp, leverPulled;

    // The button whose onPressed is running right now, so whatever it calls (e.g. a gourd
    // plinth's Open) can tell it came from a hold and close again when it is let go
    internal static PuzzleButton pressing;

    // Whether a player is holding it, right on every PC: the game sends the switch's state to everyone
    public bool IsHeld {
        get {
            if (BigPuzzleSDK.PuzzleSDK.IsHost) return wasHeld;
            return mainSwitch != null && BigPuzzleSDK.PeckValue.TryRead(mainSwitch.trackedStateSystem, out int state) && state == 1;
        }
    }

    // Called by the loader while the puzzle is still inactive
    internal void SetupInteraction(int index) {
        var log = BigPuzzleSDK.Plugin.log;

        bool lever = style == PuzzleButtonStyle.BrakeLever;
        GameObject template = lever ? BigPuzzleSDK.Templates.Find(BigPuzzleSDK.GameRefs.Button.LeverPaths) : BigPuzzleSDK.Templates.Find(BigPuzzleSDK.GameRefs.Button.TemplatePath);
        if (template == null) {
            log.LogWarning($"[PuzzleButton] Vanilla {style} not found (is that area loaded?)");
            return;
        }

        // Copy the vanilla button under this (still inactive) object
        GameObject copy = BigPuzzleSDK.Templates.Clone(template, transform);
        copy.name = "VanillaButton";
        copy.SetActive(true);   // the original was switched off while copying, so the copy starts off too
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = Quaternion.identity;

        // Force the copy to world scale (1, 1, 1) whatever the creator's objects are scaled to
        Vector3 parentScale = transform.lossyScale;
        copy.transform.localScale = new Vector3(
            Mathf.Approximately(parentScale.x, 0f) ? 1f : 1f / parentScale.x,
            Mathf.Approximately(parentScale.y, 0f) ? 1f : 1f / parentScale.y,
            Mathf.Approximately(parentScale.z, 0f) ? 1f : 1f / parentScale.z);
        if (lever) SetupLever(copy.transform, template.transform);
        else if (buttonColor != GameRed) unpainted = BigPuzzleSDK.GameMesh.Of(BigPuzzleSDK.GameAssets.GamePart.ButtonCap);

        // Hide the creator's placeholder
        Renderer placeholder = GetComponent<Renderer>();
        if (placeholder != null) placeholder.enabled = false;
        Collider placeholderCollider = GetComponent<Collider>();
        if (placeholderCollider != null) placeholderCollider.enabled = false;

        // Collect everything that carries a ticket
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<PeckSwitch>(), true)) {
            PeckSwitch sw = c.TryCast<PeckSwitch>();
            if (sw == null) continue;
            switches.Add(sw);
            if (mainSwitch == null && sw.GetComponent<CastableTarget>() != null) mainSwitch = sw;
        }
        foreach (Component c in copy.GetComponentsInChildren(Il2CppType.Of<TrackedPeckState>(), true)) {
            TrackedPeckState st = c.TryCast<TrackedPeckState>();
            if (st != null) states.Add(st);
        }

        ticketIds = BigPuzzleSDK.Tickets.Allocate(switches.Count + states.Count);
        AssignTickets(false);

        if (mainSwitch != null) {
            try { if (mainSwitch.trackedStateSystem != null) BigPuzzleSDK.StateMirrors.HoldStates.Add(mainSwitch.trackedStateSystem.Pointer); } catch (Exception) { }
            targetId = mainSwitch.GetComponent<CastableTarget>().GetInstanceID();
            byTarget[targetId] = this;
        }
    }

    // Stands the train's lever upright on this object, pulled towards its +Z, with its stand
    private void SetupLever(Transform copy, Transform template) {
        Transform up = copy.Find(BigPuzzleSDK.GameRefs.Button.LeverUp), pulled = copy.Find(BigPuzzleSDK.GameRefs.Button.LeverPulled);
        if (up == null || pulled == null) return;
        copy.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        Vector3 scale = copy.localScale;
        copy.localScale = new Vector3(scale.x, scale.z, scale.y);   // the turn swaps these two
        copy.localPosition = -(copy.localRotation * Vector3.Scale(copy.localScale, up.localPosition - new Vector3(0f, 0f, BigPuzzleSDK.GameRefs.Button.LeverHeight)));
        AddStand(copy, template);
        if (handleColor != GameBlue) unpainted = BigPuzzleSDK.GameMesh.Of(BigPuzzleSDK.GameAssets.GamePart.BrakeLever);
        foreach (Collider c in copy.GetComponentsInChildren<Collider>(true)) c.enabled = true;   // the game switches them off on a train nobody is near
        leverUp = up.gameObject;
        leverPulled = pulled.gameObject;
        ShowLever(false);
    }

    private BigPuzzleSDK.GameMesh unpainted;   // still to be painted
    private Mesh painted;

    private Material standPaint;
    private MeshFilter stand;   // waits for its mesh (see GameMesh)

    // The stand is not part of what was copied: it belongs to the carriage's dashboard, and its colliders to the carriage
    private void AddStand(Transform copy, Transform template) {
        Transform carriage = template.parent;
        Transform dashboard = carriage != null ? carriage.Find(BigPuzzleSDK.GameRefs.Button.LeverDashboard) : null;
        MeshRenderer source = dashboard != null ? dashboard.GetComponent<MeshRenderer>() : null;
        if (source == null) { BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleButton] '{name}': the train's dashboard wasn't found, so the brake lever has no stand."); return; }

        var go = new GameObject("BrakeLeverStand");
        go.layer = copy.gameObject.layer;
        PlaceLike(go.transform, dashboard, copy, template);
        stand = go.AddComponent<MeshFilter>();
        MeshRenderer shown = go.AddComponent<MeshRenderer>();
        var materials = source.sharedMaterials;
        if (materials.Length > 1 && materials[1] != null) {   // the painted part: each train has its own copy of the material, tinted
            standPaint = new Material(materials[1]);
            standPaint.SetColor("_TintColor", new Color(standColor.r, standColor.g, standColor.b, 1f));
            materials[1] = standPaint;
        }
        shown.sharedMaterials = materials;
        try {
            var block = new MaterialPropertyBlock();
            source.GetPropertyBlock(block);
            if (!block.isEmpty) shown.SetPropertyBlock(block);
        } catch (Exception) { }
        BigPuzzleSDK.GameMesh.Of(BigPuzzleSDK.GameAssets.GamePart.BrakeLeverStand);   // starts reading it

        Transform colliders = carriage.Find(BigPuzzleSDK.GameRefs.Button.LeverColliders);
        for (int i = 0; colliders != null && i < colliders.childCount; i++) {
            Transform from = colliders.GetChild(i);
            BoxCollider box = from.name.StartsWith(BigPuzzleSDK.GameRefs.Button.LeverColliderPrefix) ? from.GetComponent<BoxCollider>() : null;
            if (box == null) continue;
            var part = new GameObject(from.name);
            part.layer = from.gameObject.layer;
            PlaceLike(part.transform, from, copy, template);
            BoxCollider mine = part.AddComponent<BoxCollider>();
            mine.center = box.center;
            mine.size = box.size;
            mine.sharedMaterial = box.sharedMaterial;
        }
    }

    // Puts 'part' where 'original' is relative to the lever in the train
    private static void PlaceLike(Transform part, Transform original, Transform copy, Transform template) {
        part.SetParent(copy, false);
        part.localPosition = template.InverseTransformPoint(original.position);
        part.localRotation = Quaternion.Inverse(template.rotation) * original.rotation;
        part.localScale = original.lossyScale;
    }

    // In the train a separate object swaps the two models, so the copy does it here, on every PC
    private void ShowLever(bool held) {
        if (leverPulled == null || leverUp == null) return;
        if (leverPulled.activeSelf != held) leverPulled.SetActive(held);
        if (leverUp.activeSelf == held) leverUp.SetActive(!held);
    }

    private void Start() {
        AssignTickets(true);
    }

    // Gives every switch and state its own id; after enable, also fixes the registry
    private void AssignTickets(bool register) {
        int slot = 0;
        foreach (PeckSwitch sw in switches) {
            if (register) Register(sw.Cast<LobbyNetworking.ITicketed>(), sw.ticket, ticketIds[slot]);
            sw.useTicket = true;
            sw.ticket = ticketIds[slot];
            sw.shellReference = new SeaShell.ShellReference(ticketIds[slot]);
            slot++;
        }
        foreach (TrackedPeckState st in states) {
            if (register) Register(st.Cast<LobbyNetworking.ITicketed>(), st.ticket, ticketIds[slot]);
            st.ticket = ticketIds[slot];
            st.shellReference = new SeaShell.ShellReference(ticketIds[slot]);
            slot++;
        }
    }

    private static void Register(LobbyNetworking.ITicketed item, ushort current, ushort wanted) {
        var office = LobbyNetworking.TicketOffice.instance;
        if (office == null) return;
        try {
            var tickets = office.tickets;
            // Only remove an old entry if it really is this object (never the vanilla original)
            if (current != wanted && tickets.ContainsKey(current) && tickets[current].Pointer == item.Pointer)
                tickets.Remove(current);
            tickets[wanted] = item;
        } catch (Exception ex) {
            BigPuzzleSDK.Plugin.log.LogWarning($"[PuzzleButton] ticket registration failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    // Press and release follow the game's record of who is holding the switch (host only)
    private void Update() {
        if (unpainted != null) {
            bool lever = style == PuzzleButtonStyle.BrakeLever;
            painted = unpainted.Repaint(gameObject, lever ? handleColor : buttonColor, lever, lever ? 122f : 204f, out bool ready);
            if (ready) unpainted = null;
        }
        if (stand != null) {
            Mesh mesh = BigPuzzleSDK.GameMesh.Of(BigPuzzleSDK.GameAssets.GamePart.BrakeLeverStand).Get(out bool done);
            if (mesh != null) stand.sharedMesh = mesh;
            if (done) stand = null;
        }
        if (mainSwitch == null) return;
        // Only the host's game knows who holds the switch; the host fires the events and they
        // reach every player from there (see PuzzleEvent in Plugin.cs)
        bool held = mainSwitch.playerHoldingThis != null;
        ShowLever(BigPuzzleSDK.PuzzleSDK.IsHost ? held : IsHeld);
        if (held == wasHeld) return;
        wasHeld = held;

        if (held) {
            if (onPressed != null) {
                pressing = this;
                try { onPressed.Invoke(); } finally { pressing = null; }
            }
            if (pressedHook != null) pressedHook();
        } else {
            if (onReleased != null) onReleased.Invoke();
        }
    }

    private void OnDestroy() {
        byTarget.Remove(targetId);
        if (painted != null) UnityEngine.Object.Destroy(painted);
        if (standPaint != null) UnityEngine.Object.Destroy(standPaint);
    }
}