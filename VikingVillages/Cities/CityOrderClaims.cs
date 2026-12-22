using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The claims on a city's work orders (see CityWorkOrders), kept on its anchor's ZDO so they hold across every game
	/// - a Viking takes an order only while it holds the order's claim. The anchor's game claims for its own Vikings at
	/// once, and another game asks it by RPC and takes the order once the claim shows on the anchor. A Viking gives its
	/// claim back as its run ends (see GiveBack), and every claim it holds as it dies (see GiveBackAll). Otherwise a
	/// claim lasts ClaimSeconds, and taking the order again renews it, so a lost message leaves nothing stuck
	/// </summary>
	internal static class CityOrderClaims
	{
		/// <summary>
		/// On a city's anchor, the claims on its orders
		/// </summary>
		internal static readonly int ClaimsKey = "kriona.VikingVillages.cityOrderClaims".GetStableHashCode();

		/// <summary>
		/// The RPCs another game asks the anchor's game for a claim by, gives one back by, and gives back every claim of
		/// a Viking who died by
		/// </summary>
		private const string ClaimRpc = Plugin.PluginGuid + ".CityOrderClaim";
		private const string ReleaseRpc = Plugin.PluginGuid + ".CityOrderRelease";
		private const string ReleaseAllRpc = Plugin.PluginGuid + ".CityOrderReleaseAll";

		/// <summary>
		/// How long a claim lasts unless it's renewed, in seconds
		/// </summary>
		internal const float ClaimSeconds = 120f;

		/// <summary>
		/// One claim - the order's key (see CityWorkOrders.Order.Key), the Viking holding it and when it runs out, in
		/// world ticks
		/// </summary>
		internal struct Claim
		{
			public string Key;
			public ZDOID Viking;
			public long Until;
		}

		/// <summary>
		/// The claims each anchor held when they were last read, by the anchor's ZDO, with the ZDO's revision then
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<uint, List<Claim>>> read = new Dictionary<ZDOID, KeyValuePair<uint, List<Claim>>>();

		/// <summary>
		/// Registers the RPCs with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<ZDOID, string, ZDOID>(ClaimRpc, OnClaim);
			ZRoutedRpc.instance.Register<ZDOID, string, ZDOID>(ReleaseRpc, OnRelease);
			ZRoutedRpc.instance.Register<ZDOID, ZDOID>(ReleaseAllRpc, OnReleaseAll);
		}

		/// <summary>
		/// Writes claims for the anchor's ZDO
		/// </summary>
		/// <param name="claims">The claims</param>
		/// <returns>The bytes</returns>
		internal static byte[] Write(List<Claim> claims)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(claims.Count);
			foreach (Claim claim in claims)
			{
				pkg.Write(claim.Key);
				pkg.Write(claim.Viking);
				pkg.Write(claim.Until);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads claims written by Write
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The claims, none when there are none or they can't be read</returns>
		internal static List<Claim> Read(byte[] bytes)
		{
			List<Claim> claims = new List<Claim>();
			if (bytes == null || bytes.Length == 0)
			{
				return(claims);
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				int count = pkg.ReadInt();
				for (int i = 0; i < count; i++)
				{
					claims.Add(new Claim { Key = pkg.ReadString(), Viking = pkg.ReadZDOID(), Until = pkg.ReadLong() });
				}
			}
			catch (System.Exception)
			{
				claims.Clear();
			}
			return(claims);
		}

		/// <summary>
		/// Finds who holds an order's claim
		/// </summary>
		/// <param name="claims">The claims</param>
		/// <param name="key">The order's key</param>
		/// <param name="now">The world time, in ticks</param>
		/// <returns>The Viking, or ZDOID.None when no claim on it is still running</returns>
		internal static ZDOID Holder(List<Claim> claims, string key, long now)
		{
			foreach (Claim claim in claims)
			{
				if (claim.Key == key && claim.Until > now)
				{
					return(claim.Viking);
				}
			}
			return(ZDOID.None);
		}

		/// <summary>
		/// Gives a Viking an order's claim, or renews it, unless another holds it - dropping the claims that have run out
		/// </summary>
		/// <param name="claims">The claims, changed</param>
		/// <param name="key">The order's key</param>
		/// <param name="viking">The Viking</param>
		/// <param name="now">The world time, in ticks</param>
		/// <param name="until">When the claim runs out, in ticks</param>
		/// <returns>True when the Viking holds it now</returns>
		internal static bool Take(List<Claim> claims, string key, ZDOID viking, long now, long until)
		{
			ZDOID holder = Holder(claims, key, now);
			if (holder != ZDOID.None && holder != viking)
			{
				return(false);
			}
			claims.RemoveAll((Claim claim) => claim.Until <= now || claim.Key == key);
			claims.Add(new Claim { Key = key, Viking = viking, Until = until });
			return(true);
		}

		/// <summary>
		/// Gives back a Viking's claim on an order, leaving another Viking's alone
		/// </summary>
		/// <param name="claims">The claims, changed</param>
		/// <param name="key">The order's key</param>
		/// <param name="viking">The Viking</param>
		/// <returns>True when it held one, now given back</returns>
		internal static bool Give(List<Claim> claims, string key, ZDOID viking)
		{
			return(claims.RemoveAll((Claim claim) => claim.Key == key && claim.Viking == viking) > 0);
		}

		/// <summary>
		/// Gives back every claim a Viking holds, leaving other Vikings' alone
		/// </summary>
		/// <param name="claims">The claims, changed</param>
		/// <param name="viking">The Viking</param>
		/// <returns>True when it held any, now given back</returns>
		internal static bool GiveAll(List<Claim> claims, ZDOID viking)
		{
			return(claims.RemoveAll((Claim claim) => claim.Viking == viking) > 0);
		}

		/// <summary>
		/// Checks whether a claim is past half its time, so its holder asks to renew it
		/// </summary>
		/// <param name="until">When it runs out, in ticks</param>
		/// <param name="now">The world time, in ticks</param>
		/// <param name="claimTicks">How long a claim lasts, in ticks</param>
		/// <returns>True when it is</returns>
		internal static bool Renews(long until, long now, long claimTicks)
		{
			return(until - now < claimTicks / 2);
		}

		/// <summary>
		/// Checks whether claiming an order for a Viking writes its claim anew - when no claim on it is running, or the
		/// Viking's own is past half its time (see Renews), and never while another Viking's runs - so a Viking renewing
		/// its claim all through a run doesn't write the anchor or send a message each time
		/// </summary>
		/// <param name="claims">The claims</param>
		/// <param name="key">The order's key</param>
		/// <param name="viking">The Viking</param>
		/// <param name="now">The world time, in ticks</param>
		/// <param name="claimTicks">How long a claim lasts, in ticks</param>
		/// <returns>True when it does</returns>
		internal static bool Rewrites(List<Claim> claims, string key, ZDOID viking, long now, long claimTicks)
		{
			ZDOID holder = Holder(claims, key, now);
			if (holder == ZDOID.None)
			{
				return(true);
			}
			if (holder != viking)
			{
				return(false);
			}
			Claim held = claims.Find((Claim claim) => claim.Key == key && claim.Viking == viking && claim.Until > now);
			return(Renews(held.Until, now, claimTicks));
		}

		/// <summary>
		/// Claims an order for a Viking, or renews its claim (see Renew)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="order">The order</param>
		/// <param name="viking">The Viking's ZDO</param>
		/// <returns>True when the Viking holds the claim, false while another does or the anchor's game hasn't answered</returns>
		internal static bool TryClaim(Village village, CityWorkOrders.Order order, ZDOID viking)
		{
			return(Renew(village, order.Key(), viking));
		}

		/// <summary>
		/// Claims an order by its key for a Viking, or renews its claim - at once on the anchor's game, and otherwise by
		/// asking it - writing the claim only when it's due (see Rewrites). It goes by the key alone, so a Viking whose
		/// order closed partway through its run, as the run took what the order counted, keeps its claim until the run
		/// ends
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="key">The order's key (see CityWorkOrders.Order.Key)</param>
		/// <param name="viking">The Viking's ZDO</param>
		/// <returns>True when the Viking holds the claim, false while another does or the anchor's game hasn't answered</returns>
		internal static bool Renew(Village village, string key, ZDOID viking)
		{
			ZDO anchor = village.Zdo;
			long now = NetTime.Now();
			List<Claim> claims = Of(anchor);
			ZDOID holder = Holder(claims, key, now);
			if (holder != ZDOID.None && holder != viking)
			{
				return(false);
			}
			if (!Rewrites(claims, key, viking, now, NetTime.Ticks(ClaimSeconds)))
			{
				return(true);
			}
			if (anchor.IsOwner())
			{
				return(Apply(anchor, key, viking));
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(anchor.GetOwner(), ClaimRpc, anchor.m_uid, key, viking);
			return(holder == viking);
		}

		/// <summary>
		/// Gives back a Viking's claim on an order as its run ends - at once on the anchor's game, and otherwise by asking
		/// it, so another Viking can take the order without waiting for the claim to run out
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="key">The order's key (see CityWorkOrders.Order.Key)</param>
		/// <param name="viking">The Viking's ZDO</param>
		internal static void GiveBack(Village village, string key, ZDOID viking)
		{
			ZDO anchor = village.Zdo;
			if (anchor.IsOwner())
			{
				Release(anchor, key, viking);
				return;
			}
			if (Holder(Of(anchor), key, NetTime.Now()) == viking)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(anchor.GetOwner(), ReleaseRpc, anchor.m_uid, key, viking);
			}
		}

		/// <summary>
		/// Gives back a Viking's claim on the anchor's game (see Give), writing the claims to the anchor when it held one
		/// </summary>
		/// <param name="anchor">The anchor's ZDO, which this game owns</param>
		/// <param name="key">The order's key</param>
		/// <param name="viking">The Viking</param>
		private static void Release(ZDO anchor, string key, ZDOID viking)
		{
			List<Claim> claims = new List<Claim>(Of(anchor));
			if (Give(claims, key, viking))
			{
				anchor.Set(ClaimsKey, Write(claims));
			}
		}

		/// <summary>
		/// Gives back a claim another game's Viking is done with, when this game owns the anchor
		/// </summary>
		/// <param name="sender">The game asking</param>
		/// <param name="anchorId">The anchor's ZDO</param>
		/// <param name="key">The order's key</param>
		/// <param name="viking">The Viking</param>
		private static void OnRelease(long sender, ZDOID anchorId, string key, ZDOID viking)
		{
			ZDO anchor = ZDOMan.instance.GetZDO(anchorId);
			if (anchor != null && anchor.IsOwner())
			{
				Release(anchor, key, viking);
			}
		}

		/// <summary>
		/// Gives back every claim a Viking holds as it dies, so the orders it had are free at once - on the anchor's
		/// game directly, and otherwise by asking it
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="viking">The Viking's ZDO</param>
		internal static void GiveBackAll(Village village, ZDOID viking)
		{
			ZDO anchor = village.Zdo;
			if (anchor.IsOwner())
			{
				ReleaseAll(anchor, viking);
				return;
			}
			long now = NetTime.Now();
			if (Of(anchor).Exists((Claim claim) => claim.Viking == viking && claim.Until > now))
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(anchor.GetOwner(), ReleaseAllRpc, anchor.m_uid, viking);
			}
		}

		/// <summary>
		/// Gives back every claim a Viking holds on the anchor's game (see GiveAll), writing the claims to the anchor
		/// when it held any
		/// </summary>
		/// <param name="anchor">The anchor's ZDO, which this game owns</param>
		/// <param name="viking">The Viking</param>
		private static void ReleaseAll(ZDO anchor, ZDOID viking)
		{
			List<Claim> claims = new List<Claim>(Of(anchor));
			if (GiveAll(claims, viking))
			{
				anchor.Set(ClaimsKey, Write(claims));
			}
		}

		/// <summary>
		/// Gives back every claim of another game's Viking who died, when this game owns the anchor
		/// </summary>
		/// <param name="sender">The game asking</param>
		/// <param name="anchorId">The anchor's ZDO</param>
		/// <param name="viking">The Viking</param>
		private static void OnReleaseAll(long sender, ZDOID anchorId, ZDOID viking)
		{
			ZDO anchor = ZDOMan.instance.GetZDO(anchorId);
			if (anchor != null && anchor.IsOwner())
			{
				ReleaseAll(anchor, viking);
			}
		}

		/// <summary>
		/// Checks whether another Viking holds an order's claim
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="order">The order</param>
		/// <param name="viking">The Viking asking</param>
		/// <returns>True when another does</returns>
		internal static bool ClaimedByOther(Village village, CityWorkOrders.Order order, ZDOID viking)
		{
			ZDOID holder = Holder(Of(village.Zdo), order.Key(), NetTime.Now());
			return(holder != ZDOID.None && holder != viking);
		}

		/// <summary>
		/// Lists the claims on an anchor, read again only once its ZDO has changed
		/// </summary>
		/// <param name="anchor">The anchor's ZDO</param>
		/// <returns>The claims, only read</returns>
		internal static List<Claim> Of(ZDO anchor)
		{
			if (read.TryGetValue(anchor.m_uid, out KeyValuePair<uint, List<Claim>> known) && known.Key == anchor.DataRevision)
			{
				return(known.Value);
			}
			List<Claim> claims = Read(anchor.GetByteArray(ClaimsKey));
			read[anchor.m_uid] = new KeyValuePair<uint, List<Claim>>(anchor.DataRevision, claims);
			return(claims);
		}

		/// <summary>
		/// Gives a Viking an order's claim on the anchor's game (see Take), writing the claims to the anchor
		/// </summary>
		/// <param name="anchor">The anchor's ZDO, which this game owns</param>
		/// <param name="key">The order's key</param>
		/// <param name="viking">The Viking</param>
		/// <returns>True when the Viking holds it now</returns>
		private static bool Apply(ZDO anchor, string key, ZDOID viking)
		{
			long now = NetTime.Now();
			List<Claim> claims = new List<Claim>(Of(anchor));
			if (!Take(claims, key, viking, now, now + NetTime.Ticks(ClaimSeconds)))
			{
				return(false);
			}
			anchor.Set(ClaimsKey, Write(claims));
			return(true);
		}

		/// <summary>
		/// Answers another game asking for a claim, when this game owns the anchor
		/// </summary>
		/// <param name="sender">The game asking</param>
		/// <param name="anchorId">The anchor's ZDO</param>
		/// <param name="key">The order's key</param>
		/// <param name="viking">The Viking</param>
		private static void OnClaim(long sender, ZDOID anchorId, string key, ZDOID viking)
		{
			ZDO anchor = ZDOMan.instance.GetZDO(anchorId);
			if (anchor == null || !anchor.IsOwner())
			{
				return;
			}
			if (!Apply(anchor, key, viking))
			{
				TestLog.Count("City order claims refused, by order", key);
			}
		}

		/// <summary>
		/// Forgets the claims read as the world is left
		/// </summary>
		internal static void Forget()
		{
			read.Clear();
		}
	}
}
