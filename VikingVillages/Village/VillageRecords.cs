using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of a village's own building pieces as it first stood - its prefab, where it stood, which way it faced, and
	/// how much wood it takes to build - and the skin that makes it one of Dvergr Build Pieces' pieces, or 0 (see
	/// DvergrPiecesLink)
	/// </summary>
	internal struct PieceRecord
	{
		public int Prefab;
		public int Skin;
		public Vector3 Position;
		public Quaternion Rotation;
		public int Wood;

		/// <summary>
		/// Gets a number shared by every record of the same piece, told apart by both its prefab and its skin
		/// </summary>
		public int Kind => (Skin == 0) ? Prefab : unchecked(Prefab * 397 ^ Skin);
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
		private const int FormatVersion = 5;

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
		/// The wood each prefab takes to build, by its hash and skin, or -1 for a prefab that isn't a building piece
		/// </summary>
		private static readonly Dictionary<(int, int), int> woodByPrefab = new Dictionary<(int, int), int>();

		/// <summary>
		/// A generator's pieces as last read - the bytes they were read from, and the array last seen to hold the same
		/// bytes, which is another one each time the ZDO comes from another player (see NotedBytes)
		/// </summary>
		private class ReadPieces
		{
			public byte[] Bytes;
			public byte[] Seen;
			public List<PieceRecord> Records;
		}

		/// <summary>
		/// Each generator's pieces as last read
		/// </summary>
		private static readonly Dictionary<ZDOID, ReadPieces> cache = new Dictionary<ZDOID, ReadPieces>();

		/// <summary>
		/// The share of a house's noted pieces that have to stand for it to stand, for the vikings to call it home
		/// </summary>
		private const float StandingShare = 0.5f;

		/// <summary>
		/// The oldest a village's standing houses may be when they're asked for, in seconds, before they're worked out again
		/// at once (see StandingOutdated) - they're mostly far newer, worked out again over a run of frames with its
		/// missing pieces, but a piece built back starts that over, and it waits while no one asks
		/// </summary>
		internal const float StandingMaxAge = 30f;

		/// <summary>
		/// Seconds each village's missing pieces and standing houses are kept before they're worked out again - every
		/// viking looking for work asks for them, and working them out goes through every noted piece and every piece
		/// standing across the village
		/// </summary>
		private const float MissingInterval = 3f;

		/// <summary>
		/// Seconds after a village's missing pieces were last asked for that they're still worked out again as they
		/// grow old (see UpdateScans) - a village no one asks about is left until someone does
		/// </summary>
		private const float MissingWantedFor = 10f;

		/// <summary>
		/// The time a frame spends finding the pieces below full health and working out villages' missing pieces again, in
		/// milliseconds (see UpdateScans) - a city's take a few milliseconds each, so they're spread over the frames after
		/// </summary>
		private const double ScanBudget = 0.5;

		/// <summary>
		/// How many pieces are checked between looks at the time a frame's scan has taken (see ScanStep and LookForWorn)
		/// </summary>
		private const int ScanCheckEvery = 256;

		/// <summary>
		/// A village's missing pieces as last worked out - when, from which of its noted pieces, when they were last asked
		/// for, and those missing outside its ruins (see Missing) and in them (see MissingInRuins) - with the houses of its
		/// core they were worked out for, and those of them that stand (see StandingCore)
		/// </summary>
		private class MissingPieces
		{
			public float At;
			public byte[] Noted;
			public float Asked;
			public List<PieceRecord> Missing = new List<PieceRecord>();
			public List<PieceRecord> InRuins = new List<PieceRecord>();
			public List<VillagePaths.House> Core;
			public List<VillagePaths.House> StandingCore = new List<VillagePaths.House>();
		}

		/// <summary>
		/// Each village's missing pieces as last worked out, by its generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, MissingPieces> missingCache = new Dictionary<ZDOID, MissingPieces>();

		/// <summary>
		/// A village's missing pieces and standing houses being worked out again over a run of frames (see UpdateScans) -
		/// the village, the noted pieces and the core's houses it started from, when it started, where it's got to in the
		/// zones across the village, in the noted pieces and in the core's houses, and what it has found so far. Loading
		/// holds the zones that hadn't finished loading when their pieces were gathered, since one that finishes while the
		/// scan runs would have its houses taken for fallen
		/// </summary>
		private class MissingScan
		{
			public bool Running;
			public Village Village;
			public ZDOID Id;
			public byte[] Noted;
			public List<PieceRecord> Records;
			public float StartedAt;
			public StandingPieces Standing = new StandingPieces();
			public Vector2s Min;
			public int Rows;
			public int Zones;
			public int Zone;
			public bool[] InRuins;
			public int Next;
			public SettledZones Settled;
			public List<VillagePaths.House> Core;
			public HashSet<Vector2s> Loading = new HashSet<Vector2s>();
			public SettledZones HousesSettled;
			public int NextHouse;
			public MissingPieces Found;
		}

		/// <summary>
		/// Each village's scan for its missing pieces, by its generator's ZDO - kept between scans, so the pieces found
		/// standing are filled again into the same lists (see StandingPieces.Clear)
		/// </summary>
		private static readonly Dictionary<ZDOID, MissingScan> missingScans = new Dictionary<ZDOID, MissingScan>();

		/// <summary>
		/// The scans UpdateScans works on this frame, kept to fill again
		/// </summary>
		private static readonly List<MissingScan> runningScans = new List<MissingScan>();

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
		/// Every building piece loaded that's below full health, whatever village it's in, when the look that found them
		/// started and when they were last asked for, by Time.time - found every DamagedInterval seconds for all the
		/// villages, which each pick theirs from it (see FindDamaged), so the loaded pieces are gone through once rather
		/// than once for each village
		/// </summary>
		private static readonly List<WearNTear> worn = new List<WearNTear>();
		private static float wornFound = float.MinValue;
		private static float wornAsked = float.MinValue;

		/// <summary>
		/// The look for pieces below full health under way (see LookForWorn) - what it has found so far, when it started,
		/// by Time.time, and how many of the loaded pieces it has left, or -1 with none under way
		/// </summary>
		private static readonly HashSet<WearNTear> wornSoFar = new HashSet<WearNTear>();
		private static float wornLookStarted;
		private static int wornLeft = -1;

		/// <summary>
		/// The oldest the pieces below full health may be when they're asked for, in seconds, before they're found again at
		/// once, and how long after they were last asked for they're still found again as they grow old
		/// </summary>
		private const float WornMaxAge = 6f;

		/// <summary>
		/// A noted piece as it's written - its prefab and skin, where it stood, its angles in degrees and the wood it takes
		/// to build
		/// </summary>
		internal struct WrittenPiece
		{
			public int Prefab;
			public int Skin;
			public Vector3 Position;
			public Vector3 Angles;
			public int Wood;
		}

		/// <summary>
		/// Notes a village's own building pieces in its generator, when they haven't been yet - once its farm's pieces have
		/// been put right (see VillageSupport.TrySupport), which lowers fences, takes some away and stacks stone under
		/// others, so what's noted is where they stand after, and none moved is taken for one gone
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with everything across it loaded</param>
		public static void TrySnapshot(Village village)
		{
			if (IsNoted(village) || !VillageSupport.Done(village.Zdo))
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
				int skin = DvergrPiecesLink.SkinOf(zdo);
				int wood = WoodCost(zdo.GetPrefab(), skin);
				// The village's fire is noted on its own, since it's built back as the village's (see Village.FireRecord).
				// A piece just taken down, like a signpost swapped for a sign, stays among the ZDOs until the game sends
				// its removal on, and isn't noted
				if (wood < 0 || zdo.GetLong(ZDOVars.s_creator, 0L) != 0L || zdo.GetBool(VillagePaths.BonfireKey) || ZDOMan.instance.m_destroySendList.Contains(zdo.m_uid))
				{
					continue;
				}
				Vector3 position = zdo.GetPosition();
				// A charred fortress beside the village is the world's own
				if (!village.OwnsPiece(position) || !InReach(origin, position) || (ReinforcedGrausten.Is(zdo.GetPrefab()) && !ReinforcedGrausten.IsBuilt(zdo)))
				{
					continue;
				}
				PieceRecord record = new PieceRecord();
				record.Prefab = zdo.GetPrefab();
				record.Skin = skin;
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
			Plugin.Log.LogInfo("Noted " + records.Count + " building pieces of the village at " + Coords.Of(village.Farm) + ((leftOut > 0) ? ", " + leftOut + " of them station upgrades its blueprint buildings were built without, for its vikings to build" : ""));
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
		/// Lists all a village's noted pieces without copying them - the same list each time until the pieces noted
		/// change, so a caller can tell when they have
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The pieces, a list shared with other callers, which isn't to be changed - or a new empty list before
		/// the village's pieces are noted</returns>
		public static List<PieceRecord> All(Village village)
		{
			return(Read(village.Zdo));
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
			List<PieceRecord> noted = Read(village.Zdo);
			if (!noted.Exists(match))
			{
				return(0);
			}
			List<PieceRecord> records = new List<PieceRecord>(noted);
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
			System.Predicate<PieceRecord> match = (PieceRecord record) => unwanted(record.Prefab);
			// The noted pieces are only copied once one is to be taken out, as a city notes thousands and this is checked
			// every few seconds
			List<PieceRecord> noted = Read(village.Zdo);
			if (!noted.Exists(match))
			{
				return(0);
			}
			List<PieceRecord> records = new List<PieceRecord>(noted);
			int removed = records.RemoveAll(match);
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
		/// Checks whether the vikings build a noted piece back once it's gone - a building piece (see WoodCost), but not a
		/// pile of wood (see IsWoodPile) or a city's feast, which those delivering its food set out (see CityFeasts)
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>True when they do</returns>
		private static bool BuiltBack(PieceRecord record)
		{
			return(!IsWoodPile(record.Prefab) && !CityFeasts.IsServed(record.Prefab) && WoodCost(record.Prefab, record.Skin) >= 0);
		}

		/// <summary>
		/// Names a noted piece - its prefab's name, or its own when it's one of Dvergr Build Pieces' pieces
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>The name, or null when it isn't known</returns>
		internal static string NameOf(PieceRecord record)
		{
			string name = DvergrPiecesLink.NameOf(record.Prefab, record.Skin);
			if (name != null)
			{
				return(name);
			}
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(record.Prefab) : null);
			return((prefab != null) ? prefab.name : null);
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
		/// they can't be built back (see VillagePortals.HoldBack) - worked out again over the frames after they're
		/// MissingInterval seconds old (see KeptMissing)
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
		/// Gets a village's missing pieces, outside its ruins and in them, as last worked out - starting to work them out
		/// again over the frames after once they're MissingInterval seconds old (see UpdateScans), and working them out at
		/// once when there are none for its noted pieces as they are, the first time it's asked about or after its noted
		/// pieces changed
		/// </summary>
		/// <param name="village">The village, with its generator's ZDO</param>
		/// <returns>The missing pieces, kept for the village's callers to copy</returns>
		private static MissingPieces KeptMissing(Village village)
		{
			byte[] noted = NotedBytes(village.Zdo);
			if (missingCache.TryGetValue(village.Zdo.m_uid, out MissingPieces kept) && ReferenceEquals(kept.Noted, noted))
			{
				kept.Asked = Time.time;
				if (Time.time - kept.At >= MissingInterval)
				{
					StartScan(village, noted, false);
				}
				return(kept);
			}
			return(ScanNow(village, noted));
		}

		/// <summary>
		/// Works out a village's missing pieces and standing houses at once, starting over any scan for them under way
		/// </summary>
		/// <param name="village">The village, with its generator's ZDO</param>
		/// <param name="noted">Its noted pieces' bytes (see NotedBytes)</param>
		/// <returns>What was found, kept for the village's callers</returns>
		private static MissingPieces ScanNow(Village village, byte[] noted)
		{
			long start = PerfLog.Start();
			MissingScan scan = StartScan(village, noted, true);
			ScanStep(scan, System.Diagnostics.Stopwatch.GetTimestamp(), double.MaxValue, false);
			MissingPieces kept = FinishScan(scan);
			kept.Asked = Time.time;
			PerfLog.End(PerfLog.FindGroup, "missing pieces", start);
			return(kept);
		}

		/// <summary>
		/// Starts working out a village's missing pieces again (see ScanStep), unless they're already being worked out from
		/// the same noted pieces and houses
		/// </summary>
		/// <param name="village">The village, with its generator's ZDO</param>
		/// <param name="noted">Its noted pieces' bytes (see NotedBytes)</param>
		/// <param name="over">Whether to start over when they're already being worked out</param>
		/// <returns>The scan</returns>
		private static MissingScan StartScan(Village village, byte[] noted, bool over)
		{
			ZDOID id = village.Zdo.m_uid;
			if (!missingScans.TryGetValue(id, out MissingScan scan))
			{
				scan = new MissingScan();
				missingScans[id] = scan;
			}
			else if (!over && scan.Running && ReferenceEquals(scan.Village, village) && ReferenceEquals(scan.Noted, noted) && ReferenceEquals(scan.Core, village.CoreHouses))
			{
				return(scan);
			}
			scan.Running = true;
			scan.Village = village;
			scan.Id = id;
			scan.Noted = noted;
			scan.Records = Read(village.Zdo);
			scan.StartedAt = Time.time;
			scan.Standing.Clear();
			VillageRespawn.ZonesNear(village.Middle, village.Radius + Village.PieceMargin, out Vector2s min, out Vector2s max);
			scan.Min = min;
			scan.Rows = max.y - min.y + 1;
			scan.Zones = (max.x - min.x + 1) * scan.Rows;
			scan.Zone = 0;
			scan.InRuins = null;
			scan.Next = 0;
			scan.Settled = new SettledZones(null);
			scan.Core = village.CoreHouses;
			scan.Loading.Clear();
			scan.HousesSettled = new SettledZones(scan.Loading);
			scan.NextHouse = 0;
			scan.Found = new MissingPieces();
			return(scan);
		}

		/// <summary>
		/// Carries on finding the pieces below full health (see UpdateWorn), then working out villages' missing pieces and
		/// standing houses that are being worked out again, for up to ScanBudget milliseconds of the frame in all, keeping
		/// each once it's done - dropping a scan whose village has unloaded, whose noted pieces or houses have changed or
		/// that no one has asked about for MissingWantedFor seconds. Call it every frame
		/// </summary>
		public static void UpdateScans()
		{
			long frameStart = System.Diagnostics.Stopwatch.GetTimestamp();
			UpdateWorn(frameStart);
			if (missingScans.Count == 0)
			{
				return;
			}
			runningScans.Clear();
			foreach (MissingScan scan in missingScans.Values)
			{
				if (scan.Running)
				{
					runningScans.Add(scan);
				}
			}
			if (runningScans.Count == 0)
			{
				return;
			}
			foreach (MissingScan scan in runningScans)
			{
				if (OverBudget(frameStart, ScanBudget))
				{
					break;
				}
				if (!StillWanted(scan))
				{
					scan.Running = false;
					missingScans.Remove(scan.Id);
					continue;
				}
				if (!ScanStep(scan, frameStart, ScanBudget, true))
				{
					break;
				}
				FinishScan(scan);
			}
			runningScans.Clear();
		}

		/// <summary>
		/// Checks whether a village's missing pieces being worked out again are still wanted - its village loaded, with
		/// the same noted pieces and houses, and asked about in the last MissingWantedFor seconds
		/// </summary>
		/// <param name="scan">The scan</param>
		/// <returns>True when they are</returns>
		private static bool StillWanted(MissingScan scan)
		{
			if (!missingCache.TryGetValue(scan.Id, out MissingPieces kept) || Time.time - kept.Asked > MissingWantedFor)
			{
				return(false);
			}
			Village village = scan.Village;
			if (village.Zdo == null || village.Zdo.m_uid != scan.Id || !ReferenceEquals(NotedBytes(village.Zdo), scan.Noted) || !ReferenceEquals(village.CoreHouses, scan.Core))
			{
				return(false);
			}
			foreach (Village loaded in Village.Loaded())
			{
				if (ReferenceEquals(loaded, village))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Carries on working out a village's missing pieces (see ScanPieces), then which houses of its core stand (see
		/// ScanHouses)
		/// </summary>
		/// <param name="scan">The scan</param>
		/// <param name="frameStart">When the frame's work on the scans started, as a Stopwatch timestamp</param>
		/// <param name="budget">How long the frame's work on them may take, in milliseconds</param>
		/// <param name="background">Whether it's spread over frames, timed as a part of the plugin's update, rather than
		/// for a viking looking for work</param>
		/// <returns>True once it's done, false when the time ran out first</returns>
		private static bool ScanStep(MissingScan scan, long frameStart, double budget, bool background)
		{
			return(ScanPieces(scan, frameStart, budget, background) && ScanHouses(scan, frameStart, budget, background));
		}

		/// <summary>
		/// Carries on working out which houses of a village's core stand (see HouseStands), a house at a time, from the
		/// pieces its scan found standing
		/// </summary>
		/// <param name="scan">The scan, done with its pieces</param>
		/// <param name="frameStart">When the frame's work on the scans started, as a Stopwatch timestamp</param>
		/// <param name="budget">How long the frame's work on them may take, in milliseconds</param>
		/// <param name="background">Whether it's spread over frames, timed as a part of the plugin's update, rather than
		/// for a viking looking for work</param>
		/// <returns>True once it's done, false when the time ran out first</returns>
		private static bool ScanHouses(MissingScan scan, long frameStart, double budget, bool background)
		{
			if (scan.NextHouse >= scan.Core.Count)
			{
				return(true);
			}
			if (OverBudget(frameStart, budget))
			{
				return(false);
			}
			long start = PerfLog.Start();
			List<int>[] members = HouseMembers(scan.Village, scan.Records, scan.Core, coreHouseIndex);
			while (scan.NextHouse < scan.Core.Count)
			{
				int h = scan.NextHouse;
				scan.NextHouse++;
				if (HouseStands(scan.Standing, scan.Records, members[h], scan.HousesSettled.Settled))
				{
					scan.Found.StandingCore.Add(scan.Core[h]);
				}
				if (OverBudget(frameStart, budget))
				{
					break;
				}
			}
			PerfLog.End((background ? PerfLog.ModGroup : PerfLog.FindGroup), (background ? "VillageRecords standing houses" : "standing houses"), start);
			return(scan.NextHouse >= scan.Core.Count);
		}

		/// <summary>
		/// Carries on working out a village's noted pieces that no longer stand, among those in zones that have finished
		/// loading - first finding the pieces standing a zone at a time across the village, then which of its houses are in
		/// ruins, then going through its noted pieces, the pieces of its houses in ruins kept apart from the rest, leaving
		/// out piles of wood (see IsWoodPile)
		/// </summary>
		/// <param name="scan">The scan</param>
		/// <param name="frameStart">When the frame's work on the scans started, as a Stopwatch timestamp</param>
		/// <param name="budget">How long the frame's work on them may take, in milliseconds</param>
		/// <param name="background">Whether it's spread over frames, timed as a part of the plugin's update, rather than
		/// for a viking looking for work</param>
		/// <returns>True once it's done, false when the time ran out first</returns>
		private static bool ScanPieces(MissingScan scan, long frameStart, double budget, bool background)
		{
			List<PieceRecord> records = scan.Records;
			if (records.Count == 0)
			{
				return(true);
			}
			string group = (background ? PerfLog.ModGroup : PerfLog.FindGroup);
			long start = PerfLog.Start();
			if (scan.Zone < scan.Zones)
			{
				List<ZDO> zdos = standingZdos;
				while (scan.Zone < scan.Zones)
				{
					int x = scan.Min.x + scan.Zone / scan.Rows;
					int y = scan.Min.y + scan.Zone % scan.Rows;
					Vector2s zone = new Vector2s(x, y);
					if (!VillageRespawn.ZoneSettled(zone))
					{
						scan.Loading.Add(zone);
					}
					zdos.Clear();
					VillageRespawn.ZdosInZone(x, y, zdos);
					AddStanding(scan.Standing, zdos);
					zdos.Clear();
					scan.Zone++;
					if (OverBudget(frameStart, budget))
					{
						break;
					}
				}
				string standingPart = (background ? "VillageRecords standing pieces" : "standing pieces");
				if (scan.Zone < scan.Zones)
				{
					PerfLog.End(group, standingPart, start);
					return(false);
				}
				start = PerfLog.Next(group, standingPart, start);
			}
			if (scan.InRuins == null)
			{
				scan.InRuins = InRuins(scan.Village, records, scan.Standing);
			}
			MissingPieces found = scan.Found;
			while (scan.Next < records.Count)
			{
				int i = scan.Next;
				scan.Next++;
				PieceRecord record = records[i];
				if (!BuiltBack(record))
				{
					continue;
				}
				// A house in ruins has all of its pieces loaded and none of them standing, so they need no more looking at
				if (scan.InRuins[i])
				{
					found.InRuins.Add(record);
				}
				else if (scan.Settled.Settled(record.Position) && !Stands(scan.Standing, record))
				{
					found.Missing.Add(record);
					ReportMissing(scan.Village, record);
				}
				if (scan.Next % ScanCheckEvery == 0 && OverBudget(frameStart, budget))
				{
					break;
				}
			}
			PerfLog.End(group, (background ? "VillageRecords noted pieces checked" : "noted pieces checked"), start);
			return(scan.Next >= records.Count);
		}

		/// <summary>
		/// Checks whether the time a frame's work has taken has reached its budget
		/// </summary>
		/// <param name="frameStart">When the work started, as a Stopwatch timestamp</param>
		/// <param name="budget">The budget, in milliseconds</param>
		/// <returns>True once it has</returns>
		private static bool OverBudget(long frameStart, double budget)
		{
			long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - frameStart;
			return(ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency >= budget);
		}

		/// <summary>
		/// Keeps a village's missing pieces and standing houses once they're worked out - forgetting which of the pieces
		/// written to the log as missing stand again (see DropStanding), and leaving out the village's portal and the sign
		/// on top of it while they can't be built back (see VillagePortals.HoldBack)
		/// </summary>
		/// <param name="scan">The scan, done</param>
		/// <returns>The missing pieces, kept for the village's callers to copy</returns>
		private static MissingPieces FinishScan(MissingScan scan)
		{
			scan.Running = false;
			MissingPieces found = scan.Found;
			if (reportedMissing.TryGetValue(scan.Id, out HashSet<(int, Vector3Int)> reported) && reported.Count > 0)
			{
				DropStanding(reported, found.Missing, found.InRuins, scan.Settled.Settled);
			}
			VillagePortals.HoldBack(scan.Village, found.Missing);
			found.At = scan.StartedAt;
			found.Noted = scan.Noted;
			found.Core = scan.Core;
			found.Asked = (missingCache.TryGetValue(scan.Id, out MissingPieces kept) ? kept.Asked : Time.time);
			missingCache[scan.Id] = found;
			return(found);
		}

		/// <summary>
		/// Forgets the pieces written to the log as missing that stand again - those in zones that have finished loading
		/// and not among the pieces found missing, in ruins or not
		/// </summary>
		/// <param name="reported">The village's pieces written to the log as missing (see MissingKey)</param>
		/// <param name="missing">The pieces found missing outside its ruins</param>
		/// <param name="inRuins">The pieces found missing in its ruins</param>
		/// <param name="settled">Whether the zone a point lies in has finished loading</param>
		internal static void DropStanding(HashSet<(int, Vector3Int)> reported, List<PieceRecord> missing, List<PieceRecord> inRuins, System.Predicate<Vector3> settled)
		{
			HashSet<(int, Vector3Int)> stillMissing = new HashSet<(int, Vector3Int)>();
			foreach (PieceRecord record in missing)
			{
				stillMissing.Add(MissingKey(record));
			}
			foreach (PieceRecord record in inRuins)
			{
				stillMissing.Add(MissingKey(record));
			}
			reported.RemoveWhere(((int, Vector3Int) key) => !stillMissing.Contains(key) && settled(new Vector3(key.Item2.x, key.Item2.y, key.Item2.z) / 10f));
		}

		/// <summary>
		/// Whether the zones a run of noted pieces lie in have finished loading (see VillageRespawn.ZoneSettled), kept
		/// for the last zone asked about - a village's pieces are noted zone by zone, so one after another mostly lie in
		/// the same zone
		/// </summary>
		private class SettledZones
		{
			private readonly HashSet<Vector2s> loading;
			private bool known;
			private Vector2s zone;
			private bool settled;

			/// <summary>
			/// Starts with no zone asked about
			/// </summary>
			/// <param name="loading">Zones taken for still loading even once they've finished, or null for none</param>
			public SettledZones(HashSet<Vector2s> loading)
			{
				this.loading = loading;
			}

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
					settled = ((loading == null || !loading.Contains(at)) && VillageRespawn.ZoneSettled(at));
				}
				return(settled);
			}
		}

		/// <summary>
		/// Takes a missing piece just built back out of a village's missing pieces as last worked out, and starts working
		/// them out again over the frames after (see UpdateScans), so a scan already under way doesn't put it back
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="built">The piece built back</param>
		private static void ForgetMissing(Village village, PieceRecord built)
		{
			if (village == null || village.Zdo == null || !missingCache.TryGetValue(village.Zdo.m_uid, out MissingPieces kept))
			{
				return;
			}
			RemoveRecord(kept.Missing, built);
			RemoveRecord(kept.InRuins, built);
			if (ReferenceEquals(kept.Noted, NotedBytes(village.Zdo)))
			{
				StartScan(village, kept.Noted, true);
			}
		}

		/// <summary>
		/// Takes a noted piece out of a list of them - those of its prefab noted where it was
		/// </summary>
		/// <param name="records">The list</param>
		/// <param name="removed">The piece</param>
		/// <returns>How many were taken out</returns>
		internal static int RemoveRecord(List<PieceRecord> records, PieceRecord removed)
		{
			return(records.RemoveAll((PieceRecord record) => record.Prefab == removed.Prefab && record.Position == removed.Position));
		}

		/// <summary>
		/// The noted pieces written to the log as missing, by the village's generator's ZDO, and by prefab and where they
		/// were noted to the decimeter, until they stand again (see DropStanding)
		/// </summary>
		private static readonly Dictionary<ZDOID, HashSet<(int, Vector3Int)>> reportedMissing = new Dictionary<ZDOID, HashSet<(int, Vector3Int)>>();

		/// <summary>
		/// Tells a noted piece apart from the rest, for the noted pieces written to the log as missing
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>Its prefab and where it was noted, to the decimeter</returns>
		internal static (int, Vector3Int) MissingKey(PieceRecord record)
		{
			return((record.Prefab, Vector3Int.RoundToInt(record.Position * 10f)));
		}

		/// <summary>
		/// Writes to the log, in test or debug mode, a noted piece found missing the first time it's found so - its prefab,
		/// where it was noted, how high that is above the ground and whether this client didn't see it go (see
		/// PieceGone) - counting it by prefab
		/// </summary>
		/// <param name="village">The village, with its generator's ZDO</param>
		/// <param name="record">The piece</param>
		private static void ReportMissing(Village village, PieceRecord record)
		{
			if (!reportedMissing.TryGetValue(village.Zdo.m_uid, out HashSet<(int, Vector3Int)> reported))
			{
				reported = new HashSet<(int, Vector3Int)>();
				reportedMissing[village.Zdo.m_uid] = reported;
			}
			if (!reported.Add(MissingKey(record)))
			{
				return;
			}
			string name = NameOf(record) ?? "an unknown piece " + record.Prefab;
			TestLog.Count("Noted pieces found missing", name);
			if ((TestLog.On || Player.m_debugMode) && ZoneSystem.instance != null)
			{
				float above = record.Position.y - ZoneSystem.instance.GetGroundHeight(record.Position);
				Plugin.Log.LogInfo("Missing: the village at " + Coords.Of(village.Farm) + " has lost its " + name + " noted at " + Coords.Of(record.Position, "F1") + ", " + above.ToString("F2") + "m above the ground there" + (PieceGone.Seen(record) ? "" : " - gone, not seen here"));
			}
		}

		/// <summary>
		/// Writes to the log, in test or debug mode, a hit taking health from one of a village's noted pieces by a
		/// monster, a player, a viking or anything else but a farm's livestock, whose hits leave a village's pieces whole
		/// (see VillagePieceHits) - who hit it and what it was after, the piece, the damage and the health before and
		/// after - counting it by the piece's prefab and by who hit it
		/// </summary>
		/// <param name="wear">The piece hit</param>
		/// <param name="hit">The hit</param>
		/// <param name="before">The piece's health before the hit</param>
		public static void ReportHit(WearNTear wear, HitData hit, float before)
		{
			Character attacker = ((hit != null) ? hit.GetAttacker() : null);
			if (!(TestLog.On || Player.m_debugMode) || wear == null || attacker == null)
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
			if (!FindNoted(prefab, position, out Village village, out PieceRecord _))
			{
				return;
			}
			TestLog.Count("Noted pieces hit", name);
			TestLog.Count("Noted pieces hit, by who hit them", Utils.GetPrefabName(attacker.gameObject));
			string health = " from " + before.ToString("F0") + " to " + after.ToString("F0") + " of " + wear.m_health.ToString("F0") + " health" + ((after > 0f) ? "" : ", destroying it");
			Plugin.Log.LogInfo("Piece hit: " + TestLog.Name(attacker, "F1") + " (" + HitAim(attacker, wear) + ") hits the " + name + " at " + Coords.Of(position, "F1") + " of the village at " + Coords.Of(village.Farm) + " for " + (before - after).ToString("F0") + " (" + hit.m_hitType + ")," + health);
		}

		/// <summary>
		/// Finds the loaded village that has a piece standing somewhere among its noted pieces (see Matches)
		/// </summary>
		/// <param name="prefab">The piece's prefab hash</param>
		/// <param name="position">Where it stands</param>
		/// <param name="owner">The village, or null when there's none</param>
		/// <param name="noted">The piece as it was noted</param>
		/// <returns>False when no loaded village has noted it</returns>
		internal static bool FindNoted(int prefab, Vector3 position, out Village owner, out PieceRecord noted)
		{
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo == null || !village.OwnsPiece(position))
				{
					continue;
				}
				List<PieceRecord> records = Read(village.Zdo);
				int index = records.FindIndex((PieceRecord record) => record.Prefab == prefab && Matches(prefab, record.Position, position));
				if (index >= 0)
				{
					owner = village;
					noted = records[index];
					return(true);
				}
			}
			owner = null;
			noted = default(PieceRecord);
			return(false);
		}

		/// <summary>
		/// Describes what a creature hitting a piece was after, for the log - the piece itself or another piece, for a
		/// monster going for the pieces it breaks, or the creature its AI targets. A creature with the game's trample damage
		/// (see MovementDamage), like a lox, that hit it outside an attack trampled it, so how fast it was moving is
		/// described instead, with the creature its AI targets after it
		/// </summary>
		/// <param name="attacker">Who hit the piece</param>
		/// <param name="wear">The piece hit</param>
		/// <returns>The description, like "its target", "after Ulf at (4200, 37, 5333)" or "not attacking - moving at
		/// 6.2 m/s"</returns>
		private static string HitAim(Character attacker, WearNTear wear)
		{
			BaseAI ai = attacker.GetBaseAI();
			if (!attacker.InAttack() && attacker.GetComponent<MovementDamage>() != null)
			{
				Character chased = ((ai != null) ? ai.GetTargetCreature() : null);
				return(VillagePieceHits.Motion(attacker) + ((chased != null) ? ", after " + TestLog.Name(chased) : ""));
			}
			StaticTarget aimed = ((ai is MonsterAI monster) ? monster.GetStaticTarget() : null);
			if (aimed != null)
			{
				return((aimed.gameObject == wear.gameObject) ? "its target" : "not its target - after the " + Utils.GetPrefabName(aimed.gameObject) + " at " + Coords.Of(aimed.transform.position, "F1"));
			}
			Character target = ((ai != null) ? ai.GetTargetCreature() : null);
			return((target != null) ? "not its target - after " + TestLog.Name(target) : "not its target - after nothing");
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
		/// home, worked out along with its missing pieces (see KeptMissing), or at once when what's kept is outdated (see
		/// StandingOutdated)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The standing houses, a list shared with other callers, which isn't to be changed</returns>
		public static List<VillagePaths.House> StandingCore(Village village)
		{
			MissingPieces kept = KeptMissing(village);
			if (StandingOutdated(kept.Core, village.CoreHouses, Time.time - kept.At))
			{
				kept = ScanNow(village, kept.Noted);
			}
			return(kept.StandingCore);
		}

		/// <summary>
		/// Checks whether a village's standing houses as last worked out have to be worked out again before they're used -
		/// its core's houses read again since, or StandingMaxAge seconds gone by
		/// </summary>
		/// <param name="workedOutFor">The list of the core's houses they were worked out for</param>
		/// <param name="core">The list of the core's houses now, the same one while its houses are the same</param>
		/// <param name="age">How long ago they were worked out, in seconds</param>
		/// <returns>True when they do</returns>
		internal static bool StandingOutdated(List<VillagePaths.House> workedOutFor, List<VillagePaths.House> core, float age)
		{
			return(!ReferenceEquals(workedOutFor, core) || age >= StandingMaxAge);
		}

		/// <summary>
		/// Checks whether a house still stands, going by its noted pieces
		/// </summary>
		/// <param name="standing">Where the pieces found stand</param>
		/// <param name="records">The village's noted pieces</param>
		/// <param name="inHouse">The places among them of those in the house</param>
		/// <param name="settled">Whether the zone a point lies in has finished loading</param>
		/// <returns>True when it stands</returns>
		internal static bool HouseStands(StandingPieces standing, List<PieceRecord> records, List<int> inHouse, System.Predicate<Vector3> settled)
		{
			int stands = 0;
			foreach (int index in inHouse)
			{
				if (!settled(records[index].Position))
				{
					return(HouseStands(inHouse.Count, stands, false));
				}
				if (Stands(standing, records[index]))
				{
					stands++;
				}
			}
			return(HouseStands(inHouse.Count, stands, true));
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
		/// Notes the building pieces among a list of objects as standing (see WoodCost)
		/// </summary>
		/// <param name="standing">Where the pieces found stand, added to</param>
		/// <param name="zdos">The objects</param>
		private static void AddStanding(StandingPieces standing, List<ZDO> zdos)
		{
			foreach (ZDO zdo in zdos)
			{
				int prefab = zdo.GetPrefab();
				if (WoodCost(prefab) >= 0 || DvergrPiecesLink.SkinOf(zdo) != 0)
				{
					standing.Add(prefab, zdo.GetPosition());
				}
			}
		}

		/// <summary>
		/// The objects in a zone of a village as ScanPieces gathers them, kept to fill again
		/// </summary>
		private static readonly List<ZDO> standingZdos = new List<ZDO>();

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
			byte[] noted = NotedBytes(village.Zdo);
			if (kept.TryGetValue(id, out HouseIndex index) && ReferenceEquals(index.Noted, noted) && ReferenceEquals(index.Houses, houses) && index.Members.Length == houses.Count)
			{
				return(index.Members);
			}
			// Kept out of ModGroup even in a scan spread over frames, since it runs inside a section of that group's, whose
			// total would count it twice
			long start = PerfLog.Start();
			index = new HouseIndex { Noted = noted, Houses = houses, Members = HouseMembers(houses, records, HousePieceReach) };
			kept[id] = index;
			PerfLog.End(PerfLog.FindGroup, "which house each noted piece is in", start);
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
		/// sign saying what the one there said (see VillageSigns.Restore), the village's portal and its sign as they were (see VillagePortals.Restore), a
		/// piece of a city's gates marked as one again (see CityGates.Restore), a city's chest given back what it's for
		/// (see CityChests.Restore), a portal of its Player House named again (see CityPlayerHouse.RestorePortal), and one
		/// of Dvergr Build Pieces' pieces marked as one again (see DvergrPiecesLink.Create). A fence
		/// section or beehive nothing holds up where it stood is lowered onto the ground the way a farm's are as it's put
		/// right (see VillageSupport.SettlesOnGround and VillageSupport.SettleBuiltBack), and one over ground more than
		/// FenceDropMax down isn't built back. Nor is a piece that would stand wholly under the ground, where nothing holds
		/// it up, so the game would break it again at once (see VillageSupport.BuriedBuiltBack), or one that would settle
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
			GameObject instance = DvergrPiecesLink.Create(prefab, record.Skin, record.Position, record.Rotation);
			WearNTear wear = instance.GetComponent<WearNTear>();
			if (wear != null && VillageSupport.SettlesOnGround(prefab.name) && !VillageSupport.SettleBuiltBack(wear, out float drop))
			{
				ZNetScene.instance.Destroy(instance);
				LeaveOut(village, record, prefab.name, "fence or beehive over ground too far down", "nothing holding it up there and the ground " + drop.ToString("F2") + "m below its bottom, farther than a fence section or beehive is lowered");
				return(false);
			}
			if (wear != null && VillageSupport.BuriedBuiltBack(wear))
			{
				ZNetScene.instance.Destroy(instance);
				LeaveOut(village, record, prefab.name, "wholly under the ground", "nothing holding it up there, as it would stand wholly under the ground");
				return(false);
			}
			// A piece that settled where it isn't taken for the one noted would leave the noted one missing, and be built
			// again and again on top of itself
			Vector3 settled = instance.transform.position;
			if (!Matches(record.Prefab, record.Position, settled))
			{
				ZNetScene.instance.Destroy(instance);
				LeaveOut(village, record, prefab.name, "would settle away from where it was noted", "as it would settle at " + Coords.Of(settled, "F1") + ", " + Vector3.Distance(record.Position, settled).ToString("F2") + "m from where it was noted");
				return(false);
			}
			MarkBuilt(instance);
			if (village.IsCity())
			{
				CityFeasts.Mark(instance);
			}
			if (wear != null)
			{
				wear.OnPlaced();
			}
			ReinforcedGrausten.PlaceEffect(instance)?.Create(instance.transform.position, record.Rotation, instance.transform);
			if (!VillagePortals.Restore(instance, village) && !CityGates.Restore(instance, village) && !CityChests.Restore(instance, village) && !CityHub.Restore(instance, village) && !CityPlayerHouse.RestorePortal(instance, village))
			{
				VillageSigns.Restore(instance, village, record.Position);
			}
			PieceGone.BuiltBack(record);
			ForgetMissing(village, record);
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
				Plugin.Log.LogInfo("Rebuild: the village at " + Coords.Of(village.Farm) + " doesn't build back its " + name + " at " + Coords.Of(record.Position, "F1") + ", " + detail + ", " + (forgotten ? "so it's forgotten among its pieces" : "and it's left noted, as this client doesn't own the village"));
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
		/// Forgets the pieces, the houses they lie in, the standing houses and missing pieces worked out or being worked
		/// out in the world being left, and the pieces written to the log as missing or gone
		/// </summary>
		public static void Forget()
		{
			PieceGone.Forget();
			cache.Clear();
			missingCache.Clear();
			missingScans.Clear();
			runningScans.Clear();
			houseIndex.Clear();
			coreHouseIndex.Clear();
			damagedCache.Clear();
			worn.Clear();
			wornFound = float.MinValue;
			wornAsked = float.MinValue;
			wornSoFar.Clear();
			wornLeft = -1;
			reportedMissing.Clear();
		}

		/// <summary>
		/// Lists the loaded building pieces in and around a village that are below full health, whoever built them - its
		/// houses, fences and pens, its fire, and what players have built there (see Village.OwnsPiece, which keeps a
		/// city's to the ground it built on), and those the mod built near it, like a city's dock - leaving out the
		/// world's own props, like a fuling camp's lox ribs (see IsBuilding), those inside an active ward and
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
				return(kept.Value.FindAll(BelowFull));
			}
			List<WearNTear> damaged = FindDamaged(village);
			damagedCache[id] = new KeyValuePair<float, List<WearNTear>>(Time.time, damaged);
			return(new List<WearNTear>(damaged));
		}

		/// <summary>
		/// Checks whether a piece is still there and below full health, by the health its ZDO holds - the health the
		/// game's own WearNTear.Repair goes by. WearNTear.GetHealthPercentage gives a copy the game keeps up to date only
		/// as it hears the piece's health changed, which can read full while the ZDO doesn't, so every check of whether a
		/// piece needs repairing goes through here
		/// </summary>
		/// <param name="wear">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool BelowFull(WearNTear wear)
		{
			if (wear == null || wear.m_nview == null || !wear.m_nview.IsValid() || wear.m_health <= 0f)
			{
				return(false);
			}
			return(wear.m_nview.GetZDO().GetFloat(ZDOVars.s_health, wear.m_health) < wear.m_health * FullHealthShare);
		}

		/// <summary>
		/// Gives every building piece loaded that's below full health (see worn), as the last finished look found them -
		/// going through them all at once when that's more than WornMaxAge seconds old, as when no one has asked for a while
		/// </summary>
		/// <returns>The pieces, some of which may since have been destroyed or repaired</returns>
		private static List<WearNTear> Worn()
		{
			wornAsked = Time.time;
			if (Time.time - wornFound > WornMaxAge)
			{
				long start = PerfLog.Start();
				StartWornLook();
				LookForWorn(System.Diagnostics.Stopwatch.GetTimestamp(), double.MaxValue);
				PerfLog.End(PerfLog.FindGroup, "worn pieces", start);
			}
			return(worn);
		}

		/// <summary>
		/// Finds the pieces below full health again every DamagedInterval seconds, over a run of frames, while someone has
		/// asked for them in the last WornMaxAge seconds
		/// </summary>
		/// <param name="frameStart">When the frame's work on the scans started, as a Stopwatch timestamp</param>
		private static void UpdateWorn(long frameStart)
		{
			if (wornLeft < 0)
			{
				if (Time.time - wornFound < DamagedInterval || Time.time - wornAsked > WornMaxAge)
				{
					return;
				}
				StartWornLook();
			}
			long start = PerfLog.Start();
			LookForWorn(frameStart, ScanBudget);
			PerfLog.End(PerfLog.ModGroup, "VillageRecords worn pieces", start);
		}

		/// <summary>
		/// Starts looking through the loaded pieces for those below full health, dropping any look under way
		/// </summary>
		private static void StartWornLook()
		{
			wornSoFar.Clear();
			wornLookStarted = Time.time;
			wornLeft = WearNTear.GetAllInstances().Count;
		}

		/// <summary>
		/// Carries on looking through the loaded pieces for those below full health, keeping what it found in worn once
		/// it's done. It goes from the last piece to the first, as the game fills the place of a piece that's gone with its
		/// last one and adds new ones at the end - so none loaded when it started is passed over, though one can be looked
		/// at twice
		/// </summary>
		/// <param name="frameStart">When the frame's work on the scans started, as a Stopwatch timestamp</param>
		/// <param name="budget">How long the frame's work on them may take, in milliseconds</param>
		private static void LookForWorn(long frameStart, double budget)
		{
			List<WearNTear> loaded = WearNTear.GetAllInstances();
			wornLeft = Mathf.Min(wornLeft, loaded.Count);
			while (wornLeft > 0)
			{
				wornLeft--;
				WearNTear wear = loaded[wornLeft];
				if (wear != null && BelowFull(wear) && IsBuilding(wear))
				{
					wornSoFar.Add(wear);
				}
				if (wornLeft % ScanCheckEvery == 0 && wornLeft > 0 && OverBudget(frameStart, budget))
				{
					return;
				}
			}
			worn.Clear();
			worn.AddRange(wornSoFar);
			wornSoFar.Clear();
			wornFound = wornLookStarted;
			wornLeft = -1;
		}

		/// <summary>
		/// Checks whether something that wears is a building piece the vikings repair - one with a Piece, or reinforced
		/// grausten someone built (see ReinforcedGrausten.IsBuilt). Anything else, like a fuling camp's lox ribs or a
		/// charred fortress's walls, is the world's own
		/// </summary>
		/// <param name="wear">What wears, with a valid ZDO</param>
		/// <returns>True when it is</returns>
		private static bool IsBuilding(WearNTear wear)
		{
			ZDO zdo = wear.m_nview.GetZDO();
			return(ReinforcedGrausten.Is(zdo.GetPrefab()) ? ReinforcedGrausten.IsBuilt(zdo) : (wear.m_piece != null));
		}

		/// <summary>
		/// Works out a village's damaged pieces from the building pieces loaded that are below full health (see Damaged
		/// and Worn)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The damaged pieces</returns>
		private static List<WearNTear> FindDamaged(Village village)
		{
			List<WearNTear> damaged = new List<WearNTear>();
			long start = PerfLog.Start();
			foreach (WearNTear wear in Worn())
			{
				if (wear == null || wear.m_nview == null || !wear.m_nview.IsValid() || wear.m_health <= 0f)
				{
					continue;
				}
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
				bool wet = Wet(wear, out bool underWater);
				if (!RainWorn(wet, underWater, health / wear.m_health))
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
		/// How far down the wet wears a piece, as a share of its health - the game's own floor (see
		/// WearNTear.UpdateWear), which stops wearing a piece once it's there or below
		/// </summary>
		internal const float RainWearFloor = 0.5f;

		/// <summary>
		/// The share of a piece's health the game takes each time the wet wears it (see WearNTear.UpdateWear), and how
		/// much lower rounding can leave it
		/// </summary>
		internal const float WetWearStep = 0.05f;
		private const float WetWearSlack = 0.005f;

		/// <summary>
		/// Checks whether a damaged piece is left alone for now - one the rain is still wearing down, while it's above
		/// RainWearFloor, until it's dry. One under water never dries, and its last wear can take it from just above the
		/// floor to a WetWearStep below, so it's left for as long as the water alone could have worn it that far. One
		/// lower than that is repaired, wet or not, since something else did that
		/// </summary>
		/// <param name="wet">Whether the piece is being worn by the wet (see Wet)</param>
		/// <param name="underWater">Whether it's under water</param>
		/// <param name="healthShare">Its health, as a share of its most</param>
		/// <returns>True when it's left for now</returns>
		internal static bool RainWorn(bool wet, bool underWater, float healthShare)
		{
			return(wet && healthShare > (underWater ? RainWearFloor - WetWearStep - WetWearSlack : RainWearFloor));
		}

		/// <summary>
		/// Checks whether a piece is being worn by the wet the way WearNTear.UpdateWear wears it - one that wears without a
		/// roof, out in the rain with no roof over it and no shield generator's dome around it, or under water, but for a
		/// harbor's large poles (see HarborWear). The game only works this out on the client that owns the piece, so it's
		/// worked out here for whichever client runs the village
		/// </summary>
		/// <param name="wear">The piece</param>
		/// <param name="underWater">Given whether it's worn as it's under water</param>
		/// <returns>True when it is</returns>
		private static bool Wet(WearNTear wear, out bool underWater)
		{
			underWater = false;
			if (!wear.m_noRoofWear || HarborWear.Spares(wear))
			{
				return(false);
			}
			Vector3 position = wear.transform.position;
			if (Floating.IsUnderWater(position, ref wear.m_previousWaterVolume))
			{
				underWater = true;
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
			StandingPieces noted = NotedSpots(records);
			foreach (Piece piece in pieces)
			{
				ZDO zdo = ((piece != null && piece.m_nview != null) ? piece.m_nview.GetZDO() : null);
				if (zdo != null && !IsNotedAt(noted, zdo.GetPrefab(), zdo.GetPosition()))
				{
					unnoted.Add(piece);
				}
			}
			return(unnoted);
		}

		/// <summary>
		/// Keeps where a village's pieces were noted by prefab and square of the ground, so a piece standing is matched
		/// only against the noted pieces of its prefab around it (see IsNotedAt)
		/// </summary>
		/// <param name="records">The village's noted pieces</param>
		/// <returns>Where they were noted</returns>
		internal static StandingPieces NotedSpots(List<PieceRecord> records)
		{
			StandingPieces noted = new StandingPieces();
			foreach (PieceRecord record in records)
			{
				noted.Add(record.Prefab, record.Position);
			}
			return(noted);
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
			return(records.Exists((PieceRecord record) => record.Prefab == prefab && Matches(prefab, record.Position, position)));
		}

		/// <summary>
		/// Checks whether a piece standing somewhere is one of a village's noted pieces (see Matches), from where they
		/// were noted (see NotedSpots)
		/// </summary>
		/// <param name="noted">Where the village's pieces were noted</param>
		/// <param name="prefab">The piece's prefab hash</param>
		/// <param name="position">Where it stands</param>
		/// <returns>True when a noted piece of its prefab is taken for it</returns>
		internal static bool IsNotedAt(StandingPieces noted, int prefab, Vector3 position)
		{
			return(noted.HasNotedFor(prefab, position));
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
				if (zdo.GetPrefab() == record.Prefab && Matches(record.Prefab, record.Position, zdo.GetPosition()))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// How far below where it was noted a fence section or beehive can stand and still be the one noted, in meters - as
		/// far as one is lowered onto the ground (see VillageSupport.Lower), with some to spare
		/// </summary>
		internal const float LoweredMost = 2.5f;

		/// <summary>
		/// Checks whether a piece that's never lowered, like a sign, standing somewhere is the one noted at a spot - within
		/// MatchReach of it
		/// </summary>
		/// <param name="noted">Where the piece was noted</param>
		/// <param name="standing">Where a piece of the same kind stands</param>
		/// <returns>True when it's the one</returns>
		internal static bool Matches(Vector3 noted, Vector3 standing)
		{
			return(Vector3.Distance(noted, standing) <= MatchReach);
		}

		/// <summary>
		/// Checks whether a piece standing somewhere is the one of its prefab noted at a spot - within MatchReach of it, or
		/// for a fence section or beehive (see VillageSupport.SettlesOnGround), directly below it by no more than
		/// LoweredMost, the way one noted before it was lowered onto the ground stands. Any other piece directly below is
		/// another piece in the same stack, like the lower of 2 chests or the wall under an upper floor's
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <param name="noted">Where the piece was noted</param>
		/// <param name="standing">Where a piece of the prefab stands</param>
		/// <returns>True when it's the one</returns>
		internal static bool Matches(int prefab, Vector3 noted, Vector3 standing)
		{
			if (Matches(noted, standing))
			{
				return(true);
			}
			float drop = noted.y - standing.y;
			return(drop > 0f && drop <= LoweredMost && Utils.DistanceXZ(noted, standing) <= MatchReach && VillageSupport.SettlesOnGround(prefab));
		}

		/// <summary>
		/// Works out how much wood a prefab takes to build, as a player pays for it - the rest of what it takes is fetched
		/// from the village's chests and its hidden store (see PieceCosts). A cart or a ship isn't a building piece, since
		/// it moves - a village's are kept track of on their own (see VillageCarts and VillageShoreBoat) - and nor is
		/// something that wears with no Piece to build it from, like a fuling camp's lox ribs, which the world puts there
		/// and no one can build. The game's props that Dvergr Build Pieces builds, like its large beams, have no Piece in
		/// the game, but are building pieces once they're marked with a skin, and reinforced grausten is always one, for the
		/// walls of an Ashlands city (see ReinforcedGrausten)
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <param name="skin">The Dvergr Build Pieces skin it's built with, or 0 for none</param>
		/// <returns>The wood, 0 when it takes none, or -1 when it isn't a building piece</returns>
		public static int WoodCost(int prefab, int skin = 0)
		{
			if (woodByPrefab.TryGetValue((prefab, skin), out int wood))
			{
				return(wood);
			}
			GameObject asset = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			wood = -1;
			if (asset != null && (ReinforcedGrausten.Is(prefab) || DvergrPiecesLink.CostOf(prefab, skin) != null || (asset.GetComponent<WearNTear>() != null && asset.GetComponent<Piece>() != null && asset.GetComponent<Vagon>() == null && asset.GetComponent<Ship>() == null)))
			{
				wood = PieceCosts.WoodOf(prefab, skin);
			}
			if (asset != null)
			{
				woodByPrefab[(prefab, skin)] = wood;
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
				piece.Skin = record.Skin;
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
		/// Writes a village's pieces, uncompressed - FormatVersion and the origin, each prefab with each skin and its wood
		/// once, then each piece by its prefab's place in that list, its position from the origin in centimeters and its
		/// angles in 65536ths of a turn - leaving out the pieces out of reach of the origin (see InReach), whose positions
		/// don't fit
		/// </summary>
		/// <param name="origin">Where the generator stands</param>
		/// <param name="pieces">The pieces</param>
		/// <returns>The bytes</returns>
		internal static byte[] Encode(Vector3 origin, List<WrittenPiece> pieces)
		{
			List<WrittenPiece> kept = pieces.FindAll((WrittenPiece piece) => InReach(origin, piece.Position));
			List<WrittenPiece> palette = new List<WrittenPiece>();
			Dictionary<(int, int), int> paletteIndex = new Dictionary<(int, int), int>();
			foreach (WrittenPiece piece in kept)
			{
				if (!paletteIndex.ContainsKey((piece.Prefab, piece.Skin)))
				{
					paletteIndex[(piece.Prefab, piece.Skin)] = palette.Count;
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
				pkg.Write(entry.Skin);
				pkg.Write(entry.Wood);
			}
			pkg.Write(kept.Count);
			foreach (WrittenPiece piece in kept)
			{
				Vector3 offset = (piece.Position - origin) * PositionScale;
				pkg.Write((ushort)paletteIndex[(piece.Prefab, piece.Skin)]);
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
		/// Gets the bytes a village's pieces are noted in - the array they were last read from while the generator holds
		/// the same bytes, so what's worked out from them is told to be up to date by the array. A generator another
		/// player owns gets a new array each time anything on it changes
		/// </summary>
		/// <param name="generator">The generator's ZDO</param>
		/// <returns>The bytes, or null when the pieces haven't been noted</returns>
		private static byte[] NotedBytes(ZDO generator)
		{
			byte[] bytes = generator.GetByteArray(RecordsKey);
			if (bytes == null || !cache.TryGetValue(generator.m_uid, out ReadPieces read))
			{
				return(bytes);
			}
			if (!ReferenceEquals(read.Seen, bytes))
			{
				if (!Village.SameBytes(read.Bytes, bytes))
				{
					return(bytes);
				}
				read.Seen = bytes;
			}
			return(read.Bytes);
		}

		/// <summary>
		/// Reads a village's pieces from its generator, reusing what was read last while they haven't changed
		/// </summary>
		/// <param name="generator">The generator's ZDO</param>
		/// <returns>The pieces, or none when they haven't been noted</returns>
		private static List<PieceRecord> Read(ZDO generator)
		{
			byte[] bytes = NotedBytes(generator);
			if (bytes == null)
			{
				return(new List<PieceRecord>());
			}
			if (cache.TryGetValue(generator.m_uid, out ReadPieces cached) && ReferenceEquals(cached.Bytes, bytes))
			{
				return(cached.Records);
			}
			List<PieceRecord> records = new List<PieceRecord>();
			try
			{
				foreach (WrittenPiece piece in Decode(Utils.Decompress(bytes)))
				{
					PieceRecord record = new PieceRecord();
					record.Prefab = piece.Prefab;
					record.Skin = piece.Skin;
					record.Wood = piece.Wood;
					record.Position = piece.Position;
					record.Rotation = Quaternion.Euler(piece.Angles);
					records.Add(record);
				}
			}
			catch (System.Exception exception)
			{
				Plugin.Log.LogWarning("Couldn't read the building pieces noted for the village at " + Coords.Of(generator.GetPosition()) + ": " + exception.Message);
				records.Clear();
			}
			cache[generator.m_uid] = new ReadPieces { Bytes = bytes, Seen = bytes, Records = records };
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
			int[] skins = new int[paletteCount];
			int[] woods = new int[paletteCount];
			for (int i = 0; i < paletteCount; i++)
			{
				prefabs[i] = pkg.ReadInt();
				skins[i] = pkg.ReadInt();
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
				piece.Skin = skins[index];
				piece.Wood = woods[index];
				piece.Position = origin + offset;
				piece.Angles = angles;
				pieces.Add(piece);
			}
			return(pieces);
		}
	}
}
