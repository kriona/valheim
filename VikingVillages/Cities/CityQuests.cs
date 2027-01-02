using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Who goes on each of a city's quests, by profession (see CITIES.md's Quests) - the Hunters hunt, the Woodcutters
	/// chop trees, the Foragers forage and find bees, and collect a harbor's sap with the Adventurers filling in for
	/// those who are busy, the Merchant trades with an Adventurer along, their spouse first
	/// when they're one, the Adventurers, Hunters, Woodcutters, Foragers and the Jarl buy their own pockets, as do the
	/// Watch and the Farm Guards, one at a time and on no other quest (see CityGuardRelief), and the Adventurers go on the
	/// rest, every one of them on a quest that takes extra Vikings. A Viking who took up another profession for the day
	/// goes on its quests too, and while food is very low the Adventurers hunt with the Hunters
	/// </summary>
	internal static class CityQuests
	{
		private static readonly CityProfessions.Profession[] Hunters = { CityProfessions.Profession.Hunter };
		private static readonly CityProfessions.Profession[] Woodcutters = { CityProfessions.Profession.Woodcutter };
		private static readonly CityProfessions.Profession[] Foragers = { CityProfessions.Profession.Forager };
		private static readonly CityProfessions.Profession[] SapCollectors = { CityProfessions.Profession.Forager, CityProfessions.Profession.Adventurer };
		private static readonly CityProfessions.Profession[] Traders = { CityProfessions.Profession.Merchant, CityProfessions.Profession.Adventurer };
		private static readonly CityProfessions.Profession[] WiderPockets = { CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, CityProfessions.Profession.Woodcutter, CityProfessions.Profession.Forager, CityProfessions.Profession.Jarl, CityProfessions.Profession.Watch, CityProfessions.Profession.FarmGuard };
		private static readonly CityProfessions.Profession[] DeeperPockets = { CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, CityProfessions.Profession.Woodcutter, CityProfessions.Profession.Forager, CityProfessions.Profession.Watch, CityProfessions.Profession.FarmGuard };
		private static readonly CityProfessions.Profession[] Adventurers = { CityProfessions.Profession.Adventurer };

		/// <summary>
		/// Gets the professions that go on a city's quest
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>The professions</returns>
		private static CityProfessions.Profession[] Goers(QuestKind kind)
		{
			switch (kind)
			{
				case QuestKind.Hunt:
					return(Hunters);
				case QuestKind.ChopTrees:
					return(Woodcutters);
				case QuestKind.Forage:
				case QuestKind.FindBees:
					return(Foragers);
				case QuestKind.CollectSap:
					return(SapCollectors);
				case QuestKind.SellTreasure:
				case QuestKind.BuyCirclet:
				case QuestKind.BuyBelt:
				case QuestKind.BuyBarrelHoops:
				case QuestKind.BuyYmirFlesh:
				case QuestKind.BuyFireworks:
				case QuestKind.TradeFood:
				case QuestKind.BuyBarley:
				case QuestKind.BuySpice:
				case QuestKind.BuyMistlandsSpice:
				case QuestKind.BuyAshlandsSpice:
				case QuestKind.BuyDeepNorthSpice:
				case QuestKind.BuyBait:
				case QuestKind.BuySupplies:
				case QuestKind.SellExcess:
					return(Traders);
				case QuestKind.BuyWiderPockets:
					return(WiderPockets);
				case QuestKind.BuyDeeperPockets:
					return(DeeperPockets);
				default:
					return(Adventurers);
			}
		}

		/// <summary>
		/// Checks whether a city's quest waits while its food is low (see CityFood), keeping the coins it would spend for
		/// food - buying pockets, circlets, belts, barrel hoops or Ymir flesh from Haldor. The trips for a celebration's
		/// fireworks and for the feasts' spice still go
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it waits</returns>
		internal static bool WaitsForFood(QuestKind kind)
		{
			switch (kind)
			{
				case QuestKind.BuyWiderPockets:
				case QuestKind.BuyDeeperPockets:
				case QuestKind.BuyCirclet:
				case QuestKind.BuyBelt:
				case QuestKind.BuyBarrelHoops:
				case QuestKind.BuyYmirFlesh:
					return(true);
				default:
					return(false);
			}
		}

		/// <summary>
		/// Checks whether a Viking of a profession goes on a city's quest
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="profession">The Viking's profession</param>
		/// <returns>True when they do</returns>
		internal static bool Goes(QuestKind kind, CityProfessions.Profession profession)
		{
			return(System.Array.IndexOf(Goers(kind), profession) >= 0);
		}

		/// <summary>
		/// Checks whether a Viking goes on a city's quest - one of their own profession's, or of the one they took up for
		/// the day (see CityDayWork)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="own">Their own profession</param>
		/// <param name="day">The profession they took up for the day, or None</param>
		/// <returns>True when they do</returns>
		internal static bool Goes(QuestKind kind, CityProfessions.Profession own, CityProfessions.Profession day)
		{
			return(Goes(kind, own) || (day != CityProfessions.Profession.None && Goes(kind, day)));
		}

		/// <summary>
		/// Checks whether a Viking goes on a city's quest (see Goes) - while its food is very low, one who took up Hunter
		/// or Farmer for the day goes only on that profession's quests, so the food work keeps them - and one who took up
		/// Hunter also on their own profession's trips for barley, meals and spice, which are food work too. A quest for
		/// the coins the city keeps for spice takes those of its own professions whatever they took up
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="own">Their own profession</param>
		/// <param name="day">The profession they took up for the day, or None</param>
		/// <param name="veryLow">True when the city's food is very low</param>
		/// <param name="spiceCoins">True when the quest is for the coins the city keeps for spice (see
		/// CitySpice.NeedsCoins)</param>
		/// <returns>True when they do</returns>
		internal static bool Goes(QuestKind kind, CityProfessions.Profession own, CityProfessions.Profession day, bool veryLow, bool spiceCoins = false)
		{
			if (veryLow && !spiceCoins && (day == CityProfessions.Profession.Hunter || day == CityProfessions.Profession.Farmer))
			{
				return(Goes(kind, day) || (day == CityProfessions.Profession.Hunter && (ResourceBook.BuysAtVillage(kind) || CitySpice.IsTrip(kind)) && Goes(kind, own)));
			}
			return(Goes(kind, own, day));
		}

		/// <summary>
		/// Checks whether a Viking whose profession goes on a city's quest goes on it to a biome - to the Meadows, the
		/// Viking Forager of a harbor or an Ashlands city forages and finds bees alone, leaving its Dvergr Foragers and
		/// those who took up Forager for the day to the harder biomes
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf)</param>
		/// <param name="kind">The quest</param>
		/// <param name="biome">The biome it works in, by VikingGear's order</param>
		/// <param name="works">The profession the Viking works at - the one they stand in for, or else their own</param>
		/// <param name="dvergr">Whether they're a Dvergr</param>
		/// <returns>True when they do</returns>
		internal static bool GoesTo(CityKind city, QuestKind kind, int biome, CityProfessions.Profession works, bool dvergr)
		{
			if (!city.HasDvergr || biome != ResourceBook.Meadows || (kind != QuestKind.Forage && kind != QuestKind.FindBees))
			{
				return(true);
			}
			return(works == CityProfessions.Profession.Forager && !dvergr);
		}

		/// <summary>
		/// Checks whether a city's quest goes with a Viking's professions at all, for the log's count of those who can't go
		/// now (see QuestTally) - with their own even while they stand in for another, the one they stand in for, or the
		/// one they took up for the day. Everyone who goes on it (see Goes) is among them
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="own">Their own profession</param>
		/// <param name="works">The profession they work at - the one they stand in for, or else their own</param>
		/// <param name="day">The profession they took up for the day, or None</param>
		/// <returns>True when it does</returns>
		internal static bool MeantFor(QuestKind kind, CityProfessions.Profession own, CityProfessions.Profession works, CityProfessions.Profession day)
		{
			return(Goes(kind, own) || Goes(kind, works, day));
		}

		/// <summary>
		/// Says why a Viking whose professions a city's quest goes with (see MeantFor) isn't one who goes on it now (see
		/// Goes), for the log - standing in for a profession that doesn't, or doing food work they took up for the day
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="works">The profession they work at - the one they stand in for, or else their own</param>
		/// <param name="day">The profession they took up for the day, or None</param>
		/// <returns>Why, to follow how many, like "standing in as Farmer"</returns>
		internal static string WhyNot(QuestKind kind, CityProfessions.Profession works, CityProfessions.Profession day)
		{
			return(Goes(kind, works) ? "on food work as " + CityProfessions.Name(day) : "standing in as " + CityProfessions.Name(works));
		}

		/// <summary>
		/// Checks whether a Viking joins a city's hunt for meat before taking up Hunter for the day - an Adventurer
		/// who has taken up nothing that day, while the city's food is very low and it isn't shorter of what the fields
		/// grow. Hunts are picked overnight and set out before the Adventurers' work time starts
		/// </summary>
		/// <param name="own">Their own profession</param>
		/// <param name="day">The profession they took up for the day, or None</param>
		/// <param name="veryLow">True when the city's food is very low</param>
		/// <param name="farmFirst">True when the city is shorter of onions or barley than of lox or deer meat (see
		/// CityNeeds.FarmFirst)</param>
		/// <returns>True when they do</returns>
		internal static bool JoinsFoodHunt(CityProfessions.Profession own, CityProfessions.Profession day, bool veryLow, bool farmFirst)
		{
			return(veryLow && !farmFirst && own == CityProfessions.Profession.Adventurer && day == CityProfessions.Profession.None);
		}

		/// <summary>
		/// Checks whether a city's quest through a portal inside its walls can set out at a time of day - from
		/// QuestRules.PortalEarliest, while it's still night and the gates are shut, up to QuestRules.StartCutoff, once
		/// everyone going has got up by their own schedule
		/// </summary>
		/// <param name="dayFraction">How far through the day it is, from 0 at midnight</param>
		/// <param name="going">What the schedule of each Viking going has them doing (see CitySchedule.At)</param>
		/// <returns>True when it can</returns>
		internal static bool SetsOutByPortal(float dayFraction, List<CitySchedule.Activity> going)
		{
			return(dayFraction >= QuestRules.PortalEarliest && dayFraction < QuestRules.StartCutoff && !going.Contains(CitySchedule.Activity.Sleep));
		}

		/// <summary>
		/// Finds the Adventurer married to a city's Merchant among those fit to go on a quest
		/// </summary>
		/// <typeparam name="T">The Vikings</typeparam>
		/// <param name="merchant">The Merchant, or null when there's none</param>
		/// <param name="fit">Those fit to go</param>
		/// <param name="professionOf">Gets a Viking's profession</param>
		/// <param name="married">Checks whether the first Viking's spouse is the second</param>
		/// <returns>The Merchant's spouse, or null when they aren't an Adventurer fit to go</returns>
		private static T MerchantsSpouse<T>(T merchant, List<T> fit, System.Func<T, CityProfessions.Profession> professionOf, System.Func<T, T, bool> married) where T : class
		{
			return((merchant != null) ? fit.Find((T viking) => professionOf(viking) == CityProfessions.Profession.Adventurer && married(merchant, viking)) : null);
		}

		/// <summary>
		/// Puts the Merchant's spouse first in line for a quest the Merchant is fit to go on, when they're an Adventurer
		/// fit to go too, so they're the PC Viking who goes along (see NPCQuests.Pick). Leaves the order as it is
		/// otherwise
		/// </summary>
		/// <typeparam name="T">The Vikings</typeparam>
		/// <param name="fit">Those fit to go, in the order they'd go, reordered</param>
		/// <param name="professionOf">Gets a Viking's profession</param>
		/// <param name="married">Checks whether the first Viking's spouse is the second</param>
		internal static void SpouseFirst<T>(List<T> fit, System.Func<T, CityProfessions.Profession> professionOf, System.Func<T, T, bool> married) where T : class
		{
			T spouse = MerchantsSpouse(fit.Find((T viking) => professionOf(viking) == CityProfessions.Profession.Merchant), fit, professionOf, married);
			if (spouse != null)
			{
				fit.Remove(spouse);
				fit.Insert(0, spouse);
			}
		}

		/// <summary>
		/// Picks the Adventurer a hunt leaves home to go along with the Merchant for barley, meals or spice - the Merchant's
		/// spouse when they're one, and otherwise the last Adventurer in line for the hunt
		/// </summary>
		/// <typeparam name="T">The Vikings</typeparam>
		/// <param name="merchant">The Merchant, or null when there's none</param>
		/// <param name="fit">Those fit to go on the hunt, in the order they'd go</param>
		/// <param name="professionOf">Gets a Viking's profession</param>
		/// <param name="married">Checks whether the first Viking's spouse is the second</param>
		/// <returns>The Adventurer, or null when none is fit to go</returns>
		internal static T KeptForMerchant<T>(T merchant, List<T> fit, System.Func<T, CityProfessions.Profession> professionOf, System.Func<T, T, bool> married) where T : class
		{
			return(MerchantsSpouse(merchant, fit, professionOf, married) ?? fit.FindLast((T viking) => professionOf(viking) == CityProfessions.Profession.Adventurer));
		}

		/// <summary>
		/// Picks the Adventurers a hunt leaves home for the city's next quest for the coins it keeps for spice - the last
		/// in line for the hunt, as many as that quest takes
		/// </summary>
		/// <typeparam name="T">The Vikings</typeparam>
		/// <param name="fit">Those fit to go on the hunt, in the order they'd go</param>
		/// <param name="party">How many Vikings the quest for coins takes (see QuestRule.VikingsFor)</param>
		/// <param name="professionOf">Gets a Viking's profession</param>
		/// <returns>The Adventurers, fewer than the party when fewer are fit to go</returns>
		internal static List<T> KeptForCoins<T>(List<T> fit, int party, System.Func<T, CityProfessions.Profession> professionOf)
		{
			List<T> adventurers = fit.FindAll((T viking) => professionOf(viking) == CityProfessions.Profession.Adventurer);
			int kept = System.Math.Min(System.Math.Max(0, party), adventurers.Count);
			return(adventurers.GetRange(adventurers.Count - kept, kept));
		}

		/// <summary>
		/// Orders those fit to go on a city's forage by who it's for first - cloudberries, out in the Plains, and the
		/// Mistlands' mushrooms for the PC Foragers, then PC Vikings who took up Forager for the day, then NPC Vikings, and
		/// any other plant for NPC Vikings, then PC Vikings who took up Forager, then the PC Foragers, who are left free
		/// for the harder biomes. It leaves no one out, so whoever is fit to go fills in for those who aren't
		/// </summary>
		/// <typeparam name="T">The Vikings</typeparam>
		/// <param name="fit">Those fit to go, each group kept in the order it's in</param>
		/// <param name="item">The prefab name of what the forage is for</param>
		/// <param name="professionOf">Gets a Viking's own profession</param>
		/// <param name="npc">Whether a Viking is an NPC Viking</param>
		/// <returns>Them in the order they go</returns>
		internal static List<T> ForageOrder<T>(List<T> fit, string item, System.Func<T, CityProfessions.Profession> professionOf, System.Predicate<T> npc)
		{
			List<T> foragers = fit.FindAll((T viking) => !npc(viking) && professionOf(viking) == CityProfessions.Profession.Forager);
			List<T> helpers = fit.FindAll((T viking) => !npc(viking) && professionOf(viking) != CityProfessions.Profession.Forager);
			List<T> townsfolk = fit.FindAll(npc);
			bool pcFirst = (item == CityFood.Cloudberry || QuestLoot.OnlyByName(item));
			List<T> order = new List<T>(pcFirst ? foragers : townsfolk);
			order.AddRange(helpers);
			order.AddRange(pcFirst ? townsfolk : foragers);
			return(order);
		}

		/// <summary>
		/// Orders those fit to collect a harbor's sap by who goes first - its Foragers, then those who took up Forager for
		/// the day, then the Adventurers who fill in
		/// </summary>
		/// <typeparam name="T">The Vikings</typeparam>
		/// <param name="fit">Those fit to go, each group kept in the order it's in</param>
		/// <param name="professionOf">Gets a Viking's own profession</param>
		/// <param name="dayOf">Gets the profession a Viking took up for the day, or None</param>
		/// <returns>Them in the order they go</returns>
		internal static List<T> SapOrder<T>(List<T> fit, System.Func<T, CityProfessions.Profession> professionOf, System.Func<T, CityProfessions.Profession> dayOf)
		{
			System.Predicate<T> forager = (T viking) => professionOf(viking) == CityProfessions.Profession.Forager;
			System.Predicate<T> helper = (T viking) => !forager(viking) && dayOf(viking) == CityProfessions.Profession.Forager;
			List<T> order = fit.FindAll(forager);
			order.AddRange(fit.FindAll(helper));
			order.AddRange(fit.FindAll((T viking) => !forager(viking) && !helper(viking)));
			return(order);
		}

		/// <summary>
		/// Checks whether a city's forage for another plant has to leave Vikings home for its cloudberry trip - while it
		/// needs cloudberries and no trip for them is out, like when the last has only just come back
		/// </summary>
		/// <param name="item">The prefab name of what the forage is for</param>
		/// <param name="wanted">The plants the city needs (see CityNeeds.Forage)</param>
		/// <param name="gone">What the city's other forages, out or waiting to set out, are for</param>
		/// <returns>True when it has to</returns>
		internal static bool CloudberriesWait(string item, List<string> wanted, List<string> gone)
		{
			return(item != CityFood.Cloudberry && wanted.Contains(CityFood.Cloudberry) && !gone.Contains(CityFood.Cloudberry));
		}

		/// <summary>
		/// Works out how many Vikings a city's forage needs - to the Meadows, the quest's own number while they can be
		/// spared, but only those left over from its cloudberry trip while that has yet to go, and one alone when that's
		/// all there is, PC or NPC - to the Mistlands or the Ashlands, for a harbor's mushrooms or an Ashlands city's
		/// plants, one, leaving the others for its sap or the other plant - and to the biomes between, always the quest's
		/// own number
		/// </summary>
		/// <param name="biome">The biome it forages in, by VikingGear's order</param>
		/// <param name="party">The quest's own number (see QuestRule.VikingsFor)</param>
		/// <param name="spare">How many Vikings fit to go the city can spare</param>
		/// <param name="cloudberriesWait">Whether it leaves Vikings home for the cloudberry trip (see
		/// CloudberriesWait)</param>
		/// <returns>How many</returns>
		internal static int ForageParty(int biome, int party, int spare, bool cloudberriesWait)
		{
			if (biome >= ResourceBook.Mistlands)
			{
				return(1);
			}
			if (biome > ResourceBook.Meadows)
			{
				return(party);
			}
			int free = (cloudberriesWait ? spare - party : spare);
			return(System.Math.Max(1, System.Math.Min(party, free)));
		}

		/// <summary>
		/// About how much deer meat one Hunter brings home from a deer hunt
		/// </summary>
		internal const int DeerMeatHaul = 25;

		/// <summary>
		/// Works out how many Vikings a city's hunt takes of those it can spare, leaving the rest for its other hunt while
		/// that has yet to go, even when the last of it has only just come back (see SplitHunters) - its hunts for lox meat
		/// and for deer meat leaving Vikings for each other, and a hunt for anything else, like lox pelts, leaving them for
		/// the deer hunt. A deer hunt takes no more than bring home the deer meat the city needs, at DeerMeatHaul each, and
		/// a hunt for neck tails takes only a party, since one brings home enough for dozens of mead bases
		/// </summary>
		/// <param name="item">The prefab name of what the hunt is for, or "" for lox meat</param>
		/// <param name="ledger">The city's ledger, or null</param>
		/// <param name="party">The fewest Vikings a hunt takes (see QuestRule.VikingsFor)</param>
		/// <param name="spare">How many Vikings fit to go the city can spare</param>
		/// <param name="gone">What the city's other hunts, out or waiting to set out, are for</param>
		/// <returns>How many</returns>
		internal static int HuntParty(string item, CityLedger ledger, int party, int spare, List<string> gone)
		{
			if (item == ResourceBook.NeckTail)
			{
				return(System.Math.Min(party, spare));
			}
			bool deer = (item == CityFood.DeerMeat);
			float loxLacking = 1f - CityNeeds.LoxMeatShare(ledger);
			float deerLacking = 1f - CityNeeds.DeerMeatShare(ledger);
			int deerMost = System.Math.Max(party, (CityNeeds.HuntDeer(ledger) + DeerMeatHaul - 1) / DeerMeatHaul);
			if (deer)
			{
				return(SplitHunters(party, spare, deerLacking, (gone.Contains("") ? 0f : loxLacking), deerMost, int.MaxValue));
			}
			return(SplitHunters(party, spare, ((item.Length == 0) ? loxLacking : 1f), (gone.Contains(CityFood.DeerMeat) ? 0f : deerLacking), int.MaxValue, deerMost));
		}

		/// <summary>
		/// Splits the Vikings a city can spare between two hunts by how short it is of what each is for - at least a
		/// party to each, and what one has no use for to the other. With too few for a party each, this hunt takes all it
		/// has use for
		/// </summary>
		/// <param name="party">The fewest Vikings a hunt takes</param>
		/// <param name="spare">How many Vikings the city can spare</param>
		/// <param name="lacking">The share the city lacks of what this hunt is for, from 0 to 1</param>
		/// <param name="otherLacking">The share it lacks of what the other is for, or 0 when that needs no Vikings</param>
		/// <param name="most">The most Vikings this hunt has use for</param>
		/// <param name="otherMost">The most the other has use for</param>
		/// <returns>How many go on this hunt</returns>
		internal static int SplitHunters(int party, int spare, float lacking, float otherLacking, int most, int otherMost)
		{
			if (otherLacking <= 0f || spare < party * 2)
			{
				return(System.Math.Min(spare, most));
			}
			int share = (int)System.Math.Round(spare * lacking / (lacking + otherLacking));
			share = System.Math.Max(party, System.Math.Min(spare - party, share));
			share = System.Math.Max(share, spare - otherMost);
			return(System.Math.Min(share, most));
		}

		/// <summary>
		/// Counts how many of a city's Vikings have a profession that goes on a quest, so it needs no more of them than
		/// that (see QuestRules.GroupSize) - its one Woodcutter chopping trees alone
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="kind">The quest</param>
		/// <returns>How many</returns>
		internal static int Staffed(CityKind city, QuestKind kind)
		{
			int count = 0;
			foreach (CityProfessions.Slot slot in city.Slots)
			{
				if (Goes(kind, slot.Profession))
				{
					count += slot.Count;
				}
			}
			return(count);
		}
	}
}
