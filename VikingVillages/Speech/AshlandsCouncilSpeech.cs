namespace VikingVillages
{
	/// <summary>
	/// The scripts of the talks an Ambassador from the Ashlands has with a city's Jarl, in place of the Mistlands' (see
	/// EnvoyCouncilSpeech.ScriptsFor) - formal, but a Redbeard explorer's, with the other mage bolder still (see
	/// AshlandsDvergrSpeech)
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them. The lines are written the way
	/// EnvoyCouncilSpeech's are. The Ashlands' mages cast every kind of magic, so none is marked for a kind of mage
	/// </remarks>
	internal static class AshlandsCouncilSpeech
	{
		/// <summary>
		/// The scripts, each a list of talks in the order they're had
		/// </summary>
		internal static readonly string[][][] Scripts =
		{
			new[]
			{
				new[] { "A: Jarl {jarl}. The Redbeards of the south greet you.", "J: Be welcome in {village}, {ambassador}. You must be tired.", "A: Tired, and delighted. I had never seen this coast before.", "S: Then sit, and tell us what you think of it." },
				new[] { "J: How was the voyage up from the Ashlands?", "M: The sea stopped boiling on the second day. I nearly cried.", "A: It was a fair crossing, Jarl {jarl}.", "M: A thing with too many teeth followed us. That's what Ambassadors call fair." },
				new[] { "J: How do your people live in such heat?", "A: In the shade of what others left behind, Jarl {jarl}. The ruins there are vast.", "M: And we sleep in shifts. One sleeps, one fans.", "J: Does that work?", "M: For the one who sleeps." },
				new[] { "A: The Charred grow bolder, Jarl {jarl}. Our tower stands, but each month costs us more.", "J: What do they want?", "A: We have never found one that would say.", "M: I asked. It threw an axe." },
				new[] { "J: What is it you're searching for down there?", "A: Answers, Jarl {jarl}. A whole kingdom burned, and no one living knows why.", "M: And gemstones.", "A: Yes. Those too." },
				new[] { "A: I hear your adventurers have crossed many lands.", "J: They have, and they come home with the scars to show for it.", "A: Then I should like to see their maps. I would show them mine.", "M: Ours have burn holes. We call them lakes." },
				new[] { "J: You're a mage, {ambassador}. Which craft is yours?", "A: All of them I could learn. In the south, one is never enough.", "J: Isn't that hard?", "A: It is, Jarl {jarl}. But a fire does not care that you only studied ice." },
				new[] { "M: Jarl, do you play dice?", "J: Now and then. Why?", "M: No reason. How big is your treasury?", "A: That was a joke, Jarl {jarl}.", "S: It didn't sound like a joke." },
				new[] { "A: We have brought you flametal's story, if not much flametal.", "J: I've heard it falls from the sky.", "A: It rises from the ground, molten, and cools into a spire. You have moments to break it before it sinks.", "M: You learn to swing fast." },
				new[] { "J: Do you ever hear from the Dvergr of the mist?", "A: We write to the Whitebeards twice a year, Jarl {jarl}.", "J: And what do they write back?", "M: 'Please return our wisp torches.'" },
				new[] { "J: Is it true some trees there grow from the ash itself?", "A: They do. Black outside, and stubborn to the heart. Ashwood, we call it.", "M: It's the only wood I've met that hits back." },
				new[] { "A: May I open a window, Jarl {jarl}?", "J: Aren't you cold?", "A: I hope to be." },
				new[] { "M: What's that white stuff on the mountain, Jarl?", "J: Snow. Have you never seen it?", "M: I thought the Whitebeards made it up!", "A: We will stop there on the way home. For research.", "S: Take a sled." },
				new[] { "J: Tell me about the asksvin. Can they really be tamed?", "A: With vineberries, and patience, and a second pair of gloves.", "M: My sister has one. It's very sweet. She has one hand.", "J: And she kept it?", "M: The asksvin, yes." },
				new[] { "A: Your walls are sound, Jarl {jarl}. I have seen what siege engines do to worse ones.", "J: The Charred have siege engines?", "A: Old ones, that fling fire. We have learned to dismantle them.", "M: We borrowed one. It's my favorite thing." },
				new[] { "J: {notelsa}Is there anything you need while you're here?", "A: Cold water, if it is not too much to ask.", "J: The well's full of it.", "M: A whole well of it! Did you hear that? A whole well!" },
				new[] { "A: {elsa}There is ice on your goblet, Jarl {jarl}. In summer.", "J: It does that around me.", "A: Then name your price. The south would pay in gemstones.", "J: The cold never bothered me anyway. It's yours for nothing." },
				new[] { "J: Do you ever fear you'll be lost out there?", "A: One is only lost if one had somewhere to be, Jarl {jarl}.", "M: We've been lost eleven times. We named all eleven places." },
				new[] { "M: Can I say something about the food here, Jarl?", "J: Is it bad?", "M: It's not on fire, it's not biting, and there's seconds.", "A: You will not hear higher praise from a Redbeard.", "S: I'll tell our {chef}." },
				new[] { "A: I would propose a trade of knowledge, Jarl {jarl}. Your sea charts for ours.", "J: Where do yours lead?", "A: South, until the paper chars.", "J: Ours stop well before that. Agreed." },
				new[] { "J: What was the fallen kingdom like, before?", "A: Proud. They carved their own faces over every door.", "M: Big noses, all of them.", "A: They worshipped a green flame. We do not yet know what answered.", "S: I'm not sure I'd want to." },
				new[] { "M: Jarl, who's the fastest runner in the city?", "J: One of our adventurers, I'd think.", "M: Good. I've got five coins on me.", "A: You will not race the Jarl's people.", "M: I've already told them where to start." },
				new[] { "A: The Redbeards do not sign treaties lightly, Jarl {jarl}. We dislike sitting still.", "J: Yet here you are.", "A: Here I am. Take it for the compliment it is." }
			},
			new[]
			{
				new[] { "A: Jarl {jarl}! It is good to stand in your hall.", "J: And good to have you, {ambassador}. What news do you bring?", "A: Some good, some bad, and some I do not have a word for yet.", "M: I say we start with that one." },
				new[] { "J: The strange news first, then.", "A: A ruin opened in the ash this spring, Jarl {jarl}. The wind uncovered it. No map shows it.", "J: What's inside?", "A: Stairs. A great many stairs.", "M: I stopped counting when my torch went out." },
				new[] { "J: And the bad news?", "A: A warband of Charred reached our tower's gate. We lost the gate.", "J: But not the tower?", "A: Not the tower. We build the second gate thicker than the first.", "M: This is the ninth gate." },
				new[] { "J: Then let's have the good.", "A: Our camps have never been so full. Every young Redbeard wants to come south.", "M: They hear about the gemstones. Nobody tells them about the morgen.", "J: What's a morgen?", "M: See? Nobody tells you." },
				new[] { "J: So what is a morgen?", "A: Bone and hunger, Jarl {jarl}, and it rolls.", "J: It rolls?", "M: Downhill. Uphill. Through doors." },
				new[] { "A: Your city is brave to build so near the sea.", "J: It feeds us, and it brings us friends like you.", "A: Ours tried to cook me. Yours is much better mannered." },
				new[] { "M: Jarl, is it true you can just drink from the river?", "J: Of course. Can't you?", "M: Ours is lava.", "A: Not all of it.", "M: Name one that isn't." },
				new[] { "J: How did you become an Ambassador?", "A: I was the only one at the camp who had not insulted a Jarl.", "M: I had insulted two.", "J: Which two?", "M: I'd rather not say, Jarl. One's got a long memory." },
				new[] { "A: Have you any old ruins nearby, Jarl {jarl}?", "J: A few. Mostly stones and skeletons.", "A: May we look?", "J: You'd be doing us a favor.", "M: I love this place!" },
				new[] { "J: What does the south sound like, at night?", "A: It crackles, Jarl {jarl}. The ground never quite sleeps.", "M: And there's a hum. Far off, like something big snoring.", "J: What is it?", "A: We have agreed not to wake it." },
				new[] { "J: Do you hire Vikings, as the Dvergr of the mist do?", "A: Gladly. They laugh in the wrong places, but they never run.", "M: One of ours keeps singing at the Charred. I think they hate it." },
				new[] { "M: {elsa}Jarl, could you do that frost thing on my boots?", "J: Hold still, then.", "M: Ohhh. Oh, that's the stuff.", "A: I may have to go home alone, Jarl {jarl}." },
				new[] { "M: {notelsa}Jarl, may I put my feet in your well?", "J: Is something wrong with them?", "M: They've been warm for six years.", "A: Forgive us. I was about to ask the same." },
				new[] { "A: Our healers would trade for your herbs, Jarl {jarl}. Little grows in ash.", "J: What would you give for them?", "A: Salves for burns. We have become very good at those." },
				new[] { "J: Our {smith} has asked about flametal.", "A: Let them ask me. It must be worked hot, and quickly, and without fear.", "M: And without sleeves.", "S: I'll warn {the smith} about the sleeves." },
				new[] { "J: Are the elders of the south like those of the mist?", "A: We have captains, not elders. They change whenever one gets lost.", "M: I was captain for an afternoon once.", "J: What happened?", "M: I got found." },
				new[] { "A: There is a banner in your hall I do not know.", "J: It's from my grandmother's ship.", "A: Where did it sail?", "J: Nobody's sure. She never drew a map.", "A: Then that is the saddest thing I have heard today, Jarl {jarl}." },
				new[] { "M: What do you do for fun here, Jarl?", "J: We feast, we dance, we play dice.", "M: And between the dice?", "J: More dice.", "M: We should've come years ago." },
				new[] { "J: You've seen fortresses fall, {ambassador}. What brings one down?", "A: Pride, most often. Then ladders.", "J: I'll watch for both." },
				new[] { "A: I must ask, Jarl {jarl}. Would you ever come south and see it?", "J: Would I be safe?", "A: No. But you would never forget it.", "S: I'd never forget it either. I'd be the one waiting here." },
				new[] { "M: I dug up a drinking horn last winter, Jarl. A thousand years old.", "J: What did you do with it?", "M: Drank from it. What else is it for?", "A: And was ill for a week.", "M: Best week of my life." },
				new[] { "J: The Charred, {ambassador}. Were they people once?", "A: Soldiers, we think. They still keep ranks. They still change the guard.", "J: That's a sad thing.", "A: It is. I salute them sometimes, before we fight." },
				new[] { "A: The tide will turn by the afternoon, Jarl {jarl}, and we with it.", "J: Stay longer, next time.", "M: Is there snow, next time?", "J: If you come in winter.", "M: We're coming in winter." }
			},
			new[]
			{
				new[] { "A: Jarl {jarl}. I present the Redbeards' respects, and this rock.", "J: Thank you. What kind of rock is it?", "A: We do not know. That is why it is a gift.", "S: It'll look very well on the shelf." },
				new[] { "J: How do your people fare in the south?", "A: Thinner than last year, and richer. It is much the same every year.", "M: My eyebrows are growing back, thank you for asking.", "J: I'm glad to hear it." },
				new[] { "J: {village} remembers its dead this season, {ambassador}. We lost {dead}.", "A: Then tell me one thing each of them loved, Jarl {jarl}, and I will carry it south.", "J: Why south?", "A: We tell such things to the great fire. It has never forgotten a name.", "S: That's kindly done." },
				new[] { "A: {nodead}I see no fresh runes by your gate, Jarl {jarl}. The year has been kind?", "J: It has. Everyone who sat here last season sits here still.", "A: Then drink to it, loudly. In the south, we drink to every full table.", "M: Any table, really." },
				new[] { "J: Have you ever come face to face with whoever rules down there?", "A: No one has, and written it down after.", "M: There's a page in the journal that just says 'Big'.", "J: Who wrote that?", "A: We only found the journal." },
				new[] { "M: I've a riddle, Jarl. What's red, and brave, and always hungry?", "J: A Redbeard?", "M: I was going to say a fox. But yours is better." },
				new[] { "A: We found a bell in the ash, Jarl {jarl}. No tower near it for miles.", "J: Did you ring it?", "A: My companion did.", "M: Everyone would have rung it.", "A: Everything within a mile came to see who had." },
				new[] { "J: What would you change about the south, if you could?", "A: Nothing, Jarl {jarl}. It is the last honest place there is.", "M: A breeze. I'd change the breeze. There isn't one." },
				new[] { "A: Your people name their weapons, I hear.", "J: The good ones. Don't yours?", "A: We name our boots. They save us more often." },
				new[] { "M: My boots are called Hop and Skip, Jarl.", "J: What happened to Jump?", "M: Lava." },
				new[] { "J: The Whitebeards say the south is no place for sensible folk.", "A: They are right, Jarl {jarl}. We have never sent any.", "M: One got in once. We sent them back.", "S: Poor thing." },
				new[] { "A: I would like to send you an apprentice, for a season.", "J: To learn what?", "A: How to stay in one place. None of us can teach it.", "S: We'll give them a garden." },
				new[] { "M: {elsa}Do you do ice sculptures, Jarl?", "J: I've been known to. What would you like?", "M: Me! But taller.", "A: Please do not encourage this, Jarl {jarl}." },
				new[] { "M: {notelsa}Do you ever get tired of being Jarl, Jarl?", "J: Only on days with a lot of papers.", "M: You could come and dig with us on those days.", "A: Everyone we meet is asked. The gate guards were asked." },
				new[] { "J: How do you cross ground that burns?", "A: Quickly, and in single file, behind whoever lost at dice.", "M: I've terrible luck and excellent burns.", "J: I'll keep you away from our tables, then." },
				new[] { "A: There are valkyries in the ash, Jarl {jarl}. Fallen ones.", "J: Fallen? From where?", "A: From the last great battle, we believe. They fly still, and they are not themselves.", "S: What a dreadful thing. Can they be helped?" },
				new[] { "J: Our {brewer} would like to know what you drink.", "A: Anything wet, Jarl {jarl}.", "M: We made a wine from vineberries once. It ate the cup.", "J: I won't pass that on.", "S: No, do. {the brewer} will want to try it." },
				new[] { "A: What does {village} hope for, Jarl {jarl}? In a hundred years?", "J: To still be standing, and still be loud.", "A: Then I will tell my kin to look for the noise." },
				new[] { "M: Jarl, how do you feel about a small volcano?", "J: Where?", "M: Just in general.", "A: No one is permitted to build one.", "M: Yet." },
				new[] { "J: You smile more than I expected of an Ambassador.", "A: I have been chased by most things that live, Jarl {jarl}, and some that do not. A chair is a joy.", "M: We've tried every chair since the gate." },
				new[] { "A: Your {merchant} offered me a map, Jarl {jarl}, and swore it was true.", "J: And is it?", "A: Not in the least. I bought two.", "S: That sounds like {the merchant}." },
				new[] { "J: If trouble ever came here, would the Redbeards stand with us?", "A: We would be here before you finished asking.", "M: We'd be a bit late. We'd stop to look at things.", "A: Before you finished asking twice, then." },
				new[] { "J: What shall I put in my own journal about today?", "A: That we came as strangers to this shore, and the shore was kind.", "M: And that I won at dice.", "J: You haven't played yet.", "M: Leave a space." }
			}
		};
	}
}
