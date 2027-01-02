using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// When a PC or NPC Dvergr has something to say (see VillageDvergrSpeech)
	/// </summary>
	internal enum DvergrMoment
	{
		First,
		Introduce,
		Greet,
		Wave,
		ChatDay,
		ChatNight,
		Busy,
		Swimming,
		Sleepy,
		Hush,
		Named,
		Refused,
		Goodnight,
		Spotted,
		Help,
		Alarm,
		ToArms,
		Flee,
		Cornered,
		Stranded,
		Fetch
	}

	/// <summary>
	/// What PC and NPC Dvergr say (see PCDvergr) - a small set of lines and talks, none of them the vikings', with a part
	/// for the Dvergr of each land: the Whitebeards of the Mistlands grumble and know their stone, the Redbeards of the
	/// Ashlands brag, bet and explore, and the Brownbeards of the Deep North are calm and kind, keep their word and shrug
	/// off the cold. Those living in a harbor have lines about it too (see MistlandsDvergrSpeech). They say nothing else:
	/// VikingSpeech drops any line a Dvergr is given that doesn't come from here (see Muted), so they keep quiet wherever
	/// they have no words
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. PC and NPC Dvergr share the lines,
	/// so one about fighting only goes with a moment only a PC Dvergr has, and since women and men say them alike, none is
	/// about the speaker's own beard. They live in any village, so a line about their home names it rather than calling it
	/// here
	/// </remarks>
	internal static class VillageDvergrSpeech
	{
		/// <summary>
		/// What the Dvergr of each land say at a moment, for string.Format
		/// </summary>
		internal class Lines
		{
			public string[] Mist;
			public string[] Ash;
			public string[] North;

			/// <summary>
			/// Gets the lines of one land's Dvergr
			/// </summary>
			/// <param name="home">The index of the biome they're from (see PCDvergr.Home)</param>
			/// <returns>The lines</returns>
			public string[] Of(int home)
			{
				if (PCDvergr.OfDeepNorth(home))
				{
					return(North);
				}
				return(PCDvergr.PastMistlands(home) ? Ash : Mist);
			}
		}

		/// <summary>
		/// The talks of the Dvergr of each land, a line a turn, with "{name}" for the one spoken to - a land with none is
		/// null
		/// </summary>
		internal class Talks
		{
			public string[][] Mist;
			public string[][] Ash;
			public string[][] North;

			/// <summary>
			/// Gets the talks of one land's Dvergr
			/// </summary>
			/// <param name="home">The index of the biome they're from (see PCDvergr.Home)</param>
			/// <returns>The talks</returns>
			public string[][] Of(int home)
			{
				if (PCDvergr.OfDeepNorth(home))
				{
					return(North);
				}
				return(PCDvergr.PastMistlands(home) ? Ash : Mist);
			}
		}

		/// <summary>
		/// What they say at each moment - "{0}" being the player's name in First to Swimming, the Dvergr's own in
		/// Introduce, the name a player gives them in Named and Refused, the enemy in Spotted and Alarm, and
		/// the name of the one in the water in Fetch
		/// </summary>
		internal static readonly Dictionary<DvergrMoment, Lines> Moments = new Dictionary<DvergrMoment, Lines>
		{
			{
				DvergrMoment.First, new Lines
				{
					Mist = new[] { "A human. Mind your head on the lanterns.", "Hm. You're a tall one.", "Åtett, stranger. Wipe your boots.", "Yes, yes, a Dvergr. You may stop staring." },
					Ash = new[] { "Ho there! You don't look singed at all!", "A new face! Do you play dice?", "Hello, stranger! Come far? Not as far as me, I'd bet.", "Ha! A visitor! Seen anything worth drawing on a map?" },
					North = new[] { "Welcome, stranger. You look cold. Everyone does.", "A traveler! Sit, get warm. Then we'll talk.", "Not a jotunn. Good. Then you're a friend.", "Easy, stranger. We don't bite. Only the frost does." }
				}
			},
			{
				DvergrMoment.Introduce, new Lines
				{
					Mist = new[] { "I'm {0}. I'll say it once.", "The name's {0}, of the Whitebeards.", "{0}. It's an old name, so say it properly." },
					Ash = new[] { "{0}, of the Redbeards!", "I'm {0}. You'll have heard of me. No? You will.", "Call me {0}. Everyone who owes me coins does." },
					North = new[] { "I'm {0}, of the Brownbeards.", "{0} is my name. Now we're not strangers.", "They call me {0}. You're welcome at my fire." }
				}
			},
			{
				DvergrMoment.Greet, new Lines
				{
					Mist = new[] { "{0}. You've tracked mud in again.", "Oh, good. It's {0}.", "Åtett, {0}. Still in one piece, I see.", "Back already, {0}? I'd only just got used to the quiet." },
					Ash = new[] { "{0}! I had coins on you coming back!", "Ha! {0}! What did you find out there?", "There you are, {0}! You missed a fine dice game.", "{0}! Not a scorch on you. Try harder!" },
					North = new[] { "{0}! Good. I saved you a seat.", "Ah, {0}. Fingers and toes all there?", "There's {0}. Now everyone's accounted for.", "Welcome back, {0}. The fire's still going." }
				}
			},
			{
				DvergrMoment.Wave, new Lines
				{
					Mist = new[] { "Yes, {0}, I see you.", "Hm. Hello, {0}.", "Åtett, {0}." },
					Ash = new[] { "Ho, {0}!", "Up here, {0}! No? Down here, then!", "Hello again, {0}!" },
					North = new[] { "Well met, {0}.", "I see you, {0}. It's good to.", "Hello, {0}. Keep warm." }
				}
			},
			{
				DvergrMoment.ChatDay, new Lines
				{
					Mist = new[]
					{
						"Who set these beams, {0}? They're nearly level. Nearly.",
						"Your Vikings build with wood. Then it burns, and they're surprised.",
						"I've lived in fog so long that I still reach for a lantern at noon.",
						"Give me black marble and a dry cellar, {0}, and I'd never complain again.",
						"They asked me to chop wood. Me. I've cut marble finer than their bread.",
						"It's too bright out. Nobody warned me about the sun.",
						"I hear no clicking in the walls. That's how I know I'm far from the old mines.",
						"Everyone here is so cheerful, {0}. It wears me out.",
						"The Brownbeards went north to dig, {0}, and stayed for the company. I'll never understand it."
					},
					Ash = new[]
					{
						"I've walked on ground that glowed, {0}. This grass is very restful.",
						"I'll bet you ten coins it rains before supper. No? Five?",
						"There's always something past the next hill, {0}. In the Ashlands it's usually on fire.",
						"I once drew a map of a coast that had melted by the time the ink dried.",
						"You can swim in the water here, and it doesn't even cook you!",
						"A Whitebeard would dig a hole and sit in it. A Redbeard asks what's over there.",
						"I've lost three hats to the lava, {0}. I only miss the second.",
						"They say I exaggerate. I've never exaggerated in all my nine hundred journeys.",
						"The Brownbeards live on ice, {0}! Actual ice! I'm almost jealous."
					},
					North = new[]
					{
						"In the Deep North you share your fire with whoever knocks. Nobody keeps count.",
						"I once waited out a storm for eleven days, {0}. I finished my song.",
						"Jotnar stomp when they walk, {0}. It gives you time to leave.",
						"Bright clothes are for snowdrifts, {0}. Your friends know where to dig.",
						"Ice is honest, {0}. It always tells you before it breaks.",
						"Give a Brownbeard your word, {0}, and you'll be asked about it in forty years.",
						"I've kin locked up in Mörkhalla. I set out a bowl for them every evening.",
						"The ground up north won't break for a pick. We stopped asking it to."
					}
				}
			},
			{
				DvergrMoment.ChatNight, new Lines
				{
					Mist = new[] { "Dark at last. Now I can see properly.", "Someone should trim that lantern. I suppose it'll be me.", "So those are stars, {0}. We don't see many through the mist.", "Keep your voice down, {0}. Some of us like the quiet." },
					Ash = new[] { "It's gone dark, {0}! Back home the lava never lets it.", "It's chilly tonight. I love it.", "A clear night, {0}. A good one for drawing maps by the stars.", "Can't sleep, {0}? Fetch the dice!" },
					North = new[] { "This is a short night, {0}. I've known them to last for weeks.", "When the green lights dance in the sky, {0}, we stop and watch. Every time.", "Quiet tonight. Good. Quiet means nothing's stomping.", "You should be asleep, {0}. So should I. Something warm to drink?" }
				}
			},
			{
				DvergrMoment.Busy, new Lines
				{
					Mist = new[] { "Does this look like a good time?", "After! Talk after!", "Not now, human!" },
					Ash = new[] { "One moment - I'm winning!", "Later! This is the good part!", "Place your bets and stand back!" },
					North = new[] { "Not now. Stay close!", "In a moment, friend!", "Keep behind me! We'll talk after!" }
				}
			},
			{
				DvergrMoment.Swimming, new Lines
				{
					Mist = new[] { "Dvergr aren't made to float!", "Wet. Cold. Don't ask.", "Stone doesn't do this!" },
					Ash = new[] { "It's not even boiling!", "Ha! A cold bath at last!", "Swim now, talk later!" },
					North = new[] { "This is warm! No, truly!", "I've cut holes in ice for a colder bath!", "Come in, it's lovely! Mind the depth!" }
				}
			},
			{
				DvergrMoment.Sleepy, new Lines
				{
					Mist = new[] { "Mmph. The mine had better be flooding.", "Go away. I'm counting marble.", "Whatever it is, it's not worth it." },
					Ash = new[] { "Mmm... double or nothing...", "Wake me when there's treasure.", "Five more minutes, or I'll bet you ten." },
					North = new[] { "Mmm... is the fire out?", "Is it spring? No? Then goodnight.", "Let me sleep, friend. The snow will keep." }
				}
			},
			{
				DvergrMoment.Hush, new Lines
				{
					Mist = new[] { "Shh. For once they're worth hearing.", "Quiet. I'm listening.", "Hush, human. Sit." },
					Ash = new[] { "Shh! I've coins on how this ends!", "Quiet, this is the good part!", "Later! I want to hear this!" },
					North = new[] { "Hush, friend. A story's worth sitting still for.", "Sit by me and listen.", "Shh. My grandmother told one like this." }
				}
			},
			{
				DvergrMoment.Named, new Lines
				{
					Mist = new[] { "{0}? Hm. I've been called worse.", "{0}. Short, and hard to misspell. Fine.", "{0} it is. Carve it somewhere." },
					Ash = new[] { "{0}! Now that's a name for a map!", "{0}! I'd have paid for that one!", "Ha! {0}! Wait until they hear that at the dice table!" },
					North = new[] { "{0}? A gift's a gift. Thank you.", "{0}. I'll take good care of it.", "{0}, then. I won't forget who gave it to me." }
				}
			},
			{
				DvergrMoment.Refused, new Lines
				{
					Mist = new[] { "{0}? No. I have some pride left.", "I won't answer to {0}. Try again.", "{0}? That's no name for a Dvergr." },
					Ash = new[] { "{0}? You've lost that bet. Try another.", "{0}? Ha! No.", "I'd sooner swim in lava than be called {0}." },
					North = new[] { "{0}? Kindly meant, I'm sure. No.", "My mother chose better than {0}. I'll keep hers.", "Not {0}, friend. Ask me again when the ice melts." }
				}
			},
			{
				DvergrMoment.Goodnight, new Lines
				{
					Mist = new[] { "That's enough company for one day.", "I'm off to bed. Mind the lanterns.", "Goodnight. Keep it down, all of you." },
					Ash = new[] { "I'm off to bed, and I'm keeping my winnings!", "Goodnight! Don't find anything without me!", "Goodnight, all! Wake me if something explodes!" },
					North = new[] { "Goodnight, friends. Mind the fire.", "I'm for bed. Wake me if anyone's cold.", "Sleep well, all of you. Blankets are for sharing." }
				}
			},
			{
				DvergrMoment.Spotted, new Lines
				{
					Mist = new[] { "{0}! It never ends!", "{0}! Into formation!", "Pests! {0}!", "{0}! Steady now!" },
					Ash = new[] { "{0}! That one's mine!", "Ha! {0}! Ten coins says I hit it first!", "{0}! At last, some fun!", "{0}! Come and get it!" },
					North = new[] { "{0}! Stand together!", "{0}! Not one step back!", "{0}! I've felled bigger!", "Behind me! {0}!" }
				}
			},
			{
				DvergrMoment.Help, new Lines
				{
					Mist = new[] { "Dvergr down! Nearly!", "I need help here, blast it!", "Some help! Any day now!" },
					Ash = new[] { "I'm losing this bet! Help!", "Help! I've still got maps to draw!", "A hand here! Quickly!" },
					North = new[] { "I'm hurt! To me, friends!", "Help me! I'd do the same for you!", "I can't hold on much longer! Help!" }
				}
			},
			{
				DvergrMoment.Alarm, new Lines
				{
					Mist = new[] { "Up! {0}! Everybody up!", "{0}! Out of your beds!", "Wake up, you lumps! {0}!" },
					Ash = new[] { "Up, up! {0}! You're missing it!", "{0}! Everyone out of bed!", "Wake up! {0}, and plenty to go around!" },
					North = new[] { "Up, friends! {0}!", "{0}! Wake your neighbors!", "{0}! Everyone up, and leave no one asleep!" }
				}
			},
			{
				DvergrMoment.ToArms, new Lines
				{
					Mist = new[] { "To arms! All of you!", "They're coming! Hold like stone!", "Everyone up! Into formation!" },
					Ash = new[] { "To arms! This'll be a story!", "Here they come! All bets are off!", "Everyone up! We've got company!" },
					North = new[] { "Shoulder to shoulder! Here they come!", "To arms! Nobody stands alone!", "Hold together! They'll break before we do!" }
				}
			},
			{
				DvergrMoment.Flee, new Lines
				{
					Mist = new[] { "Inside! Bolt the door!", "No, no, no. I'm going in!", "This is why we live underground!" },
					Ash = new[] { "I know a losing bet when I see one!", "Inside! I'll explore that way!", "Run! I've outrun lava, I can outrun this!" },
					North = new[] { "Inside, friends! Count heads!", "Indoors, all of you! Leave no one out!", "Run! I've hidden from jotnar, I can hide from this!" }
				}
			},
			{
				DvergrMoment.Cornered, new Lines
				{
					Mist = new[] { "Hands off!", "Get back! I'm warning you!", "I bite, you know!" },
					Ash = new[] { "You picked the wrong Redbeard!", "Back! I've faced worse than you!", "Fine! Let's roll the dice!" },
					North = new[] { "No one's locking me up!", "Back! I'm tougher than I look!", "Leave me be! My friends are coming!" }
				}
			},
			{
				DvergrMoment.Stranded, new Lines
				{
					Mist = new[] { "Help! Who built this without a ladder?", "Get me out! I sink like marble!", "A boat! Someone fetch a boat!" },
					Ash = new[] { "Help! Ten coins for a boat! Twenty!", "I explored too far! Bring a boat!", "Down here! The water's winning!" },
					North = new[] { "Help! It's not the cold, it's the depth!", "A boat, friends! When you've a moment! Soon!", "Can anyone reach me? I can't climb out!" }
				}
			},
			{
				DvergrMoment.Fetch, new Lines
				{
					Mist = new[] { "Hold still, {0}. I'm getting a boat.", "Yes, yes, {0}, I heard you. I'm coming.", "{0}'s in the water. Of course it falls to me." },
					Ash = new[] { "Keep floating, {0}! I'll bet I'm there in no time!", "{0}! A rescue! I've always wanted one of those!", "Hold on, {0}! The boat's on its way!" },
					North = new[] { "Hold on, {0}! Nobody gets left in the water!", "I'm coming, {0}! Keep your head up!", "Stay there, {0}! I'll have you by the fire in no time!" }
				}
			}
		};

		/// <summary>
		/// The talks two Dvergr of the same land have
		/// </summary>
		internal static readonly Talks Among = new Talks
		{
			Mist = new[]
			{
				new[] { "Do you miss the mist, {name}?", "I miss not seeing how badly everything is built." },
				new[] { "They've put the table in the draft again.", "They're Vikings, {name}. They think it's fresh air." },
				new[] { "How's your back, {name}?", "Bent. Yours?", "The same." },
				new[] { "Remember the old mines, before the seekers?", "I remember the echo. You could sing down there." },
				new[] { "One of them asked if I was a child.", "What did you do?", "I raised my prices." },
				new[] { "This ale is thin, {name}.", "Everything's thin after mushroom ale." }
			},
			Ash = new[]
			{
				new[] { "Ten coins says that roof leaks, {name}.", "I saw you make the hole.", "Five coins, then." },
				new[] { "What's the farthest you've ever gone, {name}?", "Far enough that my boots melted.", "Only the once?" },
				new[] { "It's so quiet here. Nothing's exploded all day.", "Give it time, {name}." },
				new[] { "You still owe me from the last game, {name}.", "I paid you in maps!", "Of places you made up!" },
				new[] { "I named a hill after you, {name}.", "Really? Which one?", "The one that smells." },
				new[] { "Do you ever think of settling down, {name}?", "Every time I sit. Then I stand up again." }
			},
			North = new[]
			{
				new[] { "Are your toes all there, {name}?", "All nine.", "Good. Same as yesterday." },
				new[] { "Do you think our kin in Mörkhalla know we haven't forgotten them, {name}?", "They're Brownbeards. They know." },
				new[] { "Remember the winter the door froze shut, {name}?", "Eight of us and one cheese.", "That was a good winter." },
				new[] { "You're humming again, {name}.", "It's the one my grandmother sang to keep the jotnar asleep.", "Keep humming, then." },
				new[] { "Someone left a blanket on my bed, {name}.", "You looked cold.", "I've never been cold in my life.", "Then give it back." },
				new[] { "I told a neighbor I'd carry their firewood.", "That was last winter, {name}.", "And I've carried it every day since." }
			}
		};

		/// <summary>
		/// The talks a Dvergr has with one of another land - of the Mistlands, the Ashlands and the Deep North in turn - each
		/// by the land of the one who starts it
		/// </summary>
		internal static readonly Talks WithWhitebeard = new Talks
		{
			Ash = new[]
			{
				new[] { "Come exploring with me, Whitebeard!", "I've explored this chair. I like it." },
				new[] { "How do you find anything in that mist, {name}?", "Slowly, and with both hands." },
				new[] { "Ten coins says you can't smile, {name}.", "Keep your coins." }
			},
			North = new[]
			{
				new[] { "You look gloomy, Whitebeard. Come and sit by the fire.", "This is my happy face.", "Then you'll want two blankets." },
				new[] { "Is it true there's no snow in the mist, {name}?", "None. It's the one thing we can't complain about." },
				new[] { "We looked after that mine you left up north, {name}.", "Is it any good yet?", "No. But it's swept." }
			}
		};
		internal static readonly Talks WithRedbeard = new Talks
		{
			Mist = new[]
			{
				new[] { "You Redbeards never finish anything.", "We finish finding it, {name}. You can do the digging." },
				new[] { "Is it true you people live beside lava?", "Beside it, over it. Once, briefly, in it." },
				new[] { "Put the dice away, Redbeard.", "Afraid you'd win?", "Afraid you'd cry." }
			},
			North = new[]
			{
				new[] { "Slow down, Redbeard. The hill will still be there tomorrow.", "But somebody else might climb it first!" },
				new[] { "You left a map with us once, {name}.", "Was it useful?", "Very. It burned for an hour." },
				new[] { "Is it true you can't get warm by a fire, Redbeard?", "I can't get warm by anything less than a volcano!", "Then sit closer." }
			}
		};
		internal static readonly Talks WithBrownbeard = new Talks
		{
			Mist = new[]
			{
				new[] { "Do you Brownbeards ever complain about anything?", "Not that I recall.", "Unnatural." },
				new[] { "How do you live where the ground won't break, {name}?", "We stopped hitting it." },
				new[] { "I hear you Brownbeards sing to keep warm.", "We do. Would you like to hear one?", "No. I'm warm enough." }
			},
			Ash = new[]
			{
				new[] { "What's past the ice, Brownbeard?", "More ice. Nobody's come back to say what's past that.", "I'll get my boots!" },
				new[] { "Ten coins says you've got cold feet, {name}!", "Keep them, and buy yourself some socks." },
				new[] { "How do you get away from a jotunn, {name}?", "You wait until it sleeps, and then you walk.", "That's all? I'd have put a chase in it!" }
			}
		};

		/// <summary>
		/// The talks a Dvergr starts with a viking, by the Dvergr's land
		/// </summary>
		internal static readonly Talks WithViking = new Talks
		{
			Mist = new[]
			{
				new[] { "Who built that wall, {name}?", "I did.", "Hm. I'd wondered." },
				new[] { "Why is everything here made of wood, {name}?", "Because that's what trees are made of." },
				new[] { "Do you people ever sit in silence, {name}?", "We tried it once. Someone started singing." },
				new[] { "You've hung that lantern crooked, {name}.", "It's the wall that's crooked.", "That's worse." },
				new[] { "In my grandfather's day, this would've been solid marble.", "How long ago was that?", "Four hundred years or so." }
			},
			Ash = new[]
			{
				new[] { "Do you want to see my map, {name}?", "It's blank.", "It's a map of what we haven't found yet!" },
				new[] { "Care for a game of dice, {name}?", "I lost my boots last time.", "And they fit me beautifully!" },
				new[] { "Have you ever seen the sea boil, {name}?", "No. Does it smell?", "Of soup. Terrible soup." },
				new[] { "What's behind those hills, {name}?", "More hills.", "Wonderful!" },
				new[] { "You call this hot, {name}?", "It's a cooking fire.", "Adorable." }
			},
			North = new[]
			{
				new[] { "Do you need another blanket, {name}?", "I've got four.", "Five, then." },
				new[] { "Who do you sit with in the evenings, {name}?", "Whoever's at the fire.", "Then tonight you'll sit with me." },
				new[] { "I found your comb, {name}.", "I lost that months ago!", "I said I'd look for it." },
				new[] { "How do you sing when the nights get long, {name}?", "Loudly.", "That's the right way." },
				new[] { "Have you ever seen a jotunn up close, {name}?", "No, and I'm not sorry.", "You wouldn't see much. Knees, mostly." }
			}
		};

		/// <summary>
		/// The talks a viking starts with a Dvergr, by the Dvergr's land
		/// </summary>
		internal static readonly Talks FromViking = new Talks
		{
			Mist = new[]
			{
				new[] { "Settling in, {name}?", "The bed's too long and the days are too bright. Otherwise, yes." },
				new[] { "What do you think of the house, {name}?", "It's standing. I'll say that much for it." },
				new[] { "Do Dvergr have songs, {name}?", "One. It takes nine days." },
				new[] { "You're quiet today, {name}.", "I'm quiet every day. Today you noticed." },
				new[] { "How do you find your way in the mist, {name}?", "By walking into things and remembering them." }
			},
			Ash = new[]
			{
				new[] { "Is it true you walked across lava, {name}?", "Ran, mostly." },
				new[] { "What brought you all this way, {name}?", "I lost a bet. Best thing that ever happened to me!" },
				new[] { "Are you warm enough, {name}?", "I haven't been this comfortable in years!" },
				new[] { "What's the best thing you ever found, {name}?", "The way out." },
				new[] { "Is that story true, {name}?", "Parts of it! The parts with me in them." }
			},
			North = new[]
			{
				new[] { "Don't you ever get cold, {name}?", "Once. I was very young." },
				new[] { "Why do you wear such bright clothes, {name}?", "So you can find me in the snow.", "Has that ever happened?", "Twice." },
				new[] { "How did you come to live with us, {name}?", "You had a fire and an empty seat." },
				new[] { "What's Mörkhalla like, {name}?", "The ceilings are high and the neighbors are worse." },
				new[] { "What's that you're humming, {name}?", "A song for someone who isn't back yet.", "Will they be?", "That's what the song's for." }
			}
		};

		/// <summary>
		/// Whether what's being said comes from here, which Muted lets through
		/// </summary>
		private static bool speaking;

		/// <summary>
		/// Checks whether a creature is a PC or NPC Dvergr, who says only what's here
		/// </summary>
		/// <param name="viking">The creature, or null</param>
		/// <returns>True when it is</returns>
		public static bool Is(Character viking)
		{
			return(viking != null && VikingCore.IsPlayerLikeViking(viking) && viking.m_nview != null && viking.m_nview.IsValid() && PCDvergr.Is(viking.m_nview.GetZDO()));
		}

		/// <summary>
		/// Checks whether a line is dropped because it isn't a Dvergr's - one given to a PC or NPC Dvergr from anywhere but
		/// here
		/// </summary>
		/// <param name="viking">Who would say it</param>
		/// <returns>True when it is</returns>
		public static bool Muted(Character viking)
		{
			return(!speaking && Is(viking));
		}

		/// <summary>
		/// Has a PC or NPC Dvergr say a line of a moment over its head (see VikingSpeech.Say)
		/// </summary>
		/// <param name="viking">The creature</param>
		/// <param name="moment">The moment</param>
		/// <param name="time">How long it shows, in seconds</param>
		/// <param name="cull">How far away it can be seen, in meters</param>
		/// <param name="evenAsleep">True for a line it says in its sleep</param>
		/// <param name="values">What the line is filled in with (see Moments)</param>
		/// <returns>True when it's a Dvergr, so nothing else is said for it</returns>
		public static bool Say(Character viking, DvergrMoment moment, float time, float cull, bool evenAsleep, params object[] values)
		{
			if (!Is(viking))
			{
				return(false);
			}
			string line = Line(viking, moment, values);
			Speak(() => VikingSpeech.Say(viking, line, time, cull, evenAsleep));
			return(true);
		}

		/// <summary>
		/// Has a PC or NPC Dvergr say a line of a moment that has to be seen (see VikingSpeech.SayFirst)
		/// </summary>
		/// <param name="viking">The creature</param>
		/// <param name="moment">The moment</param>
		/// <param name="time">How long it shows, in seconds</param>
		/// <param name="cull">How far away it can be seen, in meters</param>
		/// <param name="values">What the line is filled in with (see Moments)</param>
		/// <returns>True when it's a Dvergr, so nothing else is said for it</returns>
		public static bool SayFirst(Character viking, DvergrMoment moment, float time, float cull, params object[] values)
		{
			if (!Is(viking))
			{
				return(false);
			}
			string line = Line(viking, moment, values);
			Speak(() => VikingSpeech.SayFirst(viking, line, time, cull));
			return(true);
		}

		/// <summary>
		/// Has a viking or a PC or NPC Dvergr say a line written for them elsewhere, like a traveler's (see
		/// DvergrTravelerSpeech), which Muted lets through
		/// </summary>
		/// <param name="viking">The creature</param>
		/// <param name="line">The line, filled in, or null for none</param>
		/// <param name="time">How long it shows, in seconds</param>
		/// <param name="cull">How far away it can be seen, in meters</param>
		/// <param name="first">Whether it has to be seen (see VikingSpeech.SayFirst)</param>
		public static void SayLine(Character viking, string line, float time, float cull, bool first = false)
		{
			if (first)
			{
				Speak(() => VikingSpeech.SayFirst(viking, line, time, cull));
			}
			else
			{
				Speak(() => VikingSpeech.Say(viking, line, time, cull));
			}
		}

		/// <summary>
		/// Has a PC or NPC Dvergr call for help against an enemy (see VikingSpeech.CallForHelp)
		/// </summary>
		/// <param name="viking">The creature, owned by this client</param>
		/// <param name="enemy">The enemy it calls about</param>
		/// <returns>True when it's a Dvergr, so nothing else is said for it</returns>
		public static bool CallForHelp(Character viking, Character enemy)
		{
			if (!Is(viking))
			{
				return(false);
			}
			string line = Line(viking, DvergrMoment.Help);
			Speak(() => VikingSpeech.CallForHelp(viking, line, enemy));
			return(true);
		}

		/// <summary>
		/// Has a PC or NPC Dvergr heading to bed say goodnight, under its health bar
		/// </summary>
		/// <param name="viking">The creature</param>
		/// <returns>True when it's a Dvergr, so nothing else is said for it</returns>
		public static bool Goodnight(Character viking)
		{
			if (!Is(viking))
			{
				return(false);
			}
			Chatter(viking, Line(viking, DvergrMoment.Goodnight));
			return(true);
		}

		/// <summary>
		/// Has one of the two in a talk picked here say its line, under its health bar (see VikingSpeech.Chatter)
		/// </summary>
		/// <param name="viking">The one speaking, a Dvergr or the viking it talks with</param>
		/// <param name="line">The line, filled in</param>
		public static void Chatter(Character viking, string line)
		{
			Speak(() => VikingSpeech.Chatter(viking, line, VikingSpeech.TalkTime));
		}

		/// <summary>
		/// Greets a player as a PC or NPC Dvergr - with its name when it has one and they've never met
		/// </summary>
		/// <param name="viking">The creature</param>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <param name="first">What it says to one it has never met, or null for one of the lines here</param>
		/// <returns>True when it's a Dvergr, so nothing else is said for it</returns>
		public static bool Greet(Character viking, Player player, bool known, string first)
		{
			if (!Is(viking))
			{
				return(false);
			}
			string line;
			if (known)
			{
				line = Line(viking, DvergrMoment.Greet, player.GetPlayerName());
			}
			else
			{
				string self = VikingNames.Get(viking);
				line = first ?? Line(viking, DvergrMoment.First);
				if (self.Length > 0 && line.Length > 0)
				{
					line = (line + " " + Line(viking, DvergrMoment.Introduce, self)).TrimEnd();
				}
			}
			Speak(() => VikingSpeech.Say(viking, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull));
			return(true);
		}

		/// <summary>
		/// Picks a talk between two when either is a PC or NPC Dvergr, never the one the leader started last
		/// </summary>
		/// <param name="leader">The one who starts it</param>
		/// <param name="partner">The one it talks to</param>
		/// <returns>The talk's lines, none when every talk is taken out (see RemovedLines), or null when neither is a
		/// Dvergr</returns>
		public static string[] Talk(Character leader, Character partner)
		{
			bool leads = Is(leader);
			bool answers = Is(partner);
			if (!leads && !answers)
			{
				return(null);
			}
			List<string[]> talks = new List<string[]>(MistlandsDvergrSpeech.For(TalksFor(leads, HomeOf(leader), answers, HomeOf(partner)), LivesInHarbor(leader)));
			// A Dvergr's talk is said without the village's name (see VillageLife.TalkSession.SpeakTurn)
			talks.AddRange(AddedLines.All.Talks(AddedLines.KindOf(leader), AddedLines.KindOf(partner), false));
			return(LineMemory.ChooseFor(leader, talks, VikingSpeech.FirstLine) ?? new string[0]);
		}

		/// <summary>
		/// Gets the talks two could have, at least one of them a Dvergr
		/// </summary>
		/// <param name="leads">Whether the one who starts it is a Dvergr</param>
		/// <param name="leaderHome">The index of the biome that Dvergr is from (see PCDvergr.Home)</param>
		/// <param name="answers">Whether the one it talks to is a Dvergr</param>
		/// <param name="partnerHome">The index of the biome that Dvergr is from</param>
		/// <returns>The talks</returns>
		internal static string[][] TalksFor(bool leads, int leaderHome, bool answers, int partnerHome)
		{
			if (!leads)
			{
				return(FromViking.Of(partnerHome));
			}
			if (!answers)
			{
				return(WithViking.Of(leaderHome));
			}
			return(((leaderHome == partnerHome) ? Among : With(partnerHome)).Of(leaderHome));
		}

		/// <summary>
		/// Gets the talks Dvergr of the other lands start with one of a land
		/// </summary>
		/// <param name="home">The index of the biome the one they talk to is from (see PCDvergr.Home)</param>
		/// <returns>The talks</returns>
		private static Talks With(int home)
		{
			if (PCDvergr.OfDeepNorth(home))
			{
				return(WithBrownbeard);
			}
			return(PCDvergr.PastMistlands(home) ? WithRedbeard : WithWhitebeard);
		}

		/// <summary>
		/// Gets the lines a Dvergr picks from at a moment
		/// </summary>
		/// <param name="moment">The moment</param>
		/// <param name="home">The index of the biome it's from (see PCDvergr.Home)</param>
		/// <returns>The lines</returns>
		internal static string[] For(DvergrMoment moment, int home)
		{
			return(Moments[moment].Of(home));
		}

		/// <summary>
		/// Picks a Dvergr's line at a moment, never the one it said last, and fills it in
		/// </summary>
		/// <param name="viking">The Dvergr</param>
		/// <param name="moment">The moment</param>
		/// <param name="values">What it's filled in with</param>
		/// <returns>The line</returns>
		private static string Line(Character viking, DvergrMoment moment, params object[] values)
		{
			string[] lines = MistlandsDvergrSpeech.For(For(moment, HomeOf(viking)), LivesInHarbor(viking));
			VikingMoment? added = AddedMoment(moment, EnvMan.IsNight());
			if (added != null)
			{
				lines = AddedLines.All.With(added.Value, lines, VikingKinds.Dvergr);
			}
			// Only added lines name the village
			string village = "";
			if (System.Array.Exists(lines, (string line) => line.Contains(VikingSpeech.VillageToken)))
			{
				village = VillageNames.Get(Village.Of((viking.m_nview != null) ? viking.m_nview.GetZDO() : null));
				if (village.Length == 0)
				{
					lines = System.Array.FindAll(lines, (string line) => !line.Contains(VikingSpeech.VillageToken));
				}
			}
			return(string.Format(VikingSpeech.WithVillage(LineMemory.ChooseFor(viking, lines), village), values));
		}

		/// <summary>
		/// Gets the moment lines are added for (see VikingApi.AddLine) that a Dvergr's moment is
		/// </summary>
		/// <param name="moment">The Dvergr's moment</param>
		/// <param name="night">Whether it's night</param>
		/// <returns>The moment, or null when none can be added for it</returns>
		internal static VikingMoment? AddedMoment(DvergrMoment moment, bool night)
		{
			switch (moment)
			{
				case DvergrMoment.First:
					return(VikingMoment.FirstMeeting);
				case DvergrMoment.Greet:
					return(night ? VikingMoment.GreetNight : VikingMoment.GreetDay);
				case DvergrMoment.ChatDay:
					return(VikingMoment.ChatDay);
				case DvergrMoment.ChatNight:
					return(VikingMoment.ChatNight);
				case DvergrMoment.Busy:
					return(VikingMoment.Busy);
				case DvergrMoment.Swimming:
					return(VikingMoment.Swimming);
				case DvergrMoment.Sleepy:
					return(VikingMoment.Sleepy);
				case DvergrMoment.Named:
					return(VikingMoment.Named);
				case DvergrMoment.Goodnight:
					return(VikingMoment.Goodnight);
				case DvergrMoment.Spotted:
					return(VikingMoment.Spotted);
				case DvergrMoment.Help:
					return(VikingMoment.Help);
				case DvergrMoment.Alarm:
					return(VikingMoment.Alarm);
				case DvergrMoment.ToArms:
					return(VikingMoment.Raid);
				case DvergrMoment.Flee:
					return(VikingMoment.Flee);
				case DvergrMoment.Cornered:
					return(VikingMoment.Cornered);
				default:
					return(null);
			}
		}

		/// <summary>
		/// Gets the biome a Dvergr is from (see PCDvergr.Home)
		/// </summary>
		/// <param name="viking">The Dvergr, or a viking, whose answer is the Mistlands</param>
		/// <returns>The biome's index</returns>
		private static int HomeOf(Character viking)
		{
			return(PCDvergr.Home((viking.m_nview != null) ? viking.m_nview.GetZDO() : null));
		}

		/// <summary>
		/// Checks whether a Dvergr or viking is one of a harbor's own
		/// </summary>
		/// <param name="viking">The Dvergr or viking</param>
		/// <returns>True when it is</returns>
		private static bool LivesInHarbor(Character viking)
		{
			return(CityKind.IsHarbor(Village.Of((viking.m_nview != null) ? viking.m_nview.GetZDO() : null)));
		}

		/// <summary>
		/// Says something from here, which Muted lets through
		/// </summary>
		/// <param name="say">Says it</param>
		private static void Speak(System.Action say)
		{
			speaking = true;
			try
			{
				say();
			}
			finally
			{
				speaking = false;
			}
		}
	}
}
