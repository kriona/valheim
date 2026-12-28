using System;
using System.Collections.Generic;
using System.Linq;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The village events other mods add (see VikingApi.AddEvent), rolled for along with the mod's own. Each is run so an
	/// exception in its mod's code reaches no other event
	/// </summary>
	internal class AddedEvents
	{
		/// <summary>
		/// Every event added
		/// </summary>
		public static readonly AddedEvents All = new AddedEvents();

		/// <summary>
		/// The events, in the order they were added
		/// </summary>
		public readonly List<VillageEvent> Events = new List<VillageEvent>();

		/// <summary>
		/// The IDs of the events whose mod's code failed, which don't happen again until the game restarts
		/// </summary>
		private readonly HashSet<string> broken = new HashSet<string>();

		/// <summary>
		/// Adds an event
		/// </summary>
		/// <param name="added">The event as its mod describes it</param>
		/// <param name="failed">Told of an exception its mod's code throws</param>
		/// <returns>Why it can't be added, or null once it's added</returns>
		public string Add(VikingEvent added, Action<Exception> failed)
		{
			string problem = Problem(added);
			if (problem != null)
			{
				return(problem);
			}
			Heightmap.Biome biomes = added.Biomes;
			bool inVillages = added.InVillages;
			bool inCities = added.InCities;
			string id = added.Id;
			Func<VikingVillage, bool> start = added.Start;
			VillageEvent happening = new VillageEvent(id, added.Name.Trim(), added.Chance, added.CooldownDays, 0, VikingGear.Biomes.Length - 1, added.WindowStart, added.WindowEnd, (Village village) => !broken.Contains(id), (Village village) => Start(id, start, VikingVillage.Of(village), failed));
			happening.Fits = (bool city, int biome) => !broken.Contains(id) && Fits(biomes, inVillages, inCities, city, VikingGear.Get(biome).Biome);
			Events.Add(happening);
			return(null);
		}

		/// <summary>
		/// Lists the events' IDs, for the server to compare with a joining player's (see AddedCheck)
		/// </summary>
		/// <returns>The IDs</returns>
		public List<string> Ids()
		{
			return(Events.ConvertAll((VillageEvent happening) => happening.Id));
		}

		/// <summary>
		/// Starts an event, leaving it out from then on when its mod's code fails
		/// </summary>
		/// <param name="id">The event's ID</param>
		/// <param name="start">Its mod's code</param>
		/// <param name="village">The village</param>
		/// <param name="failed">Told of an exception</param>
		/// <returns>True when it started</returns>
		internal bool Start(string id, Func<VikingVillage, bool> start, VikingVillage village, Action<Exception> failed)
		{
			try
			{
				return(start(village));
			}
			catch (Exception e)
			{
				broken.Add(id);
				failed(e);
				return(false);
			}
		}

		/// <summary>
		/// Checks whether an event happens at a kind of village
		/// </summary>
		/// <param name="biomes">The biomes it happens in</param>
		/// <param name="inVillages">Whether villages have it</param>
		/// <param name="inCities">Whether cities have it</param>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="biome">The village's biome</param>
		/// <returns>True when it does</returns>
		internal static bool Fits(Heightmap.Biome biomes, bool inVillages, bool inCities, bool city, Heightmap.Biome biome)
		{
			return((city ? inCities : inVillages) && (biomes & biome) != 0);
		}

		/// <summary>
		/// Finds what's wrong with an event
		/// </summary>
		/// <param name="added">The event</param>
		/// <returns>What's wrong, or null when it can be added</returns>
		private string Problem(VikingEvent added)
		{
			if (added == null)
			{
				return("there's no event");
			}
			if (string.IsNullOrEmpty(added.Id) || !added.Id.All((char letter) => char.IsLetterOrDigit(letter) || letter == '.' || letter == '-' || letter == '_'))
			{
				return("its ID can only have letters, digits, dots, dashes and underscores");
			}
			if (added.Id.IndexOf('.') <= 0)
			{
				// The mod's own events and the vv_event command's words have no dot, so an added one is never taken for them
				return("its ID needs your mod's name and a dot at the start, like mymod.feast");
			}
			if (Events.Exists((VillageEvent other) => string.Equals(other.Id, added.Id, StringComparison.OrdinalIgnoreCase)))
			{
				return("there's already an event with its ID");
			}
			if (string.IsNullOrWhiteSpace(added.Name))
			{
				return("it has no name");
			}
			if (added.Start == null)
			{
				return("nothing starts it");
			}
			if (!(added.Chance > 0f && added.Chance <= 1f))
			{
				return("its chance has to be above 0 and up to 1");
			}
			if (added.CooldownDays < 1)
			{
				return("its cooldown has to be at least 1 day");
			}
			if (!(added.WindowStart >= 0f && added.WindowStart < added.WindowEnd && added.WindowEnd <= 1f))
			{
				return("its window has to start before it ends, both from 0 to 1");
			}
			if ((!added.InVillages && !added.InCities) || !Array.Exists(VikingGear.Biomes, (BiomeGear gear) => (gear.Biome & added.Biomes) != 0))
			{
				return("no village could have it");
			}
			return(null);
		}
	}
}
