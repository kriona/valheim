using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Opens a living viking's inventory beside the player's, the way a chest opens - the player's on the left and the
	/// viking's on the right - with InventoryKey while looking at the viking, so the player can move things between them
	/// by dragging or with ctrl-click, and make the viking take off what it has equipped with right-click
	/// </summary>
	/// <remarks>
	/// The game's inventory window shows a chest's inventory, so the viking's is handed to it through a chest that's
	/// never woken - its own saving and networking never run, and the viking saves its inventory as it changes the way
	/// it always does. This client takes the viking over while it's open, so its changes are the viking's own. The
	/// viking stands facing the player and leaves its gear as it is until the window closes, which it does like a
	/// chest's when the viking gets too far away - called away to a fight, say. What the viking keeps can't be taken (see
	/// NoLoot.Locks). In debug mode, any living viking's opens (see MayOpen)
	/// </remarks>
	internal static class VikingInventory
	{
		/// <summary>
		/// The key that opens a viking's inventory
		/// </summary>
		public const KeyCode InventoryKey = KeyCode.I;

		/// <summary>
		/// The viking whose inventory is open, its life - in a village, with the dvergr for a dvergr viking and with a
		/// Dvergr envoy for one of an envoy, each null for a viking without it - and the chest that hands its inventory to
		/// the window
		/// </summary>
		private static Humanoid viking;
		private static VillageLife life;
		private static DvergrLife dvergrLife;
		private static EnvoyLife envoyLife;
		private static Container proxy;

		/// <summary>
		/// The weapon the open viking wields as a rule, and where it lay when last looked at
		/// </summary>
		private static ItemDrop.ItemData mainWeapon;
		private static Vector2i mainWeaponAt;

		/// <summary>
		/// The name the viking's inventory had before the window showed it under the viking's name
		/// </summary>
		private static string inventoryName;

		/// <summary>
		/// How long the window's layout for the viking stays once the window starts closing, so it animates closing as
		/// it looked, in seconds, and when it's put back, or -1 while it isn't waiting to be
		/// </summary>
		private const float RestoreDelay = 0.5f;
		private static float restoreAt = -1f;

		/// <summary>
		/// How long a dvergr viking or one of an envoy keeps facing the player after the last frame its inventory was
		/// open, and how long once it has closed, in seconds
		/// </summary>
		internal const float HoldTime = 2.5f;
		internal const float LingerTime = 1.5f;

		/// <summary>
		/// Opens the inventory of the viking the player looks at when the key is pressed, and keeps an open one going -
		/// call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (proxy != null)
			{
				UpdateOpen();
				return;
			}
			// The window keeps the viking's layout while it animates closing, and is put back once it's closed, or as soon
			// as it opens again
			if (restoreAt >= 0f && (Time.unscaledTime >= restoreAt || Opened()))
			{
				RestoreLayout();
			}
			if (KeyTarget(out Humanoid target))
			{
				RestoreLayout();
				Open(target);
			}
		}

		/// <summary>
		/// Checks whether the key opens a viking's inventory this frame, so the game leaves the press alone (see
		/// KeyClaims)
		/// </summary>
		/// <returns>True when it does</returns>
		public static bool KeyTaken()
		{
			return(KeyTarget(out Humanoid _));
		}

		/// <summary>
		/// Finds the viking whose inventory the key opens this frame - none unless it was just pressed while the player
		/// takes input, the inventory window is shut and they look at a viking whose inventory they may open
		/// </summary>
		/// <param name="target">The viking, or null</param>
		/// <returns>True when there's one</returns>
		private static bool KeyTarget(out Humanoid target)
		{
			target = null;
			Player player = Player.m_localPlayer;
			if (player == null || !KeyClaims.Down(InventoryKey) || !player.TakeInput() || InventoryGui.instance == null || InventoryGui.IsVisible())
			{
				return(false);
			}
			if (player.GetHoverCreature() is Humanoid humanoid && MayOpen(humanoid, player))
			{
				target = humanoid;
			}
			return(target != null);
		}

		/// <summary>
		/// Checks whether a player can open a viking's inventory as a rule - any living viking they can talk to, but one
		/// shown at a quest's trader (see QuestVisits), whose pack is still out on the quest
		/// </summary>
		/// <param name="target">The viking</param>
		/// <param name="player">The player</param>
		/// <returns>True when they can</returns>
		private static bool CanOpen(Humanoid target, Player player)
		{
			if (target == null || QuestVisits.Is(target))
			{
				return(false);
			}
			if (target.TryGetComponent(out VillageLife found))
			{
				return(found.CanTalkTo(player));
			}
			return(target.TryGetComponent(out DvergrLife dvergr) && dvergr.CanTalkTo(player));
		}

		/// <summary>
		/// Checks whether a player can open a viking's inventory, as a rule or in debug mode, where any living viking's
		/// opens, like an angry one's
		/// </summary>
		/// <param name="target">The viking</param>
		/// <param name="player">The player</param>
		/// <returns>True when they can</returns>
		public static bool MayOpen(Humanoid target, Player player)
		{
			if (CanOpen(target, player))
			{
				return(true);
			}
			return(Player.m_debugMode && player != null && target != null && !target.IsDead() && target.GetComponent<VikingCore>() != null);
		}

		/// <summary>
		/// Gets the prompt to open a viking's inventory, marked as there only for debug mode when the player couldn't open
		/// it otherwise
		/// </summary>
		/// <param name="target">The viking</param>
		/// <param name="player">The player</param>
		/// <returns>The prompt, or "" when they can't open it</returns>
		public static string Prompt(Humanoid target, Player player)
		{
			if (!MayOpen(target, player))
			{
				return("");
			}
			return(Prompt(!CanOpen(target, player)));
		}

		/// <summary>
		/// Formats the prompt to open an inventory - a viking's or a valkyrie's - the way the game's hover text does
		/// </summary>
		/// <param name="debug">Whether it opens only in debug mode, which the prompt then says</param>
		/// <returns>The prompt</returns>
		public static string Prompt(bool debug)
		{
			return("[<color=yellow><b>" + InventoryKey + "</b></color>] Inventory" + (debug ? " (Debug)" : ""));
		}

		/// <summary>
		/// Checks whether the inventory window is open, or opening - not counting the frame after it starts closing,
		/// which InventoryGui.IsVisible still counts
		/// </summary>
		/// <returns>True when it is</returns>
		private static bool Opened()
		{
			InventoryGui gui = InventoryGui.instance;
			return(gui != null && gui.m_animator != null && gui.m_animator.GetBool("visible"));
		}

		/// <summary>
		/// Puts the window's layout back as it was, when the viking's is still waiting to be taken down
		/// </summary>
		private static void RestoreLayout()
		{
			if (restoreAt < 0f)
			{
				return;
			}
			restoreAt = -1f;
			VikingInventoryLayout.Restore(InventoryGui.instance);
		}

		/// <summary>
		/// Gets the viking whose inventory is open
		/// </summary>
		/// <returns>The viking, or null when none is</returns>
		public static Humanoid OpenViking()
		{
			return((proxy != null) ? viking : null);
		}

		/// <summary>
		/// Checks whether an inventory is the open viking's
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <returns>True when it is</returns>
		public static bool IsVikingInventory(Inventory inventory)
		{
			return(proxy != null && viking != null && inventory != null && inventory == viking.GetInventory());
		}

		/// <summary>
		/// Checks whether an item moving between inventories is the player handing it to the open viking
		/// </summary>
		/// <param name="to">The inventory it moves to</param>
		/// <param name="from">The inventory it moves from</param>
		/// <returns>True when it is</returns>
		private static bool IsGiving(Inventory to, Inventory from)
		{
			return(Player.m_localPlayer != null && from == Player.m_localPlayer.GetInventory() && IsVikingInventory(to));
		}

		/// <summary>
		/// Notes an item the player hands to the open viking as given, before it moves, since what lands in the viking's
		/// inventory may be a copy of it
		/// </summary>
		/// <param name="to">The inventory it moves to</param>
		/// <param name="from">The inventory it moves from</param>
		/// <param name="item">The item, or null</param>
		public static void BeforeMove(Inventory to, Inventory from, ItemDrop.ItemData item)
		{
			if (item != null && IsGiving(to, from))
			{
				NoLoot.NoteGiven(item);
			}
		}

		/// <summary>
		/// Takes the note back off what the player still has once an item has moved, when only some of a stack or none of
		/// it did
		/// </summary>
		/// <param name="to">The inventory it moved to</param>
		/// <param name="from">The inventory it moved from</param>
		/// <param name="item">The item, or null</param>
		public static void AfterMove(Inventory to, Inventory from, ItemDrop.ItemData item)
		{
			if (item != null && IsGiving(to, from) && from.ContainsItem(item))
			{
				NoLoot.ForgetGiven(item);
			}
		}

		/// <summary>
		/// Checks whether the open viking wears an item - equipped, or sheathed on its back
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it does</returns>
		public static bool IsWorn(ItemDrop.ItemData item)
		{
			return(IsWorn(viking, item));
		}

		/// <summary>
		/// Checks whether a viking wears an item - equipped, or sheathed on its back
		/// </summary>
		/// <param name="wearer">The viking, or null</param>
		/// <param name="item">The item, or null</param>
		/// <returns>True when it does</returns>
		public static bool IsWorn(Humanoid wearer, ItemDrop.ItemData item)
		{
			return(wearer != null && item != null && (wearer.IsItemEquiped(item) || item == wearer.m_hiddenRightItem || item == wearer.m_hiddenLeftItem));
		}

		/// <summary>
		/// Has the open viking take off an item it wears - equipped, or sheathed on its back - taking the item's equip time
		/// the way a player does
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it starts taking it off</returns>
		public static bool Unequip(ItemDrop.ItemData item)
		{
			PlayerLikeVikingBody body = OpenBody();
			if (!IsWorn(item) || body == null)
			{
				return(false);
			}
			body.TakeOffGear(item);
			return(true);
		}

		/// <summary>
		/// Has the open viking put on or take off an item, the way right-clicking one of the player's own does - taking
		/// off what it wears, and putting on what it doesn't, whether or not it's better than its own, each taking the
		/// item's equip time the way a player does
		/// </summary>
		/// <param name="item">The item, or null</param>
		public static void Toggle(ItemDrop.ItemData item)
		{
			PlayerLikeVikingBody body = OpenBody();
			if (item == null || body == null)
			{
				return;
			}
			if (IsWorn(item))
			{
				body.TakeOffGear(item);
			}
			else if (item.IsEquipable())
			{
				body.PutOnGear(item);
			}
		}

		/// <summary>
		/// Checks whether the open viking is about to put on or take off an item, which shows the way a player's queued
		/// gear does
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		public static bool IsQueued(ItemDrop.ItemData item)
		{
			PlayerLikeVikingBody body = OpenBody();
			return(body != null && item != null && body.GearQueued(item));
		}

		/// <summary>
		/// Gets the body of the viking whose inventory is open, for its gear
		/// </summary>
		/// <returns>The body, or null when no viking's is open</returns>
		private static PlayerLikeVikingBody OpenBody()
		{
			return((proxy != null) ? viking as PlayerLikeVikingBody : null);
		}

		/// <summary>
		/// Checks whether the window shows the open viking's inventory
		/// </summary>
		/// <param name="gui">The game's inventory window</param>
		/// <returns>True when it does</returns>
		public static bool Showing(InventoryGui gui)
		{
			return(proxy != null && gui != null && gui.m_currentContainer == proxy);
		}

		/// <summary>
		/// Takes the viking over, so its inventory changes are its own, and shows its inventory beside the player's
		/// </summary>
		/// <param name="target">The viking</param>
		private static void Open(Humanoid target)
		{
			ZNetView view = target.m_nview;
			if (view == null || !view.IsValid())
			{
				return;
			}
			if (!view.IsOwner())
			{
				view.ClaimOwnership();
			}
			viking = target;
			life = target.GetComponent<VillageLife>();
			dvergrLife = target.GetComponent<DvergrLife>();
			envoyLife = target.GetComponent<EnvoyLife>();
			GreetIfStranger(Player.m_localPlayer);
			Inventory inventory = target.GetInventory();
			// A prop it holds for show, like a hammer, isn't its own to hand over
			VikingItems.RemoveProps(inventory);
			inventoryName = inventory.m_name;
			// Its name shows only once it knows the player
			string name = ((target is LivingVikingBody body) ? body.ShownName() : VikingNames.Get(target));
			inventory.m_name = ((name.Length > 0) ? name : "Viking");
			// The chest stays asleep, so it never makes an inventory of its own or saves one to the viking
			GameObject holder = new GameObject("VikingInventory");
			holder.SetActive(false);
			holder.transform.SetParent(target.transform, false);
			proxy = holder.AddComponent<Container>();
			proxy.m_name = inventory.m_name;
			proxy.m_nview = view;
			proxy.m_inventory = inventory;
			Hold(Player.m_localPlayer);
			InventoryGui.instance.Show(proxy, 1);
			VikingInventoryLayout.Apply(InventoryGui.instance, target, inventory.m_name);
		}

		/// <summary>
		/// Has the open viking greet a player it doesn't know, once this client runs it - one of an envoy's Dvergr in the
		/// envoy's own words
		/// </summary>
		/// <param name="player">The player</param>
		private static void GreetIfStranger(Player player)
		{
			if (life != null && envoyLife != null)
			{
				envoyLife.GreetIfStranger(player);
			}
			else if (life != null)
			{
				life.GreetIfStranger(player);
			}
			else if (dvergrLife != null)
			{
				dvergrLife.GreetIfStranger(player);
			}
		}

		/// <summary>
		/// Has the open viking stand facing the player a moment more - called every frame its inventory is open
		/// </summary>
		/// <param name="player">The player</param>
		private static void Hold(Player player)
		{
			if (life != null)
			{
				life.HoldForInventory(player);
			}
			if (dvergrLife != null)
			{
				dvergrLife.HoldForInventory(player);
			}
			if (envoyLife != null)
			{
				envoyLife.HoldForInventory(player);
			}
		}

		/// <summary>
		/// Keeps the open viking facing the player with its gear left as it is, has it take off what's been taken out
		/// of its inventory, and closes up once the window has closed - by the key again, or the game's own keys - or
		/// moved on, or the viking is gone or no longer this client's
		/// </summary>
		private static void UpdateOpen()
		{
			InventoryGui gui = InventoryGui.instance;
			bool showing = (gui != null && InventoryGui.IsVisible() && gui.m_currentContainer == proxy);
			bool valid = (viking != null && !viking.IsDead() && viking.m_nview != null && viking.m_nview.IsValid() && viking.m_nview.IsOwner());
			// The key closes the window again
			if (showing && KeyClaims.Down(InventoryKey))
			{
				gui.Hide();
				showing = false;
			}
			if (!showing || !valid || Player.m_localPlayer == null)
			{
				if (valid && gui != null && gui.m_currentContainer == proxy)
				{
					gui.Hide();
				}
				Close();
				return;
			}
			Hold(Player.m_localPlayer);
			TakeOffMissing();
			FollowMainWeapon();
			VikingInventoryLayout.Update(viking);
		}

		/// <summary>
		/// Keeps the weapon the viking wields as a rule its own when the player moves it within the viking's inventory,
		/// since it's noted by where it lies - while taking up the one the player had it put on in its place
		/// </summary>
		private static void FollowMainWeapon()
		{
			VikingCore core = viking.GetComponent<VikingCore>();
			if (core == null)
			{
				return;
			}
			// Moved from where it lay, while still noted there, it's followed to where it lies now
			if (mainWeapon != null && viking.GetInventory().ContainsItem(mainWeapon) && mainWeapon.m_gridPos != mainWeaponAt && core.WeaponSlot() == mainWeaponAt)
			{
				core.FollowWeapon(mainWeapon);
			}
			mainWeapon = core.MainWeaponItem();
			mainWeaponAt = ((mainWeapon != null) ? mainWeapon.m_gridPos : new Vector2i(-1, -1));
		}

		/// <summary>
		/// Has the viking take off whatever it has equipped that's no longer in its inventory - moved to the player's -
		/// and forget what it shows sheathed on its back that's gone, so nothing shows as worn that it doesn't have
		/// </summary>
		private static void TakeOffMissing()
		{
			Inventory inventory = viking.GetInventory();
			ItemDrop.ItemData[] worn = { viking.m_rightItem, viking.m_leftItem, viking.m_chestItem, viking.m_legItem, viking.m_helmetItem, viking.m_shoulderItem, viking.m_utilityItem, viking.m_ammoItem, viking.m_trinketItem };
			foreach (ItemDrop.ItemData item in worn)
			{
				if (item == null)
				{
					continue;
				}
				if (!inventory.ContainsItem(item))
				{
					viking.UnequipItem(item, false);
				}
				else
				{
					// Dragging an item about clears its mark as worn, which the viking still wears
					item.m_equipped = true;
				}
			}
			// Taking off a sheathed item only forgets it on the viking's back, since it isn't equipped
			foreach (ItemDrop.ItemData hidden in new ItemDrop.ItemData[] { viking.m_hiddenRightItem, viking.m_hiddenLeftItem })
			{
				if (hidden != null && !inventory.ContainsItem(hidden))
				{
					viking.UnequipItem(hidden, false);
				}
			}
		}

		/// <summary>
		/// Closes the viking's inventory when it's open and puts the window back as the game has it - its layout and its
		/// take all and stack all buttons - for when the mod is turned off
		/// </summary>
		public static void Shut()
		{
			InventoryGui gui = InventoryGui.instance;
			if (proxy != null)
			{
				if (Showing(gui))
				{
					gui.Hide();
				}
				Close();
			}
			restoreAt = -1f;
			VikingInventoryLayout.Restore(gui);
			if (gui != null)
			{
				if (gui.m_takeAllButton != null)
				{
					gui.m_takeAllButton.gameObject.SetActive(true);
				}
				if (gui.m_stackAllButton != null)
				{
					gui.m_stackAllButton.gameObject.SetActive(true);
				}
			}
		}

		/// <summary>
		/// Lets the viking go back to what it was doing and look after its gear again, gives its inventory back its
		/// name and takes the chest away - leaving the window's layout for the viking up for RestoreDelay seconds, while
		/// the window animates closing
		/// </summary>
		private static void Close()
		{
			// The layout stays while the window animates closing, so it closes as it looked (see Update)
			restoreAt = Time.unscaledTime + RestoreDelay;
			if (viking != null)
			{
				Inventory inventory = viking.GetInventory();
				if (inventoryName != null)
				{
					inventory.m_name = inventoryName;
				}
				TakeOffMissing();
			}
			if (life != null)
			{
				life.ReleaseInventory();
			}
			if (dvergrLife != null)
			{
				dvergrLife.ReleaseInventory();
			}
			if (envoyLife != null)
			{
				envoyLife.ReleaseInventory();
			}
			if (proxy != null)
			{
				Object.Destroy(proxy.gameObject);
			}
			proxy = null;
			viking = null;
			life = null;
			dvergrLife = null;
			envoyLife = null;
			inventoryName = null;
			mainWeapon = null;
		}
	}
}
