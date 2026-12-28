using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What PC, NPC and dvergr vikings say back to a player's emotes (see VillageLife.ReactToEmote and
	/// DvergrLife.ReactToEmote) - "{0}" being the player's name, or what a viking calls a stranger, and "{1}" what else a
	/// line names, like a fellow viking or one of the village's dead. The lines are in DIALOG.md too
	/// </summary>
	internal static class EmoteSpeech
	{
		/// <summary>
		/// The lines a viking says back to an emote - to a player it knows, and to one it doesn't, which are the lines it
		/// says to a player it knows, with what it calls a stranger for their name, when there are none of their own
		/// </summary>
		internal class Lines
		{
			public string[] Known = new string[0];
			public string[] Stranger = new string[0];

			/// <summary>
			/// Lists every line, for the tests
			/// </summary>
			public IEnumerable<string> Every
			{
				get
				{
					List<string> every = new List<string>(Known);
					every.AddRange(Stranger);
					return(every);
				}
			}
		}

		/// <summary>
		/// What a viking calls the work a player gave it a thumbs up for, as it says "{player} liked {work} today"
		/// </summary>
		internal const string RepairWork = "my repairs";
		internal const string BuildWork = "my building";
		internal const string CookWork = "my cooking";
		internal const string ChestWork = "my new chest";
		internal const string PathWork = "my new path";
		internal const string TreeWork = "my new tree";
		internal const string QuestWork = "what we brought home";

		/// <summary>
		/// Where the player who gave the thumbs up and the work they liked go in a talk about it
		/// </summary>
		internal const string PlayerToken = "{player}";
		internal const string WorkToken = "{work}";

		/// <summary>
		/// What a viking says as it waves back to a player it has greeted in the last few minutes, or to one holding out
		/// their hand to it while it stays seated
		/// </summary>
		internal static readonly Lines Wave = new Lines
		{
			Known = new[] { "{0}! Hello again.", "Hail, {0}!", "Yes, yes, I see you, {0}.", "Still here, {0}?" }
		};

		/// <summary>
		/// What a viking on the road says as it waves back without stopping
		/// </summary>
		internal static readonly Lines RoadWave = new Lines
		{
			Known = new[] { "Safe travels, {0}!", "Farewell, {0}!", "Can't stop, {0}!" },
			Stranger = new[] { "Hail, traveler!", "Safe travels!" }
		};

		/// <summary>
		/// What a viking says as it gets to a player who waved it over
		/// </summary>
		internal static readonly Lines ComeArrive = new Lines
		{
			Known = new[] { "Yes, {0}?", "You called, {0}?", "What do you need, {0}?", "Here I am, {0}. What is it?" }
		};

		/// <summary>
		/// What a viking at work says to a player who waves it over, staying at its work
		/// </summary>
		internal static readonly Lines ComeBusy = new Lines
		{
			Known = new[] { "In a moment, {0} - I'm working.", "Can't it wait, {0}?", "Busy, {0}! Busy!" },
			Stranger = new[] { "I'm busy, traveler.", "Not now, traveler." }
		};

		/// <summary>
		/// What a viking says to a player who waves it over at night
		/// </summary>
		internal static readonly Lines ComeNight = new Lines
		{
			Known = new[] { "No thanks." }
		};

		/// <summary>
		/// What a viking says as it looks where a player points at nothing it can see
		/// </summary>
		internal static readonly Lines PointLook = new Lines
		{
			Known = new[] { "What? Where?", "Hm? What is it, {0}?", "I don't see anything." },
			Stranger = new[] { "What? Where?", "Hm? What is it?", "I don't see anything." }
		};

		/// <summary>
		/// What a viking says to a player pointing at it
		/// </summary>
		internal static readonly Lines PointMe = new Lines
		{
			Known = new[] { "Me? What did I do?", "Who, me?", "What? Was it something I said, {0}?" },
			Stranger = new[] { "Me? What did I do?", "Who, me?", "Do I know you?" }
		};

		/// <summary>
		/// What a viking says as it goes after an enemy a player pointed out, with what the enemy is, like "a greydwarf"
		/// </summary>
		internal static readonly Lines PointEnemy = new Lines
		{
			Known = new[] { "I see it!", "On it, {0}!", "Leave {1} to me!", "I'll take {1}!" }
		};

		/// <summary>
		/// What a viking says as it goes to repair a piece a player pointed out, and when it'll see to it after what
		/// it's doing
		/// </summary>
		internal static readonly Lines PointRepair = new Lines
		{
			Known = new[] { "I'll see to it.", "That needs fixing. I'm on it.", "Leave it with me, {0}." }
		};

		internal static readonly Lines PointRepairLater = new Lines
		{
			Known = new[] { "I'll see to it once I'm done here, {0}.", "After this, {0}. I'll fix it." },
			Stranger = new[] { "I'll fix it once I'm done here." }
		};

		/// <summary>
		/// What a viking says as a player points at another viking - naming it, or when the player already knows it -
		/// with its name
		/// </summary>
		internal static readonly Lines PointIntroduce = new Lines
		{
			Known = new[] { "Oh, that's {1}.", "That's {1}, {0}. Go and say hello!", "That's {1}." }
		};

		internal static readonly Lines PointIntroduceKnown = new Lines
		{
			Known = new[] { "That's {1}, {0}. Don't you remember?", "You know {1}, {0}!" }
		};

		/// <summary>
		/// What a viking says as a player points at another viking with no name
		/// </summary>
		internal static readonly Lines PointIntroduceNameless = new Lines
		{
			Known = new[] { "That's one of ours. Go and say hello!", "Oh, they're one of us." }
		};

		/// <summary>
		/// What a viking says giving a thumbs up back
		/// </summary>
		internal static readonly Lines ThumbsUp = new Lines
		{
			Known = new[] { "Ha! Thanks, {0}.", "All good, {0}?", "Right back at you, {0}." },
			Stranger = new[] { "Er... thanks, traveler?", "Hm. Thanks." }
		};

		/// <summary>
		/// What a viking says to a thumbs up just after it finished a piece of work
		/// </summary>
		internal static readonly Lines ThumbsUpWork = new Lines
		{
			Known = new[] { "Not bad, eh?", "Not bad, eh, {0}?", "Good work, if I say so myself.", "I've been at it all day, {0}." },
			Stranger = new[] { "Not bad, eh?", "Good work, if I say so myself." }
		};

		/// <summary>
		/// The talks a viking has at the fire about a player who gave it a thumbs up for its work, a line a turn, the one
		/// praised speaking first, "{player}" being the player and "{work}" what they liked (see RepairWork)
		/// </summary>
		internal static readonly string[][] PraiseTalks =
		{
			new[] { "{player} liked {work} today, {name}.", "Don't let it go to your head." },
			new[] { "Did you see, {name}? {player} gave me a thumbs up for {work}.", "I saw. You haven't stopped smiling since." },
			new[] { "{player} liked {work} today.", "Then do it like that again tomorrow.", "Ha! I will." }
		};

		/// <summary>
		/// What a viking says as a player tells it no - stopping its work, or when it's doing nothing
		/// </summary>
		internal static readonly Lines NoStop = new Lines
		{
			Known = new[] { "Alright, alright!", "Fine, fine. I'll do something else.", "You don't want me doing that, {0}? Fine." },
			Stranger = new[] { "Alright, alright!", "Fine, fine. I'll do something else." }
		};

		internal static readonly Lines NoIdle = new Lines
		{
			Known = new[] { "What? I didn't do anything.", "Fine, fine.", "Whatever it was, {0}, it wasn't me." },
			Stranger = new[] { "What? I didn't do anything!", "Fine, fine." }
		};

		/// <summary>
		/// What a viking says laughing back
		/// </summary>
		internal static readonly Lines Laugh = new Lines
		{
			Known = new[] { "Ha! What's so funny?", "Ha ha! Good one, {0}.", "Ha!" },
			Stranger = new[] { "Something funny, traveler?", "Ha!" }
		};

		/// <summary>
		/// What a viking says to a player laughing just after it was hurt, fell or ran
		/// </summary>
		internal static readonly Lines LaughHurt = new Lines
		{
			Known = new[] { "Laugh all you like, {0}.", "Oh, very funny, {0}.", "It's not funny! That hurt!" },
			Stranger = new[] { "Laugh all you like, traveler.", "It's not funny! That hurt!" }
		};

		/// <summary>
		/// What a viking says laughing at a player who laughs just after a fall of their own, or just after dying
		/// </summary>
		internal static readonly Lines LaughFell = new Lines
		{
			Known = new[] { "That looked like it hurt!", "Ha! Watch your step, {0}!", "Ha! Back on your feet already, {0}?" },
			Stranger = new[] { "That looked like it hurt!", "Ha! Watch your step!" }
		};

		internal static readonly Lines LaughDied = new Lines
		{
			Known = new[] { "Ha! Back already, {0}?", "Laughing it off, {0}? Good for you.", "That looked like it hurt!" },
			Stranger = new[] { "That looked like it hurt!", "Laughing it off? Good for you." }
		};

		/// <summary>
		/// What a viking says shrugging back
		/// </summary>
		internal static readonly Lines Shrug = new Lines
		{
			Known = new[] { "Don't ask me.", "Who knows?", "Your guess is as good as mine, {0}." },
			Stranger = new[] { "Don't ask me.", "Who knows?" }
		};

		/// <summary>
		/// The gossip a viking passes on about another of its village, with its name, to a player who shrugs just after
		/// it answered them
		/// </summary>
		internal static readonly Lines ShrugGossip = new Lines
		{
			Known = new[]
			{
				"Don't tell {1} I said so, but they snore.",
				"{1} ate the last of the honey, {0}. I saw it.",
				"I think {1} talks to the boars when no one's looking.",
				"{1} has been humming the same song all day.",
				"Between us, {0}, {1} can't cook."
			}
		};

		/// <summary>
		/// What a viking says cheering back
		/// </summary>
		internal static readonly Lines Cheer = new Lines
		{
			Known = new[] { "Ha! Yes!", "Skål!", "That's the spirit, {0}!" },
			Stranger = new[] { "Ha! Yes!", "Skål!" }
		};

		/// <summary>
		/// What a viking says cheering with a player just after a raid on its village is over - one that fought it, and
		/// one that sheltered from it
		/// </summary>
		internal static readonly Lines CheerRaid = new Lines
		{
			Known = new[] { "We showed them!", "{village} stands!", "And stay away!", "Ha! Run, you cowards!" }
		};

		internal static readonly Lines CheerRaidSheltered = new Lines
		{
			Known = new[] { "We're safe! We're safe!", "Is it over? It's over!", "Thank the gods!" }
		};

		/// <summary>
		/// What a viking just home from a quest says cheering with a player
		/// </summary>
		internal static readonly Lines CheerHome = new Lines
		{
			Known = new[] { "We're back!", "Home again, {0}!", "Ha! Did you miss us, {0}?" },
			Stranger = new[] { "We're back!", "Home again!" }
		};

		/// <summary>
		/// What a viking that fights says roaring back, and what one that doesn't says jumping at a player's roar
		/// </summary>
		internal static readonly Lines Roar = new Lines
		{
			Known = new[] { "Ha! Is that all you've got, {0}?", "Raaah!", "Save some for the trolls, {0}!" },
			Stranger = new[] { "Raaah!", "Is that all you've got?" }
		};

		internal static readonly Lines RoarStartled = new Lines
		{
			Known = new[] { "By Oden, you scared me!", "Gah! Don't do that!", "My heart nearly stopped, {0}!" },
			Stranger = new[] { "By Oden, you scared me!", "Gah! Don't do that!" }
		};

		/// <summary>
		/// What a viking that fights says to a player's challenge, and what one that doesn't says
		/// </summary>
		internal static readonly Lines Challenge = new Lines
		{
			Known = new[] { "Save it for the trolls, {0}.", "Not today, {0}. I've work to do.", "Ha! Another time, {0}." },
			Stranger = new[] { "Easy, traveler. I'm no enemy of yours.", "Save it for the trolls, traveler." }
		};

		internal static readonly Lines ChallengeNPC = new Lines
		{
			Known = new[] { "Not me! Find a fighter.", "I'm no fighter, {0}!" },
			Stranger = new[] { "Not me! Find a fighter.", "I'm no fighter, traveler!" }
		};

		/// <summary>
		/// What a viking that fights says flexing back at a player - when it's better at fighting than them, and when
		/// they're better - and what one that doesn't says
		/// </summary>
		internal static readonly Lines FlexStronger = new Lines
		{
			Known = new[] { "I've seen bigger.", "Ha! Come back when you've grown, {0}." },
			Stranger = new[] { "I've seen bigger." }
		};

		internal static readonly Lines FlexWeaker = new Lines
		{
			Known = new[] { "Teach me that someday.", "Those arms have seen some fighting, {0}." },
			Stranger = new[] { "Teach me that someday." }
		};

		internal static readonly Lines FlexNPC = new Lines
		{
			Known = new[] { "Very nice." }
		};

		/// <summary>
		/// What a viking says bowing back
		/// </summary>
		internal static readonly Lines Bow = new Lines
		{
			Known = new[] { "Well met, {0}.", "And to you, {0}." },
			Stranger = new[] { "Well met, traveler.", "And to you, traveler." }
		};

		/// <summary>
		/// What a viking says to a player kneeling to it
		/// </summary>
		internal static readonly Lines Kneel = new Lines
		{
			Known = new[] { "Up, up! No need for that.", "Am I a jarl now?", "Get up, {0}, before someone sees." },
			Stranger = new[] { "Up, up! No need for that.", "Am I a jarl now?" }
		};

		/// <summary>
		/// What a viking says as it comes over to a player crying or in despair - and when one of its village died in
		/// the last game day, with the dead viking's name
		/// </summary>
		internal static readonly Lines Comfort = new Lines
		{
			Known = new[] { "What's wrong, {0}?", "It'll be alright, {0}.", "Come and sit by the fire, {0}. It'll pass." },
			Stranger = new[] { "Are you alright, traveler?", "It'll be alright." }
		};

		internal static readonly Lines ComfortFallen = new Lines
		{
			Known = new[] { "I miss {1} too.", "We all miss {1}, {0}.", "{1} wouldn't want to see you like this." }
		};

		/// <summary>
		/// What a viking that fights says as it comes to the help of a player cowering from an enemy
		/// </summary>
		internal static readonly Lines Cower = new Lines
		{
			Known = new[] { "Behind me!", "Stay back, {0} - I've got this!", "I'm coming, {0}!" },
			Stranger = new[] { "Behind me!", "Stay back - I've got this!" }
		};

		/// <summary>
		/// What a viking says to a player blowing it a kiss or saying they love it
		/// </summary>
		internal static readonly Lines Kiss = new Lines
		{
			Known = new[] { "Ha! Go on with you.", "Careful, {0}, people will talk.", "Oh, stop it, {0}." },
			Stranger = new[] { "We've only just met!", "Do I know you?" }
		};

		/// <summary>
		/// What a viking says going to kiss a player who knows it well and leans in to kiss it, and what one at work says
		/// to them instead - one who stays seated, or doesn't know them well, answers with the lines for a blown kiss above
		/// </summary>
		internal static readonly Lines KissBack = new Lines
		{
			Known = new[] { "Come here, you.", "Ha! Alright, {0}.", "Just the one, {0}." }
		};

		internal static readonly Lines KissBusy = new Lines
		{
			Known = new[] { "Not while I'm working, {0}!", "Later, {0}. Hands full." }
		};

		/// <summary>
		/// What a viking says going to shake the hand of a player who holds theirs out, and what one at work says to them
		/// instead
		/// </summary>
		internal static readonly Lines Shake = new Lines
		{
			Known = new[] { "Good to see you, {0}.", "Ha! Well met, {0}.", "That's a firm grip, {0}." },
			Stranger = new[] { "Well met, traveler.", "A pleasure, traveler." }
		};

		internal static readonly Lines ShakeBusy = new Lines
		{
			Known = new[] { "My hands are full, {0}.", "After this, {0}. I'm working." },
			Stranger = new[] { "Not now, traveler. I'm working." }
		};

		/// <summary>
		/// What a viking with mead says toasting back, and what one with none says
		/// </summary>
		internal static readonly Lines Toast = new Lines
		{
			Known = new[] { "Skål, {0}!", "To your health, {0}!", "To {village}!" },
			Stranger = new[] { "Skål, traveler!", "To your health!" }
		};

		internal static readonly Lines ToastNoMead = new Lines
		{
			Known = new[] { "Where's mine?", "And what am I meant to drink, {0}?", "Toasting without me, {0}?" },
			Stranger = new[] { "Where's mine?", "And what am I meant to drink?" }
		};

		/// <summary>
		/// What each viking says in the round of toasts at the fire after a raid - for the raid, and for each of the
		/// village who died in it, with their name
		/// </summary>
		internal static readonly Lines ToastRaid = new Lines
		{
			Known = new[] { "To {village}! We held!", "To everyone who stood today!", "Skål! They won't be back soon.", "To all of us!" }
		};

		internal static readonly Lines ToastFallen = new Lines
		{
			Known = new[] { "To {1}. Rest well.", "To {1}, who stood with us.", "Skål, {1}. Save us a seat." }
		};

		/// <summary>
		/// What each viking says in the round of toasts at the fire after a quest comes home, with the names of those who
		/// came home
		/// </summary>
		internal static readonly Lines ToastQuest = new Lines
		{
			Known = new[] { "To {1}, home safe!", "To the ones who came home!", "Skål! To {1}!", "To {village}!" }
		};

		/// <summary>
		/// What a viking says as it joins a player dancing, and what one at work says
		/// </summary>
		internal static readonly Lines Dance = new Lines
		{
			Known = new[] { "Is there mead?", "My feet hurt already.", "Ha! Make room!", "Alright, alright, I'll dance!", "Is this a feast, {0}?" },
			Stranger = new[] { "Is there mead?", "My feet hurt already.", "Ha! Make room!" }
		};

		internal static readonly Lines DanceBusy = new Lines
		{
			Known = new[] { "Not now, {0}! Some of us are working.", "Later, {0}! Save me a dance." },
			Stranger = new[] { "Not now! Some of us are working." }
		};

		/// <summary>
		/// What a viking says as it sits down beside a player, and as it joins them resting by the village's fire
		/// </summary>
		internal static readonly Lines Sit = new Lines
		{
			Known = new[] { "Mind if I sit, {0}?", "Room for one more?", "Ah. That's better." },
			Stranger = new[] { "Mind if I sit?", "Room for one more?" }
		};

		internal static readonly Lines Rest = new Lines
		{
			Known = new[] { "Taking a rest, {0}? I'll join you.", "Good idea, {0}. My legs could use it.", "Room by the fire for me?" },
			Stranger = new[] { "Taking a rest? I'll join you.", "Room by the fire for me?" }
		};

		/// <summary>
		/// What a dvergr viking says back to each emote, by the emote's name - in place of the lines above, as one working
		/// for the dvergr would, and puzzled by a player dancing rather than joining in
		/// </summary>
		internal static readonly Dictionary<string, Lines> Dvergr = new Dictionary<string, Lines>
		{
			{ "wave", new Lines { Known = new[] { "Still here, {0}?", "Hail again, {0}.", "I see you, {0}. So do the Dvergr." } } },
			{ "comehere", new Lines { Known = new[] { "Can't leave my post, {0}.", "I stay where the Dvergr put me, {0}." }, Stranger = new[] { "I don't leave my post, traveler." } } },
			{ "point", new Lines { Known = new[] { "Where? In this fog I can't see a thing.", "Hm? I don't see it, {0}." } } },
			{ "pointme", new Lines { Known = new[] { "Me? I'm only the hired sword.", "Who, me? I'm just standing here." } } },
			{ "thumbsup", new Lines { Known = new[] { "Ha. Good to see a friendly face out here.", "Right back at you, {0}." }, Stranger = new[] { "Hm. Thanks, traveler." } } },
			{ "nonono", new Lines { Known = new[] { "I'm not doing anything, {0}. Just guarding.", "Don't look at me. I only stand here." } } },
			{ "laugh", new Lines { Known = new[] { "Laugh it up. The Dvergr only laugh at their own jokes.", "Ha! Something funny in the mist?" } } },
			{ "shrug", new Lines { Known = new[] { "Don't look at me. I only work here.", "Ask the Dvergr. Good luck getting a short answer." } } },
			{ "cheer", new Lines { Known = new[] { "Ha! What are we cheering?", "Quiet, {0}! You'll wake the whole outpost." } } },
			{ "roar", new Lines { Known = new[] { "Shh! You'll bring the seekers down on us.", "Easy, {0}! The Dvergr hate noise." } } },
			{ "challenge", new Lines { Known = new[] { "I only fight for coin, {0}.", "Ha! The Dvergr don't pay me to fight you." }, Stranger = new[] { "I only fight for coin, traveler." } } },
			{ "flex", new Lines { Known = new[] { "Very nice. The Dvergr aren't impressed by muscles.", "Ha! Save it for the seekers, {0}." } } },
			{ "bow", new Lines { Known = new[] { "Bow to the Dvergr, not to me.", "Well met, {0}." }, Stranger = new[] { "Well met, traveler." } } },
			{ "kneel", new Lines { Known = new[] { "Get up, {0}. I'm no Dvergr elder.", "Up! The Dvergr will think I'm putting on airs." } } },
			{ "cry", new Lines { Known = new[] { "Is it the mist? It gets to everyone.", "Chin up, {0}. It's only fog." }, Stranger = new[] { "Is it the mist? It gets to everyone." } } },
			{ "despair", new Lines { Known = new[] { "Is it the mist? It gets to everyone.", "Chin up, {0}. It's only fog." }, Stranger = new[] { "Is it the mist? It gets to everyone." } } },
			{ "blowkiss", new Lines { Known = new[] { "Ha! Not on duty, {0}.", "The Dvergr are watching, {0}." }, Stranger = new[] { "We've only just met, traveler!" } } },
			{ "loveyou", new Lines { Known = new[] { "Ha! Not on duty, {0}.", "The Dvergr are watching, {0}." }, Stranger = new[] { "We've only just met, traveler!" } } },
			{ PlayerPoses.ShakeCommand, new Lines { Known = new[] { "Well met, {0}.", "Ha. Good to see a friendly face out here." }, Stranger = new[] { "Well met, traveler." } } },
			{ PlayerPoses.KissCommand, new Lines { Known = new[] { "Ha! Not on duty, {0}.", "Easy, {0}. The Dvergr frown on that sort of thing." }, Stranger = new[] { "We've only just met, traveler!" } } },
			{ "toast", new Lines { Known = new[] { "If only they'd let me drink on watch.", "Skål, {0}. Mine's water, sadly." } } },
			{ "dance", new Lines { Known = new[] { "Is that a dance where you come from?", "Dancing? Out here, in the mist?", "I'll stay right here, thanks." } } },
			{ "headbang", new Lines { Known = new[] { "Is that a dance where you come from?", "Are you alright, {0}? Your head's going everywhere." } } },
			{ "vibe", new Lines { Known = new[] { "Is that a dance where you come from?", "Dancing? Out here, in the mist?" } } },
			{ "sit", new Lines { Known = new[] { "Sit if you like. I'm on duty.", "Rest your legs, {0}. I'll keep watch." } } }
		};

		/// <summary>
		/// What a dvergr viking hired in the Ashlands says back to the emotes whose words above speak of the Mistlands, in
		/// their place (see DvergrLines)
		/// </summary>
		internal static readonly Dictionary<string, Lines> AshlandsDvergr = new Dictionary<string, Lines>
		{
			{ "point", new Lines { Known = new[] { "Where? With all this smoke I can't see a thing.", "Hm? I don't see it, {0}." } } },
			{ "laugh", new Lines { Known = new[] { "Laugh it up. The Dvergr only laugh at their own jokes.", "Ha! Something funny in the ash?" } } },
			{ "roar", new Lines { Known = new[] { "Shh! You'll bring the Charred down on us.", "Easy, {0}! The Dvergr hate noise." } } },
			{ "flex", new Lines { Known = new[] { "Very nice. The Dvergr aren't impressed by muscles.", "Ha! Save it for the Charred, {0}." } } },
			{ "cry", new Lines { Known = new[] { "Is it the ash? It gets in everyone's eyes.", "Chin up, {0}. It's only smoke." }, Stranger = new[] { "Is it the ash? It gets in everyone's eyes." } } },
			{ "despair", new Lines { Known = new[] { "Is it the ash? It gets in everyone's eyes.", "Chin up, {0}. It's only smoke." }, Stranger = new[] { "Is it the ash? It gets in everyone's eyes." } } },
			{ "dance", new Lines { Known = new[] { "Is that a dance where you come from?", "Dancing? Out here, on the hot ash?", "I'll stay right here, thanks." } } },
			{ "vibe", new Lines { Known = new[] { "Is that a dance where you come from?", "Dancing? Out here, on the hot ash?" } } }
		};

		/// <summary>
		/// Finds what a dvergr viking says back to an emote - the Ashlands' words for one hired there, where it has its
		/// own, and the dvergr vikings' words otherwise
		/// </summary>
		/// <param name="emote">The emote's name</param>
		/// <param name="ashlands">Whether the dvergr hired it in the Ashlands</param>
		/// <param name="lines">Set to its words, or null</param>
		/// <returns>True when it has words for the emote</returns>
		internal static bool DvergrLines(string emote, bool ashlands, out Lines lines)
		{
			if (ashlands && AshlandsDvergr.TryGetValue(emote, out lines))
			{
				return(true);
			}
			return(Dvergr.TryGetValue(emote, out lines));
		}

		/// <summary>
		/// The emotes a viking answers by doing the same back, besides saying its line
		/// </summary>
		internal static readonly HashSet<string> Mirrored = new HashSet<string> { "wave", "thumbsup", "laugh", "shrug", "cheer", "flex", "bow" };

		/// <summary>
		/// Picks a line a viking says back to a player - one of those for a player it knows, or for a stranger, filling in
		/// what it calls them - leaving out those an NPC viking doesn't say and those naming the village when it has no
		/// name (see VikingSpeech.Pick)
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="known">Whether the viking knows the player</param>
		/// <param name="player">The player's name</param>
		/// <param name="other">What else the line names, at "{1}", or ""</param>
		/// <param name="village">The village's name, or ""</param>
		/// <returns>The line, or "" when there's none it can say</returns>
		internal static string Pick(Lines lines, bool known, string player, string other = "", string village = "")
		{
			bool own = (!known && lines.Stranger.Length > 0);
			string line = VikingSpeech.Pick((own ? lines.Stranger : lines.Known), village);
			return(Fill(line, known, player, other));
		}

		/// <summary>
		/// Fills in a line a viking says back to a player - their name at "{0}", or what it calls a stranger there, and
		/// what else it names at "{1}"
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="known">Whether the viking knows the player</param>
		/// <param name="player">The player's name</param>
		/// <param name="other">What else the line names, or ""</param>
		/// <returns>The line</returns>
		internal static string Fill(string line, bool known, string player, string other)
		{
			if (string.IsNullOrEmpty(line))
			{
				return("");
			}
			return(string.Format((known ? line : VikingSpeech.WithStranger(line, 0)), player, other));
		}

		/// <summary>
		/// Picks a talk at the fire about a player who gave a viking a thumbs up for its work, filling in who and what
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="work">What they liked, like "my cooking"</param>
		/// <param name="pick">A random roll, 0 to 1, for which talk</param>
		/// <returns>The talk's lines, still with "{name}" for the viking it talks to, or null when every one is taken out
		/// (see RemovedLines)</returns>
		internal static string[] PraiseTalk(string player, string work, float pick)
		{
			IList<string[]> talks = RemovedLines.All.Kept(PraiseTalks);
			if (talks.Count == 0)
			{
				return(null);
			}
			string[] talk = talks[Mathf.Clamp(Mathf.FloorToInt(pick * talks.Count), 0, talks.Count - 1)];
			string[] filled = new string[talk.Length];
			for (int i = 0; i < talk.Length; i++)
			{
				filled[i] = talk[i].Replace(PlayerToken, player).Replace(WorkToken, work);
			}
			return(filled);
		}
	}
}
