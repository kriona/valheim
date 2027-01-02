using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a city's crafters want that its quests go for (see PLAINS_CITIES.md's Keeping Warm, Weaver and Brewer) - keeping
	/// warm first, with lox capes for the Adventurers, and after that the rest of what the Weaver, Tavernkeepers and
	/// Brewer keep. Each is worked back through ResourcePlanner, so a quest goes for the first thing it lacks, like lox
	/// pelts for the capes, which the Hunters hunt
	/// </summary>
	internal static class CityNeeds
	{
		/// <summary>
		/// Works out what a city wants to keep warm - a lox cape for every Adventurer, which the Weaver makes, so while
		/// nothing in its chests keeps the cold off its quests go for what the capes lack, like lox pelts from a hunt. A
		/// harbor wants none (see CityCrafts.Target)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="holdings">What it has</param>
		/// <returns>The item and how many it wants in all, or null when it wants nothing</returns>
		internal static KeyValuePair<string, int>? Warmth(Village village, VillageHoldings holdings)
		{
			HashSet<string> here = new HashSet<string>();
			foreach (Character viking in village.Vikings())
			{
				if (viking != null && viking.m_nview != null && viking.m_nview.IsValid())
				{
					here.Add(VikingIdentity.Get(viking.m_nview.GetZDO()));
				}
			}
			int capes = CapesWanted(CityCrafts.Target(CityKind.Of(village), CityCrafts.LoxCape), CapesOut(VillageQuests.ReadAll(village), here));
			return((holdings.Count(CityCrafts.LoxCape) < capes) ? new KeyValuePair<string, int>(CityCrafts.LoxCape, capes) : (KeyValuePair<string, int>?)null);
		}

		/// <summary>
		/// Checks whether a city's vikings can raid frost caves - once its chests hold something that protects from
		/// freezing, or at any time when it keeps no lox capes, as a harbor doesn't, since its vikings never need one
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="keepsWarm">Whether its chests hold something that protects from freezing</param>
		/// <returns>True when they can</returns>
		internal static bool RaidsFrostCaves(CityKind city, bool keepsWarm)
		{
			return(keepsWarm || CityCrafts.Target(city, CityCrafts.LoxCape) == 0);
		}

		/// <summary>
		/// Lists the rest of what a city's crafters keep that it holds fewer of than it keeps, each with how many it wants
		/// in all - the Weaver's and Tavernkeepers' crafts past the lox capes (see CityCrafts), and the bases of the meads its
		/// Brewer makes (see CityBrewing.MadeIn). The spare linen capes are left out, made only from what the city has, so
		/// no quest goes for them
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="holdings">What it has</param>
		/// <returns>Each item and how many it wants in all, in the order they're gone for</returns>
		internal static List<KeyValuePair<string, int>> Crafts(CityKind city, VillageHoldings holdings)
		{
			List<KeyValuePair<string, int>> wanted = new List<KeyValuePair<string, int>>();
			foreach (string item in new[] { CityCrafts.Crown, CityCrafts.Cap, CityCrafts.Horn, CityCrafts.Tankard })
			{
				Want(wanted, item, CityCrafts.Target(city, item), holdings.Count(item));
			}
			foreach (string mead in CityBrewing.MadeIn(city.Base))
			{
				string meadBase = CityBrewing.BaseOf(mead);
				Want(wanted, meadBase, CityBrewing.BasesKept, holdings.Count(meadBase));
			}
			return(wanted);
		}

		/// <summary>
		/// The plants a city's Foragers go on quests for, in the order they're gone for - a harbor's jotun puffs and
		/// magecaps from the Mistlands, an Ashlands city's fiddleheads and smoke puffs from the Ashlands and a Deep North
		/// city's lingonberries, each a trip for one Forager, the Bakery's cloudberries from the Plains, then the Brewery's
		/// raspberries and dandelions from the Meadows. Only a Plains city's chests keep raspberries, so no other goes for them
		/// </summary>
		internal static readonly string[] Foraged = { QuestLoot.JotunPuffs, QuestLoot.Magecap, CityFood.Fiddlehead, CityFood.SmokePuff, CityFood.Lingonberry, CityFood.Cloudberry, "Raspberry", "Dandelion" };

		/// <summary>
		/// How few cloudberries send the Foragers of a city past the Plains there for more, 3 batches of stamina mead - the
		/// only thing it uses them for, so they stay in its biome until then
		/// </summary>
		internal const int CloudberriesLow = 30;

		/// <summary>
		/// Checks whether a kind of city's Foragers go on quests for a plant - for the Mistlands' mushrooms only a
		/// harbor's, for the Ashlands' plants only an Ashlands city's and for lingonberries only a Deep North city's, though
		/// every city's chests have a place for them
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="plant">The plant's prefab name, one of Foraged</param>
		/// <returns>True when they do</returns>
		internal static bool Forages(CityKind city, string plant)
		{
			return(!QuestLoot.OnlyByName(plant) || QuestLoot.PickedByName(city.Biome, plant));
		}

		/// <summary>
		/// Works out the least room for a plant that's worth a forage - what one forager brings home at the least from the
		/// fewest plants a forage picks, or for those picked only by name (see QuestLoot.OnlyByName), from a full day's, so
		/// they aren't gone for a few at a time
		/// </summary>
		/// <param name="plant">The plant's prefab name</param>
		/// <returns>How many</returns>
		internal static int LeastHaul(string plant)
		{
			int picks = (QuestLoot.OnlyByName(plant) ? QuestRules.ForagePicksMost : QuestRules.ForagePicksLeast);
			return(picks * QuestLoot.FruitPerPick(plant)[0]);
		}

		/// <summary>
		/// Lists the plants a city's Foragers go on quests for that the chests keeping them have room for, past what the
		/// city already has of them lying about or carried and what its quests are bringing home, each with how many more
		/// they take - only when that's worth a forage (see LeastHaul and ForageRoom), and past the Plains,
		/// cloudberries only once it's low on them (see CloudberriesLow). The cloudberries the Baker has delivered are left
		/// out of both, since the Foragers bring theirs to the Bakery (see KeptLimit). A city's Foragers pick nothing wild
		/// at home (see CityChores.PicksWild), so past the beehives and a harbor's sap these quests are all their work
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>Each plant and how many more its chests take, in the order they're gone for</returns>
		internal static List<KeyValuePair<string, int>> Forage(CityLedger ledger)
		{
			List<KeyValuePair<string, int>> wanted = new List<KeyValuePair<string, int>>();
			if (ledger == null)
			{
				return(wanted);
			}
			foreach (string item in Foraged)
			{
				int held = ledger.Usable(item) + CityLedger.Get(ledger.OnTheWay, item);
				if (item == CityFood.Cloudberry && held >= CloudberriesLow && !CityFood.OnPlainsDiet(ledger.Diet))
				{
					continue;
				}
				int room = ForageRoom(CityLedger.Get(ledger.Kept, item), held, LeastHaul(item));
				if (room > 0)
				{
					wanted.Add(new KeyValuePair<string, int>(item, room));
				}
			}
			return(wanted);
		}

		/// <summary>
		/// Counts the sap a city has or will soon - in its chests, carried, lying about and on its quests' way home
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger)</param>
		/// <returns>How much</returns>
		private static int SapHeld(CityLedger ledger)
		{
			return(ledger.Usable(SapExtractors.Sap) + CityLedger.Get(ledger.OnTheWay, SapExtractors.Sap));
		}

		/// <summary>
		/// Checks whether a city collects sap - all but one in the Ashlands, which buys it from traders (see
		/// AshlandsSupplies), and one in the Deep North, whose food takes none
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>True when it does</returns>
		private static bool CollectsSap(CityLedger ledger)
		{
			CityKind city = ((ledger != null) ? CityFood.CityOf(ledger.Diet) : null);
			return(city != null && city != CityKind.Ashlands && city != CityKind.DeepNorth);
		}

		/// <summary>
		/// Checks whether a harbor has less sap than it keeps (see SapExtractors.Kept), so collecting more comes ahead of
		/// its other foraging
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>True when it has</returns>
		internal static bool SapLow(CityLedger ledger)
		{
			return(CollectsSap(ledger) && SapHeld(ledger) < SapExtractors.Kept);
		}

		/// <summary>
		/// Checks whether a harbor's Foragers collect sap past what it keeps - with nothing else for them to forage, and
		/// room for a whole trip's sap in the chests that keep it
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>True when they do</returns>
		internal static bool SapSpare(CityLedger ledger)
		{
			return(CollectsSap(ledger) && Forage(ledger).Count == 0 && ForageRoom(CityLedger.Get(ledger.Kept, SapExtractors.Sap), SapHeld(ledger), SapExtractors.TripHaul) > 0);
		}

		/// <summary>
		/// Works out how much lox meat a city's Hunters go on a hunt for, or in a harbor how much seeker and hare meat
		/// together - how much less its chests hold than those for it keep (see CityFood.LoxMeatShort), less what its
		/// quests are bringing home
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>How much, or 0 when it needs none</returns>
		internal static int Hunt(CityLedger ledger)
		{
			return((ledger != null) ? System.Math.Max(0, ledger.LoxMeatShort - HuntedOnTheWay(ledger)) : 0);
		}

		/// <summary>
		/// Counts the meat of a city's hunts for no meat by name that its quests are bringing home (see CityFood.Hunted)
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <returns>How much</returns>
		private static int HuntedOnTheWay(CityLedger ledger)
		{
			int coming = 0;
			foreach (KeyValuePair<string, string> meat in CityFood.Hunted(CityFood.CityOf(ledger.Diet)))
			{
				coming += CityLedger.Get(ledger.OnTheWay, meat.Key);
			}
			return(coming);
		}

		/// <summary>
		/// Works out how much a city is short of each meat its hunts for no meat by name bring home (see CityFood.Hunted),
		/// what its quests are bringing home included
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>How much of each it's short of, by prefab name, none when it's short of none</returns>
		internal static Dictionary<string, int> HuntedShort(CityLedger ledger)
		{
			Dictionary<string, int> lacking = new Dictionary<string, int>();
			if (ledger == null)
			{
				return(lacking);
			}
			foreach (KeyValuePair<string, string> meat in CityFood.Hunted(CityFood.CityOf(ledger.Diet)))
			{
				int missing = CityLedger.Get(ledger.Kept, meat.Key) - ledger.Usable(meat.Key) - CityLedger.Get(ledger.OnTheWay, meat.Key);
				if (missing > 0)
				{
					lacking[meat.Key] = missing;
				}
			}
			return(lacking);
		}

		/// <summary>
		/// Works out how much deer meat a city's Hunters go on a hunt for - how much less it has than they keep it stocked
		/// with (see CityFood.DeerMeatWanted), what its quests are bringing home included (see DeerMeatHeld)
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>How much, or 0 when it needs none</returns>
		internal static int HuntDeer(CityLedger ledger)
		{
			return((ledger != null) ? System.Math.Max(0, CityLedger.Get(ledger.Kept, CityFood.DeerMeat) - DeerMeatHeld(ledger)) : 0);
		}

		/// <summary>
		/// Counts the deer meat that goes toward what a city's Hunters keep it stocked with - the raw meat it has or will
		/// soon, and on the feast diet the cooked meat of its stockpile too
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <returns>How much</returns>
		private static int DeerMeatHeld(CityLedger ledger)
		{
			int raw = ledger.Usable(CityFood.DeerMeat) + CityLedger.Get(ledger.OnTheWay, CityFood.DeerMeat);
			return(raw + (CityFood.OnFeasts(ledger.Diet) ? ledger.Usable(CityFood.CookedDeerMeat) : 0));
		}

		/// <summary>
		/// Works out how much meat a city's Hunters go on hunts for in all, lox and deer (see Hunt and HuntDeer)
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>How much, or 0 when it needs no hunt</returns>
		internal static int HuntMeat(CityLedger ledger)
		{
			return(Hunt(ledger) + HuntDeer(ledger));
		}

		/// <summary>
		/// Works out the share of the lox meat a city wants that it has, or in a harbor of the seeker and hare meat
		/// together, what its quests are bringing home included
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>The share, from 0 to 1, and 1 with no ledger</returns>
		internal static float LoxMeatShare(CityLedger ledger)
		{
			if (ledger == null)
			{
				return(1f);
			}
			int held = HuntedOnTheWay(ledger);
			foreach (KeyValuePair<string, string> meat in CityFood.Hunted(CityFood.CityOf(ledger.Diet)))
			{
				held += ledger.Usable(meat.Key);
			}
			return(ShareHeld(held, Hunt(ledger)));
		}

		/// <summary>
		/// Works out the share of the deer meat a city wants that it has, what its quests are bringing home included
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>The share, from 0 to 1, and 1 with no ledger</returns>
		internal static float DeerMeatShare(CityLedger ledger)
		{
			return((ledger != null) ? ShareHeld(DeerMeatHeld(ledger), HuntDeer(ledger)) : 1f);
		}

		/// <summary>
		/// The wood a city's Woodcutters go on quests for until every chest keeping it is full (see WantsWood)
		/// </summary>
		internal const string Wood = "Wood";

		/// <summary>
		/// How much room for wood sends the Woodcutters on a quest for it - about what one of them brings home with a new
		/// black metal axe and the village's cart
		/// </summary>
		internal const int WoodTrip = 300;

		/// <summary>
		/// Checks whether a city's Woodcutters go on a quest for wood - while the chests keeping it, the Storage Hall's
		/// and the shops', have room for a trip's worth past what the city has and what its quests are bringing home. While
		/// the city's food is low they go only once wood is low too (see WoodLow)
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>True when they do</returns>
		internal static bool WantsWood(CityLedger ledger)
		{
			return(ledger != null && CityLedger.Get(ledger.Kept, Wood) - WoodHeld(ledger) >= WoodTrip && (!FoodFirst(ledger) || WoodLow(ledger)));
		}

		/// <summary>
		/// Checks whether a city is running low on wood, so its quest for more goes ahead of its goal, by what its chests
		/// keep, what its quests are bringing home included (see WoodRules.Low)
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>True when it is</returns>
		internal static bool WoodLow(CityLedger ledger)
		{
			return(ledger != null && WoodRules.Low(WoodHeld(ledger), CityLedger.Get(ledger.Kept, Wood)));
		}

		/// <summary>
		/// Counts the wood a city has or will soon - in its chests, carried, lying about and on its quests' way home
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger)</param>
		/// <returns>How much</returns>
		private static int WoodHeld(CityLedger ledger)
		{
			return(ledger.Usable(Wood) + CityLedger.Get(ledger.OnTheWay, Wood));
		}

		/// <summary>
		/// The onions the city's fields grow and its Chef cooks with
		/// </summary>
		private const string Onion = "Onion";

		/// <summary>
		/// Checks whether a city is shorter of onions or barley than of lox or deer meat, so an Adventurer putting food
		/// first tries Farmer ahead of Hunter - each going by the share of what the city wants of it that it has, what its
		/// quests are bringing home included (see ShareHeld). It wants the Cookhouse's chests of lox meat and onions full,
		/// the onions the farm can spare counting toward theirs, the deer meat its Hunters keep it stocked with (see
		/// CityFood.DeerMeatWanted), and barley enough to replant its fields with
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>True when it is, false when it's as short of either meat</returns>
		internal static bool FarmFirst(CityLedger ledger)
		{
			if (ledger == null)
			{
				return(false);
			}
			int onions = ledger.Usable(Onion) + CityLedger.Get(ledger.OnTheWay, Onion);
			int onionsShort = CityLedger.Get(ledger.FetchRoom, Onion) - CityLedger.Get(ledger.FarmSpare, Onion) - CityLedger.Get(ledger.OnTheWay, Onion);
			int barley = ledger.Usable(FoodTrade.Barley) + CityLedger.Get(ledger.OnTheWay, FoodTrade.Barley);
			int barleyShort = CityLedger.Get(ledger.HeldBack, FoodTrade.Barley) - barley;
			return(System.Math.Min(ShareHeld(onions, onionsShort), ShareHeld(barley, barleyShort)) < System.Math.Min(LoxMeatShare(ledger), DeerMeatShare(ledger)));
		}

		/// <summary>
		/// Works out the share of what a city wants of an item that it has
		/// </summary>
		/// <param name="held">How many it has</param>
		/// <param name="lacking">How many more it wants, 0 or less when it has enough</param>
		/// <returns>The share, from 0 to 1</returns>
		internal static float ShareHeld(int held, int lacking)
		{
			return((lacking <= 0) ? 1f : held / (float)(held + lacking));
		}

		/// <summary>
		/// Checks whether a city's food needs come first - while its food is low, its hunts and forages go ahead of a
		/// celebration's fireworks and its warmth, and Hunter and Forager ahead of the other professions a viking takes
		/// up for the day
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <returns>True when they do</returns>
		internal static bool FoodFirst(CityLedger ledger)
		{
			return(ledger != null && ledger.FoodCounted && ledger.Food != CityFood.Level.Enough);
		}

		/// <summary>
		/// Checks whether a city has work for a profession a viking might take up for the day beyond its work orders -
		/// while its food comes first (see FoodFirst), a hunt for Hunters and a forage for Foragers
		/// </summary>
		/// <param name="ledger">The city's ledger (see CityLedger), or null</param>
		/// <param name="profession">The profession</param>
		/// <returns>True when it has</returns>
		internal static bool QuestWork(CityLedger ledger, CityProfessions.Profession profession)
		{
			if (!FoodFirst(ledger))
			{
				return(false);
			}
			if (profession == CityProfessions.Profession.Hunter)
			{
				return(HuntMeat(ledger) > 0);
			}
			return(profession == CityProfessions.Profession.Forager && Forage(ledger).Count > 0);
		}

		/// <summary>
		/// Works out how many more of a plant a city's Foragers go for - what the chests keep of it less what the city has
		/// of it, or none when that's less than one forager's least haul, which isn't worth the trip
		/// </summary>
		/// <param name="kept">The most the chests keep of it (see KeptLimit)</param>
		/// <param name="held">How many the city has of it, in its chests, carried and lying in it</param>
		/// <param name="leastHaul">How many one forager brings home at the least</param>
		/// <returns>How many, or 0</returns>
		internal static int ForageRoom(int kept, int held, int leastHaul)
		{
			int room = kept - held;
			return((room >= System.Math.Max(1, leastHaul)) ? room : 0);
		}

		/// <summary>
		/// Works out the most of an item the chests that keep it by name keep in all (see CityChests.Limit) - leaving out
		/// a chest that keeps it only as overflow or on its way, and the chests food is delivered to, which keep only what
		/// they're delivered
		/// </summary>
		/// <param name="chests">The city's chests</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many, or 0 when the game has no such item or no chest keeps it</returns>
		internal static int KeptLimit(List<Container> chests, string item)
		{
			UnityEngine.GameObject prefab = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(item) : null);
			ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return(0);
			}
			CityChests.Facts facts = CityChests.FactsOf(drop.m_itemData);
			facts.Prefab = item;
			int limit = 0;
			foreach (Container chest in chests)
			{
				CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
				CityChests.Kept kept = ((keeps != null) ? CityChests.KeptBy(keeps, facts) : null);
				if (kept == null || kept.Item != item || kept.Overflow || kept.Passing || CityDeliveries.IsDestination(CityChests.RoleNameOf(chest)))
				{
					continue;
				}
				Inventory store = chest.GetInventory();
				limit += CityChests.Limit(keeps, kept, store.m_width * store.m_height, facts.MaxStack);
			}
			return(limit);
		}

		/// <summary>
		/// Adds an item to a list of what's wanted when fewer are held than are kept
		/// </summary>
		/// <param name="wanted">The list, added to</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="kept">How many are kept</param>
		/// <param name="held">How many are held</param>
		internal static void Want(List<KeyValuePair<string, int>> wanted, string item, int kept, int held)
		{
			if (held < kept)
			{
				wanted.Add(new KeyValuePair<string, int>(item, kept));
			}
		}

		/// <summary>
		/// Counts the lox capes out on quests - one for each Viking on a quest to a freezing biome who has left the city,
		/// having swapped their linen cape for one first (see CityWarmth.FreezingQuest), even while the others on it are
		/// still setting out. The cape of one at home is among what the city holds (see VillageLife.HoldingsOf), so it
		/// isn't counted here
		/// </summary>
		/// <param name="records">The city's quests</param>
		/// <param name="here">The GUIDs of the Vikings at home</param>
		/// <returns>How many</returns>
		internal static int CapesOut(List<QuestRecord> records, HashSet<string> here)
		{
			HashSet<string> wearers = new HashSet<string>();
			foreach (QuestRecord record in records)
			{
				if ((record.Phase == QuestPhase.Leaving || record.Phase == QuestPhase.Away) && CityWarmth.FreezingQuest(record.QuestBiome))
				{
					wearers.UnionWith(record.Members);
				}
			}
			wearers.ExceptWith(here);
			return(wearers.Count);
		}

		/// <summary>
		/// Works out how many lox capes a city wants at home - what it keeps less those out on quests
		/// </summary>
		/// <param name="kept">How many it keeps</param>
		/// <param name="away">How many are out on quests</param>
		/// <returns>How many</returns>
		internal static int CapesWanted(int kept, int away)
		{
			return(System.Math.Max(0, kept - away));
		}
	}
}
