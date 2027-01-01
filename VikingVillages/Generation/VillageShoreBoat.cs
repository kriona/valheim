using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The boat moored by a generated village whose edge comes near water that runs on to the sea - the best boat of
	/// the village's biome, as its vikings would build (see TravelTime.BoatPrefab), or a drakkar on the Ashlands' boiling
	/// sea - put there once, the first time the village is set up, where VillageBoatSite finds room for it. A village of
	/// the Mountains has none. Where the village's paths planned a dock out to it (see VillageDocks), or a city planned
	/// one the first time its boat is looked for (see CityDock), it lies at the dock, which is built along with it
	/// </summary>
	/// <remarks>
	/// It's no player's and not one of the village's pieces, so the vikings build it back only when it's lost on a quest
	/// (see BoatHomes), and like any boat they build, it drops nothing when it breaks (see VikingBoatDropPatch). A player
	/// takes its helm only with no viking near, which makes it theirs (see VikingVehicles). The ground is read from the loaded terrain where it's loaded, so the
	/// ground a village raised out of the water counts, and from the world's plan past that. Its spot can be past the
	/// village's edge, so once the zone the spot is in has loaded, the spot is looked for again with that zone's terrain,
	/// and the boat is put there when its zone is loaded too
	/// </remarks>
	internal static class VillageShoreBoat
	{
		/// <summary>
		/// On a generated village's generator, how far its boat has got (see State), and the spot last found for it
		/// </summary>
		private static readonly int StateKey = "kriona.VikingVillages.villageBoatState".GetStableHashCode();
		private static readonly int SpotKey = "kriona.VikingVillages.villageBoatSpot".GetStableHashCode();

		/// <summary>
		/// How far a village's boat has got - not looked for yet, a spot found and waiting for its zone to load to be looked
		/// for again, or done with, put there or with nowhere to go
		/// </summary>
		private enum State
		{
			Unlooked,
			Waiting,
			Done
		}

		/// <summary>
		/// How much more room than its own size a boat is given all around, and how far around its spot it's given when its
		/// size can't be read, in meters
		/// </summary>
		private const float RoomMargin = 2f;
		private const float FallbackRoom = 12f;

		/// <summary>
		/// How much deeper than its hull reaches below its middle the water under a boat has to be, for the waves, and how
		/// deep it has to be when its hull can't be read, in meters
		/// </summary>
		private const float DraftMargin = 2f;
		private const float FallbackDraft = 3f;

		/// <summary>
		/// How high above the sea's surface something has to stand to be in the boat's way, in meters
		/// </summary>
		private const float ClearHeight = 3f;

		private static int clearMask;
		private static int shipMask;

		/// <summary>
		/// Checks whether a village of a biome gets a boat moored by it - every biome's but the Mountains'
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True when it does</returns>
		internal static bool GetsBoat(int biome)
		{
			return(biome != ResourceBook.Mountain);
		}

		/// <summary>
		/// Puts a generated village's boat and its dock in place once the ground under them has loaded, when its paths
		/// planned a dock (see VillageDocks), or a city's once the ground from its gate to its dock has loaded too, with
		/// the stone path between (see CityDock) - or else looks for the boat's spot the first time it's called for the
		/// village, and again once that spot's zone has loaded, putting the boat there when the spot found then has
		/// loaded too
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, set up and with its pieces noted</param>
		public static void TryPlace(Village village)
		{
			if (village.IsFounded() || ZNetScene.instance == null || ZoneSystem.instance == null || WorldGenerator.instance == null)
			{
				return;
			}
			ZDO zdo = village.Zdo;
			State state = (State)zdo.GetInt(StateKey);
			if (state == State.Done || (state == State.Waiting && !ZoneSystem.instance.IsZoneLoaded(zdo.GetVec3(SpotKey, Vector3.zero))))
			{
				return;
			}
			if (!GetsBoat(VillageCooking.VillageBiome(village)))
			{
				zdo.Set(StateKey, (int)State.Done);
				return;
			}
			// A city lays no paths of its own, so its dock is planned the first time its boat is looked for
			bool city = village.IsCity();
			if (city && state == State.Unlooked &&!VillageDocks.Read(zdo, out VillageDocks.Plan _))
			{
				CityDock.Prepare(village);
			}
			if (VillageDocks.Read(zdo, out VillageDocks.Plan dock))
			{
				if (!VillageDocks.Loaded(dock) || (city && !CityDock.Loaded(village, dock)))
				{
					return;
				}
				zdo.Set(StateKey, (int)State.Done);
				VillageDocks.HalfSize(dock.Boat, out float halfBeam, out float _);
				Vector3 berth = dock.Berth(halfBeam, false);
				berth.y = ZoneSystem.instance.m_waterLevel;
				// Before the dock, which would stand in the boat's way
				Build(village, dock.Boat, berth, dock.Out, true);
				if (city)
				{
					CityDock.LayPath(village, dock);
				}
				VillageDocks.Build(village, dock);
				return;
			}
			// Noted done first, so a village with nowhere for a boat isn't looked around again and again
			zdo.Set(StateKey, (int)State.Done);
			if (!FindSpot(village, out Vector3 spot, out Vector3 facing, out string prefab))
			{
				return;
			}
			if (!ZoneSystem.instance.IsZoneLoaded(spot))
			{
				zdo.Set(SpotKey, spot);
				zdo.Set(StateKey, (int)State.Waiting);
				return;
			}
			Build(village, prefab, spot, facing, false);
		}

		/// <summary>
		/// Moors a boat by a village the way its own boat is moored - at its dock while it has an empty berth there (see
		/// VillageDocks.FreeBerth), or else where VillageBoatSite finds room - a quest's boat its vikings came home in
		/// while no player was near to see them sail in (see VillageQuests.SailHome). One with a home goes back there, or
		/// when another ship lies in it, somewhere else until it's free (see BoatHomes.Update)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="prefab">The boat's prefab</param>
		/// <param name="home">Its home, or zero when it has none yet</param>
		/// <param name="homeFacing">Which way it faces there</param>
		public static void MoorAnother(Village village, string prefab, Vector3 home, Vector3 homeFacing)
		{
			if (ZNetScene.instance == null || ZoneSystem.instance == null || WorldGenerator.instance == null)
			{
				return;
			}
			if (home != Vector3.zero && !VillageDocks.Taken(home) && Build(village, prefab, home, homeFacing, true) != null)
			{
				return;
			}
			if (VillageDocks.FreeBerth(village, prefab, out Vector3 berth, out Vector3 outward))
			{
				SetHome(Build(village, prefab, berth, outward, true), home, homeFacing);
				return;
			}
			if (!Find(village, prefab, out Vector3 spot, out Vector3 facing))
			{
				Plugin.Log.LogInfo("The village at " + Coords.Of(village.Farm) + " has no water by it with room to moor a " + prefab);
				return;
			}
			SetHome(Build(village, prefab, spot, facing, false), home, homeFacing);
		}

		/// <summary>
		/// Builds back a village's boat that was lost on a quest
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="home">The boat's home</param>
		/// <param name="spot">Where it's built, on the water - its home, or the nearest water a viking can build it in</param>
		/// <returns>False when something stands in its way there</returns>
		internal static bool BuildBack(Village village, BoatHome home, Vector3 spot)
		{
			if (ZNetScene.instance == null)
			{
				return(false);
			}
			GameObject boat = Build(village, home.Prefab, spot, home.Facing, true);
			SetHome(boat, home.Spot, home.Facing);
			return(boat != null);
		}

		/// <summary>
		/// Notes on a boat just put on the water where its home is (see BoatHomes)
		/// </summary>
		/// <param name="boat">The boat, or null</param>
		/// <param name="home">Its home, or zero to leave it as it is</param>
		/// <param name="facing">Which way it faces there</param>
		private static void SetHome(GameObject boat, Vector3 home, Vector3 facing)
		{
			ZNetView view = ((boat != null && home != Vector3.zero) ? boat.GetComponent<ZNetView>() : null);
			if (view != null && view.IsValid())
			{
				BoatHomes.SetHome(view.GetZDO(), home, facing);
			}
		}

		/// <summary>
		/// Finds where a village's boat goes and which boat it is - the best of the village's biome, or a drakkar when the
		/// spot found for that is on the Ashlands' boiling sea, which would burn any other
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">Set to where the boat goes, on the water</param>
		/// <param name="facing">Set to which way it faces</param>
		/// <param name="prefab">Set to the boat's prefab</param>
		/// <returns>False when there's no water by the village that runs on to the sea with room for the boat</returns>
		private static bool FindSpot(Village village, out Vector3 spot, out Vector3 facing, out string prefab)
		{
			VillageBoatSite.Site site = new VillageBoatSite.Site();
			bool found = VillageBoatSite.Run(FindSpotSteps(village.Middle, village.Radius, village.DistanceOutside, VillageCooking.VillageBiome(village), GroundHeight, null, site));
			spot = site.Spot;
			facing = site.Facing;
			prefab = site.Boat;
			if (!found)
			{
				Plugin.Log.LogInfo("The village at " + Coords.Of(village.Farm) + " has no water by it running on to the sea with room for a " + prefab);
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Finds where a boat goes by a village and which boat it is - the best of the village's biome, or a drakkar when
		/// the spot found for that is on the Ashlands' boiling sea, which would burn any other - in steps short enough to
		/// spread over frames
		/// </summary>
		/// <param name="middle">The village's middle</param>
		/// <param name="radius">How far from its middle it reaches, in meters</param>
		/// <param name="outside">How far past the village's edge a point is, 0 inside it</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <param name="accept">Checks whether a spot with room for a boat, by its prefab, will do, in steps of its own (see
		/// VillageBoatSite.Run), or null for any</param>
		/// <param name="site">Set to where the boat goes, which way it faces and its prefab - the last one looked for when
		/// there's nowhere</param>
		/// <returns>The steps (see VillageBoatSite.Run), finding nothing when there's no water by the village that runs on
		/// to the sea with room for the boat</returns>
		internal static IEnumerator<bool> FindSpotSteps(Vector3 middle, float radius, System.Func<Vector3, float> outside, int biome, System.Func<float, float, float> height, System.Func<string, Vector3, IEnumerator<bool>> accept, VillageBoatSite.Site site)
		{
			site.Boat = TravelTime.BoatPrefab(biome);
			bool found = false;
			IEnumerator<bool> steps = FindSteps(middle, radius, outside, site.Boat, height, accept, site);
			while (!found && steps.MoveNext())
			{
				found = steps.Current;
				yield return(false);
			}
			if (found && WorldGenerator.GetAshlandsOceanGradient(site.Spot) > 0f && !TravelTime.BoatSurvivesAshlands(biome))
			{
				site.Boat = TravelTime.BoatPrefab(TravelTime.BiomeOfBoat("drakkar"));
				found = false;
				steps = FindSteps(middle, radius, outside, site.Boat, height, accept, site);
				while (!found && steps.MoveNext())
				{
					found = steps.Current;
					yield return(false);
				}
			}
			if (found)
			{
				yield return(true);
			}
		}

		/// <summary>
		/// Finds where a boat goes by a village (see VillageBoatSite)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="prefab">The boat's prefab</param>
		/// <param name="spot">Set to where it goes, on the water</param>
		/// <param name="facing">Set to which way it faces</param>
		/// <returns>False when there's nowhere</returns>
		private static bool Find(Village village, string prefab, out Vector3 spot, out Vector3 facing)
		{
			VillageBoatSite.Site site = new VillageBoatSite.Site();
			bool found = VillageBoatSite.Run(FindSteps(village.Middle, village.Radius, village.DistanceOutside, prefab, GroundHeight, null, site));
			spot = site.Spot;
			facing = site.Facing;
			return(found);
		}

		/// <summary>
		/// Finds where a boat goes by a village, by the village's reach (see VillageBoatSite.FindSteps)
		/// </summary>
		/// <param name="middle">The village's middle</param>
		/// <param name="radius">How far from its middle it reaches, in meters</param>
		/// <param name="outside">How far past the village's edge a point is, 0 inside it</param>
		/// <param name="prefab">The boat's prefab</param>
		/// <param name="height">The ground's height at a point, by its x and z</param>
		/// <param name="accept">Checks whether a spot with room for the boat, by its prefab, will do, or null for any</param>
		/// <param name="site">Set to where it goes and which way it faces</param>
		/// <returns>The steps (see VillageBoatSite.Run), finding nothing when there's nowhere</returns>
		private static IEnumerator<bool> FindSteps(Vector3 middle, float radius, System.Func<Vector3, float> outside, string prefab, System.Func<float, float, float> height, System.Func<string, Vector3, IEnumerator<bool>> accept, VillageBoatSite.Site site)
		{
			System.Func<Vector3, IEnumerator<bool>> acceptSpot = ((accept == null) ? null : (System.Func<Vector3, IEnumerator<bool>>)((Vector3 point) => accept(prefab, point)));
			return(VillageBoatSite.FindSteps(middle, radius, Room(prefab), Draft(prefab), ZoneSystem.instance.m_waterLevel, outside, height, (float x, float z) => TravelPlanner.Sample(x, z).Sea, acceptSpot, site));
		}

		/// <summary>
		/// Gets the ground's height at a point - the loaded terrain's, with whatever was dug or raised there, or the world's
		/// plan's where it isn't loaded
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">The point's z</param>
		/// <returns>The height</returns>
		internal static float GroundHeight(float x, float z)
		{
			if (Heightmap.GetHeight(new Vector3(x, 0f, z), out float height))
			{
				return(height);
			}
			return(WorldGenerator.instance.GetHeight(x, z));
		}

		/// <summary>
		/// Works out how far around a boat's spot there has to be deep water - from its middle to its farthest corner, and
		/// RoomMargin more
		/// </summary>
		/// <param name="prefab">The boat's prefab</param>
		/// <returns>How far, in meters</returns>
		internal static float Room(string prefab)
		{
			if (!VillageFurnishing.Footprint(prefab, out Bounds size))
			{
				return(FallbackRoom);
			}
			float x = Mathf.Abs(size.center.x) + size.extents.x;
			float z = Mathf.Abs(size.center.z) + size.extents.z;
			return(Mathf.Sqrt(x * x + z * z) + RoomMargin);
		}

		/// <summary>
		/// Works out how deep the water under a boat has to be - as far as its hull reaches below its middle, which it's
		/// put on the water at, and DraftMargin more
		/// </summary>
		/// <param name="prefab">The boat's prefab</param>
		/// <returns>How deep, in meters</returns>
		internal static float Draft(string prefab)
		{
			if (!VillageFurnishing.Footprint(prefab, out Bounds size))
			{
				return(FallbackDraft);
			}
			return(Mathf.Max(0f, -size.min.y) + DraftMargin);
		}

		/// <summary>
		/// Puts a village's boat on the water, unless something stands in its way there, like a player's ship - at a dock,
		/// only another ship where its own hull would lie, since the dock stands beside it. The spot is its home from then on
		/// (see BoatHomes)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="prefabName">The boat's prefab</param>
		/// <param name="spot">Where it goes, on the water</param>
		/// <param name="facing">Which way it faces</param>
		/// <param name="atDock">True when it lies at the village's dock</param>
		/// <returns>The boat, or null when it wasn't put there</returns>
		private static GameObject Build(Village village, string prefabName, Vector3 spot, Vector3 facing, bool atDock)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
			if (prefab == null || prefab.GetComponent<Ship>() == null)
			{
				return(null);
			}
			facing.y = 0f;
			Quaternion rotation = ((facing.sqrMagnitude > 0.01f) ? Quaternion.LookRotation(facing) : Quaternion.identity);
			if (clearMask == 0)
			{
				clearMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle");
				shipMask = LayerMask.GetMask("vehicle");
			}
			float room = Room(prefabName);
			Vector3 halfSize = new Vector3(room, ClearHeight / 2f, room);
			if (atDock)
			{
				VillageDocks.HalfSize(prefabName, out float halfBeam, out float halfLength);
				halfSize = new Vector3(halfBeam, ClearHeight / 2f, halfLength);
			}
			Vector3 center = spot + Vector3.up * (ClearHeight / 2f);
			if (Physics.CheckBox(center, halfSize, rotation, (atDock ? shipMask : clearMask), QueryTriggerInteraction.Ignore))
			{
				Plugin.Log.LogInfo("Something stands where the boat of the village at " + Coords.Of(village.Farm) + " would go, at " + Coords.Of(spot));
				return(null);
			}
			GameObject instance = Object.Instantiate(prefab, spot, rotation);
			WearNTear wear = instance.GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.OnPlaced();
			}
			SetHome(instance, spot, facing);
			Plugin.Log.LogInfo("Moored a " + prefabName + " at " + Coords.Of(spot) + " by the village at " + Coords.Of(village.Farm));
			return(instance);
		}
	}
}
