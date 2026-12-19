using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a viking gets past the open leaf of a gate in its village's stake wall that stands between it and the enemy
	/// it fights. The gates' leaves are left out of the navmesh the vikings walk on, so their paths run through a gate
	/// whether it's shut or open (see WallGatePaths) - and a leaf swung open would have a viking walk into it and stand
	/// there with the enemy on its other side, so the viking walks around the leaf's free end instead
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
		/// The layers that block the viking's sight of its enemy across a gate - the ground and what's built or stands on
		/// it, the creatures left out - and the hits found along that line
		/// </summary>
		private static int gateLeafMask;
		private static readonly RaycastHit[] gateLeafHits = new RaycastHit[16];

		/// <summary>
		/// Walks a viking in a fight around the open leaf of a wall gate standing between it and its enemy, within
		/// GateLeafReach of it - to a spot just past the leaf's free end (see GateLeafSpot), where it's no longer in the
		/// way - and lets its AI fight again once it's there, when it gave up or after GateLeafTime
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
			if (gateLeafTarget != null && (gateLeafTarget != target || Time.time >= gateLeafUntil))
			{
				gateLeafTarget = null;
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
				gateLeafTarget = target;
				gateLeafSpot = spot;
				gateLeafUntil = Time.time + GateLeafTime;
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Gate: " + LogName() + " has the open leaf of the gate at " + Coords.Of(gate.transform.position, "F1") + " between it and " + TestLog.Name(target) + ", so it goes around the leaf's end to " + Coords.Of(spot, "F1"));
				}
				TestLog.Count("Open gate leaves gone around in a fight", "started");
			}
			mover = "going around a gate's leaf to " + target.GetHoverName();
			if (Go(dt, gateLeafSpot, GateLeafSpotReach, true))
			{
				TestLog.Count("Open gate leaves gone around in a fight", (moveFailed ? "gave up" : "got around"));
				gateLeafTarget = null;
				moveFailed = false;
				nextGateLeafCheck = 0f;
			}
			return(true);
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
			if (gateLeafMask == 0)
			{
				gateLeafMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			Vector3 from = transform.position + Vector3.up * GateLeafSightHeight;
			Vector3 to = target.GetCenterPoint();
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
			if (nearest < 0 || gateLeafHits[nearest].distance > GateLeafReach || !VillageStakeWall.IsWallGateLeaf(gateLeafHits[nearest].collider, out gate))
			{
				return(false);
			}
			if (gate.m_nview == null || !gate.m_nview.IsValid() || gate.m_nview.GetZDO().GetInt(ZDOVars.s_state) == 0)
			{
				return(false);
			}
			leaf = gateLeafHits[nearest].collider.attachedRigidbody;
			return(true);
		}

		/// <summary>
		/// Finds the free end of a gate's leaf - the corner of its colliders farthest from its hinge, which its rigidbody
		/// swings on
		/// </summary>
		/// <param name="leaf">The leaf's rigidbody</param>
		/// <returns>The corner</returns>
		private static Vector3 LeafTip(Rigidbody leaf)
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
