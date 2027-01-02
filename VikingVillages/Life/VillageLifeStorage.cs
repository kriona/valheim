using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The village's chests - those loaded near the viking that it may use, finding one with room for what it carries,
	/// walking to it and opening it, putting things in, and dumping what no chest has room for
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Lists the village's chests the viking may use - public ones in the village, not on a cart or ship, not a
		/// tombstone, not open, and not one a player keeps the vikings out of - leaving out those it couldn't get to lately.
		/// At its city's farm in the Meadows, they're the farm's (see SideChests)
		/// </summary>
		/// <returns>The chests</returns>
		private List<Container> UsableChests()
		{
			if (village == null)
			{
				return(new List<Container>());
			}
			long start = PerfLog.Start();
			// Made with room for all of them, since a city has a hundred chests or more and its vikings list them often
			List<Container> all = SideChests();
			List<Container> chests = new List<Container>(all.Count);
			foreach (Container chest in all)
			{
				if (chest != null && chest.m_nview != null && chest.m_nview.IsValid() && !Avoided(chest.m_nview.GetZDO().m_uid) && !OpenByOther(chest))
				{
					chests.Add(chest);
				}
			}
			PerfLog.End(PerfLog.FindGroup, "usable chests", start);
			return(chests);
		}

		/// <summary>
		/// How often the loaded chests, items on the ground, beehives and pickables are listed again for the vikings to
		/// look through, in seconds
		/// </summary>
		private const float LoadedListTime = 2f;

		/// <summary>
		/// The chests, items on the ground, vikings' tombstones, beehives and pickables loaded when they were last listed,
		/// shared by every viking this client runs - some may have been destroyed since, so each is checked before it's
		/// used
		/// </summary>
		private static readonly List<Container> loadedChests = new List<Container>();
		private static readonly List<ItemDrop> loadedDrops = new List<ItemDrop>();
		private static readonly List<Container> loadedGraves = new List<Container>();
		private static readonly List<Beehive> loadedHives = new List<Beehive>();
		private static readonly List<Pickable> loadedPickables = new List<Pickable>();

		/// <summary>
		/// When the loaded objects were last listed, in Time.time seconds, or -1 before they have been
		/// </summary>
		private static float loadedListedAt = -1f;

		/// <summary>
		/// Lists the loaded chests, items on the ground, vikings' tombstones, beehives and pickables from what's noted as
		/// they wake (see LoadedObjects) and the game's own list of items on the ground, unless they were listed less than
		/// LoadedListTime seconds ago - so a list doesn't change within a frame, and can be gone through while what's
		/// called along the way looks at it too
		/// </summary>
		private static void ListLoaded()
		{
			if (loadedListedAt >= 0f && Time.time - loadedListedAt < LoadedListTime)
			{
				return;
			}
			loadedListedAt = Time.time;
			loadedChests.Clear();
			loadedDrops.Clear();
			loadedGraves.Clear();
			loadedHives.Clear();
			loadedPickables.Clear();
			if (ZNetScene.instance == null)
			{
				return;
			}
			loadedChests.AddRange(LoadedObjects.Chests.Loaded());
			foreach (Container chest in loadedChests)
			{
				if (chest != null && IsGrave(chest.m_nview))
				{
					loadedGraves.Add(chest);
				}
			}
			loadedHives.AddRange(LoadedObjects.Hives.Loaded());
			loadedPickables.AddRange(LoadedObjects.Pickables.Loaded());
			foreach (ItemDrop drop in ItemDrop.s_instances)
			{
				if (drop != null && drop.m_nview != null && drop.m_nview.IsValid())
				{
					loadedDrops.Add(drop);
				}
			}
		}

		/// <summary>
		/// The loaded chests (see ListLoaded)
		/// </summary>
		/// <returns>The chests, some of which may have been destroyed since they were listed</returns>
		private static List<Container> LoadedChests()
		{
			ListLoaded();
			return(loadedChests);
		}

		/// <summary>
		/// The loaded items on the ground (see ListLoaded)
		/// </summary>
		/// <returns>The items, some of which may have been picked up or destroyed since they were listed</returns>
		private static List<ItemDrop> LoadedDrops()
		{
			ListLoaded();
			return(loadedDrops);
		}

		/// <summary>
		/// The loaded beehives (see ListLoaded)
		/// </summary>
		/// <returns>The beehives, some of which may have been destroyed since they were listed</returns>
		private static List<Beehive> LoadedHives()
		{
			ListLoaded();
			return(loadedHives);
		}

		/// <summary>
		/// The loaded pickables (see ListLoaded)
		/// </summary>
		/// <returns>The pickables, some of which may have been destroyed since they were listed</returns>
		private static List<Pickable> LoadedPickables()
		{
			ListLoaded();
			return(loadedPickables);
		}

		/// <summary>
		/// Checks whether the viking may use a chest
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it's a public chest of the village that's free to use</returns>
		private bool Usable(Container chest)
		{
			if (!IsSideChest(chest))
			{
				return(false);
			}
			return(!Avoided(chest.m_nview.GetZDO().m_uid) && !OpenByOther(chest));
		}

		/// <summary>
		/// Checks whether a player or another game has a chest open - marked in use by anyone but this viking and the
		/// other vikings this game runs (see OpenByOtherFor), or held by a player standing at it (see HeldByPlayer)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when they have</returns>
		private bool OpenByOther(Container chest)
		{
			bool inUse = (chest.m_nview.GetZDO().GetInt(ZDOVars.s_inUse) != 0 || chest.IsInUse());
			bool sharedHere = (inUse && chest != openChest && chest.m_nview.IsOwner() && OpenByVikingHere(chest));
			return(OpenByOtherFor(HeldByPlayer(chest), inUse, chest == openChest, sharedHere));
		}

		/// <summary>
		/// Works out whether a chest is open to a viking - vikings run by the same game share a chest it owns, since they
		/// all change the one copy of it and every change is saved as it's made, while a player or another game having it
		/// open keeps them out, as changes made anywhere but the chest's owner are lost
		/// </summary>
		/// <param name="heldByPlayer">Whether a player of another game stands at it while their game owns it</param>
		/// <param name="inUse">Whether it's marked in use</param>
		/// <param name="openedByThis">Whether this viking has it open</param>
		/// <param name="sharedHere">Whether this game owns it and another viking it runs has it open</param>
		/// <returns>True when someone else has it open</returns>
		internal static bool OpenByOtherFor(bool heldByPlayer, bool inUse, bool openedByThis, bool sharedHere)
		{
			if (heldByPlayer)
			{
				return(true);
			}
			return(inUse && !openedByThis && !sharedHere);
		}

		/// <summary>
		/// Checks whether any viking this game runs has a chest open (see ShowChestOpen) - a viking's life runs only on
		/// the game that owns it, so only those have a chest open
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when one has</returns>
		private static bool OpenByVikingHere(Container chest)
		{
			foreach (VillageLife life in All)
			{
				if (life != null && life.openChest == chest)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether the viking would use a chest but for another viking or a player having it open (see
		/// OpenByOther) - one of the village's that it isn't leaving alone after it couldn't get to it
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it would</returns>
		private bool BusyForOther(Container chest)
		{
			return(IsSideChest(chest) && !Avoided(chest.m_nview.GetZDO().m_uid) && OpenByOther(chest));
		}

		/// <summary>
		/// Finds the nearest of the village's chests the viking may use that holds an item it takes as its own, leaving
		/// out what's carried for something and the tools other vikings are on their way to take (see UnclaimedTools)
		/// </summary>
		/// <param name="wanted">Which items it takes</param>
		/// <param name="prefab">The tool's prefab name the claims are made by, or null to count every one</param>
		/// <returns>The chest, or null when none holds one</returns>
		private Container FreeChestWith(System.Predicate<ItemDrop.ItemData> wanted, string prefab = null)
		{
			Container best = null;
			float bestDistance = float.MaxValue;
			foreach (Container chest in UsableChests())
			{
				float distance = Vector3.Distance(chest.transform.position, transform.position);
				if (distance >= bestDistance || UnclaimedTools(chest, wanted, prefab) <= 0)
				{
					continue;
				}
				best = chest;
				bestDistance = distance;
			}
			return(best);
		}

		/// <summary>
		/// Describes for the log who has open a chest the viking finds open by another (see OpenByOther) - each other
		/// viking this client runs that has it open, with its job and how long it has had it open, the local player with
		/// it open, or another player standing at it - or that it's marked in use with none of them holding it
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="kind">Set to the short form, for the totals - "a viking", "a player" or "no one"</param>
		/// <returns>The words, like "open by Astrid at (...) (Loot) for 2s"</returns>
		internal string ChestHolder(Container chest, out string kind)
		{
			List<string> holders = new List<string>();
			foreach (VillageLife other in All)
			{
				if (other != null && other != this && other.openChest == chest)
				{
					holders.Add(TestLog.Name(other.humanoid, "F1") + " (" + other.LogJobName() + ") for " + (Time.time - other.openChestSince).ToString("F0") + "s");
				}
			}
			kind = ((holders.Count > 0) ? "a viking" : "no one");
			if (InventoryGui.instance != null && InventoryGui.instance.m_currentContainer == chest)
			{
				holders.Add("the local player");
			}
			else if (HeldByPlayer(chest))
			{
				holders.Add("a player standing at it");
			}
			if (kind == "no one" && holders.Count > 0)
			{
				kind = "a player";
			}
			if (holders.Count == 0)
			{
				return("marked in use with no viking this client runs or player holding it");
			}
			return("open by " + string.Join(", ", holders));
		}

		/// <summary>
		/// Finds the nearest of the village's chests with room for an item that the viking would use but for another
		/// viking or a player having it open (see OpenByOther) - not one it's leaving alone after it couldn't get to it, or
		/// one outside its city's walls at night (see KeepsLootInside)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>The chest, or null when there's none</returns>
		private Container BusyChestFor(ItemDrop.ItemData item)
		{
			bool inside = KeepsLootInside();
			List<Container> usable = UsableChests();
			Container best = null;
			float bestDistance = float.MaxValue;
			int villageStacks = -1;
			foreach (Container chest in VillageChests(village))
			{
				if (Avoided(chest.m_nview.GetZDO().m_uid) || !OpenByOther(chest) || (inside && !CityBounds.Inside(village, chest.transform.position)) || ChestRoom(chest, item, usable, ref villageStacks) <= 0)
				{
					continue;
				}
				float distance = Vector3.Distance(chest.transform.position, transform.position);
				if (distance < bestDistance)
				{
					best = chest;
					bestDistance = distance;
				}
			}
			return(best);
		}

		/// <summary>
		/// How far from the chest that keeps an item a stop-gap chest for it may stand, in meters (see StopGapChestFor) -
		/// far enough for any of a building's chests, and short of the same building on another farm
		/// </summary>
		private const float StopGapReach = 15f;

		/// <summary>
		/// Finds a chest of a city's to put an item in for now while a player or another game has the chest that keeps it
		/// open - the nearest of the viking's usable chests in the same building, whatever it keeps, with room for any of
		/// it. The Maintenance Worker's Sort the Chests, or a Farmer at the end of their shift in a Farmhouse, carries it
		/// on to the chest that keeps it (see FindSortWork)
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="keeper">The busy chest that keeps it</param>
		/// <returns>The chest, or null outside a city or when no chest of the building has room</returns>
		private Container StopGapChestFor(ItemDrop.ItemData item, Container keeper)
		{
			string building = BuildingOfRole(CityChests.RoleNameOf(keeper));
			if (building == null)
			{
				return(null);
			}
			bool anywhere = PutsAnywhere();
			Container best = null;
			float bestDistance = float.MaxValue;
			foreach (Container chest in UsableChests())
			{
				if (chest == keeper || BuildingOfRole(CityChests.RoleNameOf(chest)) != building || CityChests.KeepsOf(chest) == null || Vector3.Distance(chest.transform.position, keeper.transform.position) > StopGapReach || !MayPutIn(chest, item, anywhere) || StopGapRoom(chest, item) <= 0)
				{
					continue;
				}
				float distance = Vector3.Distance(chest.transform.position, transform.position);
				if (distance < bestDistance)
				{
					best = chest;
					bestDistance = distance;
				}
			}
			return(best);
		}

		/// <summary>
		/// Reads the building's design name from a city chest's role's name (see CityChests.RoleName)
		/// </summary>
		/// <param name="role">The role's name, like "Bakery:1"</param>
		/// <returns>The building's name, like "Bakery", or null for a chest with no role</returns>
		internal static string BuildingOfRole(string role)
		{
			int colon = (string.IsNullOrEmpty(role) ? -1 : role.LastIndexOf(':'));
			return((colon > 0) ? role.Substring(0, colon) : null);
		}

		/// <summary>
		/// Works out how many of an item a stop-gap chest takes (see StopGapChestFor) - the room on its stacks of the item
		/// and its empty slots, whatever it keeps
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item</param>
		/// <returns>How many fit</returns>
		private static int StopGapRoom(Container chest, ItemDrop.ItemData item)
		{
			return(StackRoom(chest, item) + chest.GetInventory().GetEmptySlots() * Mathf.Max(1, item.m_shared.m_maxStackSize));
		}

		/// <summary>
		/// Checks whether a chest is one of a village's, which its vikings use - one in the village (see ChestOfVillage)
		/// that no player keeps them out of (see VillageChestUse)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="chest">The chest</param>
		/// <returns>True when it is</returns>
		internal static bool IsVillageChest(Village village, Container chest)
		{
			return(ChestOfVillage(village, chest) && !VillageChestUse.KeptOut(chest));
		}

		/// <summary>
		/// Checks whether a chest is one a village's vikings would use unless a player keeps them out of it - a public one
		/// in the village or its houses, whoever built it, not on a cart or ship, not a tombstone and not one of the game's
		/// treasure chests
		/// </summary>
		/// <param name="village">The village, or null</param>
		/// <param name="chest">The chest</param>
		/// <returns>True when it is</returns>
		internal static bool ChestOfVillage(Village village, Container chest)
		{
			if (village == null || !FitsVillageChest(chest))
			{
				return(false);
			}
			Vector3 position = chest.transform.position;
			return(village.Contains(position) || village.InHouse(position, 1f));
		}

		/// <summary>
		/// Checks whether a chest is of a kind a village's vikings use, wherever it stands - a public one, not on a cart or
		/// ship, not a tombstone and not one of the game's treasure chests
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it is</returns>
		private static bool FitsVillageChest(Container chest)
		{
			if (chest == null || chest.m_nview == null || !chest.m_nview.IsValid() || chest.m_privacy != Container.PrivacySetting.Public)
			{
				return(false);
			}
			return(chest.m_rootObjectOverride == null && chest.m_wagon == null && !chest.m_autoDestroyEmpty && !IsTreasureChest(chest) && chest.GetComponent<TombStone>() == null && chest.GetComponentInParent<Ship>() == null);
		}

		/// <summary>
		/// On a chest of the game's treasure chests that a farm, or a house its vikings take in, was generated with, that
		/// it's the village's own (see FarmSpawns.OnChestAwake)
		/// </summary>
		public static readonly int OwnChestKey = "kriona.VikingVillages.ownChest".GetStableHashCode();

		/// <summary>
		/// Checks whether a chest is one of the game's treasure chests - buried in the ground, or standing in a ruin or
		/// a crypt - which fill themselves with loot the first time they load, unlike a chest built as a piece, which
		/// starts empty. One can lie inside a village, but it's the world's and not the village's - unless the village
		/// was generated with it (see OwnChestKey)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it is</returns>
		internal static bool IsTreasureChest(Container chest)
		{
			if (!HasDefaultLoot(chest))
			{
				return(false);
			}
			ZNetView view = ((chest.m_nview != null) ? chest.m_nview : chest.GetComponent<ZNetView>());
			ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
			return(zdo == null || !zdo.GetBool(OwnChestKey));
		}

		/// <summary>
		/// Checks whether a chest's prefab fills it with loot the first time it loads, as the game's treasure chests do
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it does</returns>
		internal static bool HasDefaultLoot(Container chest)
		{
			return(chest.m_defaultItems != null && chest.m_defaultItems.m_drops.Count > 0);
		}

		/// <summary>
		/// Each village's chests as VillageChests last listed them, and the frame they were listed in - a viking looking
		/// for work asks for them from finder after finder, and many vikings may look in the same frame
		/// </summary>
		private static readonly Dictionary<Village, List<Container>> frameChests = new Dictionary<Village, List<Container>>();
		private static int frameChestsAt = -1;

		/// <summary>
		/// Lists a village's loaded chests, the ones its vikings use (see IsVillageChest) - worked out once a frame for
		/// each village, each caller getting a copy of its own without any chest gone since
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The chests</returns>
		public static List<Container> VillageChests(Village village)
		{
			if (village == null)
			{
				return(new List<Container>());
			}
			return(FrameVillageChests(village).FindAll((Container chest) => chest != null && chest.m_nview != null && chest.m_nview.IsValid()));
		}

		/// <summary>
		/// Gets a village's loaded chests as they were listed this frame (see VillageChests), listing them when they
		/// haven't been - the list kept for the frame itself, which may hold a chest destroyed since and mustn't be changed
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The chests</returns>
		private static List<Container> FrameVillageChests(Village village)
		{
			if (Time.frameCount != frameChestsAt)
			{
				frameChests.Clear();
				frameChestsAt = Time.frameCount;
			}
			if (!frameChests.TryGetValue(village, out List<Container> chests))
			{
				long start = PerfLog.Start();
				chests = LoadedChests().FindAll((Container chest) => IsVillageChest(village, chest));
				frameChests[village] = chests;
				PerfLog.End(PerfLog.FindGroup, "the village's chests", start);
			}
			return(chests);
		}

		/// <summary>
		/// Checks whether another player's game owns a chest while that player stands at it - as it does once they've
		/// asked to open it, before their game marks it in use, and taking it then would lose what they move in it
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it does</returns>
		internal static bool HeldByPlayer(Container chest)
		{
			long owner = chest.m_nview.GetZDO().GetOwner();
			if (owner == 0L || owner == ZDOMan.GetSessionID())
			{
				return(false);
			}
			Vector3 position = chest.transform.position;
			foreach (Player player in Player.GetAllPlayers())
			{
				ZDO zdo = ((player != null && player.m_nview != null) ? player.m_nview.GetZDO() : null);
				if (zdo != null && zdo.GetOwner() == owner && Vector3.Distance(player.transform.position, position) <= PlayerChestRange)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is inside an active ward
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		public static bool Warded(Vector3 point)
		{
			foreach (PrivateArea area in PrivateArea.m_allAreas)
			{
				if (area != null && area.IsEnabled() && area.IsInside(point, 0f))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// How far down a city's overflow chest is ranked for an item, past every rank of its main chests, and how far up
		/// its chest of feasts is while it's short of the item (see ChestRankFor)
		/// </summary>
		private const int OverflowRank = 8;

		/// <summary>
		/// Finds the chest to put an item in, among the village's chests the viking may use - the nearest of those ranked
		/// first (see ChestRankFor), so a chest that takes all of it comes before one that takes part, and a part goes to
		/// top up an unfinished stack of it first - only those it may put the item in now (see PutInCheck)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>The chest, or null when none has room for any of it</returns>
		private Container FindChestFor(ItemDrop.ItemData item)
		{
			return(FindChestFor(item, PutsAnywhere()));
		}

		/// <summary>
		/// Finds the chest to put an item in, as the best of the village's chests the viking may put it in now (see
		/// ChestRankFor and PutInCheck), for a job that takes it anywhere or one that doesn't
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="anywhere">True when it puts things away for a job that takes it anywhere</param>
		/// <returns>The chest, or null when none has room for any of it</returns>
		private Container FindChestFor(ItemDrop.ItemData item, bool anywhere)
		{
			return(FindChestFor(item, UsableChests(), transform.position, PutInCheck(item, anywhere)));
		}

		/// <summary>
		/// Checks whether what the viking carries waits for the morning - at night inside its city's walls (see
		/// KeepsLootInside), when no chest inside them takes any of it, one another has open included, and one outside
		/// them does
		/// </summary>
		/// <param name="item">What it carries</param>
		/// <param name="anywhere">True when it puts things away for a job that takes it anywhere</param>
		/// <returns>True when it does</returns>
		private bool WaitsForMorning(ItemDrop.ItemData item, bool anywhere)
		{
			if (!KeepsLootInside() || FindChestFor(item, anywhere) != null || BusyChestFor(item) != null)
			{
				return(false);
			}
			// One that's open just now, or that it couldn't get to, may well take it by morning
			return(LootRoom(item, VillageChests(village), 1, PutInCheck(item, anywhere, true)) > 0);
		}

		/// <summary>
		/// Finds the chest to put an item in among some of a village's chests, by how each ranks for it (see
		/// ChestRankFor), for a viking or a visitor putting something away - a city's chest of feasts ahead of any other
		/// while it's short of what the feasts are made from (see CityFeasts.ShortOf)
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="chests">The chests, all of which count the village's stacks of it</param>
		/// <param name="from">Where whoever puts it away is</param>
		/// <param name="mayPutIn">Which of the chests it may go in (see PutInCheck), or null for all of them</param>
		/// <returns>The chest, or null when none has room for any of it</returns>
		internal static Container FindChestFor(ItemDrop.ItemData item, List<Container> chests, Vector3 from, System.Predicate<Container> mayPutIn = null)
		{
			Container best = null;
			int bestRank = int.MaxValue;
			float bestDistance = float.MaxValue;
			int villageStacks = -1;
			foreach (Container chest in chests)
			{
				if (mayPutIn != null && !mayPutIn(chest))
				{
					continue;
				}
				bool holdsItem = chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData stored) => SameStack(stored, item));
				int rank = ChestRankFor(ChestRoom(chest, item, chests, ref villageStacks), StackRoom(chest, item), holdsItem, item.m_stack);
				if (rank < 0)
				{
					continue;
				}
				// A city's overflow chest, or one an item only passes through, only takes what its main chests have no
				// room for, and a chest food is delivered to only what the chest it's delivered from has no room for
				CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
				if (keeps != null && (CityChests.RanksLast(keeps, item) || CityDeliveries.TakesAfterSource(CityChests.RoleNameOf(chest), (item.m_dropPrefab != null) ? item.m_dropPrefab.name : null)))
				{
					rank += OverflowRank;
				}
				else if (keeps != null && item.m_dropPrefab != null && CityFeasts.ShortOf(CityChests.RoleNameOf(chest), keeps, item.m_dropPrefab.name, CityChests.Held(chest, item.m_dropPrefab.name)))
				{
					rank -= OverflowRank;
				}
				float distance = Vector3.Distance(chest.transform.position, from);
				if (rank < bestRank || (rank == bestRank && distance < bestDistance))
				{
					best = chest;
					bestRank = rank;
					bestDistance = distance;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether the viking may put an item in a chest - any chest when it puts things away for a job that takes
		/// it anywhere (see PutsAnywhere), a Farmhouse's chest for one of the farm tools it keeps, which takes the viking
		/// out to the farm (see FarmToolChest), and otherwise only one where its profession lets it walk (see
		/// CityReaches)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item</param>
		/// <param name="anywhere">True when it puts things away for a job that takes it anywhere</param>
		/// <returns>True when it may</returns>
		private bool MayPutIn(Container chest, ItemDrop.ItemData item, bool anywhere)
		{
			return(anywhere || FarmToolChest(item, chest) || CityReaches(chest.transform.position));
		}

		/// <summary>
		/// Checks whether the viking's job takes it anywhere (see CityFreeJob), so it may put things in any of the
		/// village's chests (see MayPutIn)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool PutsAnywhere()
		{
			return(job != null && CityFreeJob(job));
		}

		/// <summary>
		/// Gets which of the village's chests the viking may put an item in (see MayPutIn), for the room the chests have
		/// for it as loot (see LootRoom) - at night inside its city's walls only those inside them (see KeepsLootInside)
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="anywhere">True when it puts things away for a job that takes it anywhere</param>
		/// <param name="byMorning">True to count the chests outside the walls at night too, for what it may hold on to
		/// until the morning</param>
		/// <returns>The check, or null when it may put the item in any of them</returns>
		private System.Predicate<Container> PutInCheck(ItemDrop.ItemData item, bool anywhere, bool byMorning = false)
		{
			bool inside = (!byMorning && KeepsLootInside());
			if (!inside && (anywhere || !KeptToCity()))
			{
				return(null);
			}
			return((Container chest) => (!inside || CityBounds.Inside(village, chest.transform.position)) && MayPutIn(chest, item, anywhere));
		}

		/// <summary>
		/// Checks whether a chest is a Farmhouse's and an item one of the farm tools each farm keeps (see CityTools)
		/// </summary>
		/// <param name="item">The item, or null</param>
		/// <param name="chest">The chest, or null</param>
		/// <returns>True when it is</returns>
		internal static bool FarmToolChest(ItemDrop.ItemData item, Container chest)
		{
			string role = ((chest != null) ? CityChests.RoleNameOf(chest) : null);
			return(item != null && item.m_dropPrefab != null && CityTools.PerFarm(item.m_dropPrefab.name) > 0 && role != null && role.StartsWith(CityDesigns.FarmhouseName + ":"));
		}

		/// <summary>
		/// Ranks a chest for putting in an amount of an item, the lowest first - one whose unfinished stacks of the item
		/// take all of it, so no slot is used, then one with an unfinished stack of it to fill before the rest goes in a
		/// slot beside it, then one that already holds some, keeping the item together, then any that takes all of it -
		/// and after all of those, one that takes only part of it, ranked the same way, so the part tops up an unfinished
		/// stack first
		/// </summary>
		/// <param name="room">How many of the item the chest takes (see ChestRoom)</param>
		/// <param name="stackRoom">How many more its unfinished stacks of the item take</param>
		/// <param name="holdsItem">Whether it holds any of the item</param>
		/// <param name="amount">How many of the item go in</param>
		/// <returns>The rank, from 0, or -1 when the chest takes none of it</returns>
		internal static int ChestRankFor(int room, int stackRoom, bool holdsItem, int amount)
		{
			if (room <= 0 || amount <= 0)
			{
				return(-1);
			}
			int rank = 3;
			if (stackRoom >= amount)
			{
				rank = 0;
			}
			else if (stackRoom > 0)
			{
				rank = 1;
			}
			else if (holdsItem)
			{
				rank = 2;
			}
			return((room >= amount) ? rank : rank + 4);
		}

		/// <summary>
		/// Picks the chest to put an amount of an item in, among chests with room for it - the nearest whose unfinished
		/// stacks of the item take all of it, so no slot is used, or else the nearest with an unfinished stack of it to
		/// fill before the rest goes in a slot beside it, or else the nearest that already holds some, keeping the item
		/// together, or else the nearest at all - so an item is topped up to full stacks before it's spread over new ones
		/// </summary>
		/// <param name="fits">The chests with room for it</param>
		/// <param name="item">The item</param>
		/// <param name="amount">How much of it goes in</param>
		/// <returns>The chest, or null when there's none</returns>
		private Container NearestStacking(List<Container> fits, ItemDrop.ItemData item, int amount)
		{
			// A city's overflow chests, and those an item only passes through, only take what its main chests have no
			// room for
			List<Container> main = fits.FindAll((Container chest) => !(CityChests.KeepsOf(chest) is CityChests.Kept[] keeps && CityChests.RanksLast(keeps, item)));
			if (main.Count > 0)
			{
				fits = main;
			}
			Container chosen = Nearest(fits.FindAll((Container chest) => StackRoom(chest, item) >= amount));
			if (chosen == null)
			{
				chosen = Nearest(fits.FindAll((Container chest) => StackRoom(chest, item) > 0));
			}
			if (chosen == null)
			{
				chosen = Nearest(fits.FindAll((Container chest) => chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData stored) => SameStack(stored, item))));
			}
			return((chosen != null) ? chosen : Nearest(fits));
		}

		/// <summary>
		/// Works out how much more of an item a chest's unfinished stacks of it hold
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item</param>
		/// <returns>How many more fit on its stacks</returns>
		private static int StackRoom(Container chest, ItemDrop.ItemData item)
		{
			int maxStack = Mathf.Max(1, item.m_shared.m_maxStackSize);
			int room = 0;
			foreach (ItemDrop.ItemData stored in chest.GetInventory().GetAllItems())
			{
				if (SameStack(stored, item))
				{
					room += Mathf.Max(0, maxStack - stored.m_stack);
				}
			}
			return(room);
		}

		/// <summary>
		/// Checks whether an item stored in a chest is one an item goes onto when it's put in, the way the game stacks
		/// them - the same item, quality and world level
		/// </summary>
		/// <param name="stored">The item in the chest</param>
		/// <param name="item">The item put in</param>
		/// <returns>True when it stacks onto it</returns>
		private static bool SameStack(ItemDrop.ItemData stored, ItemDrop.ItemData item)
		{
			return(StackMerge.SameStack(stored, item));
		}

		/// <summary>
		/// Checks whether a chest has room for all of an item - see ChestRoom
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item</param>
		/// <param name="chests">The village's chests the vikings may use, for counting its stacks of an item they don't
		/// use</param>
		/// <returns>True when it has</returns>
		private static bool HasRoom(Container chest, ItemDrop.ItemData item, List<Container> chests)
		{
			return(ChestRoom(chest, item, chests) >= item.m_stack);
		}

		/// <summary>
		/// Checks whether vikings who may carry things out of a village carry out an item no chest takes - anything but a
		/// city's coins (see CityTreasury.StaysInCity)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="item">The item</param>
		/// <param name="carriesOut">Whether they may carry things out of the village now (see CarriesOut)</param>
		/// <returns>True when they do</returns>
		private static bool TakesOut(Village village, ItemDrop.ItemData item, bool carriesOut)
		{
			return(carriesOut && !CityTreasury.StaysInCity(village != null && village.IsCity(), PrefabNames.Of(item)));
		}

		/// <summary>
		/// Checks whether a viking wants an item lying around the village - when the chests have room for any of it, since
		/// it puts in as much as fits (see PutLoot), past what it and the village's other vikings already carry there - or
		/// it's something the vikings don't use, which it carries out of the village when no chest takes it and it may
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="carriesOut">Whether it may carry the item out of the village now (see CarriesOut and
		/// TakesOut)</param>
		/// <param name="carried">How many of the item the viking carries as loot (see CarriedLootOf)</param>
		/// <param name="coming">How many of the item others bring to the chests (see LootWithOthers)</param>
		/// <param name="mayPutIn">Which of the chests the viking may put the item in (see PutInCheck), or null for all of
		/// them</param>
		/// <returns>True when it wants it</returns>
		private static bool WantsLoot(ItemDrop.ItemData item, List<Container> chests, bool carriesOut, int carried, int coming, System.Predicate<Container> mayPutIn = null)
		{
			if (carriesOut && KindOf(item) == StoreKind.Other)
			{
				return(true);
			}
			int taken = carried + coming;
			return(LootRoom(item, chests, taken + 1, mayPutIn) > taken);
		}

		/// <summary>
		/// Checks whether the viking wants an item among the loot from a kill (see FindKillLoot) - when the chests have
		/// room for more of it than the viking and the village's others carry there (see LootWithOthers), whatever kind of
		/// thing it is, or it's gear the viking would put on (see WouldPutOn), whether or not they have
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="carried">How many of the item the viking carries as loot (see CarriedLootOf)</param>
		/// <param name="mayPutIn">Which of the chests the viking may put the item in (see PutInCheck), or null for all of
		/// them</param>
		/// <returns>True when it wants it</returns>
		private bool WantsKillLoot(ItemDrop.ItemData item, List<Container> chests, int carried, System.Predicate<Container> mayPutIn = null)
		{
			int taken = carried + LootWithOthers(PrefabNames.Of(item));
			return(LootRoom(item, chests, taken + 1, mayPutIn) > taken || WouldPutOn(item));
		}

		/// <summary>
		/// Works out how many of an item the village's chests the viking may put it in take in all (see ChestRoom),
		/// stopping once they take as many as are asked about
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="chests">The village's chests the viking may use, all of which count the village's stacks of
		/// it</param>
		/// <param name="most">How many are asked about</param>
		/// <param name="mayPutIn">Which of the chests the viking may put the item in (see PutInCheck), or null for all of
		/// them</param>
		/// <returns>How many they take, up to most or a little past it</returns>
		private static int LootRoom(ItemDrop.ItemData item, List<Container> chests, int most, System.Predicate<Container> mayPutIn = null)
		{
			int villageStacks = -1;
			int room = 0;
			foreach (Container chest in chests)
			{
				if (mayPutIn != null && !mayPutIn(chest))
				{
					continue;
				}
				room += ChestRoom(chest, item, chests, ref villageStacks);
				if (room >= most)
				{
					break;
				}
			}
			return(room);
		}

		/// <summary>
		/// Works out how many of a pile of loot a viking takes to put away - only what the chests have room for past what
		/// it and the village's other vikings already carry there, so the rest is left lying for when they have room -
		/// but of anything other than wood and food the whole pile when it may carry things out of the village now, since
		/// it carries out what no chest takes - and from a kill only what the chests have room for, whatever it is, and at
		/// least one of what it would put on
		/// </summary>
		/// <param name="kind">What kind of thing the loot is</param>
		/// <param name="stack">How many lie in the pile</param>
		/// <param name="chestRoom">How many of it the chests take</param>
		/// <param name="carried">How many of it the viking carries as loot</param>
		/// <param name="fromKill">True for loot from a kill (see WantsKillLoot)</param>
		/// <param name="putsOn">True for gear from a kill the viking would put on (see WouldPutOn)</param>
		/// <param name="coming">How many of it others bring to the chests (see LootWithOthers)</param>
		/// <param name="carriesOut">Whether the viking may carry things out of the village now (see CarriesOut)</param>
		/// <returns>How many it takes, from none to the whole pile</returns>
		internal static int LootTake(StoreKind kind, int stack, int chestRoom, int carried, bool fromKill = false, bool putsOn = false, int coming = 0, bool carriesOut = true)
		{
			if (kind == StoreKind.Other && !fromKill && carriesOut)
			{
				return(stack);
			}
			return(Mathf.Clamp(chestRoom - carried - coming, (putsOn ? 1 : 0), stack));
		}

		/// <summary>
		/// Checks whether a viking carrying a stack out of the village turns back to put it away - only once the chests
		/// have room for all of it past what others bring there, so room for a few of it doesn't turn it around
		/// </summary>
		/// <param name="stack">How many it carries out</param>
		/// <param name="chestRoom">How many of it the chests take</param>
		/// <param name="coming">How many of it others bring to the chests (see LootWithOthers)</param>
		/// <returns>True when it does</returns>
		internal static bool FitsAfterAll(int stack, int chestRoom, int coming)
		{
			return(chestRoom - coming >= stack);
		}

		/// <summary>
		/// Works out how many of a pile of loot the viking takes to put away (see LootTake) - all of it when a missing
		/// piece takes it to build back (see NeededToRebuild) - counting the room only in the chests it may put it in (see
		/// MayPutIn)
		/// </summary>
		/// <param name="item">The loot</param>
		/// <param name="stack">How many lie in the pile</param>
		/// <param name="anywhere">True when it puts things away for a job that takes it anywhere</param>
		/// <param name="fromKill">True for loot from a kill (see WantsKillLoot)</param>
		/// <returns>How many it takes</returns>
		private int LootAmount(ItemDrop.ItemData item, int stack, bool anywhere, bool fromKill = false)
		{
			StoreKind kind = KindOf(item);
			if ((kind == StoreKind.Other && !fromKill && TakesOut(village, item, CarriesOut())) || NeededToRebuild(item))
			{
				return(stack);
			}
			int carried = CarriedLootOf(item);
			int coming = LootWithOthers(PrefabNames.Of(item));
			// What a kill dropped it takes for a chest outside its city's walls at night too, holding on to it until the
			// morning (see WaitsForMorning), as it's weighed when it goes for it (see FindKillLoot)
			return(LootTake(kind, stack, LootRoom(item, UsableChests(), stack + carried + coming, PutInCheck(item, anywhere, fromKill)), carried, fromKill, fromKill && WouldPutOn(item), coming, false));
		}

		/// <summary>
		/// Checks whether any of the village's chests the viking may use has room for all of an item - see ChestRoom
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>True when one has</returns>
		private static bool AnyHasRoom(ItemDrop.ItemData item, List<Container> chests)
		{
			int villageStacks = -1;
			foreach (Container chest in chests)
			{
				if (ChestRoom(chest, item, chests, ref villageStacks) >= item.m_stack)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Counts the stacks of an item in some chests
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="chests">The chests</param>
		/// <returns>How many stacks hold it</returns>
		private static int StacksIn(ItemDrop.ItemData item, List<Container> chests)
		{
			int stacks = 0;
			foreach (Container chest in chests)
			{
				foreach (ItemDrop.ItemData stored in chest.GetInventory().GetAllItems())
				{
					if (stored.m_shared.m_name == item.m_shared.m_name && stored.m_worldLevel == item.m_worldLevel)
					{
						stacks++;
					}
				}
			}
			return(stacks);
		}

		/// <summary>
		/// What a chest holds, by what the vikings keep a slot free for
		/// </summary>
		internal enum StoreKind
		{
			Wood,
			Food,
			Other
		}

		/// <summary>
		/// Works out what kind of thing an item is, for storing it - raw meat and the rest a cooking station cooks count
		/// as food
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>Wood, food or anything else</returns>
		private static StoreKind KindOf(ItemDrop.ItemData item)
		{
			if (IsWoodItem(item))
			{
				return(StoreKind.Wood);
			}
			return((VikingFood.IsFood(item) || VillageCooking.IsRaw(item)) ? StoreKind.Food : StoreKind.Other);
		}

		/// <summary>
		/// Works out how many of an item the vikings may put in a chest - onto its stacks of the item, and into its empty
		/// slots, keeping one free for wood until it holds some wood and one for food until it holds some food, so loot
		/// never crowds out what they gather - for wood, while no more than ChestWoodShare of its slots hold wood, and for
		/// anything else, a new stack only when the chest has none of it and the village's chests have fewer than it keeps
		/// (see KeptStacks)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item</param>
		/// <param name="chests">The village's chests the vikings may use, for counting its stacks of an item they don't
		/// use, or null for wood and food</param>
		/// <returns>How many fit</returns>
		private static int ChestRoom(Container chest, ItemDrop.ItemData item, List<Container> chests)
		{
			int villageStacks = -1;
			return(ChestRoom(chest, item, chests, ref villageStacks));
		}

		/// <summary>
		/// Works out how many of an item the vikings may put in a chest (see ChestRoom), for one of many chests weighed
		/// for the same item - the village's stacks of it counted only once, by the first chest that needs them
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item</param>
		/// <param name="chests">The village's chests the vikings may use, for counting its stacks of an item they don't
		/// use, or null for wood and food</param>
		/// <param name="villageStacks">The village's stacks of the item in the chests, or -1 before they're counted, set
		/// once they are</param>
		/// <returns>How many fit</returns>
		private static int ChestRoom(Container chest, ItemDrop.ItemData item, List<Container> chests, ref int villageStacks)
		{
			// A city's chest keeps only its own things (see CityChests), and one it was built with that keeps nothing in
			// particular, like a house's private chest, takes nothing that has a chest of its own
			CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
			if (keeps != null)
			{
				return(CityChests.RoomIn(keeps, chest, item));
			}
			if (CityChests.CityBuilt(chest) && CityChests.HasHome(CityChests.FactsOf(item), CityChests.CityOf(chest)))
			{
				return(0);
			}
			Inventory store = chest.GetInventory();
			StoreKind kind = KindOf(item);
			int slots = store.m_width * store.m_height;
			int maxStack = Mathf.Max(1, item.m_shared.m_maxStackSize);
			int woodSlots = 0;
			bool holdsFood = false;
			bool holdsItem = false;
			int stackRoom = 0;
			foreach (ItemDrop.ItemData stored in store.GetAllItems())
			{
				StoreKind storedKind = KindOf(stored);
				if (storedKind == StoreKind.Wood)
				{
					woodSlots++;
				}
				else if (storedKind == StoreKind.Food)
				{
					holdsFood = true;
				}
				if (stored.m_shared.m_name == item.m_shared.m_name && stored.m_worldLevel == item.m_worldLevel)
				{
					stackRoom += Mathf.Max(0, maxStack - stored.m_stack);
					holdsItem = true;
				}
			}
			bool counted = (kind == StoreKind.Other && chests != null && (!holdsItem || maxStack == 1));
			if (counted && villageStacks < 0)
			{
				villageStacks = StacksIn(item, chests);
			}
			// Only how many coins and torches are kept goes by the village, so it's looked up only for them
			Village around = ((IsTorch(item) || GoldLedger.IsCoins(PrefabNames.Of(item))) ? Village.Find(chest.transform.position) : null);
			return(ChestRoomFor(kind, slots, store.m_inventory.Count, woodSlots, holdsFood, holdsItem, (counted ? villageStacks : 0), KeptStacks(item, around), stackRoom, maxStack));
		}

		/// <summary>
		/// Works out how many of an item the vikings may put in a chest from what the chest holds - the room on its
		/// stacks of the item, and its empty slots less one kept for wood until it holds wood and one for food until it
		/// holds food, for wood only while no more than ChestWoodShare of its slots hold wood, and for anything else
		/// one new stack only while the village has fewer stacks of it than it keeps - and for an item that stacks, only
		/// when the chest has none of it, while one that doesn't stack, like a tool, can go beside another
		/// </summary>
		/// <param name="kind">What kind of thing the item is</param>
		/// <param name="slots">How many slots the chest has</param>
		/// <param name="used">How many of its slots hold something</param>
		/// <param name="woodSlots">How many of its slots hold wood</param>
		/// <param name="holdsFood">Whether it holds any food</param>
		/// <param name="holdsItem">Whether it holds any of the item</param>
		/// <param name="villageStacks">How many stacks of the item the village's chests hold, counted for anything
		/// but wood and food</param>
		/// <param name="stacksKept">How many stacks of the item the village keeps (see KeptStacks)</param>
		/// <param name="stackRoom">How many more of the item its stacks of it take</param>
		/// <param name="maxStack">How many of the item make a full stack</param>
		/// <returns>How many fit, never less than none</returns>
		internal static int ChestRoomFor(StoreKind kind, int slots, int used, int woodSlots, bool holdsFood, bool holdsItem, int villageStacks, int stacksKept, int stackRoom, int maxStack)
		{
			int newSlots = slots - used - ReservedSlots(kind, woodSlots, holdsFood);
			if (kind == StoreKind.Wood)
			{
				newSlots = Mathf.Min(newSlots, Mathf.FloorToInt(slots * ChestWoodShare) - woodSlots);
			}
			else if (kind == StoreKind.Other)
			{
				bool enough = ((holdsItem && maxStack > 1) || villageStacks >= stacksKept);
				newSlots = (enough ? 0 : Mathf.Min(newSlots, 1));
			}
			return(stackRoom + Mathf.Max(0, newSlots) * maxStack);
		}

		/// <summary>
		/// Works out how many of a chest's empty slots are kept from an item - one for wood until the chest holds some
		/// wood and one for food until it holds some food, so loot never crowds out what the vikings gather - none of
		/// them kept from the kind they're kept for
		/// </summary>
		/// <param name="kind">What kind of thing the item is</param>
		/// <param name="woodSlots">How many of the chest's slots hold wood</param>
		/// <param name="holdsFood">Whether the chest holds any food</param>
		/// <returns>How many slots, from none to two</returns>
		internal static int ReservedSlots(StoreKind kind, int woodSlots, bool holdsFood)
		{
			return(((kind != StoreKind.Wood && woodSlots == 0) ? 1 : 0) + ((kind != StoreKind.Food && !holdsFood) ? 1 : 0));
		}

		/// <summary>
		/// Counts a chest's empty slots that loot of the kind the vikings don't use may go in - those not kept for wood
		/// or food (see ReservedSlots)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>How many slots</returns>
		private static int LootSlotsFree(Container chest)
		{
			Inventory store = chest.GetInventory();
			int woodSlots = 0;
			bool holdsFood = false;
			foreach (ItemDrop.ItemData stored in store.GetAllItems())
			{
				StoreKind storedKind = KindOf(stored);
				if (storedKind == StoreKind.Wood)
				{
					woodSlots++;
				}
				else if (storedKind == StoreKind.Food)
				{
					holdsFood = true;
				}
			}
			return(LootSlotsFreeFor(store.m_width * store.m_height, store.m_inventory.Count, woodSlots, holdsFood));
		}

		/// <summary>
		/// Works out how many of a chest's empty slots loot of the kind the vikings don't use may go in, from what the
		/// chest holds - its empty slots less those kept for wood and food (see ReservedSlots)
		/// </summary>
		/// <param name="slots">How many slots the chest has</param>
		/// <param name="used">How many of its slots hold something</param>
		/// <param name="woodSlots">How many of its slots hold wood</param>
		/// <param name="holdsFood">Whether it holds any food</param>
		/// <returns>How many slots, never less than none</returns>
		internal static int LootSlotsFreeFor(int slots, int used, int woodSlots, bool holdsFood)
		{
			return(Mathf.Max(0, slots - used - ReservedSlots(StoreKind.Other, woodSlots, holdsFood)));
		}

		/// <summary>
		/// Why no chest takes something the vikings don't use, when the village keeps as many stacks of it as it does
		/// (see KeptStacks), and when no chest has a slot left for it
		/// </summary>
		internal const string HoldEnoughWhy = "the chests hold enough of it";
		internal const string NoRoomWhy = "no chest has room for it";

		/// <summary>
		/// Works out why no chest the viking may use takes all of something the vikings don't use (see NoChestWhyFor),
		/// and describes the chests for the log - how many of the village's it may use, how many of their slots are free
		/// for loot, and in a city the chests that keep it (see DescribeKeepers)
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="detail">Set to the chests' description, starting " - "</param>
		/// <returns>HoldEnoughWhy or NoRoomWhy</returns>
		private string NoChestWhy(ItemDrop.ItemData item, out string detail)
		{
			List<Container> usable = UsableChests();
			int free = 0;
			foreach (Container chest in usable)
			{
				free += LootSlotsFree(chest);
			}
			detail = " - " + usable.Count + " of the village's " + VillageChests(village).Count + " chests usable, " + free + " slots free for loot" + DescribeKeepers(item);
			return(NoChestWhyFor(StacksIn(item, usable), KeptStacks(item, village)));
		}

		/// <summary>
		/// Describes for the log each of a city's chests whose role keeps an item, and why it took none of it - out of
		/// the viking's use and why, or how much of the item it holds of the most it keeps and how many of its slots are
		/// used
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>The chests, starting ", " - in a city saying so when none keeps it, and outside one empty</returns>
		private string DescribeKeepers(ItemDrop.ItemData item)
		{
			CityChests.Facts facts = CityChests.FactsOf(item);
			List<string> notes = new List<string>();
			foreach (Container chest in VillageChests(village))
			{
				CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
				CityChests.Kept kept = ((keeps != null) ? CityChests.KeptBy(keeps, facts) : null);
				if (kept == null)
				{
					continue;
				}
				ZDO zdo = chest.m_nview.GetZDO();
				string why;
				if (!IsVillageChest(village, chest))
				{
					why = "a player keeps the vikings out of it";
				}
				else if (Avoided(zdo.m_uid))
				{
					why = "left alone after the viking couldn't get to it";
				}
				else if (HeldByPlayer(chest))
				{
					why = "a player holds it";
				}
				else if (OpenByOther(chest))
				{
					why = "in use";
				}
				else
				{
					Inventory store = chest.GetInventory();
					int slots = store.m_width * store.m_height;
					why = "holds " + CityChests.Held(chest, facts.Prefab) + " of the " + CityChests.Limit(keeps, kept, slots, facts.MaxStack) + " it keeps, " + store.m_inventory.Count + " of its " + slots + " slots used, room for " + CityChests.RoomIn(keeps, chest, item);
				}
				notes.Add(zdo.GetString(CityStock.RoleKey) + " at " + Coords.Of(chest.transform.position) + ((kept.Overflow || kept.Passing) ? " (overflow)" : "") + " " + why);
			}
			if (notes.Count > 0)
			{
				return(", the chests keeping " + facts.Prefab + ": " + string.Join(", ", notes));
			}
			return((village.IsCity() ? ", no chest keeps " + facts.Prefab : ""));
		}

		/// <summary>
		/// Works out why no chest takes all of something the vikings don't use - the chests hold enough of it once they
		/// hold as many stacks of it as the village keeps, when no chest takes a new stack of it, and otherwise no chest
		/// has a slot left for it. Gear and a village's coins, kept while the chests have room, only ever have no room
		/// </summary>
		/// <param name="villageStacks">How many stacks of it the chests the viking may use hold</param>
		/// <param name="stacksKept">How many stacks of it the village keeps (see KeptStacks)</param>
		/// <returns>HoldEnoughWhy or NoRoomWhy</returns>
		internal static string NoChestWhyFor(int villageStacks, int stacksKept)
		{
			return((villageStacks >= stacksKept) ? HoldEnoughWhy : NoRoomWhy);
		}

		/// <summary>
		/// How far from a chest, or anything else with no front to use it from, the floor nearest it is looked for, in
		/// meters (see StandCandidates)
		/// </summary>
		private const float ChestStandSearch = 2.5f;

		/// <summary>
		/// How far above or below the spot to stand at to use a chest a viking walking there can be and still take itself
		/// as there, in meters (see GoToChest)
		/// </summary>
		private const float ChestStandHeight = 1.5f;

		/// <summary>
		/// How far below a chest the spot to stand at to use it is looked for from in turn, in meters - the chest
		/// itself, then a meter at a time down toward the floor under a chest stacked on others or on a shelf (see
		/// FindChestStand)
		/// </summary>
		private static readonly float[] ChestStandDrops = { 0f, 1f, 2f, 3f };

		/// <summary>
		/// How far above a chest the spot to stand at to use it can be, still on the chest's floor rather than on a floor
		/// over it, and how far below it, as under a chest on the top shelf, in meters (see StandFitsChest)
		/// </summary>
		private const float ChestStandAbove = 0.5f;
		private const float ChestStandBelow = 3.5f;

		/// <summary>
		/// Checks whether the viking can use a chest from where it stands, the way a player opens one - the chest within
		/// ChestCloseReach of its feet and in its reach (see Reaches), so it never uses one through a floor or wall
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it can</returns>
		internal bool AtChest(Container chest)
		{
			if (!WithinChestClose(Vector3.Distance(chest.transform.position, transform.position)))
			{
				return(false);
			}
			return(Reaches(chest.gameObject));
		}

		/// <summary>
		/// Walks or runs the viking to the spot to stand at to use a chest, rather than to the chest itself, whose own
		/// spot can't be stood on - its job uses the chest as soon as it reaches it on the way (see AtChest). One near
		/// the spot seen from above but on another floor - in the room under a chest upstairs, or on the stairs over one
		/// downstairs - follows its path on toward it rather than taking itself as there, while it stands more than
		/// ChestStandHeight below or above the spot (see GoUp). A walk that stops by the spot with the chest still out of
		/// reach steps on to the spot itself (see StepOnTo), and one that still ends where it can't use the chest fails,
		/// setting moveFailed, so its job leaves the chest alone and tries another
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="chest">The chest</param>
		/// <param name="run">True to run there</param>
		internal void GoToChest(float dt, Container chest, bool run = false)
		{
			bool there;
			bool standing = ChestStand(chest, out Vector3 stand);
			if (!standing)
			{
				there = Go(dt, chest.transform.position, ChestReach, run);
			}
			else
			{
				there = GoUp(dt, stand, StandReach(Utils.DistanceXZ(stand, chest.transform.position), ChestReach), run, ChestStandHeight);
			}
			if (moveFailed)
			{
				NoteStandFailed(chest.m_nview, StandKind.Chest);
			}
			if (!there || moveFailed || AtChest(chest))
			{
				return;
			}
			if (standing && StepOnTo(chest.gameObject, stand))
			{
				return;
			}
			ai.StopMoving();
			moveFailed = true;
			NoteStandFailed(chest.m_nview, StandKind.Chest);
			TestLog.Count("Troubles", "chest walk ended out of the chest's reach");
			TestLog.Count("Walks given up, by job", LogJobName());
		}

		/// <summary>
		/// Finds the spot to stand at to use a chest (see FindStand) - near the nearest a viking can stand to it, which can
		/// be a little way off when what's around it, like a bed or the wall it stands against, keeps the floor right
		/// beside it out of reach
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="stand">The spot, or where the chest stands when there's none</param>
		/// <returns>False when there's none</returns>
		private bool ChestStand(Container chest, out Vector3 stand)
		{
			StandLook look = FindStand(chest.m_nview, chest.gameObject, StandKind.Chest, chest.transform.position, ChestReach);
			bool found = (look != null && look.Found);
			stand = (found ? look.Spot : chest.transform.position);
			return(found);
		}

		/// <summary>
		/// Looks for the spot to walk to to use a chest that no spot around it passed the tests for (see FallBackStand) -
		/// the nearest point a viking can stand within ChestStandSearch of the chest, or of a point ChestStandDrops below
		/// it, the first of those on the chest's floor or the floor under it (see StandFitsChest) that's in the chest's
		/// room or in sight of it rather than past the wall it stands against (see VikingDoors.Together). The chest is
		/// looked at from the spot as if at the spot's height (see ChestAtStand), so the view runs across the room above
		/// the floor, never up into a shelf over a chest stacked on others - and a chest high on a shelf is used from the
		/// floor in front, never from a floor over it
		/// </summary>
		/// <param name="chest">Where the chest stands</param>
		/// <param name="stand">Given the spot, or the chest's position when there's none</param>
		/// <param name="nearest">Given the first point found on the chest's floor or under it, whether or not it's in the
		/// chest's room or in sight of it, or the chest's position when there's none</param>
		/// <returns>False when there's no spot</returns>
		private static bool FindChestStand(Vector3 chest, out Vector3 stand, out Vector3 nearest)
		{
			stand = chest;
			nearest = chest;
			bool anyFound = false;
			foreach (float drop in ChestStandDrops)
			{
				if (!NavmeshPoints.FindValidPoint(out Vector3 valid, chest + Vector3.down * drop, ChestStandSearch, Pathfinding.AgentType.Humanoid) || !StandFitsChest(valid.y, chest.y))
				{
					continue;
				}
				if (!anyFound)
				{
					anyFound = true;
					nearest = valid;
				}
				if (VikingDoors.Together(valid, ChestAtStand(chest, valid)))
				{
					stand = valid;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a spot's height fits it for standing at to use a chest - no more than ChestStandAbove above the
		/// chest, so not on a floor over it, and no more than ChestStandBelow below it
		/// </summary>
		/// <param name="standHeight">The spot's height</param>
		/// <param name="chestHeight">The chest's height</param>
		/// <returns>True when it does</returns>
		internal static bool StandFitsChest(float standHeight, float chestHeight)
		{
			float rise = standHeight - chestHeight;
			return(rise <= ChestStandAbove && rise >= -ChestStandBelow);
		}

		/// <summary>
		/// Brings a chest down or up to the height of a spot to stand at to use it - the same place seen from above - to
		/// look at it across the room from the spot
		/// </summary>
		/// <param name="chest">Where the chest stands</param>
		/// <param name="stand">The spot</param>
		/// <returns>The chest's place at the spot's height</returns>
		internal static Vector3 ChestAtStand(Vector3 chest, Vector3 stand)
		{
			return(new Vector3(chest.x, stand.y, chest.z));
		}

		/// <summary>
		/// Takes a chest over from whoever owns it so the viking can change what's in it, with what's in it brought up
		/// to date and its unfinished stacks merged (see StackMerge), unless it's no longer free to use
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>False when it can't be used</returns>
		private bool OpenChest(Container chest)
		{
			if (!Usable(chest))
			{
				return(false);
			}
			NoteChestReached(chest);
			chestMissesInRow = 0;
			if (!chest.m_nview.IsOwner())
			{
				chest.m_nview.ClaimOwnership();
			}
			// The game doesn't load a chest marked in use, which ShowChestOpen has done, so the mark is lifted while it
			// loads - except while the local player has it open, when what's in it is already up to date and loading
			// would swap out the items under their cursor
			if (InventoryGui.instance == null || InventoryGui.instance.m_currentContainer != chest)
			{
				bool inUse = chest.m_inUse;
				chest.m_inUse = false;
				chest.Load();
				chest.m_inUse = inUse;
				// It tidies the chest as it opens it, merging unfinished stacks of an item so each item takes as few slots
				// as it fits in
				StackMerge.Merge(chest.GetInventory());
			}
			return(true);
		}

		/// <summary>
		/// Puts the loot the viking carries in a chest it has reached, as much of it as the chest still takes, up to most,
		/// the rest left carried for another chest - counting the food that goes in at dusk or at night apart as well (see
		/// FindCarriedFoodWork)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="loot">The loot, in the viking's inventory</param>
		/// <param name="most">The most of it to put in</param>
		/// <param name="stopGap">True for a chest that doesn't keep it, which takes it for now (see StopGapChestFor)</param>
		/// <param name="delivering">True when it's delivered to the chest, which a city chest keeping it only as it's
		/// delivered takes (see CityChests.Kept)</param>
		/// <returns>True when it put any of it in</returns>
		private bool PutLoot(Container chest, ItemDrop.ItemData loot, int most = int.MaxValue, bool stopGap = false, bool delivering = false)
		{
			if (!OpenChest(chest))
			{
				return(false);
			}
			Inventory store = chest.GetInventory();
			CityChests.Kept[] keeps = (delivering ? CityChests.KeepsOf(chest) : null);
			int room = ((keeps != null) ? CityChests.RoomIn(keeps, chest, loot, true) : (stopGap ? StopGapRoom(chest, loot) : ChestRoom(chest, loot, UsableChests())));
			int amount = Mathf.Min(Mathf.Min(loot.m_stack, most), room);
			if (amount <= 0)
			{
				return(false);
			}
			ItemDrop.ItemData item = loot.Clone();
			item.m_customData.Remove(VikingItems.CarryKey);
			item.m_equipped = false;
			item.m_stack = amount;
			if (!store.AddItem(item))
			{
				return(false);
			}
			TestLog.Count(LoggedCraftLeftover(loot) ? "Put back after crafting" : "Put in chests", TestLog.ItemName(item), amount);
			if (stopGap)
			{
				TestLog.Count("Put in a stop-gap chest while the chest keeping it was open, by role and item", CityChests.RoleNameOf(chest) + ": " + TestLog.ItemName(item), amount);
			}
			if (job is LootJob looting && looting.NightFood() && VikingFood.IsFood(item))
			{
				TestLog.Count("Food put away at dusk or night", TestLog.ItemName(item), amount);
			}
			humanoid.GetInventory().RemoveItem(loot, amount);
			NoteHaul();
			chest.m_closeEffects.Create(chest.transform.position, chest.transform.rotation);
			return(true);
		}

		/// <summary>
		/// Puts the loot the viking carries down on the ground in front of it - when there's no chest it can put it in,
		/// or where it drops what no chest takes, marked so no viking stores it again
		/// </summary>
		/// <param name="discard">True to mark it as not to be stored</param>
		/// <param name="why">Why it's put down, for the log, and for the totals of what's dropped outside</param>
		/// <param name="detail">More about why, for the log only</param>
		/// <param name="item">The stack of loot to put down, or null for the first it carries</param>
		private void PutDownLoot(bool discard, string why, string detail = "", ItemDrop.ItemData item = null)
		{
			ItemDrop.ItemData loot = ((item != null) ? item : CarriedLoot());
			if (loot == null || !humanoid.GetInventory().ContainsItem(loot))
			{
				return;
			}
			humanoid.GetInventory().RemoveItem(loot);
			loot.m_customData.Remove(VikingItems.CarryKey);
			NoteHaul();
			if (discard)
			{
				TestLog.Count("Dropped outside, by why", why + " - " + TestLog.ItemName(loot), loot.m_stack);
			}
			else
			{
				TestLog.Count("Put down, with no chest for it", TestLog.ItemName(loot), loot.m_stack);
			}
			Plugin.Log.LogInfo(LogName() + " put down " + ((loot.m_stack > 1) ? loot.m_stack + " " : "") + Localization.instance.Localize(loot.m_shared.m_name) + " " + (village.Contains(transform.position) ? "in" : "outside") + " the village - " + why + detail);
			ItemDrop dropped = ItemDrop.DropItem(loot, loot.m_stack, transform.position + transform.forward * 0.6f + Vector3.up * 0.5f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
			if (discard && dropped != null && dropped.m_nview != null && dropped.m_nview.IsValid())
			{
				dropped.m_nview.GetZDO().Set(DiscardKey, true);
			}
		}

		/// <summary>
		/// Finds where to drop something the vikings don't use that no chest takes (see PickDumpSpot), noting the pick in
		/// the log and the totals, or why there's none (see dumpMissWhy)
		/// </summary>
		/// <param name="item">What it drops</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when there's nowhere for now</returns>
		private bool FindDumpSpot(ItemDrop.ItemData item, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (Pathfinding.instance == null || ZoneSystem.instance == null)
			{
				dumpMissWhy = "the world isn't loaded";
				return(false);
			}
			long start = PerfLog.Start();
			DumpMisses misses = new DumpMisses();
			bool found = PickDumpSpot(misses, out spot, out bool onPile, out float swim);
			PerfLog.End(PerfLog.LifeGroup, "looking for where to drop loot outside", start);
			string kind = (found ? (onPile ? "on the pile" : "at a new spot") + ((swim > 0f) ? ", with a swim" : "") : "none found");
			TestLog.Count("Spots picked to drop loot outside, by kind", kind);
			if (!found)
			{
				dumpMissWhy = misses.Describe();
				TestLog.Count("Looks for a spot to drop loot outside that found none, by the main reason", misses.Main());
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Loot: " + TestLog.Name(humanoid, "F1") + " finds nowhere outside the village to drop " + item.m_stack + " " + TestLog.ItemName(item) + " - spots passed over: " + dumpMissWhy);
				}
			}
			else if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Loot: " + TestLog.Name(humanoid, "F1") + " carries " + item.m_stack + " " + TestLog.ItemName(item) + " out of the village to drop " + kind + ", " + Coords.Of(spot, "F1") + ", " + village.DistanceOutside(spot).ToString("F0") + "m past its edge, " + ((swim > 0f) ? "a swim of " + swim.ToString("F0") + "m on the way" : "no swim on the way"));
			}
			return(found);
		}

		/// <summary>
		/// Picks where to drop something outside the village - beside what its vikings dropped there before while any of it
		/// is still there (see FindDumpPile), so it all lies in one pile, or else at a new spot (see NewDumpSpot), in the
		/// direction the viking is from the village's middle where it can. Either has to be somewhere it can walk to
		/// without swimming, and only with none found, it swims to the pile, or else to the new spot with the shortest
		/// swim. Measures the swim to DumpSearches spots at the most
		/// </summary>
		/// <param name="misses">Given why each spot was passed over</param>
		/// <param name="spot">The spot</param>
		/// <param name="onPile">Whether it's beside a pile</param>
		/// <param name="swim">How far the viking has to be able to swim to get there, in meters</param>
		/// <returns>False when it can't get to any, or the pile it can walk to has an enemy near it</returns>
		private bool PickDumpSpot(DumpMisses misses, out Vector3 spot, out bool onPile, out float swim)
		{
			spot = Vector3.zero;
			onPile = false;
			Vector3 from = transform.position;
			int searches = DumpSearches;
			List<Vector3> looked = new List<Vector3>();
			Vector3? acrossWater = null;
			float pileSwim = 0f;
			while (looked.Count < DumpPiles && FindDumpPile(looked, out Vector3 pile))
			{
				looked.Add(pile);
				if (!NavmeshPoints.FindValidPoint(out Vector3 beside, pile, DumpPileReach, Pathfinding.AgentType.Humanoid, true) || HasToSwim(beside))
				{
					misses.Add(DumpMisses.PileNoGround);
					continue;
				}
				searches--;
				swim = SwimToDump(ref from, beside);
				if (swim < 0f)
				{
					misses.Add(DumpMisses.PileNoWay);
					continue;
				}
				bool enemy = EnemyNear(beside, ForageSafety, out Character near);
				if (enemy)
				{
					misses.Add(DumpMisses.PileEnemy, TestLog.Label(near));
				}
				if (swim == 0f)
				{
					spot = beside;
					onPile = true;
					return(!enemy);
				}
				if (!enemy && (!acrossWater.HasValue || swim < pileSwim))
				{
					acrossWater = beside;
					pileSwim = swim;
				}
			}
			Vector3 away = transform.position - village.Middle;
			away.y = 0f;
			away = ((away.sqrMagnitude > 0.01f) ? away.normalized : Vector3.forward);
			Vector3[] spots = new Vector3[DumpTries];
			System.Func<int, float> measure = (int i) =>
			{
				float meters = SwimToDump(ref from, spots[i]);
				if (meters < 0f)
				{
					misses.Add(DumpMisses.NoWay);
				}
				return(meters);
			};
			int picked = StaminaRules.DriestSpot(DumpTries, (int i) => (NewDumpSpot(away, i, misses, out spots[i]) ? (bool?)(SwimStraight(from, spots[i]) <= 0f) : null), measure, searches, out swim);
			if (acrossWater.HasValue && (picked < 0 || swim > 0f))
			{
				spot = acrossWater.Value;
				onPile = true;
				swim = pileSwim;
				return(true);
			}
			if (picked < 0)
			{
				return(false);
			}
			spot = spots[picked];
			return(true);
		}

		/// <summary>
		/// Finds a new spot to drop something at outside the village, the nearest to its edge in a direction - on ground a
		/// viking can stand on out of deep water, away from enemies and far enough from every player's base that the item
		/// despawns as usual
		/// </summary>
		/// <param name="away">The direction the viking is from the village's middle, level and 1 long</param>
		/// <param name="index">Which of the DumpTries directions to look in - the first is the viking's own, and the later
		/// ones fan out around the village at random</param>
		/// <param name="misses">Given why each spot was passed over</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when there's none within DumpReach of the village's edge</returns>
		private bool NewDumpSpot(Vector3 away, int index, DumpMisses misses, out Vector3 spot)
		{
			Vector3 direction = Quaternion.Euler(0f, Random.Range(-1f, 1f) * 180f * index / DumpTries, 0f) * away;
			float edge = village.EdgeAlong(direction);
			for (float distance = edge + DumpBaseMargin; distance <= edge + DumpReach; distance += 4f)
			{
				Vector3 point = village.Middle + direction * distance;
				if (EffectArea.IsPointInsideArea(point, EffectArea.Type.PlayerBase, DumpBaseMargin) != null)
				{
					misses.Add(DumpMisses.InBase);
					continue;
				}
				if (!NavmeshPoints.FindValidPoint(out spot, point, 2f, Pathfinding.AgentType.Humanoid, true))
				{
					misses.Add(DumpMisses.NoGround);
					continue;
				}
				if (HasToSwim(spot))
				{
					misses.Add(DumpMisses.DeepWater);
					continue;
				}
				if (EffectArea.IsPointInsideArea(spot, EffectArea.Type.PlayerBase, DumpBaseMargin) != null)
				{
					misses.Add(DumpMisses.InBase);
					continue;
				}
				if (EnemyNear(spot, ForageSafety, out Character enemy))
				{
					misses.Add(DumpMisses.Enemy, TestLog.Label(enemy));
					continue;
				}
				return(true);
			}
			spot = Vector3.zero;
			return(false);
		}

		/// <summary>
		/// Measures the swim on the viking's way to a spot to drop something at. A shut door walls off the navmesh, so
		/// with one on its way out, the way is measured from the village's open ground (see Village.RallyPoint), and
		/// straight across when there's no whole path from there either, as from behind a city's shut gates
		/// </summary>
		/// <param name="from">Where the way is measured from, the viking's own spot at first - set to the open ground once
		/// there's a door on its way, for the next spots too</param>
		/// <param name="spot">The spot</param>
		/// <returns>How far the viking has to be able to swim, in meters, or below 0 when it can't get there or the swim is
		/// too far for it (see StaminaRules.SwimTooFar)</returns>
		private float SwimToDump(ref Vector3 from, Vector3 spot)
		{
			bool whole = SwimOnWay(from, spot, out float meters);
			if (!whole && from == transform.position)
			{
				if (!VikingDoors.WayThroughDoor(humanoid, spot))
				{
					return(-1f);
				}
				from = village.RallyPoint();
				whole = SwimOnWay(from, spot, out meters);
			}
			if (!whole)
			{
				meters = SwimStraight(from, spot);
			}
			if (meters > 0f && body != null && body.TiresSwimming() && StaminaRules.SwimTooFar(StaminaRules.SwimCost(meters, body.SwimDrain(), humanoid.m_swimSpeed), body.MaxStamina()))
			{
				return(-1f);
			}
			return(meters);
		}

		/// <summary>
		/// Finds the pile of what the village's vikings dropped outside it because no chest takes it - the
		/// dropped item nearest the village's middle that's still lying outside every player's base, within DumpReach of
		/// the village's edge give or take DumpPileSlack - so every viking of the village drops on the same pile
		/// </summary>
		/// <param name="looked">The piles already looked at, passed over with everything within DumpPileApart of them
		/// </param>
		/// <param name="pile">Where the item lies</param>
		/// <returns>True when there's one</returns>
		private bool FindDumpPile(List<Vector3> looked, out Vector3 pile)
		{
			pile = Vector3.zero;
			float nearest = float.MaxValue;
			bool found = false;
			foreach (ItemDrop drop in LoadedDrops())
			{
				ZNetView view = ((drop != null) ? drop.m_nview : null);
				if (view == null || !view.IsValid() || !view.GetZDO().GetBool(DiscardKey))
				{
					continue;
				}
				Vector3 at = drop.transform.position;
				float distance = Utils.DistanceXZ(at, village.Middle);
				if (distance > nearest || !village.Within(at, DumpReach + DumpPileSlack) || looked.Exists((Vector3 other) => Utils.DistanceXZ(at, other) < DumpPileApart) || EffectArea.IsPointInsideArea(at, EffectArea.Type.PlayerBase, DumpBaseMargin) != null)
				{
					continue;
				}
				nearest = distance;
				pile = at;
				found = true;
			}
			return(found);
		}

		/// <summary>
		/// Checks whether there's still danger where the viking last turned back from carrying an item out of the village
		/// (see LootJob.TurnBackFromDanger and DangerNear), so it doesn't set out only to turn back again - forgetting the
		/// spot once there's none, and noting the monster there as why it can't drop the item (see dumpMissWhy)
		/// </summary>
		/// <returns>True while there is</returns>
		private bool DumpDangerStays()
		{
			if (!dumpDangerAt.HasValue)
			{
				return(false);
			}
			if (!DangerNear(dumpDangerAt.Value, ForageSafety, out Character monster))
			{
				dumpDangerAt = null;
				return(false);
			}
			dumpMissWhy = TestLog.Name(monster) + " is still near where it turned back, " + Coords.Of(dumpDangerAt.Value);
			TestLog.Count("Looks for a spot to drop loot outside that found none, by the main reason", "a monster still near where it turned back");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Loot: " + TestLog.Name(humanoid, "F1") + " doesn't carry loot out of the village - " + dumpMissWhy);
			}
			return(true);
		}

		/// <summary>
		/// Notes the viking finding nowhere outside the village to drop an item no chest takes, or turning back from danger
		/// on its way there, so it holds on to it and tries again in DumpRetryTime seconds - for DumpGiveUpTime seconds in
		/// all
		/// </summary>
		/// <returns>True while it keeps trying, false once it has tried for long enough</returns>
		private bool DumpLater()
		{
			if (dumpNowhereSince < 0f)
			{
				dumpNowhereSince = Time.time;
			}
			if (Time.time - dumpNowhereSince >= DumpGiveUpTime)
			{
				dumpNowhereSince = -1f;
				return(false);
			}
			dumpAgainAt = Time.time + DumpRetryTime;
			return(true);
		}
	}
}
