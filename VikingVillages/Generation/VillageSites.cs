using System.Collections.Generic;
using System.Diagnostics;
using BepInEx.Configuration;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Gives the world as many villages in each biome from the Meadows to the Plains as its setting asks for, on the
	/// server - counting the farms the world plans whose villages are of the biome, and adding farms to the world's plan
	/// of its locations for the rest, once its cities are picked
	/// </summary>
	/// <remarks>
	/// A new farm goes in a zone no one has been to, with no location planned, where the game would put one (see
	/// VillagePortalSites.FitsFarm) with its biome's own rules (see VillageSiteRules): where its village's biome is the
	/// one it's for, at least CityGap from every city and FarmGap from every other farm, the game's own included, and on a
	/// village spot (see FarmSpawns.VillageSpot), which is how it's told from the game's. When none of the spots looked
	/// at is as even as the game puts a farm on, it goes on the flattest found within the biome's looser limit.
	/// The first Meadows farm goes near the world's start, where new players will find it (see NearSearch).
	/// The spots are looked at a few milliseconds a frame, so the server doesn't stall. A setting raised adds the rest,
	/// and one lowered takes no village away
	/// </remarks>
	internal static class VillageSites
	{
		/// <summary>
		/// How far a new farm keeps from every city, in meters
		/// </summary>
		internal const float CityGap = 1000f;

		/// <summary>
		/// How far a new farm keeps from every other farm the world plans, the game's abandoned farms and the villages
		/// both, in meters - the game's own spacing keeps farms only a zone or two apart
		/// </summary>
		internal const float FarmGap = 500f;

		/// <summary>
		/// Milliseconds a frame spent looking at spots
		/// </summary>
		private const double FrameBudget = 4.0;

		/// <summary>
		/// The settings for how many villages the world has in each biome, by biome
		/// </summary>
		private static readonly Dictionary<Heightmap.Biome, ConfigEntry<int>> wanted = new Dictionary<Heightmap.Biome, ConfigEntry<int>>();

		/// <summary>
		/// The settings' values the world was last given its villages for, or null before it has been - and while it's
		/// being given them, the values it's being given them for
		/// </summary>
		private static string doneFor;
		private static string doingFor;

		/// <summary>
		/// The searches for the biomes that still need farms, the one being worked on first, or null while none are going
		/// </summary>
		private static List<Search> queue;

		/// <summary>
		/// Where the world's cities and farms stand, seen from above, while the searches go - the farms added to as each
		/// is placed
		/// </summary>
		private static List<Vector2> cities;
		private static List<Vector2> farms;

		/// <summary>
		/// Whether the world's cities and villages are still being placed, on the server, so a list of them isn't whole
		/// yet
		/// </summary>
		internal static bool Placing
		{
			get
			{
				return(!CitySites.Done || queue != null || doneFor == null);
			}
		}

		/// <summary>
		/// The search for one biome's farms - how many it still needs, and for the farm being looked for, its location,
		/// the zones drawn and why each spot looked at was turned down
		/// </summary>
		private sealed class Search
		{
			public Heightmap.Biome Biome;
			public VillageSiteRules.Rules Rules;
			public int Left;
			public int Placed;
			public ZoneSystem.ZoneLocation Location;
			public HashSet<Vector2s> Drawn;
			public int Draws;
			public PortalSiteTally Tally;

			/// <summary>
			/// Where to look for a farm near the world's start, or null when it can go anywhere
			/// </summary>
			public NearSearch Near;
		}

		/// <summary>
		/// The zones to look at for the Meadows farm near the world's start, nearest first. Each ring around the start
		/// (see VillageSiteRules.FirstRings) is looked through before the next, so its flattest spot is fallen back on
		/// before an even one farther out
		/// </summary>
		private sealed class NearSearch
		{
			public Vector2 Start;
			public List<Vector2s> Zones;
			public int Next;
			public int Ring;

			/// <summary>
			/// Gets how far a zone's middle is from the world's start
			/// </summary>
			/// <param name="zone">The zone</param>
			/// <returns>The distance, in meters</returns>
			public float Distance(Vector2s zone)
			{
				Vector3 middle = ZoneSystem.GetZonePos(zone);
				return(Vector2.Distance(new Vector2(middle.x, middle.z), Start));
			}
		}

		/// <summary>
		/// Binds the settings for how many villages the world has in each biome
		/// </summary>
		/// <param name="config">The plugin's config</param>
		/// <param name="section">The section they go in</param>
		public static void Bind(ConfigFile config, string section)
		{
			foreach (Heightmap.Biome biome in VillageSiteRules.Biomes)
			{
				string name = BiomeName(biome);
				string key = name.Replace(" ", "") + "Villages";
				string description = "How many villages the world has in the " + name + ". They're added where no one has been, and lowering it takes no village away";
				wanted[biome] = config.Bind(section, key, 10, new ConfigDescription(description, new AcceptableValueRange<int>(0, 100)));
			}
		}

		/// <summary>
		/// Forgets the world's villages as the world is left, or the mod is turned off, so they're counted again
		/// </summary>
		public static void Forget()
		{
			doneFor = null;
			doingFor = null;
			queue = null;
			cities = null;
			farms = null;
		}

		/// <summary>
		/// Adds the farms the world needs, on the server, once its cities are picked - counting the farms it plans in each
		/// biome whenever the settings change, then looking at spots for the rest a few milliseconds a frame - call it
		/// from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null || !ZoneSystem.instance.LocationsGenerated || WorldGenerator.instance == null || !ServerCheck.Active || !CitySites.Done || wanted.Count == 0)
			{
				return;
			}
			if (queue == null)
			{
				string values = Values();
				if (values == doneFor)
				{
					return;
				}
				Start(values);
				if (queue == null)
				{
					return;
				}
			}
			long until = Stopwatch.GetTimestamp() + (long)(FrameBudget * Stopwatch.Frequency / 1000.0);
			while (queue.Count > 0 && Stopwatch.GetTimestamp() < until)
			{
				Try(queue[0]);
			}
			if (queue.Count == 0)
			{
				Plugin.Log.LogInfo("The world plans " + Describe(CountVillages()));
				doneFor = doingFor;
				queue = null;
				cities = null;
				farms = null;
			}
		}

		/// <summary>
		/// Gets the settings' values as one string, to tell when they change
		/// </summary>
		/// <returns>The values</returns>
		private static string Values()
		{
			List<string> values = new List<string>();
			foreach (Heightmap.Biome biome in VillageSiteRules.Biomes)
			{
				values.Add(wanted[biome].Value.ToString());
			}
			return(string.Join(",", values));
		}

		/// <summary>
		/// Counts the farms the world plans in each biome and starts a search for each biome with fewer than its setting
		/// asks for, leaving none going when every biome has enough
		/// </summary>
		/// <param name="values">The settings' values, as Values gives them</param>
		private static void Start(string values)
		{
			Dictionary<Heightmap.Biome, int> have = CountVillages();
			List<Search> searches = new List<Search>();
			foreach (Heightmap.Biome biome in VillageSiteRules.Biomes)
			{
				int needed = VillageSiteRules.Needed(wanted[biome].Value, have[biome]);
				if (needed > 0)
				{
					searches.Add(new Search { Biome = biome, Rules = VillageSiteRules.For(biome), Left = needed });
				}
			}
			if (searches.Count == 0)
			{
				doneFor = values;
				Plugin.Log.LogInfo("The world plans " + Describe(have) + ", as many as it needs");
				return;
			}
			if (VillagePortalSites.RandomFarm() == null)
			{
				doneFor = values;
				Plugin.Log.LogWarning("The game has no farms to place, so the world gets no more villages");
				return;
			}
			cities = CitySites.All().ConvertAll((ZDO zdo) => new Vector2(zdo.GetPosition().x, zdo.GetPosition().z));
			farms = new List<Vector2>();
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				if (FarmSpawns.IsFarm(instance.m_location))
				{
					farms.Add(new Vector2(instance.m_position.x, instance.m_position.z));
				}
			}
			foreach (Search search in searches)
			{
				Restart(search);
				if (search.Biome == Heightmap.Biome.Meadows)
				{
					search.Near = NearStart();
				}
			}
			queue = searches;
			doingFor = values;
			Plugin.Log.LogInfo("The world plans " + Describe(have) + " - adding " + string.Join(", ", searches.ConvertAll((Search search) => search.Left + " " + BiomeName(search.Biome))));
		}

		/// <summary>
		/// Lists the zones to look at for a Meadows farm near the world's start, nearest first
		/// </summary>
		/// <returns>The search, or null when the world has no start or already plans a Meadows village within reach of
		/// it</returns>
		private static NearSearch NearStart()
		{
			if (!StartClearance.FindStart(out ZoneSystem.LocationInstance start))
			{
				return(null);
			}
			float reach = VillageSiteRules.FirstRings[VillageSiteRules.FirstRings.Length - 1];
			if (FarmSpawns.PlannedFarms().Exists((Vector3 farm) => Utils.DistanceXZ(farm, start.m_position) <= reach && VillageCooking.GameBiomeAt(farm) == Heightmap.Biome.Meadows))
			{
				return(null);
			}
			NearSearch near = new NearSearch { Start = new Vector2(start.m_position.x, start.m_position.z), Zones = new List<Vector2s>() };
			Vector2s middle = ZoneSystem.GetZone(start.m_position);
			int side = Mathf.CeilToInt(reach / ZoneSystem.c_ZoneSize) + 1;
			for (int i = -side; i <= side; i++)
			{
				for (int j = -side; j <= side; j++)
				{
					Vector2s zone = new Vector2s(middle.x + i, middle.y + j);
					if (VillageSiteRules.FirstRing(near.Distance(zone)) >= 0)
					{
						near.Zones.Add(zone);
					}
				}
			}
			near.Zones.Sort((Vector2s a, Vector2s b) => near.Distance(a).CompareTo(near.Distance(b)));
			return(near);
		}

		/// <summary>
		/// Starts looking for a biome's next farm afresh, with one of the game's farm locations picked at random
		/// </summary>
		/// <param name="search">The biome's search</param>
		private static void Restart(Search search)
		{
			search.Location = VillagePortalSites.RandomFarm();
			search.Drawn = new HashSet<Vector2s>();
			search.Draws = 0;
			search.Tally = new PortalSiteTally();
		}

		/// <summary>
		/// Looks at the next spot for a biome's farm - placing the farm there when it will do, or once enough spots have
		/// been looked at, on the flattest kept to fall back on, or giving up on the biome when there's none
		/// </summary>
		/// <param name="search">The biome's search</param>
		private static void Try(Search search)
		{
			if (search.Near != null)
			{
				TryNear(search);
				return;
			}
			PortalSiteTally tally = search.Tally;
			if (search.Draws >= VillagePortalSites.SiteDraws || tally.Tried >= VillagePortalSites.SiteTries)
			{
				if (tally.HasFallback)
				{
					PlaceFallback(search);
					return;
				}
				Plugin.Log.LogWarning("Found room for only " + search.Placed + " of the " + (search.Placed + search.Left) + " " + BiomeName(search.Biome) + " villages the world needed - " + tally.Describe("spots where no one has been"));
				queue.Remove(search);
				return;
			}
			search.Draws++;
			VillagePortalSites.DrawZone(search.Biome, null, out Vector2s zone);
			if (search.Drawn.Add(zone))
			{
				Look(search, zone);
			}
		}

		/// <summary>
		/// Looks at the next zone out from the world's start for the farm near it - at the end of each ring, placing the
		/// farm on the flattest spot kept to fall back on, if any, and after the last ring, leaving the farm to go
		/// anywhere in its biome
		/// </summary>
		/// <param name="search">The Meadows' search</param>
		private static void TryNear(Search search)
		{
			NearSearch near = search.Near;
			bool over = near.Next >= near.Zones.Count;
			if (over || VillageSiteRules.FirstRing(near.Distance(near.Zones[near.Next])) > near.Ring)
			{
				if (search.Tally.HasFallback)
				{
					PlaceFallback(search);
				}
				else if (over)
				{
					Plugin.Log.LogWarning("Found no room for a village near the world's start - " + search.Tally.Describe("spots"));
					search.Near = null;
					Restart(search);
				}
				else
				{
					near.Ring++;
				}
				return;
			}
			Look(search, near.Zones[near.Next++]);
		}

		/// <summary>
		/// Places a biome's farm on the flattest spot kept to fall back on
		/// </summary>
		/// <param name="search">The biome's search</param>
		private static void PlaceFallback(Search search)
		{
			PortalSiteTally tally = search.Tally;
			Place(search, tally.Fallback, ", on ground rising and falling " + tally.FallbackDelta.ToString("F1") + "m, the flattest of " + tally.Count(PortalSiteTally.Reason.TerrainDelta) + " spots over the " + search.Location.m_maxTerrainDelta.ToString("F1") + "m the game allows");
		}

		/// <summary>
		/// Looks at a zone for a biome's farm, placing the farm there when it will do, or else noting why it won't and
		/// keeping the spot to fall back on when it's only too uneven
		/// </summary>
		/// <param name="search">The biome's search</param>
		/// <param name="zone">The zone</param>
		private static void Look(Search search, Vector2s zone)
		{
			PortalSiteTally tally = search.Tally;
			tally.Tried++;
			if (Utils.LengthXZ(ZoneSystem.GetZonePos(zone)) > VillagePortalSites.WorldReach)
			{
				tally.Add(PortalSiteTally.Reason.WorldEdge);
				return;
			}
			if (ZoneSystem.instance.IsZoneGenerated(zone))
			{
				tally.Add(PortalSiteTally.Reason.ZoneGenerated);
				return;
			}
			if (ZoneSystem.instance.m_locationInstances.ContainsKey(zone))
			{
				tally.Add(PortalSiteTally.Reason.ZoneHasLocation);
				return;
			}
			ZoneSystem.ZoneLocation location = search.Location;
			float radius = Mathf.Max(location.m_exteriorRadius, location.m_interiorRadius);
			// Moved before it's checked, so the checks are of where the farm will stand - half a meter at most, which keeps
			// it in its zone, since the point is drawn the farm's radius in from the zone's edge
			Vector3 spot = FarmSpawns.VillageSpot(ZoneSystem.GetRandomPointInZone(zone, radius));
			PortalSiteTally.Reason reason = Fits(search, ref spot, out float delta);
			if (reason == PortalSiteTally.Reason.None)
			{
				Place(search, spot, "");
				return;
			}
			if (reason != PortalSiteTally.Reason.TerrainDelta)
			{
				tally.Add(reason);
				return;
			}
			tally.AddUneven(delta, location.m_maxTerrainDelta);
			if (delta >= location.m_minTerrainDelta && tally.BeatsFallback(delta, search.Rules.LooseDelta) && PastDelta(location, spot) == PortalSiteTally.Reason.None)
			{
				tally.Offer(spot, delta, search.Rules.LooseDelta);
			}
		}

		/// <summary>
		/// Checks whether a biome's farm can stand at a spot, the way the game checks a spot for a location, with the
		/// biome's rules - its village's biome, the part of the biome, away from the world's start, every city, every
		/// other farm and the Mistlands, its height above the water, whether a farm near the start can be walked to from
		/// there and how much the ground rises and falls across it, then the checks after that (see PastDelta) - giving the
		/// first check it fails, for the log
		/// </summary>
		/// <param name="search">The biome's search</param>
		/// <param name="spot">The spot, put at the ground's height</param>
		/// <param name="delta">How much the ground rises and falls across it, in meters, or 0 when it was turned down
		/// before that was looked at</param>
		/// <returns>The check it failed, or None when it can</returns>
		private static PortalSiteTally.Reason Fits(Search search, ref Vector3 spot, out float delta)
		{
			delta = 0f;
			ZoneSystem.ZoneLocation location = search.Location;
			if (!VillagePortalSites.InBiome(spot, search.Biome))
			{
				return(PortalSiteTally.Reason.Biome);
			}
			if (search.Rules.BiomeArea && (location.m_biomeArea & WorldGenerator.instance.GetBiomeArea(spot)) == 0)
			{
				return(PortalSiteTally.Reason.BiomeArea);
			}
			if (StartClearance.NearStart(spot))
			{
				return(PortalSiteTally.Reason.NearStart);
			}
			Vector2 seen = new Vector2(spot.x, spot.z);
			if (!VillageSiteRules.FarFrom(seen, cities, CityGap))
			{
				return(PortalSiteTally.Reason.NearCity);
			}
			if (!VillageSiteRules.FarFrom(seen, farms, ((search.Near != null) ? VillageSiteRules.FirstFarmGap : FarmGap)))
			{
				return(PortalSiteTally.Reason.NearFarm);
			}
			if (VillageSiteRules.NearMistlands(spot))
			{
				return(PortalSiteTally.Reason.NearMistlands);
			}
			spot.y = WorldGenerator.instance.GetHeight(spot.x, spot.z);
			float altitude = spot.y - ZoneSystem.instance.m_waterLevel;
			if (altitude < VillageSiteRules.Altitude(search.Rules.MinAltitude, location.m_minAltitude) || altitude > VillageSiteRules.Altitude(search.Rules.MaxAltitude, location.m_maxAltitude))
			{
				return(PortalSiteTally.Reason.Altitude);
			}
			if (search.Near != null && !VillageSiteRules.CanWalk(search.Near.Start, seen, (float x, float z) => WorldGenerator.instance.GetHeight(x, z) - ZoneSystem.instance.m_waterLevel))
			{
				return(PortalSiteTally.Reason.AcrossWater);
			}
			delta = VillagePortalSites.TerrainDelta(location, spot, search.Rules.LooseDelta);
			if (delta > location.m_maxTerrainDelta || delta < location.m_minTerrainDelta)
			{
				return(PortalSiteTally.Reason.TerrainDelta);
			}
			return(PastDelta(location, spot));
		}

		/// <summary>
		/// Checks what's left once a spot's ground is even enough - away from similar locations
		/// </summary>
		/// <param name="location">The farm's location</param>
		/// <param name="spot">The spot</param>
		/// <returns>The check it failed, or None when it can</returns>
		private static PortalSiteTally.Reason PastDelta(ZoneSystem.ZoneLocation location, Vector3 spot)
		{
			if (VillagePortalSites.NearSimilar(location, spot))
			{
				return(PortalSiteTally.Reason.NearSimilar);
			}
			return(PortalSiteTally.Reason.None);
		}

		/// <summary>
		/// Adds a biome's farm to the world's plan of its locations at a spot, and goes on to the biome's next farm, or to
		/// the next biome once it has them all
		/// </summary>
		/// <param name="search">The biome's search</param>
		/// <param name="spot">The spot, on the ground</param>
		/// <param name="note">What's said of the spot after where it is, for the log</param>
		private static void Place(Search search, Vector3 spot, string note)
		{
			ZoneSystem.instance.RegisterLocation(search.Location, spot, false);
			farms.Add(new Vector2(spot.x, spot.z));
			search.Left--;
			search.Placed++;
			if (search.Near != null)
			{
				note = ", " + Vector2.Distance(search.Near.Start, new Vector2(spot.x, spot.z)).ToString("F0") + "m from the world's start" + note;
				search.Near = null;
			}
			Plugin.Log.LogInfo("Added the farm " + search.Location.m_prefabName + " at " + Coords.Of(spot) + " for a " + BiomeName(search.Biome) + " village" + note + ", after looking at " + search.Tally.Tried + " spots");
			if (search.Left <= 0)
			{
				queue.Remove(search);
				return;
			}
			Restart(search);
		}

		/// <summary>
		/// Counts the farms the world plans whose villages are of each biome a village can be added in, leaving out the
		/// game's own, which are left abandoned
		/// </summary>
		/// <returns>How many, by biome</returns>
		private static Dictionary<Heightmap.Biome, int> CountVillages()
		{
			Dictionary<Heightmap.Biome, int> counts = new Dictionary<Heightmap.Biome, int>();
			foreach (Heightmap.Biome biome in VillageSiteRules.Biomes)
			{
				counts[biome] = 0;
			}
			foreach (Vector3 farm in FarmSpawns.PlannedFarms())
			{
				Heightmap.Biome biome = VillageCooking.GameBiomeAt(farm);
				if (counts.ContainsKey(biome))
				{
					counts[biome]++;
				}
			}
			return(counts);
		}

		/// <summary>
		/// Describes how many villages the world plans in each biome, for the log - like "12 villages - 10 Meadows, 2
		/// Black Forest"
		/// </summary>
		/// <param name="counts">How many, by biome</param>
		/// <returns>The description</returns>
		private static string Describe(Dictionary<Heightmap.Biome, int> counts)
		{
			int total = 0;
			List<string> parts = new List<string>();
			foreach (Heightmap.Biome biome in VillageSiteRules.Biomes)
			{
				total += counts[biome];
				parts.Add(counts[biome] + " " + BiomeName(biome));
			}
			return(total + " villages up to the Plains - " + string.Join(", ", parts));
		}

		/// <summary>
		/// Gets a biome's name, like Black Forest
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <returns>The name</returns>
		internal static string BiomeName(Heightmap.Biome biome)
		{
			return(VikingGear.BiomeName(VikingGear.IndexOf(biome)));
		}
	}
}
