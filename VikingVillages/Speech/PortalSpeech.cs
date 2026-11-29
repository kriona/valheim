using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a viking says walking past a portal in its village - about the biome it leads to, and now and then about the
	/// village on the other side of the village's own portal by name - and what one near a portal says as someone comes
	/// through it (see PortalRemarks and PortalArrivals)
	/// </summary>
	/// <remarks>
	/// "{biome}" is the biome the portal leads to, with "the" before it (see VillagePortalSpeech.BiomeName), so no line
	/// starts with it, "{linked}" the village on its other side and "{player}" the player coming through. Every line here
	/// is listed in the mod's DIALOG.md, which changes along with them
	/// </remarks>
	internal static class PortalSpeech
	{
		/// <summary>
		/// The tokens the biome, the village on the other side and the player coming through are filled in at
		/// </summary>
		internal const string BiomeToken = "{biome}";
		internal const string LinkedToken = "{linked}";
		internal const string PlayerToken = "{player}";

		/// <summary>
		/// How likely a viking walking past its village's own portal talks about the village on its other side by name,
		/// when it has one, rather than the biome it leads to
		/// </summary>
		internal const float LinkedChance = 0.4f;

		/// <summary>
		/// How likely a viking walking past a portal says a line about the biome it leads to rather than one any portal
		/// gets, when that biome has lines of its own
		/// </summary>
		internal const float BiomeChance = 0.6f;

		/// <summary>
		/// What a viking says walking past any portal
		/// </summary>
		internal static readonly string[] WalkLines =
		{
			"That portal goes to {biome}, if anyone's asking.",
			"One step through there and you're in {biome}. Strange magic.",
			"I'll never get used to that hum. All the way to {biome}, they say.",
			"Who'd have thought you could walk to {biome} in a single step?"
		};

		/// <summary>
		/// What a viking says walking past a portal that leads somewhere else in the biome it stands in
		/// </summary>
		internal static readonly string[] SameBiomeLines =
		{
			"That portal only goes to another corner of {biome}. Saves a long walk, though.",
			"More of {biome} through there. Handy, if you're in a hurry."
		};

		/// <summary>
		/// What a viking says walking past a portal, by the biome it leads to
		/// </summary>
		internal static readonly Dictionary<Heightmap.Biome, string[]> BiomeLines = new Dictionary<Heightmap.Biome, string[]>
		{
			{ Heightmap.Biome.Meadows, new[] { "Through there it's the Meadows. Green grass and fat boars.", "That one goes to the Meadows. I miss the quiet sometimes." } },
			{ Heightmap.Biome.BlackForest, new[] { "That portal opens into the Black Forest. Mind the greydwarfs.", "Pine needles and trolls on the other side of that one." } },
			{ Heightmap.Biome.Swamp, new[] { "Mud and draugr on the other side of that one.", "A portal to the Swamp? The smell's bad enough from here." } },
			{ Heightmap.Biome.Mountain, new[] { "Pack a warm cloak if you're going through that one. It's the Mountains.", "Snow and wolves through there." } },
			{ Heightmap.Biome.Plains, new[] { "That one opens on the Plains. Watch for fulings - and the flies.", "Sun and lox on the other side of that portal." } },
			{ Heightmap.Biome.Mistlands, new[] { "That portal goes into the Mistlands. You can't see your own hand out there.", "Mist on the other side of that one. And worse things in it." } },
			{ Heightmap.Biome.AshLands, new[] { "Through there it's the Ashlands. Everything's on fire.", "Smell that? That's the Ashlands, coming through the portal." } },
			{ Heightmap.Biome.DeepNorth, new[] { "That one goes to the Deep North. Bring every fur you own.", "Cold air comes off that portal. It's the Deep North through there." } },
			{ Heightmap.Biome.Ocean, new[] { "That portal opens out at sea. I hope there's a boat on the other side." } }
		};

		/// <summary>
		/// What a viking says walking past its village's own portal about the village on the other side, by name
		/// </summary>
		internal static readonly string[] LinkedLines =
		{
			"Through there to {linked}. Give them our greetings if you go.",
			"That portal goes all the way to {linked}, out in {biome}.",
			"Strange to think {linked} is just the other side of that.",
			"Someone should check on {linked}. It's only a step away."
		};

		/// <summary>
		/// What a viking near a portal says as a player it knows comes through, as a stranger does, and as vikings do
		/// </summary>
		internal static readonly string[] KnownArrivalLines =
		{
			"{player}! Back through the portal, are you?",
			"Look who came through the portal - {player}!",
			"Welcome back, {player}. How was the other side?"
		};

		internal static readonly string[] StrangerArrivalLines =
		{
			"Someone's come through the portal!",
			"A traveler, out of the portal!",
			"Who's that, coming out of the portal?"
		};

		internal static readonly string[] VikingArrivalLines =
		{
			"Folk coming through the portal! Make room!",
			"Visitors, out of the portal!",
			"Someone's come through the portal - Vikings, by the look of them!"
		};

		/// <summary>
		/// Picks what a viking says walking past a portal
		/// </summary>
		/// <param name="biome">The biome the portal leads to</param>
		/// <param name="here">The biome the portal stands in</param>
		/// <param name="linked">The village on the other side of the village's own portal, or "" for any other portal or
		/// one whose village has no name (see VillagePortals.Linked)</param>
		/// <param name="kindRoll">A random number from 0 to 1, picking what kind of line it says</param>
		/// <param name="roll">A random number from 0 to 1, picking the line</param>
		/// <returns>The line, filled in</returns>
		internal static string WalkBy(Heightmap.Biome biome, Heightmap.Biome here, string linked, float kindRoll, float roll)
		{
			string[] lines = WalkLines;
			if (linked.Length > 0 && kindRoll < LinkedChance)
			{
				lines = LinkedLines;
			}
			else if (biome == here)
			{
				lines = SameBiomeLines;
			}
			else if (BiomeLines.TryGetValue(biome, out string[] own) && kindRoll < BiomeChance)
			{
				lines = own;
			}
			return(Fill(Pick(lines, roll), VillagePortalSpeech.BiomeName(biome), linked, ""));
		}

		/// <summary>
		/// Picks what a viking near a portal says as someone comes through it
		/// </summary>
		/// <param name="vikings">Whether vikings came through, rather than a player</param>
		/// <param name="player">The player's name when the viking knows them, or ""</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The line, filled in</returns>
		internal static string Arrival(bool vikings, string player, float roll)
		{
			if (vikings)
			{
				return(Pick(VikingArrivalLines, roll));
			}
			if (player.Length == 0)
			{
				return(Pick(StrangerArrivalLines, roll));
			}
			return(Fill(Pick(KnownArrivalLines, roll), "", "", player));
		}

		/// <summary>
		/// Fills in a line's biome, and then the village or the player, as no line names both - the name last, so a
		/// name that reads like a token is said as it was given
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="biome">The biome, with "the" before it</param>
		/// <param name="linked">The village on the other side</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line, filled in</returns>
		internal static string Fill(string line, string biome, string linked, string player)
		{
			line = line.Replace(BiomeToken, biome);
			return((line.Contains(LinkedToken) ? line.Replace(LinkedToken, linked) : line.Replace(PlayerToken, player)));
		}

		/// <summary>
		/// Picks one of a list by a roll, leaving out the viking's last line when there are others (see LineMemory)
		/// </summary>
		/// <param name="lines">The list</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The one picked</returns>
		private static string Pick(string[] lines, float roll)
		{
			List<string> fresh = LineMemory.Unrepeated(lines, (string line) => line, LineMemory.Last(VikingSpeech.Speaker));
			string picked = fresh[Mathf.Clamp(Mathf.FloorToInt(roll * fresh.Count), 0, fresh.Count - 1)];
			LineMemory.Picked(VikingSpeech.Speaker, picked);
			return(picked);
		}
	}
}
