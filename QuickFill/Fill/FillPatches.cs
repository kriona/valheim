using System;
using HarmonyLib;
using UnityEngine;

namespace QuickFill
{
	internal static class Fill
	{
		/// <summary>
		/// Whether the configured modifier key, or its other side for Ctrl, Shift, Alt and Command, is held
		/// </summary>
		/// <returns>True when the modifier is held</returns>
		public static bool IsModifierHeld()
		{
			KeyCode key = Plugin.ModifierKey.Value.MainKey;
			if (key == KeyCode.None)
			{
				return(false);
			}
			KeyCode otherSide = GetOtherSide(key);
			return(ZInput.GetKey(key, false) || (otherSide != KeyCode.None && ZInput.GetKey(otherSide, false)));
		}

		/// <summary>
		/// The matching key on the other side of the keyboard for a left or right modifier key
		/// </summary>
		/// <param name="key">The key to match</param>
		/// <returns>The other side's key, or KeyCode.None if the key has no other side</returns>
		private static KeyCode GetOtherSide(KeyCode key)
		{
			switch (key)
			{
				case KeyCode.LeftControl:
					return(KeyCode.RightControl);
				case KeyCode.RightControl:
					return(KeyCode.LeftControl);
				case KeyCode.LeftShift:
					return(KeyCode.RightShift);
				case KeyCode.RightShift:
					return(KeyCode.LeftShift);
				case KeyCode.LeftAlt:
					return(KeyCode.RightAlt);
				case KeyCode.RightAlt:
					return(KeyCode.LeftAlt);
				case KeyCode.LeftCommand:
					return(KeyCode.RightCommand);
				case KeyCode.RightCommand:
					return(KeyCode.LeftCommand);
				default:
					return(KeyCode.None);
			}
		}

		/// <summary>
		/// The name of the modifier key as shown in hover text, with left and right modifiers shortened to one name
		/// </summary>
		/// <returns>The key's display name</returns>
		public static string GetModifierName()
		{
			KeyCode key = Plugin.ModifierKey.Value.MainKey;
			switch (key)
			{
				case KeyCode.LeftControl:
				case KeyCode.RightControl:
					return("Ctrl");
				case KeyCode.LeftShift:
				case KeyCode.RightShift:
					return("Shift");
				case KeyCode.LeftAlt:
				case KeyCode.RightAlt:
					return("Alt");
				case KeyCode.LeftCommand:
				case KeyCode.RightCommand:
					return("Cmd");
				default:
					return(key.ToString());
			}
		}

		/// <summary>
		/// Runs addOne up to count times, stopping at the first failure - with the station's effects and the game's log
		/// lines only for the first item, since making a set of them for each item stalls the game for a moment
		/// </summary>
		/// <remarks>
		/// This only quiets a station this game owns, where each item is added before addOne returns. Another player's
		/// game makes the effects for the stations it owns
		/// </remarks>
		/// <param name="addOne">Adds a single item, returning whether it was added</param>
		/// <param name="count">Most items to add</param>
		/// <param name="effects">The effects the station makes for each item added</param>
		/// <returns>Whether at least one item was added</returns>
		public static bool Repeat(Func<bool> addOne, int count, EffectList effects)
		{
			if (count <= 0 || !addOne())
			{
				return(false);
			}
			EffectList.EffectData[] shown = effects.m_effectPrefabs;
			LogType logged = Debug.unityLogger.filterLogType;
			try
			{
				effects.m_effectPrefabs = Array.Empty<EffectList.EffectData>();
				if (logged == LogType.Log)
				{
					// Warnings and errors are still logged
					Debug.unityLogger.filterLogType = LogType.Warning;
				}
				for (int i = 1; i < count; i++)
				{
					if (!addOne())
					{
						break;
					}
				}
			}
			finally
			{
				effects.m_effectPrefabs = shown;
				Debug.unityLogger.filterLogType = logged;
			}
			return(true);
		}
	}

	/// <summary>
	/// Modifier + E on the ore / fuel switch of a smelter, kiln, blast furnace, etc. or the fuel switch of an oven or
	/// shield generator fills it
	/// </summary>
	/// <remarks>
	/// Free space is measured before adding anything because the station's state only updates once its owner
	/// handles each RPC - when another player owns it, the per-item "full" check would see stale values
	/// </remarks>
	[HarmonyPatch(typeof(Switch), nameof(Switch.Interact))]
	public static class SwitchInteractPatch
	{
		/// <summary>
		/// Fills the station when the modifier key is held on a fillable switch that has space
		/// </summary>
		/// <param name="__instance">The switch being used</param>
		/// <param name="character">The character using it</param>
		/// <param name="hold">Whether the use key is being held down rather than pressed</param>
		/// <param name="__result">Set to whether anything was added when the fill runs</param>
		/// <returns>False to skip the game's single-item interact when the fill runs</returns>
		private static bool Prefix(Switch __instance, Humanoid character, bool hold, ref bool __result)
		{
			if (hold || __instance.m_onUse == null || !Fill.IsModifierHeld())
			{
				return(true);
			}
			int space = GetSpace(__instance, out EffectList effects);
			if (space <= 0)
			{
				return(true);
			}
			__result = Fill.Repeat(() => __instance.m_onUse(__instance, character, null), space, effects);
			return(false);
		}

		/// <summary>
		/// How many more items the station behind this switch accepts, or 0 if it isn't a fillable switch
		/// </summary>
		/// <param name="sw">The switch being used</param>
		/// <param name="effects">Set to the effects the station makes for each item added, or null if it isn't a
		/// fillable switch</param>
		/// <returns>The number of items that fit</returns>
		private static int GetSpace(Switch sw, out EffectList effects)
		{
			effects = null;
			Smelter smelter = sw.GetComponentInParent<Smelter>();
			if (smelter != null)
			{
				if (!smelter.m_nview.IsValid())
				{
					return(0);
				}
				if (sw == smelter.m_addOreSwitch)
				{
					effects = smelter.m_oreAddedEffects;
					return(smelter.m_maxOre - smelter.GetQueueSize());
				}
				if (sw == smelter.m_addWoodSwitch)
				{
					effects = smelter.m_fuelAddedEffects;
					return(Mathf.FloorToInt(smelter.m_maxFuel - smelter.GetFuel()));
				}
				return(0);
			}
			CookingStation station = sw.GetComponentInParent<CookingStation>();
			if (station != null && station.m_nview.IsValid() && sw == station.m_addFuelSwitch)
			{
				effects = station.m_fuelAddedEffects;
				return(Mathf.FloorToInt(station.m_maxFuel - station.GetFuel()));
			}
			ShieldGenerator generator = sw.GetComponentInParent<ShieldGenerator>();
			if (generator != null && generator.m_nview.IsValid() && sw == generator.m_addFuelSwitch)
			{
				effects = generator.m_fuelAddedEffects;
				return(Mathf.FloorToInt(generator.m_maxFuel - generator.GetFuel()));
			}
			return(0);
		}
	}

	/// <summary>
	/// Modifier + E on a campfire, bonfire, hearth, torch, etc. adds fuel until it is full
	/// </summary>
	/// <remarks>
	/// The fill runs the game's Interact with alt set, which is the path that adds fuel - without alt, fires that
	/// can be turned off are toggled instead
	/// </remarks>
	[HarmonyPatch(typeof(Fireplace), nameof(Fireplace.Interact))]
	public static class FireplaceInteractPatch
	{
		/// <summary>
		/// Set while filling so the repeated Interact calls run the game's original single-fuel logic
		/// </summary>
		private static bool filling;

		/// <summary>
		/// Adds fuel until the fire is full when the modifier key is held
		/// </summary>
		/// <param name="__instance">The fire being used</param>
		/// <param name="user">The character using it</param>
		/// <param name="hold">Whether the use key is being held down rather than pressed</param>
		/// <param name="alt">Whether the alternate action is used, set when the modifier key is held</param>
		/// <param name="__result">Set to whether any fuel was added when the fill runs</param>
		/// <returns>False to skip the game's single-fuel interact when the fill runs</returns>
		private static bool Prefix(Fireplace __instance, Humanoid user, bool hold, ref bool alt, ref bool __result)
		{
			if (filling || hold || !Fill.IsModifierHeld())
			{
				return(true);
			}
			// Keeps modifier + E on a full fire from turning it off
			alt = true;
			if (!__instance.m_canRefill || __instance.m_infiniteFuel || !__instance.m_nview.IsValid())
			{
				return(true);
			}
			float fuel = __instance.m_nview.GetZDO().GetFloat(ZDOVars.s_fuel);
			int space = Mathf.FloorToInt(__instance.m_maxFuel) - Mathf.CeilToInt(fuel);
			if (space <= 0)
			{
				return(true);
			}
			filling = true;
			try
			{
				__result = Fill.Repeat(() => __instance.Interact(user, false, true), space, __instance.m_fuelAddedEffects);
			}
			finally
			{
				filling = false;
			}
			return(false);
		}
	}
}
