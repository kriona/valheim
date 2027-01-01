using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Building a bridge out to a place the vikings of a Swamp village would have to swim to for a piece to repair or
	/// build back (see BridgeJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On a viking, until when in ZNet time ticks it's building a bridge to a place, renewed as it goes, so only one
		/// viking of the village builds one at a time
		/// </summary>
		private static readonly int BridgingKey = "kriona.VikingVillages.vikingBuildingBridge".GetStableHashCode();

		/// <summary>
		/// Why leaving a piece until there's a bridge to it says nothing about the piece, for the log and the totals (see
		/// Avoid)
		/// </summary>
		private const string BridgeNotCounted = "a bridge wanted on the way there";

		/// <summary>
		/// How far apart the way to a piece is looked at for where a swim on it starts and ends, in meters
		/// </summary>
		private const float BridgeLookStep = 1f;

		/// <summary>
		/// Checks whether the viking leaves a piece until there's a bridge to it, asking for one when the way there from
		/// the village has a swim in it that a bridge could save (see VillagePaths.PlaceBridge) - only in a Swamp village,
		/// with wood to be had, and for no longer than PlaceBridgeWait. The path there is only searched for when there's
		/// deep water directly between them
		/// </summary>
		/// <param name="stand">Where it stands to reach the piece</param>
		/// <param name="piece">The piece's name, for the log</param>
		/// <returns>True when it waits for the bridge, or false when it goes, swimming if it has to</returns>
		private bool WaitsForBridge(Vector3 stand, string piece)
		{
			if (village == null || village.IsCity() || ZoneSystem.instance == null || Pathfinding.instance == null || VillageCooking.VillageBiome(village) != ResourceBook.Swamp)
			{
				return(false);
			}
			if (HasToSwim(stand) || !village.Contains(transform.position) || SwimStraight(transform.position, stand) <= 0f)
			{
				return(false);
			}
			List<VillagePaths.PlaceBridge> places = VillagePaths.PlacesOf(village);
			if (places.Exists((VillagePaths.PlaceBridge other) => (other.Built || other.Left(Time.time)) && Utils.DistanceXZ(other.Far, stand) <= VillagePaths.PlaceReach) || VillagePaths.IsBridged(village, stand))
			{
				return(false);
			}
			List<Vector3> way = new List<Vector3>();
			if (!Pathfinding.instance.GetPath(transform.position, stand, way, Pathfinding.AgentType.Humanoid, true, false, true) || !VillagePaths.FindSwim(way, BridgeLookStep, HasToSwim, out Vector3 near, out Vector3 far))
			{
				return(false);
			}
			if (Utils.DistanceXZ(near, far) > VillagePaths.BoardwalkReach || VillagePaths.IsBridged(village, far))
			{
				return(false);
			}
			VillagePaths.PlaceBridge place = places.Find((VillagePaths.PlaceBridge other) => Utils.DistanceXZ(other.Far, far) <= VillagePaths.PlaceReach);
			if (place == null)
			{
				if (!BridgeWoodLeft(1))
				{
					return(false);
				}
				places.Add(new VillagePaths.PlaceBridge { Near = near, Far = far, Wade = humanoid.m_swimDepth - SwimDepthMargin, WantedAt = Time.time });
				TestLog.Count("Work done", "bridges asked for to places across water");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Bridge: " + LogName() + " wants a bridge to " + Coords.Of(far) + " for the " + piece + " there, rather than swimming from " + Coords.Of(near));
				}
				return(true);
			}
			if (place.Built || place.Left(Time.time))
			{
				return(false);
			}
			if (Time.time - place.WantedAt > VillagePaths.PlaceBridgeWait)
			{
				VillagePaths.LeavePlaceBridge(village, place, "not built in time");
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether the viking can get wood for a bridge - it carries enough, a chest has some, or it hasn't just
		/// found none
		/// </summary>
		/// <param name="wood">The wood it needs to carry</param>
		/// <returns>True when it can</returns>
		private bool BridgeWoodLeft(int wood)
		{
			return(Time.time >= noWoodUntil || CarriedWood() >= wood || FindWoodChest() != null);
		}

		/// <summary>
		/// Finds a bridge for the viking to build to a place the village's vikings would have to swim to (see
		/// WaitsForBridge), with a hammer that works, while no other viking is building one and no enemy is near where it
		/// starts. With no wood to be had, the bridge is given up on for a while, so the vikings swim there
		/// </summary>
		/// <returns>The job, or null when there's none to build</returns>
		private Job FindBridgeWork()
		{
			if (village == null || village.IsCity() || !HasHammer())
			{
				return(null);
			}
			VillagePaths.PlaceBridge place = VillagePaths.PlacesOf(village).Find((VillagePaths.PlaceBridge wanted) => !wanted.Built && !wanted.Left(Time.time) && Time.time >= wanted.RetryAt);
			if (place == null || OtherDoing(BridgingKey) || AvoidsWorkAt(place.Near))
			{
				return(null);
			}
			if (!BridgeWoodLeft((place.Plan != null) ? place.Plan.Wood : 1))
			{
				VillagePaths.LeavePlaceBridge(village, place, "no wood to be had");
				return(null);
			}
			return(new BridgeJob(this, place));
		}

		/// <summary>
		/// Building a bridge out to a place the village's vikings would have to swim to - planning it, getting its wood
		/// from the village's chests or the ground, then hammering it up from the village's side. A bridge planned by a
		/// viking called away is built by whoever takes it up next. When there's no way for one, no wood or no getting to
		/// where it starts, it's given up on for a while
		/// </summary>
		private class BridgeJob : Job
		{
			private readonly VillagePaths.PlaceBridge place;
			private HammerWork work;
			private IEnumerator<bool> planning;
			private WoodRun run;
			private float nextRenew;

			/// <summary>
			/// When it next looks for an enemy near where the bridge starts (see DropsWorkAt)
			/// </summary>
			private float nextEnemyCheck;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="wanted">The place the bridge goes to</param>
			public BridgeJob(VillageLife owner, VillagePaths.PlaceBridge wanted) : base(owner)
			{
				place = wanted;
			}

			/// <summary>
			/// Notes that the viking is building a bridge, so no other viking of the village starts to
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(BridgingKey, true);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Plans the bridge, gathers its wood, then walks to where it starts and builds it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's built or given up on, the ground around it isn't loaded, an enemy is near or it's
			/// dusk</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk() || place.Built || place.Left(Time.time))
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.SetDoing(BridgingKey, true);
				}
				if (life.DropsWorkAt(place.Near, ref nextEnemyCheck))
				{
					life.ai.StopMoving();
					return(true);
				}
				if (place.Plan == null)
				{
					return(PlanStep());
				}
				if (!life.HaveWood(place.Plan.Wood, ref run, dt, out bool done, true))
				{
					if (done)
					{
						VillagePaths.LeavePlaceBridge(life.village, place, "not enough wood to be had");
					}
					return(done);
				}
				// Its time to get there runs from when it's made, so it's made once the wood is gathered
				if (work == null)
				{
					work = new HammerWork(life, RebuildSwings);
				}
				if (!work.Tick(dt, place.Plan.Landing))
				{
					if (!life.moveFailed && !work.OutOfTime)
					{
						return(false);
					}
					life.ai.StopMoving();
					VillagePaths.LeavePlaceBridge(life.village, place, "no getting to where it starts");
					return(true);
				}
				if (life.CarriedWood() >= place.Plan.Wood)
				{
					life.UseWood(place.Plan.Wood);
					VillagePaths.BuildPlaceBridge(life.village, place);
					life.NoteWorkDone(EmoteSpeech.BuildWork);
				}
				return(true);
			}

			/// <summary>
			/// Does the next part of planning the bridge while the viking stands (see VillagePaths.PlanPlaceBridge), timed
			/// for the test log's PerfLog
			/// </summary>
			/// <returns>True when there can't be one, or the ground around it isn't loaded</returns>
			private bool PlanStep()
			{
				life.ai.StopMoving();
				if (planning == null)
				{
					planning = VillagePaths.PlanPlaceBridge(life.village, place);
				}
				long start = PerfLog.Start();
				bool more = planning.MoveNext();
				PerfLog.End(PerfLog.ModGroup, "planning a bridge to a place", start);
				if (more || place.Plan != null)
				{
					return(false);
				}
				if (place.Why != null)
				{
					VillagePaths.LeavePlaceBridge(life.village, place, place.Why);
				}
				return(true);
			}

			/// <summary>
			/// Checks whether the wood the viking is after lies outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(run != null && run.Outing());
			}

			/// <summary>
			/// Describes the job for the debug hover text and the log
			/// </summary>
			/// <returns>Its name and where the bridge goes</returns>
			public override string Describe()
			{
				return("Build a bridge to " + Coords.Of(place.Far, "F1"));
			}

			/// <summary>
			/// Lets go of the wood it was after and notes it's done building the bridge
			/// </summary>
			public override void End()
			{
				if (run != null)
				{
					run.Release();
				}
				life.SetDoing(BridgingKey, false);
			}
		}
	}
}
