using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Clears a city's ground before it's built - what the world grew on it, but for what grew past its banks' least
	/// reach where the ground hardly moves (see CityPlan.KeepsGrowth), the wild creatures on it, every location
	/// reaching into it whole, like a fuling village or a tar pit, and every other building, spawner, chest, pickable and
	/// pool of tar on it, leaving whatever players built
	/// </summary>
	/// <remarks>
	/// A location's own parts that have no ZDO, like a tar pit's hollow or a ruin's stones, go with its proxy, and the
	/// ground it shaped goes back to the world's own. A part with a ZDO of its own that shapes the ground, like the
	/// generator a fuling village's huts and tents are built from again each time it loads, along with the terrain
	/// modifiers they carry, is taken away with it too, or the ground it shapes would be pulled back over the city's
	/// </remarks>
	internal static class CityClearing
	{
		/// <summary>
		/// What a prefab is, for clearing it - kept, built (a building piece, spawner, chest, pickable, rock or a farm's
		/// generator), a pool of tar, a location's proxy, or a part of a location that shapes the ground (a dungeon's
		/// generator, or anything carrying a terrain modifier of the world's), taken away only with its location
		/// </summary>
		private enum Kind
		{
			Keep,
			Built,
			Tar,
			Proxy,
			LocationPart
		}

		/// <summary>
		/// A location reaching into a city's ground - where it stands, how far it reaches and its name
		/// </summary>
		private struct Footprint
		{
			public Vector3 Center;
			public float Radius;
			public string Name;
		}

		/// <summary>
		/// How far past a city's ground a location can stand and still reach into it, in meters - farther than the widest
		/// location reaches
		/// </summary>
		private const float LocationReach = 64f;

		/// <summary>
		/// What each prefab is, by its name's hash, and how far a pool of tar reaches from its middle
		/// </summary>
		private static readonly Dictionary<int, KeyValuePair<Kind, float>> kinds = new Dictionary<int, KeyValuePair<Kind, float>>();

		/// <summary>
		/// Removes the wild creatures inside a city's walls just before its vikings move in - those that came while it was
		/// being built, after its ground was cleared (see Clear), like a Deathsquito flying in over the walls as they
		/// went up - writing to the log what it removed
		/// </summary>
		/// <param name="city">The city, with everything across it loaded</param>
		/// <returns>How many creatures it removed</returns>
		internal static int ClearWalls(Village city)
		{
			return(ClearCreatures((Vector3 at) => CityBounds.Inside(city, at), "inside the walls of the city at " + city.Farm.ToString("F0") + " before its Vikings moved in"));
		}

		/// <summary>
		/// Removes the wild creatures on the ground a city's building reaches just before its pieces or its farms go up -
		/// those that came while its ground was leveled and settled, after it was cleared (see Clear), which would
		/// otherwise end up inside its buildings and walls or among its fields and pens - writing to the log what it
		/// removed
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="plan">The city's plan, with everything across its ground loaded</param>
		/// <param name="before">What's about to go up, for the log, like "its pieces"</param>
		/// <returns>How many creatures it removed</returns>
		internal static int ClearSite(Vector3 anchor, CityPlan plan, string before)
		{
			return(ClearCreatures((Vector3 at) => plan.InSite(new Vector2(at.x - anchor.x, at.z - anchor.z)), "the ground of the city at " + anchor.ToString("F0") + " before " + before + " went up"));
		}

		/// <summary>
		/// Removes the wild creatures in an area of a city, writing to the log how many of each it removed
		/// </summary>
		/// <param name="inside">Whether a spot is in the area</param>
		/// <param name="where">Where and when, for the log, like "inside the walls of the city at (...) before ..."</param>
		/// <returns>How many creatures it removed</returns>
		private static int ClearCreatures(System.Func<Vector3, bool> inside, string where)
		{
			Dictionary<string, int> removed = new Dictionary<string, int>();
			int count = VillagePaths.ClearCreatures(inside, removed);
			if (count > 0)
			{
				List<string> names = new List<string>();
				foreach (KeyValuePair<string, int> each in removed)
				{
					names.Add(each.Value + " " + each.Key);
				}
				names.Sort(System.StringComparer.Ordinal);
				Plugin.Log.LogInfo("City: cleared " + count + " creatures from " + where + ": " + string.Join(", ", names));
			}
			return(count);
		}

		/// <summary>
		/// Clears a city's ground, writing to the log what was cleared
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		public static void Clear(Vector3 anchor, CityPlan plan, float level)
		{
			HashSet<int> wilds = VillagePaths.WildPrefabs();
			float reach = Mathf.Max(plan.Site.Max.x - plan.Site.Min.x, plan.Site.Max.y - plan.Site.Min.y) * 0.75f;
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(anchor, reach + LocationReach, zdos);
			List<Footprint> locations = ClearLocations(anchor, plan, zdos);
			int grown = 0;
			int built = 0;
			int tar = 0;
			List<string> parts = new List<string>();
			foreach (ZDO zdo in zdos)
			{
				if (!zdo.IsValid())
				{
					continue;
				}
				int prefab = zdo.GetPrefab();
				Vector3 position = zdo.GetPosition();
				Vector2 local = new Vector2(position.x - anchor.x, position.z - anchor.z);
				if (wilds.Contains(prefab))
				{
					if (plan.InSite(local) && !plan.KeepsGrowth(local, WorldGenerator.instance.GetHeight(position.x, position.z) - level))
					{
						Remove(zdo);
						grown++;
					}
					continue;
				}
				KeyValuePair<Kind, float> kind = KindOf(prefab);
				if (kind.Key == Kind.Keep || kind.Key == Kind.Proxy || zdo.GetLong(ZDOVars.s_creator, 0L) != 0L || zdo.GetString(Livestock.KindKey).Length > 0)
				{
					continue;
				}
				bool inLocation = locations.Exists((Footprint location) => Utils.DistanceXZ(location.Center, position) <= location.Radius);
				// A part that shapes the ground goes only with its location, so a dungeon's generator high over an
				// entrance the city keeps clear of is left alone
				if (kind.Key == Kind.LocationPart)
				{
					if (inLocation)
					{
						Remove(zdo);
						parts.Add(ZNetScene.instance.GetPrefab(prefab).name + " at " + position.ToString("F0"));
					}
					continue;
				}
				if (!plan.Reaches(local, kind.Value) && !inLocation)
				{
					continue;
				}
				Remove(zdo);
				if (kind.Key == Kind.Tar)
				{
					tar++;
				}
				else
				{
					built++;
				}
			}
			int creatures = VillagePaths.ClearCreatures(anchor, reach);
			Plugin.Log.LogInfo("City: cleared " + grown + " trees, rocks and plants, " + built + " pieces, spawners and chests, " + tar + " pools of tar and " + creatures + " creatures from the city's ground at " + anchor.ToString("F0"));
			if (locations.Count > 0)
			{
				Plugin.Log.LogInfo("City: took away the " + locations.Count + " locations reaching into the city's ground at " + anchor.ToString("F0") + ": " + string.Join(", ", locations.ConvertAll((Footprint location) => location.Name + " at " + location.Center.ToString("F0") + ", " + location.Radius.ToString("F0") + "m around")) + ((parts.Count > 0) ? ", with the " + parts.Count + " of their parts that shape the ground: " + string.Join(", ", parts) : ""));
			}
		}

		/// <summary>
		/// Takes away the proxy of every location reaching into a city's ground, which takes its parts with no ZDO with it -
		/// its parts with ZDOs of their own, like its buildings and a dungeon's generator, are cleared from its footprint
		/// after (see Clear)
		/// </summary>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="zdos">The ZDOs around the city</param>
		/// <returns>The locations taken away, for their other parts to be cleared</returns>
		private static List<Footprint> ClearLocations(Vector3 anchor, CityPlan plan, List<ZDO> zdos)
		{
			List<Footprint> found = new List<Footprint>();
			foreach (ZDO zdo in zdos)
			{
				if (KindOf(zdo.GetPrefab()).Key != Kind.Proxy)
				{
					continue;
				}
				ZoneSystem.ZoneLocation location = ZoneSystem.instance.GetLocation(zdo.GetInt(ZDOVars.s_location));
				float radius = ((location != null) ? Mathf.Max(location.m_exteriorRadius, location.m_interiorRadius) : 0f);
				Vector3 position = zdo.GetPosition();
				if (!plan.Reaches(new Vector2(position.x - anchor.x, position.z - anchor.z), radius))
				{
					continue;
				}
				found.Add(new Footprint { Center = position, Radius = radius, Name = ((location != null) ? location.m_prefabName : "an unknown location") });
				Remove(zdo);
			}
			return(found);
		}

		/// <summary>
		/// Works out what a prefab is, for clearing it, the first time it's asked about - a character or an item lying
		/// about is kept, since the creatures are cleared on their own and loot is left where it lies
		/// </summary>
		/// <param name="prefab">The prefab's name hash</param>
		/// <returns>What it is, and for a pool of tar how far it reaches from its middle, in meters</returns>
		private static KeyValuePair<Kind, float> KindOf(int prefab)
		{
			if (kinds.TryGetValue(prefab, out KeyValuePair<Kind, float> known))
			{
				return(known);
			}
			KeyValuePair<Kind, float> kind = new KeyValuePair<Kind, float>(Kind.Keep, 0f);
			GameObject made = ZNetScene.instance.GetPrefab(prefab);
			GameObject proxy = ZoneSystem.instance.m_locationProxyPrefab;
			LiquidVolume liquid = ((made != null) ? made.GetComponentInChildren<LiquidVolume>() : null);
			bool kept = (made == null || made.GetComponent<Character>() != null || made.GetComponent<ItemDrop>() != null || CityAnchor.IsAnchor(prefab) || CityAnchor.IsLayout(prefab));
			if (kept)
			{
				kinds[prefab] = kind;
				return(kind);
			}
			if (proxy != null && prefab == proxy.name.GetStableHashCode())
			{
				kind = new KeyValuePair<Kind, float>(Kind.Proxy, 0f);
			}
			else if (liquid != null && liquid.m_liquidType == LiquidType.Tar)
			{
				kind = new KeyValuePair<Kind, float>(Kind.Tar, liquid.m_width * liquid.m_scale / 2f);
			}
			else if (IsBuilt(made) || prefab == VillagePaths.GeneratorPrefab.GetStableHashCode())
			{
				kind = new KeyValuePair<Kind, float>(Kind.Built, 0f);
			}
			else if (ShapesGround(made))
			{
				kind = new KeyValuePair<Kind, float>(Kind.LocationPart, 0f);
			}
			kinds[prefab] = kind;
			return(kind);
		}

		/// <summary>
		/// Checks whether a prefab is a part of a location that shapes the ground - a dungeon's generator, whose rooms are
		/// built again each time it loads with the terrain modifiers they carry, like a fuling village's huts and tents,
		/// or anything carrying a terrain modifier of the world's rather than a player's
		/// </summary>
		/// <param name="prefab">The prefab</param>
		/// <returns>True when it is</returns>
		private static bool ShapesGround(GameObject prefab)
		{
			if (prefab.GetComponent<DungeonGenerator>() != null)
			{
				return(true);
			}
			foreach (TerrainModifier modifier in prefab.GetComponentsInChildren<TerrainModifier>(true))
			{
				if (!modifier.m_playerModifiction)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a prefab is something a location puts up - a building piece, a spawner, a chest, something
		/// picked or a rock or other thing that's broken
		/// </summary>
		/// <param name="prefab">The prefab</param>
		/// <returns>True when it is</returns>
		private static bool IsBuilt(GameObject prefab)
		{
			return(prefab.GetComponent<WearNTear>() != null || prefab.GetComponent<CreatureSpawner>() != null || prefab.GetComponent<SpawnArea>() != null || prefab.GetComponent<Container>() != null || prefab.GetComponent<Pickable>() != null || prefab.GetComponent<Destructible>() != null || prefab.GetComponent<MineRock>() != null || prefab.GetComponent<MineRock5>() != null);
		}

		/// <summary>
		/// Takes away an object, loaded or not
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		internal static void Remove(ZDO zdo)
		{
			ZNetView view = ZNetScene.instance.FindInstance(zdo);
			if (view != null)
			{
				view.ClaimOwnership();
				ZNetScene.instance.Destroy(view.gameObject);
			}
			else
			{
				zdo.SetOwner(ZDOMan.GetSessionID());
				ZDOMan.instance.DestroyZDO(zdo);
			}
		}
	}
}
