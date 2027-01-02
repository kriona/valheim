using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a player does with a viking - talking to it, naming it, and opening its inventory to hand it gear, which it
	/// puts on or takes off - and the greeting it gives a stranger
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Has a player talk to the viking, or with the alternate key down name it, when it's a PC viking that isn't
		/// their enemy - its owner answers. Only a viking of a village a player founded can be named (see Nameable), and
		/// not one whose village doesn't welcome the player (see VillageFavor), who's told why, a city's viking that brought the player food after their respawn
		/// hands it over in place of talking (see GiveAid), and a city's Merchant opens their shop in place of talking (see
		/// TraderWindow.AskShop)
		/// </summary>
		/// <param name="user">Who's talking to it</param>
		/// <param name="hold">Whether the key is held</param>
		/// <param name="alt">Whether the alternate key is down</param>
		/// <returns>False, so the player doesn't reach out to it</returns>
		public bool Interact(Humanoid user, bool hold, bool alt)
		{
			if (hold || !CanTalkTo(user as Player))
			{
				return(false);
			}
			if (AltKey.Use(alt))
			{
				string why = VillageFavor.WhyNotLocal(VillageFavor.HomeOf(humanoid));
				if (why != null)
				{
					VillageFavor.Refuse(why);
				}
				else if (VikingNames.CanName() && TextInput.instance != null && Nameable())
				{
					TextInput.instance.RequestText(this, "$hud_rename", VikingNames.MaxLength);
					naming = this;
					nextNamingPing = Time.time + NamingPingInterval;
					nview.InvokeRPC(NamingRpc, user.GetZDOID(), true);
				}
				return(false);
			}
			// A city's viking that brought the player food after their respawn hands it over in place of talking
			if (user == Player.m_localPlayer && AidOffered(Player.m_localPlayer))
			{
				AskForAid(Player.m_localPlayer);
				return(false);
			}
			if (user == Player.m_localPlayer && CanTradeWith(Player.m_localPlayer))
			{
				TraderWindow.AskShop(this);
				return(false);
			}
			nview.InvokeRPC(TalkRpc, user.GetZDOID());
			// A merchant opens their wares as they answer, once they've come to the village's middle and until they leave
			if (IsMerchant() && user == Player.m_localPlayer && TradesNow())
			{
				TraderWindow.Open(this);
			}
			return(false);
		}

		/// <summary>
		/// Keeps the viking the local player is naming facing them while the box to name it is open, telling its owner
		/// every NamingPingInterval seconds, and closes the box once the viking gets more than NamingRange from the
		/// player - in a fight, say - call it from the plugin's Update
		/// </summary>
		public static void UpdateNaming()
		{
			if (ReferenceEquals(naming, null))
			{
				return;
			}
			TextInput input = TextInput.instance;
			// A viking that unloaded has no one to give the name to
			if (naming == null)
			{
				if (input != null && ReferenceEquals(input.m_queuedSign, naming))
				{
					input.Hide();
					input.m_queuedSign = null;
				}
				naming = null;
				return;
			}
			bool open = (input != null && input.m_panel != null && input.m_panel.activeSelf && ReferenceEquals(input.m_queuedSign, naming));
			Player player = Player.m_localPlayer;
			bool valid = (naming.nview != null && naming.nview.IsValid());
			if (open && player != null && valid && Vector3.Distance(player.transform.position, naming.transform.position) > NamingRange)
			{
				input.Hide();
				input.m_queuedSign = null;
				open = false;
			}
			if (!open || player == null || !valid)
			{
				if (player != null && valid)
				{
					naming.nview.InvokeRPC(NamingRpc, player.GetZDOID(), false);
				}
				naming = null;
				return;
			}
			if (Time.time >= nextNamingPing)
			{
				nextNamingPing = Time.time + NamingPingInterval;
				naming.nview.InvokeRPC(NamingRpc, player.GetZDOID(), true);
			}
		}

		/// <summary>
		/// Has the viking stand facing the player naming it while the box to name it is open, on its owner, unless it has
		/// a fight to go to - for NamingHold seconds after each word that it's still open, and NamingLinger once it closes
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		/// <param name="open">Whether the box is still open</param>
		private void RPC_Naming(long sender, ZDOID playerId, bool open)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(playerId) : null);
			Player player = ((found != null) ? found.GetComponent<Player>() : null);
			if (!CanTalkTo(player))
			{
				return;
			}
			if (open)
			{
				// A viking that doesn't know the player greets them as they go to name it, or gets to know them quietly when
				// it can't, so they see the name they give it
				if (!GreetIfStranger(player))
				{
					VikingSpeech.Meet(humanoid, player.GetPlayerID());
				}
				greeting = player;
				greetUntil = Time.time + NamingHold;
				playerLastNear[player.GetZDOID()] = Time.time;
			}
			else if (greeting == player)
			{
				greetUntil = Mathf.Min(greetUntil, Time.time + NamingLinger);
			}
		}

		/// <summary>
		/// Until when the viking leaves its gear as it is, while a player has its inventory open, in Time.time seconds
		/// </summary>
		private float gearHeldUntil;

		/// <summary>
		/// Since when each piece of its own gear the viking would wear has sat in its inventory unworn, in Time.time
		/// seconds, and when it next looks for any
		/// </summary>
		private readonly Dictionary<ItemDrop.ItemData, float> unwornSince = new Dictionary<ItemDrop.ItemData, float>();
		private float nextGearCheck;

		/// <summary>
		/// How long the viking leaves gear of its own it would wear in its inventory before putting it on, and how often
		/// it looks for any, in seconds
		/// </summary>
		private const float PutOnDelay = 10f;
		private const float GearCheckInterval = 2f;

		/// <summary>
		/// Puts a piece of gear on as its change in the body's queue is done (see PlayerLikeVikingBody.UpdateGearChanges), the
		/// way the viking takes up gear it found (see VikingCore.TakeUpGear), or takes it off - from its back too, when
		/// it's sheathed there
		/// </summary>
		/// <param name="change">The change</param>
		/// <param name="item">The piece it's for - its item, or the one in the other hand</param>
		private void ChangeGear(PlayerLikeVikingBody.GearChange change, ItemDrop.ItemData item)
		{
			if (change.PutOn)
			{
				if (viking != null && change.Chosen)
				{
					viking.Wear(item);
				}
				else if (viking != null && !GearHeld())
				{
					bool tookUp = viking.TakeUpGear(item, out ItemDrop.ItemData replaced);
					if (change.Found)
					{
						FoundGearDone(item, tookUp, replaced);
					}
				}
				return;
			}
			// Takes a sheathed piece off the viking's back too
			humanoid.UnequipItem(item, true);
		}

		/// <summary>
		/// Has the viking switch to gear of its own that's better than what it has - armor for a slot it has nothing in
		/// or better than what it wears there, or a better shield, like gear a player took off it, gave it or had it swap
		/// for something worse - once it has sat in its inventory unused for PutOnDelay seconds, while no player has its
		/// inventory open, on its owner
		/// </summary>
		private void UpdatePutOn()
		{
			if (Time.time < nextGearCheck)
			{
				return;
			}
			nextGearCheck = Time.time + GearCheckInterval;
			if (viking == null || GearHeld() || humanoid.IsDead())
			{
				unwornSince.Clear();
				return;
			}
			// Weapons are left out - the viking picks the best of its own as each fight calls for (see
			// VikingCore.ChooseWeapon) - and so are its dverger circlet and helmets, while it puts those on and takes them
			// off as it wants light (see VikingCore.UpdateTorch)
			List<ItemDrop.ItemData> unworn = humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => IsGear(item) && !item.IsWeapon() && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item) && !humanoid.IsItemEquiped(item) && !viking.SwapsForLight(item) && viking.WouldTakeUp(item));
			List<ItemDrop.ItemData> forgotten = new List<ItemDrop.ItemData>();
			foreach (ItemDrop.ItemData item in unwornSince.Keys)
			{
				if (!unworn.Contains(item))
				{
					forgotten.Add(item);
				}
			}
			foreach (ItemDrop.ItemData item in forgotten)
			{
				unwornSince.Remove(item);
			}
			foreach (ItemDrop.ItemData item in unworn)
			{
				if (!unwornSince.TryGetValue(item, out float since))
				{
					unwornSince[item] = Time.time;
				}
				else if (Time.time - since >= PutOnDelay)
				{
					body.QueueGear(item, true, false);
				}
			}
		}

		/// <summary>
		/// Has the viking stand facing a player who has its inventory open and leave its gear as it is, for NamingHold
		/// seconds - called every frame the inventory is open, on the viking's owner, which the player's client is
		/// </summary>
		/// <param name="player">The player</param>
		public void HoldForInventory(Player player)
		{
			if (player == null)
			{
				return;
			}
			greeting = player;
			greetUntil = Time.time + NamingHold;
			gearHeldUntil = Time.time + NamingHold;
			playerLastNear[player.GetZDOID()] = Time.time;
		}

		/// <summary>
		/// Lets the viking go back to what it was doing and look after its gear again, once a player has closed its
		/// inventory, after facing them NamingLinger seconds more
		/// </summary>
		public void ReleaseInventory()
		{
			gearHeldUntil = 0f;
			greetUntil = Mathf.Min(greetUntil, Time.time + NamingLinger);
		}

		/// <summary>
		/// Checks whether the viking leaves its gear as it is - not equipping, drawing, sheathing or swapping anything -
		/// while a player has its inventory open
		/// </summary>
		/// <returns>True while it does</returns>
		public bool GearHeld()
		{
			return(Time.time < gearHeldUntil);
		}

		/// <summary>
		/// Checks whether players can name the viking - one living in a village a player founded at a bonfire of theirs
		/// (see Village.IsFounded), never a farm's village, a city's or a traveler
		/// </summary>
		/// <returns>True when they can</returns>
		internal bool Nameable()
		{
			if (IsTraveler())
			{
				return(false);
			}
			Village home = VillageFavor.HomeOf(humanoid);
			return(home != null && home.IsFounded());
		}

		/// <summary>
		/// Gets the viking's name for the box to rename it
		/// </summary>
		/// <returns>The name, or ""</returns>
		public string GetText()
		{
			return(VikingNames.GetRaw(humanoid));
		}

		/// <summary>
		/// Names the viking what the player typed - its owner names it
		/// </summary>
		/// <param name="text">The name</param>
		public void SetText(string text)
		{
			if (nview != null && nview.IsValid())
			{
				nview.InvokeRPC(NameRpc, (text ?? "").Trim(), VikingNames.LocalAuthor());
			}
		}

		/// <summary>
		/// Names the viking, on its owner, and has it answer to its new name - turning down "Viking" or nothing, which
		/// would take its name away, and a creature's, a legend's, a player's or a fellow viking's name (see
		/// VikingNames.Judge). Only a viking players can name takes one (see Nameable)
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="name">The name</param>
		/// <param name="author">Who named it</param>
		private void RPC_Name(long sender, string name, string author)
		{
			if (!nview.IsOwner() || !VikingCore.IsPlayerLikeViking(humanoid) || !Nameable())
			{
				return;
			}
			bool renamed = (VikingNames.Get(humanoid).Length > 0);
			string plain = VikingNames.Plain(name);
			VikingNames.Verdict verdict = VikingNames.Judge(humanoid, village, plain);
			if (verdict != VikingNames.Verdict.Taken)
			{
				// Markup is said as it was typed, so the line shows what was wrong with it. It's said even in its sleep, so the
				// player isn't left wondering why the name didn't take
				string filtered = VikingNames.Filter(plain, author);
				string shown = ((verdict == VikingNames.Verdict.Markup) ? VikingNames.Literal(filtered) : filtered.RemoveRichTextTags());
				if (!VillageDvergrSpeech.Say(humanoid, DvergrMoment.Refused, VikingSpeech.TalkTime, VikingSpeech.TalkCull, true, shown))
				{
					VikingSpeech.Say(humanoid, VikingSpeech.Refused(verdict, shown), VikingSpeech.TalkTime, VikingSpeech.TalkCull, true);
				}
				return;
			}
			VikingNames.Set(humanoid, plain, author);
			string named = VikingNames.Get(humanoid);
			if (named.Length > 0 && !VillageDvergrSpeech.Say(humanoid, DvergrMoment.Named, VikingSpeech.TalkTime, VikingSpeech.TalkCull, false, named))
			{
				VikingSpeech.Say(humanoid, VikingSpeech.Named(humanoid, named, renamed), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
		}

		/// <summary>
		/// Takes coins a player uses on a city's Jarl as payment for its Player House (see CityPlayerHouse.Buy), and
		/// leaves anything else used on the viking to the game
		/// </summary>
		/// <param name="user">Who used it</param>
		/// <param name="item">The item</param>
		/// <returns>True when the coins were taken up</returns>
		public bool UseItem(Humanoid user, ItemDrop.ItemData item)
		{
			Player player = user as Player;
			return(player != null && active && CanTalkTo(player) && CityPlayerHouse.Buy(village, humanoid, player, item));
		}

		/// <summary>
		/// Checks whether the viking is a city's Jarl a player can ask for its Player House (see CityPlayerHouse.Sells)
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>True when it is</returns>
		public bool SellsHouse(Player player)
		{
			return(active && CanTalkTo(player) && CityPlayerHouse.Sells(village, humanoid));
		}

		/// <summary>
		/// Asks the viking, a city's Jarl, to sell a player its Player House (see CityPlayerHouse.Sell)
		/// </summary>
		/// <param name="player">The player</param>
		public void BuyHouse(Player player)
		{
			if (SellsHouse(player))
			{
				CityPlayerHouse.Sell(village, humanoid, player);
			}
		}

		/// <summary>
		/// Sent by the player buying a city's Player House to its Jarl's owner, with the coins they paid that aren't in the
		/// treasury's chests (see RPC_HouseCoins)
		/// </summary>
		private const string HouseCoinsRpc = "vv_CityHouseCoins";

		/// <summary>
		/// Hands the viking, a city's Jarl, the coins paid for its Player House that couldn't go in the treasury's chests
		/// (see CityPlayerHouse.Sell)
		/// </summary>
		/// <param name="coins">How many</param>
		public void TakeHouseCoins(int coins)
		{
			nview.InvokeRPC(HouseCoinsRpc, coins);
		}

		/// <summary>
		/// Carries coins paid for the city's Player House as loot on the Jarl's owner, for the Jarl to put away in the
		/// city's chests (see KeepCoins)
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="coins">How many, at most the house's price</param>
		private void RPC_HouseCoins(long sender, int coins)
		{
			if (nview.IsOwner())
			{
				KeepCoins(Mathf.Min(coins, CityPlayerHouse.Price), "the Player House");
			}
		}

		/// <summary>
		/// Gets the key's line for buying the city's Player House for the hover text of a player who can talk to the viking,
		/// while it's the Jarl and the house is for sale (see CityPlayerHouse.Prompt)
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>The line, or ""</returns>
		public string HousePrompt(Player player)
		{
			return((active && CanTalkTo(player)) ? CityPlayerHouse.Prompt(village, humanoid) : "");
		}

		/// <summary>
		/// Checks whether a player can talk to the viking - it's a PC or NPC viking, alive, and not their enemy
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>True when they can</returns>
		public bool CanTalkTo(Player player)
		{
			return(player != null && humanoid != null && !humanoid.IsDead() && nview != null && nview.IsValid() && VikingCore.IsPlayerLikeViking(humanoid) && !BaseAI.IsEnemy(humanoid, player));
		}

		/// <summary>
		/// Answers a player talking to the viking, on its owner - in a fight or swimming it's busy, asleep it's sleepy and at
		/// a story by the fire it hushes them (see FiresideSpeech.Shush), it greets
		/// a player it has never met as a stranger with a wave and remembers them, and chats with one it knows (see
		/// VillageAnswer) or tells them its news of them (see VikingNewsStore), turning to them for TalkFaceTime seconds
		/// either way, and noting the talk once it has said its piece (see VikingIdentity.Answered)
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		private void RPC_Talk(long sender, ZDOID playerId)
		{
			// What it says is picked for it, so an NPC viking only says what NPC vikings say (see VikingSpeech.Says)
			Character speaker = VikingSpeech.Speaker;
			VikingSpeech.Speaker = humanoid;
			try
			{
				AnswerTalk(playerId);
			}
			finally
			{
				VikingSpeech.Speaker = speaker;
			}
		}

		/// <summary>
		/// Answers a player talking to the viking (see RPC_Talk) - one of a Dvergr envoy about its visit (see
		/// EnvoyLife.AnswerPlayer)
		/// </summary>
		/// <param name="playerId">The player's ZDO</param>
		private void AnswerTalk(ZDOID playerId)
		{
			if (!nview.IsOwner() || Time.time < nextAnswer)
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(playerId) : null);
			Player player = ((found != null) ? found.GetComponent<Player>() : null);
			if (!CanTalkTo(player))
			{
				return;
			}
			if (OfEnvoy())
			{
				EnvoyDay()?.AnswerPlayer(player);
				return;
			}
			nextAnswer = Time.time + TalkAnswerInterval;
			if (ai.m_targetCreature != null)
			{
				if (!VillageDvergrSpeech.Say(humanoid, DvergrMoment.Busy, VikingSpeech.QuickTime, VikingSpeech.TalkCull, false))
				{
					VikingSpeech.Say(humanoid, VikingSpeech.Busy(), VikingSpeech.QuickTime, VikingSpeech.TalkCull);
				}
				return;
			}
			if (humanoid.IsSwimming())
			{
				if (!VillageDvergrSpeech.Say(humanoid, DvergrMoment.Swimming, VikingSpeech.QuickTime, VikingSpeech.TalkCull, false))
				{
					VikingSpeech.Say(humanoid, VikingSpeech.Swimming(), VikingSpeech.QuickTime, VikingSpeech.TalkCull);
				}
				return;
			}
			if (inBed)
			{
				if (!VillageDvergrSpeech.Say(humanoid, DvergrMoment.Sleepy, VikingSpeech.TalkTime, VikingSpeech.TalkCull, true))
				{
					VikingSpeech.Say(humanoid, VikingSpeech.Sleepy(), VikingSpeech.TalkTime, VikingSpeech.TalkCull, true);
				}
				return;
			}
			if (FiresideSpeech.Shush(humanoid))
			{
				return;
			}
			playerLastNear[player.GetZDOID()] = Time.time;
			// A city's gate guard opens their closed gate at night for any player who asks, known or not
			string gateAnswer = CityGateAnswer(player);
			if (gateAnswer != null)
			{
				VikingSpeech.Say(humanoid, gateAnswer, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				greeting = player;
				greetUntil = Time.time + TalkFaceTime;
				return;
			}
			if (VikingSpeech.Knows(humanoid, player.GetPlayerID()))
			{
				string guest = DvergrGuestAnswer(player);
				if (guest != null)
				{
					SayAsTraveler(guest);
					greeting = player;
					greetUntil = Time.time + TalkFaceTime;
					VikingIdentity.Answered(nview, player.GetPlayerID(), true);
					return;
				}
				// A Dvergr leaves the village's talk, the news and the gossip to its vikings
				if (VillageDvergrSpeech.Say(humanoid, (IsNight() ? DvergrMoment.ChatNight : DvergrMoment.ChatDay), VikingSpeech.TalkTime, VikingSpeech.TalkCull, false, player.GetPlayerName()))
				{
					greeting = player;
					greetUntil = Time.time + TalkFaceTime;
					VikingIdentity.Answered(nview, player.GetPlayerID(), true);
					return;
				}
				string news = VikingNewsStore.Tell(humanoid, player, NewsBiome());
				string answer = (news ?? (active ? (IsTraveler() ? TravelerAnswer(player) : VillageAnswer(player)) : RoadAnswer(player)));
				VikingSpeech.Say(humanoid, answer, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				greeting = player;
				greetUntil = Time.time + TalkFaceTime;
				VikingIdentity.Answered(nview, player.GetPlayerID(), true);
				// A player who shrugs just after gets some gossip (see ShrugBack)
				answeredPlayer = player.GetZDOID();
				answeredAt = Time.time;
				return;
			}
			Greet(player, TalkFaceTime, true);
		}

		/// <summary>
		/// Picks what a viking at home says when a player it knows talks to it - about its training while it trains on the
		/// village's dummy (see TrainingAnswer), and now and then about the player wearing no
		/// clothes (see VikingClothesSpeech), the training weapon in their hand (see VikingTrainingSpeech), the player
		/// wearing a city's colors (see CityColorSpeech), its city's Jarl being away (see JarlSpeech), a quest of its
		/// village's (see QuestAnswer), a city's Harvest Festival (see FestivalAnswer), a traveler visiting (see
		/// VisitAnswer), its village going by its name (see VillageNamesakeSpeech), the village on the
		/// other side of its village's portal (see VillagePortalSpeech), a city's Player House for sale, from its Jarl
		/// (see CityPlayerHouse), a city viking's spouse who died (see CitySpouseSpeech), being its city's Jarl or married
		/// to them (see JarlSpeech), its living spouse while they aren't there (see CitySpouseSpeech), how well its city's
		/// Jarl does (see JarlSpeech), its work in its city (see CityWorkSpeech), living in an
		/// Ashlands city (see AshlandsCitySpeech), one of its village who died that it knew (see FallenSpeech), being old
		/// friends or how the player is doing (see VikingFriendSpeech), the one of Frozen's folk it's named after (see
		/// VikingFrozenSpeech), or a runestone of the biome it stands in or of someone with its name (see VikingLoreSpeech)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line</returns>
		private string VillageAnswer(Player player)
		{
			string name = player.GetPlayerName();
			bool friends = VikingIdentity.OldFriends(nview, player.GetPlayerID());
			string own = VikingNames.Get(humanoid);
			string villageName = VillageNames.Get(village);
			return(LineMemory.FirstSaid(
				() => TrainingAnswer(name),
				() => LookoutAnswer(name),
				() => VikingClothesSpeech.Chat(player),
				() => VikingTrainingSpeech.Chat(player),
				() => CityColorSpeech.Chat(village, player),
				() => JarlAwayAnswer(name),
				() => QuestAnswer(player),
				() => FestivalAnswer(player),
				() => WeddingAnswer(player),
				() => VisitAnswer(player),
				() => VillageNamesakeSpeech.Chat(own, villageName, name),
				() => VillagePortalSpeech.Chat(village, name),
				() => CityPlayerHouse.OfferFor(village, nview.GetZDO(), humanoid, name),
				() => CitySpouseSpeech.ChatFor(humanoid, nview.GetZDO(), name),
				() => JarlOwnAnswer(name),
				() => JarlSpouseAnswer(name),
				() => SpouseAnswer(name),
				() => JarlPraiseAnswer(name),
				() => WorkAnswer(name),
				() => AshlandsLifeAnswer(name),
				() => FallenSpeech.ChatAbout(humanoid, village, name),
				() => VikingFriendSpeech.Chat(friends, name),
				() => VikingFrozenSpeech.Chat(name, own),
				() => VikingSagaSpeech.Chat(name, own),
				() => VikingLoreSpeech.Chat(transform.position, name, own),
				() => VikingSpeech.Answer(player, IsNight(), villageName)));
		}

		/// <summary>
		/// Picks what a viking away from any village says when a player it knows talks to it - lost, on the road,
		/// wandering, or gathering at the fire of a village a player disbanded
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line</returns>
		private string RoadAnswer(Player player)
		{
			// One of a Sailing ship's crew talks of their voyage, or their wreck (see SailingAnswer)
			string sailing = SailingAnswer(player);
			if (sailing != null)
			{
				return(sailing);
			}
			ZDO zdo = nview.GetZDO();
			bool onRoad = VillageTravel.OnRoad(zdo);
			if (zdo.GetBool(VillageFounding.LeavingKey) && !onRoad)
			{
				return(VikingRoadSpeech.Disbanded(VillageNames.AtFire(VillageDeparted.LeftFire(zdo))));
			}
			return(VikingRoadSpeech.Answer(player, road == Road.Confused, onRoad, VillageTravel.DestinationName(zdo)));
		}

		/// <summary>
		/// Greets a player it doesn't know yet as they open its inventory or the box to name it, so it gets to know them
		/// - unless it's asleep, in a fight or swimming, the same as it wouldn't greet them on sight
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when it greeted them</returns>
		public bool GreetIfStranger(Player player)
		{
			if (player == null || VikingSpeech.Knows(humanoid, player.GetPlayerID()) || inBed || (job != null && job.Resting()) || ai.m_targetCreature != null || humanoid.IsSwimming())
			{
				return(false);
			}
			Greet(player, GreetFaceTime, false);
			return(true);
		}

		/// <summary>
		/// Greets a player - turning to them with a wave and a word, by name for a player it knows, now and then as an old
		/// friend at home (see VikingFriendSpeech), and as a stranger otherwise, a traveler as one passing through (see
		/// TravelerSpeech) and a city's Jarl welcoming them to the city - and remembers them, noting the talk once
		/// it has said its piece (see VikingIdentity.Answered). A player it knows may hear its news of them in place of
		/// the word (see VikingNewsStore). A PC or NPC Dvergr has its own words for both (see VillageDvergrSpeech.Greet)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="faceTime">How long it faces them, in seconds</param>
		/// <param name="talked">Whether the player talked to it, rather than it seeing them arrive</param>
		/// <param name="wave">Whether it waves, which a Jarl about to shake their hand doesn't (see WelcomePlayerJob)</param>
		private void Greet(Player player, float faceTime, bool talked, bool wave = true)
		{
			long playerId = player.GetPlayerID();
			bool known = VikingSpeech.Knows(humanoid, playerId);
			greeting = player;
			greetUntil = Time.time + faceTime;
			if (wave)
			{
				VikingPoses.Wave(humanoid);
			}
			if (VillageDvergrSpeech.Greet(humanoid, player, known, DvergrGuestGreeting(player)))
			{
				VikingSpeech.Meet(humanoid, playerId);
				VikingIdentity.Answered(nview, playerId, talked);
				return;
			}
			string news = (known ? VikingNewsStore.Tell(humanoid, player, NewsBiome()) : null);
			bool traveler = IsTraveler();
			string friend = ((known && active && !traveler) ? VikingFriendSpeech.Greeting(VikingIdentity.OldFriends(nview, playerId), player.GetPlayerName()) : null);
			// One away from any village greets them the way a traveler does, or a lost one asks where it is, and a traveling
			// viking greets them as one passing through
			string passing = (traveler ? TravelerGreeting(player, known) : null);
			// One of a Sailing ship's crew greets them as one bound for the edge of the world (see SailingGreeting)
			string sailing = (active ? null : SailingGreeting(player, known));
			// A city's Jarl welcomes a stranger to the city (see WelcomePlayerJob)
			string jarl = ((!known && active && IsCityJarl()) ? VikingSpeech.JarlWelcome(VikingNames.Get(humanoid), VillageNames.Get(village)) : null);
			string line = passing ?? sailing ?? LineMemory.FirstSaid(() => friend, () => jarl, () => (active ? VikingSpeech.Greeting(player, IsNight(), known, VikingNames.Get(humanoid), VillageNames.Get(village)) : VikingRoadSpeech.Greeting(player, IsNight(), known, VikingNames.Get(humanoid), road == Road.Confused)));
			VikingSpeech.Say(humanoid, news ?? line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			VikingSpeech.Meet(humanoid, playerId);
			VikingIdentity.Answered(nview, playerId, talked);
		}

		/// <summary>
		/// Gets the index of the viking's biome, for how impressed it is by news of a boss or biome beyond it (see
		/// VikingNewsLines.ImpressedKey)
		/// </summary>
		/// <returns>The index into VikingGear's tables</returns>
		private int NewsBiome()
		{
			return((viking != null) ? viking.BiomeIndex() : 0);
		}
	}
}
