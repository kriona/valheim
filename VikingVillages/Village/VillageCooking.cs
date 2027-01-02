using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The village's cooking stations - those its buildings were designed with, over their fires, and any a player put
	/// up - and what its vikings do with them: put raw meat on, see what's cooking and take off what's done
	/// </summary>
	/// <remarks>
	/// A station only cooks on the client that owns it, so a viking takes it over as it cooks there
	/// </remarks>
	internal static class VillageCooking
	{
		/// <summary>
		/// The cooking stations the vikings cook at - the wooden one, and the iron one
		/// </summary>
		public const string StationPrefab = "piece_cookingstation";
		public static readonly int StationHash = StationPrefab.GetStableHashCode();
		public const string IronStationPrefab = "piece_cookingstation_iron";
		public static readonly int IronStationHash = IronStationPrefab.GetStableHashCode();

		/// <summary>
		/// The oven a village from the Plains on bakes its dough in, which the vikings cook at like a cooking station,
		/// keeping it fueled themselves since it burns its own fuel
		/// </summary>
		public static readonly int OvenHash = CropUse.OvenPrefab.GetStableHashCode();

		/// <summary>
		/// The cauldron a village of the Black Forest or a harder biome has in its cookhouse
		/// </summary>
		public const string CauldronPrefab = "piece_cauldron";
		public static readonly int CauldronHash = CauldronPrefab.GetStableHashCode();

		/// <summary>
		/// The food preparation table a village from the Plains on makes its bread dough and uncooked pies at, for its
		/// oven to bake
		/// </summary>
		public const string PrepTablePrefab = "piece_preptable";
		public static readonly int PrepTableHash = PrepTablePrefab.GetStableHashCode();

		/// <summary>
		/// Checks whether a crafting station is one a village makes its meals at - its cauldron, or its food preparation
		/// table
		/// </summary>
		/// <param name="station">The station's prefab name</param>
		/// <returns>True when it is</returns>
		public static bool IsMealStation(string station)
		{
			return(station == CauldronPrefab || station == PrepTablePrefab);
		}

		/// <summary>
		/// The extensions that raise a cauldron's level, one more for each biome after the Black Forest, in that order -
		/// the spice rack for the Swamp, then the butcher's table, the pots and pans, the mortar and pestle, the rolling
		/// pins and the smoker for the Deep North (see CauldronLevel)
		/// </summary>
		private static readonly string[] CauldronExtensions =
		{
			"cauldron_ext1_spice", "cauldron_ext3_butchertable", "cauldron_ext4_pots", "cauldron_ext5_mortarandpestle",
			"cauldron_ext6_rollingpins", "cauldron_ext7_smoker"
		};

		/// <summary>
		/// The loaded villages' burning bonfires as last found, and how often they're looked for again, in seconds
		/// </summary>
		private static readonly List<Fireplace> villageFires = new List<Fireplace>();
		private static float nextVillageFireCheck;
		private const float VillageFireCheckInterval = 2f;

		/// <summary>
		/// How far from a village's bonfire a cooking station's middle can be for the bonfire to run it, in meters
		/// </summary>
		private const float VillageFireReach = 5f;

		/// <summary>
		/// Checks whether a fire is a bonfire, rather than a campfire or the like
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <returns>True when it is</returns>
		private static bool IsBonfire(Fireplace fire)
		{
			return(Utils.GetPrefabName(fire.gameObject).StartsWith("bonfire", System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Checks whether a cooking station sits on a village's burning bonfire - any one of its fire check points, or
		/// its middle when it has none, in the bonfire's flames - so the bonfire runs it, even a station whose check
		/// points the game would need a hearth or several campfires under all at once. A village's campfire doesn't
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>True when it does</returns>
		public static bool OnVillageFire(CookingStation station)
		{
			if (station == null || !station.m_requireFire || !ServerCheck.Active)
			{
				return(false);
			}
			if (Time.time >= nextVillageFireCheck)
			{
				nextVillageFireCheck = Time.time + VillageFireCheckInterval;
				FindVillageFires();
			}
			Vector3 middle = station.transform.position;
			float radius = (station.m_cheapFireCheck ? 0.25f : station.m_fireCheckRadius);
			foreach (Fireplace fire in villageFires)
			{
				if (fire == null || !fire.IsBurning() || Utils.DistanceXZ(fire.transform.position, middle) > VillageFireReach)
				{
					continue;
				}
				if (station.m_fireCheckPoints == null || station.m_fireCheckPoints.Length == 0)
				{
					if (InFlames(fire, middle, radius))
					{
						return(true);
					}
					continue;
				}
				foreach (Transform point in station.m_fireCheckPoints)
				{
					if (point != null && InFlames(fire, point.position, radius))
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Notes the loaded villages' bonfires that are burning
		/// </summary>
		private static void FindVillageFires()
		{
			villageFires.Clear();
			foreach (Village village in Village.Loaded())
			{
				Fireplace fire = village.Fire();
				if (fire != null && fire.m_nview != null && fire.m_nview.IsValid() && fire.IsBurning() && IsBonfire(fire))
				{
					villageFires.Add(fire);
				}
			}
		}

		/// <summary>
		/// Checks whether a point is in a fire's own flames - within a radius of one of its burning effect areas, which
		/// are only active while it burns
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <param name="point">The point</param>
		/// <param name="radius">How near the flames it has to be, in meters</param>
		/// <returns>True when it is</returns>
		private static bool InFlames(Fireplace fire, Vector3 point, float radius)
		{
			foreach (EffectArea area in fire.GetComponentsInChildren<EffectArea>())
			{
				if ((area.m_type & EffectArea.Type.Burning) == 0)
				{
					continue;
				}
				Collider flames = area.GetComponent<Collider>();
				if (flames != null && flames.enabled && Vector3.Distance(flames.ClosestPoint(point), point) <= radius)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a prefab is one of the cooking stations the vikings cook at
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>True when it is</returns>
		public static bool IsStation(int prefab)
		{
			return(prefab == StationHash || prefab == IronStationHash);
		}

		/// <summary>
		/// Works out a village's biome, the one everything about it goes by - its vikings (see VikingCore.Generate), how
		/// it's built and stocked, and its quests - the hardest within VillageFarmhouses.HardBiomeVikingReach of its farm,
		/// or the farm's own, by its index into VikingGear's tables. A harbor's is always the Mistlands, whatever lies
		/// under it, and an Ashlands city's the Ashlands
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The index, from 0 for the Meadows</returns>
		public static int VillageBiome(Village village)
		{
			CityKind city = CityKind.BaseOf(village);
			return((city != CityKind.Plains) ? city.Biome : BiomeAt(village.Farm));
		}

		/// <summary>
		/// Works out a village's biome (see VillageBiome) from its generator or anchor, for a server that hasn't loaded
		/// the village
		/// </summary>
		/// <param name="anchor">The ZDO of its generator or anchor</param>
		/// <returns>The index, from 0 for the Meadows</returns>
		public static int BiomeOf(ZDO anchor)
		{
			CityKind city = CityKind.BaseOf(anchor);
			return((city != CityKind.Plains) ? city.Biome : BiomeAt(anchor.GetPosition()));
		}

		/// <summary>
		/// Works out the level of the cauldron a village of a biome cooks with - 1 in the Black Forest, and one more for
		/// each of its extensions after that
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The level, or 0 for a village with no cauldron</returns>
		internal static int CauldronLevel(int biome)
		{
			int forest = ResourceBook.BlackForest;
			if (biome < forest)
			{
				return(0);
			}
			return(1 + Mathf.Min(biome - forest, CauldronExtensions.Length));
		}

		/// <summary>
		/// Picks the cooking station whose foods a village of a biome can cook - the wooden one up to the Swamp, and from
		/// the Mountains on the iron one, which cooks everything the wooden one does and more
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The station's prefab name</returns>
		internal static string StationOf(int biome)
		{
			return((biome >= ResourceBook.Mountain) ? IronStationPrefab : StationPrefab);
		}

		/// <summary>
		/// Works out the biome of the village whose farm stands at a spot (see VillageBiome) - for working one out before
		/// the village is loaded, like a farm a portal could lead to, or while its ground is laid
		/// </summary>
		/// <param name="farm">Where the farm stands</param>
		/// <returns>The index, from 0 for the Meadows</returns>
		public static int BiomeAt(Vector3 farm)
		{
			if (WorldGenerator.instance == null)
			{
				return(0);
			}
			int own = VikingGear.IndexOf(WorldGenerator.instance.GetBiome(farm));
			return(Mathf.Max(own, VillageFarmhouses.HardestBiomeNear(farm, VillageFarmhouses.HardBiomeVikingReach)));
		}

		/// <summary>
		/// Gets the biome of the village whose farm stands at a spot (see BiomeAt) as the game's biome
		/// </summary>
		/// <param name="farm">Where the farm stands</param>
		/// <returns>The biome, or None before the world is generated</returns>
		public static Heightmap.Biome GameBiomeAt(Vector3 farm)
		{
			return((WorldGenerator.instance != null) ? VikingGear.Get(BiomeAt(farm)).Biome : Heightmap.Biome.None);
		}

		/// <summary>
		/// The items the cooking station cooks, by prefab name
		/// </summary>
		private static HashSet<string> raws;

		/// <summary>
		/// A loaded cooking station or oven and where it stands, as ListStations found it
		/// </summary>
		private struct StationSpot
		{
			public CookingStation Station;
			public Vector3 Position;
		}

		/// <summary>
		/// How often each village's loaded stations are listed again, in seconds - every viking looking for work asks for
		/// them, and listing them goes through every object loaded
		/// </summary>
		private const float StationListTime = 2f;

		/// <summary>
		/// Each village's loaded stations as they were last listed, and when the lists were started again, in Time.time
		/// seconds, or -1 before they have been
		/// </summary>
		private static readonly Dictionary<Village, List<StationSpot>> listedStations = new Dictionary<Village, List<StationSpot>>();
		private static float stationsListedAt = -1f;

		/// <summary>
		/// The distances of the stations Stations has put in order so far, matching them one for one - kept to be filled
		/// again on each call
		/// </summary>
		private static readonly List<float> sortedDistances = new List<float>();

		/// <summary>
		/// Lists a village's loaded cooking stations and ovens, nearest a point first - from the village's stations as
		/// they were listed within the last StationListTime seconds, leaving out any destroyed since
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="near">The point</param>
		/// <returns>The stations</returns>
		public static List<CookingStation> Stations(Village village, Vector3 near)
		{
			List<StationSpot> spots = ListStations(village);
			List<CookingStation> stations = new List<CookingStation>(spots.Count);
			sortedDistances.Clear();
			foreach (StationSpot spot in spots)
			{
				if (spot.Station == null || spot.Station.m_nview == null || !spot.Station.m_nview.IsValid())
				{
					continue;
				}
				float distance = (spot.Position - near).sqrMagnitude;
				int at = SortedPlace(sortedDistances, distance);
				sortedDistances.Insert(at, distance);
				stations.Insert(at, spot.Station);
			}
			return(stations);
		}

		/// <summary>
		/// Finds where a value goes among values in order, smallest first - after any equal to it, so those in order
		/// already keep it
		/// </summary>
		/// <param name="sorted">The values, smallest first</param>
		/// <param name="value">The value</param>
		/// <returns>The index to put it at</returns>
		internal static int SortedPlace(List<float> sorted, float value)
		{
			int at = sorted.Count;
			while (at > 0 && sorted[at - 1] > value)
			{
				at--;
			}
			return(at);
		}

		/// <summary>
		/// Gets a village's loaded cooking stations and ovens, listing them in one pass over the scene unless they were
		/// listed less than StationListTime seconds ago
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The stations and where they stand, some of which may have been destroyed since</returns>
		private static List<StationSpot> ListStations(Village village)
		{
			if (stationsListedAt < 0f || Time.time - stationsListedAt >= StationListTime || Time.time < stationsListedAt)
			{
				listedStations.Clear();
				stationsListedAt = Time.time;
			}
			if (listedStations.TryGetValue(village, out List<StationSpot> spots))
			{
				return(spots);
			}
			spots = new List<StationSpot>();
			listedStations[village] = spots;
			if (ZNetScene.instance == null)
			{
				return(spots);
			}
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				int prefab = instance.Key.GetPrefab();
				if (!(IsStation(prefab) || prefab == OvenHash) || instance.Value == null || !instance.Value.IsValid())
				{
					continue;
				}
				Vector3 position = instance.Value.transform.position;
				if (!village.OwnsPiece(position))
				{
					continue;
				}
				CookingStation station = instance.Value.GetComponent<CookingStation>();
				if (station != null)
				{
					spots.Add(new StationSpot { Station = station, Position = position });
				}
			}
			return(spots);
		}

		/// <summary>
		/// Checks whether an item is raw food the cooking station cooks, like raw meat
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		public static bool IsRaw(ItemDrop.ItemData item)
		{
			return(item != null && item.m_dropPrefab != null && IsRaw(PrefabNames.Of(item.m_dropPrefab)));
		}

		/// <summary>
		/// Checks whether an item is raw food the cooking station or oven cooks, like raw meat or bread dough, by its
		/// prefab name
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <returns>True when it is</returns>
		public static bool IsRaw(string name)
		{
			// What either station cooks - the iron one cooks the wooden one's and more - and what the oven bakes
			if (raws == null)
			{
				if (ZNetScene.instance == null)
				{
					return(false);
				}
				raws = new HashSet<string>();
				foreach (string stationPrefab in new[] { StationPrefab, IronStationPrefab, CropUse.OvenPrefab })
				{
					GameObject prefab = ZNetScene.instance.GetPrefab(stationPrefab);
					CookingStation station = ((prefab != null) ? prefab.GetComponent<CookingStation>() : null);
					if (station == null)
					{
						continue;
					}
					foreach (CookingStation.ItemConversion conversion in station.m_conversion)
					{
						if (conversion.m_from != null)
						{
							raws.Add(conversion.m_from.gameObject.name);
						}
					}
				}
			}
			return(raws.Contains(name));
		}

		/// <summary>
		/// The items the cauldron's recipes take, by prefab name
		/// </summary>
		private static HashSet<string> cauldronIngredients;

		/// <summary>
		/// Checks whether an item is something one of the cauldron's recipes takes, like thistle for sausages
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <returns>True when it is</returns>
		public static bool IsCauldronIngredient(string name)
		{
			if (cauldronIngredients == null)
			{
				if (ObjectDB.instance == null || ObjectDB.instance.m_recipes.Count == 0)
				{
					return(false);
				}
				cauldronIngredients = new HashSet<string>();
				foreach (Recipe recipe in ObjectDB.instance.m_recipes)
				{
					if (recipe == null || recipe.m_craftingStation == null || recipe.m_craftingStation.gameObject.name != CauldronPrefab)
					{
						continue;
					}
					foreach (Piece.Requirement requirement in recipe.m_resources)
					{
						if (requirement.m_resItem != null)
						{
							cauldronIngredients.Add(requirement.m_resItem.gameObject.name);
						}
					}
				}
			}
			return(cauldronIngredients.Contains(name));
		}

		/// <summary>
		/// Checks whether a cooking station cooks an item
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="item">The item</param>
		/// <returns>True when it does</returns>
		public static bool Cooks(CookingStation station, ItemDrop.ItemData item)
		{
			return(item != null && item.m_dropPrefab != null && RawFor(station).Contains(PrefabNames.Of(item.m_dropPrefab)));
		}

		/// <summary>
		/// The raw food each cooking station cooks, by prefab name, and the frame the lists were started again in (see
		/// RawFor)
		/// </summary>
		private static readonly Dictionary<CookingStation, HashSet<string>> stationRaws = new Dictionary<CookingStation, HashSet<string>>();
		private static int stationRawsAt = -1;

		/// <summary>
		/// Lists the raw food a cooking station cooks, once a frame for each station - a cook asks about every stack in the
		/// village's chests for each station, and the game's CookingStation.IsItemAllowed, which this follows, makes a new
		/// string of each food's name every time. Kept no longer than the frame, so food another mod adds counts at once
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>The food's prefab names, only read</returns>
		private static HashSet<string> RawFor(CookingStation station)
		{
			if (Time.frameCount != stationRawsAt)
			{
				stationRaws.Clear();
				stationRawsAt = Time.frameCount;
			}
			if (stationRaws.TryGetValue(station, out HashSet<string> names))
			{
				return(names);
			}
			names = new HashSet<string>();
			foreach (CookingStation.ItemConversion conversion in station.m_conversion)
			{
				if (conversion.m_from != null)
				{
					names.Add(conversion.m_from.gameObject.name);
				}
			}
			stationRaws[station] = names;
			return(names);
		}

		/// <summary>
		/// Checks whether two cooking stations are of the same kind and cook the same raw food, so what the chests hold for
		/// one they hold for the other
		/// </summary>
		/// <param name="station">A station</param>
		/// <param name="other">The other</param>
		/// <returns>True when they are</returns>
		public static bool CookAlike(CookingStation station, CookingStation other)
		{
			return(station.m_nview.GetZDO().GetPrefab() == other.m_nview.GetZDO().GetPrefab() && RawFor(station).SetEquals(RawFor(other)));
		}

		/// <summary>
		/// Checks whether a cooking station cooks now, the way the game works it out (see CookingStation.UpdateCooking) -
		/// one over a fire with the fire lit, or one that burns its own fuel, like the oven, with fuel in it
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>True when it does</returns>
		public static bool IsLit(CookingStation station)
		{
			if (station == null || station.m_nview == null || !station.m_nview.IsValid())
			{
				return(false);
			}
			return((station.m_requireFire && station.IsFireLit()) || (station.m_useFuel && station.GetFuel() > 0f));
		}

		/// <summary>
		/// Counts a cooking station's empty slots
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>How many</returns>
		public static int FreeSlots(CookingStation station)
		{
			int free = 0;
			for (int i = 0; i < station.m_slots.Length; i++)
			{
				station.GetSlot(i, out string name, out float _, out CookingStation.Status _, out bool _);
				if (name == "")
				{
					free++;
				}
			}
			return(free);
		}

		/// <summary>
		/// Describes what's on a village's cooking stations and who holds them, for the village's summary - the food
		/// still cooking, done and burnt on all of them together, and each viking holding one with what it's doing
		/// </summary>
		/// <param name="stations">The stations</param>
		/// <returns>The description, like "3 cooking, 1 done, held by Asny at (749, 99, 25) (Cook, ...)"</returns>
		public static string DescribeStations(List<CookingStation> stations)
		{
			int cooking = 0;
			int done = 0;
			int burnt = 0;
			List<string> holders = new List<string>();
			foreach (CookingStation station in stations)
			{
				if (station == null || station.m_nview == null || !station.m_nview.IsValid())
				{
					continue;
				}
				for (int i = 0; i < station.m_slots.Length; i++)
				{
					station.GetSlot(i, out string name, out float _, out CookingStation.Status status, out bool _);
					if (name == "")
					{
						continue;
					}
					if (status == CookingStation.Status.Burnt || (station.m_overCookedItem != null && name == station.m_overCookedItem.gameObject.name))
					{
						burnt++;
					}
					else if (station.IsItemDone(name))
					{
						done++;
					}
					else
					{
						cooking++;
					}
				}
				string holder = VillageLife.ClaimHolder(station.m_nview);
				if (holder.Length > 0 && !holders.Contains(holder))
				{
					holders.Add(holder);
				}
			}
			string load = DescribeLoad(cooking, done, burnt);
			return((holders.Count > 0) ? load + ", held by " + string.Join(" and ", holders) : load);
		}

		/// <summary>
		/// Describes how much food is on cooking stations, leaving out what there's none of
		/// </summary>
		/// <param name="cooking">How many pieces are still cooking</param>
		/// <param name="done">How many are done</param>
		/// <param name="burnt">How many have burnt</param>
		/// <returns>The description, like "3 cooking, 1 done", or "empty" when there's nothing on them</returns>
		internal static string DescribeLoad(int cooking, int done, int burnt)
		{
			List<string> parts = new List<string>();
			if (cooking > 0)
			{
				parts.Add(cooking + " cooking");
			}
			if (done > 0)
			{
				parts.Add(done + " done");
			}
			if (burnt > 0)
			{
				parts.Add(burnt + " burnt");
			}
			return((parts.Count > 0) ? string.Join(", ", parts) : "empty");
		}

		/// <summary>
		/// Lists what's on a cooking station or oven, cooking or done - raw food as what it cooks into, and burnt food as
		/// what it burnt to
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>The prefab name of each piece, empty for a station that's gone</returns>
		public static List<string> FoodOn(CookingStation station)
		{
			List<string> foods = new List<string>();
			if (station == null || station.m_nview == null || !station.m_nview.IsValid())
			{
				return(foods);
			}
			for (int i = 0; i < station.m_slots.Length; i++)
			{
				station.GetSlot(i, out string item, out float _, out CookingStation.Status _, out bool _);
				if (string.IsNullOrEmpty(item))
				{
					continue;
				}
				CookingStation.ItemConversion conversion = station.m_conversion.Find((CookingStation.ItemConversion found) => found.m_from != null && found.m_to != null && found.m_from.gameObject.name == item);
				foods.Add((conversion != null) ? conversion.m_to.gameObject.name : item);
			}
			return(foods);
		}

		/// <summary>
		/// How many of each food were on each village's stations when last counted, by prefab name, and the frame the
		/// counts were started again in (see FoodOnStations)
		/// </summary>
		private static readonly Dictionary<Village, Dictionary<string, int>> stationFood = new Dictionary<Village, Dictionary<string, int>>();
		private static int stationFoodAt = -1;

		/// <summary>
		/// Counts the food on a village's loaded cooking stations and ovens (see FoodOn), once a frame for each village,
		/// since a cook weighs every raw food in the chests by it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How many of each food, by prefab name, only read</returns>
		public static Dictionary<string, int> FoodOnStations(Village village)
		{
			if (Time.frameCount != stationFoodAt)
			{
				stationFood.Clear();
				stationFoodAt = Time.frameCount;
			}
			if (stationFood.TryGetValue(village, out Dictionary<string, int> counts))
			{
				return(counts);
			}
			counts = new Dictionary<string, int>();
			stationFood[village] = counts;
			foreach (StationSpot spot in ListStations(village))
			{
				foreach (string food in FoodOn(spot.Station))
				{
					CityLedger.Add(counts, food, 1);
				}
			}
			return(counts);
		}

		/// <summary>
		/// Puts raw food on a cooking station's next empty slot, the way a player does
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="prefabName">The food's prefab</param>
		public static void Add(CookingStation station, string prefabName)
		{
			if (!station.m_nview.IsOwner())
			{
				station.m_nview.ClaimOwnership();
			}
			station.m_nview.InvokeRPC("RPC_AddItem", prefabName, false);
		}

		/// <summary>
		/// Takes everything done off a cooking station, taking the station over first so it can be changed
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>The prefabs of what came off</returns>
		public static List<string> TakeDone(CookingStation station)
		{
			List<string> taken = new List<string>();
			if (!station.m_nview.IsOwner())
			{
				station.m_nview.ClaimOwnership();
			}
			for (int i = 0; i < station.m_slots.Length; i++)
			{
				station.GetSlot(i, out string name, out float _, out CookingStation.Status _, out bool _);
				if (name == "" || !station.IsItemDone(name))
				{
					continue;
				}
				taken.Add(name);
				station.SetSlot(i, "", 0f, CookingStation.Status.NotDone, false, 0L);
				station.m_nview.InvokeRPC(ZNetView.Everybody, "RPC_SetSlotVisual", i, "");
			}
			return(taken);
		}
	}
}
