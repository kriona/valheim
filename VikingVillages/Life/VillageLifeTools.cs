using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The tools a village keeps for its vikings to chop trees, mine and plant with, and for its quests - AxesWanted axes,
	/// the ones its vikings carry counted, from the Black Forest on PickaxesWanted pickaxes and an axe good enough for
	/// fine wood, and a cultivator for a village with a field or two for one with more (see CultivatorsWanted) - crafted
	/// one at a time, the best the village has what it takes for, and put away in its chests - and the hammers and hoes a
	/// city's Smithy keeps (see CityTools.SmithyCraft)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How many axes a village keeps, counting those its vikings carry, and how many pickaxes a village from the Black
		/// Forest on keeps, when it can go mining
		/// </summary>
		internal const int AxesWanted = 3;
		internal const int PickaxesWanted = 4;

		/// <summary>
		/// The most cultivators a village keeps, however many fields it has
		/// </summary>
		internal const int CultivatorsMost = 2;

		/// <summary>
		/// Seconds between a viking's looks at whether its village is short of tools
		/// </summary>
		private const float ToolCheckInterval = 20f;

		/// <summary>
		/// When the viking next looks at whether its village is short of tools, in Time.time seconds
		/// </summary>
		private float nextToolCheck;

		/// <summary>
		/// Gets how many of a kind of tool a village keeps - AxesWanted axes, and PickaxesWanted pickaxes from the Black
		/// Forest on, where there's ore to mine
		/// </summary>
		/// <param name="kind">The kind of tool</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>How many</returns>
		internal static int ToolsWanted(ToolKind kind, int biome)
		{
			if (kind == ToolKind.Axe)
			{
				return(AxesWanted);
			}
			return((kind == ToolKind.Pickaxe && biome >= ResourceBook.BlackForest) ? PickaxesWanted : 0);
		}

		/// <summary>
		/// Gets how many cultivators a village keeps to plant its fields with - one for each field, up to
		/// CultivatorsMost, so two vikings can plant at once. A city counts one here, as its goal keeps each Farmhouse's
		/// own (see CityTools.PerFarm)
		/// </summary>
		/// <param name="fields">How many fields it has, a field of two beds counting once</param>
		/// <param name="city">Whether it's a city</param>
		/// <returns>How many, 0 without fields</returns>
		internal static int CultivatorsWanted(int fields, bool city)
		{
			return(Mathf.Clamp(fields, 0, (city ? 1 : CultivatorsMost)));
		}

		/// <summary>
		/// Checks whether a village that has a cultivator makes another - while it has fewer than it keeps, and only once
		/// it has its axes and pickaxes, whose materials it would take
		/// </summary>
		/// <param name="held">How many cultivators it has</param>
		/// <param name="wanted">How many it keeps (see CultivatorsWanted)</param>
		/// <param name="toolsShort">Whether it's short of an axe or a pickaxe</param>
		/// <returns>True when it does</returns>
		internal static bool CraftsSpareCultivator(int held, int wanted, bool toolsShort)
		{
			return(held > 0 && held < wanted && !toolsShort);
		}

		/// <summary>
		/// Checks whether an item is a pickaxe - one that mines, not held for show
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsPickaxe(ItemDrop.ItemData item)
		{
			return(VikingCore.IsPickaxe(item) && !VikingItems.IsProp(item));
		}

		/// <summary>
		/// Checks whether an item is an axe - a weapon that chops, not held for show
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsAxe(ItemDrop.ItemData item)
		{
			return(item != null && item.IsWeapon() && !VikingItems.IsProp(item) && item.GetDamage().m_chop > 0f);
		}

		/// <summary>
		/// Gets how many stacks of an item the village's chests keep of something the vikings don't use themselves (see
		/// StacksKeptFor)
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="village">The village, or null for none - a city's coins go in its coin chests (see CityTreasury),
		/// and its vikings carry no torches (see NoTorches)</param>
		/// <returns>How many stacks</returns>
		private static int KeptStacks(ItemDrop.ItemData item, Village village)
		{
			bool city = (village != null && village.IsCity());
			bool trophy = (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy);
			bool coins = (!city && GoldLedger.IsCoins(PrefabNames.Of(item)));
			int torches = ((IsTorch(item) && !city && village != null && village.Zdo != null) ? village.Zdo.GetInt(VillageRespawn.HeadCountKey) : 0);
			return(StacksKeptFor(trophy, !trophy && IsPickaxe(item), !trophy && IsAxe(item), !trophy && IsGear(item), coins, torches));
		}

		/// <summary>
		/// Works out how many stacks the village's chests keep of something the vikings don't use themselves - TrophyStacks
		/// of a trophy, as many axes and pickaxes as the village keeps, each its own stack, every piece of other gear -
		/// armor, a shield, a weapon, a trinket or a utility item like a strength belt - while the chests have room, for
		/// a viking who takes it up later, a village's coins while the chests have room too, to spend on things like belts
		/// and circlets, a torch for each of a village's vikings, who take one when theirs burns down (see TakeTorchJob),
		/// and VillageStacksMax of anything else
		/// </summary>
		/// <param name="trophy">Whether it's a trophy</param>
		/// <param name="pickaxe">Whether it's a pickaxe</param>
		/// <param name="axe">Whether it's an axe</param>
		/// <param name="gear">Whether it's gear a viking could take up (see IsGear)</param>
		/// <param name="coins">Whether it's the coins of a village that isn't a city</param>
		/// <param name="torches">For a torch, how many vikings the village has to carry one, or 0</param>
		/// <returns>How many stacks</returns>
		internal static int StacksKeptFor(bool trophy, bool pickaxe, bool axe, bool gear, bool coins = false, int torches = 0)
		{
			if (trophy)
			{
				return(TrophyStacks);
			}
			if (pickaxe)
			{
				return(PickaxesWanted);
			}
			if (axe)
			{
				return(AxesWanted);
			}
			return((gear || coins) ? int.MaxValue : Mathf.Max(VillageStacksMax, torches));
		}

		/// <summary>
		/// Works out how many more of an item a village wants from a quest - all the wood and food it's brought, and of
		/// anything else, as much as fills the stacks of it the village keeps (see KeptStacks), less what its chests hold
		/// already, the rest of which its vikings would carry out and drop. A city wants as much as its chests have room
		/// for, past what's on its way there, of whatever but gear has a home in them (see CityChests.IsHome). Of gear,
		/// which a viking may put on rather than store, and of anything else, it wants what any village does. Neither
		/// wants any of what summons a boss (see BossItems)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="prefabName">The item's prefab name</param>
		/// <returns>How many more, or int.MaxValue for wood, food, an item that isn't known, or a city's coins with none
		/// of its coin chests loaded to tell by</returns>
		internal static int KeepRoom(Village village, string prefabName)
		{
			if (BossItems.Has(prefabName))
			{
				return(0);
			}
			ItemDrop.ItemData item = ItemOf(prefabName);
			if (item == null || KindOf(item) != StoreKind.Other)
			{
				return(int.MaxValue);
			}
			bool city = village.IsCity();
			if (city && GoldLedger.IsCoins(prefabName))
			{
				return(StoresCoins(village, int.MaxValue));
			}
			CityChests.Kept kept = null;
			int room = 0;
			if (city && !IsGear(item))
			{
				room = CityTreasury.Stores(int.MaxValue, CityRoom(village, item, out kept), LootOnTheWay(village, prefabName));
				if (CityChests.IsHome(kept))
				{
					return(room);
				}
			}
			int held = 0;
			foreach (Container chest in VillageChests(village))
			{
				foreach (ItemDrop.ItemData stored in chest.GetInventory().GetAllItems())
				{
					held += ((stored.m_shared.m_name == item.m_shared.m_name) ? stored.m_stack : 0);
				}
			}
			int stacksLeave = KeepRoomFor(held, KeptStacks(item, village), item.m_shared.m_maxStackSize);
			// Things with no home share the Storage Hall's chests for them, so a city keeps only a village's stacks of each
			return((kept != null) ? Mathf.Min(room, stacksLeave) : stacksLeave);
		}

		/// <summary>
		/// Works out how many more of something the vikings don't use a village keeps, from what its chests hold
		/// </summary>
		/// <param name="held">How many its chests hold</param>
		/// <param name="stacksKept">How many stacks of it the village keeps</param>
		/// <param name="maxStack">How many make a full stack</param>
		/// <returns>How many more, never less than none</returns>
		internal static int KeepRoomFor(int held, int stacksKept, int maxStack)
		{
			// Gear and a village's coins are kept without limit, as int.MaxValue stacks, which would overflow multiplied out
			long room = (long)stacksKept * Mathf.Max(1, maxStack) - held;
			return((int)System.Math.Min(int.MaxValue, System.Math.Max(0L, room)));
		}

		/// <summary>
		/// Finds a tool for the viking to craft for the village's chests, one viking arming itself or the village at a
		/// time - an axe while the village has fewer than AxesWanted, the best it has what it takes for, or else a stone
		/// axe, gathering the stone for it; from the Black Forest on, an axe good enough for fine wood when it has none,
		/// and a pickaxe while it has fewer than PickaxesWanted, each only when the village has what it takes; a
		/// cultivator for a village with fields that has none, gathering what it's short of for one, and a second for one
		/// with several fields, only from what it can spare (see CraftsSpareCultivator and CanSpareCraft); and in a city,
		/// the hammers, hoes and axes its Smithy keeps (see FindSmithyToolWork) - not while the village is still loading,
		/// when its chests may not all be there yet (see VillageRespawn.Settled)
		/// </summary>
		/// <returns>The job, or null when the village has the tools it keeps, can't make the ones it's short of, or is
		/// still loading</returns>
		private Job FindToolStockWork()
		{
			if (viking == null || Time.time < nextToolCheck || OtherDoing(ArmingKey) || !VillageRespawn.Settled(village))
			{
				return(null);
			}
			nextToolCheck = Time.time + ToolCheckInterval;
			ResourceBook book = ResourceBookGame.Get();
			int biome = VillageCooking.VillageBiome(village);
			int fineTier = FineWoodTier(book);
			CountTools(fineTier, out int axes, out bool fineAxe, out int pickaxes);
			if (axes < ToolsWanted(ToolKind.Axe, biome))
			{
				Job axe = ToolCraftWork(book, ToolKind.Axe, 0, "Crafting an axe for the chests");
				return(axe ?? CraftWeaponWork(StoneAxePrefab, "Crafting an axe for the chests", true));
			}
			if (biome >= ResourceBook.BlackForest && !fineAxe)
			{
				Job fine = ToolCraftWork(book, ToolKind.Axe, fineTier, "Crafting an axe for fine wood");
				if (fine != null)
				{
					return(fine);
				}
			}
			if (pickaxes < ToolsWanted(ToolKind.Pickaxe, biome))
			{
				Job pickaxe = ToolCraftWork(book, ToolKind.Pickaxe, 0, "Crafting a pickaxe for the chests");
				if (pickaxe != null)
				{
					return(pickaxe);
				}
			}
			// A village with fields, or a city with its own (see CityFields), keeps cultivators to plant them with
			int cultivators = CultivatorsWanted(FarmPlots.Of(village.Zdo).Count + CityFields.Fields(village).Count, village.IsCity());
			if (cultivators > 0 && !HasTool(CultivatorPrefab))
			{
				Job cultivator = CraftWeaponWork(CultivatorPrefab, "Crafting a cultivator for the chests", true);
				if (cultivator != null)
				{
					return(cultivator);
				}
			}
			else if (cultivators > 1)
			{
				bool toolsShort = (pickaxes < ToolsWanted(ToolKind.Pickaxe, biome) || (biome >= ResourceBook.BlackForest && !fineAxe));
				if (CraftsSpareCultivator(CountCultivators(), cultivators, toolsShort) && CanSpareCraft(CultivatorPrefab, UsableChests()))
				{
					Job second = CraftWeaponWork(CultivatorPrefab, "Crafting a second cultivator for the chests", true);
					if (second != null)
					{
						return(second);
					}
				}
			}
			return(FindSmithyToolWork());
		}

		/// <summary>
		/// Finds a hammer, hoe or axe for a city's Smith to craft for the Smithy's chest, while the city has fewer than it
		/// keeps (see CityTools.SmithyCraft) - made only from what the city's chests hold past what its goal needs, and only
		/// once no arrows for the barracks wait (see SmithBusy). Axes in other chests are weapons, so only the Smithy's
		/// count, and a tool taken from the chest on a quest counts as coming back until the quest is over
		/// </summary>
		/// <returns>The job, or null outside a city, with the Smithy's chest not free to use, or with nothing to craft
		/// now</returns>
		private Job FindSmithyToolWork()
		{
			if (!village.IsCity())
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			Container smithy = chests.Find((Container chest) => CityChests.RoleNameOf(chest) == CityTools.SmithyChest);
			if (smithy == null)
			{
				return(null);
			}
			Dictionary<string, int> stored = new Dictionary<string, int>();
			foreach (Container chest in chests)
			{
				CountSmithyTools(chest.GetInventory(), stored, (string prefab, bool carried) => !carried && (prefab != CityTools.AxePrefab || chest == smithy));
			}
			Dictionary<string, int> comingBack = new Dictionary<string, int>();
			foreach (Character character in village.Vikings())
			{
				Humanoid other = character as Humanoid;
				if (other != null)
				{
					CountSmithyTools(other.GetInventory(), comingBack, CityTools.ComesBack);
				}
			}
			foreach (QuestRecord quest in VillageQuests.ReadAll(village))
			{
				foreach (string taken in quest.Tools)
				{
					if (System.Array.IndexOf(CityTools.SmithyTools, taken) >= 0)
					{
						comingBack[taken] = CountOf(comingBack, taken) + 1;
					}
				}
			}
			CityChests.Kept[] keeps = CityChests.KeepsOf(smithy);
			string tool = CityTools.SmithyCraft(stored, comingBack, (string prefab) => SmithyRoom(keeps, smithy, prefab), (string prefab) => CanSpareCraft(prefab, chests));
			if (tool == null || SmithBusy())
			{
				return(null);
			}
			return(CraftWeaponWork(tool, "Crafting a " + Localization.instance.Localize(ItemOf(tool).m_shared.m_name) + " for the Smithy", true));
		}

		/// <summary>
		/// Adds the hammers, hoes and axes in an inventory to a count of them (see CityTools.SmithyTools), leaving out
		/// those held for show
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <param name="counts">The count, by prefab name</param>
		/// <param name="counted">Checks whether a tool counts, from its prefab name and whether it's carried for a
		/// purpose</param>
		private static void CountSmithyTools(Inventory inventory, Dictionary<string, int> counts, System.Func<string, bool, bool> counted)
		{
			foreach (ItemDrop.ItemData item in inventory.GetAllItems())
			{
				string prefab = ((item.m_dropPrefab != null) ? PrefabNames.Of(item.m_dropPrefab) : null);
				if (prefab == null || System.Array.IndexOf(CityTools.SmithyTools, prefab) < 0 || VikingItems.IsProp(item) || !counted(prefab, VikingItems.IsCarried(item)))
				{
					continue;
				}
				counts[prefab] = CountOf(counts, prefab) + item.m_stack;
			}
		}

		/// <summary>
		/// Works out how many more of a tool the Smithy's chest takes
		/// </summary>
		/// <param name="keeps">The chest's role</param>
		/// <param name="smithy">The chest</param>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>How many, or 0 when the game has no such item</returns>
		private static int SmithyRoom(CityChests.Kept[] keeps, Container smithy, string prefab)
		{
			ItemDrop.ItemData sample = RoomSample(prefab);
			return((sample != null) ? CityChests.RoomIn(keeps, smithy, sample) : 0);
		}

		/// <summary>
		/// Checks whether the village can craft an item without going out for anything or taking what its goal needs (see
		/// HasSpare)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="gear">True for a viking's gear, which a city keeps some of its materials from (see
		/// ReserveHold)</param>
		/// <param name="counted">What those chests hold, when it's counted already (see CraftStock), or null</param>
		/// <returns>True when it can</returns>
		private bool CanSpareCraft(string prefab, List<Container> chests, bool gear = false, Dictionary<string, int> counted = null)
		{
			ArrowPlan plan = PlanCraft(prefab, out string _, false, chests, false, counted);
			if (plan == null || (plan.Wood > 0 && !HasSpare(RecipeWood, plan.Wood, chests, prefab, 1, false, counted)))
			{
				return(false);
			}
			return(plan.Others.TrueForAll((KeyValuePair<string, int> other) => HasSpare(other.Key, other.Value, chests, prefab, 1, gear, counted)) && plan.BossDrops.TrueForAll((KeyValuePair<string, int> drop) => HasStored(drop.Key, drop.Value, prefab, 1)));
		}

		/// <summary>
		/// Checks whether a city's Smith has work ahead of the Smithy's tools, whose materials they'd take - arrows due at
		/// the barracks or wanted there (see FindCityArrowWork)
		/// </summary>
		/// <returns>True when they have</returns>
		private bool SmithBusy()
		{
			if (CityArrowsDue(true))
			{
				return(true);
			}
			if (PlanPracticeArrows() != null)
			{
				return(true);
			}
			ArrowPlan arrows = PlanCityArrows();
			return(arrows != null && CityArrowsWanted(arrows.Prefab, arrows.Batch));
		}

		/// <summary>
		/// Checks whether the village has a tool - in its chests or carried by one of its vikings
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>True when it has one</returns>
		private bool HasTool(string prefab)
		{
			foreach (Container chest in UsableChests())
			{
				if (chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == prefab))
				{
					return(true);
				}
			}
			foreach (Character character in village.Vikings())
			{
				Humanoid other = character as Humanoid;
				if (other != null && other.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == prefab))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Counts the village's cultivators - in its loaded chests, those open or out of the viking's reach included, and
		/// carried by its vikings - leaving out those held for show
		/// </summary>
		/// <returns>How many</returns>
		private int CountCultivators()
		{
			int count = 0;
			foreach (Container chest in VillageChests(village))
			{
				count += chest.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => IsFieldTool(item, CultivatorPrefab)).Count;
			}
			foreach (Character character in village.Vikings())
			{
				Humanoid other = character as Humanoid;
				if (other != null)
				{
					count += other.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => IsFieldTool(item, CultivatorPrefab) && !VikingItems.IsProp(item)).Count;
				}
			}
			return(count);
		}

		/// <summary>
		/// Gets the tool tier an axe needs to cut the trees fine wood comes from (see ResourceBookGame)
		/// </summary>
		/// <param name="book">Every way to get each item, or null</param>
		/// <returns>The tier, or int.MaxValue when it isn't known, so no axe counts as good enough</returns>
		private static int FineWoodTier(ResourceBook book)
		{
			ResourceSource source = ((book != null) ? book.SourcesOf("FineWood").Find((ResourceSource candidate) => candidate.Tool == ToolKind.Axe) : null);
			return((source != null) ? source.ToolTier : int.MaxValue);
		}

		/// <summary>
		/// Counts the village's axes and pickaxes - in its chests and carried by its vikings, as their own or to put
		/// away - and whether one of its axes is good enough for fine wood
		/// </summary>
		/// <param name="fineTier">The tool tier an axe needs for fine wood</param>
		/// <param name="axes">Set to how many axes</param>
		/// <param name="fineAxe">Set to whether one is good enough for fine wood</param>
		/// <param name="pickaxes">Set to how many pickaxes</param>
		private void CountTools(int fineTier, out int axes, out bool fineAxe, out int pickaxes)
		{
			List<ItemDrop.ItemData> items = new List<ItemDrop.ItemData>();
			foreach (Container chest in UsableChests())
			{
				items.AddRange(chest.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => !VikingItems.IsCarried(item)));
			}
			foreach (Character character in village.Vikings())
			{
				Humanoid other = character as Humanoid;
				if (other != null)
				{
					items.AddRange(other.GetInventory().GetAllItems());
				}
			}
			axes = 0;
			fineAxe = false;
			pickaxes = 0;
			foreach (ItemDrop.ItemData item in items)
			{
				if (IsPickaxe(item))
				{
					pickaxes++;
				}
				else if (IsAxe(item))
				{
					axes++;
					fineAxe |= (item.m_shared.m_toolTier >= fineTier);
				}
			}
		}

		/// <summary>
		/// Finds the job crafting the best tool of a kind at a tier or above that the village has everything but wood
		/// for, to put away in a chest - never a battleaxe
		/// </summary>
		/// <param name="book">Every way to get each item, with the game's tools, or null</param>
		/// <param name="kind">The kind of tool</param>
		/// <param name="minTier">The lowest tier it may be</param>
		/// <param name="label">What the job shows as in the debug hover text</param>
		/// <returns>The job, or null when the village can make none</returns>
		private Job ToolCraftWork(ResourceBook book, ToolKind kind, int minTier, string label)
		{
			if (book == null)
			{
				return(null);
			}
			for (int i = book.Tools.Count - 1; i >= 0; i--)
			{
				ToolEntry tool = book.Tools[i];
				ItemDrop.ItemData item = ((tool.Kind == kind && tool.Tier >= minTier) ? ItemOf(tool.Prefab) : null);
				// A battleaxe chops too, but it's a weapon taking both hands rather than a tool to keep in a chest
				bool battleaxe = (item != null && kind == ToolKind.Axe && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.TwoHandedWeapon);
				if (item == null || battleaxe || PlanCraft(tool.Prefab, out string _) == null)
				{
					continue;
				}
				Job job = CraftWeaponWork(tool.Prefab, label, true);
				if (job != null)
				{
					return(job);
				}
			}
			return(null);
		}
	}
}
