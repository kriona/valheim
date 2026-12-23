using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's vikings standing in for a dead Farmer, Chef or Baker until a new one comes (see CITIES.md's Deaths) - one
	/// for each the city is short of, from the first of these groups with a viking free: PC vikings helping out at a
	/// profession for the day, Adventurers at home while no quest the city puts ahead of its goal waits for them, the
	/// Brewer, a Tavernkeeper, the Jarl on a day with no Dvergr envoy, Harvest Festival or wedding, a gate guard on
	/// watch from each gate, the Smith and the Merchant. A stand-in works at the profession, its hours and chores
	/// included (see CityProfessions.Of), until the city has its new one, and one of a higher group who comes free takes
	/// over from one of a lower group. An Adventurer also stands in for one of the Watch or a Farm Guard away buying their
	/// own pockets, until that viking is back (see CityGuardRelief)
	/// </summary>
	/// <remarks>
	/// Worked out on the client that owns the city, with its other vikings' upkeep (see VillageRespawn.Update), and kept on
	/// each stand-in's ZDO, so every client sees the profession it works at
	/// </remarks>
	internal static class CityStandIns
	{
		/// <summary>
		/// On a city viking standing in, the profession plus one, the group it was picked from and the gate it guarded
		/// plus one, or 0 for none
		/// </summary>
		public static readonly int StandInKey = "kriona.VikingVillages.cityStandIn".GetStableHashCode();
		public static readonly int GroupKey = "kriona.VikingVillages.cityStandInGroup".GetStableHashCode();
		public static readonly int GateKey = "kriona.VikingVillages.cityStandInGate".GetStableHashCode();

		/// <summary>
		/// On an Adventurer standing in for one of the Watch or a Farm Guard, that viking's GUID (see VikingIdentity), or
		/// "" for any other - its shift is that viking's, kept by CityProfessions.ShiftKey
		/// </summary>
		public static readonly int GuardKey = "kriona.VikingVillages.cityStandInGuard".GetStableHashCode();

		/// <summary>
		/// Who stands in, the most wanted first
		/// </summary>
		internal enum Group
		{
			HelpingOut = 0,
			Adventurer,
			Brewer,
			Tavernkeeper,
			Jarl,
			GateGuard,
			Smith,
			Merchant,
			None
		}

		/// <summary>
		/// The professions stood in for, the order ties in how short the city is of them are broken by
		/// </summary>
		internal static readonly CityProfessions.Profession[] Covered = { CityProfessions.Profession.Chef, CityProfessions.Profession.Baker, CityProfessions.Profession.Farmer };

		/// <summary>
		/// Why a viking stops standing in
		/// </summary>
		internal enum Reason
		{
			None,
			Replaced,
			Unfit,
			TakenOver
		}

		/// <summary>
		/// What the plan needs to know of a city viking
		/// </summary>
		internal struct Candidate
		{
			/// <summary>
			/// The group it can stand in from now, None when it can't or it's standing in already
			/// </summary>
			public Group Group;

			/// <summary>
			/// The profession it took up for the day, or None
			/// </summary>
			public CityProfessions.Profession Day;

			/// <summary>
			/// The gate it guards on watch now, or -1
			/// </summary>
			public int Gate;

			/// <summary>
			/// What it stands in for now, the group it was picked from and the gate it guarded, or -1
			/// </summary>
			public CityProfessions.Profession StandingIn;
			public Group Held;
			public int HeldGate;

			/// <summary>
			/// Whether a viking standing in may go on
			/// </summary>
			public bool Keeps;
		}

		/// <summary>
		/// A change the plan makes to one viking - what it now stands in for, None to stop, with the group and gate it's
		/// picked from, and why one that stops does
		/// </summary>
		internal struct Change
		{
			public int Index;
			public CityProfessions.Profession To;
			public Group Group;
			public int Gate;
			public Reason Why;
		}

		/// <summary>
		/// Reads what a viking stands in for
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>The profession, or None</returns>
		internal static CityProfessions.Profession Of(ZDO zdo)
		{
			int kept = ((zdo != null) ? zdo.GetInt(StandInKey) : 0);
			return((kept > 0) ? (CityProfessions.Profession)(kept - 1) : CityProfessions.Profession.None);
		}

		/// <summary>
		/// Reads which of the Watch or Farm Guards a viking stands in for
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>The guard's GUID, or "" when it stands in for none</returns>
		internal static string GuardOf(ZDO zdo)
		{
			return((Of(zdo) != CityProfessions.Profession.None) ? zdo.GetString(GuardKey, "") : "");
		}

		/// <summary>
		/// Gets whose place among the Watch or Farm Guards a viking has, which posts and farms are given out by (see
		/// CityGuardRelief.InOrder) - the guard's it stands in for, or its own
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>The GUID, or its ZDO's ID before it has one</returns>
		internal static string PlaceOf(ZDO zdo)
		{
			string guard = GuardOf(zdo);
			string place = ((guard.Length > 0) ? guard : VikingIdentity.Get(zdo));
			return((place.Length > 0) ? place : zdo.m_uid.ToString());
		}

		/// <summary>
		/// Stops a viking standing in as it takes up another profession of its own, so the next plan picks someone else
		/// for the place it leaves
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		internal static void Clear(ZDO zdo)
		{
			if (Of(zdo) != CityProfessions.Profession.None)
			{
				zdo.Set(StandInKey, 0);
				zdo.Set(GroupKey, (int)Group.None);
				zdo.Set(GateKey, 0);
				zdo.Set(GuardKey, "");
			}
		}

		/// <summary>
		/// Gets how many vikings a city's profession takes, of the NPC vikings
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>How many</returns>
		internal static int SlotCount(CityProfessions.Profession profession)
		{
			foreach (CityProfessions.Slot slot in CityProfessions.Slots)
			{
				if (slot.NPC && slot.Profession == profession)
				{
					return(slot.Count);
				}
			}
			return(0);
		}

		/// <summary>
		/// Counts how many of each profession stood in for a city is short of
		/// </summary>
		/// <param name="own">The own professions of the city's living NPC vikings</param>
		/// <returns>How many, by profession</returns>
		internal static Dictionary<CityProfessions.Profession, int> Missing(List<CityProfessions.Profession> own)
		{
			Dictionary<CityProfessions.Profession, int> missing = new Dictionary<CityProfessions.Profession, int>();
			foreach (CityProfessions.Profession profession in Covered)
			{
				missing[profession] = Mathf.Max(0, SlotCount(profession) - own.FindAll((CityProfessions.Profession other) => other == profession).Count);
			}
			return(missing);
		}

		/// <summary>
		/// Works out who stands in for what - those standing in who may no longer stop, and so do the most wanted beyond
		/// the number the city is short of. Then each place left goes to the most wanted viking free, the profession the
		/// city is shortest of by its share first, a viking who took the profession up for the day first within its group,
		/// and at most one gate guard from each gate. Last, a viking free in a higher group takes over from the stand-in
		/// of the lowest, until none is
		/// </summary>
		/// <param name="candidates">The city's vikings</param>
		/// <param name="missing">How many of each profession the city is short of (see Missing)</param>
		/// <returns>The changes, a viking at most once</returns>
		internal static List<Change> Plan(List<Candidate> candidates, Dictionary<CityProfessions.Profession, int> missing)
		{
			int count = candidates.Count;
			CityProfessions.Profession[] standing = new CityProfessions.Profession[count];
			Group[] held = new Group[count];
			int[] gate = new int[count];
			Reason[] why = new Reason[count];
			for (int i = 0; i < count; i++)
			{
				standing[i] = candidates[i].StandingIn;
				held[i] = candidates[i].Held;
				gate[i] = candidates[i].HeldGate;
				if (standing[i] != CityProfessions.Profession.None && (!candidates[i].Keeps || !missing.ContainsKey(standing[i])))
				{
					Stop(standing, held, gate, why, i, Reason.Unfit);
				}
			}
			foreach (CityProfessions.Profession profession in Covered)
			{
				List<int> kept = StandingFor(standing, profession);
				kept.Sort((int a, int b) => ((held[a] != held[b]) ? held[a].CompareTo(held[b]) : a.CompareTo(b)));
				for (int i = missing[profession]; i < kept.Count; i++)
				{
					Stop(standing, held, gate, why, kept[i], Reason.Replaced);
				}
			}
			while (true)
			{
				CityProfessions.Profession shortest = Shortest(standing, missing);
				if (shortest == CityProfessions.Profession.None)
				{
					break;
				}
				int pick = BestFree(candidates, standing, gate, shortest, -1);
				if (pick < 0)
				{
					break;
				}
				Start(candidates, standing, held, gate, why, pick, shortest);
			}
			while (true)
			{
				int worst = -1;
				for (int i = 0; i < count; i++)
				{
					if (standing[i] != CityProfessions.Profession.None && (worst < 0 || held[i] >= held[worst]))
					{
						worst = i;
					}
				}
				if (worst < 0)
				{
					break;
				}
				int pick = BestFree(candidates, standing, gate, standing[worst], worst);
				if (pick < 0 || candidates[pick].Group >= held[worst])
				{
					break;
				}
				CityProfessions.Profession profession = standing[worst];
				Stop(standing, held, gate, why, worst, Reason.TakenOver);
				Start(candidates, standing, held, gate, why, pick, profession);
			}
			List<Change> changes = new List<Change>();
			for (int i = 0; i < count; i++)
			{
				if (standing[i] != candidates[i].StandingIn || (standing[i] != CityProfessions.Profession.None && (held[i] != candidates[i].Held || gate[i] != candidates[i].HeldGate)))
				{
					changes.Add(new Change { Index = i, To = standing[i], Group = held[i], Gate = gate[i], Why = why[i] });
				}
			}
			return(changes);
		}

		/// <summary>
		/// Stops a viking standing in, in the plan
		/// </summary>
		/// <param name="standing">What each viking stands in for</param>
		/// <param name="held">The group each was picked from</param>
		/// <param name="gate">The gate each guarded, or -1</param>
		/// <param name="why">Why each stopped</param>
		/// <param name="index">The viking</param>
		/// <param name="reason">Why it stops</param>
		private static void Stop(CityProfessions.Profession[] standing, Group[] held, int[] gate, Reason[] why, int index, Reason reason)
		{
			standing[index] = CityProfessions.Profession.None;
			held[index] = Group.None;
			gate[index] = -1;
			why[index] = reason;
		}

		/// <summary>
		/// Starts a viking standing in, in the plan
		/// </summary>
		/// <param name="candidates">The city's vikings</param>
		/// <param name="standing">What each viking stands in for</param>
		/// <param name="held">The group each was picked from</param>
		/// <param name="gate">The gate each guarded, or -1</param>
		/// <param name="why">Why each stopped</param>
		/// <param name="index">The viking</param>
		/// <param name="profession">What it stands in for</param>
		private static void Start(List<Candidate> candidates, CityProfessions.Profession[] standing, Group[] held, int[] gate, Reason[] why, int index, CityProfessions.Profession profession)
		{
			standing[index] = profession;
			held[index] = candidates[index].Group;
			gate[index] = ((candidates[index].Group == Group.GateGuard) ? candidates[index].Gate : -1);
			why[index] = Reason.None;
		}

		/// <summary>
		/// Lists the vikings standing in for a profession, in the plan
		/// </summary>
		/// <param name="standing">What each viking stands in for</param>
		/// <param name="profession">The profession</param>
		/// <returns>Their indexes</returns>
		private static List<int> StandingFor(CityProfessions.Profession[] standing, CityProfessions.Profession profession)
		{
			List<int> found = new List<int>();
			for (int i = 0; i < standing.Length; i++)
			{
				if (standing[i] == profession)
				{
					found.Add(i);
				}
			}
			return(found);
		}

		/// <summary>
		/// Picks the profession the city is shortest of by its share once its stand-ins are counted, ties going to the
		/// first in Covered
		/// </summary>
		/// <param name="standing">What each viking stands in for</param>
		/// <param name="missing">How many of each the city is short of</param>
		/// <returns>The profession, or None when every one is covered</returns>
		private static CityProfessions.Profession Shortest(CityProfessions.Profession[] standing, Dictionary<CityProfessions.Profession, int> missing)
		{
			CityProfessions.Profession best = CityProfessions.Profession.None;
			float bestShare = 0f;
			foreach (CityProfessions.Profession profession in Covered)
			{
				int open = missing[profession] - StandingFor(standing, profession).Count;
				float share = ((open > 0) ? (float)open / Mathf.Max(1, SlotCount(profession)) : 0f);
				if (share > bestShare)
				{
					best = profession;
					bestShare = share;
				}
			}
			return(best);
		}

		/// <summary>
		/// Picks the most wanted viking free to stand in for a profession - of the highest group, one who took the
		/// profession up for the day first, then the first - leaving out a gate guard from a gate another stand-in came
		/// from
		/// </summary>
		/// <param name="candidates">The city's vikings</param>
		/// <param name="standing">What each viking stands in for</param>
		/// <param name="gate">The gate each stand-in guarded, or -1</param>
		/// <param name="profession">The profession</param>
		/// <param name="leaving">A stand-in whose gate is left out of those taken, or -1</param>
		/// <returns>Its index, or -1 for none</returns>
		private static int BestFree(List<Candidate> candidates, CityProfessions.Profession[] standing, int[] gate, CityProfessions.Profession profession, int leaving)
		{
			HashSet<int> gatesTaken = new HashSet<int>();
			for (int i = 0; i < standing.Length; i++)
			{
				if (standing[i] != CityProfessions.Profession.None && gate[i] >= 0 && i != leaving)
				{
					gatesTaken.Add(gate[i]);
				}
			}
			int best = -1;
			for (int i = 0; i < candidates.Count; i++)
			{
				Candidate candidate = candidates[i];
				if (standing[i] != CityProfessions.Profession.None || candidate.Group == Group.None || (candidate.Group == Group.GateGuard && gatesTaken.Contains(candidate.Gate)))
				{
					continue;
				}
				if (best < 0 || candidate.Group < candidates[best].Group || (candidate.Group == candidates[best].Group && candidate.Day == profession && candidates[best].Day != profession))
				{
					best = i;
				}
			}
			return(best);
		}

		/// <summary>
		/// Seconds a city's answer to whether a quest it puts ahead of its goal waits for its Adventurers is kept (see
		/// VillageQuests.AdventurersNeeded), since it counts what the city holds
		/// </summary>
		private const float NeededInterval = 30f;

		/// <summary>
		/// Each city's last answer to whether its Adventurers are needed, and when, by its generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, bool>> neededKept = new Dictionary<ZDOID, KeyValuePair<float, bool>>();

		/// <summary>
		/// Checks whether a quest a city puts ahead of its goal waits for its Adventurers, kept for NeededInterval seconds
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>True when one does</returns>
		internal static bool AdventurersNeeded(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			if (neededKept.TryGetValue(id, out KeyValuePair<float, bool> kept) && Time.time - kept.Key < NeededInterval)
			{
				return(kept.Value);
			}
			bool needed = VillageQuests.AdventurersNeeded(village);
			neededKept[id] = new KeyValuePair<float, bool>(Time.time, needed);
			return(needed);
		}

		/// <summary>
		/// Forgets what was kept of the world being left
		/// </summary>
		public static void Forget()
		{
			neededKept.Clear();
		}

		/// <summary>
		/// Works out who of a city's vikings stands in for its Watch and Farm Guards away for pockets (see RelieveGuards),
		/// and then for its dead Farmers, Chef and Baker (see Plan), and notes it on their ZDOs - call it with the city's
		/// upkeep, on the client that owns it
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">Its living PC and NPC vikings' ZDOs</param>
		public static void Update(Village village, List<ZDO> vikings)
		{
			if (!village.IsCity() || village.Zdo == null || EnvMan.instance == null)
			{
				return;
			}
			RelieveGuards(village, vikings);
			List<CityProfessions.Profession> own = new List<CityProfessions.Profession>();
			bool anyStanding = false;
			foreach (ZDO zdo in vikings)
			{
				if (zdo.GetPrefab() == VikingCore.NPCPrefabHash)
				{
					own.Add(CityProfessions.OwnOf(zdo));
				}
				anyStanding |= (Of(zdo) != CityProfessions.Profession.None && GuardOf(zdo).Length == 0);
			}
			Dictionary<CityProfessions.Profession, int> missing = Missing(own);
			bool anyMissing = false;
			foreach (int gap in missing.Values)
			{
				anyMissing |= (gap > 0);
			}
			if (!anyMissing && !anyStanding)
			{
				return;
			}
			List<Candidate> candidates = Candidates(village, vikings);
			foreach (Change change in Plan(candidates, missing))
			{
				Apply(vikings[change.Index], change);
			}
		}

		/// <summary>
		/// Has an Adventurer take over the work of each of a city's Watch and Farm Guards leaving or away for pockets, and
		/// go back to its own once that viking is home (see CityGuardRelief.Plan), noting it on the Adventurer's ZDO
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">Its living PC and NPC vikings' ZDOs</param>
		private static void RelieveGuards(Village village, List<ZDO> vikings)
		{
			List<QuestRecord> records = VillageQuests.ReadAll(village);
			if (!records.Exists((QuestRecord record) => record.Guard.Length > 0) && !vikings.Exists((ZDO zdo) => GuardOf(zdo).Length > 0))
			{
				return;
			}
			HashSet<string> questing = Questing(records);
			HashSet<string> home = new HashSet<string>();
			List<CityGuardRelief.Post> here = new List<CityGuardRelief.Post>();
			foreach (ZDO zdo in vikings)
			{
				string id = VikingIdentity.Get(zdo);
				home.Add(id);
				if (CityGuardRelief.IsGuard(CityProfessions.OwnOf(zdo)))
				{
					here.Add(new CityGuardRelief.Post { Guard = id, Profession = CityProfessions.OwnOf(zdo), Shift = CityProfessions.ShiftOf(zdo) });
				}
			}
			List<CityGuardRelief.Reliever> relievers = vikings.ConvertAll((ZDO zdo) => new CityGuardRelief.Reliever
			{
				Holding = new CityGuardRelief.Post { Guard = GuardOf(zdo), Profession = Of(zdo), Shift = CityProfessions.ShiftOf(zdo) },
				Keeps = (CityFolk.IsTownsfolk(zdo) && !Traveler.Is(zdo) && !questing.Contains(VikingIdentity.Get(zdo))),
				Free = FreeForGuard(village, zdo, questing)
			});
			foreach (CityGuardRelief.Change change in CityGuardRelief.Plan(relievers, QuestRecord.GuardsAway(records, home), here))
			{
				ZDO zdo = vikings[change.Index];
				string was = CityProfessions.Name(Of(zdo));
				if (!change.Starts)
				{
					Clear(zdo);
					Plugin.Log.LogInfo("City: " + TestLog.Name(zdo) + ", an Adventurer, goes back to their own work from standing in for one of the " + was + " - " + Describe(change.Why));
					TestLog.Count("City stand-ins ended, by why", "for one of the " + was + " - " + Describe(change.Why));
					continue;
				}
				zdo.Set(StandInKey, (int)change.To.Profession + 1);
				zdo.Set(GroupKey, (int)Group.Adventurer);
				zdo.Set(GateKey, 0);
				zdo.Set(GuardKey, change.To.Guard);
				zdo.Set(CityProfessions.ShiftKey, (int)change.To.Shift);
				zdo.Set(CityDayWork.DayKey, -1);
				string name = CityProfessions.Name(change.To.Profession);
				Plugin.Log.LogInfo("City: " + TestLog.Name(zdo) + ", an Adventurer, stands in as " + name + ((change.To.Profession == CityProfessions.Profession.Watch) ? " on the " + change.To.Shift + " shift" : "") + " for one away for pockets");
				TestLog.Count("City stand-ins, by profession and who", name + ": " + Describe(Group.Adventurer));
			}
		}

		/// <summary>
		/// Checks whether a viking is an Adventurer free to take over the work of one of its city's Watch or Farm Guards -
		/// inside the city, fit, on or picked for no quest, standing in for no one, and with no quest the city puts ahead
		/// of its goal, like the trip for barley, waiting for the Adventurers
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="questing">The GUIDs of the vikings on the city's quests or picked for one (see Questing)</param>
		/// <returns>True when it is</returns>
		internal static bool FreeForGuard(Village village, ZDO zdo, HashSet<string> questing)
		{
			if (CityProfessions.OwnOf(zdo) != CityProfessions.Profession.Adventurer || Of(zdo) != CityProfessions.Profession.None || !CityFolk.IsTownsfolk(zdo) || Traveler.Is(zdo) || questing.Contains(VikingIdentity.Get(zdo)) || !village.Contains(zdo.GetPosition()))
			{
				return(false);
			}
			float most = zdo.GetFloat(ZDOVars.s_maxHealth, 0f);
			return((most <= 0f || zdo.GetFloat(ZDOVars.s_health, most) >= most * QuestRules.FitHealth) && !AdventurersNeeded(village));
		}

		/// <summary>
		/// Lists the vikings on a city's quests, or picked for one
		/// </summary>
		/// <param name="records">The quests</param>
		/// <returns>Their GUIDs</returns>
		internal static HashSet<string> Questing(List<QuestRecord> records)
		{
			HashSet<string> questing = new HashSet<string>();
			foreach (QuestRecord record in records)
			{
				questing.UnionWith(record.Members);
			}
			return(questing);
		}

		/// <summary>
		/// Works out what the plan needs to know of each of a city's vikings - whether one standing in may go on, and the
		/// group any other can stand in from now. Only a viking of the city inside its walls and on none of its quests
		/// starts standing in, and one goes on until it's picked for a quest, or for an Adventurer until a quest waits for
		/// the Adventurers, or for the Jarl until a day it hosts an envoy or celebrates. An Adventurer standing in for one
		/// of the Watch or a Farm Guard is left to it (see RelieveGuards)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">Its living PC and NPC vikings' ZDOs</param>
		/// <returns>What the plan needs, in the same order</returns>
		private static List<Candidate> Candidates(Village village, List<ZDO> vikings)
		{
			int today = EnvMan.instance.GetDay();
			HashSet<string> questing = Questing(VillageQuests.ReadAll(village));
			bool jarlBusy = (CityCelebration.HolidayAt(village.Zdo) || VillageEvents.Today(village, EnvoyEvent.Event));
			List<Candidate> candidates = new List<Candidate>();
			foreach (ZDO zdo in vikings)
			{
				bool relieving = (GuardOf(zdo).Length > 0);
				Candidate candidate = new Candidate { Group = Group.None, Day = CityProfessions.Profession.None, Gate = -1, StandingIn = (relieving ? CityProfessions.Profession.None : Of(zdo)), Held = (Group)zdo.GetInt(GroupKey, (int)Group.None), HeldGate = zdo.GetInt(GateKey) - 1 };
				CityProfessions.Profession profession = CityProfessions.OwnOf(zdo);
				bool home = (CityFolk.IsTownsfolk(zdo) && !Traveler.Is(zdo) && !questing.Contains(VikingIdentity.Get(zdo)) && System.Array.IndexOf(Covered, profession) < 0);
				if (candidate.StandingIn != CityProfessions.Profession.None)
				{
					candidate.Keeps = (home && (profession != CityProfessions.Profession.Adventurer || !AdventurersNeeded(village)) && (profession != CityProfessions.Profession.Jarl || !jarlBusy));
				}
				else if (home && !relieving && village.Contains(zdo.GetPosition()))
				{
					candidate.Group = GroupOf(village, zdo, profession, today, jarlBusy, out candidate.Day, out candidate.Gate);
				}
				candidates.Add(candidate);
			}
			return(candidates);
		}

		/// <summary>
		/// Works out the group a city viking not standing in can stand in from now - a PC viking helping out at a
		/// profession for the day in its work time, an Adventurer while no quest the city puts ahead of its goal waits for
		/// its Adventurers, the Brewer, a Tavernkeeper, the Jarl on a day it hosts no envoy and doesn't celebrate, a
		/// gate guard on watch, the Smith or the Merchant
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="profession">Its own profession</param>
		/// <param name="today">The game's day</param>
		/// <param name="jarlBusy">Whether the Jarl hosts a Dvergr envoy or celebrates today</param>
		/// <param name="day">The profession it took up for the day, or None</param>
		/// <param name="gate">The gate it guards, or -1</param>
		/// <returns>The group, or None when it can't stand in now</returns>
		private static Group GroupOf(Village village, ZDO zdo, CityProfessions.Profession profession, int today, bool jarlBusy, out CityProfessions.Profession day, out int gate)
		{
			day = CityDayWork.Of(zdo, today);
			gate = -1;
			bool working = (CitySchedule.Now(zdo, out CitySchedule.Activity activity) && activity == CitySchedule.Activity.Work);
			if (day != CityProfessions.Profession.None && working && zdo.GetPrefab() != VikingCore.NPCPrefabHash)
			{
				return(Group.HelpingOut);
			}
			switch (profession)
			{
				case CityProfessions.Profession.Adventurer:
					return(AdventurersNeeded(village) ? Group.None : Group.Adventurer);
				case CityProfessions.Profession.Brewer:
					return(Group.Brewer);
				case CityProfessions.Profession.Tavernkeeper:
					return(Group.Tavernkeeper);
				case CityProfessions.Profession.Jarl:
					return(jarlBusy ? Group.None : Group.Jarl);
				case CityProfessions.Profession.Watch:
					if (working && CityWatch.RoleOf(village, zdo, out CityWatch.Role role) && role.Kind == CityWatch.Kind.Gate)
					{
						gate = role.Index / 2;
						return(Group.GateGuard);
					}
					return(Group.None);
				case CityProfessions.Profession.Smith:
					return(Group.Smith);
				case CityProfessions.Profession.Merchant:
					return(Group.Merchant);
				default:
					return(Group.None);
			}
		}

		/// <summary>
		/// Notes a change on a viking's ZDO - one that starts standing in no longer works at the profession it took up for
		/// the day
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="change">The change</param>
		private static void Apply(ZDO zdo, Change change)
		{
			CityProfessions.Profession was = Of(zdo);
			CityProfessions.Profession own = CityProfessions.OwnOf(zdo);
			bool standing = (change.To != CityProfessions.Profession.None);
			zdo.Set(StandInKey, (standing ? (int)change.To + 1 : 0));
			zdo.Set(GroupKey, (int)change.Group);
			zdo.Set(GateKey, change.Gate + 1);
			if (standing)
			{
				zdo.Set(CityDayWork.DayKey, -1);
				Plugin.Log.LogInfo("City: " + TestLog.Name(zdo) + ", " + CityProfessions.NameWithArticle(own) + ", stands in as " + CityProfessions.Name(change.To) + ", picked as " + Describe(change.Group) + ((change.Gate >= 0) ? " " + (change.Gate + 1) : ""));
				TestLog.Count("City stand-ins, by profession and who", CityProfessions.Name(change.To) + ": " + Describe(change.Group));
				return;
			}
			Plugin.Log.LogInfo("City: " + TestLog.Name(zdo) + ", " + CityProfessions.NameWithArticle(own) + ", stops standing in as " + CityProfessions.Name(was) + " - " + Describe(change.Why));
			TestLog.Count("City stand-ins ended, by why", Describe(change.Why));
		}

		/// <summary>
		/// Describes a group for the log
		/// </summary>
		/// <param name="group">The group</param>
		/// <returns>The description</returns>
		internal static string Describe(Group group)
		{
			switch (group)
			{
				case Group.HelpingOut:
					return("a PC viking helping out");
				case Group.Adventurer:
					return("an Adventurer at home");
				case Group.GateGuard:
					return("the guard of gate");
				default:
					return("the " + group);
			}
		}

		/// <summary>
		/// Describes why a viking stops standing in, for the log
		/// </summary>
		/// <param name="reason">Why</param>
		/// <returns>The description</returns>
		internal static string Describe(Reason reason)
		{
			switch (reason)
			{
				case Reason.Replaced:
					return("the city has its own again");
				case Reason.Unfit:
					return("it can't stand in any longer");
				case Reason.TakenOver:
					return("one more wanted took over");
				default:
					return("");
			}
		}
	}
}
