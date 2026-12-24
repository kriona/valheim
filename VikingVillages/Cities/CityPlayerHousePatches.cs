using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the local player from using a piece of a city's Player House they can't use until it's sold - its chests,
	/// beds, fires and lights, portals and workstations (see CityPlayerHouse.Locked)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.Interact))]
	public static class CityPlayerHouseInteractPatch
	{
		/// <summary>
		/// Says why instead of using it
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="go">What they use</param>
		/// <returns>False when they can't use it, so the game's use doesn't run</returns>
		private static bool Prefix(Player __instance, GameObject go)
		{
			if (__instance != Player.m_localPlayer || !CityPlayerHouse.Locked(go))
			{
				return(true);
			}
			CityPlayerHouse.Refuse(__instance);
			return(false);
		}
	}

	/// <summary>
	/// Keeps a player from using an item on a piece of a city's Player House they can't use until it's sold - fuel on a
	/// fire or light, ore on a smelter, meat on a cooking station, mead base on a fermenter
	/// </summary>
	[HarmonyPatch]
	public static class CityPlayerHouseUseItemPatch
	{
		/// <summary>
		/// Gets the uses of an item that the house's pieces take
		/// </summary>
		/// <returns>The methods</returns>
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(Fireplace), nameof(Fireplace.UseItem));
			yield return AccessTools.Method(typeof(CookingStation), nameof(CookingStation.UseItem));
			yield return AccessTools.Method(typeof(Fermenter), nameof(Fermenter.UseItem));
			yield return AccessTools.Method(typeof(Switch), nameof(Switch.UseItem));
		}

		/// <summary>
		/// Says why instead of using the item
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <param name="user">Who uses the item</param>
		/// <param name="__result">Whether the item was used</param>
		/// <returns>False when they can't use it, so the game's use doesn't run</returns>
		private static bool Prefix(Component __instance, Humanoid user, ref bool __result)
		{
			if (!(user is Player player) || player != Player.m_localPlayer || !CityPlayerHouse.Locked(__instance.gameObject))
			{
				return(true);
			}
			CityPlayerHouse.Refuse(player);
			__result = true;
			return(false);
		}
	}

	/// <summary>
	/// Keeps a player from going through a city's Player House's portal until the house is sold
	/// </summary>
	[HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.Teleport))]
	public static class CityPlayerHousePortalPatch
	{
		/// <summary>
		/// Says why instead of teleporting
		/// </summary>
		/// <param name="__instance">The portal</param>
		/// <param name="player">The player stepping into it</param>
		/// <returns>False when they can't go through it, so the game's teleport doesn't run</returns>
		private static bool Prefix(TeleportWorld __instance, Player player)
		{
			if (player == null || player != Player.m_localPlayer || !CityPlayerHouse.Locked(__instance.gameObject))
			{
				return(true);
			}
			CityPlayerHouse.Refuse(player);
			return(false);
		}
	}

	/// <summary>
	/// Names the portals of the Player Houses just sold as the server goes over the world's portals to join those of the
	/// same name (see CityPlayerHousePortals.NameSold)
	/// </summary>
	[HarmonyPatch(typeof(Game), nameof(Game.ConnectPortals))]
	public static class CityPlayerHousePortalNamePatch
	{
		/// <summary>
		/// Names them
		/// </summary>
		private static void Prefix()
		{
			CityPlayerHousePortals.NameSold();
		}
	}

	/// <summary>
	/// Shows only the name of a piece of a city's Player House the player can't use until it's sold, with why in place of
	/// its keys - ahead of the other hover text patches, so the debug lines still show
	/// </summary>
	[HarmonyPatch(typeof(Hud), nameof(Hud.UpdateCrosshair))]
	[HarmonyPriority(Priority.High)]
	public static class CityPlayerHouseHoverPatch
	{
		/// <summary>
		/// Puts why in place of the piece's keys
		/// </summary>
		/// <param name="__instance">The HUD</param>
		/// <param name="player">The local player</param>
		private static void Postfix(Hud __instance, Player player)
		{
			if (player == null || __instance.m_hoverName == null || !CityPlayerHouse.Locked(player.GetHoverObject()))
			{
				return;
			}
			string text = __instance.m_hoverName.text;
			int lineEnd = text.IndexOf('\n');
			string name = ((lineEnd >= 0) ? text.Substring(0, lineEnd) : text);
			__instance.m_hoverName.text = ((name.Length > 0) ? name + "\n" : "") + CityPlayerHouse.LockedNote;
		}
	}
}
