using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Merchant calling a wandering trader in their shop over to trade (see VillageLife.CityTraderDealJob) -
	/// noted on the trader's ZDO, so the trader's spot to stand at, a viking's or one of the game's Dvergr, is beside the
	/// Merchant until the call ends (see VillageLife.StallSpot and EnvoyLife.PartyStallSpot)
	/// </summary>
	internal static class CityTraderCall
	{
		/// <summary>
		/// On the trader, the Merchant calling it over, and until when in ZNet time ticks the call lasts
		/// </summary>
		private static readonly KeyValuePair<int, int> CalledByKey = ZDO.GetHashZDOID("kriona.VikingVillages.traderCalledBy");
		private static readonly int CalledUntilKey = "kriona.VikingVillages.traderCalledUntil".GetStableHashCode();

		/// <summary>
		/// How far from the Merchant the trader stands to trade with them, in meters
		/// </summary>
		internal const float Beside = 1.2f;

		/// <summary>
		/// Calls the trader over to the Merchant, on the trader's owner, for so long
		/// </summary>
		/// <param name="trader">The trader's ZDO</param>
		/// <param name="merchant">The Merchant's ZDO</param>
		/// <param name="seconds">How long the call lasts, in seconds</param>
		internal static void Call(ZDO trader, ZDOID merchant, float seconds)
		{
			trader.Set(CalledByKey, merchant);
			trader.Set(CalledUntilKey, NetTime.Now() + NetTime.Ticks(seconds));
		}

		/// <summary>
		/// Ends the trader's call, on its owner
		/// </summary>
		/// <param name="trader">The trader's ZDO</param>
		internal static void End(ZDO trader)
		{
			trader.Set(CalledByKey, ZDOID.None);
			trader.Set(CalledUntilKey, 0L);
		}

		/// <summary>
		/// Finds where a called trader stands - Beside from the Merchant calling it, on the side it comes from
		/// </summary>
		/// <param name="trader">The trader's ZDO</param>
		/// <param name="from">Where the trader is</param>
		/// <param name="spot">Set to where it stands</param>
		/// <returns>False when it isn't called, its call has run out or the Merchant isn't loaded</returns>
		internal static bool Spot(ZDO trader, Vector3 from, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (trader == null || NetTime.Now() >= trader.GetLong(CalledUntilKey, 0L))
			{
				return(false);
			}
			ZDOID id = trader.GetZDOID(CalledByKey);
			ZDO merchant = ((id != ZDOID.None && ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(id) : null);
			if (merchant == null)
			{
				return(false);
			}
			spot = SpotBeside(merchant.GetPosition(), from);
			return(true);
		}

		/// <summary>
		/// Works out the spot Beside from the Merchant toward where the trader is, level with the Merchant - or in front
		/// of the Merchant's spot when the trader is right on it
		/// </summary>
		/// <param name="merchant">Where the Merchant is</param>
		/// <param name="from">Where the trader is</param>
		/// <returns>The spot</returns>
		internal static Vector3 SpotBeside(Vector3 merchant, Vector3 from)
		{
			Vector3 way = from - merchant;
			way.y = 0f;
			way = ((way.sqrMagnitude > 0.0001f) ? way.normalized : Vector3.forward);
			return(merchant + way * Beside);
		}
	}
}
