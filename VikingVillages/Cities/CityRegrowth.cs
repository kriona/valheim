using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Brings back the trees and bushes a city's plan has that were cut down - its bushes grow back by themselves a day
	/// or two later, and its trees are planted again by its Maintenance Worker (see VillageLife.FindTreeWork), as the
	/// saplings a player plants, each growing up into a tree of the city's (see GrowUp)
	/// </summary>
	internal static class CityRegrowth
	{
		/// <summary>
		/// On a city's anchor, its bushes that are gone and when each grows back (see Write)
		/// </summary>
		internal static readonly int BushesKey = "kriona.VikingVillages.cityBushesGone".GetStableHashCode();

		/// <summary>
		/// On a sapling planted where a city's plan has a tree, the tree's kind, from CityPlan.TreeKinds
		/// </summary>
		internal static readonly int TreeKey = "kriona.VikingVillages.cityTree".GetStableHashCode();

		/// <summary>
		/// The shortest and longest a bush takes to grow back, in the game's days
		/// </summary>
		internal const float BushDaysLeast = 1f;
		internal const float BushDaysMost = 2f;

		/// <summary>
		/// Seconds between looks at what's missing
		/// </summary>
		private const float CheckInterval = 30f;

		/// <summary>
		/// How far from its spot in the plan a tree or bush can stand and still be the one there, seen from above, in
		/// meters
		/// </summary>
		internal const float SpotReach = 0.5f;

		/// <summary>
		/// How high above the ground, and how far around there, a tree's or bush's spot has to be clear for it to come back,
		/// in meters
		/// </summary>
		private const float RoomHeight = 0.7f;
		private const float Room = 0.5f;

		/// <summary>
		/// A tree a city's plan has, by its item's index there - its kind, from CityPlan.TreeKinds, and where it grows, on
		/// the ground
		/// </summary>
		internal class TreeSpot
		{
			public int Index;
			public string Kind;
			public Vector3 Position;
		}

		/// <summary>
		/// What was missing from a city at the last look, by its items' indexes in the plan, and its missing trees that
		/// were missing at the look before that too
		/// </summary>
		private class Look
		{
			public HashSet<int> Missing = new HashSet<int>();
			public List<TreeSpot> Trees = new List<TreeSpot>();
		}

		private static readonly Dictionary<ZDOID, Look> looks = new Dictionary<ZDOID, Look>();
		private static readonly List<TreeSpot> noTrees = new List<TreeSpot>();
		private static float nextCheck;

		/// <summary>
		/// The sapling of each kind of tree, once it's been looked for
		/// </summary>
		private static readonly Dictionary<string, Plant> saplings = new Dictionary<string, Plant>();

		/// <summary>
		/// Forgets what was seen as the world is left
		/// </summary>
		public static void Forget()
		{
			looks.Clear();
			saplings.Clear();
			nextCheck = 0f;
		}

		/// <summary>
		/// Looks at what's missing from each loaded city every CheckInterval seconds, and grows back the bushes whose time
		/// has come - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (ZNetScene.instance == null || ZoneSystem.instance == null || ZNet.instance == null || Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			foreach (Village village in new List<Village>(Village.Loaded()))
			{
				if (village.IsCity() && CityBuilder.IsBuilt(village.Zdo))
				{
					Check(village.Zdo);
				}
			}
		}

		/// <summary>
		/// Gets a city's trees that are gone, as of the last look
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The trees</returns>
		public static List<TreeSpot> MissingTrees(Village village)
		{
			return(looks.TryGetValue(village.Zdo.m_uid, out Look look) ? look.Trees : noTrees);
		}

		/// <summary>
		/// Looks at which of a city's trees and bushes are missing where the ground around them has loaded, and grows back
		/// the bushes whose time has come on the client that owns its anchor. Only what was missing at the look before too
		/// counts, so nothing is grown or planted over something that has only just arrived
		/// </summary>
		/// <param name="city">The city's anchor's ZDO</param>
		private static void Check(ZDO city)
		{
			CityPlan plan = CityBuilder.PlanOf(city);
			if (plan == null)
			{
				return;
			}
			if (!looks.TryGetValue(city.m_uid, out Look look))
			{
				look = new Look();
				looks[city.m_uid] = look;
			}
			Vector3 anchor = city.GetPosition();
			float level = city.GetFloat(CityAnchor.LevelKey, anchor.y);
			List<int> spots = new List<int>();
			HashSet<int> prefabs = new HashSet<int>();
			HashSet<Vector2s> zones = new HashSet<Vector2s>();
			for (int i = 0; i < plan.Items.Count; i++)
			{
				CityPlan.Item item = plan.Items[i];
				if (item.Kind != CityPlan.ItemKind.Tree && item.Kind != CityPlan.ItemKind.Bush)
				{
					continue;
				}
				Vector3 position = CityBuilder.SpotOf(item, anchor, level);
				if (!VillageRespawn.ZoneSettled(position))
				{
					continue;
				}
				spots.Add(i);
				prefabs.UnionWith(PrefabsOf(item));
				VillageRespawn.ZonesNear(position, SpotReach, out Vector2s min, out Vector2s max);
				for (int x = min.x; x <= max.x; x++)
				{
					for (int y = min.y; y <= max.y; y++)
					{
						zones.Add(new Vector2s(x, y));
					}
				}
			}
			Dictionary<int, List<Vector3>> standing = Standing(zones, prefabs);
			Dictionary<int, long> gone = Read(city.GetString(BushesKey));
			HashSet<int> missing = new HashSet<int>();
			List<TreeSpot> trees = new List<TreeSpot>();
			bool changed = false;
			foreach (int index in spots)
			{
				CityPlan.Item item = plan.Items[index];
				Vector3 position = CityBuilder.SpotOf(item, anchor, level);
				bool stands = StandsAmong(standing, PrefabsOf(item), position);
				if (!stands)
				{
					missing.Add(index);
				}
				bool confirmed = (!stands && look.Missing.Contains(index));
				if (item.Kind == CityPlan.ItemKind.Tree)
				{
					if (confirmed)
					{
						position.y = ZoneSystem.instance.GetGroundHeight(position);
						trees.Add(new TreeSpot { Index = index, Kind = item.Tree, Position = position });
					}
					continue;
				}
				if (!city.IsOwner() || (!stands && !confirmed))
				{
					continue;
				}
				bool noted = gone.ContainsKey(index);
				bool due = Due(gone, index, stands, NetTime.Now(), BushWait(Random.value, DayLength()));
				changed |= (noted != gone.ContainsKey(index));
				if (due && GrowBush(item, position))
				{
					gone.Remove(index);
					missing.Remove(index);
					changed = true;
				}
			}
			look.Missing = missing;
			look.Trees = trees;
			if (changed)
			{
				city.Set(BushesKey, Write(gone));
			}
		}

		/// <summary>
		/// Gets how long one of the game's days is
		/// </summary>
		/// <returns>The time, in seconds</returns>
		private static float DayLength()
		{
			return((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : CityBrewing.DayLength);
		}

		/// <summary>
		/// Works out how long a bush takes to grow back, somewhere from BushDaysLeast to BushDaysMost
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <param name="dayLength">How long one of the game's days is, in seconds</param>
		/// <returns>The time, in ticks</returns>
		internal static long BushWait(float roll, float dayLength)
		{
			return(NetTime.Ticks(Mathf.Lerp(BushDaysLeast, BushDaysMost, roll) * dayLength));
		}

		/// <summary>
		/// Checks whether a bush grows back now - noting when it will the first time it's found gone, and forgetting that
		/// once it stands again
		/// </summary>
		/// <param name="gone">When each bush that's gone grows back, in ticks, by its index - updated here</param>
		/// <param name="index">The bush's index</param>
		/// <param name="stands">Whether it stands</param>
		/// <param name="now">The time now, in ticks</param>
		/// <param name="wait">How long it takes to grow back when it's only now found gone, in ticks</param>
		/// <returns>True when it does</returns>
		internal static bool Due(Dictionary<int, long> gone, int index, bool stands, long now, long wait)
		{
			if (stands)
			{
				gone.Remove(index);
				return(false);
			}
			if (!gone.TryGetValue(index, out long at))
			{
				gone[index] = now + wait;
				return(false);
			}
			return(now >= at);
		}

		/// <summary>
		/// Writes down when a city's bushes that are gone grow back, like "120:6380000000;134:6390000000"
		/// </summary>
		/// <param name="gone">When each grows back, in ticks, by its index</param>
		/// <returns>The text, "" for none</returns>
		internal static string Write(Dictionary<int, long> gone)
		{
			StringBuilder text = new StringBuilder();
			foreach (KeyValuePair<int, long> bush in gone)
			{
				if (text.Length > 0)
				{
					text.Append(';');
				}
				text.Append(bush.Key.ToString(CultureInfo.InvariantCulture)).Append(':').Append(bush.Value.ToString(CultureInfo.InvariantCulture));
			}
			return(text.ToString());
		}

		/// <summary>
		/// Reads when a city's bushes that are gone grow back (see Write), leaving out any it can't read
		/// </summary>
		/// <param name="text">The text</param>
		/// <returns>When each grows back, in ticks, by its index</returns>
		internal static Dictionary<int, long> Read(string text)
		{
			Dictionary<int, long> gone = new Dictionary<int, long>();
			foreach (string bush in (text ?? "").Split(';'))
			{
				string[] parts = bush.Split(':');
				if (parts.Length == 2 && int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int index) && long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long at))
				{
					gone[index] = at;
				}
			}
			return(gone);
		}

		/// <summary>
		/// Lists the prefabs that count as one of a city's trees or bushes standing - the bush itself, or for a tree its
		/// sapling and every tree that grows into
		/// </summary>
		/// <param name="item">The tree's or bush's item</param>
		/// <returns>Their hashes</returns>
		private static List<int> PrefabsOf(CityPlan.Item item)
		{
			if (item.Kind == CityPlan.ItemKind.Bush)
			{
				return(new List<int> { item.Prefab.GetStableHashCode() });
			}
			return(TreePrefabs(item.Tree));
		}

		/// <summary>
		/// Lists the prefabs a tree of a kind can be - its sapling and every tree that grows into
		/// </summary>
		/// <param name="kind">The kind, from CityPlan.TreeKinds</param>
		/// <returns>Their hashes, none for a kind with no sapling</returns>
		private static List<int> TreePrefabs(string kind)
		{
			List<int> prefabs = new List<int>();
			Plant sapling = SaplingOf(kind);
			if (sapling != null)
			{
				prefabs.Add(sapling.gameObject.name.GetStableHashCode());
				foreach (GameObject grown in sapling.m_grownPrefabs)
				{
					prefabs.Add(grown.name.GetStableHashCode());
				}
			}
			return(prefabs);
		}

		/// <summary>
		/// Gathers where everything of some prefabs stands in some zones
		/// </summary>
		/// <param name="zones">The zones</param>
		/// <param name="prefabs">The prefabs' hashes</param>
		/// <returns>Where they stand, by prefab</returns>
		private static Dictionary<int, List<Vector3>> Standing(IEnumerable<Vector2s> zones, HashSet<int> prefabs)
		{
			List<ZDO> zdos = new List<ZDO>();
			foreach (Vector2s zone in zones)
			{
				VillageRespawn.ZdosInZone(zone.x, zone.y, zdos);
			}
			Dictionary<int, List<Vector3>> standing = new Dictionary<int, List<Vector3>>();
			foreach (ZDO zdo in zdos)
			{
				int prefab = zdo.GetPrefab();
				if (!prefabs.Contains(prefab))
				{
					continue;
				}
				if (!standing.TryGetValue(prefab, out List<Vector3> spots))
				{
					spots = new List<Vector3>();
					standing[prefab] = spots;
				}
				spots.Add(zdo.GetPosition());
			}
			return(standing);
		}

		/// <summary>
		/// Checks whether anything of some prefabs stands at a spot, within SpotReach of it
		/// </summary>
		/// <param name="standing">Where everything stands, by prefab</param>
		/// <param name="prefabs">The prefabs' hashes</param>
		/// <param name="spot">The spot</param>
		/// <returns>True when something does</returns>
		internal static bool StandsAmong(Dictionary<int, List<Vector3>> standing, List<int> prefabs, Vector3 spot)
		{
			foreach (int prefab in prefabs)
			{
				if (standing.TryGetValue(prefab, out List<Vector3> found) && found.Exists((Vector3 at) => Utils.DistanceXZ(at, spot) <= SpotReach))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether one of a city's trees stands now, as a sapling or grown
		/// </summary>
		/// <param name="spot">The tree</param>
		/// <returns>True when it does</returns>
		public static bool TreeStands(TreeSpot spot)
		{
			VillageRespawn.ZonesNear(spot.Position, SpotReach, out Vector2s min, out Vector2s max);
			HashSet<Vector2s> zones = new HashSet<Vector2s> { min, max, new Vector2s(min.x, max.y), new Vector2s(max.x, min.y) };
			List<int> prefabs = TreePrefabs(spot.Kind);
			return(StandsAmong(Standing(zones, new HashSet<int>(prefabs)), prefabs, spot.Position));
		}

		/// <summary>
		/// Checks whether a piece or cart is in the spot of one of a city's trees or bushes, like one a player built there
		/// </summary>
		/// <param name="position">The spot, on the ground</param>
		/// <returns>True when one is</returns>
		public static bool BuiltOver(Vector3 position)
		{
			return(Physics.CheckSphere(position + Vector3.up * RoomHeight, Room, LayerMask.GetMask("piece", "piece_nonsolid", "vehicle")));
		}

		/// <summary>
		/// Grows a city's bush back, unless a piece or a creature is in its spot
		/// </summary>
		/// <param name="item">The bush's item</param>
		/// <param name="position">Where it grows</param>
		/// <returns>True when it grew</returns>
		private static bool GrowBush(CityPlan.Item item, Vector3 position)
		{
			position.y = ZoneSystem.instance.GetGroundHeight(position);
			if (BuiltOver(position) || Physics.CheckSphere(position + Vector3.up * RoomHeight, Room, LayerMask.GetMask("character", "character_net", "character_noenv")))
			{
				return(false);
			}
			CityBuilder.PlaceBush(item, position);
			TestLog.Count("City trees and bushes grown back", item.Prefab);
			return(true);
		}

		/// <summary>
		/// Gets the sapling a kind of tree grows from
		/// </summary>
		/// <param name="kind">The kind, from CityPlan.TreeKinds</param>
		/// <returns>The sapling's prefab, or null when there's none</returns>
		public static Plant SaplingOf(string kind)
		{
			if (!saplings.TryGetValue(kind, out Plant sapling))
			{
				sapling = CityBuilder.Sapling(kind);
				saplings[kind] = sapling;
			}
			return(sapling);
		}

		/// <summary>
		/// Gets what planting a kind of tree takes - the seeds a player plants its sapling with
		/// </summary>
		/// <param name="kind">The kind, from CityPlan.TreeKinds</param>
		/// <param name="amount">Set to how many</param>
		/// <returns>The seeds' prefab name, or null when the tree can't be planted</returns>
		public static string SeedsOf(string kind, out int amount)
		{
			amount = 0;
			Plant sapling = SaplingOf(kind);
			if (sapling == null)
			{
				return(null);
			}
			Crops.ReadSapling(sapling.gameObject.name, out string seeds, out amount, out string _);
			return(seeds);
		}

		/// <summary>
		/// Finds what a felled tree left where a city's tree is to be planted - its stump, standing at the very spot, or a
		/// log lying within the room its sapling grows in. A bush nearby is a small tree to the game too, so only what
		/// stands at the spot counts as the stump
		/// </summary>
		/// <param name="spot">The tree</param>
		/// <returns>Its collider, or null when there's nothing left</returns>
		public static Collider LeftBy(TreeSpot spot)
		{
			Plant sapling = SaplingOf(spot.Kind);
			foreach (Collider hit in Physics.OverlapSphere(spot.Position, (sapling != null) ? sapling.m_growRadius : SpotReach))
			{
				if (hit.isTrigger || hit.GetComponentInParent<Plant>() != null)
				{
					continue;
				}
				Destructible stump = hit.GetComponentInParent<Destructible>();
				if (hit.GetComponentInParent<TreeLog>() != null || (stump != null && stump.m_destructibleType == DestructibleType.Tree && Utils.DistanceXZ(stump.transform.position, spot.Position) <= SpotReach))
				{
					return(hit);
				}
			}
			return(null);
		}

		/// <summary>
		/// Plants one of a city's trees the way a player's cultivator does - its sapling, turned at random, with the
		/// game's effect - marked as the city's (see TreeKey)
		/// </summary>
		/// <param name="spot">The tree</param>
		/// <returns>True when it's planted</returns>
		public static bool PlantTree(TreeSpot spot)
		{
			Plant sapling = SaplingOf(spot.Kind);
			if (sapling == null)
			{
				return(false);
			}
			GameObject planted = Object.Instantiate(sapling.gameObject, spot.Position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
			ZNetView view = planted.GetComponent<ZNetView>();
			if (view != null && view.IsValid())
			{
				view.GetZDO().Set(TreeKey, spot.Kind);
			}
			Piece piece = planted.GetComponent<Piece>();
			if (piece != null)
			{
				piece.m_placeEffect.Create(spot.Position, planted.transform.rotation, planted.transform);
			}
			TestLog.Count("City trees planted again", spot.Kind);
			return(true);
		}

		/// <summary>
		/// Gets the kind of tree a sapling planted for a city is
		/// </summary>
		/// <param name="plant">The sapling</param>
		/// <returns>The kind, from CityPlan.TreeKinds, or null for any other plant</returns>
		public static string KindOf(Plant plant)
		{
			ZDO zdo = ((plant.m_nview != null && plant.m_nview.IsValid()) ? plant.m_nview.GetZDO() : null);
			string kind = ((zdo != null) ? zdo.GetString(TreeKey) : "");
			return((kind.Length > 0) ? kind : null);
		}

		/// <summary>
		/// Grows a city's sapling into its tree the way the game does (see Plant.Grow), but picking a tree, turn and size
		/// that leaves the beehives near it happy, as the city's first trees do (see CityBuilder.GrowTree)
		/// </summary>
		/// <param name="plant">The sapling, owned by this client</param>
		/// <param name="kind">Its kind, from CityPlan.TreeKinds</param>
		/// <returns>The tree, or null when none could be grown, which leaves the sapling as it is</returns>
		public static GameObject GrowUp(Plant plant, string kind)
		{
			Vector3 position = plant.transform.position;
			GameObject grown = CityBuilder.GrowTree(kind, position);
			if (grown == null)
			{
				return(null);
			}
			TreeBase tree = grown.GetComponent<TreeBase>();
			if (tree != null)
			{
				tree.Grow();
			}
			plant.m_nview.Destroy();
			plant.m_growEffect.Create(position, grown.transform.rotation, null, grown.transform.localScale.x);
			TestLog.Count("City trees and bushes grown back", kind);
			return(grown);
		}
	}
}
