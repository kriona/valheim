using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of the events a village can have on a day - how likely it is each day, how long until it can happen again
	/// once it has, the biomes it happens in, the time of day it starts within, and what it does (see VillageEvents)
	/// </summary>
	internal class VillageEvent
	{
		/// <summary>
		/// The event's ID, for the console and its key on the village, and its name, for the log and debug text
		/// </summary>
		public readonly string Id;
		public readonly string Name;

		/// <summary>
		/// The chance it happens on a day, from 0 to 1, and how many days its cooldown lasts, counting the day it starts
		/// </summary>
		public readonly float Chance;
		public readonly int CooldownDays;

		/// <summary>
		/// The easiest and hardest biome of a village it happens in, by their indexes in VikingGear's tables
		/// </summary>
		public readonly int EasiestBiome;
		public readonly int HardestBiome;

		/// <summary>
		/// The biome given as the easiest and hardest of an event only cities have, which no village is in
		/// </summary>
		internal const int NoBiome = -1;

		/// <summary>
		/// The time of day its window opens and closes, from 0 at midnight to 1 - it starts at a time between them, and
		/// is missed when the window closes before it can start
		/// </summary>
		public readonly float WindowStart;
		public readonly float WindowEnd;

		/// <summary>
		/// On a farm's generator, the day the event last started
		/// </summary>
		public readonly int LastDayKey;

		/// <summary>
		/// A city's edition of an event - its chance a day, its cooldown, how many times a day a city rolls for it, each
		/// roll on its own, and the time of day its window opens and closes, or -1 for the village's window (see
		/// CITIES.md's Events)
		/// </summary>
		internal class CityEdition
		{
			public float Chance;
			public int CooldownDays;
			public int Rolls = 1;
			public float WindowStart = -1f;
			public float WindowEnd = -1f;
		}

		/// <summary>
		/// The event's city edition, whose numbers a city goes by in place of the village's whatever its biome, or null
		/// for an event a city has by the village's rules
		/// </summary>
		public CityEdition City;

		/// <summary>
		/// Checks whether it can start at a village now, and starts it, saying whether it did
		/// </summary>
		private readonly System.Func<Village, bool> canStart;
		private readonly System.Func<Village, bool> start;

		/// <summary>
		/// Describes an event
		/// </summary>
		/// <param name="id">Its ID</param>
		/// <param name="name">Its name</param>
		/// <param name="chance">The chance it happens on a day, from 0 to 1</param>
		/// <param name="cooldownDays">How many days its cooldown lasts</param>
		/// <param name="easiestBiome">The easiest biome it happens in</param>
		/// <param name="hardestBiome">The hardest biome it happens in</param>
		/// <param name="windowStart">The time of day its window opens</param>
		/// <param name="windowEnd">The time of day its window closes</param>
		/// <param name="canStart">Checks whether it can start at a village now, or null when it always can</param>
		/// <param name="start">Starts it at a village, returning false when it couldn't yet</param>
		public VillageEvent(string id, string name, float chance, int cooldownDays, int easiestBiome, int hardestBiome, float windowStart, float windowEnd, System.Func<Village, bool> canStart, System.Func<Village, bool> start)
		{
			Id = id;
			Name = name;
			Chance = chance;
			CooldownDays = cooldownDays;
			EasiestBiome = easiestBiome;
			HardestBiome = hardestBiome;
			WindowStart = windowStart;
			WindowEnd = windowEnd;
			LastDayKey = ("kriona.VikingVillages.eventLastDay." + id).GetStableHashCode();
			this.canStart = canStart;
			this.start = start;
		}

		/// <summary>
		/// Checks whether the event can start at a village now
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it can</returns>
		public bool CanStart(Village village)
		{
			return(canStart == null || canStart(village));
		}

		/// <summary>
		/// Starts the event at a village
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <returns>False when it couldn't start yet</returns>
		public bool Start(Village village)
		{
			return(start == null || start(village));
		}

		/// <summary>
		/// Gets the edition a village goes by - the city edition for a city when the event has one
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The city edition, or null for the village's rules</returns>
		public CityEdition EditionFor(Village village)
		{
			return((City != null && village.IsCity()) ? City : null);
		}

		/// <summary>
		/// Gets the chance the event happens at a village on a day
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The chance, from 0 to 1</returns>
		public float ChanceAt(Village village)
		{
			CityEdition city = EditionFor(village);
			return((city != null) ? city.Chance : Chance);
		}

		/// <summary>
		/// Gets how many days the event's cooldown lasts at a village
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The days</returns>
		public int CooldownAt(Village village)
		{
			CityEdition city = EditionFor(village);
			return((city != null) ? city.CooldownDays : CooldownDays);
		}

		/// <summary>
		/// Gets how many times a day a village rolls for the event
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The rolls</returns>
		public int RollsAt(Village village)
		{
			CityEdition city = EditionFor(village);
			return((city != null) ? Mathf.Max(1, city.Rolls) : 1);
		}

		/// <summary>
		/// Gets the time of day the event's window opens at a village
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The time of day, from 0 at midnight to 1</returns>
		public float WindowStartAt(Village village)
		{
			CityEdition city = EditionFor(village);
			return((city != null && city.WindowStart >= 0f) ? city.WindowStart : WindowStart);
		}

		/// <summary>
		/// Gets the time of day the event's window closes at a village
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The time of day, from 0 at midnight to 1</returns>
		public float WindowEndAt(Village village)
		{
			CityEdition city = EditionFor(village);
			return((city != null && city.WindowEnd >= 0f) ? city.WindowEnd : WindowEnd);
		}

		/// <summary>
		/// Checks whether the event happens in a village's biome - always for a city it has an edition for
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="biome">The village's biome, by its index in VikingGear's tables</param>
		/// <returns>True when it does</returns>
		public bool HappensAt(Village village, int biome)
		{
			return(EditionFor(village) != null || EventRules.InBiomes(biome, EasiestBiome, HardestBiome));
		}

		/// <summary>
		/// Gets the day the event last started at a village
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The day, or -1 when it never has</returns>
		public long LastDay(Village village)
		{
			return(village.Zdo.GetLong(LastDayKey, -1L));
		}
	}
}
