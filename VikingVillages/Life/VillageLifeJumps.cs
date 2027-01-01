using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Jumping up onto a ledge, down off one or across a gap the way a player does - when the viking is held up at one,
	/// or when its path goes through a jump link (see JumpLinks)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What the test log counts the viking's jumps under - over a fence or other low piece (see TryHop), or up onto,
		/// down off or across anything else (see TryLedgeJump)
		/// </summary>
		private const string FenceJumps = "Fence jumps";
		private const string LedgeJumps = "Ledge jumps";
		private const string LinkJumps = "Jump link jumps";

		/// <summary>
		/// How long ago the viking's path can have been found for it to jump a link it leads through, in seconds - the
		/// longest the game keeps a path for the same spot
		/// </summary>
		private const float LinkPathAge = 6f;

		/// <summary>
		/// The jump link the viking is jumping, or null (see StartLinkJump)
		/// </summary>
		private JumpLinks.Link hopLink;

		/// <summary>
		/// The jump link the viking last landed a jump over, or null, and when, for the test log's count of jumps back
		/// over it (see JumpLinks.GoesBack)
		/// </summary>
		private JumpLinks.Link landedLink;
		private float landedLinkAt;

		/// <summary>
		/// What the test log counts the viking's jump under, for how it ends (see LogHopEnd)
		/// </summary>
		private string hopCount = FenceJumps;

		/// <summary>
		/// Whether the viking's jump is aimed at a spot it lands on, up onto a ledge, down off one or across a gap (see
		/// StartAimedJump), and the spot
		/// </summary>
		private bool hopAimed;
		private Vector3 hopLanding;

		/// <summary>
		/// For the log of the viking's aimed jump (see TakeOffNote) - how steep the ground it took off from is, in degrees,
		/// less than 0 before it takes off, how fast it has to move toward the spot to come down on it, in meters a second,
		/// whether its body has room all along the jump from where it took off (see JumpArc.Clear), only checked while the
		/// log is written, and how it moved as it left the ground and at its highest
		/// </summary>
		private float hopSlope = -1f;
		private float hopNeeds;
		private bool hopRoom;
		private Vector3 hopLaunch;
		private Vector3 hopPeakVelocity;

		/// <summary>
		/// How much faster a jumping viking has to move from one update to the next to count as thrown, in meters a second,
		/// how near someone has to be to be named as near it then, in meters, and how many of them are named
		/// </summary>
		private const float ThrownLeast = 2f;
		private const float ThrownNear = 1.5f;
		private const int ThrownNamed = 6;

		/// <summary>
		/// How the viking moved at the last update of its jump, and whether it has been written as thrown during it (see
		/// CheckThrown)
		/// </summary>
		private Vector3 hopLastVelocity;
		private bool hopThrown;

		/// <summary>
		/// How far either side of where it's going a held-up viking also looks for a ledge to jump, in degrees, how much
		/// nearer where it's going the jump has to take it, how far from its feet the navmesh under it can be, and how far
		/// past its body a fire's flames keep it from landing, in meters
		/// </summary>
		private const float LedgeJumpTurn = 40f;
		private const float LedgeJumpGain = 0.5f;
		private const float LedgeFeetSnap = 1f;
		private const float LedgeFlameClear = 1f;

		/// <summary>
		/// The ways a held-up viking looks for a ledge to jump, reused from one look to the next
		/// </summary>
		private static readonly List<Vector3> ledgeWays = new List<Vector3>();

		/// <summary>
		/// For the log of a held-up viking's last look for a ledge to jump (see LedgeRefusedNote) - why each way it looked
		/// was no good, in the order it looked, with the spot it would have landed on when it found one, and when it looked
		/// </summary>
		private readonly List<KeyValuePair<string, Vector3?>> ledgeRefusals = new List<KeyValuePair<string, Vector3?>>();
		private float ledgeLookedAt = -1f;

		/// <summary>
		/// Starts the viking's jump over a fence or other low piece in its way - backing up for a run-up when there's room
		/// and running at it, then jumping with its own jump (see UpdateHop)
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="direction">The way it jumps, level and of length 1</param>
		/// <param name="face">Where it meets the fence's face</param>
		/// <param name="top">How high what it jumps stands above its feet, in meters</param>
		/// <param name="piece">What it jumps, for the log</param>
		/// <param name="count">What the test log counts the jump under</param>
		private void StartJump(Vector3 feet, Vector3 direction, Vector3 face, float top, string piece, string count)
		{
			SetJump(feet, direction, face, top, piece, count);
			// It only backs up for a run-up with no fire's flames within reach behind it, since it backs up without looking,
			// and on ground that doesn't fall away behind it, which it would slide down - beside a fire or above a slope it
			// jumps from where it stands. The ground is looked for from just above its feet, so a roof over it, like a loft's
			// or a tower's, isn't taken for the ground behind it
			float behind = JumpArc.GroundUnder(feet - direction * RunUpDistance, feet.y + RunUpLookAbove, RunUpLookAbove + RunUpDrop + 0.1f, out Collider _);
			bool backUp = (Ahead() < RunUpDistance && RunUpLevel(feet.y, behind) && !FireSafety.FlamesNear(feet, RunUpDistance + RunUpFireMargin, out Vector3 _, out float _));
			hopPhase = (backUp ? HopPhase.BackUp : HopPhase.RunUp);
			hopPhaseUntil = Time.time + (backUp ? BackUpTime : RunUpTime);
		}

		/// <summary>
		/// Starts the viking's jump up onto a ledge, down off one or across a gap to a spot it lands on - taking off from
		/// where it stands, with no run-up, moving just fast enough to come down on the spot (see UpdateHop), since a
		/// running jump carries it several meters past, off a wall walkway or down a stair
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="direction">The way it jumps, level and of length 1</param>
		/// <param name="face">Where it meets what it jumps - a ledge's face, or the edge of the ground it jumps down or
		/// across from</param>
		/// <param name="top">How high what it jumps stands above its feet, in meters</param>
		/// <param name="piece">What it jumps, for the log</param>
		/// <param name="count">What the test log counts the jump under</param>
		/// <param name="landing">The spot it lands on</param>
		private void StartAimedJump(Vector3 feet, Vector3 direction, Vector3 face, float top, string piece, string count, Vector3 landing)
		{
			SetJump(feet, direction, face, top, piece, count);
			hopAimed = true;
			hopLanding = landing;
			hopPhase = HopPhase.RunUp;
			hopPhaseUntil = Time.time + RunUpTime;
		}

		/// <summary>
		/// Notes what the viking's jump is over, onto or off, which way it goes and where it starts from (see StartJump
		/// and StartAimedJump)
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="direction">The way it jumps, level and of length 1</param>
		/// <param name="face">Where it meets what it jumps</param>
		/// <param name="top">How high what it jumps stands above its feet, in meters</param>
		/// <param name="piece">What it jumps, for the log</param>
		/// <param name="count">What the test log counts the jump under</param>
		private void SetJump(Vector3 feet, Vector3 direction, Vector3 face, float top, string piece, string count)
		{
			hopAimed = false;
			hopSlope = -1f;
			hopDirection = direction;
			hopPoint = face;
			hopTop = top;
			hopLeftGround = false;
			hopGroundSince = -1f;
			hopPiece = piece;
			hopFenceTop = feet.y + top;
			hopPostsTop = hopFenceTop;
			hopFrom = feet.y;
			hopCount = count;
		}

		/// <summary>
		/// Jumps a held-up viking up onto a ledge, down off one or across a gap in its way, like against a rock or at
		/// the foot of a bank - looking the way its path goes on, toward where it's going and LedgeJumpTurn either side
		/// of that for a spot to land (see JumpArc.FindLanding) with a way on from there to where it's going, nearer to
		/// it (see LedgeJumpLeads), leaving out one a short walk gets to (see ShortWalkTo) and one with someone in the way
		/// (see InJumpsWay). It never jumps while on a ladder or crossing a doorway
		/// </summary>
		/// <param name="target">Where it's going</param>
		/// <returns>True when it started a jump</returns>
		private bool TryLedgeJump(Vector3 target)
		{
			ledgeRefusals.Clear();
			ledgeLookedAt = Time.time;
			if (!humanoid.IsOnGround() || humanoid.InWater() || humanoid.IsAttached() || VikingDoors.IsCrossing(humanoid) || LadderLinks.OverLadder(transform.position, out LadderRuns.Ladder _) || Pathfinding.instance == null || ZoneSystem.instance == null)
			{
				RefuseLedge(humanoid.IsOnGround() ? "it's in water, attached, in a doorway or over a ladder" : "it's off the ground", null);
				return(false);
			}
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(ai.m_pathAgentType);
			if (settings == null)
			{
				return(false);
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			Vector3 feet = transform.position;
			bool onMesh = NavMesh.SamplePosition(feet, out NavMeshHit under, LedgeFeetSnap, filter);
			Vector3 from = (onMesh ? under.position : feet);
			Vector3 toTarget = target - feet;
			toTarget.y = 0f;
			ledgeWays.Clear();
			if (ai.m_path.Count > 0 && ai.m_lastFindPathResult)
			{
				ledgeWays.Add(ai.m_path[0] - feet);
			}
			ledgeWays.Add(toTarget);
			ledgeWays.Add(Ledges.Turn(toTarget, LedgeJumpTurn));
			ledgeWays.Add(Ledges.Turn(toTarget, -LedgeJumpTurn));
			bool walkable = false;
			bool blocked = false;
			float up = humanoid.m_jumpForce * JumpBoost();
			float gravity = Mathf.Max(1f, -Physics.gravity.y);
			foreach (Vector3 way in ledgeWays)
			{
				if (!JumpArc.FindLanding(feet, from, onMesh, way, filter, up, gravity, out Vector3 landing))
				{
					RefuseLedge("nowhere to land", null);
					continue;
				}
				if (onMesh && ShortWalkTo(feet, from, landing, filter))
				{
					walkable = true;
					RefuseLedge("a short walk there already", landing);
					continue;
				}
				if (!LedgeJumpLeads(feet, landing, target, out string refused))
				{
					RefuseLedge(refused, landing);
					continue;
				}
				Character inWay = InJumpsWay(feet, landing);
				if (inWay != null)
				{
					blocked = true;
					RefuseLedge(TestLog.Name(inWay, "F1") + " in the way", landing);
					continue;
				}
				Vector3 face = StartLedgeJump(feet, landing);
				TestLog.Count(LedgeJumps, "started, held up");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + "), held up for " + (Time.time - stuckSince).ToString("F0") + "s on its way to " + Coords.Of(target, "F1") + ", jumps " + LedgeJumpWay(landing.y - feet.y) + " to " + Coords.Of(landing, "F1") + " on the " + GroundUnderName(landing) + ", " + Utils.DistanceXZ(feet, landing).ToString("F1") + "m out, its edge at " + Coords.Of(face, "F1"));
				}
				return(true);
			}
			TestLog.Count("Ledge jumps refused", (blocked ? "someone in the way" : (walkable ? "a short walk there already" : "no landing with a way on")));
			return(false);
		}

		/// <summary>
		/// Finds someone the viking would jump into on its way to a spot or as it lands there (see JumpArc.Meets) - a
		/// player, a viking, an animal, a training dummy or any other creature, except one its body passes through, like
		/// someone it's squeezing past in a crowd
		/// </summary>
		/// <param name="feet">Where it takes off</param>
		/// <param name="landing">Where it would land</param>
		/// <returns>Whoever is in the way, or null</returns>
		private Character InJumpsWay(Vector3 feet, Vector3 landing)
		{
			CapsuleCollider body = humanoid.m_collider;
			if (body == null)
			{
				return(null);
			}
			float up = humanoid.m_jumpForce * JumpBoost();
			float gravity = Mathf.Max(1f, -Physics.gravity.y);
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other == null || other == humanoid || other.IsDead() || other.m_collider == null || !other.m_collider.enabled || Physics.GetIgnoreCollision(body, other.m_collider))
				{
					continue;
				}
				Bounds bounds = other.m_collider.bounds;
				Vector3 stands = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
				// A long animal's body reaches out farther one way than the other, so it's taken as wide as its narrower side
				float reach = BodyRadius() + Mathf.Min(bounds.extents.x, bounds.extents.z);
				if (JumpArc.Meets(feet, landing, up, gravity, body.bounds.size.y, reach, stands, bounds.size.y))
				{
					return(other);
				}
			}
			return(null);
		}

		/// <summary>
		/// Notes for the log why a held-up viking doesn't jump one of the ways it looks for a ledge (see TryLedgeJump)
		/// </summary>
		/// <param name="why">Why not</param>
		/// <param name="landing">The spot it would have landed on, or null when it found none</param>
		private void RefuseLedge(string why, Vector3? landing)
		{
			ledgeRefusals.Add(new KeyValuePair<string, Vector3?>(why, landing));
		}

		/// <summary>
		/// Describes for the log why a held-up viking made no ledge jump when it has just looked for one (see
		/// TryLedgeJump) - each way it looked in turn, along its path first when it has one, then toward where it's going
		/// and to either side of that
		/// </summary>
		/// <returns>The words, like "; no ledge jump: nowhere to land, not nearer where it's going at (...)", or "" when it
		/// hasn't looked this frame, as while it climbs</returns>
		private string LedgeRefusedNote()
		{
			if (ledgeLookedAt != Time.time || ledgeRefusals.Count == 0)
			{
				return("");
			}
			List<string> reasons = new List<string>();
			foreach (KeyValuePair<string, Vector3?> refusal in ledgeRefusals)
			{
				reasons.Add(refusal.Key + (refusal.Value.HasValue ? " at " + Coords.Of(refusal.Value.Value, "F1") : ""));
			}
			return("; no ledge jump: " + string.Join(", ", reasons));
		}

		/// <summary>
		/// Starts a held-up viking's jump to a spot it lands on (see StartAimedJump), from what it meets on its way there
		/// (see JumpArc.FindFace)
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="landing">The spot it lands on</param>
		/// <returns>Where it meets the edge or face of what it jumps</returns>
		private Vector3 StartLedgeJump(Vector3 feet, Vector3 landing)
		{
			JumpArc.FindFace(feet, landing, out Vector3 face, out float top);
			Vector3 direction = landing - feet;
			direction.y = 0f;
			direction.Normalize();
			StartAimedJump(feet, direction, face, Mathf.Clamp(top, 0.4f, HopHeight), "ledge", LedgeJumps, landing);
			return(face);
		}

		/// <summary>
		/// Whether the viking has looked since it last got anywhere (see CheckStuck) for a way down off a stone fence it's
		/// held up on top of (see JumpOffFence), so the searches for a way on from each side are made once each time it's
		/// held up
		/// </summary>
		private bool fenceDownTried;

		/// <summary>
		/// How many ways around it a viking held up on top of a stone fence looks for a spot to jump down to
		/// </summary>
		private const int FenceDownWays = 8;

		/// <summary>
		/// Jumps a held-up viking down off the top of a stone fence, looking all around it for a spot to land (see
		/// JumpArc.FindLanding) and taking the one that ranks best (see FenceDownRank), or of those that rank the same,
		/// the nearest to where it's going. The navmesh along a fence's top joins nothing, so its path can end up there,
		/// and TryLedgeJump finds no way down when the way on is behind a shut gate. Encumbered, it can't jump
		/// </summary>
		/// <param name="target">Where it's going</param>
		/// <returns>True when it started a jump</returns>
		private bool JumpOffFence(Vector3 target)
		{
			if (!humanoid.IsOnGround() || humanoid.InWater() || humanoid.IsAttached() || attachPoint != null || humanoid.IsEncumbered() || Pathfinding.instance == null || ZoneSystem.instance == null)
			{
				return(false);
			}
			Vector3 feet = transform.position;
			WearNTear fence = JumpArc.StoneFence(humanoid.m_lastGroundCollider);
			if (fence == null || !FurnitureTops.OnTop(feet.y, fence.transform.position.y))
			{
				return(false);
			}
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(ai.m_pathAgentType);
			if (settings == null)
			{
				return(false);
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			bool onMesh = NavMesh.SamplePosition(feet, out NavMeshHit under, LedgeFeetSnap, filter);
			Vector3 from = (onMesh ? under.position : feet);
			Vector3 toTarget = target - feet;
			toTarget.y = 0f;
			if (toTarget.sqrMagnitude < 0.01f)
			{
				toTarget = transform.forward;
			}
			bool found = false;
			Vector3 best = feet;
			int bestRank = int.MaxValue;
			float bestDistance = float.MaxValue;
			float up = humanoid.m_jumpForce * JumpBoost();
			float gravity = Mathf.Max(1f, -Physics.gravity.y);
			for (int i = 0; i < FenceDownWays; i++)
			{
				if (!JumpArc.FindLanding(feet, from, onMesh, Ledges.Turn(toTarget, i * 360f / FenceDownWays), filter, up, gravity, out Vector3 landing) || landing.y > feet.y - JumpArc.LeastRise || !SafeLanding(landing))
				{
					continue;
				}
				bool leads = PathSearch.HavePath(landing, target, ai.m_pathAgentType);
				bool open = (!leads && village != null && WayToOpenGround(landing, village.RallyPoint()));
				bool fenced = ((Village.FencedIn(landing) || Village.InFarmPlot(landing)) && !(GoesIntoPens() && SameFencedArea(landing, target)));
				int rank = FenceDownRank(leads, open, fenced);
				float distance = Vector3.Distance(landing, target);
				if (rank < bestRank || (rank == bestRank && distance < bestDistance))
				{
					found = true;
					best = landing;
					bestRank = rank;
					bestDistance = distance;
				}
			}
			string who = null;
			if (TestLog.On || Player.m_debugMode)
			{
				who = "Hop: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + "), held up for " + (Time.time - stuckSince).ToString("F0") + "s on top of a " + Utils.GetPrefabName(fence.gameObject) + " on its way to " + Coords.Of(target, "F1");
			}
			if (!found)
			{
				TestLog.Count("Troubles", "stuck on top of a stone fence with nowhere to jump down to");
				if (who != null)
				{
					Plugin.Log.LogInfo(who + ", finds nowhere to jump down to");
				}
				return(false);
			}
			StartLedgeJump(feet, best);
			TestLog.Count(LedgeJumps, "started, down off a fence");
			if (who != null)
			{
				Plugin.Log.LogInfo(who + ", jumps down to " + Coords.Of(best, "F1") + " on the " + GroundUnderName(best) + ", " + FenceDownRankName(bestRank));
			}
			return(true);
		}

		/// <summary>
		/// Ranks a spot a viking could jump down to off a stone fence, by where it leads from there - to where it's going,
		/// then to the village's open ground, then nowhere, as in a lane between two fields with its gates shut, and last
		/// into a field or pen it isn't going to, which it would only have to get out of
		/// </summary>
		/// <param name="leads">Whether there's a whole path from the spot to where it's going</param>
		/// <param name="open">Whether there's a way from the spot to the village's open ground</param>
		/// <param name="fenced">Whether the spot is in a field or pen it isn't going to</param>
		/// <returns>The rank, 0 for the best</returns>
		internal static int FenceDownRank(bool leads, bool open, bool fenced)
		{
			if (leads)
			{
				return(0);
			}
			if (open)
			{
				return(1);
			}
			return(fenced ? 3 : 2);
		}

		/// <summary>
		/// Puts where a spot jumped down to off a stone fence leads into words for the log
		/// </summary>
		/// <param name="rank">The spot's rank (see FenceDownRank)</param>
		/// <returns>The words</returns>
		private static string FenceDownRankName(int rank)
		{
			switch (rank)
			{
				case 0:
					return("with a whole path on from there");
				case 1:
					return("with a way to the open ground from there");
				case 2:
					return("with no whole path on from there");
				default:
					return("in a field or pen it isn't going to, with nowhere better");
			}
		}

		/// <summary>
		/// Checks whether a spot a held-up viking could jump to lies level with its feet with a short walk there (see
		/// JumpLinks.Joined), like across the corner of a stair's foot, so it walks there instead
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="from">The navmesh under it</param>
		/// <param name="landing">Where it would land, on the navmesh</param>
		/// <param name="filter">The navmesh it walks on and the areas it crosses</param>
		/// <returns>True when it does</returns>
		private static bool ShortWalkTo(Vector3 feet, Vector3 from, Vector3 landing, NavMeshQueryFilter filter)
		{
			if (Mathf.Abs(landing.y - feet.y) >= JumpArc.LeastRise)
			{
				return(false);
			}
			// The viking's own areas take in the jump links, which would count a jump as the walk
			filter.areaMask &= ~JumpLinks.AreaMask;
			return(JumpLinks.Joined(from, landing, filter));
		}

		/// <summary>
		/// Checks whether a spot a held-up viking could jump to gets it on its way - out of water, off a roof, clear of a
		/// fire's flames, not into or out of a pen or field, and nearer where it's going by LedgeJumpGain, with a way on
		/// from there over the navmesh its AI walks
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="landing">Where it would land</param>
		/// <param name="target">Where it's going</param>
		/// <param name="refused">Set to why it doesn't, for the log, or null when it does</param>
		/// <returns>True when it does</returns>
		private bool LedgeJumpLeads(Vector3 feet, Vector3 landing, Vector3 target, out string refused)
		{
			refused = null;
			if (Vector3.Distance(landing, target) > Vector3.Distance(feet, target) - LedgeJumpGain)
			{
				refused = "not nearer where it's going";
			}
			else if (!SafeLanding(landing))
			{
				refused = "water, a roof or a fire";
			}
			else if (Village.FencedIn(feet) != Village.FencedIn(landing) || Village.InFarmPlot(feet) != Village.InFarmPlot(landing))
			{
				refused = "into or out of a pen or field";
			}
			else if (!PathSearch.HavePath(landing, target, ai.m_pathAgentType))
			{
				refused = "no way on from there";
			}
			return(refused == null);
		}

		/// <summary>
		/// Checks whether a spot a held-up viking could jump to is safe to land on - out of water, off a roof and clear of
		/// a fire's flames
		/// </summary>
		/// <param name="landing">Where it would land</param>
		/// <returns>True when it is</returns>
		private bool SafeLanding(Vector3 landing)
		{
			if (landing.y < ZoneSystem.instance.m_waterLevel || NavmeshRoofs.OnRoof(landing))
			{
				return(false);
			}
			return(!FireSafety.FlamesNear(landing + Vector3.up * 0.5f, FireSafety.Body(humanoid) + LedgeFlameClear, out Vector3 _, out float _));
		}

		/// <summary>
		/// Starts the viking's jump over the jump link its path goes through from where it stands (see JumpLinks.Next) -
		/// while it walks the path, found lately, on the ground and moving toward the link's end - aimed at the link's end,
		/// the way it jumps a ledge (see StartAimedJump). Encumbered, it can't jump, so it doesn't try and count as missing
		/// the link
		/// </summary>
		/// <returns>True when it started a jump</returns>
		private bool StartLinkJump()
		{
			List<Vector3> corners = ai.m_path;
			if (corners.Count == 0 || !ai.m_lastFindPathResult || Time.time - ai.m_lastFindPathTime > LinkPathAge || ZoneSystem.instance == null)
			{
				return(false);
			}
			if (!humanoid.IsOnGround() || humanoid.InWater() || humanoid.IsAttached() || humanoid.IsEncumbered())
			{
				return(false);
			}
			Vector3 feet = transform.position;
			if (!JumpLinks.Next(feet, corners, out JumpLinks.Link link))
			{
				return(false);
			}
			Vector3 direction = link.End - feet;
			direction.y = 0f;
			Vector3 move = humanoid.GetMoveDir();
			move.y = 0f;
			if (direction.sqrMagnitude < 0.01f || move.sqrMagnitude < 0.01f || Vector3.Dot(move, direction) <= 0f)
			{
				return(false);
			}
			direction.Normalize();
			JumpArc.FindFace(feet, link.End, out Vector3 face, out float top);
			StartAimedJump(feet, direction, face, Mathf.Clamp(top, 0.4f, HopHeight), "jump link", LinkJumps, link.End);
			hopLink = link;
			TestLog.Count(LinkJumps, "started");
			if (JumpLinks.GoesBack(landedLink, link, Time.time - landedLinkAt))
			{
				TestLog.Count(LinkJumps, "back over the link just jumped");
			}
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") jumps " + LedgeJumpWay(link.End.y - link.Start.y) + " along the jump link from " + Coords.Of(link.Start, "F1") + " to " + Coords.Of(link.End, "F1") + ", its edge at " + Coords.Of(face, "F1"));
			}
			return(true);
		}

		/// <summary>
		/// Names what the ground under a spot a viking jumps to is, for the log - its building piece's prefab, the
		/// terrain's or rock's own name, or "nothing" with nothing within JumpArc.SnapReach of it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The name</returns>
		private static string GroundUnderName(Vector3 spot)
		{
			if (!Physics.Raycast(spot + Vector3.up * JumpArc.SnapReach, Vector3.down, out RaycastHit hit, JumpArc.SnapReach * 2f, JumpArc.SolidMask(), QueryTriggerInteraction.Ignore))
			{
				return("nothing");
			}
			return(ColliderName(hit.collider));
		}

		/// <summary>
		/// Notes how the viking's jump went once it's down or its time in the air has run out - for a jump up onto a
		/// ledge, down off one or across a gap, whether it came down on the spot it aimed at (see JumpLinks.LandedAt),
		/// writing where it came down when it missed, and for a jump link through EndLinkJump
		/// </summary>
		private void EndAimedJump()
		{
			if (hopAimed && hopLink == null && hopLeftGround)
			{
				Vector3 feet = transform.position;
				bool made = JumpLinks.LandedAt(hopLanding, feet);
				TestLog.Count(hopCount, (made ? "landed" : "missed"));
				CountSlope(made);
				if (!made)
				{
					LandingAgainstEnd(hopTakeoff, hopLanding, feet, out float past, out float side);
					float rise = feet.y - hopLanding.y;
					string where = LinkMissWhere(past, rise);
					TestLog.Count("Ledge jumps missed, by where they landed", where);
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " missed the " + hopPiece + " jump from " + Coords.Of(hopTakeoff, "F1") + " to " + Coords.Of(hopLanding, "F1") + ", down at " + Coords.Of(feet, "F1") + " - " + where + ", " + past.ToString("F1") + "m past it along the jump, " + side.ToString("F1") + "m to its side and " + rise.ToString("F1") + "m above it, where landing within " + JumpLinks.LandedReach.ToString("F1") + "m across and " + JumpLinks.LandedRise.ToString("F1") + "m up or down counts");
					}
				}
			}
			hopAimed = false;
			EndLinkJump();
		}

		/// <summary>
		/// Notes how the viking's jump over a jump link went once it's down (see JumpLinks.Jumped) - taking the corner it
		/// jumped from off its path when it landed (see JumpLinks.DropStart), and having it find its path again after a
		/// miss, so it doesn't follow the link it missed while the game keeps the path it found
		/// </summary>
		private void EndLinkJump()
		{
			if (hopLink == null)
			{
				return;
			}
			Vector3 feet = transform.position;
			bool made = JumpLinks.Landed(hopLink, feet);
			TestLog.Count(LinkJumps, (made ? "landed" : "missed"));
			CountSlope(made);
			if (!made)
			{
				JumpLinks.Jumped(hopLink, false);
				ai.m_lastFindPathTime = float.NegativeInfinity;
				LandingAgainstEnd(hopLink.Start, hopLink.End, feet, out float past, out float side);
				float rise = feet.y - hopLink.End.y;
				string where = LinkMissWhere(past, rise);
				TestLog.Count("Jump link jumps missed, by where they landed", where);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " missed the jump link from " + Coords.Of(hopLink.Start, "F1") + " to " + Coords.Of(hopLink.End, "F1") + ", down at " + Coords.Of(feet, "F1") + " - " + where + ", " + past.ToString("F1") + "m past it along the jump, " + side.ToString("F1") + "m to its side and " + rise.ToString("F1") + "m above it, where landing within " + JumpLinks.LandedReach.ToString("F1") + "m across and " + JumpLinks.LandedRise.ToString("F1") + "m up or down counts");
				}
			}
			else
			{
				JumpLinks.Jumped(hopLink, true);
				JumpLinks.DropStart(hopLink.Start, hopLink.End, ai.m_path);
				landedLink = hopLink;
				landedLinkAt = Time.time;
			}
			hopLink = null;
		}

		/// <summary>
		/// Counts for the test log whether the viking's aimed jump landed, by how steep the ground it took off from is
		/// </summary>
		/// <param name="made">Whether it came down on the spot it aimed at</param>
		private void CountSlope(bool made)
		{
			if (hopSlope >= 0f)
			{
				TestLog.Count("Aimed jumps, by the slope taken off from", SlopeBand(hopSlope) + (made ? ", landed" : ", missed"));
			}
		}

		/// <summary>
		/// Describes for the log how the viking's aimed jump took off - how steep the ground was, how far from the jump
		/// link's start it stood, whether its body had room all along the jump, and how fast it moved toward the spot and to
		/// the side against what the jump needs. The game's jump pushes along the ground's slope as well as up, so a slope
		/// shows in how it left the ground, while meeting something on the way up shows as another speed at its highest
		/// </summary>
		/// <returns>The words, or "" when the jump isn't aimed at a spot or never took off</returns>
		private string TakeOffNote()
		{
			if (!hopAimed || hopSlope < 0f)
			{
				return("");
			}
			string start = ((hopLink != null) ? Utils.DistanceXZ(hopTakeoff, hopLink.Start).ToString("F2") + "m from the link's start, " : "");
			return("; it took off " + start + "on ground sloping " + hopSlope.ToString("F0") + " degrees, " + (hopRoom ? "with room" : "without room") + " for its body along the jump, at " + SpeedToward(hopLaunch, hopDirection) + ", needing " + hopNeeds.ToString("F1") + "m/s toward it, and at its highest moved at " + SpeedToward(hopPeakVelocity, hopDirection));
		}

		/// <summary>
		/// Puts how fast a jumping viking moves across the ground into words for the log
		/// </summary>
		/// <param name="velocity">How it moves, in meters a second</param>
		/// <param name="direction">The way to the spot it aims at, level and of length 1</param>
		/// <returns>The words, like "1.4m/s toward the spot and 2.1m/s to the side"</returns>
		internal static string SpeedToward(Vector3 velocity, Vector3 direction)
		{
			velocity.y = 0f;
			float toward = Vector3.Dot(velocity, direction);
			return(toward.ToString("F1") + "m/s toward the spot and " + (velocity - direction * toward).magnitude.ToString("F1") + "m/s to the side");
		}

		/// <summary>
		/// Starts watching the viking for being thrown during the jump it just took off on (see CheckThrown)
		/// </summary>
		private void WatchForThrow()
		{
			hopLastVelocity = humanoid.m_body.linearVelocity;
			hopThrown = false;
		}

		/// <summary>
		/// Writes to the log, in test or debug mode and once a jump, that something threw the viking in the air - when it
		/// moves ThrownLeast faster than at the last update (see SpeedGained) - with how it moved before and after, what its
		/// body touches, who's near and how they move, what it last stood on, its last hit and the push still on it from one
		/// </summary>
		/// <param name="onGround">Whether it's on the ground</param>
		private void CheckThrown(bool onGround)
		{
			if (hopThrown || !(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			Vector3 before = hopLastVelocity;
			Vector3 now = humanoid.m_body.linearVelocity;
			hopLastVelocity = now;
			if (onGround || SpeedGained(before, now) < ThrownLeast)
			{
				return;
			}
			hopThrown = true;
			HitData hit = humanoid.m_lastHit;
			string ago = ((logHits.Count > 0) ? ", " + (Time.time - logHits[logHits.Count - 1].Key).ToString("F1") + "s ago" : "");
			string ground = ((humanoid.m_lastGroundCollider != null) ? "the " + ColliderName(humanoid.m_lastGroundCollider) : "nothing it can tell");
			TestLog.Count("Troubles", "thrown in the air during a jump");
			Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") is thrown in the air, jumping the " + hopPiece + " at " + Coords.Of(hopPoint, "F1") + " from " + Coords.Of(hopTakeoff, "F1") + " - from " + PenWatch.MotionWords(before) + ", " + SpeedToward(before, hopDirection) + ", to " + PenWatch.MotionWords(now) + ", " + SpeedToward(now, hopDirection) + "; touching " + TouchingNote() + "; near it " + NearNote() + "; last stood on " + ground + "; " + ((hit != null) ? "last hit by " + TestLog.Source(hit) + ago : "no hit noted") + ", with a push of " + humanoid.m_pushForce.magnitude.ToString("F1") + "m/s still on it");
		}

		/// <summary>
		/// Works out how much faster a viking in the air moves than it did a moment before, across the ground or up,
		/// whichever is more - losing speed against a wall or falling faster doesn't count
		/// </summary>
		/// <param name="before">How it moved, in meters a second</param>
		/// <param name="now">How it moves now, in meters a second</param>
		/// <returns>How much faster, in meters a second, 0 or less when it isn't</returns>
		internal static float SpeedGained(Vector3 before, Vector3 now)
		{
			float across = new Vector2(now.x, now.z).magnitude - new Vector2(before.x, before.z).magnitude;
			return(Mathf.Max(across, now.y - Mathf.Max(before.y, 0f)));
		}

		/// <summary>
		/// Names who's near the viking, for the log - every creature and player whose body is within ThrownNear of its own, up
		/// to ThrownNamed of them, with how far off they are and how they move
		/// </summary>
		/// <returns>The words, like "Jane at (...), 0.2m off, still", or "no one"</returns>
		private string NearNote()
		{
			List<string> near = new List<string>();
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other == null || other == humanoid || other.IsDead())
				{
					continue;
				}
				float gap = PenWatch.Gap(humanoid.GetCenterPoint(), BodyRadius(), other.GetCenterPoint(), other.GetRadius());
				if (gap > ThrownNear)
				{
					continue;
				}
				near.Add(TestLog.Name(other, "F1") + ", " + gap.ToString("F1") + "m off, " + PenWatch.MotionWords(other.GetVelocity()));
				if (near.Count >= ThrownNamed)
				{
					break;
				}
			}
			return((near.Count > 0) ? string.Join(" | ", near) : "no one");
		}

		/// <summary>
		/// Names how steep the ground a jump takes off from is, for the test log's totals
		/// </summary>
		/// <param name="slope">How steep, in degrees</param>
		/// <returns>The words, like "10 to 20 degrees"</returns>
		internal static string SlopeBand(float slope)
		{
			if (slope < 10f)
			{
				return("under 10 degrees");
			}
			else if (slope < 20f)
			{
				return("10 to 20 degrees");
			}
			else if (slope < 30f)
			{
				return("20 to 30 degrees");
			}
			return("30 degrees or more");
		}

		/// <summary>
		/// Measures where a viking came down from a jump against the jump link's end, seen from above - how far past the
		/// end it is along the way the jump goes, and how far to the side of that line
		/// </summary>
		/// <param name="start">Where the jump is taken from</param>
		/// <param name="end">Where it lands</param>
		/// <param name="feet">Where the viking came down</param>
		/// <param name="past">Set to how far past the end it is along the jump, in meters, less than 0 short of it - 0
		/// for a jump straight up or down</param>
		/// <param name="side">Set to how far to the side of the jump's line it is, in meters</param>
		internal static void LandingAgainstEnd(Vector3 start, Vector3 end, Vector3 feet, out float past, out float side)
		{
			Vector3 along = end - start;
			along.y = 0f;
			Vector3 off = feet - end;
			off.y = 0f;
			if (along.sqrMagnitude < 0.0001f)
			{
				past = 0f;
				side = off.magnitude;
				return;
			}
			along.Normalize();
			past = Vector3.Dot(off, along);
			side = (off - along * past).magnitude;
		}

		/// <summary>
		/// Names for the log and its totals where a viking that missed a jump link came down against the link's end (see
		/// JumpLinks.Landed) - above or below it first, then past it or short of it, and otherwise to its side
		/// </summary>
		/// <param name="past">How far past the end it came down along the jump, in meters, less than 0 short of it</param>
		/// <param name="rise">How far above the end, in meters, less than 0 below</param>
		/// <returns>The words, like "past the far end"</returns>
		internal static string LinkMissWhere(float past, float rise)
		{
			if (rise > JumpLinks.LandedRise)
			{
				return("above the end");
			}
			else if (rise < -JumpLinks.LandedRise)
			{
				return("below the end");
			}
			else if (past > JumpLinks.LandedReach)
			{
				return("past the far end");
			}
			else if (past < -JumpLinks.LandedReach)
			{
				return("short of the end");
			}
			return("to the side of the end");
		}

		/// <summary>
		/// Names the way a jump goes for the log - up onto a ledge, down off one or across a gap
		/// </summary>
		/// <param name="rise">How far above where it's taken the jump lands, in meters, less than 0 below</param>
		/// <returns>The words, like "up 0.8m"</returns>
		internal static string LedgeJumpWay(float rise)
		{
			if (rise >= JumpArc.LeastRise)
			{
				return("up " + rise.ToString("F1") + "m");
			}
			else if (rise <= -JumpArc.LeastRise)
			{
				return("down " + (-rise).ToString("F1") + "m");
			}
			return("across");
		}
	}
}
