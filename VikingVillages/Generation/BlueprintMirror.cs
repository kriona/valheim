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
	/// the way it faces. The turns were worked out from each piece's mesh in the game's files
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
			{ "Piece_grausten_pillar_arch_small", 180f },
			{ "ashwood_door", 180f },
			{ "ashwood_wall_arch", 180f },
			{ "darkwood_arch", 180f },
			{ "darkwood_beam_26", 180f },
			{ "darkwood_beam_45", 180f },
			{ "darkwood_beam_67", 180f },
			{ "darkwood_gate", 180f },
			{ "forge", 180f },
			{ "piece_drawbridge", 180f },
			{ "piece_dvergr_lantern", 180f },
			{ "piece_dvergr_lantern_pole", 180f },
			{ "piece_gift1", 180f },
			{ "piece_gift2", 180f },
			{ "piece_gift3", 180f },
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
			{ "wood_wall_roof_67_a", 180f },
			{ "wood_wall_roof_67_upsidedown", 180f },
			{ "wood_wall_roof_a", 180f },
			{ "wood_wall_roof_upsidedown", 180f },
			{ "woodiron_beam_26", 180f },
			{ "woodiron_beam_45", 180f }
		};

		/// <summary>
		/// The part of the roof corners' prefab names, which are the same across their diagonal running from their
		/// back left to their front right, and how far they turn
		/// </summary>
		private static readonly string[] CornerNames = { "roof_icorner", "roof_ocorner" };
		private const float CornerTurn = -90f;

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
		/// Makes a piece's mirrored copy, moved to its mirrored spot and turned to stand as its mirror image
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>The copy</returns>
		internal static VillageBlueprints.Part MirrorPart(VillageBlueprints.Part part)
		{
			return(new VillageBlueprints.Part
			{
				Prefab = part.Prefab,
				Position = Flip(part.Position),
				Rotation = MirrorRotation(part.Rotation, TurnOf(part.Prefab)),
				Resolved = part.Resolved,
				IsFire = part.IsFire,
				OnFloor = part.OnFloor,
				UpgradeOf = part.UpgradeOf,
				Text = part.Text,
				Drawn = part
			});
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
