using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a viking keeps clear of while it works - roots, which it calls an archer to, flames and poison clouds
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Keeps a viking out of a root's reach, stepping back out when it's within RootKeepAway, even in a fight - one
		/// fighting hand to hand calls an archer over when a root is within RootCallRange, every ArcherCallInterval
		/// seconds, and an archer keeps the root as its target as it backs off, so it shoots it from out of its reach
		/// </summary>
		/// <returns>True while it's stepping away, so the AI's own update is skipped</returns>
		private bool UpdateRoots()
		{
			// Whether the viking has a bow is only worked out with a root near, as it looks through its inventory
			if (NearestRoot(Mathf.Max(RootKeepAway, RootCallRange)) == null)
			{
				return(false);
			}
			bool archer = HasBow(humanoid);
			Character root = NearestRoot(archer ? RootKeepAway : RootCallRange);
			if (root == null)
			{
				return(false);
			}
			if (!archer)
			{
				CallArcher(root);
			}
			Vector3 away = transform.position - root.transform.position;
			away.y = 0f;
			if (away.magnitude > RootKeepAway)
			{
				return(false);
			}
			if (away.sqrMagnitude < 0.01f)
			{
				away = -transform.forward;
			}
			if (!archer && ai.m_targetCreature == root)
			{
				ai.m_targetCreature = null;
			}
			Interrupt("keeping clear of a root");
			mover = (archer ? "backing off from a root to shoot it" : "keeping clear of a root");
			ai.MoveTowards(away.normalized, true);
			return(true);
		}

		/// <summary>
		/// The roots loaded, and when they're next looked for, by Time.time - looked for every RootsInterval seconds for
		/// every viking at once, as every viking looks for the nearest every update
		/// </summary>
		private static readonly List<Character> loadedRoots = new List<Character>();
		private static float nextRootsLook;
		private const float RootsInterval = 0.5f;

		/// <summary>
		/// Gives the roots loaded, looking for them again once RootsInterval seconds have passed
		/// </summary>
		/// <returns>The roots, some of which may since have been destroyed</returns>
		private static List<Character> LoadedRoots()
		{
			if (Time.time >= nextRootsLook)
			{
				nextRootsLook = Time.time + RootsInterval;
				loadedRoots.Clear();
				foreach (Character character in Character.GetAllCharacters())
				{
					// A village's training dummy never moves either, but it only spars with whoever trains on it
					if (MonsterThreat.IsRoot(character) && !VillageTraining.IsDummy(character))
					{
						loadedRoots.Add(character);
					}
				}
			}
			return(loadedRoots);
		}

		/// <summary>
		/// Finds the nearest root hostile to the viking within a range of it
		/// </summary>
		/// <param name="range">The range, in meters</param>
		/// <returns>The root, or null when there's none</returns>
		private Character NearestRoot(float range)
		{
			Character nearest = null;
			float best = float.MaxValue;
			foreach (Character other in LoadedRoots())
			{
				if (other == null || other == humanoid || Vector3.Distance(other.transform.position, transform.position) > range || other.IsDead() || !BaseAI.IsEnemy(other, humanoid))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(other.transform.position, transform.position);
				if (distance < best)
				{
					nearest = other;
					best = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Calls the village's nearest archer this client runs over to shoot a root, at most every ArcherCallInterval
		/// seconds - giving it the root as its target - with a shout, or a warning to keep clear when there's no archer
		/// </summary>
		/// <param name="root">The root</param>
		private void CallArcher(Character root)
		{
			if (Time.time - lastArcherCall < ArcherCallInterval)
			{
				return;
			}
			lastArcherCall = Time.time;
			VillageLife archer = null;
			float best = float.MaxValue;
			foreach (VillageLife other in All)
			{
				if (other == null || other == this || other.village != village || !other.active || other.humanoid.IsDead() || !HasBow(other.humanoid))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(other.transform.position, root.transform.position);
				if (distance < best)
				{
					archer = other;
					best = distance;
				}
			}
			string[] lines = ((archer != null) ? ArcherCalls : RootWarnings);
			VikingSpeech.Chatter(humanoid, LineMemory.Choose(lines), VikingSpeech.TalkTime);
			if (archer != null && archer.ai.m_targetCreature != root)
			{
				archer.ai.m_targetCreature = root;
				archer.ai.SetAlerted(true);
			}
		}

		/// <summary>
		/// How far a viking running out of flames has to move to count as getting anywhere, in meters, and how long it
		/// goes without before it counts as blocked, in seconds (see FlameEscape)
		/// </summary>
		private const float FlameStallMove = FlameEscape.StallMove;
		private const float FlameStallTime = FlameEscape.StallTime;

		/// <summary>
		/// How far from a spot around a fire a blocked viking looks for the navmesh, for a path out, in meters (see
		/// FlameEscape)
		/// </summary>
		private const float FlameTurnStep = FlameEscape.TurnStep;

		/// <summary>
		/// How long a viking that has no way out of the flames goes without looking for them again, in seconds, so its
		/// job's own walk gets it out of where it's stuck (see FlameEscape)
		/// </summary>
		private const float FlameRetry = FlameEscape.Retry;

		/// <summary>
		/// How many spots around a fire a viking blocked in its flames looks at for a path out, and how far past where
		/// it stops running out of them they stand, in meters (see FlameWayOut)
		/// </summary>
		private const int FlameWayOutSides = 12;
		private const float FlameWayOutPast = 0.5f;

		/// <summary>
		/// The way a blocked viking runs out of the flames instead of straight out, or zero while it runs straight out,
		/// the spot it walks a path to when there's no straight way out, like from the back of a hearth set in a wall,
		/// or zero, when it started running, and where and when it last got anywhere
		/// </summary>
		private Vector3 flameHeading;
		private Vector3 flameWayOut;
		private float flameEscapeSince;
		private Vector3 flameMoveFrom;
		private float flameMoveAt;

		/// <summary>
		/// Has the viking run out of a fire's flames when its body gets within FlameStep of them, straight away from the
		/// fire's middle, even in a fight, until it's FlameClear clear of them - or, when it gets no farther for
		/// FlameStallTime seconds, deals with being blocked (see StalledInFlames)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it's running out, so the AI's own update is skipped</returns>
		private bool UpdateFlames(float dt)
		{
			if (attachPoint != null)
			{
				escapingFlames = false;
				return(false);
			}
			if (!escapingFlames && Time.time < nextFlameCheck)
			{
				return(false);
			}
			nextFlameCheck = Time.time + FlameCheckInterval;
			Vector3 center = humanoid.GetCenterPoint();
			float radius = FireSafety.Body(humanoid) + (escapingFlames ? FlameClear : FlameStep);
			if (!FireSafety.FlamesNear(center, radius, out Vector3 middle, out float reach))
			{
				escapingFlames = false;
				return(false);
			}
			Vector3 away = transform.position - middle;
			away.y = 0f;
			if (away.sqrMagnitude < 0.01f)
			{
				away = -transform.forward;
			}
			if (!escapingFlames)
			{
				LogFlames(middle, reach);
				escapingFlames = true;
				flameHeading = Vector3.zero;
				flameWayOut = Vector3.zero;
				flameEscapeSince = Time.time;
				flameMoveFrom = transform.position;
				flameMoveAt = Time.time;
			}
			else if (Utils.DistanceXZ(transform.position, flameMoveFrom) >= FlameStallMove)
			{
				flameMoveFrom = transform.position;
				flameMoveAt = Time.time;
			}
			else if (Time.time - flameMoveAt >= FlameStallTime && !StalledInFlames(center, away, middle, reach))
			{
				return(false);
			}
			Interrupt("flames");
			mover = "running out of the flames";
			if (flameWayOut != Vector3.zero)
			{
				ai.MoveTo(dt, flameWayOut, 0.5f, true);
			}
			else
			{
				ai.MoveTowards(((flameHeading != Vector3.zero) ? flameHeading : away.normalized), true);
			}
			return(true);
		}

		/// <summary>
		/// Finds where a viking blocked in a fire's flames walks a path to - the nearest of FlameWayOutSides spots in a
		/// ring around the fire, FlameWayOutPast beyond where it stops running out of the flames, that's on the navmesh,
		/// clear of the flames and has a path to it from where the viking stands that it can set out on (see
		/// PathOutOpen)
		/// </summary>
		/// <param name="middle">The fire's middle</param>
		/// <param name="reach">How far the fire's flames reach from its middle, in meters</param>
		/// <param name="point">Set to the spot</param>
		/// <returns>False when there's none</returns>
		private bool FlameWayOut(Vector3 middle, float reach, out Vector3 point)
		{
			point = Vector3.zero;
			float body = FireSafety.Body(humanoid);
			float radius = reach + body + FlameClear + FlameWayOutPast;
			float stepRadius = body + FlameStep;
			Vector3 lift = humanoid.GetCenterPoint() - transform.position;
			float best = float.MaxValue;
			for (int i = 0; i < FlameWayOutSides; i++)
			{
				float angle = i * 360f / FlameWayOutSides * Mathf.Deg2Rad;
				Vector3 around = new Vector3(middle.x + Mathf.Sin(angle) * radius, transform.position.y, middle.z + Mathf.Cos(angle) * radius);
				if (!NavmeshPoints.FindValidPoint(out Vector3 spot, around, FlameTurnStep, Pathfinding.AgentType.Humanoid) || FireSafety.FlamesNear(spot + lift, stepRadius, out Vector3 _, out float _))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(spot, transform.position);
				if (distance < best && PathOutOpen(spot, lift, middle, reach))
				{
					best = distance;
					point = spot;
				}
			}
			return(point != Vector3.zero);
		}

		/// <summary>
		/// The corners of a path out of a fire's flames, reused so FlameWayOut doesn't make a list for each spot it tries
		/// </summary>
		private static readonly List<Vector3> flamePath = new List<Vector3>();

		/// <summary>
		/// Checks whether a viking blocked in a fire's flames has a whole path out to a spot that it can set out on - with
		/// nothing solid between where it stands and the path's first corner past FlameStallMove from it, about its
		/// middle's height. Off the navmesh, as a viking pinned behind a hearth set in a wall can be, the path starts on
		/// the navmesh nearest it, which can be on the far side of the wall
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="lift">From the viking's feet up to its middle</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="reach">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>True when it has</returns>
		private bool PathOutOpen(Vector3 spot, Vector3 lift, Vector3 middle, float reach)
		{
			if (Pathfinding.instance == null || !Pathfinding.instance.GetPath(transform.position, spot, flamePath, Pathfinding.AgentType.Humanoid, true))
			{
				return(false);
			}
			foreach (Vector3 corner in flamePath)
			{
				if (Utils.DistanceXZ(corner, transform.position) >= FlameStallMove)
				{
					return(!FireSafety.Walled(transform.position, corner, lift.y, middle, reach));
				}
			}
			return(true);
		}

		/// <summary>
		/// Deals with a viking getting no farther running out of a fire's flames - something solid in its way, like a
		/// cauldron's extensions or the back of a hearth set in a wall. Past FlameStep of them, it stops there. Nearer, it
		/// turns along their edge the first time (see FlameEscape.TurnHeading). When there's no such way, or it's blocked
		/// again, it walks a path out of them the first time (see FlameWayOut), and when there's none, or that's blocked
		/// too, it gives up for FlameRetry seconds
		/// </summary>
		/// <param name="center">The viking's middle</param>
		/// <param name="away">Straight out from the fire's middle, on the ground</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="reach">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>True when it keeps running, along their edge or a path out</returns>
		private bool StalledInFlames(Vector3 center, Vector3 away, Vector3 middle, float reach)
		{
			float stepRadius = FireSafety.Body(humanoid) + FlameStep;
			if (!FireSafety.FlamesNear(center, stepRadius, out Vector3 _, out float _))
			{
				escapingFlames = false;
				LogFlamesStalled(middle, "stopped past the half meter", "past half a meter of them, so it stops there");
				return(false);
			}
			if (flameHeading == Vector3.zero && FlameEscape.TurnHeading(transform.position, center - transform.position, away, middle, reach, FireSafety.Body(humanoid), Pathfinding.AgentType.Humanoid, out Vector3 heading, out Vector3 spot))
			{
				LogFlamesStalled(middle, "turned along the edge", "so it turns along their edge toward " + Coords.Of(spot, "F1"));
				flameHeading = heading;
				flameMoveFrom = transform.position;
				flameMoveAt = Time.time;
				return(true);
			}
			if (flameWayOut == Vector3.zero && FlameWayOut(middle, reach, out Vector3 wayOut))
			{
				LogFlamesStalled(middle, "walked a path out", "so it walks a path out of them to " + Coords.Of(wayOut, "F1"));
				flameWayOut = wayOut;
				flameMoveFrom = transform.position;
				flameMoveAt = Time.time;
				return(true);
			}
			escapingFlames = false;
			nextFlameCheck = Time.time + FlameRetry;
			LogFlamesStalled(middle, "gave up", "with no way out along their edge, so it gives up on them for " + FlameRetry.ToString("F0") + "s");
			return(false);
		}

		/// <summary>
		/// Has the viking step away from a poison cloud or a zombie's corpse that might leave one when it's too near,
		/// running straight away from it, even in a fight. It keeps its job, picking it up again once it's clear, unless
		/// it's sitting, lying or on a seat, which it has to get up from
		/// </summary>
		/// <returns>True while it's stepping away, so the AI's own update is skipped</returns>
		private bool UpdatePoison()
		{
			if (!VillageHazards.NearestPoison(transform.position, PoisonAvoid, out Vector3 poison))
			{
				steppingFromPoison = false;
				return(false);
			}
			Vector3 away = transform.position - poison;
			away.y = 0f;
			if (away.sqrMagnitude < 0.01f)
			{
				away = -transform.forward;
			}
			if (attachPoint != null || VikingPoses.SettledDown(humanoid, out bool _))
			{
				Interrupt("poison");
			}
			if (!steppingFromPoison)
			{
				steppingFromPoison = true;
				TestLog.Count("Stepped away from poison, by job", ((job != null) ? LogJobName() : "none"));
			}
			mover = "stepping away from poison";
			ai.MoveTowards(away.normalized, true);
			return(true);
		}

		/// <summary>
		/// How far past a wild beehive's bees' reach a viking keeps, in meters
		/// </summary>
		private const float StingMargin = 1f;

		/// <summary>
		/// Whether the viking is stepping out of a wild beehive's bees' reach
		/// </summary>
		private bool steppingFromStings;

		/// <summary>
		/// The wild beehives the viking has stepped away from, each written to the log the first time
		/// </summary>
		private readonly HashSet<ZDOID> stingsLogged = new HashSet<ZDOID>();

		/// <summary>
		/// Has the viking step out of a wild beehive's bees' reach when it's within StingMargin of it, running straight
		/// away from the hive, even in a fight - unless it's taking the hive out (see WildHiveJob). It keeps its job,
		/// picking it up again once it's clear, unless it's sitting, lying or on a seat, which it has to get up from
		/// </summary>
		/// <returns>True while it's stepping away, so the AI's own update is skipped</returns>
		private bool UpdateStings()
		{
			if (job is WildHiveJob || !WildHives.Stinging(humanoid.GetCenterPoint(), StingMargin, out WearNTear hive))
			{
				steppingFromStings = false;
				return(false);
			}
			Vector3 away = transform.position - hive.transform.position;
			away.y = 0f;
			if (away.sqrMagnitude < 0.01f)
			{
				away = -transform.forward;
			}
			if (attachPoint != null || VikingPoses.SettledDown(humanoid, out bool _))
			{
				Interrupt("stings");
			}
			if (!steppingFromStings)
			{
				steppingFromStings = true;
				TestLog.Count("Stepped away from a wild beehive, by job", ((job != null) ? LogJobName() : "none"));
				LogStings(hive);
			}
			mover = "stepping away from a wild beehive";
			ai.MoveTowards(away.normalized, true);
			return(true);
		}

		/// <summary>
		/// Writes the first time the viking steps away from a wild beehive to the log, in a test run or debug mode - where
		/// the hive is, how far its bees reach, whether the viking sees it, and why it isn't taking it out
		/// </summary>
		/// <param name="hive">The hive</param>
		private void LogStings(WearNTear hive)
		{
			if ((!TestLog.On && !Player.m_debugMode) || hive.m_nview == null || !hive.m_nview.IsValid() || !stingsLogged.Add(hive.m_nview.GetZDO().m_uid))
			{
				return;
			}
			Vector3 eye = humanoid.m_eye.position;
			string why = WildHivePassedOver(hive);
			Plugin.Log.LogInfo("Stings: " + TestLog.Name(humanoid, "F1") + " steps away from the wild beehive at " + Coords.Of(WildHives.Middle(hive), "F1") + ", its bees reaching " + WildHives.Reach(hive).ToString("F1") + "m from " + Coords.Of(hive.transform.position, "F1") + ", " + Vector3.Distance(humanoid.GetCenterPoint(), hive.transform.position).ToString("F1") + "m off, " + (WildHives.InSight(eye, hive) ? "in its sight" : "out of its sight") + ", " + ((why != null) ? "not taking it out as " + why : "taking it out at its next look for work") + " - " + LogJob());
		}
	}
}
