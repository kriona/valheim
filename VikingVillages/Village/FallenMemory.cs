using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The dead each PC and NPC viking knew - the named vikings of its village who died while it lived there, for
	/// VillageFallen.MemoryDays game days - so it only ever talks about those it knew, and a viking new to a village says
	/// nothing of those who died before it came. It carries them with it when it moves to another village
	/// </summary>
	/// <remarks>
	/// A viking knew those of its village who died after it started knowing its village's dead (see Start) and after it
	/// joined (see VillageNewcomers.JoinedAtKey). It notes each on its own ZDO as it hears of the death (see
	/// VillageFallen), and the ones of its village it missed, unloaded or away, as it leaves for another village (see
	/// Village.Adopt) - until then it finds them in its village's (see VillageFallen.Deaths). The deaths are kept the way
	/// a village keeps them (see VillageFallen.Encode)
	/// </remarks>
	internal static class FallenMemory
	{
		/// <summary>
		/// On a PC or NPC viking, the dead it knew - each one's name as it was typed, who gave it, when it died in ZNet
		/// time ticks and whether it was a woman, earliest first
		/// </summary>
		private static readonly int KnownKey = "kriona.VikingVillages.vikingKnownDead".GetStableHashCode();

		/// <summary>
		/// On a PC or NPC viking, when it started knowing its village's dead, in ZNet time ticks - the first time its life
		/// ran
		/// </summary>
		private static readonly int SinceKey = "kriona.VikingVillages.vikingKnowsDeadSince".GetStableHashCode();

		/// <summary>
		/// One of the dead a viking remembers - its name as it's shown, filtered for its author's words, and whether it was
		/// a woman
		/// </summary>
		internal struct Dead
		{
			public string Name;
			public bool Woman;
		}

		/// <summary>
		/// Notes when a viking starts knowing its village's dead, the first time its life runs on its owner
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		public static void Start(ZDO viking)
		{
			if (viking != null && viking.IsOwner() && viking.GetLong(SinceKey, 0L) == 0L)
			{
				viking.Set(SinceKey, NetTime.Now());
			}
		}

		/// <summary>
		/// Notes a death of a village's viking on each of the village's vikings this client owns that knew them
		/// </summary>
		/// <param name="village">The village, or null when it isn't loaded here</param>
		/// <param name="death">The death</param>
		public static void NoteDeath(Village village, VillageFallen.Fallen death)
		{
			if (village == null)
			{
				return;
			}
			List<VillageFallen.Fallen> deaths = new List<VillageFallen.Fallen> { death };
			foreach (Character viking in village.Vikings())
			{
				if (viking != null && viking.m_nview != null && viking.m_nview.IsValid() && !viking.IsDead())
				{
					Note(viking.m_nview.GetZDO(), deaths);
				}
			}
		}

		/// <summary>
		/// Notes the deaths a viking knew of in the village it's leaving, so it remembers them in its new one
		/// </summary>
		/// <param name="viking">The viking's ZDO, owned by this client</param>
		/// <param name="generator">The generator of the village it's leaving, or null</param>
		public static void CatchUp(ZDO viking, ZDO generator)
		{
			Note(viking, VillageFallen.Deaths(generator));
		}

		/// <summary>
		/// Lists the dead a viking knew, from the last VillageFallen.MemoryDays game days - those it noted and those of its
		/// village it knew - each name once, leaving out any one of the village has taken since unless they're asked for
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="village">Its village, or null</param>
		/// <param name="withTaken">Whether to keep those whose names one of the village has taken since</param>
		/// <returns>The dead, in the order they died</returns>
		public static List<Dead> Remembered(Character viking, Village village, bool withTaken)
		{
			List<Dead> remembered = new List<Dead>();
			ZDO zdo = ((viking != null && viking.m_nview != null && viking.m_nview.IsValid()) ? viking.m_nview.GetZDO() : null);
			if (zdo == null)
			{
				return(remembered);
			}
			long since = SinceOf(zdo);
			List<VillageFallen.Fallen> known = Read(zdo);
			foreach (VillageFallen.Fallen death in VillageFallen.Deaths((village != null) ? village.Zdo : null))
			{
				if (Knew(since, death.Time))
				{
					known.Add(death);
				}
			}
			known.Sort((VillageFallen.Fallen a, VillageFallen.Fallen b) => a.Time.CompareTo(b.Time));
			List<string> names = new List<string>();
			foreach (VillageFallen.Fallen one in known)
			{
				names.Add(VikingNames.Filter(one.Name, one.Author).RemoveRichTextTags().Trim());
			}
			List<string> living = new List<string>();
			if (village != null && !withTaken)
			{
				foreach (Character other in village.Vikings())
				{
					living.Add(VikingNames.Get(other));
				}
			}
			HashSet<string> kept = new HashSet<string>(VillageFallen.FilterNames(names, living), System.StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < known.Count; i++)
			{
				if (kept.Remove(names[i]))
				{
					remembered.Add(new Dead { Name = names[i], Woman = known[i].Woman });
				}
			}
			return(remembered);
		}

		/// <summary>
		/// Lists the names of the dead a viking knew (see Remembered)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="village">Its village, or null</param>
		/// <param name="withTaken">Whether to keep those whose names one of the village has taken since</param>
		/// <returns>The names, in the order they died</returns>
		public static List<string> Names(Character viking, Village village, bool withTaken = false)
		{
			List<string> names = new List<string>();
			foreach (Dead dead in Remembered(viking, village, withTaken))
			{
				names.Add(dead.Name);
			}
			return(names);
		}

		/// <summary>
		/// Finds one of the dead a viking knew whose first name another viking goes by, without having known them - the
		/// last of them to die
		/// </summary>
		/// <param name="knew">The dead the first viking knew</param>
		/// <param name="otherKnew">The names of the dead the other knew</param>
		/// <param name="otherName">The other's name</param>
		/// <param name="dead">Set to the one found</param>
		/// <returns>True when there's one</returns>
		internal static bool Namesake(List<Dead> knew, List<string> otherKnew, string otherName, out Dead dead)
		{
			dead = new Dead();
			string first = VikingLoreSpeech.FirstName(otherName);
			if (first.Length == 0)
			{
				return(false);
			}
			HashSet<string> known = new HashSet<string>(otherKnew, System.StringComparer.OrdinalIgnoreCase);
			for (int i = knew.Count - 1; i >= 0; i--)
			{
				if (string.Equals(VikingLoreSpeech.FirstName(knew[i].Name), first, System.StringComparison.OrdinalIgnoreCase) && !known.Contains(knew[i].Name))
				{
					dead = knew[i];
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Keeps those of some of a village's dead a viking knew
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="village">Its village, or null</param>
		/// <param name="names">The names of the dead</param>
		/// <returns>Those it knew, in the order they came</returns>
		public static List<string> Known(Character viking, Village village, List<string> names)
		{
			return(Shared(names, Names(viking, village)));
		}

		/// <summary>
		/// Keeps the names in one list that are in another too, ignoring case
		/// </summary>
		/// <param name="names">The names, in the order kept</param>
		/// <param name="known">The names they have to be among</param>
		/// <returns>The names in both</returns>
		internal static List<string> Shared(List<string> names, List<string> known)
		{
			HashSet<string> knownSet = new HashSet<string>(known, System.StringComparer.OrdinalIgnoreCase);
			return(names.FindAll((string name) => knownSet.Contains(name)));
		}

		/// <summary>
		/// Works out from when a viking knew its village's dead
		/// </summary>
		/// <param name="started">When it started knowing them (see Start), or 0 before it did</param>
		/// <param name="joined">When it joined its village, or 0 when it's one the village started with</param>
		/// <param name="now">The time now</param>
		/// <returns>The later of the two - or now, before it started, so it knows none of them yet</returns>
		internal static long Since(long started, long joined, long now)
		{
			return(System.Math.Max((started != 0L) ? started : now, joined));
		}

		/// <summary>
		/// Checks whether a viking knew one of its village who died
		/// </summary>
		/// <param name="since">From when it knew its village's dead (see Since)</param>
		/// <param name="died">When they died</param>
		/// <returns>True when they died at that time or later</returns>
		internal static bool Knew(long since, long died)
		{
			return(died >= since);
		}

		/// <summary>
		/// Works out from when a viking knew its village's dead (see Since)
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>The time, in ZNet time ticks</returns>
		private static long SinceOf(ZDO viking)
		{
			return(Since(viking.GetLong(SinceKey, 0L), viking.GetLong(VillageNewcomers.JoinedAtKey, 0L), NetTime.Now()));
		}

		/// <summary>
		/// Notes those of some deaths of its village a viking knew on it, on the client that owns it, in the place of an
		/// earlier death of one with the same name
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <param name="deaths">The deaths</param>
		private static void Note(ZDO viking, List<VillageFallen.Fallen> deaths)
		{
			if (viking == null || !viking.IsOwner() || deaths.Count == 0)
			{
				return;
			}
			long since = SinceOf(viking);
			List<VillageFallen.Fallen> known = Read(viking);
			bool changed = false;
			foreach (VillageFallen.Fallen death in deaths)
			{
				if (Knew(since, death.Time) && !known.Exists((VillageFallen.Fallen one) => one.Time == death.Time && one.Name == death.Name))
				{
					VillageFallen.AddDeath(known, death);
					changed = true;
				}
			}
			if (changed)
			{
				viking.Set(KnownKey, VillageFallen.Encode(known));
			}
		}

		/// <summary>
		/// Reads the dead a viking noted, from the last VillageFallen.MemoryDays game days
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>The deaths, earliest first - none when it noted none or they can't be read</returns>
		private static List<VillageFallen.Fallen> Read(ZDO viking)
		{
			byte[] bytes = viking.GetByteArray(KnownKey);
			if (bytes == null || EnvMan.instance == null)
			{
				return(new List<VillageFallen.Fallen>());
			}
			List<VillageFallen.Fallen> decoded = VillageFallen.Decode(bytes, NetTime.Now() - NetTime.Ticks(EnvMan.instance.m_dayLengthSec * VillageFallen.MemoryDays));
			return(decoded ?? new List<VillageFallen.Fallen>());
		}
	}
}
