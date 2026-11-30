using HarmonyLib;
using Kriona.Shared;

namespace TorchChores.Fuel
{
	/// <summary>
	/// Keeps track of each chest as it loads, so the fuel chests among them can be found without searching the scene
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.Awake))]
	[KeepPatched]
	public static class ContainerAwakePatch
	{
		/// <summary>
		/// Adds a chest with a ZDO to the loaded chests
		/// </summary>
		/// <param name="__instance">The chest waking up</param>
		private static void Postfix(Container __instance)
		{
			if (__instance.m_nview != null && __instance.m_nview.GetZDO() != null)
			{
				FuelChest.Loaded.Add(__instance);
			}
		}
	}

	/// <summary>
	/// Keeps track of each fire as it loads, so the fires to fill can be found without searching the scene
	/// </summary>
	[HarmonyPatch(typeof(Fireplace), nameof(Fireplace.Awake))]
	[KeepPatched]
	public static class FireplaceAwakePatch
	{
		/// <summary>
		/// Adds a fire with a ZDO to the loaded fires
		/// </summary>
		/// <param name="__instance">The fire waking up</param>
		private static void Postfix(Fireplace __instance)
		{
			if (__instance.m_nview != null && __instance.m_nview.GetZDO() != null)
			{
				Refuel.Fires.Add(__instance);
			}
		}
	}

	/// <summary>
	/// Keeps track of each cooking station as it loads, so the ovens among them that burn fuel can be filled without
	/// searching the scene
	/// </summary>
	[HarmonyPatch(typeof(CookingStation), nameof(CookingStation.Awake))]
	[KeepPatched]
	public static class CookingStationAwakePatch
	{
		/// <summary>
		/// Adds a cooking station that burns fuel and has a ZDO to the loaded fires
		/// </summary>
		/// <param name="__instance">The cooking station waking up</param>
		private static void Postfix(CookingStation __instance)
		{
			if (__instance.m_useFuel && __instance.m_nview != null && __instance.m_nview.GetZDO() != null)
			{
				Refuel.Fires.Add(__instance);
			}
		}
	}

	/// <summary>
	/// Shows whether a chest is a fuel chest, and the key that changes it, in the chest's hover text
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.GetHoverText))]
	public static class ContainerHoverTextPatch
	{
		/// <summary>
		/// Appends the fuel chest lines, unless a ward keeps the player out of the chest - the game then shows only
		/// its name
		/// </summary>
		/// <param name="__instance">The chest being hovered</param>
		/// <param name="__result">The hover text built by the game</param>
		private static void Postfix(Container __instance, ref string __result)
		{
			if (!FuelChest.CanBeFuelChest(__instance) || (__instance.m_checkGuardStone && !PrivateArea.CheckAccess(__instance.transform.position, 0f, false)))
			{
				return;
			}
			__result += FuelChest.HoverLines(__instance);
		}
	}

	/// <summary>
	/// Listens for other players' fire claims in each world
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class FireClaimsRegisterPatch
	{
		/// <summary>
		/// Registers the claim RPC once the world's routed RPC is up
		/// </summary>
		private static void Postfix()
		{
			FireClaims.Register();
		}
	}

	/// <summary>
	/// Keeps the reply to a request for a chest sent by ChestHandoff from opening the chest or saying it's in use -
	/// also while the mod is off, for a reply to a request sent before
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.RPC_OpenResponse))]
	[KeepPatched]
	public static class ContainerOpenResponsePatch
	{
		/// <summary>
		/// Skips the game's reply handling when the request was sent by ChestHandoff
		/// </summary>
		/// <param name="__instance">The chest replied about</param>
		/// <param name="granted">Whether the owner handed it over</param>
		/// <returns>False to skip the game's reply handling</returns>
		private static bool Prefix(Container __instance, bool granted)
		{
			return(!ChestHandoff.OnReply(__instance, granted));
		}
	}

	/// <summary>
	/// Lets a chest the player opens themselves open, even while ChestHandoff is waiting for a reply about it
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.Interact))]
	public static class ContainerInteractPatch
	{
		/// <summary>
		/// Hands the reply back to the game
		/// </summary>
		/// <param name="__instance">The chest being opened</param>
		/// <param name="hold">Whether the use key is being held down, which doesn't open the chest</param>
		private static void Postfix(Container __instance, bool hold)
		{
			if (!hold)
			{
				ChestHandoff.Release(__instance);
			}
		}
	}

	/// <summary>
	/// Pressing the fuel chest key on a chest doesn't use the Forsaken Power when the two are on the same key
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.StartGuardianPower))]
	public static class GuardianPowerPatch
	{
		/// <summary>
		/// Skips the power when the local player pressed the fuel chest key while looking at a chest
		/// </summary>
		/// <param name="__instance">The player using the power</param>
		/// <param name="__result">Set to false when the power is skipped</param>
		/// <returns>False to skip the power</returns>
		private static bool Prefix(Player __instance, ref bool __result)
		{
			if (__instance != Player.m_localPlayer || !Plugin.IsFuelChestKeyDown() || FuelChest.GetHovered(__instance) == null)
			{
				return(true);
			}
			__result = false;
			return(false);
		}
	}
}
