using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Kriona.Shared
{
	/// <summary>
	/// The Enabled setting every mod has first in its config file, turning everything the mod does on or off as soon
	/// as it changes
	/// </summary>
	/// <remarks>
	/// The mod's Harmony patches are applied here in place of Harmony.PatchAll - the classes marked KeepPatched always,
	/// and the rest only while the mod is on, so turning it off leaves the game as it is without the mod. The plugin's
	/// Update skips its work while IsOn is false, but keeps reading the config file so the mod can be turned back on,
	/// and the plugin's callback undoes what the mod changed outside its patches and finds again what loaded while it
	/// was off. BepInEx writes a config file's sections in name order, so Section sorts first in it, and a mod with a
	/// config file of its own writes Key on its first line. Other mods' patches that would keep Harmony from applying or
	/// removing the mod's are dropped first (see BrokenPatches). A patch class Harmony still can't apply is logged and
	/// left out, and the rest are applied (see IsPatched)
	/// </remarks>
	internal static class ModSwitch
	{
		public const string Section = "0 - Mod";
		public const string Key = "Enabled";
		public const string Description = "false turns off the mod";

		/// <summary>
		/// Whether the mod is on
		/// </summary>
		public static bool IsOn { get; private set; } = true;

		/// <summary>
		/// Applies the patches that stay while the mod is off
		/// </summary>
		private static Harmony kept;

		/// <summary>
		/// Applies the patches that are only there while the mod is on, under the plugin's GUID
		/// </summary>
		private static Harmony switched;

		/// <summary>
		/// Called after the mod is turned on or off, given whether it's on
		/// </summary>
		private static Action<bool> changed;

		/// <summary>
		/// The Enabled setting bound in a BepInEx config file, or null for a mod with a config file of its own
		/// </summary>
		private static ConfigEntry<bool> enabledEntry;

		/// <summary>
		/// Set when a deferred Enabled setting changed and ApplyPending hasn't acted on it yet
		/// </summary>
		private static bool pending;

		/// <summary>
		/// The patch classes Harmony failed to apply the last time they were applied
		/// </summary>
		private static readonly HashSet<Type> failed = new HashSet<Type>();

		/// <summary>
		/// Binds the Enabled setting in a BepInEx config file, in a section of its own that sorts first, turning the
		/// mod on or off as soon as it changes - when the file is read again or the setting is changed in Configuration
		/// Manager
		/// </summary>
		/// <param name="config">The plugin's BepInEx config</param>
		/// <returns>The setting's entry</returns>
		public static ConfigEntry<bool> Bind(ConfigFile config)
		{
			return(Bind(config, false));
		}

		/// <summary>
		/// Binds the Enabled setting in a BepInEx config file, in a section of its own that sorts first, turning the mod
		/// on or off whenever it changes - straight away, or at the next ApplyPending when deferred
		/// </summary>
		/// <remarks>
		/// A mod that uses a server's settings while connected to it defers, so reading its own file again, which sets
		/// Enabled to the player's own value until the server's is put back in the same frame, doesn't turn it off and
		/// on again in between. The file isn't saved while the plugin binds its settings, from here until it creates its
		/// ConfigWatcher (see ConfigWatcher.HoldSaves), so call this before binding any other
		/// </remarks>
		/// <param name="config">The plugin's BepInEx config</param>
		/// <param name="deferred">Whether a change waits for ApplyPending</param>
		/// <returns>The setting's entry</returns>
		public static ConfigEntry<bool> Bind(ConfigFile config, bool deferred)
		{
			ConfigWatcher.HoldSaves(config);
			ConfigEntry<bool> entry = config.Bind(Section, Key, true, Description);
			enabledEntry = entry;
			entry.SettingChanged += (sender, args) =>
			{
				if (deferred)
				{
					pending = true;
				}
				else
				{
					Set(entry.Value);
				}
			};
			Set(entry.Value);
			return(entry);
		}

		/// <summary>
		/// Turns the mod on or off as a deferred Enabled setting now says, when it changed since the last call
		/// </summary>
		public static void ApplyPending()
		{
			if (!pending || enabledEntry == null)
			{
				return;
			}
			pending = false;
			Set(enabledEntry.Value);
		}

		/// <summary>
		/// Applies the mod's patches - those marked KeepPatched, and the rest when the mod is on - and calls back
		/// whenever the mod is turned on or off from here on
		/// </summary>
		/// <param name="guid">The plugin's GUID</param>
		/// <param name="onChanged">Called after the mod is turned on or off, given whether it's on, or null when
		/// the plugin has nothing more to do</param>
		public static void Start(string guid, Action<bool> onChanged)
		{
			kept = new Harmony(guid + ".kept");
			switched = new Harmony(guid);
			changed = onChanged;
			BrokenPatches.Drop();
			Patch(true);
			if (IsOn)
			{
				Patch(false);
			}
			Chainloader.ManagerObject.AddComponent<BrokenPatchCheck>();
		}

		/// <summary>
		/// Turns the mod on or off, applying or removing its patches and calling back, when it isn't that way already -
		/// before Start, only noting which way it is
		/// </summary>
		/// <param name="on">Whether the mod is to be on</param>
		public static void Set(bool on)
		{
			if (on == IsOn)
			{
				return;
			}
			IsOn = on;
			if (switched == null)
			{
				return;
			}
			BrokenPatches.Drop();
			if (on)
			{
				Patch(false);
			}
			else
			{
				switched.UnpatchSelf();
			}
			changed?.Invoke(on);
		}

		/// <summary>
		/// Removes every patch the mod applied, when the plugin unloads
		/// </summary>
		public static void Stop()
		{
			BrokenPatches.Drop();
			switched?.UnpatchSelf();
			kept?.UnpatchSelf();
		}

		/// <summary>
		/// Applies the patch classes of the plugin's assembly that are marked KeepPatched, or those that aren't, the way
		/// Harmony.PatchAll applies all of them
		/// </summary>
		/// <param name="keptClasses">True for the KeepPatched classes, false for the rest</param>
		private static void Patch(bool keptClasses)
		{
			Harmony harmony = (keptClasses ? kept : switched);
			foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(ModSwitch).Assembly))
			{
				if (type.IsDefined(typeof(KeepPatchedAttribute), false) != keptClasses)
				{
					continue;
				}
				failed.Remove(type);
				try
				{
					harmony.CreateClassProcessor(type).Patch();
				}
				catch (Exception e)
				{
					// Another mod's broken patch on the same method fails every later patch of it, so the rest of the
					// mod's patches are still applied
					failed.Add(type);
					Debug.LogError(harmony.Id + ": couldn't apply " + type.Name + ", so what it does is left out - " + e.Message);
				}
			}
		}

		/// <summary>
		/// Checks whether a patch class is applied - it's marked KeepPatched or the mod is on, and Harmony didn't fail
		/// to apply it
		/// </summary>
		/// <param name="type">The patch class</param>
		/// <returns>True when it's applied</returns>
		public static bool IsPatched(Type type)
		{
			if (switched == null || failed.Contains(type))
			{
				return(false);
			}
			return(IsOn || type.IsDefined(typeof(KeepPatchedAttribute), false));
		}
	}
}
