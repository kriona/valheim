using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC or NPC viking whose bridges to where it's going are gone, jumping off its deck and swimming to a tall ladder on
	/// the other side
	/// </summary>
	/// <remarks>
	/// It keeps its job through the crossing, and its walk goes on from the other side. The swim itself is the one out of
	/// the water (see SwimOutOfHarbor), with the way out picked beforehand (see HarborCrossing)
	/// </remarks>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often a walk checks whether it's cut off, how long it has to stay that way before the viking sets off for the
		/// water, and how long a gap between checks starts that over, in seconds
		/// </summary>
		private const float CrossLook = 2f;
		private const float CrossAfter = 5f;
		private const float CrossGap = 5f;

		/// <summary>
		/// How long the viking doesn't look for a way across to a place again after finding none, and after a swim that
		/// didn't get it there, in seconds, and how near another place counts as the same one, in meters
		/// </summary>
		private const float CrossRefuse = 30f;
		private const float CrossRefuseFailed = 120f;
		private const float CrossSame = 5f;

		/// <summary>
		/// How near the harbor's water the viking has to be, and how near the spot it jumps from, in meters, and how long it
		/// can be in the air, in seconds
		/// </summary>
		private const float CrossNear = 20f;
		private const float CrossReach = 1.2f;
		private const float CrossAir = 4f;

		/// <summary>
		/// The way across, when the viking jumped or -1 before that, until when it rests on the edge or -1, and whether it's
		/// swimming across
		/// </summary>
		private HarborCrossing harborCross;
		private float harborLeaptAt = -1f;
		private float harborRestUntil = -1f;
		private bool harborAcross;

		/// <summary>
		/// Where the viking is cut off from, since when or -1, when that was last checked and when it's checked next, and
		/// until when it doesn't look for a way across to there, in Time.time seconds
		/// </summary>
		private Vector3 harborCutOffFrom;
		private float harborCutOffSince = -1f;
		private float lastCrossLook;
		private float nextCrossLook;
		private float harborCrossRefused;

		/// <summary>
		/// Checks whether the viking can jump into a harbor's water and swim - on its feet, in no danger, and not
		/// weighed down, pulling a cart or freezing
		/// </summary>
		/// <returns>True when it can</returns>
		private bool CanSwimAcross()
		{
			return(viking != null && attachPoint == null && !humanoid.IsAttached() && !humanoid.IsSwimming() && viking.NoDangerNear() && !humanoid.IsEncumbered() && GetsOutOfWater(humanoid) && !VikingWeather.FreezingFor(humanoid) && !Vagon.m_instances.Exists((Vagon cart) => CartHitch.IsHitched(cart, humanoid)));
		}

		/// <summary>
		/// Has a viking walking in a harbor swim across when no bridge leads to where it's going anymore, once that has been
		/// so for CrossAfter seconds - the navmesh takes a few to catch up with what's built and broken
		/// </summary>
		/// <param name="toward">Where it's walking - a door on its way, or the spot itself</param>
		/// <param name="reach">How near it has to get, in meters</param>
		/// <returns>True when it sets off for the water</returns>
		private bool StartsAcrossHarbor(Vector3 toward, float reach)
		{
			if (!CalmWater.Any || harborPart != HarborPart.None || Time.time < nextCrossLook || Pathfinding.instance == null)
			{
				return(false);
			}
			nextCrossLook = Time.time + CrossLook;
			bool same = (Vector3.Distance(toward, harborCutOffFrom) <= CrossSame);
			if ((same && Time.time < harborCrossRefused) || Vector3.Distance(toward, transform.position) <= Mathf.Max(reach, ArriveReach) || !CalmWater.Near(transform.position, CrossNear) || !CanSwimAcross())
			{
				return(false);
			}
			if (!HarborCrossing.CutOff(transform.position, toward, ai.m_pathAgentType, out Vector3 start, out Vector3 goal))
			{
				harborCutOffSince = -1f;
				return(false);
			}
			if (!same || harborCutOffSince < 0f || Time.time - lastCrossLook > CrossGap)
			{
				harborCutOffFrom = toward;
				harborCutOffSince = Time.time;
			}
			lastCrossLook = Time.time;
			if (Time.time - harborCutOffSince < CrossAfter)
			{
				return(false);
			}
			harborCross = HarborCrossing.Plan(start, goal, ai.m_pathAgentType, humanoid.m_swimDepth, HarborSwimMeters((body != null) ? body.MaxStamina() : 0f));
			if (harborCross == null)
			{
				RefuseCrossing(CrossRefuse);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Harbor: " + LogName() + " at " + Coords.Of(transform.position) + " is cut off from " + Coords.Of(toward) + " with no swim to there");
				}
				return(false);
			}
			harborPart = HarborPart.Crossing;
			harborSince = Time.time;
			harborLeaptAt = -1f;
			harborRestUntil = -1f;
			ai.StopMoving();
			Plugin.Log.LogInfo("Harbor: no bridge leads " + LogName() + " from " + Coords.Of(transform.position) + " to " + Coords.Of(toward) + ", so it jumps in at " + Coords.Of(harborCross.Stand) + " and swims for " + harborCross.Way.Describe() + (harborCross.Step ? ", on its way there" : ""));
			return(true);
		}

		/// <summary>
		/// Walks the viking to the deck's edge, has it rest there until it has the stamina for the swim, and jumps it into
		/// the water
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it took the update over</returns>
		private bool CrossHarbor(float dt, ZDO zdo)
		{
			if (HarborEdge.InWater(transform.position))
			{
				if (harborLeaptAt >= 0f)
				{
					StartSwimAcross();
				}
				else
				{
					// Knocked in on its way to the edge
					StartHarborSwim();
				}
				return(true);
			}
			if (harborLeaptAt >= 0f)
			{
				if (Time.time - harborLeaptAt < CrossAir)
				{
					mover = "jumping into the harbor";
					return(true);
				}
				return(GiveUpCrossing(zdo, "it didn't land in the water"));
			}
			if (!CanSwimAcross())
			{
				EndHarbor(zdo);
				return(false);
			}
			if (Utils.DistanceXZ(transform.position, harborCross.Stand) > CrossReach)
			{
				mover = "walking to the edge to swim across";
				Go(dt, harborCross.Stand, CrossReach / 2f, false);
				if (moveFailed || Time.time - harborSince > HarborFetchMost)
				{
					moveFailed = false;
					return(GiveUpCrossing(zdo, "it couldn't get to the edge"));
				}
				return(true);
			}
			ai.StopMoving();
			Face(harborCross.Landing);
			if (!BoatRules.SwimsForBoat(HarborSwimLeft(), harborCross.Way.Meters))
			{
				harborRestUntil = ((harborRestUntil < 0f) ? Time.time + BankRestMost : harborRestUntil);
				if (Time.time < harborRestUntil)
				{
					mover = "resting before swimming across";
					return(true);
				}
				return(GiveUpCrossing(zdo, "it was too tired for the swim"));
			}
			offDecks.Add(humanoid);
			harborLeaptAt = Time.time;
			mover = "jumping into the harbor";
			humanoid.ForceJump(BoatRules.Leap(transform.position, harborCross.Landing, JumpUp, -Physics.gravity.y, LeapMost));
			return(true);
		}

		/// <summary>
		/// Starts the viking swimming across, now it's in the water
		/// </summary>
		private void StartSwimAcross()
		{
			harborPart = HarborPart.Swimming;
			harborSince = Time.time;
			harborAcross = true;
			harborHome = harborCross.Stand;
			harborWay = harborCross.Way;
			harborPoint = 0;
			harborBest = float.MaxValue;
			harborBestAt = Time.time;
			harborPassed.Clear();
			nextHarborLook = 0f;
			nextHarborShout = 0f;
			harborLogged = false;
			offDecks.Add(humanoid);
			TestLog.Count("City", "Jumped into a harbor to swim across");
		}

		/// <summary>
		/// Has a viking whose swim across didn't work out get out of the water like any other, dropping what it was on its
		/// way to do
		/// </summary>
		private void StopSwimAcross()
		{
			if (!harborAcross)
			{
				return;
			}
			harborAcross = false;
			RefuseCrossing(CrossRefuseFailed);
			Interrupt("a swim across a harbor that didn't work out");
			TestLog.Count("City", "Didn't make it across a harbor");
		}

		/// <summary>
		/// Gives up on the way across before the viking is in the water
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="why">Why, for the log</param>
		/// <returns>False, as the viking goes on with its own life</returns>
		private bool GiveUpCrossing(ZDO zdo, string why)
		{
			Plugin.Log.LogInfo("Harbor: " + LogName() + " at " + Coords.Of(transform.position) + " doesn't swim across from " + Coords.Of(harborCross.Stand) + ", as " + why);
			RefuseCrossing(CrossRefuseFailed);
			EndHarbor(zdo);
			return(false);
		}

		/// <summary>
		/// Has the viking leave off looking for a way across to where it's cut off from for a while
		/// </summary>
		/// <param name="seconds">How long</param>
		private void RefuseCrossing(float seconds)
		{
			harborCrossRefused = Time.time + seconds;
			harborCutOffSince = -1f;
		}
	}
}
