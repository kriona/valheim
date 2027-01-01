using HarmonyLib;
using Kriona.Shared;
using UnityEngine;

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
				Refuel.Targets.Add(new FireTarget(__instance));
			}
		}
	}

	/// <summary>
	/// Keeps track of each shield generator as it loads, so those to fill can be found without searching the scene
	/// </summary>
	[HarmonyPatch(typeof(ShieldGenerator), nameof(ShieldGenerator.Start))]
	[KeepPatched]
	public static class ShieldGeneratorStartPatch
	{
		/// <summary>
		/// Adds a shield generator with a ZDO to the loaded ones
		/// </summary>
		/// <param name="__instance">The shield generator starting</param>
		private static void Postfix(ShieldGenerator __instance)
		{
			if (__instance.m_nview != null && __instance.m_nview.GetZDO() != null)
			{
				Refuel.Targets.Add(new ShieldTarget(__instance));
			}
		}
	}

	/// <summary>
	/// Keeps track of each ballista as it loads, so those to fill can be found without searching the scene
	/// </summary>
	[HarmonyPatch(typeof(Turret), nameof(Turret.Awake))]
	[KeepPatched]
	public static class TurretAwakePatch
	{
		/// <summary>
		/// Adds a ballista with a ZDO to the loaded ones
		/// </summary>
		/// <param name="__instance">The ballista waking up</param>
		private static void Postfix(Turret __instance)
		{
			if (__instance.m_nview != null && __instance.m_nview.GetZDO() != null)
			{
				Refuel.Targets.Add(new BallistaTarget(__instance));
			}
		}
	}

	/// <summary>
	/// Keeps track of each hot tub as it loads, so those to fill can be found without searching the scene
	/// </summary>
	[HarmonyPatch(typeof(Smelter), nameof(Smelter.Awake))]
	[KeepPatched]
	public static class SmelterAwakePatch
	{
		/// <summary>
		/// Adds a hot tub with a ZDO to the loaded ones, leaving out the stations that make something
		/// </summary>
		/// <param name="__instance">The hot tub or station waking up</param>
		private static void Postfix(Smelter __instance)
		{
			if (__instance.m_nview != null && __instance.m_nview.GetZDO() != null && HotTubTarget.IsHotTub(__instance))
			{
				Refuel.Targets.Add(new HotTubTarget(__instance));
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
	/// Shows a lit candle that can be refilled (see Candles) as both - the game's hover text for a refillable fire only
	/// offers its fuel, while pressing the use key still puts a lit candle out
	/// </summary>
	[HarmonyPatch(typeof(Fireplace), nameof(Fireplace.GetHoverText))]
	public static class CandleHoverTextPatch
	{
		/// <summary>
		/// Replaces the game's text for a lit candle that can be refilled with its fuel, putting it out on the use key and
		/// adding fuel from the hotbar - before any other mod adds to it
		/// </summary>
		/// <param name="__instance">The fire looked at</param>
		/// <param name="__result">The hover text</param>
		[HarmonyPriority(Priority.First)]
		private static void Postfix(Fireplace __instance, ref string __result)
		{
			if (!Candles.IsRefillable(__instance))
			{
				return;
			}
			float fuel = __instance.m_nview.GetZDO().GetFloat(ZDOVars.s_fuel);
			if (fuel <= 0f)
			{
				return;
			}
			string text = __instance.m_name + "\n( $piece_fire_fuel " + Mathf.Ceil(fuel) + "/" + (int)__instance.m_maxFuel + " )\n[<color=yellow><b>$KEY_Use</b></color>] $piece_use\n[<color=yellow><b>$KEY_HotbarUse</b></color>] $piece_useitem";
			__result = Localization.instance.Localize(text);
		}
	}
}
