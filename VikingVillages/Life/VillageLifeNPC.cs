using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What an NPC viking does differently in its village - it keeps out of fights, running inside a house until the
	/// danger has passed and only fighting with its knife when it's caught, shelters indoors through a raid, woken from
	/// its bed by it or the night watch's alarm, leaves
	/// fighting work to the PC vikings, and is the first to take on the village's chores, which the PC vikings leave
	/// to an NPC viking with nothing better to do
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On an NPC viking, until when it's free to take on a chore - standing about, strolling, petting an animal or
		/// talking at home by day - in world ticks, noted for the village's PC vikings on any client (see LeavesToNPC)
		/// </summary>
		private static readonly int FreeKey = "kriona.VikingVillages.vikingFree".GetStableHashCode();

		/// <summary>
		/// How long an NPC viking's note that it's free lasts, and how often it's renewed while it stays free, in seconds
		/// </summary>
		private const float FreeHold = 12f;
		private const float FreeRenew = 5f;

		/// <summary>
		/// How long a PC viking leaves a chore to a free NPC viking before taking it on itself, in case the NPC viking
		/// can't get to it, and how long a chore has to go unseen for that wait to start over, in seconds
		/// </summary>
		internal const float DeferLimit = 15f;
		internal const float DeferGap = 10f;

		/// <summary>
		/// How long an NPC viking woken by danger stays up after the danger has passed, and how far past the village's
		/// edge an enemy keeps it up, in seconds and meters
		/// </summary>
		internal const float WokenLinger = 20f;
		private const float WokenReach = 10f;

		/// <summary>
		/// Until when an NPC viking woken by a raid or the night watch's alarm stays up inside, in Time.time seconds (see
		/// StaysUp)
		/// </summary>
		private float wokenUntil;

		/// <summary>
		/// What last woke an NPC viking for danger, and the creature near its village last noted keeping it up, so each is
		/// written to the test log once (see NoteKeptUp)
		/// </summary>
		private string wokenBy = "";
		private ZDOID keptUpBy = ZDOID.None;

		/// <summary>
		/// How long an NPC viking stays inside after the danger it ran from has passed, how long it has to be hit without
		/// getting any farther away to be caught, how much farther it has to get in that time, and how long it fights back
		/// once caught after it was last hit, in seconds and meters
		/// </summary>
		internal const float ShelterLinger = 12f;
		internal const float CornerTime = 3f;
		internal const float CornerGain = 1f;
		internal const float PunchTime = 3f;

		/// <summary>
		/// How often a sheltering NPC viking that's after no enemy looks for a threat in its village, in seconds (see
		/// UpdateShelterThreat)
		/// </summary>
		private const float ShelterCheckInterval = 1f;

		/// <summary>
		/// How near an enemy has to be to an NPC viking that can't get away for it to fight back, in meters
		/// </summary>
		private const float StuckFightRange = 4f;

		/// <summary>
		/// When the viking last noted it's free (see UpdateFree), and whether it was free then
		/// </summary>
		private float nextFreeNote;
		private bool notedFree;

		/// <summary>
		/// For each chore the viking has left to an NPC viking, when it first and last found it waiting (see Defers)
		/// </summary>
		private readonly Dictionary<string, KeyValuePair<float, float>> deferred = new Dictionary<string, KeyValuePair<float, float>>();

		/// <summary>
		/// Whether the viking is sheltering - an NPC viking from danger, a PC viking taking cover from a tough monster (see
		/// UpdateCover) - until when an NPC viking stays inside once the danger has gone, where it shelters, and since
		/// when, how far from its enemy and whether it was hit while it tried to get away, and until when it fights back
		/// once caught, in Time.time seconds and meters
		/// </summary>
		private bool sheltering;
		private float shelterUntil;
		private Vector3 shelterSpot;
		private bool hasShelterSpot;
		private float escapeSince;
		private float escapeFrom;
		private float corneredUntil;

		/// <summary>
		/// When a sheltering NPC viking next looks for a threat in its village, in Time.time seconds, and whether one has
		/// kept it inside since it started sheltering, so that's written to the test log once (see UpdateShelterThreat)
		/// </summary>
		private float nextShelterCheck;
		private bool shelterHeld;

		/// <summary>
		/// What a sheltering viking does with its AI's update (see MoveToShelter)
		/// </summary>
		private enum ShelterMove
		{
			None,
			Handled,
			Fight
		}

		/// <summary>
		/// Checks whether the viking is an NPC viking, a peaceful villager who keeps out of fights
		/// </summary>
		/// <returns>True when it is</returns>
		public bool Peaceful()
		{
			return(humanoid != null && VikingCore.IsNPCViking(humanoid));
		}

		/// <summary>
		/// Checks whether the viking is a PC or NPC Dvergr, who keeps the gear it came with, needs no light, eats only to
		/// heal and never kisses, trains, marries or dresses up
		/// </summary>
		/// <returns>True when it is</returns>
		public bool IsDvergr()
		{
			return(humanoid != null && VikingCore.IsVillageDvergr(humanoid));
		}

		/// <summary>
		/// Notes on an NPC viking whether it's free to take on a chore - by day, at home in its village, not wounded nor
		/// staying up inside or sheltering from danger (see StayingUp), standing about, strolling, petting an animal,
		/// keeping a lookout or talking - renewed every FreeRenew seconds while it is, on its owner
		/// </summary>
		private void UpdateFree()
		{
			if (!Peaceful() || nview == null || !nview.IsValid() || !nview.IsOwner())
			{
				return;
			}
			bool idle = (job is IdleJob || job is StrollJob || job is PetJob || job is LookoutJob || AtIdleAddedJob() || job is TalkJob);
			bool free = (idle && !IsNight() && !IsDusk() && village != null && village.Contains(transform.position) && !Wounded() && !StayingUp());
			if (free == notedFree && (!free || Time.time < nextFreeNote))
			{
				return;
			}
			notedFree = free;
			nextFreeNote = Time.time + FreeRenew;
			nview.GetZDO().Set(FreeKey, (free ? NetTime.Now() + NetTime.Ticks(FreeHold) : 0L));
		}

		/// <summary>
		/// Checks whether any of the village's NPC vikings is free to take on a chore, on any client (see UpdateFree)
		/// </summary>
		/// <returns>True when one is</returns>
		private bool FreeNPCHome()
		{
			long now = NetTime.Now();
			return(village.Vikings().Exists((Character other) => other != humanoid && VikingCore.IsNPCViking(other) && other.m_nview != null && other.m_nview.IsValid() && other.m_nview.GetZDO().GetLong(FreeKey) > now));
		}

		/// <summary>
		/// Checks whether a PC viking leaves a chore it found to one of its village's NPC vikings - while one is free to
		/// take it on (see FreeNPCHome), for up to DeferLimit seconds after it first found the chore waiting, so a chore
		/// the NPC vikings can't get to is still done. A Provider leaves none of the food chores (see ProvidesChore)
		/// </summary>
		/// <param name="chore">The chore's name, like "Cook" (see NPCFirst)</param>
		/// <returns>True when it leaves it</returns>
		private bool LeavesToNPC(string chore)
		{
			// A city's chores go by profession (see CityChores), so none is left to another
			if (Peaceful() || village == null || village.IsCity())
			{
				return(false);
			}
			// A Provider sees to the village's food itself (see ProviderChores)
			if (ProvidesChore(chore))
			{
				deferred.Remove(chore);
				return(false);
			}
			if (!FreeNPCHome())
			{
				deferred.Remove(chore);
				return(false);
			}
			float first = -1f;
			float last = -1f;
			if (deferred.TryGetValue(chore, out KeyValuePair<float, float> seen))
			{
				first = seen.Key;
				last = seen.Value;
			}
			bool defers = Defers(ref first, ref last, Time.time);
			deferred[chore] = new KeyValuePair<float, float>(first, last);
			return(defers);
		}

		/// <summary>
		/// Works out whether a PC viking still leaves a chore it found waiting to an NPC viking - for DeferLimit seconds
		/// from when it first found it, starting over once the chore has gone unseen for DeferGap
		/// </summary>
		/// <param name="first">When it first found the chore waiting, or below 0 for never, updated here</param>
		/// <param name="last">When it last found it, or below 0 for never, updated here to now</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True while it still leaves it</returns>
		internal static bool Defers(ref float first, ref float last, float now)
		{
			return(Defers(ref first, ref last, now, DeferLimit, DeferGap));
		}

		/// <summary>
		/// Works out whether a viking still holds off from something it found waiting - for a limit from when it first
		/// found it, starting over once it has gone unseen for a gap
		/// </summary>
		/// <param name="first">When it first found it waiting, or below 0 for never, updated here</param>
		/// <param name="last">When it last found it, or below 0 for never, updated here to now</param>
		/// <param name="now">The time now, in seconds</param>
		/// <param name="limit">How long it holds off, in seconds</param>
		/// <param name="gap">How long it goes unseen before the wait starts over, in seconds</param>
		/// <returns>True while it still holds off</returns>
		internal static bool Defers(ref float first, ref float last, float now, float limit, float gap)
		{
			if (first < 0f || last < 0f || now - last > gap)
			{
				first = now;
			}
			last = now;
			return(now - first < limit);
		}

		/// <summary>
		/// Leaves a chore a PC viking found to the village's NPC vikings while one is free (see LeavesToNPC) - letting go
		/// of what the job claimed. The chores are looting, trading with a wandering trader, cooking and cauldron meals,
		/// paths, bridges to places across the water, repairs, clearing snow, rebuilding and stacking the fire and the
		/// village, fueling and adding lights, taking down sitting logs, the cart, boats lost on quests, more chests,
		/// fueling and filling smelters and crafting for the village's goal, grinding, spinning and fueling the oven,
		/// stocking tools, tending the fields, feeding the hens and building beehives, and among the rolled jobs,
		/// stocking the chests with wood, foraging and slaughtering livestock
		/// </summary>
		/// <param name="found">The job, or null</param>
		/// <param name="chore">The chore's name</param>
		/// <returns>The job, or null when there was none or it's left to an NPC viking</returns>
		private Job NPCFirst(Job found, string chore)
		{
			if (found == null || !LeavesToNPC(chore))
			{
				return(found);
			}
			found.End();
			found.ReleaseClaims();
			return(null);
		}

		/// <summary>
		/// Wakes an NPC viking for danger - a raid on its village, or the night watch's alarm - getting it up from its bed
		/// or seat, so it stays up inside until the danger has passed (see StaysUp)
		/// </summary>
		/// <param name="why">What woke it, for the test log</param>
		private void WakeForDanger(string why)
		{
			Interrupt(why);
			SetDulled(false);
			wokenUntil = Time.time + WokenLinger;
			wokenBy = why;
			keptUpBy = ZDOID.None;
		}

		/// <summary>
		/// Checks whether an NPC viking woken by danger stays up - until WokenLinger seconds after the raid is over and no
		/// creature within WokenReach of the village keeps it up (see FindWokenThreat)
		/// </summary>
		/// <returns>True while it does</returns>
		private bool StaysUp()
		{
			if (Time.time >= wokenUntil || village == null)
			{
				return(false);
			}
			if (VillageRaids.On(village))
			{
				wokenUntil = Time.time + WokenLinger;
				return(true);
			}
			Character enemy = FindWokenThreat();
			if (enemy != null)
			{
				wokenUntil = Time.time + WokenLinger;
				NoteKeptUp(enemy);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether an NPC viking is staying up inside after being woken by danger (see StaysUp), or sheltering from
		/// it, so it isn't free to talk or take on a chore
		/// </summary>
		/// <returns>True while it is</returns>
		private bool StayingUp()
		{
			return(Peaceful() && (sheltering || Time.time < wokenUntil));
		}

		/// <summary>
		/// Finds a hostile creature within WokenReach of the village that keeps an NPC viking woken by danger up (see
		/// KeepsUp), or a sheltering one inside (see UpdateShelterThreat) - in a city one inside its walls that fights back
		/// (see FightsBack), and elsewhere one that's a threat the way it is for a PC viking (see IsThreat) - but never the
		/// village's livestock (see Threatens)
		/// </summary>
		/// <returns>The creature, or null when there's none</returns>
		private Character FindWokenThreat()
		{
			bool city = village.IsCity();
			foreach (Character enemy in village.FindEnemies(WokenReach))
			{
				if (!Threatens(enemy))
				{
					continue;
				}
				bool insideWalls = (city && CityBounds.Inside(village, enemy.transform.position) && FightsBack(enemy));
				bool threat = (!city && IsThreat(enemy));
				if (KeepsUp(city, insideWalls, threat))
				{
					return(enemy);
				}
			}
			return(null);
		}

		/// <summary>
		/// Works out whether a hostile creature near the village keeps an NPC viking woken by danger up - in a city only
		/// one inside its walls, as through a raid a city's NPC vikings carry on with their work until an enemy is inside
		/// them, and elsewhere one that's a threat
		/// </summary>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="insideWalls">Whether the creature is inside the city's walls</param>
		/// <param name="threat">Whether the creature is a threat (see IsThreat)</param>
		/// <returns>True when it keeps the viking up</returns>
		internal static bool KeepsUp(bool city, bool insideWalls, bool threat)
		{
			return(city ? insideWalls : threat);
		}

		/// <summary>
		/// Writes to the test log the creature near the village that keeps an NPC viking woken by danger up (see StaysUp)
		/// - what it is, where, how far outside the village, whether it's alerted and who it's after - once for each
		/// creature, so what keeps it up at night can be found
		/// </summary>
		/// <param name="enemy">The creature</param>
		private void NoteKeptUp(Character enemy)
		{
			ZDOID id = enemy.GetZDOID();
			if (id == keptUpBy)
			{
				return;
			}
			keptUpBy = id;
			string kind = Utils.GetPrefabName(enemy.gameObject);
			TestLog.Count("NPC vikings", "kept up by a creature near the village");
			TestLog.Count("Kept up, by creature", kind);
			if (TestLog.On || Player.m_debugMode)
			{
				BaseAI enemyAi = enemy.GetBaseAI();
				bool alerted = (enemyAi != null && enemyAi.IsAlerted());
				Character target = ((enemyAi != null) ? enemyAi.GetTargetCreature() : null);
				Vector3 position = enemy.transform.position;
				Plugin.Log.LogInfo("Stay up: " + TestLog.Name(humanoid, "F1") + ", woken by " + ((wokenBy.Length > 0) ? wokenBy : "nothing noted") + ", stays up inside for " + kind + " at " + Coords.Of(position, "F1") + ", " + village.DistanceOutside(position).ToString("F1") + "m outside the village and " + Utils.DistanceXZ(position, transform.position).ToString("F1") + "m from the viking, faction " + enemy.GetFaction() + ", " + (alerted ? "alerted" : "not alerted") + ", " + ((target != null) ? "after " + TestLog.Name(target, "F1") : "after no one") + (IsNight() ? ", at night" : ""));
			}
		}

		/// <summary>
		/// Has an NPC viking woken by danger stand inside its house, clear of the doors, rather than going back to bed
		/// </summary>
		/// <returns>The job</returns>
		private Job StayUpJob()
		{
			return(new IdleJob(this, Random.Range(IdleTimeMin, IdleTimeMax), true));
		}

		/// <summary>
		/// Picks what an NPC viking does through a raid on its village - taking done food off a cooking station, eating
		/// while it's wounded, or else standing inside its house, clear of the doors, by day or night
		/// </summary>
		/// <returns>The job</returns>
		private Job ShelterRaidJob()
		{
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
			}
			return(StayUpJob());
		}

		/// <summary>
		/// Checks whether an enemy the NPC viking's AI is after is a danger to run from - not the village's livestock or an
		/// animal it's slaughtering
		/// </summary>
		/// <param name="enemy">The enemy, or null</param>
		/// <returns>True when it is</returns>
		private bool Threatens(Character enemy)
		{
			if (enemy == null || enemy.IsDead() || FarmSpawns.IsLivestock(enemy))
			{
				return(false);
			}
			return(!(job is HuntJob hunt && hunt.Allows(enemy)));
		}

		/// <summary>
		/// Checks whether the viking is a city's NPC viking that carries on with its work with an enemy about, as the
		/// viking is inside the walls, or up on them, and the enemy is outside them (see CarriesOnInside) - by day or
		/// night, through a raid or not
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it does</returns>
		private bool CarriesOnDespite(Character enemy)
		{
			if (village == null || !village.IsCity() || !Peaceful() || !Threatens(enemy))
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			return(plan != null && CarriesOnInside(!StandsOutsideWalls(plan), CityBounds.Inside(village, enemy.transform.position), ai.m_timeSinceHurt));
		}

		/// <summary>
		/// Works out whether a city's NPC viking carries on with its work with an enemy about - inside the walls with the
		/// enemy outside them, unless it was hurt in the last AttackedTime seconds, so it runs from one that reaches it
		/// from outside, like an archer
		/// </summary>
		/// <param name="insideWalls">Whether the viking is inside the city's walls, or up on them</param>
		/// <param name="enemyInside">Whether the enemy is inside the walls, or flying over the ground there</param>
		/// <param name="sinceHurt">Seconds since the viking was last hurt</param>
		/// <returns>True when it carries on</returns>
		internal static bool CarriesOnInside(bool insideWalls, bool enemyInside, float sinceHurt)
		{
			return(insideWalls && !enemyInside && sinceHurt >= AttackedTime);
		}

		/// <summary>
		/// Has an NPC viking keep out of a fight - with an enemy after it or near, or hurt a moment ago, it drops what it's
		/// doing, shouts for help and runs inside its house, or the nearest standing house of its village, and stays there
		/// until ShelterLinger seconds after the danger has passed, with no threat left in its village (see
		/// UpdateShelterThreat). Inside a city's walls it never has an enemy outside them for a target while it carries on
		/// with its work (see CarriesOnDespite and LeashTarget). One hit for
		/// CornerTime seconds without getting CornerGain meters farther from its enemy, or that can't get away with the
		/// enemy close, is caught, and fights back with its knife, or its fists without one, until PunchTime seconds after
		/// it was last hit
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy its AI is after, or null</param>
		/// <returns>What it does with the update</returns>
		private ShelterMove UpdateShelter(float dt, Character target)
		{
			Character enemy = (Threatens(target) ? target : null);
			bool hurt = (ai.m_timeSinceHurt < AttackedTime);
			if (enemy != null || hurt)
			{
				if (!sheltering)
				{
					StartSheltering(enemy);
				}
				shelterUntil = ShelterEnd(true, shelterUntil, Time.time);
			}
			if (!sheltering)
			{
				return(ShelterMove.None);
			}
			if (enemy == null && !hurt)
			{
				UpdateShelterThreat();
			}
			if (Time.time >= shelterUntil)
			{
				sheltering = false;
				hasShelterSpot = false;
				if (runningIn)
				{
					runningIn = false;
					moveFailed = false;
				}
				return(ShelterMove.None);
			}
			if (job != null)
			{
				Interrupt("sheltering");
			}
			SetDulled(false);
			return(MoveToShelter(dt, enemy));
		}

		/// <summary>
		/// Keeps a sheltering NPC viking that's after no enemy itself inside while there's a threat in its village (see
		/// FindWokenThreat), since it can't sense one through the walls of the house it's in - looked for every
		/// ShelterCheckInterval seconds, and written to the test log the first time one keeps it inside. One with no
		/// shelter to stay in isn't kept, nor one ready for a raid, which has its own way of sheltering (see RaidJob)
		/// </summary>
		private void UpdateShelterThreat()
		{
			if (village == null || !hasShelterSpot || Time.time < nextShelterCheck || RaidReady())
			{
				return;
			}
			nextShelterCheck = Time.time + ShelterCheckInterval;
			Character threat = FindWokenThreat();
			shelterUntil = ShelterEnd(threat != null, shelterUntil, Time.time);
			if (threat == null || shelterHeld)
			{
				return;
			}
			shelterHeld = true;
			TestLog.Count("NPC vikings", "kept sheltering by an enemy they weren't after");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Shelter: " + TestLog.Name(humanoid, "F1") + " keeps sheltering for " + TestLog.Name(threat, "F1") + ", " + Utils.DistanceXZ(threat.transform.position, transform.position).ToString("F0") + "m off, though it's after no enemy itself");
			}
		}

		/// <summary>
		/// Works out until when an NPC viking shelters - ShelterLinger seconds from now while there's danger, and
		/// otherwise until when it already did
		/// </summary>
		/// <param name="danger">Whether it's in danger, or there's a threat in its village</param>
		/// <param name="until">Until when it shelters so far, in seconds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>Until when it shelters, in seconds</returns>
		internal static float ShelterEnd(bool danger, float until, float now)
		{
			return(danger ? now + ShelterLinger : until);
		}

		/// <summary>
		/// Moves a sheltering viking - it fights back once caught (see Caught), an Elsa stops to cast Icebolt at her
		/// enemy while none is close (see UpdateIceSpells), and otherwise it shouts for help and runs to its shelter,
		/// standing there watching the enemy, or where it is when it has no shelter or can't get to it. An NPC viking
		/// outside its city's walls at night runs in through the gates first, without stopping to cast (see
		/// RunInToShelter)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="enemy">The enemy it shelters from, or null when it was only hurt</param>
		/// <returns>What it does with the update</returns>
		private ShelterMove MoveToShelter(float dt, Character enemy)
		{
			if (enemy != null && Caught(enemy))
			{
				mover = "fighting back";
				return(ShelterMove.Fight);
			}
			// An Elsa stops to cast at an enemy while none is close (see UpdateIceSpells), and outside the walls at night
			// only finishes a cast she's in
			if (UpdateIceSpells((Peaceful() && ShutOutAtNight()) ? null : enemy))
			{
				return(ShelterMove.Handled);
			}
			ShoutForHelp(enemy);
			if (Peaceful() && RunInToShelter(dt, enemy))
			{
				return(ShelterMove.Handled);
			}
			if (!hasShelterSpot)
			{
				return(StandAndWatch(enemy));
			}
			mover = "sheltering";
			if (Go(dt, shelterSpot, 0.75f, true))
			{
				if (moveFailed)
				{
					moveFailed = false;
					hasShelterSpot = false;
				}
				return(StandAndWatch(enemy));
			}
			return(ShelterMove.Handled);
		}

		/// <summary>
		/// Starts an NPC viking sheltering from danger (see BeginShelter), crying out as it runs unless everyone near it
		/// has heard of the enemy already (see ThreatHeard.AllHeard) - and those near it have heard of it once it has
		/// </summary>
		/// <param name="enemy">The enemy it runs from, or null when it was only hurt</param>
		private void StartSheltering(Character enemy)
		{
			BeginShelter(enemy);
			TestLog.Count("NPC vikings", "ran from danger");
			if (enemy != null && ThreatHeard.AllHeard(humanoid, enemy))
			{
				return;
			}
			if (!VillageDvergrSpeech.SayFirst(humanoid, DvergrMoment.Flee, VikingSpeech.CallTime, VikingSpeech.CallCull))
			{
				VikingSpeech.SayFirst(humanoid, NPCSpeech.Flee(), VikingSpeech.CallTime, VikingSpeech.CallCull);
			}
			if (enemy != null)
			{
				ThreatHeard.Note(enemy.GetZDOID(), transform.position);
			}
		}

		/// <summary>
		/// Starts a viking sheltering from danger - picking a spot on the floor of its house, or the nearest standing
		/// house of its village, or with none standing the village's rally point - and starts measuring whether it gets
		/// away (see Caught). With its house within ShelterClearance of the enemy, it runs to the standing house nearest
		/// it that's clear of the enemy instead (see ShelterAwayFrom). One at its city's farm in the Meadows runs to the
		/// open ground by its portal
		/// </summary>
		/// <param name="enemy">The enemy it runs from, or null when it was only hurt</param>
		private void BeginShelter(Character enemy)
		{
			sheltering = true;
			nextShelterCheck = 0f;
			shelterHeld = false;
			corneredUntil = 0f;
			escapeSince = Time.time;
			escapeFrom = ((enemy != null) ? Vector3.Distance(enemy.transform.position, transform.position) : 0f);
			hasShelterSpot = false;
			if (village != null && !AtOutpost() && Home(out VillagePaths.House home))
			{
				VillagePaths.House house = ((enemy != null) ? ShelterAwayFrom(enemy, home) : home);
				shelterSpot = FloorSpot(house);
				hasShelterSpot = true;
			}
			else if (village != null)
			{
				// With no house standing it runs to the village's rally point, where the others gather to fight
				shelterSpot = OpenGround();
				hasShelterSpot = true;
			}
		}

		/// <summary>
		/// Picks the house a viking shelters in from an enemy - its own while that's clear of the enemy, and otherwise the
		/// standing house of its village nearest the viking that is (see ShelterPick), or its own when none is - writing
		/// in the log when it passes over its own
		/// </summary>
		/// <param name="enemy">The enemy it runs from</param>
		/// <param name="home">The house it calls home (see Home)</param>
		/// <returns>The house</returns>
		private VillagePaths.House ShelterAwayFrom(Character enemy, VillagePaths.House home)
		{
			Vector3 from = enemy.transform.position;
			if (ShelterClear(home.Center, from))
			{
				return(home);
			}
			List<VillagePaths.House> standing = VillageRecords.StandingCore(village);
			int pick = ShelterPick(home.Center, standing.ConvertAll((VillagePaths.House house) => house.Center), from, transform.position);
			bool moved = (pick >= 0);
			if (TestLog.On || Player.m_debugMode)
			{
				string to = (moved ? "runs to the house at " + Coords.Of(standing[pick].Center) + ", " + Village.FlatDistance(standing[pick].Center, from).ToString("F0") + "m from it" : "finds no standing house clear of it, so it runs there anyway");
				Plugin.Log.LogInfo("Shelter: " + LogName() + " shelters from " + TestLog.Name(enemy) + " at " + Coords.Of(from) + ", " + Village.FlatDistance(home.Center, from).ToString("F0") + "m from its house at " + Coords.Of(home.Center) + ", so it " + to);
				TestLog.Count("Sheltered from an enemy near their house", (moved ? "ran to another house" : "found none clear"));
			}
			return((moved ? standing[pick] : home));
		}

		/// <summary>
		/// How far a house's middle has to be from an enemy for a viking to shelter in it from that enemy, in meters
		/// </summary>
		internal const float ShelterClearance = 20f;

		/// <summary>
		/// Checks whether a house is clear of an enemy to shelter in - its middle at least ShelterClearance from it, across
		/// the ground
		/// </summary>
		/// <param name="house">The house's middle</param>
		/// <param name="enemy">Where the enemy stands</param>
		/// <returns>True when it is</returns>
		internal static bool ShelterClear(Vector3 house, Vector3 enemy)
		{
			return(Village.FlatDistance(house, enemy) >= ShelterClearance);
		}

		/// <summary>
		/// Picks which house a viking shelters in from an enemy - its own while that's clear of the enemy (see
		/// ShelterClear), and otherwise the house clear of it nearest the viking
		/// </summary>
		/// <param name="home">The middle of the viking's own house</param>
		/// <param name="houses">The middles of its village's standing houses</param>
		/// <param name="enemy">Where the enemy stands</param>
		/// <param name="viking">Where the viking stands</param>
		/// <returns>The index of the house in houses, or -1 to keep its own - clear of the enemy, or with none that is</returns>
		internal static int ShelterPick(Vector3 home, List<Vector3> houses, Vector3 enemy, Vector3 viking)
		{
			if (ShelterClear(home, enemy))
			{
				return(-1);
			}
			int pick = -1;
			float nearest = float.MaxValue;
			for (int i = 0; i < houses.Count; i++)
			{
				if (!ShelterClear(houses[i], enemy))
				{
					continue;
				}
				float distance = Village.FlatDistance(houses[i], viking);
				if (distance < nearest)
				{
					nearest = distance;
					pick = i;
				}
			}
			return(pick);
		}

		/// <summary>
		/// Has a sheltering viking stand where it is, watching the enemy it ran from
		/// </summary>
		/// <param name="enemy">The enemy, or null</param>
		/// <returns>That its update was handled</returns>
		private ShelterMove StandAndWatch(Character enemy)
		{
			ai.StopMoving();
			if (enemy != null)
			{
				ai.LookAt(enemy.GetCenterPoint());
			}
			return(ShelterMove.Handled);
		}

		/// <summary>
		/// Checks whether a sheltering viking, or one running in from outside its city's walls at night (see UpdateFlee), is
		/// caught by an enemy - hit while getting no farther from it, or unable to get away with it close - so it fights back
		/// (see IsCaught), keeping it caught until PunchTime seconds after it was last hit, and an NPC viking crying out the
		/// first time
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True while it's caught</returns>
		private bool Caught(Character enemy)
		{
			float distance = Vector3.Distance(enemy.transform.position, transform.position);
			bool hit = (ai.m_timeSinceHurt < CornerTime);
			bool stuck = (moveFailed && distance <= StuckFightRange);
			if (Time.time < corneredUntil)
			{
				if (ai.m_timeSinceHurt < PunchTime || stuck)
				{
					corneredUntil = Mathf.Max(corneredUntil, Time.time + PunchTime - ai.m_timeSinceHurt);
				}
				return(true);
			}
			if (IsCaught(hit, stuck, distance - escapeFrom, Time.time - escapeSince))
			{
				moveFailed = false;
				corneredUntil = Time.time + PunchTime;
				bool outside = ShutOutAtNight();
				if (outside)
				{
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("City: " + LogName() + ", outside the walls at night, is caught by " + TestLog.Name(enemy) + ", " + distance.ToString("F1") + "m off, and fights back");
					}
					TestLog.Count("City", "Vikings caught outside the walls at night fighting back");
				}
				if (Peaceful())
				{
					TestLog.Count("NPC vikings", "caught and fought back");
					if (!VillageDvergrSpeech.SayFirst(humanoid, DvergrMoment.Cornered, VikingSpeech.CallTime, VikingSpeech.CallCull))
					{
						VikingSpeech.SayFirst(humanoid, NPCSpeech.Cornered(), VikingSpeech.CallTime, VikingSpeech.CallCull);
					}
				}
				else if (!outside)
				{
					TestLog.Count("Took cover from tough monsters", "caught and fought back");
				}
				return(true);
			}
			// Each CornerTime it starts measuring again from where it is
			if (Time.time - escapeSince >= CornerTime)
			{
				escapeSince = Time.time;
				escapeFrom = distance;
			}
			return(false);
		}

		/// <summary>
		/// Works out whether an NPC viking trying to get away from an enemy is caught - it can't get away with the enemy
		/// close, or it has been hit while it tried for CornerTime seconds without getting CornerGain meters farther away
		/// </summary>
		/// <param name="hit">Whether it was hit in the last CornerTime seconds</param>
		/// <param name="stuck">Whether it can't get away with the enemy close</param>
		/// <param name="gained">How much farther from the enemy it has got since it started measuring, in meters</param>
		/// <param name="trying">How long since it started measuring, in seconds</param>
		/// <returns>True when it's caught</returns>
		internal static bool IsCaught(bool hit, bool stuck, float gained, float trying)
		{
			if (stuck)
			{
				return(true);
			}
			return(hit && trying >= CornerTime && gained < CornerGain);
		}
	}
}
