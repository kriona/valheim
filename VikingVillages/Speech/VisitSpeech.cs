using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a stand-in for a viking out trading says where it trades (see QuestVisits) - as it gets there, and now and then
	/// while it stays, by what the quest trades - {trader} being the trader it faces, or the village it trades for food
	/// with
	/// </summary>
	internal static class VisitSpeech
	{
		/// <summary>
		/// What a stand-in says as it gets where it trades, by the quest - selling treasure, buying from Haldor, or trading
		/// for food
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[]> ArrivalLines = new Dictionary<QuestKind, string[]>
		{
			{ QuestKind.SellTreasure, new[] { "Greetings, {trader}. We've brought treasure to sell.", "We have amber for you, {trader}, and we know what it's worth." } },
			{ QuestKind.BuyCirclet, new[] { "We've come for a Dverger circlet, Haldor.", "Haldor! We have the coins for a circlet." } },
			{ QuestKind.BuyBelt, new[] { "We've come for a strength belt, Haldor.", "Haldor! Show us Megingjord." } },
			{ QuestKind.BuyWiderPockets, new[] { "We've come about pockets, Haldor. Wider ones.", "Haldor! We need more room in our packs." } },
			{ QuestKind.BuyDeeperPockets, new[] { "We've come about pockets again, Haldor. Deeper this time.", "Haldor! Our packs could be deeper still." } },
			{ QuestKind.BuyBarrelHoops, new[] { "We've come for barrel hoops, Haldor.", "Haldor! Our barrels need hoops." } },
			{ QuestKind.BuyYmirFlesh, new[] { "We've come for Ymir flesh, Haldor.", "Haldor! We have coins for Ymir flesh." } },
			{ QuestKind.BuyFireworks, new[] { "We've come for fireworks, Hildir.", "Hildir! The city's celebrating, and we need fireworks." } },
			{ QuestKind.TradeFood, new[] { "Hail, {trader}! We've come to trade for food.", "We've goods to trade for food, {trader}, if you have any to spare." } },
			{ QuestKind.BuyBarley, new[] { "Hail, {trader}! We've come to buy barley.", "We've coins for barley, {trader}, if you have any to spare." } },
			{ QuestKind.BuySpice, new[] { "We've come for spice, Bog Witch. The kind for a feast.", "Bog Witch! Our kitchens need your spice." } },
			{ QuestKind.BuyMistlandsSpice, new[] { "We've come from the mist for your spice, Bog Witch.", "Bog Witch! What do you have that goes with seeker?" } },
			{ QuestKind.BuyAshlandsSpice, new[] { "We've come from the Ashlands for your spice, Bog Witch. The fiery kind.", "Bog Witch! We need a spice as hot as home." } },
			{ QuestKind.BuyDeepNorthSpice, new[] { "We've come from the Deep North for your spice, Bog Witch. The gourd one.", "Bog Witch! Have you a spice to warm a frozen hall?" } },
			{ QuestKind.BuyBait, new[] { "We've come for bait, Haldor. Plenty of it.", "Haldor! Our hooks are bare." } },
			{ QuestKind.BuySupplies, new[] { "Hail, {trader}! We've come for barley, carrots and honey.", "We've coins for what grows in your fields, {trader}." } },
			{ QuestKind.SellExcess, new[] { "Hail, {trader}! We've wood and stone to sell.", "We've brought what the city can spare, {trader}, if you have the coins for it." } }
		};

		/// <summary>
		/// What a stand-in says now and then while it stays where it trades, by the quest
		/// </summary>
		internal static readonly Dictionary<QuestKind, string[]> StayLines = new Dictionary<QuestKind, string[]>
		{
			{ QuestKind.SellTreasure, new[] { "That's a fair price. Don't let them talk you down.", "Count the coins twice.", "This amber came a long way." } },
			{ QuestKind.BuyCirclet, new[] { "Will it keep the dark off, do you think?", "That's a lot of coins for a ring of metal." } },
			{ QuestKind.BuyBelt, new[] { "Try it on before we pay.", "With that, I could carry a troll." } },
			{ QuestKind.BuyWiderPockets, new[] { "How do pockets cost so much?", "No more leaving loot behind." } },
			{ QuestKind.BuyDeeperPockets, new[] { "Deeper pockets. What will he sell us next?", "Our packs will never be full again." } },
			{ QuestKind.BuyBarrelHoops, new[] { "Three hoops for a barrel. That's how it goes.", "Mind they're not bent." } },
			{ QuestKind.BuyYmirFlesh, new[] { "Is it really from the first giant?", "Wrap it well. It's a long way home." } },
			{ QuestKind.BuyFireworks, new[] { "Half of them in our color, Hildir.", "Pack them well. I'd rather not see them go up on the road." } },
			{ QuestKind.TradeFood, new[] { "Their fields are bigger than ours.", "That's good bread. Let's take some.", "Don't give away all the iron." } },
			{ QuestKind.BuyBarley, new[] { "Their barley stands taller than ours.", "Sacks of it, not handfuls.", "Count the coins twice. They will." } },
			{ QuestKind.BuySpice, new[] { "Smell that. It's worth every coin.", "Don't ask what's in the cauldron.", "Tie it up tight. The swamp gets into everything." } },
			{ QuestKind.BuyMistlandsSpice, new[] { "That's the one. It smells like home.", "Is it meant to glow?" } },
			{ QuestKind.BuyAshlandsSpice, new[] { "Don't sniff it. I made that mistake last time.", "It's cooler here than at home. It smells worse, though." } },
			{ QuestKind.BuyDeepNorthSpice, new[] { "I can feel my toes again.", "What's a gourd, anyway?" } },
			{ QuestKind.BuyBait, new[] { "Is it still moving?", "Keep that away from the food." } },
			{ QuestKind.BuySupplies, new[] { "Look at all this sun.", "Pack the honey on top.", "I'd forgotten what a field looks like." } },
			{ QuestKind.SellExcess, new[] { "Coins weigh less than stone.", "They'll have a wall built by winter with all this.", "Mind the resin. It sticks to everything." } }
		};

		/// <summary>
		/// What an NPC stand-in says now and then while it stays where it trades - lines about the goods, since it doesn't
		/// fight
		/// </summary>
		internal static readonly string[] NPCStayLines = { "I'll carry the food home.", "Look at all they have.", "We'll eat well tonight." };

		/// <summary>
		/// What a stand-in on a city's trip for fireworks says as it gets to Haldor's for the thunderstone of its show's
		/// finale, and now and then while it stays there
		/// </summary>
		internal static readonly string[] FinaleArrivalLines = { "We've come for a thunderstone, Haldor. Our fireworks need a finale.", "Haldor! Hildir sold us the fireworks. Now we need a thunderstone." };
		internal static readonly string[] FinaleStayLines = { "One thunderstone, and the whole sky will light up.", "Hildir's fireworks and Haldor's thunderstone. What a night it'll be." };

		/// <summary>
		/// Picks what a stand-in says as it gets where it trades
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="place">The name of the trader or village it trades with</param>
		/// <param name="forFinale">Whether it's at Haldor's for the thunderstone of a city's show's finale</param>
		/// <returns>The line</returns>
		public static string Arrival(QuestKind kind, string place, bool forFinale)
		{
			if (forFinale)
			{
				return(LineMemory.Choose(FinaleArrivalLines));
			}
			return(Named(Pick(ArrivalLines, kind), place));
		}

		/// <summary>
		/// Picks what a stand-in says while it stays where it trades
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="npc">Whether it's an NPC viking's stand-in</param>
		/// <param name="place">The name of the trader or village it trades with</param>
		/// <param name="forFinale">Whether it's at Haldor's for the thunderstone of a city's show's finale</param>
		/// <returns>The line</returns>
		public static string Line(QuestKind kind, bool npc, string place, bool forFinale)
		{
			if (forFinale)
			{
				return(LineMemory.Choose(FinaleStayLines));
			}
			if (npc && kind == QuestKind.TradeFood && Random.value < 0.5f)
			{
				return(LineMemory.Choose(NPCStayLines));
			}
			return(Named(Pick(StayLines, kind), place));
		}

		/// <summary>
		/// Picks one of the lines for a quest, or for selling treasure for a quest that has none
		/// </summary>
		/// <param name="lines">The lines by quest</param>
		/// <param name="kind">The quest</param>
		/// <returns>The line</returns>
		private static string Pick(Dictionary<QuestKind, string[]> lines, QuestKind kind)
		{
			if (!lines.TryGetValue(kind, out string[] options))
			{
				options = lines[QuestKind.SellTreasure];
			}
			return(LineMemory.Choose(options));
		}

		/// <summary>
		/// Fills in the name of the trader or village in a line, or leaves it and the comma before it out when it isn't
		/// known
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="place">The name, or ""</param>
		/// <returns>The line</returns>
		internal static string Named(string line, string place)
		{
			if (string.IsNullOrEmpty(place))
			{
				return(line.Replace(", {trader}", "").Replace(" {trader}", ""));
			}
			return(line.Replace("{trader}", place));
		}
	}
}
