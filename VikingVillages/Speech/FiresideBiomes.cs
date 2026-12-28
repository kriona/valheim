using System;

namespace VikingVillages
{
	/// <summary>
	/// Which stories a village tells by its fire, by its biome (see VillageCooking.VillageBiome) - the same number for
	/// each biome the world places villages in, so a player hears others as they travel on. DIALOG.md's Stories by Biome
	/// lists them by name
	/// </summary>
	internal static class FiresideBiomes
	{
		/// <summary>
		/// The first line of each story a biome's villages tell, by VikingGear's order
		/// </summary>
		internal static readonly string[][] Stories =
		{
			// Meadows - arriving in Valheim, Eikthyr, boars, Hildir, farms, fields and the first of everything
			new[]
			{
				"Do you know why Oden sent us here?",
				"Do you remember how you got here? I do.",
				"Do you know how {village} began?",
				"Do you know where the first people came from?",
				"When I was small, a thunderstorm came out of a clear sky.",
				"Fine. I'll tell the one about the boar.",
				"Have you met Hildir? She sells the finest clothes in the land.",
				"Have I told you about the time Thor went fishing?",
				"Thor's chariot is pulled by two goats, and when he's hungry, he eats them.",
				"Thor once lost his hammer. Smashed to pieces right in front of him.",
				"Thor came to the world of men once, and his new friends took him to a little inn.",
				"Every morning, Oden sends his two ravens out over the whole world.",
				"The gods stay young by eating golden apples kept by the goddess Idunn.",
				"Heimdall keeps watch at the end of the rainbow bridge into Asgard.",
				"Not everyone who falls in battle goes to Valhalla, you know.",
				"Night rides across the sky on a black horse named Hrimfaxi.",
				"Nott, the Night, had three children. You know two of them.",
				"There was once a man so proud of his children he named them after the sun and the moon.",
				"Three brothers once found three women by a lake, with swan cloaks lying beside them."
			},
			// Black Forest - the Elder, trolls, greydwarfs, Haldor, dwarves and their forges, and the world tree
			new[]
			{
				"In the Black Forest lives a tree older than all the others.",
				"There was once a troll who saw a Viking in a fine hat and wanted one.",
				"A greydwarf once fell in love with a stone.",
				"Have you ever wondered where Haldor gets his wares?",
				"Look up, past the smoke. See that great shadow across the stars?",
				"At the foot of the world tree, beside the well of fate, live three women.",
				"There's an eagle at the top of the world tree, and a dragon named Nidhögg gnawing its roots.",
				"Oden wanted to know the runes, but they don't show themselves to just anyone.",
				"Oden wasn't always wise, you know.",
				"Loki once cut off all the golden hair of Sif, Thor's wife, just for mischief.",
				"Have you ever noticed how short the handle on Thor's hammer is?",
				"A dwarf named Alviss once came to marry Thor's daughter Thrud.",
				"Loki once killed an otter by a river. It was a farmer's son, in otter shape.",
				"Two dwarves once brewed mead from honey and the blood of Kvasir, the wisest of men.",
				"When two families of gods made peace, they all spat into one big bowl.",
				"Frigg made everything swear never to hurt her son Baldr, the brightest of the gods.",
				"Frigg, Oden's wife, never works alone. She has goddesses to help her.",
				"Frigg, Oden's wife, was as good with a blade as any warrior in Asgard.",
				"Everyone tells how the world ends. Not many tell what comes after."
			},
			// Swamp - Bonemass, the Bog Witch, draugr, Hel and the dead, poison, snakes and the drowned
			new[]
			{
				"Deep in the swamp, where the water's thickest, something big lives.",
				"A woman from my old village went into the swamp for iron and never came home.",
				"I went to the Bog Witch once, for something to help me sleep.",
				"The Bog Witch doesn't keep a dog or a cat. She keeps a broom.",
				"Out on the open sea, we found an island no map had on it.",
				"Never let anyone go to their grave with their nails uncut.",
				"Never sail without a bit of gold on you.",
				"After Loki's cruelest trick, the gods hunted him down. He hid in a river as a salmon.",
				"Loki had three children with a giantess named Angrboda.",
				"Loki's died more times than I can count.",
				"When Thor and Loki were boys, Thor loved snakes.",
				"Everyone knows Thor is Oden's son. Not many know he had a daughter first.",
				"Once Oden was gone, Hel came home.",
				"Hel had a wolf bigger than a house, and it fought at her side.",
				"They say the valkyries once rode out together, a whole host of them, to stop Hel.",
				"When Oden's son Baldr died, they laid him on his ship to burn.",
				"Oden's son Baldr was killed by his blind brother Hod, who never meant to do it.",
				"When the gods made peace with the Vanir, another family of gods, they traded hostages.",
				"If you're ever badly hurt, pray to Eir. She's the best healer among the gods."
			},
			// Mountains - Moder, drakes and dragons, wolves, silver, snow and the giants
			new[]
			{
				"Up on the highest peaks lives the mother of all drakes.",
				"Astrid went up the mountain alone to bring back silver.",
				"Up on the highest peaks, the air's so thin you can hear other worlds.",
				"My grandfather kept a wolf pup he found in the snow.",
				"The gods raised a wolf pup named Fenrir, and he grew so big they grew afraid.",
				"At the end of the world, the wolf Fenrir will swallow Oden whole.",
				"Ever wonder why the sun never stops moving?",
				"When the snow's deep, pray to Ull.",
				"The giantess Skadi once marched on the gods in full armor. They'd killed her father.",
				"Before anything, there was only ice and fire, and the gap between them.",
				"After a war with the frost giants, Oden found a baby left alone in a cold temple.",
				"The giant Hrungnir had a heart of stone, and fought Thor with a huge whetstone.",
				"Thor once visited Utgard, the giants' hall, and its king set him three tests.",
				"Thor has two servants, a sister and brother named Roskva and Thjalfi.",
				"A giant named Thrym stole Thor's hammer, and would only give it back for Freyja's hand.",
				"A builder offered to wall Asgard in one winter. His price? Freyja, the sun and the moon.",
				"Freyr once sat in Oden's high seat, which sees all worlds, and spotted the giantess Gerd.",
				"The dragon Fafnir lay on his gold for years, until a young man named Sigurd came for him.",
				"There was once a valkyrie who disobeyed Oden, and gave the victory to the wrong king."
			},
			// Plains - Yagluth, plowing and weaving, feasts, battles, long voyages, and the lands and the end ahead
			new[]
			{
				"Out on the Plains lies what's left of a king called Yagluth.",
				"Deep under the Mistlands, in an old Dvergr fortress, the seekers have a queen.",
				"Have you seen a Himminafl? An atgeir from the Mistlands.",
				"Far to the south, in the burning lands, lives a great green dragon.",
				"There's a sword in the old songs called Dyrnwyn.",
				"Not every valkyrie makes it home.",
				"Far to the south, past the sea, the land is burning.",
				"Hel couldn't be beaten in Asgard. The land itself made her stronger.",
				"Do you know how you leave Valheim?",
				"When Oden's time came, his sons found him on a cliff by the sea, in the world of men.",
				"On my first voyage, the water went still. Too still.",
				"A traveling woman once pleased King Gylfi so well, he made her a promise.",
				"On the morning of a great battle, a man saw twelve riders go into a hut, and peeked in.",
				"Have you ever wondered what valkyrie means? Chooser of the slain.",
				"They say Oden once grew so angry with Thor that he threw him down to the world of men.",
				"Thor and Loki had a trick for getting past guards.",
				"Aegir, the giant of the sea, once threw a feast for all the gods in his hall.",
				"Bragi is the god of poetry, and they say runes are carved on his tongue.",
				"Oden has a favorite place to drink, and it isn't Valhalla."
			}
		};

		/// <summary>
		/// Checks whether a biome's villages tell a story - the biome's own, or every one in a village a player started in
		/// a biome harder than those the world places villages in
		/// </summary>
		/// <param name="first">The story's first line</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True when they do</returns>
		internal static bool Tells(string first, int biome)
		{
			return(biome < 0 || biome >= Stories.Length || Array.IndexOf(Stories[biome], first) >= 0);
		}
	}
}
