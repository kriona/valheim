using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps vikings to the rule players play by in water - no attacking or swinging a tool while swimming with nothing
	/// under their feet, the way the game keeps a player from it (see Humanoid.EquipItem and Humanoid.UpdateEquipment) -
	/// unless a mod that lets players use their gear in water is on: Water Tools, or Use Equipment in Water, which it
	/// stands in for
	/// </summary>
	internal static class WaterTools
	{
		/// <summary>
		/// The mods' GUIDs, and the class holding Water Tools' switch, which its config file turns off without removing
		/// the mod
		/// </summary>
		private const string WaterToolsGuid = "LL.WaterTools";
		private const string UseEquipmentGuid = "com.lvh-it.valheim.useequipmentinwater";
		private const string SwitchClass = "LL.WaterTools.EquipmentPatches";
		private const string SwitchField = "Enabled";

		/// <summary>
		/// Whether the mods have been looked for, whether either is installed, and Water Tools' switch when it was found
		/// </summary>
		private static bool looked;
		private static bool installed;
		private static FieldInfo waterToolsSwitch;

		/// <summary>
		/// Checks whether a viking may attack or swing a tool where it is - always out of the water or with ground under
		/// it, and while it swims only when a mod lets players use their gear in water
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when it may</returns>
		public static bool MayUseGear(Character viking)
		{
			return(viking == null || !viking.IsSwimming() || viking.IsOnGround() || GearInWater());
		}

		/// <summary>
		/// Checks whether a mod lets players use their gear in water, looking for the mods the first time
		/// </summary>
		/// <returns>True when one does</returns>
		private static bool GearInWater()
		{
			if (!looked)
			{
				looked = true;
				Look();
			}
			if (waterToolsSwitch != null)
			{
				return(waterToolsSwitch.GetValue(null) is bool on && on);
			}
			return(installed);
		}

		/// <summary>
		/// Looks for the mods, and Water Tools' switch
		/// </summary>
		private static void Look()
		{
			if (Chainloader.PluginInfos.TryGetValue(WaterToolsGuid, out PluginInfo info) && info.Instance != null)
			{
				installed = true;
				System.Type patches = info.Instance.GetType().Assembly.GetType(SwitchClass);
				waterToolsSwitch = ((patches != null) ? AccessTools.Field(patches, SwitchField) : null);
				if (waterToolsSwitch != null && waterToolsSwitch.FieldType != typeof(bool))
				{
					waterToolsSwitch = null;
				}
			}
			else if (Chainloader.PluginInfos.TryGetValue(UseEquipmentGuid, out PluginInfo other) && other.Instance != null)
			{
				installed = true;
			}
			Plugin.Log.LogInfo((installed ? "Vikings use their gear in water while players can" : "Vikings don't attack or use tools while swimming, like players") + " - Water Tools " + ((info != null) ? "found" : "not found") + ((waterToolsSwitch != null) ? ", its switch read, " + ((waterToolsSwitch.GetValue(null) is bool on && on) ? "on" : "off") : ""));
		}
	}
}
