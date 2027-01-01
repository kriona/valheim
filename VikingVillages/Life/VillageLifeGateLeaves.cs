using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a viking gets past the open leaf of a gate in a village's stake wall that stands between it and the enemy
	/// it fights, or across its path on a walk. The gates' leaves are left out of the navmesh the vikings walk on, so
	/// their paths run through a gate whether it's shut or open (see WallGatePaths) - and a leaf swung open would have a
	/// viking walk into it and stand there, so the viking walks around the leaf's free end instead. On a walk it goes
	/// around the open leaf of any other door or gate the same way, or of either wing of a double door, like a house's
	/// door or a field's gate, which a path found over navmesh built while it was shut runs through
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often a viking in a fight looks for an open gate's leaf between it and its enemy, in seconds, and how far
		/// from it a leaf can stand and still be gone around, in meters
		/// </summary>
		private const float GateLeafCheckInterval = 0.5f;
		private const float GateLeafReach = 4f;

		/// <summary>
		/// How far past a leaf's free end the viking walks to get around it, beyond its own body's width, how near it gets
		/// to that spot, in meters, and the longest it tries to get there, in seconds
		/// </summary>
		private const float GateLeafClearance = 0.75f;
		private const float GateLeafSpotReach = 0.5f;
		private const float GateLeafTime = 6f;

		/// <summary>
		/// How near that spot a viking in a fight stops running and walks, in meters
		/// </summary>
		private const float GateLeafWalkReach = 1.5f;

		/// <summary>
		/// How long ago the viking's path can have been found and still count as its way to the enemy, in seconds - as long
		/// as the game keeps one to an enemy that stands still - and how far from the enemy it can end, in meters, as the
		/// enemy moves on after it's found
		/// </summary>
		private const float GateLeafPathAge = 5f;
		private const float GateLeafPathEnd = 3f;

		/// <summary>
		/// How high off the ground the viking looks across at its enemy for a leaf between them, in meters
		/// </summary>
		private const float GateLeafSightHeight = 1f;

		/// <summary>
		/// The enemy the viking is getting around a leaf to, the spot past the leaf's free end it walks to, how long it
		/// keeps trying, in Time.time seconds, and when it next looks for a leaf in its way
		/// </summary>
		private Character gateLeafTarget;
		private Vector3 gateLeafSpot;
		private float gateLeafUntil;
		private float nextGateLeafCheck;

		/// <summary>
		/// How far from the spot past a leaf's free end there has to be navmesh for the viking to go around the leaf on a
		/// walk, in meters
		/// </summary>
		private const float WalkLeafNavmeshReach = 1f;

		/// <summary>
		/// The spot past a leaf's free end the viking walks to on a walk outside a fight, where the leaf's door stands,
		/// where that walk is going, how long it keeps trying, in Time.time seconds, or below 0 while it isn't going
		/// around one, and when it next looks for a leaf across its path
		/// </summary>
		private Vector3 walkLeafSpot;
		private Vector3 walkLeafDoorway;
		private Vector3 walkLeafFor;
		private float walkLeafUntil = -1f;
		private float nextWalkLeafCheck;

		/// <summary>
		/// How far where the walk is going can move before the viking stops going around a leaf for it, in meters, and how
		/// long after going around one it looks for another, in seconds, so it's on its way before it looks again, in a
		/// fight as on a walk
		/// </summary>
		private const float WalkLeafTargetMove = 2f;
		private const float WalkLeafAgain = 2f;

		/// <summary>
		/// How long a viking is held up on a walk before it looks for an open leaf its body catches on, in seconds, how far
		/// past its body it looks, how near the leaf's free end it has to be, past its body, and how far past its body it
		/// steps clear of the leaf beside that end, in meters
		/// </summary>
		private const float LeafCatchAfter = 1f;
		private const float LeafCatchReach = 0.15f;
		private const float LeafCatchEnd = 0.35f;
		private const float BesideLeafClearance = 0.35f;

		/// <summary>
		/// How far along its way a viking held up at a leaf's end starts looking for the leaf beside it, in meters, so a
		/// way that leads off from a leaf its body touches isn't held up by it
		/// </summary>
		private const float BrushLookFrom = 0.3f;

		/// <summary>
		/// How near the spot a viking steps directly to off a leaf it stops, in meters - nearer than the game's own walk
		/// does, as the spot can be less than a meter off
		/// </summary>
		private const float LeafStepArrive = 0.2f;

		/// <summary>
		/// How long after a viking last left a leaf alone that it still counts as the same hold-up, in seconds, so it's
		/// logged and counted once
		/// </summary>
		private const float LeafLeftSame = 5f;

		/// <summary>
		/// What the walks around a leaf's free end, the steps beside one its body catches on and the steps out of a wall
		/// gate's swing to shut it are counted under in the totals
		/// </summary>
		private const string LeafWalksTotal = "Open gate leaves gone around on a walk";
		private const string BesideLeafTotal = "Steps clear of a leaf's end caught on";
		private const string OutOfSwingTotal = "Steps out of a wall gate's swing to shut it";

		/// <summary>
		/// What the viking's walk off a leaf is counted under, whether it steps directly to the spot rather than walking a
		/// path there, and the wall gate it shuts once it's there, or null for none
		/// </summary>
		private string walkLeafTotal = LeafWalksTotal;
		private bool walkLeafDirect;
		private Door walkLeafShuts;

		/// <summary>
		/// The door whose leaf the viking last left alone across its way, and when, in Time.time seconds (see NoteLeafLeft)
		/// </summary>
		private Door leafLeft;
		private float leafLeftAt;

		/// <summary>
		/// The colliders found around a viking held up, reused from one look to the next
		/// </summary>
		private static readonly Collider[] leafCatchHits = new Collider[16];

		/// <summary>
		/// The stretch of a viking's path looked along for a leaf, reused from one look to the next
		/// </summary>
		private static readonly List<Vector3> walkLeafLine = new List<Vector3>();

		/// <summary>
		/// The layers that block the viking's sight of its enemy across a gate - the ground and what's built or stands on
		/// it, the creatures left out - and the hits found along that line
		/// </summary>
		private static int gateLeafMask;
		private static readonly RaycastHit[] gateLeafHits = new RaycastHit[16];

		/// <summary>
		/// Walks a viking in a fight around the open leaf of a wall gate standing between it and its enemy, within
		/// GateLeafReach of it - to a spot just past the leaf's free end (see GateLeafSpot), where it's no longer in the
		/// way - and lets its AI fight again once it's there, when it gave up or after GateLeafTime. A leaf its path to a
		/// farther enemy passes clear of is left alone (see PathClearsLeaf)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy</param>
		/// <returns>True while it walks around the leaf, so the AI's own update is skipped</returns>
		private bool UpdateAroundGateLeaf(float dt, Character target)
		{
			if (target == null || target.IsDead() || humanoid.InAttack())
			{
				gateLeafTarget = null;
				return(false);
			}
			if (gateLeafTarget != null && gateLeafTarget != target)
			{
				gateLeafTarget = null;
			}
			else if (gateLeafTarget != null && Time.time >= gateLeafUntil)
			{
				EndAroundGateLeaf("ran out of time");
			}
			if (gateLeafTarget == null)
			{
				if (Time.time < nextGateLeafCheck)
				{
					return(false);
				}
				nextGateLeafCheck = Time.time + GateLeafCheckInterval;
				if (!LeafInTheWay(target, out Rigidbody leaf, out Door gate))
				{
					return(false);
				}
				Vector3 spot = GateLeafSpot(leaf.position, LeafTip(leaf), humanoid.GetRadius() + GateLeafClearance);
				spot.y = transform.position.y;
				if (Utils.DistanceXZ(spot, transform.position) <= GateLeafSpotReach)
				{
					return(false);
				}
				if (PathClearsLeaf(target, leaf))
				{
					TestLog.Count("Looks at an open gate leaf in a fight", "left alone, the path clear of it");
					return(false);
				}
				gateLeafTarget = target;
				gateLeafSpot = spot;
				gateLeafUntil = Time.time + GateLeafTime;
				// The game finds a path again no sooner than a second after the last, so this clears the wait
				ai.m_lastFindPathTime = 0f;
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Gate: " + LogName() + " has the open leaf of the gate at " + Coords.Of(gate.transform.position, "F1") + " between it and " + TestLog.Name(target) + ", so it goes around the leaf's end to " + Coords.Of(spot, "F1"));
				}
				TestLog.Count("Open gate leaves gone around in a fight", "started");
			}
			mover = "going around a gate's leaf to " + target.GetHoverName();
			bool stopped;
			if (Utils.DistanceXZ(transform.position, gateLeafSpot) > GateLeafWalkReach)
			{
				stopped = Go(dt, gateLeafSpot, GateLeafSpotReach, true);
			}
			else
			{
				// Go counts the viking there a meter short of the spot, where its body can still catch on the leaf's end, so
				// the game's own walk takes it the last of the way
				walkedThisUpdate = true;
				stopped = ai.MoveTo(dt, gateLeafSpot, GateLeafSpotReach, false);
			}
			if (stopped)
			{
				moveFailed = false;
				EndAroundGateLeaf((Utils.DistanceXZ(transform.position, gateLeafSpot) <= GateLeafSpotReach) ? "got around" : "gave up");
			}
			return(true);
		}

		/// <summary>
		/// Ends a viking's trip around a gate's leaf in a fight, having its path found afresh from where it stands and
		/// letting its AI fight on for WalkLeafAgain before it looks for a leaf again, and counts how the trip ended
		/// </summary>
		/// <param name="how">How it ended, for the totals</param>
		private void EndAroundGateLeaf(string how)
		{
			gateLeafTarget = null;
			nextGateLeafCheck = Time.time + WalkLeafAgain;
			ai.m_lastFindPathTime = 0f;
			TestLog.Count("Open gate leaves gone around in a fight", how);
		}

		/// <summary>
		/// Checks whether the first thing between a viking and its enemy is the leaf of one of its village's wall gates
		/// standing open, within GateLeafReach of the viking
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="leaf">Set to the leaf's rigidbody, which it swings on</param>
		/// <param name="gate">Set to the gate</param>
		/// <returns>True when it is</returns>
		private bool LeafInTheWay(Character target, out Rigidbody leaf, out Door gate)
		{
			leaf = null;
			gate = null;
			return(FirstAcross(transform.position + Vector3.up * GateLeafSightHeight, target.GetCenterPoint(), out RaycastHit hit) && hit.distance <= GateLeafReach && IsOpenLeaf(hit.collider, out leaf, out gate));
		}

		/// <summary>
		/// Checks whether a viking's way to an enemy farther than GateLeafReach passes clear of an open leaf in its line
		/// of sight, as when it's already on the gateway's side of the leaf. A nearer enemy is fought across the leaf,
		/// which blocks its blows wherever its path runs, and without a path to the enemy (see LeadsTo) there's no telling
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="leaf">The leaf's rigidbody</param>
		/// <returns>True when the viking's path to the enemy is known to pass clear of the leaf</returns>
		private bool PathClearsLeaf(Character target, Rigidbody leaf)
		{
			if (Utils.DistanceXZ(transform.position, target.transform.position) <= GateLeafReach)
			{
				return(false);
			}
			if (!ai.m_lastFindPathResult || !LeadsTo(ai.m_path, Time.time - ai.m_lastFindPathTime, target.transform.position))
			{
				return(false);
			}
			PathAhead(transform.position, ai.m_path, GateLeafReach, walkLeafLine);
			return(!CrossesLeaf(walkLeafLine, leaf.position, LeafTip(leaf), humanoid.GetRadius()));
		}

		/// <summary>
		/// Checks whether a path the game found is a current one to an enemy - found within GateLeafPathAge and ending
		/// within GateLeafPathEnd of it, which one to somewhere else or one that stops short doesn't
		/// </summary>
		/// <param name="path">The path, its next corner first, or null</param>
		/// <param name="age">How long ago it was found, in seconds</param>
		/// <param name="enemy">Where the enemy is</param>
		/// <returns>True when it is</returns>
		internal static bool LeadsTo(List<Vector3> path, float age, Vector3 enemy)
		{
			return(path != null && path.Count > 0 && age <= GateLeafPathAge && Utils.DistanceXZ(path[path.Count - 1], enemy) <= GateLeafPathEnd);
		}

		/// <summary>
		/// Checks whether a stretch of path crosses a gate's leaf, or passes its free end too near for a viking's body to
		/// clear it (see DoorGeometry.LeafBetween)
		/// </summary>
		/// <param name="line">The stretch's points, starting where the viking stands</param>
		/// <param name="hinge">Where the leaf swings from</param>
		/// <param name="tip">The leaf's free end</param>
		/// <param name="body">The viking's radius, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool CrossesLeaf(List<Vector3> line, Vector3 hinge, Vector3 tip, float body)
		{
			for (int i = 1; i < line.Count; i++)
			{
				if (DoorGeometry.LeafBetween(hinge, tip, body, line[i - 1], line[i]))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Looks up the layers that block a viking's sight across a gate, the first time they're needed
		/// </summary>
		private static void EnsureGateLeafMask()
		{
			if (gateLeafMask == 0)
			{
				gateLeafMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
		}

		/// <summary>
		/// Finds the first thing across a line on the layers that block a viking's sight across a gate
		/// </summary>
		/// <param name="from">The start of the line</param>
		/// <param name="to">The end of the line</param>
		/// <param name="first">Set to the hit nearest the start</param>
		/// <returns>True when something is across it</returns>
		private static bool FirstAcross(Vector3 from, Vector3 to, out RaycastHit first)
		{
			first = default(RaycastHit);
			EnsureGateLeafMask();
			Vector3 line = to - from;
			float length = line.magnitude;
			if (length < 0.01f)
			{
				return(false);
			}
			int count = Physics.RaycastNonAlloc(from, line / length, gateLeafHits, length, gateLeafMask, QueryTriggerInteraction.Ignore);
			int nearest = -1;
			for (int i = 0; i < count; i++)
			{
				if (nearest < 0 || gateLeafHits[i].distance < gateLeafHits[nearest].distance)
				{
					nearest = i;
				}
			}
			if (nearest < 0)
			{
				return(false);
			}
			first = gateLeafHits[nearest];
			return(true);
		}

		/// <summary>
		/// Checks whether a collider is the leaf of a village's wall gate standing open
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <param name="leaf">Set to the leaf's rigidbody, which it swings on, or null when it isn't one</param>
		/// <param name="gate">Set to the gate, or null when it's no wall gate's leaf</param>
		/// <returns>True when it is</returns>
		private static bool IsOpenLeaf(Collider collider, out Rigidbody leaf, out Door gate)
		{
			leaf = null;
			if (!VillageStakeWall.IsWallGateLeaf(collider, out gate) || gate.m_nview == null || !gate.m_nview.IsValid() || gate.m_nview.GetZDO().GetInt(ZDOVars.s_state) == 0)
			{
				return(false);
			}
			leaf = collider.attachedRigidbody;
			return(true);
		}

		/// <summary>
		/// Checks whether a collider is an open leaf a viking goes around on a walk - a village's wall gate's (see
		/// IsOpenLeaf), or any other door's or gate's, or either wing's of a double door (see VikingDoors.HasOpenLeaf)
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <param name="leaf">Set to the leaf's rigidbody, which it swings on, or null when it isn't one</param>
		/// <param name="door">Set to the gate or door, or null when it's no door's leaf</param>
		/// <returns>True when it is</returns>
		private static bool IsOpenLeafOnWalk(Collider collider, out Rigidbody leaf, out Door door)
		{
			if (IsOpenLeaf(collider, out leaf, out door))
			{
				return(true);
			}
			if (door == null || !VikingDoors.HasOpenLeaf(door))
			{
				return(false);
			}
			leaf = collider.attachedRigidbody;
			return(true);
		}

		/// <summary>
		/// Walks a viking around the open leaf of a door or gate standing across its path, within GateLeafReach of it - to
		/// a spot just past the leaf's free end (see GateLeafSpot) - then has its path found afresh from there. It looks
		/// only while it walks near a village's wall or an open door, along the path its AI last found for this walk. With
		/// no navmesh by the spot, as in a wall or furniture, it steps out of a wall gate's swing and shuts it (see
		/// StartOutOfSwing), or walks on along its path when it can't. Held up with its body caught on a leaf's free end
		/// its path passes, it steps clear of that end first (see StartBesideLeaf)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="waypoint">Where it's walking, which its AI's path leads to</param>
		/// <returns>True while it walks around the leaf, so it doesn't walk on along its path yet</returns>
		private bool WalkAroundGateLeaf(float dt, Vector3 waypoint)
		{
			if (walkLeafUntil >= 0f && (Time.time >= walkLeafUntil || Vector3.Distance(waypoint, walkLeafFor) > WalkLeafTargetMove))
			{
				EndWalkAroundGateLeaf((Time.time >= walkLeafUntil) ? "ran out of time" : "walked somewhere else");
			}
			if (walkLeafUntil < 0f)
			{
				if (Time.time < nextWalkLeafCheck)
				{
					return(false);
				}
				if (LeafAcrossPath(waypoint, out Rigidbody leaf, out Door gate))
				{
					if (Utils.DistanceXZ(AroundLeafSpot(leaf), transform.position) <= GateLeafSpotReach)
					{
						return(false);
					}
					if (!StartAroundLeaf(leaf, gate, waypoint) && !StartOutOfSwing(gate, waypoint))
					{
						return(false);
					}
				}
				else if (!LeafCaughtOn(waypoint, out leaf, out gate) || !StartBesideLeaf(leaf, gate, waypoint))
				{
					return(false);
				}
			}
			if (walkLeafDirect)
			{
				return(StepOffLeaf());
			}
			mover = MoverFor("going around a gate's leaf");
			// Walking rather than running, as the game stops a running viking a meter short of the spot, which can be short
			// of the leaf's end
			if (ai.MoveTo(dt, walkLeafSpot, GateLeafSpotReach, false))
			{
				EndWalkAroundGateLeaf((Utils.DistanceXZ(transform.position, walkLeafSpot) <= GateLeafSpotReach) ? "got around" : "found no way");
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Works out the spot just past an open leaf's free end, level with the viking (see GateLeafSpot)
		/// </summary>
		/// <param name="leaf">The leaf's rigidbody</param>
		/// <returns>The spot</returns>
		private Vector3 AroundLeafSpot(Rigidbody leaf)
		{
			Vector3 spot = GateLeafSpot(leaf.position, LeafTip(leaf), humanoid.GetRadius() + GateLeafClearance);
			spot.y = transform.position.y;
			return(spot);
		}

		/// <summary>
		/// Starts the viking walking around an open leaf's free end, when there's navmesh by the spot past it
		/// </summary>
		/// <param name="leaf">The leaf's rigidbody</param>
		/// <param name="gate">The leaf's door or gate</param>
		/// <param name="waypoint">Where the viking's walking</param>
		/// <param name="bars">What the leaf stands in the way of, for the log, or null for the viking's path</param>
		/// <returns>True when it starts</returns>
		private bool StartAroundLeaf(Rigidbody leaf, Door gate, Vector3 waypoint, string bars = null)
		{
			Vector3 spot = AroundLeafSpot(leaf);
			if (!NavmeshPoints.FindValidPoint(out Vector3 _, spot, WalkLeafNavmeshReach, Pathfinding.AgentType.Humanoid))
			{
				return(false);
			}
			StartOffLeaf(spot, gate, waypoint, LeafWalksTotal, false, null, (bars ?? "across its path to " + Coords.Of(waypoint, "F1")) + ", so it goes around the leaf's end to " + Coords.Of(spot, "F1"));
			return(true);
		}

		/// <summary>
		/// Starts a viking whose walk ended by something it can't reach going around the open leaf its reach meets first
		/// (see Reaches), when there's navmesh past the leaf's free end and it isn't there already. The walks toward the
		/// same spot after it carry it around the leaf (see WalkAroundGateLeaf), even within their reach of the spot
		/// </summary>
		/// <param name="thing">What it walked to use</param>
		/// <param name="spot">Where it walked to, which its next walks head for too</param>
		/// <returns>True when it starts</returns>
		private bool GoAroundLeafInReach(GameObject thing, Vector3 spot)
		{
			if (Reaches(thing) || !IsOpenLeafOnWalk(reachBlocker, out Rigidbody leaf, out Door gate) || VikingDoors.IsSwinging(gate))
			{
				return(false);
			}
			if (Utils.DistanceXZ(AroundLeafSpot(leaf), transform.position) <= GateLeafSpotReach)
			{
				return(false);
			}
			if (!StartAroundLeaf(leaf, gate, spot, "between it and the " + Utils.GetPrefabName(thing) + " at " + Coords.Of(thing.transform.position, "F1")))
			{
				NoteLeafLeft(gate, "no way around its end to what it reaches for");
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Ends the viking's walk around a leaf, if it's on one, once it reaches what it walked to use
		/// </summary>
		private void EndLeafWalkInReach()
		{
			if (walkLeafUntil >= 0f)
			{
				EndWalkAroundGateLeaf("reached what it walked to");
			}
		}

		/// <summary>
		/// Starts the viking stepping directly out of the swing of a wall gate whose open leaf bars its way with no room
		/// past its end, to shut the gate from there (see VikingDoors.OutOfSwing)
		/// </summary>
		/// <param name="gate">The gate</param>
		/// <param name="waypoint">Where the viking's walking</param>
		/// <returns>True when it starts</returns>
		private bool StartOutOfSwing(Door gate, Vector3 waypoint)
		{
			if (!VikingDoors.OutOfSwing(humanoid, gate, out Vector3 spot, out string why))
			{
				NoteLeafLeft(gate, "no way around its end, " + why);
				return(false);
			}
			StartOffLeaf(spot, gate, waypoint, OutOfSwingTotal, true, gate, "across its path to " + Coords.Of(waypoint, "F1") + " with no way around its end, so it steps out of the gate's swing to " + Coords.Of(spot, "F1") + " to shut it");
			return(true);
		}

		/// <summary>
		/// Starts the viking stepping directly clear of an open leaf's free end its body is caught on, on the side its way
		/// goes (see BesideLeafTip), when the way there stays on the navmesh
		/// </summary>
		/// <param name="leaf">The leaf's rigidbody</param>
		/// <param name="gate">The leaf's door or gate</param>
		/// <param name="waypoint">Where the viking's walking</param>
		/// <returns>True when it starts</returns>
		private bool StartBesideLeaf(Rigidbody leaf, Door gate, Vector3 waypoint)
		{
			Vector3 spot = BesideLeafTip(leaf.position, LeafTip(leaf), walkLeafLine[0], walkLeafLine[1], humanoid.GetRadius() + BesideLeafClearance);
			spot.y = transform.position.y;
			if (PathCorners.LeavesNavmesh(ai, transform.position, spot, out float _))
			{
				NoteLeafLeft(gate, "caught on its end, no clear ground beside it");
				return(false);
			}
			StartOffLeaf(spot, gate, waypoint, BesideLeafTotal, true, null, "catching its body on its way to " + Coords.Of(waypoint, "F1") + ", so it steps clear of the leaf's end to " + Coords.Of(spot, "F1"));
			return(true);
		}

		/// <summary>
		/// Starts the viking on its way to a spot clear of an open leaf, writing to the log why
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="gate">The leaf's door or gate</param>
		/// <param name="waypoint">Where the viking's walking</param>
		/// <param name="total">What it's counted under in the totals</param>
		/// <param name="direct">True to step directly there, false to walk a path</param>
		/// <param name="shuts">The wall gate it shuts once it's there, or null</param>
		/// <param name="note">How the leaf bars its way and what it does, for the log</param>
		private void StartOffLeaf(Vector3 spot, Door gate, Vector3 waypoint, string total, bool direct, Door shuts, string note)
		{
			walkLeafSpot = spot;
			walkLeafDoorway = gate.transform.position;
			walkLeafFor = waypoint;
			walkLeafUntil = Time.time + GateLeafTime;
			walkLeafTotal = total;
			walkLeafDirect = direct;
			walkLeafShuts = shuts;
			// The game finds a path again no sooner than a second after the last, so this clears the wait
			ai.m_lastFindPathTime = 0f;
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Gate: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") has the open leaf of the gate at " + Coords.Of(gate.transform.position, "F1") + " " + note);
			}
			TestLog.Count(total, "started");
		}

		/// <summary>
		/// Steps the viking directly to the spot clear of a leaf, then has it shut the gate when that's what it stepped
		/// there for, standing there until the gate has swung shut
		/// </summary>
		/// <returns>True while it's at it</returns>
		private bool StepOffLeaf()
		{
			mover = MoverFor("stepping off a gate's leaf");
			if (Utils.DistanceXZ(transform.position, walkLeafSpot) > LeafStepArrive)
			{
				straightTo = walkLeafSpot;
				straightAt = Time.time;
				ai.MoveTowards(walkLeafSpot - transform.position, false);
				return(true);
			}
			if (walkLeafShuts != null && !VikingDoors.ShutFromOutside(humanoid, walkLeafShuts))
			{
				ai.StopMoving();
				return(true);
			}
			EndWalkAroundGateLeaf((walkLeafShuts != null) ? "gate shut" : "got clear");
			return(false);
		}

		/// <summary>
		/// Writes to the log and counts that the viking leaves an open leaf in its way alone, once each time it's held up
		/// at it
		/// </summary>
		/// <param name="gate">The leaf's door or gate</param>
		/// <param name="why">Why</param>
		private void NoteLeafLeft(Door gate, string why)
		{
			bool same = (leafLeft == gate && Time.time - leafLeftAt <= LeafLeftSame);
			leafLeft = gate;
			leafLeftAt = Time.time;
			if (same)
			{
				return;
			}
			TestLog.Count("Open leaves left alone on a walk", why);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Gate: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") leaves the open leaf of the gate at " + Coords.Of(gate.transform.position, "F1") + " in its way - " + why);
			}
		}

		/// <summary>
		/// Ends the viking's walk around a gate's leaf or its steps off one, having its path found afresh from where it
		/// stands, and counts how it ended, writing it to the log for the steps
		/// </summary>
		/// <param name="how">How it ended, for the totals</param>
		private void EndWalkAroundGateLeaf(string how)
		{
			walkLeafUntil = -1f;
			nextWalkLeafCheck = Time.time + WalkLeafAgain;
			ai.m_lastFindPathTime = 0f;
			TestLog.Count(walkLeafTotal, how);
			if (walkLeafDirect && (TestLog.On || Player.m_debugMode))
			{
				Plugin.Log.LogInfo("Gate: " + TestLog.Name(humanoid, "F1") + " is done stepping off the open leaf of the gate at " + Coords.Of(walkLeafDoorway, "F1") + " - " + how);
			}
		}

		/// <summary>
		/// Checks whether the path the viking's AI last found is for where it's walking
		/// </summary>
		/// <param name="waypoint">Where it's walking</param>
		/// <returns>True when it is</returns>
		private bool HasPathFor(Vector3 waypoint)
		{
			return(ai.m_path != null && ai.m_path.Count > 0 && Vector3.Distance(waypoint, ai.m_lastFindPathTarget) < 1f);
		}

		/// <summary>
		/// Finds the open leaf whose free end a viking held up for LeafCatchAfter has its body caught on, where its path
		/// passes too near the leaf for its body (see BrushesLeaf) though nothing stands across the path itself
		/// </summary>
		/// <param name="waypoint">Where the viking's walking</param>
		/// <param name="leaf">Set to the leaf's rigidbody, which it swings on, or null</param>
		/// <param name="gate">Set to its door or gate, or null</param>
		/// <returns>True when there is one, with walkLeafLine given the path ahead</returns>
		private bool LeafCaughtOn(Vector3 waypoint, out Rigidbody leaf, out Door gate)
		{
			leaf = null;
			gate = null;
			if (Time.time - stuckSince < LeafCatchAfter || !HasPathFor(waypoint))
			{
				return(false);
			}
			EnsureGateLeafMask();
			Vector3 from = transform.position;
			float body = humanoid.GetRadius();
			int count = Physics.OverlapSphereNonAlloc(from + Vector3.up * GateLeafSightHeight, body + LeafCatchReach, leafCatchHits, gateLeafMask, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < count; i++)
			{
				if (!IsOpenLeafOnWalk(leafCatchHits[i], out leaf, out gate) || VikingDoors.IsSwinging(gate))
				{
					continue;
				}
				Vector3 tip = LeafTip(leaf);
				PathAhead(from, ai.m_path, GateLeafReach, walkLeafLine);
				if (Utils.DistanceXZ(from, tip) <= body + LeafCatchEnd && BrushesLeaf(walkLeafLine, leaf.position, tip, body))
				{
					return(true);
				}
			}
			leaf = null;
			gate = null;
			return(false);
		}

		/// <summary>
		/// Checks whether the first stretch of a path, from BrushLookFrom along it, passes nearer a leaf than a body's
		/// radius
		/// </summary>
		/// <param name="line">The path's points, starting where the viking stands</param>
		/// <param name="hinge">Where the leaf swings from</param>
		/// <param name="tip">The leaf's free end</param>
		/// <param name="body">The viking's radius, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool BrushesLeaf(List<Vector3> line, Vector3 hinge, Vector3 tip, float body)
		{
			if (line.Count < 2)
			{
				return(false);
			}
			Vector3 start = Vector3.MoveTowards(line[0], line[1], BrushLookFrom);
			return(DoorGeometry.LeafGap(hinge, tip, start, line[1]) < body);
		}

		/// <summary>
		/// Works out the spot a viking caught on a leaf's free end steps to - beside that end, on the side of the leaf its
		/// way passes along, or on past the end when its way passes out beyond it
		/// </summary>
		/// <param name="hinge">Where the leaf swings from</param>
		/// <param name="tip">The leaf's free end</param>
		/// <param name="from">Where the viking stands</param>
		/// <param name="to">Where the first stretch of its way ends</param>
		/// <param name="clearance">How far from the free end to go, in meters</param>
		/// <returns>The spot, at the free end's height</returns>
		internal static Vector3 BesideLeafTip(Vector3 hinge, Vector3 tip, Vector3 from, Vector3 to, float clearance)
		{
			Vector2 along = new Vector2(tip.x - hinge.x, tip.z - hinge.z);
			float length = along.magnitude;
			if (length < 0.01f)
			{
				return(tip);
			}
			along /= length;
			Vector2 aside = new Vector2(along.y, -along.x);
			// Where the way passes nearest the leaf's middle, measured from its hinge
			Vector2 start = new Vector2(from.x - hinge.x, from.z - hinge.z);
			Vector2 way = new Vector2(to.x - from.x, to.z - from.z);
			float part = ((way.sqrMagnitude > 0.0001f) ? Mathf.Clamp01(Vector2.Dot(along * (length / 2f) - start, way) / way.sqrMagnitude) : 0f);
			Vector2 nearest = start + way * part;
			float side = Vector2.Dot(nearest, aside);
			if (Mathf.Abs(side) < 0.01f || Vector2.Dot(nearest, along) > length)
			{
				return(GateLeafSpot(hinge, tip, clearance));
			}
			Vector2 off = aside * (Mathf.Sign(side) * clearance);
			return(new Vector3(tip.x + off.x, tip.y, tip.z + off.y));
		}

		/// <summary>
		/// Checks whether the first thing across the next GateLeafReach of a viking's path is the open leaf of a wall gate
		/// or another door or gate (see IsOpenLeafOnWalk), no sooner than GateLeafCheckInterval after the last look - only
		/// near a village's wall or such a door, along a path found for this walk, and not while the gate swings, when its
		/// leaf's free end isn't where it comes to rest
		/// </summary>
		/// <param name="waypoint">Where the viking's walking</param>
		/// <param name="leaf">Set to the leaf's rigidbody, which it swings on, or null</param>
		/// <param name="gate">Set to the gate, or null</param>
		/// <returns>True when it is</returns>
		private bool LeafAcrossPath(Vector3 waypoint, out Rigidbody leaf, out Door gate)
		{
			leaf = null;
			gate = null;
			nextWalkLeafCheck = Time.time + GateLeafCheckInterval;
			if (!HasPathFor(waypoint))
			{
				return(false);
			}
			// A door stands up to its leaf's length farther off than the leaf
			if (!VillageStakeWall.NearWall(transform.position, GateLeafReach) && !VikingDoors.NearOpenLeaf(transform.position, GateLeafReach + 2f))
			{
				return(false);
			}
			PathAhead(transform.position, ai.m_path, GateLeafReach, walkLeafLine);
			Vector3 up = Vector3.up * GateLeafSightHeight;
			for (int i = 1; i < walkLeafLine.Count; i++)
			{
				if (FirstAcross(walkLeafLine[i - 1] + up, walkLeafLine[i] + up, out RaycastHit hit))
				{
					return(IsOpenLeafOnWalk(hit.collider, out leaf, out gate) && !VikingDoors.IsSwinging(gate));
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out the stretch of a path ahead of a viking, corner by corner and cut off a distance along it across the
		/// ground - on past its next corner, which can lie right at a gate's leaf
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <param name="path">The path, its next corner first</param>
		/// <param name="reach">How far along it to go, in meters</param>
		/// <param name="line">Given the stretch's points, starting where the viking stands</param>
		internal static void PathAhead(Vector3 from, IList<Vector3> path, float reach, List<Vector3> line)
		{
			line.Clear();
			line.Add(from);
			float left = reach;
			foreach (Vector3 corner in path)
			{
				Vector3 last = line[line.Count - 1];
				float length = Utils.DistanceXZ(last, corner);
				if (length >= left)
				{
					line.Add(Vector3.Lerp(last, corner, left / length));
					return;
				}
				line.Add(corner);
				left -= length;
			}
		}

		/// <summary>
		/// Finds the free end of a gate's leaf - the corner of its colliders farthest from its hinge, which its rigidbody
		/// swings on
		/// </summary>
		/// <param name="leaf">The leaf's rigidbody</param>
		/// <returns>The corner</returns>
		internal static Vector3 LeafTip(Rigidbody leaf)
		{
			List<Vector3> corners = new List<Vector3>();
			foreach (Collider collider in leaf.GetComponentsInChildren<Collider>())
			{
				if (collider.isTrigger || collider.attachedRigidbody != leaf)
				{
					continue;
				}
				BoxCollider box = collider as BoxCollider;
				if (box != null)
				{
					for (int x = -1; x <= 1; x += 2)
					{
						for (int z = -1; z <= 1; z += 2)
						{
							corners.Add(box.transform.TransformPoint(box.center + Vector3.Scale(box.size / 2f, new Vector3(x, 0f, z))));
						}
					}
					continue;
				}
				Bounds bounds = collider.bounds;
				corners.Add(new Vector3(bounds.min.x, bounds.center.y, bounds.min.z));
				corners.Add(new Vector3(bounds.min.x, bounds.center.y, bounds.max.z));
				corners.Add(new Vector3(bounds.max.x, bounds.center.y, bounds.min.z));
				corners.Add(new Vector3(bounds.max.x, bounds.center.y, bounds.max.z));
			}
			return(FarthestFrom(leaf.position, corners));
		}

		/// <summary>
		/// Finds the point farthest from another across the ground
		/// </summary>
		/// <param name="from">The point measured from</param>
		/// <param name="points">The points, or none</param>
		/// <returns>The farthest, or the point measured from when there are none</returns>
		internal static Vector3 FarthestFrom(Vector3 from, List<Vector3> points)
		{
			Vector3 farthest = from;
			float best = -1f;
			foreach (Vector3 point in points)
			{
				float distance = Utils.DistanceXZ(point, from);
				if (distance > best)
				{
					best = distance;
					farthest = point;
				}
			}
			return(farthest);
		}

		/// <summary>
		/// Works out the spot a viking walks to around a gate's leaf - on along the leaf's line past its free end, as far
		/// as it needs to clear it, so the leaf no longer stands between it and an enemy on the leaf's other side
		/// </summary>
		/// <param name="hinge">Where the leaf swings from</param>
		/// <param name="tip">The leaf's free end</param>
		/// <param name="clearance">How far past the free end to go, in meters</param>
		/// <returns>The spot, at the free end's height</returns>
		internal static Vector3 GateLeafSpot(Vector3 hinge, Vector3 tip, float clearance)
		{
			Vector3 along = tip - hinge;
			along.y = 0f;
			if (along.sqrMagnitude < 0.0001f)
			{
				return(tip);
			}
			return(tip + along.normalized * clearance);
		}
	}
}
