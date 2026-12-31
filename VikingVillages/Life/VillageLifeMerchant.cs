using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A wandering merchant's party's day in the village it visits (see Merchant) - the first guard pulling the cart in
	/// and setting it down at the village's edge, all walking to the middle and introducing themselves, the merchant
	/// standing at its spot by the fire to trade while its guards stroll about, talk and come back to it, the merchant
	/// hiding and the guards keeping by it through a raid, the rest mourning one who dies, and all leaving in the
	/// afternoon, a guard pulling the cart away
	/// </summary>
	internal partial class VillageLife : IWares
	{
		/// <summary>
		/// Gets the merchant's body, for its wares (see IWares)
		/// </summary>
		/// <returns>The body</returns>
		Character IWares.WaresBody()
		{
			return(humanoid);
		}

		/// <summary>
		/// Gets the merchant's network view, its wares on its ZDO
		/// </summary>
		/// <returns>The view</returns>
		ZNetView IWares.WaresView()
		{
			return(nview);
		}

		/// <summary>
		/// How far from the fire the merchant trades, how near its spot it has to be, and how far beside it the guard
		/// stands, in meters
		/// </summary>
		internal const float StallFromFire = 5f;
		internal const float StallReach = 1.5f;
		internal const float GuardBeside = 2.5f;

		/// <summary>
		/// How near an enemy has to be to the merchant for it to stop trading, in meters
		/// </summary>
		internal const float DangerReach = 20f;

		/// <summary>
		/// How far inside the village's edge the guard sets the cart down, and how far within the middle the party
		/// introduces itself to players, in meters
		/// </summary>
		internal const float CartInside = 3f;
		internal const float IntroduceReach = 20f;

		/// <summary>
		/// How likely the guard is to go back to the merchant when it picks what to do by day, and how long it stands by
		/// it once it's there, in seconds
		/// </summary>
		internal const float GuardReturnWeight = 50f;
		internal const float GuardStayMin = 30f;
		internal const float GuardStayMax = 60f;

		/// <summary>
		/// How long the merchant stands at its spot before looking again, in seconds
		/// </summary>
		internal const float StallStandMin = 20f;
		internal const float StallStandMax = 40f;

		/// <summary>
		/// How far past the village's edge a leaving guard pulls the cart before heading off out of sight, and how near the
		/// merchant keeps to the guard as they leave, in meters
		/// </summary>
		internal const float CartLeaveReach = 25f;
		internal const float FollowReach = 3f;

		/// <summary>
		/// How likely a viking of the village is to go and greet a merchant's party or a Dvergr envoy when it picks what
		/// to do by day with one to greet
		/// </summary>
		private const float GreetTalkWeight = 400f;

		/// <summary>
		/// The merchant's spot by the fire, once it's picked, and until when the guard stands by the merchant
		/// </summary>
		private Vector3 stallSpot;
		private bool hasStall;
		private float guardStayUntil;

		/// <summary>
		/// At a city, the party's spot in the Merchant's shop, whether it has looked for it, whether it found one, and the
		/// shop's middle (see CityShopSpot)
		/// </summary>
		private Vector3 partyShopSpot;
		private bool partyShopLooked;
		private bool hasPartyShopSpot;
		private Vector3 shopMiddle;

		/// <summary>
		/// For the guard at a city, its spot beside the merchant's in the Merchant's shop, and the merchant's spot it was
		/// worked out from (see GuardShopSpot)
		/// </summary>
		private Vector3 guardShopSpot;
		private Vector3 guardShopFrom;

		/// <summary>
		/// The travelers and the vikings of merchants' parties this viking of the village has greeted, by ZDO (see
		/// FirstMeeting)
		/// </summary>
		private readonly HashSet<ZDOID> greetedVisitors = new HashSet<ZDOID>();

		/// <summary>
		/// The name and number of the last of its party to die (see MerchantParty), given as it dies, for mourning it, or ""
		/// and -1 while none has
		/// </summary>
		private string partnerName = "";
		private int partnerNumber = -1;

		/// <summary>
		/// The longest the viking walks to where one of its party died before mourning from where it got to, and how long it
		/// has walked there, in seconds - kept over every PartnerMournJob for the same death, so a walk interrupted over
		/// and over doesn't keep the party from leaving
		/// </summary>
		private const float PartnerWalkMost = 120f;
		private float partnerWalked;

		/// <summary>
		/// Checks whether the viking is of a merchant's party
		/// </summary>
		/// <returns>True when it is</returns>
		public bool InMerchantParty()
		{
			return(nview != null && nview.IsValid() && Merchant.InParty(nview.GetZDO()));
		}

		/// <summary>
		/// Checks whether the viking is a merchant
		/// </summary>
		/// <returns>True when it is</returns>
		public bool IsMerchant()
		{
			return(nview != null && nview.IsValid() && Merchant.IsMerchant(nview.GetZDO()));
		}

		/// <summary>
		/// Checks whether a wandering merchant is in a village - come for the day, its time to leave not yet come - which
		/// a city's Merchant sells its excess to rather than sending a quest (see CityExcess)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when one is</returns>
		internal static bool MerchantIn(Village village)
		{
			long now = NetTime.Now();
			foreach (Character character in Character.GetAllCharacters())
			{
				ZDO zdo = ((character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO() : null);
				if (zdo != null && !character.IsDead() && Merchant.IsMerchant(zdo) && Village.ForFarm(Traveler.HostOf(zdo)) == village && now < zdo.GetLong(Traveler.LeaveAtKey, 0L))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether the merchant trades now - it has come to the village's middle, its time to leave hasn't come,
		/// all of its party live, it isn't in danger (see InDanger) and it isn't asleep, as it won't talk then
		/// either (see VikingSpeech.Asleep)
		/// </summary>
		/// <returns>True when it does</returns>
		public bool TradesNow()
		{
			if (!IsMerchant() || VikingSpeech.Asleep(humanoid))
			{
				return(false);
			}
			ZDO zdo = nview.GetZDO();
			return(zdo.GetBool(Merchant.ArrivedKey) && NetTime.Now() < zdo.GetLong(Traveler.LeaveAtKey, 0L) && zdo.GetVec3(Merchant.PartnerDiedKey, Vector3.zero) == Vector3.zero && !InDanger());
		}

		/// <summary>
		/// Checks whether the merchant is in danger, so it doesn't trade - a raid on the village, it's alerted, which
		/// every client sees, or a creature or viking that's its enemy and fights back (see FightsBack) is within
		/// DangerReach of it
		/// </summary>
		/// <returns>True when it is</returns>
		public bool InDanger()
		{
			if (InRaid() || (ai != null && ai.IsAlerted()))
			{
				return(true);
			}
			foreach (Character character in Character.GetAllCharacters())
			{
				if (!(character is Player) && !character.IsDead() && BaseAI.IsEnemy(humanoid, character) && Utils.DistanceXZ(character.transform.position, transform.position) < DangerReach && FightsBack(character))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Registers the RPCs of a merchant's party
		/// </summary>
		private void RegisterMerchantRpcs()
		{
			nview.Register<Vector3, string, int>(Merchant.PartnerDiedRpc, RPC_PartnerDied);
			nview.Register<int, string, int>(TradeRpc, RPC_Trade);
			nview.Register<int, bool>(TradedRpc, RPC_Traded);
			nview.Register<ZDOID>(BrowseRpc, RPC_Browse);
		}

		/// <summary>
		/// The RPCs a merchant's stock is changed by, on its owner, and a buyer is told whether its buy went through by
		/// </summary>
		internal const string TradeRpc = "vv_MerchantTrade";
		internal const string TradedRpc = "vv_MerchantTraded";

		/// <summary>
		/// The RPC a player with the merchant's wares open tells its owner they're still trading by, every half second
		/// or so (see TraderWindow), and how long the merchant holds still for each, in seconds
		/// </summary>
		internal const string BrowseRpc = "vv_MerchantBrowse";
		internal const float BrowseHold = 1.5f;

		/// <summary>
		/// Tells the merchant's owner the local player has its wares open, so it holds still facing them (see
		/// RPC_Browse)
		/// </summary>
		public void Browse()
		{
			Player player = Player.m_localPlayer;
			if (player != null && nview.IsValid())
			{
				nview.InvokeRPC(BrowseRpc, player.GetZDOID());
			}
		}

		/// <summary>
		/// Has the merchant, on its owner, pick again what it does when it's only standing at its spot, so it goes over to
		/// a city's Merchant calling it at once, or back to its spot once the call has ended (see CityTraderCall)
		/// </summary>
		public void Called()
		{
			if (nview.IsValid() && nview.IsOwner() && IsMerchant() && job is IdleJob)
			{
				Interrupt("the city's Merchant calling it over");
			}
		}

		/// <summary>
		/// Has the merchant stand still facing a player who has its wares open, on its owner, for BrowseHold seconds -
		/// held the way it faces a player who talks to it, so it doesn't walk off, even once its time to leave has come,
		/// until they close them. Not in danger (see InDanger), nor once one of its party has died
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="browser">The player's ZDO</param>
		private void RPC_Browse(long sender, ZDOID browser)
		{
			if (!nview.IsOwner() || !IsMerchant())
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			if (!zdo.GetBool(Merchant.ArrivedKey) || zdo.GetVec3(Merchant.PartnerDiedKey, Vector3.zero) != Vector3.zero || InDanger() || RaidReady())
			{
				return;
			}
			GameObject found = ZNetScene.instance.FindInstance(browser);
			Player player = ((found != null) ? found.GetComponent<Player>() : null);
			if (player == null)
			{
				return;
			}
			greeting = player;
			greetUntil = Mathf.Max(greetUntil, Time.time + BrowseHold);
		}

		/// <summary>
		/// Asks the merchant's owner to change its stock - taking a set out for a buy, which it answers (see
		/// TraderWindow.Traded), or putting one in for a sale
		/// </summary>
		/// <param name="request">The buy's number, for its answer, or 0 for a sale</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="change">How many it gains, or loses when below zero</param>
		public void AskTrade(int request, string prefab, int change)
		{
			nview.InvokeRPC(TradeRpc, request, prefab, change);
		}

		/// <summary>
		/// Changes the merchant's stock, on its owner, answering a buy with whether it had enough
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The buy's number, or 0 for a sale</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="change">How many it gains, or loses when below zero</param>
		private void RPC_Trade(long sender, int request, string prefab, int change)
		{
			if (!nview.IsOwner() || !IsMerchant())
			{
				return;
			}
			bool done = TraderTrade.ChangeStock(nview.GetZDO(), prefab, change);
			if (TestLog.On)
			{
				Plugin.Log.LogInfo(LogName() + ((change < 0) ? " sold " + (-change) : " bought " + change) + " " + prefab + (done ? "" : " - but had too few"));
			}
			if (request != 0)
			{
				nview.InvokeRPC(sender, TradedRpc, request, done);
			}
		}

		/// <summary>
		/// Takes the merchant's answer to a buy, on the buyer's client
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The buy's number</param>
		/// <param name="done">Whether it went through</param>
		private void RPC_Traded(long sender, int request, bool done)
		{
			TraderWindow.Traded(request, done);
		}

		/// <summary>
		/// Notes that another of the viking's party died, and where, on its owner, so it mourns it and leaves - or goes on
		/// leaving when it has mourned one already
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="at">Where it died</param>
		/// <param name="name">Its name</param>
		/// <param name="number">Its number (see MerchantParty)</param>
		private void RPC_PartnerDied(long sender, Vector3 at, string name, int number)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			MerchantParty.NoteDead(zdo, number);
			zdo.Set(Merchant.PartnerDiedKey, at);
			partnerName = name ?? "";
			partnerNumber = number;
			partnerWalked = 0f;
			if (ai.m_targetCreature == null && !zdo.GetBool(Merchant.MournedKey))
			{
				Interrupt("one of its party died");
			}
		}

		/// <summary>
		/// Picks what one of a merchant's party does next - through a raid the merchant hiding and its guards keeping by it,
		/// or in a city taking a place at its walls, gates or houses (see CityRaidPost), mourning one of them who has died,
		/// then leaving, leaving too once the afternoon comes, and until it has come to the village's middle, arriving - and
		/// by day the merchant standing at its spot by the fire to trade, and a guard strolling about, standing about,
		/// talking, petting the village's animals and going back to stand by the merchant now and then. A party that came to
		/// a city through its portal hub leaves through it as soon as a raid comes, and its guards keep by the merchant all
		/// day
		/// </summary>
		/// <returns>The job</returns>
		private Job ChooseMerchantJob()
		{
			ZDO zdo = nview.GetZDO();
			bool merchant = IsMerchant();
			bool portal = Traveler.ByPortal(zdo);
			Vector3 died = zdo.GetVec3(Merchant.PartnerDiedKey, Vector3.zero);
			if (RaidReady() && portal)
			{
				// It leaves for good, so it doesn't come back once the raid is over
				if (NetTime.Now() < zdo.GetLong(Traveler.LeaveAtKey, 0L))
				{
					zdo.Set(Traveler.LeaveAtKey, NetTime.Now());
					Plugin.Log.LogInfo(LogName() + " leaves " + VillageNames.Get(village) + " through the portal at once for the raid");
				}
				return(new PartyLeaveJob(this));
			}
			if (RaidReady())
			{
				if (merchant)
				{
					return(ShelterRaidJob());
				}
				// In a city the guard takes a place at its walls, gates or houses, as the city's own do
				Job post = (CityGuest() ? CityRaidPost() : null);
				return(post ?? new KeepByJob(this, Random.Range(GuardStayMin, GuardStayMax)));
			}
			if (died != Vector3.zero && !zdo.GetBool(Merchant.MournedKey))
			{
				return(new PartnerMournJob(this, died));
			}
			if (NetTime.Now() >= zdo.GetLong(Traveler.LeaveAtKey, 0L) || died != Vector3.zero)
			{
				return(new PartyLeaveJob(this));
			}
			if (!zdo.GetBool(Merchant.ArrivedKey))
			{
				return(new PartyArriveJob(this));
			}
			// At a city, the party keeps the city's evening - in the plaza's tavern from 20:00, and a tavern bed at 22:00,
			// with the plaza from 21:00 on the Harvest Festival's evening and from 17:00 for a wedding
			CitySchedule.Activity? guest = CityActivity();
			if (guest == CitySchedule.Activity.Tavern)
			{
				return(new GatherJob(this, false));
			}
			if (guest == CitySchedule.Activity.Sleep)
			{
				return(new RestJob(this));
			}
			Job celebrate = FindCelebrateWork();
			if (celebrate != null)
			{
				return(celebrate);
			}
			if (merchant)
			{
				// At a city low on food, it gives its food first
				Job gift = FindFoodGiftWork();
				if (gift != null)
				{
					return(gift);
				}
				if (OffStall())
				{
					return(new KeepByJob(this, 0f));
				}
				return(new IdleJob(this, Random.Range(StallStandMin, StallStandMax)));
			}
			Character partner = Merchant.PartnerOf(zdo);
			// A guard that came through a city's portal hub stays at its spot beside the merchant's, walking back to it
			// after a talk, never off about the city
			if (portal)
			{
				if (partner != null && OffStall())
				{
					return(new KeepByJob(this, 0f));
				}
				return(new IdleJob(this, Random.Range(IdleTimeMin, IdleTimeMax)));
			}
			if (partner != null && Time.time < guardStayUntil)
			{
				if (OffStall())
				{
					return(new KeepByJob(this, 0f));
				}
				return(new IdleJob(this, Mathf.Max(IdleTimeMin, guardStayUntil - Time.time)));
			}
			bool raining = VikingWeather.KeepsIndoors(transform.position);
			VillageLife talker = FindPartner();
			Character animal = ((raining || OtherDoing(PettingKey)) ? null : FindPetAnimal());
			float back = ((partner != null) ? GuardReturnWeight : 0f);
			float talk = ((talker != null) ? TravelerTalkWeight : 0f);
			float pet = ((animal != null) ? PetWeight : 0f);
			float stroll = (raining ? 0f : StrollWeight);
			float roll = Random.value * (back + talk + pet + stroll + IdleWeight);
			if (roll < back)
			{
				guardStayUntil = Time.time + Random.Range(GuardStayMin, GuardStayMax);
				return(new KeepByJob(this, 0f));
			}
			roll -= back;
			if (roll < talk)
			{
				TalkSession session = new TalkSession(this, talker, Random.Range(TalkTimeMin, TalkTimeMax));
				talker.JoinTalk(session);
				return(new TalkJob(this, session));
			}
			roll -= talk;
			if (roll < pet)
			{
				return(new PetJob(this, animal));
			}
			roll -= pet;
			if (roll < stroll)
			{
				return(new StrollJob(this));
			}
			return(new IdleJob(this, Random.Range(IdleTimeMin, IdleTimeMax), raining));
		}

		/// <summary>
		/// Checks whether the merchant or guard is off its spot (see StallSpot) by more than KeepByJob's reach of it outside
		/// a raid and a meter, so the job it walks back with doesn't end as it starts - or for the merchant a city's
		/// Merchant is calling over, off its spot beside them by more than that reach (see CityTraderCall.OffSpot)
		/// </summary>
		/// <returns>True when it is</returns>
		private bool OffStall()
		{
			if (IsMerchant() && village.IsCity() && CityTraderCall.Spot(nview.GetZDO(), transform.position, out Vector3 called))
			{
				return(CityTraderCall.OffSpot(transform.position, called, StallReach, true));
			}
			return(CityTraderCall.OffSpot(transform.position, StallSpot(), StallReach, false));
		}

		/// <summary>
		/// Gets the merchant's spot by the fire - StallFromFire from the village's gathering fire, toward where the cart was
		/// set down, on ground a viking can stand on - or else the village's middle. For a guard, its spot around the
		/// merchant's (see MerchantParty.GuardPlace). At a city, the party's spot in the Merchant's shop (see CityShopSpot
		/// and GuardShopSpot), but the one by the plaza's fire while a Dvergr envoy's mages keep with the Merchant - and for
		/// the merchant, beside the city's Merchant while they call it over to trade (see CityTraderCall)
		/// </summary>
		/// <returns>The spot</returns>
		private Vector3 StallSpot()
		{
			if (IsMerchant() && village.IsCity() && CityTraderCall.Spot(nview.GetZDO(), transform.position, out Vector3 called))
			{
				return(called);
			}
			// At a city, the party keeps to the Merchant's shop, but to the plaza while the Dvergr envoy's mages are there
			if (village.IsCity() && !EnvoyLife.Keeping(village, Envoy.CityMerchant))
			{
				if (!partyShopLooked)
				{
					partyShopLooked = true;
					hasPartyShopSpot = CityShopSpot(out partyShopSpot);
				}
				if (hasPartyShopSpot)
				{
					return((IsMerchant() ? partyShopSpot : GuardShopSpot()));
				}
			}
			if (!hasStall)
			{
				Fireplace fire = village.Fire();
				Vector3 center = ((fire != null) ? fire.transform.position : village.Middle);
				Vector3 cart = PartyCartSpot();
				Vector3 way = ((cart != Vector3.zero) ? cart - center : transform.position - center);
				way.y = 0f;
				way = ((way.sqrMagnitude > 0.01f) ? way.normalized : Vector3.forward);
				Vector3 spot = center + way * ((fire != null) ? StallFromFire : 0f);
				if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, spot, 3f, Pathfinding.AgentType.Humanoid))
				{
					spot = valid;
				}
				if (!IsMerchant())
				{
					spot += MerchantParty.GuardPlace(MerchantParty.NumberOf(nview.GetZDO()), way, GuardBeside);
					if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 beside, spot, 1.5f, Pathfinding.AgentType.Humanoid))
					{
						spot = beside;
					}
				}
				stallSpot = spot;
				hasStall = true;
			}
			return(stallSpot);
		}

		/// <summary>
		/// Finds a party's spot at a city - in the city's Merchant's shop, on its floor (see FloorSpot), for the merchant to
		/// idle and trade in, noted on its ZDO for its guard to stand beside (see GuardShopSpot), or the one it noted
		/// already. The guard's own spot on the floor is where it stands while the merchant hasn't noted one. Notes the
		/// shop's middle too
		/// </summary>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when the city has no Merchant's shop</returns>
		private bool CityShopSpot(out Vector3 spot)
		{
			spot = Vector3.zero;
			if (!CityShop(village, out VillagePaths.House house))
			{
				return(false);
			}
			shopMiddle = house.Center;
			ZDO zdo = nview.GetZDO();
			spot = (IsMerchant() ? zdo.GetVec3(Merchant.ShopSpotKey, Vector3.zero) : Vector3.zero);
			if (spot == Vector3.zero)
			{
				spot = FloorSpot(house);
				if (IsMerchant() && nview.IsOwner())
				{
					zdo.Set(Merchant.ShopSpotKey, spot);
				}
			}
			return(true);
		}

		/// <summary>
		/// Finds a city's Merchant's shop
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="house">Set to the shop's house</param>
		/// <returns>False when the city has none</returns>
		internal static bool CityShop(Village village, out VillagePaths.House house)
		{
			house = default(VillagePaths.House);
			string shop = CityHomes.DesignFor(CityProfessions.Profession.Merchant, true);
			CityHomes.Place place = CityHomes.Places(village).Find((CityHomes.Place candidate) => CityDesigns.Is(candidate.Design, shop));
			if (place.Design == null)
			{
				return(false);
			}
			house = place.House;
			return(true);
		}

		/// <summary>
		/// Gets a guard's spot in a city's Merchant's shop - for the first guard, GuardBeside from the spot its merchant
		/// noted, toward the shop's middle (see BesideTrader), on ground a viking can stand on. The others have their own
		/// spots on the floor, as the first does while the merchant hasn't noted one
		/// </summary>
		/// <returns>The spot</returns>
		private Vector3 GuardShopSpot()
		{
			if (MerchantParty.NumberOf(nview.GetZDO()) != MerchantParty.LeadGuard)
			{
				return(partyShopSpot);
			}
			ZDO merchant = Merchant.PartnerZdoOf(nview.GetZDO());
			Vector3 trader = ((merchant != null) ? merchant.GetVec3(Merchant.ShopSpotKey, Vector3.zero) : Vector3.zero);
			if (trader == Vector3.zero)
			{
				return(partyShopSpot);
			}
			if (trader != guardShopFrom)
			{
				guardShopFrom = trader;
				guardShopSpot = BesideTrader(trader, shopMiddle);
				if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, guardShopSpot, 1.5f, Pathfinding.AgentType.Humanoid))
				{
					guardShopSpot = valid;
				}
			}
			return(guardShopSpot);
		}

		/// <summary>
		/// Works out where the guard stands beside its merchant in a city's Merchant's shop - GuardBeside from the
		/// merchant's spot, level with it, toward the shop's middle so it's on the shop's floor, or to one side when the
		/// spot is the middle
		/// </summary>
		/// <param name="trader">The merchant's spot</param>
		/// <param name="middle">The shop's middle</param>
		/// <returns>The guard's spot</returns>
		internal static Vector3 BesideTrader(Vector3 trader, Vector3 middle)
		{
			Vector3 way = middle - trader;
			way.y = 0f;
			way = ((way.sqrMagnitude > 0.01f) ? way.normalized : Vector3.right);
			return(trader + way * GuardBeside);
		}

		/// <summary>
		/// Finds where a party's guard sets its cart down at a city - the middle of the city's farm nearest where they came
		/// in from, on the navmesh
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="from">Where they came in from</param>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when the city's plan has no farm</returns>
		internal static bool CityCartSpot(Village village, Vector3 from, out Vector3 spot)
		{
			spot = Vector3.zero;
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null || plan.Farms.Count == 0)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector2 near = new Vector2(from.x - anchor.x, from.z - anchor.z);
			Vector2 best = plan.Farms[0].Box.Center;
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				if (Vector2.Distance(farm.Box.Center, near) < Vector2.Distance(best, near))
				{
					best = farm.Box.Center;
				}
			}
			spot = new Vector3(anchor.x + best.x, village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y), anchor.z + best.y);
			if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, spot, 5f, Pathfinding.AgentType.Humanoid))
			{
				spot = valid;
			}
			return(true);
		}

		/// <summary>
		/// Gets where the party's cart was set down - noted on the first guard, and on the others once they come to the
		/// middle (see PartyArriveJob)
		/// </summary>
		/// <returns>The spot, or zero when it hasn't been</returns>
		private Vector3 PartyCartSpot()
		{
			ZDO zdo = nview.GetZDO();
			Vector3 own = zdo.GetVec3(Merchant.CartSpotKey, Vector3.zero);
			if (own != Vector3.zero)
			{
				return(own);
			}
			ZDO guard = MerchantParty.MemberZdo(zdo, MerchantParty.LeadGuard);
			return((guard != null) ? guard.GetVec3(Merchant.CartSpotKey, Vector3.zero) : Vector3.zero);
		}

		/// <summary>
		/// Checks whether the viking is the one who pulls the party's cart away (see MerchantParty.Puller)
		/// </summary>
		/// <returns>True when it is</returns>
		private bool PullsPartyCart()
		{
			ZDO zdo = nview.GetZDO();
			return(MerchantParty.PullerNumber(zdo) == MerchantParty.NumberOf(zdo));
		}

		/// <summary>
		/// Introduces the viking to the players near the village's middle as the party gets there - greeting the nearest,
		/// with a wave and its name, and getting to know the rest, who hear it too - and notes that it has arrived
		/// </summary>
		private void Introduce()
		{
			nview.GetZDO().Set(Merchant.ArrivedKey, true);
			Player nearest = null;
			float nearestDistance = IntroduceReach;
			foreach (Player player in Player.GetAllPlayers())
			{
				if (!CanTalkTo(player) || GhostPlayers.Ghost(player))
				{
					continue;
				}
				float distance = Vector3.Distance(player.transform.position, transform.position);
				if (distance > IntroduceReach)
				{
					continue;
				}
				if (distance <= nearestDistance)
				{
					nearest = player;
					nearestDistance = distance;
				}
				VikingSpeech.Meet(humanoid, player.GetPlayerID());
				VikingIdentity.Answered(nview, player.GetPlayerID(), false);
			}
			if (nearest != null)
			{
				Greet(nearest, GreetFaceTime, false);
			}
			Plugin.Log.LogInfo(LogName() + " came to the middle of " + VillageNames.Get(village) + (IsMerchant() ? " to trade" : " to guard the trader"));
		}

		/// <summary>
		/// Finds a merchant's party for a viking of the village to greet while it's in the village - one that came to the
		/// village's middle, standing or strolling about, that it hasn't greeted yet. A viking out of the village, like
		/// one out foraging, greets it once it's back. Only a party seen coming to the middle on this client is greeted,
		/// since who a viking has greeted is kept only while it's loaded. Their talk notes it as greeted, starting with a
		/// handshake (see FirstMeeting)
		/// </summary>
		/// <returns>The merchant or guard, or null when there's none to greet</returns>
		private VillageLife FindVisitorToGreet()
		{
			if (IsTraveler() || Time.time < nextVisitorGreetCheck)
			{
				return(null);
			}
			nextVisitorGreetCheck = Time.time + 10f;
			if (!InVillage(transform.position))
			{
				return(null);
			}
			foreach (VillageLife other in All)
			{
				if (other == this || other.village != village || !other.InMerchantParty() || other.ai.m_targetCreature != null || !other.nview.GetZDO().GetBool(Merchant.ArrivedKey))
				{
					continue;
				}
				if (other.job != null && !(other.job is IdleJob) && !(other.job is StrollJob))
				{
					continue;
				}
				ZDOID id = other.nview.GetZDO().m_uid;
				if (greetedVisitors.Contains(id) || other.arrivedAt < 0f)
				{
					continue;
				}
				return(other);
			}
			return(null);
		}

		/// <summary>
		/// When this viking of the village next looks for a merchant's party to greet, in Time.time seconds
		/// </summary>
		private float nextVisitorGreetCheck;

		/// <summary>
		/// When a merchant's party's viking came to the middle, in Time.time seconds, or -1 when it hasn't on this client
		/// </summary>
		private float arrivedAt = -1f;

		/// <summary>
		/// Gathers what the party's lines are filled in with (see MerchantSpeech)
		/// </summary>
		/// <param name="player">The name of the player it speaks to, or ""</param>
		/// <returns>The values, by token</returns>
		private Dictionary<string, string> MerchantValues(string player)
		{
			ZDO zdo = nview.GetZDO();
			ZDO partner = Merchant.PartnerZdoOf(zdo);
			string own = VikingNames.Get(humanoid);
			bool merchant = IsMerchant();
			// The last to die may be another guard rather than the one it speaks of as the trader or guard
			bool partnerDied = (merchant || partnerNumber == MerchantParty.MerchantNumber);
			string other = ((partner != null) ? VikingNames.Get(partner) : (partnerDied ? partnerName : ""));
			return(MerchantSpeech.Values(player, VillageNames.Get(village), (merchant ? own : other), (merchant ? other : own), ((partnerName.Length > 0) ? partnerName : other), Traveler.HomeName(zdo.GetInt(Traveler.OriginKey, -1))));
		}

		/// <summary>
		/// Checks whether the viking mourns another guard as a guard itself, rather than its merchant
		/// </summary>
		/// <returns>True when it does</returns>
		private bool MournsFellowGuard()
		{
			return(!IsMerchant() && partnerNumber >= 0 && partnerNumber != MerchantParty.MerchantNumber);
		}

		/// <summary>
		/// Picks a greeting of the merchant's or the guard's for a player (see MerchantSpeech.Greeting)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <returns>The line</returns>
		private string MerchantGreeting(Player player, bool known)
		{
			return(MerchantSpeech.Greeting(IsMerchant(), known, VikingNames.Get(humanoid), MerchantValues(player.GetPlayerName())));
		}

		/// <summary>
		/// Picks what the merchant or the guard says when a player it knows talks to it - the merchant putting them off
		/// while it's in danger and won't trade, and otherwise now and then offering to sell them something to wear when
		/// they have no clothes on (see VikingClothesSpeech), and at a city low on food now and then sorry for its hard
		/// times (see MerchantSpeech.LowFoodAnswerChance)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line</returns>
		private string MerchantAnswer(Player player)
		{
			if (IsMerchant() && InDanger())
			{
				return(MerchantSpeech.Pick(MerchantSpeech.MerchantDangerAnswers, MerchantValues(player.GetPlayerName())) ?? VikingSpeech.Answer(player, IsNight(), ""));
			}
			string[] answers = (IsMerchant() ? MerchantSpeech.ForCity(MerchantSpeech.MerchantAnswers, MerchantSpeech.CityMerchantAnswers, village.IsCity()) : MerchantSpeech.ForCity(MerchantSpeech.GuardAnswers, MerchantSpeech.CityGuardAnswers, village.IsCity()));
			answers = MerchantSpeech.ForPortal(answers, (IsMerchant() ? MerchantSpeech.PortalMerchantAnswers : MerchantSpeech.PortalGuardAnswers), CamePortal());
			// In a city low on food, it's sorry for the city's hard times now and then
			if (village.IsCity() && CityLowOnFood() && Random.value < MerchantSpeech.LowFoodAnswerChance)
			{
				answers = (IsMerchant() ? MerchantSpeech.CityLowFoodMerchantAnswers : MerchantSpeech.CityLowFoodGuardAnswers);
			}
			return(VikingClothesSpeech.Chat(player, true) ?? MerchantSpeech.Pick(answers, MerchantValues(player.GetPlayerName())) ?? VikingSpeech.Answer(player, IsNight(), ""));
		}

		/// <summary>
		/// Picks what one of the village's vikings says to a player about the merchant visiting, or that visited lately,
		/// now and then (see MerchantSpeech.VillageAnswerChance)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null for anything else</returns>
		private string MerchantVisitAnswer(Player player)
		{
			Merchant.Visit visit = ((Random.value < MerchantSpeech.VillageAnswerChance) ? Merchant.VisitOf(village) : null);
			if (visit == null)
			{
				return(null);
			}
			Dictionary<string, string> values = MerchantSpeech.Values(player.GetPlayerName(), VillageNames.Get(village), visit.Name, visit.Guard, "", visit.Home);
			string[] answers = (visit.Here ? MerchantSpeech.ForCity(MerchantSpeech.VisitingAnswers, MerchantSpeech.CityVisitingAnswers, village.IsCity()) : MerchantSpeech.ForCity(MerchantSpeech.VisitedAnswers, MerchantSpeech.CityVisitedAnswers, village.IsCity()));
			return(MerchantSpeech.Pick(answers, values));
		}

		/// <summary>
		/// Picks a talk with or about a merchant's party - one two of the party have with each other, one either
		/// starts with a viking of the village, one a viking of the village starts with either, or now and then one two of
		/// the village's vikings have about the merchant visiting, or that visited lately (see
		/// MerchantSpeech.VillageTalkChance)
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		private static string[] MerchantTalk(VillageLife leader, VillageLife partner)
		{
			// The party came the whole way together, so with each other they talk about the day, not the road
			if (leader.InMerchantParty() && partner.InMerchantParty())
			{
				if (!leader.IsMerchant() && !partner.IsMerchant())
				{
					return(MerchantSpeech.PickTalk(MerchantSpeech.FellowGuardTalks, leader.MerchantValues("")));
				}
				return(MerchantSpeech.PickTalk(MerchantSpeech.ForPortal(leader.IsMerchant() ? MerchantSpeech.MerchantPartyTalks : MerchantSpeech.GuardPartyTalks, null, leader.CamePortal()), leader.MerchantValues("")));
			}
			bool city = (leader.village != null && leader.village.IsCity());
			if (leader.InMerchantParty())
			{
				return(MerchantSpeech.PickTalk(MerchantSpeech.ForPortal(leader.IsMerchant() ? MerchantSpeech.MerchantTalks : MerchantSpeech.ForCity(MerchantSpeech.GuardTalks, MerchantSpeech.CityGuardTalks, city), null, leader.CamePortal()), leader.MerchantValues("")));
			}
			if (partner.InMerchantParty())
			{
				string[][] talks = (partner.IsMerchant() ? MerchantSpeech.ForPortal(MerchantSpeech.ForCity(MerchantSpeech.VillagerMerchantTalks, MerchantSpeech.CityVillagerMerchantTalks, city), null, partner.CamePortal()) : MerchantSpeech.ForPortal(MerchantSpeech.VillagerGuardTalks, MerchantSpeech.PortalVillagerGuardTalks, partner.CamePortal()));
				return(MerchantSpeech.PickTalk(talks, partner.MerchantValues("")));
			}
			Merchant.Visit visit = ((Random.value < MerchantSpeech.VillageTalkChance) ? Merchant.VisitOf(leader.village) : null);
			if (visit == null)
			{
				return(null);
			}
			Dictionary<string, string> values = MerchantSpeech.Values("", VillageNames.Get(leader.village), visit.Name, visit.Guard, "", visit.Home);
			return(MerchantSpeech.PickTalk(visit.Here ? MerchantSpeech.ForPortal(MerchantSpeech.VisitingTalks, null, visit.ByPortal) : MerchantSpeech.VisitedTalks, values));
		}

		/// <summary>
		/// Checks whether the viking's party came to a city through its portal hub, and leaves through it
		/// </summary>
		/// <returns>True when it did</returns>
		private bool CamePortal()
		{
			return(nview != null && nview.IsValid() && Traveler.ByPortal(nview.GetZDO()));
		}

		/// <summary>
		/// Runs a merchant's party's own part of a traveler's life each update - noting its visit on the village once the
		/// merchant has a name
		/// </summary>
		private void UpdateMerchantParty()
		{
			if (!travelerNoted && IsMerchant() && VikingNames.Get(humanoid).Length > 0)
			{
				travelerNoted = true;
				Merchant.NoteVisit(village, nview.GetZDO());
			}
		}

		/// <summary>
		/// The party's arrival - the first guard pulling the cart in from where they came to the village's edge and setting
		/// it down there, then all walking to the merchant's spot by the fire (see StallSpot) and introducing themselves
		/// (see Introduce). The others keep by the first guard while it pulls the cart in, and walk in alone without it. A
		/// party that came through a city's portal hub has no cart, and walks in from the portal at once
		/// </summary>
		private class PartyArriveJob : Job
		{
			private CartPull pull;
			private Vector3 edge;
			private bool hasEdge;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public PartyArriveJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Walks in, the first guard pulling the cart to the village's edge first
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has come to the middle, or can't get there</returns>
			public override bool Tick(float dt)
			{
				ZDO zdo = life.nview.GetZDO();
				// A party that came through a city's portal hub has no cart, and walks in together from the portal
				bool portal = Traveler.ByPortal(zdo);
				int number = MerchantParty.NumberOf(zdo);
				bool pulls = (number == MerchantParty.LeadGuard);
				if (pulls && !portal && zdo.GetVec3(Merchant.CartSpotKey, Vector3.zero) == Vector3.zero)
				{
					return(PullIn(dt, zdo));
				}
				if (!pulls && !portal)
				{
					ZDO guard = MerchantParty.MemberZdo(zdo, MerchantParty.LeadGuard);
					Character puller = MerchantParty.Member(zdo, MerchantParty.LeadGuard);
					if (guard != null && puller != null && guard.GetVec3(Merchant.CartSpotKey, Vector3.zero) == Vector3.zero)
					{
						life.mover = "keeping by the guard who pulls the cart in";
						life.KeepNear(dt, puller, FollowReach + MerchantParty.FollowFarther(number));
						return(false);
					}
					// The others note where the cart was set down too, to find it by when the first guard dies and one of
					// them pulls the cart away
					Vector3 cartSpot = ((guard != null) ? guard.GetVec3(Merchant.CartSpotKey, Vector3.zero) : Vector3.zero);
					if (cartSpot != Vector3.zero && zdo.GetVec3(Merchant.CartSpotKey, Vector3.zero) != cartSpot)
					{
						zdo.Set(Merchant.CartSpotKey, cartSpot);
					}
				}
				Vector3 spot = life.StallSpot();
				if (Utils.DistanceXZ(life.transform.position, spot) > StallReach)
				{
					life.Go(dt, spot, StallReach * 0.8f, false);
					if (!life.moveFailed)
					{
						return(false);
					}
					life.moveFailed = false;
				}
				life.arrivedAt = Time.time;
				life.Introduce();
				return(true);
			}

			/// <summary>
			/// Pulls the cart to the village's edge on the way the party came in, and sets it down there, noting where
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="zdo">The guard's ZDO</param>
			/// <returns>False - it goes on walking to the middle once the cart is down</returns>
			private bool PullIn(float dt, ZDO zdo)
			{
				Vagon cart = Merchant.CartOf(zdo);
				if (cart == null)
				{
					Plugin.Log.LogWarning(life.LogName() + " comes into " + VillageNames.Get(life.village) + " without the trader's cart - " + Merchant.NoCartReason(zdo, life.transform.position));
					zdo.Set(Merchant.CartSpotKey, life.transform.position);
					return(false);
				}
				if (!hasEdge)
				{
					// A city's cart is left on its farm nearest the way they came, outside the walls
					if (!life.village.IsCity() || !CityCartSpot(life.village, life.transform.position, out edge))
					{
						edge = Merchant.EdgeIn(life.village.Middle, life.transform.position, CartInside, life.village.Contains);
						if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, edge, 4f, Pathfinding.AgentType.Humanoid))
						{
							edge = valid;
						}
					}
					hasEdge = true;
					pull = new CartPull(life, cart);
				}
				if (!pull.Tick(dt, edge, 1.5f))
				{
					return(false);
				}
				life.moveFailed = false;
				pull.Release();
				zdo.Set(Merchant.CartSpotKey, cart.transform.position);
				Plugin.Log.LogInfo(life.LogName() + " set the trader's cart down at the edge of " + VillageNames.Get(life.village) + (pull.Failed ? ", where it got to" : ""));
				return(false);
			}

			/// <summary>
			/// Lets go of the cart
			/// </summary>
			public override void End()
			{
				if (pull != null)
				{
					pull.Release();
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Arrive" + ((pull != null && pull.Hitched()) ? ", pulling the cart in" : ", walking to the middle"));
			}
		}

		/// <summary>
		/// Walks after another of the party while they're farther than a distance away, standing where it is otherwise
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="other">The other</param>
		/// <param name="reach">The distance, in meters</param>
		private void KeepNear(float dt, Character other, float reach)
		{
			if (Vector3.Distance(transform.position, other.transform.position) > reach)
			{
				Go(dt, other.transform.position, reach - 0.5f, false);
				moveFailed = false;
			}
		}

		/// <summary>
		/// Walking back to the merchant's spot by the fire - the merchant to trade there, a guard to stand by it - and
		/// standing there a while, facing out, through a raid for a guard
		/// </summary>
		private class KeepByJob : Job
		{
			private readonly float stay;
			private float until = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="stayFor">How long it stands there once it's there, in seconds - none to end on getting there</param>
			public KeepByJob(VillageLife owner, float stayFor) : base(owner)
			{
				stay = stayFor;
			}

			/// <summary>
			/// Walks to its spot by the merchant, then stands there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stood there long enough, or can't get there</returns>
			public override bool Tick(float dt)
			{
				Character merchant = (life.IsMerchant() ? null : Merchant.PartnerOf(life.nview.GetZDO()));
				Vector3 spot = ((merchant != null && !life.InRaid()) ? life.StallSpot() : ((merchant != null) ? merchant.transform.position : life.StallSpot()));
				float reach = ((merchant != null && life.InRaid()) ? GuardBeside : StallReach);
				if (until < 0f)
				{
					if (Utils.DistanceXZ(life.transform.position, spot) > reach)
					{
						life.Go(dt, spot, reach * 0.8f, false);
						if (!life.moveFailed)
						{
							return(false);
						}
						life.moveFailed = false;
					}
					until = Time.time + stay;
				}
				if (merchant != null && life.InRaid() && Utils.DistanceXZ(life.transform.position, merchant.transform.position) > GuardBeside + 2f)
				{
					until = -1f;
					return(false);
				}
				life.ai.StopMoving();
				return(Time.time >= until);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return(life.IsMerchant() ? "Go back to trading" : "Keep by the trader");
			}
		}

		/// <summary>
		/// Finds the house a merchant shelters in, from a raid or the rain - the standing house of the village's core
		/// nearest it, having none of its own
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>False when the viking isn't a merchant, or none of the core stands</returns>
		private bool NearestShelter(out VillagePaths.House house)
		{
			house = default(VillagePaths.House);
			if (!IsMerchant() || village == null)
			{
				return(false);
			}
			float nearest = float.MaxValue;
			bool found = false;
			foreach (VillagePaths.House standing in VillageRecords.StandingCore(village))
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
		/// Checks whether there's a raid on the village
		/// </summary>
		/// <returns>True when there is</returns>
		private bool InRaid()
		{
			return(village != null && VillageRaids.On(village));
		}

		/// <summary>
		/// Mourning another of the party where it died, or from where the viking stands when that's out in deep water (see
		/// OutInDeepWater) - standing there facing it, grieving now and then and saying a word of farewell - then noting it
		/// has, so the viking leaves. However it ends on its own, it notes that, since the party only leaves once it has
		/// </summary>
		private class PartnerMournJob : Job
		{
			private readonly Vector3 at;
			private float until = -1f;
			private float nextGrieve;
			private float speakAt = -1f;

			/// <summary>
			/// Whether it has grieved yet, kneeling the first time
			/// </summary>
			private bool grieved;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="died">Where the other died</param>
			public PartnerMournJob(VillageLife owner, Vector3 died) : base(owner)
			{
				at = died;
			}

			/// <summary>
			/// Walks to where the other died, for PartnerWalkMost seconds at the most, then mourns it there - or from where
			/// the viking stands when it can't get there or that's out in deep water. Swimming once it would stand there, it
			/// leaves without mourning, so it doesn't stay in the water
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has mourned long enough, or is swimming where it would mourn</returns>
			public override bool Tick(float dt)
			{
				if (until < 0f && Utils.DistanceXZ(life.transform.position, at) > MournDistance + 0.5f && life.partnerWalked < PartnerWalkMost && !life.OutInDeepWater(at))
				{
					life.partnerWalked += dt;
					life.Go(dt, at, MournDistance, false);
					if (!life.moveFailed)
					{
						return(false);
					}
					life.moveFailed = false;
				}
				if (life.humanoid.IsSwimming())
				{
					Mourned();
					return(true);
				}
				if (until < 0f)
				{
					until = Time.time + Random.Range(MournTimeMin, MournTimeMax);
					nextGrieve = Time.time + Random.Range(0.5f, 1.5f);
					speakAt = Time.time + Random.Range(MournSpeakDelayMin, MournSpeakDelayMax);
				}
				life.Face(at);
				life.ai.StopMoving();
				if (Time.time >= nextGrieve)
				{
					// It kneels where the other died first, then grieves however it's moved to
					VikingPoses.Grieve(life.humanoid, !grieved);
					grieved = true;
					nextGrieve = Time.time + Random.Range(GrieveIntervalMin, GrieveIntervalMax);
				}
				if (speakAt >= 0f && Time.time >= speakAt)
				{
					speakAt = -1f;
					bool fellow = life.MournsFellowGuard();
					string[] words = (life.IsMerchant() ? MerchantSpeech.MerchantMourning : (fellow ? MerchantSpeech.FellowGuardMourning : MerchantSpeech.GuardMourning));
					if (life.IsDvergr())
					{
						words = life.PartyLines(life.IsMerchant() ? DvergrMerchantSpeech.MerchantMourning : (fellow ? DvergrMerchantSpeech.FellowGuardMourning : DvergrMerchantSpeech.GuardMourning));
					}
					string line = MerchantSpeech.Pick(words, life.MerchantValues(""));
					if (!string.IsNullOrEmpty(line))
					{
						VillageDvergrSpeech.Chatter(life.humanoid, line);
					}
				}
				if (Time.time < until)
				{
					return(false);
				}
				Mourned();
				return(true);
			}

			/// <summary>
			/// Notes on the viking that it has mourned, so it leaves next
			/// </summary>
			private void Mourned()
			{
				life.nview.GetZDO().Set(Merchant.MournedKey, true);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return((until < 0f) ? "Mourn one of its party, walking there" : "Mourn one of its party, " + Mathf.Max(0f, until - Time.time).ToString("F0") + "s left");
			}
		}

		/// <summary>
		/// The party setting off - the merchant and the one pulling the cart (see PullsPartyCart) saying goodbye, that one
		/// walking to the cart, hooking it up and pulling it out past the village's edge, away from the middle, and the
		/// others keeping by it, then heading off out of every player's sight, the way the game's night monsters leave at
		/// dawn, until no player is within VillageDeparted.GoneReach and it's gone, with its cart. A party that came through
		/// a city's portal hub walks back to the portal, each of them gone through it once there
		/// </summary>
		private class PartyLeaveJob : Job
		{
			/// <summary>
			/// How near the spot in front of its portal one of a party leaving through it walks before it's gone, in meters
			/// </summary>
			private const float PortalReach = 1f;

			private CartPull pull;
			private Vector3 away;
			private bool hasAway;
			private bool outside;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public PartyLeaveJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Says goodbye and picks where it heads out to
			/// </summary>
			public override void Begin()
			{
				string[] farewells = (life.IsMerchant() ? MerchantSpeech.ForCity(MerchantSpeech.MerchantFarewells, MerchantSpeech.CityMerchantFarewells, life.village.IsCity()) : MerchantSpeech.GuardFarewells);
				farewells = MerchantSpeech.ForPortal(farewells, (life.IsMerchant() ? MerchantSpeech.PortalMerchantFarewells : MerchantSpeech.PortalGuardFarewells), life.CamePortal());
				if (life.IsDvergr())
				{
					farewells = life.PartyLines(life.IsMerchant() ? DvergrMerchantSpeech.MerchantFarewells : DvergrMerchantSpeech.GuardFarewells);
				}
				if (life.IsMerchant() || life.PullsPartyCart())
				{
					life.SayAsTraveler(MerchantSpeech.Pick(farewells, life.MerchantValues("")));
				}
				Vector3 cart = life.PartyCartSpot();
				Vector3 from = ((cart != Vector3.zero) ? cart : life.transform.position);
				away = Merchant.EdgeSpot(life.village.Middle, life.village.Radius + CartLeaveReach, from, 0f);
				hasAway = (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out away, away, 6f, Pathfinding.AgentType.Humanoid));
				if (!hasAway)
				{
					hasAway = life.village.ArrivalSpot(out away);
				}
				Plugin.Log.LogInfo(life.LogName() + " is setting off from " + VillageNames.Get(life.village));
			}

			/// <summary>
			/// Pulls the cart out, or keeps by the guard, and is taken away once no player is near - or walks back to the
			/// portal it came out of (see ThroughPortal)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>False - it goes on until the viking is gone</returns>
			public override bool Tick(float dt)
			{
				ZDO zdo = life.nview.GetZDO();
				if (Traveler.ByPortal(zdo))
				{
					return(ThroughPortal(dt, zdo));
				}
				bool pulls = life.PullsPartyCart();
				if (Player.GetClosestPlayer(life.transform.position, VillageDeparted.GoneReach) == null)
				{
					if (pulls)
					{
						Merchant.TakeCart(zdo);
					}
					life.travelerOut = true;
					life.ai.StopMoving();
					return(false);
				}
				if (pulls)
				{
					return(LeaveWithCart(dt, zdo));
				}
				Character puller = MerchantParty.Member(zdo, MerchantParty.PullerNumber(zdo));
				if (puller != null && !puller.IsDead())
				{
					life.mover = "keeping by the one pulling the cart as they leave";
					life.KeepNear(dt, puller, FollowReach + MerchantParty.FollowFarther(MerchantParty.NumberOf(zdo)));
					return(false);
				}
				return(WalkOut(dt));
			}

			/// <summary>
			/// Walks to the cart, hooks it up and pulls it out, or walks out without it once it's gone or can't be got to
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="zdo">The ZDO of the viking</param>
			/// <returns>False - it goes on until the viking is gone</returns>
			private bool LeaveWithCart(float dt, ZDO zdo)
			{
				Vagon cart = Merchant.CartOf(zdo);
				if (cart == null || (pull != null && pull.Failed))
				{
					return(WalkOut(dt));
				}
				if (pull == null)
				{
					pull = new CartPull(life, cart);
				}
				if (!outside && hasAway)
				{
					if (pull.Tick(dt, away, 2f))
					{
						life.moveFailed = false;
						outside = !pull.Failed;
					}
					return(false);
				}
				if (!pull.Hitched())
				{
					pull.Tick(dt, life.transform.position, 100f);
					return(false);
				}
				life.mover = "pulling the trader's cart away";
				Merchant.HeadAway(life.ai, life.village.Middle, dt);
				return(false);
			}

			/// <summary>
			/// Walks back to the portal of the city's hub it came out of, and is gone through it once there, or at once
			/// with no player near
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="zdo">The viking's ZDO</param>
			/// <returns>False - it goes on until the viking is gone</returns>
			private bool ThroughPortal(float dt, ZDO zdo)
			{
				Vector3 portal = zdo.GetVec3(Traveler.PortalKey, Vector3.zero);
				if (Player.GetClosestPlayer(life.transform.position, VillageDeparted.GoneReach) != null && Utils.DistanceXZ(life.transform.position, portal) > PortalReach)
				{
					life.mover = "leaving through the portal";
					life.Go(dt, portal, PortalReach, false);
					if (!life.moveFailed)
					{
						return(false);
					}
					life.moveFailed = false;
				}
				life.travelerOut = true;
				life.ai.StopMoving();
				return(false);
			}

			/// <summary>
			/// Walks out past the village's edge, then heads off out of every player's sight
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>False - it goes on until the viking is gone</returns>
			private bool WalkOut(float dt)
			{
				if (!outside && hasAway)
				{
					life.Go(dt, away, 2f, false);
					if (life.moveFailed || life.village.DistanceOutside(life.transform.position) > TravelerLeaveReach || Utils.DistanceXZ(life.transform.position, away) < 2.5f)
					{
						life.moveFailed = false;
						outside = true;
					}
					return(false);
				}
				life.mover = "leaving the village it visited";
				Merchant.HeadAway(life.ai, life.village.Middle, dt);
				return(false);
			}

			/// <summary>
			/// Lets go of the cart
			/// </summary>
			public override void End()
			{
				if (pull != null)
				{
					pull.Release();
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				if (Traveler.ByPortal(life.nview.GetZDO()))
				{
					return("Leave, through the portal");
				}
				return("Leave" + ((pull != null && pull.Hitched()) ? ", pulling the cart" : (outside ? ", heading off" : ", walking out")));
			}
		}
	}
}
