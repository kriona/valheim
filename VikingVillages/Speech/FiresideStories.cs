using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The stories a viking tells at its village's fire - Norse myths, the game's own lore, tales of its own, a few nods
	/// to the films' Thor and Loki and, in a village named Arendelle, the tales of Frozen - each a few lines it says in
	/// turn, with the comments those listening say once it's over, and the lines said around one (see
	/// FiresideSpeech.TryStory). A story about the teller's own adventures, and a comment about fighting, is in
	/// NPCSpeech.PCOnlyLines by its first line, so NPC vikings never tell or say it. FiresideBiomes has which biome's
	/// villages tell each
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them
	/// </remarks>
	internal static class FiresideStories
	{
		/// <summary>
		/// One way of telling a story - its lines, said in turn by the one telling it, the comments of its own those
		/// listening say once it's over, and whether the GeneralComments fit it, which they don't for one told by the
		/// one it happened to
		/// </summary>
		internal sealed class Telling
		{
			public readonly string[] Lines;
			public readonly string[] Comments;
			public readonly bool General;

			/// <summary>
			/// Makes a telling
			/// </summary>
			/// <param name="lines">Its lines, in turn</param>
			/// <param name="comments">The comments of its own</param>
			/// <param name="general">Whether the GeneralComments fit it</param>
			public Telling(string[] lines, string[] comments, bool general)
			{
				Lines = lines;
				Comments = comments;
				General = general;
			}
		}

		/// <summary>
		/// A story - its lines and comments as anyone tells it, and optionally the village it's only told in, the first
		/// names of the vikings named after those in it, who tell it only in their own words and comment on it only as
		/// themselves (see InvolvedComments), those own words by first name, a comment one of them always says, by first
		/// name, and the comments said in place of the story's own at a fire in the swamp, by the comment each replaces
		/// </summary>
		internal sealed class Story
		{
			public readonly string[] Lines;
			public readonly string[] Comments;
			public readonly Telling Told;
			public string Village;
			public string[] Involved = NoNames;
			public Dictionary<string, Telling> Tellings;
			public Dictionary<string, string> Namesakes;
			public Dictionary<string, string> InSwamp;

			/// <summary>
			/// Makes a story
			/// </summary>
			/// <param name="lines">Its lines, in turn, as anyone tells it</param>
			/// <param name="comments">The comments of its own</param>
			public Story(string[] lines, string[] comments)
			{
				Lines = lines;
				Comments = comments;
				Told = new Telling(lines, comments, true);
			}
		}

		/// <summary>
		/// How many of the stories told in a village it remembers, so none of them is told again until they're forgotten
		/// </summary>
		internal const int LatelyMost = 12;

		/// <summary>
		/// How likely a comment is one of the story's own rather than one of the GeneralComments
		/// </summary>
		internal const float OwnCommentChance = 0.75f;

		/// <summary>
		/// Where the village's name goes in a story, and what's said in its place for a village with no name
		/// </summary>
		private const string VillageToken = "{village}";
		private const string NoVillageName = "this village";

		/// <summary>
		/// The village the Frozen stories are told in, and the first names of the vikings named after its folk
		/// </summary>
		private const string Arendelle = "Arendelle";
		private const string Elsa = "Elsa";
		private const string Anna = "Anna";
		private const string Kristoff = "Kristoff";
		private const string Olaf = "Olaf";
		private const string Hans = "Hans";

		/// <summary>
		/// What a viking named Hans or Olaf always says once a Frozen story about the one they share a name with is over
		/// </summary>
		private const string DifferentHans = "That wasn't me, that was a different Hans.";
		private const string DifferentOlaf = "Must be a different Olaf.";

		/// <summary>
		/// No names, or comments
		/// </summary>
		private static readonly string[] NoNames = new string[0];

		/// <summary>
		/// Every story
		/// </summary>
		internal static readonly Story[] All =
		{
			new Story(new[]
			{
				"Have I told you about the time Thor went fishing?",
				"He sailed far out to sea with a giant called Hymir, and an ox's head for bait.",
				"Something bit. Something big. The whole sea rose up.",
				"It was Jormungandr, the serpent that circles the world, glaring up at him.",
				"Thor raised his hammer, and Hymir cut the line in fright.",
				"So the serpent's still down there. Mind that the next time you sail."
			}, new[] { "I'm never sailing out of sight of land again.", "That giant should have held his nerve.", "Cut the line? I'd have cut the serpent." }),
			new Story(new[]
			{
				"Loki once cut off all the golden hair of Sif, Thor's wife, just for mischief.",
				"Thor was going to break every bone in Loki's body, so Loki ran to the dwarves.",
				"They spun Sif new hair of real gold, and made Oden a spear and Freyr a ship besides.",
				"Then Loki bet his head no one could do better. Two dwarf brothers made Thor's hammer, and won.",
				"'Take my head,' said Loki, 'but don't touch my neck.' So they sewed his lips shut instead."
			}, new[] { "His head but not his neck. I'm using that.", "Poor Sif.", "Serves him right." }),
			new Story(new[]
			{
				"Do you know why Oden sent us here?",
				"Long ago he locked his worst enemies away in this tenth world. The Forsaken.",
				"But no prison stays shut forever. They grew strong again.",
				"So he sends the bravest of the dead here to finish them, one by one.",
				"And whoever does earns a seat in Valhalla."
			}, new[] { "Is that why the raven keeps following me around?", "I'm in no hurry for Valhalla. I like it here.", "Then we'd better get to it." }),
			new Story(new[]
			{
				"When I was small, a thunderstorm came out of a clear sky.",
				"My aunt grabbed my hand and pulled me under a cart.",
				"Through the rain I saw it. A stag, its antlers crackling with lightning.",
				"It looked right at me. Then it was gone, and so was the storm.",
				"My aunt said I'd been blessed. I still flinch at thunder."
			}, new[] { "Eikthyr. Had to be.", "I'd have hidden under the cart too.", "Blessed or not, you turned out fine." }),
			new Story(new[]
			{
				"There was once a troll who saw a Viking in a fine hat and wanted one.",
				"So he pulled the roof off a house and wore that.",
				"It kept slipping over his eyes, so he walked into a tree.",
				"Then another tree. Then the whole forest.",
				"And that's why the Black Forest is so full of fallen logs."
			}, new[] { "That's not true. ...Is that true?", "I'll never look at a troll the same way.", "A roof is a kind of hat, I suppose." }),
			new Story(new[]
			{
				"A woman from my old village went into the swamp for iron and never came home.",
				"A year later, on a foggy night, someone knocked at her door.",
				"Her brother opened it. There she stood, green and dripping.",
				"'I found the iron,' she said, and held out a rusty scrap.",
				"Then she walked back into the fog. In the morning the scrap was still wet."
			}, new[] { "Why would you tell that one at night?", "I'm not going near the swamp again.", "Did anyone check if the iron was any good?" })
			{
				InSwamp = new Dictionary<string, string> { { "I'm not going near the swamp again.", "And here we are, living right in the middle of it." } }
			},
			new Story(new[]
			{
				"Have you ever wondered where Haldor gets his wares?",
				"I followed him once. He walked into the forest and sat down on a stump.",
				"And then he just sat there. All night.",
				"In the morning his sacks were full, and he hadn't moved.",
				"I asked him how. He sold me a fishing rod and wouldn't say."
			}, new[] { "I bought that same rod.", "He never blinks, either. Have you noticed?", "Some things are better left unknown.", "Ask his lox, Halstein. It sees everything." }),
			new Story(new[]
			{
				"Fine. I'll tell the one about the boar.",
				"There was a boar who thought he was a wolf.",
				"Every night he howled at the moon. It came out as a squeal.",
				"The wolves laughed so hard they forgot to eat him.",
				"He lived to be the oldest boar in the Meadows. Laughter's a kind of armor."
			}, new[] { "Not the boar again!", "Every time. Every single time.", "I like the boar." }),
			new Story(new[]
			{
				"Oden wasn't always wise, you know.",
				"He went to the well of Mimir, where all the world's wisdom lies at the bottom.",
				"Mimir wanted a price for a drink. Oden took out his own eye and dropped it in.",
				"He drank, and he's been the wisest of the gods ever since.",
				"So when a lesson costs you dearly, remember what his cost."
			}, new[] { "I'd rather stay foolish, thanks.", "Did he ever get the eye back?", "That's a steep price for a drink." }),
			new Story(new[]
			{
				"My grandfather kept a wolf pup he found in the snow.",
				"Everyone said he was mad. 'It'll turn on you,' they said.",
				"One winter he fell through the ice on the lake.",
				"That wolf dragged him out by the collar and lay on him until he was warm.",
				"It walked beside him the rest of his days. Never once turned."
			}, new[] { "I want a wolf.", "A good wolf is better than most people.", "Your grandfather sounds like a wise man." }),
			new Story(new[]
			{
				"Before anything, there was only ice and fire, and the gap between them.",
				"Where they met, the ice melted, and out of the drips came the giant Ymir.",
				"Oden and his brothers slew him, and built the world from his body.",
				"His bones are the mountains, his blood the sea, his skull the sky.",
				"So the next time you climb a mountain, say sorry to Ymir."
			}, new[] { "Sorry, Ymir.", "Then what's the swamp? No, don't tell me.", "I'll never look at the sea the same way." }),
			new Story(new[]
			{
				"Never let anyone go to their grave with their nails uncut.",
				"At the end of the world, a ship will break loose, carrying an army of giants.",
				"Naglfar, built from the nails of the dead. Every untrimmed nail helps finish it.",
				"So trim yours. Every one you cut puts off the end a little longer."
			}, new[] { "I'll do mine in the morning.", "That's the worst thing I've ever heard.", "Is that why you're always chewing yours?" }),
			new Story(new[]
			{
				"Look up, past the smoke. See that great shadow across the stars?",
				"That's no cloud. It's a branch.",
				"Yggdrasil, the world tree. Every world hangs from it, this one too.",
				"Its roots drink from the well of fate, and its branches reach past the sky.",
				"Whatever we do down here, we're all just living under its leaves."
			}, new[] { "I always thought that was a cloud.", "I hope nobody ever chops it.", "Makes our troubles feel small." }),
			new Story(new[]
			{
				"On my first voyage, the water went still. Too still.",
				"Then the sea opened beside us, and a serpent rose higher than the mast.",
				"I had only a harpoon. I threw it and held on.",
				"It dragged us halfway to the horizon before it tired.",
				"Best meat I ever ate. Worth every gray hair."
			}, new[] { "Your first voyage? I don't believe it.", "Next time, take me with you.", "I've heard that one gets bigger every time." }),
			new Story(new[]
			{
				"Far to the south, past the sea, the land is burning.",
				"They say the fire giant Surtr waits there with his kin.",
				"When the end of the world comes, he'll march north with a sword brighter than the sun.",
				"And everything from here to the mountains will burn.",
				"Until then, I'll take this little fire, thanks."
			}, new[] { "Well, that's cheerful.", "Pass the mead. I need it after that.", "Not tonight, Surtr." }),
			new Story(new[]
			{
				"Do you know how {village} began?",
				"Someone walked onto this very spot with nothing but a flint and a bad cough.",
				"They lit a fire, sat down and said, 'This'll do.'",
				"Someone else saw the smoke and came over. Then another.",
				"That's all a village is, really. A fire nobody let go out."
			}, new[] { "Who was it?", "I'll keep it lit, then.", "To whoever lit it." }),
			new Story(new[]
			{
				"A greydwarf once fell in love with a stone.",
				"Every morning, he brought it a pinecone.",
				"Every night, he sat beside it and told it about his day.",
				"The stone never said a word. He said it was a good listener.",
				"That's it. That's the story."
			}, new[] { "That's beautiful.", "That's not a story.", "Are you saying I don't listen?" }),
			new Story(new[]
			{
				"Astrid went up the mountain alone to bring back silver.",
				"Halfway up, a drake came screaming out of the snow.",
				"She had no bow, so she threw her axe. Missed.",
				"Then she threw her shield. Missed. Then she threw a snowball.",
				"Hit it right in the eye. It flew off crying, and she came home with the silver."
			}, new[] { "A snowball. Of course.", "I'm taking more snowballs next time.", "Astrid's my kind of Viking." }),
			new Story(new[]
			{
				"Thor once visited Utgard, the giants' hall, and its king set him three tests.",
				"He drank from a horn three times and barely lowered it.",
				"He tried to lift the king's cat, and got one paw off the floor.",
				"He wrestled the king's old nurse, and she brought him to one knee.",
				"The king owned up: the horn ran into the sea, the cat was the world serpent, the nurse old age.",
				"And that's why the tide goes out. It's how much of the sea Thor drank."
			}, new[] { "Nobody beats old age. Not even Thor.", "One paw off the world serpent is still something.", "I'd like to see that horn." }),
			new Story(new[]
			{
				"A giant named Thrym stole Thor's hammer, and would only give it back for Freyja's hand.",
				"Freyja refused so hard her necklace burst. So Thor put on a bridal veil and went instead.",
				"At the wedding feast he ate a whole ox and eight salmon, and drank three casks of mead.",
				"Loki, dressed as the maid, said the bride was so eager she hadn't eaten in eight nights.",
				"Then they laid the hammer in the bride's lap to bless her. That was the end of Thrym."
			}, new[] { "I'd have paid to see Thor in a veil.", "Eight salmon. I'm hungry just hearing it.", "Loki's quick, I'll give him that." }),
			new Story(new[]
			{
				"Frigg made everything swear never to hurt her son Baldr, the brightest of the gods.",
				"Fire, iron, stone, every beast. Everything but the mistletoe. It seemed too young to matter.",
				"So the gods threw things at Baldr for fun, and nothing hurt him.",
				"Then Loki gave Baldr's blind brother Hod a mistletoe dart, and guided his throw.",
				"Baldr died. Hel, queen of the dead, would give him back if the whole world wept for him.",
				"All wept but one giantess, Loki in disguise. That's why stones still weep as they thaw."
			}, new[] { "Always Loki.", "Poor Hod. He never knew.", "I'll never look at mistletoe the same way." }),
			new Story(new[]
			{
				"The gods raised a wolf pup named Fenrir, and he grew so big they grew afraid.",
				"He snapped every chain they made, so they asked the dwarves for help.",
				"The dwarves made a ribbon from a cat's footsteps, a mountain's roots and a fish's breath.",
				"Fenrir wouldn't wear it unless someone put a hand in his mouth. Only Tyr was brave enough.",
				"The ribbon held. Fenrir bit. And that's how Tyr lost his hand.",
				"That's also why cats walk silently and mountains have no roots. The dwarves used them up."
			}, new[] { "Poor Tyr.", "I'd have let someone else volunteer.", "A ribbon? I'd have laughed at it." }),
			new Story(new[]
			{
				"Two dwarves once brewed mead from honey and the blood of Kvasir, the wisest of men.",
				"One sip made you a poet. A giant named Suttung took it from them and hid it in a mountain.",
				"Oden had a hole bored through the rock and slithered in as a snake.",
				"Three nights he charmed the giant's daughter Gunnlod for three sips. He drank every drop.",
				"He flew home as an eagle with Suttung right behind, and spat it all into the gods' jars.",
				"A little came out the other end on the way. That's where bad poets get theirs."
			}, new[] { "That explains a lot of the songs I've heard.", "Which end did yours come from?", "Three sips, every drop. What a mouth." }),
			new Story(new[]
			{
				"A builder offered to wall Asgard in one winter. His price? Freyja, the sun and the moon.",
				"Loki talked the gods into it. But the builder's stallion Svadilfari did twice his work.",
				"Three days before summer it was nearly done, and the gods told Loki to fix it, or else.",
				"So Loki became a mare and pranced past the stallion. It chased him all night.",
				"No horse, no wall. And months later, Loki gave birth to a foal with eight legs.",
				"That foal was Sleipnir, Oden's horse, the best there is."
			}, new[] { "Loki gave birth? To a horse?", "Eight legs. Imagine shoeing that.", "Never make a bet with the gods." }),
			new Story(new[]
			{
				"The gods stay young by eating golden apples kept by the goddess Idunn.",
				"Once a giant named Thjazi caught Loki, and only let him go if he'd bring him Idunn.",
				"Loki lured her into the woods, and Thjazi grabbed her. Soon the gods went gray and stooped.",
				"So they made Loki fetch her. He flew in as a falcon and carried her home as a nut.",
				"Thjazi chased them as an eagle. The gods lit a fire by their wall, and he flew right into it.",
				"Oden threw Thjazi's eyes into the sky. They're still up there, two stars side by side."
			}, new[] { "Which two?", "I could use a golden apple.", "Loki breaks it, Loki fixes it. Every time." }),
			new Story(new[]
			{
				"The giantess Skadi once marched on the gods in full armor. They'd killed her father.",
				"To make peace they offered her a husband, but she had to choose him by his feet alone.",
				"They also had to make her laugh. Loki did it with a goat and a rope, and don't ask me more.",
				"She picked the finest feet, hoping for fair Baldr. They belonged to Njord, god of the sea.",
				"She loved the mountains, he loved the shore. She hated his gulls, he hated her wolves.",
				"In the end they lived apart. Some love is like that."
			}, new[] { "Choose by the feet? I'd have no chance.", "Mountains or sea. I couldn't pick either.", "What did Loki do with the goat?" }),
			new Story(new[]
			{
				"Thor's chariot is pulled by two goats, and when he's hungry, he eats them.",
				"Then he lays the bones on the hides, raises his hammer, and up they jump again.",
				"Once he stopped at a farm and shared the goats with the family.",
				"Their son cracked a leg bone to suck out the marrow.",
				"Next morning one goat limped. To make it right, the farmer gave Thor his son and daughter.",
				"So leave the bones alone at supper."
			}, new[] { "Two children for one goat's leg seems a lot.", "I want goats like that.", "So that's why my mother always said that." }),
			new Story(new[]
			{
				"After Loki's cruelest trick, the gods hunted him down. He hid in a river as a salmon.",
				"They caught him in a net. And it was Loki who invented the net, you know.",
				"They bound him under the earth, with a serpent above him dripping poison on his face.",
				"His wife Sigyn stays beside him, holding a bowl to catch it.",
				"But when she goes to empty it, the poison hits him, and he thrashes so hard the earth shakes.",
				"Every earthquake you've felt is Loki, waiting for Sigyn to come back."
			}, new[] { "Sigyn deserved better.", "Hard to feel sorry for him.", "Caught in his own net. Fitting." }),
			new Story(new[]
			{
				"Everyone tells how the world ends. Not many tell what comes after.",
				"When Ragnarok's done, the earth rises out of the sea again, green and new.",
				"Two people, Lif and Lifthrasir, hide in a wood through it all, living on morning dew.",
				"Before the wolf catches the sun, she has a daughter, who rides the sky in her place.",
				"Baldr, the brightest god, comes back from the dead, and fields grow that no one ever sowed.",
				"So even the end isn't the end. Remember that, on bad days."
			}, new[] { "That's a better ending than I expected.", "Fields no one sowed. I'd like that.", "I'll drink to what comes after." }),
			new Story(new[]
			{
				"Oden wanted to know the runes, but they don't show themselves to just anyone.",
				"So he hung himself on Yggdrasil, the world tree, pierced by a spear, for nine nights.",
				"No food, no drink, nobody to help him. Only the wind.",
				"On the ninth night he looked down, saw the runes, and snatched them up with a scream.",
				"Every rune carved since was paid for with those nine nights."
			}, new[] { "I'll never complain about learning again.", "Nine nights? I can't go one without mead.", "Worth it, I suppose." }),
			new Story(new[]
			{
				"The giant Hrungnir had a heart of stone, and fought Thor with a huge whetstone.",
				"They threw at the same time. The hammer smashed the whetstone, then Hrungnir's skull.",
				"But a shard stuck in Thor's head. A seeress named Groa sang spells to work it loose.",
				"Thor told her he'd carried her husband home, and thrown his frozen toe up as a star.",
				"She was so happy she forgot the rest of the spell. The shard's still in his head.",
				"So never toss a whetstone across the floor. It rattles the one in Thor's head."
			}, new[] { "Which star is the toe?", "I've got a headache just hearing it.", "She should have finished the song first." }),
			new Story(new[]
			{
				"A dwarf named Alviss once came to marry Thor's daughter Thrud.",
				"Thor said, 'Tell me what everything is called in every world, and she's yours.'",
				"So Alviss did. The earth, the sky, the moon, the wind, the sea. All night long.",
				"Thor kept asking, and Alviss was so busy showing off he never saw the sun coming up.",
				"The first ray hit him and he turned to stone. Thor never lifted his hammer."
			}, new[] { "Know when to stop talking. Good lesson.", "Thrud didn't get a say?", "The Dvergr in the mist would never fall for that." }),
			new Story(new[]
			{
				"There's an eagle at the top of the world tree, and a dragon named Nidhögg gnawing its roots.",
				"They've never met. They hate each other anyway.",
				"Because a squirrel named Ratatoskr runs up and down the trunk all day, carrying their insults.",
				"And I'd bet he makes each one a little worse on the way.",
				"Every village has one of those."
			}, new[] { "Are you looking at me?", "A squirrel. Of course it's a squirrel.", "I'd like to hear those insults.", "Isn't Nidhögg a sword?" }),
			new Story(new[]
			{
				"Ever wonder why the sun never stops moving?",
				"A wolf named Skoll chases her across the sky. Another, Hati, chases the moon.",
				"One day, at the end of everything, they'll catch them.",
				"So enjoy the daylight while you have it. She's running hard to give it to you."
			}, new[] { "I'll never curse a hot day again.", "Wolves again. It's always wolves.", "Run, sun, run." }),
			new Story(new[]
			{
				"Freyr once sat in Oden's high seat, which sees all worlds, and spotted the giantess Gerd.",
				"He fell so hard he couldn't eat, drink or sleep.",
				"His servant Skirnir offered to win her, but asked for Freyr's sword, which fights on its own.",
				"Freyr handed it over without a thought. And he got Gerd.",
				"Later he had to kill a giant with an antler, for want of that sword.",
				"And at the end of the world, he'll face the fire giant Surtr without it."
			}, new[] { "Was she worth it?", "Love makes fools of the gods too.", "I'll save him a good antler." }),
			new Story(new[]
			{
				"Loki once killed an otter by a river. It was a farmer's son, in otter shape.",
				"The farmer wanted its skin filled and covered with gold, or the gods would die.",
				"So Loki caught the dwarf Andvari, who lived as a pike, and took every bit of his gold.",
				"Andvari begged to keep one little ring. Loki took that too, and Andvari cursed it.",
				"Oden wanted the ring for himself, but one whisker still showed, so he had to give it up.",
				"Then the curse began. The farmer's son Fafnir killed his father for it, and became a dragon."
			}, new[] { "Cursed gold. Isn't it always?", "Leave the ring, Loki!", "So that's where Fafnir came from." }),
			new Story(new[]
			{
				"The dragon Fafnir lay on his gold for years, until a young man named Sigurd came for him.",
				"Sigurd dug a pit on the path Fafnir took to drink, and hid in it.",
				"When the dragon crawled over, he struck up from below. That was the end of Fafnir.",
				"His foster father asked him to roast the heart. Sigurd burned his finger and sucked it.",
				"Suddenly he understood the birds. They said his foster father meant to kill him.",
				"Which is why I always listen to the birds."
			}, new[] { "Burned his finger. Even heroes do it.", "What are the birds saying now?", "A pit. Clever." }),
			new Story(new[]
			{
				"Night rides across the sky on a black horse named Hrimfaxi.",
				"Foam drips from his bit as he goes. That's the dew on the grass every morning.",
				"Her son Day follows on Skinfaxi, whose mane lights up the whole sky.",
				"So when your feet get wet in the morning, that's just Night's horse, slobbering."
			}, new[] { "Lovely, right up to the slobber.", "I'll never walk barefoot at dawn again.", "I'll tell that one to the children." }),
			new Story(new[]
			{
				"I went to the Bog Witch once, for something to help me sleep.",
				"She gave me a tea that smelled like wet boots.",
				"I drank it and slept like a stone.",
				"I woke up three days later, in the wrong village.",
				"Still don't know how I got there. Best sleep of my life, though."
			}, new[] { "Which village?", "Do you have any left?", "Wet boots. I believe it." }),
			new Story(new[]
			{
				"Out on the open sea, we found an island no map had on it.",
				"No trees, no sand. Just rock, covered in barnacles as big as shields.",
				"We tied up the boat and set to with picks for the chitin.",
				"Then the island sighed. A long, deep sigh, right under our feet.",
				"It was a leviathan, and it was sinking. We barely made it back to the boat.",
				"So if you find an island that breathes, pick fast."
			}, new[] { "An island that breathes. I'd have jumped.", "Did you at least get the chitin?", "Poor thing just wanted a nap." }),
			new Story(new[]
			{
				"Do you remember how you got here? I do.",
				"I died back in the old world, and everything went dark.",
				"Then I woke up flying, carried by a valkyrie high over the trees.",
				"She flew me all the way here and dropped me on a ring of standing stones.",
				"No welcome from her, no farewell. The only welcome I got was from a raven."
			}, new[] { "Mine dropped me face first.", "I don't remember a thing. Lucky me.", "Hugin means well.", "Why did a valkyrie take us to Valheim? Why not the Bifrost?" }),
			new Story(new[]
			{
				"Have you met Hildir? She sells the finest clothes in the land.",
				"Once she had three chests full of her best things. Thieves took every one.",
				"One went into a burning tomb in the Black Forest, one into a cave in the mountains.",
				"And the last went into a tower out on the Plains.",
				"Her two lox keep her company while she waits for someone to bring her chests home."
			}, new[] { "I'd fetch them for a new hat.", "Who steals clothes?", "I hope she's got them back by now." }),
			new Story(new[]
			{
				"The Bog Witch doesn't keep a dog or a cat. She keeps a broom.",
				"Its name is Kvastur, and it gets about all on its own.",
				"It glows blue in the dark, like a marsh light with bristles.",
				"I watched it once from behind a tree. I swear it was sweeping her doorstep.",
				"Then it stopped, turned, and looked right at me. A broom. Looked at me.",
				"I left. Some friends are best left to their witch."
			}, new[] { "A broom that walks. I'm never sweeping again.", "Brooms don't have eyes. How did it look at you?", "A witch's best friend, they call it." }),
			new Story(new[]
			{
				"In the Black Forest lives a tree older than all the others.",
				"They call it the Elder, the Old Man of the Forest. The greydwarfs serve it.",
				"Get too close, and its roots tear up out of the ground at you.",
				"They say it only wakes when someone offers ancient seeds at its altar.",
				"Me, I leave the old trees alone. You never know which ones are listening."
			}, new[] { "I'll never sit under a fir tree again.", "Greydwarfs serve it? That explains a lot.", "Trees that listen. I don't like that." }),
			new Story(new[]
			{
				"Deep in the swamp, where the water's thickest, something big lives.",
				"Bonemass. A great heap of black muck and old bones, all moving as one.",
				"It breathes poison, and calls things up out of the muck to fight for it.",
				"Swords and arrows barely touch it. You need a club.",
				"So if you go, take a club and a strong stomach."
			}, new[] { "And something for your nose.", "I'll stay right here, thanks.", "Rotten things. Of course it's the swamp." }),
			new Story(new[]
			{
				"Up on the highest peaks lives the mother of all drakes.",
				"Moder, they call her. It means mother, and her breath is pure frost.",
				"They say every drake in the mountains is one of her children.",
				"She only comes down when someone lays her stolen eggs on her altar.",
				"Can you blame her for being angry? I would be."
			}, new[] { "I'd be angry too.", "Who steals a dragon's eggs?", "Remind me never to go egg hunting." }),
			new Story(new[]
			{
				"Out on the Plains lies what's left of a king called Yagluth.",
				"He was the great sorcerer of the fulings, the only one who wouldn't bend to Oden.",
				"So Oden tore him in half and threw him here. His crown's long gone.",
				"They say his soul was split up among the fulings, and it's in their totems still.",
				"Lay their totems on his altar, and the top half of him comes crawling back.",
				"Some kings should stay buried."
			}, new[] { "Half a king is still too much king.", "No legs, no crown, and still angry.", "The fulings can keep him." }),
			new Story(new[]
			{
				"Deep under the Mistlands, in an old Dvergr fortress, the seekers have a queen.",
				"They say she's the mother of them all.",
				"The Dvergr shut her in behind a great door, and scattered the key.",
				"And they left a warning: leave her be.",
				"Me, I'd leave that door shut."
			}, new[] { "A door that's sealed is sealed for a reason.", "Seekers have mothers? I didn't want to know that.", "I'd like a look, just a small one." }),
			new Story(new[]
			{
				"Far to the south, in the burning lands, lives a great green dragon.",
				"Fader, they call him. It means father.",
				"They say he was noble and proud once, until madness took him.",
				"Now he breathes fire, and calls burning rocks down out of the sky.",
				"He can't stand the sound of bells. Ring them at his altar, and he comes.",
				"Moder on the mountain is scary enough. I'm not meeting the father."
			}, new[] { "I'd rather meet Moder, and I don't want to meet Moder.", "Remind me never to ring a bell down there.", "Even dragons have fathers." }),
			new Story(new[]
			{
				"There's a sword in the old songs called Dyrnwyn.",
				"It was broken into three pieces and lost in the burning lands.",
				"Find all three and bring them to a forge, and it's whole again.",
				"They say its flames are fed by the memories of old warriors.",
				"I'd settle for a sword that doesn't rust."
			}, new[] { "A sword that burns. Don't sheathe it in anything you like.", "Three pieces. Someone wanted it lost.", "Mine rusts if I look at it wrong." }),
			new Story(new[]
			{
				"Have you seen a Himminafl? An atgeir from the Mistlands.",
				"The name means the strength of heaven.",
				"Every blow crackles with lightning, like a little piece of Thor.",
				"I held one once. My hair stood on end.",
				"I'd hate to hold it in a storm."
			}, new[] { "Your hair always stands on end.", "Thor wouldn't share.", "Lightning on a stick. What could go wrong?" }),
			new Story(new[]
			{
				"Not everyone who falls in battle goes to Valhalla, you know.",
				"Freyja chooses half of the fallen. Only the other half go to Oden.",
				"She takes hers to Fólkvangr, the field of the host, where her great hall stands.",
				"In Valhalla they fight every day. Nobody says what they do in Fólkvangr.",
				"I like to think it's quieter. So if you fall, don't be surprised if it's Freyja who comes."
			}, new[] { "Quieter sounds good to me.", "Does she pour better mead than Oden?", "I'd go wherever there's a seat by the fire." }),
			new Story(new[]
			{
				"Heimdall keeps watch at the end of the rainbow bridge into Asgard.",
				"He needs less sleep than a bird, and sees a hundred leagues, by night as well as day.",
				"He can hear the grass grow, and the wool growing on a sheep's back.",
				"When the end of the world comes, he'll blow his horn, and every god will hear it.",
				"So mind what you whisper. Somebody's always listening."
			}, new[] { "Imagine hearing the grass grow. I'd never sleep.", "Then he's heard everything I've said about him.", "Sounds like the night watch, only better at it.", "Why did a valkyrie take us to Valheim? Why not the Bifrost?" }),
			new Story(new[]
			{
				"Every morning, Oden sends his two ravens out over the whole world.",
				"Hugin is thought, and Munin is memory. They come back and tell him everything.",
				"Oden worries that one day Hugin won't come home.",
				"But he says he worries more for Munin.",
				"You can lose a thought and get by. Lose your memories, and what's left of you?"
			}, new[] { "That explains Hugin's advice, then. He's all thought.", "I lose thoughts all the time.", "Thought I can spare. Memory, not so much." }),
			new Story(new[]
			{
				"At the end of the world, the wolf Fenrir will swallow Oden whole.",
				"Then his son Vidar, the silent god, will avenge him.",
				"He'll plant one foot on the wolf's lower jaw, grab the upper, and tear them apart.",
				"His shoe is made of all the leather scraps folk have ever trimmed off.",
				"So when you trim leather for new shoes, throw the scraps away. They go to Vidar."
			}, new[] { "I've been keeping mine for patches.", "The quiet ones are always the strongest.", "Good thing he's got thick soles." }),
			new Story(new[]
			{
				"Oden's son Baldr was killed by his blind brother Hod, who never meant to do it.",
				"So Oden had another son, Vali, just to avenge him.",
				"He wouldn't wash his hands or comb his hair until it was done.",
				"He was one night old when he killed Hod and avenged his brother.",
				"And I can't get my nephew out of bed before noon."
			}, new[] { "Poor Hod. It wasn't even his fault.", "One night old? I believe it of a god.", "Not washing his hands, though." }),
			new Story(new[]
			{
				"Do you know where the first people came from?",
				"Oden and his brothers, Vili and Ve, found two pieces of driftwood by the sea.",
				"The first gave them breath and life. The second gave them wits and movement.",
				"And the third gave them faces, speech, hearing and sight.",
				"They named the woman Embla and the man Ask. Every one of us comes from them.",
				"So be kind to driftwood. It might be family."
			}, new[] { "That explains my uncle. Pure driftwood.", "I'll never burn driftwood again.", "Which of us got the most wits, I wonder." }),
			new Story(new[]
			{
				"When the gods made peace with the Vanir, another family of gods, they traded hostages.",
				"The gods sent tall, handsome Hoenir, with wise Mimir to give him advice.",
				"The Vanir made Hoenir a chief. Without Mimir, all he'd say was, 'Let others decide.'",
				"The Vanir felt cheated. So they cut off Mimir's head and sent it back.",
				"Oden kept the head alive with herbs and spells, and it still gives him advice."
			}, new[] { "Let others decide. I know a few like that.", "A talking head. Handy, I suppose.", "Poor Mimir did all the work." }),
			new Story(new[]
			{
				"When two families of gods made peace, they all spat into one big bowl.",
				"From that spit, they made a man named Kvasir, so wise he could answer any question.",
				"He wandered the world, teaching everyone he met.",
				"Then two dwarves killed him, and brewed his blood with honey into a mead.",
				"Whoever drinks it becomes a poet. So every poem is a little bit of Kvasir. And spit."
			}, new[] { "Spit? That's how you make a wise man?", "I'm never sharing a cup with you again.", "Explains why poets drool." }),
			new Story(new[]
			{
				"Bragi is the god of poetry, and they say runes are carved on his tongue.",
				"He's married to Idunn, who keeps the apples that keep the gods young.",
				"At a feast, folk would stand, raise Bragi's cup, and make a promise in front of everyone.",
				"Whatever you swear over Bragi's cup, you have to keep.",
				"So be careful what you promise after your third mead."
			}, new[] { "Too late. I promised to fix the fence.", "I swore I'd never drink again. Once.", "What did you promise last winter?" }),
			new Story(new[]
			{
				"When Oden's son Baldr died, they laid him on his ship to burn.",
				"His wife Nanna saw it, and her heart broke. She died right there on the shore.",
				"So they laid her beside him, and the fire took them both.",
				"Their son Forseti grew up to be the best judge among gods and men.",
				"Everyone who brings a quarrel to his hall of gold and silver leaves at peace.",
				"I wish he'd come and settle who gets the warm side of this fire."
			}, new[] { "Poor Nanna.", "There's no warm side. It's a fire.", "I'd bring him the one about who drank the last mead." }),
			new Story(new[]
			{
				"When the snow's deep, pray to Ull.",
				"He's a hunting god, the best archer there is, and nobody's faster on skis.",
				"His mother is Sif, Thor's wife, which makes Thor his stepfather.",
				"Folk used to swear their oaths on his ring.",
				"Me, I'd just ask him to teach me to stay upright on skis."
			}, new[] { "I'd ask him for snow that isn't so wet.", "Thor for a stepfather? Loud house.", "Skis. Planks that throw you down a hill." }),
			new Story(new[]
			{
				"Frigg, Oden's wife, never works alone. She has goddesses to help her.",
				"Fulla wears a band of gold in her hair, keeps Frigg's box and knows all her secrets.",
				"Hlin guards anyone Frigg wants kept safe.",
				"And Gna runs her errands, on a horse that rides through the air and over the sea.",
				"So if you need help, ask for it. Even a goddess does."
			}, new[] { "I'd like a horse like Gna's.", "Who keeps your secrets, then?", "Goddesses with helpers. And I can't get anyone to fetch water." }),
			new Story(new[]
			{
				"If you're ever badly hurt, pray to Eir. She's the best healer among the gods.",
				"And if you need good sense, pray to Snotra, the wisest and gentlest of the goddesses.",
				"They say that's why a wise woman or man is called snotr, after her.",
				"With a cut on your arm and a fool's idea in your head, you'd want them both."
			}, new[] { "I'd want Eir after a day in the swamp.", "Snotr. I'll start calling you that.", "I could use Snotra most days." }),
			new Story(new[]
			{
				"Oden has a favorite place to drink, and it isn't Valhalla.",
				"It's Sokkvabekk, where cool waves flow all around.",
				"There he and the goddess Saga drink from golden cups, every single day.",
				"Nobody knows what they talk about.",
				"My guess? They tell each other stories. Like we're doing."
			}, new[] { "Every day? I'd like that job.", "Golden cups. Ours are wooden.", "Then I'll drink to Saga." }),
			new Story(new[]
			{
				"A traveling woman once pleased King Gylfi so well, he made her a promise.",
				"She could have as much land as four oxen could plow in a day and a night.",
				"But she was the goddess Gefjon, and her four oxen were her own sons, by a giant.",
				"They plowed so deep they cut a whole piece of land free, and dragged it out to sea.",
				"That's how a whole island was made. And the hole they left filled up into a lake.",
				"So before you promise a stranger anything, ask who her children are."
			}, new[] { "Her sons were oxen? I have questions.", "That's what I call a hard day's plowing.", "Gylfi should have thought that through." }),
			new Story(new[]
			{
				"Nott, the Night, had three children. You know two of them.",
				"Her daughter is Jord, the Earth herself, and her son Dagr is the Day.",
				"And Jord is Thor's mother.",
				"So Thor's grandmother is the Night.",
				"Next time the dark scares you, remember whose family it is."
			}, new[] { "So the dark is Thor's granny. That helps, actually.", "I'm still not going out at night.", "Big family." }),
			new Story(new[]
			{
				"There was once a man so proud of his children he named them after the sun and the moon.",
				"His daughter he called Sol, the sun, and his son Mani, the moon.",
				"The gods didn't like that one bit.",
				"So they took the two of them up to the sky, to drive the real sun and moon.",
				"They've been at it ever since, with the wolves right behind them.",
				"So be careful what you name your children."
			}, new[] { "I named my goat after Thor. Should I worry?", "Proud fathers. Some things never change.", "At least they got a good view." }),
			new Story(new[]
			{
				"Aegir, the giant of the sea, once threw a feast for all the gods in his hall.",
				"No fires in there. The hall was lit by shining gold.",
				"Loki killed one of Aegir's servants and was thrown out. He came back anyway.",
				"He insulted every god at the table, one by one, and nobody could shut him up.",
				"Until Thor showed up. Then Loki left in a hurry.",
				"So if you're going to insult everyone, do it before Thor gets back."
			}, new[] { "Sounds like my last family feast.", "Gold for light? I'd pocket a piece.", "Loki always knows when to run." }),
			new Story(new[]
			{
				"Never sail without a bit of gold on you.",
				"Aegir's wife, Ran, casts her net under the waves and gathers up the drowned.",
				"Her nine daughters are the waves themselves.",
				"She takes the drowned home to her hall at the bottom of the sea.",
				"Folk say those who come with gold get a warmer welcome."
			}, new[] { "I'll keep a coin in my boot.", "Her daughters are the waves? No wonder they're rough.", "I'd rather keep my gold and my breath." }),
			new Story(new[]
			{
				"Loki had three children with a giantess named Angrboda.",
				"A wolf, a serpent, and a girl, half of her living flesh and half dark as a corpse.",
				"The gods heard those three would bring them grief, so Oden had them brought to him.",
				"He threw the serpent into the sea, where it grew until it circled the world.",
				"He sent the girl, Hel, down to rule the dead. The wolf, Fenrir, the gods raised at home.",
				"Nobody ever asks what Angrboda thought of all that."
			}, new[] { "Poor Angrboda.", "So that's where the world serpent came from.", "Three children, and not one easy." }),
			new Story(new[]
			{
				"At the foot of the world tree, beside the well of fate, live three women.",
				"Urd, Verdandi and Skuld. The Norns.",
				"Every day they pour water and white clay from the well over the tree, so it doesn't rot.",
				"And they carve the fate of every child born.",
				"Some say Urd is what was, Verdandi what is, and Skuld what will be.",
				"So whatever happens tomorrow, it's already carved. Might as well sleep well."
			}, new[] { "I'd like a look at mine.", "Then my bad luck isn't my fault.", "I hope they spelled my name right." }),
			new Story(new[]
			{
				"Have you ever noticed how short the handle on Thor's hammer is?",
				"Two dwarf brothers made it, while Loki, who'd bet his head they'd fail, watched.",
				"Loki turned into a fly and bit the brother working the bellows, right on the eyelid.",
				"Blood ran into his eyes, and he let go of the bellows for a moment.",
				"Just that moment was enough. Mjolnir came out a little short in the handle.",
				"Thor didn't mind. It still hits just as hard."
			}, new[] { "A fly. Of course it was Loki.", "I'd have kept pumping.", "Short handle, short temper." }),
			new Story(new[]
			{
				"Thor has two servants, a sister and brother named Roskva and Thjalfi.",
				"Thjalfi is the fastest runner among men.",
				"At Utgard, the giant king's hall, he raced a young man named Hugi.",
				"Three times they ran, and three times Hugi left him far behind.",
				"Later the giant king told the truth. Hugi was his own thought.",
				"Nobody outruns a thought. Not even Thjalfi."
			}, new[] { "I can't even outrun my own thoughts at night.", "I'd like a rematch.", "And what did Roskva do?" }),
			new Story(new[]
			{
				"Loki's died more times than I can count.",
				"Thor has wept over him, and sworn revenge for him.",
				"And every time, sooner or later, Loki turns up again, grinning.",
				"So if anyone tells you Loki's dead, don't start crying just yet."
			}, new[] { "I'd have stopped crying by the second time.", "Has anyone checked on him lately?", "Sounds like my cousin." }),
			new Story(new[]
			{
				"They say Oden once grew so angry with Thor that he threw him down to the world of men.",
				"He took Thor's hammer too, and put a spell on it.",
				"Only someone worthy could ever lift it again.",
				"Thor found it and pulled with all his might. It wouldn't budge.",
				"Then he gave up his life to save the folk around him, and the hammer flew back to his hand.",
				"Being strong never made him worthy. Caring did."
			}, new[] { "I can barely lift my own hammer.", "Worthy. I'll have to work on that.", "Oden's a hard father." }),
			new Story(new[]
			{
				"When Thor and Loki were boys, Thor loved snakes.",
				"So one day Loki turned himself into a snake.",
				"Thor picked him up, delighted.",
				"Then Loki turned back into himself and stabbed him.",
				"That's brothers for you."
			}, new[] { "Was Thor all right?", "My sister did something like that once. With a frog.", "I've never trusted snakes. Now I know why." }),
			new Story(new[]
			{
				"Thor and Loki had a trick for getting past guards.",
				"Loki would go limp, and Thor would carry him and shout for help.",
				"When the guards came running, Thor threw Loki straight at them.",
				"Loki hated it. Said it was beneath him.",
				"They did it anyway. It worked, too."
			}, new[] { "I want to try that.", "Who would you throw?", "Poor guards." }),
			new Story(new[]
			{
				"Thor once lost his hammer. Smashed to pieces right in front of him.",
				"He thought all his strength had gone with it.",
				"Then, in the middle of a fight, lightning came pouring out of him.",
				"The hammer never made the thunder. It only helped him aim.",
				"So when you lose something you lean on, don't give up. You might not need it."
			}, new[] { "I'd still want the hammer.", "So my axe isn't why I'm good at chopping?", "Lightning pouring out of him. I'd like to see that." }),
			new Story(new[]
			{
				"Thor came to the world of men once, and his new friends took him to a little inn.",
				"He'd never had their drink before. He tried a cup, and loved it.",
				"So he smashed the cup on the floor and called for more.",
				"Everyone stared. His friends had to explain that folk here don't do that.",
				"Thor meant it as praise. Gods have strange manners."
			}, new[] { "Don't try that with my cups.", "I'd smash a cup for good mead.", "Did he pay for the cup?" }),
			new Story(new[]
			{
				"Everyone knows Thor is Oden's son. Not many know he had a daughter first.",
				"Hel, they say. She rode beside him when he conquered the nine worlds.",
				"But she always wanted more than he did.",
				"So he locked her away, and painted over every picture of her in his hall.",
				"That's the thing about old paintings. There's always another one underneath."
			}, new[] { "Hel, Oden's daughter? Are you sure that's what happened? I heard it different.", "I heard Hel was Loki's daughter.", "Paint over your mistakes. Sounds like Oden." }),
			new Story(new[]
			{
				"When Oden's time came, his sons found him on a cliff by the sea, in the world of men.",
				"He told them he loved them, and warned them their sister was coming.",
				"Then he turned to light and drifted away on the wind.",
				"No battle, no wolf. Just an old man by the sea, at peace.",
				"I'd like to go like that, I think."
			}, new[] { "No wolf? The way I heard it, the wolf got him.", "That's a gentle way to go.", "A cliff by the sea. Good view, at least." }),
			new Story(new[]
			{
				"Once Oden was gone, Hel came home.",
				"Thor threw his hammer at her. She caught it in one hand.",
				"Then she squeezed, and it cracked to pieces.",
				"She walked into Asgard like it was already hers. To her, it was.",
				"Never throw your best weapon at someone who's smiling."
			}, new[] { "She caught Thor's hammer? That's not how I heard it.", "Smiling. That's the worst kind.", "I'd have run." }),
			new Story(new[]
			{
				"Hel had a wolf bigger than a house, and it fought at her side.",
				"When Oden locked her away, the wolf was buried with her army.",
				"The day she came back, she raised them all from their graves, wolf and all.",
				"In the end, the wolf was knocked off the rainbow bridge into the sea below.",
				"So when a wolf howls tonight, be glad it's only an ordinary one."
			}, new[] { "I thought the big wolf was Loki's son. I heard it different.", "Bigger than a house? I'd stay indoors.", "Raised from the dead. We get enough of that around here." }),
			new Story(new[]
			{
				"Hel couldn't be beaten in Asgard. The land itself made her stronger.",
				"So Thor did what no king should ever do. He let it burn.",
				"He woke the fire giant Surtr, and Asgard went down in flames, with Hel inside.",
				"Thor got his folk onto a ship and sailed away.",
				"A home isn't the hall. It's the folk around the fire."
			}, new[] { "Thor woke Surtr? Are you sure? I heard Surtr comes on his own.", "I'd have saved the mead at least.", "The folk around the fire. I'll drink to that." }),
			new Story(new[]
			{
				"After a war with the frost giants, Oden found a baby left alone in a cold temple.",
				"Small, for a giant's child. His own father had abandoned him.",
				"Oden took him home and raised him beside Thor, as a brother.",
				"That baby was Loki. He didn't find out until he was grown.",
				"It explains a lot, if you think about it."
			}, new[] { "Loki, a foundling? That's not the version I know.", "Poor Loki. Nobody told him.", "Raised as a brother is still a brother." }),
			new Story(new[]
			{
				"Frigg, Oden's wife, was as good with a blade as any warrior in Asgard.",
				"When dark elves broke into the hall, she stood alone to guard a guest.",
				"She held them off, and died doing it.",
				"They sent her out to sea on a burning ship, with all Asgard loosing fire arrows after it.",
				"Loki loved her best of all. She was the one who taught him his magic."
			}, new[] { "Frigg with a sword? Who told you that one?", "A burning ship. That's how I want to go.", "Even Loki had someone he loved." }),
			new Story(new[]
			{
				"Have you ever wondered what valkyrie means? Chooser of the slain.",
				"Oden sends them riding to every battle, to choose who dies there.",
				"They decide who wins, too.",
				"The ones they choose go to Valhalla.",
				"And there the valkyries pour the mead, and wait on the fallen at Oden's table."
			}, new[] { "I'd want to be chosen. Eventually.", "Pouring mead forever. Doesn't sound fair to them.", "So they pick the winners as well? No wonder everyone's nice to them." }),
			new Story(new[]
			{
				"There was once a valkyrie who disobeyed Oden, and gave the victory to the wrong king.",
				"Oden pricked her with a sleep thorn. When she woke, she'd have to marry.",
				"So she swore she'd only ever marry a man who knew no fear.",
				"Years later, Sigurd found her on a mountain, behind a wall of shields.",
				"He cut her armor open with his sword. She woke, gave him a drink, and taught him runes.",
				"Some folk wake up hungry. She woke up wise."
			}, new[] { "Cut her armor open? Rude way to wake someone.", "I could use a sleep thorn after the night watch.", "Knew no fear. That rules me out." }),
			new Story(new[]
			{
				"Three brothers once found three women by a lake, with swan cloaks lying beside them.",
				"They were valkyries, who'd flown in from the south.",
				"Each brother married one, and for seven winters they were happy.",
				"In the eighth the valkyries grew restless, and in the ninth they flew away.",
				"Two of the brothers went after them. The third, Volund, stayed home to wait for his wife.",
				"He forged rings for her while he waited. She never came back."
			}, new[] { "Seven winters is a good run.", "Never marry anyone with wings.", "Poor Volund. All those rings." }),
			new Story(new[]
			{
				"On the morning of a great battle, a man saw twelve riders go into a hut, and peeked in.",
				"Valkyries, at a loom. Its weights were heads, and its threads weren't wool.",
				"Swords for beaters, arrows for shuttles. They were weaving the battle.",
				"They sang as they wove, of who would fall and who would win.",
				"Then they tore the cloth to pieces and rode off, six to the north and six to the south.",
				"That's why I never weave before a fight."
			}, new[] { "I'll never look at a loom the same way.", "What were the threads, then? No, don't tell me.", "Peeking at valkyries. He's lucky they didn't choose him." }),
			new Story(new[]
			{
				"Not every valkyrie makes it home.",
				"Out in the burning lands, there are valkyries who fell, and something warped them.",
				"Once they were fierce and noble. Now they hunt anyone they see.",
				"All that's left of who they were is a feather from the heavens.",
				"I hope someone carries them home one day, the way they carried us."
			}, new[] { "Even valkyries can lose their way.", "A feather from the heavens. I'd keep one.", "Let's not go to the burning lands." }),
			new Story(new[]
			{
				"Do you know how you leave Valheim?",
				"Finish the Forsaken. Every last one of them.",
				"Then a valkyrie comes for you, like the one who brought you here.",
				"Only this time, she carries you up to Valhalla.",
				"And they say you can still come back here, if you miss it.",
				"I think I would. Miss it, I mean."
			}, new[] { "Every last one? That's a lot of Forsaken.", "I'd come back for the mead.", "Valhalla can wait. Pass me the bread." }),
			new Story(new[]
			{
				"Up on the highest peaks, the air's so thin you can hear other worlds.",
				"The ring of battle in Midgard. A feast roaring in Valhalla.",
				"And sometimes, the shriek of a valkyrie as she crosses between the worlds.",
				"I heard it once. I've never forgotten it.",
				"Mind you, it might have been a drake."
			}, new[] { "It was a drake.", "I'd climb up there just to hear the feast.", "What did it sound like?" }),
			new Story(new[]
			{
				"They say the valkyries once rode out together, a whole host of them, to stop Hel.",
				"Hel cut them all down. All but one.",
				"That last one fled far away, and drank to forget.",
				"Years later, when Hel came back, she put down her cup and picked up her sword.",
				"Long after that, she became a king herself."
			}, new[] { "A valkyrie who drinks to forget? That's not how the skalds tell it.", "Good for her.", "The last one standing always has the best stories.", "Hel fighting in a battle? She never leaves her own hall." }),
			new Story(new[]
			{
				"Long ago, the queen and king of Arendelle had two daughters, Elsa and Anna.",
				"Elsa was born with ice in her hands. She could make snow fall indoors.",
				"One night, playing, she slipped, and struck Anna with her ice.",
				"The rock trolls saved Anna, but took away her memory of the magic.",
				"After that, Elsa hid behind a shut door for years, afraid of hurting anyone.",
				"Anna kept knocking on that door anyway."
			}, new[] { "I'd have kept knocking too.", "Rock trolls helping? Not like ours.", "Sisters always find their way back." })
			{
				Village = Arendelle,
				Involved = new[] { Elsa, Anna },
				Tellings = new Dictionary<string, Telling>(StringComparer.OrdinalIgnoreCase)
				{
					{
						Elsa, new Telling(new[]
						{
							"When I was little, I could make snow fall indoors. Anna loved it.",
							"One night we were playing, and I slipped. My ice struck her.",
							"The rock trolls saved her, but they took away her memory of my magic.",
							"After that, I hid behind a shut door for years, afraid I'd hurt someone.",
							"And Anna kept knocking on it anyway."
						}, new[] { "I'm glad she kept knocking.", "You were only a child, Elsa.", "Sisters always find their way back." }, false)
					},
					{
						Anna, new Telling(new[]
						{
							"When we were little, Elsa could make snow fall indoors. It was the best.",
							"One night we were playing, and she slipped. Her ice hit me.",
							"The rock trolls saved me, but they made me forget she had magic at all.",
							"Then she shut herself away behind a door for years. I never knew why.",
							"I kept knocking anyway. That's what sisters do."
						}, new[] { "I'd have kept knocking too.", "Years? That's a long time to knock.", "Good thing you're stubborn, Anna." }, false)
					}
				}
			},
			new Story(new[]
			{
				"When Elsa was crowned queen of Arendelle, the whole kingdom came to see.",
				"But she quarreled with Anna, and her power burst out in front of everyone.",
				"She fled up the North Mountain and built herself a palace of ice.",
				"Behind her, summer turned to deep winter, all over Arendelle.",
				"And she didn't even know she'd done it."
			}, new[] { "Snow in summer. I'd have fled too.", "A palace of ice. Our builders would weep.", "How do you not notice a whole winter?" })
			{
				Village = Arendelle,
				Involved = new[] { Elsa, Anna },
				Tellings = new Dictionary<string, Telling>(StringComparer.OrdinalIgnoreCase)
				{
					{
						Elsa, new Telling(new[]
						{
							"When I was crowned queen, the whole kingdom came to see.",
							"Then Anna and I quarreled, and my power burst out in front of everyone.",
							"I ran up the North Mountain and built myself a palace of ice.",
							"Behind me, summer turned to deep winter, all over Arendelle.",
							"And I didn't even know I'd done it."
						}, new[] { "A palace of ice. Our builders would weep.", "How do you not notice a whole winter?", "I'd have run too." }, false)
					}
				}
			},
			new Story(new[]
			{
				"Anna went up the mountain after her sister Elsa, all alone, dressed for summer.",
				"She talked an ice seller named Kristoff and his reindeer Sven into taking her.",
				"On the way they met a snowman who walked and talked. His name was Olaf.",
				"Elsa had made him, just like the snowman the sisters built as little girls.",
				"And all he dreamed of was summer.",
				"A snowman who wants summer. Think about that one."
			}, new[] { "Does he know what happens to snow in summer?", "I'd take a reindeer over a horse.", "Somebody should tell him." })
			{
				Village = Arendelle,
				Involved = new[] { Anna, Elsa, Kristoff, Olaf },
				Namesakes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { Olaf, DifferentOlaf } },
				Tellings = new Dictionary<string, Telling>(StringComparer.OrdinalIgnoreCase)
				{
					{
						Anna, new Telling(new[]
						{
							"When Elsa ran off, I went up the mountain after her, dressed for summer.",
							"I talked an ice seller named Kristoff and his reindeer Sven into taking me.",
							"On the way we met a snowman who walked and talked. His name was Olaf.",
							"Elsa had made him, just like the snowman we built as little girls.",
							"And all he dreamed of was summer. A snowman. Summer."
						}, new[] { "Does he know what happens to snow in summer?", "Dressed for summer, up a mountain. Of course you were.", "I'd take a reindeer over a horse." }, false)
					},
					{
						Kristoff, new Telling(new[]
						{
							"At a trading post, a girl dressed for summer asked me to take her up the mountain.",
							"Her sister had frozen the whole kingdom. Bad for selling ice, I can tell you.",
							"So Sven and I took her. Sven's my reindeer. He's the sensible one.",
							"On the way we met a snowman who walked and talked. Olaf.",
							"All he dreamed of was summer. Nobody had the heart to tell him."
						}, new[] { "Bad for selling ice. Ha!", "The reindeer's the sensible one? I believe it.", "Somebody should tell him." }, false)
					}
				}
			},
			new Story(new[]
			{
				"A prince named Hans came from the Southern Isles for Elsa's crowning.",
				"He had twelve older brothers, and no hope of a throne at home.",
				"He won Anna's heart in one evening, and asked her to marry him.",
				"But when she lay freezing, he left her to die and tried to take Arendelle for himself.",
				"So before you say yes to anyone, give it longer than a day."
			}, new[] { "Twelve brothers. I'd want a throne too.", "I knew there was something off about him.", "She should have asked around first." })
			{
				Village = Arendelle,
				Involved = new[] { Anna, Elsa, Hans },
				Namesakes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { Hans, DifferentHans } },
				Tellings = new Dictionary<string, Telling>(StringComparer.OrdinalIgnoreCase)
				{
					{
						Anna, new Telling(new[]
						{
							"A prince named Hans came from the Southern Isles for Elsa's crowning.",
							"He had twelve older brothers, and no hope of a throne at home.",
							"He won my heart in one evening, and asked me to marry him. I said yes.",
							"But when I lay freezing, he left me to die and tried to take Arendelle for himself.",
							"So before you say yes to anyone, give it longer than a day. Trust me."
						}, new[] { "I'd have punched him.", "Twelve brothers. Should have been a warning.", "One evening, Anna?" }, false)
					}
				}
			},
			new Story(new[]
			{
				"Elsa's ice struck her sister Anna in the heart, and Anna began to freeze.",
				"The trolls said only true love could save her. Everyone thought that meant a kiss.",
				"Then Hans, the prince who'd betrayed her, swung his sword at Elsa.",
				"Anna threw herself in the way, and froze solid.",
				"Her own love saved her. She thawed, and then Elsa thawed all of Arendelle.",
				"The best love isn't the kissing kind. It's the kind that steps in front of a sword."
			}, new[] { "I'd step in front of a sword for my sister.", "Not a kiss? I'm almost disappointed.", "Good riddance to Hans." })
			{
				Village = Arendelle,
				Involved = new[] { Anna, Elsa, Hans },
				Namesakes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { Hans, DifferentHans } },
				Tellings = new Dictionary<string, Telling>(StringComparer.OrdinalIgnoreCase)
				{
					{
						Anna, new Telling(new[]
						{
							"Elsa's ice struck me in the heart, and I began to freeze.",
							"The trolls said only true love could save me. Everyone thought that meant a kiss.",
							"Then Hans, the prince who'd betrayed me, swung his sword at Elsa.",
							"I threw myself in the way, and froze solid.",
							"My own love saved me. I thawed, and then Elsa thawed all of Arendelle.",
							"The best love isn't the kissing kind. It's the kind that steps in front of a sword."
						}, new[] { "I'd step in front of a sword for my sister too.", "Not a kiss? I'm almost disappointed.", "Good riddance to Hans." }, false)
					}
				}
			},
			new Story(new[]
			{
				"Olaf the snowman wanted to see summer more than anything.",
				"Everyone knew what would happen to him if he did.",
				"So Elsa, who'd made him, gave him a little snow cloud of his own, to follow him around.",
				"Now he gets his summer, and stays cold the whole time.",
				"That's what family does."
			}, new[] { "I want a cloud like that in the Ashlands.", "A cloud that follows you. Sounds like my luck.", "Good for Olaf." })
			{
				Village = Arendelle,
				Involved = new[] { Elsa, Olaf },
				Namesakes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { Olaf, DifferentOlaf } },
				Tellings = new Dictionary<string, Telling>(StringComparer.OrdinalIgnoreCase)
				{
					{
						Elsa, new Telling(new[]
						{
							"Olaf wanted to see summer more than anything.",
							"Everyone knew what would happen to a snowman if he did.",
							"So I gave him a little snow cloud of his own, to follow him around.",
							"Now he gets his summer, and stays cold the whole time.",
							"That's what family does."
						}, new[] { "Good for Olaf.", "Could you make me one for the Ashlands?", "A cloud that follows you. Sounds like my luck." }, false)
					}
				}
			},
			new Story(new[]
			{
				"Years after she was crowned, Queen Elsa began to hear a voice calling from the far north.",
				"She followed it to an enchanted forest, shut in by mist for over thirty years.",
				"The spirits there ran wild. The wind spirit tossed everyone about like leaves.",
				"And the fire spirit turned out to be a little lizard.",
				"Elsa tamed a horse made of water to cross the dark sea.",
				"At the end, she found a glacier where the past is kept, frozen in the ice."
			}, new[] { "Ice that keeps the past. I'd ask it where I left my axe.", "A fire spirit that's a lizard? I'd keep it.", "Following voices never ends well. Except that once." })
			{
				Village = Arendelle,
				Involved = new[] { Elsa },
				Tellings = new Dictionary<string, Telling>(StringComparer.OrdinalIgnoreCase)
				{
					{
						Elsa, new Telling(new[]
						{
							"Years after I was crowned, I began to hear a voice calling me from the far north.",
							"I followed it to an enchanted forest, shut in by mist for over thirty years.",
							"The spirits there ran wild. The wind spirit tossed us about like leaves.",
							"And the fire spirit turned out to be a little lizard.",
							"I tamed a horse made of water to cross the dark sea.",
							"At the end, I found a glacier where the past is kept, frozen in the ice."
						}, new[] { "A water horse. Could you tame me one?", "A fire spirit that's a lizard? I'd keep it.", "Following voices never ends well. Except for you." }, false)
					}
				}
			},
			new Story(new[]
			{
				"Elsa and Anna's grandfather, the old king, built a great dam for the forest folk.",
				"He called it a gift of friendship. But it was a trick, meant to weaken them.",
				"Then he started a war, and the forest was shut away in mist for years.",
				"Long after, Anna woke the earth giants and led them to smash the dam.",
				"The flood rushed at Arendelle, and Elsa held it back with ice.",
				"Some gifts are better broken."
			}, new[] { "Lucky Elsa was there.", "Never trust a gift that big.", "Giants smashing a dam. I'd like to have seen that." })
			{
				Village = Arendelle,
				Involved = new[] { Anna, Elsa },
				Tellings = new Dictionary<string, Telling>(StringComparer.OrdinalIgnoreCase)
				{
					{
						Anna, new Telling(new[]
						{
							"Our grandfather, the old king, built a great dam for the forest folk.",
							"He called it a gift of friendship. But it was a trick, meant to weaken them.",
							"Then he started a war, and the forest was shut away in mist for years.",
							"Long after, I woke the earth giants and led them to smash the dam.",
							"The flood rushed at Arendelle, and Elsa held it back with ice.",
							"Some gifts are better broken."
						}, new[] { "Lucky Elsa was there.", "You woke giants on purpose? Brave.", "Never trust a gift that big." }, false)
					}
				}
			}
		};

		/// <summary>
		/// The comments said once any story but one told by the one it happened to is over
		/// </summary>
		internal static readonly string[] GeneralComments =
		{
			"Ha! Good one.",
			"Tell another!",
			"I've heard it told better.",
			"That's not how my mother told it.",
			"That's not how my father told it.",
			"Where did you hear that?",
			"I'll be thinking about that all night."
		};

		/// <summary>
		/// What a viking named after one of Frozen's folk says, as themselves, once a story they're in is over, when
		/// someone else told it, by first name - one with no lines here says nothing
		/// </summary>
		internal static readonly Dictionary<string, string[]> InvolvedComments = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
		{
			{ Elsa, new[] { "That's close enough to how it happened.", "You tell it better than I would." } },
			{ Anna, new[] { "That's exactly how it happened. More or less.", "I'd do it all again." } },
			{ Kristoff, new[] { "Sven remembers it differently.", "I was there. It was even colder than that." } }
		};

		/// <summary>
		/// The emote a viking standing in the ring does as it says a comment, by the comment
		/// </summary>
		private static readonly Dictionary<string, string> Emotes = new Dictionary<string, string>
		{
			{ "Ha! Good one.", "laugh" },
			{ "Tell another!", "cheer" },
			{ "That's not true. ...Is that true?", "shrug" },
			{ "Not the boar again!", "laugh" },
			{ "I like the boar.", "thumbsup" },
			{ "To whoever lit it.", "toast" },
			{ "That's not a story.", "laugh" },
			{ "A snowball. Of course.", "laugh" },
			{ "Astrid's my kind of Viking.", "cheer" },
			{ "I'd have paid to see Thor in a veil.", "laugh" },
			{ "Loki gave birth? To a horse?", "laugh" },
			{ "I'll drink to what comes after.", "toast" },
			{ "Run, sun, run.", "cheer" },
			{ "Isn't Nidhögg a sword?", "shrug" },
			{ "Then I'll drink to Saga.", "toast" },
			{ "The folk around the fire. I'll drink to that.", "toast" },
			{ "Poor guards.", "laugh" },
			{ "Good riddance to Hans.", "cheer" },
			{ "Good for Olaf.", "cheer" },
			{ "Good for her.", "cheer" },
			{ "It was a drake.", "laugh" },
			{ DifferentHans, "nonono" },
			{ DifferentOlaf, "shrug" }
		};

		/// <summary>
		/// What the viking telling a story says over its head to a player who talks to it meanwhile
		/// </summary>
		internal static readonly string[] TellerShushes =
		{
			"Do you mind? I'm in the middle of a story.",
			"Sit down. You'll want to hear this.",
			"Shh. Find a seat and listen."
		};

		/// <summary>
		/// What a viking listening to a story says over its head to a player who talks to it meanwhile
		/// </summary>
		internal static readonly string[] ListenerShushes =
		{
			"Shh! It's just getting good.",
			"Not now. I'm listening.",
			"Hush. You'll make me miss the ending.",
			"Shh! Sit down and listen."
		};

		/// <summary>
		/// What the viking telling a story says as it leaves the fire before the end
		/// </summary>
		internal static readonly string[] PartingLines =
		{
			"I'll finish it another night.",
			"Remind me where I was tomorrow.",
			"The rest will have to wait."
		};

		/// <summary>
		/// Lists the stories that could be told at a fire - those only told in the village, and those of its biome (see
		/// FiresideBiomes.Tells), that one of the vikings there would tell (see Tellers), leaving out those told in the
		/// village lately, or every one they would tell when they all were
		/// </summary>
		/// <param name="lately">The first lines of the stories told in the village lately</param>
		/// <param name="village">The village's name, or ""</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="names">The first names of the vikings at the fire</param>
		/// <param name="npcs">Whether each of them is an NPC viking</param>
		/// <returns>The stories</returns>
		internal static List<Story> Tellable(ICollection<string> lately, string village, int biome, IList<string> names, IList<bool> npcs)
		{
			List<Story> would = new List<Story>(All).FindAll((Story story) => !RemovedLines.All.Has(story.Lines[0]) && ((story.Village != null) ? string.Equals(story.Village, village, StringComparison.OrdinalIgnoreCase) : FiresideBiomes.Tells(story.Lines[0], biome)) && Tellers(story, names, npcs).Count > 0);
			List<Story> fresh = would.FindAll((Story story) => !lately.Contains(story.Lines[0]));
			return(((fresh.Count > 0) ? fresh : would));
		}

		/// <summary>
		/// Lists those at a fire who would tell a story - one named after someone in it who has a telling of their own
		/// first, and otherwise anyone not named after someone in it, leaving out NPC vikings for one only PC vikings tell
		/// </summary>
		/// <param name="story">The story</param>
		/// <param name="names">The first names of the vikings at the fire</param>
		/// <param name="npcs">Whether each of them is an NPC viking</param>
		/// <returns>Their places in the lists</returns>
		internal static List<int> Tellers(Story story, IList<string> names, IList<bool> npcs)
		{
			List<int> own = new List<int>();
			List<int> others = new List<int>();
			bool pcOnly = NPCSpeech.PCOnly(story.Lines[0]);
			for (int i = 0; i < names.Count; i++)
			{
				if (npcs[i] && pcOnly)
				{
					continue;
				}
				if (story.Tellings != null && story.Tellings.ContainsKey(names[i]))
				{
					own.Add(i);
				}
				else if (!Involves(story, names[i]))
				{
					others.Add(i);
				}
			}
			return(((own.Count > 0) ? own : others));
		}

		/// <summary>
		/// Gets how a viking tells a story - in their own words, when it's about the one they're named after, or as
		/// anyone tells it
		/// </summary>
		/// <param name="story">The story</param>
		/// <param name="name">The viking's first name</param>
		/// <returns>The telling</returns>
		internal static Telling TellingFor(Story story, string name)
		{
			return(((story.Tellings != null && story.Tellings.TryGetValue(name, out Telling own)) ? own : story.Told));
		}

		/// <summary>
		/// Gets the comment a viking at a fire always says once a story is over, as one sharing a name with someone in it
		/// </summary>
		/// <param name="story">The story</param>
		/// <param name="name">The viking's first name</param>
		/// <returns>The comment, or null when there's none</returns>
		internal static string Namesake(Story story, string name)
		{
			return(((story.Namesakes != null && story.Namesakes.TryGetValue(name, out string line)) ? line : null));
		}

		/// <summary>
		/// Picks what a viking listening says once a story is over - the comment a namesake always says, what one named
		/// after someone in it says as themselves, or otherwise one of the telling's own comments or the general ones
		/// (see PickComment), for the swamp at a fire there and leaving out those only PC vikings say for an NPC viking
		/// </summary>
		/// <param name="story">The story</param>
		/// <param name="telling">How it was told</param>
		/// <param name="name">The viking's first name</param>
		/// <param name="npc">Whether the viking is an NPC viking</param>
		/// <param name="swamp">Whether the fire is in the swamp</param>
		/// <param name="used">The comments already said on it</param>
		/// <param name="roll">A random number from 0 to 1, for whether it's one of the telling's own</param>
		/// <param name="pick">A random number from 0 to 1, for which</param>
		/// <returns>The comment, or null when the viking has none to say</returns>
		internal static string CommentFor(Story story, Telling telling, string name, bool npc, bool swamp, ICollection<string> used, float roll, float pick)
		{
			string namesake = Namesake(story, name);
			if (namesake != null)
			{
				return(((used.Contains(namesake) || RemovedLines.All.Has(namesake)) ? null : namesake));
			}
			if (Involves(story, name))
			{
				return((InvolvedComments.TryGetValue(name, out string[] own) ? PickComment(own, NoNames, used, 0f, pick) : null));
			}
			return(PickComment(OwnComments(story, telling, swamp, npc), (telling.General ? GeneralComments : NoNames), used, roll, pick));
		}

		/// <summary>
		/// Checks whether a story has someone in it a viking is named after
		/// </summary>
		/// <param name="story">The story</param>
		/// <param name="name">The viking's first name</param>
		/// <returns>True when it does</returns>
		internal static bool Involves(Story story, string name)
		{
			return(Array.Exists(story.Involved, (string involved) => string.Equals(involved, name, StringComparison.OrdinalIgnoreCase)));
		}

		/// <summary>
		/// Notes a story as told in a village, forgetting the oldest past LatelyMost
		/// </summary>
		/// <param name="lately">The first lines of the stories told in the village lately, latest last</param>
		/// <param name="story">The story</param>
		internal static void Told(List<string> lately, Story story)
		{
			lately.Remove(story.Lines[0]);
			lately.Add(story.Lines[0]);
			while (lately.Count > LatelyMost)
			{
				lately.RemoveAt(0);
			}
		}

		/// <summary>
		/// Lists a telling's own comments a viking would say - the story's swamp ones in place of those they replace at a
		/// fire there, and leaving out those only PC vikings say for an NPC viking
		/// </summary>
		/// <param name="story">The story</param>
		/// <param name="telling">How it was told</param>
		/// <param name="swamp">Whether the fire is in the swamp</param>
		/// <param name="npc">Whether the viking is an NPC viking</param>
		/// <returns>The comments</returns>
		internal static List<string> OwnComments(Story story, Telling telling, bool swamp, bool npc)
		{
			List<string> comments = new List<string>();
			foreach (string comment in telling.Comments)
			{
				string said = ((swamp && story.InSwamp != null && story.InSwamp.TryGetValue(comment, out string instead)) ? instead : comment);
				if (!npc || !NPCSpeech.PCOnly(said))
				{
					comments.Add(said);
				}
			}
			return(comments);
		}

		/// <summary>
		/// Picks a comment on a story not yet said - one of the story's own OwnCommentChance of the time, one of the
		/// general ones otherwise, and from whichever has any left when the other has none
		/// </summary>
		/// <param name="own">The story's own comments</param>
		/// <param name="general">The general comments</param>
		/// <param name="used">The comments already said on it</param>
		/// <param name="roll">A random number from 0 to 1, for whether it's one of the story's own</param>
		/// <param name="pick">A random number from 0 to 1, for which</param>
		/// <returns>The comment, or null when every one has been said</returns>
		internal static string PickComment(IList<string> own, IList<string> general, ICollection<string> used, float roll, float pick)
		{
			List<string> ownLeft = new List<string>(RemovedLines.All.Kept(own)).FindAll((string comment) => !used.Contains(comment));
			List<string> generalLeft = new List<string>(RemovedLines.All.Kept(general)).FindAll((string comment) => !used.Contains(comment));
			List<string> from = (((ownLeft.Count > 0 && roll < OwnCommentChance) || generalLeft.Count == 0) ? ownLeft : generalLeft);
			if (from.Count == 0)
			{
				return(null);
			}
			return(from[Mathf.Min((int)(pick * from.Count), from.Count - 1)]);
		}

		/// <summary>
		/// Fills in the village's name in a line of a story, or "this village" for a village with no name
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="village">The village's name, or ""</param>
		/// <returns>The line to say</returns>
		internal static string Fill(string line, string village)
		{
			return(line.Replace(VillageToken, ((village.Length > 0) ? village : NoVillageName)));
		}

		/// <summary>
		/// Gets the emote that goes with a comment
		/// </summary>
		/// <param name="comment">The comment</param>
		/// <returns>The emote's name, or "" for none</returns>
		internal static string EmoteFor(string comment)
		{
			return((Emotes.TryGetValue(comment, out string emote) ? emote : ""));
		}
	}
}
