using Stage = VikingVillages.CityCelebration.Stage;
using Errand = VikingVillages.CityFestiveGear.Errand;
using Activity = VikingVillages.CitySchedule.Activity;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the Celebratory Caps, Tankards and Horn of Celebration a city's vikings take for its celebrations
	/// </summary>
	public class CityFestiveGearTests
	{
		/// <summary>
		/// Checks that only the vikings of the taverns and barracks fetch theirs while the city prepares, that everyone
		/// takes theirs on the day - the Jarl the Horn of Celebration at the Harvest Festival - and that the wedding party
		/// takes none, but the couple a Midsummer Crown each on the day
		/// </summary>
		[Fact]
		public void WantsGearByStage()
		{
			Assert.Equal(new[] { CityCrafts.Cap, CityCrafts.Tankard }, CityFestiveGear.Wanted(Stage.PrepareHarvest, true, false, false, false));
			Assert.Empty(CityFestiveGear.Wanted(Stage.PrepareHarvest, false, false, false, false));
			Assert.Equal(new[] { CityCrafts.Cap, CityCrafts.Tankard }, CityFestiveGear.Wanted(Stage.Harvest, false, false, false, false));
			Assert.Equal(new[] { CityCrafts.Cap, CityCrafts.Horn }, CityFestiveGear.Wanted(Stage.Harvest, false, true, false, false));
			Assert.Empty(CityFestiveGear.Wanted(Stage.PrepareWedding, true, false, true, true));
			Assert.Empty(CityFestiveGear.Wanted(Stage.Wedding, false, true, true, false));
			Assert.Equal(new[] { CityCrafts.Crown }, CityFestiveGear.Wanted(Stage.Wedding, true, false, true, true));
			Assert.Equal(new[] { CityCrafts.Cap, CityCrafts.Tankard }, CityFestiveGear.Wanted(Stage.Wedding, false, false, false, false));
			Assert.Empty(CityFestiveGear.Wanted(Stage.CleanUp, true, false, false, false));
		}

		/// <summary>
		/// Checks that gear is fetched while preparing in free time and the tavern's gathering, on the day as soon as the
		/// viking is up, and taken back in free time once the celebration is over
		/// </summary>
		[Fact]
		public void RunsErrandsInTheirTime()
		{
			Assert.Equal(Errand.Fetch, CityFestiveGear.ErrandFor(Stage.PrepareHarvest, true, false));
			Assert.Equal(Errand.None, CityFestiveGear.ErrandFor(Stage.PrepareHarvest, false, true));
			Assert.Equal(Errand.FetchNow, CityFestiveGear.ErrandFor(Stage.Harvest, true, false));
			Assert.Equal(Errand.Return, CityFestiveGear.ErrandFor(Stage.CleanUp, false, true));
			Assert.Equal(Errand.Return, CityFestiveGear.ErrandFor(Stage.None, false, true));
			Assert.Equal(Errand.None, CityFestiveGear.ErrandFor(Stage.CleanUp, false, false));
			Assert.True(CityFestiveGear.RunsAt(Errand.Fetch, Activity.Tavern));
			Assert.False(CityFestiveGear.RunsAt(Errand.Fetch, Activity.Work));
			Assert.True(CityFestiveGear.RunsAt(Errand.FetchNow, Activity.Work));
			Assert.False(CityFestiveGear.RunsAt(Errand.FetchNow, Activity.Sleep));
			Assert.True(CityFestiveGear.RunsAt(Errand.Return, Activity.Free));
			Assert.False(CityFestiveGear.RunsAt(Errand.Return, Activity.Tavern));
		}
	}
}
