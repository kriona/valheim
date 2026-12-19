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
	/// Takes none of the player's input for moving, looking and fighting while the search box is typed in, the way the
	/// game does while its build menu's search field is
	/// </summary>
	[HarmonyPatch(typeof(PlayerController), nameof(PlayerController.TakeInput))]
	internal static class TypingControllerPatch
	{
		/// <summary>
		/// Reports the controller as taking no input while the box is typed in
		/// </summary>
		/// <param name="__result">Whether it takes input</param>
		private static void Postfix(ref bool __result)
		{
			if (__result && SearchBox.Typing)
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Takes none of the player's input for the hotbar, interacting and the rest while the search box is typed in, the
	/// way the game does while its build menu's search field is
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.TakeInput))]
	internal static class TypingPlayerPatch
	{
		/// <summary>
		/// Reports the player as taking no input while the box is typed in
		/// </summary>
		/// <param name="__result">Whether it takes input</param>
		private static void Postfix(ref bool __result)
		{
			if (__result && SearchBox.Typing)
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Keeps the inventory open while the search box is typed in, clearing the buttons that close it before the
	/// inventory reads them, the way the game clears a press it has acted on
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Update))]
	internal static class TypingInventoryPatch
	{
		/// <summary>
		/// The buttons the inventory closes on
		/// </summary>
		private static readonly string[] CloseButtons = { "Inventory", "Use", "JoyButtonB", "JoyButtonY" };

		/// <summary>
		/// Clears the buttons that close the inventory while the box is typed in
		/// </summary>
		private static void Prefix()
		{
			if (!SearchBox.Typing || ZInput.instance == null)
			{
				return;
			}
			foreach (string button in CloseButtons)
			{
				ZInput.ResetButtonStatus(button);
			}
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
	/// <remarks>
	/// The typing patches are postfixes that run after every other mod's, since Jotunn's postfixes on the button reads
	/// set the result from the game's own read, which a prefix skipping it doesn't stop
	/// </remarks>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetButtonDown))]
	[HarmonyPriority(Priority.Last)]
	internal static class TypingButtonDownPatch
	{
		/// <summary>
		/// Reports the button as not pressed while the box is typed in
		/// </summary>
		/// <param name="__result">Whether it was just pressed</param>
		private static void Postfix(ref bool __result)
		{
			if (__result && SearchBox.Typing)
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Finds a game button not held while the search box is typed in
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetButton))]
	[HarmonyPriority(Priority.Last)]
	internal static class TypingButtonPatch
	{
		/// <summary>
		/// Reports the button as not held while the box is typed in
		/// </summary>
		/// <param name="__result">Whether it's held</param>
		private static void Postfix(ref bool __result)
		{
			if (__result && SearchBox.Typing)
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Finds a game button not just let go while the search box is typed in
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetButtonUp))]
	[HarmonyPriority(Priority.Last)]
	internal static class TypingButtonUpPatch
	{
		/// <summary>
		/// Reports the button as not let go while the box is typed in
		/// </summary>
		/// <param name="__result">Whether it was just let go</param>
		private static void Postfix(ref bool __result)
		{
			if (__result && SearchBox.Typing)
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Finds a key not just pressed while the search box is typed in - Escape, the console's and the others the game
	/// reads by key rather than by button
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetKeyDown))]
	[HarmonyPriority(Priority.Last)]
	internal static class TypingKeyDownPatch
	{
		/// <summary>
		/// Reports the key as not pressed while the box is typed in
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="__result">Whether it was just pressed</param>
		private static void Postfix(KeyCode key, ref bool __result)
		{
			if (__result && TypingKeys.Keeps(key))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Finds a key not held while the search box is typed in
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetKey))]
	[HarmonyPriority(Priority.Last)]
	internal static class TypingKeyPatch
	{
		/// <summary>
		/// Reports the key as not held while the box is typed in
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="__result">Whether it's held</param>
		private static void Postfix(KeyCode key, ref bool __result)
		{
			if (__result && TypingKeys.Keeps(key))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Finds a key not just let go while the search box is typed in
	/// </summary>
	[HarmonyPatch(typeof(ZInput), nameof(ZInput.GetKeyUp))]
	[HarmonyPriority(Priority.Last)]
	internal static class TypingKeyUpPatch
	{
		/// <summary>
		/// Reports the key as not let go while the box is typed in
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="__result">Whether it was just let go</param>
		private static void Postfix(KeyCode key, ref bool __result)
		{
			if (__result && TypingKeys.Keeps(key))
			{
				__result = false;
			}
		}
	}
}
