using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Walking out from under a deck a viking's path starts on, like a village's dock (see UnderDeck)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Whether the viking has looked since it last got anywhere (see CheckStuck) for a way out from under a deck, so
		/// it looks once each time it's held up
		/// </summary>
		private bool underDeckTried;

		/// <summary>
		/// How far from the viking the navmesh its path starts on is looked for, in meters - as near as the game looks
		/// first, then farther (see Pathfinding.SnapToNavMesh)
		/// </summary>
		private const float DeckSnapNear = 1.5f;
		private const float DeckSnapFar = 3f;

		/// <summary>
		/// How far over the ground a deck is looked for from, how wide the look up is from its middle, so it doesn't slip
		/// between two floors, and how wide it is over a spot to come out at, so the body is clear of the deck's edge, in
		/// meters
		/// </summary>
		private const float DeckLookFrom = 0.6f;
		private const float DeckLookWidth = 0.2f;
		private const float DeckClearWidth = 0.4f;

		/// <summary>
		/// How much less room than its height a viking still tries to walk through, in meters - the ground's height
		/// between two spots is only known that well
		/// </summary>
		private const float DeckSqueeze = 0.05f;

		/// <summary>
		/// How far from a spot to come out at the navmesh can be, in meters
		/// </summary>
		private const float DeckOutSnap = 0.6f;

		/// <summary>
		/// The slowest a viking wades, in meters a second, which gives how long it keeps walking out
		/// </summary>
		private const float DeckWadeSpeed = 0.8f;

		/// <summary>
		/// Starts a held-up viking walking out from under a deck when its path starts on the deck over its head (see
		/// UnderDeckOf) - directly to the nearest spot in the open, sooner toward the shore, over ground it can wade with
		/// room for its body all the way (see UnderDeck.WayOut), where its path is found afresh (see Sidestepping). It
		/// leaves alone one that's lying, sitting or riding, swimming, in the air, jumping, on a boat or a ladder, or in
		/// one of the village's houses. With every way out too deep to wade, it stays, and is freed in time (see
		/// FreeIfTrapped)
		/// </summary>
		/// <param name="target">Where it's walking</param>
		/// <returns>True when it walks out</returns>
		private bool WalkOutFromUnder(Vector3 target)
		{
			if (ai == null || Pathfinding.instance == null || ZoneSystem.instance == null || attachPoint != null || inBed || humanoid.IsAttached() || !humanoid.IsOnGround() || humanoid.IsSwimming() || hopPhase != HopPhase.None || humanoid.GetStandingOnShip() != null)
			{
				return(false);
			}
			Vector3 feet = transform.position;
			if (climbOnLadder || LadderLinks.OverLadder(feet, out LadderRuns.Ladder _) || (village != null && village.HouseAround(feet, 0f, out VillagePaths.House _)))
			{
				return(false);
			}
			EnsureOverheadMask();
			if (!UnderDeckOf(feet, out Collider deck, out Vector3 start))
			{
				return(false);
			}
			float water = ZoneSystem.instance.m_waterLevel;
			float over = start.y - feet.y;
			bool fenced = Village.FencedIn(feet);
			bool found = UnderDeck.WayOut(feet, water, (float x, float z) => ZoneSystem.instance.GetGroundHeight(new Vector3(x, feet.y, z)), HasToSwim, RoomUnder, (Vector3 at) => !CoveredAt(at, over, DeckClearWidth, out Collider _), (Vector3 at) => GoodToComeOut(at, water, fenced), out Vector3 spot, out UnderDeck.Ends ends);
			TestLog.Count("Troubles", (found ? "walked out from under a deck its path started on" : "held up under a deck its path started on with no way out"));
			if (TestLog.On || Player.m_debugMode)
			{
				string outcome;
				if (found)
				{
					outcome = "walks out to " + Coords.Of(spot, "F1") + ", " + Utils.DistanceXZ(feet, spot).ToString("F1") + "m off, first";
				}
				else
				{
					outcome = "finds no way out among the " + UnderDeck.Sides + " around it - " + ends.Deep + " too deep to wade, " + ends.NoRoom + " without room, " + ends.Steep + " too steep, " + ends.Covered + " under it all the way, " + ends.NoGood + " coming out off the navmesh or where it can't go";
				}
				Plugin.Log.LogInfo("Out from under: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") held up for " + (Time.time - stuckSince).ToString("F0") + "s on its way to " + Coords.Of(target, "F1") + " under the " + ColliderName(deck) + ", its path starting at " + Coords.Of(start, "F1") + ", " + over.ToString("F1") + "m over its feet, " + outcome);
			}
			if (!found)
			{
				return(false);
			}
			sidestepTo = spot;
			sidestepFor = target;
			sidestepUntil = Time.time + SidestepTime + Utils.DistanceXZ(feet, spot) / DeckWadeSpeed;
			sidestepSlid = true;
			sidestepOut = true;
			return(true);
		}

		/// <summary>
		/// Checks whether a viking stands under a deck the game starts its paths on - the navmesh nearest it, looked for
		/// from the water's surface when its feet are under it, as the game does, lying over its head with something built
		/// between
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="deck">Set to what's over it, or null</param>
		/// <param name="start">Set to where its paths start</param>
		/// <returns>False when it isn't, as with navmesh nearer at the height it stands at</returns>
		private bool UnderDeckOf(Vector3 feet, out Collider deck, out Vector3 start)
		{
			deck = null;
			Vector3 from = new Vector3(feet.x, Mathf.Max(feet.y, ZoneSystem.instance.m_waterLevel), feet.z);
			if (!NavmeshPoints.FindValidPoint(out start, from, DeckSnapNear, ai.m_pathAgentType) && !NavmeshPoints.FindValidPoint(out start, from, DeckSnapFar, ai.m_pathAgentType))
			{
				return(false);
			}
			return(UnderDeck.Overhead(feet.y, start.y) && CoveredAt(feet, start.y - feet.y, DeckLookWidth, out deck) && deck.GetComponentInParent<WearNTear>() != null);
		}

		/// <summary>
		/// Checks whether a path of the viking's in the water starts on a deck it can't get onto from where it is, like the
		/// stairs of a dock it's under or beside - the game starts a path on the nearest navmesh to the water's surface over
		/// it (see UnderDeck.StartsOutOfReach)
		/// </summary>
		/// <param name="path">The path</param>
		/// <returns>True when it does, false with no path</returns>
		private bool StartsOnDeckOutOfReach(List<Vector3> path)
		{
			if (path.Count == 0 || !ZoneSystem.instance.GetGroundHeight(path[0], out float ground))
			{
				return(false);
			}
			return(UnderDeck.StartsOutOfReach(transform.position.y, humanoid.IsSwimming(), path[0].y, ZoneSystem.instance.m_waterLevel + SwimSurface, ground));
		}

		/// <summary>
		/// Checks whether a spot lies on a deck out of the water (see UnderDeck.OnDeck)
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when it does</returns>
		private static bool LiesOnDeck(Vector3 spot)
		{
			return(ZoneSystem.instance.GetGroundHeight(spot, out float ground) && UnderDeck.OnDeck(spot.y, ZoneSystem.instance.m_waterLevel + SwimSurface, ground));
		}

		/// <summary>
		/// Checks whether something lies over a spot, up to a height
		/// </summary>
		/// <param name="spot">The spot, on the ground</param>
		/// <param name="height">How far over the spot to look, in meters</param>
		/// <param name="width">How wide the look is from its middle, in meters</param>
		/// <param name="over">Set to what's over it, or null</param>
		/// <returns>True when something does</returns>
		private static bool CoveredAt(Vector3 spot, float height, float width, out Collider over)
		{
			bool hit = Physics.SphereCast(spot + Vector3.up * DeckLookFrom, width, Vector3.up, out RaycastHit first, height, overheadMask, QueryTriggerInteraction.Ignore);
			over = first.collider;
			return(hit);
		}

		/// <summary>
		/// Checks whether a viking's body has room at a spot, from above a step's height to its head
		/// </summary>
		/// <param name="spot">The spot, on the ground</param>
		/// <returns>True when it has</returns>
		private static bool RoomUnder(Vector3 spot)
		{
			Vector3 bottom = spot + Vector3.up * (SidestepRise + SidestepBody);
			Vector3 top = spot + Vector3.up * (LowEaves.BodyHeight - DeckSqueeze - SidestepBody);
			return(!Physics.CheckCapsule(bottom, top, SidestepBody, overheadMask, QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Checks whether a spot in the open is one a viking can walk on from - by the navmesh on the ground or the
		/// water's surface there, clear of flames and dangerous ground, and on the same side of any pen's fence
		/// </summary>
		/// <param name="spot">The spot, on the ground</param>
		/// <param name="water">The water's height</param>
		/// <param name="fenced">Whether the viking stands in a pen</param>
		/// <returns>True when it is</returns>
		private bool GoodToComeOut(Vector3 spot, float water, bool fenced)
		{
			Vector3 surface = new Vector3(spot.x, Mathf.Max(spot.y, water), spot.z);
			return(NavmeshPoints.FindValidPoint(out Vector3 _, surface, DeckOutSnap, ai.m_pathAgentType) && !DangerousGround.IsDangerous(spot) && !Village.NearFlames(spot) && Village.FencedIn(spot) == fenced);
		}
	}
}
