using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Chasing an enemy over the village's fence, and hopping fences and pen walls the way a player jumps
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Notes how near the viking has got to the enemy it's after, and jumps whatever low thing is between them when
		/// it hasn't got nearer for HopAfter seconds and there's no way around - so a viking in a pen gets out to fight -
		/// but never toward an enemy it couldn't get at over there (see ChaseHopReaches). One caught in a pocket between
		/// furniture and a wall steps out of it instead (see StepOutOfPocket). A viking fighting hand to hand
		/// with a pen's fence between it and the enemy goes over the fence for up to FenceChaseTime seconds rather than
		/// swinging through it (see ChaseOverFence). One slaughtering livestock never
		/// strikes it through a fence, with a bow or not - it keeps going over for SlaughterFenceTime seconds, then gives
		/// the animal up - and gives it up too when its swings stop hurting it (see SlaughterSwingsBlocked), it has nowhere
		/// to shoot it from (see SlaughterShotBlocked) or it can't strike it without the animal rising (see
		/// SlaughterLeftToRise)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy</param>
		/// <returns>True when it jumped, stepped out of a pocket, is on its way over the fence or gave up the slaughter, so
		/// the AI's own update is skipped</returns>
		private bool UpdateChase(float dt, Character target)
		{
			float distance = Utils.DistanceXZ(transform.position, target.transform.position);
			if (target != chased)
			{
				fenceSince = Time.time;
				nextFenceCheck = 0f;
			}
			HuntJob slaughter = ((job is HuntJob hunt && hunt.Slaughters() && hunt.IsPreyOf(target)) ? hunt : null);
			if (slaughter != null && (SlaughterSwingsBlocked(target, (target != chased)) || SlaughterShotBlocked(target, (target != chased)) || SlaughterLeftToRise(target)))
			{
				chased = target;
				slaughter.GiveUp();
				ai.StopMoving();
				return(true);
			}
			if (slaughter != null)
			{
				LogLongSlaughter(target);
			}
			if ((slaughter != null || Time.time - fenceSince < FenceChaseTime) && FenceBetween(target, (slaughter != null)))
			{
				chased = target;
				if (slaughter != null && Time.time - fenceSince >= SlaughterFenceTime)
				{
					slaughter.GiveUp();
					ai.StopMoving();
					return(true);
				}
				return(ChaseOverFence(dt, target));
			}
			// Climbing after it, its way up can lead no nearer seen from above
			if (target != chased || distance < chaseBest - 0.5f || humanoid.InAttack() || ClimbingAfter(target))
			{
				chased = target;
				chaseBest = distance;
				chaseSince = Time.time;
				return(false);
			}
			if (Time.time - chaseSince < HopAfter)
			{
				return(false);
			}
			chaseSince = Time.time;
			// Trying to run at it from between furniture and a wall, it steps back onto the room's floor first
			if (humanoid.GetMoveDir().sqrMagnitude > 0.01f && StepOutOfPocket(target.transform.position))
			{
				chaseBest = Utils.DistanceXZ(transform.position, target.transform.position);
				return(true);
			}
			if (!ChaseHopReaches(target))
			{
				return(false);
			}
			return(TryHop(target.transform.position, false));
		}

		/// <summary>
		/// How high above a viking's feet an enemy flying over it can be for its swing to reach it, in meters - about as
		/// high as a player's swing reaches, with a little to spare
		/// </summary>
		private const float FlierReach = 4f;

		/// <summary>
		/// Checks whether jumping a fence on its way toward an enemy would get the viking to it - not when the enemy flies
		/// higher overhead than its swing reaches (see FlierOutOfReach), nor for an archer with the enemy up high, which it
		/// shoots from farther off (see UpOutOfReach), nor when there's no way from where it would land to the ground below
		/// the enemy, like an enemy past the city's walls - counting each one it doesn't jump for
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it would</returns>
		private bool ChaseHopReaches(Character target)
		{
			Vector3 feet = transform.position;
			Vector3 spot = target.transform.position;
			if (FlierOutOfReach(target.IsFlying(), spot.y - feet.y))
			{
				TestLog.Count("Fence jumps refused", "an enemy flying out of reach");
				return(false);
			}
			if (VikingCore.IsRanged(humanoid.GetCurrentWeapon()) && UpOutOfReach(target))
			{
				TestLog.Count("Fence jumps refused", "an enemy up high, for an archer");
				return(false);
			}
			Vector3 direction = spot - feet;
			direction.y = 0f;
			if (Pathfinding.instance == null || ZoneSystem.instance == null || direction.sqrMagnitude < 0.01f)
			{
				return(true);
			}
			// It jumps straight toward the enemy (see TryHop), landing just past the fence
			Vector3 landing = feet + direction.normalized * (HopReach + HopLanding);
			landing.y = ZoneSystem.instance.GetSolidHeight(landing);
			spot.y = ZoneSystem.instance.GetSolidHeight(spot);
			if (!Pathfinding.instance.HavePath(landing, spot, Pathfinding.AgentType.Humanoid))
			{
				TestLog.Count("Fence jumps refused", "no way to the enemy from the other side");
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether an enemy flies higher above a viking than its swing reaches (see FlierReach)
		/// </summary>
		/// <param name="flying">Whether the enemy is flying</param>
		/// <param name="above">How far above the viking's feet the enemy is, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool FlierOutOfReach(bool flying, float above)
		{
			return(flying && above > FlierReach);
		}

		/// <summary>
		/// Checks whether a pen's fence stands between the viking and an enemy it would fight hand to hand - close by,
		/// with a building piece in the way at a fence's height (see PieceAcross) and one of them in a pen and the other
		/// not, or for livestock it slaughters, the animal in a pen - looking again every FenceCheckInterval seconds, and
		/// noting whether there's a way around it
		/// </summary>
		/// <remarks>
		/// A spot just outside a pen, between its fence and a house or the village's fence, can count as fenced in too,
		/// so livestock in a pen is taken to be apart from the viking whenever a piece stands between them
		/// </remarks>
		/// <param name="target">The enemy</param>
		/// <param name="slaughter">True for livestock the viking slaughters, which it looks for the fence for even when it
		/// can shoot over it</param>
		/// <returns>True when there is</returns>
		private bool FenceBetween(Character target, bool slaughter)
		{
			if (Time.time < nextFenceCheck)
			{
				return(fenceBetween);
			}
			nextFenceCheck = Time.time + FenceCheckInterval;
			fenceBetween = false;
			if (!slaughter && HasBow(humanoid))
			{
				return(false);
			}
			float length = Vector3.Distance(transform.position, target.transform.position);
			if (length < 0.1f || length > FenceReach || !PieceAcross(transform.position, target.transform.position))
			{
				return(false);
			}
			// Livestock standing up on its pen's wall is still in its pen (see Village.Penned)
			bool targetPenned = (slaughter ? Village.Penned(target.transform.position) : Village.FencedIn(target.transform.position));
			fenceBetween = ((slaughter && targetPenned) || targetPenned != Village.FencedIn(transform.position));
			fencePath = (fenceBetween && Pathfinding.instance != null && Pathfinding.instance.HavePath(transform.position, target.transform.position, Pathfinding.AgentType.Humanoid));
			return(fenceBetween);
		}

		/// <summary>
		/// Checks whether a building piece stands between two spots on the ground at a fence's height - looking low, in
		/// the middle and high on a fence, so the gaps between its rails don't hide it
		/// </summary>
		/// <param name="from">One spot, on the ground</param>
		/// <param name="to">The other, on the ground</param>
		/// <returns>True when one does</returns>
		private static bool PieceAcross(Vector3 from, Vector3 to)
		{
			EnsureHopMask();
			foreach (float height in FenceHeights)
			{
				Vector3 start = from + Vector3.up * height;
				Vector3 line = to + Vector3.up * height - start;
				float length = line.magnitude;
				if (length < 0.1f)
				{
					return(false);
				}
				if (Physics.Raycast(start, line / length, out RaycastHit hit, length, hopMask, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<WearNTear>() != null)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Takes the viking over a pen's fence to the enemy on the other side - by the way around when there is one, like
		/// a gate, or else straight at the fence and over it once it's right in front
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy</param>
		/// <returns>True, so the AI's own update is skipped</returns>
		private bool ChaseOverFence(float dt, Character target)
		{
			if (fencePath)
			{
				mover = "going around a fence";
				ai.MoveTo(dt, target.transform.position, 0f, true);
				return(true);
			}
			if (TryHop(target.transform.position, true))
			{
				return(true);
			}
			mover = "going for a fence";
			Vector3 direction = target.transform.position - transform.position;
			direction.y = 0f;
			if (direction.sqrMagnitude > 0.01f)
			{
				ai.MoveTowards(direction.normalized, true);
			}
			return(true);
		}

		/// <summary>
		/// Sets up the layers a jump looks for obstacles on, the first time it's wanted
		/// </summary>
		private static void EnsureHopMask()
		{
			if (hopMask == 0)
			{
				hopMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
			}
		}

		/// <summary>
		/// How many times a viking shut in a pen tries to jump out before it climbs over instead - a pen whose ground
		/// inside lies lower than its fence's foot outside can have a fence too high to jump
		/// </summary>
		private const int PenHopTries = 3;

		/// <summary>
		/// The viking's jumps out of the pen it's shut in, for ClimbOutOfPen
		/// </summary>
		private int penHops;

		/// <summary>
		/// Checks whether something in the viking's way is a building piece it jumps when there's no way around it - like
		/// a fence or a low wall, but never a crafting station or its extension, a chest, bed, chair, fire or other
		/// furniture, a feast or anything else set out on furniture (see FurnitureTops.SetOut), or a roof or beam, any of
		/// which would only leave it stuck on top
		/// </summary>
		/// <param name="collider">What's in its way</param>
		/// <returns>True when it jumps it</returns>
		internal static bool Hoppable(Collider collider)
		{
			WearNTear piece = collider.GetComponentInParent<WearNTear>();
			if (piece == null)
			{
				return(false);
			}
			if (piece.GetComponentInChildren<Container>() != null || piece.GetComponentInChildren<CraftingStation>() != null || piece.GetComponentInChildren<StationExtension>() != null || piece.GetComponentInChildren<Bed>() != null || piece.GetComponentInChildren<Chair>() != null || piece.GetComponentInChildren<Fireplace>() != null)
			{
				return(false);
			}
			if (FurnitureTops.SetOut(piece))
			{
				return(false);
			}
			Piece info = piece.GetComponent<Piece>();
			if (info != null && (info.m_category == Piece.PieceCategory.Furniture || info.m_category == Piece.PieceCategory.Crafting))
			{
				return(false);
			}
			return(HoppableName(Utils.GetPrefabName(piece.gameObject)));
		}

		/// <summary>
		/// Checks whether a building piece's name leaves it one the viking jumps - anything but a roof or a beam, which
		/// slope or stand up off the ground for it to end up stuck on
		/// </summary>
		/// <param name="name">The piece's prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool HoppableName(string name)
		{
			return(!name.Contains("roof") && !name.Contains("beam"));
		}

		/// <summary>
		/// How near a held-up viking's knees a fence stands for it to count as against them, and how far past the fence its
		/// path's next corner can lie for that path to count as running through the fence, in meters (see
		/// PathThroughFence)
		/// </summary>
		internal const float FenceContact = 0.8f;
		internal const float FencePast = 1f;

		/// <summary>
		/// How far the navmesh nearest a held-up viking can lie from its path's next corner and still be where the path
		/// starts, in meters (see StartsPastFence)
		/// </summary>
		internal const float PathStartSlack = 0.25f;

		/// <summary>
		/// Checks whether the whole path a held-up viking has runs through the fence in front of it rather than around
		/// it - a fence it would jump, not a door or gate, against its knees, that's a field's or pen's or that the path
		/// starts past, with the path's next corner no more than FencePast beyond it - so the path counts as none and the
		/// viking jumps the fence
		/// </summary>
		/// <param name="fence">Whether what its knees meet on the way to the corner is a fence it jumps, not a door or
		/// gate</param>
		/// <param name="fieldOrPen">Whether the fence parts a field or pen from the ground outside it - one of where the
		/// viking stands and the corner in it, the other not</param>
		/// <param name="startsPast">Whether the path starts past the fence (see StartsPastFence)</param>
		/// <param name="toFence">How far the fence is from its knees, in meters</param>
		/// <param name="toCorner">How far the corner is from it, seen from above, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool PathThroughFence(bool fence, bool fieldOrPen, bool startsPast, float toFence, float toCorner)
		{
			return(fence && (fieldOrPen || startsPast) && toFence <= FenceContact && toCorner > toFence && toCorner <= toFence + FencePast);
		}

		/// <summary>
		/// Checks whether a held-up viking's path starts past the fence in front of it - the navmesh nearest it, which a
		/// path starts from, being the path's next corner across the fence, as in the strip between a city's moat and the
		/// fence of its farm, too narrow for navmesh
		/// </summary>
		/// <param name="feet">Where the viking stands</param>
		/// <param name="nearest">The navmesh nearest it</param>
		/// <param name="corner">Its path's next corner</param>
		/// <param name="toFence">How far the fence is from its knees, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool StartsPastFence(Vector3 feet, Vector3 nearest, Vector3 corner, float toFence)
		{
			return(Utils.DistanceXZ(nearest, corner) <= PathStartSlack && Utils.DistanceXZ(feet, nearest) > toFence);
		}

		/// <summary>
		/// Works out how far from where a viking stands its jump over a fence is taken to land - at its path's next corner
		/// when the path starts past the fence, since a field's fence can stand right behind the ground there, as it does
		/// past the fence along a city's moat
		/// </summary>
		/// <param name="startsPast">Whether its path starts past the fence (see StartsPastFence)</param>
		/// <param name="toCorner">How far the corner is from it, seen from above, in meters</param>
		/// <returns>The distance in meters</returns>
		internal static float LandingDistance(bool startsPast, float toCorner)
		{
			return(startsPast ? Mathf.Min(toCorner, HopReach + HopLanding) : HopReach + HopLanding);
		}

		/// <summary>
		/// Finds whether the held-up viking's path runs through a fence against its knees (see PathThroughFence) - looking
		/// at its knees toward the path's next corner, and for the navmesh nearest it only when a fence that isn't a
		/// field's or pen's stands there
		/// </summary>
		/// <param name="corner">Given the path's next corner</param>
		/// <param name="fence">Given the fence's collider</param>
		/// <param name="at">Given where its knees meet the fence</param>
		/// <param name="startsPast">Given whether the path starts past the fence (see StartsPastFence)</param>
		/// <returns>True when it does</returns>
		private bool FindPathThroughFence(out Vector3 corner, out Collider fence, out Vector3 at, out bool startsPast)
		{
			corner = Vector3.zero;
			fence = null;
			at = Vector3.zero;
			startsPast = false;
			if (ai == null || ai.m_path == null || ai.m_path.Count == 0)
			{
				return(false);
			}
			Vector3 feet = transform.position;
			corner = ai.m_path[0];
			Vector3 way = corner - feet;
			way.y = 0f;
			float toCorner = way.magnitude;
			if (toCorner < 0.01f)
			{
				return(false);
			}
			way /= toCorner;
			EnsureHopMask();
			if (!Physics.Raycast(feet + Vector3.up * KneeProbeHeight, way, out RaycastHit hit, HopReach, hopMask, QueryTriggerInteraction.Ignore))
			{
				return(false);
			}
			bool jumps = (Hoppable(hit.collider) && hit.collider.GetComponentInParent<Door>() == null);
			bool fieldOrPen = (jumps && (Village.FencedIn(feet) != Village.FencedIn(corner) || Village.InFarmPlot(feet) != Village.InFarmPlot(corner)));
			startsPast = (!fieldOrPen && PathThroughFence(jumps, false, true, hit.distance, toCorner) && NavmeshPoints.FindValidPoint(out Vector3 nearest, feet, Vector3.Distance(feet, corner) + PathStartSlack, ai.m_pathAgentType) && StartsPastFence(feet, nearest, corner, hit.distance));
			if (!PathThroughFence(jumps, fieldOrPen, startsPast, hit.distance, toCorner))
			{
				return(false);
			}
			fence = hit.collider;
			at = hit.point;
			return(true);
		}

		/// <summary>
		/// Climbs the viking over a pen's fence it's shut in by (see ShutIn), once it has tried to jump out more than
		/// PenHopTries times without getting out - putting it down on the far side, where its jump would land - rather
		/// than leaving it shut in, jumping and falling back, for as long as the fence is too high for it
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="landing">Where its jump would land, past the fence, on the ground</param>
		/// <param name="obstacle">The fence in its way</param>
		/// <returns>True when it climbed over</returns>
		private bool ClimbOutOfPen(Vector3 feet, Vector3 landing, RaycastHit obstacle)
		{
			bool shutIn = ShutIn(feet, landing, out Vector3 outside);
			if (!PenHopDue(ref penHops, shutIn))
			{
				return(false);
			}
			ClimbOver(outside, obstacle, "after " + (PenHopTries + 1) + " jumps out", "jumped and fell back");
			return(true);
		}

		/// <summary>
		/// Puts the viking down on the far side of the fence of a pen it's shut in, climbing over it, and writes why to the
		/// log, counting it - starting its count of jumps out over (see PenHopDue)
		/// </summary>
		/// <param name="outside">Where it's put down, on the navmesh past the fence</param>
		/// <param name="obstacle">The fence it climbs</param>
		/// <param name="why">Why it climbs rather than jumps, for the log</param>
		/// <param name="kind">Why it climbs, for the count</param>
		private void ClimbOver(Vector3 outside, RaycastHit obstacle, string why, string kind)
		{
			penHops = 0;
			Vector3 from = transform.position;
			Vector3 over = outside + Vector3.up * 0.1f;
			Place(over);
			ai.StopMoving();
			TestLog.Count("Troubles", "climbed out of a pen");
			TestLog.Count("Pen climbs, by why", kind);
			if (TestLog.On || Player.m_debugMode)
			{
				WearNTear piece = obstacle.collider.GetComponentInParent<WearNTear>();
				Plugin.Log.LogInfo("Climb: " + TestLog.Label(humanoid) + " at " + Coords.Of(from, "F1") + " couldn't jump the " + ((piece != null) ? Utils.GetPrefabName(piece.gameObject) : "fence") + " at " + Coords.Of(obstacle.point, "F1") + " out of a pen, " + why + ", so it climbs over to " + Coords.Of(over, "F1"));
			}
		}

		/// <summary>
		/// Looks around a viking that can't jump the way it's going for a side of the pen it's shut in that leads out -
		/// casting PenWayRays level rays from its knees, and keeping each section it jumps (see Hoppable) within HopReach
		/// whose far side lies open to the sky with a way to the village's open ground (see LeadsOut) - the lowest of
		/// them across the viking's width (see PostsTop and PickWayOut)
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="section">Set to where the ray met the section found</param>
		/// <param name="direction">Set to the way to it, level</param>
		/// <param name="outside">Set to where it would be put down past it, when it climbs it</param>
		/// <returns>True when it found one</returns>
		private bool FindPenWayOut(Vector3 feet, out RaycastHit section, out Vector3 direction, out Vector3 outside)
		{
			section = new RaycastHit();
			direction = Vector3.zero;
			outside = feet;
			EnsureHopMask();
			List<RaycastHit> hits = new List<RaycastHit>();
			List<Vector3> directions = new List<Vector3>();
			List<Vector3> landings = new List<Vector3>();
			List<float> tops = new List<float>();
			List<bool> leadsOut = new List<bool>();
			for (int i = 0; i < PenWayRays; i++)
			{
				Vector3 way = Quaternion.Euler(0f, i * 360f / PenWayRays, 0f) * Vector3.forward;
				if (!Physics.Raycast(feet + Vector3.up * 0.4f, way, out RaycastHit hit, HopReach, hopMask, QueryTriggerInteraction.Ignore) || !Hoppable(hit.collider))
				{
					continue;
				}
				Vector3 landing = hit.point + way * HopLanding;
				landing.y = ZoneSystem.instance.GetSolidHeight(landing);
				bool leads = (LeadsOut(feet, landing, out Vector3 ground) && !Village.Roofed(ground));
				hits.Add(hit);
				directions.Add(way);
				landings.Add(ground);
				tops.Add(PostsTop(hit.point, way, feet.y + HopHeight + 1f, HopHeight + 1f, feet.y + HopHeight + 1f));
				leadsOut.Add(leads);
			}
			int pick = PickWayOut(tops, leadsOut);
			if (pick < 0)
			{
				return(false);
			}
			section = hits[pick];
			direction = directions[pick];
			outside = landings[pick];
			return(true);
		}

		/// <summary>
		/// Checks whether a viking held up in what may be a pen looks around for a way out now - once its next look is
		/// due, or as soon as it has moved PenWayOutMove meters from where it last looked and found none, which makes
		/// it wait PenWayOutRetry seconds rather than PenWayOutInterval
		/// </summary>
		/// <param name="now">The time now</param>
		/// <param name="next">When its next look is due</param>
		/// <param name="feet">Where it stands</param>
		/// <param name="missed">Where it last looked and found none, or positive infinity when it found one</param>
		/// <returns>True when it looks</returns>
		internal static bool PenWayOutDue(float now, float next, Vector3 feet, Vector3 missed)
		{
			if (now >= next)
			{
				return(true);
			}
			return(!float.IsInfinity(missed.x) && now >= next - PenWayOutRetry + PenWayOutInterval && Vector3.Distance(feet, missed) > PenWayOutMove);
		}

		/// <summary>
		/// Picks the side of a pen's fence a viking shut in it goes over - the lowest of those that lead out
		/// </summary>
		/// <param name="tops">How high each side's top stands</param>
		/// <param name="leadsOut">Whether each side has a way to the village's open ground past it</param>
		/// <returns>The side's index, or -1 when none leads out</returns>
		internal static int PickWayOut(IList<float> tops, IList<bool> leadsOut)
		{
			int pick = -1;
			for (int i = 0; i < tops.Count; i++)
			{
				if (leadsOut[i] && (pick < 0 || tops[i] < tops[pick]))
				{
					pick = i;
				}
			}
			return(pick);
		}

		/// <summary>
		/// Finds the highest a fence's top stands anywhere across a viking's width as it crosses it - looking down from
		/// above just inside its face, in the middle and at either side of the viking's body, so a post standing up above
		/// the rails beside it counts
		/// </summary>
		/// <param name="face">Where the fence's face was found</param>
		/// <param name="direction">The way the viking crosses it, level</param>
		/// <param name="from">How high to look down from</param>
		/// <param name="reach">How far down to look</param>
		/// <param name="none">What to give when nothing is found</param>
		/// <returns>How high the top stands</returns>
		private float PostsTop(Vector3 face, Vector3 direction, float from, float reach, float none)
		{
			Vector3 side = Vector3.Cross(Vector3.up, direction) * BodyRadius();
			float highest = float.MinValue;
			for (int i = -1; i <= 1; i++)
			{
				Vector3 probe = face + direction * 0.1f + side * i;
				probe.y = from;
				if (Physics.Raycast(probe, Vector3.down, out RaycastHit top, reach, hopMask, QueryTriggerInteraction.Ignore))
				{
					highest = Mathf.Max(highest, top.point.y);
				}
			}
			return((highest > float.MinValue) ? highest : none);
		}

		/// <summary>
		/// Counts a viking's jump out of a pen toward climbing over its fence (see ClimbOutOfPen) - counting each jump it
		/// makes while it's shut in, however far apart, and starting over once it isn't
		/// </summary>
		/// <param name="hops">Its jumps out so far, counted on, or set back to none</param>
		/// <param name="shutIn">True when it's shut in as it jumps</param>
		/// <returns>True when it has jumped more than PenHopTries times without getting out, so it climbs over</returns>
		internal static bool PenHopDue(ref int hops, bool shutIn)
		{
			if (!shutIn)
			{
				hops = 0;
				return(false);
			}
			hops++;
			if (hops <= PenHopTries)
			{
				return(false);
			}
			hops = 0;
			return(true);
		}

		/// <summary>
		/// Checks whether the viking is shut in where it stands, with its jump the way out - in its village, when it has no
		/// whole path to the village's open ground (see Village.RallyPoint) and the navmesh where its jump would land
		/// does, which tells a pen too big to see as fenced in from its far side as well as a small one, and never takes
		/// it into one. Out of its village, when it stands fenced in and its jump would land outside (see
		/// Village.FencedIn)
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="landing">Where its jump would land, past the fence, on the ground</param>
		/// <param name="outside">Where it would be put down out of it - on the navmesh near the landing, when there's
		/// that</param>
		/// <returns>True when it's shut in</returns>
		private bool ShutIn(Vector3 feet, Vector3 landing, out Vector3 outside)
		{
			outside = landing;
			return(NoWayOut(feet) && LeadsOut(feet, landing, out outside));
		}

		/// <summary>
		/// Checks whether the viking has no way out of where it stands - in its village, no whole path to the village's
		/// open ground (see Village.RallyPoint), and out of it, standing fenced in (see Village.FencedIn)
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <returns>True when it has none</returns>
		private bool NoWayOut(Vector3 feet)
		{
			if (village == null || Pathfinding.instance == null || (!village.Contains(feet) && !AtOutpost()))
			{
				return(Village.FencedIn(feet));
			}
			return(!WayToOpenGround(feet, OpenGround()));
		}

		/// <summary>
		/// Checks whether a jump that lands on a spot takes a viking out of the pen it's shut in - in its village, when
		/// the navmesh near the spot has a whole path to the village's open ground (see Village.RallyPoint), and out of
		/// it, when the spot isn't fenced in (see Village.FencedIn)
		/// </summary>
		/// <param name="feet">Where it stands, which tells whether it's in its village</param>
		/// <param name="landing">Where its jump would land, past the fence, on the ground</param>
		/// <param name="outside">Where it would be put down out of the pen - on the navmesh near the landing, when there's
		/// that</param>
		/// <returns>True when it does</returns>
		private bool LeadsOut(Vector3 feet, Vector3 landing, out Vector3 outside)
		{
			outside = landing;
			if (village == null || Pathfinding.instance == null || (!village.Contains(feet) && !AtOutpost()))
			{
				return(!Village.FencedIn(landing));
			}
			if (!NavmeshPoints.FindValidPoint(out Vector3 ground, landing, HopLanding, Pathfinding.AgentType.Humanoid) || !WayToOpenGround(ground, OpenGround()))
			{
				return(false);
			}
			outside = ground;
			return(true);
		}

		/// <summary>
		/// Checks whether a spot loot is reached from lies in a pen by the way there - in the viking's village, open to the
		/// sky, with no whole path from it to the village's open ground (see Village.RallyPoint) while there is one from
		/// the viking - which tells the ground inside a pen too big to see as fenced in from its far side (see
		/// Village.FencedIn)
		/// </summary>
		/// <param name="stand">Where the viking would stand to reach the loot, on the navmesh</param>
		/// <returns>True when it lies in a pen</returns>
		private bool PennedByPaths(Vector3 stand)
		{
			if (village == null || Pathfinding.instance == null || !village.Contains(stand) || Village.Roofed(stand))
			{
				return(false);
			}
			Vector3 open = village.RallyPoint();
			return(WayToOpenGround(transform.position, open) && !WayToOpenGround(stand, open));
		}

		/// <summary>
		/// Checks whether a spot has a way to the village's open ground, which a spot inside a pen never has (see
		/// PathSearch.WayOrOpen)
		/// </summary>
		/// <param name="from">The spot</param>
		/// <param name="open">The spot on the village's open ground (see Village.RallyPoint)</param>
		/// <returns>True when there is</returns>
		private static bool WayToOpenGround(Vector3 from, Vector3 open)
		{
			return(PathSearch.WayOrOpen(from, open));
		}

		/// <summary>
		/// Finds where the viking walks to for something in one of its village's pens it has no whole path to, when its
		/// job takes it into pens - a spot outside the pen's fence it can jump in from (see FindPenWayIn) rather than the nearest it can
		/// get to, which on a slope can stand at the foot of a bank below the fence, out of reach of its top. A pen with a
		/// gate it can use it goes in through instead (see VikingDoors.GateInto). The answer is kept for PenWayRemember
		/// seconds while what it's after keeps within PenWayRetarget of where it was, and looked for again after each spot
		/// it walks to
		/// </summary>
		/// <param name="target">Where the viking is walking</param>
		/// <param name="spot">Set to the spot outside the fence, when there's one</param>
		/// <returns>True when it walks there first</returns>
		private bool PenWayIn(Vector3 target, out Vector3 spot)
		{
			spot = target;
			if (Pathfinding.instance == null || village == null || !GoesIntoPens())
			{
				return(false);
			}
			bool newTarget = (Vector3.Distance(target, penWayTarget) > PenWayRetarget);
			if (newTarget)
			{
				penWayTarget = target;
				penWayTried.Clear();
				penWayFound = false;
				penWayUntil = 0f;
			}
			if (Time.time >= penWayUntil)
			{
				penWayUntil = Time.time + PenWayRemember;
				penWayFound = false;
				// The path is looked for from what it's after, so with no way to it in its pen only the pen's navmesh is
				// searched, where from the viking the search would go through the whole village's first
				if (!village.Contains(target) || !Village.FencedIn(target) || Pathfinding.instance.HavePath(target, transform.position, Pathfinding.AgentType.Humanoid))
				{
					return(false);
				}
				// A pen with a gate it can use it goes in through, opening the gate the way it does a house's door (see
				// VikingDoors.Steer), rather than jumping the fence
				if (VikingDoors.GateInto(target))
				{
					if (PenWayNoted("gate", false, target, target) && (TestLog.On || Player.m_debugMode))
					{
						Plugin.Log.LogInfo("Pen: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") goes through the gate into the pen to " + Coords.Of(target, "F1"));
					}
					return(false);
				}
				penWayFound = FindPenWayIn(target, out penWaySpot, out bool backOut, out string why);
				string outcome = (penWayFound ? (backOut ? "found" : "found, too high to jump back out") : "none found");
				if (PenWayNoted(outcome, penWayFound, target, penWaySpot))
				{
					TestLog.Count("Ways into pens", outcome);
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("Pen: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") has no whole path to " + Coords.Of(target, "F1") + " in a pen, so it " + why + " - no gate to go in by: " + VikingDoors.GateNote(target));
					}
				}
			}
			spot = penWaySpot;
			return(penWayFound);
		}

		/// <summary>
		/// Checks whether a way into a pen the viking found is news for the log (see PenWayNews), and remembers it as
		/// the last logged when it is
		/// </summary>
		/// <param name="outcome">How it went - "gate", "found", "found, too high to jump back out" or "none found"</param>
		/// <param name="found">Whether it found a spot outside the fence to jump in from</param>
		/// <param name="target">What it's after, in the pen</param>
		/// <param name="spot">The spot outside the fence, when it found one</param>
		/// <returns>True when it's logged</returns>
		private bool PenWayNoted(string outcome, bool found, Vector3 target, Vector3 spot)
		{
			if (!PenWayNews(outcome, found, target, spot, penWayLogged, penWayLoggedTarget, penWayLoggedSpot))
			{
				return(false);
			}
			penWayLogged = outcome;
			penWayLoggedTarget = target;
			penWayLoggedSpot = spot;
			return(true);
		}

		/// <summary>
		/// Checks whether a way into a pen differs from the one last logged - it went another way, what the viking is
		/// after has moved more than PenWayLogMove from where it was then, or the spot outside the fence it found is
		/// more than half a meter from the one then - so an animal walking around its pen logs its way in once
		/// </summary>
		/// <param name="outcome">How it went</param>
		/// <param name="found">Whether it found a spot outside the fence to jump in from</param>
		/// <param name="target">What it's after, in the pen</param>
		/// <param name="spot">The spot outside the fence, when it found one</param>
		/// <param name="loggedOutcome">How the one last logged went, or null when none was</param>
		/// <param name="loggedTarget">What the viking was after in the one last logged</param>
		/// <param name="loggedSpot">The spot outside the fence of the one last logged</param>
		/// <returns>True when it differs</returns>
		internal static bool PenWayNews(string outcome, bool found, Vector3 target, Vector3 spot, string loggedOutcome, Vector3 loggedTarget, Vector3 loggedSpot)
		{
			if (outcome != loggedOutcome || new Vector2(target.x - loggedTarget.x, target.z - loggedTarget.z).magnitude > PenWayLogMove)
			{
				return(true);
			}
			return(found && new Vector2(spot.x - loggedSpot.x, spot.z - loggedSpot.z).magnitude > 0.5f);
		}

		/// <summary>
		/// Looks for a spot outside a pen's fence the viking can jump into the pen from, toward something in it - casting
		/// PenWayRays level rays out from it to the fence, and keeping each spot on the navmesh just past a section it
		/// jumps (see Hoppable) where its feet would be below the section's bottom at its knees and within reach of its top
		/// (see HopFrom), it hasn't tried yet, and it has a whole path to - the nearest of them, putting those whose top
		/// it could jump back out over from the ground just inside first (see CompareWaysIn), since a pen sunk in a
		/// hollow can have a fence low from outside and too high from inside
		/// </summary>
		/// <param name="target">What it's after, in the pen</param>
		/// <param name="spot">Set to the spot, when there's one</param>
		/// <param name="backOut">Set to whether it could jump back out over the side it found</param>
		/// <param name="why">What the viking does, for the log</param>
		/// <returns>True when it found one</returns>
		private bool FindPenWayIn(Vector3 target, out Vector3 spot, out bool backOut, out string why)
		{
			spot = target;
			backOut = false;
			EnsureHopMask();
			Vector3 origin = target + Vector3.up * PenWayHeight;
			List<KeyValuePair<float, Vector3>> spots = new List<KeyValuePair<float, Vector3>>();
			Dictionary<Vector3, string> fences = new Dictionary<Vector3, string>();
			Dictionary<Vector3, bool> backOuts = new Dictionary<Vector3, bool>();
			int sections = 0;
			int high = 0;
			int noNavmesh = 0;
			int notPast = 0;
			int triedAlready = 0;
			Dictionary<string, int> pieces = new Dictionary<string, int>();
			for (int i = 0; i < PenWayRays; i++)
			{
				Vector3 direction = Quaternion.Euler(0f, i * 360f / PenWayRays, 0f) * Vector3.forward;
				if (!Physics.Raycast(origin, direction, out RaycastHit fence, PenWayReach, hopMask, QueryTriggerInteraction.Ignore) || !Hoppable(fence.collider))
				{
					continue;
				}
				sections++;
				string piece = ColliderName(fence.collider);
				pieces[piece] = (pieces.TryGetValue(piece, out int met) ? met : 0) + 1;
				if (!NavmeshPoints.FindValidPoint(out Vector3 outside, fence.point + direction * PenWayOut, HopLanding, Pathfinding.AgentType.Humanoid))
				{
					noNavmesh++;
					continue;
				}
				Vector3 offset = outside - fence.point;
				offset.y = 0f;
				if (Vector3.Dot(offset, direction) <= 0f || offset.magnitude > HopReach - 0.1f)
				{
					notPast++;
					continue;
				}
				if (penWayTried.Exists((Vector3 tried) => Utils.DistanceXZ(tried, outside) < 0.5f))
				{
					triedAlready++;
					continue;
				}
				// The fence's top, found from above just inside its face, and its bottom, which has to be at the viking's
				// knees from the spot for it to jump it (see TryHop)
				Vector3 probe = fence.point + direction * 0.1f;
				probe.y = Mathf.Max(outside.y, fence.point.y) + HopHeight + 2f;
				bool atKnees = (Physics.Raycast(outside + Vector3.up * 0.4f, -direction, out RaycastHit knee, HopReach, hopMask, QueryTriggerInteraction.Ignore) && Hoppable(knee.collider));
				if (!atKnees || !Physics.Raycast(probe, Vector3.down, out RaycastHit top, probe.y - outside.y + 1f, hopMask, QueryTriggerInteraction.Ignore) || top.collider.GetComponentInParent<WearNTear>() == null || !HopFrom(outside.y, top.point.y))
				{
					high++;
					continue;
				}
				// The ground just inside, which it would jump back out from
				bool hasInside = NavmeshPoints.FindValidPoint(out Vector3 inside, fence.point - direction * PenWayOut, HopLanding, Pathfinding.AgentType.Humanoid);
				spots.Add(new KeyValuePair<float, Vector3>(Utils.DistanceXZ(outside, transform.position), outside));
				backOuts[outside] = (hasInside && HopFrom(inside.y, top.point.y));
				fences[outside] = Utils.GetPrefabName(fence.collider.GetComponentInParent<WearNTear>().gameObject) + " at " + Coords.Of(fence.point, "F1") + ", its top " + (top.point.y - outside.y).ToString("F2") + "m above the ground there and " + (hasInside ? (top.point.y - inside.y).ToString("F2") + "m above the ground inside, " + (backOuts[outside] ? "low enough" : "too high") + " to jump back out" : "no ground found inside");
			}
			spots.Sort((KeyValuePair<float, Vector3> a, KeyValuePair<float, Vector3> b) => CompareWaysIn(backOuts[a.Value], a.Key, backOuts[b.Value], b.Key));
			int noPath = 0;
			foreach (KeyValuePair<float, Vector3> entry in spots)
			{
				if (!Pathfinding.instance.HavePath(transform.position, entry.Value, Pathfinding.AgentType.Humanoid))
				{
					noPath++;
					continue;
				}
				spot = entry.Value;
				backOut = backOuts[spot];
				why = "walks to " + Coords.Of(spot, "F1") + " to jump into it over the " + fences[spot] + ", " + entry.Key.ToString("F1") + "m from the viking";
				return(true);
			}
			TestLog.Count("Pen sides not jumped in over, by why", "no navmesh within " + HopLanding.ToString("F0") + "m past it", noNavmesh);
			TestLog.Count("Pen sides not jumped in over, by why", "the navmesh past it on its near side or more than " + (HopReach - 0.1f).ToString("F1") + "m from where the ray met it", notPast);
			TestLog.Count("Pen sides not jumped in over, by why", "its spot tried already", triedAlready);
			TestLog.Count("Pen sides not jumped in over, by why", "too high from outside or not at the knees there", high);
			TestLog.Count("Pen sides not jumped in over, by why", "no whole path to its spot", noPath);
			why = "finds no side of its fence to jump in from - " + sections + " fence sections around it (" + PiecesNote(pieces) + "), " + noNavmesh + " with no navmesh within " + HopLanding.ToString("F0") + "m past them, " + notPast + " with the navmesh found on their near side or more than " + (HopReach - 0.1f).ToString("F1") + "m from where the ray met them, " + triedAlready + " whose spot was tried already, " + high + " too high from outside or not at the knees there, " + noPath + " with no whole path to the spot, " + penWayTried.Count + " spots tried already";
			return(false);
		}

		/// <summary>
		/// Names the pieces the rays looking for a way into a pen met (see FindPenWayIn), for the log
		/// </summary>
		/// <param name="pieces">How many rays met each piece, by its prefab name</param>
		/// <returns>The words, like "stone_wall_4x2 7, wood_gate 1", or "none"</returns>
		private static string PiecesNote(Dictionary<string, int> pieces)
		{
			List<string> parts = new List<string>();
			foreach (KeyValuePair<string, int> entry in pieces)
			{
				parts.Add(entry.Key + " " + entry.Value);
			}
			return((parts.Count > 0) ? string.Join(", ", parts) : "none");
		}

		/// <summary>
		/// Walks the viking to a spot outside a pen's fence it can jump in from (see PenWayIn), then jumps toward what
		/// it's after in the pen from there, writing to the log why when it doesn't (see LogHopRefused) - noting the spot
		/// as tried either way, so one it can't get to or jump from is left for the next, until there's none left and it
		/// walks at what it's after as usual
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">What it's after, in the pen</param>
		/// <param name="wayIn">The spot outside the fence</param>
		/// <param name="run">True to run</param>
		/// <returns>False, since it's never there until it's in the pen</returns>
		private bool GoIntoPen(float dt, Vector3 target, Vector3 wayIn, bool run)
		{
			mover = MoverFor("path to a way into a pen");
			walkedThisUpdate = true;
			if (Utils.DistanceXZ(transform.position, wayIn) > PenWayArrive)
			{
				ai.MoveTo(dt, wayIn, 0.1f, run);
				if (CheckStuck(wayIn))
				{
					moveFailed = false;
					penWayTried.Add(wayIn);
					penWayUntil = 0f;
				}
				return(false);
			}
			ai.StopMoving();
			ResetStuck();
			penWayTried.Add(wayIn);
			penWayUntil = 0f;
			if (!TryHop(target, false))
			{
				LogHopRefused(target, false);
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a fence's top stands low enough above the ground a viking stands on for it to jump it from
		/// there, with PenWayMargin to spare
		/// </summary>
		/// <param name="ground">How high the ground is where it stands</param>
		/// <param name="top">How high the fence's top stands</param>
		/// <returns>True when it can</returns>
		internal static bool HopFrom(float ground, float top)
		{
			return(top - ground <= HopHeight - PenWayMargin);
		}

		/// <summary>
		/// Orders two sides of a pen's fence a viking could jump into the pen over (see FindPenWayIn) - one it could jump
		/// back out over first, and otherwise the nearer
		/// </summary>
		/// <param name="backOutA">Whether it could jump back out over the first</param>
		/// <param name="distanceA">How far the first's spot outside is from the viking</param>
		/// <param name="backOutB">Whether it could jump back out over the second</param>
		/// <param name="distanceB">How far the second's spot outside is from the viking</param>
		/// <returns>Less than 0 when the first comes first, more than 0 when the second does, and 0 when they're even</returns>
		internal static int CompareWaysIn(bool backOutA, float distanceA, bool backOutB, float distanceB)
		{
			if (backOutA != backOutB)
			{
				return(backOutA ? -1 : 1);
			}
			return(distanceA.CompareTo(distanceB));
		}

		/// <summary>
		/// Checks whether the ground behind a viking about to jump a fence, or where it has backed up to, lies level
		/// enough for it to back up for a run-up - no more than RunUpDrop below where its feet were
		/// </summary>
		/// <param name="feet">How high its feet were</param>
		/// <param name="behind">How high the ground behind it is, or where its feet are now</param>
		/// <returns>True when it is</returns>
		internal static bool RunUpLevel(float feet, float behind)
		{
			return(behind >= feet - RunUpDrop);
		}

		/// <summary>
		/// Checks whether the ground a viking would land on past what it jumps lies near enough below its feet for it to
		/// jump - no more than HopDropMax below
		/// </summary>
		/// <param name="feet">How high its feet are</param>
		/// <param name="landing">How high the ground where it would land is</param>
		/// <returns>True when it is</returns>
		internal static bool HopDropSafe(float feet, float landing)
		{
			return(landing >= feet - HopDropMax);
		}

		/// <summary>
		/// How far apart the points past a fence where a viking jumping it could come down are looked at, in meters
		/// </summary>
		private const float LandingStep = 0.5f;

		/// <summary>
		/// How far above a viking's feet the ground past a fence it jumps is looked down for from, and how far below them
		/// it's looked for to, in meters - above the highest fence it jumps, but below the eaves of a wall's or tower's
		/// roof reaching out over the drop past its parapet, and far enough down to find a drop deeper than HopDropMax
		/// </summary>
		private const float LandingLookAbove = HopHeight + 0.5f;
		private const float LandingLookBelow = HopDropMax + 1f;

		/// <summary>
		/// Finds how high the lowest ground is where a viking jumping a fence could come down - looked at every
		/// LandingStep from HopLanding past the fence's face out to HopReach + HopLanding past it (see JumpArc.GroundUnder),
		/// from LandingLookAbove its feet down to LandingLookBelow them - so a
		/// wall walkway's parapet, with the walkway behind it and the ground far below just past it, is measured by that
		/// ground rather than by the walkway, the parapet's top or the roof over it
		/// </summary>
		/// <param name="fence">Where it found the fence's face</param>
		/// <param name="direction">The way it jumps, level</param>
		/// <param name="feet">Where its feet are</param>
		/// <param name="ground">Set to what the lowest ground is, for the log</param>
		/// <returns>The lowest ground's height</returns>
		private static float LowestLanding(Vector3 fence, Vector3 direction, Vector3 feet, out string ground)
		{
			float lowest = float.MaxValue;
			ground = "nothing";
			foreach (float along in LandingDistances(HopLanding, HopReach + HopLanding, LandingStep))
			{
				float height = JumpArc.GroundUnder(fence + direction * along, feet.y + LandingLookAbove, LandingLookAbove + LandingLookBelow, out Collider found);
				if (height < lowest)
				{
					lowest = height;
					ground = ((found != null) ? ColliderName(found) : "nothing");
				}
			}
			return(lowest);
		}

		/// <summary>
		/// Lists how far past a fence's face the ground a viking jumping it could come down on is looked at - from the
		/// nearest out to the farthest, a step apart, with the farthest always among them
		/// </summary>
		/// <param name="nearest">The nearest, in meters</param>
		/// <param name="farthest">The farthest, in meters</param>
		/// <param name="step">How far apart they are, in meters</param>
		/// <returns>The distances, nearest first</returns>
		internal static List<float> LandingDistances(float nearest, float farthest, float step)
		{
			List<float> distances = new List<float>();
			for (float along = nearest; along < farthest - 0.01f; along += step)
			{
				distances.Add(along);
			}
			distances.Add(farthest);
			return(distances);
		}

		/// <summary>
		/// Why a try at a jump wasn't made (see TryHop), for the log and its count - there's a whole path where it's
		/// going, it's there already, it's off the ground, there's nothing in front of its knees it jumps, what's in front
		/// of it stands too high, the ground past it lies too far below to land on, the jump would take it into a pen its
		/// job doesn't take it into, or into a field or pen where it isn't going, or there's no floor on the sill of the
		/// doorway it's walking through to step up onto
		/// </summary>
		private const string HopRefusedPath = "a whole path there";
		private const string HopRefusedThere = "already where it's going";
		private const string HopRefusedAir = "off the ground";
		private const string HopRefusedKnees = "nothing it jumps at its knees";
		private const string HopRefusedHigh = "the fence's top too far above its feet";
		private const string HopRefusedDrop = "the ground past it too far below its feet";
		private const string HopRefusedPen = "a pen its job doesn't take it into";
		private const string HopRefusedOtherPen = "a field or pen it isn't going to";
		private const string HopRefusedSill = "no floor on the doorway's sill to step up onto";

		/// <summary>
		/// Writes to the log, in test or debug mode, why the viking's last try at a jump wasn't made (see TryHop) - with
		/// what was in front of its knees, how high the fence's top stood above its feet, or the door its way goes through
		/// when it has a whole path (with the sight lines into the rooms near it, when that way leaves a house's room - see
		/// VikingDoors.RouteNote), and how long it had been held up on its walk, when it was, with what stands in front of
		/// it at its knees and its body and the door beside it (see InFrontNote), why it made no ledge jump (see
		/// LedgeRefusedNote) and how its feet stand against the terrain (see GroundNote) - counting each reason
		/// </summary>
		/// <param name="toward">Where it was going</param>
		/// <param name="heldUp">True when it tried the jump after being held up on its walk (see CheckStuck), rather than
		/// at a spot it walked to for jumping (see GoIntoPen)</param>
		private void LogHopRefused(Vector3 toward, bool heldUp)
		{
			if (hopRefused == null)
			{
				return;
			}
			TestLog.Count("Fence jumps refused", hopRefused);
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			string detail = "";
			if (hopRefused == HopRefusedKnees)
			{
				detail = ((hopRefusedThing != null) ? " - the " + ColliderName(hopRefusedThing) + " at " + Coords.Of(hopRefusedPoint, "F1") + " isn't one it jumps" : " - nothing within " + HopReach.ToString("F1") + "m");
			}
			else if (hopRefused == HopRefusedHigh && hopRefusedThing != null)
			{
				// The fence's top, found from well above just inside its face
				Vector3 probe = hopRefusedPoint + hopRefusedDirection * 0.1f;
				probe.y = hopRefusedFeet.y + HopHeight + 3f;
				bool found = PieceTop(hopRefusedThing, probe, HopHeight + 4f, out float top);
				detail = " - the " + ColliderName(hopRefusedThing) + " at " + Coords.Of(hopRefusedPoint, "F1") + (found ? ", its top " + (top - hopRefusedFeet.y).ToString("F2") + "m above its feet" : ", something more than " + HopHeight.ToString("F1") + "m above its feet in its way");
			}
			else if (hopRefused == HopRefusedDrop)
			{
				detail = ((hopRefusedThing != null) ? " - past the " + ColliderName(hopRefusedThing) + " at " + Coords.Of(hopRefusedPoint, "F1") : "") + ", the ground lies " + ((hopRefusedDrop >= LandingLookBelow - 0.01f) ? "more than " : "") + hopRefusedDrop.ToString("F1") + "m below its feet, more than the " + HopDropMax.ToString("F1") + "m it jumps down";
			}
			else if (hopRefused == HopRefusedPath)
			{
				detail = VikingDoors.RouteNote(humanoid);
			}
			string held = (heldUp ? ", held up for " + (Time.time - stuckSince).ToString("F0") + "s" : "");
			Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") doesn't jump toward " + Coords.Of(toward, "F1") + held + " - " + hopRefused + detail + (heldUp ? InFrontNote(toward) + LedgeRefusedNote() + GroundNote() : ""));
		}

		/// <summary>
		/// How far below the terrain a held-up viking's feet are before it counts as below the ground, in meters - more
		/// than feet sink into a slope or rough ground
		/// </summary>
		private const float BelowGroundLeast = 0.15f;

		/// <summary>
		/// Describes for the log how a held-up viking's feet stand against the terrain's height there - and when they're
		/// below it, what it stands on, whether something is overhead and what pushes on its body (see PushedNote),
		/// counting it by what it stands on, so one on a floor laid into the ground is told from one sunk into it
		/// </summary>
		/// <returns>The words, like "; its feet 0.31m below the terrain at 45.20, on the terrain, open to the sky, pushed by
		/// the wood_fence at (...) 0.12m, 64 degrees down", or "" in a dungeon or with no terrain there</returns>
		private string GroundNote()
		{
			if (ZoneSystem.instance == null || humanoid.InInterior() || !ZoneSystem.instance.GetGroundHeight(transform.position, out float ground))
			{
				return("");
			}
			float above = transform.position.y - ground;
			string note = "; its feet " + Mathf.Abs(above).ToString("F2") + "m " + ((above < 0f) ? "below" : "above") + " the terrain at " + ground.ToString("F2");
			if (!IsBelowGround(above))
			{
				return(note);
			}
			string standsOn = null;
			if (humanoid.IsOnGround())
			{
				// The game keeps no collider for a creature stood on
				Collider under = humanoid.m_lastGroundCollider;
				standsOn = "back of a creature or something gone";
				if (under != null)
				{
					standsOn = ((under.GetComponentInParent<Heightmap>() != null) ? "terrain" : ColliderName(under));
				}
			}
			string place = BelowGroundPlace(standsOn, Village.Roofed(transform.position));
			TestLog.Count("Held up below the ground", place);
			return(note + ", " + place + ", pushed by " + PushedNote());
		}

		/// <summary>
		/// Checks whether a viking's feet are far enough below the terrain to count as below the ground
		/// </summary>
		/// <param name="above">How far its feet are above the terrain, in meters, negative below it</param>
		/// <returns>True when they are</returns>
		internal static bool IsBelowGround(float above)
		{
			return(above < -BelowGroundLeast);
		}

		/// <summary>
		/// Puts where a held-up viking below the ground stands into words for the log and its count
		/// </summary>
		/// <param name="standsOn">What it stands on, or null when it's off the ground</param>
		/// <param name="roofed">Whether something is overhead, like a roof (see Village.Roofed)</param>
		/// <returns>The words, like "on the stone_floor_2x2, something overhead"</returns>
		internal static string BelowGroundPlace(string standsOn, bool roofed)
		{
			return(((standsOn != null) ? "on the " + standsOn : "off the ground") + ", " + (roofed ? "something overhead" : "open to the sky"));
		}

		/// <summary>
		/// Names what overlaps a held-up viking's body, for the log - the terrain, building pieces, rocks and creatures it
		/// can't pass through, up to TouchNamed of them - with how far and which way each pushes it to come clear, so a
		/// fence leaning on it shows as pushing it down
		/// </summary>
		/// <returns>The words, like "the wood_fence at (...) 0.12m, 64 degrees down", or "nothing"</returns>
		private string PushedNote()
		{
			CapsuleCollider body = humanoid.m_collider;
			if (body == null)
			{
				return("nothing it can tell, with no body");
			}
			Vector3 center = body.transform.TransformPoint(body.center);
			Vector3 up = body.transform.up * Mathf.Max(body.height / 2f - body.radius, 0f);
			int count = Physics.OverlapCapsuleNonAlloc(center - up, center + up, body.radius, touchHits, BlockMask() | LayerMask.GetMask("terrain"), QueryTriggerInteraction.Ignore);
			List<string> names = new List<string>();
			for (int i = 0; i < count && names.Count < TouchNamed; i++)
			{
				Collider collider = touchHits[i];
				if (collider == null || collider.transform.IsChildOf(transform) || Physics.GetIgnoreCollision(body, collider) || Physics.GetIgnoreLayerCollision(body.gameObject.layer, collider.gameObject.layer))
				{
					continue;
				}
				Character character = collider.GetComponentInParent<Character>();
				string name = "the terrain";
				if (character != null)
				{
					name = TestLog.Name(character, "F1");
				}
				else if (collider.GetComponentInParent<Heightmap>() == null)
				{
					name = "the " + ColliderName(collider) + " at " + Coords.Of(collider.ClosestPointOnBounds(center), "F1");
				}
				bool pushed = Physics.ComputePenetration(body, body.transform.position, body.transform.rotation, collider, collider.transform.position, collider.transform.rotation, out Vector3 way, out float depth);
				names.Add(name + (pushed ? " " + depth.ToString("F2") + "m, " + PushWay(way) : " with no way to tell which way"));
			}
			return((names.Count > 0) ? string.Join(", ", names) : "nothing");
		}

		/// <summary>
		/// Puts the way something pushes a viking's body into words for the log, by how far up or down it slopes
		/// </summary>
		/// <param name="way">The way, of length 1</param>
		/// <returns>The words, like "64 degrees down", or "level"</returns>
		internal static string PushWay(Vector3 way)
		{
			int degrees = Mathf.RoundToInt(Mathf.Asin(Mathf.Clamp(way.y, -1f, 1f)) * Mathf.Rad2Deg);
			if (degrees == 0)
			{
				return("level");
			}
			return(Mathf.Abs(degrees) + " degrees " + ((degrees > 0) ? "up" : "down"));
		}

		/// <summary>
		/// Finds the top of what a viking ran into, for the log - the highest point straight down from above it where a
		/// line meets one of the colliders of the building piece it's part of, or the collider alone when it's part of
		/// none - so a roof over a doorway, or anything else above it, isn't taken for its top
		/// </summary>
		/// <param name="thing">The collider it ran into</param>
		/// <param name="probe">The point above it the line starts from</param>
		/// <param name="reach">How far down the line runs, in meters</param>
		/// <param name="top">Given the height of the top, or the probe's when none is found</param>
		/// <returns>True when the line meets it</returns>
		private static bool PieceTop(Collider thing, Vector3 probe, float reach, out float top)
		{
			top = probe.y;
			WearNTear piece = thing.GetComponentInParent<WearNTear>();
			Collider[] colliders = ((piece != null) ? piece.GetComponentsInChildren<Collider>() : new Collider[] { thing });
			Ray down = new Ray(probe, Vector3.down);
			bool found = false;
			foreach (Collider collider in colliders)
			{
				if (collider == null || !collider.enabled || collider.isTrigger)
				{
					continue;
				}
				if (collider.Raycast(down, out RaycastHit hit, reach) && (!found || hit.point.y > top))
				{
					top = hit.point.y;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// The height above a viking's feet its knees and its body are looked across at for what holds it up, in meters
		/// (see InFrontNote) - the knees as TryHop looks for what it jumps
		/// </summary>
		private const float KneeProbeHeight = 0.4f;
		private const float BodyProbeHeight = 1.2f;

		/// <summary>
		/// The layers looked across for what holds a viking up - what it jumps at, and creatures - and the hits found
		/// </summary>
		private static int blockMask;
		private static readonly RaycastHit[] blockHits = new RaycastHit[16];

		/// <summary>
		/// Gives the layers looked across for what holds a viking up, working them out the first time
		/// </summary>
		/// <returns>The layers' mask</returns>
		private static int BlockMask()
		{
			if (blockMask == 0)
			{
				blockMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle", "character", "character_net", "character_noenv");
			}
			return(blockMask);
		}

		/// <summary>
		/// How far past a viking's body something can stand and still count as touching it, in meters, how many of those
		/// are named (see TouchingNote), and the colliders found
		/// </summary>
		private const float TouchSlack = 0.1f;
		private const int TouchNamed = 6;
		private static readonly Collider[] touchHits = new Collider[16];

		/// <summary>
		/// Describes for the log what stands in front of a held-up viking the way its walk goes next - toward the point
		/// it walks straight at through or up to a doorway (see StraightWaypoint), its path's next corner, or toward
		/// where it's going when it has none - at its knees and at its body, a creature included, what's touching it (see
		/// TouchingNote), and the door beside it, when there's one (see VikingDoors.BesideNote) - with whether the straight
		/// way there leaves the navmesh (see PathCorners.WayNote), as it does across a table's corner
		/// </summary>
		/// <param name="toward">Where it's going</param>
		/// <returns>The words, like " - in front of it toward (...), its way there on the navmesh: at its knees nothing
		/// within 1.5m, at its body Orvar at (...), 0.6m off, touching the stone_floor_2x2 at (...) underfoot; beside the
		/// door at (...), open toward side 1"</returns>
		private string InFrontNote(Vector3 toward)
		{
			Vector3 next = toward;
			if (StraightWaypoint(out Vector3 straight))
			{
				next = straight;
			}
			else if (ai != null && ai.m_path != null && ai.m_path.Count > 0)
			{
				next = ai.m_path[0];
			}
			Vector3 way = next - transform.position;
			way.y = 0f;
			if (way.sqrMagnitude < 0.01f)
			{
				way = transform.forward;
				way.y = 0f;
			}
			if (way.sqrMagnitude < 0.0001f)
			{
				return(VikingDoors.BesideNote(humanoid));
			}
			way.Normalize();
			return(" - in front of it toward " + Coords.Of(next, "F1") + PathCorners.WayNote(ai, transform.position, next) + ": at its knees " + FirstInFront(KneeProbeHeight, way) + ", at its body " + FirstInFront(BodyProbeHeight, way) + ", touching " + TouchingNote() + VikingDoors.BesideNote(humanoid));
		}

		/// <summary>
		/// Names what's touching a held-up viking's body, for the log - building pieces, rocks and creatures within
		/// TouchSlack of its capsule, not the viking itself, up to TouchNamed of them, with what lies at its feet marked as
		/// underfoot - so what holds it up shows even when nothing stands straight in front of it
		/// </summary>
		/// <returns>The words, like "the wood_stair at (...), the stone_floor_2x2 at (...) underfoot", or "nothing"</returns>
		private string TouchingNote()
		{
			int count = FindTouching(out Vector3 center);
			if (count < 0)
			{
				return("nothing it can tell, with no body");
			}
			List<string> names = new List<string>();
			for (int i = 0; i < count && names.Count < TouchNamed; i++)
			{
				Collider collider = touchHits[i];
				if (collider == null || collider.transform.IsChildOf(transform))
				{
					continue;
				}
				Vector3 nearest = collider.ClosestPointOnBounds(center);
				Character character = collider.GetComponentInParent<Character>();
				string name = ((character != null) ? TestLog.Name(character, "F1") : "the " + ColliderName(collider) + " at " + Coords.Of(nearest, "F1"));
				names.Add(name + ((nearest.y <= transform.position.y + TouchSlack) ? " underfoot" : ""));
			}
			return((names.Count > 0) ? string.Join(", ", names) : "nothing");
		}

		/// <summary>
		/// Finds the colliders within TouchSlack of the viking's capsule, its own among them, into touchHits
		/// </summary>
		/// <param name="center">Set to the capsule's middle</param>
		/// <returns>How many, or -1 when it has no body</returns>
		private int FindTouching(out Vector3 center)
		{
			center = transform.position;
			CapsuleCollider body = humanoid.m_collider;
			if (body == null)
			{
				return(-1);
			}
			center = body.transform.TransformPoint(body.center);
			Vector3 up = body.transform.up * Mathf.Max(body.height / 2f - body.radius, 0f);
			return(Physics.OverlapCapsuleNonAlloc(center - up, center + up, body.radius + TouchSlack, touchHits, BlockMask(), QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Names the nearest thing in front of the viking at a height above its feet, within HopReach - a building
		/// piece, a rock or a creature, not the viking itself
		/// </summary>
		/// <param name="height">How far above its feet to look, in meters</param>
		/// <param name="way">The way to look, level and of length 1</param>
		/// <returns>The words, like "the wood_gate at (...), 0.4m off", or that there's nothing within HopReach</returns>
		private string FirstInFront(float height, Vector3 way)
		{
			return(FirstAlong(height, way, HopReach));
		}

		/// <summary>
		/// Names the nearest thing along a way from the viking at a height above its feet, within a reach - a building
		/// piece, a rock or a creature, not the viking itself
		/// </summary>
		/// <param name="height">How far above its feet to look, in meters</param>
		/// <param name="way">The way to look, level and of length 1</param>
		/// <param name="reach">How far to look, in meters</param>
		/// <returns>The words, like "the wood_gate at (...), 0.4m off", or that there's nothing within the reach</returns>
		private string FirstAlong(float height, Vector3 way, float reach)
		{
			int count = Physics.RaycastNonAlloc(transform.position + Vector3.up * height, way, blockHits, reach, BlockMask(), QueryTriggerInteraction.Ignore);
			int nearest = -1;
			for (int i = 0; i < count; i++)
			{
				if (!blockHits[i].collider.transform.IsChildOf(transform) && (nearest < 0 || blockHits[i].distance < blockHits[nearest].distance))
				{
					nearest = i;
				}
			}
			if (nearest < 0)
			{
				return("nothing within " + reach.ToString("F1") + "m");
			}
			RaycastHit hit = blockHits[nearest];
			Character character = hit.collider.GetComponentInParent<Character>();
			string name = ((character != null) ? TestLog.Name(character, "F1") : "the " + ColliderName(hit.collider) + " at " + Coords.Of(hit.point, "F1"));
			return(name + ", " + hit.distance.ToString("F1") + "m off");
		}

		/// <summary>
		/// Names what a collider belongs to, for the log - its building piece's prefab, or its own
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <returns>The name</returns>
		private static string ColliderName(Collider collider)
		{
			WearNTear piece = collider.GetComponentInParent<WearNTear>();
			return(Utils.GetPrefabName((piece != null) ? piece.gameObject : collider.gameObject));
		}

		/// <summary>
		/// Checks whether something stands in a viking's way at the height it can jump, within reach of a jump
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="direction">The way it would jump, level</param>
		/// <returns>True when something does</returns>
		private static bool TooHigh(Vector3 feet, Vector3 direction)
		{
			return(Physics.Raycast(feet + Vector3.up * HopHeight, direction, HopReach + 0.5f, hopMask, QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Starts the viking's jump over something low right in front of it on its way to a spot, like a fence, when
		/// there's no way around it, a whole path that only runs through the fence against its knees counting as none
		/// (see FindPathThroughFence) - backing up and running at it, then jumping with its own jump
		/// (see UpdateHop) - or climbs out of a pen it can't jump out of (see ClimbOutOfPen). One walking through a doorway steps up onto a sill
		/// there instead of jumping it (see StepOntoSill). One shut in a pen open to the sky that can't
		/// jump the way it's going looks around it for the lowest side that leads out, at most every
		/// PenWayOutInterval seconds, or PenWayOutRetry from about where it found none (see FindPenWayOut and
		/// PenWayOutDue), jumping that instead, or climbing it at once when it's too high
		/// to jump and no more than PenClimbHeight above its feet. It never jumps where the ground it could come down on
		/// past the fence lies more than HopDropMax below its feet (see LowestLanding and HopDropSafe)
		/// </summary>
		/// <param name="toward">Where it's going</param>
		/// <param name="fighting">True when it's going over a pen's fence to an enemy, which it jumps into the pen for,
		/// knowing there's no way around</param>
		/// <returns>True when it started</returns>
		private bool TryHop(Vector3 toward, bool fighting)
		{
			hopRefusedFeet = transform.position;
			hopRefusedThing = null;
			// A whole path that only runs through the fence against its knees is no way around it
			Vector3 jumpToward = toward;
			string pathNote = "finding no path there";
			bool startsPast = false;
			string pathFence = null;
			if (!fighting && Pathfinding.instance != null && Pathfinding.instance.HavePath(transform.position, toward, ai.m_pathAgentType))
			{
				if (!FindPathThroughFence(out Vector3 corner, out Collider fence, out Vector3 fenceAt, out startsPast))
				{
					hopRefused = HopRefusedPath;
					return(false);
				}
				jumpToward = corner;
				pathFence = ColliderName(fence);
				pathNote = "its whole path there running through the " + pathFence + " at " + Coords.Of(fenceAt, "F1") + ", its next corner at " + Coords.Of(corner, "F1") + " just past it";
			}
			Vector3 direction = jumpToward - transform.position;
			direction.y = 0f;
			if (direction.sqrMagnitude < 0.01f)
			{
				hopRefused = HopRefusedThere;
				return(false);
			}
			if (!humanoid.IsOnGround())
			{
				hopRefused = HopRefusedAir;
				return(false);
			}
			direction.Normalize();
			EnsureHopMask();
			Vector3 feet = transform.position;
			// Only a building piece like a fence is jumped - a rock is walked around, never climbed onto
			bool kneeHit = Physics.Raycast(feet + Vector3.up * 0.4f, direction, out RaycastHit obstacle, HopReach, hopMask, QueryTriggerInteraction.Ignore);
			bool jumps = (kneeHit && Hoppable(obstacle.collider));
			bool high = (jumps && TooHigh(feet, direction));
			// One shut in a pen open to the sky that can't jump the way it's going goes over the lowest side around it
			// that leads out, climbing it when even that is too high to jump but low enough to climb
			if (!fighting && (!jumps || high) && PenWayOutDue(Time.time, nextPenWayOut, feet, penWayOutMissed))
			{
				nextPenWayOut = Time.time + PenWayOutInterval;
				RaycastHit section = new RaycastHit();
				Vector3 outward = Vector3.zero;
				Vector3 outside = feet;
				bool found = (NoWayOut(feet) && !Village.Roofed(feet) && FindPenWayOut(feet, out section, out outward, out outside));
				penWayOutMissed = (found ? Vector3.positiveInfinity : feet);
				if (!found)
				{
					nextPenWayOut = Time.time + PenWayOutRetry;
				}
				else
				{
					obstacle = section;
					direction = outward;
					// The side it goes over instead isn't the fence its path runs through
					pathFence = null;
					kneeHit = true;
					jumps = true;
					high = TooHigh(feet, direction);
					float over = PostsTop(obstacle.point, direction, feet.y + PenClimbHeight + 1f, PenClimbHeight + 1f, feet.y + PenClimbHeight + 1f) - feet.y;
					if (high && over <= PenClimbHeight)
					{
						hopRefused = null;
						ClimbOver(outside, obstacle, "its top " + over.ToString("F2") + "m above its feet", "too high to jump");
						return(true);
					}
				}
			}
			hopRefusedDirection = direction;
			if (kneeHit)
			{
				hopRefusedThing = obstacle.collider;
				hopRefusedPoint = obstacle.point;
			}
			if (!jumps)
			{
				hopRefused = HopRefusedKnees;
				return(false);
			}
			if (high)
			{
				hopRefused = HopRefusedHigh;
				return(false);
			}
			Vector3 landing = feet + direction * LandingDistance(startsPast, Utils.DistanceXZ(feet, jumpToward));
			landing.y = ZoneSystem.instance.GetSolidHeight(landing);
			// It never jumps down a drop, like a wall walkway's parapet with the moat or a slope far below it
			float lowest = LowestLanding(obstacle.point, direction, feet, out string lowestGround);
			if (!HopDropSafe(feet.y, lowest))
			{
				hopRefused = HopRefusedDrop;
				hopRefusedDrop = feet.y - lowest;
				return(false);
			}
			// It jumps out of a pen it's shut in, but only into one for an enemy or its job - and for its job only into the
			// field or pen it's going to, not one that stands in the way of somewhere past it. A landing in a pen or field
			// as the farm was laid out counts as in one from a narrow gap beside it that looks fenced in too
			if (!fighting && ((!Village.FencedIn(feet) && Village.FencedIn(landing)) || (!Village.InFarmPlot(feet) && Village.InFarmPlot(landing))))
			{
				if (!GoesIntoPens())
				{
					hopRefused = HopRefusedPen;
					return(false);
				}
				if (!SameFencedArea(landing, toward))
				{
					hopRefused = HopRefusedOtherPen;
					return(false);
				}
			}
			hopRefused = null;
			if (ClimbOutOfPen(feet, landing, obstacle))
			{
				return(true);
			}
			// How high the fence's top stands, found from above just inside its face
			Vector3 probe = obstacle.point + direction * 0.1f;
			probe.y = feet.y + HopHeight + 0.5f;
			float top = HopHeight;
			if (Physics.Raycast(probe, Vector3.down, out RaycastHit topHit, HopHeight + 0.5f, hopMask, QueryTriggerInteraction.Ignore))
			{
				top = Mathf.Clamp(topHit.point.y - feet.y, 0.4f, HopHeight);
			}
			// A doorway's opening stands barely taller than a viking over its sill, leaving no room for a jump's arc, so
			// one walking through it steps up onto the sill instead
			if (VikingDoors.IsCrossing(humanoid))
			{
				return(StepOntoSill(feet, obstacle, direction, top));
			}
			StartJump(feet, direction, obstacle.point, top, Utils.GetPrefabName(obstacle.collider.GetComponentInParent<WearNTear>().gameObject), FenceJumps);
			hopPostsTop = PostsTop(obstacle.point, direction, feet.y + HopHeight + 1f, HopHeight + 1f, hopFenceTop);
			if (pathFence != null)
			{
				TestLog.Count("Fence jumps on a path through the fence", pathFence);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") starts a jump toward " + Coords.Of(toward, "F1") + " - " + pathNote);
				}
			}
			if (Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Hop: " + TestLog.Label(humanoid) + " at " + Coords.Of(feet, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") takes a run-up to jump " + hopPiece + ", " + top.ToString("F2") + "m high at " + Coords.Of(obstacle.point, "F1") + ", toward " + Coords.Of(toward, "F1") + ", " + pathNote + ", the lowest ground past it " + (feet.y - lowest).ToString("F2") + "m below its feet, on the " + lowestGround);
			}
			return(true);
		}

		/// <summary>
		/// How far past a doorway's sill the viking stepping up onto it is put down, how far around that its spot on the
		/// navmesh can be, and how far above or below the sill's top the spot can stand, in meters - far enough in for its
		/// body to clear the door's frame, which stands out a little either side of the wall
		/// </summary>
		private const float SillStepIn = 0.8f;
		private const float SillStepRange = 0.5f;
		private const float SillHeightSlack = 0.3f;

		/// <summary>
		/// Steps the viking up onto a sill too high to step up in a doorway it's walking through (see TryHop) - putting it
		/// down on the floor just past the sill, facing on through the doorway, the way it climbs over a pen's fence (see
		/// ClimbOver) - and writes it to the log, counting it with the jumps. It doesn't when there's no floor on the navmesh
		/// there at the sill's top, noting why for the log (see LogHopRefused)
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="obstacle">Where its knees met the sill's face</param>
		/// <param name="direction">The way through the doorway, level and of length 1</param>
		/// <param name="top">How high the sill's top stands above its feet, in meters</param>
		/// <returns>True when it stepped up</returns>
		private bool StepOntoSill(Vector3 feet, RaycastHit obstacle, Vector3 direction, float top)
		{
			Vector3 spot = obstacle.point + direction * SillStepIn;
			spot.y = feet.y + top;
			if (!NavmeshPoints.FindValidPoint(out Vector3 inside, spot, SillStepRange, Pathfinding.AgentType.Humanoid) || !SillSpot(feet, obstacle.point, direction, top, inside))
			{
				hopRefused = HopRefusedSill;
				return(false);
			}
			Vector3 onto = inside + Vector3.up * 0.1f;
			Place(onto);
			transform.rotation = Quaternion.LookRotation(direction);
			humanoid.m_body.rotation = transform.rotation;
			ai.StopMoving();
			string piece = ColliderName(obstacle.collider);
			TestLog.Count("Fence jumps", "stepped up onto a doorway's sill");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") steps up onto the " + piece + ", " + top.ToString("F2") + "m high at " + Coords.Of(obstacle.point, "F1") + ", in the doorway it's walking through, from " + Coords.Of(feet, "F1") + " to " + Coords.Of(onto, "F1"));
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a spot on the navmesh found for a viking stepping up onto a doorway's sill (see StepOntoSill) is
		/// up on the sill - past its face the way through the doorway, within SillHeightSlack of its top, and no farther
		/// from the viking, seen from above, than a jump over it would land (HopReach and HopLanding)
		/// </summary>
		/// <param name="feet">Where the viking stands</param>
		/// <param name="face">Where its knees met the sill's face</param>
		/// <param name="direction">The way through the doorway, level and of length 1</param>
		/// <param name="top">How high the sill's top stands above its feet, in meters</param>
		/// <param name="spot">The spot found</param>
		/// <returns>True when it is</returns>
		internal static bool SillSpot(Vector3 feet, Vector3 face, Vector3 direction, float top, Vector3 spot)
		{
			Vector3 past = spot - face;
			past.y = 0f;
			if (Vector3.Dot(past, direction) <= 0f)
			{
				return(false);
			}
			if (Mathf.Abs(spot.y - (feet.y + top)) > SillHeightSlack)
			{
				return(false);
			}
			Vector3 away = spot - feet;
			away.y = 0f;
			return(away.magnitude <= HopReach + HopLanding);
		}

		/// <summary>
		/// How far past a field's or pen's fence what a viking heads for can stand and still count as in it, like a
		/// piece of the fence itself or an animal pressed against it, in meters
		/// </summary>
		private const float FencedAreaSlack = 1f;

		/// <summary>
		/// Checks whether the field or pen a jump would land in is the one the viking is going to - the village's field
		/// or pen, or the city's field, the landing stands in holding the target too, within FencedAreaSlack of its
		/// fence. A landing in a fenced place that's none of the village's fields or pens, like a player's pen, counts as
		/// where it's going when the target is fenced in too
		/// </summary>
		/// <param name="landing">Where the jump would land, on the ground</param>
		/// <param name="target">Where the viking is going</param>
		/// <returns>True when it's going into the field or pen it would land in</returns>
		private bool SameFencedArea(Vector3 landing, Vector3 target)
		{
			if (village == null)
			{
				return(Village.FencedIn(target));
			}
			foreach (FarmPlots.Plot plot in LookAtFields(village).Plots)
			{
				Vector2 half = FarmPlots.FenceHalf(plot.Beds.Count);
				if (InFencedArea(plot.Center, plot.Yaw, half, landing, 0f))
				{
					return(InFencedArea(plot.Center, plot.Yaw, half, target, FencedAreaSlack));
				}
			}
			foreach (FarmPens.Pen pen in village.Pens)
			{
				Vector2 half = FarmPens.Half(pen.Animal);
				if (InFencedArea(pen.Center, pen.Yaw, half, landing, 0f))
				{
					return(InFencedArea(pen.Center, pen.Yaw, half, target, FencedAreaSlack));
				}
			}
			foreach (CityFarms.FieldRecord field in CityFields.Fields(village))
			{
				Vector2 half = CityFields.FenceHalf(field);
				if (InFencedArea(field.Center, field.Yaw, half, landing, 0f))
				{
					return(InFencedArea(field.Center, field.Yaw, half, target, FencedAreaSlack));
				}
			}
			return(Village.FencedIn(target));
		}

		/// <summary>
		/// Checks whether a point stands inside a field's or pen's fence, seen from above - within its half size across
		/// and along it, as it's turned, plus some slack
		/// </summary>
		/// <param name="center">The field's or pen's middle</param>
		/// <param name="yaw">Which way it's turned, in degrees about the vertical</param>
		/// <param name="half">Half its size inside the fence, across and along it, in meters</param>
		/// <param name="point">The point</param>
		/// <param name="slack">How far past the fence the point can be and still count, in meters</param>
		/// <returns>True when it's inside</returns>
		internal static bool InFencedArea(Vector3 center, float yaw, Vector2 half, Vector3 point, float slack)
		{
			Vector3 local = FarmPlots.Turn(point - center, -yaw);
			return(Mathf.Abs(local.x) <= half.x + slack && Mathf.Abs(local.z) <= half.y + slack);
		}

		/// <summary>
		/// Carries on the viking's jump over a fence (see TryHop) - backing up to RunUpDistance from it, still facing it,
		/// running at it, jumping once it faces it (see FacesToJump) and is as far from it as it needs to be to clear it
		/// (see JumpDistance), and keeping on over it until it lands past it or stays down short of it (see HopSettled) -
		/// giving up on a step that takes too long. It backs up and runs along the line through where it found the fence
		/// (see LineWay), so it jumps where it meant to. A jump aimed at a spot (see StartAimedJump) takes off from where
		/// it stands (see TakeOffAimed) and isn't moved in the air
		/// </summary>
		/// <returns>True while it's jumping, so the AI's own update is skipped</returns>
		private bool UpdateHop()
		{
			if (hopPhase == HopPhase.None)
			{
				return(false);
			}
			if (Time.time >= hopPhaseUntil && hopPhase != HopPhase.BackUp)
			{
				LogHopEnd((hopPhase == HopPhase.Air) ? ", still off the ground after " + HopAirTime.ToString("F1") + "s" : null);
				hopPhase = HopPhase.None;
				EndAimedJump();
				return(false);
			}
			if (hopPhase == HopPhase.BackUp)
			{
				mover = "backing up to jump a fence";
				// It stops backing up once it's far enough back, or has slid down from where it started
				if (Ahead() >= RunUpDistance || Time.time >= hopPhaseUntil || !RunUpLevel(hopFrom, transform.position.y))
				{
					hopPhase = HopPhase.RunUp;
					hopPhaseUntil = Time.time + RunUpTime;
				}
				else
				{
					// It steps back facing the fence, the way a player does - turning around to walk back and again to run
					// would carry it off to the side on each turn
					humanoid.SetLookDir(hopDirection);
					humanoid.SetMoveDir(LineWay(transform.position, hopPoint, hopDirection, -hopDirection));
					humanoid.SetRun(false);
				}
				return(true);
			}
			if (hopPhase == HopPhase.RunUp && hopAimed)
			{
				mover = "running at a fence";
				humanoid.SetMoveDir(Vector3.zero);
				if (humanoid.IsOnGround())
				{
					TakeOffAimed();
				}
				return(true);
			}
			if (hopPhase == HopPhase.RunUp)
			{
				mover = "running at a fence";
				ai.MoveTowards(LineWay(transform.position, hopPoint, hopDirection, hopDirection), true);
				if (humanoid.IsOnGround() && FacesToJump(transform.forward, hopDirection) && Ahead() <= JumpDistance())
				{
					// A creature's jump carries it the way it faces and keeps the way it was moving, so it's turned to the
					// fence first, and what it was moving to the side or away from the fence is dropped
					transform.rotation = Quaternion.LookRotation(hopDirection);
					humanoid.m_body.rotation = transform.rotation;
					humanoid.m_body.linearVelocity = JumpVelocity(humanoid.m_body.linearVelocity, hopDirection);
					hopTakeoff = transform.position;
					hopTakeoffAhead = Ahead();
					hopPeak = hopTakeoff.y;
					humanoid.Jump(true);
					WatchForThrow();
					hopPhase = HopPhase.Air;
					hopPhaseUntil = Time.time + HopAirTime;
				}
				return(true);
			}
			mover = "jumping a fence";
			// An aimed jump is left to carry on as it took off, since moving in the air would push it on to a run
			if (hopAimed)
			{
				humanoid.SetMoveDir(Vector3.zero);
			}
			else
			{
				ai.MoveTowards(hopDirection, true);
			}
			if (transform.position.y > hopPeak)
			{
				hopPeak = transform.position.y;
				hopPeakVelocity = humanoid.m_body.linearVelocity;
			}
			bool onGround = humanoid.IsOnGround();
			CheckThrown(onGround);
			if (!onGround)
			{
				hopLeftGround = true;
				hopGroundSince = -1f;
				return(true);
			}
			if (!hopLeftGround)
			{
				return(true);
			}
			// Touching down short of the fence, it keeps on over it for HopSettleTime, since a post's top brushed in
			// the air counts as ground for a moment
			if (hopGroundSince < 0f)
			{
				hopGroundSince = Time.time;
				hopPhaseUntil = Mathf.Max(hopPhaseUntil, Time.time + HopSettleTime + 0.1f);
			}
			Vector3 offset = transform.position - hopPoint;
			offset.y = 0f;
			if (HopSettled(onGround, Time.time - hopGroundSince, Vector3.Dot(offset, hopDirection)))
			{
				LogHopEnd(null);
				hopPhase = HopPhase.None;
				EndAimedJump();
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a viking's jump over a fence is over - on the ground, either HopOverPast past the fence's face
		/// or having stayed on the ground for HopSettleTime
		/// </summary>
		/// <param name="onGround">Whether it's on the ground</param>
		/// <param name="groundFor">How long it has been on the ground since it last left it, in seconds</param>
		/// <param name="past">How far past the fence's face it is the way it jumped, in meters, less than 0 short of it</param>
		/// <returns>True when it's over</returns>
		internal static bool HopSettled(bool onGround, float groundFor, float past)
		{
			return(onGround && (past >= HopOverPast || groundFor >= HopSettleTime));
		}

		/// <summary>
		/// Writes to the log, in test or debug mode, how the viking's jump over a fence ended - where it landed, whether
		/// that's past the fence, around it, on top of it or back where it jumped from (see HopResult), or for an aimed jump
		/// whether it came down where it aimed (see AimedOutcomeName), how high its feet got against the fence's top, how
		/// much higher the fence stands anywhere across its width, like at a post (see PostsTop), how far in front of the
		/// fence it left the ground, and for an aimed jump how it took off (see TakeOffNote) - or that its run-up ran out
		/// before it jumped, counting each outcome
		/// </summary>
		/// <param name="note">What to add about how the jump ended, like still being in the air, or null</param>
		private void LogHopEnd(string note)
		{
			if (hopPhase == HopPhase.RunUp)
			{
				TestLog.Count(hopCount, "never jumped");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " ran at the " + hopPiece + " at " + Coords.Of(hopPoint, "F1") + " for " + RunUpTime.ToString("F0") + "s without jumping, " + Ahead().ToString("F2") + "m in front of it");
				}
				return;
			}
			if (hopPhase != HopPhase.Air)
			{
				return;
			}
			string how = (hopAimed ? AimedOutcomeName(hopLeftGround, hopLanding, transform.position) : HopOutcomeName(HopResult(hopPoint, hopDirection, transform.position, hopFenceTop, hopPeak)));
			// EndAimedJump counts whether an aimed jump landed, and a ledge jump only once it has left the ground
			if (!hopAimed || (hopLink == null && !hopLeftGround))
			{
				TestLog.Count(hopCount, how);
			}
			if (TestLog.On || Player.m_debugMode)
			{
				float clearance = hopPeak - hopFenceTop;
				float posts = hopPostsTop - hopFenceTop;
				string across = ((posts > 0.05f) ? ", posts up to " + posts.ToString("F2") + "m above that across its width" : ", nothing higher across its width");
				Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " jumped the " + hopPiece + " at " + Coords.Of(hopPoint, "F1") + " and " + how + " - its feet rose " + (hopPeak - hopTakeoff.y).ToString("F2") + "m from " + Coords.Of(hopTakeoff, "F1") + ", " + Mathf.Abs(clearance).ToString("F2") + "m " + ((clearance >= 0f) ? "over" : "short of") + " the fence's top at " + hopFenceTop.ToString("F2") + across + ", leaving the ground " + hopTakeoffAhead.ToString("F2") + "m in front of it" + note + TakeOffNote());
			}
		}

		/// <summary>
		/// Works out where a jump over a fence left the viking - past the fence once it's at least HopOverPast beyond the
		/// fence's face the way it jumped with its feet having risen to no more than HopOnTopDrop below the fence's top,
		/// or around it when they never got that high, on top of it short of the face's HopOverPast with its feet no
		/// more than HopOnTopDrop below the top, and otherwise back on the side it jumped from
		/// </summary>
		/// <param name="face">Where it found the fence's face, before jumping</param>
		/// <param name="direction">The way it jumped, level</param>
		/// <param name="landed">Where its feet are once it's down</param>
		/// <param name="top">How high the fence's top stands</param>
		/// <param name="peak">The highest its feet got on the way</param>
		/// <returns>Where it ended up</returns>
		internal static HopOutcome HopResult(Vector3 face, Vector3 direction, Vector3 landed, float top, float peak)
		{
			Vector3 offset = landed - face;
			offset.y = 0f;
			float past = Vector3.Dot(offset, direction);
			if (past >= HopOverPast)
			{
				return((peak >= top - HopOnTopDrop) ? HopOutcome.Over : HopOutcome.Around);
			}
			if (landed.y >= top - HopOnTopDrop)
			{
				return(HopOutcome.OnTop);
			}
			return(HopOutcome.FellBack);
		}

		/// <summary>
		/// Names how a jump over a fence ended, for the log
		/// </summary>
		/// <param name="outcome">How it ended</param>
		/// <returns>The words for it</returns>
		internal static string HopOutcomeName(HopOutcome outcome)
		{
			if (outcome == HopOutcome.Over)
			{
				return("got over");
			}
			else if (outcome == HopOutcome.OnTop)
			{
				return("ended up on top of it");
			}
			else if (outcome == HopOutcome.Around)
			{
				return("went around it");
			}
			return("fell back");
		}

		/// <summary>
		/// Names how a jump aimed at a spot ended, for the log - by whether it came down there (see JumpLinks.LandedAt),
		/// however high or low the spot lies against where it took off
		/// </summary>
		/// <param name="leftGround">Whether the viking left the ground</param>
		/// <param name="landing">The spot it aimed at</param>
		/// <param name="feet">Where its feet are once it's down</param>
		/// <returns>The words for it</returns>
		internal static string AimedOutcomeName(bool leftGround, Vector3 landing, Vector3 feet)
		{
			if (!leftGround)
			{
				return("never left the ground");
			}
			return(JumpLinks.LandedAt(landing, feet) ? "landed" : "missed");
		}

		/// <summary>
		/// Checks whether the viking is backing up, running at or jumping a fence (see UpdateHop), when it runs whatever
		/// else it's doing
		/// </summary>
		/// <returns>True when it is</returns>
		public bool Hopping()
		{
			return(hopPhase != HopPhase.None);
		}

		/// <summary>
		/// Works out how far in front of the viking the face of the fence it's jumping is, from the front of its body
		/// </summary>
		/// <returns>The distance, in meters, less than 0 once it's past</returns>
		private float Ahead()
		{
			Vector3 offset = hopPoint - transform.position;
			offset.y = 0f;
			return(Vector3.Dot(offset, hopDirection) - BodyRadius());
		}

		/// <summary>
		/// Works out how far the viking's body reaches out from its middle, from its own collider (see CapsuleRadius) -
		/// or from the game's GetRadius when it has none, which for anything but a player scales the collider's radius
		/// by the length of its scale, about 1.7 times too wide for a viking's own body
		/// </summary>
		/// <returns>The radius, in meters</returns>
		private float BodyRadius()
		{
			CapsuleCollider body = humanoid.m_collider;
			if (body == null)
			{
				return(humanoid.GetRadius());
			}
			return(CapsuleRadius(body.radius, body.transform.lossyScale));
		}

		/// <summary>
		/// Works out how far a capsule standing upright reaches out from its middle, seen from above - its radius scaled
		/// by the wider of its scale across, as the physics engine scales it
		/// </summary>
		/// <param name="radius">The capsule's radius</param>
		/// <param name="scale">Its scale in the world</param>
		/// <returns>The radius, in meters</returns>
		internal static float CapsuleRadius(float radius, Vector3 scale)
		{
			return(radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)));
		}

		/// <summary>
		/// How far a viking jumping a fence can face away from the way it jumps and still take off, in degrees, and how
		/// hard it's steered back onto the line it jumps along for each meter it's off to the side of it (see LineWay)
		/// </summary>
		private const float HopFacingAngle = 15f;
		private const float HopLineSteer = 2f;

		/// <summary>
		/// Works out the way a viking backing up for a jump over a fence, or running at it, moves - along the line it jumps
		/// along, through where it found the fence, bent back toward that line the farther it's off to one side of it, by
		/// HopLineSteer for each meter up to 45 degrees
		/// </summary>
		/// <param name="position">Where it is</param>
		/// <param name="point">Where it found the fence</param>
		/// <param name="direction">The way it jumps, level and of length 1</param>
		/// <param name="way">The way it's going along the line - the way it jumps, or the other way to back up</param>
		/// <returns>The way to move, level and of length 1</returns>
		internal static Vector3 LineWay(Vector3 position, Vector3 point, Vector3 direction, Vector3 way)
		{
			Vector3 side = Vector3.Cross(Vector3.up, direction);
			Vector3 offset = position - point;
			offset.y = 0f;
			float across = Vector3.Dot(offset, side);
			Vector3 move = way + side * Mathf.Clamp(-across * HopLineSteer, -1f, 1f);
			move.y = 0f;
			return(move.normalized);
		}

		/// <summary>
		/// Checks whether a viking running at a fence faces the way it jumps closely enough to take off, within
		/// HopFacingAngle - so it never jumps while still turning, moving off to the side
		/// </summary>
		/// <param name="forward">The way it faces</param>
		/// <param name="direction">The way it jumps, level and of length 1</param>
		/// <returns>True when it does</returns>
		internal static bool FacesToJump(Vector3 forward, Vector3 direction)
		{
			forward.y = 0f;
			if (forward.sqrMagnitude < 0.0001f)
			{
				return(false);
			}
			return(Vector3.Angle(forward, direction) <= HopFacingAngle);
		}

		/// <summary>
		/// Works out how a viking about to jump a fence is moving as it takes off - only what it was moving toward the
		/// fence and up or down is kept, since its jump keeps the way it was moving and anything to the side or away from
		/// the fence would carry it off where it aimed
		/// </summary>
		/// <param name="velocity">How it's moving</param>
		/// <param name="direction">The way it jumps, level and of length 1</param>
		/// <returns>How it moves as it takes off</returns>
		internal static Vector3 JumpVelocity(Vector3 velocity, Vector3 direction)
		{
			float along = Mathf.Max(0f, velocity.x * direction.x + velocity.z * direction.z);
			return(new Vector3(direction.x * along, velocity.y, direction.z * along));
		}

		/// <summary>
		/// Works out how far from the fence the viking jumps to clear it at the speed it's going - its own jump made
		/// stronger by its Jump skill (see VikingCore.JumpSkillBonus), against the game's gravity - far enough out to
		/// be above the fence's top by the time it gets there, and as far again as it can spare to carry its body past
		/// </summary>
		/// <returns>The distance, in meters</returns>
		private float JumpDistance()
		{
			float boost = JumpBoost();
			float up = humanoid.m_jumpForce * boost;
			float gravity = Mathf.Max(1f, -Physics.gravity.y);
			float height = hopTop + HopClearance;
			Vector3 velocity = humanoid.m_body.linearVelocity;
			velocity.y = 0f;
			float speed = Mathf.Max(0f, Vector3.Dot(velocity, hopDirection)) + humanoid.m_jumpForceForward * boost;
			float past = BodyRadius() * 2f + HopDepth;
			return(JumpFrom(up, gravity, height, speed, past));
		}

		/// <summary>
		/// Works out how much stronger the viking's jump is for its Jump skill (see VikingCore.JumpSkillBonus)
		/// </summary>
		/// <returns>What its jump's push up and forward are multiplied by</returns>
		private float JumpBoost()
		{
			return((viking != null) ? VikingCore.SkillBoost(viking.SkillLevel(Skills.SkillType.Jump), VikingCore.JumpSkillBonus) : 1f);
		}

		/// <summary>
		/// Takes the viking off on a jump aimed at a spot (see StartAimedJump) from where it stands - turned to face the
		/// spot and moving along the ground just as it needs to, with its jump's own push, to come down on it (see
		/// JumpArc.AimVelocity)
		/// </summary>
		private void TakeOffAimed()
		{
			Vector3 feet = transform.position;
			Vector3 toward = hopLanding - feet;
			toward.y = 0f;
			if (toward.sqrMagnitude > 0.0001f)
			{
				hopDirection = toward.normalized;
			}
			float boost = JumpBoost();
			float gravity = Mathf.Max(1f, -Physics.gravity.y);
			transform.rotation = Quaternion.LookRotation(hopDirection);
			humanoid.m_body.rotation = transform.rotation;
			humanoid.m_body.linearVelocity = JumpArc.AimVelocity(hopDirection, toward.magnitude, hopLanding.y - feet.y, humanoid.m_lastGroundNormal, humanoid.m_jumpForce * boost, humanoid.m_jumpForceForward * boost, gravity, humanoid.m_runSpeed, out hopNeeds);
			hopTakeoff = feet;
			hopTakeoffAhead = Ahead();
			hopPeak = feet.y;
			hopSlope = Vector3.Angle(humanoid.m_lastGroundNormal, Vector3.up);
			hopRoom = ((TestLog.On || Player.m_debugMode) && JumpArc.Clear(feet, hopLanding, humanoid.m_jumpForce * boost, gravity));
			humanoid.Jump(true);
			hopLaunch = humanoid.m_body.linearVelocity;
			hopPeakVelocity = hopLaunch;
			WatchForThrow();
			hopPhase = HopPhase.Air;
			hopPhaseUntil = Time.time + HopAirTime;
		}

		/// <summary>
		/// Works out how far from a fence a jump clears it - far enough out to be above the fence's top by the time it
		/// gets there, and half of how much farther it carries above that height than it has to go to get past
		/// </summary>
		/// <param name="up">How fast the jump goes up, in meters a second</param>
		/// <param name="gravity">How fast gravity pulls down, in meters a second each second</param>
		/// <param name="height">How high it has to get</param>
		/// <param name="speed">How fast it goes toward the fence, in meters a second</param>
		/// <param name="past">How far it has to go above that height to get past the fence, in meters</param>
		/// <returns>The distance, in meters</returns>
		internal static float JumpFrom(float up, float gravity, float height, float speed, float past)
		{
			float spare = up * up - 2f * gravity * height;
			if (spare <= 0f)
			{
				// It can't get that high, so it jumps from right in front, which is as near as it comes
				return(0.1f);
			}
			float root = Mathf.Sqrt(spare);
			float rising = (up - root) / gravity;
			float over = 2f * root / gravity;
			return(speed * rising + Mathf.Max(0f, speed * over - past) / 2f);
		}
	}
}
