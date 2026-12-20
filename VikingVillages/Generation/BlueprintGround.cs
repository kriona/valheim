using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Stands a raised design, like a Swamp house on stilts, on the ground instead, where the ground under it is dry and
	/// even (see BlueprintPlan.StandsOnGround) - its lowest floor on the ground like a design on its floors, and its
	/// stilts and ladders left out (see BlueprintPlan.KeptOnGround)
	/// </summary>
	internal static class BlueprintGround
	{
		/// <summary>
		/// The copies on the ground made, by the raised design each is a copy of, so a design gives the same copy each
		/// time
		/// </summary>
		private static readonly Dictionary<VillageBlueprints.Design, VillageBlueprints.Design> grounded = new Dictionary<VillageBlueprints.Design, VillageBlueprints.Design>();

		/// <summary>
		/// Gets a raised design's copy that stands on the ground - made the first time it's asked for and the same copy
		/// after that
		/// </summary>
		/// <param name="design">The raised design, mirrored or not</param>
		/// <returns>The copy</returns>
		public static VillageBlueprints.Design Grounded(VillageBlueprints.Design design)
		{
			if (!grounded.TryGetValue(design, out VillageBlueprints.Design copy))
			{
				copy = Ground(design);
				grounded[design] = copy;
			}
			return(copy);
		}

		/// <summary>
		/// Makes a raised design's copy that stands on the ground - every piece moved down so its lowest floor is at the
		/// design's base, those it keeps on the ground (see BlueprintPlan.KeptOnGround), and all else the same, no longer
		/// raised
		/// </summary>
		/// <param name="design">The raised design</param>
		/// <returns>The copy</returns>
		private static VillageBlueprints.Design Ground(VillageBlueprints.Design design)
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
				DoorDirection = design.DoorDirection,
				HiveDirection = design.HiveDirection,
				Doors = design.Doors,
				Beds = design.Beds,
				Chests = design.Chests,
				Problems = new List<string>(design.Problems),
				Usable = design.Usable,
				Checked = design.Checked,
				GroundMarked = design.GroundMarked,
				Raised = false,
				Lift = 0f,
				Gap = 0f
			};
			foreach (VillageBlueprints.Part part in design.Parts)
			{
				if (!BlueprintPlan.KeptOnGround(part.Position.y, design.Lift, part.IsFire || VillageLighting.IsStandingTorch(part.Prefab)))
				{
					continue;
				}
				copy.Parts.Add(new VillageBlueprints.Part
				{
					Prefab = part.Prefab,
					Position = part.Position - Vector3.up * design.Lift,
					Rotation = part.Rotation,
					Resolved = part.Resolved,
					IsFire = part.IsFire,
					OnFloor = part.OnFloor,
					UpgradeOf = part.UpgradeOf,
					Text = part.Text,
					Drawn = part.Drawn
				});
			}
			return(copy);
		}
	}
}
