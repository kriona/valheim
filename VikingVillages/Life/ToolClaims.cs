using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The tools vikings are on their way to take from a chest - one claim for each run to a chest (see
	/// VillageLife.ItemRun), naming the chest and the tool - so another viking counts that tool gone and doesn't walk to a
	/// chest whose last one is already spoken for. Claims are kept by this client only, as the vikings' work claims are,
	/// and run out unless renewed, so one left by a run that never let go can't hold a tool for good
	/// </summary>
	internal static class ToolClaims
	{
		/// <summary>
		/// How long a claim lasts unless it's renewed, in seconds - longer than the walk between a city's two farms
		/// </summary>
		internal const float ClaimTime = 240f;

		/// <summary>
		/// A claim - who's on its way, the viking it's for, the chest, the tool's prefab name, and when it runs out
		/// </summary>
		private struct Claim
		{
			public object Owner;
			public ZDOID Chest;
			public string Prefab;
			public float Until;
		}

		/// <summary>
		/// The claims, by who made them
		/// </summary>
		private static readonly Dictionary<object, Claim> claims = new Dictionary<object, Claim>();

		/// <summary>
		/// Claims one of a tool in a chest, or moves the claim to it, renewing it - dropping the claims that have run out
		/// </summary>
		/// <param name="claimant">Who's on its way, like the viking's run to the chest</param>
		/// <param name="owner">The viking it's for</param>
		/// <param name="chest">The chest's ZDO</param>
		/// <param name="prefab">The tool's prefab name</param>
		/// <param name="now">The time now, in seconds</param>
		internal static void Set(object claimant, object owner, ZDOID chest, string prefab, float now)
		{
			Prune(now);
			claims[claimant] = new Claim { Owner = owner, Chest = chest, Prefab = prefab, Until = now + ClaimTime };
		}

		/// <summary>
		/// Renews a claim, when there is one
		/// </summary>
		/// <param name="claimant">Who made it</param>
		/// <param name="now">The time now, in seconds</param>
		internal static void Renew(object claimant, float now)
		{
			if (claims.TryGetValue(claimant, out Claim claim))
			{
				claim.Until = now + ClaimTime;
				claims[claimant] = claim;
			}
		}

		/// <summary>
		/// Lets go of a claim, when there is one
		/// </summary>
		/// <param name="claimant">Who made it</param>
		internal static void Release(object claimant)
		{
			claims.Remove(claimant);
		}

		/// <summary>
		/// Counts the claims on a tool in a chest made for other vikings still at work, that haven't run out
		/// </summary>
		/// <param name="chest">The chest's ZDO</param>
		/// <param name="prefab">The tool's prefab name</param>
		/// <param name="me">The viking asking, whose own claims don't count</param>
		/// <param name="atWork">Whether the viking a claim is for is still at work, so its claim holds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>How many</returns>
		internal static int ClaimedByOthers(ZDOID chest, string prefab, object me, System.Predicate<object> atWork, float now)
		{
			int count = 0;
			foreach (Claim claim in claims.Values)
			{
				if (claim.Chest == chest && claim.Prefab == prefab && claim.Owner != me && claim.Until > now && atWork(claim.Owner))
				{
					count++;
				}
			}
			return(count);
		}

		/// <summary>
		/// Works out how many of a tool in a chest are free to take - those it holds less those others have claimed
		/// </summary>
		/// <param name="inChest">How many it holds</param>
		/// <param name="claimedByOthers">How many others have claimed</param>
		/// <returns>How many, never under 0</returns>
		internal static int Free(int inChest, int claimedByOthers)
		{
			return(System.Math.Max(0, inChest - claimedByOthers));
		}

		/// <summary>
		/// Drops every claim
		/// </summary>
		internal static void Clear()
		{
			claims.Clear();
		}

		/// <summary>
		/// Drops the claims that have run out
		/// </summary>
		/// <param name="now">The time now, in seconds</param>
		private static void Prune(float now)
		{
			List<object> gone = new List<object>();
			foreach (KeyValuePair<object, Claim> entry in claims)
			{
				if (entry.Value.Until <= now)
				{
					gone.Add(entry.Key);
				}
			}
			foreach (object claimant in gone)
			{
				claims.Remove(claimant);
			}
		}
	}
}
