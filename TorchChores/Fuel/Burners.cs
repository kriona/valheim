using UnityEngine;

namespace TorchChores.Fuel
{
	/// <summary>
	/// The two kinds of thing fuel chests fill - fires (Fireplace: torches, sconces, braziers, campfires, hearths) and
	/// ovens (a CookingStation that burns fuel, like the stone oven) - and what each takes and how fuel goes into it
	/// </summary>
	internal static class Burners
	{
		/// <summary>
		/// Whether a fire or oven burns fuel that can be added to it
		/// </summary>
		/// <param name="burner">A Fireplace or CookingStation</param>
		/// <returns>True for one that takes fuel</returns>
		public static bool TakesFuel(MonoBehaviour burner)
		{
			if (burner is Fireplace fire)
			{
				return(fire.m_canRefill && !fire.m_infiniteFuel && fire.m_fuelItem != null);
			}
			if (burner is CookingStation oven)
			{
				return(oven.m_useFuel && oven.m_fuelItem != null);
			}
			return(false);
		}

		/// <summary>
		/// The fire or oven in a prefab that takes fuel
		/// </summary>
		/// <param name="prefab">A prefab from the scene</param>
		/// <returns>Its Fireplace or CookingStation, or null when it has neither that takes fuel</returns>
		public static MonoBehaviour Find(GameObject prefab)
		{
			Fireplace fire = prefab.GetComponentInChildren<Fireplace>(true);
			if (fire != null && TakesFuel(fire))
			{
				return(fire);
			}
			CookingStation oven = prefab.GetComponentInChildren<CookingStation>(true);
			if (oven != null && TakesFuel(oven))
			{
				return(oven);
			}
			return(null);
		}

		/// <summary>
		/// A fire's or oven's network view
		/// </summary>
		/// <param name="burner">A Fireplace or CookingStation</param>
		/// <returns>Its ZNetView, or null</returns>
		public static ZNetView View(MonoBehaviour burner)
		{
			if (burner is Fireplace fire)
			{
				return(fire.m_nview);
			}
			if (burner is CookingStation oven)
			{
				return(oven.m_nview);
			}
			return(null);
		}

		/// <summary>
		/// The fuel a fire or oven burns
		/// </summary>
		/// <param name="burner">A Fireplace or CookingStation that takes fuel</param>
		/// <returns>The fuel's item</returns>
		public static ItemDrop.ItemData Fuel(MonoBehaviour burner)
		{
			return(((burner is Fireplace fire) ? fire.m_fuelItem : ((CookingStation)burner).m_fuelItem).m_itemData);
		}

		/// <summary>
		/// The most fuel a fire or oven holds
		/// </summary>
		/// <param name="burner">A Fireplace or CookingStation</param>
		/// <returns>The amount</returns>
		public static float MaxFuel(MonoBehaviour burner)
		{
			return((burner is Fireplace fire) ? fire.m_maxFuel : ((CookingStation)burner).m_maxFuel);
		}

		/// <summary>
		/// The name in game of a fire or oven - its piece's, or its own when it isn't a built piece
		/// </summary>
		/// <param name="burner">A Fireplace or CookingStation</param>
		/// <returns>The name, as a localization token</returns>
		public static string Name(MonoBehaviour burner)
		{
			Piece piece = burner.GetComponentInParent<Piece>();
			if (piece != null)
			{
				return(piece.m_name);
			}
			return((burner is Fireplace fire) ? fire.m_name : ((CookingStation)burner).m_name);
		}

		/// <summary>
		/// Adds fuel to a fire or oven, with or without the sound and flare of fuel going in
		/// </summary>
		/// <remarks>
		/// A fire takes it in a single RPC_AddFuelAmount, which plays its fuel-added effects for everyone nearby, or
		/// when the local player owns it and the effects are turned off, the way Fireplace.RPC_AddFuelAmount adds it
		/// without them. An oven only takes a piece at a time through its RPC_AddFuel, so one owned elsewhere is sent a
		/// call per piece, and one the local player owns gets every piece at once the way CookingStation.RPC_AddFuel adds
		/// one, with its effects played once
		/// </remarks>
		/// <param name="burner">A Fireplace or CookingStation that takes fuel</param>
		/// <param name="amount">Pieces of fuel taken from the chests</param>
		/// <param name="effects">Whether the fuel-added effects play</param>
		public static void AddFuel(MonoBehaviour burner, int amount, bool effects)
		{
			if (burner is Fireplace fire)
			{
				AddFuel(fire, amount, effects);
			}
			else if (burner is CookingStation oven)
			{
				AddFuel(oven, amount, effects);
			}
		}

		/// <summary>
		/// Adds fuel to a fire
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="amount">Pieces of fuel</param>
		/// <param name="effects">Whether the fuel-added effects play</param>
		private static void AddFuel(Fireplace fire, int amount, bool effects)
		{
			ZNetView nview = fire.m_nview;
			if (effects || !nview.IsOwner())
			{
				nview.InvokeRPC("RPC_AddFuelAmount", (float)amount);
				return;
			}
			ZDO zdo = nview.GetZDO();
			zdo.Set(ZDOVars.s_fuel, Mathf.Clamp(zdo.GetFloat(ZDOVars.s_fuel) + amount, 0f, fire.m_maxFuel));
			fire.UpdateState();
		}

		/// <summary>
		/// Adds fuel to an oven
		/// </summary>
		/// <param name="oven">The oven</param>
		/// <param name="amount">Pieces of fuel</param>
		/// <param name="effects">Whether the fuel-added effects play</param>
		private static void AddFuel(CookingStation oven, int amount, bool effects)
		{
			ZNetView nview = oven.m_nview;
			if (!nview.IsOwner())
			{
				for (int i = 0; i < amount; i++)
				{
					nview.InvokeRPC("RPC_AddFuel");
				}
				return;
			}
			oven.SetFuel(oven.GetFuel() + amount);
			if (effects)
			{
				oven.m_fuelAddedEffects.Create(oven.transform.position, oven.transform.rotation, oven.transform);
			}
		}
	}
}
