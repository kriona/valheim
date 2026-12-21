using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Claims on things vikings work at or use, so no two go for the same one, released when the claimant is done or dead
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Claims a bed or fire for the viking in the object's ZDO, so no other viking takes it - renewing a claim it
		/// already holds
		/// </summary>
		/// <param name="view">The object</param>
		/// <returns>False when another viking holds it</returns>
		private bool ClaimObject(ZNetView view)
		{
			return(ClaimFor(view, nview.GetZDO().m_uid));
		}

		/// <summary>
		/// Claims a bed, chair or fire for a creature in the object's ZDO, so no viking takes it - renewing a claim it
		/// already holds. A Dvergr envoy claims the tavern chairs it sits in this way too (see EnvoyLife)
		/// </summary>
		/// <param name="view">The object</param>
		/// <param name="claimant">The ZDO of the creature claiming it</param>
		/// <returns>False when another holds it</returns>
		internal static bool ClaimFor(ZNetView view, ZDOID claimant)
		{
			if (!FreeFor(view, claimant))
			{
				return(false);
			}
			ZDO zdo = view.GetZDO();
			view.ClaimOwnership();
			zdo.Set(ClaimKey, claimant);
			zdo.Set(ClaimUntilKey, NetTime.Now() + NetTime.Ticks(ClaimTime));
			return(true);
		}

		/// <summary>
		/// Checks whether no other viking holds a bed, chair or fire
		/// </summary>
		/// <param name="view">The object</param>
		/// <returns>True when it's free</returns>
		private bool IsFree(ZNetView view)
		{
			return(FreeFor(view, nview.GetZDO().m_uid));
		}

		/// <summary>
		/// Checks whether no one but a creature holds a bed, chair or fire
		/// </summary>
		/// <param name="view">The object</param>
		/// <param name="claimant">The ZDO of the creature that would take it</param>
		/// <returns>True when it's free for it</returns>
		internal static bool FreeFor(ZNetView view, ZDOID claimant)
		{
			if (view == null || !view.IsValid())
			{
				return(false);
			}
			ZDO zdo = view.GetZDO();
			ZDOID holder = zdo.GetZDOID(ClaimKey);
			return(ClaimFree(holder, claimant, zdo.GetLong(ClaimUntilKey), NetTime.Now(), ClaimantAlive(holder)));
		}

		/// <summary>
		/// Checks whether a viking may take a bed, chair or fire from who holds its claim - when no one does, the
		/// viking does itself, the claim has run out or its holder has died
		/// </summary>
		/// <param name="holder">The ZDO of the viking holding the claim, or ZDOID.None</param>
		/// <param name="me">The viking's own ZDO</param>
		/// <param name="until">When the claim runs out, in world ticks</param>
		/// <param name="now">The world time, in ticks</param>
		/// <param name="alive">Whether the holder is still in the world</param>
		/// <returns>True when it's free for the viking</returns>
		internal static bool ClaimFree(ZDOID holder, ZDOID me, long until, long now, bool alive)
		{
			return(holder == ZDOID.None || holder == me || until <= now || !alive);
		}

		/// <summary>
		/// Lets go of the viking's claim on a bed or fire
		/// </summary>
		/// <param name="view">The object</param>
		private void ReleaseObject(ZNetView view)
		{
			if (nview != null && nview.IsValid())
			{
				ReleaseFor(view, nview.GetZDO().m_uid);
			}
		}

		/// <summary>
		/// Lets go of a creature's claim on a bed, chair or fire
		/// </summary>
		/// <param name="view">The object</param>
		/// <param name="claimant">The ZDO of the creature holding it</param>
		internal static void ReleaseFor(ZNetView view, ZDOID claimant)
		{
			if (view == null || !view.IsValid())
			{
				return;
			}
			ZDO zdo = view.GetZDO();
			if (zdo.GetZDOID(ClaimKey) == claimant)
			{
				view.ClaimOwnership();
				zdo.Set(ClaimKey, ZDOID.None);
				zdo.Set(ClaimUntilKey, 0L);
			}
		}

		/// <summary>
		/// Checks whether a viking holding a claim is still in the world - a viking whose ZDO is gone has died
		/// </summary>
		/// <param name="holder">The viking's ZDO</param>
		/// <returns>True when it's still there</returns>
		private static bool ClaimantAlive(ZDOID holder)
		{
			return(ZDOMan.instance == null || ZDOMan.instance.GetZDO(holder) != null);
		}

		/// <summary>
		/// A claim on a piece of work (see ClaimWork) - the viking holding it, and the job it holds it for, or null while
		/// it waits in the viking's pending claims for the job its look picks
		/// </summary>
		private sealed class WorkClaim
		{
			public VillageLife Life;
			public Job Job;
		}

		/// <summary>
		/// What this client's vikings have claimed to work on, by the piece's or branch's ZDO, where a missing piece
		/// stood or another key of the work's own, so two vikings don't work on the same one
		/// </summary>
		private static readonly Dictionary<object, WorkClaim> workClaims = new Dictionary<object, WorkClaim>();

		/// <summary>
		/// The claims the viking's look for work made this frame, for the job the look picks to take on as it's made
		/// (see Job), and the frame they were made in - a claim no job took on counts only until the frame ends
		/// </summary>
		private readonly List<object> pendingClaims = new List<object>();
		private int pendingFrame = -1;

		/// <summary>
		/// Checks whether a work claim counts - one held for a job while that job is the viking's, and one still pending
		/// while the look that made it goes on
		/// </summary>
		/// <param name="claimJob">The job the claim is held for, or null while it's pending</param>
		/// <param name="currentJob">The holder's job now, or null</param>
		/// <param name="pendingNow">Whether it's among the holder's pending claims of this frame</param>
		/// <returns>True when it does</returns>
		internal static bool ClaimCounts(object claimJob, object currentJob, bool pendingNow)
		{
			return((claimJob != null) ? claimJob == currentJob : pendingNow);
		}

		/// <summary>
		/// Gets the viking whose claim on a piece of work counts (see ClaimCounts)
		/// </summary>
		/// <param name="key">What's claimed</param>
		/// <returns>The viking, or null when no claim on it counts</returns>
		private static VillageLife ClaimHolder(object key)
		{
			if (!workClaims.TryGetValue(key, out WorkClaim claim) || claim.Life == null)
			{
				return(null);
			}
			VillageLife holder = claim.Life;
			bool pendingNow = (holder.pendingFrame == Time.frameCount && holder.pendingClaims.Contains(key));
			return(ClaimCounts(claim.Job, holder.job, pendingNow) ? holder : null);
		}

		/// <summary>
		/// Checks whether another viking holds a claim the viking would need (see ClaimWork)
		/// </summary>
		/// <param name="key">What's claimed</param>
		/// <returns>True when another holds it</returns>
		private bool HeldByOther(object key)
		{
			VillageLife holder = ClaimHolder(key);
			return(holder != null && holder != this);
		}

		/// <summary>
		/// Claims a piece of work for the viking among those this client's vikings work on. While a job is being carried
		/// on, like a wood run partway through fueling a fire, the claim is held for that job. Otherwise it waits in the
		/// viking's pending claims for the job its look for work picks, which takes it on as it's made
		/// </summary>
		/// <param name="key">What's claimed</param>
		/// <returns>False when another viking has claimed it</returns>
		private bool ClaimWork(object key)
		{
			if (tickingJob && job != null)
			{
				return(ClaimFor(key, job));
			}
			if (HeldByOther(key))
			{
				return(false);
			}
			StartPendingClaims();
			if (!pendingClaims.Contains(key))
			{
				pendingClaims.Add(key);
			}
			workClaims[key] = new WorkClaim { Life = this };
			return(true);
		}

		/// <summary>
		/// Claims a piece of work for one of the viking's jobs, adding it to the job's claims
		/// </summary>
		/// <param name="key">What's claimed</param>
		/// <param name="holder">The job it's held for</param>
		/// <returns>False when another viking has claimed it</returns>
		private bool ClaimFor(object key, Job holder)
		{
			if (HeldByOther(key))
			{
				return(false);
			}
			pendingClaims.Remove(key);
			workClaims[key] = new WorkClaim { Life = this, Job = holder };
			if (!holder.claims.Contains(key))
			{
				holder.claims.Add(key);
			}
			return(true);
		}

		/// <summary>
		/// Starts the frame's pending claims, letting go of those an earlier frame's look made that no job took on
		/// </summary>
		private void StartPendingClaims()
		{
			if (pendingFrame == Time.frameCount)
			{
				return;
			}
			foreach (object key in pendingClaims)
			{
				if (workClaims.TryGetValue(key, out WorkClaim claim) && claim.Life == this && claim.Job == null)
				{
					workClaims.Remove(key);
				}
			}
			pendingClaims.Clear();
			pendingFrame = Time.frameCount;
		}

		/// <summary>
		/// Hands the claims of this frame's look for work to the job being made for it
		/// </summary>
		/// <param name="holder">The job</param>
		private void TakePendingClaims(Job holder)
		{
			StartPendingClaims();
			foreach (object key in pendingClaims)
			{
				if (workClaims.TryGetValue(key, out WorkClaim claim) && claim.Life == this && claim.Job == null)
				{
					claim.Job = holder;
					holder.claims.Add(key);
				}
			}
			pendingClaims.Clear();
		}

		/// <summary>
		/// Lets go of a piece of work the viking claimed, pending or held for the job being carried on (see ClaimWork)
		/// </summary>
		/// <param name="key">What's claimed</param>
		private void ReleaseWork(object key)
		{
			if (workClaims.TryGetValue(key, out WorkClaim claim) && claim.Life == this && (claim.Job == null || claim.Job == job))
			{
				workClaims.Remove(key);
				if (claim.Job != null)
				{
					claim.Job.claims.Remove(key);
				}
			}
			pendingClaims.Remove(key);
		}

		/// <summary>
		/// Lets go of a piece of work held for one of the viking's jobs
		/// </summary>
		/// <param name="key">What's claimed</param>
		/// <param name="holder">The job it's held for</param>
		private void ReleaseFor(object key, Job holder)
		{
			if (workClaims.TryGetValue(key, out WorkClaim claim) && claim.Life == this && claim.Job == holder)
			{
				workClaims.Remove(key);
			}
			holder.claims.Remove(key);
		}

		/// <summary>
		/// Lets go of everything the viking claimed, as it unloads
		/// </summary>
		private void ReleaseWork()
		{
			List<object> held = new List<object>();
			foreach (KeyValuePair<object, WorkClaim> claim in workClaims)
			{
				if (claim.Value.Life == this || claim.Value.Life == null)
				{
					held.Add(claim.Key);
				}
			}
			foreach (object key in held)
			{
				workClaims.Remove(key);
			}
			pendingClaims.Clear();
		}

		/// <summary>
		/// The key a missing piece is claimed by - where it stood, to the nearest 10 centimeters
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>The key</returns>
		private static Vector3Int RecordKey(PieceRecord record)
		{
			return(Vector3Int.RoundToInt(record.Position * 10f));
		}
	}
}
