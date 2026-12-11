using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of a village's own building pieces as it first stood - its prefab, where it stood, which way it faced, and
	/// how much wood it takes to build
	/// </summary>
	internal struct PieceRecord
	{
		public int Prefab;
		public Vector3 Position;
		public Quaternion Rotation;
		public int Wood;
	}

	/// <summary>
	/// Notes each village's own building pieces once, so its vikings can tell which have been destroyed and build them
	/// back
	/// </summary>
	/// <remarks>
	/// Whoever owns a village's generator notes its pieces in the generator's ZDO, the first time everything across
	/// the village has loaded, and again when they were noted by an older version - every piece of its houses, fences
	/// and pens that no player built (see Village.OwnsPiece). A piece is told apart from the rest by its prefab and
	/// where it stands, and only pieces in zones that have finished loading are judged
	/// </remarks>
	internal static class VillageRecords
	{
		/// <summary>
		/// On a farm's generator, its village's own building pieces, compressed
		/// </summary>
		public static readonly int RecordsKey = "kriona.VikingVillages.villageRecords".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, the version its pieces were noted with, so they're noted again when it's older
		/// </summary>
		public static readonly int RecordsVersionKey = "kriona.VikingVillages.villageRecordsVersion".GetStableHashCode();

		/// <summary>
		/// On a piece the mod placed or built back, which is the village's own whoever placed it, so it drops what it's
		/// built from as a player's piece does, but for its boss drops (see PieceDropPatches)
		/// </summary>
		public static readonly int BuiltKey = "kriona.VikingVillages.villageBuilt".GetStableHashCode();

		/// <summary>
		/// The version of how the pieces are written and which are noted, which a reader skips pieces written another
		/// way by
		/// </summary>
		private const int FormatVersion = 4;

		/// <summary>
		/// How far from where a piece stood one of its prefab can stand and still be it, in meters
		/// </summary>
		internal const float MatchReach = 0.5f;

		/// <summary>
		/// How far past a house's walls a noted piece still counts as part of the house, for telling whether it's in
		/// ruins, in meters
		/// </summary>
		private const float HousePieceReach = 1f;

		/// <summary>
		/// How a piece's position is written - in centimeters from the generator, no farther away than MaxOffset meters
		/// - and its rotation, as each angle in 65536ths of a turn
		/// </summary>
		private const float PositionScale = 100f;
		private const float MaxOffset = 320f;
		private const float AngleScale = 65536f / 360f;

		/// <summary>
		/// The wood each prefab takes to build, or -1 for a prefab that isn't a building piece
		/// </summary>
		private static readonly Dictionary<int, int> woodByPrefab = new Dictionary<int, int>();

		/// <summary>
		/// Each generator's pieces as last read, with the bytes they were read from
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<byte[], List<PieceRecord>>> cache = new Dictionary<ZDOID, KeyValuePair<byte[], List<PieceRecord>>>();

		/// <summary>
		/// The share of a house's noted pieces that have to stand for it to stand, for the vikings to call it home
		/// </summary>
		private const float StandingShare = 0.5f;

		/// <summary>
		/// Seconds each village's standing houses are kept before they're worked out again
		/// </summary>
		private const float StandingInterval = 5f;

		/// <summary>
		/// Each village's standing houses and when they were worked out, by its generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, List<VillagePaths.House>>> standingCache = new Dictionary<ZDOID, KeyValuePair<float, List<VillagePaths.House>>>();

		/// <summary>
		/// Seconds each village's missing pieces are kept before they're worked out again - every viking looking for work
		/// asks for them, and working them out goes through every noted piece and every piece standing across the village
		/// </summary>
		private const float MissingInterval = 3f;

		/// <summary>
		/// A village's missing pieces as last worked out - when, from which of its noted pieces, and those missing outside
		/// its ruins (see Missing) and in them (see MissingInRuins)
		/// </summary>
		private class MissingPieces
		{
			public float At;
			public byte[] Noted;
			public List<PieceRecord> Missing = new List<PieceRecord>();
			public List<PieceRecord> InRuins = new List<PieceRecord>();
		}

		/// <summary>
		/// Each village's missing pieces as last worked out, by its generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, MissingPieces> missingCache = new Dictionary<ZDOID, MissingPieces>();

		/// <summary>
		/// Which of a village's noted pieces lie in each of a list of its houses (see HouseMembers), with the noted pieces'
		/// bytes and the list of houses it was worked out for
		/// </summary>
		private class HouseIndex
		{
			public byte[] Noted;
			public List<VillagePaths.House> Houses;
			public List<int>[] Members;
		}

		/// <summary>
		/// Each village's index of the noted pieces in all its houses and in its core's houses, by its generator's ZDO -
		/// worked out again only once its noted pieces or its houses are read again, as a house's pieces are looked at
		/// every few seconds and a city notes thousands of pieces in dozens of houses
		/// </summary>
		private static readonly Dictionary<ZDOID, HouseIndex> houseIndex = new Dictionary<ZDOID, HouseIndex>();
		private static readonly Dictionary<ZDOID, HouseIndex> coreHouseIndex = new Dictionary<ZDOID, HouseIndex>();

		/// <summary>
		/// Seconds each village's damaged pieces are kept before they're worked out again - every viking looking for work
		/// asks for them, and working them out goes through every building piece loaded
		/// </summary>
		private const float DamagedInterval = 3f;

		/// <summary>
		/// The share of its most health a piece needs to count as whole rather than damaged
		/// </summary>
		private const float FullHealthShare = 0.999f;

		/// <summary>
		/// Each village's damaged pieces and when they were worked out, by its generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, List<WearNTear>>> damagedCache = new Dictionary<ZDOID, KeyValuePair<float, List<WearNTear>>>();

		/// <summary>
		/// A noted piece as it's written - its prefab, where it stood, its angles in degrees and the wood it takes to
		/// build
		/// </summary>
		internal struct WrittenPiece
		{
			public int Prefab;
			public Vector3 Position;
			public Vector3 Angles;
			public int Wood;
		}

		/// <summary>
		/// Notes a village's own building pieces in its generator, when they haven't been yet - once its farm's pieces have
		/// been put right (see FarmSupport.TrySupport), which lowers fences, takes some away and stacks stone under
		/// others, so what's noted is where they stand after, and none moved is taken for one gone
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with everything across it loaded</param>
		public static void TrySnapshot(Village village)
		{
			if (IsNoted(village) || !FarmSupport.Done(village.Zdo))
			{
				return;
			}
			Snapshot(village);
		}

		/// <summary>
		/// Checks whether a village's own building pieces have been noted, by this version
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when they have</returns>
		public static bool IsNoted(Village village)
		{
			return(village.Zdo.GetByteArray(RecordsKey) != null && village.Zdo.GetInt(RecordsVersionKey) == FormatVersion);
		}

		/// <summary>
		/// Notes a village's own building pieces in its generator
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with everything across it loaded</param>
		private static void Snapshot(Village village)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(village.Middle, village.Radius + Village.PieceMargin, zdos);
			Vector3 origin = village.Farm;
			List<PieceRecord> records = new List<PieceRecord>();
			foreach (ZDO zdo in zdos)
			{
				int wood = WoodCost(zdo.GetPrefab());
				// The village's fire is noted on its own, since it's built back as the village's (see Village.FireRecord).
				// A piece just taken down, like a signpost swapped for a sign, stays among the ZDOs until the game sends
				// its removal on, and isn't noted
				if (wood < 0 || zdo.GetLong(ZDOVars.s_creator, 0L) != 0L || zdo.GetBool(VillagePaths.BonfireKey) || ZDOMan.instance.m_destroySendList.Contains(zdo.m_uid))
				{
					continue;
				}
				Vector3 position = zdo.GetPosition();
				if (!village.OwnsPiece(position) || !InReach(origin, position))
				{
					continue;
				}
				PieceRecord record = new PieceRecord();
				record.Prefab = zdo.GetPrefab();
				record.Position = position;
				record.Rotation = zdo.GetRotation();
				record.Wood = wood;
				records.Add(record);
			}
			// The station upgrades its blueprint buildings were built without are noted where they were designed, so its
			// vikings build them as they would one destroyed
			int leftOut = 0;
			foreach (PieceRecord upgrade in VillageBlueprints.ReadLeftOut(village.Zdo))
			{
				if (upgrade.Wood >= 0 && InReach(origin, upgrade.Position) && !IsNotedAt(records, upgrade.Prefab, upgrade.Position))
				{
					records.Add(upgrade);
					leftOut++;
				}
			}
			Write(village.Zdo, origin, records);
			Plugin.Log.LogInfo("Noted " + records.Count + " building pieces of the village at " + village.Farm.ToString("F0") + ((leftOut > 0) ? ", " + leftOut + " of them station upgrades its blueprint buildings were built without, for its vikings to build" : ""));
		}

		/// <summary>
		/// Notes building pieces given to a village after its pieces were noted, so its vikings build them back too -
		/// nothing is noted when its pieces haven't been, since they'll be noted along with the rest
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="added">The pieces</param>
		public static void Add(Village village, List<PieceRecord> added)
		{
			if (added.Count == 0 || village.Zdo.GetByteArray(RecordsKey) == null || village.Zdo.GetInt(RecordsVersionKey) != FormatVersion)
			{
				return;
			}
			List<PieceRecord> records = new List<PieceRecord>(Read(village.Zdo));
			records.AddRange(added);
			Write(village.Zdo, village.Farm, records);
		}

		/// <summary>
		/// Lists a village's noted pieces that match
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="match">Which pieces to list</param>
		/// <returns>The pieces, or none before the village's pieces are noted</returns>
		public static List<PieceRecord> Find(Village village, System.Predicate<PieceRecord> match)
		{
			return(Read(village.Zdo).FindAll(match));
		}

		/// <summary>
		/// Forgets a village's noted pieces, so its vikings no longer build them back - nothing changes when the village's
		/// pieces haven't been noted
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="match">Which pieces to forget</param>
		/// <returns>How many were forgotten</returns>
		public static int Remove(Village village, System.Predicate<PieceRecord> match)
		{
			if (village.Zdo.GetByteArray(RecordsKey) == null || village.Zdo.GetInt(RecordsVersionKey) != FormatVersion)
			{
				return(0);
			}
			List<PieceRecord> records = new List<PieceRecord>(Read(village.Zdo));
			int removed = records.RemoveAll(match);
			if (removed > 0)
			{
				Write(village.Zdo, village.Farm, records);
			}
			return(removed);
		}

		/// <summary>
		/// Notes a village's piece as the piece put up in its place, or notes the new piece among the village's pieces
		/// when the old one wasn't - nothing changes when the village's pieces haven't been noted yet, since the new one
		/// is noted along with the rest
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="from">The prefab it's noted as</param>
		/// <param name="position">Where it stood</param>
		/// <param name="swapped">The piece put up in its place</param>
		public static void Swap(Village village, int from, Vector3 position, PieceRecord swapped)
		{
			if (village.Zdo.GetByteArray(RecordsKey) == null || village.Zdo.GetInt(RecordsVersionKey) != FormatVersion)
			{
				return;
			}
			List<PieceRecord> records = new List<PieceRecord>(Read(village.Zdo));
			int index = records.FindIndex((PieceRecord record) => record.Prefab == from && Vector3.Distance(record.Position, position) <= MatchReach);
			if (index < 0)
			{
				records.Add(swapped);
			}
			else
			{
				records[index] = swapped;
			}
			Write(village.Zdo, village.Farm, records);
		}

		/// <summary>
		/// Takes the pieces of some prefabs out of a village's noted pieces, so its vikings no longer build them back
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="unwanted">True for a prefab whose pieces are taken out, by its hash</param>
		/// <returns>How many were taken out</returns>
		public static int RemoveAll(Village village, System.Predicate<int> unwanted)
		{
			if (village.Zdo.GetByteArray(RecordsKey) == null || village.Zdo.GetInt(RecordsVersionKey) != FormatVersion)
			{
				return(0);
			}
			List<PieceRecord> records = new List<PieceRecord>(Read(village.Zdo));
			int removed = records.RemoveAll((PieceRecord record) => unwanted(record.Prefab));
			if (removed > 0)
			{
				Write(village.Zdo, village.Farm, records);
			}
			return(removed);
		}

		/// <summary>
		/// Counts a village's noted pieces, for the debug hover text of its fire
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How many, or -1 before they're noted</returns>
		public static int Count(Village village)
		{
			if (village.Zdo.GetByteArray(RecordsKey) == null)
			{
				return(-1);
			}
			return(Read(village.Zdo).Count);
		}

		/// <summary>
		/// Checks whether the vikings build a noted piece of a prefab back once it's gone - a building piece (see
		/// WoodCost), but not a pile of wood (see IsWoodPile)
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>True when they do</returns>
		private static bool BuiltBack(int prefab)
		{
			return(!IsWoodPile(prefab) && WoodCost(prefab) >= 0);
		}

		/// <summary>
		/// Checks whether a prefab is a pile of wood - one the vikings leave gone once it's taken down or burned, rather
		/// than building it back
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>True when it is</returns>
		private static bool IsWoodPile(int prefab)
		{
			return(woodPiles.Contains(prefab));
		}

		/// <summary>
		/// The piles of wood, by prefab hash (see IsWoodPile)
		/// </summary>
		private static readonly HashSet<int> woodPiles = new HashSet<int>
		{
			"wood_stack".GetStableHashCode(),
			"wood_fine_stack".GetStableHashCode(),
			"wood_core_stack".GetStableHashCode(),
			"wood_frost_stack".GetStableHashCode(),
			"wood_yggdrasil_stack".GetStableHashCode(),
			"blackwood_stack".GetStableHashCode()
		};

		/// <summary>
		/// Lists a village's noted pieces that no longer stand, among those in zones that have finished loading - leaving
		/// out the pieces of a house with none of its pieces standing, which is in ruins and built back last (see
		/// MissingInRuins), piles of wood (see IsWoodPile), and the village's portal and the sign on top of it while
		/// they can't be built back (see VillagePortals.HoldBack) - worked out again every MissingInterval seconds (see
		/// KeptMissing)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The missing pieces, a list of the caller's own, or none before the village's pieces are noted</returns>
		public static List<PieceRecord> Missing(Village village)
		{
			if (village == null || village.Zdo == null)
			{
				return(new List<PieceRecord>());
			}
			return(new List<PieceRecord>(KeptMissing(village).Missing));
		}

		/// <summary>
		/// Gets a village's missing pieces, outside its ruins and in them, as last worked out - working them out again once
		/// they're MissingInterval seconds old, its noted pieces have changed or one of them was built back (see
		/// ForgetMissing)
		/// </summary>
		/// <param name="village">The village, with its generator's ZDO</param>
		/// <returns>The missing pieces, kept for the village's callers to copy</returns>
		private static MissingPieces KeptMissing(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			byte[] noted = village.Zdo.GetByteArray(RecordsKey);
			if (missingCache.TryGetValue(id, out MissingPieces kept) && ReferenceEquals(kept.Noted, noted) && Time.time - kept.At < MissingInterval)
			{
				return(kept);
			}
			long start = PerfLog.Start();
			kept = FindMissing(village);
			kept.At = Time.time;
			kept.Noted = noted;
			missingCache[id] = kept;
			PerfLog.End(PerfLog.FindGroup, "missing pieces", start);
			return(kept);
		}

		/// <summary>
		/// Works out a village's noted pieces that no longer stand, among those in zones that have finished loading - the
		/// pieces of its houses in ruins apart from the rest, leaving out piles of wood (see IsWoodPile), and leaving out
		/// of the rest the village's portal and the sign on top of it while they can't be built back (see
		/// VillagePortals.HoldBack)
		/// </summary>
		/// <param name="village">The village, with its generator's ZDO</param>
		/// <returns>The missing pieces</returns>
		private static MissingPieces FindMissing(Village village)
		{
			MissingPieces found = new MissingPieces();
			List<PieceRecord> records = Read(village.Zdo);
			if (records.Count == 0)
			{
				return(found);
			}
			long start = PerfLog.Start();
			StandingPieces standing = Standing(village);
			start = PerfLog.Next(PerfLog.FindGroup, "standing pieces", start);
			bool[] inRuins = InRuins(village, records, standing);
			SettledZones zones = new SettledZones();
			for (int i = 0; i < records.Count; i++)
			{
				PieceRecord record = records[i];
				if (!BuiltBack(record.Prefab))
				{
					continue;
				}
				// A house in ruins has all of its pieces loaded and none of them standing, so they need no more looking at
				if (inRuins[i])
				{
					found.InRuins.Add(record);
					continue;
				}
				if (!zones.Settled(record.Position))
				{
					continue;
				}
				if (Stands(standing, record))
				{
					if (reportedMissing.Count > 0)
					{
						reportedMissing.Remove(MissingKey(record));
					}
					continue;
				}
				found.Missing.Add(record);
				ReportMissing(village, record);
			}
			PerfLog.End(PerfLog.FindGroup, "noted pieces checked", start);
			VillagePortals.HoldBack(village, found.Missing);
			return(found);
		}

		/// <summary>
		/// Whether the zones a run of noted pieces lie in have finished loading (see VillageRespawn.ZoneSettled), kept
		/// for the last zone asked about - a village's pieces are noted zone by zone, so one after another mostly lie in
		/// the same zone
		/// </summary>
		private class SettledZones
		{
			private bool known;
			private Vector2s zone;
			private bool settled;

			/// <summary>
			/// Checks whether the zone a point is in has finished loading, asking again only when it's another zone than
			/// the last point's
			/// </summary>
			/// <param name="point">The point</param>
			/// <returns>True when it has</returns>
			public bool Settled(Vector3 point)
			{
				Vector2s at = ZoneSystem.GetZone(point);
				if (!known || !at.Equals(zone))
				{
					known = true;
					zone = at;
					settled = VillageRespawn.ZoneSettled(at);
				}
				return(settled);
			}
		}

		/// <summary>
		/// Forgets a village's missing pieces as last worked out, so the next to ask works them out again - once one of
		/// them was built back
		/// </summary>
		/// <param name="village">The village</param>
		private static void ForgetMissing(Village village)
		{
			if (village != null && village.Zdo != null)
			{
				missingCache.Remove(village.Zdo.m_uid);
			}
		}

		/// <summary>
		/// The noted pieces written to the log as missing, by prefab and where they were noted to the decimeter, until
		/// they stand again
		/// </summary>
		private static readonly HashSet<(int, Vector3Int)> reportedMissing = new HashSet<(int, Vector3Int)>();

		/// <summary>
		/// Tells a noted piece apart from the rest, for the noted pieces written to the log as missing
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>Its prefab and where it was noted, to the decimeter</returns>
		private static (int, Vector3Int) MissingKey(PieceRecord record)
		{
			return((record.Prefab, Vector3Int.RoundToInt(record.Position * 10f)));
		}

		/// <summary>
		/// Writes to the log, in test or debug mode, a noted piece found missing the first time it's found so - its prefab,
		/// where it was noted and how high that is above the ground - counting it by prefab
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The piece</param>
		private static void ReportMissing(Village village, PieceRecord record)
		{
			if (!reportedMissing.Add(MissingKey(record)))
			{
				return;
			}
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(record.Prefab) : null);
			string name = ((prefab != null) ? prefab.name : "an unknown piece " + record.Prefab);
			TestLog.Count("Noted pieces found missing", name);
			if ((TestLog.On || Player.m_debugMode) && ZoneSystem.instance != null)
			{
				float above = record.Position.y - ZoneSystem.instance.GetGroundHeight(record.Position);
				Plugin.Log.LogInfo("Missing: the village at " + village.Farm.ToString("F0") + " has lost its " + name + " noted at " + record.Position.ToString("F1") + ", " + above.ToString("F2") + "m above the ground there");
			}
		}

		/// <summary>
		/// Writes to the log, in test or debug mode, a living viking's hit taking health from one of a village's noted
		/// pieces - who hit it and at what job, the piece, the damage and the health left - counting it by prefab
		/// </summary>
		/// <param name="wear">The piece hit</param>
		/// <param name="attacker">Who hit it, or null</param>
		/// <param name="before">The piece's health before the hit</param>
		public static void ReportHit(WearNTear wear, Character attacker, float before)
		{
			if (!(TestLog.On || Player.m_debugMode) || wear == null || !VikingCore.IsLivingViking(attacker))
			{
				return;
			}
			// A piece the hit destroyed has lost its ZDO by now, which leaves it no health
			ZDO zdo = ((wear.m_nview != null && wear.m_nview.IsValid()) ? wear.m_nview.GetZDO() : null);
			float after = ((zdo != null) ? zdo.GetFloat(ZDOVars.s_health, wear.m_health) : 0f);
			if (after >= before)
			{
				return;
			}
			string name = Utils.GetPrefabName(wear.gameObject);
			int prefab = name.GetStableHashCode();
			Vector3 position = wear.transform.position;
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo == null || !village.OwnsPiece(position) || !IsNotedAt(Read(village.Zdo), prefab, position))
				{
					continue;
				}
				TestLog.Count("Noted pieces hit by vikings", name);
				string job = (attacker.TryGetComponent(out VillageLife life) ? life.LogJob() : "not a village's");
				Plugin.Log.LogInfo("Piece hit: " + TestLog.Name(attacker, "F1") + " (" + job + ") hits the " + name + " at " + position.ToString("F1") + " of the village at " + village.Farm.ToString("F0") + " for " + (before - after).ToString("F0") + ", " + ((after > 0f) ? "leaving it " + after.ToString("F0") + " of " + wear.m_health.ToString("F0") + " health" : "destroying it"));
				return;
			}
		}

		/// <summary>
		/// Lists the noted pieces of a village's houses that are in ruins - every one of them, since none stands, but piles
		/// of wood (see IsWoodPile) - for the vikings to build back once the rest of the village is, worked out along with
		/// its other missing pieces (see KeptMissing)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The ruins' pieces, a list of the caller's own, or none before the village's pieces are noted</returns>
		public static List<PieceRecord> MissingInRuins(Village village)
		{
			if (village == null || village.Zdo == null)
			{
				return(new List<PieceRecord>());
			}
			return(new List<PieceRecord>(KeptMissing(village).InRuins));
		}

		/// <summary>
		/// Lists the houses of a village's core that still stand - with at least StandingShare of their noted pieces
		/// standing, or none noted, or not all of them in zones that have finished loading - which the vikings can call
		/// home, kept for StandingInterval seconds
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The standing houses</returns>
		public static List<VillagePaths.House> StandingCore(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			if (standingCache.TryGetValue(id, out KeyValuePair<float, List<VillagePaths.House>> kept) && Time.time - kept.Key < StandingInterval)
			{
				return(kept.Value);
			}
			List<VillagePaths.House> houses = new List<VillagePaths.House>();
			List<PieceRecord> records = Read(village.Zdo);
			StandingPieces standing = ((records.Count > 0) ? Standing(village) : null);
			List<VillagePaths.House> core = village.CoreHouses;
			List<int>[] members = HouseMembers(village, records, core, coreHouseIndex);
			SettledZones zones = new SettledZones();
			for (int h = 0; h < core.Count; h++)
			{
				int noted = 0;
				int stands = 0;
				bool settled = true;
				foreach (int index in members[h])
				{
					noted++;
					if (!zones.Settled(records[index].Position))
					{
						settled = false;
						break;
					}
					if (Stands(standing, records[index]))
					{
						stands++;
					}
				}
				if (HouseStands(noted, stands, settled))
				{
					houses.Add(core[h]);
				}
			}
			standingCache[id] = new KeyValuePair<float, List<VillagePaths.House>>(Time.time, houses);
			return(houses);
		}

		/// <summary>
		/// Checks whether a house still stands - with at least StandingShare of its noted pieces standing, or none noted,
		/// or not all of them in zones that have finished loading
		/// </summary>
		/// <param name="noted">How many of the village's noted pieces are in the house</param>
		/// <param name="stands">How many of those stand</param>
		/// <param name="settled">Whether they're all in zones that have finished loading</param>
		/// <returns>True when it stands</returns>
		internal static bool HouseStands(int noted, int stands, bool settled)
		{
			return(noted == 0 || !settled || stands >= noted * StandingShare);
		}

		/// <summary>
		/// Checks whether a house is in ruins - with noted pieces, all of them in zones that have finished loading and
		/// none of them standing
		/// </summary>
		/// <param name="noted">How many of the village's noted pieces are in the house</param>
		/// <param name="stands">How many of those stand</param>
		/// <param name="settled">Whether they're all in zones that have finished loading</param>
		/// <returns>True when it's in ruins</returns>
		internal static bool IsRuin(int noted, int stands, bool settled)
		{
			return(noted > 0 && settled && stands == 0);
		}

		/// <summary>
		/// Finds where the building pieces standing across a village are, by prefab and the square of the ground each
		/// stands over (see StandingPieces)
		/// </summary>
		/// <param name="village">The village, with its generator's ZDO</param>
		/// <returns>Where the pieces stand, kept for the village and filled again at the next call for it (see
		/// standingKept)</returns>
		private static StandingPieces Standing(Village village)
		{
			List<ZDO> zdos = standingZdos;
			zdos.Clear();
			VillageRespawn.ZdosNear(village.Middle, village.Radius + Village.PieceMargin, zdos);
			if (standingKept.TryGetValue(village.Zdo.m_uid, out StandingPieces standing))
			{
				standing.Clear();
			}
			else
			{
				standing = new StandingPieces();
				standingKept[village.Zdo.m_uid] = standing;
			}
			foreach (ZDO zdo in zdos)
			{
				int prefab = zdo.GetPrefab();
				if (WoodCost(prefab) >= 0)
				{
					standing.Add(prefab, zdo.GetPosition());
				}
			}
			zdos.Clear();
			return(standing);
		}

		/// <summary>
		/// The objects near a village as Standing gathers them, kept to fill again
		/// </summary>
		private static readonly List<ZDO> standingZdos = new List<ZDO>();

		/// <summary>
		/// Each village's pieces as Standing last found them, by its generator's ZDO - filled again each time it's
		/// called, so what it returns holds only until the next call for the village
		/// </summary>
		private static readonly Dictionary<ZDOID, StandingPieces> standingKept = new Dictionary<ZDOID, StandingPieces>();

		/// <summary>
		/// Marks a village's noted pieces that lie in its houses in ruins - houses with noted pieces, all of them in zones
		/// that have finished loading and none of them standing
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="records">Its noted pieces</param>
		/// <param name="standing">Where the pieces found stand</param>
		/// <returns>For each noted piece, by its place among them, whether it lies in a house in ruins</returns>
		private static bool[] InRuins(Village village, List<PieceRecord> records, StandingPieces standing)
		{
			bool[] inRuins = new bool[records.Count];
			foreach (List<int> inHouse in HouseMembers(village, records, village.Houses, houseIndex))
			{
				int noted = 0;
				int stands = 0;
				bool settled = true;
				// One piece standing, or one in a zone still loading, is enough to tell it isn't in ruins
				foreach (int index in inHouse)
				{
					noted++;
					if (!VillageRespawn.ZoneSettled(records[index].Position))
					{
						settled = false;
						break;
					}
					if (Stands(standing, records[index]))
					{
						stands++;
						break;
					}
				}
				if (IsRuin(noted, stands, settled))
				{
					foreach (int index in inHouse)
					{
						inRuins[index] = true;
					}
				}
			}
			return(inRuins);
		}

		/// <summary>
		/// Gets which of a village's noted pieces lie in each of a list of its houses - kept from the last time it was
		/// worked out for the same noted pieces and list of houses
		/// </summary>
		/// <param name="village">The village, with its generator's ZDO</param>
		/// <param name="records">Its noted pieces, as Read gives them for its generator</param>
		/// <param name="houses">The houses, like the village's Houses or CoreHouses</param>
		/// <param name="kept">The indexes kept for that list of houses, by village</param>
		/// <returns>For each house, by its place in the list, the places among the noted pieces of those in it, in
		/// order</returns>
		private static List<int>[] HouseMembers(Village village, List<PieceRecord> records, List<VillagePaths.House> houses, Dictionary<ZDOID, HouseIndex> kept)
		{
			ZDOID id = village.Zdo.m_uid;
			byte[] noted = village.Zdo.GetByteArray(RecordsKey);
			if (kept.TryGetValue(id, out HouseIndex index) && ReferenceEquals(index.Noted, noted) && ReferenceEquals(index.Houses, houses) && index.Members.Length == houses.Count)
			{
				return(index.Members);
			}
			index = new HouseIndex { Noted = noted, Houses = houses, Members = HouseMembers(houses, records, HousePieceReach) };
			kept[id] = index;
			return(index.Members);
		}

		/// <summary>
		/// Works out which noted pieces lie in each house, within padding past its walls (see Village.InHouse) - a piece
		/// in two houses counting for both
		/// </summary>
		/// <param name="houses">The houses</param>
		/// <param name="records">The noted pieces</param>
		/// <param name="padding">How far past a house's walls still counts, in meters</param>
		/// <returns>For each house, by its place in the list, the places among the noted pieces of those in it, in
		/// order</returns>
		internal static List<int>[] HouseMembers(List<VillagePaths.House> houses, List<PieceRecord> records, float padding)
		{
			List<int>[] members = new List<int>[houses.Count];
			for (int h = 0; h < houses.Count; h++)
			{
				VillagePaths.House house = houses[h];
				members[h] = new List<int>();
				// No point of the house, padding included, is farther from its middle than its corner past the padding
				float reach = Village.HouseHalf(house).magnitude + padding * 1.5f;
				float reachSquared = reach * reach;
				for (int i = 0; i < records.Count; i++)
				{
					Vector3 position = records[i].Position;
					float dx = position.x - house.Center.x;
					float dz = position.z - house.Center.z;
					if (dx * dx + dz * dz <= reachSquared && Village.InHouse(house, position, padding))
					{
						members[h].Add(i);
					}
				}
			}
			return(members);
		}

		/// <summary>
		/// Builds a village's missing piece back where it stood, as a piece no player built, with its place effect - a
		/// sign saying what the one there said (see VillageSigns.Restore), the village's portal and its sign as they were (see VillagePortals.Restore), and a
		/// piece of a city's gates marked as one again (see CityGates.Restore). A fence
		/// section or beehive nothing holds up where it stood is lowered onto the ground the way a farm's are as it's put
		/// right (see FarmSupport.SettlesOnGround and FarmSupport.SettleBuiltBack), and one over ground more than
		/// FenceDropMax down isn't built back. Nor is a piece that would stand wholly under the ground, where nothing holds
		/// it up, so the game would break it again at once (see FarmSupport.BuriedBuiltBack), or one that would settle
		/// somewhere it isn't taken for the one noted (see Matches). Any of these is forgotten among the village's pieces by
		/// the client that owns its generator (see LeaveOut)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The piece</param>
		/// <returns>False when it couldn't be - its prefab is unknown, its zone hasn't finished loading, it already
		/// stands, an active ward covers it, it's a fence section or beehive over ground too far down, it would stand
		/// wholly under the ground or it would settle away from where it was noted</returns>
		public static bool Rebuild(Village village, PieceRecord record)
		{
			if (village == null || ZNetScene.instance == null)
			{
				return(false);
			}
			GameObject prefab = ZNetScene.instance.GetPrefab(record.Prefab);
			// A ward put up while the viking gathered the wood keeps it from building there
			if (prefab == null || !VillageRespawn.ZoneSettled(record.Position) || StandsAt(record) || VillageLife.Warded(record.Position))
			{
				return(false);
			}
			GameObject instance = Object.Instantiate(prefab, record.Position, record.Rotation);
			WearNTear wear = instance.GetComponent<WearNTear>();
			if (wear != null && FarmSupport.SettlesOnGround(prefab.name) && !FarmSupport.SettleBuiltBack(wear, out float drop))
			{
				ZNetScene.instance.Destroy(instance);
				LeaveOut(village, record, prefab.name, "fence or beehive over ground too far down", "nothing holding it up there and the ground " + drop.ToString("F2") + "m below its bottom, farther than a fence section or beehive is lowered");
				return(false);
			}
			if (wear != null && FarmSupport.BuriedBuiltBack(wear))
			{
				ZNetScene.instance.Destroy(instance);
				LeaveOut(village, record, prefab.name, "wholly under the ground", "nothing holding it up there, as it would stand wholly under the ground");
				return(false);
			}
			// A piece that settled where it isn't taken for the one noted would leave the noted one missing, and be built
			// again and again on top of itself
			Vector3 settled = instance.transform.position;
			if (!Matches(record.Position, settled))
			{
				ZNetScene.instance.Destroy(instance);
				LeaveOut(village, record, prefab.name, "would settle away from where it was noted", "as it would settle at " + settled.ToString("F1") + ", " + Vector3.Distance(record.Position, settled).ToString("F2") + "m from where it was noted");
				return(false);
			}
			MarkBuilt(instance);
			if (wear != null)
			{
				wear.OnPlaced();
			}
			Piece piece = instance.GetComponent<Piece>();
			if (piece != null)
			{
				piece.m_placeEffect.Create(instance.transform.position, record.Rotation, instance.transform);
			}
			if (!VillagePortals.Restore(instance, village) && !CityGates.Restore(instance, village))
			{
				VillageSigns.Restore(instance, village, record.Position);
			}
			ForgetMissing(village);
			return(true);
		}

		/// <summary>
		/// Leaves a piece that can't stand where it was noted out of the village's pieces - a fence section or beehive
		/// over ground too far down to lower it onto, a piece wholly under the ground, or one that would settle away from
		/// where it was noted - the way a farm's is taken away as
		/// it's put right, so the vikings stop building it back - forgetting it when this client owns the village's
		/// generator, which keeps its noted pieces - and writes it to the log, counting it by why
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The piece</param>
		/// <param name="name">Its prefab's name</param>
		/// <param name="why">Why it isn't built back, for the count</param>
		/// <param name="detail">Why it isn't built back, for the log line</param>
		private static void LeaveOut(Village village, PieceRecord record, string name, string why, string detail)
		{
			bool forgotten = (village.Zdo != null && village.Zdo.IsOwner() && Remove(village, (PieceRecord noted) => noted.Prefab == record.Prefab && Vector3.Distance(noted.Position, record.Position) <= MatchReach) > 0);
			TestLog.Count("Pieces not built back, by why", why);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Rebuild: the village at " + village.Farm.ToString("F0") + " doesn't build back its " + name + " at " + record.Position.ToString("F1") + ", " + detail + ", " + (forgotten ? "so it's forgotten among its pieces" : "and it's left noted, as this client doesn't own the village"));
			}
		}

		/// <summary>
		/// Marks a piece the mod just placed or built back as the village's own (see PieceDropPatches), and
		/// fills it with all the fuel it holds when it burns any (see Fill)
		/// </summary>
		/// <param name="instance">The piece</param>
		public static void MarkBuilt(GameObject instance)
		{
			ZNetView view = ((instance != null) ? instance.GetComponent<ZNetView>() : null);
			if (view != null && view.GetZDO() != null)
			{
				view.GetZDO().Set(BuiltKey, true);
				Fill(instance, view.GetZDO());
			}
		}

		/// <summary>
		/// Fills a piece the village starts with that the game put there, like a torch in one of its farm's houses, with
		/// as much fuel as it holds, the way the pieces the mod places start out (see MarkBuilt)
		/// </summary>
		/// <param name="instance">The piece, which this client takes over when it burns fuel, so its fuel stays set</param>
		/// <returns>True when it burns fuel, so it was filled</returns>
		public static bool StartFull(GameObject instance)
		{
			ZNetView view = ((instance != null) ? instance.GetComponent<ZNetView>() : null);
			if (view == null || !view.IsValid() || FuelHeld(instance) <= 0f)
			{
				return(false);
			}
			if (!view.IsOwner())
			{
				view.ClaimOwnership();
			}
			Fill(instance, view.GetZDO());
			return(true);
		}

		/// <summary>
		/// Fills a piece the mod just placed or built back with as much fuel as it holds - a fire or light that burns
		/// out, a smelter or kiln that burns fuel, or a cooking station with a fire of its own, like the oven - and lights
		/// a light that can be put out, like a resin candle
		/// </summary>
		/// <param name="instance">The piece</param>
		/// <param name="zdo">Its ZDO</param>
		private static void Fill(GameObject instance, ZDO zdo)
		{
			float most = FuelHeld(instance);
			if (most > 0f)
			{
				zdo.Set(ZDOVars.s_fuel, most);
			}
			Fireplace fire = instance.GetComponent<Fireplace>();
			if (fire != null && fire.m_canTurnOff)
			{
				zdo.Set(ZDOVars.s_state, 1);
			}
		}

		/// <summary>
		/// Finds how much fuel a piece holds, when it burns any
		/// </summary>
		/// <param name="instance">The piece</param>
		/// <returns>The most fuel it holds, or 0 for one that burns none</returns>
		private static float FuelHeld(GameObject instance)
		{
			Fireplace fire = instance.GetComponent<Fireplace>();
			if (fire != null)
			{
				return(fire.m_infiniteFuel ? 0f : fire.m_maxFuel);
			}
			Smelter smelter = instance.GetComponent<Smelter>();
			if (smelter != null)
			{
				return((smelter.m_fuelItem != null) ? smelter.m_maxFuel : 0f);
			}
			CookingStation station = instance.GetComponent<CookingStation>();
			if (station != null)
			{
				return(station.m_useFuel ? station.m_maxFuel : 0f);
			}
			return(0f);
		}

		/// <summary>
		/// Forgets the pieces, the houses they lie in, the pieces found standing, standing houses and missing pieces worked
		/// out in the world being left, and the missing pieces written to the log
		/// </summary>
		public static void Forget()
		{
			cache.Clear();
			standingCache.Clear();
			missingCache.Clear();
			houseIndex.Clear();
			coreHouseIndex.Clear();
			standingKept.Clear();
			damagedCache.Clear();
			reportedMissing.Clear();
		}

		/// <summary>
		/// Lists the loaded building pieces in and around a village that are below full health, whoever built them - its
		/// houses, fences and pens, its fire, and what players have built there (see Village.OwnsPiece, which keeps a
		/// city's to the ground it built on), and those the mod built near it, like a city's dock - leaving out the
		/// world's own props with no Piece, like a fuling camp's lox ribs (see WoodCost), those inside an active ward and
		/// those the rain is still wearing down (see RainWorn). The list is worked out once every DamagedInterval seconds
		/// for each village and shared by its vikings, each getting a copy of its own without the pieces destroyed or
		/// repaired since
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The damaged pieces</returns>
		public static List<WearNTear> Damaged(Village village)
		{
			if (village == null || village.Zdo == null)
			{
				return(new List<WearNTear>());
			}
			ZDOID id = village.Zdo.m_uid;
			if (damagedCache.TryGetValue(id, out KeyValuePair<float, List<WearNTear>> kept) && Time.time - kept.Key < DamagedInterval)
			{
				return(kept.Value.FindAll(StillDamaged));
			}
			List<WearNTear> damaged = FindDamaged(village);
			damagedCache[id] = new KeyValuePair<float, List<WearNTear>>(Time.time, damaged);
			return(new List<WearNTear>(damaged));
		}

		/// <summary>
		/// Checks whether a piece from a village's kept damaged pieces is still there and still below full health
		/// </summary>
		/// <param name="wear">The piece</param>
		/// <returns>True when it is</returns>
		private static bool StillDamaged(WearNTear wear)
		{
			if (wear == null || wear.m_nview == null || !wear.m_nview.IsValid() || wear.m_health <= 0f)
			{
				return(false);
			}
			return(wear.m_nview.GetZDO().GetFloat(ZDOVars.s_health, wear.m_health) < wear.m_health * FullHealthShare);
		}

		/// <summary>
		/// Works out a village's damaged pieces, going through every building piece loaded (see Damaged)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The damaged pieces</returns>
		private static List<WearNTear> FindDamaged(Village village)
		{
			List<WearNTear> damaged = new List<WearNTear>();
			long start = PerfLog.Start();
			foreach (WearNTear wear in WearNTear.GetAllInstances())
			{
				// Something that wears with no Piece, like a fuling camp's lox ribs, is the world's own, never a building
				// piece (see WoodCost)
				if (wear == null || wear.m_nview == null || !wear.m_nview.IsValid() || wear.m_health <= 0f || wear.m_piece == null)
				{
					continue;
				}
				// Whether it's worn is looked at first, since it's the quickest to tell and leaves out most pieces
				ZDO zdo = wear.m_nview.GetZDO();
				float health = zdo.GetFloat(ZDOVars.s_health, wear.m_health);
				if (health >= wear.m_health * FullHealthShare)
				{
					continue;
				}
				if (!village.OwnsPiece(wear.transform.position) && !zdo.GetBool(VillagePaths.BonfireKey) && !BuiltNear(village, zdo, wear.transform.position))
				{
					continue;
				}
				// A ward keeps the vikings from repairing what's in it, the same as it keeps out players it doesn't
				// permit
				if (VillageLife.Warded(wear.transform.position))
				{
					continue;
				}
				if (!RainWorn(Wet(wear), health / wear.m_health))
				{
					damaged.Add(wear);
				}
			}
			PerfLog.End(PerfLog.FindGroup, "damaged pieces", start);
			return(damaged);
		}

		/// <summary>
		/// Checks whether a piece the mod placed or built back (see MarkBuilt) stands within PieceMargin of a village's
		/// zones - like a city's dock, which runs out past the ground it owns pieces on (see Village.OwnsPiece)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="zdo">The piece's ZDO</param>
		/// <param name="position">Where the piece stands</param>
		/// <returns>True when it does</returns>
		private static bool BuiltNear(Village village, ZDO zdo, Vector3 position)
		{
			return(zdo.GetBool(BuiltKey) && village.DistanceOutside(position) <= Village.PieceMargin);
		}

		/// <summary>
		/// How far down the rain wears a piece out in it, as a share of its health - the game's own floor (see
		/// WearNTear.UpdateWear), below which the rain never takes it
		/// </summary>
		internal const float RainWearFloor = 0.5f;

		/// <summary>
		/// Checks whether a damaged piece is left until it's dry - one the rain or water is still wearing down, while it's
		/// above RainWearFloor, since the wet would only take it down again and can never break it. One below the floor
		/// is repaired, wet or not, since something else did that
		/// </summary>
		/// <param name="wet">Whether the piece is being worn by the wet (see Wet)</param>
		/// <param name="healthShare">Its health, as a share of its most</param>
		/// <returns>True when it's left for now</returns>
		internal static bool RainWorn(bool wet, float healthShare)
		{
			return(wet && healthShare > RainWearFloor);
		}

		/// <summary>
		/// Checks whether a piece is being worn by the wet the way WearNTear.UpdateWear wears it - one that wears without a
		/// roof, out in the rain with no roof over it and no shield generator's dome around it, or under water. The game
		/// only works this out on the client that owns the piece, so it's worked out here for whichever client runs the
		/// village
		/// </summary>
		/// <param name="wear">The piece</param>
		/// <returns>True when it is</returns>
		private static bool Wet(WearNTear wear)
		{
			if (!wear.m_noRoofWear)
			{
				return(false);
			}
			Vector3 position = wear.transform.position;
			if (Floating.IsUnderWater(position, ref wear.m_previousWaterVolume))
			{
				return(true);
			}
			return(EnvMan.IsWet() && !ShieldGenerator.IsInsideShield(position) && !wear.HaveRoof());
		}

		/// <summary>
		/// Checks whether a noted piece stands among the pieces found
		/// </summary>
		/// <param name="standing">Where the pieces found stand</param>
		/// <param name="record">The piece</param>
		/// <returns>True when one of its prefab stands where it stood (see Matches)</returns>
		internal static bool Stands(StandingPieces standing, PieceRecord record)
		{
			return(standing.Has(record.Prefab, record.Position));
		}

		/// <summary>
		/// Picks out the pieces standing in a village that aren't any of its noted pieces, for the test log - none of the
		/// noted pieces of their prefab taken for them (see Matches)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="pieces">The pieces standing in it</param>
		/// <returns>The pieces not noted, or none before the village's pieces are noted</returns>
		public static List<Piece> Unnoted(Village village, List<Piece> pieces)
		{
			List<Piece> unnoted = new List<Piece>();
			if (village == null || village.Zdo == null)
			{
				return(unnoted);
			}
			List<PieceRecord> records = Read(village.Zdo);
			if (records.Count == 0)
			{
				return(unnoted);
			}
			foreach (Piece piece in pieces)
			{
				ZDO zdo = ((piece != null && piece.m_nview != null) ? piece.m_nview.GetZDO() : null);
				if (zdo != null && !IsNotedAt(records, zdo.GetPrefab(), zdo.GetPosition()))
				{
					unnoted.Add(piece);
				}
			}
			return(unnoted);
		}

		/// <summary>
		/// Checks whether a piece standing somewhere is one of a village's noted pieces (see Matches)
		/// </summary>
		/// <param name="records">The village's noted pieces</param>
		/// <param name="prefab">The piece's prefab hash</param>
		/// <param name="position">Where it stands</param>
		/// <returns>True when a noted piece of its prefab is taken for it</returns>
		internal static bool IsNotedAt(List<PieceRecord> records, int prefab, Vector3 position)
		{
			return(records.Exists((PieceRecord record) => record.Prefab == prefab && Matches(record.Position, position)));
		}

		/// <summary>
		/// Checks whether a noted piece stands, from the ZDOs around where it stood
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>True when one of its prefab stands where it stood (see Matches)</returns>
		public static bool StandsAt(PieceRecord record)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(record.Position, MatchReach, zdos);
			foreach (ZDO zdo in zdos)
			{
				if (zdo.GetPrefab() == record.Prefab && Matches(record.Position, zdo.GetPosition()))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// How far below where it was noted a piece can stand and still be the one noted, in meters - as far as a fence
		/// section is lowered onto the ground (see FarmSupport.Lower), with some to spare
		/// </summary>
		internal const float LoweredMost = 2.5f;

		/// <summary>
		/// Checks whether a piece standing somewhere is the one noted at a spot - within MatchReach of it, or straight below
		/// it by no more than LoweredMost, the way a fence section noted before it was lowered onto the ground stands
		/// </summary>
		/// <param name="noted">Where the piece was noted</param>
		/// <param name="standing">Where a piece of the same kind stands</param>
		/// <returns>True when it's the one</returns>
		internal static bool Matches(Vector3 noted, Vector3 standing)
		{
			if (Vector3.Distance(noted, standing) <= MatchReach)
			{
				return(true);
			}
			float drop = noted.y - standing.y;
			return(Utils.DistanceXZ(noted, standing) <= MatchReach && drop > 0f && drop <= LoweredMost);
		}

		/// <summary>
		/// Works out how much wood a prefab takes to build, as a player pays for it - the rest of what it takes is fetched
		/// from the village's chests and its hidden store (see PieceCosts). A cart or a ship isn't a building piece, since
		/// it moves - a village's are kept track of on their own (see VillageCarts and VillageShoreBoat) - and nor is
		/// something that wears with no Piece to build it from, like a fuling camp's lox ribs, which the world puts there
		/// and no one can build
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>The wood, 0 when it takes none, or -1 when it isn't a building piece</returns>
		public static int WoodCost(int prefab)
		{
			if (woodByPrefab.TryGetValue(prefab, out int wood))
			{
				return(wood);
			}
			GameObject asset = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			wood = -1;
			if (asset != null && asset.GetComponent<WearNTear>() != null && asset.GetComponent<Piece>() != null && asset.GetComponent<Vagon>() == null && asset.GetComponent<Ship>() == null)
			{
				wood = PieceCosts.WoodOf(prefab);
			}
			if (asset != null)
			{
				woodByPrefab[prefab] = wood;
			}
			return(wood);
		}

		/// <summary>
		/// Writes a village's pieces to its generator, compressed (see Encode)
		/// </summary>
		/// <param name="generator">The generator's ZDO, owned by this client</param>
		/// <param name="origin">Where the generator stands</param>
		/// <param name="records">The pieces</param>
		private static void Write(ZDO generator, Vector3 origin, List<PieceRecord> records)
		{
			List<WrittenPiece> pieces = new List<WrittenPiece>(records.Count);
			foreach (PieceRecord record in records)
			{
				WrittenPiece piece = new WrittenPiece();
				piece.Prefab = record.Prefab;
				piece.Position = record.Position;
				piece.Angles = record.Rotation.eulerAngles;
				piece.Wood = record.Wood;
				pieces.Add(piece);
			}
			generator.Set(RecordsKey, Utils.Compress(Encode(origin, pieces)));
			generator.Set(RecordsVersionKey, FormatVersion);
		}

		/// <summary>
		/// Checks whether a piece stands near enough the generator for its position to be written - no farther than
		/// MaxOffset from it on any axis
		/// </summary>
		/// <param name="origin">Where the generator stands</param>
		/// <param name="position">Where the piece stands</param>
		/// <returns>True when it does</returns>
		internal static bool InReach(Vector3 origin, Vector3 position)
		{
			Vector3 offset = position - origin;
			return(Mathf.Abs(offset.x) <= MaxOffset && Mathf.Abs(offset.y) <= MaxOffset && Mathf.Abs(offset.z) <= MaxOffset);
		}

		/// <summary>
		/// Writes a village's pieces, uncompressed - FormatVersion and the origin, each prefab and its wood once, then
		/// each piece by its prefab's place in that list, its position from the origin in centimeters and its angles in
		/// 65536ths of a turn - leaving out the pieces out of reach of the origin (see InReach), whose positions don't fit
		/// </summary>
		/// <param name="origin">Where the generator stands</param>
		/// <param name="pieces">The pieces</param>
		/// <returns>The bytes</returns>
		internal static byte[] Encode(Vector3 origin, List<WrittenPiece> pieces)
		{
			List<WrittenPiece> kept = pieces.FindAll((WrittenPiece piece) => InReach(origin, piece.Position));
			List<WrittenPiece> palette = new List<WrittenPiece>();
			Dictionary<int, int> paletteIndex = new Dictionary<int, int>();
			foreach (WrittenPiece piece in kept)
			{
				if (!paletteIndex.ContainsKey(piece.Prefab))
				{
					paletteIndex[piece.Prefab] = palette.Count;
					palette.Add(piece);
				}
			}
			ZPackage pkg = new ZPackage();
			pkg.Write(FormatVersion);
			pkg.Write(origin);
			pkg.Write(palette.Count);
			foreach (WrittenPiece entry in palette)
			{
				pkg.Write(entry.Prefab);
				pkg.Write(entry.Wood);
			}
			pkg.Write(kept.Count);
			foreach (WrittenPiece piece in kept)
			{
				Vector3 offset = (piece.Position - origin) * PositionScale;
				pkg.Write((ushort)paletteIndex[piece.Prefab]);
				pkg.Write((short)Mathf.RoundToInt(offset.x));
				pkg.Write((short)Mathf.RoundToInt(offset.y));
				pkg.Write((short)Mathf.RoundToInt(offset.z));
				pkg.Write(Angle(piece.Angles.x));
				pkg.Write(Angle(piece.Angles.y));
				pkg.Write(Angle(piece.Angles.z));
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Converts an angle to 65536ths of a turn
		/// </summary>
		/// <param name="degrees">The angle, in degrees</param>
		/// <returns>The angle as written</returns>
		internal static ushort Angle(float degrees)
		{
			return((ushort)(Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) * AngleScale) & 0xFFFF));
		}

		/// <summary>
		/// Reads a village's pieces from its generator, reusing what was read last while they haven't changed
		/// </summary>
		/// <param name="generator">The generator's ZDO</param>
		/// <returns>The pieces, or none when they haven't been noted</returns>
		private static List<PieceRecord> Read(ZDO generator)
		{
			byte[] bytes = generator.GetByteArray(RecordsKey);
			if (bytes == null)
			{
				return(new List<PieceRecord>());
			}
			if (cache.TryGetValue(generator.m_uid, out KeyValuePair<byte[], List<PieceRecord>> cached) && ReferenceEquals(cached.Key, bytes))
			{
				return(cached.Value);
			}
			List<PieceRecord> records = new List<PieceRecord>();
			try
			{
				foreach (WrittenPiece piece in Decode(Utils.Decompress(bytes)))
				{
					PieceRecord record = new PieceRecord();
					record.Prefab = piece.Prefab;
					record.Wood = piece.Wood;
					record.Position = piece.Position;
					record.Rotation = Quaternion.Euler(piece.Angles);
					records.Add(record);
				}
			}
			catch (System.Exception exception)
			{
				Plugin.Log.LogWarning("Couldn't read the building pieces noted for the village at " + generator.GetPosition().ToString("F0") + ": " + exception.Message);
				records.Clear();
			}
			cache[generator.m_uid] = new KeyValuePair<byte[], List<PieceRecord>>(bytes, records);
			return(records);
		}

		/// <summary>
		/// Reads a village's pieces as Encode wrote them, uncompressed
		/// </summary>
		/// <param name="bytes">The bytes</param>
		/// <returns>The pieces, with their angles in degrees from 0 up to a full turn, or none when they were written
		/// another way than FormatVersion</returns>
		/// <exception cref="System.Exception">The bytes are cut short or don't hold pieces</exception>
		internal static List<WrittenPiece> Decode(byte[] bytes)
		{
			List<WrittenPiece> pieces = new List<WrittenPiece>();
			ZPackage pkg = new ZPackage(bytes);
			if (pkg.ReadInt() != FormatVersion)
			{
				return(pieces);
			}
			Vector3 origin = pkg.ReadVector3();
			int paletteCount = pkg.ReadInt();
			int[] prefabs = new int[paletteCount];
			int[] woods = new int[paletteCount];
			for (int i = 0; i < paletteCount; i++)
			{
				prefabs[i] = pkg.ReadInt();
				woods[i] = pkg.ReadInt();
			}
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				int index = pkg.ReadUShort();
				Vector3 offset = new Vector3(pkg.ReadShort(), pkg.ReadShort(), pkg.ReadShort()) / PositionScale;
				Vector3 angles = new Vector3(pkg.ReadUShort(), pkg.ReadUShort(), pkg.ReadUShort()) / AngleScale;
				WrittenPiece piece = new WrittenPiece();
				piece.Prefab = prefabs[index];
				piece.Wood = woods[index];
				piece.Position = origin + offset;
				piece.Angles = angles;
				pieces.Add(piece);
			}
			return(pieces);
		}
	}
}
