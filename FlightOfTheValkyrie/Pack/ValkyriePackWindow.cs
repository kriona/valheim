using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Opens a befriended valkyrie's pack beside the player's inventory, the way a chest opens, with InventoryKey while
	/// looking at her - so the player can give her food to eat (see ValkyriePack)
	/// </summary>
	/// <remarks>
	/// The game's inventory window shows a chest's inventory, so her pack is handed to it through a chest that's never
	/// woken, the way Viking Villages hands it a viking's inventory. This client takes her over while it's open, so her
	/// pack's changes are written to her ZDO. A Viking Villages traveler's valkyrie is the traveler's, so her pack isn't
	/// opened (see VillageLink.TravelersAnimal), and it closes like a chest's when she gets too far away. In debug mode,
	/// any living valkyrie's pack opens (see MayOpen)
	/// </remarks>
	internal static class ValkyriePackWindow
	{
		/// <summary>
		/// The key that opens her pack while looking at her, and closes it again - the same as a viking's inventory in
		/// Viking Villages
		/// </summary>
		public const KeyCode InventoryKey = KeyCode.I;

		/// <summary>
		/// The valkyrie whose pack is open, and the chest that hands it to the window
		/// </summary>
		private static Character valkyrie;
		private static Container proxy;

		/// <summary>
		/// Opens the pack of the valkyrie the player looks at when the key is pressed, and keeps an open one going - call
		/// it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (proxy != null)
			{
				UpdateOpen();
				return;
			}
			if (KeyTarget(out Character target))
			{
				Open(target);
			}
		}

		/// <summary>
		/// Checks whether the key opens a valkyrie's pack this frame, so the game leaves the press alone (see KeyClaims)
		/// </summary>
		/// <returns>True when it does</returns>
		public static bool KeyTaken()
		{
			return(KeyTarget(out Character _));
		}

		/// <summary>
		/// Finds the valkyrie whose pack the key opens this frame - none unless it was just pressed while the player takes
		/// input, the inventory window is shut and they look at a valkyrie whose pack they may open
		/// </summary>
		/// <param name="target">The valkyrie, or null</param>
		/// <returns>True when there's one</returns>
		private static bool KeyTarget(out Character target)
		{
			target = null;
			Player player = Player.m_localPlayer;
			if (player == null || !KeyClaims.Down(InventoryKey) || !player.TakeInput() || InventoryGui.instance == null || InventoryGui.IsVisible())
			{
				return(false);
			}
			Character hovered = LookedAt(player);
			if (MayOpen(hovered, player))
			{
				target = hovered;
			}
			return(target != null);
		}

		/// <summary>
		/// Finds the creature a player looks at - behind a valkyrie, what's looked at may be her seat rather than her body
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The creature, or null</returns>
		public static Character LookedAt(Player player)
		{
			Character hovered = player.GetHoverCreature();
			if (hovered == null && player.GetHoverObject() != null)
			{
				hovered = player.GetHoverObject().GetComponentInParent<Character>();
			}
			return(hovered);
		}

		/// <summary>
		/// The prompt to open her pack, shown on its own line - "Inventory", as Viking Villages shows a viking's, marked
		/// as there only for debug mode when the player couldn't open it otherwise
		/// </summary>
		/// <param name="target">The valkyrie</param>
		/// <param name="player">The player</param>
		/// <returns>The prompt, or "" when they can't open it</returns>
		public static string Prompt(Character target, Player player)
		{
			if (!MayOpen(target, player))
			{
				return("");
			}
			return("\n[<color=yellow><b>" + InventoryKey + "</b></color>] Inventory" + (CanOpen(target, player) ? "" : " (Debug)"));
		}

		/// <summary>
		/// Checks whether a player can open a valkyrie's pack, as a rule or in debug mode, where any living valkyrie's
		/// opens
		/// </summary>
		/// <param name="target">The creature</param>
		/// <param name="player">The player</param>
		/// <returns>True when they can</returns>
		public static bool MayOpen(Character target, Player player)
		{
			if (CanOpen(target, player))
			{
				return(true);
			}
			return(Player.m_debugMode && player != null && target != null && !target.IsDead() && target.GetComponent<ValkyriePack>() != null);
		}

		/// <summary>
		/// Checks whether a player can open a valkyrie's pack - she's alive and befriended, friendly with them, and not a
		/// Viking Villages traveler's (see VillageLink.TravelersAnimal)
		/// </summary>
		/// <param name="target">The creature</param>
		/// <param name="player">The player</param>
		/// <returns>True when they can</returns>
		public static bool CanOpen(Character target, Player player)
		{
			if (target == null || player == null || target.GetComponent<ValkyriePack>() == null || !ValkyrieSeat.CanMount(target, player))
			{
				return(false);
			}
			return(!VillageLink.TravelersAnimal(target));
		}

		/// <summary>
		/// Takes her over, so her pack's changes are written to her, and shows it beside the player's inventory
		/// </summary>
		/// <param name="target">The valkyrie</param>
		private static void Open(Character target)
		{
			ZNetView view = target.m_nview;
			if (view == null || !view.IsValid() || !target.TryGetComponent(out ValkyriePack pack))
			{
				return;
			}
			if (!view.IsOwner())
			{
				view.ClaimOwnership();
			}
			valkyrie = target;
			Inventory inventory = pack.Pack();
			inventory.m_name = (target.TryGetComponent(out ValkyrieTalk talk) ? talk.ShownName() : ValkyriePrefab.DisplayName);
			// The chest stays asleep, so it never makes an inventory of its own or saves one to her
			GameObject holder = new GameObject("ValkyriePack");
			holder.SetActive(false);
			holder.transform.SetParent(target.transform, false);
			proxy = holder.AddComponent<Container>();
			proxy.m_name = inventory.m_name;
			proxy.m_nview = view;
			proxy.m_inventory = inventory;
			InventoryGui.instance.Show(proxy, 1);
		}

		/// <summary>
		/// Closes up once the window has closed - by the key again, or the game's own keys - or moved on, or she's gone,
		/// angry or no longer this client's
		/// </summary>
		private static void UpdateOpen()
		{
			InventoryGui gui = InventoryGui.instance;
			bool showing = (gui != null && InventoryGui.IsVisible() && gui.m_currentContainer == proxy);
			bool valid = (valkyrie != null && valkyrie.m_nview != null && valkyrie.m_nview.IsValid() && valkyrie.m_nview.IsOwner() && MayOpen(valkyrie, Player.m_localPlayer));
			if (showing && KeyClaims.Down(InventoryKey))
			{
				gui.Hide();
				showing = false;
			}
			if (showing && valid)
			{
				return;
			}
			Close();
		}

		/// <summary>
		/// Closes her pack's window, when it's open, and lets go of the chest that handed it to the window
		/// </summary>
		public static void Close()
		{
			// Compared as an object, since a chest gone with her is still the one the window may show
			if ((object)proxy == null)
			{
				return;
			}
			InventoryGui gui = InventoryGui.instance;
			if (gui != null && gui.m_currentContainer == proxy)
			{
				gui.Hide();
			}
			if (proxy != null)
			{
				Object.Destroy(proxy.gameObject);
			}
			proxy = null;
			valkyrie = null;
		}
	}
}
