using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a vikings' cart from dropping what it's built of when it breaks or is taken down, since they built it from
	/// nothing - what it holds still spills (see VillageCarts.IsVikingCart)
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.DropResources))]
	public static class VikingCartDropPatch
	{
		/// <summary>
		/// Skips the drop for a vikings' cart
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <returns>False to skip it</returns>
		private static bool Prefix(Piece __instance)
		{
			return(!VillageCarts.IsVikingCart(__instance.GetComponent<Vagon>()));
		}
	}

	/// <summary>
	/// Keeps a player from hooking up a vikings' cart while a viking is near, its village doesn't welcome them or it's
	/// shut, and makes it theirs when they hook it up otherwise (see VikingVehicles)
	/// </summary>
	[HarmonyPatch(typeof(Vagon), nameof(Vagon.Interact))]
	public static class VikingCartPullPatch
	{
		/// <summary>
		/// Turns the player away from a vikings' cart they can't take, saying why, or gives it to them
		/// </summary>
		/// <param name="__instance">The cart</param>
		/// <param name="character">Who's using it</param>
		/// <param name="hold">Whether the use key is held down</param>
		/// <param name="__result">Whether it was used</param>
		/// <returns>False to skip the game's own while they can't take it</returns>
		private static bool Prefix(Vagon __instance, Humanoid character, bool hold, ref bool __result)
		{
			Player player = character as Player;
			if (hold || player == null || !VillageCarts.IsVikingCart(__instance))
			{
				return(true);
			}
			string why = VikingVehicles.PullRefusal(__instance);
			if (why != null)
			{
				player.Message(MessageHud.MessageType.Center, why);
				__result = false;
				return(false);
			}
			VillageCarts.Claim(__instance, player);
			VikingVehicles.Forget(__instance.m_nview);
			return(true);
		}
	}

	/// <summary>
	/// Leaves the use prompt off a vikings' cart the player can't take, showing only its name
	/// </summary>
	[HarmonyPatch(typeof(Vagon), nameof(Vagon.GetHoverText))]
	public static class VikingCartHoverPatch
	{
		/// <summary>
		/// Shows only the name of a vikings' cart with a viking near, in a village that doesn't welcome the player or shut
		/// </summary>
		/// <param name="__instance">The cart</param>
		/// <param name="__result">Its hover text</param>
		private static void Postfix(Vagon __instance, ref string __result)
		{
			if (VillageCarts.IsVikingCart(__instance) && VikingVehicles.PullRefusal(__instance) != null)
			{
				__result = Localization.instance.Localize(__instance.m_name);
			}
		}
	}

	/// <summary>
	/// Keeps players from putting anything in a vikings' cart by dragging, splitting, swapping or moving it there with a
	/// mouse, gamepad or touch screen, which all come through here - taking things out works as in any chest
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnSelectedItem))]
	public static class VikingCartLoadPatch
	{
		/// <summary>
		/// Turns the player away, saying why, when the click would put something of theirs in the cart (see
		/// CartRules.PutsIn)
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <param name="grid">The grid clicked in</param>
		/// <param name="item">The item clicked, or null</param>
		/// <param name="mod">How it was clicked</param>
		/// <returns>False to skip the click</returns>
		private static bool Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item, InventoryGrid.Modifier mod)
		{
			Container box = __instance.m_currentContainer;
			if (!VikingVehicles.IsCartBox(box))
			{
				return(true);
			}
			bool holding = (__instance.m_dragGo != null);
			bool moving = (item != null && mod == InventoryGrid.Modifier.Move);
			bool swaps = (holding && CartRules.Swaps(__instance.m_dragItem, __instance.m_dragAmount, item));
			if (!CartRules.PutsIn(holding, __instance.m_dragInventory == box.GetInventory(), grid == __instance.m_containerGrid, moving, swaps))
			{
				return(true);
			}
			VikingVehicles.RefuseLoad();
			return(false);
		}
	}

	/// <summary>
	/// Keeps the place-stacks button, which is hidden for a vikings' cart (see VikingInventoryButtonsPatch), from putting
	/// anything in one
	/// </summary>
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnStackAll))]
	public static class VikingCartStackButtonPatch
	{
		/// <summary>
		/// Skips placing the player's stacks in a vikings' cart, saying why
		/// </summary>
		/// <param name="__instance">The game's inventory window</param>
		/// <returns>False to skip it</returns>
		private static bool Prefix(InventoryGui __instance)
		{
			if (!VikingVehicles.IsCartBox(__instance.m_currentContainer))
			{
				return(true);
			}
			VikingVehicles.RefuseLoad();
			return(false);
		}
	}

	/// <summary>
	/// Keeps players from placing their stacks in a vikings' cart by holding the use key
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.StackAll))]
	public static class VikingCartStackPatch
	{
		/// <summary>
		/// Skips placing the player's stacks in a vikings' cart, saying why
		/// </summary>
		/// <param name="__instance">The container</param>
		/// <returns>False to skip it</returns>
		private static bool Prefix(Container __instance)
		{
			if (!VikingVehicles.IsCartBox(__instance))
			{
				return(true);
			}
			VikingVehicles.RefuseLoad();
			return(false);
		}
	}

	/// <summary>
	/// Keeps players from opening a vikings' cart that's shut (see VikingVehicles.IsShut)
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.Interact))]
	public static class VikingCartOpenPatch
	{
		/// <summary>
		/// Turns the player away from a shut cart's box, saying why
		/// </summary>
		/// <param name="__instance">The container</param>
		/// <param name="character">Who's using it</param>
		/// <param name="hold">Whether the use key is held down</param>
		/// <param name="__result">Whether the use was handled</param>
		/// <returns>False to skip the game's use</returns>
		private static bool Prefix(Container __instance, Humanoid character, bool hold, ref bool __result)
		{
			Vagon cart = __instance.GetComponentInParent<Vagon>();
			if (hold || !VikingVehicles.IsShut(cart))
			{
				return(true);
			}
			character.Message(MessageHud.MessageType.Center, VikingVehicles.ShutRefusal(cart));
			__result = true;
			return(false);
		}
	}

	/// <summary>
	/// Keeps a vikings' cart that's shut (see VikingVehicles.IsShut) from spilling what it holds when it breaks
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.OnDestroyed))]
	public static class VikingCartSpillPatch
	{
		/// <summary>
		/// Empties a shut cart's box before the game drops what it holds
		/// </summary>
		/// <param name="__instance">The container</param>
		private static void Prefix(Container __instance)
		{
			if (__instance.m_nview.IsOwner() && VikingVehicles.IsShut(__instance.GetComponentInParent<Vagon>()))
			{
				__instance.GetInventory().RemoveAll();
			}
		}
	}

	/// <summary>
	/// Leaves the prompt for placing stacks off a vikings' cart's box, and every prompt off one that's shut
	/// </summary>
	[HarmonyPatch(typeof(Container), nameof(Container.GetHoverText))]
	public static class VikingCartBoxHoverPatch
	{
		/// <summary>
		/// Takes the prompt out of the box's hover text, or shows only its name when it's shut
		/// </summary>
		/// <param name="__instance">The container</param>
		/// <param name="__result">Its hover text</param>
		private static void Postfix(Container __instance, ref string __result)
		{
			if (string.IsNullOrEmpty(__result) || !VikingVehicles.IsCartBox(__instance))
			{
				return;
			}
			if (VikingVehicles.IsShut(__instance.GetComponentInParent<Vagon>()))
			{
				__result = Localization.instance.Localize(__instance.m_name);
			}
			else
			{
				__result = __result.Replace(" " + Localization.instance.Localize("$msg_stackall_hover"), "");
			}
		}
	}
}
