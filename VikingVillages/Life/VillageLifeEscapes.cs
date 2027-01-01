using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Getting a viking out of where it shouldn't be - out of a pen, off a roof, out of the water - and putting out a
	/// fire it's burning in
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Gets the viking out of a pen it finds itself in with no danger near and nothing to do there - not foraging
		/// or petting an animal - by walking for the open ground (see PenOpenGround), which jumps the fence when there's no
		/// way out, until it's there, gives up, or is no longer in a pen (see Penned), which it checks every
		/// PenCheckInterval seconds since it looks for a whole path. One that gives up still shut in is put out of it (see
		/// FreeFromPen)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it's getting out, so the AI's own update is skipped</returns>
		private bool UpdateOutOfPen(float dt)
		{
			// A viking that went into a pen for wood has its reason to be there until it's back out
			if (inPenForWood && !woodInPen && Time.time >= nextPenCheck)
			{
				nextPenCheck = Time.time + PenCheckInterval;
				if (!Village.FencedIn(transform.position))
				{
					inPenForWood = false;
				}
			}
			if (viking == null || !viking.NoDangerNear() || GoesIntoPens() || attachPoint != null)
			{
				gettingOutOfPen = false;
				return(false);
			}
			if (!gettingOutOfPen)
			{
				if (Time.time < nextPenCheck)
				{
					return(false);
				}
				nextPenCheck = Time.time + PenCheckInterval;
				if (!Penned())
				{
					return(false);
				}
				Vector3 rally = PenOpenGround(out string rallyFrom);
				string note = null;
				if (TestLog.On || Player.m_debugMode)
				{
					note = PenPathNote(rally, out string where);
					TestLog.Count("Pen checks with no whole path, by where the path ends", where);
				}
				LogEscape("out of a pen", rally, rallyFrom, note);
				// A piece it was building back waits a while, rather than sending it straight back into the pen
				if (job is RebuildJob rebuild)
				{
					rebuild.NoteLeavingPen();
				}
				Interrupt("a pen");
				gettingOutOfPen = true;
				ResetStuck();
			}
			bool done = Go(dt, PenOpenGround(), 1f, false);
			if (!done && Time.time >= nextPenCheck)
			{
				nextPenCheck = Time.time + PenCheckInterval;
				done = !Penned();
			}
			if (done)
			{
				bool gaveUp = moveFailed;
				moveFailed = false;
				gettingOutOfPen = false;
				if (gaveUp && Penned())
				{
					FreeFromPen();
				}
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Puts a viking in its village whose walk out of a pen gave up while it's still shut in at the nearest spot
		/// within FreeReach around it with a way to the open ground (see PenOpenGround and FreeSpot), rather than leaving
		/// it to try again and again from where it stands. With no such spot it stays where it is - FreeSpot's fallback,
		/// the open ground itself, can be across the whole village - and once it has tried to walk for FreeAfter seconds
		/// without getting anywhere it's freed the way any viking held up that long is (see FreeIfTrapped)
		/// </summary>
		private void FreeFromPen()
		{
			Vector3 from = transform.position;
			if (road != Road.None || !village.Contains(from) || Pathfinding.instance == null)
			{
				return;
			}
			Vector3 open = PenOpenGround();
			if (!FreeSpot(from, open, FreeReach, false, out Vector3 spot))
			{
				return;
			}
			string name = TestLog.Name(humanoid, "F1");
			// Where its path toward the open ground ends is looked for before it's moved, from where it was shut in
			string note = ((TestLog.On || Player.m_debugMode) ? PenPathNote(open, out string _) : null);
			if (Utils.DistanceXZ(from, spot) > FreeReach)
			{
				TestLog.Count("Troubles", "walk out of a pen given up with no spot within reach");
				TestLog.Count("Freed, by where to", "nowhere, no spot within reach with a way to the open ground, its walk out of a pen given up");
				if (note != null)
				{
					Plugin.Log.LogInfo("Freed: " + name + " gave up its walk out of a pen, moved by " + mover + ", but no spot within " + FreeReach.ToString("F0") + "m of it has a way to the open ground at " + Coords.Of(open, "F1") + ", " + Utils.DistanceXZ(from, open).ToString("F1") + "m away, so it stays where it is until it has tried to walk for " + FreeAfter.ToString("F0") + "s without getting anywhere - " + note);
				}
				return;
			}
			Vector3 freed = PutAt(spot);
			TestLog.Count("Troubles", "freed after its walk out of a pen gave up");
			TestLog.Count("Freed, by where to", "the nearest spot with a way to the open ground, its walk out of a pen given up");
			if (note != null)
			{
				Plugin.Log.LogInfo("Freed: " + name + " gave up its walk out of a pen, moved by " + mover + ", so it's put at " + Coords.Of(freed, "F1") + ", " + Utils.DistanceXZ(from, freed).ToString("F1") + "m away, the nearest spot within " + FreeReach.ToString("F0") + "m with a way to the open ground - " + note);
			}
		}

		/// <summary>
		/// Finds the open ground a viking in a pen gets out to, and has to have a whole path to for it not to count as in
		/// one (see Penned) - the village's rally point (see Village.RallyPoint), or, for one of a city's vikings standing
		/// outside its walls, the open ground past the moat outside the nearest gate (see OpenGroundOutsideWalls). The
		/// gates shut at night, when no ground outside the walls has a path in, so a viking out there is in a pen only
		/// when it's cut off from the ground outside, and one that isn't walks in through the gate (see CallAtGate)
		/// </summary>
		/// <returns>The spot</returns>
		private Vector3 PenOpenGround()
		{
			if (OpenGroundOutsideWalls(out Vector3 outside, out Vector3 _))
			{
				return(outside);
			}
			return(village.RallyPoint());
		}

		/// <summary>
		/// Finds the open ground a viking in a pen gets out to (see PenOpenGround), saying what it is, for the log
		/// </summary>
		/// <param name="from">Set to what the spot is, like "beside the fire at (10.0, 30.0, 5.0)"</param>
		/// <returns>The spot</returns>
		private Vector3 PenOpenGround(out string from)
		{
			if (OpenGroundOutsideWalls(out Vector3 outside, out Vector3 gateAt))
			{
				from = "outside the city's walls, past the moat by the gate at " + Coords.Of(gateAt);
				return(outside);
			}
			return(village.RallyPoint(out from));
		}

		/// <summary>
		/// Checks whether the viking stands in a pen - in its village, open to the sky and on its navmesh (see
		/// OffItsNavmesh) with no way to the open ground (see PenOpenGround and WayToOpenGround), which tells a pen too
		/// big to see as fenced in from its far side as well as a small one, and out of it, fenced in (see
		/// Village.FencedIn). A path
		/// says nothing while the ground under the viking or the open ground is being unloaded (see
		/// VillageSimulation.KeptHere), or when the open ground isn't on the navmesh, so it isn't penned then. A shut door
		/// cuts the path off too, so a viking inside one of the village's houses whose outer doors lead to it (see
		/// VikingDoors.OuterDoorReaches) isn't penned either - like on a balcony or at a ladder's head upstairs, open to
		/// the sky, with the house's door shut for the night
		/// </summary>
		/// <returns>True when it does</returns>
		private bool Penned()
		{
			Vector3 feet = transform.position;
			if (village == null || Pathfinding.instance == null || !village.Contains(feet))
			{
				return(Village.FencedIn(feet));
			}
			if (Village.Roofed(feet) || OffItsNavmesh())
			{
				return(false);
			}
			// Ground being unloaded loses its buildings and navmesh while the vikings on it still run, so paths across it fail
			Vector3 rally = PenOpenGround();
			if (!VillageSimulation.KeptHere(feet) || !VillageSimulation.KeptHere(rally))
			{
				return(false);
			}
			// The game looks for a path's end on the navmesh only within a meter of it, so the open ground is put on it first
			if (!NavmeshPoints.FindValidPoint(out Vector3 open, rally, FreeStep, Pathfinding.AgentType.Humanoid))
			{
				return(false);
			}
			if (WayToOpenGround(feet, open))
			{
				return(false);
			}
			if (village.HouseAround(feet, PenHousePadding, out VillagePaths.House house) && VikingDoors.OuterDoorReaches(feet, house))
			{
				TestLog.Count("Pen checks with no whole path, left out", "inside a house its outer doors lead to");
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Gets the viking off a roof it finds itself on in a village out of a fight (see VikingCore.AvoidsRoofs), to the
		/// nearest ground within RoofExitSearch
		/// with a way to the village's open ground (see FreeSpot) - climbing straight down when that's right below it or
		/// beside it, or else stopping what it's doing and walking there, and climbing down to it when walking doesn't
		/// get it off. With no such ground, it gives up for a while, leaving it to climb down to its path (see
		/// ClimbDown)
		/// </summary>
		/// <remarks>
		/// A roof that comes down to the ground, like a farmhouse's, can be walked up, but the ground a viking stands
		/// over up there - the house's floor under the roof, or the ground at its edge - often can't be walked down to
		/// </remarks>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it's getting off, so the AI's own update is skipped</returns>
		private bool UpdateOffRoof(float dt)
		{
			if (viking == null || !viking.AvoidsRoofs())
			{
				gettingOffRoof = false;
				return(false);
			}
			if (!gettingOffRoof)
			{
				if (Time.time < nextRoofCheck || attachPoint != null)
				{
					return(false);
				}
				nextRoofCheck = Time.time + RoofCheckInterval;
				if (!NavmeshRoofs.OnRoof(transform.position) || Pathfinding.instance == null)
				{
					noRoofExit = false;
					return(false);
				}
				// Roofs are left out of the viking's navmesh here, so the spots found are off the roof, and they're looked for
				// on the ground under the points around it, which can be well below a viking up on a roof
				if (!FreeSpot(transform.position, village.RallyPoint(), RoofExitSearch, true, out roofExit) || Utils.DistanceXZ(roofExit, transform.position) > RoofExitSearch)
				{
					nextRoofCheck = Time.time + RoofGiveUpTime;
					noRoofExit = true;
					return(false);
				}
				noRoofExit = false;
				if (ClimbsOffRoof(transform.position, roofExit))
				{
					ClimbOffRoof("stood right over it");
					return(false);
				}
				LogEscape("off " + RoofPiece(transform.position), roofExit);
				Interrupt("a roof");
				gettingOffRoof = true;
				ResetStuck();
			}
			if (!NavmeshRoofs.OnRoof(transform.position))
			{
				gettingOffRoof = false;
				return(false);
			}
			// Go is done when the viking is above the spot or gave up walking, either way still up on the roof
			if (Go(dt, roofExit, 0.5f, false))
			{
				gettingOffRoof = false;
				moveFailed = false;
				ClimbOffRoof("couldn't walk there");
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Climbs the viking down from the roof it's on to the ground found for it (see UpdateOffRoof)
		/// </summary>
		/// <param name="why">Why it climbs rather than walks, for the log</param>
		private void ClimbOffRoof(string why)
		{
			Vector3 from = transform.position;
			Vector3 down = roofExit + Vector3.up * 0.1f;
			Place(down);
			ai.StopMoving();
			ResetStuck();
			TestLog.Count("Troubles", "climbed down off a roof");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Climb: " + TestLog.Label(humanoid) + " at " + Coords.Of(from, "F1") + " was on a roof " + (from.y - roofExit.y).ToString("F1") + "m above the ground found for it and " + why + ", so it climbs down to " + Coords.Of(down, "F1") + ", " + Utils.DistanceXZ(from, down).ToString("F1") + "m away, at its job: " + ((job != null) ? job.Describe() : "none"));
			}
		}

		/// <summary>
		/// Checks whether a viking on a roof climbs straight down to the ground found for it rather than walking there -
		/// when the ground is within ArriveReach of it seen from above, which walking would take for there already, or
		/// well below it close by (see Stranded)
		/// </summary>
		/// <param name="at">Where it stands</param>
		/// <param name="exit">The ground found for it</param>
		/// <returns>True when it climbs</returns>
		internal static bool ClimbsOffRoof(Vector3 at, Vector3 exit)
		{
			float dx = at.x - exit.x;
			float dz = at.z - exit.z;
			return(dx * dx + dz * dz <= ArriveReach * ArriveReach || Stranded(at, exit));
		}

		/// <summary>
		/// Gets the viking out of the water when it stands about in it with no danger near - in the water at two checks
		/// WaterCheckInterval apart, having moved less than WaterStillDistance between them, so one wading across a
		/// stream on its way somewhere keeps going, and so does one resting before a swim (see RestBeforeSwim). It stops
		/// what it's doing and makes for dry ground (see FindDryGround), giving up for a while when it finds none or can't
		/// get there. One tiring in a swim makes for ground sooner (see UpdateTiredSwim)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it's getting out, so the AI's own update is skipped</returns>
		private bool UpdateOutOfWater(float dt)
		{
			if (attachPoint != null)
			{
				gettingOutOfWater = false;
				return(false);
			}
			if (!gettingOutOfWater)
			{
				if (Time.time < nextWaterCheck)
				{
					return(false);
				}
				nextWaterCheck = Time.time + WaterCheckInterval;
				bool inWater = humanoid.InWater();
				bool still = (wasInWater && inWater && Time.time >= bankRestUntil && Utils.DistanceXZ(transform.position, waterCheckAt) < WaterStillDistance);
				wasInWater = inWater;
				waterCheckAt = transform.position;
				if (!still)
				{
					return(false);
				}
				wasInWater = false;
				if (!FindDryGround(out waterExit))
				{
					nextWaterCheck = Time.time + WaterGiveUpTime;
					return(false);
				}
				Interrupt("standing in water");
				gettingOutOfWater = true;
				ResetStuck();
			}
			if (Go(dt, waterExit, 0.5f, false))
			{
				gettingOutOfWater = false;
				if (moveFailed)
				{
					moveFailed = false;
					nextWaterCheck = Time.time + WaterGiveUpTime;
				}
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Runs the viking to the water to put itself out when it's on fire and there's water within DouseReach - even in
		/// a fight, which waits until it's out. In the water it's soaked, which puts the fire out
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it runs for the water, so the AI's own update is skipped</returns>
		private bool UpdateDousing(float dt)
		{
			if (attachPoint != null || !humanoid.GetSEMan().HaveStatusEffect(SEMan.s_statusEffectBurning) || humanoid.InWater())
			{
				dousing = false;
				return(false);
			}
			if (!dousing)
			{
				if (Time.time < nextDouseCheck)
				{
					return(false);
				}
				nextDouseCheck = Time.time + DouseRetryTime;
				if (!FindWater(out douseSpot))
				{
					return(false);
				}
				Interrupt("on fire");
				dousing = true;
				ResetStuck();
			}
			if (Go(dt, douseSpot, 0.5f, true))
			{
				dousing = false;
				moveFailed = false;
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Finds the nearest water within DouseReach of the viking deep enough to soak it, that it can get to on the
		/// navmesh - never the boiling sea around the Ashlands (see DangerousGround)
		/// </summary>
		/// <param name="water">The spot found</param>
		/// <returns>False when there's none</returns>
		private bool FindWater(out Vector3 water)
		{
			water = Vector3.zero;
			if (Pathfinding.instance == null || ZoneSystem.instance == null)
			{
				return(false);
			}
			float deep = ZoneSystem.instance.m_waterLevel - DouseDepth;
			for (float distance = WaterExitStep; distance <= DouseReach; distance += WaterExitStep)
			{
				for (int i = 0; i < WaterExitDirections; i++)
				{
					Vector3 point = transform.position + Quaternion.Euler(0f, i * 360f / WaterExitDirections, 0f) * Vector3.forward * distance;
					if (ZoneSystem.instance.GetGroundHeight(point) > deep || DangerousGround.IsDangerous(point) || !NavmeshPoints.FindValidPoint(out Vector3 valid, point, WaterExitStep / 2f, Pathfinding.AgentType.Humanoid))
					{
						continue;
					}
					if (ZoneSystem.instance.GetGroundHeight(valid) <= deep)
					{
						water = valid;
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the dry ground within WaterExitSearch of the viking with the shortest way there, wading or swimming, since
		/// a dock can stand between it and the nearest - on the navmesh, outside the pens and above the water level by
		/// DryHeight - or the deck of a dock within reach, up the stairs at its end, when that's a shorter way. With no
		/// whole path to any, it's the nearest ground. Measures the way to one spot a sector at the most (see SpotsAround)
		/// </summary>
		/// <param name="dry">The spot found</param>
		/// <returns>False when there's none</returns>
		private bool FindDryGround(out Vector3 dry)
		{
			dry = Vector3.zero;
			if (Pathfinding.instance == null || ZoneSystem.instance == null)
			{
				return(false);
			}
			float water = ZoneSystem.instance.m_waterLevel + DryHeight;
			List<Vector3> spots = SpotsAround(WaterExitSearch, (Vector3 point, out Vector3 valid) =>
			{
				// The navmesh is looked for at the ground's height, since a swimmer's own is well below the shore's
				point.y = ZoneSystem.instance.GetGroundHeight(point);
				valid = Vector3.zero;
				return(point.y >= water && NavmeshPoints.FindValidPoint(out valid, point, WaterExitStep / 2f, Pathfinding.AgentType.Humanoid) && valid.y >= water && !Village.FencedIn(valid));
			}, out List<float> straight);
			// It goes on through the shallows until it's dry, so the whole way counts rather than only what it swims
			int best = StaminaRules.ShortestSwim(straight, (int i) => WayTo(spots[i]), out float shortest);
			if (VillageDocks.FindClimbOut(transform.position, WaterExitSearch, out Vector3 deck) && (best < 0 || Utils.DistanceXZ(transform.position, deck) < shortest))
			{
				float way = WayTo(deck);
				if (way >= 0f && (best < 0 || way < shortest))
				{
					dry = deck;
					return(true);
				}
			}
			if (spots.Count == 0)
			{
				return(false);
			}
			dry = spots[Mathf.Max(0, best)];
			return(true);
		}

		/// <summary>
		/// Measures the viking's way to a spot along the path there
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>How long it is, in meters, or below 0 when there's no whole path, or it's up on a deck and the path
		/// starts on one out of the viking's reach (see StartsOnDeckOutOfReach)</returns>
		private float WayTo(Vector3 spot)
		{
			List<Vector3> path = new List<Vector3>();
			if (!Pathfinding.instance.GetPath(transform.position, spot, path, Pathfinding.AgentType.Humanoid, true, false, true))
			{
				return(-1f);
			}
			if (StartsOnDeckOutOfReach(path) && LiesOnDeck(spot))
			{
				return(-1f);
			}
			return(NavmeshPoints.PathLength(path.ToArray()));
		}
	}
}
