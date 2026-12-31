using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's gate guards going out at night with a Farmer working late (see CityLateWork) - a guard of the gate
	/// nearest the Farmer keeps guard by them, weapons drawn, until they're back in or done, staying past its watch until
	/// the next shift's guard comes (see EscortRelieved). A Farm Guard working late keeps by them too when it has no
	/// work in the fields near them (see FindGuardEscort)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far from the Farmer a gate guard keeps guard, how near that spot it has to get, and how far off it runs
		/// to catch up, in meters
		/// </summary>
		private const float EscortReach = 4f;
		private const float EscortSpotReach = 1.5f;
		private const float EscortRunFrom = 12f;

		/// <summary>
		/// The Farmer working late a gate guard last went out with, and their name, for the log (see NoteEscort)
		/// </summary>
		private Character escorting;
		private string escortingName = "";

		/// <summary>
		/// Notes which Farmer working late a gate guard goes out with, as it picks its watch job (see FindWatchPost) -
		/// writing when it starts going out with one and when it stops, and counting why it stopped
		/// </summary>
		/// <param name="farmer">The Farmer it goes out with now, or null for none</param>
		/// <param name="onWatch">Whether it's on watch</param>
		/// <param name="post">Its post on watch, for the log, or "" off watch</param>
		private void NoteEscort(Character farmer, bool onWatch, string post)
		{
			// Compared as references, since Unity counts a Farmer since unloaded as equal to none
			if (ReferenceEquals(farmer, escorting))
			{
				return;
			}
			if (escortingName.Length > 0)
			{
				ZDO zdo = ((escorting != null && escorting.m_nview != null && escorting.m_nview.IsValid() && !escorting.IsDead()) ? escorting.m_nview.GetZDO() : null);
				bool inside = (zdo != null && village != null && CityBounds.Inside(village, escorting.transform.position));
				string why = EscortEndWhy(onWatch, zdo == null, (zdo != null && zdo.GetBool(CityLateWork.WorkingLateKey)), IsNight(), inside, farmer != null);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Escort: " + TestLog.Name(humanoid, "F1") + " stops going out with " + escortingName + " - " + why);
				}
				TestLog.Count("Escorts ended, by why", why);
			}
			escorting = farmer;
			escortingName = ((farmer != null) ? TestLog.Name(farmer.m_nview.GetZDO()) : "");
			if (farmer != null && (TestLog.On || Player.m_debugMode))
			{
				Plugin.Log.LogInfo("Escort: " + TestLog.Name(humanoid, "F1") + ", on watch at " + post + ", goes out with " + TestLog.Name(farmer, "F1") + ", " + Utils.DistanceXZ(farmer.transform.position, transform.position).ToString("F0") + "m off");
			}
		}

		/// <summary>
		/// Works out why a gate guard stopped going out with a Farmer working late (see NoteEscort)
		/// </summary>
		/// <param name="onWatch">Whether the guard is still on watch</param>
		/// <param name="gone">Whether the Farmer died or is no longer loaded</param>
		/// <param name="late">Whether the Farmer still works late</param>
		/// <param name="night">Whether it's still night</param>
		/// <param name="inside">Whether the Farmer is inside the walls</param>
		/// <param name="another">Whether the guard goes out with another Farmer next</param>
		/// <returns>Why, for the log and the count</returns>
		internal static string EscortEndWhy(bool onWatch, bool gone, bool late, bool night, bool inside, bool another)
		{
			if (!onWatch)
			{
				return("its watch ended");
			}
			if (gone)
			{
				return("the Farmer died or unloaded");
			}
			if (!late)
			{
				return("the Farmer stopped working late");
			}
			if (!night)
			{
				return("day came");
			}
			if (inside)
			{
				return("the Farmer came back in");
			}
			return(another ? "it goes over to another Farmer" : "the Farmer is nearer another gate");
		}

		/// <summary>
		/// Checks whether a gate guard whose watch ended while it was out with a Farmer working late is done waiting by
		/// them for its relief - once the relief is near, or it has waited ReliefTimeout, as at its post (see
		/// WaitForRelief)
		/// </summary>
		/// <param name="reliefNear">Whether the next shift's guard of its role is within ReliefReach of it</param>
		/// <param name="waited">How long it has waited since its watch ended, in seconds</param>
		/// <returns>True once it's done</returns>
		internal static bool EscortWaitEnds(bool reliefNear, float waited)
		{
			return(reliefNear || waited >= ReliefTimeout);
		}

		/// <summary>
		/// Checks whether a gate guard whose watch ended while it was out with a Farmer working late is done waiting by
		/// them for its relief (see EscortWaitEnds), writing when it hands the Farmer over or leaves them unrelieved and
		/// counting which
		/// </summary>
		/// <param name="role">The guard's role on watch</param>
		/// <param name="farmer">The Farmer it's out with</param>
		/// <returns>True once it's done</returns>
		private bool EscortRelieved(CityWatch.Role role, Character farmer)
		{
			if (watchEndedAt < 0f)
			{
				watchEndedAt = Time.time;
			}
			float waited = Time.time - watchEndedAt;
			Character relief = ReliefWithin(role, ReliefReach);
			if (!EscortWaitEnds(relief != null, waited))
			{
				return(false);
			}
			watchEndedAt = -1f;
			string how = ((relief != null) ? "handed over" : "left unrelieved");
			if (TestLog.On || Player.m_debugMode)
			{
				string what = ((relief != null) ? "hands " + TestLog.Name(farmer, "F1") + " over to " + TestLog.Name(relief, "F1") : "leaves " + TestLog.Name(farmer, "F1") + " with no relief come");
				Plugin.Log.LogInfo("Escort: " + TestLog.Name(humanoid, "F1") + ", its watch at " + role.Kind + " " + role.Index + " over, " + what + " after waiting " + waited.ToString("F0") + "s");
			}
			TestLog.Count("Escorts at a watch's end, by how they ended", how);
			return(true);
		}

		/// <summary>
		/// Finds a Farmer working late outside the walls at night for a gate's first guard on watch to go out with - one
		/// nearest its own gate, going over to the next of them each time it looks when there are more (see EscortTurn).
		/// The gate's second guard always stays on watch there, to let them back in
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="role">The guard's role on watch</param>
		/// <returns>The Farmer, or null when there's none for it, always for the gate's second guard and in a harbor, which
		/// has no Farmers</returns>
		private Character LateFarmerFor(CityPlan plan, CityWatch.Role role)
		{
			if (role.Kind != CityWatch.Kind.Gate || role.Index % 2 != 0 || plan.Harbor != null || !IsNight())
			{
				return(null);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			int own = CityLateWork.GateOf(role.Index);
			List<Vector3> gates = new List<Vector3>();
			for (int gate = 0; gate < plan.Walls.Gates.Length; gate++)
			{
				gates.Add(new Vector3(anchor.x + plan.Walls.Gates[gate].x, anchor.y, anchor.z + plan.Walls.Gates[gate].y));
			}
			if (own >= gates.Count)
			{
				return(null);
			}
			List<Character> farmers = village.Vikings().FindAll((Character other) =>
			{
				ZDO zdo = ((other != null && other.m_nview != null && other.m_nview.IsValid()) ? other.m_nview.GetZDO() : null);
				// A Farm Guard working late guards itself, keeping by the Farmers (see FindGuardEscort)
				if (zdo == null || other.IsDead() || !zdo.GetBool(CityLateWork.WorkingLateKey) || CityProfessions.Of(zdo) != CityProfessions.Profession.Farmer)
				{
					return(false);
				}
				Vector3 at = other.transform.position;
				if (plan.Walls.Line.Contains(new Vector2(at.x - anchor.x, at.z - anchor.z)))
				{
					return(false);
				}
				int nearest = 0;
				for (int i = 1; i < gates.Count; i++)
				{
					if (Utils.DistanceXZ(at, gates[i]) < Utils.DistanceXZ(at, gates[nearest]))
					{
						nearest = i;
					}
				}
				return(nearest == own);
			});
			if (farmers.Count == 0)
			{
				return(null);
			}
			farmers.Sort((Character a, Character b) => a.m_nview.GetZDO().m_uid.CompareTo(b.m_nview.GetZDO().m_uid));
			return(farmers[EscortTurn(farmers.Count, farmers.IndexOf(escorting))]);
		}

		/// <summary>
		/// Picks which of the Farmers working late outside its gate a guard goes out with next - each in turn
		/// </summary>
		/// <param name="farmers">How many there are, at least 1</param>
		/// <param name="last">The place among them of the one it was last out with, or -1 when it isn't among them</param>
		/// <returns>The place of the one it goes out with</returns>
		internal static int EscortTurn(int farmers, int last)
		{
			return((last + 1) % farmers);
		}

		/// <summary>
		/// Keeping guard by a Farmer working late outside the walls - a gate guard at night, and a Farm Guard working late
		/// beside them (see FindGuardEscort)
		/// </summary>
		private class EscortJob : Job
		{
			private readonly Character farmer;
			private readonly float side;
			private readonly float stint;
			private readonly CityWatch.Role? watchRole;
			private float nextLook;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="watched">The Farmer</param>
			/// <param name="place">The guard's place at its gate, 0 or 1, which side of the Farmer it keeps to</param>
			/// <param name="length">How long it keeps guard before it looks again, in seconds</param>
			/// <param name="role">A gate guard's role on watch, whose relief it waits for once its watch is over, or null
			/// for a Farm Guard</param>
			public EscortJob(VillageLife owner, Character watched, int place, float length, CityWatch.Role? role) : base(owner)
			{
				farmer = watched;
				side = ((place == 0) ? 90f : -90f);
				stint = length;
				watchRole = role;
			}

			/// <summary>
			/// Whether the Farmer is outside the city's walls
			/// </summary>
			public bool FarmerOutside
			{
				get
				{
					return(farmer != null && !farmer.IsDead() && !CityBounds.Inside(life.village, farmer.transform.position));
				}
			}

			/// <summary>
			/// Checks whether the viking is a gate guard whose watch is over, waiting by the Farmer for its relief
			/// </summary>
			/// <returns>True while it is</returns>
			private bool AwaitingRelief()
			{
				return(watchRole.HasValue && life.CityActivity() != CitySchedule.Activity.Work);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Who it guards and how far off they are</returns>
			public override string Describe()
			{
				string who = ((farmer != null) ? farmer.GetHoverName() : "nobody");
				float off = ((farmer != null) ? Utils.DistanceXZ(life.transform.position, farmer.transform.position) : 0f);
				string waiting = (AwaitingRelief() ? ", waiting for its relief" : "");
				return((life.workingLate ? "Working late, guarding " : "Watch, guarding ") + who + " working late, " + off.ToString("F1") + "m off" + waiting);
			}

			/// <summary>
			/// Checks that the guard walking to its side of the Farmer follows a spot that moves with them, so it counts as
			/// held up while they walk on without it (see CheckStuck)
			/// </summary>
			/// <returns>True</returns>
			public override bool FollowsMovingSpot()
			{
				return(true);
			}

			/// <summary>
			/// Keeps to its side of the Farmer, running to catch up when they're far off, and looks out away from them -
			/// until day comes for a gate guard, its work or stint is over, or the Farmer is back in or done. A gate guard
			/// whose watch is over stays by the Farmer outside the walls until its relief comes (see EscortRelieved)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done</returns>
			public override bool Tick(float dt)
			{
				ZDO zdo = ((farmer != null && farmer.m_nview != null && farmer.m_nview.IsValid()) ? farmer.m_nview.GetZDO() : null);
				if (zdo == null || farmer.IsDead() || !zdo.GetBool(CityLateWork.WorkingLateKey) || (!IsNight() && !life.workingLate))
				{
					return(true);
				}
				if (AwaitingRelief())
				{
					if (CityBounds.Inside(life.village, farmer.transform.position))
					{
						life.watchEndedAt = -1f;
						return(true);
					}
					if (life.EscortRelieved(watchRole.Value, farmer))
					{
						return(true);
					}
				}
				else if (life.CityActivity() != CitySchedule.Activity.Work || Time.time - StartedAt >= stint)
				{
					return(true);
				}
				Vector3 facing = farmer.transform.forward;
				facing.y = 0f;
				if (facing.sqrMagnitude < 0.01f)
				{
					facing = Vector3.forward;
				}
				Vector3 spot = farmer.transform.position + Quaternion.Euler(0f, side, 0f) * facing.normalized * EscortReach;
				bool far = Utils.DistanceXZ(life.transform.position, spot) > EscortRunFrom;
				if (Utils.DistanceXZ(life.transform.position, spot) > EscortSpotReach * 2f)
				{
					life.Go(dt, spot, EscortSpotReach, far);
					return(life.moveFailed);
				}
				life.ai.StopMoving();
				if (Time.time >= nextLook)
				{
					nextLook = Time.time + Random.Range(3f, 6f);
					Vector3 outward = life.transform.position - farmer.transform.position;
					outward.y = 0f;
					if (outward.sqrMagnitude < 0.01f)
					{
						outward = facing;
					}
					life.ai.LookTowards(Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * outward.normalized);
				}
				return(false);
			}
		}
	}
}
