using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Picking what a viking does next with nothing to fight, by the time of day, what the village is short of and
	/// what its fellows are already doing, and the tools it takes along
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The budget the vikings this client runs share for their looks for work, which spreads them over frames
		/// </summary>
		private static readonly WorkLookBudget workLooks = new WorkLookBudget(WorkLookFrameMs, WorkLookMaxWait);

		/// <summary>
		/// When the viking started waiting for a frame to look for work in, in Time.time seconds, or -1 while it isn't
		/// </summary>
		private float workLookWaitSince = -1f;

		/// <summary>
		/// Checks whether the viking may look for work in this frame (see WorkLookBudget), noting when it starts waiting
		/// for a later one
		/// </summary>
		/// <param name="why">What it looks for work for, for the test log's totals</param>
		/// <returns>True when it may</returns>
		private bool MayLookForWork(string why)
		{
			float waited = ((workLookWaitSince < 0f) ? 0f : Time.time - workLookWaitSince);
			if (workLooks.Allows(Time.frameCount, waited))
			{
				workLookWaitSince = -1f;
				return(true);
			}
			if (workLookWaitSince < 0f)
			{
				workLookWaitSince = Time.time;
				TestLog.Count("Looks for work put off to a later frame", why);
			}
			return(false);
		}

		/// <summary>
		/// Adds a look for work that went ahead to this frame's (see WorkLookBudget)
		/// </summary>
		/// <param name="start">When it started, from Stopwatch.GetTimestamp</param>
		private static void SpentLookingForWork(long start)
		{
			long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
			workLooks.Spend(Time.frameCount, ticks * 1000d / System.Diagnostics.Stopwatch.Frequency);
		}

		/// <summary>
		/// Picks what the viking does next - lightening its load first when it carries more than it can, then putting
		/// away what it brought home from a quest, and otherwise by
		/// the time of day: resting or keeping watch at night, getting up in the morning, gathering at the fire at dusk -
		/// putting away food it carries for a chest and then eating first at dusk and at night while it's wounded or its
		/// foods won't last until dawn - and by day working whenever there's work, or else talking, petting,
		/// gathering wood or foraging food for a chest with room for it, getting rested again by the fire before late in
		/// the day, hunting, strolling or standing about - in the rain leaving out strolling, petting and getting rested
		/// again, and standing about inside its house. One of a city's Watch or a Farm Guard leaving for its own pockets
		/// goes ahead of its schedule (see FindQuestWork). A city viking keeps to its schedule first: its watch, minding its
		/// shop or tavern (see FindShopWork) and its wake-up jobs (see FindWakeUpWork) - and takes on only its profession's
		/// chores, in its work time (see CityChores). A city is lit through the night, so its free time goes on into the
		/// dark rather than gathering at a fire (see CityFreeTime)
		/// </summary>
		/// <returns>The job</returns>
		private Job ChooseJob()
		{
			// Carrying more than it can, it lightens its load before anything else, by day or night, so it doesn't gather
			// at the fire or go to bed held back by it
			if (body.IsEncumbered() && HeaviestSpare() != null)
			{
				return(new UnburdenJob(this));
			}
			// Each check is timed for the test log's PerfLog, ending its section before the job it finds is returned - but
			// for the ones that time their parts themselves, which are left between two runs of sections
			long start = PerfLog.Start();
			if (IsNight() || IsDusk())
			{
				// The watch is picked before anyone heads off, so the one picked goes straight to keeping watch
				VillageWatch.EnsureWatch(village);
				start = PerfLog.Next(PerfLog.FindGroup, "first: the night watch", start);
			}
			// A city's gate guard on watch opens or closes the gates before anything else, through a raid too
			Job gateWork = FindGateWork();
			start = PerfLog.Next(PerfLog.FindGroup, "first: gate work", start);
			if (gateWork != null)
			{
				NoteGateWorkAhead(gateWork);
				return(gateWork);
			}
			// Through a raid it only keeps watch, eats or rests by the fire while wounded, or keeps guard - but a city's NPC
			// viking carries on with its work inside the walls
			bool raidReady = RaidReady();
			Job raidJob = (raidReady ? RaidJob() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "first: a raid", start);
			if (raidJob != null)
			{
				return(raidJob);
			}
			// A city's Adventurer joins the gate guards when an enemy comes near the city outside a raid
			Job defend = CityDefendJob();
			start = PerfLog.Next(PerfLog.FindGroup, "first: defending the city", start);
			if (defend != null)
			{
				return(defend);
			}
			// An NPC viking woken by danger stays up inside until it has passed, rather than going back to bed - putting the
			// village's butcher knife it was carrying back from a slaughter in a chest first, so the next viking to
			// slaughter has it
			bool staysUp = (Peaceful() && !raidReady && StaysUp());
			start = PerfLog.Next(PerfLog.FindGroup, "first: staying up inside", start);
			if (staysUp)
			{
				if (CarriedButcherKnife() != null && MayPutLootAway())
				{
					TestLog.Count("NPC vikings", "put the butcher knife away while staying up");
					return(new LootJob(this, null, false, false, false));
				}
				return(StayUpJob());
			}
			// A city's Jarl, the Jarl's spouse and the Merchant keep to their houses with a Dvergr envoy's mages, leaving for
			// nothing short of a fight - eating, owed wake-up jobs included, waits until the envoy has gone - and the Jarl and
			// the spouse see the mages they escort out to the gate
			Job envoyHost = FindEnvoyHostWork(false);
			start = PerfLog.Next(PerfLog.FindGroup, "first: hosting an envoy", start);
			if (envoyHost != null)
			{
				return(envoyHost);
			}
			// One whose quest's vikings are leaving goes with them before anything else, even bed
			Job heading = FindQuestGoing();
			start = PerfLog.Next(PerfLog.FindGroup, "first: leaving with its quest", start);
			if (heading != null)
			{
				return(heading);
			}
			// What an enemy it killed dropped, or the gear of one of its village it has just mourned, is picked up before
			// it takes up anything else
			Job loot = (PicksUpKillLoot() ? FindKillLoot() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "first: loot of its kills", start);
			if (loot != null)
			{
				return(loot);
			}
			// What it brought home from a quest is put away first, even before bed
			Job questLoot = FindQuestLootWork();
			start = PerfLog.Next(PerfLog.FindGroup, "first: loot of a quest", start);
			if (questLoot != null)
			{
				return(questLoot);
			}
			// A city viking bringing food to a player who respawned goes on with it after something cut it short, and once
			// it's done puts back what it fetched and didn't hand over and restocks what of its own it gave away, before
			// going back to its duties
			Job respawnAid = FindRespawnAidWork();
			start = PerfLog.Next(PerfLog.FindGroup, "first: food for a respawned player", start);
			if (respawnAid != null)
			{
				return(respawnAid);
			}
			// A city's Smith whose work time is over takes the arrows they still carry to the barracks before the tavern or bed
			Job arrowTrip = ((!CityLets(CityChores.Chore.Arrows) && CityChores.Takes(CityProfessions.OwnOf(nview.GetZDO()), CityChores.Chore.Arrows)) ? FindArrowTrip(true) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "first: the Smith's arrows after work", start);
			if (arrowTrip != null)
			{
				return(arrowTrip);
			}
			// One of a city's Watch or a Farm Guard leaving for their own pockets goes ahead of its bed by day and its post,
			// which an Adventurer has taken over
			Job guardTrip = ((village != null && village.IsCity() && CityGuardRelief.IsGuard(CityProfessions.OwnOf(nview.GetZDO()))) ? FindQuestWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "first: a guard's quest", start);
			if (guardTrip != null)
			{
				return(guardTrip);
			}
			// A city viking whose schedule has it asleep by day goes to bed, like the Watch between shifts - repairing badly
			// worn gear first, so it isn't carried through its next watch
			if (CitySleepsByDay())
			{
				Job dayBed = FindBedtimeGearWork() ?? new RestJob(this);
				PerfLog.End(PerfLog.FindGroup, "first: bed by day", start);
				return(dayBed);
			}
			// A PC viking that sees a wild beehive near home by day takes it out before anything else
			if (!IsNight() && !IsDusk())
			{
				Job wildHive = FindWildHiveWork();
				start = PerfLog.Next(PerfLog.FindGroup, "first: a wild beehive", start);
				if (wildHive != null)
				{
					return(wildHive);
				}
			}
			// A PC viking that sees a spawner of monsters near home, by day or night, takes it out before anything else
			Job spawner = FindSpawnerWork();
			PerfLog.End(PerfLog.FindGroup, "first: a spawner", start);
			if (spawner != null)
			{
				return(spawner);
			}
			// A city viking whose wake-up was cut short by a fight or an alarm does its wake-up jobs first, eating straight
			// away - but a Watch viking on watch only eats first when wounded or out of food, and fills its quiver first
			// only when short of arrows
			Job owed = FindOwedWakeUpWork();
			if (owed != null)
			{
				return(owed);
			}
			// A city viking goes to the plaza on the Harvest Festival's evening and for a wedding
			start = PerfLog.Start();
			Job celebrate = FindCelebrateWork();
			start = PerfLog.Next(PerfLog.FindGroup, "first: a celebration", start);
			if (celebrate != null)
			{
				return(celebrate);
			}
			// A city's Watch viking on watch gets a weapon it's missing before it goes to its post
			Job watchWeapon = FindWatchWeaponWork();
			start = PerfLog.Next(PerfLog.FindGroup, "first: a weapon for the watch", start);
			if (watchWeapon != null)
			{
				return(watchWeapon);
			}
			// A city's Watch viking on watch keeps its post or walks its round, by day or night
			Job watchPost = FindWatchPost();
			start = PerfLog.Next(PerfLog.FindGroup, "first: a watch post", start);
			if (watchPost != null)
			{
				return(watchPost);
			}
			// A city's Jarl, and the Jarl's spouse beside them, wait at the gate for a Dvergr envoy expected today
			Job envoyAwait = FindEnvoyHostWork(true);
			start = PerfLog.Next(PerfLog.FindGroup, "first: waiting for an envoy", start);
			if (envoyAwait != null)
			{
				return(envoyAwait);
			}
			// A city's Jarl goes to welcome a traveler new to the city
			Job greet = FindGuestToGreet();
			PerfLog.End(PerfLog.FindGroup, "first: a guest to greet", start);
			if (greet != null)
			{
				return(greet);
			}
			// A city's shopkeeper minds its shop and a Tavernkeeper its tavern when its schedule has it there
			Job shop = FindShopWork();
			if (shop != null)
			{
				return(shop);
			}
			// A city viking fetches its Celebratory Cap and Tankard for a celebration, and takes them back after
			start = PerfLog.Start();
			Job festive = FindCelebrationGearWork();
			start = PerfLog.Next(PerfLog.FindGroup, "first: celebration gear", start);
			if (festive != null)
			{
				return(festive);
			}
			// A city's Jarl fetches the fireworks for a celebration, and puts back any left after
			Job fireworks = FindFireworksWork();
			start = PerfLog.Next(PerfLog.FindGroup, "first: fireworks", start);
			if (fireworks != null)
			{
				return(fireworks);
			}
			// A city's Jarl hands a wedding's couple their Midsummer Crowns, as soon as it's up, and puts back any left after
			Job crowns = FindWeddingCrownsWork();
			PerfLog.End(PerfLog.FindGroup, "first: wedding crowns", start);
			if (crowns != null)
			{
				return(crowns);
			}
			// A city viking getting up does its wake-up jobs, and stays home until its work starts - a Farmer until it's time
			// to wait at the gate
			if (CityActivity() == CitySchedule.Activity.WakeUp)
			{
				return(FindWakeUpWork());
			}
			// A city is lit through the night and has no fire to gather at, so a city viking's free time goes on into the
			// dark until its evening at the tavern (see CityFreeTime)
			bool freeEvening = CityFreeTime();
			if (IsNight())
			{
				start = PerfLog.Start();
				// Food left cooking into the night is taken off once it's done, by the next viking up and about
				Job tend = FindTendWork(true, true);
				start = PerfLog.Next(PerfLog.FindGroup, "night: done food on a station", start);
				if (tend != null)
				{
					return(tend);
				}
				// Food it carries for a chest goes in one first, so the village counts it and can eat it tonight
				Job putAway = FindCarriedFoodWork();
				start = PerfLog.Next(PerfLog.FindGroup, "night: carried food", start);
				if (putAway != null)
				{
					return(putAway);
				}
				// Up and about - heading to bed, woken for the watch or after a fight - it eats while it's wounded or its
				// foods won't last until dawn
				Job eat = FindNightEatWork();
				start = PerfLog.Next(PerfLog.FindGroup, "night: eating", start);
				if (eat != null)
				{
					return(eat);
				}
				// A viking whose torches won't see it through the dark crafts one first - the watch, one to last its shift
				Job torch = FindNightTorchWork();
				start = PerfLog.Next(PerfLog.FindGroup, "night: a torch", start);
				if (torch != null)
				{
					return(torch);
				}
				// The watch picks the wisps at a Mistlands village's fountain between its rounds
				if (IsWatch())
				{
					Job watch = FindWispWork() ?? new WatchJob(this);
					PerfLog.End(PerfLog.FindGroup, "night: wisps and the watch", start);
					return(watch);
				}
				// One that isn't ready for bed yet stays by the fire a while - a city viking until its schedule's bedtime, in
				// the tavern, and in its free time before that, out and about - and one working late goes on to its work. Badly
				// worn gear is repaired before bed
				if (NightBedtime())
				{
					Job bed = FindBedtimeGearWork() ?? new RestJob(this);
					PerfLog.End(PerfLog.FindGroup, "night: bed", start);
					return(bed);
				}
				PerfLog.End(PerfLog.FindGroup, "night: bed", start);
				if (!freeEvening && !workingLate)
				{
					return(new GatherJob(this, false));
				}
			}
			else
			{
				// Tonight's bedtime is picked again when the night comes
				bedAt = -1f;
			}
			if (IsDusk())
			{
				// Food left on a station is taken off before the village gathers, so it doesn't burn in the night, and food
				// carried for a chest is put in one, a viking wounded or with foods that won't last until dawn eats, one
				// whose torches won't see it through the dark crafts one, and one with a forsaken power another of the
				// village doesn't know teaches it to them - and one working late goes on to its work
				start = PerfLog.Start();
				Job tend = FindTendWork();
				Job dusk = (tend ?? FindCarriedFoodWork() ?? FindNightEatWork() ?? FindNightTorchWork() ?? FindTeachWork());
				PerfLog.End(PerfLog.FindGroup, "dusk: food, a torch and teaching a power", start);
				if (dusk != null || (!freeEvening && !workingLate))
				{
					return(dusk ?? new GatherJob(this, false));
				}
			}
			Job work = FindWork();
			if (work != null)
			{
				return(work);
			}
			// A Farm Guard working late with no work in the fields near the Farmers it guards keeps guard by them
			start = PerfLog.Start();
			Job guardFarmers = FindGuardEscort();
			PerfLog.End(PerfLog.FindGroup, "guarding the Farmers", start);
			if (guardFarmers != null)
			{
				return(guardFarmers);
			}
			// Working late after dark with nothing to do just now, it waits where it is for more rather than strolling
			// about, until it stops working late (see LateActivity)
			if (workingLate && (IsNight() || IsDusk()))
			{
				return(new IdleJob(this, LateWorkPause));
			}
			// In the rain it doesn't stroll about or pet the animals - it stands about out of the rain instead. The Swamp's
			// own drizzle, which hardly lets up, doesn't keep it in
			bool raining = VikingWeather.KeepsIndoors(transform.position);
			start = PerfLog.Start();
			// A merchant's party the viking hasn't greeted yet is greeted first, once it's in the village (see
			// FindVisitorToGreet)
			VillageLife visitor = FindVisitorToGreet();
			VillageLife partner = visitor ?? FindPartner();
			// A Dvergr envoy the viking hasn't greeted yet is greeted once it's in the village, and talked with now and then
			// (see FindEnvoyToTalk)
			bool greetEnvoy = false;
			EnvoyLife envoy = ((visitor == null) ? FindEnvoyToTalk(out greetEnvoy) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "rolled: someone to talk to", start);
			// A city's Jarl goes on with a delivery trip something broke into, once anyone new here has been greeted
			Job trip = ((visitor == null && !greetEnvoy) ? ResumeJarlDelivery() : null);
			if (trip != null)
			{
				return(trip);
			}
			Job addedIdle = ((visitor == null && !greetEnvoy) ? FindAddedWork(VikingJobTime.WhenIdle) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "rolled: jobs mods add", start);
			if (addedIdle != null)
			{
				return(addedIdle);
			}
			Character animal = ((raining || OtherDoing(PettingKey)) ? null : FindPetAnimal());
			start = PerfLog.Next(PerfLog.FindGroup, "rolled: an animal to pet", start);
			Container store = ((Time.time >= noWoodUntil && CityLets(CityChores.Chore.Stock) && !OtherDoing(StockingKey)) ? FindStockChest() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "rolled: a chest to stock", start);
			bool forage = (CityLets(CityChores.Chore.Forage) && !OtherDoing(ForagingKey) && !LeavesHoneyToBrewer() && (FindHive() != null || (!FestivalHoneyOnly() && FindForage(null, out Vector3 _) != null)));
			start = PerfLog.Next(PerfLog.FindGroup, "rolled: something to forage", start);
			// A PC viking leaves stocking the chests with wood and foraging to an NPC viking with nothing better to do
			if (store != null && LeavesToNPC("Stock"))
			{
				store = null;
			}
			if (forage && LeavesToNPC("Forage"))
			{
				forage = false;
			}
			// Any rain, the Swamp's drizzle too, keeps it from getting rested out by the fire, where it would only get wet
			bool refresh = (!VikingWeather.RainsOn(transform.position) && !RestDone() && EnvMan.instance.GetDayFraction() < RefreshDayEnd && Time.time >= restAgainAt && village.GatherFires().Count > 0);
			start = PerfLog.Next(PerfLog.FindGroup, "rolled: resting by the fire", start);
			bool archer = false;
			// A city's Hunters hunt only while it needs lox meat, and otherwise have their work time free. Outside a city
			// hunting is always wanted, so who else is hunting is only looked at for a viking that may hunt
			bool cityHunt = (CityLets(CityChores.Chore.Hunt) && CityHuntWanted());
			bool mayHunt = (cityHunt && !Wounded() && !OtherDoing(HuntingKey));
			// An NPC viking never hunts wild prey, though it slaughters livestock with its knife
			bool alone = (mayHunt && cityHunt && !Peaceful() && MayHunt(out archer));
			Character nearest = (alone ? FindPrey(archer, null, false) : null);
			bool solo = (nearest != null || (alone && archer && FindBird(null) != null));
			// From the Plains on, wild prey that isn't only for archers is hunted by a party (see HuntParty)
			bool party = (mayHunt && cityHunt && !Peaceful() && CanLeadParty(null));
			bool hunt = (solo || party);
			start = PerfLog.Next(PerfLog.FindGroup, "rolled: prey to hunt", start);
			float envoyTalk = ((envoy != null) ? (greetEnvoy ? GreetTalkWeight : EnvoyTalkWeight) : 0f);
			float talk = ((visitor != null) ? GreetTalkWeight : ((partner != null) ? TalkOdds.WeightFor(CityProfessions.Of(nview.GetZDO()), VillageDvergrSpeech.Is(humanoid)) : 0f));
			float pet = ((animal != null) ? PetWeight : 0f);
			float strong = (OutclassesVillage() ? StrongOutingBoost : 1f);
			float stock = ((store != null) ? StockWeight * strong : 0f);
			// While the chests hold too little food for the village to keep its foods up, getting more comes up far more often.
			// In a city that's only foraging and hunting, so it isn't counted for a viking that does neither
			bool foodLow = ((forage || hunt || !village.IsCity()) && FoodLow(village));
			start = PerfLog.Next(PerfLog.FindGroup, "rolled: the village's food", start);
			// Hunting only comes up more often with prey it hunts near that drops food, not for a bird or a greyling. The
			// prey found above mostly answers that, so there's another look only when it's food the village is short of and
			// the nearest prey drops none
			bool huntsFood = (foodLow && hunt && ((nearest != null && QuestLoot.DropsFood(Utils.GetPrefabName(nearest.gameObject))) || (nearest != null && FindPrey(archer, null, false, false, true) != null) || (party && CanLeadParty(null, true))));
			start = PerfLog.Next(PerfLog.FindGroup, "rolled: prey that drops food", start);
			float need = (foodLow ? FoodShortBoost : 1f);
			float gather = (forage ? ForageWeight * need * strong : 0f);
			float rest = (refresh ? RefreshWeight : 0f);
			float hunting = (hunt ? HuntWeight * (huntsFood ? need : 1f) * strong : 0f);
			// Short of food with no wild prey about that drops any for the village's hunters, it slaughters one of the
			// village's livestock, which its pen brings back - a city's Farmers and Farm Guards slaughter by its need for
			// lox meat instead (see FindCitySlaughterWork)
			bool slaughter = (foodLow && mayHunt && !village.IsCity() && !OtherDoing(SlaughteringKey) && !huntsFood && !WildFoodNear() && FindPrey(HasBow(humanoid), null, true, false, true) != null && !LeavesToNPC("Slaughter"));
			float butcher = (slaughter ? HuntWeight * need : 0f);
			start = PerfLog.Next(PerfLog.FindGroup, "rolled: livestock to slaughter", start);
			// A PC viking trains on one of the village's dummies now and then, rain or shine, while one stands free
			VillageTraining.Stand? dummy = FindTrainingDummy();
			float train = ((dummy != null) ? TrainWeight : 0f);
			start = PerfLog.Next(PerfLog.FindGroup, "rolled: a dummy to train on", start);
			// One viking at a time climbs one of the village's towers to look out from it a while
			float lookout = (FindLookout(raining, out Vector3 lookoutSpot) ? LookoutWeight : 0f);
			PerfLog.End(PerfLog.FindGroup, "rolled: a tower to look out from", start);
			float stroll = (raining ? 0f : StrollWeight);
			float roll = Random.value * (envoyTalk + talk + pet + stock + gather + rest + hunting + butcher + train + lookout + stroll + IdleWeight);
			// In place of a chat, petting an animal, looking out from a tower, strolling or standing about, a city's Jarl
			// makes a short delivery trip now and then
			float idleFrom = envoyTalk + talk + pet + stock + gather + rest + hunting + butcher + train;
			bool idles = (visitor == null && ((roll >= envoyTalk && roll < envoyTalk + talk + pet) || roll >= idleFrom));
			Job delivery = (idles ? FindJarlDelivery() : null);
			if (delivery != null)
			{
				return(delivery);
			}
			if (roll < envoyTalk)
			{
				return(TalkToEnvoy(envoy, greetEnvoy) ?? new IdleJob(this, Random.Range(IdleTimeMin, IdleTimeMax)));
			}
			roll -= envoyTalk;
			if (roll < talk)
			{
				TalkSession session = new TalkSession(this, partner, Random.Range(TalkTimeMin, TalkTimeMax));
				partner.JoinTalk(session);
				return(new TalkJob(this, session));
			}
			roll -= talk;
			if (roll < pet)
			{
				return(new PetJob(this, animal));
			}
			roll -= pet;
			if (roll < stock)
			{
				return(new StockJob(this, store));
			}
			roll -= stock;
			if (roll < gather)
			{
				return(new ForageJob(this));
			}
			roll -= gather;
			if (roll < rest)
			{
				return(new GatherJob(this, true));
			}
			roll -= rest;
			if (roll < hunting)
			{
				start = PerfLog.Start();
				Job led = (party ? LeadParty(null) : null);
				PerfLog.End(PerfLog.FindGroup, "rolled: leading a hunt", start);
				return(led ?? new HuntJob(this, archer, null, false));
			}
			roll -= hunting;
			if (roll < butcher)
			{
				return((WaitsForButcherKnife() ? null : new HuntJob(this, HasBow(humanoid), null, true)));
			}
			roll -= butcher;
			if (roll < train)
			{
				return(new TrainJob(this, dummy.Value));
			}
			roll -= train;
			if (roll < lookout)
			{
				return(new LookoutJob(this, lookoutSpot));
			}
			roll -= lookout;
			if (raining)
			{
				return(new IdleJob(this, Random.Range(IdleTimeMin, IdleTimeMax), true));
			}
			// It doesn't stand about inside a house by day, where it'd be in the way of the chests and the door - it
			// strolls out instead, as it does from a refinery's room, out of its sparks
			if (roll < stroll || village.InHouse(transform.position, 0f) || RefineryRooms.Inside(transform.position))
			{
				return(new StrollJob(this));
			}
			return(new IdleJob(this, Random.Range(IdleTimeMin, IdleTimeMax)));
		}

		/// <summary>
		/// Picks a city viking's wake-up job (see CITIES.md's Jobs) - eating its first meal while there's food enough to
		/// go around (see FoodToSpare), a PC viking filling its quiver, and restocking the day's food and its healing
		/// meads from its home's food chests (see CityRestock) - then leaving on a quest that's setting out, by the
		/// road or through a portal (see FindQuestWork), or else standing about at home until its work starts, a Farmer or
		/// the Weaver setting out in time to wait at a gate for it to open (see FindGateWaitWork), and a married or engaged
		/// couple having a morning chat once both are up (see FindCoupleChat)
		/// </summary>
		/// <returns>The job</returns>
		private Job FindWakeUpWork()
		{
			Job wakeUp = WakeUpJob();
			if (wakeUp != null)
			{
				return(wakeUp);
			}
			wakeUpDone = true;
			long start = PerfLog.Start();
			Job quest = FindQuestWork();
			start = PerfLog.Next(PerfLog.FindGroup, "wake-up: a quest", start);
			Job outing = quest ?? FindGateWaitWork() ?? FindCoupleChat(CoupleSpeech.Occasion.Morning);
			PerfLog.End(PerfLog.FindGroup, "wake-up: waiting at a gate and a couple's chat", start);
			return(outing ?? new IdleJob(this, Random.Range(IdleTimeMin, IdleTimeMax), true));
		}

		/// <summary>
		/// Picks the next of a city viking's wake-up jobs - eating a serving of a feast on the feast diet (see
		/// FindFeastEatWork), ahead of anything that could take its place, then the food it has of its own, then from a
		/// chest, filling its quiver and restocking from its home's food chests (see FindWakeUpWork)
		/// </summary>
		/// <returns>The job, or null once there's none left to do</returns>
		private Job WakeUpJob()
		{
			long start = PerfLog.Start();
			Job feast = FindFeastEatWork(true);
			start = PerfLog.Next(PerfLog.FindGroup, "wake-up: a feast", start);
			if (feast != null)
			{
				return(feast);
			}
			EatOwnInCity();
			Container pantry = null;
			if (Time.time >= eatAgainAt && (Wounded() || FoodToSpare()))
			{
				pantry = FindFoodChest(!Wounded());
				if (!Wounded())
				{
					NoteMealsWithout(pantry != null);
				}
			}
			start = PerfLog.Next(PerfLog.FindGroup, "wake-up: eating", start);
			if (pantry != null)
			{
				return(new EatJob(this, pantry, !Wounded()));
			}
			Container quiver = (Peaceful() ? null : FindArrowChest());
			start = PerfLog.Next(PerfLog.FindGroup, "wake-up: arrows in a chest", start);
			if (quiver != null)
			{
				return(new AmmoJob(this, quiver));
			}
			Container restock = FindRestockChest();
			PerfLog.End(PerfLog.FindGroup, "wake-up: restocking", start);
			return((restock != null) ? new RestockJob(this, restock) : null);
		}

		/// <summary>
		/// Finds the wake-up jobs a city viking still owes after its wake-up was cut short by a fight or an alarm (see
		/// CityActivity) - eating straight away, then the rest - before its other work. A Watch viking on watch takes its
		/// post first, eating first only when it's wounded or out of food (see WatchEatsFirst) and filling its quiver
		/// first only when it's short of arrows (see WatchFillsQuiverFirst), writing either to the log (see
		/// NoteWatchJobAhead), and fills its quiver and restocks once its watch is over (see wakeUpAfterWatch)
		/// </summary>
		/// <returns>The job, or null once none are owed or they wait for the watch to be over</returns>
		private Job FindOwedWakeUpWork()
		{
			if (!wakeUpOwed && !wakeUpAfterWatch)
			{
				return(null);
			}
			CityWatch.Role role = default(CityWatch.Role);
			bool onWatch = (CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.Watch && CityActivity() == CitySchedule.Activity.Work && CityWatch.RoleOf(village, nview.GetZDO(), out role));
			if (onWatch)
			{
				if (!wakeUpOwed)
				{
					return(null);
				}
				long start = PerfLog.Start();
				Job eat = WatchWakeUpEat();
				start = PerfLog.Next(PerfLog.FindGroup, "wake-up: eating before the watch", start);
				if (eat != null)
				{
					TestLog.Count("Watch wake-ups owed on watch, jobs before the post", "eating, wounded or out of food");
					NoteWatchJobAhead(eat, "eats first, owing its wake-up jobs, " + (Wounded() ? "wounded" : "out of food"), role);
					return(eat);
				}
				Job quiver = WatchWakeUpQuiver();
				PerfLog.End(PerfLog.FindGroup, "wake-up: arrows before the watch", start);
				if (quiver != null)
				{
					TestLog.Count("Watch wake-ups owed on watch, jobs before the post", "filling a quiver short of arrows");
					NoteWatchJobAhead(quiver, "fills its quiver first, owing its wake-up jobs, short of arrows", role);
					return(quiver);
				}
				wakeUpOwed = false;
				wakeUpAfterWatch = true;
				Plugin.Log.LogInfo("City: " + LogName() + " owes its wake-up jobs on watch, so it takes its post and fills its quiver and restocks once its watch is over");
				TestLog.Count("City", "Watch wake-up put off until after the watch");
				return(null);
			}
			Job wakeUp = WakeUpJob();
			if (wakeUp == null)
			{
				wakeUpOwed = false;
				wakeUpAfterWatch = false;
			}
			return(wakeUp);
		}

		/// <summary>
		/// Finds the meal a Watch viking owing its wake-up jobs on watch has before taking its post - the food it has of
		/// its own, where it stands, and then from a chest only when it's wounded or out of food (see WatchEatsFirst)
		/// </summary>
		/// <returns>The job, or null when it goes to its post without one</returns>
		private Job WatchWakeUpEat()
		{
			EatOwnInCity();
			bool wounded = Wounded();
			if (Time.time < eatAgainAt || body == null || !WatchEatsFirst(wounded, body.Food.Eating().Count > 0))
			{
				return(null);
			}
			Container pantry = FindFoodChest(!wounded);
			return(((pantry != null) ? new EatJob(this, pantry, !wounded) : null));
		}

		/// <summary>
		/// Works out whether a Watch viking owing its wake-up jobs on watch eats from a chest before taking its post -
		/// only when it's wounded or out of food
		/// </summary>
		/// <param name="wounded">Whether it's wounded (see Wounded)</param>
		/// <param name="fed">Whether it has any food in it</param>
		/// <returns>True when it does</returns>
		internal static bool WatchEatsFirst(bool wounded, bool fed)
		{
			return(wounded || !fed);
		}

		/// <summary>
		/// Finds the quiver filling a Watch viking owing its wake-up jobs on watch does before taking its post - only when
		/// it's short of arrows for its bow (see WatchFillsQuiverFirst)
		/// </summary>
		/// <returns>The job, or null when it goes to its post without one</returns>
		private Job WatchWakeUpQuiver()
		{
			string ammoType = (Peaceful() ? null : BowAmmo());
			if (ammoType == null || !WatchFillsQuiverFirst(OwnArrows(ammoType, out float _)))
			{
				return(null);
			}
			Container quiver = FindArrowChest();
			return(((quiver != null) ? new AmmoJob(this, quiver) : null));
		}

		/// <summary>
		/// Works out whether a Watch viking owing its wake-up jobs on watch fills its quiver before taking its post - only
		/// when it has fewer arrows for its bow than it needs (see QuiverImportant)
		/// </summary>
		/// <param name="arrows">How many arrows for its bow it has</param>
		/// <returns>True when it does</returns>
		internal static bool WatchFillsQuiverFirst(int arrows)
		{
			return(arrows < QuiverImportant);
		}

		/// <summary>
		/// The job a Watch viking on watch took ahead of its post (see NoteWatchJobAhead), or null while there's none,
		/// with what it was for the log and when it started, in Time.time seconds and as a fraction of the day
		/// </summary>
		private Job watchJobAhead;
		private string watchJobAheadWhat = "";
		private float watchJobAheadAt;
		private float watchJobAheadDay;

		/// <summary>
		/// Writes a gate guard's gate work to the log as a job taken ahead of its post (see WriteWatchJobAhead) when a
		/// Farmer working late outside the walls is out for it to go out with (see LateFarmerFor) - other gate work is
		/// part of its watch and isn't written
		/// </summary>
		/// <param name="gateWork">The gate work</param>
		private void NoteGateWorkAhead(Job gateWork)
		{
			if ((!TestLog.On && !Player.m_debugMode) || !CityWatch.RoleOf(village, nview.GetZDO(), out CityWatch.Role role))
			{
				return;
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			Character farmer = ((plan != null) ? LateFarmerFor(plan, role) : null);
			if (farmer != null)
			{
				WriteWatchJobAhead(gateWork, "works the gates first", role, farmer);
			}
		}

		/// <summary>
		/// Writes an owed wake-up job a Watch viking on watch takes ahead of its post (see FindOwedWakeUpWork) to the log
		/// (see WriteWatchJobAhead), with the Farmer working late outside the walls it would otherwise go out with, if
		/// any (see LateFarmerFor)
		/// </summary>
		/// <param name="job">The job</param>
		/// <param name="what">What it does and why, like "eats first, owing its wake-up jobs, wounded"</param>
		/// <param name="role">Its role on watch</param>
		private void NoteWatchJobAhead(Job job, string what, CityWatch.Role role)
		{
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			WriteWatchJobAhead(job, what, role, ((plan != null) ? LateFarmerFor(plan, role) : null));
		}

		/// <summary>
		/// Writes to the log, and counts, a job a Watch viking on watch takes ahead of its post, with the Farmer working
		/// late outside the walls it would otherwise go out with, and notes the job so its end is written with how long
		/// it took (see NoteWatchJobAheadEnded)
		/// </summary>
		/// <param name="job">The job</param>
		/// <param name="what">What it does and why, like "works the gates first"</param>
		/// <param name="role">Its role on watch</param>
		/// <param name="farmer">The Farmer out for it to go out with, or null</param>
		private void WriteWatchJobAhead(Job job, string what, CityWatch.Role role, Character farmer)
		{
			string escort = ((farmer != null) ? TestLog.Name(farmer, "F1") + " working late outside the walls, " + Utils.DistanceXZ(transform.position, farmer.transform.position).ToString("F0") + "m off, for it to go out with" : "no Farmer working late outside the walls for it to go out with");
			TestLog.Count("Watch jobs ahead of the post", what + ((farmer != null) ? ", a Farmer out for it" : ", no Farmer out for it"));
			Plugin.Log.LogInfo("City: " + TestLog.Name(humanoid, "F1") + ", on watch at " + role.Kind + " " + role.Index + ", " + what + " before going to its post (" + job.Describe() + "), with " + escort);
			watchJobAhead = job;
			watchJobAheadWhat = what;
			watchJobAheadAt = Time.time;
			watchJobAheadDay = ((EnvMan.instance != null) ? EnvMan.instance.GetDayFraction() : 0f);
		}

		/// <summary>
		/// Writes to the log, and counts, the end of a job a Watch viking on watch took ahead of its post (see
		/// WriteWatchJobAhead) - how long it took, in seconds and game minutes, and whether it finished or was cut short
		/// </summary>
		/// <param name="ending">The job ending</param>
		/// <param name="done">Whether it finished, rather than being cut short</param>
		private void NoteWatchJobAheadEnded(Job ending, bool done)
		{
			if (ending == null || ending != watchJobAhead)
			{
				return;
			}
			watchJobAhead = null;
			float minutes = ((EnvMan.instance != null) ? GameMinutesBetween(watchJobAheadDay, EnvMan.instance.GetDayFraction()) : 0f);
			TestLog.Count("Watch jobs ahead of the post, game minutes in all", watchJobAheadWhat, minutes);
			Plugin.Log.LogInfo("City: " + TestLog.Name(humanoid, "F1") + " " + (done ? "finished" : "stopped") + " the job it took on ahead of its post on watch after " + (Time.time - watchJobAheadAt).ToString("F0") + "s, " + minutes.ToString("F0") + " game minutes: it " + watchJobAheadWhat);
		}

		/// <summary>
		/// Works out how many game minutes passed between two times of day, going on past midnight when the second is
		/// earlier in the day than the first
		/// </summary>
		/// <param name="from">The first, as a fraction of the day</param>
		/// <param name="to">The second, as a fraction of the day</param>
		/// <returns>The minutes, from 0 up to a whole day's</returns>
		internal static float GameMinutesBetween(float from, float to)
		{
			float passed = to - from;
			if (passed < 0f)
			{
				passed += 1f;
			}
			return(passed * 24f * 60f);
		}

		/// <summary>
		/// What a viking does as day work to get food for a village short of it (see PickFoodWork)
		/// </summary>
		internal enum FoodWork
		{
			None,
			Hunt,
			Slaughter
		}

		/// <summary>
		/// Picks what a viking does to get food for its village - nothing when the chests hold food enough or it may not
		/// hunt, hunting wild prey near the village that drops food when it can go after some, or else slaughtering one
		/// of the village's livestock, only when no wild prey that drops food is about for any of the village's hunters
		/// </summary>
		/// <param name="foodLow">Whether the chests hold too little food for the vikings to keep their foods up</param>
		/// <param name="mayHunt">Whether the viking may hunt now - not wounded, with few enough of the village
		/// hunting</param>
		/// <param name="preyNear">Whether there's wild prey near that drops food that the viking itself hunts</param>
		/// <param name="wildFoodNear">Whether there's wild prey near that drops food for any of the village's
		/// hunters</param>
		/// <param name="livestock">Whether the village has livestock that drops food to slaughter</param>
		/// <returns>What it does</returns>
		internal static FoodWork PickFoodWork(bool foodLow, bool mayHunt, bool preyNear, bool wildFoodNear, bool livestock)
		{
			if (!foodLow || !mayHunt)
			{
				return(FoodWork.None);
			}
			if (preyNear)
			{
				return(FoodWork.Hunt);
			}
			return((!wildFoodNear && livestock) ? FoodWork.Slaughter : FoodWork.None);
		}

		/// <summary>
		/// Finds work getting food while the village's chests hold too little for its vikings to keep their foods up (see
		/// FoodLow), ahead of the village's upkeep - hunting wild prey near it that drops food, or slaughtering one of its
		/// livestock (see PickFoodWork). With neither, the viking goes on to the rest of its work, and getting food is
		/// left to the rolled jobs, which favor foraging and hunting while food is low
		/// </summary>
		/// <returns>The job, or null when there's food enough, the viking may not hunt, or there's nothing to hunt or
		/// slaughter</returns>
		private Job FindFoodWork()
		{
			// A city's Hunters go by its need for lox meat rather than its food level
			bool foodLow = (village.IsCity() ? CityHuntWanted() : FoodLow(village));
			bool mayHunt = (foodLow && !Wounded() && !OtherDoing(HuntingKey));
			bool archer = false;
			// An NPC viking never hunts wild prey, so it only ever slaughters livestock for food
			bool preyNear = (mayHunt && !Peaceful() && MayHunt(out archer) && FindPrey(archer, null, false, false, true) != null);
			bool wildFood = (mayHunt && !preyNear && WildFoodNear());
			// A city's Hunters never slaughter - its Farmers and Farm Guards do (see FindCitySlaughterWork)
			bool livestock = (mayHunt && !village.IsCity() && !preyNear && !wildFood && !OtherDoing(SlaughteringKey) && FindPrey(HasBow(humanoid), null, true, false, true) != null);
			FoodWork work = PickFoodWork(foodLow, mayHunt, preyNear, wildFood, livestock);
			if (work == FoodWork.Hunt)
			{
				return(new HuntJob(this, archer, null, false, null, true));
			}
			if (work == FoodWork.Slaughter && !LeavesToNPC("Slaughter") && !WaitsForButcherKnife())
			{
				return(new HuntJob(this, HasBow(humanoid), null, true));
			}
			return(null);
		}

		/// <summary>
		/// Checks whether the viking is a city's Farmer or Farm Guard in its work time, who waits at a gate while an enemy
		/// is near its farm and tends the fields ahead of the loot, and leaves the loot lying about to the rest of the city
		/// (see FindOwnWork)
		/// </summary>
		/// <returns>True when it is</returns>
		private bool FarmsFirst()
		{
			if (village == null || !village.IsCity() || !CityLets(CityChores.Chore.Farm))
			{
				return(false);
			}
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			return(profession == CityProfessions.Profession.Farmer || profession == CityProfessions.Profession.FarmGuard);
		}

		/// <summary>
		/// Finds work slaughtering one of a city's lox for a Farmer or Farm Guard - only while the city still needs lox
		/// meat (see CityFood.LoxMeatNeeded), however much other food it has
		/// </summary>
		/// <returns>The job, or null outside a city, when it has lox meat enough, or with no lox to slaughter</returns>
		private Job FindCitySlaughterWork()
		{
			if (village == null || !village.IsCity() || Wounded() || OtherDoing(HuntingKey) || OtherDoing(SlaughteringKey) || LeavesToNPC("Slaughter") || !CityFood.LoxMeatNeeded(village))
			{
				return(null);
			}
			bool archer = HasBow(humanoid);
			return(((FindPrey(archer, null, true, false, true) != null && !WaitsForButcherKnife()) ? new HuntJob(this, archer, null, true) : null));
		}

		/// <summary>
		/// Finds a chest for the viking to eat from at dusk or at night while it's up - wounded, as by day (see FindWork),
		/// or with food enough in the chests to go around, keeping its foods up so they last until dawn (see TopUpFor and
		/// FindTopUpChest).
		/// A city viking eats the food it has of its own first (see EatOwnInCity). It's only asked while the viking picks
		/// a job, never while it's in bed
		/// </summary>
		/// <returns>The job, or null when it doesn't eat now</returns>
		private Job FindNightEatWork()
		{
			if (Time.time < eatAgainAt || EatOwnInCity())
			{
				return(null);
			}
			if (Wounded())
			{
				Container pantry = FindFoodChest(false);
				if (pantry != null)
				{
					return(new EatJob(this, pantry, false));
				}
			}
			Container topUp = FindTopUpChest();
			NoteMealsWithout(topUp != null);
			if (topUp != null)
			{
				return(new EatJob(this, topUp, true));
			}
			return(null);
		}

		/// <summary>
		/// Finds work for the viking - its own (see FindOwnWork), or once that has run out, a job another mod added to come
		/// after it (see FindAddedWork), or for a city's PC viking the work of a needed profession it takes up for the day
		/// (see FindDayWork)
		/// </summary>
		/// <returns>The job, or null when there's nothing to do</returns>
		private Job FindWork()
		{
			LookAgainWaiting();
			Job own = FindOwnWork();
			long start = PerfLog.Start();
			if (own != null)
			{
				NoteMealPassedOver(own);
				NoteHoneyPutOff(own);
				PerfLog.End(PerfLog.FindGroup, "noting work put off", start);
				return(own);
			}
			Job added = FindAddedWork(VikingJobTime.AfterChores);
			start = PerfLog.Next(PerfLog.FindGroup, "jobs mods add, after the chores", start);
			if (added != null)
			{
				return(added);
			}
			Job day = FindDayWork();
			PerfLog.End(PerfLog.FindGroup, "day work", start);
			return(day);
		}

		/// <summary>
		/// Checks whether the viking has no more rest to get by a fire - it's rested, or for a PC or NPC Dvergr, whom
		/// resting only heals, it's no longer wounded
		/// </summary>
		/// <returns>True when it has none</returns>
		private bool RestDone()
		{
			return(IsDvergr() ? !Wounded() : body.Rest.IsRested());
		}

		/// <summary>
		/// Finds the eating and resting the viking does as its own work (see FindOwnWork) - a city viking first eating
		/// the day's food it restocked from home (see EatOwnInCity), then when it's wounded, eating from a chest and then
		/// resting by the fire until it's rested, then eating a serving of a city's feast (see FindFeastEatWork), then
		/// eating to keep its foods up while there's food enough to go around (see FindTopUpChest)
		/// </summary>
		/// <returns>The job, or null when it doesn't eat or rest now</returns>
		private Job FindEatWork()
		{
			// A city viking eats the day's food it restocked from home before going to a chest for more
			EatOwnInCity();
			if (Wounded())
			{
				Container pantry = ((Time.time >= eatAgainAt) ? FindFoodChest(false) : null);
				if (pantry != null)
				{
					return(new EatJob(this, pantry, false));
				}
				if (!RestDone() && Time.time >= restAgainAt && village.GatherFires().Count > 0)
				{
					return(new GatherJob(this, true));
				}
			}
			Job feast = FindFeastEatWork(false);
			if (feast != null)
			{
				return(feast);
			}
			// With food enough in the chests to go around, it keeps its foods up for the health they add, eating each
			// again once it has nearly run out, on the weakest food that does it good - otherwise the food is left for
			// the wounded
			if (Time.time >= eatAgainAt)
			{
				Container pantry = FindTopUpChest();
				NoteMealsWithout(pantry != null);
				if (pantry != null)
				{
					return(new EatJob(this, pantry, true));
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds the viking's own work, most needed first - leaving on a quest of its village it's on (see
		/// FindQuestWork), then when it's wounded, eating from a chest and then resting by the
		/// fire until it's rested, then eating to keep its foods up while there's food enough to go around (see
		/// FoodToSpare), then in freezing weather keeping warm by a lit fire, or inside its house when none is
		/// burning, until the weather clears, then with no hammer that works getting one (see FindHammerWork), then
		/// its own badly worn gear to repair, but for the first LootRushTime after a fight (see FindUrgentGearWork), then a
		/// missing piece of a pen's fence to build back (see FindPenFenceWork) - this and all the work that builds,
		/// repairs or takes down a piece only with a hammer that works (see HasHammer) - then for a city's PC viking a
		/// weapon it's missing (see FindCityWeaponWork), then for a city's Brewer not
		/// carrying loot a round of the beehives once one is ripe (see FindBrewerHoneyWork), then for a city's Farmer or
		/// Farm Guard in its work time waiting at a gate while an enemy is near its farm and then the fields to tend (see
		/// FarmsFirst), then putting away loot it already carries, then for a city's Maintenance Worker a delivery that
		/// can't wait (see FindDeliveryHelpWork), then loot lying around the village to put in a chest - which a city's
		/// Chef, Baker, Farmers and Farm Guards leave to others in their work time - then for a
		/// city's Chef a fetch from the farm for a Cookhouse chest that has run short (see FindFetchWork), then cooking
		/// the raw food it carries or the chests hold at a cooking station, then for a city's Baker short of flour the
		/// windmills to fill and empty (see BakerShortOfFlour), then a meal at the cauldron (see
		/// FindMealWork), then for a city's Brewer the fermenters, mead bases and a round of the beehives (see
		/// FindBrewerHoneyWork), then gear in the
		/// village's chests better than its own to take up, then for an archer arrows in a chest while it's missing a
		/// batch or better ones than its best, then while the village is short of food prey to hunt or livestock to
		/// slaughter for it (see FindFoodWork), then for a village's viking or a city's Forager a ripe beehive's honey (see
		/// FindRipeHoneyWork),
		/// then for a city's Woodcutter wood to carry to its shops (see FindWoodcutterShopWork), then for a Provider
		/// until the chests are well stocked its food work (see FindProviderWork), then a path for a house added for a
		/// player's bed (see FindPathWork), then a bridge to a place they'd swim to (see FindBridgeWork), then
		/// the nearest damaged piece of the village to repair, then
		/// its own gear to repair at the
		/// workbench, forge, black forge or galdr table when a piece of it has worn down to GearWornShare, then the
		/// village's bonfire or campfire to build back when it's been destroyed, which takes nothing, then a sitting log
		/// left by the village's old fire to take down for its wood, then the village's cart to take down an old one of,
		/// fetch back or build (see FindCartWork), then a boat lost on a quest to build back (see FindBoatWork), then another
		/// chest to build when the chests run low on room (see FindChestWork), then for a city's Maintenance Worker a
		/// refinery's gate to shut (see FindRefineryGateWork), a harbor's hurt, hungry valkyrie to feed (see
		/// FindValkyrieFeedWork) and a shield generator to fuel (see FindShieldFuelWork), then a missing piece to rebuild,
		/// then the fire
		/// to stack when it isn't full and no other viking is on it, then for a city's Maintenance Worker the city's trees
		/// that were cut down to plant again (see FindTreeWork), then arrows to craft at the workbench when it has a bow
		/// and is missing a batch, then a torch or a missing weapon to craft, then a weapon, armor or a shield better than
		/// its own to craft (see FindGearCraftWork), then a piece of its gear to upgrade, each when the village has
		/// everything it takes (see FindUpgradeWork) - a city's vikings only upgrade, leaving the new gear to the Smith
		/// (see FindSmithGoalGear and FindSmithSpareGear) - then the next step toward the village's goal - smelting or
		/// crafting what it takes, or foraging for its flint or stone (see FindGoalWork) - then the oven to fuel and barley
		/// or flax to grind or spin (see FindMillWork), then tools for the chests (see FindToolStockWork), then with Zombie
		/// Apocalypse a weapon of its own to line with silver (see FindLiningWork) and silver arrows to restock (see
		/// FindSilverArrowWork), then for anyone else who tends them the village's fields (see FindFarmWork), then its
		/// hungry hens to feed (see
		/// FindFeedWork), then beehives -
		/// leaving out work that needs wood for a while after it found none to gather, unless there's wood in the
		/// village's chests
		/// </summary>
		/// <returns>The job, or null when there's nothing to do</returns>
		private Job FindOwnWork()
		{
			// Trying a profession for the day (see FindDayWork), the viking has just looked for its own work and found
			// none, so only the profession's chores are looked for - its own work could only turn up now through the
			// profession's wider range, which isn't its own yet
			bool own = (dayWorkTrial == CityProfessions.Profession.None);
			mealPassedOver = false;
			// Carrying more than it can holds it back from everything else, so it lightens its load first
			if (own && body.IsEncumbered() && HeaviestSpare() != null)
			{
				return(new UnburdenJob(this));
			}
			// Each finder is timed for the test log's PerfLog, ending its section before the job it finds is returned
			long start = PerfLog.Start();
			// A quest setting out takes its vikings before any other work
			Job quest = (own ? FindQuestWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "quest", start);
			if (quest != null)
			{
				return(quest);
			}
			Job eat = (own ? FindEatWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "eating", start);
			if (eat != null)
			{
				return(eat);
			}
			// In freezing weather it keeps out of the cold, rather than working out in it until it freezes
			if (own && VikingWeather.FreezingFor(humanoid))
			{
				return(new GatherJob(this, false, true));
			}
			// With no hammer that works, it gets one ahead of the work that takes one
			Job hammer = (own ? FindHammerWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "hammer", start);
			if (hammer != null)
			{
				return(hammer);
			}
			// Badly worn gear is repaired ahead of the loot and the other chores, which a busy viking seldom gets to the end
			// of - but what a fight just left is cleared up first
			Job urgentGear = ((own && !AfterFight()) ? FindUrgentGearWork("its other work") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "urgent gear", start);
			if (urgentGear != null)
			{
				return(urgentGear);
			}
			// A gap in a pen's fence lets its animals out, so it's built back ahead of the loot and the other chores
			Job penFence = (CityLets(CityChores.Chore.PenFence) ? FindPenFenceWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "pen fence", start);
			if (penFence != null)
			{
				return(penFence);
			}
			// A city's PC viking missing a weapon gets one ahead of the loot and the other chores
			Job cityWeapon = (own ? FindCityWeaponWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "city weapon", start);
			if (cityWeapon != null)
			{
				return(cityWeapon);
			}
			Job addedFirst = (own ? FindAddedWork(VikingJobTime.BeforeChores) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "jobs mods add, before the chores", start);
			if (addedFirst != null)
			{
				return(addedFirst);
			}
			// A ripe beehive sends a city's Brewer round the hives ahead of the loot and the cooking, since a full hive makes
			// no more until its honey is taken - after putting away any loot it carries. On the Harvest Festival's morning any
			// round due comes first, so it's soon free to join the others
			Job ripeRound = ((CityLets(CityChores.Chore.Honey) && CarriedLoot() == null) ? FindBrewerHoneyWork(!FestivalHoneyOnly()) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "Brewer's ripe honey", start);
			if (ripeRound != null)
			{
				return(ripeRound);
			}
			// A city's Farmers and Farm Guards wait at a gate while an enemy is near their farm, then tend the fields, ahead
			// of the loot - the crops are on a clock, and what they carry is mostly what they plant with
			bool farmsFirst = (own && FarmsFirst());
			if (farmsFirst)
			{
				Job firstWait = FindFarmGateWait();
				start = PerfLog.Next(PerfLog.FindGroup, "waiting at a farm gate", start);
				if (firstWait != null)
				{
					return(firstWait);
				}
				Job firstFarm = NPCFirst(FindFarmWork(), "Farm");
				start = PerfLog.Next(PerfLog.FindGroup, "farm", start);
				if (firstFarm != null)
				{
					return(firstFarm);
				}
				// Then its first Farmer and Farm Guard go to its farm in the Meadows, when it has one
				Job trip = FindOutpostTrip();
				start = PerfLog.Next(PerfLog.FindGroup, "going to the Meadows farm", start);
				if (trip != null)
				{
					return(trip);
				}
			}
			// A city's Bakery with less than a batch of pies' worth of lox meat is stocked ahead of the loot lying about,
			// once the viking has put away any loot it carries (see FindBakeryStockWork)
			bool carrying = (CarriedLoot() != null);
			Job bakeryUrgent = ((!carrying && CityLets(CityChores.Chore.Sort)) ? FindBakeryStockWork(true) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "bakery stock urgent", start);
			if (bakeryUrgent != null)
			{
				return(bakeryUrgent);
			}
			// Then a city's Maintenance Worker delivers for a cook whose food can't wait for the loot and repairs to be done
			// (see CityDeliveries.ComesFirst)
			Job deliverFirst = ((!carrying && CityLets(CityChores.Chore.Deliver)) ? FindDeliveryHelpWork(true) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "delivery help first", start);
			if (deliverFirst != null)
			{
				return(deliverFirst);
			}
			// Loot comes ahead of cooking, so it doesn't lie about while the cooks are busy - done food on a station is
			// still taken off before it burns, by a viking at loot work too (see Idle), and raw meat picked up as loot goes
			// straight to a cooking station
			// The village's chores are left to an NPC viking with nothing better to do (see NPCFirst) - but loot a PC
			// viking already carries it puts away itself. A city's Chef and Baker leave the loot lying about to the rest of
			// the city in their work time, so their cooking comes first, and its Farmers and Farm Guards leave it too, so
			// their packs keep room for what they plant with. Each only puts away what it carries
			bool leavesLoot = (!carrying && village.IsCity() && (CityLets(CityChores.Chore.Cook) || farmsFirst));
			Job lootWork = ((own && !leavesLoot) ? FindLootWork(false) : null);
			if (!carrying)
			{
				lootWork = NPCFirst(lootWork, "Loot");
			}
			start = PerfLog.Next(PerfLog.FindGroup, "loot", start);
			if (lootWork != null)
			{
				return(lootWork);
			}
			// Home from a quest to a freezing biome, a city viking swaps the lox cape back for its own, and one with no
			// cape takes a linen one
			Job capeBack = (own ? FindCapeBackWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "cape back", start);
			if (capeBack != null)
			{
				return(capeBack);
			}
			// A city's Jarl with no Midsummer Crown, like one who took a dead Jarl's place, gets one from the wardrobe
			Job jarlCrown = (own ? FindJarlCrownWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "Jarl's crown", start);
			if (jarlCrown != null)
			{
				return(jarlCrown);
			}
			// A merchant is only in the village until the afternoon, so trading with them comes before the other chores
			Job trade = (CityLets(CityChores.Chore.Trade) ? NPCFirst(FindMerchantTradeWork(), "Trade") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "trade", start);
			if (trade != null)
			{
				return(trade);
			}
			// A city's Baker sets out a feast on any table without one while no one delivers for them
			Job feasts = ((CityLets(CityChores.Chore.Deliver) && CityFeasts.KeepsTray(CityProfessions.Of(nview.GetZDO()))) ? FindFeastServeWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "feasts", start);
			if (feasts != null)
			{
				return(feasts);
			}
			// A city's food and mead go out at the end of the deliverers' work, and whenever the chest one is delivered from
			// fills (see FindDeliveryWork)
			Job deliver = (CityLets(CityChores.Chore.Deliver) ? FindDeliveryWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "deliver", start);
			if (deliver != null)
			{
				return(deliver);
			}
			// A city's Chef fetches from the farm ahead of its cooking once a chest of what the Cookhouse cooks with has run
			// short, since the meals it makes while its food cooks come from the chests by its stations (see CookJob)
			Job shortFetch = ((CityLets(CityChores.Chore.Fetch) && CityLets(CityChores.Chore.Cook)) ? FindFetchWork(true) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "short fetch", start);
			if (shortFetch != null)
			{
				return(shortFetch);
			}
			Job cook = (CityLets(CityChores.Chore.Cook) ? NPCFirst(FindCookWork(), "Cook") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "cook", start);
			if (cook != null)
			{
				return(cook);
			}
			// A city's Baker short of flour for a craft of bread dough fills the windmills and takes out the flour they've
			// ground before making meals, so the bread doesn't wait on the Farmers' grinding
			Job flourRun = ((CityLets(CityChores.Chore.Mill) && BakerShortOfFlour()) ? NPCFirst(FindMillWork(true), "Mill") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "Baker's flour", start);
			if (flourRun != null)
			{
				return(flourRun);
			}
			// Then a meal at the cauldron, from what the chests hold
			bool makesMeals = CityLets(CityChores.Chore.Meal);
			Job meal = (makesMeals ? NPCFirst(FindMealWork(), "Meal") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "meal", start);
			if (meal != null)
			{
				return(meal);
			}
			// For the test log, a city's Chef or Baker going on to other work with no meal to make (see NoteMealPassedOver)
			mealPassedOver = (makesMeals && village != null && village.IsCity());
			// A city's Brewer keeps the Brewery's fermenters on their rotation, tapping the ready ones and setting the empty
			Job brew = (CityLets(CityChores.Chore.Brew) ? (FindBrewWork() ?? FindMeadBaseWork()) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "brew", start);
			if (brew != null)
			{
				return(brew);
			}
			// Then a round of the city's beehives, out on the farms too, once they hold a honey each on average or the honey
			// runs low
			Job honeyRound = (CityLets(CityChores.Chore.Honey) ? FindBrewerHoneyWork(false) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "Brewer's honey", start);
			if (honeyRound != null)
			{
				return(honeyRound);
			}
			// A city's Chef fetches what the Cookhouse cooks with from the farm, until its chests of it are full
			Job fetch = ((CityLets(CityChores.Chore.Fetch) && CityLets(CityChores.Chore.Cook)) ? FindFetchWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "fetch", start);
			if (fetch != null)
			{
				return(fetch);
			}
			// At the end of their shift or working late, a city's Farmers with nothing to do in the fields take the
			// livestock's pelts and trophies in from the Farmhouse
			Job drops = (CityLets(CityChores.Chore.FarmDrops) ? FindFarmDropsWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "farm drops", start);
			if (drops != null)
			{
				return(drops);
			}
			Container armory = ((carrying || !own) ? null : FindUpgradeChest());
			start = PerfLog.Next(PerfLog.FindGroup, "better gear in a chest", start);
			if (armory != null)
			{
				return(new UpgradeJob(this, armory));
			}
			// An NPC viking has no bow to fill a quiver for
			Container quiver = ((carrying || Peaceful() || !own) ? null : FindArrowChest());
			start = PerfLog.Next(PerfLog.FindGroup, "arrows in a chest", start);
			if (quiver != null)
			{
				return(new AmmoJob(this, quiver));
			}
			// Short of food, getting more comes ahead of the village's upkeep, so a village always being attacked and
			// repaired still gets meat. A city's Farmers and Farm Guards slaughter its lox while it needs lox meat
			Job food = (CityLets(CityChores.Chore.Food) ? FindFoodWork() : null) ?? (CityLets(CityChores.Chore.Butcher) ? FindCitySlaughterWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "food", start);
			if (food != null)
			{
				return(food);
			}
			// A village's vikings, and a city's Foragers while no Brewer sees to its beehives, take a ripe one's honey ahead
			// of the upkeep and of the chores of a profession taken up for the day, since a full hive makes no more until
			// it's taken
			Job honey = (CityLets(CityChores.Chore.Forage) ? FindRipeHoneyWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "ripe honey", start);
			if (honey != null)
			{
				return(honey);
			}
			// A city's Woodcutters carry wood to the shops running short of it, ahead of the chores of a profession taken up
			// for the day
			Job stockWood = (CityLets(CityChores.Chore.ShopWood) ? FindWoodcutterShopWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "city wood stocking", start);
			if (stockWood != null)
			{
				return(stockWood);
			}
			// A village's Providers go on getting food ahead of the upkeep until its chests are well stocked
			Job provide = (own ? FindProviderWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "provider", start);
			if (provide != null)
			{
				return(provide);
			}
			// A new house's path comes ahead of the village's upkeep - one viking at a time makes it, leaving the rest to
			// the upkeep - and waits out a thunderstorm, while light rain doesn't put it off
			if (!VikingWeather.Storming() && CityLets(CityChores.Chore.Paths))
			{
				Job paths = NPCFirst(FindPathWork(), "Paths");
				if (paths != null)
				{
					PerfLog.End(PerfLog.FindGroup, "paths", start);
					return(paths);
				}
			}
			start = PerfLog.Next(PerfLog.FindGroup, "paths", start);
			// A bridge comes ahead of the repairs waiting on it, and waits out a thunderstorm like a path
			Job bridge = (VikingWeather.Storming() ? null : NPCFirst(FindBridgeWork(), "Bridge"));
			start = PerfLog.Next(PerfLog.FindGroup, "bridges", start);
			if (bridge != null)
			{
				return(bridge);
			}
			// A city's shop nearly out of wood is stocked ahead of the repairs (see FindSortWork)
			Job shopWood = (CityLets(CityChores.Chore.Sort) ? FindSortWork(true) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "shop wood", start);
			if (shopWood != null)
			{
				return(shopWood);
			}
			Job repair = (CityLets(CityChores.Chore.Repair) ? FindRepairWork(true) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "repair", start);
			if (repair != null)
			{
				return(repair);
			}
			// In the Deep North, heavy snow on a piece wears it down, so it's cleared off once it builds up
			bool snowLeft = false;
			bool snow = (CityLets(CityChores.Chore.Snow) && HasHammer());
			foreach (WearNTear piece in (snow ? VillageSnow.Snowy(village, transform.position) : new List<WearNTear>()))
			{
				if (!snowLeft && LeavesToNPC("Snow"))
				{
					break;
				}
				snowLeft = true;
				ZNetView view = piece.m_nview;
				if (!Warded(piece.transform.position) && !HammerAvoided(view.GetZDO().m_uid) && ClaimWork(view.GetZDO().m_uid))
				{
					PerfLog.End(PerfLog.FindGroup, "snow", start);
					return(new SnowJob(this, piece, view.GetZDO().m_uid));
				}
			}
			// Then the deep snow on the village's ground, which slows whoever walks through it
			if (snow && VillageSnow.ClaimDeepSpot(village, transform.position, out Vector3 deep))
			{
				if (!Warded(deep) && !LeavesToNPC("Snow"))
				{
					PerfLog.End(PerfLog.FindGroup, "snow", start);
					return(new SnowGroundJob(this, deep));
				}
				VillageSnow.ReleaseDeepSpot(village, deep, false);
			}
			start = PerfLog.Next(PerfLog.FindGroup, "snow", start);
			// An NPC viking leaves every job that arms the village to the PC vikings
			bool peaceful = Peaceful();
			Job gear = (own ? FindGearWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "gear", start);
			if (gear != null)
			{
				return(gear);
			}
			// The village's fire is built back ahead of the rest, once what it's built from is at hand - what it dropped
			// as it broke, picked up from where it lay. A ward keeps the vikings from building in it, the same as it keeps
			// out players it doesn't permit
			if (CityLets(CityChores.Chore.Fire) && HasHammer() && village.FireMissing(out PieceRecord fireRecord) && !Warded(fireRecord.Position) && !LeavesToNPC("Fire") && HasRebuildNeeds(fireRecord) && ClaimWork(RecordKey(fireRecord)))
			{
				PerfLog.End(PerfLog.FindGroup, "fire", start);
				return(new RebuildJob(this, fireRecord, true));
			}
			start = PerfLog.Next(PerfLog.FindGroup, "fire", start);
			// The sitting logs left by an old fire come down for their core wood, which builds them around the new one
			foreach (Vector3 spot in ((CityLets(CityChores.Chore.TakeDown) && HasHammer()) ? VillageSeats.TakeDowns(village) : new List<Vector3>()))
			{
				ZNetView log = (Warded(spot) ? null : VillageSeats.StandingLog(spot));
				if (log != null && !LeavesToNPC("Logs") && ClaimWork(log.GetZDO().m_uid))
				{
					PerfLog.End(PerfLog.FindGroup, "sitting logs", start);
					return(new TakeDownJob(this, log));
				}
			}
			start = PerfLog.Next(PerfLog.FindGroup, "sitting logs", start);
			Job cart = (CityLets(CityChores.Chore.Cart) ? NPCFirst(FindCartWork(), "Cart") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "cart", start);
			if (cart != null)
			{
				return(cart);
			}
			Job boat = (CityLets(CityChores.Chore.Boats) ? NPCFirst(FindBoatWork(), "Boats") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "boats", start);
			if (boat != null)
			{
				return(boat);
			}
			Job chest = (CityLets(CityChores.Chore.Chests) ? NPCFirst(FindChestWork(), "Chests") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "chests", start);
			if (chest != null)
			{
				return(chest);
			}
			// A refinery's gate left open is shut ahead of the longer work, as its sparks fly out through it
			Job refineryGate = (CityLets(CityChores.Chore.RefineryGate) ? FindRefineryGateWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "refinery gate", start);
			if (refineryGate != null)
			{
				return(refineryGate);
			}
			// A harbor's hurt valkyrie doesn't heal while she's hungry, and stays out of the fight until she has
			Job feedValkyrie = (CityLets(CityChores.Chore.FeedValkyrie) ? FindValkyrieFeedWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "feed a valkyrie", start);
			if (feedValkyrie != null)
			{
				return(feedValkyrie);
			}
			// A city's fields under a dome that shrinks back from them are out in the heat
			Job fuelShield = (CityLets(CityChores.Chore.FuelShield) ? FindShieldFuelWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "fuel a shield generator", start);
			if (fuelShield != null)
			{
				return(fuelShield);
			}
			// A village with no axe makes one ahead of the work that would burn its wood. Stranded with too little wood
			// to make one, a village in the Meadows stocks its chests with the wood lying about until it has what a
			// stone axe takes, and anywhere else goes foraging for it (see VillageQuests.Choose). The chests are only looked
			// through for an axe by a viking that would take on one of those chores
			bool stocksWood = CityLets(CityChores.Chore.Stock);
			bool stocksTools = CityLets(CityChores.Chore.Tools);
			if ((stocksWood || stocksTools) && !HasAxe(village))
			{
				Job stock = ((stocksWood && Stranded(village)) ? NPCFirst(FindStrandedStockWork(), "Stock") : null);
				if (stock != null)
				{
					PerfLog.End(PerfLog.FindGroup, "axe", start);
					return(stock);
				}
				Job axe = (stocksTools ? NPCFirst(FindToolStockWork(), "Tools") : null);
				if (axe != null)
				{
					PerfLog.End(PerfLog.FindGroup, "axe", start);
					return(axe);
				}
			}
			start = PerfLog.Next(PerfLog.FindGroup, "axe", start);
			long woodStart = PerfLog.Start();
			bool woodWork = (CityLets(CityChores.Chore.Wood) || CarriesRebuildNeed());
			woodStart = PerfLog.Next(PerfLog.FindGroup, "wood: carried rebuild needs", woodStart);
			woodWork = (woodWork && (Time.time >= noWoodUntil || CarriedWood() > 0 || FindWoodChest() != null));
			PerfLog.End(PerfLog.FindGroup, "wood: wood in the chests", woodStart);
			if (woodWork)
			{
				// A viking carrying what a missing piece takes, like a barrel's hoop, builds it back itself, since no NPC
				// viking can use what it carries
				Job wooden = FindWoodWork();
				woodStart = PerfLog.Start();
				bool carriesNeed = CarriesRebuildNeed();
				PerfLog.End(PerfLog.FindGroup, "wood: carried rebuild needs", woodStart);
				if (!carriesNeed)
				{
					wooden = NPCFirst(wooden, "Wood");
				}
				if (wooden != null)
				{
					PerfLog.End(PerfLog.FindGroup, "wood", start);
					return(wooden);
				}
			}
			start = PerfLog.Next(PerfLog.FindGroup, "wood", start);
			// The village's lights are fueled and added along new paths, and the resin they burn hunted for when there's
			// none, which an NPC viking leaves to the PC vikings
			Job lights = (CityLets(CityChores.Chore.Lights) ? NPCFirst(FindLightWork(out string _), "Lights") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "lights", start);
			if (lights != null)
			{
				return(lights);
			}
			// Once the fires, lights and repairs are seen to, a city's Maintenance Worker sets out feasts on the tables
			// without one, then makes the cooks' deliveries that didn't come ahead of the loot (see FindDeliveryHelpWork)
			Job feastHelp = (CityLets(CityChores.Chore.Deliver) ? FindFeastServeWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "feasts", start);
			if (feastHelp != null)
			{
				return(feastHelp);
			}
			Job deliverHelp = (CityLets(CityChores.Chore.Deliver) ? FindDeliveryHelpWork(false) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "delivery help", start);
			if (deliverHelp != null)
			{
				return(deliverHelp);
			}
			// Then a city's windmills are emptied and their flour brought in for the Baker, then the Cookhouse's onions and
			// lox meat fetched from the farm, then the Bakery's lox meat stocked, then its chests sorted and its shops
			// stocked with wood
			Job flour = (CityLets(CityChores.Chore.Flour) ? FindFlourWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "flour", start);
			if (flour != null)
			{
				return(flour);
			}
			// A city's Maintenance Worker fetches what the Cookhouse cooks with from the farm whenever the city's Fetch order
			// for it is open, so the Chef's fetches wait less on its cooking
			Job farmFetch = ((CityLets(CityChores.Chore.Fetch) && !CityLets(CityChores.Chore.Cook)) ? FindFetchWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "farm fetch", start);
			if (farmFetch != null)
			{
				return(farmFetch);
			}
			// It stocks the Bakery's lox meat for the Baker's pies ahead of sorting the other chests
			Job bakeryStock = (CityLets(CityChores.Chore.Sort) ? FindBakeryStockWork(false) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "bakery stock", start);
			if (bakeryStock != null)
			{
				return(bakeryStock);
			}
			// It plants the city's trees that were cut down again before it sorts the rest
			Job trees = (CityLets(CityChores.Chore.Trees) ? FindTreeWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "trees", start);
			if (trees != null)
			{
				return(trees);
			}
			Job sort = (CityLets(CityChores.Chore.Sort) ? FindSortWork(false) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "sort", start);
			if (sort != null)
			{
				return(sort);
			}
			Job lightSupplies = ((peaceful || !CityLets(CityChores.Chore.LightSupplies)) ? null : FindLightSupplyWork());
			start = PerfLog.Next(PerfLog.FindGroup, "light supplies", start);
			if (lightSupplies != null)
			{
				return(lightSupplies);
			}
			Job arrows = ((peaceful || !own) ? null : FindArrowWork());
			start = PerfLog.Next(PerfLog.FindGroup, "arrows", start);
			if (arrows != null)
			{
				return(arrows);
			}
			// A city's Smith crafts the barracks' arrows, until its chest of them is full
			Job cityArrows = (CityLets(CityChores.Chore.Arrows) ? FindCityArrowWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "city arrows", start);
			if (cityArrows != null)
			{
				return(cityArrows);
			}
			// A city's Weaver crafts the lox capes, Midsummer Crowns, Celebratory Caps and linen capes the city keeps
			Job cityCraft = (CityLets(CityChores.Chore.Craft) ? FindCityCraftWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "city crafts", start);
			if (cityCraft != null)
			{
				return(cityCraft);
			}
			Job torch = (CityLets(CityChores.Chore.Torch) ? FindTorchWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "torch", start);
			if (torch != null)
			{
				return(torch);
			}
			// In a city, the Smith crafts the new gear (see FindSmithGoalGear), and a missing weapon has come first
			bool inCity = village.IsCity();
			Job sidearm = ((peaceful || inCity) ? null : FindSidearmWork());
			start = PerfLog.Next(PerfLog.FindGroup, "sidearm", start);
			if (sidearm != null)
			{
				return(sidearm);
			}
			// Better gear is crafted before what it would replace is upgraded
			Job better = ((peaceful || inCity) ? null : FindGearCraftWork());
			start = PerfLog.Next(PerfLog.FindGroup, "gear to craft", start);
			if (better != null)
			{
				return(better);
			}
			Job upgrade = ((peaceful || !own) ? null : FindUpgradeWork());
			start = PerfLog.Next(PerfLog.FindGroup, "upgrade", start);
			if (upgrade != null)
			{
				return(upgrade);
			}
			// A city's Smith crafts the new piece of gear the city's goal is, for a viking to take up from a chest
			Job goalGear = ((inCity && own && CityLets(CityChores.Chore.Goal)) ? FindSmithGoalGear() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "Smith's goal gear", start);
			if (goalGear != null)
			{
				return(goalGear);
			}
			// Then the next step toward the village's goal, and only after that the tools for its chests, so they never
			// take what the goal's gear needs
			Job goal = (CityLets(CityChores.Chore.Goal) ? NPCFirst(FindGoalWork(), "Goal") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "goal", start);
			if (goal != null)
			{
				return(goal);
			}
			Job mill = (CityLets(CityChores.Chore.Mill) ? NPCFirst(FindMillWork(), "Mill") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "mill", start);
			if (mill != null)
			{
				return(mill);
			}
			Job tools = (CityLets(CityChores.Chore.Tools) ? NPCFirst(FindToolStockWork(), "Tools") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "tools", start);
			if (tools != null)
			{
				return(tools);
			}
			// A city's Smith smelts the ore its chests hold and keeps its coal stocked, beyond what the goal needs
			Job citySmelt = (CityLets(CityChores.Chore.Smelt) ? FindCitySmeltWork() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "city smelting", start);
			if (citySmelt != null)
			{
				return(citySmelt);
			}
			// With nothing left to craft or smelt, they take the arrows they made to the barracks in one trip
			Job arrowTrip = (CityLets(CityChores.Chore.Arrows) ? FindArrowTrip(false) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "arrow trip", start);
			if (arrowTrip != null)
			{
				return(arrowTrip);
			}
			// Then new gear for the vikings, from what the city's chests can spare
			Job spareGear = ((inCity && own && CityLets(CityChores.Chore.Goal)) ? FindSmithSpareGear() : null);
			start = PerfLog.Next(PerfLog.FindGroup, "Smith's spare gear", start);
			if (spareGear != null)
			{
				return(spareGear);
			}
			Job lining = ((peaceful || !own) ? null : FindLiningWork());
			start = PerfLog.Next(PerfLog.FindGroup, "lining", start);
			if (lining != null)
			{
				return(lining);
			}
			Job silverArrows = ((peaceful || !CityLets(CityChores.Chore.SilverArrows)) ? null : FindSilverArrowWork());
			start = PerfLog.Next(PerfLog.FindGroup, "silver arrows", start);
			if (silverArrows != null)
			{
				return(silverArrows);
			}
			// The fields of anyone else who tends them - a village's vikings, a city's Weaver and those who took up Farmer
			// for the day - come last
			Job farm = ((CityLets(CityChores.Chore.Farm) && !farmsFirst) ? NPCFirst(FindFarmWork(), "Farm") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "farm", start);
			if (farm != null)
			{
				return(farm);
			}
			Job feed = (CityLets(CityChores.Chore.Feed) ? NPCFirst(FindFeedWork(), "Feed") : null);
			start = PerfLog.Next(PerfLog.FindGroup, "feed", start);
			if (feed != null)
			{
				return(feed);
			}
			// Beehives wait out a thunderstorm, while light rain doesn't put them off
			if (VikingWeather.Storming())
			{
				return(null);
			}
			Job hive = (CityLets(CityChores.Chore.Hive) ? NPCFirst(FindHiveWork(), "Hive") : null);
			PerfLog.End(PerfLog.FindGroup, "hive", start);
			if (hive != null)
			{
				return(hive);
			}
			return(null);
		}

		/// <summary>
		/// Finds a damaged piece of the village for the viking to repair with its hammer (see HasHammer), the nearest
		/// first, that it hasn't given up on
		/// reaching, no other viking is repairing and, in a city, its profession lets it walk to (see CityReaches), with
		/// no enemy near it that keeps the viking off it (see AvoidsWorkAt)
		/// </summary>
		/// <param name="npcFirst">True to leave the repairs to an NPC viking with nothing better to do (see LeavesToNPC)</param>
		/// <returns>The job, or null when there's nothing to repair</returns>
		private Job FindRepairWork(bool npcFirst)
		{
			if (!HasHammer())
			{
				return(null);
			}
			List<WearNTear> damaged = DamagedByDistance();
			if (damaged.Count == 0 || (npcFirst && LeavesToNPC("Repair")))
			{
				return(null);
			}
			foreach (WearNTear piece in damaged)
			{
				ZNetView view = ((piece != null) ? piece.m_nview : null);
				if (view != null && view.IsValid() && !HammerAvoided(view.GetZDO().m_uid) && CityReaches(piece.transform.position) && !AvoidsWorkAt(piece.transform.position) && ClaimWork(view.GetZDO().m_uid))
				{
					return(new RepairJob(this, piece, view.GetZDO().m_uid));
				}
			}
			return(null);
		}

		/// <summary>
		/// The village's damaged pieces, nearest the viking first, and the frame they were sorted on - kept for the
		/// frame, as a city viking looking for a profession for the day looks for repairs once for each it tries (see
		/// FindDayWork)
		/// </summary>
		private List<WearNTear> damagedByDistance = new List<WearNTear>();
		private int damagedByDistanceFrame = -1;

		/// <summary>
		/// Gives the village's damaged pieces (see VillageRecords.Damaged), nearest the viking first, worked out once a
		/// frame
		/// </summary>
		/// <returns>The pieces</returns>
		private List<WearNTear> DamagedByDistance()
		{
			if (damagedByDistanceFrame == Time.frameCount)
			{
				return(damagedByDistance);
			}
			damagedByDistanceFrame = Time.frameCount;
			damagedByDistance = VillageRecords.Damaged(village);
			if (damagedByDistance.Count > 1)
			{
				Vector3 from = transform.position;
				float[] distances = new float[damagedByDistance.Count];
				WearNTear[] pieces = damagedByDistance.ToArray();
				for (int i = 0; i < pieces.Length; i++)
				{
					distances[i] = Vector3.Distance(pieces[i].transform.position, from);
				}
				System.Array.Sort(distances, pieces);
				damagedByDistance = new List<WearNTear>(pieces);
			}
			return(damagedByDistance);
		}

		/// <summary>
		/// Finds a tool of the viking's own in its inventory - not carried for a chest or held for show
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>The tool, or null when it has none</returns>
		private ItemDrop.ItemData OwnTool(string prefab)
		{
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == prefab && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item)));
		}

		/// <summary>
		/// Takes a tool or weapon out of a chest the viking has reached as its own, to work or fight with - the one with
		/// the most durability left of those it wants, so a worn one put back waits for the rest
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="wanted">Which items it takes</param>
		/// <returns>The item, or null when the chest has none or the viking has no room for it</returns>
		private ItemDrop.ItemData TakeTool(Container chest, System.Predicate<ItemDrop.ItemData> wanted)
		{
			if (!OpenChest(chest))
			{
				return(null);
			}
			Inventory store = chest.GetInventory();
			ItemDrop.ItemData stored = null;
			foreach (ItemDrop.ItemData item in store.GetAllItems())
			{
				if (!VikingItems.IsCarried(item) && wanted(item) && (stored == null || item.m_durability > stored.m_durability))
				{
					stored = item;
				}
			}
			Inventory inventory = humanoid.GetInventory();
			Vector2i slot = inventory.FindEmptySlot(false);
			if (stored == null || slot.x < 0 || WeightRoom(stored) < 1)
			{
				return(null);
			}
			ItemDrop.ItemData tool = stored.Clone();
			tool.m_stack = 1;
			tool.m_equipped = false;
			tool.m_gridPos = slot;
			inventory.m_inventory.Add(tool);
			inventory.Changed();
			store.RemoveItem(stored, 1);
			chest.m_closeEffects.Create(chest.transform.position, chest.transform.rotation);
			return(tool);
		}

		/// <summary>
		/// Which of TakeTool's checks left a viking that reached a chest without the tool it was after
		/// </summary>
		internal enum ToolMiss
		{
			None,
			Unusable,
			NoneLeft,
			NoSlot,
			TooLaden
		}

		/// <summary>
		/// Works out which of TakeTool's checks leaves the viking without the tool, in the order TakeTool makes them -
		/// the chest no longer free to use, none left in it that isn't carried for a chest, no empty slot in the viking's
		/// inventory, or no room left in what it can carry
		/// </summary>
		/// <param name="usable">Whether the chest is free to use</param>
		/// <param name="inChest">How many of the tool the chest holds that aren't carried for a chest</param>
		/// <param name="emptySlot">Whether the viking's inventory has an empty slot</param>
		/// <param name="weightRoom">How many of the tool the viking can carry before it's as laden as it can be</param>
		/// <returns>The check, or None when it takes one</returns>
		internal static ToolMiss ToolMissFor(bool usable, int inChest, bool emptySlot, int weightRoom)
		{
			if (!usable)
			{
				return(ToolMiss.Unusable);
			}
			if (inChest <= 0)
			{
				return(ToolMiss.NoneLeft);
			}
			if (!emptySlot)
			{
				return(ToolMiss.NoSlot);
			}
			return((weightRoom < 1) ? ToolMiss.TooLaden : ToolMiss.None);
		}

		/// <summary>
		/// Names one of TakeTool's checks for the log and the totals
		/// </summary>
		/// <param name="miss">The check</param>
		/// <returns>Its name, like "none left in it"</returns>
		internal static string ToolMissName(ToolMiss miss)
		{
			switch (miss)
			{
				case ToolMiss.Unusable:
					return("the chest not free to use");
				case ToolMiss.NoneLeft:
					return("none left in it");
				case ToolMiss.NoSlot:
					return("no empty slot");
				case ToolMiss.TooLaden:
					return("too laden");
			}
			return("nothing wrong");
		}

		/// <summary>
		/// Counts the items in a chest a viking takes as a tool - those it wants that aren't carried for a chest - and
		/// those it wants that are
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="wanted">Which items it takes</param>
		/// <param name="carried">Set to how many it wants are carried for a chest</param>
		/// <returns>How many it could take</returns>
		private static int ToolsIn(Container chest, System.Predicate<ItemDrop.ItemData> wanted, out int carried)
		{
			carried = 0;
			int free = 0;
			if (chest == null || chest.GetInventory() == null)
			{
				return(0);
			}
			foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
			{
				if (!wanted(item))
				{
					continue;
				}
				if (VikingItems.IsCarried(item))
				{
					carried += item.m_stack;
				}
				else
				{
					free += item.m_stack;
				}
			}
			return(free);
		}

		/// <summary>
		/// Describes for the log why the viking took no tool from a chest it reached (see ToolMissFor) - with how many of
		/// it the chest held when the viking picked it, before it opened it, which loads what's in it, and now, how full
		/// and laden the viking is, and where it stands toward the spot to stand at to use the chest (see ChestStand),
		/// whether its path reaches that spot - counting which check failed and that way to the spot
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="wanted">Which items it takes</param>
		/// <param name="atPick">How many of them the chest held when the viking picked it, not carried for a chest</param>
		/// <param name="beforeOpen">How many it held just before the viking opened it</param>
		/// <param name="miss">Set to the check that failed</param>
		/// <returns>The description</returns>
		private string DescribeToolMiss(Container chest, System.Predicate<ItemDrop.ItemData> wanted, int atPick, int beforeOpen, out ToolMiss miss)
		{
			int free = ToolsIn(chest, wanted, out int carried);
			Inventory inventory = humanoid.GetInventory();
			bool emptySlot = (inventory.FindEmptySlot(false).x >= 0);
			ItemDrop.ItemData sample = ((chest != null) ? chest.GetInventory().GetAllItems().Find(wanted) : null);
			int weightRoom = ((sample != null) ? WeightRoom(sample) : int.MaxValue);
			miss = ToolMissFor(chest != null && Usable(chest), free, emptySlot, weightRoom);
			TestLog.Count("Tool chests reached with nothing taken, by why", ToolMissName(miss));
			string held = "the chest held " + atPick + " when it was picked, " + beforeOpen + " just before the viking opened it and " + free + " now, with " + carried + " more carried for a chest";
			string pack = inventory.m_inventory.Count + " of its " + (inventory.m_width * inventory.m_height) + " slots used, carrying " + inventory.GetTotalWeight().ToString("F0") + " of " + body.GetMaxCarryWeight().ToString("F0") + ((sample != null) ? ", the tool weighing " + sample.m_shared.m_weight.ToString("F1") : "");
			string spot = "no spot to stand at to use it";
			if (chest != null && ChestStand(chest, out Vector3 stand))
			{
				bool whole = (Pathfinding.instance != null && Pathfinding.instance.HavePath(transform.position, stand, Pathfinding.AgentType.Humanoid));
				TestLog.Count("Tool chests reached with nothing taken, by the way to the spot to use it", (whole ? "a whole path" : "no whole path"));
				spot = "its spot to use it at " + Coords.Of(stand, "F1") + ", " + Utils.DistanceXZ(transform.position, stand).ToString("F1") + "m from the viking's feet, with " + (whole ? "a" : "no") + " whole path from the viking to it, the viking " + (OffItsNavmesh() ? "off" : "on") + " its navmesh";
			}
			return(ToolMissName(miss) + " - " + held + "; " + pack + "; " + spot);
		}

		/// <summary>
		/// Puts a tool the viking worked with away - out of its hands, and carried for a chest, so it goes back in one
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		private void PutToolAway(string prefab)
		{
			ItemDrop.ItemData tool = OwnTool(prefab);
			if (tool == null)
			{
				return;
			}
			if (humanoid.IsItemEquiped(tool))
			{
				humanoid.UnequipItem(tool, false);
			}
			tool.m_customData[VikingItems.CarryKey] = CarryLoot;
			humanoid.GetInventory().Changed();
		}

		/// <summary>
		/// Checks whether the viking keeps a farm tool in its pack now rather than putting it back - a city viking whose
		/// profession keeps it (see CityTools.Keeps), in its work time
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>True when it does</returns>
		private bool KeepsFarmTool(string prefab)
		{
			if (village == null || !village.IsCity() || nview == null || !nview.IsValid() || IsTraveler())
			{
				return(false);
			}
			return(CityTools.Keeps(CityProfessions.Of(nview.GetZDO()), prefab) && CityActivity() == CitySchedule.Activity.Work);
		}

		/// <summary>
		/// Takes back as its own a tool the viking carries for a chest that isn't broken, like one it put away after its
		/// last job that no chest has taken yet, so it works with that one rather than fetching another
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>The tool, or null when it carries none for a chest</returns>
		private ItemDrop.ItemData ReclaimCarriedTool(string prefab)
		{
			ItemDrop.ItemData item = ToolCarriedForChest(prefab);
			if (item == null)
			{
				return(null);
			}
			item.m_customData.Remove(VikingItems.CarryKey);
			humanoid.GetInventory().Changed();
			TestLog.Count("Farm tools taken back from what the viking carried for a chest", prefab);
			return(item);
		}

		/// <summary>
		/// Finds a tool the viking carries for a chest that isn't broken - a broken one stays on its way to the chest
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>The tool, or null when it carries none for a chest</returns>
		private ItemDrop.ItemData ToolCarriedForChest(string prefab)
		{
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (IsCarriedFor(item, CarryLoot) && item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == prefab && (!item.m_shared.m_useDurability || item.m_durability > 0f))
				{
					return(item);
				}
			}
			return(null);
		}

		/// <summary>
		/// Puts away the farm tools a city viking kept through its workday (see KeepsFarmTool) once the workday is over,
		/// so they go back to a Farmhouse's chest - leaving them to the farm job it's at, which puts them away as it ends
		/// </summary>
		private void PutAwayKeptFarmTools()
		{
			if (job is FarmJob)
			{
				return;
			}
			bool cultivator = (OwnTool(CultivatorPrefab) != null);
			bool scythe = (OwnTool(ScythePrefab) != null);
			if (!cultivator && !scythe)
			{
				return;
			}
			PutToolAway(CultivatorPrefab);
			PutToolAway(ScythePrefab);
			string putAway = ((cultivator && scythe) ? "cultivator and scythe" : (cultivator ? "cultivator" : "scythe"));
			TestLog.Count("Workdays ended with farm tools put away", CityProfessions.Name(CityProfessions.Of(nview.GetZDO())));
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("City: " + LogName() + " puts away its " + putAway + " as its workday ends");
			}
		}
	}
}
