using BepInEx.Bootstrap;
using BepInEx.Configuration;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has the vikings keep the fires, lights and ovens in their village filled the way Torch Chores keeps a player's
	/// filled from their fuel chests - with it installed and turned on, every one of the village's chests is a fuel chest
	/// to them (see VillageLife.UpdateAutoFill). Its settings are read from its config without using any of its types:
	/// whether it's on, its interval and whether filling plays the sound and flare of fuel going in. Its lines for each
	/// kind of fire are left out, since they say which fires a player's fuel chests fill, and the vikings keep every
	/// fire in their village burning
	/// </summary>
	internal static class TorchChores
	{
		/// <summary>
		/// Torch Chores' GUID
		/// </summary>
		private const string Guid = "kriona.TorchChores";

		/// <summary>
		/// The section and settings of Torch Chores' config that the vikings follow, as its config file names them
		/// </summary>
		private const string GeneralSection = "1 - General";
		private const string IntervalKey = "Interval";
		private const string FillEffectsKey = "Fill Effects";

		/// <summary>
		/// Torch Chores' interval when its config has none, and the shortest it allows, in seconds
		/// </summary>
		internal const float DefaultInterval = 10f;
		internal const float MinInterval = 1f;

		/// <summary>
		/// Whether Torch Chores has been looked for, and its config when it's installed, or null
		/// </summary>
		private static bool looked;
		private static ConfigFile config;

		/// <summary>
		/// Checks whether Torch Chores is installed, looking for it the first time
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool Installed()
		{
			if (!looked)
			{
				looked = true;
				config = ((Chainloader.PluginInfos.TryGetValue(Guid, out BepInEx.PluginInfo info) && info.Instance != null) ? info.Instance.Config : null);
				Plugin.Log.LogInfo("Vikings fill their village's fires and lights " + ((config != null) ? "straight from its chests, as Torch Chores is installed" : "by hand, as Torch Chores isn't installed"));
			}
			return(config != null);
		}

		/// <summary>
		/// Checks whether Torch Chores is installed and turned on - a version without an Enabled setting counts as on
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool On()
		{
			return(Installed() && Setting(ModSwitch.Section, ModSwitch.Key, true));
		}

		/// <summary>
		/// The seconds between each round of filling, Torch Chores' Interval
		/// </summary>
		/// <returns>The seconds</returns>
		public static float Interval()
		{
			return(IntervalOf(Installed() ? Setting(GeneralSection, IntervalKey, DefaultInterval) : DefaultInterval));
		}

		/// <summary>
		/// Keeps an interval read from Torch Chores' config to one it allows
		/// </summary>
		/// <param name="configured">The interval its config holds, in seconds</param>
		/// <returns>The interval, never shorter than MinInterval</returns>
		internal static float IntervalOf(float configured)
		{
			return(Mathf.Max(MinInterval, configured));
		}

		/// <summary>
		/// Checks whether filling plays the sound and flare of fuel going in, Torch Chores' Fill Effects
		/// </summary>
		/// <returns>True when it does</returns>
		public static bool Effects()
		{
			return(!Installed() || Setting(GeneralSection, FillEffectsKey, true));
		}

		/// <summary>
		/// Works out how many whole pieces of fuel fit in a fire or oven, as Torch Chores does - one only partly fitting
		/// would be lost, since the game caps the fuel at the most it holds
		/// </summary>
		/// <param name="fuel">The fuel in it</param>
		/// <param name="maxFuel">The most fuel it holds</param>
		/// <returns>The pieces, 0 when not even one fits</returns>
		internal static int Space(float fuel, float maxFuel)
		{
			return(Mathf.Max(0, Mathf.FloorToInt(maxFuel - Mathf.Max(0f, fuel))));
		}

		/// <summary>
		/// Reads one of Torch Chores' settings
		/// </summary>
		/// <param name="section">Its section</param>
		/// <param name="key">Its name</param>
		/// <param name="fallback">What it counts as when the config has no such setting</param>
		/// <returns>The setting's value, or fallback</returns>
		private static T Setting<T>(string section, string key, T fallback)
		{
			return(config.TryGetEntry(new ConfigDefinition(section, key), out ConfigEntry<T> entry) ? entry.Value : fallback);
		}
	}
}
