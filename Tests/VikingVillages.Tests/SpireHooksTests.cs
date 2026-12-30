using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the quest that flies to the Mistlands' rock spires for a hook
	/// </summary>
	public class SpireHooksTests
	{
		/// <summary>
		/// How many searches a test of the odds rolls
		/// </summary>
		private const int Searches = 20000;

		/// <summary>
		/// Makes the chest on top of a rock spire, by the game's drops - 3 or 4 different items of 8
		/// </summary>
		/// <returns>What it holds</returns>
		private static LootTable SpireChest()
		{
			LootTable chest = new LootTable { Picks = true, PicksMin = 3, PicksMax = 4, OneOfEach = true };
			chest.Drops.Add(new LootDrop { Item = "Coins", Min = 12, Max = 54, Weight = 1f });
			chest.Drops.Add(new LootDrop { Item = "ArrowNeedle", Min = 5, Max = 10, Weight = 1f });
			chest.Drops.Add(new LootDrop { Item = "THSwordWood", Min = 1, Max = 1, Weight = 0.1f });
			chest.Drops.Add(new LootDrop { Item = SpireHooks.Hook, Min = 1, Max = 1, Weight = 0.5f });
			chest.Drops.Add(new LootDrop { Item = "Upgrader4Armor", Min = 1, Max = 1, Weight = 0.05f });
			chest.Drops.Add(new LootDrop { Item = "Upgrader4Weapon", Min = 1, Max = 1, Weight = 0.025f });
			chest.Drops.Add(new LootDrop { Item = "Upgrader5Armor", Min = 1, Max = 1, Weight = 0.02f });
			chest.Drops.Add(new LootDrop { Item = "Upgrader5Weapon", Min = 1, Max = 1, Weight = 0.01f });
			return(chest);
		}

		/// <summary>
		/// Makes a table that always gives one of an item
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The table</returns>
		private static LootTable Always(string item)
		{
			LootTable table = new LootTable { Picks = false };
			table.Drops.Add(new LootDrop { Item = item, Min = 1, Max = 1, Chance = 1f });
			return(table);
		}

		/// <summary>
		/// Checks that nearly every quest brings home a hook, from one or two spires as a rule
		/// </summary>
		[Fact]
		public void NearlyEveryFlightFindsAHook()
		{
			System.Random rng = new System.Random(7);
			LootTable chest = SpireChest();
			int hooks = 0;
			int spires = 0;
			for (int i = 0; i < Searches; i++)
			{
				Dictionary<string, int> rolled = new Dictionary<string, int>();
				spires += SpireHooks.Search(chest, new LootTable(), rng, rolled, out int guards);
				hooks += (rolled.ContainsKey(SpireHooks.Hook) ? 1 : 0);
			}
			Assert.InRange(hooks / (float)Searches, 0.97f, 0.995f);
			Assert.InRange(spires / (float)Searches, 1.4f, 1.7f);
		}

		/// <summary>
		/// Checks that the search stops at the first hook, with a seeker killed at every chest opened
		/// </summary>
		[Fact]
		public void StopsAtTheFirstHook()
		{
			for (int seed = 0; seed < 200; seed++)
			{
				Dictionary<string, int> rolled = new Dictionary<string, int>();
				int spires = SpireHooks.Search(Always(SpireHooks.Hook), Always("Mandible"), new System.Random(seed), rolled, out int guards);
				Assert.InRange(spires, 1, SpireHooks.MostSpires);
				Assert.InRange(guards, 0, 1);
				Assert.Equal(guards, (rolled.TryGetValue(SpireHooks.Hook, out int hooks) ? hooks : 0));
				Assert.Equal(guards, (rolled.TryGetValue("Mandible", out int drops) ? drops : 0));
			}
		}

		/// <summary>
		/// Checks that a search with no hook to find gives up after the most spires
		/// </summary>
		[Fact]
		public void GivesUpAfterTheMostSpires()
		{
			for (int seed = 0; seed < 50; seed++)
			{
				Dictionary<string, int> rolled = new Dictionary<string, int>();
				Assert.Equal(SpireHooks.MostSpires, SpireHooks.Search(Always("Coins"), new LootTable(), new System.Random(seed), rolled, out int guards));
				Assert.InRange(guards, 0, SpireHooks.MostSpires);
			}
		}

		/// <summary>
		/// Checks that a harbor flies for a hook with a valkyrie home, and raids an infested mine for one without
		/// </summary>
		[Fact]
		public void AHarborWithNoValkyrieRaidsAMineInstead()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			VillageHoldings holdings = new VillageHoldings { Biome = ResourceBook.Mistlands };
			holdings.Put(ResourceBook.Circlet, 1);
			PlanStep raid = ResourcePlanner.OneMore(book, holdings, SpireHooks.Hook);
			Assert.Equal(StepKind.Quest, raid.Kind);
			Assert.Equal(QuestKind.RaidInfestedMines, raid.Quest);
			holdings.AddStation(HarborValkyries.Station, 1);
			PlanStep flight = ResourcePlanner.OneMore(book, holdings, SpireHooks.Hook);
			Assert.Equal(StepKind.Quest, flight.Kind);
			Assert.Equal(QuestKind.FetchHook, flight.Quest);
		}

		/// <summary>
		/// Checks that one Adventurer goes, to a rock spire in the Mistlands, and that it's quick
		/// </summary>
		[Fact]
		public void OneAdventurerGoes()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			QuestRule rule = book.RuleOf(QuestKind.FetchHook);
			Assert.Equal(1, rule.VikingsFor(ResourceBook.Mistlands));
			Assert.Equal(1, rule.MostFor(ResourceBook.Mistlands));
			Assert.True(CityQuests.Goes(QuestKind.FetchHook, CityProfessions.Profession.Adventurer));
			Assert.False(CityQuests.Goes(QuestKind.FetchHook, CityProfessions.Profession.Forager));
			Assert.False(NPCQuests.Allows(QuestKind.FetchHook));
			Assert.Contains(QuestTargets.LocationOf(QuestKind.FetchHook), "Mistlands_RockSpire1".ToLowerInvariant());
			Assert.Equal(ResourceBook.Mistlands, QuestTargets.BiomeOf(QuestKind.FetchHook, SpireHooks.Hook, ResourceBook.Mistlands));
			Assert.InRange(QuestRules.ActiveSeconds(QuestKind.FetchHook) + (SpireHooks.MostSpires - 1) * SpireHooks.NextSeconds, 120f, 400f);
		}

		/// <summary>
		/// Checks that it's the one quest that only flies, and that its flight goes in one line at a valkyrie's speed
		/// </summary>
		[Fact]
		public void ItOnlyFlies()
		{
			Assert.True(QuestFlight.OnlyFlies(QuestKind.FetchHook));
			Assert.True(QuestFlight.CanFly(QuestKind.FetchHook, true));
			Assert.False(QuestFlight.OnlyFlies(QuestKind.RaidInfestedMines));
			Assert.False(QuestFlight.OnlyFlies(QuestKind.Hunt));
			Vector3 home = new Vector3(4000f, 32f, -2500f);
			Vector3 spire = home + new Vector3(1500f, 60f, 0f);
			TravelPlanner.Answer flight = QuestFlight.Fly(home, spire);
			Assert.True(flight.Found);
			Assert.Equal(spire, flight.Destination);
			Assert.Equal(1500f / TravelTime.FlySpeed, flight.Seconds, 1);
			Assert.Equal("air", TravelPlanner.DescribeRoad(flight.Road));
		}
	}
}
