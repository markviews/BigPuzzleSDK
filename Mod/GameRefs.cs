using System;
using System.Collections.Generic;

namespace BigPuzzleSDK {

    // ======================================================================================================
    // EVERY REFERENCE TO THE GAME'S OWN CONTENT, IN ONE PLACE.
    //
    // When a Big Walk update moves, renames or reworks something, the fix is almost always a string in
    // this file; nothing else needs editing. What lives here:
    //   * scene paths of the objects the puzzle components copy ("ExactPath..."), and the shorter
    //     fragments used to find them again by search if the exact path has moved ("PreferredPath")
    //   * names of objects, switches, states, materials and shader properties inside those copies
    //   * names of game methods and members the mod hooks or reads by name (see Hooks)
    //   * the game's sound sets
    // What can NOT live here: references to the game's types (PropHome, Prop, PlayerNetworking...) are
    // compile-time; if the game renames one, regenerate the Assembly-CSharp interop and fix the compile
    // errors. Names that are the SDK's own (CopyName, ...) stay with their components.
    //
    // After a game update: start the game once and look at the log for "[Template]" warnings: each one
    // names the template that was not found at its path and, when the search finds it, the new path.
    // ======================================================================================================
    internal static class GameRefs {

        // ---- Box ----
        internal static class Box {
            public const string ExactPath = "LandmarksPlayerCountAny/CoordinatesHolding/PositionerStart/GourdBox/OpenableBox";
            public const string CamoExactPath = "LandmarksPlayerCountAny/MusicalHoliday/PositionerDestination/GourdBox/OpenableBox";
            public const string CamoPreferredPath = "MusicalHoliday";
            public const string TemplateName = "OpenableBox";  // the vanilla object that gets copied
            public const string PreferredPath = "GourdBox";
            public static readonly string[] DisabledChildren = { "BoxOpenSwitch", "BoxGourdHome", "ButtonPanel" };
        }

        // ---- Button ----
        internal static class Button {
            public const string TemplatePath = "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/ObjectsTeaching/Switch/PushButton/BasicPushButton";
            public static readonly string[] LeverPaths = {
                "TrainSystem/TrainNew/TrainCarNew C(10)/CarriageBody/CarriageContentsFront/CustomPushButton - brakes",   // the only one with its sound
                "TrainSystem/TrainNew/TrainCarNew/CarriageBody/CarriageContentsFront/CustomPushButton - brakes",
                "TrainSystem/TrainNew/TrainCarNew B(5)/CarriageBody/CarriageContentsFront/CustomPushButton - brakes" };
            public const string LeverUp = "Carriage_front_dashboard_brakelever_forward";    // shown while let go
            public const string LeverPulled = "Carriage_front_dashboard_brakelever_back";   // shown while held
            // Beside the lever in the same carriage: the dashboard its stand is part of, and the stand's own colliders
            public const string LeverDashboard = "TrainCarriages_revision/Carriage_Front/Carriage_front_dashboard";
            public const string LeverColliders = "Colliders", LeverColliderPrefix = "Collider_Brake";
            public const float LeverHeight = 0.53f;   // of the lever's pivot above the bottom of the stand
        }

        // ---- Confetti ----
        internal static class Confetti {
            public const string ExactPath = "LandmarksPlayerCountAny/TellerWindow/Positioner/RewardConfetti";
            public const string TemplateName = "RewardConfetti";
            public const string PreferredPath = "TellerWindow/Positioner/RewardConfetti";
        }

        // ---- Display ----
        internal static class Display {
            public const string ExactPath = "LandmarksPlayerCount4/Contents/RingRoomChallenge/Positioner/RingRoomChamber/PlayerCountToggledContents/PegtileStuff/MasterSequenceSplitFlap1Slot";
            public const string ExactPath3 = "LandmarksPlayerCount3/Contents/RingRoomChallenge 3 Player/Positioner/RingRoomChamber (3)/PlayerCountToggledContents/PegtileStuff/MasterSequenceSplitFlap1Slot";
            public const string ExactPath2 = "LandmarksPlayerCount2/Contents/RingRoomChallenge 2 Player/Positioner/RingRoomChamber/PlayerCountToggledContents/PegtileStuff/MasterSequenceSplitFlap1Slot";
            public const string TemplateName = "MasterSequenceSplitFlap1Slot";
            // The bigger frames (the 2- and 3-slot ones sit in the 4-player lobby's Silent Gauntlet; the 5-slot one is in every lobby)
            public const string ExactPathTwo = "LandmarksPlayerCount4/Contents/SilentGauntlet 4Player/Positioner/Level0/GauntletChamber00PegBoard/4Player/Peg0/MasterSequenceSplitFlap2Slot";
            public const string ExactPathThree = "LandmarksPlayerCount4/Contents/SilentGauntlet 4Player/Positioner/Level0/GauntletChamber00PegBoard/3Player/Peg0/MasterSequenceSplitFlap3Slot";
            public const string ExactPathFive = "LandmarksPlayerCountAny/TellerWindow/Positioner/MasterSequenceSplitFlap5Slot";
            // The fixed frames (a peg tile stuck into a frame). The first path is tried first, then the others (all are in every lobby)
            public static readonly string[] StaticOnePaths = {
                "LandmarksPlayerCountAny/BlindfoldFishTrap/Positioner/Peg2/MasterSequenceFixed1Slot",
                "LandmarksPlayerCountAny/OpticalTelegraph/Positioner/RemoteStation4/MasterSequenceFixed1Slot",
                "LandmarksPlayerCountAny/PoetAndPontiff/Positioner/PoetBuilding/PontiffHandles Sequence Tiles/Pontiff Handle/MasterSequenceFixed1Slot" };
            public static readonly string[] StaticFourPaths = {
                "LandmarksPlayerCountAny/TileThief/Positioner/Pegtile Stuff/MasterSequenceFixed3Slot" };
            public static readonly string[] StaticFivePaths = {
                "LandmarksPlayerCountAny/Carousel/Positioner/Arriving/MasterSequenceFixed5Slot",
                "LandmarksPlayerCountAny/PoetAndPreist/Positioner/PoetBuilding/MasterSequenceFixed5Slot",
                "LandmarksPlayerCountAny/PoetAndPontiff/Positioner/PoetBuilding/MasterSequenceFixed5Slot" };
        }

        // ---- Door ----
        internal static class Door {
            public const string ExactPath = "LandmarksPlayerCountAny/TellerWindow/Positioner/BasicDoor";
            public const string LogicName = "BasicDoorPeckLogic";
            public const string PreferredPath = "TellerWindow/Positioner/BasicDoor";
            // The soundproof version (a different look: metal frame and panels)
            public const string SoundproofExactPath = "LandmarksPlayerCountAny/SingerAndSelecter/Positioner/SelecterBuilding/Door/BasicDoorSoundproof";
            public const string SoundproofName = "BasicDoorSoundproof";
            public const string SoundproofPreferredPath = "SelecterBuilding/Door/BasicDoorSoundproof";
            public static readonly string[] LeafColliders = { "leftCollider", "rightCollider" };
        }

        // ---- Glass ----
        internal static class Glass {
            public const string WireMaterialName = "SoundproofWire";
            public const string OneWayMaterialName = "Mirror_OneWay_Black";   // the Observation Room's window
        }

        // ---- GourdPlinth ----
        internal static class GourdPlinth {
            public const string ExactPath = "LandmarksNonChallenge/OverflowMonument/Positioner/GourdPlinth X13/Monuments/pivot/GourdPlinth X1";
            public const string TemplatePrefix = "GourdPlinth X";
            // The game's towers with several slots (the active tower mesh is the one that matches)
            public const string FourPath = "LandmarksNonChallenge/IntroPavilion/Positioner/GourdMonument X4";
            public const string FivePath = "LandmarksNonChallenge/Lookouts/Lookout_YellowZigzag/RoofStuff/GourdPlinth X5";
            public const string SixPath = "LandmarksPlayerCount4/Contents/BlackTower/Positioner/GourdPlinth X6";
            public const string SixPathTwo = "LandmarksPlayerCount2/Contents/BlackTower PlayerCount2/Positioner/GourdPlinth X6";   // the black tower of a 2 player lobby
            public const string PinName = "GourdPin";
            public const string ButtonedStateName = "flapIsButtonedSystem";
            public const string OpenStateName = "flapIsOpenSystem";
            public static readonly string[] RemovedComponents = { "PeckEffectGourdMap", "PropHomeSetter" };
        }

        // ---- GourdVice ----
        internal static class GourdVice {
            public const string ExactPath = "LandmarksPlayerCountAny/TellerWindow/Positioner/GourdVice";
            public const string VictorySwitchName = "GourdViceVictorySwitch"; // identifies a vanilla vice
            public const string PreferredPath = "TellerWindow";
            public const string PinnedSwitchName = "GourdViceOnGourdPinned";  // closes the vice on a gourd
            public const string LaunchSwitchName = "GourdViceLaunchSwitch";   // fires when the vice has opened
            public static readonly string[] RemovedComponents = { "PeckEffectGourdMap", "PeckEffectSavableHome" };
        }

        // ---- Gourd ----
        internal static class Gourd {
            // The game's stock of spare gourds in its secret zone: always there, whatever puzzles have been won. Every gourd the mod needs is a copy of one
            public const string SparePath = "LandmarksNonChallenge/SecretZone/Positioner/SpareGourds/";
        }

        // ---- Item ----
        internal static class Item {
            public const string BellName = "cowbell_large_bell";
            public const string SwitchName = "CowbellSwitchSystem";
            // A backpack's body with the holder in it (Item Socket). The first one is never in play, so nobody can have carried it off
            public static readonly string[] SocketPaths = {
                "LandmarksNonChallenge/SecretZone/Positioner/PropShelf1/BackpackProp/Kernal",
                "LandmarksNonChallenge/PackPavillions/CrevasseBackpackPavilion/BackpackPavilion/PackHanger/PackHanger home/BackpackProp/Kernal",
                "LandmarksNonChallenge/PackPavillions/ForestBackpackPavilion/BackpackPavilion/PackHanger/PackHanger home/BackpackProp/Kernal" };
            public static readonly string[] RemovedParts = { "CowbellAudio" };
            public static readonly string[] HiddenModels = { "cowbell_large_clapper", "cowbell_medium_bell", "cowbell_small_bell" };
            public static readonly string[] SoundSets = {
        "sfx_prop_peg",   // Peg
        "sfx_prop_cowbell_large",   // Cowbell
        "sfx_prop_buoy",   // Buoy
        "sfx_prop_footy",   // Football
        "sfx_prop_cannonball",   // Cannonball
        "sfx_prop_torch",   // Torch
        "sfx_prop_foldingChair",   // FoldingChair
        "sfx_prop_walkieTalkie",   // WalkieTalkie
        "sfx_prop_binocular",   // Binoculars
        "sfx_prop_kettle",   // Kettle
        "sfx_prop_nightvisionGoggles",   // NightVisionGoggles
        "sfx_prop_laserPointer",   // LaserPointer
        "sfx_prop_clock",   // Clock
        "sfx_prop_pomodoro",   // Pomodoro
        "sfx_prop_sign",   // Sign
        "sfx_prop_flaregun",   // FlareGun
        "sfx_prop_blindfold",   // Blindfold
        "sfx_prop_megaphone",   // Megaphone
        "sfx_prop_salonBrush",   // SalonBrush
        "sfx_prop_laptop",   // Laptop
        "sfx_prop_foldingMap",   // FoldingMap
        "sfx_prop_coordinatesTracker",   // CoordinatesTracker
        "sfx_prop_gourdholder",   // GourdHolder
        "sfx_prop_gourd_cradle",   // GourdCradle
        "sfx_prop_key",   // Key
        "sfx_prop_permo_sign",   // PermoSign
    };
        }

        // ---- Light ----
        internal static class Light {
            public const string LensColorProperty = "_TintMask0";   // what the game's own coloured lamps set

            // Where each type's vanilla template sits (see Templates in Plugin.cs). Only TableRed has been
            // confirmed from the game so far; the others fall back to a search (with a warning showing the
            // real path) if the exact one is empty or wrong.

            public static string TemplateName(PuzzleLightType kind) {
                switch (kind) {
                    case PuzzleLightType.Pendant: return "Light_PendantLamp";
                    case PuzzleLightType.Spotlight_Black: return "Light_Spotlight";
                    case PuzzleLightType.Spotlight_Red: return "Light_DownLight";
                    case PuzzleLightType.Tube: return "Light_Tube";
                    case PuzzleLightType.Circle: return "TrainLightFlood";
                    case PuzzleLightType.Ring: return "Light_Fluoro_Ring";
                    case PuzzleLightType.Conductor: return "ConductorLight";
                    case PuzzleLightType.TrainBrake: return "TrainLightBrake_L";
                    case PuzzleLightType.TrainHead: return "TrainLightHead_R";
                    case PuzzleLightType.TrainTail: return "TrainLightTail_L";
                    case PuzzleLightType.LiveSpecial: return "LiveSignal";
                    default: return "Light_Table_Red";
                }
            }

            public static string ExactPath(PuzzleLightType kind) {
                switch (kind) {
                    case PuzzleLightType.TableRed: return "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/ObjectsTeaching/Switch/PushButton/Light_Table_Red";
                    case PuzzleLightType.Pendant: return "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/ObjectsTeaching/Switch/LightSwitch/Light_PendantLamp";
                    case PuzzleLightType.Spotlight_Black: return "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/ObjectsTeaching/Light_Spotlight (6)";
                    case PuzzleLightType.Conductor: return "LandmarksPlayerCount4/Contents/ConductorConcert/Positioner/Room_Upper/BasicConductorPanel7/ConductorLight0";
                    case PuzzleLightType.TrainBrake: return "TrainSystem/TrainNew/TrainCarNew (4)/CarriageBody/CarriageContentsCaboose/TrainLightBrake_L";
                    case PuzzleLightType.TrainHead: return "TrainSystem/TrainNew/TrainCarNew C(10)/CarriageBody/CarriageContentsFront/TrainLightHead_R";
                    case PuzzleLightType.TrainTail: return "TrainSystem/TrainNew/TrainCarNew (4)/CarriageBody/CarriageContentsCaboose/TrainLightTail_L";
                    case PuzzleLightType.LiveSpecial: return LiveSignal.ExactPath;
                    default: return null;   // path not known yet: search
                }
            }

            // Other places a type's template sits when the first is not loaded (other player counts)
            public static string[] ExtraPaths(PuzzleLightType kind) {
                if (kind == PuzzleLightType.Conductor) return new[] {
                "LandmarksPlayerCount3/Contents/PointersParadise/Positioner/BasicConductorPanel6/ConductorLight",
                "LandmarksPlayerCount2/Contents/ConductorConcert 2 Player/Positioner/Room_Upper/BasicConductorPanel7/ConductorLight1" };
                return new string[0];
            }

            public static string PreferredPath(PuzzleLightType kind) {
                switch (kind) {
                    case PuzzleLightType.Pendant: return "ObjectsTeaching/Switch/LightSwitch/Light_PendantLamp";
                    case PuzzleLightType.Spotlight_Black: return "ObjectsTeaching/Light_Spotlight (6)";
                    case PuzzleLightType.Spotlight_Red: return "Hub Lighting/GameObject (1)/Light_DownLight (3)";
                    case PuzzleLightType.Tube: return "Lookout_RedCone/lighting and door/Roof/Light_Tube";
                    case PuzzleLightType.Circle: return "CarriageContentsFront/TrainLightFlood";
                    case PuzzleLightType.Ring: return "DoofChamber/Positioner/Lights/RingLight/Light_Fluoro_Ring";
                    case PuzzleLightType.Conductor: return "BasicConductorPanel7/ConductorLight0";
                    case PuzzleLightType.TrainBrake: return "CarriageContentsCaboose/TrainLightBrake_L";
                    case PuzzleLightType.TrainHead: return "CarriageContentsFront/TrainLightHead_R";
                    case PuzzleLightType.TrainTail: return "CarriageContentsCaboose/TrainLightTail_L";
                    case PuzzleLightType.LiveSpecial: return LiveSignal.PreferredPath;
                    default: return "ObjectsTeaching/Switch/PushButton/Light_Table_Red";
                }
            }
        }

        // ---- LiveSignal ----
        internal static class LiveSignal {
            public const string ExactPath = "LandmarksPlayerCountAny/TellerWindow/Positioner/LiveSignal";
            public const string LogicName = "LiveSignalPeckLogic";
            public const string PreferredPath = "TellerWindow/Positioner/LiveSignal";
        }

        // ---- PegBoard ----
        internal static class PegBoard {
            public const string ExactPath = "LandmarksPlayerCountAny/TellerWindow/Positioner/PegBoard5Slot";   // not confirmed yet: the search warning shows the real one
            public const string TemplateName = "PegBoard5Slot";
            public const string PreferredPath = "TellerWindow/Positioner/PegBoard5Slot";
            // The "Slots 12 Hoister" option: the secret zone's whole hoist (tower, sliding board, knob and wiring)
            public const string HoisterExactPath = "LandmarksNonChallenge/SecretZone/Positioner/HoistGroupAndLogic";
            public const string HoisterTemplateName = "HoistGroupAndLogic";
            public const string HoisterPreferredPath = "SecretZone/Positioner/HoistGroupAndLogic";
        }

        // ---- PegTile ----
        internal static class PegTile {
            public const string ExactPath = "LandmarksPlayerCountAny/BlindfoldFishTrap/Positioner/Rack/PegTileRack_SetA/Pegtiles/PegTileProp1";
            public const string TemplateName = "PegTileProp1";
            public const string PreferredPath = "PegTileRack_SetA/Pegtiles/PegTileProp1";
        }

        // ---- Pillow ----
        internal static class Pillow {
            public const string ExactPath = "LandmarksPlayerCount4/Contents/TallButtonChallenge/Positioner/GourdValet/gourdValetPillowModel";
            public const string TemplateName = "gourdValetPillowModel";
            public const string PreferredPath = "GourdValet/gourdValetPillowModel";
            public const string Dust = "ApparitionPuff", Sound = "sfx_skipAid_gourd_valet_appear_cue";   // when a gourd appears on it
        }

        // ---- Mine ----
        internal static class Mine {
            public const string ExactPath = "LandmarksPlayerCountAny/MemoryBombs/Positioner/Mines/Mine";
            public const string TemplateName = "Mine";   // the vanilla object that gets copied
            public const string PreferredPath = "MemoryBombs/Positioner/Mines/";
            // The game's own poke button (the SDK's PuzzlePokeButton child takes its place) and the relays that drive it
            public static readonly string[] DisabledChildren = { "BasicPokeButton", "ArmedRelays" };
        }

        // ---- PokeButton ----
        internal static class PokeButton {
            public const string ExactPath = "LandmarksPlayerCount4/Contents/TallButtonChallenge/Positioner/PlayerCountAdjustment/BasicPokeButton";
            public const string ExactPath3 = "LandmarksPlayerCount3/Contents/TallButtonChallenge 3Player/Positioner/PlayerCountAdjustment/BasicPokeButton";
            public const string ExactPath2 = "LandmarksPlayerCount2/Contents/TallButtonChallenge 2Player/Positioner/PlayerCountAdjustment/BasicPokeButton";
            public const string TemplatePrefix = "BasicPokeButton";
            public const string LogicName = "PokeButtonPeckLogic";
            public const string PreferredPath = "TallButtonChallenge/Positioner/PlayerCountAdjustment/";
        }

        // ---- ProgressBar ----
        internal static class ProgressBar {
            public const string ExactPath = "LandmarksPlayerCount4/Contents/CenturionSong/CenturionConents/Positioner - signal room/CenturionRoom/BasicProgressBar";
            public const string ExactPath3 = "LandmarksPlayerCount3/Contents/CenturionSong 3Player/CenturionConents/Positioner - input room/CenturionRoom/BasicProgressBar";
            public const string ExactPath2 = "LandmarksPlayerCount2/Contents/CenturionSong 2Player/CenturionConents/Positioner - signal room/CenturionRoom/BasicProgressBar -outside";
            public const string SpiralPath = "LandmarksPlayerCountAny/MemoryBombs/Positioner/BasicProgressBar_spiral";
            public const string PreferredPath = "CenturionSong"; // the vanilla bar to copy, if it is loaded
        }

        // ---- Players (PuzzleSDK.players) ----
        internal static class Players {
            // A player's head slot (where the blindfold goes) is the one of their prop holders whose object name has one of these
            // in it (lower case). If a Big Walk update renames it, PuzzlePlayer.hat stops finding the blindfold.
            public static readonly string[] HatHomeNames = { "blindfold", "hat", "head" };
        }

        // ---- Seat ----
        internal static class Seat {
            // The same chair model in two places: the credits theatre (every lobby size), and the 4-player cabin
            public static readonly string[] Paths = {
            "LandmarksNonChallenge/CreditsTheatre/Positioner/Chair_Midcentury",
            "LandmarksPlayerCount4/Contents/CabinFeverLong/Positioner/CabinFeverHouse/Chair_Midcentury",
        };
        }

        // ---- SimPressSwitch ----
        internal static class SimPressSwitch {
            public const string ExactPath = "LandmarksPlayerCount4/Contents/SmallSimPressChallenge/Positioner/SimPressSwitch";
            public const string ExactPath3 = "LandmarksPlayerCount3/Contents/MediumSimPressChallenge 3Player/Positioner/MediumSimPressStation - 0/SimPressSwitch";
            public const string ExactPath2 = "LandmarksPlayerCount2/Contents/MediumSimPressChallenge 2Player/Positioner/MediumSimPressStation - 1/SimPressSwitch";
            public const string PreferredPath = "SmallSimPressChallenge/Positioner/SimPressSwitch";
        }

        // ---- StartSwitch ----
        internal static class StartSwitch {
            public const string ExactPath = "LandmarksPlayerCountAny/TellerWindow/Positioner/BasicKnob - primary";
            public const string PreferredPath = "TellerWindow/Positioner/BasicKnob - primary";
        }

        // ---- Switch ----
        internal static class Switch {
            public const string ExactPath = "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/ObjectsTeaching/Switch/LightSwitch/BasicLightSwitch";
            public const string TemplateName = "BasicLightSwitch";
            public const string PreferredPath = "ObjectsTeaching/Switch/LightSwitch/BasicLightSwitch";
            public static readonly string[] TrainPaths = {
                "TrainSystem/TrainNew/TrainCarNew C(10)/CarriageBody/CarriageContentsFront/BasicLightSwitch - headlight",
                "TrainSystem/TrainNew/TrainCarNew/CarriageBody/CarriageContentsFront/BasicLightSwitch - headlight",
                "TrainSystem/TrainNew/TrainCarNew B(5)/CarriageBody/CarriageContentsFront/BasicLightSwitch - headlight" };
            public const string TrainRocker = "Carriage_front_dashboard_switch_light_State0";
        }

        // ---- SyncPrototype ----
        internal static class SyncPrototype {
            public const string ButtonPath = "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/ObjectsTeaching/Switch/PushButton/BasicPushButton";
        }

        // ---- Telescope ----
        internal static class Telescope {
            public const string ExactPath = "LandmarksPlayerCountAny/InvisibleInkChallenge/Positioner/FixedTelescope";
            public const string NormalPath = "LandmarksPlayerCountAny/OpticalTelegraph/Positioner/CentralArea/FixedTelescope";
            public const string PreferredPath = "InvisibleInkChallenge";
        }

        // ---- Timer ----
        internal static class Timer {
            public const string ExactPath = "LandmarksPlayerCount4/Contents/CabinFever/Positioner/CabinFeverHouse/TimerObject";
            public const string ExactPath3 = "LandmarksPlayerCount3/Contents/CabinFeverLong 3Player/Positioner/CabinFeverHouse/TimerObject";
            public const string ExactPath2 = "LandmarksPlayerCount2/Contents/CabinFever 2Player/Positioner/CabinFeverHouse/TimerObject";
            public const string PreferredPath = "CabinFever"; // the vanilla timer to copy, if it is loaded
        }

        // ---- Validator ----
        internal static class Validator {
            public const string ExactPath = "LandmarksPlayerCountAny/TellerWindow/Positioner/PegTileValidatorWithScreenAndButton/BasicStandaloneValidatorScreen";
            public const string ScreenName = "BasicStandaloneValidatorScreen";
            public const string PreferredPath = "TellerWindow/Positioner/PegTileValidatorWithScreenAndButton/BasicStandaloneValidatorScreen";
        }

        // ---- The component -> template table (PuzzleVanillaCopy) ----
        // Each component's template: exact paths (any lobby size), first one found wins
        internal static class Copies {
            public static readonly Dictionary<string, string[]> TemplatePaths = new Dictionary<string, string[]> {
                ["PuzzleVanillaItem Blindfold"] = new[] {
                    "LandmarksPlayerCountAny/BlindfoldCatwalk/Positioner/BlindfoldProp",
                    "LandmarksPlayerCountAny/BlindfoldFishTrap/Positioner/BlindfoldProp" },
                ["PuzzleSilentZone"] = new[] {
                    "LandmarksPlayerCount4/Contents/SilentGauntlet 4Player/Positioner/Level7/SpeechlessField",
                    "LandmarksPlayerCount3/Contents/SilentGauntlet 3Player/Positioner/Level7/SpeechlessField",
                    "LandmarksPlayerCount2/Contents/SilentGauntlet 2Player/Positioner/Level7/SpeechlessField",
                    "LandmarksPlayerCount2/Contents/EndingGate 2Player/GatePositioner/SecondGate/SpeechlessField",
                    "LandmarksNonChallenge/SecretZone/Positioner/Speechless/SpeechlessField" },
                ["PuzzleSign"] = new[] {
                    "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/ObjectsTeaching/Fineprint_Poses" },
                ["PuzzleHook WallHook"] = new[] {
                    "LandmarksPlayerCountAny/CoordinatesHolding/PositionerStart/WallhookWithPermoSign/WallHook",
                    "LandmarksPlayerCountAny/CoordinatesSimPress/Positioner/WallhookWithPermoSign/WallHook",
                    "TrainSystem/TrainStop - South Valley Beach/WallHook",
                    "TrainSystem/TrainStop - Green Diffuser/WallHook",
                    "TrainSystem/TrainStop - Sports Valley/WallHook" },
                ["PuzzleHook PackHanger"] = new[] {
                    "LandmarksNonChallenge/PackPavillions/VerekerBackpackPavillion /PackPavilion Holster/PackHanger",
                    "LandmarksNonChallenge/PackPavillions/UndergroundBackpackPavilion/PackPavilion Holster/PackHanger",
                    "LandmarksNonChallenge/PackPavillions/ForestBackpackPavilion/BackpackPavilion/PackHanger" },
                ["PuzzleVanillaItem FoldingChair"] = new[] {
                    "LandmarksPlayerCount4/Contents/ConductorConcert/Positioner/Room_Outside/foldingChair",
                    "LandmarksNonChallenge/SpeakerStage/Positioner/foldingChair" },
                ["PuzzleVanillaItem Torch"] = new[] {
                    "TunnelSystem/TunnelOutlet - Red/TorchParent/TorchProp",
                    "LandmarksNonChallenge/Lookouts/Lookout_RedCone/TorchProp",
                    "TunnelSystem/TunnelOutlet - Green/TorchParent/TorchProp" },
                ["PuzzleVanillaItem FmRadio"] = new[] {
                    "LandmarksNonChallenge/MusicGarden/Sports Valley - Greensteps/BroadcastStation/FmRadioProp",
                    "LandmarksNonChallenge/MusicGarden/SouthPeakArea - Abbey/BroadcastStation/FmRadioProp",
                    "LandmarksPlayerCountAny/MusicalHoliday/PositionerMusicGarden/BroadcastStation/FmRadioProp" },
                ["PuzzleVanillaItem WalkieTalkie"] = new[] {
                    "LandmarksNonChallenge/WalkieTalkieHolders/WalkieTalkieHolder - OceanTreasure2 (Blue)/WalkyTalkyHolder/WalkieTalkieHolder_base/WalkieTalkieProp",
                    "LandmarksNonChallenge/WalkieTalkieHolders/WalkieTalkieHolder - Red Cone Hill (Yellow)/WalkyTalkyHolder/WalkieTalkieHolder_base/WalkieTalkieProp",
                    "LandmarksNonChallenge/WalkieTalkieHolders/WalkieTalkieHolder - Red Cone Valley (Blue) (1)/WalkyTalkyHolder/WalkieTalkieHolder_base/WalkieTalkieProp" },
                ["PuzzleVanillaItem Binoculars"] = new[] {
                    "LandmarksNonChallenge/Lookouts/Lookout_RedCone/RoofStuff/BinocularsProp",
                    "LandmarksNonChallenge/PeakMarker/Positioner/BinocularsProp",
                    "LandmarksNonChallenge/Lookouts/Lookout_BlueTube/RoofStuff/BinocularsProp" },
                ["PuzzleVanillaItem XrayGoggles"] = new[] {
                    "LandmarksNonChallenge/Lookouts/Lookout_BlueTube/XrayGogglesProp",
                    "LandmarksNonChallenge/Lookouts/Lookout_YellowZigzag/XrayGogglesProp",
                    "LandmarksNonChallenge/Lookouts/Lookout_GreenHourglass/XrayGogglesProp" },
                ["PuzzleVanillaItem Clock"] = new[] {
                    "TrainSystem/TrainStop - South Valley Beach/WallHook/WallHookHome/ClockProp",
                    "TrainSystem/TrainStop - Green Diffuser/WallHook/WallHookHome/ClockProp",
                    "TrainSystem/TrainStop - Sports Valley/WallHook/WallHookHome/ClockProp" },
                ["PuzzleVanillaItem Laser"] = new[] {
                    "LandmarksNonChallenge/Lookouts/Lookout_RedCone/RoofStuff/LaserProp",
                    "LandmarksNonChallenge/MapRoom/Positioner/MapRoom_entrance/PropBench/LaserProp",
                    "LandmarksNonChallenge/Lookouts/Lookout_GreenHourglass/RoofStuff/LaserProp" },
                ["PuzzleVanillaItem Megaphone"] = new[] {
                    "LandmarksNonChallenge/MegaphoneHolders/PositionerPyramid/MegaphoneHolder_pyramid/MegaphoneProp",
                    "LandmarksNonChallenge/MegaphoneHolders/PositionerRamp/MegaphoneHolder_ramp/MegaphoneProp",
                    "LandmarksNonChallenge/MegaphoneHolders/PositionerSpiral/MegaphoneHolder_spiral/MegaphoneProp" },
                ["PuzzleVanillaItem Kettle"] = new[] {
                    "LandmarksPlayerCountAny/ScoutBombs/Positioner/Tokens/pivot/KettleProp",
                    "LandmarksPlayerCount4/Contents/SilentGauntlet 4Player/Positioner/Level4/GauntletChamberVolleyBall/KettleProp" },
                ["PuzzleVanillaItem CannonBall"] = new[] {
                    "LandmarksPlayerCountAny/CannonBallCarry/PositionerBase/BaseHome/cannonballProp" },
                ["PuzzleVanillaItem PermoSign"] = new[] {
                    "LandmarksPlayerCountAny/CoordinatesSimPress/Positioner/WallhookWithPermoSign/WallHook/WallHookHome/PermoSignProp",
                    "LandmarksPlayerCountAny/CoordinatesHolding/PositionerStart/WallhookWithPermoSign/WallHook/WallHookHome/PermoSignProp" },
                ["PuzzleVanillaItem CueCard"] = new[] {
                    "LandmarksNonChallenge/SecretZone/Positioner/Signs/CueCard",
                    "LandmarksPlayerCount4/Contents/SecondGoodbye/Positioner/GoodbyePrinter/CueCard (1)",
                    "LandmarksPlayerCount2/Contents/SecondGoodbye PlayerCount2/Positioner/GoodbyePrinter/CueCard (3)" },
                ["PuzzleVanillaItem SpareSign"] = new[] {
                    "LandmarksPlayerCountAny/CoordinatesSimPress/Positioner/SpareSignProp" },
                ["PuzzleVanillaItem GourdHolder"] = new[] {
                    "LandmarksNonChallenge/CartonPlaza/Positioner/GourdCartonProp" },
                ["PuzzleVanillaItem Belt"] = new[] {
                    "LandmarksNonChallenge/PackPavillions/UndergroundBackpackPavilion/PackPavilion Holster/PackHanger/PackHanger home/HolsterProp",
                    "LandmarksNonChallenge/PackPavillions/HighlandsBackpackPavillion/PackPavilion Holster/HolsterProp",
                    "LandmarksNonChallenge/PackPavillions/OverlookBackpackPavilion/PackPavilion Holster/PackHanger/PackHanger home/HolsterProp" },
                ["PuzzleVanillaItem Backpack"] = new[] {
                    "LandmarksNonChallenge/PackPavillions/CrevasseBackpackPavilion/BackpackPavilion/PackHanger/PackHanger home/BackpackProp",
                    "LandmarksNonChallenge/PackPavillions/ForestBackpackPavilion/BackpackPavilion/PackHanger/PackHanger home/BackpackProp",
                    "LandmarksNonChallenge/PackPavillions/MonkeyCreekBackpackPavillion/BackpackPavilion/PackHanger/PackHanger home/BackpackProp" },
                ["PuzzleVanillaItem Gps"] = new[] {
                    "LandmarksPlayerCountAny/CoordinatesSimPress/Positioner/CoordinateTrackerProp" },
                ["PuzzleVanillaItem FoldingMap"] = new[] {
                    "LandmarksNonChallenge/MapRoom/Positioner/MapRoom_entrance/PropBench/FoldingMapProp" },
                ["PuzzleVanillaItem Compass"] = new[] {
                    "LandmarksNonChallenge/MapRoom/Positioner/MapRoom_entrance/PropBench/CompassProp" },
                ["PuzzleVanillaItem FlareGun"] = new[] {
                    "LandmarksNonChallenge/DiffuserBuilding/Positioner/FlareGunProp",
                    "LandmarksNonChallenge/Diffuser_Peak/Positioner/FlareGunPropGreen",
                    "LandmarksNonChallenge/Diffuser_Spawn/Position/FlareGunPropYellow" },
                ["PuzzleVanillaItem Cowbell"] = new[] {
                    "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/ObjectsTeaching/PickUp/bellshelf/CowBellLargeProp" },
                ["PuzzleVanillaItem Paintbrush"] = new[] {
                    "LandmarksNonChallenge/Salon_Secret/Positioner/SalonBuilding/SalonBrushProp (1)",
                    "LandmarksNonChallenge/Salon/Positioner/SalonBuilding/SalonBrushProp (1)" },
                ["PuzzleVanillaItem CowbellMedium"] = new[] {
                    "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/ObjectsTeaching/PickUp/bellshelf/CowBellMediumProp" },
                ["PuzzleVanillaItem CowbellSmall"] = new[] {
                    "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/ObjectsTeaching/PickUp/bellshelf/CowBellSmallProp" },
                ["PuzzleVanillaItem Football"] = new[] {
                    "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/FootyProp" },
                ["PuzzleVanillaItem Laptop"] = new[] {
                    "LandmarksNonChallenge/SecretZone/Positioner/PropShelf2/LaptopProp" },
                ["PuzzleVanillaItem NightVisionGoggles"] = new[] {
                    "LandmarksNonChallenge/SecretZone/Positioner/PropShelf1/NightVisionGogglesProp" },
                ["PuzzleVanillaItem Barrel"] = new[] {
                    "LandmarksNonChallenge/SecretZone/Positioner/Barrels/Barrel" },
                ["PuzzleVanillaItem Corpse"] = new[] {
                    "LandmarksNonChallenge/SecretZone/Positioner/Corpse" },
                ["PuzzleCounter"] = new[] { "LandmarksPlayerCountAny/PerspectiveCounting/Positioner/Pulsers/PulseFlasher (7)" },
                ["PuzzleCountInput"] = new[] { "LandmarksPlayerCountAny/PerspectiveCounting/Positioner/InputPlatform/countingpivot/CountingMachine" },
                ["PuzzleCountValidator"] = new[] { "LandmarksPlayerCountAny/PerspectiveCounting/Positioner/InputPlatform/validatorpivot/CountingValidatorDisplay" },
                ["PuzzleIntercom"] = new[] {
                    "LandmarksPlayerCount4/Contents/RingRoomChallenge/Positioner/RingRoomChamber/PlayerCountToggledContents/FixedRadio(sending)",
                    "LandmarksPlayerCount3/Contents/RingRoomChallenge 3 Player/Positioner/RingRoomChamber (3)/PlayerCountToggledContents/FixedRadio(sending)",
                    "LandmarksPlayerCount2/Contents/RingRoomChallenge 2 Player/Positioner/RingRoomChamber/PlayerCountToggledContents/FixedRadio(sending)" },
                ["PuzzleIntercomSpeaker"] = new[] { "LandmarksPlayerCountAny/SingerAndSelecter/Positioner/Intercoms/Intercom(listening) (2)" },
                ["PuzzleListeningChair"] = new[] { "LandmarksNonChallenge/SecretZone/Positioner/Listening/ListeningChair" },
                ["PuzzlePaintSwatch"] = new[] { "LandmarksNonChallenge/Salon_Secret/Positioner/RewardSwatches/SalonSwatch", "LandmarksNonChallenge/SecretZone/Positioner/RewardSwatches/SalonSwatch" },
                ["PuzzlePaintable"] = new[] { "LandmarksNonChallenge/SecretZone/Positioner/RewardSwatches/SalonSwatch", "LandmarksNonChallenge/Salon_Secret/Positioner/RewardSwatches/SalonSwatch" },
                ["PuzzleRadioStation"] = new[] { "LandmarksNonChallenge/PeakMarker/Positioner/FixedRadio" },
                ["PuzzleDirectionalMic"] = new[] { "LandmarksNonChallenge/SecretZone/Positioner/Listening/DirectionalMic" },
                ["PuzzleSoundPeg"] = new[] { "LandmarksPlayerCountAny/SingerAndSelecter/Positioner/SelecterBuilding/PegTileSetSpeaker/PegTileProp Speaker" },
                ["PuzzleSoundPegAnswer"] = new[] { "LandmarksPlayerCountAny/SingerAndSelecter/Positioner/SelecterBuilding/MasterSequenceSpeaker5/MasterSequenceSpeaker" },
                ["PuzzleNoItemsGate"] = new[] { "LandmarksPlayerCountAny/PoetAndPreist/Positioner/PoetBuilding/BasicTurnstile OneWay - Priest" },
                ["PuzzleKeyDispenser"] = new[] { "LandmarksNonChallenge/Lookouts/Lookout_RedCone/RoofStuff/BigKeyInStone" },
                ["PuzzleKeyDispenser Small"] = new[] { "LandmarksPlayerCount3/Contents/BlackTower PlayerCount3/Positioner/BigKeyInStoneEnding" },
                ["PuzzleKeyDispenser Screw"] = new[] { "LandmarksNonChallenge/OverflowMonument/Positioner/BigKeyInScrew" },
                ["PuzzleKeyCutter"] = new[] { "LandmarksNonChallenge/CuttingTrails/CuttingTrailRedTower/CuttingTrailStation" },
                ["PuzzleKeyGoal"] = new[] { "TunnelSystem/TunnelOutlet - Yellow/BigKeyPlinth Tunnels" },
                ["PuzzleKeyGoal Big"] = new[] { "LandmarksPlayerCount4/Contents/EndingGate/GatePositioner/FirstGate/BigKeyPlinth Ending/keyPlinthX1" },
                ["PuzzleKeyGoal Big Wall"] = new[] { "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/AnimatingParts/Mover" },
                ["PuzzleNoItemsGate TwoWay"] = new[] { "LandmarksPlayerCountAny/PoetAndPreist/Positioner/PoetBuilding/BasicTurnstile (1)" },
                ["PuzzleNoItemsGate BlindMask"] = new[] { "LandmarksPlayerCountAny/BlindfoldCatwalk/Positioner/BlindfoldTurnstile" },
                ["PuzzleTimerSpawner"] = new[] {
                    "LandmarksPlayerCount4/Contents/Obby/Positioner/ObbyBuilding/5/PomodoroDispenser",
                    "LandmarksPlayerCount3/Contents/Obby 3Player/Positioner/ObbyBuilding/5/PomodoroDispenser",
                    "LandmarksPlayerCount2/Contents/Obby 2Player/Positioner/ObbyBuilding/5/PomodoroDispenser" },
                ["PuzzleTimerSpawner Cannon"] = new[] { "LandmarksNonChallenge/SecretZone/Positioner/BasicCannon/PomodoroDispenser" },
                ["PuzzleTimerGoal"] = new[] {
                    "LandmarksPlayerCount4/Contents/Obby/Positioner/ObbyBuilding/5/BasicReceptical",
                    "LandmarksPlayerCount3/Contents/Obby 3Player/Positioner/ObbyBuilding/5/BasicReceptical",
                    "LandmarksPlayerCount2/Contents/Obby 2Player/Positioner/ObbyBuilding/5/BasicReceptical" },
                ["PuzzleVanillaItem GourdParcel"] = new[] { "LandmarksPlayerCountAny/KickUpPits/Positioner/Outer/level0/GourdParcelFull/GourdParcel" },
                ["PuzzleGourdParcelGoal"] = new[] { "LandmarksPlayerCountAny/KickUpPits/Positioner/ParcelOpener/ParcelOpener" },
                ["PuzzleFireworkLauncher"] = new[] { "LandmarksPlayerCountAny/FlareRun/Positioner Rocket/FixedFlare" },
                ["PuzzleFireworkLauncher Firework"] = new[] {
                    "LandmarksNonChallenge/Lookouts/Lookout_RedCone/RoofStuff/FireworkLauncher",
                    "LandmarksNonChallenge/Lookouts/Lookout_YellowZigzag/RoofStuff/FireworkLauncher",
                    "LandmarksNonChallenge/Lookouts/Lookout_GreenHourglass/RoofStuff/FireworkLauncher",
                    "LandmarksNonChallenge/Lookouts/Lookout_BlueTube/RoofStuff/FireworkLauncher",
                    "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/Hub/FireworkLauncher",
                    "LandmarksNonChallenge/SouthPeak/Positioner/Fireworks/FireworkLauncher",
                    "LandmarksNonChallenge/PeakMarker/Positioner/Fireworks/FireworkLauncher",
                    "LandmarksNonChallenge/FireworksPlatform_Intro/Positioner/FireworkLauncher (1)",
                    "LandmarksNonChallenge/SecretZone/Positioner/FireworkLauncher" },
                ["PuzzleItem"] = new[] { "LandmarksNonChallenge/SpawnCourtyardandHubPlatform/Positioner/TeachingArea/Positioner/ObjectsTeaching/PickUp/bellshelf/CowBellLargeProp" },
                ["PuzzleCirclePeg"] = new[] { "LandmarksPlayerCountAny/EggHunt/Positioner/Eggs/PegTileHook_Round_red/PegSlot/PegSlotHome/PegTileRoundProp" },
                ["PuzzleCirclePegBoard"] = new[] { "LandmarksPlayerCountAny/EggHunt/Positioner/Building/PegBoard_EggHunt" },
                ["PuzzleBuoyLight"] = new[] {
                    "LandmarksNonChallenge/LooseBuoyPedestals/buoypedestal_Full_Orange",
                    "LandmarksNonChallenge/LooseBuoyPedestals/Anywhere/buoypedestal_Full_Orange",
                    "LandmarksNonChallenge/LooseBuoyPedestals/Intro/buoypedestalFull" },
                ["PuzzleBuoyLight Red"] = new[] {
                    "LandmarksPlayerCountAny/CannonBallCarry/buoypedestal_Full_Red",
                    "LandmarksNonChallenge/LooseBuoyPedestals/buoypedestal_Full_Red",
                    "LandmarksNonChallenge/LooseBuoyPedestals/Anywhere/buoypedestal_Full_Red" },
                ["PuzzleSkipBoard"] = new[] {
                    "LandmarksNonChallenge/SecretZone/Positioner/Pegtiles/SkipAid",   // never used by players
                    "LandmarksPlayerCountAny/ScoutBombs/Positioner/SkipAid",
                    "LandmarksPlayerCountAny/Fielding/Positioner/SkipAid" },
                ["PuzzlePegCase"] = new[] {
                    "LandmarksNonChallenge/SecretZone/Positioner/PegTileCaseGroup/PegTileCase",   // never used by players
                    "LandmarksPlayerCount4/Contents/TrapRoom/positioner/PegTileCase",
                    "LandmarksPlayerCount3/Contents/TrapRoom 3Player/positioner/PegTileCase",
                    "LandmarksPlayerCount2/Contents/TrapRoom 2Player/positioner/PegTileCase" },
                ["PuzzleMirror"] = new[] {
                    "LandmarksNonChallenge/SecretZone/Positioner/Salon/FixedMirrorSalon",
                    "LandmarksNonChallenge/Salon/Positioner/SalonBuilding/FixedMirrorSalon",
                    "LandmarksNonChallenge/Salon_Secret/Positioner/SalonBuilding/FixedMirrorSalon" },
                ["PuzzleRadioDock"] = new[] { "LandmarksNonChallenge/SpeakerStage/Positioner" },
                ["PuzzleCueCardPrinter"] = new[] { "LandmarksPlayerCount2/Contents/SecondGoodbye PlayerCount2/Positioner/GoodbyePrinter", "LandmarksPlayerCount3/Contents/SecondGoodbye PlayerCount3/Positioner/GoodbyePrinter", "LandmarksPlayerCount4/Contents/SecondGoodbye/Positioner/GoodbyePrinter" },
                ["PuzzleButtonNHold"] = new[] {
                    "LandmarksPlayerCount4/Contents/BlackTower/Positioner/NHoldFullSet/NHoldSet4/Pivot/ButtonNHoldFour",
                    // 3 and 2 players: the same button inside NHoldFullSet (the full set holds every size's group)
                    "LandmarksPlayerCount3/Contents/BlackTower PlayerCount3/Positioner/NHoldFullSet/NHoldSet4/Pivot/ButtonNHoldFour",
                    "LandmarksPlayerCount3/Contents/BlackTower PlayerCount3/Positioner/NHoldFullSet/NHoldSet2/Pivot/ButtonNHoldTwo",
                    "LandmarksPlayerCount2/Contents/BlackTower PlayerCount2/Positioner/NHoldFullSet/NHoldSet4/Pivot/ButtonNHoldFour",
                    "LandmarksPlayerCount2/Contents/BlackTower PlayerCount2/Positioner/NHoldFullSet/NHoldSet2/Pivot/ButtonNHoldTwo" },
            };
        }

        // ---- The game's EOS lobby (LobbyData.cs) ----
        // The lobby the game creates for a world, and the room code a player joins by. The SDK adds its
        // own attributes to it so a joining player can read them before connecting.
        internal static class Lobby {
            public const string ManagerType = "EOSPrivateLobbyManager";        // creates, joins and updates the lobby
            public const string UpdateAttribute = "UpdateAttribute";           // manager: adds one text attribute to a lobby change (parameters: update, attributeKey, attributeValue)
            public const string ConvertToLobbyInfo = "ConvertToLobbyInfo";     // manager: turns a found/joined lobby into the game's LobbyInfo
            public const string DetailsExtensionsType = "LobbyDetailsExtensions";
            public const string TryGetStringAttribute = "TryGetStringAttribute"; // static: reads one text attribute of a found lobby
        }

        // ---- The password screen (JoinPopup.cs) ----
        // The popup over it copies the screen's own Cancel button, and pressing it calls the screen's Cancel().
        // The type is PasswordMenu (compile-time); MainMenu/PasswordMenu/CancelButton is where the button sits.
        internal static class PasswordPopup {
            public const string CancelButtonName = "CancelButton";   // child of the PasswordMenu object
        }

        // ---- The Host Game screen (CreatorMenu.cs) ----
        // Paths under MainMenuManager.hostMenuSelect (the HostMenu_Select object). The creator menu adds a copy of the
        // START A NEW GAME card to its list. Its pages are a copy of the whole screen, shown in its place.
        internal static class HostMenu {
            public const string List = "Right";                   // the column of cards: START A NEW GAME, then the saved games
            public const string NewGameCard = "Right/NewGameCard"; // the card that is copied for every creator menu entry
            public const string NewGameButton = "NewGameButton";   // inside a card: the button with its label
            public const string OldNewGameButton = "NewGameButton_old";   // inside a card: an unused button, removed from the copies
            public const string Title = "TopLeft/Title";           // HOST GAME
            public const string BottomLeft = "BottomLeft";         // the join code and the back button
            public const string BackButton = "BottomLeft/LobbyButton_Underline (back button)";
        }

        // ---- Game methods and members the mod hooks or reads by name ----
        // (Harmony patches and reflection. If one is renamed, the log says "could not hook <name>".)
        internal static class Hooks {
            public const string OnSetHeld = "OnSetHeld";                       // PlayerNetworking: a player's held item changed
            public const string SetLobbyVisionActive = "SetLobbyVisionActive"; // LobbyVisionToggler
            public const string ApplyVolume = "ApplyVolume";                   // SettingsWardrobe: master volume
            public const string ApplyVolumeSfx = "ApplyVolumeSfx";             // SettingsWardrobe: effects volume
            public const string DoPeck = "DoPeck";                             // TrackedPeckState: a state changed
            public const string IsSafeToPlace = "IsSafeToPlace";               // PropHome: can this item go here
            public const string MatchesConditions = "MatchesConditions";       // CastableOutcome: is this action offered
            public const string ServerSetPinned = "ServerSetPinned";           // Prop: the host puts an item in a holder
            public const string PredictivelyPlaceInHome = "PredictivelyPlaceInHome"; // Prop: a player's own prediction of that
            public const string LocallySetPinned = "LocallySetPinned";         // Prop: every PC puts it there
            public const string ServerEmptyAllPockets = "ServerEmptyAllPockets"; // Corpse: its player is back, so it lets go of what is left (host)
            public const string WriteCurrentSaveData = "WriteCurrentSaveData"; // SaveManager: the game saved
            public const string DeleteSave = "Delete";                         // SaveManager: a save was deleted
            public const string MusicPlay = "Play";                            // MusicPlayer: plays a clip
        }
    }

} // namespace BigPuzzleSDK