using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Watch viking keeping its role on watch (see CityWatch) - a lookout standing at its post looking out,
	/// or a patrol walking its round - for as long as its shift's watch lasts
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long a Watch viking keeps at its post before looking at its other jobs again, how near a point it has to
		/// get, and how long it stands at each corner of its round, in seconds and meters
		/// </summary>
		private const float WatchStint = 60f;
		private const float WatchReach = 1.5f;
		private const float PatrolPause = 4f;

		/// <summary>
		/// Finds a city Watch viking's watch job while its schedule has it on watch - going out with a Farmer working late
		/// at night for a gate guard (see LateFarmerFor), or else keeping its post or round
		/// </summary>
		/// <returns>The job, or null when it isn't on watch</returns>
		private Job FindWatchPost()
		{
			if (CityActivity() != CitySchedule.Activity.Work || !CityWatch.RoleOf(village, nview.GetZDO(), out CityWatch.Role role))
			{
				return(null);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			// At night, a gate's guards go out with a Farmer working late outside the walls
			Character farmer = ((plan != null) ? LateFarmerFor(plan, role) : null);
			if (farmer != null)
			{
				return(new EscortJob(this, farmer, role.Index % 2));
			}
			List<Vector2> points = ((plan != null) ? CityWatch.PointsFor(plan, role) : new List<Vector2>());
			if (points.Count == 0)
			{
				return(null);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			List<Vector3> spots = points.ConvertAll((Vector2 point) => new Vector3(anchor.x + point.x, level, anchor.z + point.y));
			return(new WatchPostJob(this, role, spots));
		}

		/// <summary>
		/// Keeping watch at a post or on a round
		/// </summary>
		private class WatchPostJob : Job
		{
			private readonly CityWatch.Role role;
			private readonly List<Vector3> spots;
			private int next;
			private float pauseUntil = -1f;
			private float nextLook;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="role">Its role on watch</param>
			/// <param name="spots">Where it stands, or the corners of its round</param>
			public WatchPostJob(VillageLife owner, CityWatch.Role role, List<Vector3> spots) : base(owner)
			{
				this.role = role;
				this.spots = spots;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its role and where it's headed</returns>
			public override string Describe()
			{
				return("Watch, " + role.Kind + " " + role.Index + ((spots.Count > 1) ? ", round point " + next : ""));
			}

			/// <summary>
			/// Walks to its post and stands there looking out, turning now and then, or walks its round, pausing at each
			/// corner - running when it's on its way to a post it's late for
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once its watch is over, its stint is up, or it can't get there</returns>
			public override bool Tick(float dt)
			{
				if (life.CityActivity() != CitySchedule.Activity.Work || Time.time - StartedAt >= WatchStint)
				{
					return(true);
				}
				if (pauseUntil >= 0f)
				{
					life.ai.StopMoving();
					LookOut();
					if (Time.time < pauseUntil)
					{
						return(false);
					}
					pauseUntil = -1f;
					next = (next + 1) % spots.Count;
					return(false);
				}
				Vector3 spot = spots[next];
				bool far = Utils.DistanceXZ(life.transform.position, spot) > WatchReach * 4f;
				if (life.Go(dt, spot, WatchReach, far && spots.Count == 1))
				{
					if (life.moveFailed)
					{
						return(true);
					}
					// A lookout stands at its post until its stint is up, and a patrol pauses at each corner of its round
					pauseUntil = Time.time + ((spots.Count == 1) ? WatchStint : PatrolPause);
				}
				return(false);
			}

			/// <summary>
			/// Looks out away from the city's middle now and then
			/// </summary>
			private void LookOut()
			{
				if (Time.time < nextLook)
				{
					return;
				}
				nextLook = Time.time + Random.Range(4f, 8f);
				Vector3 outward = life.transform.position - life.village.Middle;
				outward.y = 0f;
				if (outward.sqrMagnitude < 0.01f)
				{
					outward = Vector3.forward;
				}
				life.ai.LookTowards(Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * outward.normalized);
			}
		}
	}
}
