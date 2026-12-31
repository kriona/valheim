using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Sets up the village a player is coming near before they get there, on the server - running the area around its
	/// farm in their game, the way it runs the area around a ward (see WardSimulation), until its paths are laid, its
	/// pieces put right and its vikings come
	/// </summary>
	/// <remarks>
	/// A village is only set up once all of its ground has loaded, which around a player alone takes until they're nearly
	/// inside it. The farms are found in the world's plan, so one starts before its zone has been generated - and a zone
	/// the player's game generates itself is settled at once, without the wait for its objects to arrive (see
	/// VillageRespawn.ZoneSettled)
	/// </remarks>
	internal static class VillageAhead
	{
		/// <summary>
		/// How near a player has to come to a village's farm for it to be set up, and how far they have to go from it
		/// again for it to be left for later, in meters
		/// </summary>
		internal const float StartReach = 400f;
		internal const float KeepReach = 500f;

		/// <summary>
		/// The most seconds a village's area runs waiting for it to be set up, before it's left to set itself up when a
		/// player gets there
		/// </summary>
		private const float ReadyMax = 180f;

		/// <summary>
		/// A village being set up in a player's game - where its farm stands, and since when
		/// </summary>
		private class Setup
		{
			public Vector3 Farm;
			public float Since;
		}

		/// <summary>
		/// The village being set up in each player's game, by their session
		/// </summary>
		private static readonly Dictionary<long, Setup> running = new Dictionary<long, Setup>();

		/// <summary>
		/// The zones of the farms done with - set up, with no village to set up, or given up on
		/// </summary>
		private static readonly HashSet<Vector2s> done = new HashSet<Vector2s>();

		/// <summary>
		/// Forgets the villages being set up and those done with
		/// </summary>
		public static void Forget()
		{
			running.Clear();
			done.Clear();
		}

		/// <summary>
		/// Forgets the villages being set up in the games of players who left, so another player's game can take them up
		/// </summary>
		/// <param name="seen">The sessions of the players still there</param>
		public static void Keep(HashSet<long> seen)
		{
			foreach (long session in new List<long>(running.Keys))
			{
				if (!seen.Contains(session))
				{
					running.Remove(session);
				}
			}
		}

		/// <summary>
		/// Lists the villages a player's game runs the area around to set them up before the player gets there - one at a
		/// time, the nearest first, looking for the next once the last is done with
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <param name="reference">The player's reference position</param>
		/// <returns>Where their farms stand, none when the player is near no village left to set up</returns>
		public static List<Vector3> RunningFor(long session, Vector3 reference)
		{
			if (running.TryGetValue(session, out Setup setup) && !GoesOn(setup, reference))
			{
				running.Remove(session);
				setup = null;
			}
			if (setup == null && Nearest(reference, StartReach, Waiting(reference), out Vector3 farm))
			{
				setup = new Setup { Farm = farm, Since = Time.time };
				running[session] = setup;
				Plugin.Log.LogInfo("Ahead: setting up the village at " + Coords.Of(farm) + " before a player gets there, " + Utils.DistanceXZ(reference, farm).ToString("F0") + "m from them");
			}
			return((setup != null) ? new List<Vector3> { setup.Farm } : new List<Vector3>());
		}

		/// <summary>
		/// Checks whether a village goes on being set up in a player's game - until it's done with, it has run ReadyMax
		/// seconds or the player has gone KeepReach from it
		/// </summary>
		/// <param name="setup">The village</param>
		/// <param name="reference">The player's reference position</param>
		/// <returns>True when it does</returns>
		private static bool GoesOn(Setup setup, Vector3 reference)
		{
			Vector2s zone = ZoneSystem.GetZone(setup.Farm);
			string ran = (Time.time - setup.Since).ToString("F0") + "s after it started, with the player " + Utils.DistanceXZ(reference, setup.Farm).ToString("F0") + "m from it";
			if (done.Contains(zone))
			{
				return(false);
			}
			if (ZoneSystem.instance.IsZoneGenerated(zone) && Finished(setup.Farm, out string why))
			{
				done.Add(zone);
				Plugin.Log.LogInfo("Ahead: done with the village at " + Coords.Of(setup.Farm) + " " + ran + " - " + why);
				return(false);
			}
			if (Time.time - setup.Since >= ReadyMax)
			{
				done.Add(zone);
				Plugin.Log.LogWarning("Ahead: the village at " + Coords.Of(setup.Farm) + " wasn't set up " + ran + ", so it's left to set itself up when a player gets there");
				return(false);
			}
			return(Utils.DistanceXZ(reference, setup.Farm) <= KeepReach);
		}

		/// <summary>
		/// Checks whether the farm in a zone already generated has nothing left to set up
		/// </summary>
		/// <param name="farm">Where the farm stands</param>
		/// <param name="why">Set to why, for the log, or "" when it has</param>
		/// <returns>True when it has nothing left</returns>
		private static bool Finished(Vector3 farm, out string why)
		{
			ZDO generator = VillageRespawn.FindGenerator(farm);
			why = (PortalVillageQueue.IsSetUp(generator) ? "it's set up" : PortalVillageQueue.NoVillage(generator, farm));
			return(why.Length > 0);
		}

		/// <summary>
		/// Finds the farms the world plans villages at near a player that are left to set up, leaving out those another
		/// player's game is setting up - noting those that turn out to be done with
		/// </summary>
		/// <param name="reference">The player's reference position</param>
		/// <returns>Where the farms stand</returns>
		private static List<Vector3> Waiting(Vector3 reference)
		{
			List<Vector3> farms = new List<Vector3>();
			Vector2s center = ZoneSystem.GetZone(reference);
			int zones = Mathf.CeilToInt(StartReach / ZoneSystem.c_ZoneSize);
			for (int x = -zones; x <= zones; x++)
			{
				for (int y = -zones; y <= zones; y++)
				{
					Vector2s zone = new Vector2s(center.x + x, center.y + y);
					if (done.Contains(zone) || !ZoneSystem.instance.m_locationInstances.TryGetValue(zone, out ZoneSystem.LocationInstance instance) || !FarmSpawns.IsVillageFarm(instance))
					{
						continue;
					}
					if (ZoneSystem.instance.IsZoneGenerated(zone) && Finished(instance.m_position, out string _))
					{
						done.Add(zone);
					}
					else if (!IsRunning(zone))
					{
						farms.Add(instance.m_position);
					}
				}
			}
			return(farms);
		}

		/// <summary>
		/// Checks whether the village in a zone is being set up in any player's game
		/// </summary>
		/// <param name="zone">The zone its farm stands in</param>
		/// <returns>True when it is</returns>
		private static bool IsRunning(Vector2s zone)
		{
			foreach (Setup setup in running.Values)
			{
				if (ZoneSystem.GetZone(setup.Farm) == zone)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the nearest of some farms within a distance of a player, measured across the ground
		/// </summary>
		/// <param name="reference">The player's position</param>
		/// <param name="reach">The distance, in meters</param>
		/// <param name="farms">Where the farms stand</param>
		/// <param name="nearest">Set to where the nearest stands, when there is one</param>
		/// <returns>True when there is one</returns>
		internal static bool Nearest(Vector3 reference, float reach, List<Vector3> farms, out Vector3 nearest)
		{
			nearest = Vector3.zero;
			bool found = false;
			float best = reach;
			foreach (Vector3 farm in farms)
			{
				float distance = Utils.DistanceXZ(reference, farm);
				if (distance <= best)
				{
					best = distance;
					nearest = farm;
					found = true;
				}
			}
			return(found);
		}
	}
}
