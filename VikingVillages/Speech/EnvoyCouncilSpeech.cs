using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VikingVillages
{
	/// <summary>
	/// The conversation a city's Dvergr Ambassador holds in the Jarl's house through the envoy's visit - the Ambassador,
	/// the other mage keeping with the Jarl, the Jarl and the Jarl's spouse talking in turn (see EnvoyLife.StartCouncilTalk).
	/// Each visit follows one of the scripts, a different one from the city's last visit (see PickScript), its talks one
	/// after another and none twice, so it's never heard twice in a visit
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. Each line starts with who says it -
	/// "A: " the Ambassador, "M: " the other mage, "J: " the Jarl and "S: " the Jarl's spouse. A talk the other mage or the
	/// spouse starts is left out while they aren't there, and their other lines are left out of a talk, so a talk reads
	/// without them - the spouse's are asides no one answers. "{jarl}" is the Jarl's first name, "{ambassador}" the
	/// Ambassador's and "{village}" the city's, and "{merchant}" and "{the merchant}" and the like one of the
	/// city's shopkeepers the first time a talk names them and the times after (see AddShopkeeper). "{dead}" is the
	/// city's dead it still remembers (see DeadNames), and a line with it is left out when there are none. A mark -
	/// "{mistlands}" or "{ashlands}" for the biome the envoy comes from, "{elsa}" or "{notelsa}" for whether the Jarl is
	/// an Elsa, "{nodead}" for a city that remembers no dead, and "{firemage}", "{icemage}" or "{supportmage}" for the
	/// Ambassador's kind of mage - keeps a line for those it's for, and on a talk's first line keeps the whole talk, so a
	/// script's talks come in sets of which only one is said, and the mark is left out of what's said
	/// </remarks>
	internal static class EnvoyCouncilSpeech
	{
		/// <summary>
		/// Who says a line, by the letter it starts with
		/// </summary>
		internal const char Ambassador = 'A';
		internal const char Mage = 'M';
		internal const char Jarl = 'J';
		internal const char Spouse = 'S';

		/// <summary>
		/// How long the letter saying who says a line and the space after it are
		/// </summary>
		private const int SpeakerLength = 3;

		/// <summary>
		/// The tokens filled in with names
		/// </summary>
		internal const string JarlToken = "{jarl}";
		internal const string AmbassadorToken = "{ambassador}";
		internal const string VillageToken = "{village}";
		internal const string DeadToken = "{dead}";

		/// <summary>
		/// The most of the city's dead a line names, the latest to die, and what it calls the rest
		/// </summary>
		internal const int MostDead = 3;
		private const string OtherDead = "others";

		/// <summary>
		/// The marks of a line said only for an envoy from the Mistlands or the Ashlands, a Jarl who is an Elsa or isn't,
		/// a city that remembers no dead, and an Ambassador who is a fire, an ice or a support mage
		/// </summary>
		internal const string MistlandsMark = "{mistlands}";
		internal const string AshlandsMark = "{ashlands}";
		internal const string ElsaMark = "{elsa}";
		internal const string NotElsaMark = "{notelsa}";
		internal const string NoDeadMark = "{nodead}";
		internal const string FireMageMark = "{firemage}";
		internal const string IceMageMark = "{icemage}";
		internal const string SupportMageMark = "{supportmage}";

		/// <summary>
		/// The city's shopkeepers a line can name, each with a token for the first time a talk names them - "Your
		/// {merchant}" said as "Your merchant Ragna" - and one for the times after, "{the merchant}" said as "Ragna" (see
		/// AddShopkeeper)
		/// </summary>
		internal static readonly string[] Shopkeepers = { "merchant", "brewer", "smith", "chef", "weaver" };

		/// <summary>
		/// The tokens and marks a line can hold
		/// </summary>
		internal static readonly Regex Tokens = new Regex("\\{(?:jarl|ambassador|village|dead|mistlands|ashlands|elsa|notelsa|nodead|firemage|icemage|supportmage|(?:the )?(?:merchant|brewer|smith|chef|weaver))\\}");

		/// <summary>
		/// What's true of a visit that picks which of a talk's lines are said - and which talks
		/// </summary>
		internal struct Facts
		{
			/// <summary>
			/// Whether the envoy comes from the Ashlands, rather than the Mistlands
			/// </summary>
			public bool Ashlands;

			/// <summary>
			/// Whether the Jarl is an Elsa (see VikingNames.IsElsa)
			/// </summary>
			public bool Elsa;

			/// <summary>
			/// Whether the city still remembers any of its dead (see VillageFallen.Names)
			/// </summary>
			public bool HasDead;

			/// <summary>
			/// The mark of the Ambassador's kind of mage (see MageMarkOf), or "" for none
			/// </summary>
			public string MageMark;

			/// <summary>
			/// Whether the other mage and the Jarl's spouse are there to talk
			/// </summary>
			public bool HasMage;
			public bool HasSpouse;
		}

		/// <summary>
		/// A line of a talk as it's said, and who says it
		/// </summary>
		internal struct Line
		{
			public char Speaker;
			public string Text;
		}

		/// <summary>
		/// The scripts, each a list of talks in the order they're had
		/// </summary>
		internal static readonly string[][][] Scripts =
		{
			new[]
			{
				new[] { "A: Jarl {jarl}. The Dvergr thank you for your welcome.", "J: You're always welcome in {village}, {ambassador}.", "A: My elders send their greetings. And their patience, which is rarer.", "S: Sit, please. You've walked a long way." },
				new[] { "J: {mistlands}How was the road from the mist?", "M: Long. Wet. Full of things with too many legs.", "A: It was uneventful, Jarl {jarl}. My companion exaggerates.", "M: I counted the legs. I don't exaggerate." },
				new[] { "J: {ashlands}How was the road up from the Ashlands?", "M: Hot, then cold, then hot again. My beard doesn't know what to think.", "A: It was uneventful, Jarl {jarl}. My companion exaggerates.", "M: My beard doesn't exaggerate." },
				new[] { "A: The treaty between our peoples holds, Jarl {jarl}.", "J: And it'll hold as long as I sit in this hall.", "A: Then I hope you sit here a long time. Treaties are tiresome to write.", "M: The elders argue a year over every word, is what that means." },
				new[] { "J: The Vikings who work for you, {ambassador}. Do they earn their keep?", "A: They do, Jarl {jarl}. They work hard, and they carry what we will not.", "J: And are they treated well?", "A: Warm beds, fair pay, and a place at our table. You have my word.", "M: They grumble about the food. So do we." },
				new[] { "J: Is it true the seekers have a Queen?", "A: Our old maps mark her hall, Jarl {jarl}, and the door we sealed it with.", "J: And what's behind that door now?", "A: No Dvergr has gone to look.", "M: No Dvergr has offered." },
				new[] { "A: To business. Our trade does well, Jarl {jarl}. More copper would do better.", "J: We'll send what we can spare.", "A: Then we will send more of ours. Black marble, and Yggdrasil wood.", "M: And arrows. Everyone always wants our arrows." },
				new[] { "J: What do the Dvergr do with all that copper?", "A: We build, Jarl {jarl}. Lamps, gears, and things you have no words for.", "M: Things we have no words for either, half the time.", "A: That is not true.", "M: Name the long one with the wheels, then.", "A: ...We are still deciding." },
				new[] { "A: {firemage}Your hearth burns low, Jarl {jarl}. May I?", "J: Be my guest.", "A: There. A little fire craft, among friends.", "S: I'll leave the kindling to you from now on." },
				new[] { "A: {icemage}Your mead is warm, Jarl {jarl}. May I?", "J: Please.", "A: There. Cold as a mountain spring.", "S: I could get used to that." },
				new[] { "A: {supportmage}You hold your arm stiffly, Jarl {jarl}. An old hurt?", "J: An old fall, from the walls.", "A: Hold still. There. It should trouble you less now.", "S: A year of rest didn't do that." },
				new[] { "A: {mistlands}The mist spreads, Jarl {jarl}, and the seekers with it. We lost a mine to them not long ago.", "J: Then our gates are open to you, if you need them.", "A: The Dvergr will remember that.", "M: The ones who lost the mine will remember it loudest." },
				new[] { "A: {ashlands}The Charred grow bolder, Jarl {jarl}. Our tower stands, but it takes work to keep it.", "J: Then our gates are open to you, if you need them.", "A: The Dvergr will remember that.", "M: The ones on the tower's walls will remember it loudest." },
				new[] { "J: Do your elders ever come themselves?", "A: Not for a long while. The road is long, and the elders are old.", "M: And they like their chairs.", "A: So they send me in their place. I am told it is an honor." },
				new[] { "A: Your city has grown, Jarl {jarl}.", "J: And it's growing still, with friends like the Dvergr.", "A: Friends. Yes. My elders would agree, though they would not say it.", "S: Then you'll have to say it for them." },
				new[] { "M: What's that smell, Jarl? From the kitchens?", "J: Lox stew. Our {chef}'s own.", "M: Lox. The big hairy ones?", "J: The very same.", "M: ...I'll have a bowl. For the elders. To report on." },
				new[] { "A: May I ask about your watch, Jarl {jarl}?", "J: Day and night, someone's always up on the walls.", "A: Our sentries keep the same hours. They complain the same way, I expect.", "J: Every morning, without fail." },
				new[] { "J: {notelsa}Is the fire warm enough for you?", "A: It is, thank you. Your hall is very comfortable.", "M: Comfortable. Bright. Dry. We hardly know what to do with ourselves." },
				new[] { "A: {elsa}There is frost on your windows, Jarl {jarl}, and the sun is high. Is that your doing?", "J: Sometimes it gets away from me.", "A: Then I will sit nearer the fire.", "M: Me too. Much nearer." },
				new[] { "A: {elsa}{firemage}I am a fire mage, Jarl {jarl}, and still my hands are cold in your hall.", "J: The cold never bothered me anyway.", "A: It bothers me. I will wear my furs next time." },
				new[] { "A: {elsa}{icemage}I work with ice myself, Jarl {jarl}, and even I find your hall cold.", "J: The cold never bothered me anyway.", "A: Then we have that in common. My elders will be surprised." },
				new[] { "A: {elsa}{supportmage}I can mend a wound, Jarl {jarl}, but not frostbite. Your hall worries me.", "J: The cold never bothered me anyway.", "A: Good. Then I will save my craft for your guards." },
				new[] { "A: Your {merchant} drives a hard bargain, Jarl {jarl}.", "J: The best in the land, I'm told.", "M: Robs us blind. Very politely.", "A: I respect a hard bargain. It saves time.", "S: And {the merchant} respects a fair one. Mostly." },
				new[] { "J: Tell me about Nidavellir.", "A: Halls of stone under the mountains, Jarl {jarl}, and forges that never cooled.", "J: Why did the Dvergr leave?", "A: We did not leave. The way home was lost.", "M: We don't talk about it much." },
				new[] { "M: Your chairs are too tall, Jarl.", "J: They're Viking chairs.", "M: Exactly. My feet don't touch the floor.", "A: Do not complain to our hosts.", "M: I'm not complaining. I'm reporting." },
				new[] { "A: Your people are loud, Jarl {jarl}.", "J: Is that a complaint?", "A: Only an observation. In our halls, a loud voice means something has gone wrong.", "J: Here it usually means someone's won at dice.", "S: Or lost at them." },
				new[] { "J: Do the Dvergr have Jarls?", "A: We have elders. Many elders, who agree on very little.", "M: It takes them a week to choose what's for supper.", "A: Four days. Do not exaggerate." },
				new[] { "A: {mistlands}Wisps gather where the mist is thickest, Jarl {jarl}. We follow them to the old ruins.", "J: What's in the ruins?", "A: Giants' bones. And their things, which we put to better use.", "M: Big things. Heavy things. My back remembers every one." },
				new[] { "A: {ashlands}The ground in the south is still warm from the old fires, Jarl {jarl}. We dig all the same.", "J: What are you digging for?", "A: Flametal, and whatever the old ones left behind.", "M: Hot work. My back remembers every shovelful." },
				new[] { "J: If the Dvergr ever need a place to winter, {village} has room.", "A: That is generous, Jarl {jarl}. I will carry the offer home.", "M: We'd bring our own chairs.", "S: We'll build you shorter ones." },
				new[] { "A: Forgive me, Jarl {jarl}. I am writing this down for my elders.", "J: Writing what?", "A: That Vikings keep their word, and their mead strong.", "M: The second part's for me." },
				new[] { "J: What do you make of the Plains, {ambassador}?", "A: Flat, Jarl {jarl}. Very flat. And the sky is so very large.", "M: Too much sky. Makes me want to hold on to something.", "J: Hold on to your cup, then.", "S: And let someone fill it." },
				new[] { "A: My elders ask after your walls.", "J: Stone on stone, all the way around. Not a crack in them.", "A: Good stone, and well laid. Some of ours have stood a thousand years. Give yours time.", "S: A thousand years. I'll tell the masons to slow down." },
				new[] { "M: Is there more of that mead, Jarl?", "J: There's always more mead in {village}.", "M: Strong stuff. My head's spinning already.", "A: You have had one cup.", "M: A big cup." }
			},
			new[]
			{
				new[] { "A: Jarl {jarl}. Thank you for receiving us.", "J: Welcome, {ambassador}. Sit, rest your feet.", "M: Our feet thank you. They've a great deal to say.", "S: The mead's on its way." },
				new[] { "J: {mistlands}What news from the mist?", "A: Hard news, Jarl {jarl}. The seekers have taken one of our deep mines.", "J: Taken it? How?", "A: They came up through the lower tunnels. We sealed the doors behind us.", "M: Good tools in there, too. My good hammer." },
				new[] { "J: {ashlands}What news from the south?", "A: Hard news, Jarl {jarl}. The Charred have come close to our tower.", "J: How close?", "A: Close enough to count their teeth. We have doubled the guard.", "M: My cousin's on that guard. Hasn't slept in a week." },
				new[] { "J: Can {village} help?", "A: Not with spears, Jarl {jarl}. With grain. Nothing grows under stone.", "J: Barley we have, and flax.", "A: Then we will trade iron for bread, and both of us will be better for it." },
				new[] { "J: {mistlands}What do your people fear most in the mist, {ambassador}?", "A: The gjalls, Jarl {jarl}. They drift over our towers and spit fire at the lanterns.", "J: What do you do about them?", "A: We put out the lanterns, and wait.", "M: Very quietly. You've never heard so many Dvergr hold their breath." },
				new[] { "A: We saw a fuling from the road, Jarl {jarl}. It was very nearly as tall as your gate.", "J: A berserker. Their camps are out on the open Plains, past our farms.", "M: It had a tree for a club. A whole tree!", "A: We will walk faster on the way home.", "S: Keep to the stone path. The guards watch it." },
				new[] { "A: {firemage}Fire craft is not only for war, Jarl {jarl}. In the mines, it lights the deep places.", "J: Do you miss the mines?", "A: Every day. The quiet most of all.", "M: And the dark. Can't sleep with all this sun." },
				new[] { "A: {icemage}Ice craft is not only for war, Jarl {jarl}. In the mines, it keeps the forges from melting the walls.", "J: Do you miss the mines?", "A: Every day. The quiet most of all.", "M: And the dark. Can't sleep with all this sun." },
				new[] { "A: {supportmage}My craft is mending, Jarl {jarl}. In the mines, there is always something to mend.", "J: Do you miss the mines?", "A: Every day. The quiet most of all.", "M: And the dark. Can't sleep with all this sun." },
				new[] { "J: How old are you, {ambassador}, if I may ask?", "A: You may. I am young, for a Dvergr.", "J: How young?", "A: Younger than your oldest tree, I think. Older than your walls." },
				new[] { "M: Jarl, does your {smith} ever sleep? I hear hammering at all hours.", "J: We keep a watch at night, not a Smith.", "M: Then someone's hammering who shouldn't be.", "S: That'll be {the smith}." },
				new[] { "A: In our halls, Jarl {jarl}, a guest brings a story. May I tell you ours?", "J: Please.", "A: The first Dvergr woke in the stone, under the roots of the world tree.", "A: We have been digging our way out ever since.", "M: Some of us are still digging." },
				new[] { "J: Is the treaty everything your elders hoped for?", "A: The elders hoped for more copper.", "J: They always do.", "A: They do. But they are content, Jarl {jarl}, and that is rare." },
				new[] { "M: What's that big pole in your plaza, Jarl?", "J: The maypole. For weddings, and dancing.", "M: Dvergr don't dance.", "A: Some of us dance. Badly, and only at home.", "S: Everyone dances at a Viking wedding." },
				new[] { "A: Your adventurers carry themselves well, Jarl {jarl}.", "J: They've been everywhere. Every biome there is.", "A: Then they may have seen our halls. We would not know. We keep our doors shut.", "M: Shut, barred and trapped, on the deep ones." },
				new[] { "J: What do the Dvergr eat, {ambassador}?", "A: Porridge, Jarl {jarl}. From the sap of the world tree.", "M: Every day. Every single day.", "S: Then you'll take some bread home with you." },
				new[] { "M: {elsa}Is it just me, or is it cold in here?", "J: Is it? I hadn't noticed.", "M: We noticed. Our beards noticed.", "A: Mind your manners." },
				new[] { "M: {notelsa}Nice fire, Jarl. Doesn't smoke, doesn't spit.", "J: Dry birch. We season it a full year.", "M: A whole year! Now that's patience. Dvergr patience.", "A: Mind your manners." },
				new[] { "M: {elsa}Could someone throw another log on the fire? Or five?", "J: The cold never bothered me anyway.", "M: It bothers us. Very much.", "S: I'll fetch the logs." },
				new[] { "A: Jarl {jarl}, my elders ask a favor.", "J: Name it.", "A: Black metal. Your people take it from the fulings, we hear.", "J: Our adventurers do, now and then.", "A: We would pay well for it." },
				new[] { "M: How many of you live here, Jarl?", "J: Enough to fill both taverns every night.", "M: Two taverns! In one city!", "A: Remarkable.", "M: Wasteful. One big one would do." },
				new[] { "J: Do you visit the other cities, {ambassador}?", "A: We send envoys to each of them, Jarl {jarl}.", "J: And how do we compare?", "A: An Ambassador does not answer that question.", "M: Best mead, though." },
				new[] { "A: There is a saying among my people, Jarl {jarl}. Measure twice, dig once.", "J: We say much the same about boats.", "M: And you still sink them.", "S: Only the ones our {smith} builds." },
				new[] { "A: Your {weaver}'s cloth is fine work, Jarl {jarl}.", "J: Linen from our own flax.", "A: We will take ten bolts, if your {merchant} allows.", "M: Twenty. The elders' robes are a disgrace." },
				new[] { "J: You should see our Harvest Festival, {ambassador}.", "A: Fireworks, I am told. And speeches.", "J: And a toast at the end.", "A: Then I hope the elders send us on the right day.", "S: We'll keep you a seat by the fire." },
				new[] { "M: Jarl, can I ask something? Why does your city have a moat?", "J: To keep out what crawls.", "M: Huh. We build underground. Nothing crawls through stone.", "A: Some things do.", "M: ...Some things do." },
				new[] { "J: What's the hardest thing about your work, {ambassador}?", "A: Smiling, Jarl {jarl}. The Dvergr are not built for it.", "M: We practice in front of the forge.", "A: It does not help." },
				new[] { "M: Your {brewer}'s good, Jarl. Better than ours.", "J: What do the Dvergr brew?", "M: Mushrooms, mostly.", "A: It is an acquired taste.", "M: Nobody's acquired it. We've all tried." },
				new[] { "A: Your roads are well kept, Jarl {jarl}. Stone the whole way to the gate.", "J: We like to see our friends coming.", "A: And your enemies.", "J: Them too. Earlier, mostly." },
				new[] { "A: We will be leaving in the afternoon, Jarl {jarl}.", "J: So soon?", "A: The road home is long, and the elders impatient.", "S: Then eat something before you go." }
			},
			new[]
			{
				new[] { "A: Jarl {jarl}. I bring the elders' greetings, and a list.", "J: Greetings first, then the list.", "A: As you wish. Greetings, then.", "M: The list is very long." },
				new[] { "J: {mistlands}How do your people fare in the mist?", "A: Well enough, Jarl {jarl}. The mist is thick this year, but our lanterns are bright.", "M: Bright, and blue, and they hum all night.", "J: Hum?", "M: Hum. You get used to it. No, you don't." },
				new[] { "J: {ashlands}How do your people fare in the south?", "A: Well enough, Jarl {jarl}. The ash is thick this year, but our walls are thicker.", "M: And hot. Everything's hot. My boots are hot.", "J: Your boots?", "M: Still hot. Right now. I can feel it." },
				new[] { "A: Is it so that the fulings had a king, Jarl {jarl}? My elders ask.", "J: Yagluth, the old stories call him. We tell them by the fire.", "A: And does he trouble your city?", "J: We keep our farms well away from his altar, just in case.", "M: Just in case. That's how the Dvergr do everything." },
				new[] { "J: Have the Dvergr ever been to the Deep North?", "A: Once, Jarl {jarl}. We went to dig. The ground there does not break.", "J: So what did you do?", "A: We came home. It is the only mine we ever gave up gladly.", "M: My uncle still can't feel his toes." },
				new[] { "M: {firemage}Our Ambassador could light every torch in your city at once, Jarl.", "J: Is that so?", "A: Every torch. Not at once.", "S: Please don't try it in the hall." },
				new[] { "M: {icemage}Our Ambassador could freeze your moat solid, Jarl.", "J: Is that so?", "A: Solid enough to walk on. Not to dance on.", "S: Please don't try it this winter." },
				new[] { "M: {supportmage}Our Ambassador could mend every bruise in your city by supper, Jarl.", "J: Is that so?", "A: Every bruise. Not the pride that comes with them.", "S: The pride's the worst part." },
				new[] { "A: We bring arrows, Jarl {jarl}, and black marble, and food for your stores.", "J: Our {merchant} will be glad of the marble.", "A: Marble lasts. That is why we like it.", "M: And it's heavy. That's why I don't." },
				new[] { "J: We lost {dead} not long ago, {ambassador}.", "A: I am sorry, Jarl {jarl}. The Dvergr will remember them too.", "J: And your people? Have you lost any?", "A: Some have passed. We carve their names in the stone, deep, so they last.", "S: Then tonight we'll drink to yours and ours." },
				new[] { "A: {nodead}Has {village} lost anyone of late, Jarl {jarl}?", "J: No one, I'm glad to say. And the Dvergr?", "A: None since the last snow. It was a quiet winter, for once.", "M: Quiet's good. Quiet's how we like it." },
				new[] { "A: {notelsa}Your hall is quiet, Jarl {jarl}, for a Viking hall.", "J: Only while we have guests.", "A: Then we are honored. The elders' hall is never quiet.", "M: Not while they're awake. Then it's the snoring." },
				new[] { "M: {elsa}Is that snow? Indoors?", "J: Sorry. It happens sometimes.", "M: Well, could it happen a bit less, please?", "A: Forgive my companion, Jarl {jarl}. We are not used to weather indoors." },
				new[] { "A: {elsa}{mistlands}Our mist is damp, Jarl {jarl}. Your cold is something else again.", "J: It grows on you, I promise.", "A: The Dvergr do not get used to things. We endure them." },
				new[] { "A: {elsa}{ashlands}After the Ashlands, I thought I would welcome the cold. I was wrong.", "J: It grows on you, I promise.", "A: The Dvergr do not get used to things. We endure them." },
				new[] { "J: Have you met Haldor, {ambassador}? The trader in the Black Forest?", "A: Everyone has met Haldor.", "M: One of ours, Haldor. Left the mines to sell trinkets to Vikings.", "A: And does very well at it, I hear." },
				new[] { "A: The elders asked me to look at your gates, Jarl {jarl}.", "J: And?", "A: They are good gates. The hinges, less so.", "M: Squeak like a cart wheel.", "S: I've been saying that for a year." },
				new[] { "J: Will you stay for supper?", "A: The elders expect us home, Jarl {jarl}.", "M: The elders can wait for supper.", "A: The elders have never waited for anything.", "S: Then we'll pack some for the road." },
				new[] { "A: May I ask, Jarl {jarl}, why stone, in a land of wood?", "J: Wood burns. We learned that the hard way.", "A: So did we, long ago. It is why we went under the mountain.", "M: That, and the rain." },
				new[] { "M: Jarl, about the copper.", "J: Your Ambassador already asked.", "M: Asked politely. I'm asking again, rudely.", "A: Please do not." },
				new[] { "A: Your people sing a great deal, Jarl {jarl}.", "J: We sing when we work, and when we drink.", "A: And when you fight, I am told.", "J: And when we lose at dice.", "M: We only sing when the elders aren't listening." },
				new[] { "J: What will you tell your elders about {village}?", "A: That the walls are strong, the mead stronger, and the Jarl strongest of all.", "J: Flattery, {ambassador}?", "A: Diplomacy, Jarl {jarl}. They are cousins." },
				new[] { "M: That's a fine throne, Jarl.", "J: It came with the hall.", "M: Our elders sit on stone. Cold stone. They'd trade a mine for a cushion.", "S: We have cushions to spare." },
				new[] { "A: {mistlands}The seekers have built a hive near one of our outposts, Jarl {jarl}.", "J: What will you do?", "A: Wait, and watch, and build our walls higher.", "M: And complain. Mostly complain." },
				new[] { "A: {ashlands}The Charred have raised a banner near one of our outposts, Jarl {jarl}.", "J: What will you do?", "A: Wait, and watch, and build our walls higher.", "M: And complain. Mostly complain." },
				new[] { "J: Do the Dvergr ever marry Vikings?", "A: It has happened, Jarl {jarl}. Rarely. The ceilings are a problem.", "M: For whom?", "A: For everyone.", "S: Taller doors. Problem solved." },
				new[] { "A: My elders ask whether {village} would take a Dvergr smith, for a season.", "J: Gladly. Our {smith} would learn a thing or two.", "M: Like how to cook on a forge. We all do.", "S: Not in our kitchen." },
				new[] { "J: Tell me something no Viking knows about the Dvergr.", "A: We do not like the dark, Jarl {jarl}. We only got used to it.", "M: That's why the lanterns. All the lanterns.", "J: I'd never have guessed." },
				new[] { "J: Is there anything the Dvergr envy us for, {ambassador}?", "A: Your sky, Jarl {jarl}. We pretend we do not care for it.", "M: We pretend very well.", "S: Your secret's safe here." },
				new[] { "A: Your hall is well built, Jarl {jarl}. Who drew the plans?", "J: Nobody, really. Every Viking here had a hand in it.", "A: In our halls, one builder draws the plans and a hundred argue with them.", "M: Two hundred." },
				new[] { "J: Do you have family, {ambassador}?", "A: A great many cousins, Jarl {jarl}. Most of them miners.", "M: Half of them owe me money.", "A: Not my cousins.", "M: Your cousins especially." },
				new[] { "J: What did the Dvergr think the first time they met Vikings?", "A: That you were loud, Jarl {jarl}, and tall, and in a great hurry.", "J: And now?", "A: Now we know you are loud, tall and in a great hurry, and we like you anyway." },
				new[] { "M: Jarl, your guards keep staring at us.", "J: They've never seen the Dvergr up close.", "M: Tell them we don't bite.", "A: Most of us do not bite.", "M: Most of us." },
				new[] { "A: The day grows old, Jarl {jarl}. Let us finish the list.", "J: How much of it is left?", "M: All of it.", "A: Most of it. Next time, perhaps." }
			}
		};

		/// <summary>
		/// Gets the mark of an Ambassador's kind of mage from its prefab
		/// </summary>
		/// <param name="prefab">The Ambassador's prefab name</param>
		/// <returns>The mark, or "" for a prefab that's none of the three</returns>
		internal static string MageMarkOf(string prefab)
		{
			if (prefab == EnvoyAmbassador.Prefabs[0])
			{
				return(FireMageMark);
			}
			else if (prefab == EnvoyAmbassador.Prefabs[1])
			{
				return(IceMageMark);
			}
			else if (prefab == EnvoyAmbassador.Prefabs[2])
			{
				return(SupportMageMark);
			}
			return("");
		}

		/// <summary>
		/// Picks a visit's script at random, never the one the city's last visit followed when there's another
		/// </summary>
		/// <param name="last">The script the city's last visit followed, or -1 for none</param>
		/// <param name="roll">A number from 0 to 1</param>
		/// <returns>The script, by its place in Scripts</returns>
		internal static int PickScript(int last, float roll)
		{
			int count = Scripts.Length;
			bool skip = (last >= 0 && last < count && count > 1);
			int choices = (skip ? count - 1 : count);
			int pick = System.Math.Min(choices - 1, System.Math.Max(0, (int)(roll * choices)));
			if (skip && pick >= last)
			{
				pick++;
			}
			return(pick);
		}

		/// <summary>
		/// Finds the next talk of a script that's had on a visit, from a place in it on
		/// </summary>
		/// <param name="script">The script, by its place in Scripts</param>
		/// <param name="from">The place of the first talk it could be</param>
		/// <param name="facts">What's true of the visit</param>
		/// <param name="names">What the tokens are filled in with</param>
		/// <param name="lines">Set to the talk's lines, as they're said</param>
		/// <returns>The talk's place in the script, or -1 once none is left</returns>
		internal static int NextTalk(int script, int from, Facts facts, Dictionary<string, string> names, out List<Line> lines)
		{
			lines = null;
			if (script < 0 || script >= Scripts.Length)
			{
				return(-1);
			}
			string[][] talks = Scripts[script];
			for (int i = System.Math.Max(0, from); i < talks.Length; i++)
			{
				lines = Talk(talks[i], facts, names);
				if (lines != null)
				{
					return(i);
				}
			}
			lines = null;
			return(-1);
		}

		/// <summary>
		/// Works out the lines of a talk said on a visit - none when its first line's marks or speaker leave it out, and
		/// otherwise every line whose marks, speaker and names fit, filled in
		/// </summary>
		/// <param name="talk">The talk, as it's written</param>
		/// <param name="facts">What's true of the visit</param>
		/// <param name="names">What the tokens are filled in with</param>
		/// <returns>The lines, or null when the talk isn't had or has fewer than two lines left</returns>
		internal static List<Line> Talk(string[] talk, Facts facts, Dictionary<string, string> names)
		{
			if (talk == null || talk.Length == 0 || !Fits(talk[0], facts, names) || !Present(talk[0][0], facts))
			{
				return(null);
			}
			List<Line> lines = new List<Line>();
			foreach (string line in talk)
			{
				if (Present(line[0], facts) && Fits(line, facts, names))
				{
					lines.Add(new Line { Speaker = line[0], Text = Fill(line.Substring(SpeakerLength), names) });
				}
			}
			return((lines.Count >= 2) ? lines : null);
		}

		/// <summary>
		/// Checks whether whoever says a line is there to say it - the other mage and the spouse may not be
		/// </summary>
		/// <param name="speaker">Who says it</param>
		/// <param name="facts">What's true of the visit</param>
		/// <returns>True when they are</returns>
		private static bool Present(char speaker, Facts facts)
		{
			if (speaker == Mage)
			{
				return(facts.HasMage);
			}
			else if (speaker == Spouse)
			{
				return(facts.HasSpouse);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a line's marks fit a visit and it has a name for each of its tokens
		/// </summary>
		/// <param name="line">The line, as it's written</param>
		/// <param name="facts">What's true of the visit</param>
		/// <param name="names">What the tokens are filled in with</param>
		/// <returns>True when they do</returns>
		internal static bool Fits(string line, Facts facts, Dictionary<string, string> names)
		{
			foreach (Match token in Tokens.Matches(line))
			{
				if (IsMark(token.Value))
				{
					if (!MarkFits(token.Value, facts))
					{
						return(false);
					}
				}
				else if (!names.TryGetValue(token.Value, out string name) || string.IsNullOrEmpty(name))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a token is a mark, rather than a name
		/// </summary>
		/// <param name="token">The token</param>
		/// <returns>True when it is</returns>
		internal static bool IsMark(string token)
		{
			return(token == MistlandsMark || token == AshlandsMark || token == ElsaMark || token == NotElsaMark || token == NoDeadMark || token == FireMageMark || token == IceMageMark || token == SupportMageMark);
		}

		/// <summary>
		/// Checks whether a mark fits a visit
		/// </summary>
		/// <param name="mark">The mark</param>
		/// <param name="facts">What's true of the visit</param>
		/// <returns>True when it does</returns>
		private static bool MarkFits(string mark, Facts facts)
		{
			switch (mark)
			{
				case MistlandsMark:
					return(!facts.Ashlands);
				case AshlandsMark:
					return(facts.Ashlands);
				case ElsaMark:
					return(facts.Elsa);
				case NotElsaMark:
					return(!facts.Elsa);
				case NoDeadMark:
					return(!facts.HasDead);
				default:
					return(mark == facts.MageMark);
			}
		}

		/// <summary>
		/// Fills in a line's names in one pass, so a name that reads like a token is said as it was given, and leaves
		/// its marks out
		/// </summary>
		/// <param name="text">The line, without who says it</param>
		/// <param name="names">What the tokens are filled in with</param>
		/// <returns>The line as it's said</returns>
		private static string Fill(string text, Dictionary<string, string> names)
		{
			return(Tokens.Replace(text, (Match token) => (IsMark(token.Value) ? "" : names[token.Value])));
		}

		/// <summary>
		/// Joins the names of the city's dead the way they're said (see QuestSpeech.JoinNames) - the latest MostDead of
		/// them, with the rest as "others"
		/// </summary>
		/// <param name="dead">The names, the latest to die last</param>
		/// <returns>The names, like "Alice, Jane and others", or "" for none</returns>
		internal static string DeadNames(List<string> dead)
		{
			int left = System.Math.Max(0, dead.Count - MostDead);
			List<string> names = dead.GetRange(left, dead.Count - left);
			if (left > 0)
			{
				names.Add(OtherDead);
			}
			return(QuestSpeech.JoinNames(names));
		}

		/// <summary>
		/// Adds what one of the city's shopkeepers is called to the names a talk is filled in with - "merchant Ragna" the
		/// first time a talk names them and "Ragna" after, or "merchant" and "the merchant" when the city has none loaded
		/// </summary>
		/// <param name="names">The names, added to</param>
		/// <param name="shopkeeper">Which shopkeeper, as Shopkeepers has it</param>
		/// <param name="name">Their first name, or "" for none</param>
		internal static void AddShopkeeper(Dictionary<string, string> names, string shopkeeper, string name)
		{
			bool named = !string.IsNullOrEmpty(name);
			names["{" + shopkeeper + "}"] = (named ? shopkeeper + " " + name : shopkeeper);
			names["{the " + shopkeeper + "}"] = (named ? name : "the " + shopkeeper);
		}
	}
}
