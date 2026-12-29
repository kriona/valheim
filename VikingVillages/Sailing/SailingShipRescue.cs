using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a Sailing ship sent to rescue a stranded player does (see SailingStranded and EVENTS.md) - coming to them and
	/// stopping beside them, its Vikings calling out, waiting for them to climb aboard, and carrying them to the nearest
	/// land they're safe in by their best piece of armor, where it lets them off as a passing ship does before it sails on
	/// to the edge of the world
	/// </summary>
	internal partial class SailingShip
	{
		/// <summary>
		/// Where a rescue stands - coming to the player, waiting beside them, carrying them to land they're safe in once
		/// they're aboard, or over
		/// </summary>
		internal enum Rescue
		{
			None = 0,
			Coming = 1,
			Waiting = 2,
			Carrying = 3
		}

		/// <summary>
		/// On the ship, the player it came to rescue, by their player ID, where the rescue stands (see Rescue), when it
		/// started waiting beside them, in ZNet time ticks, and whether its Vikings have called out to them yet
		/// </summary>
		public static readonly int RescueForKey = "kriona.VikingVillages.sailingRescueFor".GetStableHashCode();
		public static readonly int RescueKey = "kriona.VikingVillages.sailingRescue".GetStableHashCode();
		public static readonly int RescueWaitKey = "kriona.VikingVillages.sailingRescueWait".GetStableHashCode();
		public static readonly int RescueCalledKey = "kriona.VikingVillages.sailingRescueCalled".GetStableHashCode();

		/// <summary>
		/// How near the player the ship has to be for its Vikings to call out to them, in meters, and how often they ask
		/// whether the player wants rescuing as it waits, in seconds
		/// </summary>
		private const float RescueCallReach = 60f;
		private const float AskEvery = 30f;

		/// <summary>
		/// How far the player can drift from the ladder of a ship stopped beside them before it comes for them again, in
		/// meters
		/// </summary>
		private const float DriftReach = 12f;

		/// <summary>
		/// How far from a player stranded at sea a Sailing ship run by their game turns back to rescue them, rather than
		/// another being sent, in meters
		/// </summary>
		private const float TurnBackReach = 300f;

		/// <summary>
		/// How many squares of the sea the search for the nearest land the player is safe in looks at each update, and
		/// how far from the water it stops at that land is looked for, in meters
		/// </summary>
		private const int CarryBudget = 300;
		private const float CarryLandReach = 64f;

		/// <summary>
		/// When the Vikings next ask the player whether they want rescuing, in Time.time seconds
		/// </summary>
		private float nextAsk;

		/// <summary>
		/// Whether the player has been in the water since the ship set out for them - one who calls a ship from the shore
		/// with vv_event hasn't - and since when they've been out of it, in Time.time seconds, or -1
		/// </summary>
		private bool rescueSwam;
		private float outSince = -1f;

		/// <summary>
		/// The search for the nearest land the rescued player is safe in, or null
		/// </summary>
		private SailingRoute carryWay;

		/// <summary>
		/// Gets where the ship's rescue stands
		/// </summary>
		public Rescue RescueNow
		{
			get
			{
				return(Valid() ? (Rescue)nview.GetZDO().GetInt(RescueKey) : Rescue.None);
			}
		}

		/// <summary>
		/// Sets the ship just put on the water coming to rescue a player
		/// </summary>
		/// <param name="player">The player</param>
		public void StartRescue(Player player)
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(RescueForKey, player.GetPlayerID());
			zdo.Set(RescueKey, (int)Rescue.Coming);
			zdo.Set(RescueWaitKey, 0L);
			zdo.Set(RescueCalledKey, false);
			rescueSwam = false;
			outSince = -1f;
		}

		/// <summary>
		/// Turns a Sailing ship this game runs back to rescue a player stranded at sea, so no other is sent - the nearest
		/// within TurnBackReach of them that has nobody on board and isn't rescuing, stopping or near the edge of the world,
		/// nor on its way to the Ashlands, and holds up in the sea they're in
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when one turned back</returns>
		public static bool TurnBack(Player player)
		{
			bool boils = SailingStranded.Boils(player);
			SailingShip best = null;
			float nearest = TurnBackReach;
			foreach (VikingBoat boat in VikingBoat.All)
			{
				SailingShip sailing = ((boat != null) ? boat.Sailing : null);
				if (sailing == null || !sailing.Valid() || !sailing.nview.IsOwner() || sailing.gone || sailing.boat.OffLimits || (boils && !sailing.Drakkar) || sailing.RescueNow != Rescue.None || sailing.ship.m_players.Count > 0 || sailing.Celebrating || sailing.nview.GetZDO().GetVec3(StopKey, Vector3.zero) != Vector3.zero)
				{
					continue;
				}
				float distance = Utils.DistanceXZ(sailing.transform.position, player.transform.position);
				if (distance < nearest)
				{
					nearest = distance;
					best = sailing;
				}
			}
			if (best == null)
			{
				return(false);
			}
			best.StartRescue(player);
			Plugin.Log.LogInfo("Sailing: " + best.boat.Key + " turns back " + nearest.ToString("F0") + "m to rescue " + player.GetPlayerName());
			TestLog.Count("Events", "Sailing ships turned back to rescue");
			return(true);
		}

		/// <summary>
		/// Finds the player the ship came to rescue, when they're loaded here
		/// </summary>
		/// <returns>The player, or null</returns>
		private Player Rescued()
		{
			long id = nview.GetZDO().GetLong(RescueForKey, 0L);
			if (id == 0L)
			{
				return(null);
			}
			return(Player.GetAllPlayers().Find((Player player) => player != null && player.GetPlayerID() == id));
		}

		/// <summary>
		/// Checks whether a player is the one the ship came to rescue
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when they are</returns>
		private bool IsRescued(Player player)
		{
			return(player != null && Valid() && nview.GetZDO().GetLong(RescueForKey, 0L) == player.GetPlayerID());
		}

		/// <summary>
		/// Steers the ship through its rescue, in place of its way - bringing its ladder nearest the player up beside them,
		/// taking in sail as it closes in and braking to a stop there (see SailingRules.ArriveSail), holding still as it
		/// waits for them to climb aboard and coming again for them if they drift off, then holding still while it finds
		/// its way to the nearest land they're safe in. The wait counts from when it first stopped beside them. It gives up
		/// on them once they're out of the water, ashore or on another boat (see SailingRules.OutOfWater) - or, when they
		/// weren't in it to begin with, once it has stopped beside them
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void SteerRescue(float dt)
		{
			Player player = Rescued();
			if (player == null || player.IsDead())
			{
				EndRescue("lost the player it came for");
				return;
			}
			string name = player.GetPlayerName();
			Vector3 at = player.transform.position;
			Vector3 ladder = boat.Ladder(at);
			float distance = Utils.DistanceXZ(ladder, at);
			ZDO zdo = nview.GetZDO();
			long waitFrom = zdo.GetLong(RescueWaitKey, 0L);
			if (RescueNow != Rescue.Carrying && ship.IsPlayerInBoat(player))
			{
				SayTo(player, SailingSpeech.Welfare);
				zdo.Set(RescueKey, (int)Rescue.Carrying);
				carryWay = null;
				Plugin.Log.LogInfo("Sailing: " + name + " climbed aboard " + boat.Key + " to be rescued");
				TestLog.Count("Events", "Sailing players rescued");
				return;
			}
			if (RescueNow != Rescue.Carrying)
			{
				bool inWater = player.InWater();
				rescueSwam = (rescueSwam || inWater);
				if ((rescueSwam || waitFrom != 0L) && SailingRules.OutOfWater(inWater, Time.time, ref outSince))
				{
					EndRescue("found " + name + " out of the water");
					return;
				}
				// Once it has stopped beside them, the wait counts on while it comes back for them after they drift off
				if (waitFrom != 0L && NetTime.Now() >= waitFrom + NetTime.Ticks(StopWait))
				{
					// They've had their wait, so it doesn't hold for them again as they swim beside it
					heldFor[player.GetZDOID()] = float.NegativeInfinity;
					SayTo(player, SailingSpeech.GiveUp);
					EndRescue("waited for " + name + " long enough");
					return;
				}
			}
			switch (RescueNow)
			{
				case Rescue.Coming:
					if (!zdo.GetBool(RescueCalledKey) && distance <= RescueCallReach)
					{
						zdo.Set(RescueCalledKey, true);
						SayTo(player, SailingSpeech.Overboard);
					}
					float speed = boat.FlatSpeed();
					boat.SteerTo(dt, SailingRules.LadderTarget(at, transform.position, ladder), SailingRules.ArriveSail(distance, speed));
					boat.Brake(dt, SailingRules.ArriveSpeed(distance));
					if (distance <= SailingRules.LadderReach && speed <= SailingRules.StoppedSpeed)
					{
						zdo.Set(RescueKey, (int)Rescue.Waiting);
						if (waitFrom == 0L)
						{
							zdo.Set(RescueWaitKey, NetTime.Now());
							nextAsk = Time.time + AskEvery;
							SayTo(player, SailingSpeech.AskRescue);
						}
						Plugin.Log.LogInfo("Sailing: " + boat.Key + " stopped with its ladder " + distance.ToString("F1") + "m from " + name + " at " + Coords.Of(transform.position) + " to rescue them");
					}
					return;
				case Rescue.Waiting:
					if (Time.time >= nextAsk)
					{
						nextAsk = Time.time + AskEvery;
						SayTo(player, SailingSpeech.AskRescue);
					}
					// Drifted off from it, they're come for again
					if (distance > DriftReach)
					{
						zdo.Set(RescueKey, (int)Rescue.Coming);
						Plugin.Log.LogInfo("Sailing: " + name + " drifted " + distance.ToString("F0") + "m from " + boat.Key + "'s ladder, and it comes for them again");
						return;
					}
					boat.SteerTo(dt, transform.position + transform.forward, Ship.Speed.Stop);
					boat.Brake(dt, 0f);
					return;
				case Rescue.Carrying:
					boat.SteerTo(dt, transform.position + transform.forward, Ship.Speed.Stop);
					Carry(player);
					return;
			}
		}

		/// <summary>
		/// Finds the way to the nearest land the rescued player is safe in by their best piece of armor, a little at a time,
		/// and sends the ship to stop off it once it's found - or, with none, tells them so and sails on to the edge of
		/// the world, where they may still find land to get off at (see UpdateLastLand)
		/// </summary>
		/// <param name="player">The player</param>
		private void Carry(Player player)
		{
			int safe = SafeFor(new List<Player> { player });
			if (carryWay == null)
			{
				float water = ZoneSystem.instance.m_waterLevel;
				carryWay = SailingRoute.ToNearest(transform.position, ThroughBoiling, TravelPlanner.Sample, (Vector3 point) => SafeShoreAt(point, safe, water));
			}
			if (!carryWay.Step(CarryBudget))
			{
				return;
			}
			SailingRoute found = carryWay;
			carryWay = null;
			if (!found.Found)
			{
				SayTo(player, SailingSpeech.NoLand);
				EndRescue("found no land " + player.GetPlayerName() + " is safe in");
				return;
			}
			nview.GetZDO().Set(RescueKey, (int)Rescue.None);
			StopAlong(found);
			Plugin.Log.LogInfo("Sailing: " + boat.Key + " carries " + player.GetPlayerName() + " to land they're safe in, up to " + Traveler.HomeName(safe) + ", stopping at " + Coords.Of(found.Points[found.Points.Count - 1]));
		}

		/// <summary>
		/// Checks whether a square of the sea is where the ship can stop off land of a biome no harder than the one given -
		/// clear of the shallows for its whole hull (see ClearOfShallows), with such land within CarryLandReach
		/// </summary>
		/// <param name="point">The square's middle</param>
		/// <param name="safe">The hardest biome, by VikingGear's order</param>
		/// <param name="water">The sea's surface</param>
		/// <returns>True when it is</returns>
		private static bool SafeShoreAt(Vector3 point, int safe, float water)
		{
			if (!ClearOfShallows(point, water))
			{
				return(false);
			}
			for (float out1 = SailingRoute.CellSize; out1 <= CarryLandReach; out1 += SailingRoute.CellSize)
			{
				for (int i = 0; i < 8; i++)
				{
					Vector3 land = point + Quaternion.AngleAxis(45f * i, Vector3.up) * Vector3.forward * out1;
					TravelRoute.Cell cell = TravelPlanner.Sample(land.x, land.z);
					if (cell.Open && !cell.Sea && cell.Biome <= safe && WorldGenerator.instance.GetHeight(land.x, land.z) >= water + 1f)
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Ends the ship's rescue, so it keeps to its way to the edge of the world from here
		/// </summary>
		/// <param name="why">Why, for the log</param>
		private void EndRescue(string why)
		{
			nview.GetZDO().Set(RescueKey, (int)Rescue.None);
			carryWay = null;
			Plugin.Log.LogInfo("Sailing: " + boat.Key + " " + why + ", and sails on to the edge of the world");
		}

		/// <summary>
		/// Sends the ship to stop at the end of a way found to it, to let players off
		/// </summary>
		/// <param name="way">The way</param>
		private void StopAlong(SailingRoute way)
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(StopKey, way.Points[way.Points.Count - 1]);
			zdo.Set(StoppedAtKey, 0L);
			stopWay = way;
			stopNext = 1;
			onWay = null;
			emptySince = -1f;
		}
	}
}
