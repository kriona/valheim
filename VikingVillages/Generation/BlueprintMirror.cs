using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Mirrors a design left to right, across the plane through its middle running along its z - each piece moved to
	/// its mirrored spot and turned so it stands as the mirror image of itself, so one blueprint builds both ways round,
	/// like the stairs up to the city's walls on either side of a gate
	/// </summary>
	/// <remarks>
	/// A piece can't be flipped, only turned, so a piece mirrors exactly only when it's the same on both sides of a plane
	/// through its own middle. Most pieces are the same on their left and right, across their own x, and mirror by
	/// turning the other way about the vertical. Those that are only the same front and back, across their own z - the
	/// sloped beams, the gable walls, the arches, the gates and the wall torches - turn half round on top of that, and
	/// the roof corners, the same across their diagonal, a quarter. A piece that's nearly the same front and back, like
	/// the forge, turns half round too, and one the same on no side, like the smelter, only turns the other way, keeping
	/// the way it faces. The turns were worked out from each piece's mesh in the game's files.
	/// Some of Dvergr Build Pieces' pieces take more than a turn. A spiral staircase is the mirror image of the one
	/// climbing the other way, so the two swap (see Swaps). A curved floor is the same across its diagonal but for its
	/// planks, so it turns a quarter and swaps with the one whose planks run the other way. A curved wall or beam is two
	/// halves placed from the first, each the mirror image of the other, so its first half goes where its second half's
	/// mirror image is (see Curve)
	/// </remarks>
	internal static class BlueprintMirror
	{
		/// <summary>
		/// How far each piece that isn't the same across its own x turns on top of turning the other way, in degrees,
		/// by its prefab
		/// </summary>
		private static readonly Dictionary<string, float> Turns = new Dictionary<string, float>(System.StringComparer.OrdinalIgnoreCase)
		{
			{ "Candle_resin", 180f },
			{ "DvergrCurtain", 180f },
			{ "DvergrTownBeam26", 180f },
			{ "DvergrTownBeam45", 180f },
			{ "DvergrTownBeam67", 180f },
			{ "DvergrTownGate", 180f },
			{ "DvergrTownShutter", 180f },
			{ "DvergrTownWall26", 180f },
			{ "DvergrTownWall26Inverted", 180f },
			{ "DvergrTownWall45", 180f },
			{ "DvergrTownWall45Inverted", 180f },
			{ "DvergrTownWall67", 180f },
			{ "DvergrTownWall67Inverted", 180f },
			{ "DvergrWoodBeam26", 180f },
			{ "DvergrWoodBeam45", 180f },
			{ "DvergrWoodBeam67", 180f },
			{ "DvergrWoodGate", 180f },
			{ "DvergrWoodHexagonalGate", 180f },
			{ "DvergrWoodShutter", 180f },
			{ "DvergrWoodWall26", 180f },
			{ "DvergrWoodWall26Inverted", 180f },
			{ "DvergrWoodWall45", 180f },
			{ "DvergrWoodWall45Inverted", 180f },
			{ "DvergrWoodWall67", 180f },
			{ "DvergrWoodWall67Inverted", 180f },
			{ "Piece_grausten_pillar_arch_small", 180f },
			{ AshlandsGate.PrefabName, 180f },
			{ "ashwood_door", 180f },
			{ "ashwood_wall_arch", 180f },
			{ "darkwood_arch", 180f },
			{ "darkwood_beam_26", 180f },
			{ "darkwood_beam_45", 180f },
			{ "darkwood_beam_67", 180f },
			{ "darkwood_gate", 180f },
			{ "dvergrprops_curtain", 180f },
			{ "flametal_gate", 180f },
			{ "forge", 180f },
			{ "piece_drawbridge", 180f },
			{ "piece_dvergr_lantern", 180f },
			{ "piece_dvergr_lantern_pole", 180f },
			{ "piece_gift1", 180f },
			{ "piece_gift2", 180f },
			{ "piece_gift3", 180f },
			{ "piece_hexagonal_door", 180f },
			{ "piece_oven", 180f },
			{ "piece_stonecutter", 180f },
			{ "piece_table_oak", 180f },
			{ "piece_walltorch", 180f },
			{ "piece_workbench_ext1", 180f },
			{ "piece_workbench_ext3", 180f },
			{ "stone_arch", 180f },
			{ "wood_beam_26", 180f },
			{ "wood_beam_45", 180f },
			{ "wood_beam_67", 180f },
			{ "wood_gate", 180f },
			{ "wood_log_26", 180f },
			{ "wood_log_67", 180f },
			{ "wood_wall_roof_45", 180f },
			{ "wood_wall_roof_45_upsidedown", 180f },
			{ "wood_wall_roof_67_a", 180f },
			{ "wood_wall_roof_67_upsidedown", 180f },
			{ "wood_wall_roof_a", 180f },
			{ "wood_wall_roof_upsidedown", 180f },
			{ "wood_window", 180f },
			{ "woodiron_beam_26", 180f },
			{ "woodiron_beam_45", 180f }
		};

		/// <summary>
		/// The part of the roof corners' prefab names, the game's and Dvergr Build Pieces', and of the curved floors',
		/// which are the same across their diagonal running from their back left to their front right, and how far they
		/// turn
		/// </summary>
		private static readonly string[] CornerNames = { "roof_icorner", "roof_ocorner", "RoofInnerCorner", "RoofOuterCorner", "Floor2x2Convex", "Floor2x2Concave" };
		private const float CornerTurn = -90f;

		/// <summary>
		/// The pieces that swap with another to mirror, by prefab - the spiral staircases, left with right, and Dvergr
		/// Build Pieces' curved floors, each with the one whose planks run the other way
		/// </summary>
		private static readonly Dictionary<string, string> Swaps = MakeSwaps();

		/// <summary>
		/// Dvergr Build Pieces' curved walls and beams, by prefab
		/// </summary>
		private static readonly Dictionary<string, Curve> Curves = MakeCurves();

		/// <summary>
		/// How far a curve's middle is from the pole it bends around, in meters, which is Dvergr Build Pieces'
		/// CurveLayout.Radius
		/// </summary>
		private const float CurveRadius = 2f;

		/// <summary>
		/// The shape of a curved wall or beam - two halves along the curve's tangents at its ends, a blueprint holding only
		/// the first - as Dvergr Build Pieces' CurveLayout lays it out
		/// </summary>
		private class Curve
		{
			/// <summary>
			/// Half the length of each half's wall, in meters, how many degrees the whole curve covers, and which side of
			/// the first half the pole is on, +1 in front of it and -1 behind it
			/// </summary>
			public float HalfWall;
			public float Angle;
			public int Side;

			/// <summary>
			/// Where the second half stands in the first half's space, as CurveLayout.Partner has it
			/// </summary>
			/// <returns>The place</returns>
			public Vector3 SecondHalf()
			{
				float sin = Mathf.Sin(Angle * Mathf.Deg2Rad);
				float cos = Mathf.Cos(Angle * Mathf.Deg2Rad);
				return(new Vector3(-HalfWall + CurveRadius * sin - HalfWall * cos, 0f, Side * (CurveRadius * (1f - cos) - HalfWall * sin)));
			}
		}

		/// <summary>
		/// How often a village's farmhouse is built mirrored, for variety
		/// </summary>
		public const float Chance = 0.5f;

		/// <summary>
		/// The mirrored copies made, by the design they mirror, so a design mirrors to the same copy each time - safe to
		/// ask from several threads at once, as the tests do
		/// </summary>
		private static readonly ConcurrentDictionary<VillageBlueprints.Design, VillageBlueprints.Design> mirrored = new ConcurrentDictionary<VillageBlueprints.Design, VillageBlueprints.Design>();

		/// <summary>
		/// Lists the pieces that swap with another to mirror
		/// </summary>
		/// <returns>The prefab each becomes, by prefab</returns>
		private static Dictionary<string, string> MakeSwaps()
		{
			Dictionary<string, string> swaps = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
			{
				// Two left staircases mirror to the same right one, which mirrors to the one on the hammer
				{ "DvergrWoodSpiralStairsLeftWeathered", "DvergrWoodSpiralStairsRight" }
			};
			AddSwap(swaps, "piece_dvergr_spiralstair", "piece_dvergr_spiralstair_right");
			AddSwap(swaps, "DvergrWoodSpiralStairsLeft", "DvergrWoodSpiralStairsRight");
			AddSwap(swaps, "DvergrWoodSpiralStairsBaseLeft", "DvergrWoodSpiralStairsBaseRight");
			AddSwap(swaps, "DvergrTownSpiralStairsBaseLeft", "DvergrTownSpiralStairsBaseRight");
			foreach (string floor in new string[] { "DvergrWoodFloor2x2", "DvergrTownFloor2x2", "CurvedWoodFloor2x2" })
			{
				AddSwap(swaps, floor + "Convex", floor + "ConvexTurned");
				AddSwap(swaps, floor + "Concave", floor + "ConcaveTurned");
			}
			return(swaps);
		}

		/// <summary>
		/// Adds two pieces that swap with each other
		/// </summary>
		/// <param name="swaps">The swaps, added to</param>
		/// <param name="first">One's prefab</param>
		/// <param name="second">The other's</param>
		private static void AddSwap(Dictionary<string, string> swaps, string first, string second)
		{
			swaps[first] = second;
			swaps[second] = first;
		}

		/// <summary>
		/// Lists the curved walls and beams - quarter circles from two 2-meter halves, and eighths from two 1-meter ones,
		/// with the pole behind those that are smooth on their outside and in front of the rest
		/// </summary>
		/// <returns>Their curves, by prefab</returns>
		private static Dictionary<string, Curve> MakeCurves()
		{
			Dictionary<string, Curve> curves = new Dictionary<string, Curve>(System.StringComparer.OrdinalIgnoreCase);
			AddCurves(curves, 1f, 90f, 1, "DvergrWoodWallCurvedInside", "DvergrWoodWallHalfCurvedInside", "DvergrWoodBeamCurved", "DvergrTownWallCurved", "DvergrTownWallHalfCurved", "DvergrTownBeamCurved", "CurvedWoodWallInside", "CurvedWoodWallHalfInside", "CurvedWoodBeam");
			AddCurves(curves, 1f, 90f, -1, "DvergrWoodWallCurvedOutside", "DvergrWoodWallHalfCurvedOutside", "CurvedWoodWallOutside", "CurvedWoodWallHalfOutside");
			AddCurves(curves, 0.5f, 45f, 1, "DvergrWoodWallQuarterCurvedInside", "DvergrWoodBeamCurved2", "DvergrTownWallQuarterCurved", "DvergrTownBeamCurved2", "CurvedWoodWallQuarterInside", "CurvedWoodBeam2");
			AddCurves(curves, 0.5f, 45f, -1, "DvergrWoodWallQuarterCurvedOutside", "CurvedWoodWallQuarterOutside");
			return(curves);
		}

		/// <summary>
		/// Adds curved pieces of the same shape
		/// </summary>
		/// <param name="curves">The curves, added to</param>
		/// <param name="halfWall">Half the length of each half's wall, in meters</param>
		/// <param name="angle">How many degrees the whole curve covers</param>
		/// <param name="side">Which side of the first half the pole is on (see Curve.Side)</param>
		/// <param name="prefabs">The pieces' prefabs</param>
		private static void AddCurves(Dictionary<string, Curve> curves, float halfWall, float angle, int side, params string[] prefabs)
		{
			foreach (string prefab in prefabs)
			{
				curves[prefab] = new Curve { HalfWall = halfWall, Angle = angle, Side = side };
			}
		}

		/// <summary>
		/// Gets a design mirrored - made the first time it's asked for, after the design has been read, checked and its
		/// ground markers taken out, and the same copy after that. A mirrored design's mirror is the design it mirrors
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>The mirrored design</returns>
		public static VillageBlueprints.Design Mirrored(VillageBlueprints.Design design)
		{
			if (design.Drawn != null)
			{
				return(design.Drawn);
			}
			return(mirrored.GetOrAdd(design, Mirror));
		}

		/// <summary>
		/// Makes a design's mirrored copy - every piece and ground marker mirrored, its doors facing the mirrored way, and
		/// all else the same
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>The copy</returns>
		internal static VillageBlueprints.Design Mirror(VillageBlueprints.Design design)
		{
			VillageBlueprints.Design copy = new VillageBlueprints.Design
			{
				Name = design.Name,
				File = design.File,
				Biome = design.Biome,
				Kind = design.Kind,
				City = design.City,
				Tier = design.Tier,
				Stations = new List<string>(design.Stations),
				Half = design.Half,
				DoorDirection = Flip(design.DoorDirection),
				HiveDirection = Flip(design.HiveDirection),
				Doors = design.Doors,
				Beds = design.Beds,
				Chests = design.Chests,
				Problems = new List<string>(design.Problems),
				Usable = design.Usable,
				Checked = design.Checked,
				GroundMarked = design.GroundMarked,
				Raised = design.Raised,
				Lift = design.Lift,
				Gap = design.Gap,
				Drawn = design
			};
			copy.Parts = design.Parts.ConvertAll(MirrorPart);
			copy.DirtMarkers = design.DirtMarkers.ConvertAll(MirrorPart);
			copy.PavedMarkers = design.PavedMarkers.ConvertAll(MirrorPart);
			return(copy);
		}

		/// <summary>
		/// Makes a piece's mirrored copy, moved to its mirrored spot and turned to stand as its mirror image, as the piece
		/// it swaps with when it has one - or as itself when the game has no such piece
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>The copy</returns>
		internal static VillageBlueprints.Part MirrorPart(VillageBlueprints.Part part)
		{
			string prefab = SwapOf(part.Prefab);
			GameObject resolved = part.Resolved;
			if (prefab != part.Prefab && part.Resolved != null)
			{
				GameObject found = VillageBlueprints.PieceFor(prefab);
				prefab = ((found != null) ? prefab : part.Prefab);
				resolved = ((found != null) ? found : part.Resolved);
			}
			return(new VillageBlueprints.Part
			{
				Prefab = prefab,
				Position = Flip(part.Position + part.Rotation * SpotOf(part.Prefab)),
				Rotation = MirrorRotation(part.Rotation, TurnOf(part.Prefab)),
				Resolved = resolved,
				IsFire = part.IsFire,
				OnFloor = part.OnFloor,
				UpgradeOf = part.UpgradeOf,
				Text = part.Text,
				Drawn = part
			});
		}

		/// <summary>
		/// Gets the piece a piece becomes to stand as its mirror image
		/// </summary>
		/// <param name="prefab">The piece's prefab</param>
		/// <returns>The prefab, its own for one that doesn't swap</returns>
		internal static string SwapOf(string prefab)
		{
			return(Swaps.TryGetValue(prefab, out string swap) ? swap : prefab);
		}

		/// <summary>
		/// Gets the spot of a piece whose mirror image its mirrored copy stands at - its own, or for a curved wall or beam
		/// its second half's
		/// </summary>
		/// <param name="prefab">The piece's prefab</param>
		/// <returns>The spot, in the piece's own coordinates</returns>
		internal static Vector3 SpotOf(string prefab)
		{
			return(Curves.TryGetValue(prefab, out Curve curve) ? curve.SecondHalf() : Vector3.zero);
		}

		/// <summary>
		/// Gets how far a piece turns on top of turning the other way to stand as its mirror image - nothing for one
		/// that's the same across its own x
		/// </summary>
		/// <param name="prefab">The piece's prefab</param>
		/// <returns>The turn, in degrees about the vertical</returns>
		internal static float TurnOf(string prefab)
		{
			if (Turns.TryGetValue(prefab, out float turn))
			{
				return(turn);
			}
			if (Curves.TryGetValue(prefab, out Curve curve))
			{
				// The second half is turned this far the other way from the first, and mirroring reverses it
				return(curve.Angle * curve.Side);
			}
			foreach (string corner in CornerNames)
			{
				if (prefab.IndexOf(corner, System.StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return(CornerTurn);
				}
			}
			return(0f);
		}

		/// <summary>
		/// Mirrors a piece's rotation across the design's x - the rotation reflected, which turns it the other way, then
		/// turned about its own vertical so the piece's own symmetry makes up for the flip it can't take
		/// </summary>
		/// <param name="rotation">The piece's rotation</param>
		/// <param name="turn">How far it turns on top, in degrees (see TurnOf)</param>
		/// <returns>The mirrored rotation</returns>
		internal static Quaternion MirrorRotation(Quaternion rotation, float turn)
		{
			Quaternion reflected = new Quaternion(rotation.x, -rotation.y, -rotation.z, rotation.w);
			return((turn == 0f) ? reflected : reflected * CityPlan.Yaw(turn));
		}

		/// <summary>
		/// Mirrors a point or direction across the design's x
		/// </summary>
		/// <param name="point">The point, in the design's coordinates</param>
		/// <returns>The mirrored point</returns>
		internal static Vector3 Flip(Vector3 point)
		{
			return(new Vector3(-point.x, point.y, point.z));
		}

		/// <summary>
		/// Mirrors a point or direction on the ground across the design's x
		/// </summary>
		/// <param name="point">The point, x east and y north in the design's coordinates</param>
		/// <returns>The mirrored point</returns>
		internal static Vector2 Flip(Vector2 point)
		{
			return(new Vector2(-point.x, point.y));
		}

		/// <summary>
		/// Gets the piece a mirrored design's piece was copied from, or the piece itself when it isn't a copy - for
		/// whatever goes by where a piece stands in the blueprint, like the order of a building's chests
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>The piece as drawn</returns>
		internal static VillageBlueprints.Part DrawnOf(VillageBlueprints.Part part)
		{
			return(part.Drawn ?? part);
		}
	}
}
