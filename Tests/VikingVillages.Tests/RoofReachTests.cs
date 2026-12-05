using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests that the ray telling a house from a pen (see Village.Roofed) reaches the roofs of the blueprint buildings
	/// </summary>
	public class RoofReachTests
	{
		/// <summary>
		/// How far a roof piece rises above where it's placed, in meters - half the 2 meters a 45 degree roof piece rises
		/// </summary>
		private const float RoofPieceRise = 1f;

		/// <summary>
		/// Checks that the highest roof piece of every village and city blueprint is within reach of the ray from its
		/// lowest floor, so no spot on that floor is taken for one open to the sky
		/// </summary>
		[Fact]
		public void EveryBlueprintRoofIsInReach()
		{
			float reach = Village.EnclosureRoofFrom + Village.EnclosureRoofReach;
			List<string> names = VillageBlueprints.ResourceNames(VillageBlueprints.VillagesFolder);
			names.AddRange(VillageBlueprints.ResourceNames(VillageBlueprints.CitiesFolder));
			Assert.NotEmpty(names);
			foreach (string name in names)
			{
				VillageBlueprints.Design design = VillageBlueprints.Parse(name.Replace('\\', '/'), VillageBlueprints.ReadResource(name));
				foreach (VillageBlueprints.Part part in design.Parts)
				{
					if (part.Prefab.Contains("roof"))
					{
						Assert.True(part.Position.y + RoofPieceRise <= reach, name + ": " + part.Prefab + " at " + part.Position.y.ToString("F1") + "m above the lowest floor is out of the roof check's reach of " + reach.ToString("F1") + "m");
					}
				}
			}
		}
	}
}
