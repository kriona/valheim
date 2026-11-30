using System.Collections.Generic;
using UnityEngine;

namespace TorchChores.Fuel
{
	/// <summary>
	/// Claims a fire for a few seconds among the players with the mod before filling it, so only one of them fills a
	/// fire at a time
	/// </summary>
	/// <remarks>
	/// Two players filling the same fire at once would each add what it was missing, and the fire would throw away what
	/// didn't fit. A player about to fill a fire tells every other player, waits Settle seconds for anyone who claimed
	/// it at the same moment, and fills it only when no one else got there first - when two claims cross, the one from
	/// the lower peer ID keeps it on both sides. Everyone else leaves the fire alone for Life seconds after a claim,
	/// long enough for the fuel added to reach them. Players without the mod ignore the claim, since their game has no
	/// handler for it. The fire itself stays with its owner, who adds the fuel through the game's own RPC - taking it
	/// over without the owner's say would let a change the owner sent first replace the fuel added
	/// </remarks>
	internal static class FireClaims
	{
		/// <summary>
		/// The routed RPC sent to everyone with the ZDOID of the fire being claimed
		/// </summary>
		private const string ClaimRpc = "kriona.TorchChores.claimFire";

		/// <summary>
		/// Seconds a claim waits for a crossing one before filling the fire
		/// </summary>
		private const float Settle = 2f;

		/// <summary>
		/// Seconds a fire is left alone after anyone claimed it
		/// </summary>
		private const float Life = 10f;

		/// <summary>
		/// A claim sent from here, with the fire or oven (a Fireplace or CookingStation) and its owner when the claim went
		/// out
		/// </summary>
		private class Claim
		{
			public MonoBehaviour Fire;
			public long Owner;
			public float SentTime;
		}

		/// <summary>
		/// The claims sent from here waiting to fill their fire, by the fire's ZDOID
		/// </summary>
		private static readonly Dictionary<ZDOID, Claim> waiting = new Dictionary<ZDOID, Claim>();

		/// <summary>
		/// When each fire was last claimed, by anyone, by its ZDOID
		/// </summary>
		private static readonly Dictionary<ZDOID, float> claimed = new Dictionary<ZDOID, float>();

		private static readonly List<ZDOID> done = new List<ZDOID>();

		/// <summary>
		/// Registers the claim RPC with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			if (ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.Register<ZDOID>(ClaimRpc, OnClaim);
			}
		}

		/// <summary>
		/// Whether the local game is the only one in the world, so no one else could fill a fire
		/// </summary>
		/// <returns>True with no other players or server connected</returns>
		public static bool IsAlone()
		{
			return(ZNet.instance == null || ZNet.instance.GetPeers().Count == 0);
		}

		/// <summary>
		/// Whether anyone claimed a fire too recently for it to be claimed again
		/// </summary>
		/// <param name="fire">The fire's ZDOID</param>
		/// <returns>True while the fire is claimed or waiting to be filled from here</returns>
		public static bool IsClaimed(ZDOID fire)
		{
			return(waiting.ContainsKey(fire) || (claimed.TryGetValue(fire, out float time) && Time.time - time < Life));
		}

		/// <summary>
		/// Claims a fire, telling everyone else to leave it alone - Update fills it once the claim has settled
		/// </summary>
		/// <param name="fire">The Fireplace or CookingStation to claim</param>
		public static void Send(MonoBehaviour fire)
		{
			ZDO zdo = Burners.View(fire).GetZDO();
			if (IsClaimed(zdo.m_uid))
			{
				return;
			}
			Claim claim = new Claim();
			claim.Fire = fire;
			claim.Owner = zdo.GetOwner();
			claim.SentTime = Time.time;
			waiting[zdo.m_uid] = claim;
			claimed[zdo.m_uid] = Time.time;
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, ClaimRpc, zdo.m_uid);
		}

		/// <summary>
		/// Leaves a fire another player claimed alone, giving up a claim from here that crossed it unless this peer's ID
		/// is the lower
		/// </summary>
		/// <param name="sender">The claiming player's peer ID</param>
		/// <param name="fire">The fire's ZDOID</param>
		private static void OnClaim(long sender, ZDOID fire)
		{
			long self = ZDOMan.GetSessionID();
			if (sender == self)
			{
				return;
			}
			if (waiting.ContainsKey(fire))
			{
				if (KeepsClaim(self, sender))
				{
					return;
				}
				waiting.Remove(fire);
			}
			claimed[fire] = Time.time;
		}

		/// <summary>
		/// Which of two crossing claims keeps the fire, the same on both sides
		/// </summary>
		/// <param name="self">This peer's ID</param>
		/// <param name="other">The other claimant's peer ID</param>
		/// <returns>True when this peer keeps it</returns>
		internal static bool KeepsClaim(long self, long other)
		{
			return(self < other);
		}

		/// <summary>
		/// Fills the fires whose claims have settled, dropping those whose fire was unloaded or changed owner while
		/// waiting, and forgets claims that have run out
		/// </summary>
		public static void Update()
		{
			done.Clear();
			foreach (KeyValuePair<ZDOID, Claim> claim in waiting)
			{
				if (Time.time - claim.Value.SentTime >= Settle)
				{
					done.Add(claim.Key);
				}
			}
			foreach (ZDOID id in done)
			{
				Claim claim = waiting[id];
				waiting.Remove(id);
				MonoBehaviour fire = claim.Fire;
				ZNetView nview = ((fire != null) ? Burners.View(fire) : null);
				// A new owner might not have the fuel the old one was sent yet, so a fire that changed hands waits for
				// the next round
				if (nview != null && nview.IsValid() && nview.GetZDO().GetOwner() == claim.Owner)
				{
					Refuel.FillNow(fire);
				}
			}
			done.Clear();
			foreach (KeyValuePair<ZDOID, float> claim in claimed)
			{
				if (Time.time - claim.Value >= Life)
				{
					done.Add(claim.Key);
				}
			}
			foreach (ZDOID id in done)
			{
				claimed.Remove(id);
			}
		}
	}
}
