using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's count of what it has (see CITYPLANNER.md's The Ledger) - the items in its chests, apart from what's been
	/// delivered to its households, what its vikings carry, what lies about in it and what its quests are bringing home,
	/// with its food level. The game that owns the city's anchor counts it every CountInterval seconds and writes it to
	/// the anchor's ZDO, so every game reads the same counts (see Update and Of)
	/// </summary>
	internal class CityLedger
	{
		/// <summary>
		/// On the city's anchor, its ledger as written by the game that owns it
		/// </summary>
		internal static readonly int LedgerKey = "kriona.VikingVillages.cityLedger".GetStableHashCode();

		/// <summary>
		/// The version of how a ledger is written, which a reader skips a ledger written another way by
		/// </summary>
		internal const int Version = 5;

		/// <summary>
		/// How often the anchor's game counts the city, how often it writes the ledger even with nothing changed, and how
		/// old a ledger can get before a game counts the city itself, in seconds
		/// </summary>
		internal const float CountInterval = 5f;
		internal const float RewriteInterval = 20f;
		internal const float StaleAfter = 60f;

		/// <summary>
		/// When it was counted, in world ticks (see NetTime)
		/// </summary>
		public long At;

		/// <summary>
		/// Each item by prefab name - in the chests but those food is delivered to (see CityDeliveries.IsDestination), in
		/// those, carried by the city's loaded vikings and lying in the city
		/// </summary>
		public readonly Dictionary<string, int> Stored = new Dictionary<string, int>();
		public readonly Dictionary<string, int> Delivered = new Dictionary<string, int>();
		public readonly Dictionary<string, int> Carried = new Dictionary<string, int>();
		public readonly Dictionary<string, int> Lying = new Dictionary<string, int>();

		/// <summary>
		/// What the city's quests out now are bringing home - what each is for and the items a trip to a trader buys - by
		/// prefab name
		/// </summary>
		public readonly Dictionary<string, int> OnTheWay = new Dictionary<string, int>();

		/// <summary>
		/// What the city keeps back from being used or delivered, by prefab name - what its fields still take to plant,
		/// the cloudberries the Bakery keeps for its pies and the cooked deer or hare meat it stockpiles (see
		/// CityDeliveries.KeptBack)
		/// </summary>
		public readonly Dictionary<string, int> HeldBack = new Dictionary<string, int>();

		/// <summary>
		/// The most of each foraged plant and of wood the chests keeping it by name keep, leaving out the chests food is
		/// delivered to (see CityNeeds.KeptLimit), by prefab name
		/// </summary>
		public readonly Dictionary<string, int> Kept = new Dictionary<string, int>();

		/// <summary>
		/// For each food the Chef and Baker make and each mead the Brewer brews, how many more the chest it's delivered
		/// from has room for, with no entry for one whose chest isn't loaded (see CityWorkOrders' Make orders)
		/// </summary>
		public readonly Dictionary<string, int> Room = new Dictionary<string, int>();

		/// <summary>
		/// For each food the Chef and Baker make and each mead the Brewer brews, how many are already under way to its
		/// chest from inside the city - those the unbaked food, the mead bases made and the Brewery's fermenters turn
		/// into, and those on the cooking stations, carried to be put away or lying about (see CityFood.CountUnderWay and
		/// CityBrewing.CountUnderWay)
		/// </summary>
		public readonly Dictionary<string, int> Brewing = new Dictionary<string, int>();
		public readonly Dictionary<string, int> Coming = new Dictionary<string, int>();

		/// <summary>
		/// For each item delivered to the households, how many fewer their chests hold than 3 days of it for those who
		/// live there, in all, how many of the households hold none of it, and how many the chests it's delivered from
		/// hold past what they keep back (see CityWorkOrders' Deliver orders)
		/// </summary>
		public readonly Dictionary<string, int> Short = new Dictionary<string, int>();
		public readonly Dictionary<string, int> Out = new Dictionary<string, int>();
		public readonly Dictionary<string, int> AtSource = new Dictionary<string, int>();

		/// <summary>
		/// For each item the Chef fetches from the farm, how many more the Cookhouse's chest of it has room for, with no
		/// entry for one whose chest isn't loaded, and how many the farm can spare past what the fields hold back (see
		/// CityWorkOrders' Fetch orders)
		/// </summary>
		public readonly Dictionary<string, int> FetchRoom = new Dictionary<string, int>();
		public readonly Dictionary<string, int> FarmSpare = new Dictionary<string, int>();

		/// <summary>
		/// For each item a chest keeps a set count of, like the Bakery's lox meat, how many fewer those chests hold, and
		/// how many the chests that keep it for good hold to stock them from (see CityWorkOrders' Stock orders)
		/// </summary>
		public readonly Dictionary<string, int> StockShort = new Dictionary<string, int>();
		public readonly Dictionary<string, int> StockSpare = new Dictionary<string, int>();

		/// <summary>
		/// How many spots of the city's fields need planting, in any quarter (see CityWorkOrders' Farm orders)
		/// </summary>
		public int FieldWork;

		/// <summary>
		/// The work orders worked out from the ledger, once they're first asked for
		/// </summary>
		private List<CityWorkOrders.Order> orders;

		/// <summary>
		/// Gets the city's work orders, worked out from the ledger (see CityWorkOrders.Plan) - the same in every game,
		/// since every game reads the same ledger
		/// </summary>
		/// <returns>The orders, most urgent first</returns>
		public List<CityWorkOrders.Order> Orders()
		{
			if (orders == null)
			{
				orders = CityWorkOrders.Plan(this);
			}
			return(orders);
		}

		/// <summary>
		/// How much less lox meat the city has in its chests than the Cookhouse's chest of it keeps, or in a harbor how much
		/// less seeker and hare meat than their chests do, or 0 (see CityFood.LoxMeatShort)
		/// </summary>
		public int LoxMeatShort;

		/// <summary>
		/// The city's food level and the count behind it, whether that count could be made - with none of its vikings
		/// loaded it keeps the last one - and whether its chests hold any of the PC vikings' food (see CityFood.Count)
		/// </summary>
		public bool FoodCounted;
		public CityFood.Level Food;
		public CityFood.Count FoodCount;
		public bool PCFoodLeft = true;

		/// <summary>
		/// What those on the PC vikings' diet eat, passed on from count to count (see CityFood.Diet)
		/// </summary>
		public CityFood.Diet Diet = CityFood.StartingDiet;

		/// <summary>
		/// Gets how many of an item a table holds
		/// </summary>
		/// <param name="table">The table</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many</returns>
		internal static int Get(Dictionary<string, int> table, string item)
		{
			return((item != null && table.TryGetValue(item, out int count)) ? count : 0);
		}

		/// <summary>
		/// Adds to how many of an item a table holds
		/// </summary>
		/// <param name="table">The table</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="count">How many more</param>
		internal static void Add(Dictionary<string, int> table, string item, int count)
		{
			if (item == null || count == 0)
			{
				return;
			}
			table[item] = Get(table, item) + count;
		}

		/// <summary>
		/// Gets how many of an item the city has to use - in its chests but those food is delivered to, carried and lying
		/// about, leaving out what's been delivered to its households, which is theirs
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many</returns>
		public int Usable(string item)
		{
			return(Get(Stored, item) + Get(Carried, item) + Get(Lying, item));
		}

		/// <summary>
		/// Gets how many of an item the city has in all, what's been delivered included
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many</returns>
		public int Total(string item)
		{
			return(Usable(item) + Get(Delivered, item));
		}

		/// <summary>
		/// Writes the ledger for the anchor's ZDO
		/// </summary>
		/// <returns>The bytes</returns>
		public byte[] ToBytes()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(Version);
			pkg.Write(At);
			foreach (Dictionary<string, int> table in Tables())
			{
				WriteTable(pkg, table);
			}
			pkg.Write(LoxMeatShort);
			pkg.Write(FieldWork);
			pkg.Write(FoodCounted);
			pkg.Write((int)Food);
			pkg.Write(FoodCount.Food);
			pkg.Write(FoodCount.Days);
			pkg.Write(FoodCount.PCs);
			pkg.Write(FoodCount.NPCs);
			pkg.Write(FoodCount.PerDay);
			pkg.Write(PCFoodLeft);
			pkg.Write((int)Diet);
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads a ledger written by ToBytes
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The ledger, or null when there's none or it was written another way</returns>
		public static CityLedger FromBytes(byte[] bytes)
		{
			if (bytes == null || bytes.Length == 0)
			{
				return(null);
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				if (pkg.ReadInt() != Version)
				{
					return(null);
				}
				CityLedger ledger = new CityLedger();
				ledger.At = pkg.ReadLong();
				foreach (Dictionary<string, int> table in ledger.Tables())
				{
					ReadTable(pkg, table);
				}
				ledger.LoxMeatShort = pkg.ReadInt();
				ledger.FieldWork = pkg.ReadInt();
				ledger.FoodCounted = pkg.ReadBool();
				ledger.Food = (CityFood.Level)pkg.ReadInt();
				ledger.FoodCount = new CityFood.Count { Food = pkg.ReadInt(), Days = pkg.ReadSingle(), PCs = pkg.ReadInt(), NPCs = pkg.ReadInt(), PerDay = pkg.ReadSingle() };
				ledger.PCFoodLeft = pkg.ReadBool();
				ledger.Diet = (CityFood.Diet)pkg.ReadInt();
				return(ledger);
			}
			catch (System.Exception)
			{
				return(null);
			}
		}

		/// <summary>
		/// Checks whether another ledger counts the same as this one, whenever each was counted
		/// </summary>
		/// <param name="other">The other ledger, or null</param>
		/// <returns>True when it does</returns>
		public bool SameCounts(CityLedger other)
		{
			if (other == null)
			{
				return(false);
			}
			long at = other.At;
			other.At = At;
			bool same = System.Linq.Enumerable.SequenceEqual(ToBytes(), other.ToBytes());
			other.At = at;
			return(same);
		}

		/// <summary>
		/// Lists the ledger's tables of items, in the order they're written
		/// </summary>
		/// <returns>The tables</returns>
		private Dictionary<string, int>[] Tables()
		{
			return(new[] { Stored, Delivered, Carried, Lying, OnTheWay, HeldBack, Kept, Room, Brewing, Coming, Short, Out, AtSource, FetchRoom, FarmSpare, StockShort, StockSpare });
		}

		/// <summary>
		/// Writes a table of items, sorted by name so the same counts always write the same bytes
		/// </summary>
		/// <param name="pkg">The package</param>
		/// <param name="table">The table</param>
		private static void WriteTable(ZPackage pkg, Dictionary<string, int> table)
		{
			List<string> names = new List<string>(table.Keys);
			names.Sort(System.StringComparer.Ordinal);
			pkg.Write(names.Count);
			foreach (string name in names)
			{
				pkg.Write(name);
				pkg.Write(table[name]);
			}
		}

		/// <summary>
		/// Reads a table of items written by WriteTable
		/// </summary>
		/// <param name="pkg">The package</param>
		/// <param name="table">The table, filled</param>
		private static void ReadTable(ZPackage pkg, Dictionary<string, int> table)
		{
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				string name = pkg.ReadString();
				table[name] = pkg.ReadInt();
			}
		}

		/// <summary>
		/// The ledger each city's anchor held when it was last read, by the anchor's ZDO, with the ZDO's revision then
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<uint, CityLedger>> read = new Dictionary<ZDOID, KeyValuePair<uint, CityLedger>>();

		/// <summary>
		/// The ledger this game counted for each city whose anchor's ledger was missing or stale, and when, by Time.time
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, CityLedger>> local = new Dictionary<ZDOID, KeyValuePair<float, CityLedger>>();

		/// <summary>
		/// When the anchor's game next counts each city, and when it last wrote its ledger, by Time.time
		/// </summary>
		private static readonly Dictionary<ZDOID, float> nextCount = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, float> writtenAt = new Dictionary<ZDOID, float>();

		/// <summary>
		/// When a game that doesn't own a city's anchor next compares its anchor's ledger with a count of its own, for the
		/// test log, by Time.time
		/// </summary>
		private static readonly Dictionary<ZDOID, float> nextCompare = new Dictionary<ZDOID, float>();
		private const float CompareInterval = 30f;

		/// <summary>
		/// Gets a city's ledger - the one on its anchor, or while that's missing or more than StaleAfter seconds old, one
		/// this game counts itself at most every CountInterval seconds
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The ledger, or null outside a city</returns>
		internal static CityLedger Of(Village village)
		{
			if (village == null || !village.IsCity() || village.Zdo == null)
			{
				return(null);
			}
			CityLedger anchor = OnAnchor(village);
			if (anchor != null && Fresh(anchor.At, NetTime.Now(), NetTime.Ticks(StaleAfter)))
			{
				return(anchor);
			}
			ZDOID id = village.Zdo.m_uid;
			if (local.TryGetValue(id, out KeyValuePair<float, CityLedger> counted) && Time.time - counted.Key < CountInterval)
			{
				return(counted.Value);
			}
			// Noted before counting, so a count that throws is tried again only after CountInterval rather than by every
			// reader
			local[id] = new KeyValuePair<float, CityLedger>(Time.time, counted.Value);
			CityLedger ledger = VillageLife.CountLedger(village, anchor ?? counted.Value);
			local[id] = new KeyValuePair<float, CityLedger>(Time.time, ledger);
			return(ledger);
		}

		/// <summary>
		/// Gets the last count of a city this game knows, however old, without ever counting it - the ledger on its anchor,
		/// or a later one this game counted itself (see Of)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The ledger, or null outside a city or when it hasn't been counted</returns>
		internal static CityLedger LastCounted(Village village)
		{
			if (village == null || !village.IsCity() || village.Zdo == null)
			{
				return(null);
			}
			return(Later(OnAnchor(village), (local.TryGetValue(village.Zdo.m_uid, out KeyValuePair<float, CityLedger> counted) ? counted.Value : null)));
		}

		/// <summary>
		/// Picks the ledger counted last
		/// </summary>
		/// <param name="a">One ledger, or null, picked when both were counted at once</param>
		/// <param name="b">The other, or null</param>
		/// <returns>The later one, or null when both are</returns>
		internal static CityLedger Later(CityLedger a, CityLedger b)
		{
			if (a == null || b == null)
			{
				return(a ?? b);
			}
			return((b.At > a.At) ? b : a);
		}

		/// <summary>
		/// Reads the ledger on a city's anchor, read again only once the anchor's ZDO has changed
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The ledger, or null when it has none</returns>
		private static CityLedger OnAnchor(Village village)
		{
			ZDO zdo = village.Zdo;
			if (read.TryGetValue(zdo.m_uid, out KeyValuePair<uint, CityLedger> known) && known.Key == zdo.DataRevision)
			{
				return(known.Value);
			}
			CityLedger ledger = FromBytes(zdo.GetByteArray(LedgerKey));
			read[zdo.m_uid] = new KeyValuePair<uint, CityLedger>(zdo.DataRevision, ledger);
			return(ledger);
		}

		/// <summary>
		/// Checks whether a ledger is recent enough to go by
		/// </summary>
		/// <param name="at">When it was counted, in world ticks</param>
		/// <param name="now">The world time, in ticks</param>
		/// <param name="staleTicks">How old it can get, in ticks</param>
		/// <returns>True when it is</returns>
		internal static bool Fresh(long at, long now, long staleTicks)
		{
			return(at > 0L && now - at <= staleTicks);
		}

		/// <summary>
		/// Counts each city this game owns the anchor of every CountInterval seconds, writing the ledger to the anchor
		/// when its counts have changed or RewriteInterval seconds after it was last written - and for the test log,
		/// compares the anchor's ledger of a city another game owns with a count of this game's own
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || ZNetScene.instance == null || ObjectDB.instance == null || !ServerCheck.Active || VillageSwitch.Settling())
			{
				return;
			}
			foreach (Village village in Village.Loaded())
			{
				if (!village.IsCity() || village.Zdo == null || !village.Zdo.GetBool(VillageRespawn.PopulatedKey))
				{
					continue;
				}
				ZDOID id = village.Zdo.m_uid;
				if (!village.IsOwner())
				{
					Compare(village);
					continue;
				}
				if (nextCount.TryGetValue(id, out float next) && Time.time < next)
				{
					continue;
				}
				nextCount[id] = Time.time + CountInterval;
				long start = PerfLog.Start();
				CityLedger previous = OnAnchor(village);
				CityLedger ledger = VillageLife.CountLedger(village, previous);
				bool due = (!writtenAt.TryGetValue(id, out float wrote) || Time.time - wrote >= RewriteInterval);
				if (due || !ledger.SameCounts(previous))
				{
					village.Zdo.Set(LedgerKey, ledger.ToBytes());
					writtenAt[id] = Time.time;
				}
				PerfLog.End(PerfLog.LifeGroup, "city ledger: count", start);
			}
		}

		/// <summary>
		/// For the test log, compares the ledger on the anchor of a city another game owns with a count of this game's
		/// own, every CompareInterval seconds - counting each way they differ that the city's rules go by
		/// </summary>
		/// <param name="village">The city, whose anchor another game owns</param>
		private static void Compare(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			if (!TestLog.On || (nextCompare.TryGetValue(id, out float next) && Time.time < next))
			{
				return;
			}
			nextCompare[id] = Time.time + CompareInterval;
			CityLedger anchor = OnAnchor(village);
			if (anchor == null || !Fresh(anchor.At, NetTime.Now(), NetTime.Ticks(StaleAfter)))
			{
				TestLog.Count("City ledger differences from this game's own count, by what", "no recent ledger on the anchor");
				return;
			}
			CityLedger own = VillageLife.CountLedger(village, anchor);
			foreach (string what in Differences(anchor, own))
			{
				TestLog.Count("City ledger differences from this game's own count, by what", what);
			}
		}

		/// <summary>
		/// Lists the ways two ledgers differ that a city's rules go by - the food level, whether it needs lox meat
		/// or a hunt for deer, whether its Foragers would go for each plant, whether it's low on sap and whether its
		/// Woodcutters would go for wood
		/// </summary>
		/// <param name="a">One ledger</param>
		/// <param name="b">The other</param>
		/// <returns>What differs</returns>
		internal static List<string> Differences(CityLedger a, CityLedger b)
		{
			List<string> differs = new List<string>();
			if (a.FoodCounted && b.FoodCounted && a.Food != b.Food)
			{
				differs.Add("food level");
			}
			if ((a.LoxMeatShort > 0) != (b.LoxMeatShort > 0))
			{
				differs.Add("lox meat needed");
			}
			if ((CityNeeds.HuntDeer(a) > 0) != (CityNeeds.HuntDeer(b) > 0))
			{
				differs.Add("deer meat needed");
			}
			foreach (string plant in CityNeeds.Foraged)
			{
				if ((Get(a.Kept, plant) - a.Usable(plant) > 0) != (Get(b.Kept, plant) - b.Usable(plant) > 0))
				{
					differs.Add("room for " + plant);
				}
			}
			if (CityNeeds.SapLow(a) != CityNeeds.SapLow(b))
			{
				differs.Add("sap low");
			}
			if (CityNeeds.WantsWood(a) != CityNeeds.WantsWood(b))
			{
				differs.Add("wood wanted");
			}
			return(differs);
		}

		/// <summary>
		/// Forgets every city's ledger as the world is left
		/// </summary>
		internal static void Forget()
		{
			read.Clear();
			local.Clear();
			nextCount.Clear();
			writtenAt.Clear();
			nextCompare.Clear();
			VillageLife.ForgetLedgerCarried();
			CityOrderClaims.Forget();
			CityJarlTrip.Forget();
		}
	}
}
