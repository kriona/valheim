using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a viking carries - the wood and loot in its inventory, how much more it has room for by count and weight,
	/// and taking it into its inventory
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether an item in a viking's inventory is one it carries for a purpose
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="purpose">CarryWood or CarryLoot</param>
		/// <returns>True when it carries it for that</returns>
		internal static bool IsCarriedFor(ItemDrop.ItemData item, string purpose)
		{
			return(item != null && item.m_customData.TryGetValue(VikingItems.CarryKey, out string carried) && carried == purpose);
		}

		/// <summary>
		/// Gets how much wood the viking carries, of every kind
		/// </summary>
		/// <returns>The wood</returns>
		private int CarriedWood()
		{
			int wood = 0;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (IsCarriedFor(item, CarryWood))
				{
					wood += item.m_stack;
				}
			}
			return(wood);
		}

		/// <summary>
		/// Works out the most wood a viking carries while it gets the wood for a job - CarryMax, or all the job takes when
		/// that's more, like a windmill's 30
		/// </summary>
		/// <param name="needed">The wood the job takes</param>
		/// <returns>The most it carries</returns>
		internal static int WoodLoad(int needed)
		{
			return(Mathf.Max(CarryMax, needed));
		}

		/// <summary>
		/// Works out how much more wood of a kind the viking can carry (see WoodRoomFor)
		/// </summary>
		/// <param name="wood">The kind of wood</param>
		/// <param name="load">The most wood it carries (see WoodLoad)</param>
		/// <param name="laden">How much wood it carries however laden that leaves it, or 0 to keep within what it can
		/// carry</param>
		/// <returns>How much it can take</returns>
		private int WoodRoom(ItemDrop.ItemData wood, int load, int laden = 0)
		{
			return(WoodRoomFor(CarriedWood(), load, laden, SlotRoom(wood, CarryWood), WeightRoom(wood)));
		}

		/// <summary>
		/// Works out how much more wood a viking can carry - up to a load in all while it's no more laden than a player
		/// can be, and what a piece it builds back takes however laden that leaves it, as long as its inventory has slots
		/// </summary>
		/// <param name="carried">The wood it carries</param>
		/// <param name="load">The most wood it carries (see WoodLoad)</param>
		/// <param name="laden">How much wood it carries however laden that leaves it, or 0 for none</param>
		/// <param name="slots">How much more wood its inventory has slots for</param>
		/// <param name="weight">How much more wood it can carry before it's too heavily laden</param>
		/// <returns>How much it can take, 0 or less for none</returns>
		internal static int WoodRoomFor(int carried, int load, int laden, int slots, int weight)
		{
			return(Mathf.Min(slots, Mathf.Max(Mathf.Min(load - carried, weight), laden - carried)));
		}

		/// <summary>
		/// Checks whether the viking can carry any more wood
		/// </summary>
		/// <param name="load">The most wood it carries (see WoodLoad)</param>
		/// <param name="laden">How much wood it carries however laden that leaves it (see WoodRoom)</param>
		/// <returns>True when it carries less than the load and its inventory has room</returns>
		private bool CanCarryWood(int load, int laden = 0)
		{
			ItemDrop.ItemData plain = ItemOf("Wood");
			return(plain != null && WoodRoom(plain, load, laden) > 0);
		}

		/// <summary>
		/// Adds wood the viking gathered to what it carries
		/// </summary>
		/// <param name="wood">The kind of wood, whose stack is ignored</param>
		/// <param name="amount">How much</param>
		/// <param name="load">The most wood it carries (see WoodLoad)</param>
		/// <param name="laden">How much wood it carries however laden that leaves it (see WoodRoom)</param>
		/// <returns>How much it took, up to WoodRoom</returns>
		private int AddWood(ItemDrop.ItemData wood, int amount, int load, int laden = 0)
		{
			return(CarryLaden(wood, Mathf.Min(amount, WoodRoom(wood, load, laden)), CarryWood));
		}

		/// <summary>
		/// Uses up wood the viking carries, of any kind
		/// </summary>
		/// <param name="amount">How much</param>
		private void UseWood(int amount)
		{
			Inventory inventory = humanoid.GetInventory();
			foreach (ItemDrop.ItemData item in inventory.m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryWood)))
			{
				if (amount <= 0)
				{
					break;
				}
				int used = Mathf.Min(amount, item.m_stack);
				inventory.RemoveItem(item, used);
				amount -= used;
			}
		}

		/// <summary>
		/// Finds the loot the viking carries for a chest, passing over the arrows a city's Smith holds on to for the
		/// barracks (see HoldsCityArrows) and the food its Jarl is delivering (see HoldsDelivery)
		/// </summary>
		/// <returns>The loot, or null when it carries none</returns>
		private ItemDrop.ItemData CarriedLoot()
		{
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && !HoldsCityArrows(item) && !HoldsDelivery(PrefabNames.Of(item))));
		}

		/// <summary>
		/// Finds the loot the viking carries for a chest, passing over some stacks of it, the arrows a city's Smith holds
		/// on to for the barracks (see HoldsCityArrows) and the food its Jarl is delivering (see HoldsDelivery)
		/// </summary>
		/// <param name="skip">The stacks to pass over</param>
		/// <returns>The loot, or null when it carries none but those</returns>
		private ItemDrop.ItemData CarriedLoot(HashSet<ItemDrop.ItemData> skip)
		{
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && !skip.Contains(item) && !HoldsCityArrows(item) && !HoldsDelivery(PrefabNames.Of(item))));
		}

		/// <summary>
		/// Works out how many of an item the viking's inventory has room for, carried for a purpose - on its carried
		/// stacks of the item and in its empty slots, never on its own items
		/// </summary>
		/// <param name="template">The item</param>
		/// <param name="purpose">CarryWood or CarryLoot</param>
		/// <returns>How many it has room for</returns>
		private int CarryRoom(ItemDrop.ItemData template, string purpose)
		{
			return(Mathf.Min(SlotRoom(template, purpose), WeightRoom(template)));
		}

		/// <summary>
		/// Works out how many of an item the viking's inventory has slots for, carried for a purpose, however laden it
		/// is - on its carried stacks of the item and in its empty slots, never on its own items
		/// </summary>
		/// <param name="template">The item</param>
		/// <param name="purpose">CarryWood or CarryLoot</param>
		/// <returns>How many it has slots for</returns>
		private int SlotRoom(ItemDrop.ItemData template, string purpose)
		{
			Inventory inventory = humanoid.GetInventory();
			int maxStack = Mathf.Max(1, template.m_shared.m_maxStackSize);
			int room = (inventory.m_width * inventory.m_height - inventory.m_inventory.Count) * maxStack;
			foreach (ItemDrop.ItemData item in inventory.GetAllItems())
			{
				if (StacksWith(item, template, purpose))
				{
					room += Mathf.Max(0, maxStack - item.m_stack);
				}
			}
			return(room);
		}

		/// <summary>
		/// Works out how many of an item the viking can carry before it's as laden as a player can be - its whole
		/// inventory counts, what it wears included, the way a player's does
		/// </summary>
		/// <param name="template">The item</param>
		/// <returns>How many</returns>
		private int WeightRoom(ItemDrop.ItemData template)
		{
			float each = template.m_shared.m_weight;
			if (each <= 0f)
			{
				return(int.MaxValue);
			}
			float left = body.GetMaxCarryWeight() - humanoid.GetInventory().GetTotalWeight();
			return(Mathf.Max(0, Mathf.FloorToInt(left / each)));
		}

		/// <summary>
		/// Checks whether more of an item can go on a stack the viking carries
		/// </summary>
		/// <param name="item">The stack in its inventory</param>
		/// <param name="template">The item</param>
		/// <param name="purpose">CarryWood or CarryLoot</param>
		/// <returns>True when it's a carried stack of the same item</returns>
		private static bool StacksWith(ItemDrop.ItemData item, ItemDrop.ItemData template, string purpose)
		{
			return(IsCarriedFor(item, purpose) && item.m_shared.m_name == template.m_shared.m_name && item.m_quality == template.m_quality && item.m_variant == template.m_variant && item.m_worldLevel == template.m_worldLevel);
		}

		/// <summary>
		/// Puts items in the viking's inventory as carried for a purpose, as many as it can carry before it's as laden as
		/// a player can be - onto its carried stacks of the item first, then into empty slots, never onto its own items
		/// </summary>
		/// <param name="template">The item, whose stack is ignored</param>
		/// <param name="amount">How many</param>
		/// <param name="purpose">CarryWood or CarryLoot</param>
		/// <returns>How many it had room for</returns>
		private int Carry(ItemDrop.ItemData template, int amount, string purpose)
		{
			if (template == null)
			{
				return(0);
			}
			return(CarryLaden(template, Mathf.Min(amount, WeightRoom(template)), purpose));
		}

		/// <summary>
		/// Puts items in the viking's inventory as carried for a purpose, as many as it has slots for, however laden that
		/// leaves it - onto its carried stacks of the item first, then into empty slots, never onto its own items
		/// </summary>
		/// <param name="template">The item, whose stack is ignored</param>
		/// <param name="amount">How many</param>
		/// <param name="purpose">CarryWood or CarryLoot</param>
		/// <returns>How many it had room for</returns>
		private int CarryLaden(ItemDrop.ItemData template, int amount, string purpose)
		{
			if (amount <= 0 || template == null || template.m_dropPrefab == null)
			{
				return(0);
			}
			Inventory inventory = humanoid.GetInventory();
			int maxStack = Mathf.Max(1, template.m_shared.m_maxStackSize);
			int placed = 0;
			foreach (ItemDrop.ItemData item in inventory.GetAllItems())
			{
				if (placed >= amount)
				{
					break;
				}
				if (StacksWith(item, template, purpose) && item.m_stack < maxStack)
				{
					int added = Mathf.Min(amount - placed, maxStack - item.m_stack);
					item.m_stack += added;
					placed += added;
				}
			}
			while (placed < amount)
			{
				Vector2i slot = inventory.FindEmptySlot(false);
				if (slot.x < 0)
				{
					break;
				}
				ItemDrop.ItemData copy = template.Clone();
				copy.m_stack = Mathf.Min(amount - placed, maxStack);
				copy.m_gridPos = slot;
				copy.m_equipped = false;
				copy.m_customData[VikingItems.CarryKey] = purpose;
				inventory.m_inventory.Add(copy);
				placed += copy.m_stack;
			}
			if (placed > 0)
			{
				inventory.Changed();
				if (purpose == CarryLoot)
				{
					NoteHaul();
				}
			}
			return(placed);
		}

		/// <summary>
		/// Makes an item of a prefab to carry, the way the game adds one to an inventory
		/// </summary>
		/// <param name="prefabName">The item's prefab</param>
		/// <returns>The item, or null when there's no such prefab</returns>
		private static ItemDrop.ItemData ItemOf(string prefabName)
		{
			GameObject prefab = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefabName) : null);
			ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return(null);
			}
			ItemDrop.ItemData item = drop.m_itemData.Clone();
			item.m_dropPrefab = prefab;
			item.m_stack = 1;
			item.m_worldLevel = (byte)Game.m_worldLevel;
			return(item);
		}

		/// <summary>
		/// Gets the item lying on the ground as an item to carry, with its prefab set
		/// </summary>
		/// <param name="drop">The item on the ground</param>
		/// <returns>The item, or null when its prefab is unknown</returns>
		private static ItemDrop.ItemData ItemOf(ItemDrop drop)
		{
			ItemDrop.ItemData item = drop.m_itemData;
			if (item.m_dropPrefab == null && ObjectDB.instance != null)
			{
				item.m_dropPrefab = ObjectDB.instance.GetItemPrefab(Utils.GetPrefabName(drop.gameObject));
			}
			return((item.m_dropPrefab != null) ? item : null);
		}
	}
}
