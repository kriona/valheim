using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeping a city's shield generators full of fuel (see ShieldFuelJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often a viking looks for a shield generator to fuel, in seconds
		/// </summary>
		private const float ShieldFuelInterval = 20f;

		/// <summary>
		/// When the viking next looks for a shield generator to fuel, by Time.time
		/// </summary>
		private float nextShieldFuelCheck;

		/// <summary>
		/// Finds a shield generator of the viking's city to fuel, looked for every ShieldFuelInterval seconds
		/// </summary>
		/// <returns>The job, or null when there's none</returns>
		private Job FindShieldFuelWork()
		{
			if (Time.time < nextShieldFuelCheck || village == null || !village.IsCity())
			{
				return(null);
			}
			nextShieldFuelCheck = Time.time + ShieldFuelInterval;
			return(ShieldToFuel());
		}

		/// <summary>
		/// Finds the village's shield generator with the least fuel that has room for a charred bone, no other viking at it
		/// and not one the viking couldn't get to lately (see Avoided), when the chests hold any. A dome shrinks as its
		/// generator's fuel goes down, so one is topped up as soon as a bone fits
		/// </summary>
		/// <returns>The job, or null when there's none</returns>
		private Job ShieldToFuel()
		{
			ShieldGenerator emptiest = null;
			foreach (ShieldGenerator shield in ShieldGenerator.m_instances)
			{
				if (shield == null || shield.m_nview == null || !shield.m_nview.IsValid() || CityShields.ToAdd(shield.GetFuel(), shield.m_maxFuel) <= 0 || (emptiest != null && shield.GetFuel() >= emptiest.GetFuel()))
				{
					continue;
				}
				if (village.OwnsPiece(shield.transform.position) && IsFree(shield.m_nview) && !Avoided(shield.m_nview.GetZDO().m_uid) && !AvoidsWorkAt(shield.transform.position))
				{
					emptiest = shield;
				}
			}
			if (emptiest == null)
			{
				return(null);
			}
			int adding = Mathf.Min(CityShields.ToAdd(emptiest.GetFuel(), emptiest.m_maxFuel), CraftStock(CityShields.Fuel, UsableChests()));
			if (adding <= 0 || !ClaimObject(emptiest.m_nview))
			{
				return(null);
			}
			return(new ShieldFuelJob(this, emptiest, adding));
		}

		/// <summary>
		/// Fueling a shield generator - taking charred bones from the chests, walking to the generator, which the viking has
		/// claimed, and putting them in one at a time, the way a player does. What it doesn't put in goes back in a chest
		/// </summary>
		private class ShieldFuelJob : Job
		{
			private readonly ShieldGenerator shield;
			private readonly int boneCount;
			private readonly CraftFetch fetch;
			private bool fetching = true;
			private int added;
			private float feedAt;
			private float nextRenew;
			private float nextEnemyCheck;

			/// <summary>
			/// Makes the job, with the generator already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The generator</param>
			/// <param name="count">How many bones it puts in</param>
			public ShieldFuelJob(VillageLife owner, ShieldGenerator target, int count) : base(owner)
			{
				shield = target;
				boneCount = count;
				fetch = new CraftFetch(owner);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, and how much it has put in</returns>
			public override string Describe()
			{
				return("Fueling the shield generator (" + added + "/" + boneCount + ")");
			}

			/// <summary>
			/// Fetches the bones, then walks to the generator and puts them in
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's full, the viking has no more bones, can't get to it or leaves it for an enemy near
			/// it</returns>
			public override bool Tick(float dt)
			{
				if (shield == null || shield.m_nview == null || !shield.m_nview.IsValid() || life.DropsWorkAt(shield.transform.position, ref nextEnemyCheck))
				{
					life.ai.StopMoving();
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.ClaimObject(shield.m_nview);
				}
				if (fetching)
				{
					int needed = boneCount - life.CarriedCraft(CityShields.Fuel);
					if (needed > 0 && !fetch.Tick(dt, CityShields.Fuel, needed))
					{
						return(false);
					}
					fetching = false;
				}
				if (added >= boneCount || life.CarriedCraft(CityShields.Fuel) <= 0 || CityShields.ToAdd(shield.GetFuel(), shield.m_maxFuel) <= 0)
				{
					return(true);
				}
				Vector3 spot = ((shield.m_addFuelSwitch != null) ? shield.m_addFuelSwitch.transform.position : shield.transform.position);
				if (!life.WalkToReach(dt, shield.gameObject, spot, SmelterReach))
				{
					if (!life.moveFailed)
					{
						return(false);
					}
					life.moveFailed = false;
					life.Avoid(shield.m_nview);
					return(true);
				}
				life.Face(spot);
				if (Time.time < feedAt)
				{
					return(false);
				}
				feedAt = Time.time + FeedInterval;
				VikingPoses.Interact(life.humanoid);
				if (life.UseOneCraft(CityShields.Fuel))
				{
					shield.m_nview.InvokeRPC("RPC_AddFuel");
					added++;
				}
				return(false);
			}

			/// <summary>
			/// Lets go of the generator, noting what the viking put in, and carries what it didn't back to a chest
			/// </summary>
			public override void End()
			{
				if (shield != null && shield.m_nview != null)
				{
					life.ReleaseObject(shield.m_nview);
				}
				if (added > 0)
				{
					TestLog.Count("Put in shield generators as fuel", CityShields.Fuel, added);
				}
				life.ReturnCraft();
			}
		}
	}
}
