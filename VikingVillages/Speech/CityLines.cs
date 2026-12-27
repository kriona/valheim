using System;
using System.Collections.Generic;
using UnityEngine;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages
{
	/// <summary>
	/// What vikings say in a city in place of lines written for a village - a city version of a line or talk, or a line
	/// only the professions it suits say there, like a talk about the meat cooking that only the Baker and Chef start -
	/// kept by the line as it's written, or a talk's first line, and used wherever a line is picked (see
	/// LineMemory.ChooseFor)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, beside the village line it stands in for. A city version keeps
	/// the village line's tokens, since what's picked is filled in by the code that picked it
	/// </remarks>
	internal static class CityLines
	{
		/// <summary>
		/// Works out what's said in a city in place of a line or talk
		/// </summary>
		/// <param name="written">The line, or the talk's lines, as written for a village</param>
		/// <param name="speaker">The profession of the viking saying it or starting the talk, None for one that isn't
		/// the city's</param>
		/// <param name="listener">The profession of the viking it talks with, or None</param>
		/// <returns>The lines to say, or null when it isn't said</returns>
		internal delegate string[] Version(string[] written, Profession speaker, Profession listener);

		/// <summary>
		/// Where a line is picked - whether in a city, and the professions of the viking saying it and the one it talks
		/// with there
		/// </summary>
		internal struct Place
		{
			public bool City;
			public Profession Speaker;
			public Profession Listener;
		}

		/// <summary>
		/// The city's version of each line or talk that has one, by the line as it's written or the talk's first line
		/// </summary>
		private static readonly Dictionary<string, Version> Versions = new Dictionary<string, Version>
		{
			// What a viking says
			{ "They're coming for the village! On your feet!", As("They're coming for the city! On your feet!") },
			{ "{0}! Get inside the fence, quick.", As("{0}! Get inside the walls, quick.") },
			{ "A traveler, at this hour? Quick, inside the fence.", As("A traveler, at this hour? Quick, inside the walls.") },
			{ "A new face! Welcome to our village.", As("A new face! Welcome to our city.") },
			{ "The village is glad to have you, {0}.", As("The city is glad to have you, {0}.") },
			{ "If you find any meat out there, bring it back for the fire.", (string[] written, Profession speaker, Profession listener) => new[] { ((speaker == Profession.Chef) ? "If you find any meat out there, bring it to my kitchen." : "If you find any meat out there, bring it to the Chef.") } },
			{ "Ha! Call me {0} and the others will chase me out of the village.", As("Ha! Call me {0} and the others will chase me out of the city.") },
			{ "We're a village, not a corner of the map! Not {0}.", As("We're a city, not a corner of the map! Not {0}.") },
			{ "{0}? Some names are too big for a few houses and a fire.", As("{0}? Some names are too big even for a city.") },
			{ "No name at all? We'd be just a few houses in the woods again.", As("No name at all? A city without a name is just a pile of stones.") },
			{ "We're short-handed until {away} gets back, {player}.", OrAs(Is(Profession.Adventurer), "It's quiet around here until {away} gets back, {player}.") },
			{ "Training, {0}? Me too, when the chores let me.", As("Training, {0}? Me too, when my work lets me.") },
			{ "Am I a jarl now?", Only(Not(Profession.Jarl)) },
			{ "The village isn't the same without {fallen}, {0}. {They} had the biggest heart of us all.", As("The city isn't the same without {fallen}, {0}. {They} had the biggest heart of us all.") },
			{ "Have a look - it's what the village can spare.", As("Have a look - it's what the city can spare.") },
			{ "The village has all it needs, and nothing more to sell.", As("The city has all it needs, and nothing more to sell.") },
			{ "I swear this fire burns brighter than any other village's.", As("I swear this fire burns brighter than any in the villages.") },
			{ "Too late. I promised to fix the fence.", As("Too late. I promised to buy the next round.") },
			{ "So my axe isn't why I'm good at chopping?", Only(Is(Profession.Woodcutter)) },
			{ "I could use a sleep thorn after the night watch.", Only(Is(Profession.Watch)) },
			{ "Why would anyone name a village {village}, {player}? I'm {village}!", As("Why would anyone name a city {village}, {player}? I'm {village}!") },
			{ "A rune stick came for {village}, {player}. I read it. It was about the fence.", As("A rune stick came for {village}, {player}. I read it. It was about the walls.") },
			{ "They named the village after me, {player}. {village}. Has a ring to it, doesn't it?", As("They named the city after me, {player}. {village}. Has a ring to it, doesn't it?") },
			{ "A whole village called {village}, {player}. I'd say that makes me its chief. The others don't agree.", As("A whole city called {village}, {player}. I'd say that makes me its Jarl. The Jarl doesn't agree.") },

			// Talks between two vikings
			{ "Did you hear something past the fence last night, {name}?", As("Did you hear something past the walls last night, {name}?", "Only the wind. I hope.", "The wind doesn't groan like that.") },
			{ "My axe needs a new edge.", Axe },
			{ "Someone keeps leaving the gate open.", OnlyAs(Is(Profession.Farmer, Profession.FarmGuard), "Someone keeps leaving the pen gate open.", "Wasn't me.", "It's never anyone.") },
			{ "I found {forage} down by the river.", Only(Is(Profession.Forager)) },
			{ "The meat's nearly done on the fire.", OnlyAs(Is(Profession.Baker, Profession.Chef), "The meat's nearly done in the oven.", "Don't let it burn this time, {name}.", "That was one time!") },
			{ "The stars are bright tonight.", Only((Profession speaker, Profession listener) => (speaker != Profession.Watch && listener != Profession.Watch)) },
			{ "Who has the watch tonight?", OnlyAs((Profession speaker, Profession listener) => (speaker == Profession.Watch && listener == Profession.Watch), "Who's on the walls tonight?", "Not me, thank the gods.", "Then sleep with one eye open anyway.") },
			{ "Hang the hides under the eaves, {name}, or they'll rot.", Only(Is(Profession.Hunter, Profession.Weaver)) },
			{ "Good drying weather.", Only(Is(Profession.Hunter, Profession.Weaver)) },
			{ "Can't see the fence in this fog.", As("Can't see the far wall in this fog.", "Then the dead can't see us either.", "They don't need eyes, {name}.") },
			{ "{other} snores like a troll.", As("{other} snores like a troll.", "I know. The whole street knows.") },
			{ "{fallen} always kept the fire going.", As("{fallen} always did their share, and more.", "Someone has to now.", "I'll do it. For {fallen}.") },
			{ "{fallen} showed me how to mend a net, {name}.", As("{fallen} showed me my way around the city when I was new, {name}.", "Showed half the city.", "And none of us gets lost now.") },
			{ "{village} isn't much, {name}, but it's ours.", As("{village} isn't Asgard, {name}, but it's ours.", "It's more than most have these days.") },
			{ "{newcomer} turned up the other day.", As("{newcomer} turned up the other day.", "Every new face is another pair of hands.") },
			{ "Every time I call your name, {name}, I think of {fallen}.", As("Every time I call your name, {name}, I think of {fallen}.", "Someone you knew?", "Someone I'll never forget. {They} made this city a better place.") },
			{ "{with} and I go to Haldor for a strength belt in the morning.", As("{with} and I go to Haldor for a strength belt in the morning.", "Then you'll carry twice as much when you're back.") },
			{ "Megingjord tomorrow, {name}.", As("Megingjord tomorrow, {name}.", "Then we'll carry the market home.") },
			{ "Off to Haldor for that belt, {name}?", As("Off to Haldor for that belt, {name}?", "In the morning. Then the baskets come in faster.") },
			{ "{away} will break greydwarf nests come morning.", As("{away} will break greydwarf nests come morning.", "Good. Fewer greydwarfs for the villages to worry about.") },
			{ "{away} will be off at first light.", As("{away} will be off at first light.", "Then the barracks will be quieter for a while.") },
			{ "Come morning, {away} will be gone, {name}.", OrAs(Hears(Profession.Baker, Profession.Chef), "Come morning, {away} will be gone, {name}.", "Let's hope the Chef sends them off with a good meal.") },
			{ "{away} went to Haldor for a strength belt.", As("{away} went to Haldor for a strength belt.", "Good. The Foragers can't carry any more on their backs.") },
			{ "{away} went to Haldor for barrel hoops.", As("{away} went to Haldor for barrel hoops.", "About time. There are staves all over the Brewer's floor.") },
			{ "Megingjord, {name}! Haldor's own strength belt.", As("Megingjord, {name}! Haldor's own strength belt.", "Then whoever wears it carries the baskets.") },
			{ "Haldor wanted a fortune for that belt, {name}.", As("Haldor wanted a fortune for that belt, {name}.", "Was it worth it?", "Ask me when the baskets are in.") },
			{ "Hoops from Haldor, {name}. Now for the barrels.", OrAs(Hears(Profession.Woodcutter), "Hoops from Haldor, {name}. Now for the barrels.", "The Brewer will be glad.") },
			{ "Their fields at {trader} are bigger than ours, {name}.", As("{trader} spared what they could, {name}.", "Then we'll send them something back.") },
			{ "Ymir flesh from Haldor, {name}. Now for the forge.", OrAs(Hears(Profession.Smith), "Ymir flesh from Haldor, {name}. Now for the forge.", "The Smith will be glad.") },
			{ "Shouldn't the one the village is named after get the biggest house?", OnlyAs(Not(Profession.Jarl), "Shouldn't the one the city is named after get the Jarl's house?", "Shouldn't they do the Jarl's work, then?", "Let's not get carried away.") },
			{ "Someone was calling for {village} at the fence, {name}. Did they mean you or the village?", As("Someone was calling for {village} at the gate, {name}. Did they mean you or the city?", "Very funny.") },
			{ "Mind the fence, {name}. It's yours, isn't it? Everything here is.", As("Mind the walls, {name}. They're yours, aren't they? Everything here is.", "I wish you'd all stop that.") },
			{ "Don't let it go to your head, {name}. It's only a village.", As("Don't let it go to your head, {name}. It's only a city.", "My city.", "Here we go again.") },
			{ "Shouldn't you be leading us, {name}? Your name's on every rune stick that comes here.", OnlyAs((Profession speaker, Profession listener) => (listener != Profession.Jarl), "Shouldn't you be Jarl, {name}? Your name's on every rune stick that comes here.", "Gladly. First order: you take the night shift.") },
			{ "Your tavern's mead is the best I've had, {name}.", OrAs((Profession speaker, Profession listener) => (listener != Profession.Brewer), "Your tavern's mead is the best I've had, {name}.", "I brew it myself. Glad it's to your taste.") },

			// Guests
			{ "Good village, this {village}. Don't you think, {name}?", As("Good city, this {village}. Don't you think, {name}?", "Thicker walls than the last one.") },
			{ "Did you sell anything to {trader}?", As("Did the Merchant strike a deal with {trader}?", "A good one, I hear.") },
			{ "We could use another visit from {trader}.", As("We could use another visit from {trader}.", "So could the Merchant.") },
			{ "I'd almost forgotten how loud a village fire is. I like it.", As("I'd almost forgotten how loud a Viking tavern is. I like it.") },
			{ "How is {other} doing, {name}?", As("How is {other} doing, {name}?", "Same as ever. Still snores loud enough to wake the street.", "Ha! Some things never change.") },
			{ "Does {other} still burn the bread, {name}?", As("Does {other} still sing in the tavern, {name}?", "Every night.", "Ha! It's good to be home.") },
			{ "Ah, I've missed a good mead, {name}.", As("Ah, I've missed a good mead, {name}.", "Then you've come to the right city.", "So I hear.") },
			{ "Is there any mead about? Asking for the whole envoy.", As("Is there any mead about? Asking for the whole envoy.", "In the tavern - help yourself!", "Ha! Later, maybe. Business first, apparently.") },
			{ "Is it always this loud in your village?", As("Is it always this loud in your city?", "You get used to it.", "I very much doubt that.") },
			{ "Keep your voice down - the Dvergr don't like noise.", As("Keep your voice down - the Dvergr don't like noise.", "In our own city?") },
			{ "So many wooden walls. Does nobody here worry about fire?", As("Stone walls! Now this is a proper place to live.") },

			// News a viking tells a player
			{ "{player}, you beat the king of the fulings! I hear even his bones were bigger than our longhouse.", As("{player}, you beat the king of the fulings! I hear even his bones were bigger than the Jarl's house.") },
			{ "{player}, Hildir's dyes and finery are just what this village needs. Bring back something nice!", As("{player}, Hildir's dyes and finery could teach even our Weaver a thing or two. Bring back something nice!") },
			{ "{player}, the Bog Witch's spices make the best feasts. Bring some back for our cook pot.", As("{player}, the Bog Witch's spices make the best feasts. Bring some back for our Chef.") },
			{ "There's barley and flax in the Plains, {player}. Bread and linen, at last!", As("There's barley and flax in the Plains, {player}. Our Baker and Weaver couldn't do without them.") },
			{ "{player}, a tame boar? Mind it doesn't eat all the village's carrots.", As("{player}, a tame boar? Keep it away from the carrots at our farms.") },
			{ "You tamed a lox! One of those could carry half the village on its back.", As("You tamed a lox! One of those could carry half the market on its back.") },
			{ "A serpent of bone and fury, and you beat it. I'll never complain about our river again.", As("A serpent of bone and fury, and you beat it. I'll never complain about our moat again.") },
			{ "Nobody in this village could have done that.", As("Nobody in this whole city could have done that.") },
			{ "That's a long way from our little corner of the world.", As("That's a long way beyond our walls.") },
			{ "A master of the knife! I'll be careful carving the meat while you're watching, {player}.", Only(Is(Profession.Baker, Profession.Chef, Profession.Hunter)) },
			{ "Word is you fell an old oak in three swings. It takes me thirty.", OrAs(Is(Profession.Woodcutter), "Word is you fell an old oak in three swings. Our Woodcutters need thirty.") },
			{ "No one in the land hauls in a catch like you. Save us a few for the fire!", As("No one in the land hauls in a catch like you. Save a few for our Chef!") },
			{ "They say you've felled more trees than this whole village put together.", As("They say you've felled more trees than all our Woodcutters put together.") },
			{ "Word is the whole village could eat for a week off that one fish.", As("Word is half the city could eat for a week off that one fish.") },
			{ "Next time I cook, I'd love your verdict. Be gentle, though!", OrAs(Is(Profession.Baker, Profession.Chef), "Try the Chef's stew next time and give us your verdict. Be gentle, though!") },
			{ "Even a meadow boar catches us all once. Next time, it's roast pork for the village.", As("A boar catches every one of us once. Next time, it's roast pork for the Chef's table.") },
			{ "Word came that you fell. The village was worried about you.", As("Word came that you fell. Half the city was worried about you.") }
		};

		/// <summary>
		/// What's said in a city in place of the talk about an axe needing a new edge - the Smith never starts it, and the
		/// one it's said to sends it to the Smith, or is the Smith
		/// </summary>
		/// <param name="written">The talk as written for a village</param>
		/// <param name="speaker">The profession of the viking starting it</param>
		/// <param name="listener">The profession of the viking it's said to</param>
		/// <returns>The talk, or null when it isn't said</returns>
		private static string[] Axe(string[] written, Profession speaker, Profession listener)
		{
			if (speaker == Profession.Smith)
			{
				return(null);
			}
			if (listener == Profession.Smith)
			{
				return(new[] { "My axe needs a new edge.", "Bring it by the forge, {name}. I'll see to it." });
			}
			return(new[] { "My axe needs a new edge.", "Take it to the Smith, {name}. And don't haggle this time." });
		}

		/// <summary>
		/// A city version said in place of the village's by everyone
		/// </summary>
		/// <param name="lines">The city version's lines</param>
		/// <returns>The version</returns>
		private static Version As(params string[] lines)
		{
			return((string[] written, Profession speaker, Profession listener) => lines);
		}

		/// <summary>
		/// The village's line said as it is, but only by those it suits
		/// </summary>
		/// <param name="who">Whether it suits the professions of the viking saying it and the one it talks with</param>
		/// <returns>The version</returns>
		private static Version Only(Func<Profession, Profession, bool> who)
		{
			return((string[] written, Profession speaker, Profession listener) => (who(speaker, listener) ? written : null));
		}

		/// <summary>
		/// A city version said in place of the village's, but only by those it suits
		/// </summary>
		/// <param name="who">Whether it suits the professions of the viking saying it and the one it talks with</param>
		/// <param name="lines">The city version's lines</param>
		/// <returns>The version</returns>
		private static Version OnlyAs(Func<Profession, Profession, bool> who, params string[] lines)
		{
			return((string[] written, Profession speaker, Profession listener) => (who(speaker, listener) ? lines : null));
		}

		/// <summary>
		/// The village's line said as it is by those it suits, and a city version by everyone else
		/// </summary>
		/// <param name="who">Whether the village's line suits the professions of the viking saying it and the one it
		/// talks with</param>
		/// <param name="lines">The city version's lines</param>
		/// <returns>The version</returns>
		private static Version OrAs(Func<Profession, Profession, bool> who, params string[] lines)
		{
			return((string[] written, Profession speaker, Profession listener) => (who(speaker, listener) ? written : lines));
		}

		/// <summary>
		/// Checks whether the viking saying a line has one of some professions
		/// </summary>
		/// <param name="professions">The professions</param>
		/// <returns>The check</returns>
		private static Func<Profession, Profession, bool> Is(params Profession[] professions)
		{
			return((Profession speaker, Profession listener) => (Array.IndexOf(professions, speaker) >= 0));
		}

		/// <summary>
		/// Checks whether the viking saying a line doesn't have a profession
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>The check</returns>
		private static Func<Profession, Profession, bool> Not(Profession profession)
		{
			return((Profession speaker, Profession listener) => (speaker != profession));
		}

		/// <summary>
		/// Checks whether the viking a talk is said to has one of some professions
		/// </summary>
		/// <param name="professions">The professions</param>
		/// <returns>The check</returns>
		private static Func<Profession, Profession, bool> Hears(params Profession[] professions)
		{
			return((Profession speaker, Profession listener) => (Array.IndexOf(professions, listener) >= 0));
		}

		/// <summary>
		/// Works out what's said in place of a line or talk - its city version in a city, or as it's written
		/// </summary>
		/// <param name="written">The line, or the talk's lines, as written for a village</param>
		/// <param name="key">The line, or the talk's first line</param>
		/// <param name="city">Whether it's said in a city</param>
		/// <param name="speaker">The profession of the viking saying it or starting the talk</param>
		/// <param name="listener">The profession of the viking it talks with, or None</param>
		/// <returns>The lines to say, or null when it isn't said there</returns>
		internal static string[] For(string[] written, string key, bool city, Profession speaker, Profession listener)
		{
			if (!city || written == null || key == null || !Versions.TryGetValue(key, out Version version))
			{
				return(written);
			}
			return(version(written, speaker, listener));
		}

		/// <summary>
		/// Lists what can be said in a place out of what could be picked - all of it outside a city, and all of it when
		/// none of it can be said there
		/// </summary>
		/// <typeparam name="T">What's picked from - a line, a talk, or anything else, which is always left in</typeparam>
		/// <param name="options">What could be said</param>
		/// <param name="key">The line each starts with</param>
		/// <param name="place">Where it's said</param>
		/// <returns>What can be said</returns>
		internal static List<T> Fitting<T>(IList<T> options, Func<T, string> key, Place place)
		{
			List<T> all = new List<T>(options);
			if (!place.City)
			{
				return(all);
			}
			List<T> fitting = all.FindAll((T option) => (Lines(option) == null || For(Lines(option), key(option), true, place.Speaker, place.Listener) != null));
			return(((fitting.Count > 0) ? fitting : all));
		}

		/// <summary>
		/// Gets what's said in a place in place of what was picked - its city version in a city, or as it is
		/// </summary>
		/// <typeparam name="T">What was picked - a line, a talk, or anything else, which is said as it is</typeparam>
		/// <param name="option">What was picked</param>
		/// <param name="key">The line it starts with</param>
		/// <param name="place">Where it's said</param>
		/// <returns>What's said</returns>
		internal static T Placed<T>(T option, Func<T, string> key, Place place)
		{
			string[] lines = Lines(option);
			if (!place.City || lines == null)
			{
				return(option);
			}
			string[] said = For(lines, key(option), true, place.Speaker, place.Listener);
			if (said == null || said.Length == 0)
			{
				return(option);
			}
			if (option is string)
			{
				return((T)(object)said[0]);
			}
			return((T)(object)said);
		}

		/// <summary>
		/// Gets the lines of something picked - a line on its own, or a talk's
		/// </summary>
		/// <typeparam name="T">What was picked</typeparam>
		/// <param name="option">What was picked</param>
		/// <returns>Its lines, or null when it's neither a line nor a talk</returns>
		private static string[] Lines<T>(T option)
		{
			if (option is string line)
			{
				return(new[] { line });
			}
			return(option as string[]);
		}

		/// <summary>
		/// Gets what's said in a city in place of each of some lines, leaving out those that aren't said there, for
		/// what an envoy's Dvergr say to a player near them (see EnvoyLife.Chat)
		/// </summary>
		/// <param name="lines">The lines as written for a village</param>
		/// <param name="city">Whether they're said in a city</param>
		/// <returns>The lines</returns>
		internal static string[] All(string[] lines, bool city)
		{
			if (!city)
			{
				return(lines);
			}
			List<string> said = new List<string>();
			foreach (string line in lines)
			{
				string[] version = For(new[] { line }, line, true, Profession.None, Profession.None);
				if (version != null && version.Length > 0)
				{
					said.Add(version[0]);
				}
			}
			return(said.ToArray());
		}

		/// <summary>
		/// Gets what a viking says in place of a line where it is - the line's city version in a city
		/// </summary>
		/// <param name="line">The line as written for a village</param>
		/// <param name="speaker">The viking saying it, or null</param>
		/// <returns>The line to say, or null when it doesn't say it there</returns>
		internal static string Said(string line, Character speaker)
		{
			Place place = Of(speaker, null);
			string[] said = For(new[] { line }, line, place.City, place.Speaker, place.Listener);
			return(((said != null && said.Length > 0) ? said[0] : null));
		}

		/// <summary>
		/// Works out where a viking says something - in a city when it's one of a city's or stands in one, with its
		/// profession and that of the viking it talks with there
		/// </summary>
		/// <param name="speaker">The viking saying it, or null</param>
		/// <param name="listener">The viking it talks with, or null</param>
		/// <returns>Where it's said - outside a city for no viking</returns>
		internal static Place Of(Character speaker, Character listener)
		{
			Place place = new Place();
			ZDO zdo = ZdoOf(speaker);
			if (zdo == null)
			{
				return(place);
			}
			place.City = (CityFolk.IsTownsfolk(zdo) || InCity(speaker.transform.position));
			if (place.City)
			{
				place.Speaker = CityProfessions.Of(zdo);
				place.Listener = CityProfessions.Of(ZdoOf(listener));
			}
			return(place);
		}

		/// <summary>
		/// Gets a viking's ZDO
		/// </summary>
		/// <param name="viking">The viking, or null</param>
		/// <returns>Its ZDO, or null when it has none</returns>
		private static ZDO ZdoOf(Character viking)
		{
			if (viking == null || viking.m_nview == null || !viking.m_nview.IsValid())
			{
				return(null);
			}
			return(viking.m_nview.GetZDO());
		}

		/// <summary>
		/// Checks whether a point is in a city - the village it belongs to is one
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private static bool InCity(Vector3 point)
		{
			Village village = Village.Find(point);
			return(village != null && village.IsCity());
		}
	}
}
