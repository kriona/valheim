using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A viking riding one of a harbor's valkyries (see HarborFlights) - waiting for her to come down, walking up to her and
	/// getting on, sitting in her saddle the whole way, and getting off once she's home
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Since when the rider's valkyrie hasn't been found, in Time.time seconds, or below 0 while she has
		/// </summary>
		private float harborMountLostSince = -1f;

		/// <summary>
		/// Checks whether the viking rides one of a harbor's valkyries or waits for her
		/// </summary>
		/// <returns>True when it does</returns>
		private bool IsHarborFlightRider()
		{
			return(nview != null && nview.IsValid() && HarborFlights.IsRider(nview.GetZDO()));
		}

		/// <summary>
		/// Runs a rider's part of a flight on its owner, in place of the rest of its life
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while the flight is on, so the rest of the update is skipped</returns>
		private bool UpdateHarborFlight(float dt)
		{
			ZDO zdo = nview.GetZDO();
			Character mount = HarborFlights.MountOf(zdo);
			if (mount == null)
			{
				if (harborMountLostSince < 0f)
				{
					harborMountLostSince = Time.time;
				}
				if (Time.time - harborMountLostSince > FlightMountWait)
				{
					EndHarborFlight("lost its valkyrie");
					return(false);
				}
				ai.StopMoving();
				return(true);
			}
			harborMountLostSince = -1f;
			HarborFlightRules.Phase phase = HarborFlights.PhaseOf(mount.m_nview.GetZDO());
			if (mount.IsDead() || phase == HarborFlightRules.Phase.None)
			{
				EndHarborFlight(mount.IsDead() ? "lost its valkyrie to a fight" : "is done with its valkyrie");
				return(false);
			}
			bool aloft = ValkyrieLink.IsFlying(mount);
			bool riding = (ridden == mount && riddenSaddle != null && attachPoint != null);
			if (riding)
			{
				ai.StopMoving();
				if (phase == HarborFlightRules.Phase.Alighting && !aloft)
				{
					mover = "getting off its valkyrie";
					Dismount();
					return(true);
				}
				mover = "flying on its valkyrie";
				return(true);
			}
			if (phase == HarborFlightRules.Phase.Boarding)
			{
				mover = "getting on its valkyrie";
				if (Vector3.Distance(mount.transform.position, transform.position) > MountReach - 1f)
				{
					if (Go(dt, mount.transform.position, MountReach - 1f, false) && moveFailed)
					{
						moveFailed = false;
						Plugin.Log.LogInfo("Harbor flight: " + LogName() + " found no way to its valkyrie at " + Coords.Of(mount.transform.position));
					}
					return(true);
				}
				Mount(mount);
				return(true);
			}
			ai.StopMoving();
			// Loaded again in the air, it's no longer in the saddle
			if (aloft && (phase == HarborFlightRules.Phase.Leaving || phase == HarborFlightRules.Phase.Returning || phase == HarborFlightRules.Phase.Alighting))
			{
				Mount(mount);
				return(true);
			}
			mover = "waiting for its valkyrie";
			Face(mount.transform.position);
			return(true);
		}

		/// <summary>
		/// Has the viking be done with its valkyrie, getting off her when it's still on her
		/// </summary>
		/// <param name="why">Why, for the log</param>
		private void EndHarborFlight(string why)
		{
			harborMountLostSince = -1f;
			if (ridden != null || attachPoint != null)
			{
				Dismount();
			}
			nview.GetZDO().Set(TravelerPets.RidingKey, false);
			HarborFlights.LetGo(nview.GetZDO());
			Plugin.Log.LogInfo("Harbor flight: " + LogName() + " " + why + " at " + Coords.Of(transform.position));
		}
	}
}
