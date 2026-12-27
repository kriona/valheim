using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test harbor's two buildings, bridge and boat are laid out, from the blueprints themselves
	/// </summary>
	public class HarborTryLayoutTests
	{
		/// <summary>
		/// Lays the test harbor out
		/// </summary>
		/// <returns>The layout</returns>
		private static HarborTryLayout Layout()
		{
			return(HarborTryLayout.Make(HarborTryCommand.ReadParts("Harbor_Test_1"), HarborTryCommand.ReadParts("Harbor_Test_2"), HarborTryCommand.ReadParts("Dvergr_Path_3"), (string text) => text == "Karve"));
		}

		/// <summary>
		/// Checks that beams run under the whole length of the layout, each meeting the next, along both sides of the
		/// bridge
		/// </summary>
		[Fact]
		public void BeamsMeetFromEndToEnd()
		{
			List<VillageBlueprints.Part> parts = Layout().Parts;
			foreach (float z in new[] { 6f, 10.2f })
			{
				for (int i = 0; i < 9; i++)
				{
					Vector3 spot = new Vector3(i * 6f, -1.2f, z);
					Assert.Contains(parts, (VillageBlueprints.Part part) => part.Prefab.Contains("eam") && Vector3.Distance(part.Position, spot) < 0.05f);
				}
			}
		}

		/// <summary>
		/// Checks that every blueprint's planks lie level, their tops at 0
		/// </summary>
		[Fact]
		public void DecksAreLevel()
		{
			List<VillageBlueprints.Part> planks = Layout().Parts.FindAll((VillageBlueprints.Part part) => (part.Prefab == "dvergrprops_wood_beam" || part.Prefab == "DvergrWoodBeamLarge") && Mathf.Abs(part.Position.y + 0.4f) < 0.05f);
			Assert.Equal(54 + 18 + 54, planks.Count);
		}

		/// <summary>
		/// Checks that each building's 4 pillars end about 13 meters under the decks
		/// </summary>
		[Fact]
		public void FindsThePillarsFeet()
		{
			List<Vector3> feet = Layout().Feet;
			Assert.Equal(8, feet.Count);
			Assert.All(feet, (Vector3 foot) => Assert.InRange(foot.y, -13.4f, -12.7f));
		}

		/// <summary>
		/// Checks that the Karve sign and its pole are taken away for a berth at the deck's low z edge, its bow away from
		/// the bridge
		/// </summary>
		[Fact]
		public void TheSignBecomesABerth()
		{
			HarborTryLayout layout = Layout();
			Assert.DoesNotContain(layout.Parts, (VillageBlueprints.Part part) => part.Text == "Karve" || part.Prefab == "wood_pole2");
			HarborTryLayout.Berth berth = Assert.Single(layout.Berths);
			Assert.Equal("Karve", berth.Boat);
			Assert.True(Vector3.Distance(berth.Outward, Vector3.back) < 0.01f);
			Assert.True(Vector3.Distance(berth.Bow, Vector3.left) < 0.01f);
			Assert.InRange(berth.Edge.z, -0.95f, -0.75f);
			Assert.InRange(berth.Edge.x, 5.4f, 5.5f);
		}
	}
}
