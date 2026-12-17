using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC Viking of the Mistlands riding a valkyrie in a Flight of the Valkyries (see ValkyrieFlyover) or the Valkyries
	/// Drake Raid Assist (see VillageLife.UpdateRaidRider) - in her saddle the whole way, belonging to no village, and gone
	/// with her
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long a rider whose valkyrie isn't loaded waits for her before it's taken away, in seconds
		/// </summary>
		private const float FlightMountWait = 5f;

		/// <summary>
		/// Since when the rider's valkyrie hasn't been found, in Time.time seconds, or below 0 while she has
		/// </summary>
		private float flightMountLostSince = -1f;

		/// <summary>
		/// Checks whether the viking rides a valkyrie in a Flight of the Valkyries or the Valkyries Drake Raid Assist
		/// </summary>
		/// <returns>True when it does</returns>
		private bool IsValkyrieRider()
		{
			return(nview != null && nview.IsValid() && ValkyrieFlyover.IsRider(nview.GetZDO()));
		}

		/// <summary>
		/// Keeps a rider of a Flight of the Valkyries or the Valkyries Drake Raid Assist in their valkyrie's saddle, in the
		/// player's riding pose for her, on its owner - a rider of the raid assist standing up in it to shoot and shouting
		/// as they come and go (see UpdateRaidRider) - taken away once she hasn't been loaded for FlightMountWait, as when
		/// she's gone
		/// </summary>
		/// <remarks>
		/// The rest of its life is left out, so it neither moves, looks for enemies nor joins a village it flies over
		/// </remarks>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True, so the rest of the update is skipped</returns>
		private bool UpdateValkyrieRider(float dt)
		{
			mover = "flying on a valkyrie in a Flight of the Valkyries";
			ai.StopMoving();
			Character mount = ValkyrieFlyover.MountOf(nview.GetZDO());
			if (mount == null || mount.IsDead())
			{
				if (flightMountLostSince < 0f)
				{
					flightMountLostSince = Time.time;
				}
				else if (Time.time - flightMountLostSince > FlightMountWait)
				{
					Plugin.Log.LogInfo(LogName() + " of a Flight of the Valkyries lost their valkyrie at " + Coords.Of(transform.position) + ", and was taken away");
					nview.Destroy();
				}
				return(true);
			}
			flightMountLostSince = -1f;
			if (attachPoint == null)
			{
				Sadle saddle = mount.GetComponentInChildren<Sadle>();
				if (saddle == null || saddle.m_attachPoint == null || !saddle.gameObject.activeInHierarchy)
				{
					return(true);
				}
				Attach(saddle.m_attachPoint, mount.gameObject);
				VikingPoses.SetRidePose(humanoid, saddle.m_attachAnimation, true);
			}
			if (ValkyrieRaidWing.IsHelper(nview.GetZDO()))
			{
				UpdateRaidRider(mount);
			}
			return(true);
		}
	}
}
