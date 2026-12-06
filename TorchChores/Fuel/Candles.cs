using System.Collections.Generic;
using Kriona.Shared;
using TorchChores.Config;
using UnityEngine;

namespace TorchChores.Fuel
{
	/// <summary>
	/// The candles - pieces that burn fuel and can be turned on and off but that the game doesn't let a player refill,
	/// like the resin candle - which Refill Candles lets a player refill by hand and fuel chests fill, while it and the
	/// mod are both on
	/// </summary>
	/// <remarks>
	/// A candle is made refillable by turning on its Fireplace's own refill switch, on its prefab, which new candles copy,
	/// and on every candle loaded, and turned back off along with the setting or the mod. Each prefab is judged the first
	/// time it's seen, before it's changed, so changing it never makes it look like a fire that was always refillable
	/// </remarks>
	internal static class Candles
	{
		/// <summary>
		/// The name of every prefab already judged, candle or not
		/// </summary>
		private static readonly HashSet<string> judged = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// The candles' prefab names, and the hashes of those names as a candle's ZDO keeps them
		/// </summary>
		private static readonly HashSet<string> names = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
		private static readonly HashSet<int> hashes = new HashSet<int>();

		/// <summary>
		/// The candles' prefabs' fires
		/// </summary>
		private static readonly List<Fireplace> prefabFires = new List<Fireplace>();

		/// <summary>
		/// Finds the candles among a scene's prefabs, judging only those not judged before
		/// </summary>
		/// <param name="scene">The scene holding the game's prefabs, with any other mod's</param>
		public static void Scan(ZNetScene scene)
		{
			foreach (GameObject prefab in scene.m_prefabs)
			{
				if (prefab == null || !judged.Add(prefab.name))
				{
					continue;
				}
				Fireplace fire = prefab.GetComponentInChildren<Fireplace>(true);
				if (fire != null && IsLocked(prefab.GetComponent<Piece>() != null, fire.m_canTurnOff, fire.m_canRefill, fire.m_infiniteFuel, fire.m_fuelItem != null))
				{
					names.Add(prefab.name);
					hashes.Add(prefab.name.GetStableHashCode());
					prefabFires.Add(fire);
				}
			}
		}

		/// <summary>
		/// Checks whether a fire is a candle - a piece that burns a fuel and can be turned on and off, but can't be
		/// refilled
		/// </summary>
		/// <param name="isPiece">Whether it's a piece a player builds</param>
		/// <param name="canTurnOff">Whether it can be turned on and off</param>
		/// <param name="canRefill">Whether the game lets a player refill it</param>
		/// <param name="infiniteFuel">Whether it burns without fuel</param>
		/// <param name="hasFuel">Whether it has a fuel item</param>
		/// <returns>True when it's a candle</returns>
		internal static bool IsLocked(bool isPiece, bool canTurnOff, bool canRefill, bool infiniteFuel, bool hasFuel)
		{
			return(isPiece && canTurnOff && !canRefill && !infiniteFuel && hasFuel);
		}

		/// <summary>
		/// Checks whether a prefab is a candle
		/// </summary>
		/// <param name="prefabName">The prefab's name</param>
		/// <returns>True when it is</returns>
		public static bool IsCandle(string prefabName)
		{
			return(names.Contains(prefabName));
		}

		/// <summary>
		/// Checks whether a loaded fire is a candle that can be refilled now, with Refill Candles and the mod both on
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <returns>True when it is</returns>
		public static bool IsRefillable(Fireplace fire)
		{
			return(Refilling() && fire.m_nview != null && fire.m_nview.IsValid() && hashes.Contains(fire.m_nview.GetZDO().GetPrefab()));
		}

		/// <summary>
		/// Checks whether candles are to be refillable - Refill Candles and the mod both on
		/// </summary>
		/// <returns>True when they are</returns>
		private static bool Refilling()
		{
			return(ModSwitch.IsOn && FuelConfig.RefillCandles);
		}

		/// <summary>
		/// Lets the candles be refilled, or stops them, as Refill Candles and the mod say - their prefabs and every
		/// candle loaded
		/// </summary>
		public static void Apply()
		{
			bool refill = Refilling();
			foreach (Fireplace fire in prefabFires)
			{
				if (fire != null)
				{
					fire.m_canRefill = refill;
				}
			}
			foreach (Fireplace fire in Refuel.Fires)
			{
				if (fire != null && fire.m_nview != null && fire.m_nview.IsValid() && hashes.Contains(fire.m_nview.GetZDO().GetPrefab()))
				{
					fire.m_canRefill = refill;
				}
			}
		}
	}
}
