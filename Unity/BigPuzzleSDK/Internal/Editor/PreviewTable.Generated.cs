// GENERATED from the Ctrl+F3 template dump (Big Walk 1.6.0). Do not edit by hand.
// Each template: the label the SDK component maps to, the vanilla object's world scale, and
// its visible parts: mesh name and vertex count (to pick the right copy), position/rotation/scale
// relative to the template root, and a material kind per submesh.
namespace BigPuzzleSDK.GameAssets {
internal static partial class PreviewTable {
    internal static readonly Template[] Templates = {
        new Template("PuzzleButton", new V3(1f, 1f, 1f), new Part[] {
            new Part("BasicPushButton", 247, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicPushButton/BasicPushButton
            new Part("BasicPushButtonCase", 706, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicPushButton/BasicPushButtonCase
        }),
        new Template("PuzzleButton BrakeLever", new V3(1f, 1f, 1f), new Part[] {
            new Part("BrakeLeverStand", 1027, new V3(0f, -0.05f, -2.01f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Tinted, Kind.Plain }),   // cut from Carriage_front_dashboard (see GamePart)
            new Part("BrakeLeverHandle", 50, new V3(0f, 0.53f, 0f), new Q(0f, 0.819152f, 0.573576f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // CustomPushButton - brakes/Carriage_front_dashboard_brakelever_forward
            new Part("BrakeLeverRod", 176, new V3(0f, 0.53f, 0f), new Q(0f, 0.819152f, 0.573576f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // CustomPushButton - brakes/Carriage_front_dashboard_brakelever_forward
        }),
        new Template("PuzzleSwitch", new V3(1f, 1f, 1f), new Part[] {
            new Part("LightSwitch_Backing", 1208, new V3(0f, 0f, -0.052f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicLightSwitch/LightSwitch_Backing
            new Part("LightSwitch_Switch", 274, new V3(0f, -0.025f, -0.007f), new Q(-0.573576f, 0f, 0f, 0.819152f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicLightSwitch/LightSwitch_Switch_State1
        }),
        new Template("PuzzleSwitch Train", new V3(1f, 1f, 1f), new Part[] {
            new Part("TrainSwitchFrame", 181, new V3(0f, 0f, -0.0073f), new Q(-0.7071f, -0.0062f, -0.0062f, 0.7071f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // cut from Carriage_front_dashboard_switch_enclosures (see GamePart)
            new Part("TrainSwitchBlue", 220, new V3(0f, 0f, -0.0073f), new Q(-0.7933f, -0.0053f, -0.0069f, 0.6087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicLightSwitch - headlight/Carriage_front_dashboard_switch_light_State0
            new Part("TrainSwitchDot", 50, new V3(0f, 0f, -0.0073f), new Q(-0.7933f, -0.0053f, -0.0069f, 0.6087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicLightSwitch - headlight/Carriage_front_dashboard_switch_light_State0
        }),
        new Template("PuzzleBox", new V3(1f, 1f, 1f), new Part[] {
            new Part("box-base", 1196, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // box-glass/box-base
            new Part("box-lid", 424, new V3(0f, 0.543f, -0.274f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // box-glass/pivot/box-lid (1)
        }),
        new Template("PuzzleConfetti", new V3(1f, 1f, 1f), new Part[] {
            new Part("ConfettiDispenser", -1, new V3(0f, -0.05f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // ConfettiDispenser
        }),
        new Template("PuzzleDoor", new V3(1f, 1f, 1f), new Part[] {
            new Part("door_folding_frame", 472, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_frame
            new Part("door_folding_panel", 68, new V3(0.585f, 0f, 0f), new Q(-0.499913f, 0.500087f, 0.499913f, 0.500087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_panel_L1
            new Part("door_folding_panel", 68, new V3(0.555f, 0f, 0f), new Q(-0.499913f, 0.500087f, 0.499913f, 0.500087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_panel_L2
            new Part("door_folding_panel", 68, new V3(0.525f, 0f, 0f), new Q(-0.499913f, 0.500087f, 0.499913f, 0.500087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_panel_L3
            new Part("door_folding_panel", 68, new V3(-0.525f, 0f, 0f), new Q(-0.499913f, -0.500087f, -0.499913f, 0.500087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_panel_R3
            new Part("door_folding_panel", 68, new V3(-0.555f, 0f, 0f), new Q(-0.499913f, -0.500087f, -0.499913f, 0.500087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_panel_R2
            new Part("door_folding_panel", 68, new V3(-0.585f, 0f, 0f), new Q(-0.499913f, -0.500087f, -0.499913f, 0.500087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_panel_R1
        }),
        new Template("PuzzleDoor Soundproof", new V3(1f, 1f, 1f), new Part[] {
            new Part("door_folding_frame_soundproof", 496, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_frame_soundproof
            new Part("door_folding_panelsoundproof", 360, new V3(0.585f, 0f, 0f), new Q(-0.499913f, 0.500087f, 0.499913f, 0.500087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_panel_L1
            new Part("door_folding_panelsoundproof", 360, new V3(0.555f, 0f, 0f), new Q(-0.499913f, 0.500087f, 0.499913f, 0.500087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_panel_L2
            new Part("door_folding_panelsoundproof", 360, new V3(-0.555f, 0f, 0f), new Q(-0.499913f, -0.500087f, -0.499913f, 0.500087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_panel_R2
            new Part("door_folding_panelsoundproof", 360, new V3(-0.585f, 0f, 0f), new Q(-0.499913f, -0.500087f, -0.499913f, 0.500087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // DoorAnimatingParent/door_folding/door_folding_panel_R1
        }),
        new Template("PuzzleGourdPlinth", new V3(1f, 1f, 1f), new Part[] {
            new Part("GourdMonument_tower_1slot", 1104, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor }),   // GourdMonument_tower_1slot (1)
            new Part("GourdMonument_flap", 948, new V3(0f, 0.828068f, -0.240397f), new Q(-0.55557f, 0f, 0f, 0.83147f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // GourdPin/AnimatingParts/GourdMonument_flap (1)
        }),
        new Template("PuzzleGourdPlinth Four", new V3(1f, 1f, 1f), new Part[] {
            new Part("GourdMonument_tower_4slot", 4925, new V3(-0.899987f, 0f, 1.000009f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor, Kind.Tinted }),   // GourdMonument/GourdMonument_tower_4slot
            new Part("GourdMonument_flap", 948, new V3(0.900013f, 0.98f, -4.470005f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // Slots/GourdPin/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(0.299998f, 0.98f, -4.469988f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // Slots/GourdPin (1)/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(-0.300005f, 0.98f, -4.469998f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // Slots/GourdPin (2)/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(-0.900009f, 0.98f, -4.470009f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // Slots/GourdPin (3)/AnimatingParts/GourdMonument_flap (1)
        }),
        new Template("PuzzleGourdPlinth Five", new V3(1f, 1f, 1f), new Part[] {
            new Part("GourdMonument_tower_5slot", 6334, new V3(0f, 0f, 0f), new Q(-0.701714f, 0.08619f, 0.08616f, 0.701959f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor, Kind.Tinted }),   // GourdMonument/GourdMonument_tower_5slot
            new Part("GourdMonument_flap", 948, new V3(1.323304f, 0.979996f, -5.307518f), new Q(-0.701836f, -0.086175f, -0.086175f, 0.701836f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // Slots/Slot1/GourdPin/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(0.666631f, 0.979996f, -5.429228f), new Q(-0.705788f, -0.043168f, -0.043168f, 0.705788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // Slots/Slot2/GourdPin (1)/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(0.000002f, 0.979996f, -5.469994f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // Slots/Slot3/GourdPin (2)/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(-0.666633f, 0.979996f, -5.429228f), new Q(-0.705788f, 0.043168f, 0.043168f, 0.705788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // Slots/Slot4/GourdPin (3)/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(-1.323316f, 0.979996f, -5.307524f), new Q(-0.701836f, 0.086175f, 0.086175f, 0.701836f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // Slots/Slot5/GourdPin (4)/AnimatingParts/GourdMonument_flap (1)
        }),
        new Template("PuzzleGourdPlinth Six", new V3(1f, 1f, 1f), new Part[] {
            new Part("GourdMonument_tower_6slot", 7382, new V3(1.500006f, -0.450005f, -1.699995f), new Q(0f, -0.707107f, -0.707107f, -0f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor, Kind.Tinted }),   // GourdMonument/GourdMonument_tower_6slot
            new Part("GourdMonument_flap", 948, new V3(-1.500009f, 0.529999f, 3.769993f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1.000001f, 1.000001f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // GourdPin/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(-0.900009f, 0.529999f, 3.769991f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1.000001f, 1.000001f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // GourdPin (1)/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(-0.300011f, 0.529999f, 3.769991f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1.000001f, 1.000001f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // GourdPin (2)/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(0.300011f, 0.529999f, 3.77001f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1.000001f, 1.000001f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // GourdPin (3)/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(0.900011f, 0.529999f, 3.770009f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1.000001f, 1.000001f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // GourdPin (4)/AnimatingParts/GourdMonument_flap (1)
            new Part("GourdMonument_flap", 948, new V3(1.500009f, 0.529999f, 3.770009f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1.000001f, 1.000001f, 1f), new[] { Kind.VertexColor, Kind.Glass }),   // GourdPin (5)/AnimatingParts/GourdMonument_flap (1)
        }),
        new Template("PuzzleGourdVice", new V3(1f, 1f, 1f), new Part[] {
            new Part("Cylinder", 216, new V3(0f, 0.181f, 0.684f), new Q(-0.505122f, 0.494825f, -0.494825f, 0.505122f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AnimatingParts/vice/Cylinder
            new Part("vice-arm", 293, new V3(0f, 0f, 0.01f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AnimatingParts/vice/vice-arm
            new Part("vice-base", 743, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AnimatingParts/vice/vice-base
        }),
        new Template("PuzzleLiveSignal", new V3(1f, 1f, 1f), new Part[] {
            new Part("LiveSignal", 1187, new V3(0f, 0f, 0f), new Q(0f, 0f, 0f, 1f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // LiveSignal/LiveSignal
        }),
        new Template("PuzzlePegBoard", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_5slot", 1185, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_5slot
        }),
        new Template("PuzzlePegBoard 1", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_1slot", 636, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_1slot
        }),
        new Template("PuzzlePegBoard 1 Marker", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_1slot", 636, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_1slot
            new Part("PegBoard_startmarker", 506, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_startmarker
        }),
        new Template("PuzzlePegBoard 2", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_2slot", 767, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_2slot
        }),
        new Template("PuzzlePegBoard 2 Marker", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_2slot", 767, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_2slot
            new Part("PegBoard_startmarker", 506, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_startmarker
        }),
        new Template("PuzzlePegBoard 3", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_3slot", 905, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_3slot
        }),
        new Template("PuzzlePegBoard 3 Marker", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_3slot", 905, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_3slot
            new Part("PegBoard_startmarker", 506, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_startmarker
        }),
        new Template("PuzzlePegBoard 4", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_4slot", 1031, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_4slot
        }),
        new Template("PuzzlePegBoard 4 Marker", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_4slot", 1031, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_4slot
            new Part("PegBoard_startmarker", 506, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_startmarker
        }),
        new Template("PuzzlePegBoard 5", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_5slot", 1185, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_5slot
        }),
        new Template("PuzzlePegBoard 5 Marker", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_5slot", 1185, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_5slot
            new Part("PegBoard_startmarker", 506, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_startmarker
        }),
        new Template("PuzzlePegBoard 6", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_6slot", 1294, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_6slot
        }),
        new Template("PuzzlePegBoard 6 Marker", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_6slot", 1294, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_6slot
            new Part("PegBoard_startmarker", 506, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_startmarker
        }),
        new Template("PuzzlePegBoard 12", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_12slot", 1811, new V3(-0.9f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_12slot
        }),
        new Template("PuzzlePegBoard 12 Marker", new V3(1f, 1f, 1f), new Part[] {
            new Part("PegBoard_12slot", 1811, new V3(-0.9f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_12slot
            new Part("PegBoard_startmarker", 506, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegBoard/PegBoard_startmarker
        }),
        new Template("PuzzlePegBoard Hoister", new V3(1f, 1f, 1f), new Part[] {
            new Part("frame", 312, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // HoistGroupAndLogic/Hoister/hoister/frame
            new Part("pulley 0.75", 1064, new V3(-1.824f, 8.425f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // hoister/pulley 0.75
            new Part("pulley 1.0", 1064, new V3(-0.125f, 8.817f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // hoister/pulley 1.0
            new Part("pulley 1.3", 1112, new V3(-2.084f, 0.792f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // hoister/pulley 1.3
            new Part("slide", 742, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // hoister/slide
            new Part("PegBoard_12slot", 1811, new V3(0.223f, 1.1f, -0.1f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // hoister/slide/PegBoard12Slot/PegBoard/PegBoard_12slot
            new Part("staticString", 539, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // hoister/staticString
            new Part("stretchyString", 32, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // hoister/stretchyString
            new Part("backing", 160, new V3(-2.076f, 0.43f, 0.178f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicKnob Hoist/rotatingSwitch/backing
            new Part("knob", 357, new V3(-2.076f, 0.43f, 0.178f), new Q(-0.5f, 0.5f, -0.5f, 0.5f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicKnob Hoist/rotatingSwitch/knobState0
        }),
        new Template("PuzzleButtonNHold 2", new V3(1f, 1f, 1f), new Part[] {
            new Part("Button-nHold-Button", 247, new V3(0f, -0.015f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Button-nHold-Four/Button-nHold-Button
            new Part("Button-nHold-Case-Two", 800, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Button-nHold-Four/Button-nHold-Case-Two
        }),
        new Template("PuzzleButtonNHold 3", new V3(1f, 1f, 1f), new Part[] {
            new Part("Button-nHold-Button", 247, new V3(0f, -0.015f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Button-nHold-Four/Button-nHold-Button
            new Part("Button-nHold-Case-Three", 886, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Button-nHold-Four/Button-nHold-Case-Three
        }),
        new Template("PuzzleButtonNHold 4", new V3(1f, 1f, 1f), new Part[] {
            new Part("Button-nHold-Button", 247, new V3(0f, -0.015f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Button-nHold-Four/Button-nHold-Button
            new Part("Button-nHold-Case-Four", 980, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Button-nHold-Four/Button-nHold-Case-Four
        }),
        new Template("PuzzlePegCase", new V3(1f, 1f, 1f), new Part[] {
            new Part("tilebox_box", 1510, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // tilebox/tilebox
            new Part("tilebox_door1", 1636, new V3(-0.795f, 0f, 0.137f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // tilebox/tilebox/tilebox_door1_right
            new Part("tilebox_door2", 1182, new V3(-0.395f, 0f, 0.101f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // tilebox/tilebox/tilebox_door1_right/tilebox_door2
            new Part("tilebox_door1", 1636, new V3(0.795f, 0f, 0.137f), new Q(0f, 0.707107f, -0.707107f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // tilebox/tilebox/tilebox_door1_left
            new Part("tilebox_door2", 1182, new V3(0.395f, 0f, 0.101f), new Q(0f, 0.707107f, -0.707107f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // tilebox/tilebox/tilebox_door1_left/tilebox_door2
        }),
        new Template("PuzzlePegTile", new V3(1f, 1f, 1f), new Part[] {
            new Part("pegtile", 134, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.PegTileFace }),   // Kernal/model
        }),
        new Template("PuzzleStartSwitch", new V3(1f, 1f, 1f), new Part[] {
            new Part("backing", 160, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // rotatingSwitch/backing
            new Part("knob", 357, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // rotatingSwitch/knobState1
        }),
        new Template("PuzzleValidator", new V3(1f, 1f, 1f), new Part[] {
            new Part("validator_face", 689, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Screen }),   // validator_base
        }),
        new Template("PuzzleDisplay", new V3(0.7f, 0.7f, 0.7f), new Part[] {
            new Part("splitflap_case_1slot", 718, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // splitflap_case_1slot
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapUpper
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapLower
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(-0.766044f, -8.62661e-17f, -8.62661e-17f, 0.642788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapRear
        }),
        new Template("PuzzleDisplay Two", new V3(0.7f, 0.7f, 0.7f), new Part[] {
            new Part("splitflap_case_2slot", 1138, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // splitflap_case_2slot
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapUpper
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapLower
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(-0.766044f, -8.62661e-17f, -8.62661e-17f, 0.642788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapRear
            new Part("splitflap_flap", 76, new V3(-0.5f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapUpper
            new Part("splitflap_flap", 76, new V3(-0.5f, 0f, 0f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapLower
            new Part("splitflap_flap", 76, new V3(-0.5f, 0f, 0f), new Q(-0.766044f, -8.62661e-17f, -8.62661e-17f, 0.642788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapRear
        }),
        new Template("PuzzleDisplay Three", new V3(0.7f, 0.7f, 0.7f), new Part[] {
            new Part("splitflap_case_3slot", 1518, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // splitflap_case_3slot
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapUpper
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapLower
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(-0.766044f, -8.62661e-17f, -8.62661e-17f, 0.642788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapRear
            new Part("splitflap_flap", 76, new V3(-0.5f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapUpper
            new Part("splitflap_flap", 76, new V3(-0.5f, 0f, 0f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapLower
            new Part("splitflap_flap", 76, new V3(-0.5f, 0f, 0f), new Q(-0.766044f, -8.62661e-17f, -8.62661e-17f, 0.642788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapRear
            new Part("splitflap_flap", 76, new V3(-1f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapUpper
            new Part("splitflap_flap", 76, new V3(-1f, 0f, 0f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapLower
            new Part("splitflap_flap", 76, new V3(-1f, 0f, 0f), new Q(-0.766044f, -8.62661e-17f, -8.62661e-17f, 0.642788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapRear
        }),
        new Template("PuzzleDisplay Five", new V3(0.7f, 0.7f, 0.7f), new Part[] {
            new Part("splitflap_case_5slot", 2318, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // splitflap_case_5slot
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapUpper
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapLower
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(-0.766044f, -8.62661e-17f, -8.62661e-17f, 0.642788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapRear
            new Part("splitflap_flap", 76, new V3(-0.5f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapUpper
            new Part("splitflap_flap", 76, new V3(-0.5f, 0f, 0f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapLower
            new Part("splitflap_flap", 76, new V3(-0.5f, 0f, 0f), new Q(-0.766044f, -8.62661e-17f, -8.62661e-17f, 0.642788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapRear
            new Part("splitflap_flap", 76, new V3(-1f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapUpper
            new Part("splitflap_flap", 76, new V3(-1f, 0f, 0f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapLower
            new Part("splitflap_flap", 76, new V3(-1f, 0f, 0f), new Q(-0.766044f, -8.62661e-17f, -8.62661e-17f, 0.642788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapRear
            new Part("splitflap_flap", 76, new V3(-1.5f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapUpper
            new Part("splitflap_flap", 76, new V3(-1.5f, 0f, 0f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapLower
            new Part("splitflap_flap", 76, new V3(-1.5f, 0f, 0f), new Q(-0.766044f, -8.62661e-17f, -8.62661e-17f, 0.642788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapRear
            new Part("splitflap_flap", 76, new V3(-2f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapUpper
            new Part("splitflap_flap", 76, new V3(-2f, 0f, 0f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapLower
            new Part("splitflap_flap", 76, new V3(-2f, 0f, 0f), new Q(-0.766044f, -8.62661e-17f, -8.62661e-17f, 0.642788f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SplitFlapGlyph/splitflap_flapRear
        }),
        new Template("PuzzleDisplay StaticOne", new V3(0.7f, 0.7f, 0.7f), new Part[] {
            new Part("PegMasterSequence_1slot", 357, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegMasterSequence
            new Part("PegMasterSequence_tile", 48, new V3(4.26833e-05f, 0f, 0.0800039f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
        }),
        new Template("PuzzleDisplay StaticOne Marker", new V3(0.7f, 0.7f, 0.7f), new Part[] {
            new Part("PegMasterSequence_1slot", 357, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegMasterSequence
            new Part("PegMasterSequence_tile", 48, new V3(4.26833e-05f, 0f, 0.0800039f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegBoard_startmarker", 408, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // StartMarker
        }),
        new Template("PuzzleDisplay StaticFour", new V3(0.7f, 0.7f, 0.7f), new Part[] {
            new Part("PegMasterSequence_4slot", 687, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegMasterSequence
            new Part("PegMasterSequence_tile", 48, new V3(0f, 0f, 0.08f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-0.55f, 0f, 0.08f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-1.10001f, 0f, 0.0800001f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-1.65f, 0f, 0.08f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile (added)
        }),
        new Template("PuzzleDisplay StaticFour Marker", new V3(0.7f, 0.7f, 0.7f), new Part[] {
            new Part("PegMasterSequence_4slot", 687, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegMasterSequence
            new Part("PegMasterSequence_tile", 48, new V3(0f, 0f, 0.08f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-0.55f, 0f, 0.08f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-1.10001f, 0f, 0.0800001f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-1.65f, 0f, 0.08f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile (added)
            new Part("PegBoard_startmarker", 408, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // StartMarker
        }),
        new Template("PuzzleDisplay StaticFive", new V3(0.7f, 0.7f, 0.7f), new Part[] {
            new Part("PegMasterSequence_5slot", 792, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegMasterSequence
            new Part("PegMasterSequence_tile", 48, new V3(6.72611e-06f, 3.17667e-06f, 0.0800017f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-0.550016f, -5.51733e-06f, 0.0800104f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-1.1f, -1.09357e-06f, 0.080006f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-1.65001f, -2.27692e-06f, 0.0800072f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-2.2f, 0f, 0.0800059f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
        }),
        new Template("PuzzleDisplay StaticFive Marker", new V3(0.7f, 0.7f, 0.7f), new Part[] {
            new Part("PegMasterSequence_5slot", 792, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PegMasterSequence
            new Part("PegMasterSequence_tile", 48, new V3(6.72611e-06f, 3.17667e-06f, 0.0800017f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-0.550016f, -5.51733e-06f, 0.0800104f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-1.1f, -1.09357e-06f, 0.080006f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-1.65001f, -2.27692e-06f, 0.0800072f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegMasterSequence_tile", 48, new V3(-2.2f, 0f, 0.0800059f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.PegTileFace }),   // pegtile
            new Part("PegBoard_startmarker", 408, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // StartMarker
        }),
        new Template("PuzzleTimer", new V3(1f, 1f, 1f), new Part[] {
            new Part("#text", 0, new V3(0f, 0f, 0.108606f), new Q(0f, 1f, 0f, 6.12323e-17f), new V3(4.722f, 4.722f, 4.722f), new Kind[0]),   // sizer/textBack
            new Part("#cube", 24, new V3(0f, 0f, 0f), new Q(0f, 0f, 0f, 1f), new V3(3.92398f, 1.5677f, 0.21249f), new[] { Kind.Screen }),   // sizer/Cube
        }),
        new Template("PuzzlePokeButton", new V3(1f, 1f, 1f), new Part[] {
            new Part("PokeButton_Backing", 770, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicPokeButtonModel/PokeButton_Backing
            new Part("Pokebutton_Button", 226, new V3(0f, 0f, 0.03f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicPokeButtonModel/Pokebutton_Button_Primed
        }),
        new Template("PuzzleProgressBar", new V3(1f, 1f, 1f), new Part[] {
            new Part("ProgressBar", 68, new V3(0f, 0f, 0.024f), new Q(0f, 0f, 0f, 1f), new V3(1f, 1f, 1f), new[] { Kind.Screen, Kind.VertexColor }),   // progressbar
        }),
        new Template("PuzzleSimPressSwitch", new V3(1f, 1f, 1f), new Part[] {
            new Part("syncswitch_base", 1277, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicSyncSwitch
            new Part("syncswitch_lever", 136, new V3(0f, -6.63225e-06f, 0.019f), new Q(-0.25865f, 0f, 0f, 0.965971f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicSyncSwitch/syncswitch_leverDownOff
        }),
        new Template("PuzzleLight TableRed", new V3(1f, 1f, 1f), new Part[] {
            new Part("lamp_red", 605, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // lamp_red
        }),
        new Template("PuzzleLight Pendant", new V3(1f, 1f, 1f), new Part[] {
            new Part("Lamp_Pendant", 572, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // LightMesh
        }),
        new Template("PuzzleLight Spotlight_Black", new V3(1f, 1f, 1f), new Part[] {
            new Part("Spotlight_Hinge", 300, new V3(0f, 0.1f, 0f), new Q(0.612372f, 0.612372f, -0.353553f, 0.353553f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Lamp_Spotlight/Spotlight_Hinge
            new Part("Spotlight_Lamp", 1314, new V3(0f, 0.1f, 0f), new Q(0.603392f, 0.0736876f, 0.683547f, -0.404044f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Lamp_Spotlight/Spotlight_Lamp
        }),
        new Template("PuzzleLight Spotlight_Red", new V3(1f, 1f, 1f), new Part[] {
            new Part("DownLight_Hinge", 24, new V3(0f, 0.1f, 0f), new Q(0.26882f, 0.710679f, -0.650131f, 0.000992856f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Lamp_Spotlight/Spotlight_Hinge
            new Part("DownLight_Lamp", 340, new V3(0f, 0.1f, 0f), new Q(0.885373f, 0f, 0f, -0.464881f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Lamp_Spotlight/Spotlight_Lamp
        }),
        new Template("PuzzleLight Tube", new V3(1f, 1f, 1f), new Part[] {
            new Part("Lamp_Tube", 685, new V3(0f, 0f, 0.11f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // Lamp_Tube/Lamp_Tube
            new Part("Lamp_Tube_wallmount", 408, new V3(0f, 0f, 0.11f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Lamp_Tube/Lamp_Tube_wallmount
        }),
        new Template("PuzzleLight Circle", new V3(1f, 1f, 1f), new Part[] {
            new Part("TrainLightFlood", 422, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // 
        }),
        new Template("PuzzleLight TrainBrake", new V3(1f, 1f, 1f), new Part[] {
            new Part("TrainLightBrake", 292, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // TrainLightBrake
        }),
        new Template("PuzzleLight TrainHead", new V3(1f, 1f, 1f), new Part[] {
            new Part("TrainLightHead", 422, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // TrainLightHead
        }),
        new Template("PuzzleLight TrainTail", new V3(1f, 1f, 1f), new Part[] {
            new Part("TrainLightTail", 295, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // TrainLightTail
        }),
        new Template("PuzzleLight LiveSpecial", new V3(1f, 1f, 1f), new Part[] {
            new Part("LiveSignal_EndingGate", 789, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // LiveSignal/LiveSignal_EndingGate
        }),
        new Template("PuzzleLight Ring", new V3(1f, 1f, 1f), new Part[] {
            new Part("BezierCircle.001", 674, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Lamp_Fluoro
        }),
        // only the scope: the stand and the swivel are separate objects in the scene
        new Template("PuzzleTelescope", new V3(1f, 1f, 1f), new Part[] {
            new Part("telescope_scope_lv", 951, new V3(0f, 0f, 0f), new Q(0f, 0f, 0f, 1f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // swiveler/telescope_swivel_lv/telescope_scope_lv
        }),
        // The pillow keeps its own upright turn (270 on X, like the game's); the mod copies it the same way
        new Template("PuzzleSkipBoard", new V3(1f, 1f, 1f), new Part[] {
            new Part("SkipAid", 853, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SkipAidContents/SkipAid/SkipAid
            new Part("SkipAid_buttonslot_1", 64, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // SkipAidContents/SkipAid/SkipAid_buttonslot_1
            new Part("SkipAid_buttonslot_2", 120, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // SkipAidContents/SkipAid/SkipAid_buttonslot_2
            new Part("Button-nHold-Button", 247, new V3(0.4f, 0.915f, 0.044002f), new Q(0.83147f, 0f, 0f, -0.55557f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // SkipAidContents/NHoldPole2/Anchor Forward/ButtonNHoldTwo/Button-nHold-Four/Button-nHold-Button
            new Part("Button-nHold-Case-Two", 800, new V3(0.4f, 0.915f, 0.044002f), new Q(0.83147f, 0f, 0f, -0.55557f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // SkipAidContents/NHoldPole2/Anchor Forward/ButtonNHoldTwo/Button-nHold-Four/Button-nHold-Case-Two
            new Part("Button-nHold-Button", 247, new V3(-0.4f, 0.915f, 0.044002f), new Q(0.83147f, 0f, 0f, -0.55557f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // SkipAidContents/NHoldPole2/Anchor Back/ButtonNHoldTwo/Button-nHold-Four/Button-nHold-Button
            new Part("Button-nHold-Case-Two", 800, new V3(-0.4f, 0.915f, 0.044002f), new Q(0.83147f, 0f, 0f, -0.55557f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // SkipAidContents/NHoldPole2/Anchor Back/ButtonNHoldTwo/Button-nHold-Four/Button-nHold-Case-Two
        }),
        new Template("PuzzlePillow", new V3(1f, 1f, 1f), new Part[] {
            new Part("pillow_alltogether", 2198, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // gourdValetPillowModel
        }),
        // ---- Batch scan (low-priority components) ----
        new Template("PuzzleVanillaItem Blindfold", new V3(1f, 1f, 1f), new Part[] {
            new Part("blank.001", 5805, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(0.332f, 0.332f, 0.332f), new[] { Kind.VertexColor }),   // kernal/blindfold
        }),
        new Template("PuzzleCountInput", new V3(1f, 1f, 1f), new Part[] {
            new Part("counter_button_minus", 135, new V3(0.5f, -0.14f, 0.46f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // counter/counter_button_minus
            new Part("counter_button_plus", 135, new V3(0.5f, 0.14f, 0.46f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // counter/counter_button_plus
            new Part("counter_casing", 663, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // counter/counter_casing
            new Part("counter_casing_buttonpanel", 460, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // counter/counter_casing_buttonpanel
            new Part("counter_dial_ones", 292, new V3(-0.092f, 0f, 0.2f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // counter/counter_dial_ones
            new Part("counter_dial_ones", 292, new V3(0.092f, 0f, 0.2f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // counter/counter_dial_tens
        }),
        new Template("PuzzleCountValidator", new V3(1f, 1f, 1f), new Part[] {
            new Part("counter_dial_ones", 189, new V3(0.144f, 0f, 0.202f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(0.444f, 0.444f, 0.444f), new[] { Kind.VertexColor }),   // validator_counter/counter_dial_ones
            new Part("counter_dial_ones", 189, new V3(0.24f, 0f, 0.202f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(0.444f, 0.444f, 0.444f), new[] { Kind.VertexColor }),   // validator_counter/counter_dial_tens
            new Part("validator_face", 762, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(0.74f, 0.74f, 0.74f), new[] { Kind.VertexColor, Kind.Screen }),   // validator_counter/validator_face
        }),
        new Template("PuzzleIntercom", new V3(1f, 1f, 1f), new Part[] {
            new Part("microphone-wallmount", 805, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // microphone-wallmounted/microphone-wallmount
            new Part("microphone-wallmount-Button", 178, new V3(0f, -0.08f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // microphone-wallmounted/microphone-wallmount-Button
        }),
        new Template("PuzzleIntercomSpeaker", new V3(1f, 1f, 1f), new Part[] {
            new Part("Speaker-wallmounted", 1469, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor, Kind.VertexColor }),   // speaker-wallmounted
        }),
        new Template("PuzzleRadioDock", new V3(1f, 1f, 1f), new Part[] {
            new Part("SpeakerStage_table", 3718, new V3(0f, 0.7f, 0f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SpeakerStage/SpeakerStage_table
            new Part("SpeakerStage_cord_aux_out", 1758, new V3(0f, 0f, 1f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // SpeakerStage/SpeakerStage_cord_aux_out
        }),
        new Template("PuzzleRadioDock NoCable", new V3(1f, 1f, 1f), new Part[] {
            new Part("SpeakerStage_table", 3718, new V3(0f, 0.7f, 0f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SpeakerStage/SpeakerStage_table
        }),
        new Template("PuzzleCueCardPrinter", new V3(1f, 1f, 1f), new Part[] {
            new Part("CueCardPrinter", 756, new V3(0f, 0.1f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(0.1f, 0.1f, 0.1f), new[] { Kind.VertexColor }),   // CueCardPrinter
        }),
        new Template("PuzzleListeningChair", new V3(1f, 1f, 1f), new Part[] {
            new Part("amplifier", 2120, new V3(-0.8f, 0.495f, -0.05f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // chair_tall/amplifier
            new Part("chair_tall", 1044, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // chair_tall/chair_tall
            new Part("headphones_unworn", 1444, new V3(0f, 1.195f, -0.16f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // chair_tall/headphones_unworn
            new Part("headphonestand", 988, new V3(0f, 0f, -0.64f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // chair_tall/headphonestand
            new Part("headphonestand_cord", 1113, new V3(0f, 1.24f, -0.64f), new Q(0f, -0.707107f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // chair_tall/headphonestand_cord
            new Part("sidetable", 440, new V3(-0.8f, 0.484f, -0.05f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // chair_tall/sidetable
        }),
        new Template("PuzzleDirectionalMic", new V3(1f, 1f, 1f), new Part[] {
            new Part("Mic", 3431, new V3(0f, 0.089f, -0.15f), new Q(0f, 0.81915f, 0.57358f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // microphone-studio/Mic
            new Part("MicStand", 472, new V3(0f, 0f, 0f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // microphone-studio/MicStand
        }),
        new Template("PuzzleSoundPeg", new V3(1f, 1f, 1f), new Part[] {
            new Part("pegtile_speaker", 1042, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor, Kind.VertexColor }),   // Kernal/pegtile_speaker
        }),
        new Template("PuzzleSoundPegAnswer", new V3(1f, 1f, 1f), new Part[] {
            new Part("MasterSequenceSpeaker", 849, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // MasterSequenceSpeaker
        }),
        new Template("PuzzleNoItemsGate BlindMask", new V3(1f, 1f, 1f), new Part[] {
            new Part("turnstile_bar_LOD0", 801, new V3(-1f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // door_turnstile/turnstile_bar/turnstile_bar_LOD0
            new Part("turnstile_frame_blindfold", 3132, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // door_turnstile/turnstile_frame/turnstile_frame_blindfold
            new Part("turnstile_plaque", 264, new V3(0f, 2.2f, 0.25f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // door_turnstile/turnstile_plaque
            new Part("turnstile_plaque", 264, new V3(0f, 2.2f, -0.25f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // door_turnstile/turnstile_plaque (1)
            new Part("turnstile_spinner_blindfold", 6517, new V3(0f, 1.425f, 0.000497419f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // door_turnstile/turnstile_spinner/turnstile_spinner_blindfold
            new Part("turnstile_spinner_blindfold", 6517, new V3(0f, 1.425f, 0.000497419f), new Q(-0.353492f, 0.612266f, 0.612479f, 0.353615f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // door_turnstile/turnstile_spinner/turnstile_spinner_blindfold (1)
            new Part("turnstile_spinner_blindfold", 6517, new V3(0f, 1.425f, 0.000497419f), new Q(0.353492f, 0.612266f, 0.612479f, -0.353615f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // door_turnstile/turnstile_spinner/turnstile_spinner_blindfold (2)
            new Part("turnstile_spinner_LOD0", 1710, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // door_turnstile/turnstile_spinner/turnstile_spinner_LOD0
        }),
        new Template("PuzzleVanillaItem FoldingChair", new V3(1f, 1f, 1f), new Part[] {
            new Part("chair", 1138, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Tinted }),   // Kernal/foldingchair
        }),
        new Template("PuzzleCirclePeg", new V3(1f, 1f, 1f), new Part[] {
            new Part("pegtile_round", 180, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // Kernal/model
        }),
        new Template("PuzzleCirclePegBoard", new V3(1f, 1f, 1f), new Part[] {
            new Part("egghunt_pegboard", 3825, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // EggHunt_Pegboard
        }),
        new Template("PuzzleBuoyLight", new V3(1f, 1f, 1f), new Part[] {
            new Part("pedestal", 243, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Model
            new Part("buoy", 730, new V3(0f, 0.8f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BouyPedistalPropHome/BuoyLight/kernal/buoy
        }),
        new Template("PuzzleLight Conductor", new V3(1f, 1f, 1f), new Part[] {
            new Part("ConductorLight", 1334, new V3(0f, 0f, 0f), new Q(0f, 0f, 0f, 1f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // conductorLight
        }),
        new Template("PuzzleTelescope Normal", new V3(1f, 1f, 1f), new Part[] {
            new Part("telescope_scope", 960, new V3(0f, 0f, 0f), new Q(0f, 0f, 0f, 1f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // swivler/telescope_swivel/telescope_scope
        }),
        new Template("PuzzleProgressBar Spiral", new V3(1f, 1f, 1f), new Part[] {
            new Part("progressbar_spiral", 3978, new V3(0f, 1f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Screen }),   // progressbar_spiral
        }),
        new Template("PuzzleTimerSpawner", new V3(1f, 1f, 1f), new Part[] {
            new Part("dispenser", 2942, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PomodoroDispenserAnimator/AutomaticPitcher/dispenser
            new Part("ball_bottom", 494, new V3(0f, 1.017f, 0.25f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // PomodoroDispenserAnimator/PomodoroDispenserHomeDispenser/Pomodoro/Kernal/pomodoro/ball_bottom
            new Part("ball_top", 637, new V3(0f, 1.017f, 0.25f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // PomodoroDispenserAnimator/PomodoroDispenserHomeDispenser/Pomodoro/Kernal/pomodoro/ball_top
        }),
        new Template("PuzzleTimerSpawner Cannon", new V3(1f, 1f, 1f), new Part[] {
            new Part("pitcher_stand", 206, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AutomaticPitcher/pitcher_stand
            new Part("pitcher_pivot", 409, new V3(0f, 0.9f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // pitcher_stand/pitch_height_adjuster/pitcher_pivot
            new Part("pitcher_cannon", 769, new V3(0f, 1.2036f, -0.22f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // pitcher_pivot/pitcher_cannon
            new Part("pitcher_coil", 1522, new V3(0f, 1.23f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // pitcher_cannon/pitcher_coil
            new Part("PokeButton_Backing", 770, new V3(0.2f, 0.9021f, -0.0038f), new Q(0f, 0.5f, 0.866025f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicPokeButton - Cannon/BasicPokeButtonModel/PokeButton_Backing
            new Part("Pokebutton_Button", 226, new V3(0.2f, 0.9171f, -0.0298f), new Q(0f, 0.5f, 0.866025f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BasicPokeButton - Cannon/BasicPokeButtonModel/Pokebutton_Button_Primed
            new Part("ball_bottom", 494, new V3(0f, 1.4515f, -0.2154f), new Q(-0.5f, 0.5f, 0.5f, 0.5f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // Pomodoro/Kernal/pomodoro/ball_bottom
            new Part("ball_top", 637, new V3(0f, 1.4515f, -0.2154f), new Q(-0.5f, 0.5f, 0.5f, 0.5f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // Pomodoro/Kernal/pomodoro/ball_top
        }),
        new Template("PuzzleTimerGoal", new V3(1f, 1f, 1f), new Part[] {
            new Part("pomodoroholder", 1624, new V3(0f, 0.6f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // PlacementCastable/pomodoro_holder
        }),
        new Template("PuzzleVanillaItem GourdParcel", new V3(1f, 1f, 1f), new Part[] {
            new Part("gourd", 521, new V3(-0.000011f, -0.049999f, 0.05001f), new Q(-0.92388f, -0f, 0f, 0.382683f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/GourdHome/Kernal/gourd
            new Part("GourdParcel_Bottom", 1036, new V3(0.000007f, 0.200001f, -0.250008f), new Q(-0.707107f, -0f, -0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/GourdParcel/GourdParcel_Bottom
            new Part("GourdParcel_Insert", 585, new V3(0f, 0f, 0f), new Q(-0.707107f, -0f, -0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/GourdParcel/GourdParcel_Insert
            new Part("GourdParcel_Lock", 578, new V3(-0.000007f, -0.150002f, 0.250008f), new Q(-0.707107f, -0f, -0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/GourdParcel/GourdParcel_Lock
            new Part("GourdParcel_Top", 990, new V3(0.000007f, 0.200001f, -0.250008f), new Q(-0.706983f, 0f, -0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/GourdParcel/GourdParcel_Top
        }),
        new Template("PuzzleGourdParcelGoal", new V3(1f, 1f, 1f), new Part[] {
            new Part("GourdParcel_Cradle", 800, new V3(-0f, 0.3f, -0.015f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // GourdParcel/GourdParcel_Cradle
            new Part("GourdParcel_LockOpener", 732, new V3(0f, 0.149999f, 0.275008f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // GourdParcel/GourdParcel_LockOpener
        }),
        new Template("PuzzleNoItemsGate", new V3(1f, 1f, 1f), new Part[] {
            new Part("turnstile_bar_LOD0", 801, new V3(-1f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // door_turnstile/turnstile_bar/turnstile_bar_LOD0
            new Part("turnstile_frame_LOD0", 3132, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // door_turnstile/turnstile_frame/turnstile_frame_LOD0
            new Part("turnstile_plaque", 264, new V3(0f, 2.2f, 0.25f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // door_turnstile/turnstile_plaque
            new Part("turnstile_plaque", 264, new V3(0f, 2.2f, -0.25f), new Q(0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // door_turnstile/turnstile_plaque (1)
            new Part("turnstile_spinner_LOD0", 1710, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // door_turnstile/turnstile_spinner/turnstile_spinner_LOD0
        }),
        new Template("PuzzleFireworkLauncher", new V3(1f, 1f, 1f), new Part[] {
            new Part("flaregun", 2723, new V3(0f, 0f, 0f), new Q(0.939693f, 0f, 0f, -0.34202f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor, Kind.VertexColor }),   // Pivot/flaregun
            new Part("flaregunbarrel", 1063, new V3(0f, 0.106285f, 0.184479f), new Q(0.939693f, 0f, 0f, -0.34202f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // Pivot/flaregun/flaregunbarrel
            new Part("flareguntimer", 18, new V3(0f, 0f, 0f), new Q(0.939693f, 0f, 0f, -0.34202f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Pivot/flaregun/flaregunbarrel/flareguntimer
        }),
        new Template("PuzzleFireworkLauncher Firework", new V3(1f, 1f, 1f), new Part[] {
            new Part("fireworkslauncherModel", 1910, new V3(0.000009f, -0.000003f, 0.000004f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1.000001f, 1f), new[] { Kind.VertexColor, Kind.VertexColor, Kind.VertexColor }),   // fireworkLauncherModel/fireworkslauncherModel
            new Part("fireworkslauncherModel_barrel", 198, new V3(0.000009f, 0.05f, 0.000004f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1.000001f, 1f), new[] { Kind.VertexColor }),   // fireworkLauncherModel/fireworkslauncherModel_barrel
        }),
        // ---- Vanilla Item (from the Ctrl+F3 dump of 2026-10-15) ----
        new Template("PuzzleVanillaItem Torch", new V3(1f, 1f, 1f), new Part[] {
            new Part("torch", 4287, new V3(0f, 0f, 0f), new Q(-0.499913f, -0.500087f, -0.499913f, 0.500087f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/torch
        }),
        new Template("PuzzleVanillaItem FmRadio", new V3(1f, 1f, 1f), new Part[] {
            new Part("radio_antenna", 200, new V3(-0.074f, 0.23f, -0.05f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/fmRadio/radio_antenna
            new Part("radio_body", 4090, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Plain, Kind.Plain }),   // FmRadioKernal/Meshes/fmRadio/radio_body
            new Part("radio_button_up", 184, new V3(0f, 0.14f, 0.014f), new Q(0f, -0.707107f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/fmRadio/radio_button_up
            new Part("radio_button_up", 184, new V3(0f, 0.09f, 0.014f), new Q(-0.707107f, 0f, 0.707107f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/fmRadio/radio_button_up (1)
            new Part("radio_onoff", 312, new V3(0.08f, 0.145f, 0f), new Q(0f, 0f, 0f, 1f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/fmRadio/radio_onoff
            new Part("radio_tuner", 4, new V3(-0.01f, 0.123f, 0.015f), new Q(0f, 0f, 0f, 1f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/fmRadio/radioTunerParent/radio_tuner - Moving
            new Part("radio_volume", 384, new V3(0.11f, 0f, 0f), new Q(0f, -0.707107f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/fmRadio/radio_volume
            new Part("radio_stationindicators", 24, new V3(0.02f, 0.168f, 0.07f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/lights/radio_stationindicators (1)
            new Part("radio_stationindicators", 24, new V3(0.005f, 0.168f, 0.07f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/lights/radio_stationindicators (2)
            new Part("radio_stationindicators", 24, new V3(-0.01f, 0.168f, 0.07f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/lights/radio_stationindicators (3)
            new Part("radio_stationindicators", 24, new V3(-0.025f, 0.168f, 0.07f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/lights/radio_stationindicators (4)
            new Part("radio_stationindicators", 24, new V3(-0.04f, 0.168f, 0.07f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/lights/radio_stationindicators (5)
            new Part("radio_stationindicators", 24, new V3(-0.055f, 0.168f, 0.07f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/lights/radio_stationindicators (6)
            new Part("radio_stationindicators", 24, new V3(-0.07f, 0.168f, 0.07f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FmRadioKernal/Meshes/lights/radio_stationindicators (7)
        }),
        new Template("PuzzleVanillaItem WalkieTalkie", new V3(1f, 1f, 1f), new Part[] {
            new Part("WalkieTalkie_button", 232, new V3(0.08f, 0.17f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // WalkieTalkieKernal/onWhenNotSending/walkietalkieA-Button (1)
            new Part("WalkieTalkie", 4739, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor, Kind.Plain, Kind.VertexColor, Kind.VertexColor, Kind.VertexColor, Kind.VertexColor, Kind.Plain }),   // WalkieTalkieKernal/WalkieTalkie/WalkieTalkie
        }),
        new Template("PuzzleVanillaItem Binoculars", new V3(1f, 1f, 1f), new Part[] {
            new Part("binoculars", 3794, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BinocularsKernal/binoculars
        }),
        new Template("PuzzleVanillaItem XrayGoggles", new V3(1f, 1f, 1f), new Part[] {
            new Part("ItemFinder", 5516, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BinocularsKernal/ItemFinder
        }),
        new Template("PuzzleVanillaItem Clock", new V3(1f, 1f, 1f), new Part[] {
            new Part("ClockFace", 1468, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Plain }),   // Kernal/clock/ClockFace
            new Part("HourHand", 228, new V3(0f, 0f, 0f), new Q(0f, 0f, -0.470881f, 0.882197f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/clock/HourHand
            new Part("SecondHand", 466, new V3(0f, 0f, 0f), new Q(0f, 0f, 0.866025f, 0.5f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/clock/SecondHand
        }),
        new Template("PuzzleVanillaItem Laser", new V3(1f, 1f, 1f), new Part[] {
            new Part("laserpointer_LOD0", 477, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Plain }),   // LaserKernal/laserpointer/laserpointer_LOD0
        }),
        new Template("PuzzleVanillaItem Megaphone", new V3(1f, 1f, 1f), new Part[] {
            new Part("megaphone_body", 4211, new V3(0f, 0f, 0f), new Q(0f, 0f, 0f, 1f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Plain }),   // Kernal/megaphoneModel/megaphone_body
            new Part("megaphone_speaker", 470, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/megaphoneModel/megaphone_speaker
        }),
        new Template("PuzzleVanillaItem Kettle", new V3(1f, 1f, 1f), new Part[] {
            new Part("kettle", 2404, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor }),   // Kernal/kettle
        }),
        new Template("PuzzleVanillaItem CannonBall", new V3(1f, 1f, 1f), new Part[] {
            new Part("#sphere", 515, new V3(0f, 0f, 0f), new Q(0f, 0f, 0f, 1f), new V3(0.18f, 0.18f, 0.18f), new[] { Kind.Cannonball }),   // Kernal/Sphere
        }),
        new Template("PuzzleVanillaItem PermoSign", new V3(1f, 1f, 1f), new Part[] {
            new Part("PermoSign", 391, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SignKernal/permoSign
        }),
        new Template("PuzzleVanillaItem CueCard", new V3(1f, 1.000001f, 1f), new Part[] {
            new Part("CueCard", 224, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, -0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SignKernal/CueCard
        }),
        new Template("PuzzleVanillaItem SpareSign", new V3(1f, 1f, 1f), new Part[] {
            new Part("whiteboard", 1691, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // SignKernal/sign
        }),
        new Template("PuzzleVanillaItem GourdHolder", new V3(1f, 1f, 1f), new Part[] {
            new Part("GourdCarton", 1748, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.Plain, Kind.VertexColor }),   // Kernal/gourdCarton
        }),
        new Template("PuzzleVanillaItem Belt", new V3(1f, 1f, 1f), new Part[] {
            new Part("belt_hung", 1310, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/holster/belt_hung
            new Part("triangle", 714, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor }),   // Kernal/holster/triangle
        }),
        new Template("PuzzleVanillaItem Backpack", new V3(1f, 1f, 1f), new Part[] {
            new Part("backpack_frame", 988, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.Tinted }),   // Kernal/backpack/backpack_frame
            new Part("backpack_straps_hung", 832, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/backpack/backpack_straps_hung
        }),
        new Template("PuzzleVanillaItem Gps", new V3(1f, 1f, 1f), new Part[] {
            new Part("coordinate-tracker", 2270, new V3(0f, 0f, 0f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // Kernal/coordinate-tracker
        }),
        new Template("PuzzleVanillaItem FoldingMap", new V3(1f, 1f, 1f), new Part[] {
            new Part("FurledMap", 178, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.Plain, Kind.Plain }),   // Kernal/foldingMap/FurledMap
        }),
        new Template("PuzzleVanillaItem Compass", new V3(1f, 1f, 1f), new Part[] {
            new Part("compass_base", 1175, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Plain }),   // Kernal/compass/compass_base
            new Part("compass_needle", 258, new V3(0f, 0f, 0f), new Q(-0.317226f, 0.631956f, 0.631956f, 0.317226f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/compass/needleRotor/needle (1)
        }),
        new Template("PuzzleVanillaItem FlareGun", new V3(1f, 1f, 1f), new Part[] {
            new Part("flaregun", 2723, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor, Kind.VertexColor }),   // FlareGunKernal/flaregun
            new Part("flaregunbarrel", 1063, new V3(0f, -0.073f, 0.2f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor }),   // FlareGunKernal/flaregun/flaregunbarrel
            new Part("flareguntimer", 18, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FlareGunKernal/flaregun/flaregunbarrel/flareguntimer
        }),
        new Template("PuzzleVanillaItem Cowbell", new V3(1f, 1f, 1f), new Part[] {
            new Part("cowbell_large_bell", 1248, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/cowbell/cowbell_large_bell
            new Part("cowbell_large_clapper", 185, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/cowbell/cowbell_large_bell/cowbell_large_clapper
        }),
        new Template("PuzzleVanillaItem Paintbrush", new V3(1f, 1f, 1f), new Part[] {
            new Part("salonbrush", 133, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.Plain, Kind.VertexColor, Kind.BrushPaint }),   // Kernal/salonbrush
        }),
        new Template("PuzzleVanillaItem CowbellMedium", new V3(1f, 1f, 1f), new Part[] {
            new Part("cowbell_medium_bell", 1248, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/cowbell/cowbell_medium_bell
            new Part("cowbell_medium_clapper", 185, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/cowbell/cowbell_medium_bell/cowbell_medium_clapper
        }),
        new Template("PuzzleVanillaItem CowbellSmall", new V3(1f, 1f, 1f), new Part[] {
            new Part("cowbell_small_bell", 1252, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/cowbell/cowbell_small_bell
            new Part("cowbell_small_clapper", 185, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/cowbell/cowbell_small_bell/cowbell_small_clapper
        }),
        new Template("PuzzleVanillaItem Football", new V3(1f, 1f, 1f), new Part[] {
            new Part("footy", 1004, new V3(0f, 0f, 0f), new Q(-0.706983f, 0f, 0f, 0.70723f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FootyKernal/footy
        }),
        new Template("PuzzleHook WallHook", new V3(1f, 1f, 1f), new Part[] {
            new Part("hook", 124, new V3(0f, 0f, -0.098f), new Q(0.5f, 0.5f, 0.5f, 0.5f), new V3(1f, 1f, 1f), new[] { Kind.Plain }),   // WallHookCollider/hook
        }),
        new Template("PuzzleHook PackHanger", new V3(1f, 1f, 1f), new Part[] {
            new Part("BackpackHanger", 733, new V3(0f, -2f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // BackpackHanger (1)
        }),
        new Template("PuzzleSign", new V3(1f, 1f, 1f), new Part[] {
            new Part("board_fineprint", 24, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707106f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // board
        }),
        // Vanilla Items copied from the game's removed secret zone (read from the game's level data; the Corpse is its body in rest pose)
        new Template("PuzzleVanillaItem Laptop", new V3(1f, 1f, 1f), new Part[] {
            new Part("laptop", 242, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Plain }),   // Kernal/laptop
        }),
        new Template("PuzzleVanillaItem NightVisionGoggles", new V3(1f, 1f, 1f), new Part[] {
            new Part("nightvisionGoggles", 1933, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // BinocularsKernal/binoculars
        }),
        new Template("PuzzleVanillaItem Barrel", new V3(1f, 1f, 1f), new Part[] {
            new Part("blue barrel", 1378, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Kernal/barrel
        }),
        new Template("PuzzleVanillaItem Corpse", new V3(1f, 1f, 1f), new Part[] {
            new Part("left_foot_mesh", 660, new V3(-0.0794f, -0.723f, 0.0629f), new Q(0.707107f, 0.707107f, 6e-06f, 6e-06f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseLegs }),   // Kernal/dummy/Armature/foot_Target_bone_L/SH_foot_bone_L/left_foot_mesh
            new Part("right_foot_mesh", 667, new V3(0.0794f, -0.723f, 0.0629f), new Q(-0.707107f, -0.707107f, 3e-06f, 3e-06f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseLegs }),   // Kernal/dummy/Armature/foot_Target_bone_R/SH_foot_bone_R/right_foot_mesh
            new Part("bottom_mesh", 2415, new V3(0f, -0.0511f, 0f), new Q(0f, 0.707107f, 0f, 0.707107f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseLegs }),   // Kernal/dummy/Armature/pelvis_bone/bottom_mesh
            new Part("head_mesh", 1431, new V3(0f, 0.584f, 0f), new Q(0f, 0.707107f, 0f, 0.707107f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseHead, Kind.CorpseEye }),   // Kernal/dummy/Armature/pelvis_bone/chest_bone/head_upright_bone/head_bone/head_mesh
            new Part("nose_mesh", 1396, new V3(0f, 0.584f, 0.2382f), new Q(0f, 0f, 0.707107f, 0.707107f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseHead }),   // Kernal/dummy/Armature/pelvis_bone/chest_bone/head_upright_bone/head_bone/head_mesh/nose_mesh
            new Part("torso_mesh", 2415, new V3(0f, 0.2982f, 0f), new Q(0f, 0.707107f, 0f, 0.707107f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseTorso }),   // Kernal/dummy/Armature/pelvis_bone/chest_bone/torso_mesh
            new Part("left_leg_visualiser", 208, new V3(0f, -0.75f, 0f), new Q(-0.5f, 0.5f, 0.5f, 0.5f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseLegs }),   // Kernal/dummy/left_leg_visualiser
            new Part("right_leg_visualiser", 208, new V3(0f, -0.75f, 0f), new Q(-0.5f, 0.5f, 0.5f, 0.5f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseLegs }),   // Kernal/dummy/right_leg_visualiser
            new Part("left_arm_visualiser", 208, new V3(0f, -0.75f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseTorso }),   // Kernal/deadLimbs/left_arm_visualiser
            new Part("right_arm_visualiser", 208, new V3(0f, -0.75f, 0f), new Q(0f, 0.707107f, 0.707107f, 0f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseTorso }),   // Kernal/deadLimbs/right_arm_visualiser
            new Part("left_hand_mesh", 661, new V3(-0.3501f, 0.0178f, 0f), new Q(-0.499997f, 0.500003f, 0.499998f, 0.500002f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseTorso }),   // Kernal/deadLimbs/left_hand_mesh
            new Part("right_hand_mesh", 672, new V3(0.3502f, 0.0178f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(0.5292f, 0.5292f, 0.5292f), new[] { Kind.CorpseTorso }),   // Kernal/deadLimbs/right_hand_mesh
        }),
        // ---- Keys and the player picker ----
        new Template("PuzzleKeyDispenser", new V3(1f, 1f, 1f), new Part[] {
            new Part("Key_Base", 1739, new V3(0.000003f, 0f, -0.000003f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/keyBigProp/Key_Base
            new Part("Key_Blank", 313, new V3(0.176762f, -0.176773f, 0.000003f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover/Key_BlankSegment
            new Part("Key_Blank_Extra", 24, new V3(0.127308f, -0.127281f, -0.000006f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover/Key_Blank_Extra
            new Part("Key_Blank", 313, new V3(0.226276f, -0.226273f, -0.000002f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover (1)/Key_BlankSegment
            new Part("Key_Blank", 313, new V3(0.275789f, -0.275772f, -0.000008f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover (2)/Key_BlankSegment
            new Part("Key_Blank", 313, new V3(0.325246f, -0.325271f, 0.000009f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover (3)/Key_BlankSegment
            new Part("Key_Blank", 313, new V3(0.37476f, -0.374764f, 0.000004f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover (4)/Key_BlankSegment
            new Part("Key_Blank_Tip", 60, new V3(0.381858f, -0.381836f, -0.000005f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover (4)/Key_BlankSegment/Key_Blank_Tip
            new Part("GourdMonument_tower_booth", 814, new V3(3.2f, -0.499999f, 0f), new Q(0.5f, -0.5f, -0.5f, -0.5f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor }),   // the stone the key is lodged in
        }),
        new Template("PuzzleKeyDispenser Big", new V3(1f, 1f, 1f), new Part[] {
            new Part("placeholderBlackKey", 1740, new V3(0.000003f, 0f, -0.000003f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.KeyTinted }),
            new Part("GourdMonument_tower_booth", 814, new V3(3.2f, -0.499999f, 0f), new Q(0.5f, -0.5f, -0.5f, -0.5f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor }),
        }),
        new Template("PuzzleKeyDispenser Small", new V3(1f, 1f, 1f), new Part[] {
            new Part("Key_Base", 1739, new V3(-0.127276f, 0.127279f, -0.000003f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/keyBigProp/Key_Base
            new Part("Key_Blank", 313, new V3(0.049483f, -0.049494f, 0.000003f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover/Key_BlankSegment
            new Part("Key_Blank_Extra", 24, new V3(0.000029f, -0.000002f, -0.000006f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover/Key_Blank_Extra
            new Part("Key_Blank", 313, new V3(0.098997f, -0.098994f, -0.000002f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover (1)/Key_BlankSegment
            new Part("Key_Blank", 313, new V3(0.148510f, -0.148493f, -0.000008f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover (2)/Key_BlankSegment
            new Part("Key_Blank", 313, new V3(0.197967f, -0.197992f, 0.000009f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover (3)/Key_BlankSegment
            new Part("Key_Blank", 313, new V3(0.247481f, -0.247485f, 0.000004f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover (4)/Key_BlankSegment
            new Part("Key_Blank_Tip", 60, new V3(0.254579f, -0.254557f, -0.000005f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // KeyStoneAnimator/KeyStoneHome/BigKeyProp/Kernal/KeyBlankCover (4)/Key_BlankSegment/Key_Blank_Tip
            new Part("GourdMonument_blacktower_booth", 615, new V3(2.34502f, -0.65f, 0f), new Q(0.5f, -0.5f, -0.5f, -0.5f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // the small stone
        }),
        new Template("PuzzleKeyDispenser Small Big", new V3(1f, 1f, 1f), new Part[] {
            new Part("placeholderBlackKey", 1740, new V3(0.000003f, 0f, -0.000003f), new Q(-0.270598f, 0.653282f, -0.653282f, 0.270598f), new V3(1f, 1f, 1f), new[] { Kind.KeyTinted }),
            new Part("GourdMonument_blacktower_booth", 615, new V3(2.34502f, -0.65f, 0f), new Q(0.5f, -0.5f, -0.5f, -0.5f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // the small stone
        }),
        new Template("PuzzleKeyDispenser Screw", new V3(1f, 1f, 1f), new Part[] {
            new Part("OverflowBuilding_Screw", 1788, new V3(0f, 1.3f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),
            new Part("Key_Base", 1739, new V3(-0.000002f, 0.000002f, -0.000003f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),
            new Part("Key_Blank", 313, new V3(0.000008f, 0.249987f, 0.000003f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),
            new Part("Key_Blank_Extra", 24, new V3(-0.000019f, 0.180022f, -0.000006f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),
            new Part("Key_Blank", 313, new V3(-0.000002f, 0.32f, -0.000002f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),
            new Part("Key_Blank", 313, new V3(-0.000012f, 0.390013f, -0.000008f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),
            new Part("Key_Blank", 313, new V3(0.000018f, 0.459985f, 0.000009f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),
            new Part("Key_Blank", 313, new V3(0.000003f, 0.529994f, 0.000004f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),
            new Part("Key_Blank_Tip", 60, new V3(-0.000016f, 0.540013f, -0.000005f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),
        }),
        new Template("PuzzleKeyDispenser Screw Big", new V3(1f, 1f, 1f), new Part[] {
            new Part("OverflowBuilding_Screw", 1788, new V3(0f, 1.3f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),
            new Part("placeholderBlackKey", 1740, new V3(-0.000002f, 0.000002f, -0.000003f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.KeyTinted }),
        }),
        new Template("PuzzleMine", new V3(1f, 1f, 1f), new Part[] {
            new Part("bomb_stand_static", 906, new V3(0.000011f, -0.25f, -0.000003f), new Q(-0.707107f, 0f, -0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // StaticParts/bomb_stand_static
            new Part("bomb_stand_static_buttonpanel", 344, new V3(0.000011f, -0.25f, -0.000003f), new Q(-0.707107f, 0f, -0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // StaticParts/bomb_stand_static/bomb_stand_static_buttonpanel
            new Part("bomb_egg_half", 496, new V3(0.000011f, 1.349998f, -0.000003f), new Q(-0.5f, -0.5f, -0.5f, 0.5f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AnimatingParts/Pivot/CapsuleBits/Capsule/bomb_egg_half
            new Part("rail_inner", 68, new V3(0.000011f, 1.344002f, -0.000003f), new Q(-0.5f, -0.5f, -0.5f, 0.5f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AnimatingParts/Pivot/CapsuleBits/Capsule/bomb_egg_half/rail_inner
            new Part("bomb_egg_half_lower", 496, new V3(0.000011f, 1.349998f, -0.000003f), new Q(0.5f, 0.5f, -0.5f, 0.5f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AnimatingParts/Pivot/CapsuleBits/Capsule/bomb_egg_half_lower
            new Part("bomb_contents_bouba", 1323, new V3(0.000011f, 1.349998f, -0.000003f), new Q(-0.707107f, 0f, -0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AnimatingParts/Pivot/ContentsSafe/bomb_contents_bouba
        }),
        new Template("PuzzleCounter", new V3(1f, 1f, 1f), new Part[] {
            new Part("PulseFlasher_case", 1018, new V3(-0.00003f, -0f, -0.000013f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // PulseFlasher/PulseFlasher_case
            new Part("PulseFlasher_pole", 1354, new V3(-0.00003f, -0f, -0.000013f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),   // PulseFlasher/PulseFlasher_pole
            new Part("PulseFlasher_barrel", 164, new V3(-0.00003f, -0f, -0.000013f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Barrel/PulseFlasher_barrel
        }),
        new Template("PuzzleKeyCutter", new V3(1f, 1f, 1f), new Part[] {
            new Part("CuttingStation_barrel", 1062, new V3(0.000017f, 0.5f, -0.019983f), new Q(0f, 0f, 0f, 1f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AnimatingParts/BarrelRotater/CuttingStation_barrel (1)
            new Part("CuttingStation_doors", 96, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.Tinted }),   // AnimatingParts/CuttingStation_doors (1)
            new Part("CuttingWheel_axle", 168, new V3(0.010013f, 0.300003f, 0.000005f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AnimatingParts/RaiseLowerer/CuttingWheelAxle (1)
            new Part("CuttingWheel", 448, new V3(0.000018f, 0.300003f, -0.11999f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AnimatingParts/RaiseLowerer/CuttingWheelLateralAdjust/BladeAssembly/CuttingWheel (1)
            new Part("CuttingWheel_guard", 242, new V3(0.000018f, 0.300003f, -0.11999f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // AnimatingParts/RaiseLowerer/CuttingWheelLateralAdjust/BladeAssembly/CuttingWheel_guard
            new Part("Spotlight_Hinge", 300, new V3(-0.149375f, 0.646797f, -0.155885f), new Q(0.313455f, 0.21984f, 0.920769f, -0.07484f), new V3(0.25f, 0.25f, 0.25f), new[] { Kind.VertexColor }),   // AnimatingParts/Lamp_Spotlight/Spotlight_Hinge
            new Part("Spotlight_Lamp", 1314, new V3(-0.149375f, 0.646797f, -0.155885f), new Q(0.313434f, 0.220107f, 0.920705f, -0.074931f), new V3(0.25f, 0.25f, 0.25f), new[] { Kind.VertexColor }),   // AnimatingParts/Lamp_Spotlight/Spotlight_Lamp
            new Part("Sphere", 515, new V3(-0.145059f, 0.632752f, -0.150257f), new Q(0.168647f, 0.806676f, 0.495397f, -0.274615f), new V3(0.0325f, 0.0325f, 0.0325f), new[] { Kind.VertexColor }),   // AnimatingParts/Lamp_Spotlight/Bulb
            new Part("CuttingStation_base", 1306, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.Tinted, Kind.VertexColor }),   // CuttingStation/CuttingStation_base
            new Part("CuttingStation_arrow_top", 276, new V3(0f, 0.800003f, 0f), new Q(0.642788f, 0f, 0f, -0.766045f), new V3(1f, 1f, 1f), new[] { Kind.Tinted }),   // ArrowPivotParent/ArrowPivot - Hole Top/CuttingStation_arrow_top
            new Part("CuttingStation_arrow_bottom", 358, new V3(0f, 0.800003f, 0f), new Q(0f, 0.642788f, 0.766045f, 0f), new V3(1.000001f, 1.000001f, 1f), new[] { Kind.VertexColor }),   // ArrowPivotParent/ArrowPivot - Arrow Bottom/CuttingStation_arrow_bottom
        }),
        new Template("PuzzleKeyGoal", new V3(1f, 1f, 1f), new Part[] {
            new Part("KeyPlinth", 1635, new V3(-0.000001f, -0.599999f, -0.000002f), new Q(-0.707107f, -0f, -0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // keyPlinthX1/KeyPlinth
        }),
        new Template("PuzzleKeyGoal Big", new V3(1f, 1f, 1f), new Part[] {
            new Part("KeyPlinth_black", 1272, new V3(0f, 0f, 0f), new Q(-0.707107f, 0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // keyPlinthX1/KeyPlinth_black
        }),
        new Template("PuzzleKeyGoal Big Wall", new V3(1f, 1f, 1f), new Part[] {
            new Part("Spawn_SecondEnding_Door", 1226, new V3(0.267f, -1.5f, -0.07f), new Q(-0.5f, -0.5f, -0.5f, 0.5f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // Mover/Spawn_SecondEnding_Door (1)
        }),
        new Template("PuzzleRadioStation", new V3(1f, 1f, 1f), new Part[] {
            new Part("FixedRadio_cables", 852, new V3(1.060999f, 0.990007f, -0.124996f), new Q(-0.707107f, -0f, 0f, 0.707107f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FixedRadio/FixedRadio_cables
            new Part("FixedRadio_microphone", 1644, new V3(0.781003f, 0.490006f, -0.104991f), new Q(-0.690346f, -0.153046f, -0.153046f, 0.690346f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.KeyTinted, Kind.VertexColor }),   // FixedRadio/FixedRadio_microphone
            new Part("FixedRadio_microphone_button", 178, new V3(0.709159f, 0.569998f, 0.049078f), new Q(-0.90198f, -0.082828f, -0.199964f, 0.373612f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),   // FixedRadio/FixedRadio_microphone/FixedRadio_microphone_button
            new Part("FixedRadio_speaker", 4563, new V3(0.041004f, 0.490007f, -0.144993f), new Q(-0.704416f, 0.061628f, 0.061628f, 0.704416f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.Tinted, Kind.VertexColor, Kind.VertexColor, Kind.VertexColor, Kind.VertexColor, Kind.VertexColor }),   // FixedRadio/FixedRadio_speaker
        }),
        new Template("PuzzlePlayerPicker", new V3(1f, 1f, 1f), new Part[] {
            new Part("splitflap_case_3slot", 1518, new V3(0f, 0.5f, 0f), new Q(-0.5f, -0.5f, 0.5f, 0.5f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor }),
            new Part("splitflap_flap", 76, new V3(0f, 0.5f, 0f), new Q(-0.000001f, -0.706983f, 0.707231f, 0.000001f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),
            new Part("splitflap_flap", 76, new V3(0f, 0.5f, 0f), new Q(0.000001f, 0.707107f, 0.707107f, 0.000001f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),
            new Part("splitflap_flap", 76, new V3(0f, 0.5f, 0f), new Q(-0.000001f, -0.766045f, 0.642788f, 0.000001f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(-0.000001f, -0.706983f, 0.707231f, 0.000001f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(0.000001f, 0.707107f, 0.707107f, 0.000001f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),
            new Part("splitflap_flap", 76, new V3(0f, 0f, 0f), new Q(-0.000001f, -0.766045f, 0.642788f, 0.000001f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),
            new Part("splitflap_flap", 76, new V3(0f, -0.5f, 0f), new Q(-0.000001f, -0.706983f, 0.707231f, 0.000001f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),
            new Part("splitflap_flap", 76, new V3(0f, -0.5f, 0f), new Q(0.000001f, 0.707107f, 0.707107f, 0.000001f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),
            new Part("splitflap_flap", 76, new V3(0f, -0.5f, 0f), new Q(-0.000001f, -0.766045f, 0.642788f, 0.000001f), new V3(1f, 1f, 1f), new[] { Kind.VertexColor, Kind.VertexColor }),
        }),
    };

    // Every mesh the previews use, with the vertex count of the right copy
    internal static readonly (string name, int vertices)[] Meshes = {
        ("Key_Base", 1739),
        ("Key_Blank", 313),
        ("Key_Blank_Extra", 24),
        ("Key_Blank_Tip", 60),
        ("CuttingStation_barrel", 1062),
        ("CuttingStation_doors", 96),
        ("CuttingWheel_axle", 168),
        ("CuttingWheel", 448),
        ("CuttingWheel_guard", 242),
        ("Sphere", 515),
        ("CuttingStation_base", 1306),
        ("CuttingStation_arrow_top", 276),
        ("CuttingStation_arrow_bottom", 358),
        ("KeyPlinth", 1635),
        ("left_leg_visualiser", 208),
        ("right_leg_visualiser", 208),
        ("left_arm_visualiser", 208),
        ("right_arm_visualiser", 208),
        ("left_hand_mesh", 661),
        ("right_hand_mesh", 672),
        ("laptop", 242),
        ("nightvisionGoggles", 1933),
        ("blue barrel", 1378),
        ("left_foot_mesh", 660),
        ("right_foot_mesh", 667),
        ("bottom_mesh", 2415),
        ("torso_mesh", 2415),
        ("head_mesh", 1431),
        ("nose_mesh", 1396),
        ("BackpackHanger", 733),
        ("BasicPushButton", 247),
        ("BasicPushButtonCase", 706),
        ("BezierCircle.001", 674),
        ("Button-nHold-Button", 247),
        ("Button-nHold-Case-Four", 980),
        ("Button-nHold-Case-Three", 886),
        ("Button-nHold-Case-Two", 800),
        ("ClockFace", 1468),
        ("ConductorLight", 1334),
        ("TrainLightBrake", 292),
        ("TrainLightHead", 422),
        ("TrainLightTail", 295),
        ("LiveSignal_EndingGate", 789),
        ("Cylinder", 216),
        ("DownLight_Hinge", 24),
        ("DownLight_Lamp", 340),
        ("FurledMap", 178),
        ("GourdCarton", 1748),
        ("GourdMonument_flap", 948),
        ("GourdMonument_tower_1slot", 1104),
        ("HourHand", 228),
        ("ItemFinder", 5516),
        ("Lamp_Pendant", 572),
        ("Lamp_Tube", 685),
        ("Lamp_Tube_wallmount", 408),
        ("LightSwitch_Backing", 1208),
        ("LightSwitch_Switch", 274),
        ("LiveSignal", 1187),
        ("MasterSequenceSpeaker", 849),
        ("PegBoard_12slot", 1811),
        ("frame", 312),
        ("amplifier", 2120),
        ("chair_tall", 1044),
        ("headphones_unworn", 1444),
        ("headphonestand", 988),
        ("headphonestand_cord", 1113),
        ("sidetable", 440),
        ("Mic", 3431),
        ("MicStand", 472),
        ("pulley 0.75", 1064),
        ("pulley 1.0", 1064),
        ("pulley 1.3", 1112),
        ("slide", 742),
        ("staticString", 539),
        ("stretchyString", 32),
        ("PegBoard_1slot", 636),
        ("PegBoard_2slot", 767),
        ("PegBoard_3slot", 905),
        ("PegBoard_4slot", 1031),
        ("PegBoard_5slot", 1185),
        ("PegBoard_6slot", 1294),
        ("PegBoard_startmarker", 506),
        ("PermoSign", 391),
        ("PokeButton_Backing", 770),
        ("Pokebutton_Button", 226),
        ("ProgressBar", 68),
        ("SecondHand", 466),
        ("Speaker-wallmounted", 1469),
        ("Spotlight_Hinge", 300),
        ("Spotlight_Lamp", 1314),
        ("TrainLightFlood", 422),
        ("WalkieTalkie", 4739),
        ("WalkieTalkie_button", 232),
        ("backing", 160),
        ("backpack_frame", 988),
        ("backpack_straps_hung", 832),
        ("ball_bottom", 494),
        ("ball_top", 637),
        ("belt_hung", 1310),
        ("binoculars", 3794),
        ("blank.001", 5805),
        ("board_fineprint", 24),
        ("box-base", 1196),
        ("box-lid", 424),
        ("buoy", 730),
        ("chair", 1138),
        ("compass_base", 1175),
        ("compass_needle", 258),
        ("coordinate-tracker", 2270),
        ("counter_button_minus", 135),
        ("counter_button_plus", 135),
        ("counter_casing", 663),
        ("counter_casing_buttonpanel", 460),
        ("counter_dial_ones", 189),
        ("counter_dial_ones", 292),
        ("cowbell_large_bell", 1248),
        ("cowbell_large_clapper", 185),
        ("cowbell_medium_bell", 1248),
        ("cowbell_medium_clapper", 185),
        ("cowbell_small_bell", 1252),
        ("cowbell_small_clapper", 185),
        ("dispenser", 2942),
        ("pitcher_stand", 206),
        ("pitcher_pivot", 409),
        ("pitcher_cannon", 769),
        ("pitcher_coil", 1522),
        ("door_folding_frame", 472),
        ("door_folding_panel", 68),
        ("door_folding_frame_soundproof", 496),
        ("door_folding_panelsoundproof", 360),
        ("egghunt_pegboard", 3825),
        ("flaregun", 2723),
        ("flaregunbarrel", 1063),
        ("flareguntimer", 18),
        ("footy", 1004),
        ("hook", 124),
        ("kettle", 2404),
        ("knob", 357),
        ("lamp_red", 605),
        ("laserpointer_LOD0", 477),
        ("megaphone_body", 4211),
        ("megaphone_speaker", 470),
        ("microphone-wallmount", 805),
        ("microphone-wallmount-Button", 178),
        ("pedestal", 243),
        ("pegtile", 134),
        ("pegtile_round", 180),
        ("pegtile_speaker", 1042),
        ("pillow_alltogether", 2198),
        ("pomodoroholder", 1624),
        ("progressbar_spiral", 3978),
        ("radio_antenna", 200),
        ("radio_body", 4090),
        ("radio_button_up", 184),
        ("radio_onoff", 312),
        ("radio_stationindicators", 24),
        ("radio_tuner", 4),
        ("radio_volume", 384),
        ("salonbrush", 133),
        ("splitflap_case_1slot", 718),
        ("splitflap_case_2slot", 1138),
        ("splitflap_case_3slot", 1518),
        ("splitflap_case_5slot", 2318),
        ("GourdMonument_tower_booth", 814),
        ("GourdMonument_blacktower_booth", 615),
        ("OverflowBuilding_Screw", 1788),
        ("placeholderBlackKey", 1740),
        ("splitflap_flap", 76),
        ("syncswitch_base", 1277),
        ("syncswitch_lever", 136),
        ("telescope_base", 108),
        ("telescope_base_lv", 108),
        ("telescope_scope", 960),
        ("telescope_scope_lv", 951),
        ("telescope_swivel", 228),
        ("telescope_swivel_lv", 228),
        ("torch", 4287),
        ("triangle", 714),
        ("turnstile_bar_LOD0", 801),
        ("turnstile_frame_LOD0", 3132),
        ("turnstile_frame_blindfold", 3132),
        ("turnstile_plaque", 264),
        ("turnstile_spinner_LOD0", 1710),
        ("turnstile_spinner_blindfold", 6517),
        ("validator_face", 689),
        ("validator_face", 762),
        ("vice-arm", 293),
        ("vice-base", 743),
        ("whiteboard", 1691),
    };

    // Objects the game merged into a scene's combined mesh: which submeshes are theirs, and the
    // matrix (3 rows of 4) that moves those points from world space back to the object's own space
    internal static readonly Slice[] Slices = {
        new Slice("ConfettiDispenser", "Combined Mesh (root: scene) 6", 63602, 135, 1, new float[] {
            -0.6038194f, 0f, -0.7971211f, -650.7857396f,
            0.797121f, -0.0003491f, -0.6038194f, -273.0013379f,
            -0.0002782f, -0.9999999f, 0.0002108f, 17.0252975f }),
    };
}
}