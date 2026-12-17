using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Seeing to the village's fire before anything else but a fight once it's gone - building it back when it was
	/// destroyed, or stacking it with wood when it has burnt out
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often a viking looks at whether its village's fire is out, in seconds
		/// </summary>
		private const float FireOutCheckInterval = 3f;

		/// <summary>
		/// When the viking next looks at whether its village's fire is out, in Time.time seconds
		/// </summary>
		private float nextFireOutCheck;

		/// <summary>
		/// Checks whether a fire has burnt out - no fuel left in it - leaving out one that burns forever
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <returns>True when it has</returns>
		private static bool BurntOut(Fireplace fire)
		{
			ZNetView view = ((fire != null) ? fire.GetComponent<ZNetView>() : null);
			return(view != null && view.IsValid() && !fire.m_infiniteFuel && view.GetZDO().GetFloat(ZDOVars.s_fuel) <= 0f);
		}

		/// <summary>
		/// Finds the job that sees to the village's fire when it's out, every FireOutCheckInterval seconds - building it
		/// back with nothing when it was destroyed, with a hammer that works (see HasHammer) and unless a ward keeps the
		/// vikings from building there, or stacking it
		/// with wood when it has burnt out, while there's wood to get - unless it's filled from the chests, which relight
		/// it on their next round (see UpdateAutoFill). One viking at a time sees to it, and none that's
		/// asleep, already seeing to it, or at a job a raid can't take it from (see RaidCritical). The viking drops what
		/// it was doing for it, before claiming the fire, so its old job letting go of its claims doesn't let go of the
		/// fire
		/// </summary>
		/// <returns>The job, or null when the fire burns, or the viking leaves it to another</returns>
		private Job FindFireOutWork()
		{
			if (Time.time < nextFireOutCheck || village == null)
			{
				return(null);
			}
			nextFireOutCheck = Time.time + FireOutCheckInterval;
			if (job is RebuildJob || job is FuelJob || (job != null && job.Resting()) || inBed || RaidCritical())
			{
				return(null);
			}
			if (village.FireMissing(out PieceRecord record))
			{
				if (!HasHammer() || Warded(record.Position) || !WorkFree(RecordKey(record)) || !HasRebuildNeeds(record))
				{
					return(null);
				}
				Interrupt("the village's fire is gone");
				return(ClaimWork(RecordKey(record)) ? new RebuildJob(this, record, true) : null);
			}
			Fireplace fire = village.Fire();
			if (!BurntOut(fire) || !IsFree(fire.GetComponent<ZNetView>()) || FilledFromChests(fire))
			{
				return(null);
			}
			if (Time.time < noWoodUntil && CarriedWood() <= 0 && FindWoodChest() == null)
			{
				return(null);
			}
			Interrupt("the village's fire has burnt out");
			return(ClaimObject(fire.GetComponent<ZNetView>()) ? new FuelJob(this, fire) : null);
		}

		/// <summary>
		/// Checks whether no other viking working on it holds a piece or branch, without claiming it (see ClaimWork)
		/// </summary>
		/// <param name="key">The piece's or branch's ZDO, or where a missing piece stood</param>
		/// <returns>True when it's free</returns>
		private bool WorkFree(object key)
		{
			return(!(workClaims.TryGetValue(key, out VillageLife holder) && holder != null && holder != this && holder.job != null));
		}
	}
}
