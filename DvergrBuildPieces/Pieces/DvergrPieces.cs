using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The Dvergr wood pieces - the game's wood beams, poles, walls, roof crosses, floors, stairs, ladder, door, gate and
	/// shutter drawn in the planks of the Dvergr's wood floor, and the game's Dvergr spiral staircase in its worn wood,
	/// like the Dvergr towns' corner stair, built with the hammer from Yggdrasil wood in place of wood at a black forge -
	/// and the game's Dvergr props built as they are (see DvergrProps)
	/// </summary>
	/// <remarks>
	/// What's placed is the game's own wood piece, marked in its ZDO with SkinKey, and dressed in the floor's planks and
	/// Yggdrasil wood cost as it loads (see DvergrSkin). So without the mod, or while it's off, it's a wood piece again,
	/// and nothing in the world needs the mod to load. The hammer offers a copy of each piece already dressed, which is
	/// never placed itself - it shows in the build menu and as the placement ghost, and is swapped for the game's piece as
	/// it's placed (see Placing and Placed). The copies aren't in ZNetScene, so no ZDO can hold one
	/// </remarks>
	internal static class DvergrPieces
	{
		/// <summary>
		/// A Dvergr piece - the game's piece it's drawn over, the name of its copy on the hammer, the name the build menu
		/// and the piece show (null for a game prop that keeps the game's), the group it's listed with on the hammer,
		/// whether it's a single board (see IconReskin), whether it's a game Dvergr piece that shows its worn look's wood when new (see
		/// DvergrSkin.Weather), which hand of spiral staircase base it is when it's one (see SpiralBase), +1 for the left
		/// and -1 for the right, or 0, whether its icon is drawn as the mirror image of a prop's drawn icon (see
		/// DvergrProps.DrawIcon), which way it faces when it's a curved wall or beam (see CurvedWall) or 0, whether it's a curved beam (see CurvedBeam), the curve a curved wall or beam
		/// follows (see CurveLayout), which side of the curve it keeps when it's a curved floor (see CurvedFloor) or 0,
		/// whether a curved floor's planks are turned to run across the other way, whether it's a curved wall, beam or
		/// floor in the game's wood rather than the Dvergr's (see Plugin.CurvedWoodPieces), the skin its ZDO is marked with (see
		/// SkinKey), whether it's left off the hammer and kept only for those already built, what makes it a game prop
		/// built as it is (see DvergrProps), the copy once built and the hash of the game's piece once found
		/// </summary>
		internal class Kind
		{
			public string Source;
			public string PrefabName;
			public string DisplayName;
			public string Group;
			public bool OneBoard;
			public bool Weathered;
			public int SpiralBase;
			public bool MirroredIcon;
			public int CurveSide;
			public bool Beam;
			public CurveLayout Arc = CurveLayout.Arc90;
			public int FloorSide;
			public bool FloorTurned;
			public bool Wood;
			public int Skin = DvergrFloorSkin;
			public bool OffHammer;
			public DvergrProps.Prop Prop;
			public GameObject Prefab;
			public int SourceHash;
		}

		/// <summary>
		/// The pieces, in the order the hammer lists them (see AddToHammer)
		/// </summary>
		private static readonly Kind[] kinds = new Kind[]
		{
			new Kind { Source = "wood_beam_1", PrefabName = "DvergrWoodBeam1", DisplayName = "Dvergr Wood Beam 1 m", Group = "beam", OneBoard = true },
			new Kind { Source = "wood_beam", PrefabName = "DvergrWoodBeam", DisplayName = "Dvergr Wood Beam 2 m", Group = "beam", OneBoard = true },
			new Kind { Source = "wood_beam_26", PrefabName = "DvergrWoodBeam26", DisplayName = "Dvergr Wood Beam 26°", Group = "beam", OneBoard = true },
			new Kind { Source = "wood_beam_45", PrefabName = "DvergrWoodBeam45", DisplayName = "Dvergr Wood Beam 45°", Group = "beam", OneBoard = true },
			new Kind { Source = "wood_beam_67", PrefabName = "DvergrWoodBeam67", DisplayName = "Dvergr Wood Beam 67°", Group = "beam", OneBoard = true },
			new Kind { Source = "wood_beam_1", PrefabName = "DvergrWoodBeamCurved2", DisplayName = "Dvergr Wood Beam Curved 2 m", Group = "beam", CurveSide = 1, Beam = true, Arc = CurveLayout.Arc45, Skin = 64 },
			new Kind { Source = "wood_beam", PrefabName = "DvergrWoodBeamCurved", DisplayName = "Dvergr Wood Beam Curved 4 m", Group = "beam", CurveSide = 1, Beam = true, Skin = 60 },
			new Kind { Source = "wood_beam_1", PrefabName = "CurvedWoodBeam2", DisplayName = "Wood Beam Curved 2 m", Group = "beam", CurveSide = 1, Beam = true, Arc = CurveLayout.Arc45, Wood = true, Skin = 66 },
			new Kind { Source = "wood_beam", PrefabName = "CurvedWoodBeam", DisplayName = "Wood Beam Curved 4 m", Group = "beam", CurveSide = 1, Beam = true, Wood = true, Skin = 62 },
			new Kind { Source = "wood_pole", PrefabName = "DvergrWoodPole", DisplayName = "Dvergr Wood Pole 1 m", Group = "pole", OneBoard = true },
			new Kind { Source = "wood_pole2", PrefabName = "DvergrWoodPole2", DisplayName = "Dvergr Wood Pole 2 m", Group = "pole", OneBoard = true },
			new Kind { Source = "wood_wall_quarter", PrefabName = "DvergrWoodWall1x1", DisplayName = "Dvergr Wood Wall 1x1", Group = "wall" },
			new Kind { Source = "wood_wall_half", PrefabName = "DvergrWoodWallHalf", DisplayName = "Dvergr Wood Wall Half", Group = "wall" },
			new Kind { Source = "woodwall", PrefabName = "DvergrWoodWall", DisplayName = "Dvergr Wood Wall", Group = "wall" },
			new Kind { Source = "wood_wall_roof_a", PrefabName = "DvergrWoodWall26", DisplayName = "Dvergr Wood Wall 26°", Group = "wall" },
			new Kind { Source = "wood_wall_roof_45", PrefabName = "DvergrWoodWall45", DisplayName = "Dvergr Wood Wall 45°", Group = "wall" },
			new Kind { Source = "wood_wall_roof_67_a", PrefabName = "DvergrWoodWall67", DisplayName = "Dvergr Wood Wall 67°", Group = "wall" },
			new Kind { Source = "wood_wall_roof_upsidedown", PrefabName = "DvergrWoodWall26Inverted", DisplayName = "Dvergr Wood Wall 26° (Inverted)", Group = "wall" },
			new Kind { Source = "wood_wall_roof_45_upsidedown", PrefabName = "DvergrWoodWall45Inverted", DisplayName = "Dvergr Wood Wall 45° (Inverted)", Group = "wall" },
			new Kind { Source = "wood_wall_roof_67_upsidedown", PrefabName = "DvergrWoodWall67Inverted", DisplayName = "Dvergr Wood Wall 67° (Inverted)", Group = "wall" },
			new Kind { Source = "woodwall", PrefabName = "DvergrWoodWallCurvedInside", DisplayName = "Dvergr Wood Wall Curved (Smooth Inside)", Group = "wall", CurveSide = 1, Skin = 10 },
			new Kind { Source = "woodwall", PrefabName = "DvergrWoodWallCurvedOutside", DisplayName = "Dvergr Wood Wall Curved (Smooth Outside)", Group = "wall", CurveSide = -1, Skin = 12 },
			new Kind { Source = "wood_wall_half", PrefabName = "DvergrWoodWallHalfCurvedInside", DisplayName = "Dvergr Wood Wall Half Curved (Smooth Inside)", Group = "wall", CurveSide = 1, Skin = 14 },
			new Kind { Source = "wood_wall_half", PrefabName = "DvergrWoodWallHalfCurvedOutside", DisplayName = "Dvergr Wood Wall Half Curved (Smooth Outside)", Group = "wall", CurveSide = -1, Skin = 16 },
			new Kind { Source = "wood_wall_quarter", PrefabName = "DvergrWoodWallQuarterCurvedInside", DisplayName = "Dvergr Wood Wall Quarter Curved (Smooth Inside)", Group = "wall", CurveSide = 1, Arc = CurveLayout.Arc45, Skin = 50 },
			new Kind { Source = "wood_wall_quarter", PrefabName = "DvergrWoodWallQuarterCurvedOutside", DisplayName = "Dvergr Wood Wall Quarter Curved (Smooth Outside)", Group = "wall", CurveSide = -1, Arc = CurveLayout.Arc45, Skin = 52 },
			new Kind { Source = "woodwall", PrefabName = "CurvedWoodWallInside", DisplayName = "Wood Wall Curved (Smooth Inside)", Group = "wall", CurveSide = 1, Wood = true, Skin = 30 },
			new Kind { Source = "woodwall", PrefabName = "CurvedWoodWallOutside", DisplayName = "Wood Wall Curved (Smooth Outside)", Group = "wall", CurveSide = -1, Wood = true, Skin = 32 },
			new Kind { Source = "wood_wall_half", PrefabName = "CurvedWoodWallHalfInside", DisplayName = "Wood Wall Half Curved (Smooth Inside)", Group = "wall", CurveSide = 1, Wood = true, Skin = 34 },
			new Kind { Source = "wood_wall_half", PrefabName = "CurvedWoodWallHalfOutside", DisplayName = "Wood Wall Half Curved (Smooth Outside)", Group = "wall", CurveSide = -1, Wood = true, Skin = 36 },
			new Kind { Source = "wood_wall_quarter", PrefabName = "CurvedWoodWallQuarterInside", DisplayName = "Wood Wall Quarter Curved (Smooth Inside)", Group = "wall", CurveSide = 1, Arc = CurveLayout.Arc45, Wood = true, Skin = 54 },
			new Kind { Source = "wood_wall_quarter", PrefabName = "CurvedWoodWallQuarterOutside", DisplayName = "Wood Wall Quarter Curved (Smooth Outside)", Group = "wall", CurveSide = -1, Arc = CurveLayout.Arc45, Wood = true, Skin = 56 },
			new Kind { Source = "wood_wall_roof_top", PrefabName = "DvergrWoodRoofCross26", DisplayName = "Dvergr Wood Roof Cross 26°", Group = "roofcross" },
			new Kind { Source = "wood_wall_roof_top_45", PrefabName = "DvergrWoodRoofCross45", DisplayName = "Dvergr Wood Roof Cross 45°", Group = "roofcross" },
			new Kind { Source = "wood_wall_roof_top_67", PrefabName = "DvergrWoodRoofCross67", DisplayName = "Dvergr Wood Roof Cross 67°", Group = "roofcross" },
			new Kind { Source = "wood_floor_1x1", PrefabName = "DvergrWoodFloor1x1", DisplayName = "Dvergr Wood Floor 1x1", Group = "floor" },
			new Kind { Source = "wood_floor", PrefabName = "DvergrWoodFloor2x2", DisplayName = "Dvergr Wood Floor 2x2", Group = "floor" },
			new Kind { Source = FloorPrefab, PrefabName = "DvergrWoodFloor2x2Prop", DisplayName = "Dvergr Wood Floor 2x2", Group = "floor", OffHammer = true, Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 2), Category = Piece.PieceCategory.BuildingWorkbench, PlankIconFrom = "wood_floor" } },
			new Kind { Source = "wood_floor", PrefabName = "DvergrWoodFloor2x2Convex", DisplayName = "Dvergr Wood Floor 2x2 (Convex)", Group = "floor", FloorSide = 1, Skin = 20 },
			new Kind { Source = "wood_floor", PrefabName = "DvergrWoodFloor2x2Concave", DisplayName = "Dvergr Wood Floor 2x2 (Concave)", Group = "floor", FloorSide = -1, Skin = 22 },
			new Kind { Source = "wood_floor", PrefabName = "DvergrWoodFloor2x2ConvexTurned", DisplayName = "Dvergr Wood Floor 2x2 (Convex, Turned Grain)", Group = "floor", FloorSide = 1, FloorTurned = true, Skin = 24 },
			new Kind { Source = "wood_floor", PrefabName = "DvergrWoodFloor2x2ConcaveTurned", DisplayName = "Dvergr Wood Floor 2x2 (Concave, Turned Grain)", Group = "floor", FloorSide = -1, FloorTurned = true, Skin = 26 },
			new Kind { Source = "wood_floor", PrefabName = "CurvedWoodFloor2x2Convex", DisplayName = "Wood Floor 2x2 (Convex)", Group = "floor", FloorSide = 1, Wood = true, Skin = 40 },
			new Kind { Source = "wood_floor", PrefabName = "CurvedWoodFloor2x2Concave", DisplayName = "Wood Floor 2x2 (Concave)", Group = "floor", FloorSide = -1, Wood = true, Skin = 42 },
			new Kind { Source = "wood_floor", PrefabName = "CurvedWoodFloor2x2ConvexTurned", DisplayName = "Wood Floor 2x2 (Convex, Turned Grain)", Group = "floor", FloorSide = 1, FloorTurned = true, Wood = true, Skin = 44 },
			new Kind { Source = "wood_floor", PrefabName = "CurvedWoodFloor2x2ConcaveTurned", DisplayName = "Wood Floor 2x2 (Concave, Turned Grain)", Group = "floor", FloorSide = -1, FloorTurned = true, Wood = true, Skin = 46 },
			new Kind { Source = "wood_stair", PrefabName = "DvergrWoodStairsPlanked", DisplayName = "Dvergr Wood Stairs", Group = "stairs", OffHammer = true },
			new Kind { Source = "dvergrprops_wood_stair", PrefabName = "DvergrWoodStairs", DisplayName = "Dvergr Wood Stairs", Group = "stairs", Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 2), Category = Piece.PieceCategory.BuildingWorkbench, PlankIconFrom = "wood_stair" } },
			new Kind { Source = "piece_dvergr_spiralstair", PrefabName = "DvergrWoodSpiralStairsLeftWeathered", DisplayName = "Dvergr Wood Spiral Staircase Left", Group = "spiral", Weathered = true, OffHammer = true },
			new Kind { Source = "dvergrtown_stair_corner_wood_left", PrefabName = "DvergrWoodSpiralStairsLeft", DisplayName = "Dvergr Wood Spiral Staircase Left", Group = "spiral", Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 5, "Copper", 2), Category = Piece.PieceCategory.BuildingWorkbench, SnapsFrom = "piece_dvergr_spiralstair", DescriptionFrom = "piece_dvergr_spiralstair_right", KeepsDetail = true } },
			new Kind { Source = "piece_dvergr_spiralstair_right", PrefabName = "DvergrWoodSpiralStairsRight", DisplayName = "Dvergr Wood Spiral Staircase Right", Group = "spiral", Weathered = true, MirroredIcon = true },
			new Kind { Source = "piece_dvergr_spiralstair", PrefabName = "DvergrWoodSpiralStairsBaseLeft", DisplayName = "Dvergr Wood Spiral Staircase Base Left", Group = "spiral", Weathered = true, SpiralBase = 1, Skin = 70 },
			new Kind { Source = "piece_dvergr_spiralstair_right", PrefabName = "DvergrWoodSpiralStairsBaseRight", DisplayName = "Dvergr Wood Spiral Staircase Base Right", Group = "spiral", Weathered = true, SpiralBase = -1, MirroredIcon = true, Skin = 72 },
			new Kind { Source = "wood_stepladder", PrefabName = "DvergrWoodLadder", DisplayName = "Dvergr Wood Ladder", Group = "ladder" },
			new Kind { Source = "wood_door", PrefabName = "DvergrWoodDoor", DisplayName = "Dvergr Wood Door", Group = "door" },
			new Kind { Source = "wood_gate", PrefabName = "DvergrWoodGate", DisplayName = "Dvergr Wood Gate", Group = "gate" },
			new Kind { Source = "wood_window", PrefabName = "DvergrWoodShutter", DisplayName = "Dvergr Wood Shutter", Group = "shutter" },
			new Kind { Source = "piece_dvergr_wood_wall", PrefabName = "DvergrWall", Group = TanGroup, Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 5), Category = Piece.PieceCategory.BuildingWorkbench } },
			new Kind { Source = "dvergrprops_wood_wall", PrefabName = "DvergrWoodWall4x4", DisplayName = "Dvergr Wood Wall 4x4", Group = TanGroup, Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 10), Category = Piece.PieceCategory.BuildingWorkbench } },
			new Kind { Source = "piece_dvergr_pole", PrefabName = "DvergrPole", Group = TanGroup, Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 1), Category = Piece.PieceCategory.BuildingWorkbench } },
			new Kind { Source = "dvergrprops_wood_pole", PrefabName = "DvergrWoodPoleLarge", DisplayName = "Dvergr Wood Pole (Large)", Group = TanGroup, Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 2), Category = Piece.PieceCategory.BuildingWorkbench } },
			new Kind { Source = "dvergrprops_wood_beam", PrefabName = "DvergrWoodBeamLarge", DisplayName = "Dvergr Wood Beam (Large)", Group = TanGroup, Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 4), Category = Piece.PieceCategory.BuildingWorkbench } },
			new Kind { Source = "dvergrprops_bed", PrefabName = "DvergrBed", DisplayName = "Dvergr Bed", Group = "furniture", Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 8, "ScaleHide", 2, "IronNails", 5) } },
			new Kind { Source = "dvergrprops_chair", PrefabName = "DvergrChair", DisplayName = "Dvergr Chair", Group = "furniture", Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 4) } },
			new Kind { Source = "dvergrprops_stool", PrefabName = "DvergrStool", DisplayName = "Dvergr Stool", Group = "furniture", Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 2) } },
			new Kind { Source = "dvergrprops_table", PrefabName = "DvergrTable", DisplayName = "Dvergr Table", Group = "furniture", Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 6, "IronNails", 10) } },
			new Kind { Source = "dvergrprops_shelf", PrefabName = "DvergrShelf", DisplayName = "Dvergr Shelf", Group = "furniture", Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 4, "IronNails", 5) } },
			new Kind { Source = "dvergrprops_barrel", PrefabName = "DvergrBarrel", DisplayName = "Dvergr Barrel", Group = "furniture", Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 20, "Bronze", 5, "Resin", 10), Station = DvergrProps.Workbench } },
			new Kind { Source = "dvergrprops_banner", PrefabName = "DvergrBanner", DisplayName = "Dvergr Banner", Group = "furniture", Prop = new DvergrProps.Prop { Cost = Pay("JuteBlue", 6, "FineWood", 2), Station = DvergrProps.Workbench } },
			new Kind { Source = "dvergrprops_curtain", PrefabName = "DvergrCurtain", DisplayName = "Dvergr Curtain", Group = "furniture", Prop = new DvergrProps.Prop { Cost = Pay("JuteBlue", 6, "FineWood", 2), Station = DvergrProps.Workbench } },
			new Kind { Source = "dverger_demister", PrefabName = "DvergrDemister", DisplayName = "Dvergr Demister", Group = "furniture", Prop = new DvergrProps.Prop { Cost = Pay("Iron", 1, "Wisp", 1) } },
			new Kind { Source = "dverger_demister_large", PrefabName = "DvergrDemisterLarge", DisplayName = "Dvergr Demister Large", Group = "furniture", Prop = new DvergrProps.Prop { Cost = Pay("Iron", 1, "Wisp", 2) } },
			new Kind { Source = "dvergrprops_crate", PrefabName = "DvergrCrate", DisplayName = "Dvergr Crate", Group = "chest", Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 4), ChestWidth = 3, ChestHeight = 2 } },
			new Kind { Source = "TreasureChest_dvergrtower", PrefabName = "DvergrChest", DisplayName = "Dvergr Chest", Group = "chest", Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 10, "Copper", 2), DrawnIcon = true, ChestSizeFrom = "piece_chest", PlaceEffectFrom = "piece_chest" } },
			new Kind { Source = "TreasureChest_dvergrtown", PrefabName = "DvergrChestLarge", DisplayName = "Large Dvergr Chest", Group = "chest", Prop = new DvergrProps.Prop { Cost = Pay("YggdrasilWood", 10, "Copper", 6), DrawnIcon = true, ChestSizeFrom = "piece_chest_blackmetal", PlaceEffectFrom = "piece_chest_blackmetal" } }
		};

		/// <summary>
		/// The group of the Dvergr towns' pieces in their bright wood, listed together after the last of the Dvergr wood
		/// pieces on the hammer, and the game's own pieces in that wood, moved to follow them
		/// </summary>
		internal const string TanGroup = "tan";
		private static readonly string[] TanGamePieces = { "piece_dvergr_stake_wall", "piece_dvergr_sharpstakes" };

		/// <summary>
		/// The game's piece the Dvergr wood pieces follow on the hammer, the crystal wall, and the piece they go just before
		/// when it's missing, the hexagonal gate
		/// </summary>
		private const string DvergrWoodAfter = "crystal_wall_1x1";
		private const string DvergrWoodBefore = "piece_hexagonal_door";

		/// <summary>
		/// The game's Dvergr pieces moved to just before another of the game's pieces while the tan group is on the hammer,
		/// each with the piece it goes before
		/// </summary>
		private static readonly string[][] GamePiecesBefore =
		{
			new[] { "piece_dvergr_metal_wall_2x2", "piece_dvergr_lantern" }
		};

		/// <summary>
		/// The game's pieces moved while the tan group is on the hammer, in the order they were moved, each with the piece
		/// it came after before, or null when it was first, to put back
		/// </summary>
		private static readonly List<KeyValuePair<GameObject, GameObject>> movedGamePieces = new List<KeyValuePair<GameObject, GameObject>>();

		/// <summary>
		/// The pieces, for the props (see DvergrProps) and tests
		/// </summary>
		internal static IEnumerable<Kind> Kinds => kinds;

		/// <summary>
		/// Makes a prop's cost from item prefab names, each followed by how many it costs
		/// </summary>
		/// <param name="items">Each item's prefab name and then its amount</param>
		/// <returns>The cost</returns>
		internal static DvergrProps.Price[] Pay(params object[] items)
		{
			DvergrProps.Price[] cost = new DvergrProps.Price[items.Length / 2];
			for (int i = 0; i < cost.Length; i++)
			{
				cost[i] = new DvergrProps.Price((string)items[i * 2], (int)items[i * 2 + 1]);
			}
			return(cost);
		}

		/// <summary>
		/// The ZDO key a piece's skin is kept under, which never changes since the world's ZDOs hold it, and the skin
		/// that's the Dvergr's wood floor - a curved wall's first half is marked with its kind's Skin and its second half
		/// with the next, and neither number ever changes
		/// </summary>
		internal static readonly int SkinKey = "kriona.DvergrBuildPieces.pieceSkin".GetStableHashCode();
		internal const int DvergrFloorSkin = 1;

		/// <summary>
		/// The Dvergr's wood floor and its material, which the pieces take
		/// </summary>
		private const string FloorPrefab = "dvergrprops_wood_floor";
		private const string FloorMaterial = "spiralstariworn_mat";

		/// <summary>
		/// The plank the floor's top shows, in its texture - its grain running along u from FloorPlankU0 to FloorPlankU1,
		/// its middle across at FloorPlankVMid with FloorPlankVHalf to either side - and how many meters of the floor one
		/// whole width of its texture covers
		/// </summary>
		private const float FloorPlankU0 = 0.04f;
		private const float FloorPlankU1 = 0.53f;
		private const float FloorPlankVMid = 0.14f;
		private const float FloorPlankVHalf = 0.06f;
		private const float FloorMetersPerUnit = 4.18f;

		/// <summary>
		/// The item each piece costs in place of wood, the wood it replaces, the station it's built at and the tool that
		/// builds it
		/// </summary>
		private const string CostItem = "YggdrasilWood";
		private const string WoodItem = "Wood";
		private const string StationPrefab = "blackforge";
		private const string HammerPrefab = "Hammer";

		/// <summary>
		/// The pieces' material, made from the floor's (see PlankMaterial), the pixels of the plank the floor shows and how
		/// long each of its rows is, which the icons take (see IconReskin), where the copies sit, inactive and kept across
		/// worlds, and the hammer's list of pieces
		/// </summary>
		private static Material planks;
		private static Color32[] plankColors;
		private static int plankWidth;
		private static GameObject prefabHolder;
		private static PieceTable hammer;

		/// <summary>
		/// The hammer's list of pieces, or null before a world has loaded or when the hammer is missing
		/// </summary>
		internal static PieceTable Hammer => hammer;

		/// <summary>
		/// The piece being placed, from its copy's swap for the game's piece until it's placed
		/// </summary>
		private static Kind placing;

		/// <summary>
		/// Builds the hammer's copies of the pieces the first time, and puts them on the hammer while the mod is on
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void Register(ZNetScene scene)
		{
			if (planks == null)
			{
				Material found = FindFloorMaterial(scene);
				if (found == null)
				{
					Plugin.Log.LogWarning("Couldn't make the Dvergr wood pieces - " + FloorPrefab + " has no " + FloorMaterial);
					return;
				}
				Rect plank = Rect.MinMaxRect(FloorPlankU0, FloorPlankVMid - FloorPlankVHalf, FloorPlankU1, FloorPlankVMid + FloorPlankVHalf);
				planks = PlankMaterial.Make(found, plank, out float kept, out plankColors, out plankWidth);
				DvergrSkin.Plank = new PlankMapping.Area
				{
					U0 = FloorPlankU0 / kept,
					U1 = FloorPlankU1 / kept,
					VMid = FloorPlankVMid,
					VHalf = FloorPlankVHalf,
					UPerMeter = 1f / FloorMetersPerUnit / kept,
					VPerMeter = 1f / FloorMetersPerUnit
				};
			}
			int built = 0;
			foreach (Kind kind in kinds)
			{
				if (kind.Prefab == null)
				{
					kind.SourceHash = kind.Source.GetStableHashCode();
					kind.Prefab = Build(scene, kind);
					if (kind.Prefab != null)
					{
						built++;
					}
				}
			}
			if (built > 0)
			{
				Plugin.Log.LogInfo("Made " + built + " Dvergr wood pieces in " + planks.name + ", with " + DvergrSkin.PlankMeshCount + " meshes laid with planks");
			}
			hammer = FindHammer(scene);
			// The hammer is kept across worlds, so pieces an admin had on it in the last are taken off again
			Sync();
		}

		/// <summary>
		/// Checks whether the pieces go on the hammer - while players can build them (see Plugin.BuildableByPlayer), or
		/// while the local player has build costs turned off, as an admin can with nocost - and never while they can't be
		/// placed (see Placeable)
		/// </summary>
		/// <returns>True when they do</returns>
		internal static bool Buildable()
		{
			return(Placeable() && (Plugin.BuildableByPlayer.Value || NoCost()));
		}

		/// <summary>
		/// Checks whether a piece goes on the hammer - a Dvergr piece while the Dvergr pieces are buildable (see Buildable),
		/// and one in the game's wood while players can build those (see Plugin.CurvedWoodPieces) or while the local player
		/// has build costs turned off - never one kept only for those already built, and none while they can't be placed
		/// (see Placeable)
		/// </summary>
		/// <param name="kind">The piece</param>
		/// <returns>True when it does</returns>
		private static bool Buildable(Kind kind)
		{
			if (kind.OffHammer || !Placeable())
			{
				return(false);
			}
			return(kind.Wood ? (Plugin.CurvedWoodPieces.Value || NoCost()) : Buildable());
		}

		/// <summary>
		/// Checks whether the pieces can be placed - the patches that swap a copy for the game's piece and mark it are
		/// applied (see Placing and Placed). Without them a copy would be placed itself, which no other game can load
		/// </summary>
		/// <returns>True when they can</returns>
		internal static bool Placeable()
		{
			return(ModSwitch.IsPatched(typeof(DvergrPiecesPlacePatch)) && ModSwitch.IsPatched(typeof(DvergrPiecesCreatorPatch)));
		}

		/// <summary>
		/// Checks whether the local player has build costs turned off, as an admin can with nocost
		/// </summary>
		/// <returns>True when they have</returns>
		private static bool NoCost()
		{
			return(Player.m_localPlayer != null && Player.m_localPlayer.NoCostCheat());
		}

		/// <summary>
		/// Puts the pieces on the hammer while the mod is on and they're buildable (see Buildable), or takes them off, and
		/// updates the build menu, which shows the Dvergr category only while the Dvergr pieces are buildable (see
		/// DvergrCategory)
		/// </summary>
		public static void Sync()
		{
			if (ModSwitch.IsOn)
			{
				RemoveFromHammer(false);
				AddToHammer();
			}
			else
			{
				RemoveFromHammer();
			}
			Refresh();
		}

		/// <summary>
		/// Builds a piece's copy for the hammer from the game's piece, dressed as it'll be once placed, with an icon of its
		/// own - a Dvergr piece costing Yggdrasil wood at the black forge, one in the game's wood costing what the game's
		/// piece does, and a game prop as it is (see DvergrProps)
		/// </summary>
		/// <remarks>
		/// The copy sits under an inactive object, so none of its parts wake while it's changed
		/// </remarks>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="kind">The piece</param>
		/// <returns>The copy, or null when the game's piece is missing</returns>
		private static GameObject Build(ZNetScene scene, Kind kind)
		{
			GameObject source = scene.GetPrefab(kind.Source);
			if (source == null || (kind.Prop == null && source.GetComponent<Piece>() == null))
			{
				return(null);
			}
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("DvergrBuildPieces pieces");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			if (kind.Prop != null)
			{
				GameObject prop = DvergrProps.Build(scene, kind, source, prefabHolder.transform);
				if (prop != null && kind.Prop.PlankIconFrom != null)
				{
					ReskinIcon(scene, kind, prop.GetComponent<Piece>());
				}
				return(prop);
			}
			GameObject built = Object.Instantiate(source, prefabHolder.transform, false);
			built.name = kind.PrefabName;
			if (kind.CurveSide != 0)
			{
				if (!CurvedWall.Shape(built, new CurvedWall.Part { Arc = kind.Arc, Side = kind.CurveSide, Whole = true, Beam = kind.Beam }, (kind.Wood ? null : planks), null))
				{
					Plugin.Log.LogWarning("Couldn't make " + kind.PrefabName + " - " + kind.Source + " isn't built the way a curve needs");
					Object.Destroy(built);
					return(null);
				}
			}
			else if (kind.FloorSide != 0)
			{
				if (!kind.Wood)
				{
					DvergrSkin.Swap(built, planks, null);
					FarDetail.Keep(built, null);
				}
				if (!CurvedFloor.Cut(built, kind.FloorSide, kind.FloorTurned, null))
				{
					Plugin.Log.LogWarning("Couldn't make " + kind.PrefabName + " - " + kind.Source + " isn't built the way a curved floor needs");
					Object.Destroy(built);
					return(null);
				}
			}
			else if (kind.Weathered)
			{
				DvergrSkin.Weather(built, null);
				if (kind.SpiralBase != 0 && !SpiralBase.Shape(built, kind.SpiralBase, null))
				{
					Plugin.Log.LogWarning("Couldn't make " + kind.PrefabName + " - " + kind.Source + "'s meshes couldn't be shaped as a spiral staircase base");
					Object.Destroy(built);
					return(null);
				}
			}
			else
			{
				DvergrSkin.Swap(built, planks, null);
				FarDetail.Keep(built, null);
			}
			Piece piece = built.GetComponent<Piece>();
			piece.m_name = kind.DisplayName;
			DvergrSkin.Rename(built, kind.DisplayName);
			if (!kind.Wood)
			{
				CostDvergr(scene, kind, piece);
			}
			if (kind.CurveSide != 0)
			{
				// A curved wall is two of the game's walls
				foreach (Piece.Requirement requirement in piece.m_resources)
				{
					requirement.m_amount *= 2;
				}
			}
			Sprite icon = null;
			if (kind.MirroredIcon || kind.SpiralBase != 0)
			{
				icon = DvergrProps.DrawIcon(scene, built, kind.MirroredIcon);
			}
			else if (kind.CurveSide != 0)
			{
				icon = IconRender.Make(built, piece.m_icon, CurveView(kind.Arc, kind.CurveSide));
			}
			else if (kind.FloorSide != 0)
			{
				icon = IconRender.Make(built, piece.m_icon, FloorView());
			}
			if (icon == null && !kind.Wood)
			{
				icon = IconReskin.Make(piece.m_icon, plankColors, plankWidth, kind.OneBoard);
			}
			if (icon != null)
			{
				piece.m_icon = icon;
			}
			return(built);
		}

		/// <summary>
		/// Gives a prop's copy the icon of a wood piece painted in the Dvergr's planks, as the Dvergr wood pieces have,
		/// keeping its own when the wood piece is missing or its icon can't be painted
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="kind">The prop</param>
		/// <param name="piece">The copy's piece</param>
		private static void ReskinIcon(ZNetScene scene, Kind kind, Piece piece)
		{
			GameObject wood = scene.GetPrefab(kind.Prop.PlankIconFrom);
			Piece woodPiece = ((wood != null) ? wood.GetComponent<Piece>() : null);
			Sprite icon = ((woodPiece != null && woodPiece.m_icon != null) ? IconReskin.Make(woodPiece.m_icon, plankColors, plankWidth, false) : null);
			if (icon == null)
			{
				Plugin.Log.LogWarning(kind.PrefabName + " shows the icon of " + kind.Prop.PlankIconFrom + " in Dvergr planks, which couldn't be made - it keeps its own");
				return;
			}
			piece.m_icon = icon;
		}

		/// <summary>
		/// Has a Dvergr piece's copy cost Yggdrasil wood in place of wood and need the black forge
		/// </summary>
		/// <remarks>
		/// The copy's requirements are its own, since Instantiate copies them with the piece
		/// </remarks>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="kind">The piece</param>
		/// <param name="piece">Its copy's piece</param>
		private static void CostDvergr(ZNetScene scene, Kind kind, Piece piece)
		{
			GameObject cost = scene.GetPrefab(CostItem);
			ItemDrop costItem = ((cost != null) ? cost.GetComponent<ItemDrop>() : null);
			if (costItem != null)
			{
				foreach (Piece.Requirement requirement in piece.m_resources)
				{
					if (requirement.m_resItem != null && requirement.m_resItem.name == WoodItem)
					{
						requirement.m_resItem = costItem;
					}
				}
			}
			else
			{
				Plugin.Log.LogWarning(kind.PrefabName + " costs wood - the " + CostItem + " item is missing");
			}
			GameObject forge = scene.GetPrefab(StationPrefab);
			CraftingStation station = ((forge != null) ? forge.GetComponent<CraftingStation>() : null);
			if (station != null)
			{
				piece.m_craftingStation = station;
			}
			else
			{
				Plugin.Log.LogWarning(kind.PrefabName + " needs the " + StationPrefab + " station, which is missing - it keeps its wood piece's station");
			}
		}

		/// <summary>
		/// Finds the Dvergr wood floor's material
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <returns>The material, or null when the floor or its material is missing</returns>
		private static Material FindFloorMaterial(ZNetScene scene)
		{
			GameObject prefab = scene.GetPrefab(FloorPrefab);
			if (prefab == null)
			{
				return(null);
			}
			foreach (MeshRenderer renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
			{
				foreach (Material material in renderer.sharedMaterials)
				{
					if (material != null && material.name == FloorMaterial)
					{
						return(material);
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds the hammer's list of pieces
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <returns>The list, or null when the hammer is missing</returns>
		private static PieceTable FindHammer(ZNetScene scene)
		{
			GameObject item = scene.GetPrefab(HammerPrefab);
			ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				Plugin.Log.LogWarning("Couldn't put the Dvergr wood pieces on the hammer - the " + HammerPrefab + " item is missing");
				return(null);
			}
			return(drop.m_itemData.m_shared.m_buildPieces);
		}

		/// <summary>
		/// Puts the pieces on the hammer that are buildable (see Buildable), each piece whose game piece the hammer has -
		/// the Dvergr wood pieces together after the game's crystal wall (see DvergrWoodAnchor), the curved pieces in the
		/// game's wood after the last of the game's pieces in their group, and the groups only of props at the end. The
		/// tan group follows the last of the Dvergr wood pieces, with the game's pieces in its wood moved after it (see
		/// MoveTanGamePieces). The game's props aren't on the hammer, so another mod's entries for them are taken off
		/// (see DvergrProps.HideOthers)
		/// </summary>
		public static void AddToHammer()
		{
			if (hammer == null)
			{
				return;
			}
			bool added = false;
			List<string> groups = new List<string>();
			foreach (Kind kind in kinds)
			{
				if (!groups.Contains(kind.Group))
				{
					groups.Add(kind.Group);
				}
			}
			foreach (string group in groups)
			{
				if (group != TanGroup && ListedWithGamePieces(group))
				{
					Place(kind => kind.Group == group && kind.Wood, GameAnchor(group), ref added);
				}
			}
			Place(IsDvergrWood, DvergrWoodAnchor(), ref added);
			int tan = Place(kind => kind.Group == TanGroup, LastDvergrWood(), ref added);
			if (tan >= 0)
			{
				MoveTanGamePieces(tan);
				MoveGamePiecesBefore();
			}
			foreach (string group in groups)
			{
				if (group != TanGroup && !ListedWithGamePieces(group))
				{
					Place(kind => kind.Group == group, hammer.m_pieces.Count - 1, ref added);
				}
			}
			DvergrProps.HideOthers(hammer, kinds);
			if (added)
			{
				Refresh();
			}
		}

		/// <summary>
		/// Puts pieces on the hammer after a place, in the order the hammer lists them - those picked that are buildable
		/// (see Buildable), each piece whose game piece the hammer has, with each already on the hammer moving the place
		/// to after it
		/// </summary>
		/// <param name="picked">Whether a piece is one of those put on</param>
		/// <param name="after">The index of the piece they follow, or -1 to put them at the end</param>
		/// <param name="added">Set to true when any is put on</param>
		/// <returns>The index of the last of them on the hammer, or -1 when none is</returns>
		private static int Place(System.Predicate<Kind> picked, int after, ref bool added)
		{
			if (after < 0)
			{
				after = hammer.m_pieces.Count - 1;
			}
			int last = -1;
			foreach (Kind kind in kinds)
			{
				if (!picked(kind) || kind.Prefab == null || !Buildable(kind))
				{
					continue;
				}
				int at = hammer.m_pieces.IndexOf(kind.Prefab);
				if (at >= 0)
				{
					after = Mathf.Max(after, at);
					last = after;
					continue;
				}
				if (kind.Prop == null && !hammer.m_pieces.Exists(piece => piece != null && piece.name == kind.Source))
				{
					continue;
				}
				after++;
				hammer.m_pieces.Insert(after, kind.Prefab);
				added = true;
				last = after;
			}
			return(last);
		}

		/// <summary>
		/// Finds where the Dvergr wood pieces go on the hammer - after the game's crystal wall, or just before its
		/// hexagonal gate when the hammer has no crystal wall
		/// </summary>
		/// <returns>The index of the piece they follow, or -1 when the hammer has neither</returns>
		private static int DvergrWoodAnchor()
		{
			int after = hammer.m_pieces.FindIndex(piece => piece != null && piece.name == DvergrWoodAfter);
			if (after >= 0)
			{
				return(after);
			}
			int before = hammer.m_pieces.FindIndex(piece => piece != null && piece.name == DvergrWoodBefore);
			return((before > 0) ? before - 1 : -1);
		}

		/// <summary>
		/// Finds where a group's pieces go on the hammer - after the last of the game's pieces its pieces are drawn over
		/// </summary>
		/// <param name="group">The group</param>
		/// <returns>The index of that game piece, or -1 when the hammer has none or the group is only of props</returns>
		private static int GameAnchor(string group)
		{
			int after = -1;
			foreach (Kind kind in kinds)
			{
				if (kind.Group == group && kind.Prop == null)
				{
					after = Mathf.Max(after, hammer.m_pieces.FindIndex(piece => piece != null && piece.name == kind.Source));
				}
			}
			return(after);
		}

		/// <summary>
		/// Checks whether a piece is one of the Dvergr wood pieces - those of the groups listed with the game's wood
		/// pieces, leaving out the tan group and the curved pieces in the game's wood
		/// </summary>
		/// <param name="kind">The piece</param>
		/// <returns>True when it is</returns>
		private static bool IsDvergrWood(Kind kind)
		{
			return(!kind.Wood && kind.Group != TanGroup && ListedWithGamePieces(kind.Group));
		}

		/// <summary>
		/// Finds the last of the Dvergr wood pieces on the hammer (see IsDvergrWood)
		/// </summary>
		/// <returns>Its index, or -1 when none is on the hammer</returns>
		private static int LastDvergrWood()
		{
			int last = -1;
			foreach (Kind kind in kinds)
			{
				if (kind.Prefab != null && IsDvergrWood(kind))
				{
					last = Mathf.Max(last, hammer.m_pieces.IndexOf(kind.Prefab));
				}
			}
			return(last);
		}

		/// <summary>
		/// Checks whether a group is listed with the game's pieces it's drawn over - it holds one that isn't a game prop
		/// </summary>
		/// <param name="group">The group</param>
		/// <returns>True when it is</returns>
		private static bool ListedWithGamePieces(string group)
		{
			foreach (Kind kind in kinds)
			{
				if (kind.Group == group && kind.Prop == null)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Moves the game's pieces in the tan group's wood to follow the group, noting the piece each came after before,
		/// leaving out the mod's pieces, to put them back (see PutBackTanGamePieces)
		/// </summary>
		/// <param name="after">The index of the tan group's last piece</param>
		private static void MoveTanGamePieces(int after)
		{
			List<GameObject> pieces = new List<GameObject>();
			foreach (string name in TanGamePieces)
			{
				GameObject piece = hammer.m_pieces.Find(entry => entry != null && entry.name == name);
				if (piece != null)
				{
					pieces.Add(piece);
				}
			}
			foreach (GameObject piece in pieces)
			{
				if (!movedGamePieces.Exists(entry => entry.Key == piece))
				{
					movedGamePieces.Add(new KeyValuePair<GameObject, GameObject>(piece, GamePieceBefore(hammer.m_pieces.IndexOf(piece))));
				}
			}
			foreach (GameObject piece in pieces)
			{
				int at = hammer.m_pieces.IndexOf(piece);
				hammer.m_pieces.RemoveAt(at);
				if (at <= after)
				{
					after--;
				}
				after++;
				hammer.m_pieces.Insert(after, piece);
			}
		}

		/// <summary>
		/// Moves each of the game's pieces in GamePiecesBefore to just before the piece it goes before, when the hammer
		/// has both, noting the piece each came after before, leaving out the mod's pieces, to put them back (see
		/// PutBackTanGamePieces)
		/// </summary>
		private static void MoveGamePiecesBefore()
		{
			foreach (string[] pair in GamePiecesBefore)
			{
				GameObject piece = hammer.m_pieces.Find(entry => entry != null && entry.name == pair[0]);
				int at = hammer.m_pieces.IndexOf(piece);
				int before = hammer.m_pieces.FindIndex(entry => entry != null && entry.name == pair[1]);
				if (piece == null || before < 0 || at == before - 1)
				{
					continue;
				}
				if (!movedGamePieces.Exists(entry => entry.Key == piece))
				{
					movedGamePieces.Add(new KeyValuePair<GameObject, GameObject>(piece, GamePieceBefore(at)));
				}
				hammer.m_pieces.RemoveAt(at);
				if (at < before)
				{
					before--;
				}
				hammer.m_pieces.Insert(before, piece);
			}
		}

		/// <summary>
		/// Finds the last piece before a place on the hammer that isn't one of the mod's
		/// </summary>
		/// <param name="index">The place</param>
		/// <returns>The piece, or null when there's none before it</returns>
		private static GameObject GamePieceBefore(int index)
		{
			for (int i = index - 1; i >= 0; i--)
			{
				GameObject piece = hammer.m_pieces[i];
				if (piece != null && !IsCopy(piece))
				{
					return(piece);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a piece on the hammer is one of the mod's copies
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it is</returns>
		private static bool IsCopy(GameObject piece)
		{
			foreach (Kind kind in kinds)
			{
				if (kind.Prefab == piece)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Puts the game's pieces moved while the tan group is on the hammer back after the pieces they came after, once
		/// none of the group is on the hammer - the last moved first, so each goes back into the list as it was noted
		/// </summary>
		private static void PutBackTanGamePieces()
		{
			foreach (Kind kind in kinds)
			{
				if (kind.Group == TanGroup && kind.Prefab != null && hammer.m_pieces.Contains(kind.Prefab))
				{
					return;
				}
			}
			for (int i = movedGamePieces.Count - 1; i >= 0; i--)
			{
				KeyValuePair<GameObject, GameObject> moved = movedGamePieces[i];
				int at = hammer.m_pieces.IndexOf(moved.Key);
				if (at < 0)
				{
					continue;
				}
				int before = ((moved.Value != null) ? hammer.m_pieces.IndexOf(moved.Value) : -1);
				if (moved.Value != null && before < 0)
				{
					continue;
				}
				hammer.m_pieces.RemoveAt(at);
				if (before > at)
				{
					before--;
				}
				hammer.m_pieces.Insert(before + 1, moved.Key);
			}
			movedGamePieces.Clear();
		}

		/// <summary>
		/// Takes off the hammer the entries another mod put there for the props on it, when a piece list is the hammer's,
		/// while the mod is on - another mod may put them back on whenever its settings change (see
		/// DvergrProps.HideOthers)
		/// </summary>
		/// <param name="table">A piece list about to be sorted into its categories</param>
		public static void HideOthers(PieceTable table)
		{
			if (ModSwitch.IsOn && table != null && table == hammer)
			{
				DvergrProps.HideOthers(hammer, kinds);
			}
		}

		/// <summary>
		/// Takes the pieces off the hammer - all of them, or those that aren't buildable (see Buildable) - and puts back
		/// another mod's entries for the props taken off (see DvergrProps.ShowOthers) and the game's pieces moved to
		/// follow the tan group once it's gone (see PutBackTanGamePieces)
		/// </summary>
		/// <param name="all">Whether all of them are taken off</param>
		public static void RemoveFromHammer(bool all = true)
		{
			if (hammer == null)
			{
				return;
			}
			bool removed = false;
			foreach (Kind kind in kinds)
			{
				if (kind.Prefab != null && (all || !Buildable(kind)) && hammer.m_pieces.Remove(kind.Prefab))
				{
					removed = true;
				}
			}
			DvergrProps.ShowOthers(hammer, kinds);
			PutBackTanGamePieces();
			if (removed)
			{
				Refresh();
			}
		}

		/// <summary>
		/// Has the local player learn the pieces they have the materials for, and updates their build menu when they hold
		/// the hammer
		/// </summary>
		internal static void Refresh()
		{
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return;
			}
			player.UpdateKnownRecipesList();
			if (player.m_buildPieces == hammer)
			{
				player.UpdateAvailablePiecesList();
			}
		}

		/// <summary>
		/// Swaps a piece's copy for the game's piece as the player places it, noting which piece it was for Placed - a
		/// game prop readied to be placed first (see DvergrProps.Placing)
		/// </summary>
		/// <param name="piece">The piece being placed, set to the game's piece when it's a copy</param>
		public static void Placing(ref Piece piece)
		{
			placing = null;
			if (piece == null)
			{
				return;
			}
			foreach (Kind kind in kinds)
			{
				if (kind.Prefab == piece.gameObject)
				{
					GameObject source = ZNetScene.instance.GetPrefab(kind.SourceHash);
					Piece sourcePiece = null;
					if (source != null)
					{
						sourcePiece = ((kind.Prop != null) ? DvergrProps.Placing(kind, source) : source.GetComponent<Piece>());
					}
					if (sourcePiece != null)
					{
						placing = kind;
						piece = sourcePiece;
					}
					return;
				}
			}
		}

		/// <summary>
		/// Marks the game's piece just placed for a copy as a Dvergr piece and dresses it - the game sets its creator right
		/// after making it - placing a curved wall's second half beside it when it's a curved wall's first
		/// </summary>
		/// <param name="piece">The piece just placed</param>
		public static void Placed(Piece piece)
		{
			Kind kind = placing;
			placing = null;
			if (kind == null || piece.m_nview == null || !piece.m_nview.IsValid())
			{
				return;
			}
			piece.m_nview.GetZDO().Set(SkinKey, kind.Skin);
			if (kind.Prop != null)
			{
				DressProp(piece.gameObject, kind, DvergrProps.PlacedWithAddedPiece);
				return;
			}
			Dress(piece.gameObject, kind, 1);
			if (kind.CurveSide == 0)
			{
				return;
			}
			GameObject second = CurvedWall.PlacePartner(piece, ZNetScene.instance.GetPrefab(kind.SourceHash), kind.Arc, kind.CurveSide);
			if (second != null)
			{
				second.GetComponent<ZNetView>().GetZDO().Set(SkinKey, kind.Skin + 1);
				Dress(second, kind, -1);
			}
		}

		/// <summary>
		/// How a curved wall is turned for its icon - seen from a little above, from the staircase's side, looking along
		/// the line through the middle of the curve, so the side facing the stairs is the side shown
		/// </summary>
		/// <param name="arc">The curve</param>
		/// <param name="side">The curve's side (see CurvedWall.Part)</param>
		/// <returns>The turn</returns>
		private static Quaternion CurveView(CurveLayout arc, int side)
		{
			// The pole is behind the first wall's end, so turning the wall by half the curve's angle (or 180° less that
			// when the pole is on its other side) puts it on the camera's side, in line with the curve's middle
			float half = arc.Angle * 0.5f;
			float yaw = ((side > 0) ? half : (180f - half));
			return(Quaternion.Euler(20f, 0f, 0f) * Quaternion.Euler(0f, yaw, 0f));
		}

		/// <summary>
		/// How a curved floor is turned for its icon - seen from well above, with the pole at its far corner, so the
		/// curve runs across the icon
		/// </summary>
		/// <returns>The turn</returns>
		private static Quaternion FloorView()
		{
			// The pole is at the floor's -x, -z corner, which a -45° turn puts straight away from the camera
			return(Quaternion.Euler(55f, 0f, 0f) * Quaternion.Euler(0f, -45f, 0f));
		}

		/// <summary>
		/// Forgets the piece being placed once the placing is done, whether or not it got as far as Placed
		/// </summary>
		public static void DonePlacing()
		{
			placing = null;
			DvergrProps.DonePlacing();
		}

		/// <summary>
		/// Dresses a game piece as it loads when its ZDO marks it as a Dvergr piece, or a game prop built by a player
		/// with any mod (see DvergrProps.Built)
		/// </summary>
		/// <param name="view">The object's ZNetView, as it wakes</param>
		public static void Loaded(ZNetView view)
		{
			ZDO zdo = view.GetZDO();
			if (zdo == null)
			{
				return;
			}
			int skin = zdo.GetInt(SkinKey);
			int mirror = 1;
			Kind kind = ((skin != 0) ? BySource(zdo.GetPrefab(), skin, out mirror) : DvergrProps.Built(zdo, kinds));
			if (kind == null)
			{
				return;
			}
			if (kind.Prop != null)
			{
				DressProp(view.gameObject, kind, false);
			}
			else
			{
				Dress(view.gameObject, kind, mirror);
			}
		}

		/// <summary>
		/// Dresses a game prop as the piece it was built as, when it isn't yet (see PropSkin)
		/// </summary>
		/// <param name="gameObject">The game's prop</param>
		/// <param name="kind">The prop</param>
		/// <param name="pieceAdded">Whether its piece was added to it for its placing</param>
		private static void DressProp(GameObject gameObject, Kind kind, bool pieceAdded)
		{
			if (kind.Prefab == null || gameObject.GetComponent<PropSkin>() != null)
			{
				return;
			}
			gameObject.AddComponent<PropSkin>().Dress(kind, pieceAdded);
		}

		/// <summary>
		/// Dresses every Dvergr piece loaded while the mod was off
		/// </summary>
		public static void DressLoaded()
		{
			if (ZNetScene.instance == null)
			{
				return;
			}
			foreach (ZNetView view in ZNetScene.instance.m_instances.Values)
			{
				if (view != null)
				{
					Loaded(view);
				}
			}
		}

		/// <summary>
		/// Puts every loaded Dvergr piece back to the game's wood piece, and every built prop back to the game's prop, as
		/// the mod is turned off
		/// </summary>
		public static void UndressAll()
		{
			foreach (DvergrSkin skin in new List<DvergrSkin>(DvergrSkin.All))
			{
				skin.Undress();
			}
			foreach (PropSkin skin in new List<PropSkin>(PropSkin.All))
			{
				skin.Undress();
			}
		}

		/// <summary>
		/// Dresses a game piece as a Dvergr piece - in the floor's planks, the Dvergr piece's own parts, or as half of a
		/// curved wall or a curved floor, in the Dvergr's wood or the game's, with the piece's name and cost - with its
		/// meshes as the game has them while it's dressed, so the planks are laid at the game's scale, then pushed out
		/// again (see PieceDepth.Reshaped)
		/// </summary>
		/// <remarks>
		/// Each half of a curved wall is one of the game's walls, so it costs what the Dvergr wall drawn over that wall
		/// costs, or in the game's wood, what that wall costs
		/// </remarks>
		/// <param name="gameObject">The game's piece</param>
		/// <param name="kind">The Dvergr piece it is</param>
		/// <param name="mirror">For a curved wall, +1 for its first half and -1 for its second</param>
		private static void Dress(GameObject gameObject, Kind kind, int mirror)
		{
			if (planks == null || kind.Prefab == null || gameObject.GetComponent<DvergrSkin>() != null)
			{
				return;
			}
			Piece dressed = kind.Prefab.GetComponent<Piece>();
			CurvedWall.Part curve = null;
			Piece.Requirement[] cost = dressed.m_resources;
			if (kind.CurveSide != 0)
			{
				curve = new CurvedWall.Part { Arc = kind.Arc, Side = kind.CurveSide, Mirror = mirror, Beam = kind.Beam };
				Kind straight = (kind.Wood ? null : BySource(kind.SourceHash, DvergrFloorSkin, out int _));
				Piece wall = gameObject.GetComponent<Piece>();
				if (straight != null)
				{
					cost = straight.Prefab.GetComponent<Piece>().m_resources;
				}
				else if (kind.Wood && wall != null)
				{
					cost = wall.m_resources;
				}
			}
			PieceDepth.Reshaping(gameObject);
			gameObject.AddComponent<DvergrSkin>().Dress((kind.Wood ? null : planks), kind.Weathered, kind.SpiralBase, curve, kind.FloorSide, kind.FloorTurned, dressed.m_name, cost);
			PieceDepth.Reshaped(gameObject);
		}

		/// <summary>
		/// Finds which half of which curved wall a piece is, from its ZDO
		/// </summary>
		/// <param name="zdo">The piece's ZDO</param>
		/// <param name="arc">Set to the curve it's half of</param>
		/// <param name="side">Set to the curve's side (see CurvedWall.Part)</param>
		/// <param name="mirror">Set to +1 for the first half and -1 for the second</param>
		/// <param name="otherSkin">Set to the skin the other half's ZDO is marked with</param>
		/// <returns>True when it's half of a curved wall</returns>
		internal static bool CurveHalf(ZDO zdo, out CurveLayout arc, out int side, out int mirror, out int otherSkin)
		{
			arc = null;
			side = 0;
			mirror = 1;
			otherSkin = 0;
			int skin = zdo.GetInt(SkinKey);
			if (skin == 0)
			{
				return(false);
			}
			Kind kind = BySource(zdo.GetPrefab(), skin, out mirror);
			if (kind == null || kind.CurveSide == 0)
			{
				return(false);
			}
			arc = kind.Arc;
			side = kind.CurveSide;
			otherSkin =((mirror > 0) ? kind.Skin + 1 : kind.Skin);
			return(true);
		}

		/// <summary>
		/// Finds the Dvergr piece drawn over a game piece with a skin
		/// </summary>
		/// <param name="prefabHash">The game piece's prefab hash</param>
		/// <param name="skin">The skin its ZDO is marked with</param>
		/// <param name="mirror">Set to -1 when it's a curved wall's second half, and +1 otherwise</param>
		/// <returns>The piece, or null when it's not one of the game's wood pieces it draws over</returns>
		private static Kind BySource(int prefabHash, int skin, out int mirror)
		{
			mirror = 1;
			foreach (Kind kind in kinds)
			{
				if (kind.SourceHash != prefabHash || kind.Prefab == null)
				{
					continue;
				}
				if (kind.Skin == skin)
				{
					return(kind);
				}
				if (kind.CurveSide != 0 && kind.Skin + 1 == skin)
				{
					mirror = -1;
					return(kind);
				}
			}
			return(null);
		}
	}
}
