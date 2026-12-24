using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the signs a city building's design names its chests' jobs with
	/// </summary>
	public class ChestSignsTests
	{
		/// <summary>
		/// Makes a sign
		/// </summary>
		/// <param name="text">What it reads</param>
		/// <param name="position">Where its middle is</param>
		/// <returns>The sign</returns>
		private static VillageBlueprints.Part Sign(string text, Vector3 position)
		{
			return(new VillageBlueprints.Part { Prefab = CityPlan.SignPrefab, Position = position, Rotation = Quaternion.identity, Text = text });
		}

		/// <summary>
		/// Makes a building with chests stacked at a meter each and no signs
		/// </summary>
		/// <param name="name">The building</param>
		/// <param name="count">How many chests it has</param>
		/// <returns>The design, its chests the first of its pieces, from the bottom up</returns>
		private static VillageBlueprints.Design Stack(string name, int count)
		{
			VillageBlueprints.Design design = new VillageBlueprints.Design { Name = name };
			for (int i = 0; i < count; i++)
			{
				design.Parts.Add(new VillageBlueprints.Part { Prefab = ((i % 2 == 0) ? "piece_chest" : "piece_chest_blackmetal"), Position = new Vector3(0f, i, 0f), Rotation = Quaternion.identity });
			}
			return(design);
		}

		/// <summary>
		/// Puts a sign on the front of a chest of a stack
		/// </summary>
		/// <param name="design">The design, made by Stack</param>
		/// <param name="chest">The chest's place in the stack</param>
		/// <param name="job">The job the sign names</param>
		/// <returns>The sign</returns>
		private static VillageBlueprints.Part Label(VillageBlueprints.Design design, int chest, string job)
		{
			VillageBlueprints.Part sign = Sign("Chest: " + job, new Vector3(0.2f, chest + 0.6f, 0.8f));
			design.Parts.Add(sign);
			return(sign);
		}

		/// <summary>
		/// Checks that every building's chests have a name for each of their roles, and that chests sharing a name keep the
		/// same things
		/// </summary>
		[Fact]
		public void NamesEveryRole()
		{
			Assert.Equal(CityChests.Roles.Count, ChestSigns.Names.Count);
			foreach (KeyValuePair<string, CityChests.Kept[][]> building in CityChests.Roles)
			{
				string[] names = ChestSigns.Names[building.Key];
				Assert.Equal(building.Value.Length, names.Length);
				for (int i = 0; i < names.Length; i++)
				{
					CityChests.Kept[] keeps = building.Value[i];
					CityChests.Kept[] first = building.Value[System.Array.IndexOf(names, names[i])];
					Assert.Equal(System.Array.ConvertAll(first, (CityChests.Kept kept) => kept.Item + kept.Group + kept.Count), System.Array.ConvertAll(keeps, (CityChests.Kept kept) => kept.Item + kept.Group + kept.Count));
				}
			}
		}

		/// <summary>
		/// Checks that the chest signs in every city design have no mistakes
		/// </summary>
		[Fact]
		public void BlueprintsHaveNoMistakes()
		{
			List<string> errors = new List<string>();
			foreach (string resource in VillageBlueprints.ResourceNames(VillageBlueprints.CitiesFolder))
			{
				errors.AddRange(ChestSigns.Errors(VillageBlueprints.Parse(resource, VillageBlueprints.ReadResource(resource))));
			}
			Assert.True(errors.Count == 0, string.Join("\n", errors));
		}

		/// <summary>
		/// Checks that in a design with chest signs, the chests of caps and Tankards are black metal ones, since a
		/// reinforced chest is too small for what they start with
		/// </summary>
		/// <param name="name">The design's file name</param>
		/// <param name="job">The chests' job</param>
		[Theory]
		[InlineData("Weaver", "Caps")]
		[InlineData("Tavern", "Tankards")]
		public void SignedCapAndTankardChestsAreBlackMetal(string name, string job)
		{
			VillageBlueprints.Design design = CityLayoutTests.Design(name);
			if (!design.Parts.Exists((VillageBlueprints.Part part) => ChestSigns.JobOf(part) != null))
			{
				return;
			}
			foreach (KeyValuePair<VillageBlueprints.Part, CityStock.Chest> chest in CityStock.ChestsOf(design))
			{
				int role = ((chest.Value.Role != null) ? int.Parse(chest.Value.Role.Substring(chest.Value.Role.LastIndexOf(':') + 1)) : -1);
				if (role >= 0 && ChestSigns.Names[name][role] == job)
				{
					Assert.True(chest.Key.Prefab == "piece_chest_blackmetal", name + "'s \"Chest: " + job + "\" chest isn't black metal");
				}
			}
		}

		/// <summary>
		/// Checks which signs name a chest's job, whatever their case and spaces
		/// </summary>
		/// <param name="text">The sign's text</param>
		/// <param name="job">The job it names, or null for none</param>
		[Theory]
		[InlineData("Chest: Pantry", "Pantry")]
		[InlineData(" chest :  raw  lox meat ", "raw lox meat")]
		[InlineData("Chest:", null)]
		[InlineData("Pantry", null)]
		[InlineData("Music: Tavern", null)]
		public void ReadsJobs(string text, string job)
		{
			Assert.Equal(job, ChestSigns.JobOf(Sign(text, Vector3.zero)));
			Assert.Null(ChestSigns.JobOf(new VillageBlueprints.Part { Prefab = "piece_chest", Text = text }));
		}

		/// <summary>
		/// Checks that signs give stacked chests their jobs in any order, chests that share one taking its roles from the
		/// bottom up, and that a mirrored building's chests keep them
		/// </summary>
		[Fact]
		public void SignsGiveJobs()
		{
			VillageBlueprints.Design shop = Stack("Shop", 7);
			string[] jobs = { "Misc", "coins", "Treasure", "COINS", null, "Treasure", "Coins" };
			for (int i = 0; i < jobs.Length; i++)
			{
				if (jobs[i] != null)
				{
					Label(shop, i, jobs[i]);
				}
			}
			Assert.Empty(ChestSigns.Errors(shop));
			string[] roles = { "Shop:5", "Shop:2", "Shop:0", "Shop:3", null, "Shop:1", "Shop:4" };
			Dictionary<VillageBlueprints.Part, CityStock.Chest> chests = CityStock.ChestsOf(shop);
			for (int i = 0; i < roles.Length; i++)
			{
				CityStock.Chest chest = chests[shop.Parts[i]];
				Assert.Equal(roles[i], chest.Role);
				Assert.Equal(roles[i] == "Shop:2" || roles[i] == "Shop:3" || roles[i] == "Shop:4", chest.Treasury);
			}
			Assert.Empty(chests[shop.Parts[4]].Entries);
			foreach (KeyValuePair<VillageBlueprints.Part, CityStock.Chest> chest in CityStock.ChestsOf(BlueprintMirror.Mirrored(shop)))
			{
				Assert.Equal(chests[BlueprintMirror.DrawnOf(chest.Key)].Role, chest.Value.Role);
			}
		}

		/// <summary>
		/// Checks that the jobs no sign names go to the chests with no sign, in the order they stand, and any chests past
		/// the jobs get none
		/// </summary>
		[Fact]
		public void UnsignedChestsTakeTheOtherJobs()
		{
			VillageBlueprints.Design weaver = Stack("Weaver", 8);
			Label(weaver, 1, "Misc");
			Label(weaver, 4, "Linen Thread");
			Assert.Empty(ChestSigns.Errors(weaver));
			string[] roles = { "Weaver:1", "Weaver:5", "Weaver:2", "Weaver:3", "Weaver:0", "Weaver:4", null, null };
			Dictionary<VillageBlueprints.Part, CityStock.Chest> chests = CityStock.ChestsOf(weaver);
			for (int i = 0; i < roles.Length; i++)
			{
				Assert.Equal(roles[i], chests[weaver.Parts[i]].Role);
			}
		}

		/// <summary>
		/// Checks that chest signs aren't built, while the pole behind one and every other sign are
		/// </summary>
		[Fact]
		public void SignsAreNotBuilt()
		{
			VillageBlueprints.Design house = Stack("Jarl", 1);
			VillageBlueprints.Part sign = Label(house, 0, "Misc");
			VillageBlueprints.Part pole = new VillageBlueprints.Part { Prefab = "wood_pole", Position = sign.Position + Vector3.down * 0.2f, Rotation = Quaternion.identity };
			VillageBlueprints.Part other = Sign("Speak with the Jarl", new Vector3(3f, 1f, 0f));
			house.Parts.Add(pole);
			house.Parts.Add(other);
			CityPlan plan = new CityPlan();
			plan.AddDesign(house, Vector2.zero, 0f, 0f, -1, null);
			Assert.DoesNotContain(plan.Items, (CityPlan.Item item) => item.Part == sign);
			Assert.Contains(plan.Items, (CityPlan.Item item) => item.Part == pole);
			Assert.Contains(plan.Items, (CityPlan.Item item) => item.Part == other);
			Assert.Contains(plan.Items, (CityPlan.Item item) => item.Stock != null && item.Stock.Role == "Jarl:0");
		}

		/// <summary>
		/// Checks that each kind of mistake is reported with the building and the sign, and leaves the chests their jobs in
		/// the order they stand
		/// </summary>
		[Fact]
		public void ReportsMistakes()
		{
			VillageBlueprints.Design misspelled = Stack("Jarl", 2);
			Label(misspelled, 1, "Mics");
			VillageBlueprints.Design far = Stack("Jarl", 2);
			far.Parts.Add(Sign("Chest: Misc", new Vector3(4f, 0.5f, 0f)));
			VillageBlueprints.Design shared = Stack("Tavern", 4);
			Label(shared, 1, "Food");
			Label(shared, 1, "Tankards");
			VillageBlueprints.Design repeated = Stack("Jarl", 2);
			Label(repeated, 0, "Misc");
			Label(repeated, 1, "Misc");
			VillageBlueprints.Design missing = Stack("Tavern", 1);
			Label(missing, 0, "Food");
			VillageBlueprints.Design jobless = Stack("Player_House", 1);
			Label(jobless, 0, "Misc");
			KeyValuePair<VillageBlueprints.Design, string>[] mistakes =
			{
				new KeyValuePair<VillageBlueprints.Design, string>(misspelled, "\"Chest: Mics\" names none of its jobs"),
				new KeyValuePair<VillageBlueprints.Design, string>(far, "\"Chest: Misc\" has no chest within 1.5m"),
				new KeyValuePair<VillageBlueprints.Design, string>(shared, "\"Chest: Tankards\" is nearest the same chest as \"Chest: Food\""),
				new KeyValuePair<VillageBlueprints.Design, string>(repeated, "it has 2 \"Chest: Misc\" signs and needs 1"),
				new KeyValuePair<VillageBlueprints.Design, string>(missing, "it has 0 \"Chest: Tankards\" signs and needs 1"),
				new KeyValuePair<VillageBlueprints.Design, string>(jobless, "its chests have no jobs")
			};
			foreach (KeyValuePair<VillageBlueprints.Design, string> mistake in mistakes)
			{
				string error = Assert.Single(ChestSigns.Errors(mistake.Key));
				Assert.StartsWith(mistake.Key.Name + ": ", error);
				Assert.Contains(mistake.Value, error);
				if (mistake.Key != jobless)
				{
					Assert.Equal(mistake.Key.Name + ":0", CityStock.ChestsOf(mistake.Key)[mistake.Key.Parts[0]].Role);
				}
			}
		}
	}
}
