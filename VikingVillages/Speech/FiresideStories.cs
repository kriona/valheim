using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The stories a viking tells at its village's fire - Norse myths, the game's own lore and tales of its own - each a
	/// few lines it says in turn, with the comments those listening say once it's over, and the lines said around one
	/// (see FiresideSpeech.TryStory). A story about the teller's own adventures, and a comment about fighting, is in
	/// NPCSpeech.PCOnlyLines by its first line, so NPC vikings never tell or say it
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them
	/// </remarks>
	internal static class FiresideStories
	{
		/// <summary>
		/// A story - its lines, said in turn by the one telling it, the comments of its own those listening say once it's
		/// over, and those said in their place at a fire in the swamp, by the comment each replaces, or null
		/// </summary>
		internal sealed class Story
		{
			public readonly string[] Lines;
			public readonly string[] Comments;
			public readonly Dictionary<string, string> InSwamp;

			/// <summary>
			/// Makes a story
			/// </summary>
			/// <param name="lines">Its lines, in turn</param>
			/// <param name="comments">The comments of its own</param>
			/// <param name="inSwamp">The comments said in their place in the swamp, by the comment each replaces, or null</param>
			public Story(string[] lines, string[] comments, Dictionary<string, string> inSwamp = null)
			{
				Lines = lines;
				Comments = comments;
				InSwamp = inSwamp;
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
			}, new[] { "Why would you tell that one at night?", "I'm not going near the swamp again.", "Did anyone check if the iron was any good?" },
			new Dictionary<string, string> { { "I'm not going near the swamp again.", "And here we are, living right in the middle of it." } }),
			new Story(new[]
			{
				"Have you ever wondered where Haldor gets his wares?",
				"I followed him once. He walked into the forest and sat down on a stump.",
				"And then he just sat there. All night.",
				"In the morning his sacks were full, and he hadn't moved.",
				"I asked him how. He sold me a fishing rod and wouldn't say."
			}, new[] { "I bought that same rod.", "He never blinks, either. Have you noticed?", "Some things are better left unknown." }),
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
				"Two dwarves once brewed a mead from honey and the blood of the wisest man who ever lived.",
				"One sip made you a poet. A giant named Suttung took it from them and hid it in a mountain.",
				"Oden had a hole bored through the rock and slithered in as a snake.",
				"Three nights he charmed the giant's daughter, and got three sips. He drank every drop.",
				"He flew home as an eagle with Suttung right behind, and spat it all into the gods' jars.",
				"A little came out the other end on the way. That's where bad poets get theirs."
			}, new[] { "That explains a lot of the songs I've heard.", "Which end did yours come from?", "Three sips, every drop. What a mouth." }),
			new Story(new[]
			{
				"A builder offered to wall Asgard in one winter. His price? Freyja, the sun and the moon.",
				"Loki talked the gods into it, sure he'd fail. But his stallion hauled twice the stone he did.",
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
				"His servant offered to win her, but asked for Freyr's sword, which fights on its own.",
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
			}, new[] { "Which village?", "Do you have any left?", "Wet boots. I believe it." })
		};

		/// <summary>
		/// The comments said once any story is over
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
			{ "Isn't Nidhögg a sword?", "shrug" }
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
		/// Lists the stories a viking can tell - those it would tell, leaving out those told in the village lately, or
		/// every one it would tell when they all were
		/// </summary>
		/// <param name="lately">The first lines of the stories told in the village lately</param>
		/// <param name="npc">Whether the viking is an NPC viking, who doesn't tell a story only PC vikings tell</param>
		/// <returns>The stories</returns>
		internal static List<Story> Tellable(ICollection<string> lately, bool npc)
		{
			List<Story> would = new List<Story>(All);
			if (npc)
			{
				would.RemoveAll((Story story) => NPCSpeech.PCOnly(story.Lines[0]));
			}
			List<Story> fresh = would.FindAll((Story story) => !lately.Contains(story.Lines[0]));
			return(((fresh.Count > 0) ? fresh : would));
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
		/// Lists a story's own comments a viking would say - those for the swamp in place of those they replace at a fire
		/// there, and leaving out those only PC vikings say for an NPC viking
		/// </summary>
		/// <param name="story">The story</param>
		/// <param name="swamp">Whether the fire is in the swamp</param>
		/// <param name="npc">Whether the viking is an NPC viking</param>
		/// <returns>The comments</returns>
		internal static List<string> OwnComments(Story story, bool swamp, bool npc)
		{
			List<string> comments = new List<string>();
			foreach (string comment in story.Comments)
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
			List<string> ownLeft = new List<string>(own).FindAll((string comment) => !used.Contains(comment));
			List<string> generalLeft = new List<string>(general).FindAll((string comment) => !used.Contains(comment));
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
