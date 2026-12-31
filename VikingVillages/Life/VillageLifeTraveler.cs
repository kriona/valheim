using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A traveling viking's life in the village it visits (see Traveler) - gathering at the fire, talking, petting the
	/// village's animals, resting and eating its own food, but no chores - sitting by the fire all night, then in the
	/// morning trading some of its food for the village's and setting off
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long after a traveler that left while out of every player's reach is loaded it's taken away, so the
		/// village's chests have loaded for its trade, in seconds
		/// </summary>
		private const float TravelerGoneDelay = 5f;

		/// <summary>
		/// How often a traveler eats what it carries when it needs to, in seconds
		/// </summary>
		private const float TravelerEatInterval = 10f;

		/// <summary>
		/// How far past the village's edge a leaving traveler walks before it heads off out of sight, in meters
		/// </summary>
		private const float TravelerLeaveReach = 6f;

		/// <summary>
		/// How likely a traveler is to talk and to sit by the fire when it picks what to do by day - far more than the
		/// village's vikings talk, since it has no work to do, so its own animal, always there to pet, doesn't take up
		/// its day - and how long it sits by the fire, in seconds
		/// </summary>
		private const float TravelerTalkWeight = 100f;
		private const float TravelerFireWeight = 60f;
		private const float TravelerFireTimeMin = 60f;
		private const float TravelerFireTimeMax = 150f;

		/// <summary>
		/// Whether the traveler has checked whether it left while out of every player's reach since it loaded, when it's
		/// taken away for that, and whether it has noted its visit on the village
		/// </summary>
		private bool travelerChecked;
		private float travelerGoneAt = -1f;
		private bool travelerNoted;

		/// <summary>
		/// Whether the traveler has left and is taken away at its next update, so nothing else in the update it left in
		/// reaches it once it's gone
		/// </summary>
		private bool travelerOut;

		/// <summary>
		/// How near its animal a traveler gets on it, how near an enemy has to come for a riding traveler to get off and
		/// fight, and how far past the animal's side it gets off, in meters
		/// </summary>
		private const float MountReach = 4f;
		internal const float DismountThreat = 15f;
		private const float DismountSide = 1.5f;
		private const float DismountGap = 0.5f;

		/// <summary>
		/// The animal the traveler rides, and the saddle it sits in, while it does - and whether it's a valkyrie, who flies
		/// (see ValkyrieLink), and has flown with it on since it got on
		/// </summary>
		private Character ridden;
		private Sadle riddenSaddle;
		private bool riddenFlies;
		private bool riddenFlew;

		/// <summary>
		/// Runs a traveler's ride on its saddled animal before its AI, on its owner - getting on it as the traveler
		/// arrives outside the village, then sitting in the saddle while the animal carries it (see TravelerPet), getting
		/// off once the animal is in the village as it arrives, or a valkyrie has landed with it at the village's edge, or
		/// to fight when an enemy comes within DismountThreat - once she's landed, for a valkyrie. As it leaves, it's taken
		/// away once no player is within VillageDeparted.GoneReach, or TravelerPets.FlownGoneReach flying
		/// </summary>
		/// <remarks>
		/// While it rides, its AI and life are left out, so it neither moves nor looks for enemies itself
		/// </remarks>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it rides, so the rest of the update is skipped</returns>
		private bool UpdateRiding(float dt)
		{
			ZDO zdo = nview.GetZDO();
			// Loaded again after riding, it's no longer in the saddle
			if (ridden == null && zdo.GetBool(TravelerPets.RidingKey))
			{
				zdo.Set(TravelerPets.RidingKey, false);
			}
			if (ridden == null && zdo.GetBool(TravelerPets.RideInKey))
			{
				zdo.Set(TravelerPets.RideInKey, false);
				Character mount = TravelerPets.PetOf(zdo);
				if (mount != null && !village.Contains(transform.position) && Vector3.Distance(mount.transform.position, transform.position) <= MountReach)
				{
					Mount(mount);
				}
			}
			if (ridden == null)
			{
				return(false);
			}
			if (ridden.IsDead() || attachPoint == null || riddenSaddle == null)
			{
				Dismount();
				return(false);
			}
			bool leaving = zdo.GetBool(TravelerPets.LeavingKey);
			if (leaving && Player.GetClosestPlayer(transform.position, (riddenFlies ? TravelerPets.FlownGoneReach : VillageDeparted.GoneReach)) == null)
			{
				Plugin.Log.LogInfo(LogName() + (riddenFlies ? " flew off from " : " rode off from ") + VillageNames.Get(village) + " for " + zdo.GetString(Traveler.ToKey));
				nview.Destroy();
				return(true);
			}
			bool aloft = (riddenFlies && ValkyrieLink.IsFlying(ridden));
			riddenFlew = (riddenFlew || aloft);
			bool arrived = (!leaving && (riddenFlies ? (riddenFlew && !aloft) : village.Contains(ridden.transform.position)));
			if (arrived || (!aloft && Village.FindEnemyNear(transform.position, DismountThreat) != null))
			{
				Dismount();
				return(false);
			}
			mover = (aloft ? "flying on its " : "riding its ") + Utils.GetPrefabName(ridden.gameObject);
			ai.StopMoving();
			return(true);
		}

		/// <summary>
		/// Gets the traveler on its saddled animal, sitting in the saddle in the player's riding pose for it
		/// </summary>
		/// <param name="mount">The animal</param>
		/// <returns>False when it has no saddle to sit in</returns>
		private bool Mount(Character mount)
		{
			Sadle saddle = ((mount != null) ? mount.GetComponentInChildren<Sadle>() : null);
			if (saddle == null || saddle.m_attachPoint == null || !saddle.gameObject.activeInHierarchy)
			{
				return(false);
			}
			Interrupt("getting on its " + Utils.GetPrefabName(mount.gameObject));
			Attach(saddle.m_attachPoint, mount.gameObject);
			VikingPoses.SetRidePose(humanoid, saddle.m_attachAnimation, true);
			ridden = mount;
			riddenSaddle = saddle;
			riddenFlies = ValkyrieLink.IsValkyrie(mount);
			riddenFlew = false;
			nview.GetZDO().Set(TravelerPets.RidingKey, true);
			return(true);
		}

		/// <summary>
		/// Gets the traveler off its animal, standing beside it - DismountSide from its middle, or DismountGap past its
		/// side for one wider than that
		/// </summary>
		private void Dismount()
		{
			if (riddenSaddle != null)
			{
				VikingPoses.SetRidePose(humanoid, riddenSaddle.m_attachAnimation, false);
			}
			Vector3 beside = ((ridden != null) ? ridden.transform.position + ridden.transform.right * Mathf.Max(DismountSide, ridden.GetRadius() + DismountGap) : transform.position);
			if (attachPoint != null)
			{
				DetachTo(beside + Vector3.up * 0.5f);
			}
			ridden = null;
			riddenSaddle = null;
			riddenFlies = false;
			riddenFlew = false;
			if (nview != null && nview.IsValid())
			{
				nview.GetZDO().Set(TravelerPets.RidingKey, false);
			}
		}

		/// <summary>
		/// When the traveler next notes it's loaded and next eats, in Time.time seconds
		/// </summary>
		private float nextTravelerSeen;
		private float nextTravelerEat;

		/// <summary>
		/// Checks whether the viking is a traveler
		/// </summary>
		/// <returns>True when it is</returns>
		public bool IsTraveler()
		{
			return(nview != null && nview.IsValid() && Traveler.Is(nview.GetZDO()));
		}

		/// <summary>
		/// Runs a traveler's own part of its life each update - taking it away once it has left (see LeaveJob), or with its
		/// trade done at once when it left while out of every player's reach, noting it's loaded, noting its visit on the
		/// village once it has a name, eating what it carries when it needs to, and taking up its animal's fight
		/// </summary>
		/// <returns>True when it's been taken away</returns>
		private bool UpdateTraveler()
		{
			if (travelerOut)
			{
				Plugin.Log.LogInfo(LogName() + " left " + VillageNames.Get(village) + " for " + nview.GetZDO().GetString(Traveler.ToKey));
				nview.Destroy();
				return(true);
			}
			ZDO zdo = nview.GetZDO();
			long now = NetTime.Now();
			if (!travelerChecked)
			{
				travelerChecked = true;
				if (Traveler.LeftWhileAway(now, zdo.GetLong(Traveler.LeaveAtKey, 0L), zdo.GetLong(Traveler.SeenKey, 0L), NetTime.Ticks(Traveler.UnseenGap)))
				{
					travelerGoneAt = Time.time + TravelerGoneDelay;
				}
			}
			if (travelerGoneAt >= 0f)
			{
				if (Time.time < travelerGoneAt)
				{
					ai.StopMoving();
					return(true);
				}
				if (!zdo.GetBool(Traveler.TradedKey))
				{
					TradeAt(FindTradeChest());
				}
				// A merchant's guard takes its cart along
				Merchant.TakeCart(zdo);
				Plugin.Log.LogInfo(LogName() + " left " + VillageNames.Get(village) + " while no player was near");
				nview.Destroy();
				return(true);
			}
			if (Time.time >= nextTravelerSeen)
			{
				nextTravelerSeen = Time.time + Traveler.SeenInterval;
				zdo.Set(Traveler.SeenKey, now);
			}
			if (InMerchantParty())
			{
				UpdateMerchantParty();
			}
			else if (!travelerNoted && VikingNames.Get(humanoid).Length > 0)
			{
				travelerNoted = true;
				Traveler.NoteVisit(village, zdo);
			}
			if (Time.time >= nextTravelerEat)
			{
				nextTravelerEat = Time.time + TravelerEatInterval;
				EatCarried("Eaten by travelers");
			}
			TakeUpPetFight(zdo);
			return(false);
		}

		/// <summary>
		/// Has a traveler with nothing to fight take up the enemy its animal fights, however far off from it - a monster
		/// or the like, since one angry at a player is so already (see TravelerPet) - unless it's one the traveler lets
		/// go of (see LetGoReasonFor), like one past its leash or at night outside the walls of a city it's inside
		/// </summary>
		/// <param name="zdo">The traveler's ZDO</param>
		private void TakeUpPetFight(ZDO zdo)
		{
			if (ai.m_targetCreature != null)
			{
				return;
			}
			TravelerPet pet = TravelerPet.Of(TravelerPets.PetOf(zdo));
			Character enemy = ((pet != null) ? pet.Target() : null);
			if (enemy != null && !enemy.IsPlayer() && BaseAI.IsEnemy(humanoid, enemy) && !LetsGoOfTarget(enemy))
			{
				ai.m_targetCreature = enemy;
				ai.SetAlerted(true);
			}
		}

		/// <summary>
		/// Checks whether it's a traveler who came to a village through its portal for the day (see PortalTravelerEvent),
		/// and it's time for it to go home, whatever the time of day
		/// </summary>
		/// <returns>True when it is</returns>
		private bool PortalGuestLeaves()
		{
			if (!IsTraveler() || village == null || village.IsCity())
			{
				return(false);
			}
			ZDO zdo = nview.GetZDO();
			return(Traveler.ByPortal(zdo) && NetTime.Now() >= zdo.GetLong(Traveler.LeaveAtKey, 0L));
		}

		/// <summary>
		/// Picks what a traveler does next - keeping guard through a raid, or in a city taking a place at its walls, gates
		/// or houses (see CityRaidPost), gathering at the fire from dusk and sitting by
		/// it all night, unless it goes home through the village's portal in the evening (see PortalGuestLeaves), and by
		/// day talking - with a viking strolling or standing about, or, half the time when there's
		/// one, going up to one sitting by the fire and talking with it there - sitting by the fire a while, petting the
		/// village's animals, resting by the fire until it's rested, strolling or standing about, talking and sitting by
		/// the fire most likely (see TravelerTalkWeight) - until its time to leave in the morning, when it trades some of
		/// its food at a village chest and sets off
		/// </summary>
		/// <returns>The job</returns>
		private Job ChooseTravelerJob()
		{
			// A merchant's party has a day of its own
			if (InMerchantParty())
			{
				return(ChooseMerchantJob());
			}
			if (RaidReady())
			{
				// A city's guest takes a place at its walls, gates or houses, as the city's own do
				Job post = (CityGuest() ? CityRaidPost() : null);
				return(post ?? new GuardJob(this));
			}
			// A city's guest keeps the city's evening - the tavern from 20:00, and a tavern bed at 22:00 (see
			// CitySchedule.GuestAt), with the plaza from 21:00 on the Harvest Festival's evening and from 17:00 for a
			// wedding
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
			if (!guest.HasValue && (IsNight() || IsDusk()) && !PortalGuestLeaves())
			{
				return(new GatherJob(this, false));
			}
			ZDO zdo = nview.GetZDO();
			long now = NetTime.Now();
			long leaveAt = zdo.GetLong(Traveler.LeaveAtKey, 0L);
			if (now >= leaveAt)
			{
				long giveUp = leaveAt + NetTime.Ticks(Traveler.TradeTimeoutHours / 24f * EnvMan.instance.m_dayLengthSec);
				if (!zdo.GetBool(Traveler.TradedKey) && now < giveUp)
				{
					return(new TradeJob(this));
				}
				return(new LeaveJob(this));
			}
			bool raining = VikingWeather.KeepsIndoors(transform.position);
			VillageLife partner = FindPartner();
			VillageLife sittingPartner = (raining ? null : FindSeatedPartner());
			bool seatedTalk = (sittingPartner != null && (partner == null || Random.value < 0.5f));
			if (seatedTalk)
			{
				partner = sittingPartner;
			}
			Character animal = ((raining || OtherDoing(PettingKey)) ? null : FindPetAnimal());
			bool dry = !VikingWeather.RainsOn(transform.position);
			bool hasFire = village.GatherFires().Count > 0;
			bool refresh = (dry && !RestDone() && Time.time >= restAgainAt && hasFire);
			float talk = ((partner != null) ? TravelerTalkWeight : 0f);
			float fireside = ((dry && hasFire && Time.time >= restAgainAt) ? TravelerFireWeight : 0f);
			float pet = ((animal != null) ? PetWeight : 0f);
			float rest = (refresh ? RefreshWeight : 0f);
			float stroll = (raining ? 0f : StrollWeight);
			float roll = Random.value * (talk + fireside + pet + rest + stroll + IdleWeight);
			if (roll < talk)
			{
				TalkSession session = new TalkSession(this, partner, Random.Range(TalkTimeMin, TalkTimeMax), seatedTalk);
				if (seatedTalk)
				{
					partner.seatedTalk = session;
				}
				else
				{
					partner.JoinTalk(session);
				}
				return(new TalkJob(this, session));
			}
			roll -= talk;
			if (roll < fireside)
			{
				return(new GatherJob(this, false, false, Random.Range(TravelerFireTimeMin, TravelerFireTimeMax)));
			}
			roll -= fireside;
			if (roll < pet)
			{
				return(new PetJob(this, animal));
			}
			roll -= pet;
			if (roll < rest)
			{
				return(new GatherJob(this, true));
			}
			roll -= rest;
			if (roll < stroll || village.InHouse(transform.position, 0f))
			{
				return(new StrollJob(this));
			}
			return(new IdleJob(this, Random.Range(IdleTimeMin, IdleTimeMax), raining));
		}

		/// <summary>
		/// Finds the chest a traveler trades its food at - the nearest of the village's chests it may use with food in it,
		/// or else the nearest with room for its own
		/// </summary>
		/// <returns>The chest, or null when there's none</returns>
		private Container FindTradeChest()
		{
			List<Container> chests = UsableChests();
			List<Container> stocked = chests.FindAll((Container chest) => chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => VikingFood.IsFood(item)));
			if (stocked.Count > 0)
			{
				return(Nearest(stocked));
			}
			return(Nearest(chests.FindAll((Container chest) => chest.GetInventory().GetEmptySlots() > 0)));
		}

		/// <summary>
		/// Trades some of a traveler's food at a chest it has reached - taking TradeMin-TradeMax of the food the chest holds
		/// most of, and leaving TradeMin-TradeMax of its own, foods other than those it took first - and notes that it has,
		/// so it sets off. With no chest it only notes it
		/// </summary>
		/// <param name="chest">The chest, or null</param>
		private void TradeAt(Container chest)
		{
			nview.GetZDO().Set(Traveler.TradedKey, true);
			if (chest == null || !OpenChest(chest))
			{
				return;
			}
			Inventory store = chest.GetInventory();
			Inventory own = humanoid.GetInventory();
			List<string> took = TakeFood(store, own, Random.Range(Traveler.TradeMin, Traveler.TradeMax + 1), village);
			int left = Random.Range(Traveler.TradeMin, Traveler.TradeMax + 1);
			List<ItemDrop.ItemData> foods = own.GetAllItems().FindAll((ItemDrop.ItemData item) => VikingFood.IsFood(item) && !IsCarriedFor(item, CarryLoot) && !IsCarriedFor(item, CarryWood) && !IsCarriedFor(item, CarryCraft));
			foods.Sort((ItemDrop.ItemData a, ItemDrop.ItemData b) => took.Contains(a.m_dropPrefab.name).CompareTo(took.Contains(b.m_dropPrefab.name)));
			int given = 0;
			foreach (ItemDrop.ItemData food in foods)
			{
				if (given >= left)
				{
					break;
				}
				ItemDrop.ItemData put = food.Clone();
				put.m_stack = Mathf.Min(food.m_stack, left - given);
				put.m_equipped = false;
				if (!store.AddItem(put))
				{
					continue;
				}
				own.RemoveItem(food, put.m_stack);
				given += put.m_stack;
				TestLog.Count("Left by travelers", TestLog.ItemName(put), put.m_stack);
				FoodLedger.In(village, "left by travelers", put, put.m_stack);
			}
			chest.m_closeEffects.Create(chest.transform.position, chest.transform.rotation);
			Plugin.Log.LogInfo(LogName() + " traded food at " + VillageNames.Get(village) + ", taking " + string.Join(", ", took) + " and leaving " + given);
			SayAsTraveler(TravelerSpeech.Pick((IsDvergr() ? AshlandsDvergrSpeech.For(DvergrTravelerSpeech.TradeLines, DvergrHome()) : TravelerSpeech.Trades(nview.GetZDO().GetInt(Traveler.OriginKey, -1))), TravelerValues("")));
		}

		/// <summary>
		/// Takes food out of a chest into the traveler's own inventory - the food the chest holds most of first
		/// </summary>
		/// <param name="store">The chest's inventory</param>
		/// <param name="own">The traveler's inventory</param>
		/// <param name="wanted">How many to take</param>
		/// <param name="village">The village the chest is in, for the test log's food ledger (see FoodLedger)</param>
		/// <returns>The prefab names of the foods taken</returns>
		internal static List<string> TakeFood(Inventory store, Inventory own, int wanted, Village village)
		{
			Dictionary<string, int> counts = new Dictionary<string, int>();
			Dictionary<string, ItemDrop.ItemData> samples = new Dictionary<string, ItemDrop.ItemData>();
			foreach (ItemDrop.ItemData item in store.GetAllItems())
			{
				if (!VikingFood.IsFood(item))
				{
					continue;
				}
				string name = item.m_dropPrefab.name;
				counts[name] = (counts.TryGetValue(name, out int count) ? count : 0) + item.m_stack;
				samples[name] = item;
			}
			List<string> kinds = new List<string>(counts.Keys);
			kinds.Sort((string a, string b) => counts[b].CompareTo(counts[a]));
			List<string> took = new List<string>();
			foreach (string kind in kinds)
			{
				int amount = Traveler.TakeCount(wanted, counts[kind]);
				if (amount <= 0)
				{
					break;
				}
				ItemDrop.ItemData sample = samples[kind];
				if (own.AddItem(kind, amount, sample.m_quality, sample.m_variant, 0L, "", false) == null)
				{
					continue;
				}
				store.RemoveItem(sample.m_shared.m_name, amount);
				wanted -= amount;
				took.Add(kind);
				TestLog.Count("Taken by travelers", TestLog.ItemName(sample), amount);
				FoodLedger.Out(village, "taken by travelers", sample, amount);
			}
			return(took);
		}

		/// <summary>
		/// Gathers what a traveler's lines are filled in with (see TravelerSpeech)
		/// </summary>
		/// <param name="player">The name of the player it speaks to, or ""</param>
		/// <returns>The values, by token</returns>
		private Dictionary<string, string> TravelerValues(string player)
		{
			ZDO zdo = nview.GetZDO();
			return(TravelerSpeech.Values(player, VillageNames.Get(village), zdo.GetString(Traveler.FromKey), zdo.GetString(Traveler.ToKey), AnyOf(Traveler.Folk(zdo, Traveler.FromFolkKey)), AnyOf(Traveler.Folk(zdo, Traveler.ToFolkKey)), Traveler.HomeName(zdo.GetInt(Traveler.OriginKey, -1)), VikingNames.Get(humanoid)));
		}

		/// <summary>
		/// Picks the lines the traveler says - a village's traveler's, or a city's guest's, by the way it came and
		/// its biome (see TravelerSpeech.Lines), or a Dvergr's by the land they're from (see DvergrTravelerSpeech.Lines)
		/// </summary>
		/// <returns>The lines</returns>
		private TravelerSpeech.LineSet TravelerLines()
		{
			bool city = (village != null && village.IsCity());
			ZDO zdo = nview.GetZDO();
			return(IsDvergr() ? DvergrTravelerSpeech.Lines(city, DvergrHome()) : TravelerSpeech.Lines(city, Traveler.ByPortal(zdo), zdo.GetInt(Traveler.OriginKey, -1)));
		}

		/// <summary>
		/// Picks one of a list of names at random
		/// </summary>
		/// <param name="names">The names</param>
		/// <returns>One of them, or "" when there are none</returns>
		private static string AnyOf(List<string> names)
		{
			return((names.Count > 0) ? names[Random.Range(0, names.Count)] : "");
		}

		/// <summary>
		/// Picks a traveler's greeting for a player (see TravelerSpeech.Greeting)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="known">Whether it knows them</param>
		/// <returns>The line</returns>
		private string TravelerGreeting(Player player, bool known)
		{
			if (InMerchantParty())
			{
				return(MerchantGreeting(player, known));
			}
			return(TravelerSpeech.Greeting(TravelerLines(), IsNight(), known, VikingNames.Get(humanoid), TravelerValues(player.GetPlayerName())));
		}

		/// <summary>
		/// Picks what a traveler says when a player it knows talks to it - about where it came from and goes, the vikings
		/// it knows there, its own biome and the sea, and now and then about a city's Harvest Festival on its day (see
		/// FestivalGuestAnswer)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line</returns>
		private string TravelerAnswer(Player player)
		{
			string festival = FestivalGuestAnswer(player);
			if (festival != null)
			{
				return(festival);
			}
			if (InMerchantParty())
			{
				return(MerchantAnswer(player));
			}
			TravelerSpeech.LineSet lines = TravelerLines();
			return(TravelerSpeech.Pick(IsNight() ? lines.NightAnswers : lines.DayAnswers, TravelerValues(player.GetPlayerName())) ?? VikingSpeech.Answer(player, IsNight(), ""));
		}

		/// <summary>
		/// Picks what one of the village's vikings says to a player about the traveler visiting, or that visited lately,
		/// now and then (see TravelerSpeech.VillageAnswerChance) - or about a merchant or Dvergr envoy first (see
		/// MerchantVisitAnswer and EnvoyVisitAnswer)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null for anything else</returns>
		private string VisitAnswer(Player player)
		{
			string merchant = MerchantVisitAnswer(player) ?? EnvoyVisitAnswer(player);
			if (merchant != null)
			{
				return(merchant);
			}
			Traveler.Visit visit =((Random.value < TravelerSpeech.VillageAnswerChance) ? Traveler.VisitOf(village) : null);
			if (visit == null)
			{
				return(null);
			}
			Dictionary<string, string> values = TravelerSpeech.Values(player.GetPlayerName(), VillageNames.Get(village), visit.From, visit.To, "", "", visit.Home, visit.Name);
			TravelerSpeech.LineSet lines = TravelerSpeech.Lines(village.IsCity(), visit.ByPortal, visit.Origin, visit.Dvergr);
			return(TravelerSpeech.Pick(visit.Here ? lines.VisitingAnswers : lines.VisitedAnswers, values));
		}

		/// <summary>
		/// Picks a talk with or about a traveler - one a traveler starts about its travels, one a viking of the village
		/// starts with a traveler, or now and then one two of the village's vikings have about a city's Harvest Festival
		/// (see FestivalTalk), a Dvergr envoy (see EnvoyVillageTalk) or the traveler visiting, or that visited lately (see TravelerSpeech.VillageTalkChance)
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		private static string[] TravelerTalk(VillageLife leader, VillageLife partner)
		{
			// A city's Jarl welcomes a traveler or merchant new to the city first
			string[] welcome = WelcomeTalk(leader, partner);
			if (welcome != null)
			{
				return(welcome);
			}
			// A talk with a merchant's party, or about one, is its own (see MerchantTalk)
			if (leader.InMerchantParty() || partner.InMerchantParty())
			{
				return(MerchantTalk(leader, partner));
			}
			string[] merchantTalk = MerchantTalk(leader, partner);
			if (merchantTalk != null)
			{
				return(merchantTalk);
			}
			if (leader.IsTraveler())
			{
				return(TravelerSpeech.PickTalk(leader.TravelerLines().TravelerTalks, leader.TravelerValues("")));
			}
			if (partner.IsTraveler())
			{
				return(TravelerSpeech.PickTalk(partner.TravelerLines().VillagerTalks, partner.TravelerValues("")));
			}
			string[] festivalTalk = FestivalTalk(leader);
			if (festivalTalk != null)
			{
				return(festivalTalk);
			}
			string[] envoyTalk = EnvoyVillageTalk(leader);
			if (envoyTalk != null)
			{
				return(envoyTalk);
			}
			Traveler.Visit visit = ((Random.value < TravelerSpeech.VillageTalkChance) ? Traveler.VisitOf(leader.village) : null);
			if (visit == null)
			{
				return(null);
			}
			Dictionary<string, string> values = TravelerSpeech.Values("", VillageNames.Get(leader.village), visit.From, visit.To, "", "", visit.Home, visit.Name);
			TravelerSpeech.LineSet lines = TravelerSpeech.Lines(leader.village.IsCity(), visit.ByPortal, visit.Origin, visit.Dvergr);
			return(TravelerSpeech.PickTalk(visit.Here ? lines.VisitingTalks : lines.VisitedTalks, values));
		}

		/// <summary>
		/// Checks whether a talk is the first between one of the village's vikings and a traveler or one of a merchant's
		/// party, whichever of them started it, noting the visitor as greeted by the village's viking - the talk then
		/// starts with a handshake (see TalkSession.ShakeFirst)
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>True when it's their first</returns>
		private static bool FirstMeeting(VillageLife leader, VillageLife partner)
		{
			VillageLife host = (leader.IsTraveler() ? partner : leader);
			VillageLife visitor = ((host == leader) ? partner : leader);
			if (host.IsTraveler() || !visitor.IsTraveler() || visitor.nview == null || !visitor.nview.IsValid())
			{
				return(false);
			}
			return(host.greetedVisitors.Add(visitor.nview.GetZDO().m_uid));
		}

		/// <summary>
		/// Trading some of a traveler's food at a village chest as it leaves (see TradeAt) - walking to the chest, opening
		/// it and trading there
		/// </summary>
		private class TradeJob : Job
		{
			private Container chest;
			private float tradeAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public TradeJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Walks to the chest and trades there - finding another when it can't be used or got to, and trading nothing
			/// when there's none
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has traded</returns>
			public override bool Tick(float dt)
			{
				if (chest == null || !life.Usable(chest))
				{
					chest = life.FindTradeChest();
					tradeAt = -1f;
					if (chest == null)
					{
						life.TradeAt(null);
						return(true);
					}
				}
				if (tradeAt >= 0f)
				{
					if (Time.time < tradeAt)
					{
						return(false);
					}
					life.TradeAt(chest);
					return(true);
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						chest = null;
					}
					return(false);
				}
				life.Face(chest.transform.position);
				VikingPoses.Interact(life.humanoid);
				chest.m_openEffects.Create(chest.transform.position, chest.transform.rotation);
				tradeAt = Time.time + ReachTime;
				return(false);
			}
		}

		/// <summary>
		/// A traveler setting off - saying goodbye, walking out past the village's edge and heading off out of every
		/// player's sight, the way the game's night monsters leave at dawn, until no player is within
		/// VillageDeparted.GoneReach and it's gone. One with an animal it rides walks to it and gets on first, riding or
		/// flying off on it (see UpdateRiding), and walks when it can't get to it. One with a valkyrie calls her down by
		/// name from where she roosts and waits for her to land near it (see TravelerPet.Answer) - up to CallWait seconds.
		/// One that came through a portal walks back to it and is gone through it
		/// </summary>
		private class LeaveJob : Job
		{
			/// <summary>
			/// How near the spot in front of its portal a traveler going home through it walks before it's gone, in meters
			/// </summary>
			private const float PortalReach = 1f;

			private Vector3 spot;
			private bool hasSpot;
			private bool outside;
			private bool walking;

			/// <summary>
			/// When it began, whether it has called its valkyrie down yet, how long after beginning it does, so its goodbye
			/// is seen first, and how long it waits for her before walking off without her, in seconds
			/// </summary>
			private float begunAt;
			private bool called;
			private const float CallDelay = 3f;
			private const float CallWait = 60f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public LeaveJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Says goodbye and picks the spot outside the village it walks to
			/// </summary>
			public override void Begin()
			{
				// Its animal goes with it
				life.nview.GetZDO().Set(TravelerPets.LeavingKey, true);
				hasSpot = life.village.ArrivalSpot(out spot);
				begunAt = Time.time;
				life.SayAsTraveler(TravelerSpeech.Pick(life.TravelerLines().FarewellLines, life.TravelerValues("")));
				Plugin.Log.LogInfo(life.LogName() + " is setting off from " + VillageNames.Get(life.village));
			}

			/// <summary>
			/// Walks to its animal and gets on, or else walks out of the village and away from the players, and is taken
			/// away once none is near (see UpdateTraveler)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>False - it goes on until the viking is gone</returns>
			public override bool Tick(float dt)
			{
				if (Player.GetClosestPlayer(life.transform.position, VillageDeparted.GoneReach) == null)
				{
					life.travelerOut = true;
					life.ai.StopMoving();
					return(false);
				}
				// One that came through a portal goes home through it
				ZDO zdo = life.nview.GetZDO();
				if (Traveler.ByPortal(zdo))
				{
					Vector3 portal = zdo.GetVec3(Traveler.PortalKey, Vector3.zero);
					life.mover = "going home through the portal";
					life.Go(dt, portal, PortalReach, false);
					if (Utils.DistanceXZ(life.transform.position, portal) <= PortalReach || life.moveFailed)
					{
						life.moveFailed = false;
						life.travelerOut = true;
						life.ai.StopMoving();
					}
					return(false);
				}
				Character mount = (walking ? null : TravelerPets.PetOf(life.nview.GetZDO()));
				TravelerPet pet = TravelerPet.Of(mount);
				if (mount != null && pet != null && !mount.IsDead() && TravelerPets.IsRidden(mount))
				{
					// A valkyrie is called down by name from her roof, and waited for until she's landed near
					if (ValkyrieLink.IsValkyrie(mount))
					{
						if (!called && Time.time - begunAt >= CallDelay)
						{
							called = true;
							life.nview.GetZDO().Set(TravelerPet.CalledKey, true);
							string name = ValkyrieLink.Name(mount);
							VillageDvergrSpeech.SayLine(life.humanoid, ValkyrieSightSpeech.Call(((name.Length > 0) ? name : ValkyrieSightSpeech.DisplayName), Random.value), VikingSpeech.CallTime, VikingSpeech.CallCull, true);
						}
						if (Time.time - begunAt > CallWait)
						{
							walking = true;
							return(false);
						}
						if (!pet.Answered(life.humanoid))
						{
							life.mover = "waiting for its " + Utils.GetPrefabName(mount.gameObject) + " to come down";
							life.Face(mount.transform.position);
							return(false);
						}
					}
					if (Vector3.Distance(mount.transform.position, life.transform.position) > MountReach - 1f)
					{
						life.Go(dt, mount.transform.position, MountReach - 1f, false);
						if (life.moveFailed)
						{
							life.moveFailed = false;
							walking = true;
						}
						return(false);
					}
					if (!life.Mount(mount))
					{
						walking = true;
					}
					return(false);
				}
				if (!outside && hasSpot)
				{
					life.Go(dt, spot, 1f, false);
					if (life.moveFailed || life.village.DistanceOutside(life.transform.position) > TravelerLeaveReach || Utils.DistanceXZ(life.transform.position, spot) < 1.5f)
					{
						life.moveFailed = false;
						outside = true;
					}
					return(false);
				}
				life.mover = "leaving the village it visited";
				life.ai.MoveAwayAndDespawn(dt, false);
				return(false);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Whether it's still walking out of the village</returns>
			public override string Describe()
			{
				return("Leave" + (outside ? ", heading off" : ", walking out"));
			}
		}
	}
}
