using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Picks where a world's cities go, on the server, once the world's locations are planned - open, fairly level
	/// Plains ground big enough for a city, its moat and both farms, spread out, away from the world's start and every
	/// other location - and saves a city's anchor at each, for the city to be built once its ground loads around a
	/// player (see CityBuilder)
	/// </summary>
	/// <remarks>
	/// The spots are tried TriesPerFrame at a time each frame, so the server doesn't stall. A spot whose ground has never
	/// been generated is tried first; with none left, one on ground already generated with nothing players built near
	/// it. A world that already has a city has its cities, and none are added
	/// </remarks>
	internal static class CitySites
	{
		/// <summary>
		/// How many cities a world gets
		/// </summary>
		internal const int CityCount = 3;

		/// <summary>
		/// How far from its plaza a city's ground reaches - its walls, moat and farms - and how far its walls reach, in
		/// meters. Its ground reaches 87.5 meters past its walls, and the largest of the layouts reach 152.5 and 67, which
		/// leaves room for the buildings' blueprints to grow
		/// </summary>
		internal const float SiteReach = 190f;
		internal const float WalledReach = 102.5f;

		/// <summary>
		/// The most the ground can rise and fall across where a city's walls go and across the whole of its ground, in
		/// meters, how far above the water all of its ground has to be, and how far apart the ground is checked
		/// </summary>
		internal const float WalledRise = 6f;
		internal const float SiteRise = 10f;
		internal const float AboveWater = 1f;
		internal const float SampleStep = 10f;

		/// <summary>
		/// How far a city keeps from the world's start, every other location and another city, past its own ground, in
		/// meters
		/// </summary>
		private const float StartGap = 300f;
		private const float LocationGap = 30f;
		internal const float CityGap = 1500f;

		/// <summary>
		/// How many spots are tried in all, and each frame, and how many of them have to be on ground never generated
		/// before ground already generated is tried
		/// </summary>
		private const int Tries = 40000;
		private const int TriesPerFrame = 100;
		private const int UngeneratedTries = 30000;

		/// <summary>
		/// How far from the world's middle a city can go, in meters - short of the world's edge
		/// </summary>
		internal const float WorldReach = WorldGenerator.worldSize - 500f;

		/// <summary>
		/// Whether this server has looked at this world's cities yet, how many spots it has tried, and the spots picked
		/// so far
		/// </summary>
		private static bool done;
		private static int tried;
		private static readonly List<Vector3> picked = new List<Vector3>();

		/// <summary>
		/// The Stopwatch time the search has taken - in all and in its slowest frame - and how many frames it has run
		/// </summary>
		private static long searchTicks;
		private static long searchWorst;
		private static int searchFrames;

		/// <summary>
		/// Forgets this world's cities as the world is left
		/// </summary>
		public static void Forget()
		{
			done = false;
			tried = 0;
			picked.Clear();
			searchTicks = 0L;
			searchWorst = 0L;
			searchFrames = 0;
		}

		/// <summary>
		/// Picks the world's cities TriesPerFrame spots at a time, on the server, once its locations are planned - call
		/// it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (done || ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null || !ZoneSystem.instance.LocationsGenerated || ZDOMan.instance == null || ZNetScene.instance == null || WorldGenerator.instance == null || !ServerCheck.Active)
			{
				return;
			}
			if (tried == 0)
			{
				List<ZDO> anchors = All();
				if (anchors.Count > 0)
				{
					done = true;
					Plugin.Log.LogInfo("The world has " + anchors.Count + " cities");
					return;
				}
			}
			long start = System.Diagnostics.Stopwatch.GetTimestamp();
			for (int i = 0; i < TriesPerFrame && tried < Tries && picked.Count < CityCount; i++)
			{
				tried++;
				Vector2 point = Random.insideUnitCircle * WorldReach;
				Vector3 spot = new Vector3(point.x, 0f, point.y);
				if (Fits(spot, tried <= UngeneratedTries))
				{
					spot.y = WorldGenerator.instance.GetHeight(spot.x, spot.z);
					picked.Add(spot);
					ZDO anchor = CityAnchor.Save(spot, Random.Range(1, int.MaxValue));
					Plugin.Log.LogInfo("Picked the spot at " + spot.ToString("F0") + " for a city, after " + tried + " tries" + ((anchor == null) ? ", but couldn't save its anchor" : ""));
				}
			}
			long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
			searchTicks += ticks;
			searchWorst = System.Math.Max(searchWorst, ticks);
			searchFrames++;
			if (tried >= Tries || picked.Count >= CityCount)
			{
				done = true;
				double frequency = System.Diagnostics.Stopwatch.Frequency;
				Plugin.Log.LogInfo("Picked " + picked.Count + " spots for cities in " + tried + " tries, taking " + StepTimer.Format(searchTicks * 1000.0 / frequency) + " over " + searchFrames + " frames, the slowest " + StepTimer.Format(searchWorst * 1000.0 / frequency));
			}
		}

		/// <summary>
		/// Lists the anchors of the world's cities, on the server, or of those loaded on a client
		/// </summary>
		/// <returns>Their ZDOs</returns>
		public static List<ZDO> All()
		{
			List<ZDO> anchors = new List<ZDO>();
			if (ZDOMan.instance == null)
			{
				return(anchors);
			}
			int index = 0;
			while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(CityAnchor.PrefabName, anchors, ref index))
			{
			}
			return(anchors);
		}

		/// <summary>
		/// Checks whether a city can go at a spot - Plains all across its ground, which rises and falls little and stands
		/// out of the water, away from the world's start, every other location and the other cities, and on ground never
		/// generated, or else with nothing players built near it
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <param name="ungenerated">Whether its ground has to be ground never generated</param>
		/// <returns>True when it can</returns>
		private static bool Fits(Vector3 spot, bool ungenerated)
		{
			WorldGenerator world = WorldGenerator.instance;
			if (world.GetBiome(spot.x, spot.z) != Heightmap.Biome.Plains)
			{
				return(false);
			}
			foreach (Vector3 other in picked)
			{
				if (Utils.DistanceXZ(other, spot) < CityGap)
				{
					return(false);
				}
			}
			if (GroundProblem(spot) != null)
			{
				return(false);
			}
			if (!ZonesFit(spot, ungenerated) || !AwayFromLocations(spot))
			{
				return(false);
			}
			return(ungenerated || NothingBuilt(spot));
		}

		/// <summary>
		/// Checks the ground across a city's spot - all Plains, out of the water and fairly level, more so where its walls
		/// go, and every corner of the zones under it Plains too
		/// </summary>
		/// <remarks>
		/// A zone's heightmap gives everything on it the biome of its nearest corner (see Heightmap.GetBiome), which is
		/// what the farms' crops grow by, so a zone with a corner in another biome would put part of a farm in it however
		/// Plains the ground itself is
		/// </remarks>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <returns>What's wrong with it, or null when it fits</returns>
		internal static string GroundProblem(Vector3 spot)
		{
			WorldGenerator world = WorldGenerator.instance;
			float water = ZoneSystem.instance.m_waterLevel;
			float walledLow = float.MaxValue;
			float walledHigh = float.MinValue;
			float low = float.MaxValue;
			float high = float.MinValue;
			// The middle and corners first, so most spots are turned down after a few looks
			List<Vector2> order = new List<Vector2>();
			order.Add(Vector2.zero);
			foreach (Vector2 corner in new[] { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f) })
			{
				order.Add(corner * SiteReach);
			}
			for (float x = -SiteReach; x <= SiteReach; x += SampleStep)
			{
				for (float z = -SiteReach; z <= SiteReach; z += SampleStep)
				{
					order.Add(new Vector2(x, z));
				}
			}
			foreach (Vector2 offset in order)
			{
				float x = spot.x + offset.x;
				float z = spot.z + offset.y;
				Heightmap.Biome biome = world.GetBiome(x, z);
				if (biome != Heightmap.Biome.Plains)
				{
					return("its ground reaches into the " + biome + " at " + Where(x, z));
				}
				float height = world.GetHeight(x, z);
				if (height < water + AboveWater)
				{
					return("its ground reaches into the water at " + Where(x, z));
				}
				low = Mathf.Min(low, height);
				high = Mathf.Max(high, height);
				if (high - low > SiteRise)
				{
					return("its ground rises and falls more than " + SiteRise + " meters, at " + Where(x, z));
				}
				if (Mathf.Abs(offset.x) <= WalledReach && Mathf.Abs(offset.y) <= WalledReach)
				{
					walledLow = Mathf.Min(walledLow, height);
					walledHigh = Mathf.Max(walledHigh, height);
					if (walledHigh - walledLow > WalledRise)
					{
						return("the ground inside its walls rises and falls more than " + WalledRise + " meters, at " + Where(x, z));
					}
				}
			}
			foreach (Vector2 corner in ZoneCorners(new Vector2(spot.x, spot.z)))
			{
				Heightmap.Biome biome = world.GetBiomeSector(corner.x, corner.y).Biome;
				if (biome != Heightmap.Biome.Plains)
				{
					return("a zone under its ground takes in the " + biome + " from its corner at " + Where(corner.x, corner.y));
				}
			}
			return(null);
		}

		/// <summary>
		/// Lists the corners of the zones a city's ground reaches into, seen from above - where each zone's heightmap
		/// reads the biomes it gives the ground on it (see HeightmapBuilder)
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand, seen from above</param>
		/// <returns>The corners, each once</returns>
		internal static List<Vector2> ZoneCorners(Vector2 spot)
		{
			List<Vector2> corners = new List<Vector2>();
			int west = CityGround.ZoneOf(spot.x - SiteReach);
			int east = CityGround.ZoneOf(spot.x + SiteReach);
			int south = CityGround.ZoneOf(spot.y - SiteReach);
			int north = CityGround.ZoneOf(spot.y + SiteReach);
			for (int x = west; x <= east + 1; x++)
			{
				for (int z = south; z <= north + 1; z++)
				{
					corners.Add(new Vector2(x * ZoneSystem.c_ZoneSize - ZoneSystem.c_ZoneSizeHalf, z * ZoneSystem.c_ZoneSize - ZoneSystem.c_ZoneSizeHalf));
				}
			}
			return(corners);
		}

		/// <summary>
		/// Writes a spot seen from above for a message
		/// </summary>
		/// <param name="x">The spot's x</param>
		/// <param name="z">Its z</param>
		/// <returns>The words</returns>
		private static string Where(float x, float z)
		{
			return("(" + Mathf.RoundToInt(x) + ", " + Mathf.RoundToInt(z) + ")");
		}

		/// <summary>
		/// Checks whether the zones under a city's ground have never been generated, or have all been, as asked
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <param name="ungenerated">True for zones never generated</param>
		/// <returns>True when they are</returns>
		private static bool ZonesFit(Vector3 spot, bool ungenerated)
		{
			if (!ungenerated)
			{
				return(true);
			}
			for (float x = -SiteReach; x <= SiteReach + ZoneSystem.c_ZoneSize; x += ZoneSystem.c_ZoneSize)
			{
				for (float z = -SiteReach; z <= SiteReach + ZoneSystem.c_ZoneSize; z += ZoneSystem.c_ZoneSize)
				{
					Vector3 at = spot + new Vector3(Mathf.Min(x, SiteReach), 0f, Mathf.Min(z, SiteReach));
					if (ZoneSystem.instance.IsZoneGenerated(ZoneSystem.GetZone(at)))
					{
						return(false);
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a city's ground keeps clear of every location the world planned - the start by StartGap, and
		/// every other by LocationGap past its own reach
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <returns>True when it does</returns>
		internal static bool AwayFromLocations(Vector3 spot)
		{
			if (StartClearance.NearStart(spot))
			{
				return(false);
			}
			string start = ((Game.instance != null && !string.IsNullOrEmpty(Game.instance.m_StartLocation)) ? Game.instance.m_StartLocation : "StartTemple");
			// Past the corners of the city's square ground
			float siteRadius = SiteReach * 1.42f;
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				ZoneSystem.ZoneLocation location = instance.m_location;
				float reach = ((location != null) ? Mathf.Max(location.m_exteriorRadius, location.m_interiorRadius) : 0f);
				string name = ((location != null) ? location.m_prefabName : "");
				float gap = (string.Equals(name, start, System.StringComparison.OrdinalIgnoreCase) ? StartGap : LocationGap);
				if (Utils.DistanceXZ(instance.m_position, spot) < siteRadius + reach + gap)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether there's nothing near a city's spot on ground already generated - nothing players built, no
		/// portal, and no village's generator or anchor
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <returns>True when there's nothing</returns>
		private static bool NothingBuilt(Vector3 spot)
		{
			List<ZDO> zdos = new List<ZDO>();
			float reach = SiteReach * 1.42f + LocationGap;
			VillageRespawn.ZdosNear(spot, reach, zdos);
			foreach (ZDO zdo in zdos)
			{
				int prefab = zdo.GetPrefab();
				if (zdo.GetLong(ZDOVars.s_creator, 0L) != 0L || Game.instance.PortalPrefabHash.Contains(prefab) || Village.IsAnchorPrefab(prefab))
				{
					return(false);
				}
			}
			return(true);
		}
	}
}
