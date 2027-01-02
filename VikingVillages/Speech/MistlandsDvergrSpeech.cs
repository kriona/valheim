using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What the Dvergr say in a harbor (see CityKind.Mistlands) - its own Dvergr, Whitebeards who left their mines to live
	/// over the water with vikings, about the sea, the boats and their viking Jarl, and an envoy's Redbeards about water
	/// that doesn't boil. These join the lines they say anywhere (see VillageDvergrSpeech and AshlandsDvergrSpeech), less
	/// those that don't fit there (see LeftOut). The two also have their own talks with each other
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. A line holds the same tokens as the
	/// list it joins. The talks between the harbor's Dvergr and the envoy's say "{name}" only to the harbor's
	/// </remarks>
	internal static class MistlandsDvergrSpeech
	{
		/// <summary>
		/// What the harbor's Dvergr say to a player talking to them by day and at night, "{0}" being the player's name
		/// </summary>
		internal static readonly string[] DayChat =
		{
			"All my life I've had stone over my head, {0}. Now I've got water under my feet. It's the wrong way around.",
			"My grandmother lived four hundred years and never saw the sea. I sleep on top of it.",
			"Say what you like about water, {0}. Nothing digs up through it.",
			"The seekers hardly bother us out on the water. In the mines, they bothered us before breakfast.",
			"I wrote to my cousins, {0}. 'Come and live in a harbor,' I said. They think I've hit my head.",
			"Our brethren should try a harbor. They'd hate it, {0}. Then they'd stay, like me.",
			"A Viking Jarl gives me my orders now. They're good orders. They're just very loud.",
			"I swore I'd never work for a Viking, {0}. Then one said thank you. Nobody warned me about that.",
			"Have you looked at how they build a boat, {0}? It bends with the waves. On purpose! I wish I'd thought of it.",
			"They tell me the seasickness passes, {0}. They told me that last winter, too."
		};
		internal static readonly string[] NightChat =
		{
			"Hear that slapping under the floor, {0}? In a mine, that would mean run.",
			"No clicking, no digging, only waves. I might even sleep tonight, {0}.",
			"The whole house sways at night. They tell me it doesn't. I know what I felt."
		};

		/// <summary>
		/// The talks two of the harbor's Dvergr have, those one starts with a viking, and those a viking starts with one, a
		/// line each in turn
		/// </summary>
		internal static readonly string[][] AmongTalks =
		{
			new[] { "Did you ever think we'd live on top of the sea, {name}?", "I didn't think anyone would.", "And yet my feet are dry. Mostly." },
			new[] { "When did the seekers last come, {name}?", "I've lost count of the days.", "So have I. I rather like it." },
			new[] { "We should get the others to try a harbor, {name}.", "They'll say it's damp.", "It is damp. So are the mines." },
			new[] { "The Jarl thanked me for my work, {name}.", "What did you say?", "Nothing. I didn't know they did that." },
			new[] { "How do you like taking orders from a Viking, {name}?", "Very much. They shout, so I never have to ask twice." },
			new[] { "Have you watched a longship take a wave, {name}?", "I have. It's clever.", "We won't tell them.", "Never." },
			new[] { "Still seasick, {name}?", "Only when I'm awake.", "We're on a deck. It doesn't move.", "Tell my stomach that." }
		};
		internal static readonly string[][] WithVikingTalks =
		{
			new[] { "How deep is it under this floor, {name}?", "Deep enough.", "That's not a number." },
			new[] { "Who thought of building on the water, {name}?", "Someone who'd met a seeker.", "Then it's the most sensible thing you people have ever done." },
			new[] { "What keeps your boats from snapping in a swell, {name}?", "They bend.", "Hm. That's very good. Don't let it go to your head." },
			new[] { "Does the seasickness ever pass, {name}?", "Most people get over it in a day or two.", "I've been here since the first plank." },
			new[] { "Your Jarl asked what I thought, {name}.", "And what did you think?", "I needed a moment. It was my first time." }
		};
		internal static readonly string[][] FromVikingTalks =
		{
			new[] { "How do you like living on the water, {name}?", "It's damp, it creaks and it smells of fish. I'm staying." },
			new[] { "Do you miss living underground, {name}?", "I miss the ceilings. I don't miss what came through them." },
			new[] { "Would more of your people come and live here, {name}?", "I'm working on it. They keep asking if there's a cellar." },
			new[] { "What do you think of our boats, {name}?", "Clever. Beautiful, even. I'll admire them from the deck." },
			new[] { "Is it strange, having a Viking for a Jarl, {name}?", "Not at all. The Jarl is brave, fair and wrong about beams." }
		};

		/// <summary>
		/// What an envoy's Dvergr and its Ambassador say about the water, to a player talking to them and now and then as one
		/// stands near
		/// </summary>
		internal static readonly string[] EnvoyAnswers =
		{
			"I dropped a fish in your water to cook it, {player}. It swam off.",
			"Back home, you hang your supper over the side and pull it up done. Here it only gets wet, {player}!",
			"Your sea's freezing, {player}! I put my whole hand in, and I've still got it!"
		};
		internal static readonly string[] EnvoyIdleTalk =
		{
			"Cold water, all the way out to the edge. It isn't natural.",
			"I lowered a steak over the side an hour ago. It's still raw.",
			"No steam, no bubbles. How does anyone know when it's ready?"
		};
		internal static readonly string[] AmbassadorAnswers =
		{
			"At home we lower our meat into the sea and raise it cooked, {player}. Here I was given back a wet supper."
		};
		internal static readonly string[] AmbassadorIdleTalk =
		{
			"I put my hand in this sea, and it was cold. I shall have to write that down twice.",
			"A city with the sea beneath it, and not one boiled plank. Remarkable."
		};

		/// <summary>
		/// The talks one of an envoy starts with one of the harbor's vikings about the water, a line each in turn
		/// </summary>
		internal static readonly string[][] EnvoyTalks =
		{
			new[] { "How do you cook in water this cold?", "We light a fire under it.", "Under the sea?", "Under a pot." },
			new[] { "Somebody's let your sea go cold.", "It's always like that.", "Always? And nobody's looked into it?" }
		};

		/// <summary>
		/// The talks the harbor's Dvergr start with one of an envoy's, and with its Ambassador, who answers formally, and
		/// those an envoy's Dvergr start with them, a line each in turn
		/// </summary>
		internal static readonly string[][] ToEnvoyTalks =
		{
			new[] { "It's good to see you again, Redbeard.", "And you! You've gone pale! Paler!", "It's the mist." },
			new[] { "How are things at the tower?", "Hot! Come and see!", "No. But thank you." },
			new[] { "You smell of smoke.", "You smell of fish!", "Then we're both at home." },
			new[] { "How was the crossing?", "Cold the whole way! Marvelous!", "I felt sick just watching you dock." }
		};
		internal static readonly string[][] ToAmbassadorTalks =
		{
			new[] { "It's good to see you again, Ambassador.", "And you, {name}. Living on the water agrees with you.", "It doesn't agree with my stomach." },
			new[] { "What do you make of our harbor, Ambassador?", "Dvergr and Vikings under one roof. Every camp in the south will hear of it." },
			new[] { "Welcome back to the water, Ambassador.", "Thank you. How is life upon it?", "Safer than the mines. Damper, too." }
		};
		internal static readonly string[][] FromEnvoyTalks =
		{
			new[] { "How's living on the water, {name}?", "Wet. Quiet. I sleep all night.", "All night? What do you do for fun?" },
			new[] { "It's good to see you again, {name}!", "And you. You're dropping ash on the deck." },
			new[] { "A Whitebeard on a deck! Who dragged you out of your mine?", "I walked out. There was a seeker in it." },
			new[] { "Do you ever swim in it, {name}?", "No. I look at it.", "What a waste! It doesn't even boil!" },
			new[] { "Ten coins says you've fallen in, {name}.", "Once.", "Ha! Pay up!", "I never took the bet." }
		};

		/// <summary>
		/// The lines, and the first lines of the talks, the Dvergr don't say in a harbor - about sun and clear skies, or
		/// being far from the mist, which is all around it, and about grass, walls and ground to dig in, which it has none
		/// of, or never having met a Whitebeard
		/// </summary>
		internal static readonly HashSet<string> LeftOut = new HashSet<string>
		{
			"I've lived in fog so long that I still reach for a lantern at noon.",
			"It's too bright out. Nobody warned me about the sun.",
			"I hear no clicking in the walls. That's how I know I'm far from the old mines.",
			"So those are stars, {0}. We don't see many through the mist.",
			"Do you miss the mist, {name}?",
			"Settling in, {name}?",
			"Grass! Actual grass! And it isn't on fire!",
			"I wonder if anyone's ever dug under {village}. I'm only wondering.",
			"Note for the journal: the chickens here do not breathe fire.",
			"Not one ruin inside the walls. {village} must be younger than it looks.",
			"Your walls look a bit thin to me. The Charred would have them down in an afternoon.",
			"Have you met any Whitebeards? Pale, gloomy, never leave their mines?"
		};

		/// <summary>
		/// What's said in a harbor in place of each list of lines, by that list - its lines that fit there and those above
		/// </summary>
		internal static readonly Dictionary<string[], string[]> Lines = new Dictionary<string[], string[]>
		{
			{ VillageDvergrSpeech.Moments[DvergrMoment.ChatDay].Mist, Joined(VillageDvergrSpeech.Moments[DvergrMoment.ChatDay].Mist, DayChat) },
			{ VillageDvergrSpeech.Moments[DvergrMoment.ChatNight].Mist, Joined(VillageDvergrSpeech.Moments[DvergrMoment.ChatNight].Mist, NightChat) },
			{ AshlandsDvergrSpeech.EnvoyAnswers, Joined(AshlandsDvergrSpeech.EnvoyAnswers, EnvoyAnswers) },
			{ AshlandsDvergrSpeech.EnvoyIdleTalk, Joined(AshlandsDvergrSpeech.EnvoyIdleTalk, EnvoyIdleTalk) },
			{ AshlandsDvergrSpeech.AmbassadorAnswers, Joined(AshlandsDvergrSpeech.AmbassadorAnswers, AmbassadorAnswers) },
			{ AshlandsDvergrSpeech.AmbassadorIdleTalk, Joined(AshlandsDvergrSpeech.AmbassadorIdleTalk, AmbassadorIdleTalk) }
		};

		/// <summary>
		/// The talks had in a harbor in place of each list of talks, the same way
		/// </summary>
		internal static readonly Dictionary<string[][], string[][]> Talks = new Dictionary<string[][], string[][]>
		{
			{ VillageDvergrSpeech.Among.Mist, Joined(VillageDvergrSpeech.Among.Mist, AmongTalks) },
			{ VillageDvergrSpeech.WithViking.Mist, Joined(VillageDvergrSpeech.WithViking.Mist, WithVikingTalks) },
			{ VillageDvergrSpeech.FromViking.Mist, Joined(VillageDvergrSpeech.FromViking.Mist, FromVikingTalks) },
			{ AshlandsDvergrSpeech.EnvoyTalks, Joined(AshlandsDvergrSpeech.EnvoyTalks, EnvoyTalks) }
		};

		/// <summary>
		/// Gets the lines a Dvergr picks from where it is - the harbor's in place of the usual ones in a harbor
		/// </summary>
		/// <param name="lines">The usual lines of the Dvergr's land, left as they are when a harbor has none in their
		/// place</param>
		/// <param name="harbor">Whether it's in a harbor</param>
		/// <returns>The lines</returns>
		internal static string[] For(string[] lines, bool harbor)
		{
			return((harbor && lines != null && Lines.TryGetValue(lines, out string[] own)) ? own : lines);
		}

		/// <summary>
		/// Gets the talks a Dvergr picks from where it is, the same way
		/// </summary>
		/// <param name="talks">The usual talks of the Dvergr's land</param>
		/// <param name="harbor">Whether it's in a harbor</param>
		/// <returns>The talks</returns>
		internal static string[][] For(string[][] talks, bool harbor)
		{
			return((harbor && talks != null && Talks.TryGetValue(talks, out string[][] own)) ? own : talks);
		}

		/// <summary>
		/// Joins a harbor's lines to the usual ones that fit there
		/// </summary>
		/// <param name="usual">The usual lines</param>
		/// <param name="added">The harbor's</param>
		/// <returns>The lines</returns>
		private static string[] Joined(string[] usual, string[] added)
		{
			List<string> joined = new List<string>(usual).FindAll((string line) => !LeftOut.Contains(line));
			joined.AddRange(added);
			return(joined.ToArray());
		}

		/// <summary>
		/// Joins a harbor's talks to the usual ones that fit there
		/// </summary>
		/// <param name="usual">The usual talks</param>
		/// <param name="added">The harbor's</param>
		/// <returns>The talks</returns>
		private static string[][] Joined(string[][] usual, string[][] added)
		{
			List<string[]> joined = new List<string[]>(usual).FindAll((string[] talk) => !LeftOut.Contains(talk[0]));
			joined.AddRange(added);
			return(joined.ToArray());
		}
	}
}
