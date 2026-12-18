using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a farm being generated off the game's other locations standing in or by it - the abandoned houses its
	/// Vikings take in, ruins and the rest. The game puts one location in each zone and only keeps them apart from
	/// locations like themselves, and a widened farm reaches into the zones around its own, so a house can stand inside
	/// its fence. Its rooms, houses, fields and pens keep off the ground the game clears around each location, and its
	/// fence off the middle of it, where the location's own building stands
	/// </summary>
	internal static class FarmNearbyLocations
	{
		/// <summary>
		/// How far a farm's own location can stand from its generator and still be its own, in meters
		/// </summary>
		private const float OwnReach = 16f;

		/// <summary>
		/// The least ground kept around a location, in meters, for one whose cleared ground is set smaller - about an
		/// abandoned house's walls
		/// </summary>
		internal const float MinRadius = 4f;

		/// <summary>
		/// The share of a location's cleared ground a fence section keeps off, so the fence goes around the location's
		/// own building rather than through it, without leaving a long gap
		/// </summary>
		internal const float FenceShare = 0.5f;

		/// <summary>
		/// A location standing near a farm - where it stands, how far around it the game clears its ground, in meters,
		/// and its name for the log
		/// </summary>
		internal struct Spot
		{
			public Vector3 Position;
			public float Radius;
			public string Name;
		}

		/// <summary>
		/// A location the world plans, to be looked at for a farm - where it stands, how far around it the game clears its
		/// ground, whether it's an abandoned farm and its name
		/// </summary>
		internal struct Candidate
		{
			public Vector3 Position;
			public float Radius;
			public bool Farm;
			public string Name;
		}

		/// <summary>
		/// The locations around the farm being generated, which it's kept off - empty between farms
		/// </summary>
		private static readonly List<Spot> farmSpots = new List<Spot>();

		/// <summary>
		/// Notes the locations the world plans within a distance of a farm about to be generated, whether they've been
		/// placed yet or not, so its rooms, houses, fields, pens and fence are kept off them until Forget
		/// </summary>
		/// <param name="middle">The farm's middle</param>
		/// <param name="reach">How far from it its rooms, houses and fence can stand, in meters</param>
		public static void FindAround(Vector3 middle, float reach)
		{
			farmSpots.Clear();
			if (ZoneSystem.instance == null)
			{
				return;
			}
			List<Candidate> candidates = new List<Candidate>();
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				ZoneSystem.ZoneLocation location = instance.m_location;
				if (location == null)
				{
					continue;
				}
				string name = (!string.IsNullOrEmpty(location.m_prefabName) ? location.m_prefabName : location.m_name);
				candidates.Add(new Candidate { Position = instance.m_position, Radius = location.m_exteriorRadius, Farm = FarmSpawns.IsFarm(location), Name = name });
			}
			farmSpots.AddRange(Around(middle, reach, OwnReach, candidates));
			if (farmSpots.Count > 0)
			{
				List<string> named = farmSpots.ConvertAll((Spot spot) => spot.Name + " at " + Coords.Of(spot.Position) + ", " + spot.Radius.ToString("F0") + "m around");
				Plugin.Log.LogInfo("Keeping the farm at " + Coords.Of(middle) + " off " + farmSpots.Count + " locations standing in or by it: " + string.Join(", ", named));
			}
		}

		/// <summary>
		/// Picks the locations a farm is kept off - those whose cleared ground comes within a distance of its middle,
		/// leaving out its own, an abandoned farm within ownReach of its middle - each kept at least MinRadius around
		/// </summary>
		/// <param name="middle">The farm's middle</param>
		/// <param name="reach">How far from it its rooms, houses and fence can stand, in meters</param>
		/// <param name="ownReach">How far its own location can stand from its middle, in meters</param>
		/// <param name="candidates">The locations the world plans</param>
		/// <returns>The locations it's kept off</returns>
		internal static List<Spot> Around(Vector3 middle, float reach, float ownReach, IEnumerable<Candidate> candidates)
		{
			List<Spot> spots = new List<Spot>();
			foreach (Candidate candidate in candidates)
			{
				float distance = Utils.DistanceXZ(candidate.Position, middle);
				float radius = Mathf.Max(MinRadius, candidate.Radius);
				if ((candidate.Farm && distance <= ownReach) || distance > reach + radius)
				{
					continue;
				}
				spots.Add(new Spot { Position = candidate.Position, Radius = radius, Name = candidate.Name });
			}
			return(spots);
		}

		/// <summary>
		/// Forgets the locations around the farm that was being generated
		/// </summary>
		public static void Forget()
		{
			farmSpots.Clear();
		}

		/// <summary>
		/// How many locations the farm being generated is kept off
		/// </summary>
		public static int FarmSpotCount
		{
			get
			{
				return(farmSpots.Count);
			}
		}

		/// <summary>
		/// Checks whether a room of the farm being generated, placed at a spot, would stand on a location's ground - a fence
		/// section on FenceShare of it, any other room on all of it
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="point">Where its middle would go</param>
		/// <param name="rotation">Which way it would face</param>
		/// <returns>True when it would</returns>
		public static bool Crowds(Room room, Vector3 point, Quaternion rotation)
		{
			if (farmSpots.Count == 0)
			{
				return(false);
			}
			return(Crowds(VillageLayout.RoomFootprint(room, point, rotation), (room.m_perimeter ? FenceShare : 1f), farmSpots));
		}

		/// <summary>
		/// Checks whether a house, field or pen of the farm being generated would stand on a location's ground
		/// </summary>
		/// <param name="footprint">Its footprint</param>
		/// <returns>True when it would</returns>
		public static bool Crowds(VillageLayout.Footprint footprint)
		{
			return(Crowds(footprint, 1f, farmSpots));
		}

		/// <summary>
		/// Checks whether a footprint comes within a share of the ground cleared around any of some locations
		/// </summary>
		/// <param name="footprint">The footprint</param>
		/// <param name="share">The share of each location's cleared ground it keeps off, from 0 to 1</param>
		/// <param name="spots">The locations</param>
		/// <returns>True when it does</returns>
		internal static bool Crowds(VillageLayout.Footprint footprint, float share, List<Spot> spots)
		{
			return(spots.Exists((Spot spot) => VillageLayout.Within(footprint, spot.Position, spot.Radius * share)));
		}
	}
}
