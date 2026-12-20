using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace DvergrWood
{
	/// <summary>
	/// The Dvergr wood pieces - the game's wood beams, poles, walls, roof crosses, floor, stairs, ladder, door, gate and
	/// shutter drawn in the planks of the Dvergr's wood floor, the Dvergr's wood floor itself on the wood floor 2x2 and
	/// the game's Dvergr spiral staircases in their worn wood, like the Dvergr towns' corner stairs, built with the hammer
	/// from Yggdrasil wood in place of wood at a black forge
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
		/// and the piece show, the group it's listed with on the hammer, whether it's a single board (see IconReskin), the
		/// game's Dvergr piece whose own parts it shows when it has one (see DvergrSkin.Remodel), whether it's a game Dvergr
		/// piece that shows its worn look's wood when new (see DvergrSkin.Weather), which way it faces when it's a curved
		/// wall or beam (see CurvedWall) or 0, whether it's a curved beam (see CurvedBeam), the curve a curved wall or beam
		/// follows (see CurveLayout), which side of the curve it keeps when it's a curved floor (see CurvedFloor) or 0,
		/// whether a curved floor's planks are turned to run across the other way, whether it's a curved wall, beam or
		/// floor in the game's wood rather than the Dvergr's (see Plugin.CurvedWoodPieces), the skin its ZDO is marked with (see
		/// SkinKey), the copy once built, the hash of the game's piece and the Dvergr piece it shows once found
		/// </summary>
		internal class Kind
		{
			public string Source;
			public string PrefabName;
			public string DisplayName;
			public string Group;
			public bool OneBoard;
			public string Model;
			public bool Weathered;
			public int CurveSide;
			public bool Beam;
			public CurveLayout Arc = CurveLayout.Arc90;
			public int FloorSide;
			public bool FloorTurned;
			public bool Wood;
			public int Skin = DvergrFloorSkin;
			public GameObject Prefab;
			public int SourceHash;
			public GameObject ModelPrefab;
		}

		/// <summary>
		/// The pieces, in the order the hammer lists them - each group after the last of the game's pieces in it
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
			new Kind { Source = "wood_floor", PrefabName = "DvergrWoodFloor2x2", DisplayName = "Dvergr Wood Floor 2x2", Group = "floor", Model = FloorPrefab },
			new Kind { Source = "wood_floor", PrefabName = "DvergrWoodFloor2x2Convex", DisplayName = "Dvergr Wood Floor 2x2 (Convex)", Group = "floor", Model = FloorPrefab, FloorSide = 1, Skin = 20 },
			new Kind { Source = "wood_floor", PrefabName = "DvergrWoodFloor2x2Concave", DisplayName = "Dvergr Wood Floor 2x2 (Concave)", Group = "floor", Model = FloorPrefab, FloorSide = -1, Skin = 22 },
			new Kind { Source = "wood_floor", PrefabName = "DvergrWoodFloor2x2ConvexTurned", DisplayName = "Dvergr Wood Floor 2x2 (Convex, Turned Grain)", Group = "floor", Model = FloorPrefab, FloorSide = 1, FloorTurned = true, Skin = 24 },
			new Kind { Source = "wood_floor", PrefabName = "DvergrWoodFloor2x2ConcaveTurned", DisplayName = "Dvergr Wood Floor 2x2 (Concave, Turned Grain)", Group = "floor", Model = FloorPrefab, FloorSide = -1, FloorTurned = true, Skin = 26 },
			new Kind { Source = "wood_floor", PrefabName = "CurvedWoodFloor2x2Convex", DisplayName = "Wood Floor 2x2 (Convex)", Group = "floor", FloorSide = 1, Wood = true, Skin = 40 },
			new Kind { Source = "wood_floor", PrefabName = "CurvedWoodFloor2x2Concave", DisplayName = "Wood Floor 2x2 (Concave)", Group = "floor", FloorSide = -1, Wood = true, Skin = 42 },
			new Kind { Source = "wood_floor", PrefabName = "CurvedWoodFloor2x2ConvexTurned", DisplayName = "Wood Floor 2x2 (Convex, Turned Grain)", Group = "floor", FloorSide = 1, FloorTurned = true, Wood = true, Skin = 44 },
			new Kind { Source = "wood_floor", PrefabName = "CurvedWoodFloor2x2ConcaveTurned", DisplayName = "Wood Floor 2x2 (Concave, Turned Grain)", Group = "floor", FloorSide = -1, FloorTurned = true, Wood = true, Skin = 46 },
			new Kind { Source = "wood_stair", PrefabName = "DvergrWoodStairs", DisplayName = "Dvergr Wood Stairs", Group = "stairs" },
			new Kind { Source = "piece_dvergr_spiralstair", PrefabName = "DvergrWoodSpiralStairsLeft", DisplayName = "Dvergr Wood Spiral Staircase Left", Group = "spiral", Weathered = true },
			new Kind { Source = "piece_dvergr_spiralstair_right", PrefabName = "DvergrWoodSpiralStairsRight", DisplayName = "Dvergr Wood Spiral Staircase Right", Group = "spiral", Weathered = true },
			new Kind { Source = "wood_stepladder", PrefabName = "DvergrWoodLadder", DisplayName = "Dvergr Wood Ladder", Group = "ladder" },
			new Kind { Source = "wood_door", PrefabName = "DvergrWoodDoor", DisplayName = "Dvergr Wood Door", Group = "door" },
			new Kind { Source = "wood_gate", PrefabName = "DvergrWoodGate", DisplayName = "Dvergr Wood Gate", Group = "gate" },
			new Kind { Source = "wood_window", PrefabName = "DvergrWoodShutter", DisplayName = "Dvergr Wood Shutter", Group = "shutter" }
		};

		/// <summary>
		/// The ZDO key a piece's skin is kept under, which never changes since the world's ZDOs hold it, and the skin
		/// that's the Dvergr's wood floor - a curved wall's first half is marked with its kind's Skin and its second half
		/// with the next, and neither number ever changes
		/// </summary>
		internal static readonly int SkinKey = "kriona.DvergrWood.pieceSkin".GetStableHashCode();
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
		/// while the local player has build costs turned off, as an admin can with nocost
		/// </summary>
		/// <returns>True when they do</returns>
		internal static bool Buildable()
		{
			return(Plugin.BuildableByPlayer.Value || NoCost());
		}

		/// <summary>
		/// Checks whether a piece goes on the hammer - a Dvergr piece while the Dvergr pieces are buildable (see Buildable),
		/// and one in the game's wood while players can build those (see Plugin.CurvedWoodPieces) or while the local player
		/// has build costs turned off
		/// </summary>
		/// <param name="kind">The piece</param>
		/// <returns>True when it does</returns>
		private static bool Buildable(Kind kind)
		{
			return(kind.Wood ? (Plugin.CurvedWoodPieces.Value || NoCost()) : Buildable());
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
		/// own - a Dvergr piece costing Yggdrasil wood at the black forge, and one in the game's wood costing what the
		/// game's piece does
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
			if (source == null || source.GetComponent<Piece>() == null)
			{
				return(null);
			}
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("DvergrWood pieces");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			if (kind.Model != null)
			{
				kind.ModelPrefab = scene.GetPrefab(kind.Model);
				if (kind.ModelPrefab == null)
				{
					Plugin.Log.LogWarning("Couldn't make " + kind.PrefabName + " - the " + kind.Model + " piece it shows is missing");
					return(null);
				}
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
			else if (kind.ModelPrefab != null || kind.FloorSide != 0)
			{
				if (kind.ModelPrefab != null)
				{
					DvergrSkin.Remodel(built, kind.ModelPrefab, null, null);
				}
				if (kind.FloorSide != 0 && !CurvedFloor.Cut(built, kind.FloorSide, kind.FloorTurned, null))
				{
					Plugin.Log.LogWarning("Couldn't make " + kind.PrefabName + " - " + kind.Source + " isn't built the way a curved floor needs");
					Object.Destroy(built);
					return(null);
				}
			}
			else if (kind.Weathered)
			{
				DvergrSkin.Weather(built, null);
			}
			else
			{
				DvergrSkin.Swap(built, planks, null);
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
			if (kind.CurveSide != 0)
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
		/// Puts the pieces on the hammer, each group after the last of the game's pieces in it, each piece whose game
		/// piece the hammer has - those that are buildable (see Buildable)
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
				int after = -1;
				foreach (Kind kind in kinds)
				{
					if (kind.Group == group)
					{
						after = Mathf.Max(after, hammer.m_pieces.FindIndex(piece => piece != null && piece.name == kind.Source));
					}
				}
				if (after < 0)
				{
					continue;
				}
				foreach (Kind kind in kinds)
				{
					if (kind.Group != group || kind.Prefab == null || !Buildable(kind))
					{
						continue;
					}
					int at = hammer.m_pieces.IndexOf(kind.Prefab);
					if (at >= 0)
					{
						after = Mathf.Max(after, at);
						continue;
					}
					if (!hammer.m_pieces.Exists(piece => piece != null && piece.name == kind.Source))
					{
						continue;
					}
					after++;
					hammer.m_pieces.Insert(after, kind.Prefab);
					added = true;
				}
			}
			if (added)
			{
				Refresh();
			}
		}

		/// <summary>
		/// Takes the pieces off the hammer - all of them, or those that aren't buildable (see Buildable)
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
		/// Swaps a piece's copy for the game's piece as the player places it, noting which piece it was for Placed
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
					Piece sourcePiece = ((source != null) ? source.GetComponent<Piece>() : null);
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
		}

		/// <summary>
		/// Dresses a game piece as it loads when its ZDO marks it as a Dvergr piece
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
			if (skin == 0)
			{
				return;
			}
			Kind kind = BySource(zdo.GetPrefab(), skin, out int mirror);
			if (kind != null)
			{
				Dress(view.gameObject, kind, mirror);
			}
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
		/// Puts every loaded Dvergr piece back to the game's wood piece, as the mod is turned off
		/// </summary>
		public static void UndressAll()
		{
			foreach (DvergrSkin skin in new List<DvergrSkin>(DvergrSkin.All))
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
			gameObject.AddComponent<DvergrSkin>().Dress((kind.Wood ? null : planks), kind.ModelPrefab, kind.Weathered, curve, kind.FloorSide, kind.FloorTurned, dressed.m_name, cost);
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
