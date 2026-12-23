using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The visit of a traveler who's one of the game's Dvergr (see Traveler.IsDvergr), which lives an envoy's life with a
	/// traveler's day in place of the envoy's - riding in on its asksvin or valkyrie and getting off once it's in the
	/// village, talking with the village's vikings, sitting by the fire a while and petting the village's animals by
	/// day, sitting by the fire all night - on a seat by it when one's free, posed sitting by bending its bones (see
	/// DvergrSitPose), and standing at its spot by it otherwise - or in a city, in a tavern's chair from the evening on,
	/// then in the morning trading some food at a village chest, saying goodbye and riding, flying or walking off
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// How likely it is to talk and to sit by the fire when it picks what to do by day in a village, as a viking
		/// traveler is (see VillageLife.ChooseTravelerJob), and how long it sits by the fire then, in seconds
		/// </summary>
		private const float TravelerTalkWeight = 100f;
		private const float TravelerFireWeight = 60f;
		private const float TravelerFireTimeMin = 60f;
		private const float TravelerFireTimeMax = 150f;

		/// <summary>
		/// How long after it loads it looks at whether it left while no player was near, in seconds, so the village's
		/// chests have loaded for its trade
		/// </summary>
		private const float TravelerAwayDelay = 5f;

		/// <summary>
		/// How far past the fire's ring a seat by it may be, and how much past the ring its seat may stand, in meters
		/// </summary>
		private const float FireSeatSearch = 3f;
		private const float FireSeatSlack = 0.5f;

		/// <summary>
		/// How often it renews its claim on the seat it sits on all night, in seconds - inside the time a claim lasts (see
		/// VillageLife.ClaimFor)
		/// </summary>
		private const float SeatClaimRenew = 30f;

		/// <summary>
		/// How near a chest it trades at it walks, in meters, and how long it reaches into it, in seconds
		/// </summary>
		private const float ChestReach = 1.5f;
		private const float ChestReachTime = 0.8f;

		/// <summary>
		/// How near its animal it gets on it, in meters, how long after saying goodbye it calls its valkyrie down, so its
		/// goodbye is seen first, and how long it waits for her before walking off without her, in seconds
		/// </summary>
		private const float MountReach = 4f;
		private const float CallDelay = 3f;
		private const float CallWait = 60f;

		/// <summary>
		/// Until when it sits by the fire, in Time.time seconds, or -1 to sit there all night - the seat by it it claimed
		/// and its object, when it next looks for one while it has none, and when it next renews its claim
		/// </summary>
		private float fireUntil = -1f;
		private Chair fireSeat;
		private ZNetView fireSeatView;
		private float nextFireSeatLook;
		private float nextSeatClaim;

		/// <summary>
		/// When it next looks for a tavern chair to spend the night in while it has none, in Time.time seconds, and the
		/// spot on a tavern's floor it stands on meanwhile, once it has found one
		/// </summary>
		private float nextTavernLook;
		private Vector3 tavernFloor;
		private bool hasTavernFloor;

		/// <summary>
		/// The chest it trades its food at, when it reaches into it, or -1 before it does, and the chests it couldn't get
		/// to
		/// </summary>
		private Container tradeChest;
		private float tradeAt = -1f;
		private readonly HashSet<ZDOID> avoidedChests = new HashSet<ZDOID>();

		/// <summary>
		/// The animal it rides while it does, whether it's a valkyrie, who flies, and whether she has flown with it on
		/// since it got on
		/// </summary>
		private Character ridden;
		private bool riddenFlies;
		private bool riddenFlew;

		/// <summary>
		/// Whether vv_dvergrride holds it in a saddle, its day waiting until it's let go, and the animal it holds it on
		/// </summary>
		private bool held;
		private Character heldMount;

		/// <summary>
		/// As it leaves - when it said goodbye, whether it has called its valkyrie down, since when it has walked to its
		/// animal, or -1 while it hasn't, whether it walks off without it, and whether it has begun walking out
		/// </summary>
		private float leaveBegunAt;
		private bool valkyrieCalled;
		private float mountWalkSince = -1f;
		private bool walkingOff;
		private bool walkOutBegun;

		/// <summary>
		/// Checks whether it's a traveler rather than one of an envoy
		/// </summary>
		/// <returns>True when it is</returns>
		public bool IsTraveler()
		{
			return(Traveler.Is(Zdo()));
		}

		/// <summary>
		/// Gathers what its lines as a traveler are filled in with (see TravelerSpeech.Values)
		/// </summary>
		/// <param name="player">The name of the player it speaks to, or ""</param>
		/// <returns>The values, by token</returns>
		internal Dictionary<string, string> TravelerValues(string player)
		{
			ZDO zdo = Zdo();
			if (zdo == null)
			{
				return(TravelerSpeech.Values(player, "", "", "", "", "", "", ""));
			}
			Host();
			string villageName = ((village != null) ? VillageNames.Get(village) : "");
			return(TravelerSpeech.Values(player, villageName, zdo.GetString(Traveler.FromKey), zdo.GetString(Traveler.ToKey), AnyName(Traveler.Folk(zdo, Traveler.FromFolkKey)), AnyName(Traveler.Folk(zdo, Traveler.ToFolkKey)), Traveler.HomeName(zdo.GetInt(Traveler.OriginKey, -1)), DvergrNames.Get(zdo)));
		}

		/// <summary>
		/// Picks one of some names at random
		/// </summary>
		/// <param name="names">The names</param>
		/// <returns>One of them, or "" when there are none</returns>
		private static string AnyName(List<string> names)
		{
			return((names.Count > 0) ? names[Random.Range(0, names.Count)] : "");
		}

		/// <summary>
		/// Picks its lines as a traveler, in a village or a city (see DvergrTravelerSpeech)
		/// </summary>
		/// <returns>The lines</returns>
		internal TravelerSpeech.LineSet TravelerLines()
		{
			Host();
			return(DvergrTravelerSpeech.Lines(village != null && village.IsCity()));
		}

		/// <summary>
		/// Checks whether it's a traveler to a city still to be welcomed by its Jarl - come to the city, not welcomed yet
		/// and run by this client, and of a wandering trader's party only the trader
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>True when it is</returns>
		public bool AwaitsWelcome(Village city)
		{
			ZDO zdo = Zdo();
			return(zdo != null && city != null && city.IsCity() && IsTraveler() && (!InMerchantParty() || IsPartyTrader()) && Visits(city) && !Gone() && nview.IsOwner() && zdo.GetBool(Envoy.ArrivedKey) && !zdo.GetBool(Traveler.GreetedKey));
		}

		/// <summary>
		/// Starts a talk one of the village's vikings has with it as a traveler - its city's Jarl welcoming it when it's
		/// still to be welcomed (see AwaitsWelcome), noting it welcomed, and otherwise one of the village's talks with a
		/// Dvergr traveler
		/// </summary>
		/// <param name="villager">The village's viking</param>
		/// <returns>The talk, or null when there's none to have</returns>
		private EnvoyTalk TravelerTalkFrom(Character villager)
		{
			Dictionary<string, string> values = TravelerValues("");
			ZNetView view = ((villager != null) ? villager.m_nview : null);
			bool jarl = (view != null && view.IsValid() && CityProfessions.Of(view.GetZDO()) == CityProfessions.Profession.Jarl);
			if (jarl && AwaitsWelcome(village))
			{
				string[] welcome = TravelerSpeech.PickTalk(DvergrTravelerSpeech.JarlWelcomes, values);
				if (welcome != null)
				{
					nview.GetZDO().Set(Traveler.GreetedKey, true);
					Plugin.Log.LogInfo("City: " + VikingNames.Get(villager) + ", the Jarl, welcomes " + LogName() + " to " + VillageNames.Get(village));
					return(new EnvoyTalk(character, villager, false, welcome));
				}
			}
			string[] lines = TravelerSpeech.PickTalk(TravelerLines().VillagerTalks, values);
			return((lines != null) ? new EnvoyTalk(character, villager, false, lines) : null);
		}

		/// <summary>
		/// Picks the talk it starts with one of the village's vikings as a traveler
		/// </summary>
		/// <returns>The talk's lines, or null when none fits</returns>
		private string[] TravelerTalkLines()
		{
			return(TravelerSpeech.PickTalk(TravelerLines().TravelerTalks, TravelerValues("")));
		}

		/// <summary>
		/// Picks what it says to a player it knows talking to it as a traveler, by day or at night
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null when none fits</returns>
		private string TravelerAnswer(Player player)
		{
			TravelerSpeech.LineSet lines = TravelerLines();
			return(TravelerSpeech.Pick(EnvMan.IsNight() ? lines.NightAnswers : lines.DayAnswers, TravelerValues(player.GetPlayerName())));
		}

		/// <summary>
		/// Notes its visit on the village it visits, for the village to talk about it, once it has a name (see
		/// Traveler.NoteVisit)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True once it's noted</returns>
		private bool NoteTravelerVisit(ZDO zdo)
		{
			if (DvergrNames.Get(zdo).Length == 0)
			{
				return(false);
			}
			Traveler.NoteVisit(village, zdo);
			return(true);
		}

		/// <summary>
		/// Has it take up the enemy its animal fights when it has none of its own, however far off - a monster or the
		/// like, since one angry at a player is so already (see TravelerPet)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private void TakeUpPetFight(ZDO zdo)
		{
			if (ai.m_targetCreature != null)
			{
				return;
			}
			TravelerPet animal = TravelerPet.Of(TravelerPets.PetOf(zdo));
			Character enemy = ((animal != null && !animal.Orphaned()) ? animal.Target() : null);
			if (enemy != null && !enemy.IsPlayer() && BaseAI.IsEnemy(character, enemy))
			{
				ai.m_targetCreature = enemy;
				ai.SetAlerted(true);
			}
		}

		/// <summary>
		/// Picks what it does next as a traveler - trading its food at a village chest once it's time to leave in the
		/// morning, then leaving, walking in until it has come to its spot by the fire, keeping to its spot through a raid
		/// between going after its raiders - or in a city taking a place at its walls, gate or houses - in a city, a
		/// tavern chair from the evening until it's up in the morning (see CitySchedule.GuestAt) and its city day
		/// otherwise (see ChooseInCity), and in a village, the fire from dusk all night, and by day talking with the
		/// village's vikings, sitting by the fire a while, petting the village's animals, strolling or idling - talking and
		/// sitting by the fire most likely
		/// </summary>
		private void ChooseTraveler()
		{
			ZDO zdo = nview.GetZDO();
			bool raid = VillageRaids.On(village);
			long now = NetTime.Now();
			long leaveAt = zdo.GetLong(Envoy.LeaveAtKey, 0L);
			if (!raid && now >= leaveAt && EnvMan.instance != null)
			{
				long giveUp = leaveAt + NetTime.Ticks(Traveler.TradeTimeoutHours / 24f * EnvMan.instance.m_dayLengthSec);
				if (!zdo.GetBool(Traveler.TradedKey) && now < giveUp)
				{
					SetDoing(Doing.Trade);
					return;
				}
				SetDoing(Doing.Leave);
				return;
			}
			if (!zdo.GetBool(Envoy.ArrivedKey))
			{
				SetDoing(Doing.Arrive);
				return;
			}
			if (raid)
			{
				if (village.IsCity() && PickRaidPost())
				{
					SetDoing(Doing.Raid);
					return;
				}
				until = Time.time + Random.Range(IdleTimeMin, IdleTimeMax);
				SetDoing(Doing.Spot);
				return;
			}
			if (village.IsCity())
			{
				CitySchedule.Activity activity = CitySchedule.GuestAt(EnvMan.instance.GetDayFraction() * 24f, true);
				if (activity == CitySchedule.Activity.Tavern || activity == CitySchedule.Activity.Sleep)
				{
					SetDoing(Doing.TavernNight);
					return;
				}
				ChooseInCity();
				return;
			}
			if (EnvMan.IsNight() || VillageLife.IsDusk())
			{
				fireUntil = -1f;
				SetDoing(Doing.Fireside);
				return;
			}
			VillageLife partner = FindVillager(false);
			Character animal = FindPetAnimal();
			float talkWeight = ((partner != null) ? TravelerTalkWeight : 0f);
			float fireWeight = ((village.Fire() != null) ? TravelerFireWeight : 0f);
			float petWeight = ((animal != null) ? PetWeight : 0f);
			float roll = Random.value * (talkWeight + fireWeight + petWeight + StrollWeight + IdleWeight);
			if (roll < talkWeight)
			{
				StartTalk(partner);
				return;
			}
			roll -= talkWeight;
			if (roll < fireWeight)
			{
				fireUntil = Time.time + Random.Range(TravelerFireTimeMin, TravelerFireTimeMax);
				SetDoing(Doing.Fireside);
				return;
			}
			roll -= fireWeight;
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
		/// Sits by the village's fire - all night, or a while by day - on a free seat by it when there's one (see
		/// FindFireSeat), looking again now and then while it has none, and standing at its spot by the fire, facing it,
		/// meanwhile
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunFireside(float dt)
		{
			bool evening = (EnvMan.IsNight() || VillageLife.IsDusk());
			if ((fireUntil < 0f && !evening) || (fireUntil >= 0f && Time.time >= fireUntil))
			{
				SetDoing(Doing.Choose);
				return;
			}
			Fireplace fire = village.Fire();
			if (Seated())
			{
				ai.StopMoving();
				RenewSeatClaim();
				return;
			}
			if (fire != null && fireSeat == null && Time.time >= nextFireSeatLook)
			{
				nextFireSeatLook = Time.time + SeatLook;
				if (FindFireSeat(fire))
				{
					doingSince = Time.time;
					walkFailed = false;
				}
			}
			if (fireSeat != null)
			{
				if (fireSeatView == null || !fireSeatView.IsValid() || Player.IsPlayerInRange(fireSeat.m_attachPoint.position, TavernSeatTaken))
				{
					ReleaseFireSeat();
					return;
				}
				if (SitDown(dt, fireSeat) && !Seated())
				{
					ReleaseFireSeat();
				}
				return;
			}
			if (Walk(dt, Spot(), SpotReach))
			{
				Face((fire != null) ? fire.transform.position : village.Middle);
			}
		}

		/// <summary>
		/// Finds the free seat by a fire nearest it and claims it - a sitting log, bench or chair outside the houses, its
		/// seat clear of the flames and no farther from the fire than the ring the vikings gather in, with no player or
		/// viking on it - looked for among the loaded seats (see LoadedObjects.Chairs)
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <returns>False when there's none</returns>
		private bool FindFireSeat(Fireplace fire)
		{
			Vector3 middle = fire.transform.position;
			float flames = FireSafety.AreaReach(fire, EffectArea.Type.Burning);
			float ring = VillageLife.FireRing(fire, 1f);
			ZDOID me = nview.GetZDO().m_uid;
			Chair best = null;
			ZNetView bestView = null;
			float bestDistance = float.MaxValue;
			List<Chair> seats = LoadedObjects.Chairs.Loaded();
			List<ZNetView> views = LoadedObjects.Chairs.Views();
			for (int i = 0; i < seats.Count; i++)
			{
				ZNetView view = views[i];
				if (Utils.DistanceXZ(view.transform.position, middle) > ring + FireSeatSearch)
				{
					continue;
				}
				Chair candidate = seats[i];
				if (candidate.m_attachPoint == null || candidate.m_inShip)
				{
					continue;
				}
				Vector3 point = candidate.m_attachPoint.position;
				float fromFire = Utils.DistanceXZ(point, middle);
				if (fromFire > ring + FireSeatSlack || fromFire < flames || village.InHouse(point, 0.5f) || Player.IsPlayerInRange(point, TavernSeatTaken) || VillageLife.VikingOn(point) || !VillageLife.FreeFor(view, me))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(point, transform.position);
				if (distance < bestDistance)
				{
					best = candidate;
					bestView = view;
					bestDistance = distance;
				}
			}
			if (best == null || !VillageLife.ClaimFor(bestView, me))
			{
				return(false);
			}
			fireSeat = best;
			fireSeatView = bestView;
			nextSeatClaim = Time.time + SeatClaimRenew;
			return(true);
		}

		/// <summary>
		/// Renews its claim on the seat it sits on by the fire or in a tavern every SeatClaimRenew seconds, so no viking
		/// takes it while it's there
		/// </summary>
		private void RenewSeatClaim()
		{
			if (Time.time < nextSeatClaim)
			{
				return;
			}
			nextSeatClaim = Time.time + SeatClaimRenew;
			ZNetView view = ((fireSeatView != null) ? fireSeatView : tavernSeatView);
			if (view != null && view.IsValid())
			{
				VillageLife.ClaimFor(view, nview.GetZDO().m_uid);
			}
		}

		/// <summary>
		/// Gets up from its seat by the fire, when it's on it, and lets go of its claim on it
		/// </summary>
		private void ReleaseFireSeat()
		{
			if (fireSeat != null && DvergrSitPose.SeatOf(character) != ZDOID.None)
			{
				DvergrSitPose.SetSeat(character, null, DvergrSitPose.DefaultLift, DvergrSitPose.DefaultBack);
			}
			if (fireSeatView != null && nview != null && nview.IsValid())
			{
				VillageLife.ReleaseFor(fireSeatView, nview.GetZDO().m_uid);
			}
			fireSeat = null;
			fireSeatView = null;
		}

		/// <summary>
		/// Spends the evening and night in one of a city's taverns, in a free chair there (see PickTavernSeat), until its
		/// schedule has it up in the morning - looking again now and then while it has none, and standing on the tavern's
		/// floor meanwhile
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunTavernNight(float dt)
		{
			CitySchedule.Activity activity = CitySchedule.GuestAt(EnvMan.instance.GetDayFraction() * 24f, true);
			if (activity != CitySchedule.Activity.Tavern && activity != CitySchedule.Activity.Sleep)
			{
				SetDoing(Doing.Choose);
				return;
			}
			if (inTavernChair)
			{
				ai.StopMoving();
				HoldInTavernChair();
				RenewSeatClaim();
				return;
			}
			if (tavernSeat == null && Time.time >= nextTavernLook)
			{
				nextTavernLook = Time.time + SeatLook;
				if (PickTavernSeat())
				{
					doingSince = Time.time;
					walkFailed = false;
				}
			}
			if (tavernSeat == null)
			{
				if (!hasTavernFloor)
				{
					hasTavernFloor = TavernFloor(out tavernFloor);
				}
				if (hasTavernFloor)
				{
					Walk(dt, tavernFloor, SpotReach);
				}
				else
				{
					ai.StopMoving();
				}
				return;
			}
			Vector3 at = tavernSeat.m_attachPoint.position;
			if (tavernSeatView == null || !tavernSeatView.IsValid() || Player.IsPlayerInRange(at, TavernSeatTaken))
			{
				LeaveTavernSeat();
				return;
			}
			if (!Walk(dt, at, SeatReach))
			{
				return;
			}
			if (Utils.DistanceXZ(transform.position, at) > SeatJump)
			{
				LeaveTavernSeat();
				return;
			}
			SitInTavernChair();
			VillageLife.ClaimFor(tavernSeatView, nview.GetZDO().m_uid);
			nextSeatClaim = Time.time + SeatClaimRenew;
		}

		/// <summary>
		/// Finds a spot on the floor of one of the city's taverns, picked by its ZDO so it keeps to the same one
		/// </summary>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when the city has no tavern</returns>
		private bool TavernFloor(out Vector3 spot)
		{
			spot = Vector3.zero;
			List<VillagePaths.House> taverns = new List<VillagePaths.House>();
			foreach (CityHomes.Place place in CityHomes.Places(village))
			{
				if (CityDesigns.Is(place.Design, CityDesigns.TavernName))
				{
					taverns.Add(place.House);
				}
			}
			if (taverns.Count == 0)
			{
				return(false);
			}
			spot = VillageLife.FloorSpot(taverns[(nview.GetZDO().m_uid.GetHashCode() & 0x7FFFFFFF) % taverns.Count]);
			return(true);
		}

		/// <summary>
		/// Trades some of its food at a village chest as it leaves (see TradeAt) - walking to the chest, reaching into it
		/// and trading there, finding another when it can't get to it, and trading nothing when there's none
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunTrade(float dt)
		{
			if (tradeChest == null || tradeChest.m_nview == null || !tradeChest.m_nview.IsValid())
			{
				tradeChest = FindTradeChest();
				tradeAt = -1f;
				doingSince = Time.time;
				walkFailed = false;
				if (tradeChest == null)
				{
					TradeAt(null);
					SetDoing(Doing.Choose);
					return;
				}
			}
			if (tradeAt >= 0f)
			{
				ai.StopMoving();
				if (Time.time >= tradeAt)
				{
					TradeAt(tradeChest);
					tradeChest = null;
					SetDoing(Doing.Choose);
				}
				return;
			}
			if (!Walk(dt, tradeChest.transform.position, ChestReach))
			{
				return;
			}
			if (walkFailed)
			{
				avoidedChests.Add(tradeChest.m_nview.GetZDO().m_uid);
				tradeChest = null;
				return;
			}
			Face(tradeChest.transform.position);
			VikingPoses.Interact(character);
			tradeChest.m_openEffects.Create(tradeChest.transform.position, tradeChest.transform.rotation);
			tradeAt = Time.time + ChestReachTime;
		}

		/// <summary>
		/// Finds the chest it trades its food at - the nearest of the village's chests with food in it that no one has
		/// open and it hasn't failed to get to, or else the nearest with room for its own
		/// </summary>
		/// <returns>The chest, or null when there's none</returns>
		private Container FindTradeChest()
		{
			List<Container> chests = VillageLife.VillageChests(village).FindAll((Container chest) => ChestFree(chest) && !avoidedChests.Contains(chest.m_nview.GetZDO().m_uid));
			List<Container> stocked = chests.FindAll((Container chest) => chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => VikingFood.IsFood(item)));
			return(NearestChest((stocked.Count > 0) ? stocked : chests.FindAll((Container chest) => chest.GetInventory().GetEmptySlots() > 0)));
		}

		/// <summary>
		/// Checks whether a chest is free for it to reach into - loaded, and open to no player
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it is</returns>
		private static bool ChestFree(Container chest)
		{
			return(chest != null && chest.m_nview != null && chest.m_nview.IsValid() && !chest.IsInUse() && (InventoryGui.instance == null || InventoryGui.instance.m_currentContainer != chest));
		}

		/// <summary>
		/// Takes a chest over from whoever owns it, so it can change what's in it, with what's in it brought up to date
		/// </summary>
		/// <param name="chest">The chest</param>
		private static void TakeOverChest(Container chest)
		{
			if (!chest.m_nview.IsOwner())
			{
				chest.m_nview.ClaimOwnership();
			}
			// The game doesn't load a chest marked in use, so the mark is lifted while it loads (see VillageLife.OpenChest)
			bool inUse = chest.m_inUse;
			chest.m_inUse = false;
			chest.Load();
			chest.m_inUse = inUse;
		}

		/// <summary>
		/// Finds the chest nearest it
		/// </summary>
		/// <param name="chests">The chests</param>
		/// <returns>The nearest, or null when there are none</returns>
		private Container NearestChest(List<Container> chests)
		{
			Container nearest = null;
			float best = float.MaxValue;
			foreach (Container chest in chests)
			{
				float distance = Vector3.Distance(chest.transform.position, transform.position);
				if (distance < best)
				{
					nearest = chest;
					best = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Trades some food at a chest it has reached, as a viking traveler does (see VillageLife.TradeAt) - taking
		/// Traveler.TradeMin-TradeMax of the food the chest holds most of, packed away, and leaving as many of its own
		/// biome's foods (see VikingStartFood.FoodsFor), those it didn't take first - and notes that it has, so it sets
		/// off. With no chest it only notes it. The Dvergr carries no food of its own, since the game keeps no inventory for
		/// its creatures, so what it leaves comes from what it's brought, made as it trades
		/// </summary>
		/// <param name="chest">The chest, or null</param>
		private void TradeAt(Container chest)
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(Traveler.TradedKey, true);
			if (chest == null || !ChestFree(chest))
			{
				return;
			}
			TakeOverChest(chest);
			Inventory store = chest.GetInventory();
			Inventory pack = new Inventory("traveler", null, 8, 4);
			List<string> took = VillageLife.TakeFood(store, pack, Random.Range(Traveler.TradeMin, Traveler.TradeMax + 1), village);
			int given = LeaveFood(store, VikingStartFood.FoodsFor(zdo.GetInt(Traveler.OriginKey, -1)), took, Random.Range(Traveler.TradeMin, Traveler.TradeMax + 1));
			chest.m_closeEffects.Create(chest.transform.position, chest.transform.rotation);
			Plugin.Log.LogInfo(LogName() + " traded food at " + VillageNames.Get(village) + ", taking " + string.Join(", ", took) + " and leaving " + given);
			string line = TravelerSpeech.Pick(DvergrTravelerSpeech.TradeLines, TravelerValues(""));
			if (!string.IsNullOrEmpty(line))
			{
				VikingSpeech.Say(character, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
		}

		/// <summary>
		/// Leaves some of its biome's foods in a chest, each picked at random among those it didn't take from the chest,
		/// or among them all when it took them all
		/// </summary>
		/// <param name="store">The chest's inventory</param>
		/// <param name="foods">Its biome's foods' prefab names</param>
		/// <param name="took">The prefab names of the foods it took</param>
		/// <param name="count">How many it leaves</param>
		/// <returns>How many it had room to leave</returns>
		private int LeaveFood(Inventory store, string[] foods, List<string> took, int count)
		{
			List<string> fresh = new List<string>(foods).FindAll((string food) => !took.Contains(food));
			List<string> from = ((fresh.Count > 0) ? fresh : new List<string>(foods));
			Dictionary<string, int> counts = new Dictionary<string, int>();
			for (int i = 0; i < count && from.Count > 0; i++)
			{
				string food = from[Random.Range(0, from.Count)];
				counts[food] = (counts.TryGetValue(food, out int had) ? had : 0) + 1;
			}
			int given = 0;
			foreach (KeyValuePair<string, int> each in counts)
			{
				ItemDrop.ItemData put = store.AddItem(each.Key, each.Value, 1, 0, 0L, "", false);
				if (put == null)
				{
					continue;
				}
				given += each.Value;
				TestLog.Count("Left by travelers", TestLog.ItemName(put), each.Value);
				FoodLedger.In(village, "left by travelers", put, each.Value);
			}
			return(given);
		}

		/// <summary>
		/// Runs its ride on its saddled animal, on its owner, before the rest of its day - getting on it as it arrives
		/// outside the village, then sitting in the saddle (see DvergrSitPose.SetMount) while the animal carries it (see
		/// TravelerPet), getting off once the animal is in the village as it arrives, or a valkyrie has landed with it, or
		/// to fight when it has an enemy, or one comes within VillageLife.DismountThreat - once she's landed, for a
		/// valkyrie. As it leaves, it's gone once no player is within VillageDeparted.GoneReach, or
		/// TravelerPets.FlownGoneReach flying
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True while it rides, so the rest of its day waits</returns>
		private bool UpdateRiding(float dt)
		{
			if (held)
			{
				return(UpdateHeld());
			}
			ZDO zdo = nview.GetZDO();
			// Loaded again after riding, it's no longer in the saddle
			if (ridden == null && DvergrSitPose.MountOf(character) != ZDOID.None)
			{
				DvergrSitPose.SetMount(character, null);
			}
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
			if (ridden.IsDead() || DvergrSitPose.SaddleOf(ridden.gameObject) == null)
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
			bool threat = (ai.m_targetCreature != null || Village.FindEnemyNear(transform.position, VillageLife.DismountThreat) != null);
			if (arrived || (!aloft && threat))
			{
				Dismount();
				return(false);
			}
			ai.StopMoving();
			return(true);
		}

		/// <summary>
		/// Gets it on its saddled animal, sitting in the saddle (see DvergrSitPose.SetMount)
		/// </summary>
		/// <param name="mount">The animal</param>
		/// <returns>False when it has no saddle to sit in</returns>
		private bool Mount(Character mount)
		{
			if (DvergrSitPose.SaddleOf(mount.gameObject) == null)
			{
				return(false);
			}
			LeaveSeat();
			EndTalk();
			ReleasePet();
			ai.StopMoving();
			if (!DvergrSitPose.SetMount(character, mount))
			{
				return(false);
			}
			ridden = mount;
			riddenFlies = ValkyrieLink.IsValkyrie(mount);
			riddenFlew = false;
			nview.GetZDO().Set(TravelerPets.RidingKey, true);
			Plugin.Log.LogInfo(LogName() + " got on its " + Utils.GetPrefabName(mount.gameObject));
			return(true);
		}

		/// <summary>
		/// Gets it off its animal - its pose standing it beside the animal on every client as it goes (see
		/// DvergrSitPose)
		/// </summary>
		private void Dismount()
		{
			DvergrSitPose.SetMount(character, null);
			ridden = null;
			riddenFlies = false;
			riddenFlew = false;
			if (nview != null && nview.IsValid())
			{
				nview.GetZDO().Set(TravelerPets.RidingKey, false);
			}
		}

		/// <summary>
		/// Leaves as a traveler - saying goodbye, its animal going with it, then walking to its animal and getting on,
		/// riding or flying off on it (see UpdateRiding) - a valkyrie called down by name from her roof and waited for
		/// until she's landed near it, up to CallWait seconds - or else walking out past the village's edge on the side it
		/// came in from and heading off out of every player's sight, until no player is within VillageDeparted.GoneReach
		/// and it's gone
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunTravelerLeave(float dt)
		{
			ZDO zdo = nview.GetZDO();
			if (!saidGoodbye)
			{
				saidGoodbye = true;
				zdo.Set(TravelerPets.LeavingKey, true);
				leaveBegunAt = Time.time;
				string line = TravelerSpeech.Pick(TravelerLines().FarewellLines, TravelerValues(""));
				if (!string.IsNullOrEmpty(line))
				{
					VikingSpeech.Say(character, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
				Vector3 from = zdo.GetVec3(Envoy.FromKey, transform.position);
				away = Merchant.EdgeSpot(village.Middle, village.Radius + LeaveReach, from, 0f);
				hasAway = (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out away, away, 6f, Pathfinding.AgentType.Humanoid));
				if (!hasAway)
				{
					hasAway = village.ArrivalSpot(out away);
				}
				Plugin.Log.LogInfo(LogName() + " is setting off from " + VillageNames.Get(village));
			}
			if (Player.GetClosestPlayer(transform.position, VillageDeparted.GoneReach) == null)
			{
				Plugin.Log.LogInfo(LogName() + " left " + VillageNames.Get(village) + " for " + zdo.GetString(Traveler.ToKey));
				nview.Destroy();
				return;
			}
			if (!walkingOff && GoToMount(dt, zdo))
			{
				return;
			}
			if (!walkOutBegun)
			{
				walkOutBegun = true;
				doingSince = Time.time;
				walkFailed = false;
			}
			if (!outside && hasAway)
			{
				if (Walk(dt, away, 2f) || village.DistanceOutside(transform.position) > LeaveReach)
				{
					outside = true;
				}
				return;
			}
			ai.MoveAwayAndDespawn(dt, false);
		}

		/// <summary>
		/// Walks it to its animal as it leaves and gets it on - calling a valkyrie down first, CallDelay seconds after its
		/// goodbye, and waiting for her to land near it (see TravelerPet.Answered) - giving up on it, to walk off, once it
		/// can't get to it, or a valkyrie hasn't come within CallWait seconds
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True while it's going to its animal, and once it's on it</returns>
		private bool GoToMount(float dt, ZDO zdo)
		{
			Character mount = TravelerPets.PetOf(zdo);
			TravelerPet link = TravelerPet.Of(mount);
			if (mount == null || link == null || link.Orphaned() || mount.IsDead() || !TravelerPets.IsRidden(mount))
			{
				return(false);
			}
			if (ValkyrieLink.IsValkyrie(mount))
			{
				if (!valkyrieCalled && Time.time - leaveBegunAt >= CallDelay)
				{
					valkyrieCalled = true;
					zdo.Set(TravelerPet.CalledKey, true);
					string name = ValkyrieLink.Name(mount);
					VikingSpeech.SayFirst(character, ValkyrieSightSpeech.Call(((name.Length > 0) ? name : ValkyrieSightSpeech.DisplayName), Random.value), VikingSpeech.CallTime, VikingSpeech.CallCull);
				}
				if (Time.time - leaveBegunAt > CallWait)
				{
					walkingOff = true;
					return(false);
				}
				if (!link.Answered(character))
				{
					Face(mount.transform.position);
					return(true);
				}
			}
			float distance = Vector3.Distance(mount.transform.position, transform.position);
			if (distance > MountReach - 1f)
			{
				if (mountWalkSince < 0f)
				{
					mountWalkSince = Time.time;
				}
				bool done = ai.MoveTo(dt, mount.transform.position, MountReach - 1f, false);
				// The game's AI stops and calls it done when it finds no path there
				if ((done && distance > MountReach) || Time.time - mountWalkSince > WalkTimeout)
				{
					ai.StopMoving();
					walkingOff = true;
					return(false);
				}
				return(true);
			}
			if (!Mount(mount))
			{
				walkingOff = true;
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Leaves at once as a traveler, having gone while no player was near - trading its food at a village chest first,
		/// when it hasn't yet
		/// </summary>
		private void TravelerLeaveWhileAway()
		{
			Host();
			ZDO zdo = nview.GetZDO();
			if (village != null && !zdo.GetBool(Traveler.TradedKey))
			{
				TradeAt(FindTradeChest());
			}
			Plugin.Log.LogInfo(LogName() + " left " + ((village != null) ? VillageNames.Get(village) : "the village it visited") + " while no player was near");
			nview.Destroy();
		}

		/// <summary>
		/// Has it ride in again, for vv_dvergrride - moving it and its saddled animal out past the village's edge, setting
		/// them down on the ground there, and having it come in as it arrives, getting on at once (see UpdateRiding) - this
		/// client taking both over
		/// </summary>
		/// <param name="toward">A point on the side of the village it starts from</param>
		/// <param name="meters">How far past the village's edge it starts, in meters</param>
		/// <returns>Why it can't, or null when it rides in</returns>
		internal string RideInAgain(Vector3 toward, float meters)
		{
			ZDO zdo = Zdo();
			if (zdo == null || Host() == null)
			{
				return(LogName() + "'s village isn't loaded");
			}
			if (zdo.GetBool(TravelerPets.LeavingKey))
			{
				return(LogName() + " is leaving - send another with vv_event traveler <biome> dvergr pet");
			}
			Character mount = TravelerPets.PetOf(zdo);
			if (mount == null || mount.IsDead() || DvergrSitPose.SaddleOf(mount.gameObject) == null)
			{
				return(LogName() + " has no saddled animal loaded to ride");
			}
			nview.ClaimOwnership();
			mount.m_nview.ClaimOwnership();
			LetGoOfHold(false);
			if (ridden != null)
			{
				Dismount();
			}
			LeaveSeat();
			EndTalk();
			ReleasePet();
			// From the middle there's no side to go out on, so it starts on the side it came in from
			Vector3 from = ((Utils.DistanceXZ(toward, village.Middle) < 1f) ? zdo.GetVec3(Envoy.FromKey, village.Middle + Vector3.forward) : toward);
			Vector3 start = Ground(Merchant.EdgeSpot(village.Middle, village.Radius + meters, from, 0f));
			Vector3 side = Vector3.Cross(Vector3.up, (start - village.Middle).normalized) * 1.5f;
			PlaceAt(mount, Ground(start + side));
			PlaceAt(character, start);
			zdo.Set(Envoy.ArrivedKey, false);
			ArrivedAt = -1f;
			zdo.Set(TravelerPets.RideInKey, true);
			SetDoing(Doing.Choose);
			Plugin.Log.LogInfo(LogName() + " rides in again to " + VillageNames.Get(village) + " from " + Coords.Of(start) + ", for vv_dvergrride");
			return(null);
		}

		/// <summary>
		/// Has it set off at once, for vv_dvergrride, without trading its food (see RunTravelerLeave)
		/// </summary>
		/// <returns>Why it can't, or null when it sets off</returns>
		internal string LeaveNow()
		{
			ZDO zdo = Zdo();
			if (zdo == null)
			{
				return("It's gone");
			}
			if (zdo.GetBool(TravelerPets.LeavingKey))
			{
				return(LogName() + " is leaving already");
			}
			nview.ClaimOwnership();
			LetGoOfHold(false);
			long now = NetTime.Now();
			zdo.Set(Envoy.LeaveAtKey, now);
			zdo.Set(Traveler.LeaveAtKey, now);
			zdo.Set(Traveler.TradedKey, true);
			SetDoing(Doing.Choose);
			Plugin.Log.LogInfo(LogName() + " sets off at once, for vv_dvergrride");
			return(null);
		}

		/// <summary>
		/// Checks whether vv_dvergrride holds it in a saddle
		/// </summary>
		/// <returns>True when it does</returns>
		internal bool Held()
		{
			return(held);
		}

		/// <summary>
		/// Holds it in an animal's saddle for vv_dvergrride, its day waiting until it's let go (see LetGoOfHold) - wherever
		/// the animal goes, as it isn't carrying it anywhere
		/// </summary>
		/// <param name="mount">The saddled animal</param>
		/// <returns>Why it can't, or null when it's on</returns>
		internal string HoldOn(Character mount)
		{
			if (Zdo() == null)
			{
				return("It's gone");
			}
			nview.ClaimOwnership();
			if (ridden != null)
			{
				Dismount();
			}
			LeaveSeat();
			EndTalk();
			ReleasePet();
			ai.StopMoving();
			if (!DvergrSitPose.SetMount(character, mount))
			{
				return("The " + mount.GetHoverName() + " isn't saved in the world, so " + LogName() + " can't ride it");
			}
			held = true;
			heldMount = mount;
			Plugin.Log.LogInfo(LogName() + " is held on " + Utils.GetPrefabName(mount.gameObject) + ", for vv_dvergrride");
			return(null);
		}

		/// <summary>
		/// Lets it go from the saddle vv_dvergrride holds it in, getting it off beside the animal (see DvergrSitPose), and
		/// back to its day
		/// </summary>
		/// <param name="choose">Whether it picks what to do next at once</param>
		internal void LetGoOfHold(bool choose)
		{
			if (!held)
			{
				return;
			}
			held = false;
			heldMount = null;
			if (nview != null && nview.IsValid() && nview.IsOwner())
			{
				DvergrSitPose.SetMount(character, null);
			}
			if (choose)
			{
				SetDoing(Doing.Choose);
			}
		}

		/// <summary>
		/// Keeps it still in the saddle vv_dvergrride holds it in, letting it go once the animal is gone, dead or
		/// unsaddled
		/// </summary>
		/// <returns>True while it's held, so the rest of its day waits</returns>
		private bool UpdateHeld()
		{
			if (heldMount == null || heldMount.IsDead() || DvergrSitPose.SaddleOf(heldMount.gameObject) == null)
			{
				LetGoOfHold(true);
				return(false);
			}
			ai.StopMoving();
			return(true);
		}

		/// <summary>
		/// Finds the ground under a point, or the point itself where there's no ground loaded
		/// </summary>
		/// <param name="at">The point</param>
		/// <returns>The point on the ground</returns>
		private static Vector3 Ground(Vector3 at)
		{
			if (ZoneSystem.instance != null && ZoneSystem.instance.GetSolidHeight(at, out float height))
			{
				at.y = height;
			}
			return(at);
		}

		/// <summary>
		/// Moves a creature this client owns to a point at once, stopping it there
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <param name="at">The point</param>
		private static void PlaceAt(Character creature, Vector3 at)
		{
			creature.transform.position = at;
			if (creature.m_body != null)
			{
				creature.m_body.position = at;
				creature.m_body.linearVelocity = Vector3.zero;
			}
			creature.m_nview.GetZDO().SetPosition(at);
		}
	}
}
