using System;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the village events other mods add
	/// </summary>
	public class AddedEventsTests
	{
		/// <summary>
		/// Describes an event that can be added
		/// </summary>
		/// <param name="id">Its ID</param>
		/// <returns>The event</returns>
		private static VikingEvent Feast(string id = "mymod.feast")
		{
			return(new VikingEvent(id, "Feast", (VikingVillage village) => true));
		}

		/// <summary>
		/// Adds an event
		/// </summary>
		/// <param name="events">Where it's added</param>
		/// <param name="added">The event</param>
		/// <returns>Why it can't be added, or null</returns>
		private static string Add(AddedEvents events, VikingEvent added)
		{
			return(events.Add(added, (Exception e) => { }));
		}

		/// <summary>
		/// Checks an added event has what its mod set
		/// </summary>
		[Fact]
		public void AnEventKeepsWhatItsModSet()
		{
			AddedEvents events = new AddedEvents();
			VikingEvent feast = Feast();
			feast.Chance = 0.5f;
			feast.CooldownDays = 3;
			feast.WindowStart = 0.4f;
			feast.WindowEnd = 0.6f;
			feast.Biomes = Heightmap.Biome.Swamp | Heightmap.Biome.Plains;
			feast.InCities = false;
			Assert.Null(Add(events, feast));
			VillageEvent added = events.Events[0];
			Assert.Equal("mymod.feast", added.Id);
			Assert.Equal(0.5f, added.Chance);
			Assert.Equal(3, added.CooldownDays);
			Assert.Equal(0.4f, added.WindowStart);
			Assert.Equal(0.6f, added.WindowEnd);
			Assert.True(added.Fits(false, ResourceBook.Swamp));
			Assert.False(added.Fits(false, ResourceBook.BlackForest));
			Assert.False(added.Fits(true, ResourceBook.Swamp));
			Assert.Equal(new[] { "mymod.feast" }, events.Ids());
		}

		/// <summary>
		/// Checks an ID that isn't its mod's alone, or couldn't be typed or sent, is turned down
		/// </summary>
		/// <param name="id">The ID</param>
		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("feast")]
		[InlineData(".feast")]
		[InlineData("mymod.big feast")]
		[InlineData("mymod.feast,ball")]
		[InlineData("MYMOD.TAKEN")]
		public void AnIdThatCantBeUsedIsTurnedDown(string id)
		{
			AddedEvents events = new AddedEvents();
			Assert.Null(Add(events, Feast("mymod.taken")));
			Assert.NotNull(Add(events, Feast(id)));
			Assert.Single(events.Events);
		}

		/// <summary>
		/// Checks numbers no village could go by are turned down
		/// </summary>
		/// <param name="chance">The chance</param>
		/// <param name="cooldown">The cooldown</param>
		/// <param name="windowStart">The start of its window</param>
		/// <param name="windowEnd">The end of its window</param>
		/// <param name="fits">Whether it can be added</param>
		[Theory]
		[InlineData(1f, 1, 0f, 1f, true)]
		[InlineData(0f, 1, 0f, 1f, false)]
		[InlineData(10f, 1, 0f, 1f, false)]
		[InlineData(float.NaN, 1, 0f, 1f, false)]
		[InlineData(1f, 0, 0f, 1f, false)]
		[InlineData(1f, 1, 0.5f, 0.5f, false)]
		[InlineData(1f, 1, 0.9f, 0.1f, false)]
		[InlineData(1f, 1, -0.1f, 0.5f, false)]
		[InlineData(1f, 1, 0.5f, 1.1f, false)]
		[InlineData(1f, 1, float.NaN, 0.5f, false)]
		public void ItsNumbersAreChecked(float chance, int cooldown, float windowStart, float windowEnd, bool fits)
		{
			VikingEvent feast = Feast();
			feast.Chance = chance;
			feast.CooldownDays = cooldown;
			feast.WindowStart = windowStart;
			feast.WindowEnd = windowEnd;
			Assert.Equal(fits, Add(new AddedEvents(), feast) == null);
		}

		/// <summary>
		/// Checks an event no village could have, or with nothing to start it, is turned down
		/// </summary>
		[Fact]
		public void AnEventThatCouldNeverHappenIsTurnedDown()
		{
			AddedEvents events = new AddedEvents();
			Assert.NotNull(Add(events, null));
			Assert.NotNull(Add(events, new VikingEvent("mymod.feast", " ", (VikingVillage village) => true)));
			Assert.NotNull(Add(events, new VikingEvent("mymod.feast", "Feast", null)));
			VikingEvent atSea = Feast();
			atSea.Biomes = Heightmap.Biome.Ocean;
			Assert.NotNull(Add(events, atSea));
			VikingEvent nowhere = Feast();
			nowhere.InVillages = false;
			nowhere.InCities = false;
			Assert.NotNull(Add(events, nowhere));
			Assert.Empty(events.Events);
		}

		/// <summary>
		/// Checks an event whose mod's code fails is told of once and left out from then on, while others still happen
		/// </summary>
		[Fact]
		public void AnEventThatFailsIsLeftOut()
		{
			AddedEvents events = new AddedEvents();
			int failures = 0;
			Assert.Null(events.Add(new VikingEvent("mymod.broken", "Broken", (VikingVillage village) => throw new InvalidOperationException()), (Exception e) => failures++));
			Assert.Null(Add(events, Feast()));
			Assert.True(events.Events[0].CanStart(null));
			Assert.False(events.Events[0].Start(null));
			Assert.Equal(1, failures);
			Assert.False(events.Events[0].CanStart(null));
			Assert.False(events.Events[0].Fits(false, ResourceBook.Swamp));
			Assert.True(events.Events[1].CanStart(null));
			Assert.True(events.Events[1].Start(null));
		}
	}
}
