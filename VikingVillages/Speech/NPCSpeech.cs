using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What only NPC vikings say - as they run from danger, as they're caught and fight back, and as
	/// they go to shelter from a raid - and the lines and talks of the PC vikings an NPC viking never says, about
	/// fighting and adventuring, since it does neither (see VikingSpeech.Says)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them - each row there says who says
	/// it, PC, NPC or Dvergr Vikings
	/// </remarks>
	internal static class NPCSpeech
	{
		/// <summary>
		/// What an NPC viking cries out as it runs from danger
		/// </summary>
		private static readonly string[] FleeLines =
		{
			"Run! Get inside!",
			"I'm no fighter - I'm going in!",
			"Help! Someone deal with that thing!",
			"Inside, quick! Before it sees us!",
			"Not me, not today - I'm off!",
			"Keep it away from me!"
		};

		/// <summary>
		/// What an NPC viking cries out as it's caught and fights back
		/// </summary>
		private static readonly string[] CorneredLines =
		{
			"Stay back! I'm warning you!",
			"Get away from me!",
			"I'll fight if I have to!",
			"You picked the wrong Viking to corner!",
			"Back off, or I'll... I'll hit you!"
		};

		/// <summary>
		/// What an NPC viking calls out as it notices a raid on its village by day and goes to shelter
		/// </summary>
		private static readonly string[] HideLines =
		{
			"A raid! Everyone who can't fight, get inside!",
			"Raiders! I'm going indoors!",
			"Bar the doors - they're coming!",
			"Hide! Leave this to the fighters!",
			"They're coming for {village}! Inside, quick!"
		};

		/// <summary>
		/// The lines, and the talks by their first line, an NPC viking never says or has - about fighting, keeping watch,
		/// training, its weapons and its own adventures - each the same as it's written where it's said
		/// </summary>
		private static readonly HashSet<string> PCOnlyLines = new HashSet<string>
		{
			"Weapons up - {0}!",
			"Training, {0}? Me too, when the chores let me.",
			"Practicing your {1}, {0}? So am I, whenever I get the chance.",
			"I'm training too, {0}. There's always more to learn.",
			"A little practice every day, {0}. That's how I keep my {1} from going rusty.",
			"A stone out there says killing draugr is a mercy. I try to remember that while they're shooting at me.",
			"'Slow to stalk, quick to bite,' says the fenring stone. I sleep with my axe, {0}.",
			"That other Kata killed trolls the size of towers for a glimmering reward. I'll start with a small one, {0}.",
			"The dead don't stay buried anymore.",
			"The dead keep getting back up.",
			"My axe needs a new edge.",
			"Long night ahead, {name}.",
			"That was close.",
			"You fought well out there, {name}.",
			"Did we get them all?",
			"My arm still aches from that last fight.",
			"I'm not as quick as I used to be.",
			"Do you ever go through to {linked}, {name}?",
			"I see it!",
			"On it, {0}!",
			"Leave {1} to me!",
			"I'll take {1}!",
			"Behind me!",
			"Stay back, {0} - I've got this!",
			"I'm coming, {0}!",
			"Stay back - I've got this!",
			"We showed them!",
			"And stay away!",
			"Ha! Run, you cowards!",
			"To {village}! We held!",
			"To everyone who stood today!",
			"Ha! Is that all you've got, {0}?",
			"Raaah!",
			"Save some for the trolls, {0}!",
			"Is that all you've got?",
			"Save it for the trolls, {0}.",
			"Ha! Another time, {0}.",
			"Easy, traveler. I'm no enemy of yours.",
			"Save it for the trolls, traveler.",
			"I've seen bigger.",
			"Ha! Come back when you've grown, {0}.",
			"Teach me that someday.",
			"Those arms have seen some fighting, {0}.",
			"On my first voyage, the water went still. Too still.",
			"Astrid went up the mountain alone to bring back silver.",
			"I went to the Bog Witch once, for something to help me sleep.",
			"Out on the open sea, we found an island no map had on it.",
			"Deep in the swamp, where the water's thickest, something big lives.",
			"Have you seen a Himminafl? An atgeir from the Mistlands.",
			"Cut the line? I'd have cut the serpent.",
			"Then we'd better get to it.",
			"If you see me staring at nothing, {0}, that's the job. Nothing is how we like it.",
			"Twelve hours to a watch, {0}. By the end, I know every cloud by name.",
			"The posts change every day, {0}. I always hope for a tower. Nobody asks a tower to open the gates.",
			"Let something try these walls, {0}. I could use the exercise.",
			"The trick with a lox, {0}, is to be somewhere else when it turns around.",
			"The Chef never asks how the hunt went, {0}. Only how much it weighed.",
			"The lox at the farms have nothing to fear from me, {0}. The ones out in the wild do.",
			"When the Brewer runs short of bloodbags, {0}, we're sent to the Swamp for leeches. I've never liked mead less.",
			"Crypts for iron, {0}, burial chambers for mushrooms. Someone has to keep the city stocked.",
			"I've seen more of sunken crypts than of taverns, {0}. The taverns smell better. Slightly.",
			"The Merchant never sets out without one of us along, {0}. I do the fighting, the Merchant does the haggling.",
			"The Weaver lends us lox capes for the frost caves, {0}, and wants them back clean. We do our best.",
			"Nothing gets near the Farmers while I'm out there, {0}. That's my whole job, and the onions are extra.",
			"Half my work is watching for deathsquitos, {0}. The other half is planting barley while I do it.",
			"There's lava one way from the wall, {0}, and lava the other. At least I always know where I am.",
			"The Charred look up at these walls and think better of it, {0}. Most nights.",
			"An asksvin has the tail I'm after at one end, {0}, and the teeth at the other. Mind which end you meet.",
			"A volture sees you long before you see it, {0}. Look up now and then.",
			"I bring back bones for the shield generators, {0}. The Charred never hand them over gladly.",
			"I've been inside a charred fortress, {0}. The same walls as ours, and much worse company.",
			"Snow as far as I can see, {0}. The moment something moves out there, I know about it.",
			"The jotnar are bigger than our gate, {0}. We keep it shut, and we keep our bows strung.",
			"A moose doesn't look fast, {0}. Then it's coming at you, and you think again.",
			"Seals are easy to find, {0}. Keeping your footing on the ice is the hard part.",
			"I've walked the halls of Mörkhalla, {0}. I still check behind me when I open a door.",
			"The Elaking have lovely hair, {0}. They don't like parting with it.",
			"I fight jotnar with the rest of them, {0}, and then I spend my days chasing boars off the kale."
		};

		/// <summary>
		/// Picks what an NPC viking cries out as it runs from danger
		/// </summary>
		/// <returns>The line</returns>
		public static string Flee()
		{
			return(VikingSpeech.Pick(VikingSpeech.WithAdded(VikingMoment.Flee, FleeLines), ""));
		}

		/// <summary>
		/// Picks what an NPC viking cries out as it's caught and fights back
		/// </summary>
		/// <returns>The line</returns>
		public static string Cornered()
		{
			return(VikingSpeech.Pick(VikingSpeech.WithAdded(VikingMoment.Cornered, CorneredLines), ""));
		}

		/// <summary>
		/// Picks what an NPC viking calls out as it goes to shelter from a raid
		/// </summary>
		/// <param name="village">The village's name, or ""</param>
		/// <returns>The line</returns>
		public static string Hide(string village)
		{
			return(string.Format(VikingSpeech.Pick(VikingSpeech.WithAdded(VikingMoment.Flee, HideLines), village)));
		}

		/// <summary>
		/// Checks whether a line or talk is one only PC vikings say
		/// </summary>
		/// <param name="line">The line, or the talk's first line, as it's written</param>
		/// <returns>True when it is</returns>
		internal static bool PCOnly(string line)
		{
			return(PCOnlyLines.Contains(line) || DummyTrainingSpeech.Has(line));
		}
	}
}
