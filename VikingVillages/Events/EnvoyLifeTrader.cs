using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The visit of a wandering trader or guard who's one of the game's Dvergr (see Merchant.IsDvergr), which lives an
	/// envoy's life with a merchant's party's day in place of the envoy's, the way a party of vikings lives it (see
	/// VillageLife.ChooseMerchantJob) - the guard pulling the cart in and setting it down at the village's edge, both
	/// walking to the middle and introducing themselves, the trader standing at its spot by the fire to trade while the
	/// guard strolls about, talks, pets the village's animals and comes back to it, the trader hiding in a house and the
	/// guard keeping by it through a raid, either mourning the other, and both leaving in the afternoon, the guard pulling
	/// the cart away - or at a city, trading from the Merchant's shop and keeping the city's evening in a tavern. The
	/// trader never fights, wearing no gear, and runs from what comes at it. Its partner may be a viking or a Dvergr
	/// </summary>
	internal partial class EnvoyLife : IWares, ICartPuller
	{
		/// <summary>
		/// How long it walks to a spot before giving up, at most, and how many times it starts again on the way to its
		/// stall when it hasn't got there yet, since a city's farm can be far from its Merchant's shop
		/// </summary>
		private const int PartyWalkTries = 4;

		/// <summary>
		/// How near the spot in front of its portal one of a party leaving through it walks before it's gone, in meters
		/// </summary>
		private const float PartyPortalReach = 1f;

		/// <summary>
		/// When both of a party are Dvergr, how the guard weighs talking with the trader by day against its other choices,
		/// and the chance the trader starts a talk with the guard as it goes back to standing at its stall
		/// </summary>
		private const float PartnerTalkWeight = 15f;
		private const float TraderTalkChance = 0.15f;

		/// <summary>
		/// The cart it's pulling, where it sets it down coming in, and whether it has picked that spot
		/// </summary>
		private VillageLife.CartPull partyPull;
		private Vector3 partyEdge;
		private bool hasPartyEdge;

		/// <summary>
		/// Its spots at the stall by the fire and at a city in the Merchant's shop, once they're picked, and how many times
		/// it has started again on the way there
		/// </summary>
		private Vector3 partyStall;
		private bool hasPartyStall;
		private Vector3 partyShop;
		private bool hasPartyShop;
		private int partyWalkTries;

		/// <summary>
		/// The food the trader gives a city low on food next, the chest it takes it to, when its reach into the chest ends,
		/// or -1 on the way there, whether it has said its line about it, and when it next looks for food to give, in
		/// Time.time seconds
		/// </summary>
		private string giftFood;
		private Container giftChest;
		private float giftAt = -1f;
		private bool giftSpoken;
		private float nextPartyGift;

		/// <summary>
		/// Until when the guard stands by the trader, in Time.time seconds, and how long it stands at its spot once it's
		/// there when keeping by it, and until when, or -1 while it's walking there
		/// </summary>
		private float guardStayUntil;
		private float partyStay;
		private float keepByUntil = -1f;

		/// <summary>
		/// The house the trader shelters in through a raid, once it's picked, and whether it's inside
		/// </summary>
		private Vector3 shelterSpot;
		private bool hasShelter;
		private bool sheltered;

		/// <summary>
		/// The name of the other of the party, given as it dies, and as it mourns it, until when, or -1 while it's walking
		/// to where it died, and when it says its farewell
		/// </summary>
		private string partnerName = "";
		private float mournUntil = -1f;
		private float mournSpeakAt = -1f;

		/// <summary>
		/// As the party leaves - whether it has said goodbye, where past the village's edge it heads to and whether it's
		/// past it
		/// </summary>
		private bool partyLeaveBegun;
		private Vector3 partyAway;
		private bool hasPartyAway;
		private bool partyOutside;

		/// <summary>
		/// The player who has the trader's wares open, and until when it holds still facing them, in Time.time seconds
		/// </summary>
		private Player browsing;
		private float browseUntil;

		/// <summary>
		/// Checks whether it's of a merchant's party
		/// </summary>
		/// <returns>True when it is</returns>
		public bool InMerchantParty()
		{
			return(Merchant.InParty(Zdo()));
		}

		/// <summary>
		/// Checks whether it's a merchant's party's trader
		/// </summary>
		/// <returns>True when it is</returns>
		public bool IsPartyTrader()
		{
			return(Merchant.IsMerchant(Zdo()));
		}

		/// <summary>
		/// Gets the trader's body, for its wares (see IWares)
		/// </summary>
		/// <returns>The body</returns>
		Character IWares.WaresBody()
		{
			return(character);
		}

		/// <summary>
		/// Gets the trader's network view, its wares on its ZDO
		/// </summary>
		/// <returns>The view</returns>
		ZNetView IWares.WaresView()
		{
			return(nview);
		}

		/// <summary>
		/// Checks whether the trader trades now - it has come to the village's middle, its time to leave hasn't come, the
		/// other of its party lives and it isn't in danger (see InDanger)
		/// </summary>
		/// <returns>True when it does</returns>
		public bool TradesNow()
		{
			ZDO zdo = Zdo();
			if (zdo == null || Gone() || !Merchant.IsMerchant(zdo))
			{
				return(false);
			}
			return(zdo.GetBool(Merchant.ArrivedKey) && NetTime.Now() < zdo.GetLong(Traveler.LeaveAtKey, 0L) && zdo.GetVec3(Merchant.PartnerDiedKey, Vector3.zero) == Vector3.zero && !InDanger());
		}

		/// <summary>
		/// Checks whether it's in danger, so the trader doesn't trade - a raid on the village, it's alerted, which every
		/// client sees, or a creature that's its enemy and fights back (see VillageLife.FightsBack) is within
		/// VillageLife.DangerReach of it
		/// </summary>
		/// <returns>True when it is</returns>
		public bool InDanger()
		{
			if (Host() == null || VillageRaids.On(village) || (ai != null && ai.IsAlerted()))
			{
				return(true);
			}
			foreach (Character other in Character.GetAllCharacters())
			{
				if (!(other is Player) && !other.IsDead() && BaseAI.IsEnemy(character, other) && Utils.DistanceXZ(other.transform.position, transform.position) < VillageLife.DangerReach && VillageLife.FightsBack(other))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Tells the trader's owner the local player has its wares open, so it holds still facing them
		/// </summary>
		public void Browse()
		{
			Player player = Player.m_localPlayer;
			if (player != null && nview != null && nview.IsValid())
			{
				nview.InvokeRPC(VillageLife.BrowseRpc, player.GetZDOID());
			}
		}

		/// <summary>
		/// Has the trader, on its owner, pick again what it does when it's only standing at its stall, so it goes over to
		/// a city's Merchant calling it at once, or back to its stall once the call has ended (see CityTraderCall)
		/// </summary>
		public void Called()
		{
			if (nview != null && nview.IsValid() && nview.IsOwner() && IsPartyTrader() && doing == Doing.PartyStall)
			{
				SetDoing(Doing.Choose);
			}
		}

		/// <summary>
		/// Asks the trader's owner to change its stock - taking a set out for a buy, which it answers, or putting one in
		/// for a sale
		/// </summary>
		/// <param name="request">The buy's number, for its answer, or 0 for a sale</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="change">How many it gains, or loses when below zero</param>
		public void AskTrade(int request, string prefab, int change)
		{
			nview.InvokeRPC(VillageLife.TradeRpc, request, prefab, change);
		}

		/// <summary>
		/// Registers the RPCs of a merchant's party - its partner dying, and the trader's trades and the players browsing
		/// its wares
		/// </summary>
		private void RegisterPartyRpcs()
		{
			nview.Register<Vector3, string>(Merchant.PartnerDiedRpc, RPC_PartnerDied);
			nview.Register<int, string, int>(VillageLife.TradeRpc, RPC_Trade);
			nview.Register<int, bool>(VillageLife.TradedRpc, RPC_Traded);
			nview.Register<ZDOID>(VillageLife.BrowseRpc, RPC_Browse);
		}

		/// <summary>
		/// Changes the trader's stock, on its owner, answering a buy with whether it had enough, its model buying or
		/// selling
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The buy's number, or 0 for a sale</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="change">How many it gains, or loses when below zero</param>
		private void RPC_Trade(long sender, int request, string prefab, int change)
		{
			if (!nview.IsOwner() || !IsPartyTrader())
			{
				return;
			}
			bool done = TraderTrade.ChangeStock(nview.GetZDO(), prefab, change);
			if (TestLog.On)
			{
				Plugin.Log.LogInfo(LogName() + ((change < 0) ? " sold " + (-change) : " bought " + change) + " " + prefab + (done ? "" : " - but had too few"));
			}
			if (done)
			{
				DvergrTraderLook.Gesture(character, ((change < 0) ? DvergrTraderLook.SellGesture : DvergrTraderLook.BuyGesture));
			}
			if (request != 0)
			{
				nview.InvokeRPC(sender, VillageLife.TradedRpc, request, done);
			}
		}

		/// <summary>
		/// Takes the trader's answer to a buy, on the buyer's client
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The buy's number</param>
		/// <param name="done">Whether it went through</param>
		private void RPC_Traded(long sender, int request, bool done)
		{
			TraderWindow.Traded(request, done);
		}

		/// <summary>
		/// Has the trader stand still facing a player who has its wares open, on its owner, for VillageLife.BrowseHold
		/// seconds, whatever it's doing, even once its time to leave has come, and leaving a talk it's in (see
		/// UpdateBrowsed) - not in danger, nor once the other of its party has died
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="browser">The player's ZDO</param>
		private void RPC_Browse(long sender, ZDOID browser)
		{
			if (!nview.IsOwner() || !IsPartyTrader() || InDanger())
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			if (!zdo.GetBool(Merchant.ArrivedKey) || zdo.GetVec3(Merchant.PartnerDiedKey, Vector3.zero) != Vector3.zero)
			{
				return;
			}
			GameObject found = ZNetScene.instance.FindInstance(browser);
			Player player = ((found != null) ? found.GetComponent<Player>() : null);
			if (player == null)
			{
				return;
			}
			if (talk != null)
			{
				EndTalk();
				SetDoing(Doing.Choose);
			}
			browsing = player;
			browseUntil = Mathf.Max(browseUntil, Time.time + VillageLife.BrowseHold);
		}

		/// <summary>
		/// Checks whether a player has the trader's wares open, so it holds still for them
		/// </summary>
		/// <returns>True when one has</returns>
		private bool Browsed()
		{
			return(browsing != null && !browsing.IsDead() && Time.time < browseUntil);
		}

		/// <summary>
		/// Keeps the trader still, facing the player who has its wares open, in place of the rest of its day
		/// </summary>
		/// <returns>True while it faces them</returns>
		private bool UpdateBrowsed()
		{
			if (!Browsed())
			{
				browsing = null;
				return(false);
			}
			ai.StopMoving();
			Vector3 look = browsing.GetEyePoint();
			look.y = character.m_eye.position.y;
			ai.LookAt(look);
			return(true);
		}

		/// <summary>
		/// Notes that the other of its party died, and where, on its owner, so it mourns it and leaves
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="at">Where it died</param>
		/// <param name="name">Its name</param>
		private void RPC_PartnerDied(long sender, Vector3 at, string name)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			nview.GetZDO().Set(Merchant.PartnerDiedKey, at);
			partnerName = name ?? "";
			if (ai != null && ai.m_targetCreature == null && doing != Doing.PartyLeave)
			{
				SetDoing(Doing.Choose);
			}
		}

		/// <summary>
		/// Gets its body, as it pulls a cart (see VillageLife.CartPull)
		/// </summary>
		/// <returns>The body</returns>
		Humanoid ICartPuller.PullerBody()
		{
			return(character as Humanoid);
		}

		/// <summary>
		/// Walks it toward a spot as it pulls a cart (see Walk)
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="target">The spot</param>
		/// <param name="reach">How near it has to get</param>
		/// <param name="failed">Set to whether it can't get there</param>
		/// <returns>True once it's there</returns>
		bool ICartPuller.PullerGo(float dt, Vector3 target, float reach, out bool failed)
		{
			bool there = Walk(dt, target, reach);
			failed = walkFailed;
			return(there && !walkFailed);
		}

		/// <summary>
		/// Forgets that it couldn't get somewhere, giving its next walk the whole of its time again
		/// </summary>
		void ICartPuller.PullerClearFailed()
		{
			walkFailed = false;
			doingSince = Time.time;
		}

		/// <summary>
		/// Stops it, as it hooks a cart up
		/// </summary>
		void ICartPuller.PullerReach()
		{
			ai.StopMoving();
		}

		/// <summary>
		/// Gathers what its lines are filled in with (see MerchantSpeech.Values)
		/// </summary>
		/// <param name="player">The name of the player it speaks to, or ""</param>
		/// <returns>The values, by token</returns>
		private Dictionary<string, string> PartyValues(string player)
		{
			ZDO zdo = nview.GetZDO();
			ZDO partner = Merchant.PartnerZdoOf(zdo);
			string own = DvergrNames.Get(zdo);
			string other = ((partner != null) ? Traveler.NameOf(partner) : partnerName);
			bool trader = IsPartyTrader();
			Host();
			string villageName = ((village != null) ? VillageNames.Get(village) : "");
			return(MerchantSpeech.Values(player, villageName, (trader ? own : other), (trader ? other : own), other, Traveler.HomeName(zdo.GetInt(Traveler.OriginKey, -1))));
		}

		/// <summary>
		/// Gathers what its lines in the game's own talk are filled in with (see DvergrTalk)
		/// </summary>
		/// <returns>The values, by token</returns>
		public Dictionary<string, string> PartyLineValues()
		{
			return(PartyValues(""));
		}

		/// <summary>
		/// Checks whether its party came to a city through its portal hub, without a cart
		/// </summary>
		/// <returns>True when it did</returns>
		public bool PartyByPortal()
		{
			ZDO zdo = Zdo();
			return(zdo != null && Traveler.ByPortal(zdo));
		}

		/// <summary>
		/// Picks what it says to a player it knows talking to it - the trader putting them off while it's in danger and
		/// won't trade, and either now and then about the city's Harvest Festival or its hard times (see PartyCityAnswers)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null when none fits</returns>
		private string PartyAnswer(Player player)
		{
			bool portal = Traveler.ByPortal(nview.GetZDO());
			bool trader = IsPartyTrader();
			Dictionary<string, string> values = PartyValues(player.GetPlayerName());
			if (trader && InDanger())
			{
				return(MerchantSpeech.Pick(Own(DvergrMerchantSpeech.MerchantDangerAnswers), values));
			}
			string[] city = PartyCityAnswers(trader);
			if (city != null)
			{
				return(MerchantSpeech.Pick(Own(city), values));
			}
			if (!trader)
			{
				return(MerchantSpeech.Pick(DvergrMerchantSpeech.Keep(Own(DvergrMerchantSpeech.GuardAnswers), portal), values));
			}
			return(MerchantSpeech.Pick(DvergrMerchantSpeech.MerchantAnswersFor(nview.GetZDO().GetInt(Merchant.ModelKey, Merchant.NoModel), portal, IsAshlandsDvergr()), values));
		}

		/// <summary>
		/// Picks the lines either of the party answers a player from about their city, as a party of vikings does - on the
		/// Harvest Festival's day about the festival FestivalSpeech.AnswerChance of the time, and in a city low on food
		/// about its hard times MerchantSpeech.LowFoodAnswerChance of the time
		/// </summary>
		/// <param name="trader">Whether it's the trader</param>
		/// <returns>The lines, or null for its other answers</returns>
		private string[] PartyCityAnswers(bool trader)
		{
			if (village == null || !village.IsCity())
			{
				return(null);
			}
			bool low = (CityFood.Of(village) != CityFood.Level.Enough);
			if (CityCelebration.Of(village) == CityCelebration.Stage.Harvest && Random.value < FestivalSpeech.AnswerChance)
			{
				return(low ? DvergrMerchantSpeech.FestivalLowAnswers : DvergrMerchantSpeech.FestivalStockedAnswers);
			}
			if (low && Random.value < MerchantSpeech.LowFoodAnswerChance)
			{
				return(trader ? DvergrMerchantSpeech.LowFoodMerchantAnswers : DvergrMerchantSpeech.LowFoodGuardAnswers);
			}
			return(null);
		}

		/// <summary>
		/// Starts a talk one of the village's vikings has with it - its city's Jarl welcoming the trader when it's still
		/// to be welcomed (see AwaitsWelcome), noting it welcomed, and otherwise one of the village's talks with the trader
		/// or the guard
		/// </summary>
		/// <param name="villager">The village's viking</param>
		/// <returns>The talk, or null when there's none to have</returns>
		private EnvoyTalk PartyTalkFrom(Character villager)
		{
			Dictionary<string, string> values = PartyValues("");
			bool portal = Traveler.ByPortal(nview.GetZDO());
			ZNetView view = ((villager != null) ? villager.m_nview : null);
			bool jarl = (view != null && view.IsValid() && CityProfessions.Of(view.GetZDO()) == CityProfessions.Profession.Jarl);
			if (jarl && AwaitsWelcome(village))
			{
				string[] welcome = MerchantSpeech.PickTalk(Own(MerchantSpeech.JarlWelcomes), values);
				if (welcome != null)
				{
					nview.GetZDO().Set(Traveler.GreetedKey, true);
					Plugin.Log.LogInfo("City: " + VikingNames.Get(villager) + ", the Jarl, welcomes " + LogName() + " to " + VillageNames.Get(village));
					return(new EnvoyTalk(character, villager, false, welcome));
				}
			}
			string[][] talks = DvergrMerchantSpeech.Keep(Own(IsPartyTrader() ? DvergrMerchantSpeech.VillagerMerchantTalks : DvergrMerchantSpeech.VillagerGuardTalks), portal);
			string[] lines = MerchantSpeech.PickTalk(talks, values);
			return((lines != null) ? new EnvoyTalk(character, villager, false, lines) : null);
		}

		/// <summary>
		/// Picks the talk it starts with one of the village's vikings
		/// </summary>
		/// <returns>The talk's lines, or null when none fits</returns>
		private string[] PartyTalkLines()
		{
			bool portal = Traveler.ByPortal(nview.GetZDO());
			return(MerchantSpeech.PickTalk(DvergrMerchantSpeech.Keep(Own(IsPartyTrader() ? DvergrMerchantSpeech.MerchantTalks : DvergrMerchantSpeech.GuardTalks), portal), PartyValues("")));
		}

		/// <summary>
		/// Takes the trader's gear off, so its hidden body can't fight under its model - the game gives a creature its gear
		/// back each time it loads
		/// </summary>
		private void Disarm()
		{
			Humanoid body = character as Humanoid;
			if (body != null && body.GetInventory().NrOfItems() > 0)
			{
				body.UnequipAllItems();
				body.GetInventory().RemoveAll();
			}
		}

		/// <summary>
		/// Has its AI let go of prey it has picked as an enemy, which doesn't fight back (see VillageLife.FightsBack), like
		/// a deer - the game sets the Dvergr against most animals
		/// </summary>
		private void LetGoOfPrey()
		{
			if (ai.m_targetCreature != null && !VillageLife.FightsBack(ai.m_targetCreature))
			{
				ai.m_targetCreature = null;
			}
		}

		/// <summary>
		/// Has the trader run from the enemy its AI is after, rather than fight it
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True while it runs</returns>
		private bool FleeAsTrader(float dt)
		{
			Character enemy = ai.m_targetCreature;
			if (enemy == null || enemy.IsDead())
			{
				return(false);
			}
			LeaveSeat();
			EndTalk();
			ai.Flee(dt, enemy.transform.position);
			if (doing != Doing.PartyLeave)
			{
				SetDoing(Doing.Choose);
			}
			return(true);
		}

		/// <summary>
		/// Picks what it does next - through a raid the trader hiding in a house and the guard keeping by it, or in a city
		/// taking a place at its walls, gate or plaza, mourning the other of the two once it has died, then leaving,
		/// leaving too once the afternoon comes, arriving until it has come to the middle, at a city keeping the city's
		/// evening in a tavern, or its plaza for a celebration (see ChooseGuestEvening), and by day the trader standing at
		/// its stall to trade - once it has given a city low on food its food (see StartPartyGift) - and the guard strolling
		/// about, talking, petting the village's animals and going back to stand by the trader now and then. A party that
		/// came to a city through its portal hub leaves through it as soon as a raid comes, and its guard keeps by the
		/// trader all day
		/// </summary>
		private void ChooseParty()
		{
			ZDO zdo = nview.GetZDO();
			bool trader = IsPartyTrader();
			bool portal = Traveler.ByPortal(zdo);
			bool raid = VillageRaids.On(village);
			long now = NetTime.Now();
			long leaveAt = zdo.GetLong(Traveler.LeaveAtKey, 0L);
			Vector3 died = zdo.GetVec3(Merchant.PartnerDiedKey, Vector3.zero);
			if (raid && portal)
			{
				// It leaves for good, so it doesn't come back once the raid is over
				if (now < leaveAt)
				{
					zdo.Set(Traveler.LeaveAtKey, now);
					zdo.Set(Envoy.LeaveAtKey, now);
					Plugin.Log.LogInfo(LogName() + " leaves " + VillageNames.Get(village) + " through the portal at once for the raid");
				}
				SetDoing(Doing.PartyLeave);
				return;
			}
			if (raid)
			{
				if (trader)
				{
					hasShelter = false;
					sheltered = false;
					SetDoing(Doing.PartyShelter);
					return;
				}
				if (village.IsCity() && PickRaidPost())
				{
					SetDoing(Doing.Raid);
					return;
				}
				KeepBy(Random.Range(VillageLife.GuardStayMin, VillageLife.GuardStayMax));
				return;
			}
			if (died != Vector3.zero && !zdo.GetBool(Merchant.MournedKey))
			{
				mournUntil = -1f;
				SetDoing(Doing.PartyMourn);
				return;
			}
			if (now >= leaveAt || died != Vector3.zero)
			{
				SetDoing(Doing.PartyLeave);
				return;
			}
			if (!zdo.GetBool(Merchant.ArrivedKey))
			{
				partyWalkTries = 0;
				SetDoing(Doing.PartyArrive);
				return;
			}
			if (village.IsCity() && ChooseGuestEvening())
			{
				return;
			}
			if (trader)
			{
				if (StartPartyGift())
				{
					return;
				}
				if (OffPartyStall())
				{
					KeepBy(0f);
					return;
				}
				EnvoyLife dvergrGuard = FreePartner();
				if (dvergrGuard != null && Random.value < TraderTalkChance && StartPartyTalk(dvergrGuard))
				{
					return;
				}
				until = Time.time + Random.Range(VillageLife.StallStandMin, VillageLife.StallStandMax);
				SetDoing(Doing.PartyStall);
				return;
			}
			Character partner = Merchant.PartnerOf(zdo);
			// A guard that came through a city's portal hub stays at its spot beside the trader's, never off about the city
			if (portal || (partner != null && Time.time < guardStayUntil))
			{
				if (partner != null && OffPartyStall())
				{
					KeepBy(0f);
					return;
				}
				until = Time.time + (portal ? Random.Range(IdleTimeMin, IdleTimeMax) : Mathf.Max(IdleTimeMin, guardStayUntil - Time.time));
				SetDoing(Doing.Idle);
				return;
			}
			ChooseGuardDay(partner != null);
		}

		/// <summary>
		/// Picks what the guard does by day - going back to stand by the trader for a while, talking with the trader when
		/// it's one of the Dvergr too, talking with one of the village's vikings, petting the village's animals, strolling
		/// about or idling
		/// </summary>
		/// <param name="hasTrader">Whether its trader is loaded, to go back to</param>
		private void ChooseGuardDay(bool hasTrader)
		{
			VillageLife talker = FindVillager(false);
			Character animal = FindPetAnimal();
			EnvoyLife dvergrTrader = FreePartner();
			float back = (hasTrader ? VillageLife.GuardReturnWeight : 0f);
			float partnerWeight = ((dvergrTrader != null) ? PartnerTalkWeight : 0f);
			float talkWeight = ((talker != null) ? TravelerTalkWeight : 0f);
			float petWeight = ((animal != null) ? PetWeight : 0f);
			float roll = Random.value * (back + partnerWeight + talkWeight + petWeight + StrollWeight + IdleWeight);
			if (roll < back)
			{
				guardStayUntil = Time.time + Random.Range(VillageLife.GuardStayMin, VillageLife.GuardStayMax);
				KeepBy(0f);
				return;
			}
			roll -= back;
			if (roll < partnerWeight && StartPartyTalk(dvergrTrader))
			{
				return;
			}
			roll -= partnerWeight;
			if (roll < talkWeight)
			{
				StartTalk(talker);
				return;
			}
			roll -= talkWeight;
			if (roll < petWeight)
			{
				pet = animal;
				pettedAt = -1f;
				petted.Add(animal);
				SetDoing(Doing.Pet);
				return;
			}
			roll -= petWeight;
			if (roll < StrollWeight)
			{
				hasStroll = village.RandomOpenSpot(out strollTo);
				SetDoing(Doing.Stroll);
				return;
			}
			until = Time.time + Random.Range(IdleTimeMin, IdleTimeMax);
			SetDoing(Doing.Idle);
		}

		/// <summary>
		/// Finds the other of its party when that's one of the Dvergr too, free to talk and within TalkSearch of it
		/// </summary>
		/// <returns>Its life, or null when there's none</returns>
		private EnvoyLife FreePartner()
		{
			Character partner = Merchant.PartnerOf(nview.GetZDO());
			EnvoyLife life = ((partner != null) ? partner.GetComponent<EnvoyLife>() : null);
			if (life == null || life.Gone() || !life.FreeToTalk() || Utils.DistanceXZ(partner.transform.position, transform.position) > TalkSearch)
			{
				return(null);
			}
			return(life);
		}

		/// <summary>
		/// Starts it talking with the other of its party, both of them Dvergr - the trader's talks or the guard's, by
		/// which it is, walking up to it
		/// </summary>
		/// <param name="partner">The other's life</param>
		/// <returns>False when they have nothing to talk about</returns>
		private bool StartPartyTalk(EnvoyLife partner)
		{
			bool portal = Traveler.ByPortal(nview.GetZDO());
			string[] lines = MerchantSpeech.PickTalk(DvergrMerchantSpeech.Keep(Own(IsPartyTrader() ? DvergrMerchantSpeech.MerchantPartyTalks : DvergrMerchantSpeech.GuardPartyTalks), portal), PartyValues(""));
			if (lines == null)
			{
				return(false);
			}
			EnvoyTalk session = new EnvoyTalk(character, partner.character, true, lines);
			partner.JoinTalk(session);
			EndTalk();
			talk = session;
			SetDoing(Doing.Talk);
			return(true);
		}

		/// <summary>
		/// Starts it walking back to its stall, or through a raid for the guard to the trader, and standing there a while
		/// </summary>
		/// <param name="stay">How long it stands there once it's there, in seconds - none to end on getting there</param>
		private void KeepBy(float stay)
		{
			partyStay = stay;
			keepByUntil = -1f;
			SetDoing(Doing.PartyKeepBy);
		}

		/// <summary>
		/// Checks whether it's off its stall by more than its reach of it and a meter, or for the trader a city's Merchant
		/// is calling over, off its spot beside them by more than its reach (see CityTraderCall.OffSpot)
		/// </summary>
		/// <returns>True when it is</returns>
		private bool OffPartyStall()
		{
			if (IsPartyTrader() && village.IsCity() && CityTraderCall.Spot(nview.GetZDO(), transform.position, out Vector3 called))
			{
				return(CityTraderCall.OffSpot(transform.position, called, VillageLife.StallReach, true));
			}
			return(CityTraderCall.OffSpot(transform.position, PartyStallSpot(), VillageLife.StallReach, false));
		}

		/// <summary>
		/// Gets its spot at the stall, as a party of vikings picks theirs - for the trader VillageLife.StallFromFire from
		/// the village's gathering fire, toward where the cart was set down, and for the guard VillageLife.GuardBeside to
		/// the side of it - or at a city, in the Merchant's shop (see PartyShopSpot), but by the plaza's fire while a Dvergr
		/// envoy's mages keep with the Merchant - and for the trader, beside the city's Merchant while they call it over to
		/// trade (see CityTraderCall)
		/// </summary>
		/// <returns>The spot</returns>
		private Vector3 PartyStallSpot()
		{
			if (IsPartyTrader() && village.IsCity() && CityTraderCall.Spot(nview.GetZDO(), transform.position, out Vector3 called))
			{
				return(called);
			}
			if (KeepsToShop() && PartyShopSpot(out Vector3 inShop))
			{
				return(inShop);
			}
			if (hasPartyStall)
			{
				return(partyStall);
			}
			Fireplace fire = village.Fire();
			Vector3 center = ((fire != null) ? fire.transform.position : village.Middle);
			Vector3 cart = PartyCartSpot();
			Vector3 way = ((cart != Vector3.zero) ? cart - center : transform.position - center);
			way.y = 0f;
			way = ((way.sqrMagnitude > 0.01f) ? way.normalized : Vector3.forward);
			Vector3 spot = center + way * ((fire != null) ? VillageLife.StallFromFire : 0f);
			if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, spot, 3f, Pathfinding.AgentType.Humanoid))
			{
				spot = valid;
			}
			if (!IsPartyTrader())
			{
				spot += Vector3.Cross(Vector3.up, way) * VillageLife.GuardBeside;
			}
			partyStall = spot;
			hasPartyStall = true;
			return(partyStall);
		}

		/// <summary>
		/// Checks whether the party keeps to a city's Merchant's shop - while no Dvergr envoy's mages keep with the
		/// Merchant there
		/// </summary>
		/// <returns>True when it does</returns>
		private bool KeepsToShop()
		{
			return(village.IsCity() && !Keeping(village, Envoy.CityMerchant));
		}

		/// <summary>
		/// Gets its spot in a city's Merchant's shop - the trader on its floor and the guard beside the trader, noted on the
		/// trader for a guard of either kind to stand beside (see VillageLife.BesideTrader)
		/// </summary>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when the city has no Merchant's shop</returns>
		private bool PartyShopSpot(out Vector3 spot)
		{
			spot = partyShop;
			if (hasPartyShop)
			{
				return(true);
			}
			if (!VillageLife.CityShop(village, out VillagePaths.House shop))
			{
				return(false);
			}
			ZDO zdo = nview.GetZDO();
			bool trader = IsPartyTrader();
			ZDO holder = (trader ? zdo : Merchant.PartnerZdoOf(zdo));
			spot = ((holder != null) ? holder.GetVec3(Merchant.ShopSpotKey, Vector3.zero) : Vector3.zero);
			if (spot == Vector3.zero)
			{
				spot = VillageLife.FloorSpot(shop);
				if (!trader)
				{
					// Its trader hasn't picked its spot yet, so the guard looks again next time
					return(true);
				}
				if (nview.IsOwner())
				{
					zdo.Set(Merchant.ShopSpotKey, spot);
				}
			}
			if (!trader)
			{
				spot = VillageLife.BesideTrader(spot, shop.Center);
				if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 beside, spot, 1.5f, Pathfinding.AgentType.Humanoid))
				{
					spot = beside;
				}
			}
			partyShop = spot;
			hasPartyShop = true;
			return(true);
		}

		/// <summary>
		/// Gets where the party's cart was set down - noted on the guard, and on the trader once it comes to the middle
		/// </summary>
		/// <returns>The spot, or zero when it hasn't been</returns>
		private Vector3 PartyCartSpot()
		{
			ZDO zdo = nview.GetZDO();
			Vector3 own = zdo.GetVec3(Merchant.CartSpotKey, Vector3.zero);
			if (!IsPartyTrader() || own != Vector3.zero)
			{
				return(own);
			}
			ZDO guard = Merchant.PartnerZdoOf(zdo);
			return((guard != null) ? guard.GetVec3(Merchant.CartSpotKey, Vector3.zero) : Vector3.zero);
		}

		/// <summary>
		/// Checks whether it pulls the party's cart - the guard, or the trader once its guard has died
		/// </summary>
		/// <returns>True when it does</returns>
		private bool PullsPartyCart()
		{
			return(!IsPartyTrader() || nview.GetZDO().GetVec3(Merchant.PartnerDiedKey, Vector3.zero) != Vector3.zero);
		}

		/// <summary>
		/// The party's arrival - the guard pulling the cart in to the village's edge and setting it down there, then both
		/// walking to their stall and introducing themselves (see IntroduceParty). The trader keeps by the guard while it
		/// pulls the cart in. A party that came through a city's portal hub has no cart, and walks straight in
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunPartyArrive(float dt)
		{
			ZDO zdo = nview.GetZDO();
			bool portal = Traveler.ByPortal(zdo);
			bool trader = IsPartyTrader();
			if (!trader && !portal && zdo.GetVec3(Merchant.CartSpotKey, Vector3.zero) == Vector3.zero)
			{
				PullCartIn(dt, zdo);
				return;
			}
			if (trader && !portal)
			{
				ZDO guard = Merchant.PartnerZdoOf(zdo);
				Character partner = Merchant.PartnerOf(zdo);
				if (guard != null && partner != null && guard.GetVec3(Merchant.CartSpotKey, Vector3.zero) == Vector3.zero)
				{
					if (Vector3.Distance(transform.position, partner.transform.position) > VillageLife.FollowReach)
					{
						Walk(dt, partner.transform.position, VillageLife.FollowReach - 0.5f);
					}
					walkFailed = false;
					doingSince = Time.time;
					return;
				}
				Vector3 cartSpot = ((guard != null) ? guard.GetVec3(Merchant.CartSpotKey, Vector3.zero) : Vector3.zero);
				if (cartSpot != Vector3.zero && zdo.GetVec3(Merchant.CartSpotKey, Vector3.zero) != cartSpot)
				{
					zdo.Set(Merchant.CartSpotKey, cartSpot);
					hasPartyStall = false;
				}
			}
			Vector3 spot = PartyStallSpot();
			if (!Walk(dt, spot, VillageLife.StallReach))
			{
				return;
			}
			if (walkFailed && Utils.DistanceXZ(transform.position, spot) > VillageLife.StallReach + 1f && partyWalkTries < PartyWalkTries)
			{
				partyWalkTries++;
				walkFailed = false;
				doingSince = Time.time;
				return;
			}
			IntroduceParty(spot);
			SetDoing(Doing.Choose);
		}

		/// <summary>
		/// Pulls the cart to the village's edge on the way the party came in, or at a city to its farm nearest that way,
		/// and sets it down there, noting where
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="zdo">The guard's ZDO</param>
		private void PullCartIn(float dt, ZDO zdo)
		{
			Vagon cart = Merchant.CartOf(zdo);
			if (cart == null)
			{
				Plugin.Log.LogWarning(LogName() + " comes into " + VillageNames.Get(village) + " without the trader's cart - " + Merchant.NoCartReason(zdo, transform.position));
				zdo.Set(Merchant.CartSpotKey, transform.position);
				return;
			}
			if (!hasPartyEdge)
			{
				if (!village.IsCity() || !VillageLife.CityCartSpot(village, transform.position, out partyEdge))
				{
					partyEdge = Merchant.EdgeIn(village.Middle, transform.position, VillageLife.CartInside, village.Contains);
					if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, partyEdge, 4f, Pathfinding.AgentType.Humanoid))
					{
						partyEdge = valid;
					}
				}
				hasPartyEdge = true;
			}
			if (partyPull == null)
			{
				partyPull = new VillageLife.CartPull(this, cart);
				walkFailed = false;
				doingSince = Time.time;
			}
			if (!partyPull.Tick(dt, partyEdge, 1.5f))
			{
				return;
			}
			walkFailed = false;
			doingSince = Time.time;
			bool failed = partyPull.Failed;
			partyPull.Release();
			partyPull = null;
			zdo.Set(Merchant.CartSpotKey, cart.transform.position);
			hasPartyStall = false;
			Plugin.Log.LogInfo(LogName() + " set the trader's cart down at the edge of " + VillageNames.Get(village) + (failed ? ", where it got to" : ""));
		}

		/// <summary>
		/// Introduces it to the players near its stall as the party gets there - telling the nearest its name and getting
		/// to know the rest, who hear it too - the trader's model greeting them, and notes that it has arrived
		/// </summary>
		/// <param name="spot">Its spot at the stall it walked to</param>
		private void IntroduceParty(Vector3 spot)
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(Merchant.ArrivedKey, true);
			zdo.Set(Envoy.ArrivedKey, true);
			ArrivedAt = Time.time;
			Player nearest = null;
			float nearestDistance = VillageLife.IntroduceReach;
			foreach (Player player in Player.GetAllPlayers())
			{
				float distance = Vector3.Distance(player.transform.position, transform.position);
				if (distance > VillageLife.IntroduceReach || GhostPlayers.Ghost(player) || BaseAI.IsEnemy(character, player))
				{
					continue;
				}
				if (distance <= nearestDistance)
				{
					nearest = player;
					nearestDistance = distance;
				}
				DvergrNames.Meet(zdo, player.GetPlayerID());
			}
			if (nearest != null)
			{
				Host();
				string line = DvergrTalk.Introduce(character, nearest.GetPlayerID(), false, EnvoySpeech.Values(nearest.GetPlayerName(), VillageNames.Get(village), "", "", FromAshlands()));
				if (!string.IsNullOrEmpty(line))
				{
					VikingSpeech.Say(character, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
				facing = nearest;
				faceUntil = Time.time + PlayerFaceTime;
			}
			DvergrTraderLook.Gesture(character, DvergrTraderLook.GreetGesture);
			Plugin.Log.LogInfo(LogName() + " came to the middle of " + VillageNames.Get(village) + (IsPartyTrader() ? " to trade" : " to guard the trader") + ShortOf(spot));
		}

		/// <summary>
		/// Stands at its stall a while, facing out from the fire, or in a city's Merchant's shop from the city's middle
		/// </summary>
		private void RunPartyStall()
		{
			ai.StopMoving();
			Fireplace fire = village.Fire();
			Vector3 center = ((fire != null && !KeepsToShop()) ? fire.transform.position : village.Middle);
			Vector3 outward = transform.position + (transform.position - center);
			Vector3 look = outward;
			look.y = character.GetEyePoint().y;
			ai.LookAt(look);
			if (Time.time >= until)
			{
				SetDoing(Doing.Choose);
			}
		}

		/// <summary>
		/// Starts the trader giving its food to a city low on food, while it has food a chest has room for, as a viking
		/// trader does (see VillageLife.FoodGiftJob)
		/// </summary>
		/// <returns>True when it starts</returns>
		private bool StartPartyGift()
		{
			if (!village.IsCity() || Time.time < nextPartyGift || CityFood.Of(village) == CityFood.Level.Enough || !NextPartyGift())
			{
				return(false);
			}
			giftSpoken = false;
			SetDoing(Doing.PartyGift);
			return(true);
		}

		/// <summary>
		/// Picks the next food the trader gives and the chest it takes it to (see VillageLife.NextFoodGift), of those no
		/// one has open and it hasn't failed to get to
		/// </summary>
		/// <returns>False when it has no food any of them has room for</returns>
		private bool NextPartyGift()
		{
			giftAt = -1f;
			partyWalkTries = 0;
			List<Container> chests = VillageLife.VillageChests(village).FindAll((Container chest) => GiftChestFree(chest) && !avoidedChests.Contains(chest.m_nview.GetZDO().m_uid));
			return(VillageLife.NextFoodGift(nview.GetZDO(), chests, transform.position, out giftFood, out giftChest));
		}

		/// <summary>
		/// Checks whether a chest is free for the trader to put food in - open to no one in any game, since what another
		/// game's player moves in it meanwhile would be lost
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it is</returns>
		private static bool GiftChestFree(Container chest)
		{
			return(ChestFree(chest) && chest.m_nview.GetZDO().GetInt(ZDOVars.s_inUse) == 0 && !VillageLife.HeldByPlayer(chest));
		}

		/// <summary>
		/// Gives the trader's food to a city low on food - walking to the nearest chest with room for each food in turn and
		/// putting all that fits there, until it has none left or no chest has room, saying a word as it puts the first, or
		/// on the Harvest Festival's day, that it's for the festival
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunPartyGift(float dt)
		{
			if (!GiftChestFree(giftChest))
			{
				if (!NextPartyGift())
				{
					nextPartyGift = Time.time + VillageLife.FoodGiftWait;
					SetDoing(Doing.Choose);
					return;
				}
				doingSince = Time.time;
				walkFailed = false;
			}
			if (giftAt >= 0f)
			{
				ai.StopMoving();
				if (Time.time >= giftAt)
				{
					TakeOverChest(giftChest);
					if (VillageLife.GiveFood(village, nview.GetZDO(), giftChest, giftFood, LogName()) <= 0)
					{
						avoidedChests.Add(giftChest.m_nview.GetZDO().m_uid);
					}
					else if (!giftSpoken)
					{
						giftSpoken = true;
						bool festival = (CityCelebration.Of(village) == CityCelebration.Stage.Harvest);
						string line = MerchantSpeech.Pick(Own(festival ? DvergrMerchantSpeech.FestivalGift : DvergrMerchantSpeech.FoodGift), PartyValues(""));
						if (!string.IsNullOrEmpty(line))
						{
							VikingSpeech.Say(character, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
						}
					}
					giftChest.m_closeEffects.Create(giftChest.transform.position, giftChest.transform.rotation);
					giftChest = null;
				}
				return;
			}
			if (!Walk(dt, giftChest.transform.position, ChestReach))
			{
				return;
			}
			if (walkFailed)
			{
				walkFailed = false;
				doingSince = Time.time;
				if (partyWalkTries >= PartyWalkTries)
				{
					avoidedChests.Add(giftChest.m_nview.GetZDO().m_uid);
					giftChest = null;
					return;
				}
				partyWalkTries++;
				return;
			}
			Face(giftChest.transform.position);
			DvergrTraderLook.Gesture(character, DvergrTraderLook.SellGesture);
			giftChest.m_openEffects.Create(giftChest.transform.position, giftChest.transform.rotation);
			giftAt = Time.time + ChestReachTime;
		}

		/// <summary>
		/// Walks back to its stall, or through a raid for the guard to beside the trader, and stands there a while - the
		/// guard walking back to the trader whenever it gets too far through a raid
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunPartyKeepBy(float dt)
		{
			bool raid = VillageRaids.On(village);
			Character merchant = (IsPartyTrader() ? null : Merchant.PartnerOf(nview.GetZDO()));
			Vector3 spot = ((merchant != null && raid) ? merchant.transform.position : PartyStallSpot());
			float reach = ((merchant != null && raid) ? VillageLife.GuardBeside : VillageLife.StallReach);
			if (keepByUntil < 0f)
			{
				if (!Walk(dt, spot, reach))
				{
					return;
				}
				walkFailed = false;
				keepByUntil = Time.time + partyStay;
			}
			if (merchant != null && raid && Utils.DistanceXZ(transform.position, merchant.transform.position) > VillageLife.GuardBeside + 2f)
			{
				keepByUntil = -1f;
				doingSince = Time.time;
				return;
			}
			ai.StopMoving();
			if (Time.time >= keepByUntil)
			{
				SetDoing(Doing.Choose);
			}
		}

		/// <summary>
		/// Hides the trader through a raid in the standing house of the village's core nearest it, or at a city the
		/// nearest of its buildings, standing inside until the raid is over
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunPartyShelter(float dt)
		{
			if (!VillageRaids.On(village))
			{
				SetDoing(Doing.Choose);
				return;
			}
			if (!hasShelter)
			{
				hasShelter = true;
				shelterSpot = (ShelterHouse(out VillagePaths.House house) ? house.Center : PartyStallSpot());
				doingSince = Time.time;
			}
			if (!sheltered)
			{
				if (Walk(dt, shelterSpot, 1.5f))
				{
					sheltered = true;
					walkFailed = false;
				}
				return;
			}
			ai.StopMoving();
		}

		/// <summary>
		/// Finds the house the trader shelters in - the standing house of the village's core nearest it, or at a city the
		/// nearest of its buildings
		/// </summary>
		/// <param name="house">Set to the house</param>
		/// <returns>False when there's none</returns>
		private bool ShelterHouse(out VillagePaths.House house)
		{
			house = default(VillagePaths.House);
			List<VillagePaths.House> houses = new List<VillagePaths.House>();
			if (village.IsCity())
			{
				foreach (CityHomes.Place place in CityHomes.Places(village))
				{
					houses.Add(place.House);
				}
			}
			else
			{
				houses.AddRange(VillageRecords.StandingCore(village));
			}
			float nearest = float.MaxValue;
			bool found = false;
			foreach (VillagePaths.House standing in houses)
			{
				float distance = Utils.DistanceXZ(standing.Center, transform.position);
				if (distance < nearest)
				{
					nearest = distance;
					house = standing;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// Mourns the other of the party where it died - walking there, standing there facing it and saying a word of
		/// farewell - then notes it has, so it leaves
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunPartyMourn(float dt)
		{
			Vector3 at = nview.GetZDO().GetVec3(Merchant.PartnerDiedKey, Vector3.zero);
			if (mournUntil < 0f)
			{
				if (!Walk(dt, at, VillageLife.MournDistance))
				{
					return;
				}
				walkFailed = false;
				mournUntil = Time.time + Random.Range(VillageLife.MournTimeMin, VillageLife.MournTimeMax);
				mournSpeakAt = Time.time + Random.Range(VillageLife.MournSpeakDelayMin, VillageLife.MournSpeakDelayMax);
			}
			Face(at);
			if (mournSpeakAt >= 0f && Time.time >= mournSpeakAt)
			{
				mournSpeakAt = -1f;
				string line = MerchantSpeech.Pick(DvergrMerchantSpeech.Keep(Own(IsPartyTrader() ? DvergrMerchantSpeech.MerchantMourning : DvergrMerchantSpeech.GuardMourning), Traveler.ByPortal(nview.GetZDO())), PartyValues(""));
				if (!string.IsNullOrEmpty(line))
				{
					VikingSpeech.Chatter(character, line, VikingSpeech.TalkTime);
				}
			}
			if (Time.time < mournUntil)
			{
				return;
			}
			nview.GetZDO().Set(Merchant.MournedKey, true);
			SetDoing(Doing.Choose);
		}

		/// <summary>
		/// The party setting off - saying goodbye, the guard walking to the cart, hooking it up and pulling it out past the
		/// village's edge, and the trader keeping by the guard, or pulling the cart out itself once its guard has died,
		/// then heading off out of every player's sight, gone with its cart once no player is within
		/// VillageDeparted.GoneReach. A party that came through a city's portal hub walks back to the portal and is gone
		/// through it
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunPartyLeave(float dt)
		{
			ZDO zdo = nview.GetZDO();
			bool portal = Traveler.ByPortal(zdo);
			if (!partyLeaveBegun)
			{
				partyLeaveBegun = true;
				bool trader = IsPartyTrader();
				string line = MerchantSpeech.Pick(DvergrMerchantSpeech.Keep(Own(trader ? DvergrMerchantSpeech.MerchantFarewells : DvergrMerchantSpeech.GuardFarewells), portal), PartyValues(""));
				if (!string.IsNullOrEmpty(line))
				{
					VikingSpeech.Say(character, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
				Vector3 cart = PartyCartSpot();
				Vector3 from = ((cart != Vector3.zero) ? cart : transform.position);
				partyAway = Merchant.EdgeSpot(village.Middle, village.Radius + VillageLife.CartLeaveReach, from, 0f);
				hasPartyAway = (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out partyAway, partyAway, 6f, Pathfinding.AgentType.Humanoid));
				if (!hasPartyAway)
				{
					hasPartyAway = village.ArrivalSpot(out partyAway);
				}
				doingSince = Time.time;
				Plugin.Log.LogInfo(LogName() + " is setting off from " + VillageNames.Get(village));
			}
			bool pulls = PullsPartyCart();
			if (Player.GetClosestPlayer(transform.position, VillageDeparted.GoneReach) == null || (portal && Utils.DistanceXZ(transform.position, zdo.GetVec3(Traveler.PortalKey, transform.position)) <= PartyPortalReach))
			{
				if (pulls && !portal)
				{
					Merchant.TakeCart(zdo);
				}
				Plugin.Log.LogInfo(LogName() + " left " + VillageNames.Get(village) + (portal ? " through the portal" : ""));
				nview.Destroy();
				return;
			}
			if (portal)
			{
				Walk(dt, zdo.GetVec3(Traveler.PortalKey, transform.position), PartyPortalReach * 0.8f);
				if (walkFailed)
				{
					walkFailed = false;
					doingSince = Time.time;
				}
				return;
			}
			if (pulls)
			{
				LeaveWithPartyCart(dt, zdo);
				return;
			}
			Character guard = Merchant.PartnerOf(zdo);
			if (guard != null && !guard.IsDead())
			{
				if (Vector3.Distance(transform.position, guard.transform.position) > VillageLife.FollowReach)
				{
					Walk(dt, guard.transform.position, VillageLife.FollowReach - 0.5f);
				}
				walkFailed = false;
				doingSince = Time.time;
				return;
			}
			WalkOutAsParty(dt);
		}

		/// <summary>
		/// Walks to the cart, hooks it up and pulls it out past the village's edge, then heads off with it out of every
		/// player's sight - or walks out without it once it's gone or can't be got to
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="zdo">Its ZDO</param>
		private void LeaveWithPartyCart(float dt, ZDO zdo)
		{
			Vagon cart = Merchant.CartOf(zdo);
			if (cart == null || (partyPull != null && partyPull.Failed))
			{
				WalkOutAsParty(dt);
				return;
			}
			if (partyPull == null)
			{
				partyPull = new VillageLife.CartPull(this, cart);
				walkFailed = false;
				doingSince = Time.time;
			}
			if (!partyOutside && hasPartyAway)
			{
				if (partyPull.Tick(dt, partyAway, 2f))
				{
					walkFailed = false;
					partyOutside = !partyPull.Failed;
				}
				return;
			}
			if (!partyPull.Hitched())
			{
				partyPull.Tick(dt, transform.position, 100f);
				return;
			}
			Merchant.HeadAway(ai, village.Middle, dt);
		}

		/// <summary>
		/// Walks out past the village's edge, then heads off out of every player's sight
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void WalkOutAsParty(float dt)
		{
			if (!partyOutside && hasPartyAway)
			{
				if (Walk(dt, partyAway, 2f) || village.DistanceOutside(transform.position) > VillageLife.CartLeaveReach)
				{
					walkFailed = false;
					partyOutside = true;
				}
				return;
			}
			Merchant.HeadAway(ai, village.Middle, dt);
		}

		/// <summary>
		/// Leaves at once, the party having gone while no player was near - taking the cart with it when it pulls it
		/// </summary>
		private void PartyLeaveWhileAway()
		{
			ZDO zdo = nview.GetZDO();
			if (PullsPartyCart() && !Traveler.ByPortal(zdo))
			{
				Merchant.TakeCart(zdo);
			}
			Plugin.Log.LogInfo(LogName() + " left while no player was near");
			nview.Destroy();
		}

		/// <summary>
		/// Lets go of the cart it pulls, as it unloads
		/// </summary>
		private void ReleasePartyCart()
		{
			if (partyPull != null)
			{
				partyPull.Release();
				partyPull = null;
			}
		}
	}
}
