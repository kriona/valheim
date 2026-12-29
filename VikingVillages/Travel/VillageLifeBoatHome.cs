using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Building back a boat of the village's that was lost on a quest (see BoatHomes)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Seconds between a viking's looks for a lost boat to build back
		/// </summary>
		private const float BoatCheckInterval = 10f;

		/// <summary>
		/// Seconds before a viking that couldn't build a lost boat back tries again
		/// </summary>
		private const float BoatRetry = 300f;

		/// <summary>
		/// How near a boat's home a viking has to stand to build it right there, in meters
		/// </summary>
		private const float BoatBuildReach = 8f;

		/// <summary>
		/// When the viking next looks for a lost boat, in Time.time seconds
		/// </summary>
		private float nextBoatCheck;

		/// <summary>
		/// Finds a boat lost on a quest for the viking to build back, every BoatCheckInterval seconds - by day, with a
		/// hammer that works, while it may go to the boat's home with no danger near there - claimed so only one viking does
		/// </summary>
		/// <returns>The job, or null when there's none</returns>
		private Job FindBoatWork()
		{
			if (Time.time < nextBoatCheck)
			{
				return(null);
			}
			nextBoatCheck = Time.time + BoatCheckInterval;
			if (village == null || IsNight() || IsDusk() || !HasHammer())
			{
				return(null);
			}
			foreach (BoatHome home in BoatHomes.Lost(village))
			{
				if (MayLeave() && !Warded(home.Spot) && !DangerNear(home.Spot) && ClaimWork(BoatBuildKey(home)))
				{
					return(new BoatRebuildJob(this, home));
				}
			}
			return(null);
		}

		/// <summary>
		/// The claim on building a boat back, so one viking does
		/// </summary>
		/// <param name="home">The boat's home</param>
		/// <returns>The claim's key</returns>
		private static string BoatBuildKey(BoatHome home)
		{
			return("boat " + home.Spot.x.ToString("F0") + " " + home.Spot.z.ToString("F0"));
		}

		/// <summary>
		/// Finds where to stand to build a boat at its home - on the village's dock beside it, on a deck or the shore within
		/// BoatBuildReach of it, or else at the water's edge toward it
		/// </summary>
		/// <param name="home">The boat's home</param>
		/// <returns>The spot</returns>
		private Vector3 BoatBuildStand(BoatHome home)
		{
			if (VillageDocks.JumpSpot(home.Spot, out Vector3 dock))
			{
				return(dock);
			}
			if (NavmeshPoints.FindValidPoint(out Vector3 beside, home.Spot, BoatBuildReach, Pathfinding.AgentType.Humanoid) && beside.y > ZoneSystem.instance.m_waterLevel)
			{
				return(beside);
			}
			return(WaterEdge(transform.position, home.Spot));
		}

		/// <summary>
		/// Building back a boat lost on a quest - from nothing, like every boat of the vikings', with one swing of the
		/// hammer. Where its home is out of reach from the shore, it's built in the nearest water deep enough toward it, and
		/// is put at its home from there (see BoatHomes.Update)
		/// </summary>
		private class BoatRebuildJob : Job
		{
			private readonly BoatHome home;
			private readonly HammerWork work;
			private readonly Vector3 stand;
			private bool there;

			/// <summary>
			/// Makes the job, with the building already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="lost">The boat's home</param>
			public BoatRebuildJob(VillageLife owner, BoatHome lost) : base(owner)
			{
				home = lost;
				work = new HammerWork(owner, RebuildSwings);
				stand = owner.BoatBuildStand(lost);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name</returns>
			public override string Describe()
			{
				return("Building back the " + home.Prefab + " lost on a quest");
			}

			/// <summary>
			/// Checks whether the job takes the viking out of the village
			/// </summary>
			/// <returns>True, as boats lie past its edge</returns>
			public override bool Outing()
			{
				return(true);
			}

			/// <summary>
			/// Gives up on building the boat for BoatRetry seconds
			/// </summary>
			/// <returns>True, for Tick to end the job with</returns>
			private bool GiveUp()
			{
				life.nextBoatCheck = Time.time + BoatRetry;
				return(true);
			}

			/// <summary>
			/// Walks to the water and builds the boat
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's built, it's no longer missing, it can't be built, or it's dusk</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk())
				{
					return(true);
				}
				if (!there)
				{
					if (!life.village.Contains(life.transform.position) && life.DangerNear(life.transform.position))
					{
						life.Flee(FleeReason.Forage);
						return(true);
					}
					bool arrived = life.Go(dt, stand, BuildReach, false);
					if (life.moveFailed)
					{
						return(GiveUp());
					}
					if (!arrived)
					{
						return(false);
					}
					there = true;
					life.ai.StopMoving();
					work.SwingFromHere();
				}
				if (!work.Tick(dt, home.Spot))
				{
					return(life.moveFailed && GiveUp());
				}
				// Another may have been built, or its quest's boat turned up, while the viking walked here
				if (!BoatHomes.Lost(life.village).Exists((BoatHome one) => Utils.DistanceXZ(one.Spot, home.Spot) <= BoatHomes.SameSpot))
				{
					return(true);
				}
				Vector3 spot = home.Spot;
				if (Utils.DistanceXZ(life.transform.position, home.Spot) > BoatBuildReach && !FindLaunchToward(life.transform.position, home.Spot, out spot))
				{
					Plugin.Log.LogInfo("Boat: " + TestLog.Name(life.humanoid) + " found no water deep enough by " + Coords.Of(life.transform.position) + " to build back the " + home.Prefab + " of " + Coords.Of(home.Spot));
					return(GiveUp());
				}
				if (!VillageShoreBoat.BuildBack(life.village, home, spot))
				{
					return(GiveUp());
				}
				Plugin.Log.LogInfo("Boat: " + TestLog.Name(life.humanoid) + " built back the " + home.Prefab + " of " + Coords.Of(home.Spot) + " that was lost on a quest");
				TestLog.Count("Work done", "boats built back");
				return(true);
			}

			/// <summary>
			/// Puts the hammer away and lets go of the building
			/// </summary>
			public override void End()
			{
				life.HoldHammer(false);
				Release(BoatBuildKey(home));
			}
		}
	}
}
