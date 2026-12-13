using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace CraftingSearch.Search
{
	/// <summary>
	/// Lists only the recipes that match the search box (see SearchBox.Filter)
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateRecipeList))]
	internal static class RecipeListPatch
	{
		/// <summary>
		/// Takes the recipes that don't match out of the list before the game shows it
		/// </summary>
		/// <param name="recipes">The recipes to list</param>
		private static void Prefix(List<Recipe> recipes)
		{
			SearchBox.Filter(recipes);
		}
	}

	/// <summary>
	/// Lets go of the search box, and empties it unless searches are kept, when the inventory closes
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Hide))]
	internal static class InventoryHidePatch
	{
		/// <summary>
		/// Lets go of the box after the inventory closes
		/// </summary>
		private static void Postfix()
		{
			SearchBox.OnInventoryHidden();
		}
	}

	/// <summary>
	/// The keys the search box's own editing reads through the game's input - Ctrl+Backspace and Ctrl+Delete remove a
	/// word - which are left alone while it's typed in
	/// </summary>
	internal static class TypingKeys
	{
		/// <summary>
		/// Checks whether a read of a key finds it not pressed - one of the game's while the search box is typed in
		/// </summary>
		/// <param name="key">The key</param>
		/// <returns>True when it does</returns>
		public static bool Keeps(KeyCode key)
		{
			if (key == KeyCode.LeftControl || key == KeyCode.RightControl || key == KeyCode.Backspace || key == KeyCode.Delete)
			{
				return(false);
			}
			return(SearchBox.Typing);
		}
	}

	/// <summary>
	/// Finds a game button not just pressed while the search box is typed in
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetButtonDown))]
	internal static class TypingButtonDownPatch
	{
		/// <summary>
		/// Reports the button as not pressed while the box is typed in
		/// </summary>
		/// <param name="__result">Whether it was just pressed</param>
		/// <returns>False to skip the game's read</returns>
		private static bool Prefix(ref bool __result)
		{
			if (SearchBox.Typing)
			{
				__result = false;
				return(false);
			}
			return(true);
		}
	}

	/// <summary>
	/// Finds a game button not held while the search box is typed in
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetButton))]
	internal static class TypingButtonPatch
	{
		/// <summary>
		/// Reports the button as not held while the box is typed in
		/// </summary>
		/// <param name="__result">Whether it's held</param>
		/// <returns>False to skip the game's read</returns>
		private static bool Prefix(ref bool __result)
		{
			if (SearchBox.Typing)
			{
				__result = false;
				return(false);
			}
			return(true);
		}
	}

	/// <summary>
	/// Finds a game button not just let go while the search box is typed in
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetButtonUp))]
	internal static class TypingButtonUpPatch
	{
		/// <summary>
		/// Reports the button as not let go while the box is typed in
		/// </summary>
		/// <param name="__result">Whether it was just let go</param>
		/// <returns>False to skip the game's read</returns>
		private static bool Prefix(ref bool __result)
		{
			if (SearchBox.Typing)
			{
				__result = false;
				return(false);
			}
			return(true);
		}
	}

	/// <summary>
	/// Finds a key not just pressed while the search box is typed in - Escape, the console's and the others the game
	/// reads by key rather than by button
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetKeyDown))]
	internal static class TypingKeyDownPatch
	{
		/// <summary>
		/// Reports the key as not pressed while the box is typed in
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="__result">Whether it was just pressed</param>
		/// <returns>False to skip the game's read</returns>
		private static bool Prefix(KeyCode key, ref bool __result)
		{
			if (TypingKeys.Keeps(key))
			{
				__result = false;
				return(false);
			}
			return(true);
		}
	}

	/// <summary>
	/// Finds a key not held while the search box is typed in
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetKey))]
	internal static class TypingKeyPatch
	{
		/// <summary>
		/// Reports the key as not held while the box is typed in
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="__result">Whether it's held</param>
		/// <returns>False to skip the game's read</returns>
		private static bool Prefix(KeyCode key, ref bool __result)
		{
			if (TypingKeys.Keeps(key))
			{
				__result = false;
				return(false);
			}
			return(true);
		}
	}

	/// <summary>
	/// Finds a key not just let go while the search box is typed in
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetKeyUp))]
	internal static class TypingKeyUpPatch
	{
		/// <summary>
		/// Reports the key as not let go while the box is typed in
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="__result">Whether it was just let go</param>
		/// <returns>False to skip the game's read</returns>
		private static bool Prefix(KeyCode key, ref bool __result)
		{
			if (TypingKeys.Keeps(key))
			{
				__result = false;
				return(false);
			}
			return(true);
		}
	}
}
