using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a new city's chests start with, by building - each building's chests taken in the order they stand in its
	/// design, from the bottom up and then along its x and z, and given the roles CITIES.md lists for that building's
	/// chests in that order. A building with more chests than roles leaves the rest empty
	/// </summary>
	/// <remarks>
	/// Only reinforced chests (24 slots) and the Farmhouse's wood chests (10 slots) take a role - the houses' private
	/// chests and the barrels stay as they're built. The Jarl's wardrobe holds the Midsummer Crowns and the Horn of
	/// Celebration
	/// </remarks>
	internal static class CityStock
	{
		/// <summary>
		/// The chests that take a role
		/// </summary>
		internal static readonly string[] ChestPrefabs = { "piece_chest", "piece_chest_wood", "piece_chest_warderobe" };

		/// <summary>
		/// What a chest starts with - so many of an item, or so many full stacks of it
		/// </summary>
		internal class Entry
		{
			public string Item;
			public int Count;
			public bool Stacks;
		}

		/// <summary>
		/// One chest's starting items, empty for a chest that starts empty, and what it's for, for the debug hover
		/// </summary>
		internal class Chest
		{
			public List<Entry> Entries = new List<Entry>();
			public string Label = "";
			public bool Treasury;

			/// <summary>
			/// What it keeps, by its name in CityChests.Roles, or null for a building with no roles
			/// </summary>
			public string Role;
		}

		/// <summary>
		/// The building whose chests hold the city's treasury, and which of its chests, by their place in its roles - the
		/// Shop's 2 chests of coins
		/// </summary>
		internal const string TreasuryBuilding = "Shop";
		internal static readonly int[] TreasuryChests = { 2, 3 };

		/// <summary>
		/// On a city's chest, what it's for (see Chest.Label), shown on its hover in debug mode
		/// </summary>
		public static readonly int RoleKey = "kriona.VikingVillages.cityChestRole".GetStableHashCode();

		/// <summary>
		/// Describes what a chest is for by its building and what it starts with
		/// </summary>
		/// <param name="building">The building's design name</param>
		/// <param name="index">The chest's place among the building's</param>
		/// <param name="entries">What it starts with</param>
		/// <returns>The description</returns>
		internal static string LabelFor(string building, int index, Entry[] entries)
		{
			List<string> items = new List<string>();
			foreach (Entry entry in entries)
			{
				items.Add(entry.Item + " " + entry.Count + (entry.Stacks ? " stacks" : ""));
			}
			return(building + " chest " + (index + 1) + ": " + ((items.Count > 0) ? string.Join(", ", items) : "starts empty"));
		}

		/// <summary>
		/// Makes an entry of full stacks
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <param name="stacks">How many stacks</param>
		/// <returns>The entry</returns>
		private static Entry S(string item, int stacks)
		{
			return(new Entry { Item = item, Count = stacks, Stacks = true });
		}

		/// <summary>
		/// Makes an entry of a count
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>The entry</returns>
		private static Entry N(string item, int count)
		{
			return(new Entry { Item = item, Count = count, Stacks = false });
		}

		/// <summary>
		/// The misc chest of a building with a house - 2 Celebratory Caps and 2 Tankards, with room for delivered food
		/// </summary>
		/// <returns>The chest's entries</returns>
		private static Entry[] Misc()
		{
			return(new[] { N(CapPrefab, 2), N(TankardPrefab, 2) });
		}

		/// <summary>
		/// Each building's chests' starting items in order, by its design's file name
		/// </summary>
		internal static readonly Dictionary<string, Entry[][]> Buildings = new Dictionary<string, Entry[][]>(System.StringComparer.OrdinalIgnoreCase)
		{
			{
				"Bakery", new[]
				{
					new[] { S("Cloudberry", 2) },
					new[] { S("BarleyFlour", 2) },
					new[] { S("LoxPie", 2) },
					new[] { S("Bread", 2) },
					new[] { N("Wood", 50) },
					Misc()
				}
			},
			{
				"Cookhouse", new[]
				{
					new[] { S("Onion", 2) },
					new[] { S("OnionSoup", 2) },
					new[] { S("LoxMeat", 2) },
					new[] { S("CookedLoxMeat", 2) },
					new[] { N("Wood", 50) },
					Misc()
				}
			},
			{
				"Farmhouse", new[]
				{
					new[] { S("Onion", 1) },
					new[] { S("Onion", 1) },
					new[] { S("OnionSeeds", 1) },
					new[] { S("OnionSeeds", 1) },
					new[] { S("Barley", 1) },
					new[] { S("Barley", 1) },
					new[] { S("Flax", 1) },
					new Entry[0],
					new[] { N("KnifeButcher", 1), N("Cultivator", 1), N("Scythe", 1) }
				}
			},
			{
				"Storage_Hall", new[]
				{
					new[] { S("Wood", 4) },
					new[] { S("Stone", 4) },
					new[] { S("Feathers", 2) },
					new[] { S("Resin", 2) },
					new[] { S("FineWood", 2) },
					new[] { S("RoundLog", 2) }
				}
			},
			{
				"Jarl", new[]
				{
					new[] { N("HelmetMidsummerCrown", 2), N("TankardAnniversary", 1) }
				}
			},
			{
				"Brewery", new[]
				{
					new[] { S("Honey", 1), S("Raspberry", 1) },
					new[] { S("Bloodbag", 1), S("Dandelion", 1), S("MushroomYellow", 1) },
					new Entry[0],
					new[] { S("MeadStaminaMedium", 1), S("MeadHealthMedium", 1) },
					new[] { N("Wood", 50) },
					Misc()
				}
			},
			{
				CityHomes.SmithName, new[]
				{
					new Entry[0],
					new[] { S("Copper", 1), S("Tin", 1), S("Bronze", 1), S("Iron", 1), S("Silver", 1), S("BlackMetal", 1) },
					new[] { S("Coal", 5), S("Needle", 2) },
					new[] { N("Wood", 100) },
					new Entry[0],
					new[] { N("Hammer", 2), N("Hoe", 2), N("AxeBlackMetal", 2), N("PickaxeIron", 4), N(CapPrefab, 2), N(TankardPrefab, 2) }
				}
			},
			{
				"Shop", new[]
				{
					new Entry[0],
					new Entry[0],
					new[] { S("Coins", 1) },
					new Entry[0],
					Misc(),
					new Entry[0]
				}
			},
			{
				CityHomes.WeaverName, new[]
				{
					new[] { S("LinenThread", 1) },
					new Entry[0],
					new[] { N(CapPrefab, SharedSleepers / 2) },
					new[] { N(CapPrefab, SharedSleepers - SharedSleepers / 2) },
					new Entry[0],
					Misc()
				}
			},
			{
				CityDesigns.BarracksName, new[]
				{
					new Entry[0],
					new[] { S("ArrowNeedle", 2) },
					new[] { S("ArrowFlint", 2) },
					new[] { S("Bread", 1), S("CookedLoxMeat", 1), S("MeadStaminaMedium", 1), S("MeadHealthMedium", 1) }
				}
			},
			{
				CityDesigns.TavernName, new[]
				{
					new[] { S("Bread", 1), S("OnionSoup", 1) },
					new[] { N(TankardPrefab, SharedSleepers / CityDesigns.Taverns) },
					new Entry[0],
					new Entry[0]
				}
			}
		};

		/// <summary>
		/// The Celebratory Cap and Tankard, which the Weaver Shop and the taverns keep one of for each viking who lives
		/// in the barracks and taverns
		/// </summary>
		private const string CapPrefab = "HelmetCelebration";
		private const string TankardPrefab = "Tankard";

		/// <summary>
		/// How many of a new city's vikings live in the barracks and taverns - everyone but the Jarl, the six
		/// shopkeepers and their spouses
		/// </summary>
		internal const int SharedSleepers = CityBuilder.Population - 14;

		/// <summary>
		/// Checks whether a design's piece is a chest that takes a role
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool IsChest(VillageBlueprints.Part part)
		{
			return(System.Array.IndexOf(ChestPrefabs, part.Prefab) >= 0);
		}

		/// <summary>
		/// Works out what each of a design's chests starts with, in the order they stand - from the bottom up, then along
		/// x and z
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>Each chest of a building with roles, by its piece - those past its roles starting empty</returns>
		internal static Dictionary<VillageBlueprints.Part, Chest> ChestsOf(VillageBlueprints.Design design)
		{
			Dictionary<VillageBlueprints.Part, Chest> chests = new Dictionary<VillageBlueprints.Part, Chest>();
			string name = ((design.File != null) ? System.IO.Path.GetFileNameWithoutExtension(design.File) : design.Name);
			Entry[][] roles = null;
			string kind = "";
			foreach (KeyValuePair<string, Entry[][]> building in Buildings)
			{
				if (name != null && CityDesigns.Is(name, building.Key))
				{
					roles = building.Value;
					kind = building.Key;
					break;
				}
			}
			if (roles == null)
			{
				return(chests);
			}
			List<VillageBlueprints.Part> parts = design.Parts.FindAll(IsChest);
			parts.Sort(Compare);
			for (int i = 0; i < parts.Count; i++)
			{
				Entry[] role = ((i < roles.Length) ? roles[i] : new Entry[0]);
				bool treasury = (kind == TreasuryBuilding && System.Array.IndexOf(TreasuryChests, i) >= 0);
				string keeps = ((CityChests.RoleFrom(CityChests.RoleName(kind, i)) != null) ? CityChests.RoleName(kind, i) : null);
				chests[parts[i]] = new Chest { Entries = new List<Entry>(role), Label = LabelFor(kind, i, role) + (treasury ? " (treasury)" : ""), Treasury = treasury, Role = keeps };
			}
			return(chests);
		}

		/// <summary>
		/// Orders two chests from the bottom up, then along x and z, taking those within a few centimeters as level
		/// </summary>
		/// <param name="a">One chest</param>
		/// <param name="b">The other</param>
		/// <returns>Less than zero when a comes first</returns>
		internal static int Compare(VillageBlueprints.Part a, VillageBlueprints.Part b)
		{
			const float Level = 0.1f;
			if (Mathf.Abs(a.Position.y - b.Position.y) > Level)
			{
				return(a.Position.y.CompareTo(b.Position.y));
			}
			if (Mathf.Abs(a.Position.x - b.Position.x) > Level)
			{
				return(a.Position.x.CompareTo(b.Position.x));
			}
			return(a.Position.z.CompareTo(b.Position.z));
		}

		/// <summary>
		/// Puts a chest's starting items in it as it's built - full stacks at the item's own stack size
		/// </summary>
		/// <param name="container">The chest, just built and owned by this client</param>
		/// <param name="chest">What it starts with</param>
		internal static void Fill(Container container, Chest chest)
		{
			Inventory inventory = container.GetInventory();
			if (inventory == null || ObjectDB.instance == null)
			{
				return;
			}
			foreach (Entry entry in chest.Entries)
			{
				GameObject prefab = ObjectDB.instance.GetItemPrefab(entry.Item);
				ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
				if (drop == null)
				{
					Plugin.Log.LogWarning("City: no item " + entry.Item + " to stock a chest with");
					continue;
				}
				int stackSize = Mathf.Max(1, drop.m_itemData.m_shared.m_maxStackSize);
				int left = (entry.Stacks ? entry.Count * stackSize : entry.Count);
				while (left > 0)
				{
					int stack = Mathf.Min(left, stackSize);
					if (inventory.AddItem(entry.Item, stack, 1, 0, 0L, "", false) == null)
					{
						break;
					}
					left -= stack;
				}
			}
		}
	}
}
