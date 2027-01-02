using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A raid on the village - noticing it, getting wary with weapons drawn, keeping guard, and saying farewell to
	/// fellows who leave
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether the viking is waiting for a corpse to rise, aiming at a bird or prey, ready for a raid on its
		/// village, sparring with a training dummy, guarding a Farmer working late (see EscortJob), taking out a wild
		/// beehive or a spawner (see WildHiveJob and SpawnerJob) or alert with a Dvergr envoy in a city's raid (see
		/// EnvoyInRaid), which keeps its weapon drawn
		/// </summary>
		/// <returns>True while it is</returns>
		public bool IsWary()
		{
			return(waitingFor != ZDOID.None || aimingBow || RaidReady() || sparring != null || job is EscortJob || job is WildHiveJob || job is SpawnerJob || EnvoyInRaid());
		}

		/// <summary>
		/// Checks whether the viking is ready for a raid on its village - one is on, and it has noticed it, awake
		/// </summary>
		/// <returns>True while it is</returns>
		private bool RaidReady()
		{
			return(active && raidNoticed && !inBed && !dulled && VillageRaids.On(village));
		}

		/// <summary>
		/// Has the viking notice a raid on its village, once it's awake - dropping what it's doing unless it's something
		/// that can't wait (see RaidCritical), so it keeps guard instead (see ChooseJob), with the night watch roaring
		/// the alarm that wakes the village at night, and a viking calling it out by day, or in a city the first PC viking
		/// to notice it roaring the alarm at any hour, at most every RaidCallInterval for each village - and forget it once
		/// the raid is over, noting when it started and ended (see raidStartedAt)
		/// </summary>
		private void UpdateRaid()
		{
			if (!VillageRaids.On(village))
			{
				// A viking still standing as a raid it fought through ends has come through it, which it cheers and toasts
				if (raidNoticed)
				{
					raidEndedAt = Time.time;
					NoteRaidArrows(false, false);
				}
				raidNoticed = false;
				return;
			}
			// An NPC viking asleep or resting is woken by a raid, so it gets up and shelters inside (see StaysUp)
			if (!raidNoticed && Peaceful() && (inBed || dulled))
			{
				WakeForDanger("a raid");
			}
			// One at the city's farm in the Meadows hears nothing of it until it's home
			if (raidNoticed || inBed || dulled || AtOutpost())
			{
				return;
			}
			raidNoticed = true;
			raidStartedAt = NetTime.Now();
			string name = VillageNames.Get(village);
			if (Peaceful())
			{
				// An NPC viking cries out that it's hiding rather than calling the village to arms
				if (!VillageDvergrSpeech.SayFirst(humanoid, DvergrMoment.Flee, VikingSpeech.CallTime, VikingSpeech.CallCull))
				{
					VikingSpeech.SayFirst(humanoid, NPCSpeech.Hide(name), VikingSpeech.CallTime, VikingSpeech.CallCull);
				}
			}
			else if (IsWatch() && (IsNight() || IsDusk()))
			{
				lastAlarm = Time.time;
				ai.StopMoving();
				VikingPoses.Roar(humanoid);
				SayToArms(VikingSpeech.RaidAlarm(name), VikingSpeech.AlarmTime, VikingSpeech.AlarmCull);
				VillageSignals.SendAlarm(village);
			}
			else if (village.IsCity() && !(lastRaidCall.TryGetValue(village.Zdo.m_uid, out float lastCityCall) && Time.time - lastCityCall < RaidCallInterval))
			{
				// A city keeps no night watch, and some of its vikings sleep by day, so the first to notice a raid wakes
				// the whole city at any hour
				lastRaidCall[village.Zdo.m_uid] = Time.time;
				lastAlarm = Time.time;
				ai.StopMoving();
				VikingPoses.Roar(humanoid);
				SayToArms(VikingSpeech.RaidAlarm(name), VikingSpeech.AlarmTime, VikingSpeech.AlarmCull);
				VillageSignals.SendAlarm(village);
			}
			else if (!(lastRaidCall.TryGetValue(village.Zdo.m_uid, out float last) && Time.time - last < RaidCallInterval))
			{
				lastRaidCall[village.Zdo.m_uid] = Time.time;
				SayToArms(VikingSpeech.RaidCall(name), VikingSpeech.CallTime, VikingSpeech.CallCull);
			}
			if (job != null && !RaidCritical())
			{
				Interrupt("a raid");
			}
		}

		/// <summary>
		/// Has the viking call the others up to fight - a PC Dvergr with its own line, and an NPC Dvergr crying out as it
		/// does when it flees (see VillageDvergrSpeech)
		/// </summary>
		/// <param name="line">What any other viking says</param>
		/// <param name="time">How long it shows, in seconds</param>
		/// <param name="cull">How far away it can be seen, in meters</param>
		private void SayToArms(string line, float time, float cull)
		{
			if (!VillageDvergrSpeech.SayFirst(humanoid, (Peaceful() ? DvergrMoment.Flee : DvergrMoment.ToArms), time, cull))
			{
				VikingSpeech.SayFirst(humanoid, line, time, cull);
			}
		}

		/// <summary>
		/// When the viking next looks through a raid for a food it carries to eat, in Time.time seconds
		/// </summary>
		private float nextRaidEat;

		/// <summary>
		/// Has a city's viking eat a food of its own that it carries as soon as one of its foods runs low in a raid (see
		/// CityRaid.EatsCarried and EatCarried) - where it is, whatever it's doing, looking every CityRaid.EatInterval. It
		/// looks even while it leaves the chests alone for having no food in them (see eatAgainAt)
		/// </summary>
		private void UpdateRaidEating()
		{
			if (!raidNoticed || Time.time < nextRaidEat || village == null || !CityRaid.EatsCarried(village.IsCity(), IsTraveler(), raidNoticed, inBed, humanoid.InAttack()))
			{
				return;
			}
			nextRaidEat = Time.time + CityRaid.EatInterval;
			EatCarried("Eaten from own food in a city", true, "eaten from own food");
		}

		/// <summary>
		/// When a city's vikings on this client last called the rest up for too few fighting, by its anchor's ZDO, and when
		/// the viking next counts who's fighting
		/// </summary>
		private static readonly Dictionary<ZDOID, float> lastTooFewCall = new Dictionary<ZDOID, float>();
		private float nextTooFewCheck;

		/// <summary>
		/// Has a city's PC viking fighting, outside a raid, call the city up once too few of its PC vikings are awake and
		/// fighting while others sleep - fewer than the enemies they're after take, by the viking's own weighing of each
		/// (see CityAlarm and HelpWanted) - waking them all. Slaughtering livestock isn't fighting (see AfterFoe), and one
		/// out past where its fellows would come (see BeyondCall), like outside the walls at night, calls nobody. Nor does
		/// a fight with an enemy outside the walls at night call or count (see InFightToCallFor), or one at the city's farm
		/// in the Meadows call
		/// </summary>
		private void UpdateTooFewFighting()
		{
			if (village == null || viking == null || !village.IsCity() || AtOutpost() || Time.time < nextTooFewCheck || !InFightToCallFor() || Peaceful() || inBed || dulled || VillageRaids.On(village) || BeyondCall())
			{
				return;
			}
			nextTooFewCheck = Time.time + CityAlarm.CheckInterval;
			if (lastTooFewCall.TryGetValue(village.Zdo.m_uid, out float last) && Time.time - last < CityAlarm.CallInterval)
			{
				return;
			}
			int fighting = 0;
			int asleep = 0;
			HashSet<Character> foes = new HashSet<Character>();
			foreach (VillageLife other in All)
			{
				if (other.village != village || !other.active || other.Peaceful())
				{
					continue;
				}
				if (other.inBed || other.dulled)
				{
					asleep++;
				}
				else if (other.InFightToCallFor())
				{
					fighting++;
					foes.Add(other.ai.m_targetCreature);
				}
			}
			// Weighing the enemies up is the costly part, and a fight that wouldn't call even short-handed needs none
			if (!CityAlarm.Calls(fighting, int.MaxValue, asleep))
			{
				return;
			}
			int needed = 0;
			foreach (Character foe in foes)
			{
				needed += HelpWanted(viking.FightersNeeded(foe));
			}
			if (!CityAlarm.Calls(fighting, needed, asleep))
			{
				return;
			}
			lastTooFewCall[village.Zdo.m_uid] = Time.time;
			lastAlarm = Time.time;
			Plugin.Log.LogInfo("City: " + LogName() + " calls the city up, with " + fighting + " fighting where " + foes.Count + " enemies take " + needed + ", and " + asleep + " asleep");
			SayToArms(LineMemory.ChooseFor(humanoid, CityAlarm.CallLines), VikingSpeech.AlarmTime, VikingSpeech.AlarmCull);
			VillageSignals.SendAlarm(village);
		}

		/// <summary>
		/// Checks whether the viking is in a fight its city's sleeping vikings could help in - after a foe (see AfterFoe)
		/// that isn't outside the walls at night, where those woken would leave it alone (see LeftOutsideAtNight). The
		/// guards on watch up on the walls and the Farm Guards working late, who do fight out there, are up already
		/// </summary>
		/// <returns>True when it is</returns>
		private bool InFightToCallFor()
		{
			return(AfterFoe() && !OutsideWallsAtNight(ai.m_targetCreature.transform.position));
		}

		/// <summary>
		/// When a viking woken by an alarm in its city shouts to wake the others, in Time.time seconds, or below 0 when it
		/// has nothing to shout (see OnAlarm)
		/// </summary>
		private float wokenShoutAt = -1f;

		/// <summary>
		/// Has a viking an alarm woke in its city shout to wake the others once its moment comes (see
		/// CityAlarm.WokenShoutSpread) - only a line over its head, which wakes nobody itself, so one shout never sets off
		/// another. An NPC viking that has noticed a raid has already cried out about it (see UpdateRaid)
		/// </summary>
		private void UpdateWokenShout()
		{
			if (wokenShoutAt < 0f || Time.time < wokenShoutAt)
			{
				return;
			}
			wokenShoutAt = -1f;
			if (Peaceful() && raidNoticed)
			{
				return;
			}
			string[] lines = (Peaceful() ? CityAlarm.NPCWokenLines : CityAlarm.WokenLines);
			SayToArms(LineMemory.ChooseFor(humanoid, lines), VikingSpeech.AlarmTime, VikingSpeech.AlarmCull);
		}

		/// <summary>
		/// Picks what the viking does through a raid on its village - keeping watch at night when it's the watch, taking
		/// done food off a cooking station, eating, or resting by the fire by day, while it's wounded, or else keeping
		/// guard. Resting by the fire ends at dusk (see GatherJob), so after dark a wounded viking keeps guard. An NPC
		/// viking shelters instead (see ShelterRaidJob), or in a city carries on with its work until it has to hide (see
		/// CityNPCRaidJob)
		/// </summary>
		/// <returns>The job, or null for a city's NPC viking that carries on with its work</returns>
		private Job RaidJob()
		{
			if (Peaceful())
			{
				// An Elsa in a city goes up on the walls to cast Icebolt at the raid rather than sheltering, and the city's
				// other NPC vikings carry on inside the walls until they have to hide
				Job wall = (body.CastsIce() ? CityRaidPost() : null);
				if (wall != null)
				{
					return(wall);
				}
				return((village != null && village.IsCity()) ? CityNPCRaidJob() : ShelterRaidJob());
			}
			if (IsNight() && IsWatch())
			{
				return(new WatchJob(this));
			}
			// The stations stand over the fire the village keeps guard around, so done food is taken off before it burns
			Job tend = FindTendWork(true, true);
			if (tend != null)
			{
				return(tend);
			}
			if (Wounded())
			{
				Container pantry = ((Time.time >= eatAgainAt) ? FindFoodChest(false) : null);
				if (pantry != null)
				{
					return(new EatJob(this, pantry, false));
				}
				if (!IsNight() && !IsDusk() && !RestDone() && Time.time >= restAgainAt && village.GatherFires().Count > 0)
				{
					return(new GatherJob(this, true));
				}
			}
			// A city's archer out of arrows fetches or crafts more, and the city's vikings hold the gate or go up on the
			// walls rather than gathering around the plaza's fire
			Job arrows = CityRaidArrows();
			if (arrows != null)
			{
				return(arrows);
			}
			Job cityPost = CityRaidPost();
			if (cityPost != null)
			{
				return(cityPost);
			}
			return(new GuardJob(this));
		}

		/// <summary>
		/// Checks whether the viking's job is one it keeps at through a raid - keeping guard, defending a city or keeping
		/// watch, eating or resting by the fire while it's wounded, or lightening its load
		/// </summary>
		/// <returns>True when it is</returns>
		private bool RaidCritical()
		{
			return(job is GuardJob || job is CityRaidJob || job is WatchJob || job is EatJob || job is UnburdenJob || (job is GatherJob gather && gather.Heals()));
		}

		/// <summary>
		/// LeavesCorpse as a delegate, kept since the viking looks for corpses at every AI update
		/// </summary>
		private System.Predicate<VillageHazards.Rising> leavesCorpse;

		/// <summary>
		/// Checks whether the viking leaves a corpse about to rise alone - one too far outside its village, or one
		/// enough of its fellows already stand ready by (see StandsReady)
		/// </summary>
		/// <remarks>
		/// Like LeavesToOthers, it only knows of the vikings this client runs
		/// </remarks>
		/// <param name="corpse">The corpse</param>
		/// <returns>True when it does</returns>
		private bool LeavesCorpse(VillageHazards.Rising corpse)
		{
			if (village.DistanceOutside(corpse.Position) > LeashRange)
			{
				return(true);
			}
			if (waitingFor == corpse.Id || corpse.KillerId == humanoid.GetZDOID())
			{
				return(false);
			}
			int ready = 0;
			foreach (VillageLife other in All)
			{
				if (other != this && other != null && other.active && other.waitingFor == corpse.Id && other.ai != null && other.ai.m_targetCreature == null && other.humanoid != null && !other.humanoid.IsDead() && other.nview != null && other.nview.IsOwner())
				{
					ready++;
				}
			}
			// Weighing the zombie up is the costly part, and too few to leave it to need no weighing
			if (ready < HelpLeast)
			{
				return(false);
			}
			return(!StandsReady(ready, ((viking != null) ? viking.FightersNeeded(ZNetScene.instance.GetPrefab(corpse.Prefab)) : 0)));
		}

		/// <summary>
		/// Checks whether another viking stands ready by a corpse about to rise - while fewer do than go after one enemy
		/// together (see HelpWanted), and always by one whose zombie can't be weighed up before it rises, like a fallen
		/// viking's
		/// </summary>
		/// <param name="ready">How many stand ready by it already</param>
		/// <param name="needed">How many it takes to fight its zombie, or 0 when that can't be told (see
		/// VikingCore.FightersNeeded)</param>
		/// <returns>True when it does</returns>
		internal static bool StandsReady(int ready, int needed)
		{
			return(needed <= 0 || ready < HelpWanted(needed));
		}

		/// <summary>
		/// Has the viking wait for a corpse near it to rise as a zombie, rather than go about its day, when it has
		/// nothing to fight, isn't resting and doesn't leave the corpse to others (see LeavesCorpse) - it walks up to the
		/// corpse, stands out of reach of what it rises as (see RiseStandOff) facing it, running back when it's nearer,
		/// and keeps its weapon drawn, saying farewell when it's the corpse of one of its village (see SayFarewell)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it waits, so its job is put off</returns>
		private bool UpdateWary(float dt)
		{
			// An NPC viking leaves a corpse about to rise to those who fight
			if ((job != null && job.Resting()) || Peaceful())
			{
				waitingFor = ZDOID.None;
				return(false);
			}
			if (leavesCorpse == null)
			{
				leavesCorpse = LeavesCorpse;
			}
			if (!VillageHazards.NearestRising(transform.position, WaryRange, out VillageHazards.Rising corpse, leavesCorpse))
			{
				waitingFor = ZDOID.None;
				return(false);
			}
			if (job != null || attachPoint != null)
			{
				Interrupt("a corpse about to rise");
			}
			bool killer = (corpse.KillerId == humanoid.GetZDOID());
			float near = RiseStandOff(corpse.Reach, false, killer);
			float far = near + WaitBand;
			float distance = Utils.DistanceXZ(transform.position, corpse.Position);
			if (waitingFor != corpse.Id)
			{
				LogWaitForRise(corpse, distance, near, killer);
			}
			waitingFor = corpse.Id;
			if (distance > far)
			{
				Go(dt, corpse.Position, (near + far) / 2f, false);
				moveFailed = false;
				return(true);
			}
			if (distance < near)
			{
				Vector3 away = transform.position - corpse.Position;
				away.y = 0f;
				mover = "backing away from a corpse";
				ai.MoveTowards(((away.sqrMagnitude < 0.01f) ? -transform.forward : away.normalized), true);
				return(true);
			}
			Face(corpse.Position);
			SayFarewell(corpse.Id);
			return(true);
		}

		/// <summary>
		/// Has the viking say farewell to one of its village whose corpse it stands ready by, about to rise - the first
		/// viking on this client to stand ready by it
		/// </summary>
		/// <param name="corpse">The corpse's ZDO</param>
		private void SayFarewell(ZDOID corpse)
		{
			if (farewelled.Contains(corpse))
			{
				return;
			}
			ZDO zdo = ((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(corpse) : null);
			if (!VillageFallen.IsOf(zdo, village))
			{
				return;
			}
			if (farewelled.Count >= CorpseMemory)
			{
				farewelled.Clear();
			}
			farewelled.Add(corpse);
			VikingSpeech.Chatter(humanoid, VikingSpeech.RisingFarewell(VikingNames.Get(zdo)), VikingSpeech.TalkTime);
		}

		/// <summary>
		/// Writes the viking starting to wait for a corpse to rise, once for each corpse it waits by
		/// </summary>
		/// <param name="corpse">The corpse</param>
		/// <param name="distance">How far the viking is from it, in meters</param>
		/// <param name="standOff">How far from it the viking stands (see RiseStandOff), in meters</param>
		/// <param name="killer">Whether the viking dealt its creature's killing blow</param>
		private void LogWaitForRise(VillageHazards.Rising corpse, float distance, float standOff, bool killer)
		{
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			string why = (killer ? "as its killer, which it goes after first" : "to strike once it's up");
			Plugin.Log.LogInfo("Rise: " + LogName() + " waits " + distance.ToString("F1") + "m from the corpse at " + Coords.Of(corpse.Position) + " about to rise as " + corpse.Prefab + " - its reach " + corpse.Reach.ToString("F1") + "m, so it keeps " + standOff.ToString("F1") + "-" + (standOff + WaitBand).ToString("F1") + "m off, " + why);
			TestLog.Count("Stood ready for the dead", "by a corpse about to rise, " + why);
		}
	}
}
