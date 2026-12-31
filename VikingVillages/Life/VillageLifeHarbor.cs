using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC or NPC viking knocked into a harbor's water getting out of it, and one on the decks fetching it by boat when it
	/// can't
	/// </summary>
	/// <remarks>
	/// The swimmer makes for the nearest tall ladder, stairs, shore or boat its stamina gets it to (see HarborWayOut).
	/// When there's none, it treads water, which takes no stamina, and shouts for help, noting so on its ZDO. One on the
	/// decks then takes the nearest moored boat out to it (see HarborBoat), the swimmer climbs on, and the boat goes back
	/// to its berth. How far along each is isn't saved, since it all follows from where they are: loading in the water,
	/// one looks for a way out again, and loading on a boat, one takes it back to its berth. It works the same with or
	/// without a village. One who jumps in to get to the other side swims for a way out picked beforehand (see
	/// StartsAcrossHarbor)
	/// </remarks>
	internal partial class VillageLife
	{
		/// <summary>
		/// What a viking does about a harbor's water - nothing, swim for a way out, sit on a boat that's fetching it, walk
		/// to a boat to fetch someone, steer it, or jump in to swim across
		/// </summary>
		private enum HarborPart
		{
			None,
			Swimming,
			Aboard,
			Fetching,
			Helm,
			Crossing
		}

		/// <summary>
		/// On a viking treading water, until when it calls for help, in ZNet time ticks, renewed while it does, and how long
		/// it counts for, in seconds
		/// </summary>
		private static readonly int HarborHelpKey = "kriona.VikingVillages.harborHelp".GetStableHashCode();
		private const float HarborHelpTime = 6f;

		/// <summary>
		/// How often a swimmer without a way out looks for one, and at the soonest when a boat comes near, how long it can
		/// get no nearer a way out before it tries another, and how long after climbing a ladder being back in the water
		/// means the ladder leads nowhere, in seconds
		/// </summary>
		private const float HarborLook = 10f;
		private const float HarborLookSoonest = 3f;
		private const float HarborHeldUp = 8f;
		private const float HarborLadderFailed = 5f;

		/// <summary>
		/// How near a point of its way a swimmer comes before it makes for the next, how much nearer it has to get to count
		/// as getting on, how near another a way out it was held up at is passed over, how far a boat can drift before the
		/// way to it is looked for again, and from how far its crew hauls a swimmer in, in meters
		/// </summary>
		private const float HarborPointReach = 1f;
		private const float HarborGain = 1f;
		private const float HarborPassedReach = 3f;
		private const float HarborDrift = 4f;
		private const float HarborHaulReach = 8f;

		/// <summary>
		/// How long a swimmer waits for help before it's lifted onto the nearest deck, without and with a boat on its way,
		/// in seconds
		/// </summary>
		private const float HarborLiftAfter = 180f;
		private const float HarborLiftWithBoat = 360f;

		/// <summary>
		/// How often those on the decks look for someone calling, in seconds, how far a boat can be from the one calling and
		/// a viking from the boat, how far from a boat the deck beside it can be, and how near that a viking gets on, in
		/// meters
		/// </summary>
		private const float HarborCallLook = 2f;
		private const float HarborBoatFarthest = 120f;
		private const float HarborHelperFarthest = 80f;
		private const float HarborDeckReach = 12f;
		private const float HarborBoardReach = 1.2f;

		/// <summary>
		/// How long a viking takes to get to a boat at most, how long it isn't sent to one after that, how long the boat can
		/// get no nearer before its way is looked for again, how long it stays out once no one is calling, how long the
		/// whole trip takes at most, and how long after a boat is let go those on it get off, in seconds
		/// </summary>
		private const float HarborFetchMost = 60f;
		private const float HarborRefuse = 60f;
		private const float HarborBoatStuck = 10f;
		private const float HarborQuiet = 2f;
		private const float HarborTripMost = 300f;
		private const float HarborSettle = 1.5f;

		/// <summary>
		/// How near the one calling the boat stops, how near the end of its way out its way home starts, how near its berth
		/// it's worked in sideways, and how far from it a boat counts as out, in meters, and how many times a stuck boat
		/// looks for another way
		/// </summary>
		private const float HarborStopReach = 6f;
		private const float HarborHomeReach = 3f;
		private const float HarborBerthReach = 2.5f;
		private const float HarborOutOfBerth = 5f;
		private const int HarborBoatTries = 4;

		/// <summary>
		/// The vikings in a harbor's water or on its boats, on their owner, which its barrier lets be
		/// </summary>
		private static readonly HashSet<Character> offDecks = new HashSet<Character>();

		/// <summary>
		/// When this client next looks for someone calling, and until when each ship isn't sent out, in Time.time seconds
		/// </summary>
		private static float nextHarborCallLook;
		private static readonly Dictionary<Ship, float> harborShipsRefused = new Dictionary<Ship, float>();

		/// <summary>
		/// What the viking does about the harbor's water, since when, and until when it's left for the barrier to lift out,
		/// in Time.time seconds
		/// </summary>
		private HarborPart harborPart = HarborPart.None;
		private float harborSince;
		private float harborLiftUntil;

		/// <summary>
		/// For a swimmer, the way out it makes for and the point of the way it's at, the ways out it was held up at, when it
		/// next looks for one, when it last did, the nearest it has got to the next point and when, when it next shouts,
		/// whether it has been logged as stranded, and the deck it came off
		/// </summary>
		private HarborWayOut harborWay;
		private int harborPoint;
		private readonly List<Vector3> harborPassed = new List<Vector3>();
		private float nextHarborLook;
		private float lastHarborLook;
		private float harborBest;
		private float harborBestAt;
		private float nextHarborShout;
		private bool harborLogged;
		private Vector3 harborHome;

		/// <summary>
		/// The ladder a swimmer last climbed, and when, in Time.time seconds
		/// </summary>
		private Vector3 harborLadder;
		private float harborLadderAt = -100f;

		/// <summary>
		/// For one on a boat or going to one, the ship, the spot on the deck it's boarded from, when it jumped, the ship's
		/// way and the point it's at, whether the way goes home, where the one it goes to was, how it's getting on, and
		/// since when no one calls or the ship is let go, in Time.time seconds, or -1
		/// </summary>
		private Ship harborShip;
		private Vector3 harborBoardFrom;
		private float harborJumpedAt;
		private List<Vector3> harborRoute;
		private int harborRoutePoint;
		private bool harborHomeward;
		private Vector3 harborCallerAt;
		private int harborBoatTries;
		private float harborQuietSince = -1f;

		/// <summary>
		/// Checks whether a viking is in a harbor's water or on one of its boats, where the barrier lets it be, on its owner
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is</returns>
		internal static bool OffDecks(Character character)
		{
			return(offDecks.Contains(character));
		}

		/// <summary>
		/// Checks whether a creature in a harbor's water gets out by itself or is fetched, rather than being lifted out - a
		/// PC or NPC viking living its life, but for one given up on (see GiveUpInHarbor)
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it does</returns>
		internal static bool GetsOutOfWater(Character character)
		{
			VillageLife life = character.GetComponent<VillageLife>();
			return(life != null && life.tryOut == TryOut.None && Time.time >= life.harborLiftUntil && !character.m_nview.GetZDO().GetBool(StillKey) && !life.IsValkyrieRider());
		}

		/// <summary>
		/// Gets the viking out of a harbor's water, or has it fetch someone who can't get out, on its owner
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True when it took the update over</returns>
		private bool UpdateHarbor(float dt)
		{
			if (harborPart == HarborPart.None && !CalmWater.Any)
			{
				return(false);
			}
			if (nview == null || !nview.IsValid() || !nview.IsOwner() || humanoid.IsDead() || ZoneSystem.instance == null)
			{
				ForgetHarbor();
				return(false);
			}
			ZDO zdo = nview.GetZDO();
			if (crossing != Crossing.None || VikingBoat.BoardOf(zdo) != Crossing.None)
			{
				EndHarbor(zdo);
				return(false);
			}
			switch (harborPart)
			{
				case HarborPart.Swimming:
					return(SwimOutOfHarbor(dt, zdo));
				case HarborPart.Aboard:
					return(RideInHarbor(zdo));
				case HarborPart.Fetching:
					return(WalkToHarborBoat(dt, zdo));
				case HarborPart.Helm:
					return(SteerHarborBoat(dt, zdo));
				case HarborPart.Crossing:
					return(CrossHarbor(dt, zdo));
			}
			if (!CalmWater.Near(transform.position, 0f))
			{
				return(false);
			}
			bool deep = (transform.position.y < ZoneSystem.instance.m_waterLevel - HarborEdge.WadeDepth);
			if (Time.time >= harborLiftUntil && deep && attachPoint == null && HarborEdge.InWater(transform.position))
			{
				StartHarborSwim();
				return(true);
			}
			Ship ship = humanoid.GetStandingOnShip();
			if (ship != null && attachPoint == null && VikingBoat.Of(ship) == null)
			{
				SitOnHarborBoat(zdo, ship);
				return(true);
			}
			if (Time.time >= nextHarborCallLook)
			{
				nextHarborCallLook = Time.time + HarborCallLook;
				AnswerHarborCalls();
			}
			return(harborPart != HarborPart.None);
		}

		/// <summary>
		/// Starts the viking looking for a way out of the harbor's water
		/// </summary>
		private void StartHarborSwim()
		{
			Interrupt("falling into a harbor's water");
			harborPart = HarborPart.Swimming;
			harborSince = Time.time;
			offDecks.Add(humanoid);
			harborWay = null;
			harborPassed.Clear();
			nextHarborLook = 0f;
			nextHarborShout = 0f;
			harborLogged = false;
			if (Time.time - harborLadderAt < HarborLadderFailed)
			{
				harborPassed.Add(harborLadder);
			}
			if (!HarborEdge.LastDeck(humanoid, out harborHome) && !HarborEdge.DeckBy(transform.position, HarborWayOut.Farthest, out harborHome))
			{
				harborHome = transform.position;
			}
			Plugin.Log.LogInfo("Harbor: " + LogName() + " fell into the water at " + Coords.Of(transform.position) + ", off the deck at " + Coords.Of(harborHome));
			TestLog.Count("City", "Fell into a harbor's water");
		}

		/// <summary>
		/// Swims the viking to its way out of the water, or has it tread water and shout for help while it has none
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True, as it takes the update over, and false once it's out</returns>
		private bool SwimOutOfHarbor(float dt, ZDO zdo)
		{
			Ship under = humanoid.GetStandingOnShip();
			if (under != null)
			{
				SitOnHarborBoat(zdo, under);
				return(true);
			}
			if (!humanoid.IsSwimming() && humanoid.IsOnGround() && !HarborEdge.InWater(transform.position))
			{
				Plugin.Log.LogInfo("Harbor: " + LogName() + " got out of the water at " + Coords.Of(transform.position) + " after " + (Time.time - harborSince).ToString("F0") + "s");
				TestLog.Count("City", (harborAcross ? "Swam across a harbor" : "Got out of a harbor's water"));
				EndHarbor(zdo);
				return(false);
			}
			if (harborWay == null && Time.time >= nextHarborLook)
			{
				FindHarborWayOut();
			}
			if (harborWay == null)
			{
				TreadInHarbor(zdo);
				return(true);
			}
			zdo.Set(HarborHelpKey, 0L);
			FollowHarborWay(zdo);
			return(true);
		}

		/// <summary>
		/// Works out how far the viking can still swim before it starts to drown
		/// </summary>
		/// <returns>How far, in meters</returns>
		private float HarborSwimLeft()
		{
			return(HarborSwimMeters((body != null) ? body.Stamina() : 0f));
		}

		/// <summary>
		/// Works out how far the viking can swim on some stamina
		/// </summary>
		/// <param name="stamina">The stamina</param>
		/// <returns>How far, in meters</returns>
		private float HarborSwimMeters(float stamina)
		{
			return((body != null && body.TiresSwimming()) ? BoatRules.SwimMetersLeft(stamina, humanoid.GetSkillFactor(Skills.SkillType.Swim), LivingVikingBody.SwimStaminaRate(), humanoid.m_swimSpeed) : float.MaxValue);
		}

		/// <summary>
		/// Looks for the nearest way out of the water the viking can reach, logging once when no stairs, shore or tall
		/// ladder is one - which the harbor's blueprints should have given it
		/// </summary>
		private void FindHarborWayOut()
		{
			StopSwimAcross();
			lastHarborLook = Time.time;
			nextHarborLook = Time.time + HarborLook;
			List<HarborWayOut> ways = HarborWayOut.Find(humanoid, harborHome, (Vector3 at) => harborPassed.Exists((Vector3 passed) => Vector3.Distance(passed, at) < HarborPassedReach));
			float left = HarborSwimLeft();
			List<HarborWayOut> built = ways.FindAll((HarborWayOut way) => way.Out != HarborWayOut.Kind.Boat);
			if (!harborLogged && HarborWayOut.Pick(built, left) == null)
			{
				harborLogged = true;
				HarborWayOut nearest = HarborWayOut.Nearest(built);
				string why = ((nearest != null) ? "the nearest is " + nearest.Describe() + ", and its stamina only gets it " + (left * BoatRules.SwimMargin).ToString("F0") + "m" : "there's none with a way to it within " + HarborWayOut.Farthest.ToString("F0") + "m");
				string stamina = ((body != null) ? ", with " + body.Stamina().ToString("F0") + " of " + body.MaxStamina().ToString("F0") + " stamina" : "");
				string passed = ((harborPassed.Count > 0) ? ", after being held up at " + string.Join(", ", harborPassed.ConvertAll((Vector3 at) => Coords.Of(at))) : "");
				Plugin.Log.LogWarning("Harbor: " + LogName() + " can't reach any stairs, shore or tall ladder from the water at " + Coords.Of(transform.position) + " without taking damage - " + why + stamina + passed + ". They came off the deck at " + Coords.Of(harborHome) + ", so the blueprint there needs a way out of the water");
				TestLog.Count("City", "Couldn't get out of a harbor's water");
			}
			harborWay = HarborWayOut.Pick(ways, left);
			harborPoint = 0;
			harborBest = float.MaxValue;
			harborBestAt = Time.time;
			if (harborWay != null)
			{
				Plugin.Log.LogInfo("Harbor: " + LogName() + " swims for " + harborWay.Describe());
			}
		}

		/// <summary>
		/// Moves the swimmer along its way out - climbing a ladder or onto a boat once it's near enough, and trying another
		/// way when it's held up
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private void FollowHarborWay(ZDO zdo)
		{
			Vector3 at = transform.position;
			mover = "swimming out of the harbor";
			if (harborWay.Out == HarborWayOut.Kind.Boat)
			{
				Vector3 climb = ((harborWay.Ship != null) ? VikingBoat.LadderOf(harborWay.Ship, at) : Vector3.zero);
				if (harborWay.Ship != null && Vector3.Distance(climb, at) < ClimbReach)
				{
					SitOnHarborBoat(zdo, harborWay.Ship);
					return;
				}
				if (harborWay.Ship == null || Utils.DistanceXZ(climb, harborWay.At) > HarborDrift)
				{
					harborWay = null;
					nextHarborLook = lastHarborLook + HarborLookSoonest;
					return;
				}
			}
			if (harborWay.Out == HarborWayOut.Kind.Ladder)
			{
				if (harborWay.Ladder == null)
				{
					harborWay = null;
					nextHarborLook = 0f;
					return;
				}
				if (Vector3.Distance(harborWay.Ladder.transform.position, at) < harborWay.Ladder.m_useDistance)
				{
					if (!ClimbHarborLadder(harborWay.Ladder))
					{
						PassHarborWay("the ladder led nowhere");
					}
					return;
				}
			}
			while (harborPoint < harborWay.Path.Count - 1 && Utils.DistanceXZ(harborWay.Path[harborPoint], at) < HarborPointReach)
			{
				harborPoint++;
				harborBest = float.MaxValue;
			}
			Vector3 toward = harborWay.Path[harborPoint] - at;
			toward.y = 0f;
			if (toward.magnitude < harborBest - HarborGain)
			{
				harborBest = toward.magnitude;
				harborBestAt = Time.time;
			}
			else if (Time.time - harborBestAt > HarborHeldUp)
			{
				PassHarborWay("it got no nearer");
				return;
			}
			ai.MoveTowards(toward.normalized, true);
		}

		/// <summary>
		/// Gives up on the way out the swimmer makes for, so it looks for another
		/// </summary>
		/// <param name="why">Why, for the log</param>
		private void PassHarborWay(string why)
		{
			Plugin.Log.LogInfo("Harbor: " + LogName() + " gave up on " + harborWay.Describe() + " at " + Coords.Of(transform.position) + ", as " + why);
			harborPassed.Add(harborWay.At);
			harborWay = null;
			nextHarborLook = 0f;
		}

		/// <summary>
		/// Uses a tall ladder the way a player does, which puts the viking on the deck at its top (see Ladder.Interact)
		/// </summary>
		/// <param name="ladder">The ladder</param>
		/// <returns>False when it led no higher</returns>
		private bool ClimbHarborLadder(Ladder ladder)
		{
			float before = transform.position.y;
			// Through the interface, which reaches the Interact of a ladder that hides the game's
			((Interactable)ladder).Interact(humanoid, false, false);
			Vector3 at = transform.position;
			if (at.y < before + 1f)
			{
				return(false);
			}
			humanoid.m_body.position = at;
			humanoid.m_body.linearVelocity = Vector3.zero;
			humanoid.m_maxAirAltitude = at.y;
			harborLadder = ladder.transform.position;
			harborLadderAt = Time.time;
			Plugin.Log.LogInfo("Harbor: " + LogName() + " climbed the tall ladder at " + Coords.Of(harborLadder) + " to " + Coords.Of(at));
			return(true);
		}

		/// <summary>
		/// Has a swimmer with no way out tread water and shout for help, climbing onto the boat that comes for it - until it
		/// has waited too long
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private void TreadInHarbor(ZDO zdo)
		{
			mover = "treading water in the harbor";
			ai.StopMoving();
			if (zdo.GetLong(HarborHelpKey, 0L) < NetTime.Now() + NetTime.Ticks(HarborHelpTime / 2f))
			{
				zdo.Set(HarborHelpKey, NetTime.Now() + NetTime.Ticks(HarborHelpTime));
			}
			if (Time.time >= nextHarborShout)
			{
				nextHarborShout = Time.time + TreadCallInterval;
				if (!VillageDvergrSpeech.SayFirst(humanoid, DvergrMoment.Stranded, VikingSpeech.CallTime, VikingSpeech.CallCull))
				{
					VikingSpeech.SayFirst(humanoid, VikingRoadSpeech.Stranded(), VikingSpeech.CallTime, VikingSpeech.CallCull);
				}
			}
			Ship near = NearestShip(null, out Vector3 ladder, out float distance);
			bool fetched = (near != null && HarborBoat.Working(near));
			if (near != null && distance < (fetched ? HarborHaulReach : ClimbReach))
			{
				SitOnHarborBoat(zdo, near);
				return;
			}
			if (near != null)
			{
				Face(ladder);
				if (BoatRules.SwimsForBoat(HarborSwimLeft(), distance))
				{
					nextHarborLook = Mathf.Min(nextHarborLook, lastHarborLook + HarborLookSoonest);
				}
			}
			if (Time.time - harborSince > (HarborHelpComing(transform.position) ? HarborLiftWithBoat : HarborLiftAfter))
			{
				GiveUpInHarbor(zdo);
			}
		}

		/// <summary>
		/// Leaves a swimmer no one came for to the barrier, which lifts it onto the nearest deck (see HarborEdge.OffDeck)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private void GiveUpInHarbor(ZDO zdo)
		{
			Plugin.Log.LogWarning("Harbor: no boat got to " + LogName() + " in the water at " + Coords.Of(transform.position) + " in " + (Time.time - harborSince).ToString("F0") + "s");
			TestLog.Count("City", "Wasn't fetched out of a harbor's water");
			EndHarbor(zdo);
			harborLiftUntil = Time.time + HarborHelpTime;
		}

		/// <summary>
		/// Sits the viking on a boat's deck in a harbor, out of the way
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="ship">The ship</param>
		private void SitOnHarborBoat(ZDO zdo, Ship ship)
		{
			bool swam = (harborPart == HarborPart.Swimming);
			StopSwimAcross();
			if (harborPart == HarborPart.None)
			{
				Interrupt("being on a harbor's boat");
			}
			if (!VikingBoat.DeckSpot(ship, transform.position, humanoid, out Vector3 deck))
			{
				deck = ship.transform.position;
			}
			SeatOnHarborBoat(ship, deck, ship.transform.forward, VikingPoses.FloorPose);
			harborPart = HarborPart.Aboard;
			harborSince = Time.time;
			harborQuietSince = -1f;
			harborWay = null;
			offDecks.Add(humanoid);
			zdo.Set(HarborHelpKey, 0L);
			Plugin.Log.LogInfo("Harbor: " + LogName() + " is on board the " + Utils.GetPrefabName(ship.gameObject) + " at " + Coords.Of(ship.transform.position));
			if (swam)
			{
				TestLog.Count("City", "Climbed onto a boat in a harbor");
				VikingSpeech.Say(humanoid, VikingRoadSpeech.BackAboard(), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
		}

		/// <summary>
		/// Holds the viking at a spot on a boat, in a pose
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="at">The spot</param>
		/// <param name="facing">Which way it faces</param>
		/// <param name="pose">The pose (see VikingPoses.SetShipPose)</param>
		private void SeatOnHarborBoat(Ship ship, Vector3 at, Vector3 facing, string pose)
		{
			LeaveRide();
			GameObject spot = new GameObject("vikingHarbor");
			spot.transform.SetParent(ship.transform, false);
			spot.transform.position = at;
			spot.transform.rotation = Quaternion.LookRotation(facing);
			rideSpot = spot.transform;
			harborShip = ship;
			Attach(rideSpot, ship.gameObject);
			VikingPoses.SetShipPose(humanoid, pose, true);
		}

		/// <summary>
		/// Keeps the viking seated on a boat while someone steers it, and gets it off once the boat is let go
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True, as it takes the update over</returns>
		private bool RideInHarbor(ZDO zdo)
		{
			mover = "on board a harbor's boat";
			ai.StopMoving();
			if (harborShip == null || attachPoint == null)
			{
				// Knocked off or sunk, it's in the water or on the boat's deck again
				EndHarbor(zdo);
				return(true);
			}
			Rigidbody hull = harborShip.m_body;
			if (HarborBoat.Working(harborShip) || (hull != null && hull.linearVelocity.magnitude >= PassengerStopSpeed))
			{
				harborQuietSince = -1f;
				return(true);
			}
			harborQuietSince = ((harborQuietSince < 0f) ? Time.time : harborQuietSince);
			if (Time.time - harborQuietSince < HarborSettle)
			{
				return(true);
			}
			harborQuietSince = Time.time;
			Ship ship = harborShip;
			// Left out on the water, like when the one steering it was killed, it's taken back to its berth first
			if (HarborBoat.Usable(ship) && !HarborRefused(ship) && HarborBoat.Berth(ship, out Vector3 berth, out Vector3 _) && Utils.DistanceXZ(ship.transform.position, berth) > HarborOutOfBerth)
			{
				HarborBoat.Use(ship);
				StartHarborHelm(ship, true);
				return(true);
			}
			GetOffHarborBoat(zdo, ship);
			return(true);
		}

		/// <summary>
		/// Gets the viking off a boat onto the harbor's decks - up a tall ladder in reach of it, as a player would, or
		/// otherwise put on the deck beside it
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="ship">The ship</param>
		private void GetOffHarborBoat(ZDO zdo, Ship ship)
		{
			Vector3 from = transform.position;
			Ladder ladder = HarborLadderBy(from);
			if (ladder != null)
			{
				LeaveRide();
				transform.position = from;
				if (ClimbHarborLadder(ladder))
				{
					EndHarbor(zdo);
					return;
				}
			}
			// Out on the water it stays seated, unless the boat has gone nowhere for as long as a swimmer waits
			float farthest = ((Time.time - harborSince > HarborLiftAfter) ? HarborWayOut.Farthest : HarborDeckReach);
			if (!HarborEdge.DeckBy(from, farthest, out Vector3 deck))
			{
				if (attachPoint == null)
				{
					EndHarbor(zdo);
				}
				return;
			}
			EndHarbor(zdo);
			PutOnHarborDeck(deck, ship);
		}

		/// <summary>
		/// Finds a tall ladder of the harbor's a viking on a boat can use from where it is
		/// </summary>
		/// <param name="from">Where it is</param>
		/// <returns>The ladder, or null when none is in reach</returns>
		private static Ladder HarborLadderBy(Vector3 from)
		{
			foreach (Collider collider in Physics.OverlapSphere(from, HarborDeckReach, LayerMask.GetMask("piece"), QueryTriggerInteraction.Ignore))
			{
				Ladder ladder = collider.GetComponent<Ladder>();
				if (ladder != null && ladder.GetComponentInParent<Ship>() == null && Vector3.Distance(ladder.transform.position, from) < ladder.m_useDistance)
				{
					return(ladder);
				}
			}
			return(null);
		}

		/// <summary>
		/// Puts the viking on a deck beside the boat it was on, as no tall ladder is in reach of it
		/// </summary>
		/// <param name="deck">The spot on the deck</param>
		/// <param name="ship">The ship</param>
		private void PutOnHarborDeck(Vector3 deck, Ship ship)
		{
			humanoid.m_body.position = deck;
			humanoid.m_body.linearVelocity = Vector3.zero;
			transform.position = deck;
			humanoid.m_maxAirAltitude = deck.y;
			Plugin.Log.LogInfo("Harbor: " + LogName() + " was put on the deck at " + Coords.Of(deck) + " from the " + Utils.GetPrefabName(ship.gameObject) + " at " + Coords.Of(ship.transform.position) + ", as no tall ladder is in reach of it");
			TestLog.Count("City", "Put on the deck from a harbor's boat");
		}

		/// <summary>
		/// Gets the viking off the boat it sailed in to a harbor, out of its seat already, onto the deck beside it, up a
		/// tall ladder where one is in reach - and back to its life from there (see Ashore)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>False when the boat has no berth in a harbor, or no deck is near</returns>
		private bool GetOffInHarbor(ZDO zdo)
		{
			if (myBoat.HarborWay() == null)
			{
				return(false);
			}
			Vector3 from = transform.position;
			Ladder ladder = HarborLadderBy(from);
			if (ladder == null || !ClimbHarborLadder(ladder))
			{
				if (!HarborEdge.DeckBy(from, HarborDeckReach, out Vector3 deck))
				{
					return(false);
				}
				PutOnHarborDeck(deck, myBoat.Ship);
			}
			// The crew of a boat vv_tryharbor sent out has no village to go back to
			if (HarborTryCommand.Placed(zdo))
			{
				zdo.Set(StillKey, true);
			}
			SetCrossing(zdo, Crossing.Landing);
			Ashore(zdo);
			return(true);
		}

		/// <summary>
		/// Checks whether a viking calls for help from a harbor's water, on any client
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it does</returns>
		private static bool CallsFromHarbor(Character character)
		{
			ZDO zdo = ((character != null && !character.IsDead() && character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO() : null);
			return(zdo != null && zdo.GetLong(HarborHelpKey, 0L) > NetTime.Now());
		}

		/// <summary>
		/// Finds the viking calling from the water nearest a point
		/// </summary>
		/// <param name="from">The point</param>
		/// <returns>The viking, or null when none within HarborBoatFarthest calls</returns>
		private static Character HarborCaller(Vector3 from)
		{
			Character nearest = null;
			float best = HarborBoatFarthest;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (CallsFromHarbor(character) && Utils.DistanceXZ(character.transform.position, from) < best)
				{
					best = Utils.DistanceXZ(character.transform.position, from);
					nearest = character;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether a boat is being used near a point, on any client
		/// </summary>
		/// <param name="at">The point</param>
		/// <returns>True when one is</returns>
		private static bool HarborHelpComing(Vector3 at)
		{
			return(VikingBoat.Ships().Exists((Ship ship) => HarborBoat.Working(ship) && Utils.DistanceXZ(ship.transform.position, at) <= HarborBoatFarthest));
		}

		/// <summary>
		/// Checks whether a ship isn't sent out for now, having had no way or failed to get there
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <returns>True when it isn't</returns>
		private static bool HarborRefused(Ship ship)
		{
			return(harborShipsRefused.TryGetValue(ship, out float until) && Time.time < until);
		}

		/// <summary>
		/// Sends the viking nearest the nearest boat with a way to someone calling from the water, on the client that owns
		/// it, unless a boat is on its way already
		/// </summary>
		private static void AnswerHarborCalls()
		{
			foreach (Character caller in Character.GetAllCharacters())
			{
				if (!CallsFromHarbor(caller) || HarborHelpComing(caller.transform.position))
				{
					continue;
				}
				Vector3 at = caller.transform.position;
				List<Ship> near = new List<Ship>(VikingBoat.Ships()).FindAll((Ship ship) => Utils.DistanceXZ(ship.transform.position, at) <= HarborBoatFarthest && HarborBoat.Usable(ship) && !HarborRefused(ship));
				near.Sort((Ship a, Ship b) => Utils.DistanceXZ(a.transform.position, at).CompareTo(Utils.DistanceXZ(b.transform.position, at)));
				foreach (Ship ship in near)
				{
					if (!HarborEdge.DeckBy(ship.transform.position, HarborDeckReach, out Vector3 deck))
					{
						harborShipsRefused[ship] = Time.time + HarborRefuse;
						continue;
					}
					VillageLife helper = HarborHelper(deck);
					if (helper == null)
					{
						continue;
					}
					if (HarborBoat.FindRoute(ship, ship.transform.position, at, HarborStopReach) == null)
					{
						harborShipsRefused[ship] = Time.time + HarborRefuse;
						Plugin.Log.LogInfo("Harbor: the " + Utils.GetPrefabName(ship.gameObject) + " at " + Coords.Of(ship.transform.position) + " has no way to " + TestLog.Name(caller) + " in the water at " + Coords.Of(at));
						continue;
					}
					helper.StartHarborFetch(ship, deck, caller);
					return;
				}
			}
		}

		/// <summary>
		/// Finds the viking nearest a deck who can go and fetch someone, of those this client owns
		/// </summary>
		/// <param name="deck">The deck, beside the boat</param>
		/// <returns>The viking, or null when there's none within HarborHelperFarthest</returns>
		private static VillageLife HarborHelper(Vector3 deck)
		{
			VillageLife nearest = null;
			float best = HarborHelperFarthest;
			foreach (VillageLife life in All)
			{
				if (life != null && life.CanFetchInHarbor() && Vector3.Distance(life.transform.position, deck) < best)
				{
					best = Vector3.Distance(life.transform.position, deck);
					nearest = life;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether the viking can drop what it's doing to fetch someone by boat - awake, on its feet, in no danger and
		/// not in the middle of something that isn't its own to leave
		/// </summary>
		/// <returns>True when it can</returns>
		private bool CanFetchInHarbor()
		{
			if (nview == null || !nview.IsValid() || !nview.IsOwner() || humanoid == null || humanoid.IsDead() || viking == null || harborPart != HarborPart.None || crossing != Crossing.None || tryOut != TryOut.None)
			{
				return(false);
			}
			ZDO zdo = nview.GetZDO();
			if (zdo.GetBool(StillKey) || zdo.GetBool(VillageFounding.LeavingKey) || VikingBoat.BoardOf(zdo) != Crossing.None || QuestVisits.Is(zdo) || OfEnvoy() || IsValkyrieRider() || ZombieState.IsRising(humanoid))
			{
				return(false);
			}
			// A traveler in the saddle stays with their animal
			if (IsTraveler() && attachPoint != null)
			{
				return(false);
			}
			return(!Asleep() && !humanoid.IsSwimming() && viking.NoDangerNear() && CalmWater.Near(transform.position, HarborHelperFarthest));
		}

		/// <summary>
		/// Sends the viking to a boat to fetch someone, calling out to them
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="deck">The spot on the deck it's boarded from</param>
		/// <param name="caller">Who it fetches</param>
		private void StartHarborFetch(Ship ship, Vector3 deck, Character caller)
		{
			Interrupt("fetching someone out of a harbor's water");
			harborPart = HarborPart.Fetching;
			harborSince = Time.time;
			harborShip = ship;
			harborBoardFrom = deck;
			moveFailed = false;
			HarborBoat.Use(ship);
			string name = VikingNames.Get(caller);
			if (!VillageDvergrSpeech.SayFirst(humanoid, DvergrMoment.Fetch, VikingSpeech.CallTime, VikingSpeech.CallCull, name))
			{
				VikingSpeech.SayFirst(humanoid, VikingRoadSpeech.Fetch(name), VikingSpeech.CallTime, VikingSpeech.CallCull);
			}
			Plugin.Log.LogInfo("Harbor: " + LogName() + " takes the " + Utils.GetPrefabName(ship.gameObject) + " at " + Coords.Of(ship.transform.position) + " to fetch " + TestLog.Name(caller) + " at " + Coords.Of(caller.transform.position));
			TestLog.Count("City", "Sent a boat for someone in a harbor's water");
		}

		/// <summary>
		/// Runs the viking to the deck beside its boat and jumps it on board, unless no one calls anymore, it's in danger or
		/// it can't get there
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it took the update over</returns>
		private bool WalkToHarborBoat(float dt, ZDO zdo)
		{
			if (humanoid.IsSwimming() && HarborEdge.InWater(transform.position))
			{
				HarborBoat.LetGo(harborShip, true);
				EndHarbor(zdo);
				return(true);
			}
			if (harborShip == null || !viking.NoDangerNear() || HarborCaller(harborShip.transform.position) == null)
			{
				HarborBoat.LetGo(harborShip, true);
				EndHarbor(zdo);
				return(false);
			}
			HarborBoat.Use(harborShip);
			if (Vector3.Distance(transform.position, harborBoardFrom) <= HarborBoardReach)
			{
				Transform helm = HarborBoat.HelmOf(harborShip);
				StartHarborHelm(harborShip, false);
				Face(helm.position);
				humanoid.ForceJump(BoatRules.Leap(transform.position, helm.position, JumpUp, -Physics.gravity.y, LeapMost));
				return(true);
			}
			mover = "running to a boat to fetch someone";
			Go(dt, harborBoardFrom, HarborBoardReach / 2f, true);
			if (moveFailed || Time.time - harborSince > HarborFetchMost)
			{
				Plugin.Log.LogInfo("Harbor: " + LogName() + " couldn't get to the boat at " + Coords.Of(harborShip.transform.position) + " from " + Coords.Of(transform.position));
				moveFailed = false;
				harborShipsRefused[harborShip] = Time.time + HarborRefuse;
				HarborBoat.LetGo(harborShip, true);
				EndHarbor(zdo);
			}
			return(true);
		}

		/// <summary>
		/// Has the viking take a boat's helm
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="homeward">Whether it only takes it back to its berth</param>
		private void StartHarborHelm(Ship ship, bool homeward)
		{
			harborPart = HarborPart.Helm;
			harborShip = ship;
			harborSince = Time.time;
			harborJumpedAt = Time.time;
			harborRoute = null;
			harborHomeward = homeward;
			harborBoatTries = 0;
			harborQuietSince = -1f;
			offDecks.Add(humanoid);
		}

		/// <summary>
		/// Steers the boat to whoever calls from the water, waits there while they climb on, and takes it back to its berth
		/// once no one calls
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True, as it takes the update over</returns>
		private bool SteerHarborBoat(float dt, ZDO zdo)
		{
			if (harborShip == null)
			{
				EndHarbor(zdo);
				return(true);
			}
			HarborBoat.Use(harborShip);
			Transform helm = HarborBoat.HelmOf(harborShip);
			if (rideSpot == null || attachPoint == null)
			{
				if (Time.time - harborJumpedAt < JumpLand && humanoid.GetStandingOnShip() != harborShip && !humanoid.InWater())
				{
					mover = "jumping on board a boat";
					return(true);
				}
				SeatOnHarborBoat(harborShip, helm.position, helm.forward, harborShip.m_shipControlls.m_attachAnimation);
			}
			else if (Utils.DistanceXZ(rideSpot.position, helm.position) > HarborPointReach)
			{
				// One who sat on the deck moves to the helm
				SeatOnHarborBoat(harborShip, helm.position, helm.forward, harborShip.m_shipControlls.m_attachAnimation);
			}
			mover = "at the helm of a harbor's boat";
			ai.StopMoving();
			Vector3 at = harborShip.transform.position;
			if (Time.time - harborSince > HarborTripMost)
			{
				FinishHarborTrip(zdo, false);
				return(true);
			}
			Character caller = (harborHomeward ? null : HarborCaller(at));
			if (caller == null && !harborHomeward)
			{
				// One swimming for the boat has stopped calling, so it waits a moment and only leaves once they're on it
				harborQuietSince = ((harborQuietSince < 0f) ? Time.time : harborQuietSince);
				VikingBoat.Push(harborShip, dt, Vector3.zero, 0f);
				if (Time.time - harborQuietSince >= HarborQuiet && !SwimmerNearHarborBoat(at))
				{
					harborHomeward = true;
					harborRoute = null;
					harborBoatTries = 0;
				}
				return(true);
			}
			harborQuietSince = -1f;
			if (harborHomeward)
			{
				SteerHome(dt, zdo, at);
				return(true);
			}
			Vector3 to = caller.transform.position;
			if (harborRoute == null || Utils.DistanceXZ(to, harborCallerAt) > HarborDrift)
			{
				harborCallerAt = to;
				if (!SetHarborRoute(HarborBoat.FindRoute(harborShip, at, to, HarborStopReach)))
				{
					Plugin.Log.LogInfo("Harbor: the boat of " + LogName() + " at " + Coords.Of(at) + " has no way on to " + TestLog.Name(caller) + " at " + Coords.Of(to));
					harborShipsRefused[harborShip] = Time.time + HarborRefuse;
					harborHomeward = true;
					return(true);
				}
			}
			if (FollowHarborRoute(dt, at))
			{
				VikingBoat.Push(harborShip, dt, Vector3.zero, 0f);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a viking is swimming near the boat, on its way to climb on
		/// </summary>
		/// <param name="at">Where the boat is</param>
		/// <returns>True when one is</returns>
		private static bool SwimmerNearHarborBoat(Vector3 at)
		{
			return(Character.GetAllCharacters().Exists((Character character) => character != null && !character.IsDead() && VikingCore.IsPlayerLikeViking(character) && character.IsSwimming() && Utils.DistanceXZ(character.transform.position, at) <= HarborHaulReach * 2f));
		}

		/// <summary>
		/// Takes the boat back to its berth, working it in sideways at the end, the way it lay
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="at">Where the boat is</param>
		private void SteerHome(float dt, ZDO zdo, Vector3 at)
		{
			if (!HarborBoat.Berth(harborShip, out Vector3 berth, out Vector3 facing))
			{
				FinishHarborTrip(zdo, false);
				return;
			}
			if (Utils.DistanceXZ(at, berth) <= HarborBerthReach)
			{
				if (BoatRules.HarborStep(at, harborShip.transform.forward, berth, facing, out Vector3 velocity, out float turn))
				{
					FinishHarborTrip(zdo, true);
					return;
				}
				VikingBoat.Push(harborShip, dt, velocity, turn);
				return;
			}
			if (harborRoute == null)
			{
				// Looked for from the berth out, since the room beside the deck there is tight
				List<Vector3> way = HarborBoat.FindRoute(harborShip, berth, at, HarborHomeReach);
				way?.Reverse();
				if (!SetHarborRoute(way))
				{
					Plugin.Log.LogInfo("Harbor: the boat of " + LogName() + " at " + Coords.Of(at) + " has no way back to its berth at " + Coords.Of(berth));
					FinishHarborTrip(zdo, false);
					return;
				}
			}
			FollowHarborRoute(dt, at);
		}

		/// <summary>
		/// Gives the boat a way to go
		/// </summary>
		/// <param name="way">The way, or null</param>
		/// <returns>False when there's none</returns>
		private bool SetHarborRoute(List<Vector3> way)
		{
			harborRoute = way;
			harborRoutePoint = 0;
			harborBest = float.MaxValue;
			harborBestAt = Time.time;
			return(way != null);
		}

		/// <summary>
		/// Moves the boat along its way, looking for another when it's stuck, and giving up after HarborBoatTries
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="at">Where the boat is</param>
		/// <returns>True once it's at the end of its way</returns>
		private bool FollowHarborRoute(float dt, Vector3 at)
		{
			if (harborRoutePoint >= harborRoute.Count)
			{
				return(true);
			}
			Vector3 point = harborRoute[harborRoutePoint];
			if (BoatRules.HarborStep(at, harborShip.transform.forward, point, Vector3.zero, out Vector3 velocity, out float turn))
			{
				harborRoutePoint++;
				harborBest = float.MaxValue;
				harborBestAt = Time.time;
				return(harborRoutePoint >= harborRoute.Count);
			}
			VikingBoat.Push(harborShip, dt, velocity, turn);
			float distance = Utils.DistanceXZ(at, point);
			if (distance < harborBest - HarborGain / 2f)
			{
				harborBest = distance;
				harborBestAt = Time.time;
			}
			else if (Time.time - harborBestAt > HarborBoatStuck)
			{
				harborRoute = null;
				harborBoatTries++;
				Plugin.Log.LogInfo("Harbor: the boat of " + LogName() + " is stuck at " + Coords.Of(at) + " on its way to " + Coords.Of(point));
				if (harborBoatTries >= HarborBoatTries)
				{
					harborShipsRefused[harborShip] = Time.time + HarborRefuse;
					harborSince = (harborHomeward ? Time.time - HarborTripMost - 1f : harborSince);
					harborHomeward = true;
					harborBoatTries = 0;
				}
			}
			return(false);
		}

		/// <summary>
		/// Ends the boat's trip, everyone on it getting off next (see RideInHarbor)
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="berthed">Whether the boat is back in its berth</param>
		private void FinishHarborTrip(ZDO zdo, bool berthed)
		{
			Ship ship = harborShip;
			VikingBoat.Push(ship, 1f, Vector3.zero, 0f);
			Plugin.Log.LogInfo("Harbor: " + LogName() + (berthed ? " is back in the berth at " : " leaves the boat out of its berth at ") + Coords.Of(ship.transform.position));
			TestLog.Count("City", (berthed ? "Brought a harbor's boat back" : "Left a harbor's boat out of its berth"));
			if (!berthed)
			{
				harborShipsRefused[ship] = Time.time + HarborRefuse;
			}
			HarborBoat.LetGo(ship, berthed);
			SitOnHarborBoat(zdo, ship);
		}

		/// <summary>
		/// Ends what the viking does about the harbor's water, back to its own life
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private void EndHarbor(ZDO zdo)
		{
			if (harborPart == HarborPart.None)
			{
				return;
			}
			if (zdo.GetLong(HarborHelpKey, 0L) != 0L)
			{
				zdo.Set(HarborHelpKey, 0L);
			}
			ForgetHarbor();
			ResetStuck();
		}

		/// <summary>
		/// Forgets what the viking did about the harbor's water, getting it off a boat's seat
		/// </summary>
		private void ForgetHarbor()
		{
			offDecks.Remove(humanoid);
			if (harborPart == HarborPart.Aboard || harborPart == HarborPart.Helm)
			{
				LeaveRide();
			}
			harborPart = HarborPart.None;
			harborWay = null;
			harborRoute = null;
			harborShip = null;
			harborCross = null;
			harborAcross = false;
		}

		/// <summary>
		/// Describes what the viking does about the harbor's water for the debug hover text and the test run's snapshot
		/// </summary>
		/// <returns>The description, or "" when it does nothing</returns>
		private string DescribeHarbor()
		{
			if (harborPart == HarborPart.None)
			{
				return("");
			}
			string line = "Harbor: " + harborPart.ToString().ToLowerInvariant() + " for " + (Time.time - harborSince).ToString("F0") + "s";
			if (harborPart == HarborPart.Swimming)
			{
				line += ", " + ((harborWay != null) ? "for " + harborWay.Describe() : "with no way out") + ((body != null) ? ", with " + body.Stamina().ToString("F0") + " stamina" : "");
			}
			else if (harborPart == HarborPart.Helm)
			{
				line += (harborHomeward ? ", back to the berth" : ", out to fetch someone");
			}
			else if (harborPart == HarborPart.Crossing && harborCross != null)
			{
				line += ", off the deck at " + Coords.Of(harborCross.Stand) + " for " + harborCross.Way.Describe();
			}
			return(line);
		}
	}
}
