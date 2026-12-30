using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The beds players put up in and around a village for the vikings - each one left unclaimed brings a new viking to
	/// the village for as long as it stands unclaimed, and one in a building of its own grows the village to take the
	/// building in
	/// </summary>
	/// <remarks>
	/// A bed a player built in a village or within GrowReach of its edge, under a roof and covered well enough for a
	/// player to claim it (the same check the bed makes), that no player has claimed brings a new viking as soon as one
	/// can come (see VillageRespawn.Invite) - a Dvergr for a Dvergr's bed, and another in its place when it dies (see
	/// NextIsDvergr). A bed in none of the village's houses has the building around it
	/// measured (see Measure) and added to the village's houses, so the village reaches out to take it in, and it's in
	/// the village's core when it's close enough to it (see Village.Core). The viking calls the core house the bed is in home, or else the one
	/// nearest it. The village's head count goes up by one, and the bed is noted in the village's generator, so it
	/// brings no other. Once it's gone or a player claims it, the head count goes back down - the viking stays, but
	/// isn't brought back when it dies - and a house added for it is taken off again once no bed noted in it is left,
	/// so the village shrinks back. The vikings sleep in such a bed wherever it is in the village. A bed built in a city
	/// brings no viking, since no player can claim it there (see CityHomes.PlayerMayClaim)
	/// </remarks>
	internal static class VillageBeds
	{
		/// <summary>
		/// On a bed, that it has brought a viking to its village
		/// </summary>
		public static readonly int BroughtKey = "kriona.VikingVillages.bedBroughtViking".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, the beds that have brought its village a viking and still hold it there - each bed's
		/// ZDO, where it stands, and the house added to the village for it, if one was
		/// </summary>
		private static readonly int BedsKey = "kriona.VikingVillages.villageBeds".GetStableHashCode();

		/// <summary>
		/// On a bed, the link to the PC viking that sleeps in it, and on a PC viking, the link to the bed it sleeps in
		/// (see ZdoLink) - a bed is the viking's while both point at each other and the viking still belongs to the
		/// bed's village
		/// </summary>
		public static readonly ZdoLink VikingLink = new ZdoLink("kriona.VikingVillages.bedViking");
		public static readonly ZdoLink BedLink = new ZdoLink("kriona.VikingVillages.vikingBed");

		/// <summary>
		/// How near a prop bed a bed has to stand for the prop to be one left behind by the bed put up in its place, in
		/// meters
		/// </summary>
		private const float LeftoverReach = 0.5f;

		/// <summary>
		/// How far from where a bed was noted a bed can stand and still be it, in meters - beds are told apart by where
		/// they stand, since the game gives every ZDO a new ID each time the world loads
		/// </summary>
		private const float BedMatch = 0.5f;

		/// <summary>
		/// Whether each prefab is a prop bed, by its hash
		/// </summary>
		private static readonly Dictionary<int, bool> propBeds = new Dictionary<int, bool>();

		/// <summary>
		/// The houses each village had, as the bytes read from its generator (see HousesBytes), when TryMakeReal last
		/// looked through them and found no prop beds, by its generator's ZDO - no player builds a prop bed, so there's
		/// none to find again until the village's houses change
		/// </summary>
		private static readonly Dictionary<ZDOID, byte[]> noPropsIn = new Dictionary<ZDOID, byte[]>();

		/// <summary>
		/// The bed a prop bed is swapped for when the game has no bed of its own kind, like a prop_bed02's piece_bed02
		/// </summary>
		private const string PlainBed = "bed";

		/// <summary>
		/// On a farm's generator, the houses added to its village for its beds, so they're taken off once their beds
		/// are all gone - written the way the village's houses are
		/// </summary>
		private static readonly int AddedHousesKey = "kriona.VikingVillages.villageAddedHouses".GetStableHashCode();

		/// <summary>
		/// The version of how the beds are written, as a negative number ahead of them, since the first way wrote their
		/// count first
		/// </summary>
		private const int FormatVersion = -2;

		/// <summary>
		/// The least share of a bed's spawn point that has to be covered for it to bring a viking, the same as for a
		/// player to claim it
		/// </summary>
		private const float MinCover = 0.8f;

		/// <summary>
		/// How far past a village's edge a bed can stand and still grow the village to take in its building, in meters
		/// </summary>
		internal const float GrowReach = 30f;

		/// <summary>
		/// How far past GrowReach the debug hover text still lists beds, as too far out, in meters
		/// </summary>
		private const float DescribeMargin = 20f;

		/// <summary>
		/// How a bed's building is measured - how many level rays are cast out from the bed, how high above its floor,
		/// how far they reach, how many of them have to find a wall for it to count as a building, the smallest and
		/// largest it can be, half its width, and how much it's given past the walls found, in meters
		/// </summary>
		private const int MeasureRays = 16;
		private const float MeasureHeight = 1f;
		private const float MeasureReach = 16f;
		private const int MeasureWalls = 10;
		private const float HalfSizeMin = 2f;
		private const float HalfSizeMax = 12f;
		private const float WallMargin = 0.5f;

		/// <summary>
		/// How near two houses' middles have to be to be the same house, in meters
		/// </summary>
		private const float HouseMatch = 1f;

		/// <summary>
		/// A bed noted in a village's generator, with the house added to the village for it, if one was - found again by
		/// where it stands (see FindBed), since its ID is only good until the world next loads
		/// </summary>
		internal struct NotedBed
		{
			public ZDOID Id;
			public Vector3 Position;
			public bool Added;
			public VillagePaths.House House;
		}

		/// <summary>
		/// Why each village's last bed couldn't bring its viking, by its generator's ZDO, for the debug hover text
		/// </summary>
		private static readonly Dictionary<ZDOID, string> lastHeldUp = new Dictionary<ZDOID, string>();

		/// <summary>
		/// Whether each prefab is a bed, by its hash
		/// </summary>
		private static readonly Dictionary<int, bool> bedPrefabs = new Dictionary<int, bool>();

		private static int wallMask;

		/// <summary>
		/// The last list of beds that couldn't be read, so it's written to the log once rather than each time it's read
		/// </summary>
		private static byte[] unreadable;

		/// <summary>
		/// The beds that have woken in the world, which can still hold beds that are gone, so the vikings look through
		/// these rather than everything loaded
		/// </summary>
		private static readonly List<Bed> loaded = new List<Bed>();

		/// <summary>
		/// How many beds the loaded beds hold before the ones that are gone are dropped as the next wakes, on top of twice
		/// what's left after the last time
		/// </summary>
		private const int PruneMin = 64;
		private static int nextPrune = PruneMin;

		/// <summary>
		/// Lets go of the vikings of a village's beds that are gone or claimed, taking off the houses added for them,
		/// keeps the houses added for the rest among the village's houses, and brings a viking for an unclaimed bed -
		/// one at a time
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with everything across it loaded</param>
		/// <param name="vikings">Its PC vikings' ZDOs, added to</param>
		public static void Update(Village village, List<ZDO> vikings)
		{
			List<NotedBed> noted = Read(village.Zdo);
			List<NotedBed> released = noted.FindAll((NotedBed bed) => Released(bed));
			if (released.Count > 0)
			{
				noted.RemoveAll((NotedBed bed) => released.Exists((NotedBed gone) => gone.Position == bed.Position));
				// A village a player started has only the vikings its beds bring, so it can go back down to none
				int heads = Mathf.Max((village.IsFounded() ? 0 : 1), village.Zdo.GetInt(VillageRespawn.HeadCountKey) - released.Count);
				village.Zdo.Set(VillageRespawn.HeadCountKey, heads);
				Write(village.Zdo, noted);
				Plugin.Log.LogInfo("The village at " + Coords.Of(village.Farm) + " lost " + released.Count + " beds for its vikings, down to " + heads + " vikings");
			}
			KeepHouses(village, noted);
			Invite(village, vikings, noted);
		}

		/// <summary>
		/// Swaps the props in a village's houses that look like beds but can't be used - something that can be broken with
		/// "bed" in its name and no bed in it, which no player built - for the game's bed of the same kind where it stands, or else its
		/// plain wood bed, noted among the village's pieces in the prop's place. A prop left standing by a bed put up in
		/// its place is taken away instead, and the props are taken out of the village's noted pieces, so its vikings
		/// never build them back. Once a look through the village's houses finds no prop beds, they're only looked
		/// through again when the houses change
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with everything across it loaded</param>
		public static void TryMakeReal(Village village)
		{
			if (ZNetScene.instance == null)
			{
				return;
			}
			int unnoted = VillageRecords.RemoveAll(village, IsPropBed);
			if (unnoted > 0)
			{
				Plugin.Log.LogInfo("Took " + unnoted + " prop beds out of the noted pieces of the village at " + Coords.Of(village.Farm));
			}
			byte[] houses = HousesBytes(village);
			if (noPropsIn.TryGetValue(village.Zdo.m_uid, out byte[] swept) && ReferenceEquals(swept, houses))
			{
				return;
			}
			List<ZNetView> props = new List<ZNetView>();
			List<Vector3> beds = new List<Vector3>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				// The prefab is looked at first, as it's the quickest to tell and leaves out nearly every object
				ZDO zdo = instance.Key;
				int prefab = zdo.GetPrefab();
				bool bed = IsBedPrefab(prefab);
				if ((!bed && !IsPropBed(prefab)) || instance.Value == null || zdo.GetLong(ZDOVars.s_creator, 0L) != 0L || !village.InHouse(zdo.GetPosition(), 0.5f))
				{
					continue;
				}
				if (bed)
				{
					beds.Add(zdo.GetPosition());
				}
				else
				{
					props.Add(instance.Value);
				}
			}
			if (props.Count == 0)
			{
				noPropsIn[village.Zdo.m_uid] = houses;
				return;
			}
			noPropsIn.Remove(village.Zdo.m_uid);
			foreach (ZNetView prop in props)
			{
				string name = Utils.GetPrefabName(prop.gameObject);
				Vector3 at = prop.transform.position;
				if (beds.Exists((Vector3 bed) => Vector3.Distance(bed, at) <= LeftoverReach))
				{
					prop.ClaimOwnership();
					ZNetScene.instance.Destroy(prop.gameObject);
					Plugin.Log.LogInfo("Took away the prop bed " + name + " at " + Coords.Of(at, "F1") + " left standing by the bed put up in its place");
					continue;
				}
				GameObject real = RealBedFor(name);
				if (real == null)
				{
					continue;
				}
				int from = prop.GetZDO().GetPrefab();
				Vector3 position = prop.transform.position;
				Quaternion rotation = prop.transform.rotation;
				prop.ClaimOwnership();
				ZNetScene.instance.Destroy(prop.gameObject);
				VillageRecords.MarkBuilt(Object.Instantiate(real, position, rotation));
				int hash = real.name.GetStableHashCode();
				VillageRecords.Swap(village, from, position, new PieceRecord { Prefab = hash, Position = position, Rotation = rotation, Wood = VillageRecords.WoodCost(hash) });
				Plugin.Log.LogInfo("Swapped the prop bed " + name + " at " + Coords.Of(position, "F1") + " for a " + real.name + " in the village at " + Coords.Of(village.Farm));
			}
		}

		/// <summary>
		/// Gets the bytes a village's houses are read from in its generator, the way Village reads them - the same array
		/// for as long as they haven't changed
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The bytes, or null when it has no houses noted</returns>
		private static byte[] HousesBytes(Village village)
		{
			return(village.Zdo.GetByteArray(Village.AllHousesKey) ?? village.Zdo.GetByteArray(VillagePaths.HousesKey));
		}

		/// <summary>
		/// Checks whether a prefab is a prop bed (see IsPropBed by name), remembering the answer
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>True when it is</returns>
		private static bool IsPropBed(int prefab)
		{
			if (propBeds.TryGetValue(prefab, out bool prop))
			{
				return(prop);
			}
			GameObject asset = ZNetScene.instance.GetPrefab(prefab);
			if (asset == null)
			{
				return(false);
			}
			bool breaks = (asset.GetComponent<WearNTear>() != null || asset.GetComponent<Destructible>() != null);
			prop = IsPropBed(asset.name, asset.GetComponent<Bed>() != null, breaks);
			propBeds[prefab] = prop;
			return(prop);
		}

		/// <summary>
		/// Checks whether a prefab is a prop bed - something standing that can be broken, a piece or a prop like a
		/// prop_bed02, with "bed" in its name and no bed in it - so an effect like a bed's vfx_Place_bed never is
		/// </summary>
		/// <param name="name">The prefab's name</param>
		/// <param name="isBed">Whether it has a bed in it</param>
		/// <param name="breaks">Whether it can be broken - it has a WearNTear or a Destructible</param>
		/// <returns>True when it is</returns>
		internal static bool IsPropBed(string name, bool isBed, bool breaks)
		{
			return(breaks && !isBed && name.IndexOf("bed", System.StringComparison.OrdinalIgnoreCase) >= 0);
		}

		/// <summary>
		/// Finds the bed a prop bed is swapped for - the game's bed of its kind, named without "prop_" or with "piece_"
		/// before it, or else the plain wood bed
		/// </summary>
		/// <param name="name">The prop's prefab name</param>
		/// <returns>The bed's prefab, or null when the game has none</returns>
		private static GameObject RealBedFor(string name)
		{
			foreach (string candidate in BedCandidates(name))
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(candidate);
				if (prefab != null && prefab.GetComponent<Bed>() != null)
				{
					return(prefab);
				}
			}
			return(null);
		}

		/// <summary>
		/// Lists the names of the beds a prop bed could be swapped for, in the order they're tried - its name without
		/// "prop_" before it, in any case, then that with "piece_" before it, then the plain wood bed
		/// </summary>
		/// <param name="name">The prop's prefab name</param>
		/// <returns>The names</returns>
		internal static string[] BedCandidates(string name)
		{
			string bare = (name.StartsWith("prop_", System.StringComparison.OrdinalIgnoreCase) ? name.Substring(5) : name);
			return(new[] { bare, "piece_" + bare, PlainBed });
		}

		/// <summary>
		/// Describes the beds players built in and near a village for the debug hover text of its fire - how many
		/// brought a viking, and for the rest, why they haven't yet - when there are any
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="text">The text, added to a line at a time</param>
		public static void Describe(Village village, System.Text.StringBuilder text)
		{
			List<NotedBed> noted = Read(village.Zdo);
			int brought = noted.Count;
			Dictionary<string, int> waiting = new Dictionary<string, int>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZDO zdo = instance.Key;
				if (instance.Value == null || !IsBedPrefab(zdo.GetPrefab()) || zdo.GetLong(ZDOVars.s_creator, 0L) == 0L || (zdo.GetBool(BroughtKey) && IsNoted(noted, zdo.GetPosition())))
				{
					continue;
				}
				Vector3 position = zdo.GetPosition();
				float outside = village.DistanceOutside(position);
				if (outside > GrowReach + DescribeMargin)
				{
					continue;
				}
				string why;
				if (zdo.GetLong(ZDOVars.s_owner, 0L) != 0L)
				{
					why = "claimed";
				}
				else if (outside > GrowReach)
				{
					why = "over " + GrowReach.ToString("F0") + "m outside";
				}
				else if (Village.Find(position) != village)
				{
					why = "nearer another village";
				}
				else if (!Sheltered(instance.Value.GetComponent<Bed>()))
				{
					why = "not sheltered";
				}
				else if (!village.IsOwner())
				{
					why = "ready, for the client that runs the village to bring its viking";
				}
				else
				{
					why = "ready, " + (lastHeldUp.TryGetValue(village.Zdo.m_uid, out string heldUp) ? "held up by " + heldUp : "its viking on its way");
				}
				waiting[why] = (waiting.TryGetValue(why, out int count) ? count : 0) + 1;
			}
			List<string> parts = new List<string>();
			foreach (KeyValuePair<string, int> entry in waiting)
			{
				parts.Add(entry.Value + " " + entry.Key);
			}
			int added = AddedHouses(village).Count;
			if (brought == 0 && added == 0 && parts.Count == 0)
			{
				return;
			}
			text.Append("Player beds: " + brought + " brought a viking, " + added + " houses taken in" + ((parts.Count > 0) ? " - " + string.Join(", ", parts) : "") + "\n");
		}

		/// <summary>
		/// Finds the PC viking a bed is held by - one that notes the bed as its own, as the bed notes it, and still
		/// belongs to a village - as this client knows of it. None holds a bed of a city's Player House
		/// </summary>
		/// <param name="bed">The bed's ZDO</param>
		/// <param name="village">The village the viking has to belong to, or null for any</param>
		/// <returns>The viking's ZDO, or null when no viking holds it</returns>
		public static ZDO Holder(ZDO bed, Village village)
		{
			if (!VikingLink.IsSet(bed) || CityPlayerHouse.IsPiece(bed))
			{
				return(null);
			}
			ZDO viking = VikingLink.Find(bed, ZdoLink.LoadedCharacters());
			if (viking == null || !BedLink.Points(viking, bed))
			{
				return(null);
			}
			Vector3 farm = viking.GetVec3(Village.VillageKey, Vector3.zero);
			if (farm == Vector3.zero || (village != null && Utils.DistanceXZ(farm, village.Farm) > 1f))
			{
				return(null);
			}
			return(viking);
		}

		/// <summary>
		/// Gives each of a village's vikings this client owns that has no bed of its own a free one of the kind it sleeps
		/// in (see SleepsIn) - in a house of its
		/// core, or one a player put up that brought a viking, that no player has claimed and no other viking holds - in
		/// its home first, then the nearest, so the village's beds show whose they are before anyone sleeps in them. A
		/// city's viking is only given a bed in its home that isn't shared (see Assignable), and never one in the Player
		/// House, and a bed a sign marks as the bed of the one who works in its building is only given to them, first
		/// (see GiveWorkBeds)
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with everything across it loaded</param>
		/// <param name="vikings">Its PC vikings' ZDOs</param>
		public static void AssignBeds(Village village, List<ZDO> vikings)
		{
			List<CityMarks.WorkBed> workBeds = CityMarks.WorkBeds(village);
			GiveWorkBeds(vikings, workBeds);
			List<ZNetView> free = null;
			List<CityHomes.Place> places = null;
			foreach (ZDO viking in vikings)
			{
				if (!viking.IsOwner() || HasBed(viking, village))
				{
					continue;
				}
				if (free == null)
				{
					free = FreeBeds(village);
				}
				if (free.Count == 0)
				{
					return;
				}
				if (places == null)
				{
					places = CityHomes.Places(village);
				}
				Vector3 home = viking.GetVec3(Village.HomeKey, viking.GetPosition());
				bool hasHouse = village.NearestHouse(home, out VillagePaths.House house);
				ZNetView best = null;
				float bestScore = float.MaxValue;
				foreach (ZNetView bed in free)
				{
					bool inHome = (hasHouse && Village.InHouse(house, bed.transform.position, 0.5f));
					if (!SleepsIn(viking, bed.GetZDO()) || CityPlayerHouse.HasBed(places, bed.GetZDO()) || !Assignable(places.Count > 0, CityHomes.DesignAt(places, bed.transform.position, 0.5f), inHome) || CityMarks.IsWorkBed(workBeds, bed.GetZDO(), out CityHomes.Place _))
					{
						continue;
					}
					float score = Utils.DistanceXZ(bed.transform.position, home) + (inHome ? 0f : 1000f);
					if (score < bestScore)
					{
						best = bed;
						bestScore = score;
					}
				}
				if (best == null)
				{
					continue;
				}
				Hold(viking, best);
				free.Remove(best);
			}
		}

		/// <summary>
		/// Gives each bed a sign marks as the bed of the one who works in its building (see CityMarks.WorkBeds) to that
		/// viking as its own, when this client owns the viking and it doesn't hold the bed yet - taking it from any other
		/// viking that held it, which is then given another - unless a player has claimed it or it's in the Player House
		/// </summary>
		/// <param name="vikings">The village's vikings' ZDOs</param>
		/// <param name="workBeds">The beds signs mark</param>
		private static void GiveWorkBeds(List<ZDO> vikings, List<CityMarks.WorkBed> workBeds)
		{
			foreach (CityMarks.WorkBed workBed in workBeds)
			{
				if (!workBed.Bed || workBed.Bed.m_nview == null || !workBed.Bed.m_nview.IsValid())
				{
					continue;
				}
				ZNetView view = workBed.Bed.m_nview;
				ZDO bed = view.GetZDO();
				if (bed.GetLong(ZDOVars.s_owner, 0L) != 0L || CityPlayerHouse.IsPiece(bed))
				{
					continue;
				}
				ZDO worker = vikings.Find((ZDO viking) => CityHomes.WorksIn(viking, workBed.Place));
				if (worker == null || !worker.IsOwner() || !SleepsIn(worker, bed) || (BedLink.Points(worker, bed) && VikingLink.Points(bed, worker)))
				{
					continue;
				}
				Hold(worker, view);
				Plugin.Log.LogInfo("Beds: the bed at " + Coords.Of(bed.GetPosition()) + " is marked for whoever works in the " + workBed.Place.Design + ", so it's given to the " + CityProfessions.Name(CityProfessions.OwnOf(worker)) + " who does");
			}
		}

		/// <summary>
		/// Checks whether a viking sleeps in beds of a bed's kind (see PCDvergr.SleepsIn)
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <param name="bed">The bed's ZDO</param>
		/// <returns>True when it does</returns>
		private static bool SleepsIn(ZDO viking, ZDO bed)
		{
			return(PCDvergr.SleepsIn(VikingCore.IsVillageDvergrPrefab(viking.GetPrefab()), bed.GetPrefab()));
		}

		/// <summary>
		/// Checks whether a free bed can be given to a viking as its own ahead of the night (see AssignBeds) - any in a
		/// village, and in a city only one in the building the viking calls home that it may sleep in and that isn't
		/// shared, as the barracks' and the taverns' beds are, since a city's viking never holds a shared bed as its own
		/// (see CityHomes)
		/// </summary>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="design">The design of the city's building the bed is in, or null</param>
		/// <param name="inHome">Whether the bed is in the viking's home</param>
		/// <returns>True when it can</returns>
		internal static bool Assignable(bool city, string design, bool inHome)
		{
			if (!city)
			{
				return(true);
			}
			return(inHome && CityHomes.MaySleepIn(design, inHome) && !CityHomes.SharedBed(design));
		}

		/// <summary>
		/// Describes a PC viking's bed for its debug hover text - the bed it calls its own, if any, and the village's
		/// beds it could sleep in, counted by why it can't have them
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <param name="village">Its village</param>
		/// <returns>The line, ending in a line break</returns>
		public static string DescribeFor(ZDO viking, Village village)
		{
			string own = "none of its own";
			ZDO mine = BedLink.Find(viking, LoadedBeds());
			if (mine != null)
			{
				bool held = HasBed(viking, village);
				bool home = village.NearestHouse(viking.GetVec3(Village.HomeKey, viking.GetPosition()), out VillagePaths.House house) && Village.InHouse(house, mine.GetPosition(), 0.5f);
				own = (held ? "its own" : "noted but not its own any more") + " at " + Coords.Of(mine.GetPosition()) + (home ? ", in its home" : ", outside its home");
			}
			int free = 0;
			int others = 0;
			int claimed = 0;
			int outside = 0;
			foreach (ZDO zdo in LoadedBeds())
			{
				if (!village.Contains(zdo.GetPosition()) || !SleepsIn(viking, zdo))
				{
					continue;
				}
				ZDO holder = Holder(zdo, village);
				if (zdo.GetLong(ZDOVars.s_owner, 0L) != 0L)
				{
					claimed++;
				}
				else if (!village.InCoreHouse(zdo.GetPosition(), 0.5f) && !zdo.GetBool(BroughtKey))
				{
					outside++;
				}
				else if (holder != null && holder != viking)
				{
					others++;
				}
				else if (holder == null)
				{
					free++;
				}
			}
			return("Bed: " + own + " - village beds: " + free + " free, " + others + " other vikings', " + claimed + " claimed by players, " + outside + " outside the core\n");
		}

		/// <summary>
		/// Checks whether a PC viking has a bed of its own in its village - one that notes it back, that no player
		/// has claimed, outside a city's Player House
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <param name="village">Its village</param>
		/// <returns>True when it has</returns>
		private static bool HasBed(ZDO viking, Village village)
		{
			ZDO bed = BedLink.Find(viking, LoadedBeds());
			return(bed != null && VikingLink.Points(bed, viking) && bed.GetLong(ZDOVars.s_owner, 0L) == 0L && !CityPlayerHouse.IsPiece(bed) && village.Contains(bed.GetPosition()));
		}

		/// <summary>
		/// Lists the ZDOs of the beds loaded here, for the links to beds to look through (see ZdoLink.Find)
		/// </summary>
		/// <returns>The ZDOs</returns>
		internal static IEnumerable<ZDO> LoadedBeds()
		{
			foreach (Bed bed in loaded)
			{
				if (bed && bed.m_nview != null && bed.m_nview.IsValid())
				{
					yield return(bed.m_nview.GetZDO());
				}
			}
		}

		/// <summary>
		/// Gets the beds that have woken in the world, which can still hold beds that are gone
		/// </summary>
		/// <returns>The beds</returns>
		internal static IReadOnlyList<Bed> Loaded()
		{
			return(loaded);
		}

		/// <summary>
		/// Adds a bed that woke to the loaded beds, dropping the beds that are gone once there are nextPrune
		/// </summary>
		/// <param name="bed">The bed</param>
		public static void Register(Bed bed)
		{
			if (loaded.Count >= nextPrune)
			{
				loaded.RemoveAll((Bed each) => !each);
				nextPrune = loaded.Count * 2 + PruneMin;
			}
			loaded.Add(bed);
		}

		/// <summary>
		/// Adds every bed loaded that isn't among the loaded beds, for when the mod is turned on, so none that woke before
		/// the beds were tracked is left out
		/// </summary>
		public static void RegisterLoaded()
		{
			HashSet<Bed> known = new HashSet<Bed>(loaded);
			foreach (Bed bed in Object.FindObjectsByType<Bed>(FindObjectsSortMode.None))
			{
				if (!known.Contains(bed) && bed.m_nview != null && bed.m_nview.GetZDO() != null)
				{
					Register(bed);
				}
			}
		}

		/// <summary>
		/// Lists the loaded beds of a village a viking could have - the ones in the houses of its core, and those a
		/// player put up that brought a viking, that no player has claimed and no viking of the village holds
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The beds</returns>
		private static List<ZNetView> FreeBeds(Village village)
		{
			List<ZNetView> free = new List<ZNetView>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZDO zdo = instance.Key;
				ZNetView view = instance.Value;
				if (view == null || !IsBedPrefab(zdo.GetPrefab()) || zdo.GetLong(ZDOVars.s_owner, 0L) != 0L)
				{
					continue;
				}
				Vector3 position = zdo.GetPosition();
				if (!village.InCoreHouse(position, 0.5f) && !(zdo.GetBool(BroughtKey) && village.Contains(position)))
				{
					continue;
				}
				Bed bed = view.GetComponent<Bed>();
				if (bed != null && bed.m_spawnPoint != null && Holder(zdo, village) == null)
				{
					free.Add(view);
				}
			}
			return(free);
		}

		/// <summary>
		/// Notes a bed as a PC viking's own, and the viking as the bed's
		/// </summary>
		/// <param name="viking">The viking's ZDO, owned by this client</param>
		/// <param name="bed">The bed</param>
		public static void Hold(ZDO viking, ZNetView bed)
		{
			if (bed == null || !bed.IsValid())
			{
				return;
			}
			ZDO zdo = bed.GetZDO();
			if (!VikingLink.Points(zdo, viking))
			{
				bed.ClaimOwnership();
				VikingLink.Set(zdo, viking);
			}
			if (!BedLink.Points(viking, zdo))
			{
				BedLink.Set(viking, zdo);
			}
		}

		/// <summary>
		/// Lets go of every bed that brought a village a viking, as the village is disbanded, so each can bring a viking
		/// to a village started there again
		/// </summary>
		/// <param name="village">The village</param>
		public static void Release(Village village)
		{
			if (ZDOMan.instance == null)
			{
				return;
			}
			foreach (NotedBed bed in Read(village.Zdo))
			{
				ZDO zdo = FindBed(bed.Position);
				if (zdo == null)
				{
					continue;
				}
				if (!zdo.IsOwner())
				{
					zdo.SetOwner(ZDOMan.GetSessionID());
				}
				zdo.Set(BroughtKey, false);
				VikingLink.Clear(zdo);
			}
		}

		/// <summary>
		/// Checks whether a house was added to a village for a bed, rather than being one of its own
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="house">The house</param>
		/// <returns>True when it was</returns>
		public static bool IsAdded(Village village, VillagePaths.House house)
		{
			return(Read(village.Zdo).Exists((NotedBed bed) => bed.Added && SameHouse(bed.House, house)));
		}

		/// <summary>
		/// Brings a viking for an unclaimed bed, or a Dvergr for a Dvergr's - or gives it to one that turned back to the
		/// village as it was started again, or one more than the village's head count, when there is one - adding the
		/// building around it to the village's houses when it's in none of them, and notes what held it up when it can't
		/// come yet
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="vikings">Its PC vikings' ZDOs, added to</param>
		/// <param name="noted">The beds noted in the village, added to</param>
		private static void Invite(Village village, List<ZDO> vikings, List<NotedBed> noted)
		{
			ZNetView bedView = FindInviting(village, noted);
			if (bedView == null)
			{
				return;
			}
			Vector3 position = bedView.transform.position;
			NotedBed entry = new NotedBed { Id = bedView.GetZDO().m_uid, Position = position };
			List<VillagePaths.House> houses = new List<VillagePaths.House>(village.Houses);
			if (!village.InHouse(position, 0.5f))
			{
				VillagePaths.House measured = Measure(bedView.GetComponent<Bed>());
				// A building that runs into one of the village's houses is part of it, and isn't added again
				if (!houses.Exists((VillagePaths.House house) => Village.InHouse(house, measured.Center, 0f)))
				{
					entry.Added = true;
					entry.House = measured;
					houses.Add(measured);
				}
			}
			List<VillagePaths.House> core = Village.Core(VillagePaths.ReadHouses(village.Zdo.GetByteArray(VillagePaths.HousesKey)), houses);
			VillagePaths.House home;
			if (!NearestHouse(core, position, out home))
			{
				return;
			}
			foreach (VillagePaths.House house in core)
			{
				if (Village.InHouse(house, position, 0.5f))
				{
					home = house;
					break;
				}
			}
			// A viking that turned back to the village as it was started again takes the bed, rather than one coming to it,
			// and so does one more than the village's head count (see HasSpare) - only one that sleeps in such a bed
			bool dvergr = IsDvergrBed(bedView.GetZDO());
			List<ZDO> sleepers = vikings.FindAll((ZDO viking) => SleepsIn(viking, bedView.GetZDO()));
			ZDO turned = sleepers.Find((ZDO viking) => viking.GetBool(VillageFounding.TurnedBackKey));
			if (turned == null && HasSpare(dvergr, vikings.Count, DvergrAmong(vikings), village.Zdo.GetInt(VillageRespawn.HeadCountKey), DvergrBeds(noted)))
			{
				turned = Nearest(sleepers, position);
			}
			if (turned != null)
			{
				if (!turned.IsOwner())
				{
					turned.SetOwner(ZDOMan.GetSessionID());
				}
				turned.Set(VillageFounding.TurnedBackKey, false);
				village.Adopt(turned, home);
			}
			else if (VillageRespawn.Invite(village, vikings, home, dvergr, out string why) == null)
			{
				lastHeldUp[village.Zdo.m_uid] = why;
				return;
			}
			lastHeldUp.Remove(village.Zdo.m_uid);
			if (entry.Added)
			{
				Village.RecordHouses(village.Zdo, houses);
				village.ReadAgain();
				Plugin.Log.LogInfo("The village at " + Coords.Of(village.Farm) + " grew to take in the building at " + Coords.Of(entry.House.Center) + ", " + (entry.House.HalfSize * 2f).ToString("F0") + "m across" + (village.IsCore(entry.House) ? ", in its core" : ", as an outpost") + ", reaching " + village.Radius.ToString("F0") + "m");
			}
			bedView.ClaimOwnership();
			bedView.GetZDO().Set(BroughtKey, true);
			noted.Add(entry);
			Write(village.Zdo, noted);
			int count = village.Zdo.GetInt(VillageRespawn.HeadCountKey) + 1;
			village.Zdo.Set(VillageRespawn.HeadCountKey, count);
			Plugin.Log.LogInfo("A bed at " + Coords.Of(position, "F1") + " brought a " + (dvergr ? "Dvergr" : "viking") + " to the village at " + Coords.Of(village.Farm) + ", up to " + count + " vikings");
		}

		/// <summary>
		/// Keeps the houses added for a village's noted beds among its houses, and only those - taking off the houses no
		/// noted bed is in any more, and putting back any that are missing
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="noted">The beds noted in it</param>
		private static void KeepHouses(Village village, List<NotedBed> noted)
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House>(village.Houses);
			List<VillagePaths.House> farmhouses = VillagePaths.ReadHouses(village.Zdo.GetByteArray(VillagePaths.HousesKey));
			bool changed = false;
			foreach (NotedBed bed in noted)
			{
				if (bed.Added && !houses.Exists((VillagePaths.House house) => SameHouse(house, bed.House)))
				{
					houses.Add(bed.House);
					changed = true;
				}
			}
			List<VillagePaths.House> added = AddedHouses(village);
			foreach (VillagePaths.House house in added)
			{
				bool kept = noted.Exists((NotedBed bed) => bed.Added && SameHouse(bed.House, house));
				bool own = farmhouses.Exists((VillagePaths.House farmhouse) => SameHouse(farmhouse, house));
				if (!kept && !own && houses.RemoveAll((VillagePaths.House other) => SameHouse(other, house)) > 0)
				{
					changed = true;
					Plugin.Log.LogInfo("The village at " + Coords.Of(village.Farm) + " shrank back from the building at " + Coords.Of(house.Center) + ", which has no beds for its vikings left");
				}
			}
			SetAddedHouses(village, noted);
			if (changed)
			{
				Village.RecordHouses(village.Zdo, houses);
				village.ReadAgain();
			}
		}

		/// <summary>
		/// Lists the houses a village has had added for its beds, as last noted
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The houses</returns>
		public static List<VillagePaths.House> AddedHouses(Village village)
		{
			byte[] bytes = village.Zdo.GetByteArray(AddedHousesKey);
			return((bytes != null) ? VillagePaths.ReadHouses(bytes) : new List<VillagePaths.House>());
		}

		/// <summary>
		/// Notes the houses added to a village for the beds noted in it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="noted">The beds</param>
		private static void SetAddedHouses(Village village, List<NotedBed> noted)
		{
			List<VillagePaths.House> added = new List<VillagePaths.House>();
			foreach (NotedBed bed in noted)
			{
				if (bed.Added && !added.Exists((VillagePaths.House house) => SameHouse(house, bed.House)))
				{
					added.Add(bed.House);
				}
			}
			ZPackage pkg = new ZPackage();
			pkg.Write(added.Count);
			foreach (VillagePaths.House house in added)
			{
				pkg.Write(house.Center);
				pkg.Write(house.HalfSize);
			}
			byte[] bytes = pkg.GetArray();
			byte[] old = village.Zdo.GetByteArray(AddedHousesKey);
			if (old == null || !System.Linq.Enumerable.SequenceEqual(old, bytes))
			{
				village.Zdo.Set(AddedHousesKey, bytes);
			}
		}

		/// <summary>
		/// Checks whether two houses are the same house, by their middles
		/// </summary>
		/// <param name="a">One house</param>
		/// <param name="b">The other</param>
		/// <returns>True when they are</returns>
		private static bool SameHouse(VillagePaths.House a, VillagePaths.House b)
		{
			return(Utils.DistanceXZ(a.Center, b.Center) <= HouseMatch);
		}

		/// <summary>
		/// Finds the house nearest a point among some houses
		/// </summary>
		/// <param name="houses">The houses</param>
		/// <param name="point">The point</param>
		/// <param name="nearest">The nearest house</param>
		/// <returns>False when there are none</returns>
		private static bool NearestHouse(List<VillagePaths.House> houses, Vector3 point, out VillagePaths.House nearest)
		{
			nearest = new VillagePaths.House();
			float best = float.MaxValue;
			foreach (VillagePaths.House house in houses)
			{
				float distance = Utils.DistanceXZ(house.Center, point);
				if (distance < best)
				{
					best = distance;
					nearest = house;
				}
			}
			return(best < float.MaxValue);
		}

		/// <summary>
		/// Measures the building a bed stands in - casting level rays out from it to the walls around it, leaving out
		/// furniture, and taking the middle of the walls found and the farthest of them, with WallMargin to spare - or
		/// a small house around the bed when too few rays find a wall
		/// </summary>
		/// <param name="bed">The bed</param>
		/// <returns>The building, as a house</returns>
		private static VillagePaths.House Measure(Bed bed)
		{
			if (wallMask == 0)
			{
				wallMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
			}
			Vector3 origin = ((bed.m_spawnPoint != null) ? bed.GetSpawnPoint() : bed.transform.position);
			origin.y = bed.transform.position.y + MeasureHeight;
			List<Vector3> walls = new List<Vector3>();
			for (int i = 0; i < MeasureRays; i++)
			{
				Vector3 direction = Quaternion.Euler(0f, i * 360f / MeasureRays, 0f) * Vector3.forward;
				float nearest = float.MaxValue;
				Vector3 wall = Vector3.zero;
				foreach (RaycastHit hit in Physics.RaycastAll(origin, direction, MeasureReach, wallMask, QueryTriggerInteraction.Ignore))
				{
					Piece piece = hit.collider.GetComponentInParent<Piece>();
					if (piece != null && piece.m_category != Piece.PieceCategory.Furniture && hit.distance < nearest)
					{
						nearest = hit.distance;
						wall = hit.point;
					}
				}
				if (nearest < float.MaxValue)
				{
					walls.Add(wall);
				}
			}
			return(FitHouse(walls, origin, bed.transform.position.y));
		}

		/// <summary>
		/// Works out the house a bed's building makes from the walls found around it - centered on the middle of the walls
		/// and reaching the farthest of them, with WallMargin to spare, from HalfSizeMin to HalfSizeMax across each way -
		/// or a house of HalfSizeMin around the bed when fewer than MeasureWalls were found
		/// </summary>
		/// <param name="walls">Where the rays cast out from the bed found walls</param>
		/// <param name="origin">Where the rays were cast from</param>
		/// <param name="floorY">The height of the bed's floor, which the house's middle is put at</param>
		/// <returns>The building, as a house</returns>
		internal static VillagePaths.House FitHouse(List<Vector3> walls, Vector3 origin, float floorY)
		{
			VillagePaths.House house = new VillagePaths.House();
			if (walls.Count < MeasureWalls)
			{
				house.Center = new Vector3(origin.x, floorY, origin.z);
				house.HalfSize = HalfSizeMin;
				return(house);
			}
			Vector3 sum = Vector3.zero;
			foreach (Vector3 wall in walls)
			{
				sum += wall;
			}
			Vector3 center = sum / walls.Count;
			center.y = floorY;
			float half = 0f;
			foreach (Vector3 wall in walls)
			{
				half = Mathf.Max(half, Mathf.Abs(wall.x - center.x), Mathf.Abs(wall.z - center.z));
			}
			house.Center = center;
			house.HalfSize = Mathf.Clamp(half + WallMargin, HalfSizeMin, HalfSizeMax);
			return(house);
		}

		/// <summary>
		/// Checks whether a bed that brought a viking no longer holds it - it's gone from a zone that has finished
		/// loading, or a player has claimed it
		/// </summary>
		/// <param name="bed">The bed</param>
		/// <returns>True when it no longer does</returns>
		private static bool Released(NotedBed bed)
		{
			ZDO zdo = FindBed(bed.Position);
			if (zdo == null)
			{
				return(VillageRespawn.ZoneSettled(bed.Position));
			}
			return(zdo.GetLong(ZDOVars.s_owner, 0L) != 0L);
		}

		/// <summary>
		/// Finds the bed standing where a bed was noted - by where it stands rather than its ZDO's ID, which the game gives
		/// out afresh each time the world loads
		/// </summary>
		/// <param name="position">Where the bed was noted</param>
		/// <returns>The bed's ZDO, or null when none stands there that this client knows of</returns>
		private static ZDO FindBed(Vector3 position)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(position, BedMatch, zdos);
			return(zdos.Find((ZDO zdo) => IsBedPrefab(zdo.GetPrefab()) && Vector3.Distance(zdo.GetPosition(), position) <= BedMatch));
		}

		/// <summary>
		/// Checks whether a bed standing at a spot is one of the beds noted in a village
		/// </summary>
		/// <param name="noted">The beds noted in the village</param>
		/// <param name="position">Where the bed stands</param>
		/// <returns>True when it is</returns>
		private static bool IsNoted(List<NotedBed> noted, Vector3 position)
		{
			return(noted.Exists((NotedBed bed) => Vector3.Distance(bed.Position, position) <= BedMatch));
		}

		/// <summary>
		/// Finds the viking nearest a point
		/// </summary>
		/// <param name="vikings">The vikings' ZDOs, at least one</param>
		/// <param name="position">The point</param>
		/// <returns>The nearest one's ZDO</returns>
		private static ZDO Nearest(List<ZDO> vikings, Vector3 position)
		{
			ZDO nearest = vikings[0];
			foreach (ZDO viking in vikings)
			{
				if (Utils.DistanceXZ(viking.GetPosition(), position) < Utils.DistanceXZ(nearest.GetPosition(), position))
				{
					nearest = viking;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds an unclaimed bed in or near a village that hasn't brought it a viking yet - one not among its noted beds
		/// (see the remarks) - never for a city, whose beds bring no viking
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="noted">The beds noted in it</param>
		/// <returns>The bed's view, or null when there's none</returns>
		private static ZNetView FindInviting(Village village, List<NotedBed> noted)
		{
			// A city's beds are never a player's, and its Vikings come only to take a dead one's place
			if (village.IsCity())
			{
				return(null);
			}
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZDO zdo = instance.Key;
				ZNetView view = instance.Value;
				// A bed marked as having brought a viking that isn't among the village's noted beds holds no viking there,
				// so it can bring one again
				if (view == null || !IsBedPrefab(zdo.GetPrefab()) || zdo.GetLong(ZDOVars.s_creator, 0L) == 0L || (zdo.GetBool(BroughtKey) && IsNoted(noted, zdo.GetPosition())))
				{
					continue;
				}
				Vector3 position = zdo.GetPosition();
				if (zdo.GetLong(ZDOVars.s_owner, 0L) == 0L && village.DistanceOutside(position) <= GrowReach && Village.Find(position) == village && Sheltered(view.GetComponent<Bed>()))
				{
					return(view);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether the next new viking to come to a village in the place of one who died is a Dvergr - while it has
		/// fewer Dvergr, those out on its quests included, than Dvergr's beds holding one there
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="vikings">Its PC and NPC vikings' ZDOs</param>
		/// <returns>True when it is</returns>
		public static bool NextIsDvergr(Village village, List<ZDO> vikings)
		{
			int beds = DvergrBeds(Read(village.Zdo));
			if (beds == 0)
			{
				return(false);
			}
			int away = VillageQuests.AwayProfessions(village, vikings).FindAll((CityProfessions.Role role) => role.Dvergr).Count;
			return(DvergrAmong(vikings) + away < beds);
		}

		/// <summary>
		/// Checks whether a village has a Viking or a Dvergr over its head count to give a new bed to, rather than have the
		/// bed bring another - one that stayed on when its bed was let go of, say
		/// </summary>
		/// <param name="dvergr">Whether it's a Dvergr's bed</param>
		/// <param name="vikings">How many vikings the village has, Dvergr included</param>
		/// <param name="dvergrs">How many of them are Dvergr</param>
		/// <param name="heads">The village's head count</param>
		/// <param name="dvergrBeds">How many of the head count are for its Dvergr's beds</param>
		/// <returns>True when it has</returns>
		internal static bool HasSpare(bool dvergr, int vikings, int dvergrs, int heads, int dvergrBeds)
		{
			if (vikings <= heads)
			{
				return(false);
			}
			return(dvergr ? (dvergrs > dvergrBeds) : (vikings - dvergrs > heads - dvergrBeds));
		}

		/// <summary>
		/// Counts the Dvergr's beds standing among the beds noted in a village
		/// </summary>
		/// <param name="noted">The beds noted in it</param>
		/// <returns>How many there are</returns>
		private static int DvergrBeds(List<NotedBed> noted)
		{
			return(noted.FindAll((NotedBed bed) => IsDvergrBed(FindBed(bed.Position))).Count);
		}

		/// <summary>
		/// Checks whether a bed is one only the Dvergr sleep in (see PCDvergr.SleepsIn)
		/// </summary>
		/// <param name="bed">The bed's ZDO, or null</param>
		/// <returns>True when it is</returns>
		private static bool IsDvergrBed(ZDO bed)
		{
			return(bed != null && PCDvergr.SleepsIn(true, bed.GetPrefab()));
		}

		/// <summary>
		/// Counts the Dvergr among a village's vikings
		/// </summary>
		/// <param name="vikings">The vikings' ZDOs</param>
		/// <returns>How many there are</returns>
		private static int DvergrAmong(List<ZDO> vikings)
		{
			return(vikings.FindAll((ZDO viking) => VikingCore.IsVillageDvergrPrefab(viking.GetPrefab())).Count);
		}

		/// <summary>
		/// Checks whether a bed could be claimed by a player for its shelter - its spawn point under a roof and covered
		/// enough
		/// </summary>
		/// <param name="bed">The bed</param>
		/// <returns>True when it could</returns>
		public static bool Sheltered(Bed bed)
		{
			if (bed == null || bed.m_spawnPoint == null)
			{
				return(false);
			}
			Cover.GetCoverForPoint(bed.GetSpawnPoint(), out float cover, out bool underRoof);
			return(underRoof && cover >= MinCover);
		}

		/// <summary>
		/// Checks whether a prefab is a bed, remembering the answer
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>True when it is</returns>
		private static bool IsBedPrefab(int prefab)
		{
			if (bedPrefabs.TryGetValue(prefab, out bool bed))
			{
				return(bed);
			}
			GameObject asset = ZNetScene.instance.GetPrefab(prefab);
			if (asset == null)
			{
				return(false);
			}
			bed = (asset.GetComponent<Bed>() != null);
			bedPrefabs[prefab] = bed;
			return(bed);
		}

		/// <summary>
		/// Reads the beds noted in a village's generator (see DecodeBeds), as none when they can't be read, writing to the
		/// log once for each unreadable list
		/// </summary>
		/// <param name="generator">The generator's ZDO</param>
		/// <returns>The beds</returns>
		private static List<NotedBed> Read(ZDO generator)
		{
			byte[] bytes = generator.GetByteArray(BedsKey);
			if (bytes == null)
			{
				return(new List<NotedBed>());
			}
			if (!TryDecodeBeds(bytes, out List<NotedBed> beds) && !ReferenceEquals(unreadable, bytes))
			{
				unreadable = bytes;
				Plugin.Log.LogWarning("Couldn't read the beds noted for the village at " + Coords.Of(generator.GetPosition()));
			}
			return(beds);
		}

		/// <summary>
		/// Reads the beds noted in a village as EncodeBeds wrote them - with FormatVersion first - or by the first way, as
		/// their count and then just their ZDOs and where they stand, with no house added for them
		/// </summary>
		/// <param name="bytes">The bytes</param>
		/// <param name="beds">The beds, or none when they can't be read</param>
		/// <returns>False when the bytes are cut short or don't hold beds</returns>
		internal static bool TryDecodeBeds(byte[] bytes, out List<NotedBed> beds)
		{
			beds = new List<NotedBed>();
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				int first = pkg.ReadInt();
				bool withHouses = (first == FormatVersion);
				int count = (withHouses ? pkg.ReadInt() : first);
				for (int i = 0; i < count; i++)
				{
					NotedBed bed = new NotedBed();
					bed.Id = pkg.ReadZDOID();
					bed.Position = pkg.ReadVector3();
					if (withHouses)
					{
						bed.Added = pkg.ReadBool();
						bed.House = new VillagePaths.House { Center = pkg.ReadVector3(), HalfSize = pkg.ReadSingle() };
					}
					beds.Add(bed);
				}
				return(true);
			}
			catch (System.Exception)
			{
				beds.Clear();
				return(false);
			}
		}

		/// <summary>
		/// Writes the beds noted in a village's generator
		/// </summary>
		/// <param name="generator">The generator's ZDO, owned by this client</param>
		/// <param name="beds">The beds</param>
		private static void Write(ZDO generator, List<NotedBed> beds)
		{
			generator.Set(BedsKey, EncodeBeds(beds));
		}

		/// <summary>
		/// Writes the beds noted in a village - FormatVersion, their count, and each bed's ZDO, where it stands, whether a
		/// house was added for it and that house's middle and size
		/// </summary>
		/// <param name="beds">The beds</param>
		/// <returns>The bytes</returns>
		internal static byte[] EncodeBeds(List<NotedBed> beds)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(FormatVersion);
			pkg.Write(beds.Count);
			foreach (NotedBed bed in beds)
			{
				pkg.Write(bed.Id);
				pkg.Write(bed.Position);
				pkg.Write(bed.Added);
				pkg.Write(bed.House.Center);
				pkg.Write(bed.House.HalfSize);
			}
			return(pkg.GetArray());
		}
	}
}
