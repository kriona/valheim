using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What the Vikings of a Sailing ship say (see SailingShip and DIALOG.md) - all of them PC Vikings, so none of it
	/// goes for NPC Vikings
	/// </summary>
	internal static class SailingSpeech
	{
		/// <summary>
		/// What a Viking on a ship sailing past shouts to a player near it - about the sea serpents they hunt, the
		/// leviathans they look for and the edge of the world they sail to
		/// </summary>
		internal static readonly string[] PassingLines =
		{
			"Ho there! Seen any sea serpents about? We're hunting one!",
			"We're after serpents! Have you seen one break the water hereabouts?",
			"A serpent's scale for every one of us, that's the plan!",
			"Keep to the shallows, friend - we're baiting serpents out here!",
			"We're looking for a leviathan! Have you seen one?",
			"Somewhere out here a leviathan sleeps, and we mean to find it!",
			"Ever stood on a leviathan's back? We aim to!",
			"We're sailing to the edge of the world!",
			"Off to see where the sea falls away! Farewell!",
			"They say the world ends past the last shore. We're going to see it for ourselves!",
			"Valhalla waits past the edge of the world, and so do we!",
			"Hail, friend! Fair winds to you!",
			"Hail! A fine day to be out on the water!"
		};

		/// <summary>
		/// Picks what a Viking on a ship sailing past shouts to a player near it
		/// </summary>
		/// <returns>The line</returns>
		public static string Passing()
		{
			return(VikingSpeech.Pick(PassingLines, ""));
		}

		/// <summary>
		/// What one of them calls to a player swimming up to the ship, as it holds still for them, {0} being their name
		/// </summary>
		internal static readonly string[] ClimbAboardLines =
		{
			"Grab the ladder, {0}! We'll hold for you.",
			"Climb aboard if you like, {0}!",
			"Swimming out to us, {0}? Up the ladder with you!"
		};

		/// <summary>
		/// What one of them says as a player comes aboard, {0} being their name
		/// </summary>
		internal static readonly string[] WelcomeLines =
		{
			"Welcome aboard, {0}! Mind the rigging.",
			"Ha! A stowaway! Welcome aboard, {0}.",
			"Climbed aboard, did you? Sit anywhere, {0}.",
			"Welcome, {0}! You know where we're headed, don't you?"
		};

		/// <summary>
		/// What one of them says to a player on board about a boss fallen in the world, {0} being the player's name and {1}
		/// the boss
		/// </summary>
		internal static readonly string[] BossLines =
		{
			"They say {1} has fallen. The skalds will sing of it for years, {0}.",
			"Whoever brought down {1} has a seat waiting in Valhalla.",
			"Was it you who felled {1}, {0}? Don't be modest!",
			"With {1} gone, the world's a little safer. Not out here, mind."
		};

		/// <summary>
		/// What one of them says to a player on board about a village they passed through, {0} being the player's name and
		/// {1} the village
		/// </summary>
		internal static readonly string[] VillageLines =
		{
			"We stopped in {1} on our way. Fine mead they brew there, {0}.",
			"{1} gave us bread and a bed before we set out.",
			"Ever been to {1}, {0}? Good folk. They thought we were mad.",
			"We said our farewells in {1}. Half of them cried, the other half laughed."
		};

		/// <summary>
		/// What one of them says to a player on board about one of the world's cities, {0} being the player's name and {1}
		/// the city
		/// </summary>
		internal static readonly string[] CityLines =
		{
			"Have you been to {1}, {0}? Walls like a mountain.",
			"We traded in {1} before we set sail. Never seen so many Vikings in one place.",
			"The Jarl of {1} wished us luck. I think they meant it.",
			"We drank {1} dry the night before we left, {0}."
		};

		/// <summary>
		/// What one of them says to a player on board about their hunts and Valhalla, {0} being the player's name
		/// </summary>
		internal static readonly string[] VoyageLines =
		{
			"We'll find a serpent out here before long, {0}, mark my words.",
			"I saw a leviathan surface beside a ship once. Like an island rising out of the sea.",
			"A serpent's scale for each of us, then on to the edge!",
			"If we see a leviathan, {0}, we're climbing on it. All of us.",
			"Past the edge, it's Valhalla's halls for us.",
			"Oden's ravens will see us sail off the edge of the world.",
			"My mother fell in battle. I'll see her again, past the edge.",
			"My father fell in battle. I'll see him again, past the edge.",
			"Valhalla's mead is the best there is, {0}. We'll save you a cup."
		};

		/// <summary>
		/// Picks what one of them says to a player on board - about a boss fallen in the world, a village they passed
		/// through, one of the world's cities, or their hunts and Valhalla - from what there is to talk about
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <param name="boss">A boss fallen in the world, or ""</param>
		/// <param name="village">A village of the world, or ""</param>
		/// <param name="city">A city of the world, or ""</param>
		/// <returns>The line</returns>
		public static string Aboard(string player, bool known, string boss, string village, string city)
		{
			List<KeyValuePair<string[], string>> topics = new List<KeyValuePair<string[], string>> { new KeyValuePair<string[], string>(VoyageLines, "") };
			if (boss.Length > 0)
			{
				topics.Add(new KeyValuePair<string[], string>(BossLines, boss));
			}
			if (village.Length > 0)
			{
				topics.Add(new KeyValuePair<string[], string>(VillageLines, village));
			}
			if (city.Length > 0)
			{
				topics.Add(new KeyValuePair<string[], string>(CityLines, city));
			}
			KeyValuePair<string[], string> topic = topics[Random.Range(0, topics.Count)];
			return(Fill(VikingSpeech.Pick(topic.Key, ""), player, topic.Value, known));
		}

		/// <summary>
		/// Fills a line with a player's name at {0}, or what a Viking calls a player they don't know (see
		/// VikingSpeech.WithStranger), and what else it names at {1}
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="player">The player's name</param>
		/// <param name="other">What else it names, or ""</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		internal static string Fill(string line, string player, string other, bool known = true)
		{
			if (string.IsNullOrEmpty(line))
			{
				return("");
			}
			return(string.Format((known ? line : VikingSpeech.WithStranger(line, 0)), player, other));
		}

		/// <summary>
		/// Picks a line from a table and fills in a player's name, or what a Viking calls a player they don't know
		/// </summary>
		/// <param name="lines">The table</param>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		private static string PickFor(string[] lines, string player, bool known)
		{
			return(Fill(VikingSpeech.Pick(lines, ""), player, "", known));
		}

		/// <summary>
		/// What one of them tells the players on board as the ship turns for the last land on its way they're safe in, {0}
		/// being a player's name
		/// </summary>
		internal static readonly string[] LastLandLines =
		{
			"{0}, that's the last land you'll live through before the edge! We'll put you ashore.",
			"Last shore before the edge, {0}! We'll stop and let you off.",
			"There's no land past this one you'd last a night on, {0}. We'll drop you here."
		};

		/// <summary>
		/// What one of them tells the players on board when there's no land on the ship's way they're safe in, {0} being a
		/// player's name
		/// </summary>
		internal static readonly string[] NoLandLines =
		{
			"There's no land between here and the edge you'd live through, {0}. Swim back now, or sail with us to the end!",
			"Nothing but sea and the edge from here, {0}. Jump while you can!"
		};

		/// <summary>
		/// What one of them says as the ship stops to let players off, {0} being a player's name
		/// </summary>
		internal static readonly string[] AshoreLines =
		{
			"Here's your shore, {0}! We'll wait a little, then we sail on.",
			"This is as close as we get. Off you go, {0} - we sail on soon.",
			"Swim for it, {0}! We'll wait a short while."
		};

		/// <summary>
		/// What one of them says as a player gets off where the ship lets them off, {0} being their name
		/// </summary>
		internal static readonly string[] LuckLines =
		{
			"Good luck, {0}! See you in Valhalla, one day.",
			"Fair winds, {0}! Mind the serpents.",
			"Farewell, {0}! Tell them you sailed with us.",
			"Good luck, {0}! Don't follow us too soon."
		};

		/// <summary>
		/// What one of them says as the ship sails on from where it let players off
		/// </summary>
		internal static readonly string[] SailOnLines =
		{
			"That's long enough - we sail on!",
			"On to the edge of the world!",
			"Raise the sail! The edge won't wait."
		};

		/// <summary>
		/// What two or three of them call out as the ship comes to the edge of the world
		/// </summary>
		internal static readonly string[] ValhallaLines =
		{
			"See you in Valhalla!",
			"See you in Valhalla, friends!",
			"To Valhalla!",
			"Oden, open your doors!"
		};

		/// <summary>
		/// What one of the Vikings of a ship sailing past a player on a leviathan shouts to them, in place of the passing
		/// lines, {0} being their name
		/// </summary>
		internal static readonly string[] LeviathanLines =
		{
			"A leviathan! And someone's standing on it!",
			"Ho there, leviathan rider! What's the view like, {0}?",
			"We've sailed half our lives looking for one of those, and you're standing on it, {0}!",
			"Is it asleep? Don't wake it, {0}!",
			"Look at the size of it! Hold on tight, {0}!",
			"Ha! {0} found the leviathan before we did!",
			"Does it go anywhere, {0}? Faster than our sail, I bet!"
		};

		/// <summary>
		/// Picks what one of the Vikings of a ship sailing past a player on a leviathan shouts to them
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string Leviathan(string player, bool known)
		{
			return(PickFor(LeviathanLines, player, known));
		}

		/// <summary>
		/// How one of a ship's Vikings greets a player they've never met, before saying their name, and one they know, {0}
		/// being their name
		/// </summary>
		internal static readonly string[] StrangerGreetings =
		{
			"Hail, stranger! You've found the only ship bound for the edge of the world.",
			"Ho there! Not many folk come this far out.",
			"Well met, stranger! Fair winds to you.",
			"A new face on the open sea! Hail and well met."
		};
		internal static readonly string[] KnownGreetings =
		{
			"{0}! Fair winds to you!",
			"Hail, {0}! Still bound for the edge, all of us.",
			"{0}! Come to see us off?",
			"Good to see you out here, {0}!"
		};

		/// <summary>
		/// How one of a wrecked ship's Vikings treading water for it greets a player they've never met, before saying their
		/// name, and one they know, {0} being their name, and what they say when a player they know talks to them
		/// </summary>
		internal static readonly string[] WreckStrangerGreetings =
		{
			"Don't mind us, stranger. Our ship's coming back for us.",
			"Hail! We lost our ship, not our nerve.",
			"Ho there! Mind the wreckage."
		};
		internal static readonly string[] WreckGreetings =
		{
			"{0}! Our ship went down, but she'll be back for us.",
			"Just treading water, {0}. Our ship's being built again.",
			"Hail, {0}! A bit wet, but still bound for the edge."
		};
		internal static readonly string[] WreckAnswers =
		{
			"Our ship's being built again, {0}. We wait here till she comes.",
			"The sea took our ship, {0}, but it won't keep us from the edge of the world.",
			"Tread water with us, {0}. She'll be back soon enough.",
			"One swing of a hammer and she'll float again, {0}. Then on to the edge!"
		};

		/// <summary>
		/// Picks how one of a ship's Vikings greets a player - treading water after a wreck or on board, by name for a
		/// player they know, and with their own name for one they've never met
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether they know the player</param>
		/// <param name="self">Their own name, or ""</param>
		/// <param name="wrecked">Whether they tread water after a wreck</param>
		/// <returns>The line</returns>
		public static string Greeting(string player, bool known, string self, bool wrecked)
		{
			if (known)
			{
				return(Fill(VikingSpeech.Pick(wrecked ? WreckGreetings : KnownGreetings, ""), player, ""));
			}
			return(VikingSpeech.Introduce(VikingSpeech.Pick(wrecked ? WreckStrangerGreetings : StrangerGreetings, ""), self));
		}

		/// <summary>
		/// Picks what one of a wrecked ship's Vikings treading water for it says when a player they know talks to them
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string WreckAnswer(string player, bool known)
		{
			return(PickFor(WreckAnswers, player, known));
		}

		/// <summary>
		/// What the Viking who builds a wrecked ship again says as it sets to it, ashore
		/// </summary>
		internal static readonly string[] RebuildLines =
		{
			"One swing and she floats again! Hold on out there!",
			"I'll have her back in the water before you can drown!",
			"Tread water, all of you! I'm building her again!",
			"The sea took one ship. It won't keep us from the edge!"
		};

		/// <summary>
		/// Picks what the Viking who builds a wrecked ship again says as it sets to it
		/// </summary>
		/// <returns>The line</returns>
		public static string Rebuild()
		{
			return(VikingSpeech.Pick(RebuildLines, ""));
		}

		/// <summary>
		/// What one of a rescue ship's Vikings calls out as it nears the stranded player, {0} being their name
		/// </summary>
		internal static readonly string[] OverboardLines =
		{
			"Viking overboard! Hold fast, {0}, we're coming!",
			"Someone's in the water! Hold fast!",
			"Hold fast, {0}! Bring her round!",
			"There, in the waves! Hold on, {0}!"
		};

		/// <summary>
		/// What one of them asks the stranded player as the ship stops beside them, and every 30 seconds after, {0} being
		/// their name
		/// </summary>
		internal static readonly string[] AskRescueLines =
		{
			"Need a hand out of the water, {0}? Climb aboard!",
			"Long way to shore, {0}. Do you want rescuing?",
			"Grab the ladder, {0}, unless you fancy the swim!",
			"Are you coming aboard, {0}, or do you like it down there?"
		};

		/// <summary>
		/// What one of them asks the rescued player as they come aboard, {0} being their name
		/// </summary>
		internal static readonly string[] WelfareLines =
		{
			"Are you hurt, {0}? Lucky we were in the area!",
			"Gods, {0}, you're half drowned! Lucky we were in the area.",
			"You're safe now, {0}. Lucky we were in the area, eh?",
			"Get your breath back, {0}. Lucky for you we were in the area!"
		};

		/// <summary>
		/// What one of them says as the ship gives up waiting for the stranded player to climb aboard, {0} being their name
		/// </summary>
		internal static readonly string[] GiveUpLines =
		{
			"Suit yourself, {0}! Good luck out there.",
			"We can't wait forever, {0}. May Njord carry you home!",
			"Stubborn as a troll! Farewell, {0}."
		};

		/// <summary>
		/// Picks what one of a rescue ship's Vikings calls out as it nears the stranded player
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string Overboard(string player, bool known)
		{
			return(PickFor(OverboardLines, player, known));
		}

		/// <summary>
		/// Picks what one of them asks the stranded player beside the ship
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string AskRescue(string player, bool known)
		{
			return(PickFor(AskRescueLines, player, known));
		}

		/// <summary>
		/// Picks what one of them asks the rescued player as they come aboard
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string Welfare(string player, bool known)
		{
			return(PickFor(WelfareLines, player, known));
		}

		/// <summary>
		/// Picks what one of them says as the ship gives up waiting for the stranded player
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string GiveUp(string player, bool known)
		{
			return(PickFor(GiveUpLines, player, known));
		}

		/// <summary>
		/// Picks what one of them calls to a player swimming up to the ship
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string ClimbAboard(string player, bool known)
		{
			return(PickFor(ClimbAboardLines, player, known));
		}

		/// <summary>
		/// Picks what one of them says as a player comes aboard
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string Welcome(string player, bool known)
		{
			return(PickFor(WelcomeLines, player, known));
		}

		/// <summary>
		/// Picks what one of them tells the players on board as the ship turns for the last land they're safe in
		/// </summary>
		/// <param name="player">A player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string LastLand(string player, bool known)
		{
			return(PickFor(LastLandLines, player, known));
		}

		/// <summary>
		/// Picks what one of them tells the players on board when there's no land on the way they're safe in
		/// </summary>
		/// <param name="player">A player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string NoLand(string player, bool known)
		{
			return(PickFor(NoLandLines, player, known));
		}

		/// <summary>
		/// Picks what one of them says as the ship stops to let players off
		/// </summary>
		/// <param name="player">A player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string Ashore(string player, bool known)
		{
			return(PickFor(AshoreLines, player, known));
		}

		/// <summary>
		/// Picks what one of them says as a player gets off where the ship lets them off
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the Viking saying it knows the player</param>
		/// <returns>The line</returns>
		public static string Luck(string player, bool known)
		{
			return(PickFor(LuckLines, player, known));
		}

		/// <summary>
		/// Picks what one of them says as the ship sails on from where it let players off
		/// </summary>
		/// <returns>The line</returns>
		public static string SailOn()
		{
			return(VikingSpeech.Pick(SailOnLines, ""));
		}

		/// <summary>
		/// Picks what one of them calls out as the ship comes to the edge of the world
		/// </summary>
		/// <returns>The line</returns>
		public static string Valhalla()
		{
			return(VikingSpeech.Pick(ValhallaLines, ""));
		}
	}
}
