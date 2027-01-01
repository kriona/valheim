using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A boat with its home at a harbor's dock sailing out of its berth and back in to it, between the decks and the other
	/// boats, along the way planned for it as it was moored (see HarborSail). Its crew works it along slowly, and it waits
	/// while another boat is under way where the two could meet
	/// </summary>
	internal partial class VikingBoat
	{
		/// <summary>
		/// Which way a boat sails along its way through a harbor, if it does
		/// </summary>
		private enum Lane
		{
			None,
			Out,
			In
		}

		/// <summary>
		/// On a boat, which way it sails along its way through its harbor (see Lane), and whether it's under way there, or
		/// on the last of its way to it from the sea, so others wait for it
		/// </summary>
		private static readonly int LaneKey = "kriona.VikingVillages.boatLane".GetStableHashCode();
		private static readonly int LaneBusyKey = "kriona.VikingVillages.boatLaneBusy".GetStableHashCode();

		/// <summary>
		/// How near the end of its way through the harbor a boat coming in from the sea starts along it, and how near a
		/// boat fetching someone out of the water can be to that way before it waits for it, in meters
		/// </summary>
		private const float LaneReach = 8f;
		private const float LaneClear = 15f;

		/// <summary>
		/// How often a waiting boat looks whether its way is free, the longest it waits, and how long it can get no
		/// farther along its way before it gives up, in seconds
		/// </summary>
		private const float LaneLook = 1f;
		private const float LaneWaitMost = 300f;
		private const float LaneStuck = 30f;

		/// <summary>
		/// The way through the harbor read off the ship, and whether it has been, the places the boat sails by and which
		/// way they go, the number of the one it makes for, and since when it has, in Time.time seconds
		/// </summary>
		private HarborSail harborSail;
		private bool harborSailRead;
		private List<HarborSail.Pose> lanePlaces;
		private Lane laneWay;
		private int laneNext;
		private float laneNextAt;

		/// <summary>
		/// Since when the boat has waited for its way to be free, or -1, when it looks again, in Time.time seconds, and
		/// whether it had to wait when it last looked
		/// </summary>
		private float laneWaitSince = -1f;
		private float nextLaneLook;
		private bool laneTaken;

		/// <summary>
		/// Gets how the boat sails between its berth in a harbor and open water
		/// </summary>
		/// <returns>The way, or null when it has no berth in a harbor</returns>
		internal HarborSail HarborWay()
		{
			if (!harborSailRead && Valid())
			{
				harborSail = HarborSail.Of(nview.GetZDO());
				harborSailRead = true;
			}
			return(harborSail);
		}

		/// <summary>
		/// Has a boat lying in its berth in a harbor sail out by its way there as it sets off, on its owner. One with no
		/// berth in a harbor, or that lies elsewhere, makes for its road at once
		/// </summary>
		private void LeaveBerth()
		{
			SetLane((InHarborBerth(Ship) ? Lane.Out : Lane.None), false);
		}

		/// <summary>
		/// Checks whether a ship lies in its berth in a harbor, which it has a way out of
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <returns>False when it lies elsewhere, or has no berth in a harbor</returns>
		internal static bool InHarborBerth(Ship ship)
		{
			HarborSail way = HarborSail.Of(ship.m_nview.GetZDO());
			Vector3 at = ship.transform.position;
			return(way != null && Vector2.Distance(way.Poses[0].At, new Vector2(at.x, at.z)) <= BoatHomes.HomeReach);
		}

		/// <summary>
		/// Checks whether the boat is on its way through a harbor
		/// </summary>
		/// <returns>True when it is</returns>
		private bool InLane()
		{
			return(nview.GetZDO().GetInt(LaneKey) != (int)Lane.None);
		}

		/// <summary>
		/// Holds the boat still on its way through a harbor for someone who fell off it to swim back, as it has no room to
		/// come about for them
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void HoldInLane(float dt)
		{
			Glide(dt, Vector3.zero, 0f);
			laneNextAt = Time.time;
		}

		/// <summary>
		/// Moves the boat along its way through a harbor, out to open water, where it goes on along its road, or in to its
		/// berth, where it lets its crew off. It lets them off where it is when it gets no farther for LaneStuck seconds
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>False when it's not on its way through one</returns>
		private bool UpdateLane(float dt)
		{
			ZDO zdo = nview.GetZDO();
			Lane lane = (Lane)zdo.GetInt(LaneKey);
			if (lane == Lane.None)
			{
				return(false);
			}
			HarborSail way = HarborWay();
			if (way == null)
			{
				SetLane(Lane.None, false);
				return(false);
			}
			ForgetStuck();
			UpdateTalk();
			if (!zdo.GetBool(LaneBusyKey))
			{
				if (WaitsForLane(way))
				{
					Glide(dt, Vector3.zero, 0f);
					return(true);
				}
				zdo.Set(LaneBusyKey, true);
			}
			HarborSail.Pose lying = Lying();
			if (lanePlaces == null || laneWay != lane)
			{
				lanePlaces = ((lane == Lane.Out) ? way.Out() : way.In());
				laneWay = lane;
				laneNext = HarborSail.Nearest(lanePlaces, lying);
				laneNextAt = Time.time;
			}
			if (lane == Lane.In && VillageDocks.ShipNear(PlaceOf(way.Poses[0]), Ship))
			{
				GiveUpLane("another ship lies in its berth");
				return(true);
			}
			int before = laneNext;
			bool there = HarborSail.Follow(lanePlaces, lying, ref laneNext, out Vector2 velocity, out float turn);
			if (there && lane == Lane.Out)
			{
				Plugin.Log.LogInfo("Boat: " + Key + " is out of its harbor at " + Coords.Of(transform.position));
				TestLog.Count("Boats", "sailed out of a harbor");
				SetLane(Lane.None, false);
				return(false);
			}
			if (there)
			{
				Glide(dt, Vector3.zero, 0f);
				LandHo();
				Plugin.Log.LogInfo("Boat: " + Key + " is back in its berth in the harbor at " + Coords.Of(transform.position));
				TestLog.Count("Boats", "sailed in to a harbor");
				SetLane(Lane.None, false);
				zdo.Set(KeptKey, true);
				SetPhase(Phase.Landing);
				return(true);
			}
			if (laneNext > before)
			{
				laneNextAt = Time.time;
			}
			else if (Time.time - laneNextAt > LaneStuck)
			{
				GiveUpLane("it's stuck on its way " + ((lane == Lane.Out) ? "out" : "in") + ", at place " + (laneNext + 1) + " of " + lanePlaces.Count);
				return(true);
			}
			Glide(dt, new Vector3(velocity.x, 0f, velocity.y), turn);
			return(true);
		}

		/// <summary>
		/// Brings the boat from the sea to the end of its way in to its berth in a harbor, waiting for that way to be free
		/// first, and starts it along it
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="way">The way</param>
		/// <param name="end">Where it starts from open water, the end of the boat's road</param>
		private void ComeInToHarbor(float dt, HarborSail way, Vector3 end)
		{
			ZDO zdo = nview.GetZDO();
			ForgetStuck();
			UpdateTalk();
			if (!zdo.GetBool(LaneBusyKey))
			{
				if (WaitsForLane(way))
				{
					Hold();
					Brake(dt, 0f);
					return;
				}
				zdo.Set(LaneBusyKey, true);
				dockSince = Time.time;
			}
			// One loaded again on its way here is timed from then
			dockSince = ((dockSince < 0f) ? Time.time : dockSince);
			float distance = Utils.DistanceXZ(transform.position, end);
			if (distance <= LaneReach)
			{
				SetLane(Lane.In, true);
				return;
			}
			if (Time.time - dockSince > DockMost)
			{
				GiveUpLane("it couldn't get to its harbor in " + DockMost.ToString("F0") + "s");
				return;
			}
			Helm(dt, end, BoatRules.ComeInSpeed(distance));
			Brake(dt, BoatRules.DockApproachSpeed(distance));
		}

		/// <summary>
		/// Checks whether the boat waits before it starts along its way through a harbor - while another of the vikings'
		/// boats is under way where the two could meet, or one is out fetching someone from the water near it, but for
		/// LaneWaitMost seconds at most
		/// </summary>
		/// <param name="way">Its way</param>
		/// <returns>True when it waits</returns>
		private bool WaitsForLane(HarborSail way)
		{
			laneWaitSince = ((laneWaitSince < 0f) ? Time.time : laneWaitSince);
			if (Time.time >= nextLaneLook)
			{
				nextLaneLook = Time.time + LaneLook;
				laneTaken = (All.Exists((VikingBoat other) => other != null && other != this && other.UnderWayInHarbor(way, HalfLength())) || Ships().Exists((Ship ship) => HarborBoat.Working(ship) && way.Near(new Vector2(ship.transform.position.x, ship.transform.position.z), LaneClear)));
			}
			if (laneTaken && Time.time - laneWaitSince < LaneWaitMost)
			{
				return(true);
			}
			laneWaitSince = -1f;
			nextLaneLook = 0f;
			return(false);
		}

		/// <summary>
		/// Checks whether the boat is under way in a harbor where it could meet one sailing another way
		/// </summary>
		/// <param name="other">The other boat's way</param>
		/// <param name="otherHalf">How far that boat reaches from its middle to its bow, in meters</param>
		/// <returns>True when it is</returns>
		private bool UnderWayInHarbor(HarborSail other, float otherHalf)
		{
			return(Valid() && nview.GetZDO().GetBool(LaneBusyKey) && HarborWay() != null && HarborWay().Meets(other, HalfLength() + otherHalf));
		}

		/// <summary>
		/// Gets how far the boat reaches from its middle to its bow
		/// </summary>
		/// <returns>How far, in meters</returns>
		private float HalfLength()
		{
			VillageDocks.HalfSize(Utils.GetPrefabName(gameObject), out float _, out float halfLength);
			return(halfLength);
		}

		/// <summary>
		/// Gives up on the boat's way through a harbor, letting its crew off where it is - a quest's setting out to walk out
		/// on it instead. The boat is left, to be put back at its home (see BoatHomes.Update)
		/// </summary>
		/// <param name="why">Why, for the log</param>
		private void GiveUpLane(string why)
		{
			Plugin.Log.LogInfo("Boat: " + Key + " at " + Coords.Of(transform.position) + " gives up its way through the harbor, as " + why + ", and lets its crew off there");
			TestLog.Count("Boats", "gave up on their way through a harbor");
			bool leaving = (nview.GetZDO().GetInt(LaneKey) == (int)Lane.Out);
			Glide(Time.deltaTime, Vector3.zero, 0f);
			SetLane(Lane.None, false);
			if (leaving && OnQuest() && !Homeward())
			{
				LetCrewOffAtLaunch();
				return;
			}
			nview.GetZDO().Set(KeptKey, true);
			SetPhase(Phase.Landing);
		}

		/// <summary>
		/// Notes which way the boat sails along its way through a harbor, on its owner
		/// </summary>
		/// <param name="lane">Which way, or None once it's through</param>
		/// <param name="busy">Whether others wait for it</param>
		private void SetLane(Lane lane, bool busy)
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(LaneKey, (int)lane);
			zdo.Set(LaneBusyKey, busy);
			lanePlaces = null;
			laneWaitSince = -1f;
			nextLaneLook = 0f;
			dockSince = -1f;
		}

		/// <summary>
		/// Gets where the boat lies
		/// </summary>
		/// <returns>The place</returns>
		private HarborSail.Pose Lying()
		{
			Vector3 at = transform.position;
			Vector3 forward = transform.forward;
			return(new HarborSail.Pose { At = new Vector2(at.x, at.z), Yaw = HarborSail.YawOf(new Vector2(forward.x, forward.z)) });
		}

		/// <summary>
		/// Gets the point on the water of a place on a boat's way through a harbor
		/// </summary>
		/// <param name="pose">The place</param>
		/// <returns>The point</returns>
		internal static Vector3 PlaceOf(HarborSail.Pose pose)
		{
			return(new Vector3(pose.At.x, ZoneSystem.instance.m_waterLevel, pose.At.y));
		}
	}
}
