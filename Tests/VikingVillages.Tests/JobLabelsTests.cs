using System;
using System.Linq;
using System.Reflection;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the short names of what vikings are doing, shown under their names
	/// </summary>
	public class JobLabelsTests
	{
		/// <summary>
		/// Checks that every job a viking can do has a short name, so a new job doesn't show nothing under the name
		/// </summary>
		[Fact]
		public void EveryJobHasAShortName()
		{
			Type job = typeof(VillageLife).GetNestedType("Job", BindingFlags.NonPublic);
			Assert.NotNull(job);
			string[] jobs = typeof(VillageLife).GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public).Where((Type type) => !type.IsAbstract && job.IsAssignableFrom(type)).Select((Type type) => type.Name).ToArray();
			Assert.NotEmpty(jobs);
			foreach (string name in jobs)
			{
				Assert.True(JobLabels.Names.ContainsKey(name), name + " has no short name");
			}
		}

		/// <summary>
		/// Checks that a short name leaves out the detail of what the viking is doing
		/// </summary>
		[Fact]
		public void ShortNameLeavesOutTheDetail()
		{
			Assert.Equal("cook", JobLabels.For("CookJob", "Cook, fetching raw food from a chest 3.2m off", false));
			Assert.Equal("make arrows", JobLabels.For("ArrowJob", "Arrow (ArrowFlint)", false));
			Assert.Equal("deliver", JobLabels.For("DeliverJob", "Delivering (40 OnionSoup, 12 CookedLoxMeat, 3 chests left)", false));
		}

		/// <summary>
		/// Checks the jobs that go by more than one short name - sitting at the fire, slaughtering, spinning and a
		/// merchant trading
		/// </summary>
		[Fact]
		public void SomeJobsGoByWhatTheyreDoing()
		{
			Assert.Equal("warm up", JobLabels.For("GatherJob", "Warm up by fire, sitting", false));
			Assert.Equal("rest", JobLabels.For("GatherJob", "Rest inside, on a seat", false));
			Assert.Equal("sit by fire", JobLabels.For("GatherJob", "Sit by fire, standing", false));
			Assert.Equal("gather at fire", JobLabels.For("GatherJob", "Gather by fire, on the way", false));
			Assert.Equal("gather indoors", JobLabels.For("GatherJob", "Gather inside, sitting", false));
			Assert.Equal("gather at tavern", JobLabels.For("GatherJob", "Gather inside the tavern, standing", false));
			Assert.Equal("mind shop", JobLabels.For("MindShopJob", "Mind the Shop", false));
			Assert.Equal("mind tavern", JobLabels.For("MindShopJob", "Mind the Tavern, on the way", false));
			Assert.Equal("mind chapel", JobLabels.For("MindShopJob", "Mind the Chapel, sitting", false));
			Assert.Equal("sort chests", JobLabels.For("SortChestsJob", "Sorting the chests (24 TrophyLox)", false));
			Assert.Equal("stock shop wood", JobLabels.For("SortChestsJob", "Stocking a shop's wood (150 Wood)", false));
			Assert.Equal("fetch from farm", JobLabels.For("SortChestsJob", "Fetching from the farm (50 Onion)", false));
			Assert.Equal("take in pelts", JobLabels.For("SortChestsJob", "Taking in the farm's pelts and trophies (4 LoxPelt)", false));
			Assert.Equal("rest by fire", JobLabels.For("GatherJob", "Rest the night by fire, on a seat", false));
			Assert.Equal("slaughter", JobLabels.For("HuntJob", "Slaughter (food)", false));
			Assert.Equal("hunt", JobLabels.For("HuntJob", "Group hunt (DeerHide)", false));
			Assert.Equal("grind barley", JobLabels.For("MillJob", "Grinding 12/40 Barley at windmill", false));
			Assert.Equal("grind barley", JobLabels.For("MillJob", "Taking BarleyFlour out of windmill", false));
			Assert.Equal("spin flax", JobLabels.For("MillJob", "Spinning 3/40 Flax at piece_spinningwheel", false));
			Assert.Equal("smelt", JobLabels.For("SmeltJob", "Smelting 10/30 IronScrap at blastfurnace", false));
			Assert.Equal("trade", JobLabels.For("IdleJob", "Idle", true));
			Assert.Equal("", JobLabels.For("IdleJob", "Idle", false));
			Assert.Equal("guard trader", JobLabels.For("KeepByJob", "Keep by the trader", false));
		}

		/// <summary>
		/// Checks that a job another mod added goes by the name its mod gives it
		/// </summary>
		[Fact]
		public void AnAddedJobGoesByItsModsName()
		{
			Assert.Equal("make a toast", JobLabels.For("AddedJob", "make a toast", false));
		}

		/// <summary>
		/// Checks that a job with no short name shows nothing
		/// </summary>
		[Fact]
		public void UnknownJobShowsNothing()
		{
			Assert.Equal("", JobLabels.For("NoSuchJob", null, false));
		}
	}
}
