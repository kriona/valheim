using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where a village's quest is at - picked and waiting for the morning, its vikings leaving the village, or all of
	/// them gone
	/// </summary>
	internal enum QuestPhase
	{
		None,
		Waiting,
		Leaving,
		Away
	}

	/// <summary>
	/// What one viking does on a quest, worked out as the quest sets out (see QuestGame.Prepare) - what it brings home,
	/// the tool it works with and the durability that tool has left after, how many times it swings it, the enemies it
	/// kills, what it takes along to spend there, like treasure to sell, on a quest that kills creatures, the health
	/// the fight harms it by (see QuestFight), and what it would without a poison resistance mead (see
	/// FightResult.BareHarms), or -1 on one whose danger harms it (see QuestSim.Harm), and for the viking
	/// who pulls the village's cart along, what the cart brings home (see CartRules.ShareWithCart), and whether it uses a
	/// forsaken power out there, and when its cooldown ends if it does, in seconds from when the quest is back (see
	/// QuestPowers)
	/// </summary>
	internal class MemberPlan
	{
		public List<KeyValuePair<string, int>> Loot = new List<KeyValuePair<string, int>>();
		public string Tool = "";
		public float ToolLeft = -1f;
		public int Hits;
		public int Kills;
		public List<KeyValuePair<string, int>> Spend = new List<KeyValuePair<string, int>>();
		public float FightHarm = -1f;
		public float BareFightHarm = -1f;
		public List<KeyValuePair<string, int>> CartLoot = new List<KeyValuePair<string, int>>();
		public bool UsedPower;
		public float PowerReady;

		/// <summary>
		/// Writes the plan to a package
		/// </summary>
		/// <param name="pkg">The package</param>
		public void Write(ZPackage pkg)
		{
			QuestRecord.WriteItems(pkg, Loot);
			pkg.Write(Tool);
			pkg.Write(ToolLeft);
			pkg.Write(Hits);
			pkg.Write(Kills);
			QuestRecord.WriteItems(pkg, Spend);
			pkg.Write(FightHarm);
			pkg.Write(BareFightHarm);
			QuestRecord.WriteItems(pkg, CartLoot);
			pkg.Write(UsedPower);
			pkg.Write(PowerReady);
		}

		/// <summary>
		/// Reads a plan from a package
		/// </summary>
		/// <param name="pkg">The package</param>
		/// <returns>The plan</returns>
		public static MemberPlan Read(ZPackage pkg)
		{
			MemberPlan plan = new MemberPlan();
			plan.Loot = QuestRecord.ReadItems(pkg);
			plan.Tool = pkg.ReadString();
			plan.ToolLeft = pkg.ReadSingle();
			plan.Hits = pkg.ReadInt();
			plan.Kills = pkg.ReadInt();
			plan.Spend = QuestRecord.ReadItems(pkg);
			plan.FightHarm = pkg.ReadSingle();
			plan.BareFightHarm = pkg.ReadSingle();
			plan.CartLoot = QuestRecord.ReadItems(pkg);
			plan.UsedPower = pkg.ReadBool();
			plan.PowerReady = pkg.ReadSingle();
			return(plan);
		}
	}

	/// <summary>
	/// A boat a quest sails in from its village and back (see VillageQuests.PlanBoats) - its prefab, whether it's one of
	/// the village's own, no player's, rather than one its vikings build, its home by the village and which way it faces
	/// there, zero for a new boat that has none (see BoatHomes), and its crew's GUIDs (see VikingIdentity)
	/// </summary>
	internal class QuestBoat
	{
		public string Prefab = "";
		public bool Owned;
		public Vector3 Home;
		public Vector3 HomeFacing;
		public List<string> Crew = new List<string>();

		/// <summary>
		/// Writes the boat to a package
		/// </summary>
		/// <param name="pkg">The package</param>
		public void Write(ZPackage pkg)
		{
			pkg.Write(Prefab);
			pkg.Write(Owned);
			pkg.Write(Home);
			pkg.Write(HomeFacing);
			pkg.Write(Crew.Count);
			foreach (string member in Crew)
			{
				pkg.Write(member);
			}
		}

		/// <summary>
		/// Reads a boat from a package
		/// </summary>
		/// <param name="pkg">The package</param>
		/// <returns>The boat</returns>
		public static QuestBoat Read(ZPackage pkg)
		{
			QuestBoat boat = new QuestBoat();
			boat.Prefab = pkg.ReadString();
			boat.Owned = pkg.ReadBool();
			boat.Home = pkg.ReadVector3();
			boat.HomeFacing = pkg.ReadVector3();
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				boat.Crew.Add(pkg.ReadString());
			}
			return(boat);
		}
	}

	/// <summary>
	/// A village's quest, noted on its ZDO (see VillageQuests) - its ID, what it's for and how many of it, where it's
	/// at, the vikings on it by their GUIDs (see VikingIdentity) and names, when it set out and when it's due back, in
	/// ZNet time ticks, the spot its vikings leave from and come back to, whether the village is trapped, so that spot is
	/// inside it, whether they come home out of the portal of the village that spot is in front of, how long the work
	/// there takes, in seconds, the quest's biome by VikingGear's order, how many vikings it
	/// takes, and what each viking does on it (see MemberPlan)
	/// </summary>
	internal class QuestRecord
	{
		public string Id = "";
		public QuestKind Kind;
		public string Item = "";
		public int Amount;
		public QuestPhase Phase;
		public List<string> Members = new List<string>();
		public List<string> Names = new List<string>();
		public long SetOutAt;
		public long Due;
		public Vector3 Exit;
		public bool Trapped;
		public bool ByPortal;
		public float ActiveSeconds;
		public int QuestBiome;
		public int Wanted;

		/// <summary>
		/// Whether it has to be home before night falls, worked out as it sets out (see QuestRules.BoundByNight)
		/// </summary>
		public bool ByNight;

		/// <summary>
		/// While its vikings get ready, how long they have once they've started packing, in seconds (see
		/// QuestRules.PackTime), when they were called and when that time started, or 0 before it has, in ZNet time
		/// ticks (see VillageQuests.LookAtMuster)
		/// </summary>
		public float PackSeconds;
		public long CalledAt;
		public long StartedAt;

		/// <summary>
		/// When its vikings were let go to leave together, in ZNet time ticks, or 0 while they wait for each other
		/// </summary>
		public long GoAt;

		/// <summary>
		/// Whether it takes along something to spend, and whether its work takes a tool, noted as it sets out
		/// </summary>
		public bool NeedsSpend;
		public bool NeedsTool;

		/// <summary>
		/// While enemies hold those of its vikings still at home there as it sets out, since when, in ZNet time ticks, and
		/// otherwise 0 (see VillageQuests.LookAtLeaving)
		/// </summary>
		public long HeldSince;

		/// <summary>
		/// The GUIDs of those of its vikings known to have left the village while it sets out (see
		/// VillageQuests.NoteGone)
		/// </summary>
		public List<string> Gone = new List<string>();

		/// <summary>
		/// The GUID of the city's Jarl when the Jarl set out on the quest, or "" (see JarlName)
		/// </summary>
		public string Jarl = "";

		/// <summary>
		/// On a trip for pockets, the GUID of the one of the city's Watch or Farm Guards on it, or "", and the shift of the
		/// Watch it's on (see CityGuardRelief)
		/// </summary>
		public string Guard = "";
		public CityProfessions.Shift GuardShift;

		/// <summary>
		/// Whether each viking is a mage (see VikingCore.IsMage), by the same index as Members
		/// </summary>
		public List<bool> Mages = new List<bool>();

		/// <summary>
		/// The tools each viking takes from a chest, by the same index as Members - a tool's prefab name, or "" for none
		/// </summary>
		public List<string> Tools = new List<string>();

		/// <summary>
		/// Whether each viking goes with a grappling hook, one of its own or one it takes from a chest, by the same index
		/// as Members (see HookRules), and how far each hook is used on the trip there and back, in meters on foot in the
		/// Mistlands
		/// </summary>
		public List<bool> Hooks = new List<bool>();
		public float HookMeters;

		/// <summary>
		/// What each viking is in its city, its profession None in a village, by the same index as Members, once it has set
		/// out
		/// </summary>
		public List<CityProfessions.Role> Professions = new List<CityProfessions.Role>();

		/// <summary>
		/// For a trip to Haldor, what it buys - each item's prefab name, or the key of the pockets (see
		/// ResourceBook.WiderPockets), and how many, the first first
		/// </summary>
		public List<KeyValuePair<string, int>> Buys = new List<KeyValuePair<string, int>>();

		/// <summary>
		/// What each viking does on the quest, by the same index as Members, once it has set out
		/// </summary>
		public List<MemberPlan> Plans = new List<MemberPlan>();

		/// <summary>
		/// For a quest that sails from its village, the sea it sets out across (see BoatRules.QuestSea) and the boats it
		/// sails in - an empty road and no boats for one that goes on foot
		/// </summary>
		public TravelRoad Sea = new TravelRoad();
		public List<QuestBoat> Boats = new List<QuestBoat>();

		/// <summary>
		/// The forsaken powers its vikings use out there (see QuestPowers) - every power they're under, one bit for each
		/// in the order of VikingPowers.Names, how long Moder's power has left on them as they're back, in seconds, 0 or
		/// less when it has run out, the stretches the Elder's power heals them faster, each its start and end in seconds
		/// from when their work there starts, and the share of the road's time the road there and the road back take them
		/// with Moder's power (see TravelJourney.Stage.Pace)
		/// </summary>
		public int PowersFelt;
		public float ModerLeft;
		public List<KeyValuePair<float, float>> ElderWindows = new List<KeyValuePair<float, float>>();
		public float PaceThere = 1f;
		public float PaceBack = 1f;

		/// <summary>
		/// The group the quest's boats sail in, which each boat and the viking on it are noted by (see VikingBoat.GroupKey)
		/// </summary>
		public string BoatGroup
		{
			get
			{
				return("quest" + Id);
			}
		}

		/// <summary>
		/// Checks whether the quest sails from its village
		/// </summary>
		public bool BySea
		{
			get
			{
				return(Boats.Count > 0 && Sea.Count >= 2);
			}
		}

		/// <summary>
		/// Checks whether the quest is setting out with no enemy holding its vikings at home, so they get ready and leave
		/// </summary>
		public bool Leaves
		{
			get
			{
				return(Phase == QuestPhase.Leaving && HeldSince == 0L);
			}
		}

		/// <summary>
		/// Checks whether the quest's vikings are to leave now, rather than wait for the others
		/// </summary>
		public bool Going
		{
			get
			{
				return(Leaves && GoAt != 0L);
			}
		}

		/// <summary>
		/// Works out when the time the quest's vikings have to get ready is up
		/// </summary>
		/// <param name="second">A second, in ticks</param>
		/// <returns>When, in ticks, or long.MaxValue before it has started</returns>
		public long PackedBy(long second)
		{
			return((StartedAt != 0L) ? StartedAt + (long)(PackSeconds * (double)second) : long.MaxValue);
		}

		/// <summary>
		/// Works out how long the quest's vikings have left to get ready
		/// </summary>
		/// <param name="now">The time now, in ticks</param>
		/// <param name="second">A second, in ticks</param>
		/// <returns>How long, in seconds, below 0 once it's up, or double.MaxValue before it has started</returns>
		public double PackLeft(long now, long second)
		{
			return((StartedAt != 0L) ? (PackedBy(second) - now) / (double)second : double.MaxValue);
		}

		/// <summary>
		/// Starts the time the quest's vikings have to get ready, once all of them have started packing or some haven't for
		/// QuestRules.StartWait
		/// </summary>
		/// <param name="allStarted">Whether all of them that can have started packing</param>
		/// <param name="now">The time now, in ticks</param>
		/// <param name="second">A second, in ticks</param>
		/// <returns>True when it starts now</returns>
		public bool StartClock(bool allStarted, long now, long second)
		{
			if (StartedAt != 0L || (!allStarted && now - CalledAt < (long)(QuestRules.StartWait * (double)second)))
			{
				return(false);
			}
			StartedAt = now;
			return(true);
		}

		/// <summary>
		/// Checks whether the time the quest's vikings have to get ready ran out more than QuestRules.ClockStale ago with
		/// nobody there to see to it, as while the village wasn't loaded or the players slept
		/// </summary>
		/// <param name="now">The time now, in ticks</param>
		/// <param name="second">A second, in ticks</param>
		/// <returns>True when it did</returns>
		public bool ClockStale(long now, long second)
		{
			return(StartedAt != 0L && now - PackedBy(second) > (long)(QuestRules.ClockStale * (double)second));
		}

		/// <summary>
		/// Starts the wait for the quest's vikings to get ready over
		/// </summary>
		/// <param name="now">The time now, in ticks</param>
		public void RestartClock(long now)
		{
			CalledAt = now;
			StartedAt = 0L;
		}

		/// <summary>
		/// Lets the quest's vikings go after enemies held them at home, leaving the time they were held out of the time
		/// they have to get ready
		/// </summary>
		/// <param name="now">The time now, in ticks</param>
		public void LetGo(long now)
		{
			long held = ((HeldSince != 0L) ? System.Math.Max(0L, now - HeldSince) : 0L);
			CalledAt += held;
			StartedAt = ((StartedAt != 0L) ? StartedAt + held : 0L);
			HeldSince = 0L;
		}

		/// <summary>
		/// Has the quest's vikings leave now, putting off when it's due back by how long they took to get ready
		/// </summary>
		/// <param name="now">The time now, in ticks</param>
		public void Go(long now)
		{
			Due += now - SetOutAt;
			SetOutAt = now;
			GoAt = now;
		}

		/// <summary>
		/// Has a quest that's away set out again, as some of its vikings are still at home, with what became of each of them
		/// to be found out anew - when it's due back and when they were let go to leave stay as they are
		/// </summary>
		public void SetOutAgain()
		{
			Phase = QuestPhase.Leaving;
			HeldSince = 0L;
			Gone.Clear();
		}

		/// <summary>
		/// Checks whether the quest keeps its vikings at home for now - waiting to set out, or held there by enemies as it
		/// sets out
		/// </summary>
		public bool StaysHome
		{
			get
			{
				return(Phase == QuestPhase.Waiting || (Phase == QuestPhase.Leaving && HeldSince != 0L));
			}
		}

		/// <summary>
		/// Takes a viking off the quest for good, with its share of the work and its place on the quest's boats
		/// </summary>
		/// <param name="member">The viking's GUID</param>
		/// <returns>Its name, or "" when it has none or isn't on the quest</returns>
		public string TakeOff(string member)
		{
			int index = Members.IndexOf(member);
			if (index < 0)
			{
				return("");
			}
			string name = ((index < Names.Count) ? Names[index] : "");
			Members.RemoveAt(index);
			RemoveAt(Names, index);
			RemoveAt(Tools, index);
			RemoveAt(Hooks, index);
			RemoveAt(Mages, index);
			RemoveAt(Professions, index);
			RemoveAt(Plans, index);
			Gone.Remove(member);
			foreach (QuestBoat boat in Boats)
			{
				boat.Crew.Remove(member);
			}
			Jarl = ((Jarl == member) ? "" : Jarl);
			Guard = ((Guard == member) ? "" : Guard);
			return(name);
		}

		/// <summary>
		/// Notes that vikings noted as gone on the quest are in the village after all, so they count as still at home
		/// </summary>
		/// <param name="home">The GUIDs of the quest's vikings in the village, not leaving it on the quest</param>
		/// <returns>The names of those that were noted as gone, "" for one without</returns>
		public List<string> NoteHome(List<string> home)
		{
			List<string> back = home.FindAll((string member) => Gone.Remove(member));
			return(back.ConvertAll((string member) =>
			{
				int index = Members.IndexOf(member);
				return((index >= 0 && index < Names.Count) ? Names[index] : "");
			}));
		}

		/// <summary>
		/// Removes what a list holds for a viking, when it holds anything for it
		/// </summary>
		/// <typeparam name="T">What the list holds</typeparam>
		/// <param name="list">The list, by the same index as Members</param>
		/// <param name="index">The viking's index</param>
		private static void RemoveAt<T>(List<T> list, int index)
		{
			if (index < list.Count)
			{
				list.RemoveAt(index);
			}
		}

		/// <summary>
		/// Finds the boat a viking on the quest sails in
		/// </summary>
		/// <param name="member">The viking's GUID</param>
		/// <returns>The boat's index in Boats, or -1 when it sails in none</returns>
		public int BoatOf(string member)
		{
			return(Boats.FindIndex((QuestBoat boat) => boat.Crew.Contains(member)));
		}

		/// <summary>
		/// Gets the biome whose best boat the quest's time at sea goes by - the slowest of the boats it sails in from its
		/// village (see TravelTime.SlowestBoat)
		/// </summary>
		/// <param name="fallback">The biome to go by when it sets out on foot</param>
		/// <returns>The biome, by VikingGear's order</returns>
		public int BoatBiome(int fallback)
		{
			return(TravelTime.SlowestBoat(Boats.FindAll((QuestBoat boat) => boat.Crew.Count > 0).ConvertAll((QuestBoat boat) => boat.Prefab), fallback));
		}

		/// <summary>
		/// The version of how a record is written, which a reader skips a record written another way by
		/// </summary>
		private const int FormatVersion = 19;

		/// <summary>
		/// Gets the tool a viking on the quest takes from a chest
		/// </summary>
		/// <param name="member">The viking's GUID</param>
		/// <returns>The tool's prefab name, or "" for none</returns>
		public string ToolOf(string member)
		{
			int index = Members.IndexOf(member);
			return((index >= 0 && index < Tools.Count) ? Tools[index] : "");
		}

		/// <summary>
		/// Checks whether a viking on the quest goes with a grappling hook
		/// </summary>
		/// <param name="member">The viking's GUID</param>
		/// <returns>True when it does</returns>
		public bool HookOf(string member)
		{
			int index = Members.IndexOf(member);
			return(index >= 0 && index < Hooks.Count && Hooks[index]);
		}

		/// <summary>
		/// Lists the professions of the vikings out on some quests - those on one setting out or away that aren't home
		/// </summary>
		/// <param name="records">The quests</param>
		/// <param name="here">The GUIDs of the vikings at home</param>
		/// <param name="magesOnly">Whether to list only the mages</param>
		/// <returns>What each one is</returns>
		internal static List<CityProfessions.Role> ProfessionsAway(List<QuestRecord> records, HashSet<string> here, bool magesOnly = false)
		{
			List<CityProfessions.Role> away = new List<CityProfessions.Role>();
			foreach (QuestRecord record in records)
			{
				if (record.Phase != QuestPhase.Leaving && record.Phase != QuestPhase.Away)
				{
					continue;
				}
				for (int i = 0; i < record.Members.Count; i++)
				{
					if (!here.Contains(record.Members[i]) && (!magesOnly || record.IsMage(i)))
					{
						away.Add((i < record.Professions.Count) ? record.Professions[i] : default(CityProfessions.Role));
					}
				}
			}
			return(away);
		}

		/// <summary>
		/// Lists the places of the Watch and Farm Guards out on a city's trips for pockets - those on one setting out, at
		/// home still or not, or away that aren't home
		/// </summary>
		/// <param name="records">The city's quests</param>
		/// <param name="here">The GUIDs of the vikings at home</param>
		/// <returns>The places</returns>
		internal static List<CityGuardRelief.Post> GuardsAway(List<QuestRecord> records, HashSet<string> here)
		{
			List<CityGuardRelief.Post> away = new List<CityGuardRelief.Post>();
			foreach (QuestRecord record in records)
			{
				int index = record.Members.IndexOf(record.Guard);
				if (index >= 0 && index < record.Professions.Count && (record.Phase == QuestPhase.Leaving || (record.Phase == QuestPhase.Away && !here.Contains(record.Guard))))
				{
					away.Add(new CityGuardRelief.Post { Guard = record.Guard, Profession = record.Professions[index].Profession, Shift = record.GuardShift, Dvergr = record.Professions[index].Dvergr, Mage = record.IsMage(index) });
				}
			}
			return(away);
		}

		/// <summary>
		/// Checks whether a viking on the quest is a mage
		/// </summary>
		/// <param name="index">The viking's index in Members</param>
		/// <returns>True when it is</returns>
		private bool IsMage(int index)
		{
			return(index < Mages.Count && Mages[index]);
		}

		/// <summary>
		/// Gets what a viking on the quest does on it
		/// </summary>
		/// <param name="member">The viking's GUID</param>
		/// <returns>The plan, or an empty one when none was worked out</returns>
		public MemberPlan PlanOf(string member)
		{
			int index = Members.IndexOf(member);
			return((index >= 0 && index < Plans.Count) ? Plans[index] : new MemberPlan());
		}

		/// <summary>
		/// Gets the name of the city's Jarl while the Jarl is away on the quest, for those at home to talk about
		/// </summary>
		/// <returns>The Jarl's whole name, or "" when the Jarl isn't on it, it isn't away or the Jarl has no name</returns>
		public string JarlName()
		{
			int index = ((Phase == QuestPhase.Away && Jarl.Length > 0) ? Members.IndexOf(Jarl) : -1);
			return((index >= 0 && index < Names.Count) ? Names[index] : "");
		}

		/// <summary>
		/// Gets the names of the others on the quest, for one of them to talk about
		/// </summary>
		/// <param name="own">The name of the one talking</param>
		/// <returns>The names, without theirs and without any empty ones</returns>
		public List<string> Others(string own)
		{
			return(Names.FindAll((string name) => name.Length > 0 && name != own));
		}

		/// <summary>
		/// Gets the names of the vikings on the quest but some of them, for another viking to talk about
		/// </summary>
		/// <param name="left">The GUIDs of the vikings left out (see VikingIdentity)</param>
		/// <returns>The names, without those left out and without any empty ones</returns>
		public List<string> NamesBut(params string[] left)
		{
			List<string> names = new List<string>();
			for (int i = 0; i < Members.Count && i < Names.Count; i++)
			{
				if (Names[i].Length > 0 && System.Array.IndexOf(left, Members[i]) < 0)
				{
					names.Add(Names[i]);
				}
			}
			return(names);
		}

		/// <summary>
		/// Writes a list of items and how many of each to a package
		/// </summary>
		/// <param name="pkg">The package</param>
		/// <param name="items">The items</param>
		internal static void WriteItems(ZPackage pkg, List<KeyValuePair<string, int>> items)
		{
			pkg.Write(items.Count);
			foreach (KeyValuePair<string, int> item in items)
			{
				pkg.Write(item.Key);
				pkg.Write(item.Value);
			}
		}

		/// <summary>
		/// Reads a list of items and how many of each from a package
		/// </summary>
		/// <param name="pkg">The package</param>
		/// <returns>The items</returns>
		internal static List<KeyValuePair<string, int>> ReadItems(ZPackage pkg)
		{
			List<KeyValuePair<string, int>> items = new List<KeyValuePair<string, int>>();
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				string name = pkg.ReadString();
				items.Add(new KeyValuePair<string, int>(name, pkg.ReadInt()));
			}
			return(items);
		}

		/// <summary>
		/// Writes the record as bytes
		/// </summary>
		/// <returns>The bytes</returns>
		public byte[] Encode()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(FormatVersion);
			pkg.Write(Id);
			pkg.Write((int)Kind);
			pkg.Write(Item);
			pkg.Write(Amount);
			pkg.Write((int)Phase);
			pkg.Write(Members.Count);
			for (int i = 0; i < Members.Count; i++)
			{
				pkg.Write(Members[i]);
				pkg.Write((i < Names.Count) ? Names[i] : "");
				pkg.Write((i < Tools.Count) ? Tools[i] : "");
				pkg.Write(i < Hooks.Count && Hooks[i]);
				pkg.Write(IsMage(i));
				pkg.Write((i < Professions.Count) ? (int)Professions[i].Profession : 0);
				pkg.Write(i < Professions.Count && Professions[i].NPC);
				pkg.Write(i < Professions.Count && Professions[i].Dvergr);
			}
			pkg.Write(SetOutAt);
			pkg.Write(Due);
			pkg.Write(Exit);
			pkg.Write(Trapped);
			pkg.Write(ByPortal);
			pkg.Write(ActiveSeconds);
			pkg.Write(QuestBiome);
			pkg.Write(Wanted);
			WriteItems(pkg, Buys);
			pkg.Write(Plans.Count);
			foreach (MemberPlan plan in Plans)
			{
				plan.Write(pkg);
			}
			pkg.Write(Sea.Encode());
			pkg.Write(Boats.Count);
			foreach (QuestBoat boat in Boats)
			{
				boat.Write(pkg);
			}
			pkg.Write(PowersFelt);
			pkg.Write(ModerLeft);
			pkg.Write(ElderWindows.Count);
			foreach (KeyValuePair<float, float> window in ElderWindows)
			{
				pkg.Write(window.Key);
				pkg.Write(window.Value);
			}
			pkg.Write(PaceThere);
			pkg.Write(PaceBack);
			pkg.Write(Jarl);
			pkg.Write(Guard);
			pkg.Write((int)GuardShift);
			pkg.Write(HeldSince);
			pkg.Write(Gone.Count);
			foreach (string member in Gone)
			{
				pkg.Write(member);
			}
			pkg.Write(ByNight);
			pkg.Write(PackSeconds);
			pkg.Write(CalledAt);
			pkg.Write(StartedAt);
			pkg.Write(GoAt);
			pkg.Write(NeedsSpend);
			pkg.Write(NeedsTool);
			pkg.Write(HookMeters);
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads a record from the bytes it's written as
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The record, or null when there's none or it can't be read</returns>
		public static QuestRecord Decode(byte[] bytes)
		{
			if (bytes == null || bytes.Length == 0)
			{
				return(null);
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				if (pkg.ReadInt() != FormatVersion)
				{
					return(null);
				}
				QuestRecord record = new QuestRecord();
				record.Id = pkg.ReadString();
				record.Kind = (QuestKind)pkg.ReadInt();
				record.Item = pkg.ReadString();
				record.Amount = pkg.ReadInt();
				record.Phase = (QuestPhase)pkg.ReadInt();
				int count = pkg.ReadInt();
				for (int i = 0; i < count; i++)
				{
					record.Members.Add(pkg.ReadString());
					record.Names.Add(pkg.ReadString());
					record.Tools.Add(pkg.ReadString());
					record.Hooks.Add(pkg.ReadBool());
					record.Mages.Add(pkg.ReadBool());
					record.Professions.Add(new CityProfessions.Role { Profession = (CityProfessions.Profession)pkg.ReadInt(), NPC = pkg.ReadBool(), Dvergr = pkg.ReadBool() });
				}
				record.SetOutAt = pkg.ReadLong();
				record.Due = pkg.ReadLong();
				record.Exit = pkg.ReadVector3();
				record.Trapped = pkg.ReadBool();
				record.ByPortal = pkg.ReadBool();
				record.ActiveSeconds = pkg.ReadSingle();
				record.QuestBiome = pkg.ReadInt();
				record.Wanted = pkg.ReadInt();
				record.Buys = ReadItems(pkg);
				int plans = pkg.ReadInt();
				for (int i = 0; i < plans; i++)
				{
					record.Plans.Add(MemberPlan.Read(pkg));
				}
				record.Sea = TravelRoad.Decode(pkg.ReadByteArray());
				int boats = pkg.ReadInt();
				for (int i = 0; i < boats; i++)
				{
					record.Boats.Add(QuestBoat.Read(pkg));
				}
				record.PowersFelt = pkg.ReadInt();
				record.ModerLeft = pkg.ReadSingle();
				int windows = pkg.ReadInt();
				for (int i = 0; i < windows; i++)
				{
					float start = pkg.ReadSingle();
					record.ElderWindows.Add(new KeyValuePair<float, float>(start, pkg.ReadSingle()));
				}
				record.PaceThere = pkg.ReadSingle();
				record.PaceBack = pkg.ReadSingle();
				record.Jarl = pkg.ReadString();
				record.Guard = pkg.ReadString();
				record.GuardShift = (CityProfessions.Shift)pkg.ReadInt();
				record.HeldSince = pkg.ReadLong();
				int gone = pkg.ReadInt();
				for (int i = 0; i < gone; i++)
				{
					record.Gone.Add(pkg.ReadString());
				}
				record.ByNight = pkg.ReadBool();
				record.PackSeconds = pkg.ReadSingle();
				record.CalledAt = pkg.ReadLong();
				record.StartedAt = pkg.ReadLong();
				record.GoAt = pkg.ReadLong();
				record.NeedsSpend = pkg.ReadBool();
				record.NeedsTool = pkg.ReadBool();
				record.HookMeters = pkg.ReadSingle();
				return(record);
			}
			catch (System.Exception)
			{
				return(null);
			}
		}

		/// <summary>
		/// Writes a village's quests as bytes, each as Encode writes it
		/// </summary>
		/// <param name="records">The quests</param>
		/// <returns>The bytes, empty when there are none</returns>
		public static byte[] EncodeAll(List<QuestRecord> records)
		{
			if (records.Count == 0)
			{
				return(new byte[0]);
			}
			ZPackage pkg = new ZPackage();
			pkg.Write(records.Count);
			foreach (QuestRecord record in records)
			{
				pkg.Write(record.Encode());
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads a village's quests from bytes EncodeAll wrote, leaving out any that can't be read
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The quests, empty when there are none or they can't be read</returns>
		public static List<QuestRecord> DecodeAll(byte[] bytes)
		{
			List<QuestRecord> records = new List<QuestRecord>();
			if (bytes == null || bytes.Length == 0)
			{
				return(records);
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				int count = pkg.ReadInt();
				for (int i = 0; i < count; i++)
				{
					QuestRecord record = Decode(pkg.ReadByteArray());
					if (record != null)
					{
						records.Add(record);
					}
				}
			}
			catch (System.Exception)
			{
			}
			return(records);
		}
	}

	/// <summary>
	/// How a quest went for one viking, noted on it as it leaves (see QuestGame.OutcomeFor) and played out as it comes
	/// home (see VillageLife.ReturnFromQuest) - the quest, what it was for, the others on it, what it brings home, the
	/// tool it worked with and the durability that tool has left, what it ate, drank and spent of what it carried, how
	/// long it held a torch out (see QuestTorches.BurnSeconds), the share of its health it comes home at, how much each of
	/// its skills rose, the enemies it killed, when the quest set out, in ZNet time ticks, the name of the village it set
	/// out from, and for the viking who pulled the village's cart along, what the cart brings home
	/// </summary>
	internal class QuestOutcome
	{
		public QuestKind Kind;
		public string Item = "";
		public List<string> Companions = new List<string>();
		public List<KeyValuePair<string, int>> Loot = new List<KeyValuePair<string, int>>();
		public List<KeyValuePair<string, int>> CartLoot = new List<KeyValuePair<string, int>>();
		public string Tool = "";
		public float ToolLeft = -1f;
		public List<KeyValuePair<string, int>> Used = new List<KeyValuePair<string, int>>();
		public float TorchSeconds;

		/// <summary>
		/// The share of its health the viking comes home at, or 0 when it died on the quest and never comes home - one
		/// that comes home has QuestSim.HealthFloor at least
		/// </summary>
		public float HealthShare = 1f;

		/// <summary>
		/// Whether the viking died on the quest (see HealthShare)
		/// </summary>
		public bool Died
		{
			get
			{
				return(HealthShare <= 0f);
			}
		}

		/// <summary>
		/// Forgets companions who never came along on the quest after all
		/// </summary>
		/// <param name="names">Their names</param>
		public void ForgetCompanions(List<string> names)
		{
			foreach (string name in names)
			{
				Companions.Remove(name);
			}
		}

		public List<KeyValuePair<int, float>> Skills = new List<KeyValuePair<int, float>>();
		public int Kills;
		public long SetOutAt;
		public string Village = "";

		/// <summary>
		/// The share of its work the viking got done, less than 1 when the quest worked for less time to be home before
		/// night (see QuestRules.WorkOnRoad)
		/// </summary>
		public float Worked = 1f;

		/// <summary>
		/// Leaves out what the viking didn't get to when the quest works for only a share of its time - of what it and the
		/// cart bring home, keeping at least one of what the quest is for, of the enemies it killed and of how much its
		/// skills rose
		/// </summary>
		/// <param name="share">The share of its work the quest gets done, from 0 to 1</param>
		public void Cut(float share)
		{
			if (share >= 1f)
			{
				return;
			}
			Worked *= share;
			Loot = CutItems(Loot, share);
			CartLoot = CutItems(CartLoot, share);
			Kills = ((Kills > 0) ? Mathf.Max(1, Mathf.RoundToInt(Kills * share)) : 0);
			Skills = Skills.ConvertAll((KeyValuePair<int, float> skill) => new KeyValuePair<int, float>(skill.Key, skill.Value * share));
		}

		/// <summary>
		/// Takes a share of each of some items, leaving out those there's none left of and keeping at least one of what
		/// the quest is for, or of the first of them when there would be nothing left
		/// </summary>
		/// <param name="items">The items</param>
		/// <param name="share">The share, from 0 to 1</param>
		/// <returns>What's left of them</returns>
		private List<KeyValuePair<string, int>> CutItems(List<KeyValuePair<string, int>> items, float share)
		{
			List<KeyValuePair<string, int>> left = new List<KeyValuePair<string, int>>();
			foreach (KeyValuePair<string, int> item in items)
			{
				int count = Mathf.RoundToInt(item.Value * share);
				if (item.Key == Item && item.Value > 0)
				{
					count = Mathf.Max(1, count);
				}
				if (count > 0)
				{
					left.Add(new KeyValuePair<string, int>(item.Key, count));
				}
			}
			// The village's cart only comes home with something in it (see VillageLife.ReturnFromQuest)
			if (left.Count == 0 && items.Count > 0)
			{
				left.Add(new KeyValuePair<string, int>(items[0].Key, 1));
			}
			return(left);
		}

		/// <summary>
		/// Counts the time the quest's vikings stayed out for the morning toward the viking's cooldown and the end of
		/// Moder's power on it
		/// </summary>
		/// <param name="seconds">How long they stayed out, in seconds</param>
		public void StayOut(float seconds)
		{
			PowerReady -= seconds;
			ModerLeft -= seconds;
		}

		/// <summary>
		/// Works out the durability the viking's tool has left, worn by the share of the work it got done
		/// </summary>
		/// <param name="durability">The tool's durability as the viking left</param>
		/// <returns>Its durability now</returns>
		public float WornTo(float durability)
		{
			if (ToolLeft >= durability)
			{
				return(durability);
			}
			return((Worked < 1f) ? Mathf.Lerp(durability, ToolLeft, Worked) : ToolLeft);
		}

		/// <summary>
		/// The forsaken powers on the quest (see QuestPowers) - whether the viking used one, and when its cooldown ends if
		/// it did, in seconds from when it's back, every power it was under, one bit for each in the order of
		/// VikingPowers.Names, and how long Moder's power has left on it as it's back, in seconds, 0 or less when it has
		/// run out
		/// </summary>
		public bool UsedPower;
		public float PowerReady;
		public int PowersFelt;
		public float ModerLeft;

		/// <summary>
		/// The version of how an outcome is written, which a reader skips one written another way by
		/// </summary>
		private const int FormatVersion = 5;

		/// <summary>
		/// Writes the outcome as bytes
		/// </summary>
		/// <returns>The bytes</returns>
		public byte[] Encode()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(FormatVersion);
			pkg.Write((int)Kind);
			pkg.Write(Item);
			pkg.Write(Companions.Count);
			foreach (string name in Companions)
			{
				pkg.Write(name);
			}
			QuestRecord.WriteItems(pkg, Loot);
			pkg.Write(Tool);
			pkg.Write(ToolLeft);
			QuestRecord.WriteItems(pkg, Used);
			pkg.Write(TorchSeconds);
			pkg.Write(HealthShare);
			pkg.Write(Skills.Count);
			foreach (KeyValuePair<int, float> skill in Skills)
			{
				pkg.Write(skill.Key);
				pkg.Write(skill.Value);
			}
			pkg.Write(Kills);
			pkg.Write(SetOutAt);
			pkg.Write(Village);
			QuestRecord.WriteItems(pkg, CartLoot);
			pkg.Write(UsedPower);
			pkg.Write(PowerReady);
			pkg.Write(PowersFelt);
			pkg.Write(ModerLeft);
			pkg.Write(Worked);
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads an outcome from the bytes it's written as
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The outcome, or null when there's none or it can't be read</returns>
		public static QuestOutcome Decode(byte[] bytes)
		{
			if (bytes == null || bytes.Length == 0)
			{
				return(null);
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				if (pkg.ReadInt() != FormatVersion)
				{
					return(null);
				}
				QuestOutcome outcome = new QuestOutcome();
				outcome.Kind = (QuestKind)pkg.ReadInt();
				outcome.Item = pkg.ReadString();
				int companions = pkg.ReadInt();
				for (int i = 0; i < companions; i++)
				{
					outcome.Companions.Add(pkg.ReadString());
				}
				outcome.Loot = QuestRecord.ReadItems(pkg);
				outcome.Tool = pkg.ReadString();
				outcome.ToolLeft = pkg.ReadSingle();
				outcome.Used = QuestRecord.ReadItems(pkg);
				outcome.TorchSeconds = pkg.ReadSingle();
				outcome.HealthShare = pkg.ReadSingle();
				int skills = pkg.ReadInt();
				for (int i = 0; i < skills; i++)
				{
					int skill = pkg.ReadInt();
					outcome.Skills.Add(new KeyValuePair<int, float>(skill, pkg.ReadSingle()));
				}
				outcome.Kills = pkg.ReadInt();
				outcome.SetOutAt = pkg.ReadLong();
				outcome.Village = pkg.ReadString();
				outcome.CartLoot = QuestRecord.ReadItems(pkg);
				outcome.UsedPower = pkg.ReadBool();
				outcome.PowerReady = pkg.ReadSingle();
				outcome.PowersFelt = pkg.ReadInt();
				outcome.ModerLeft = pkg.ReadSingle();
				outcome.Worked = pkg.ReadSingle();
				return(outcome);
			}
			catch (System.Exception)
			{
				return(null);
			}
		}
	}
}
