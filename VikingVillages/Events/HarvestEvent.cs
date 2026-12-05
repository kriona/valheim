namespace VikingVillages
{
	/// <summary>
	/// The Prepare for Harvest Festival event, which only cities have - the city prepares for a day, then holds the
	/// Harvest Festival once every viking is home, and cleans up the day after (see CityCelebration and EVENTS.md)
	/// </summary>
	internal static class HarvestEvent
	{
		/// <summary>
		/// The event's ID, for the console
		/// </summary>
		internal const string Id = "harvest";

		/// <summary>
		/// The chance it happens on a day at a city, and how many days its cooldown lasts
		/// </summary>
		internal const float Chance = 0.1f;
		internal const int CooldownDays = 6;

		/// <summary>
		/// The time of day it starts within - the morning
		/// </summary>
		internal const float StartFrom = 0.27f;
		internal const float StartUntil = 0.5f;

		/// <summary>
		/// The event, for cities alone - a biome range no village is in, with a city edition
		/// </summary>
		public static readonly VillageEvent Event = new VillageEvent(Id, CityCelebration.Describe(CityCelebration.Stage.PrepareHarvest), Chance, CooldownDays, VillageEvent.NoBiome, VillageEvent.NoBiome, StartFrom, StartUntil, CityCelebration.CanPrepareHarvest, CityCelebration.PrepareHarvest)
		{
			City = new VillageEvent.CityEdition { Chance = Chance, CooldownDays = CooldownDays }
		};
	}
}
