using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Rebuilds the abandoned houses a farm's village takes in as tier A houses of its biome's blueprints, rather than
	/// fixing them up and furnishing them - torn down and built again where they stood, their doors toward the farm's
	/// middle, where its bonfire stands
	/// </summary>
	internal static class AbandonedHouses
	{
		/// <summary>
		/// The farm generator's ZDO key for the abandoned houses rebuilt from blueprints - where each stands, half its
		/// width and depth and which way it's turned, so the village's houses are noted at their new size (see Resize)
		/// </summary>
		public static readonly int RebuiltKey = "kriona.VikingVillages.villageRebuiltHouses".GetStableHashCode();

		/// <summary>
		/// The tier of the designs abandoned houses are rebuilt from
		/// </summary>
		private const char Tier = 'A';

		/// <summary>
		/// How far from an abandoned house's middle it reaches when its location isn't found, in meters - the reach of
		/// most of the game's abandoned houses
		/// </summary>
		private const float DefaultReach = 8f;

		/// <summary>
		/// How close a location's middle has to be to a house's to be the house's own, in meters
		/// </summary>
		internal const float LocationMatch = 1f;

		/// <summary>
		/// How far a rebuilt house keeps from an oak's trunk, in meters
		/// </summary>
		private const float OakClearance = 1f;

		/// <summary>
		/// Rebuilds a village's abandoned houses - those it took in, not its farm's own farmhouses - as tier A houses of
		/// its biome's blueprints, each design used once before any is used again and built mirrored half the time (see
		/// BlueprintMirror), trying each design in turn (see TryOrder) when one would crowd another house or an oak, or
		/// stand on ground too uneven for it. A house none of them fits is left as it is, to be furnished. A village
		/// whose biome has no tier A house leaves them all
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO, owned by this client</param>
		/// <param name="farm">Where the farm's generator stands, the middle its farmhouses face</param>
		/// <param name="farmhouses">The farm's own farmhouses</param>
		/// <param name="houses">The village's houses, each rebuilt one changed to its new size</param>
		/// <returns>How many were rebuilt</returns>
		public static int Rebuild(ZDO zdo, Vector3 farm, List<VillagePaths.House> farmhouses, List<VillagePaths.House> houses)
		{
			if (!VillageBlueprints.ForBiome(VillageCooking.GameBiomeAt(farm), out List<List<VillageBlueprints.Design>> _, out List<VillageBlueprints.Design> designs))
			{
				return(0);
			}
			List<VillageBlueprints.Design> tierA = designs.FindAll((VillageBlueprints.Design design) => design.Tier == Tier);
			if (tierA.Count == 0)
			{
				return(0);
			}
			int biome = VillageCooking.BiomeAt(farm);
			List<VillageBlueprints.Design> unused = new List<VillageBlueprints.Design>();
			int rebuilt = 0;
			for (int i = 0; i < houses.Count; i++)
			{
				VillagePaths.House house = houses[i];
				if (farmhouses.Exists((VillagePaths.House own) => Utils.DistanceXZ(own.Center, house.Center) <= LocationMatch) || VillageBlueprints.IsBlueprintHouse(zdo, house))
				{
					continue;
				}
				if (unused.Count == 0)
				{
					unused.AddRange(tierA);
				}
				List<string> misses = new List<string>();
				Vector3 abandoned = house.Center;
				foreach (VillageBlueprints.Design drawn in TryOrder(unused, tierA, Random.Range(0, unused.Count)))
				{
					VillageBlueprints.Design design = ((Random.value < BlueprintMirror.Chance) ? BlueprintMirror.Mirrored(drawn) : drawn);
					if (!Fit(design, abandoned, farm, houses, i, out Vector3 point, out Quaternion rotation, out VillageBlueprints.Design built, out string why))
					{
						misses.Add(design.Name + " " + why);
						continue;
					}
					unused.Remove(drawn);
					int torn = TearDown(abandoned, new VillageLayout.Footprint { Center = point, Rotation = rotation, Half = built.Half }, houses, i);
					VillageBlueprints.RecordLeftOut(zdo, VillageBlueprints.Build(built, point, rotation, ZoneSystem.SpawnMode.Full, biome));
					VillageBlueprints.RecordHouse(zdo, point, built.Raised, built.Gap);
					house.Center = point;
					house.Half = built.Half;
					house.HalfSize = Mathf.Max(built.Half.x, built.Half.y);
					house.Yaw = rotation.eulerAngles.y;
					house.Doors = null;
					houses[i] = house;
					Record(zdo, house);
					rebuilt++;
					Plugin.Log.LogInfo("Rebuilt the abandoned house at " + Coords.Of(point) + " from the house blueprint " + design.Name + ", tearing down its " + torn + " pieces" + ((misses.Count > 0) ? ", as " + string.Join(" and ", misses) : ""));
					misses = null;
					break;
				}
				if (misses != null)
				{
					Plugin.Log.LogInfo("Left the abandoned house at " + Coords.Of(abandoned) + " as it stands, since none of the " + misses.Count + " tier A house blueprints fits there: " + string.Join(", ", misses));
				}
			}
			return(rebuilt);
		}

		/// <summary>
		/// Works out where a design stands in place of an abandoned house - at the house's middle, at the height
		/// VillageLayout.GroundUnder finds, its doors turned toward the farm's middle as near as a player could turn
		/// it (see VillageLayout.FacingYaw) - when the ground is even enough and it keeps clear of the village's other houses
		/// and its oaks
		/// </summary>
		/// <param name="design">The design</param>
		/// <param name="center">The abandoned house's middle</param>
		/// <param name="farm">The farm's middle</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="index">The abandoned house's place among them</param>
		/// <param name="point">Set to where the design's middle stands</param>
		/// <param name="rotation">Set to which way it's turned</param>
		/// <param name="built">Set to the design it's built from - a raised design's copy on the ground, on dry, even
		/// ground (see BlueprintGround), or the design itself</param>
		/// <param name="why">Set to why it doesn't fit, for the log, or null when it does</param>
		/// <returns>False when it doesn't fit</returns>
		private static bool Fit(VillageBlueprints.Design design, Vector3 center, Vector3 farm, List<VillagePaths.House> houses, int index, out Vector3 point, out Quaternion rotation, out VillageBlueprints.Design built, out string why)
		{
			point = center;
			built = design;
			why = null;
			rotation = Quaternion.Euler(0f, VillageLayout.FacingYaw(design.DoorDirection, center, farm), 0f);
			VillageLayout.Footprint footprint = new VillageLayout.Footprint { Center = center, Rotation = rotation, Half = design.Half };
			for (int i = 0; i < houses.Count; i++)
			{
				if (i != index && VillageLayout.Overlaps(footprint, HouseFootprint(houses[i])))
				{
					why = "would crowd the house at " + Coords.Of(houses[i].Center);
					return(false);
				}
			}
			VillageLayout.Footprint padded = new VillageLayout.Footprint { Center = center, Rotation = rotation, Half = design.Half + new Vector2(OakClearance, OakClearance) };
			foreach (ZNetView view in ZNetScene.instance.m_instances.Values)
			{
				if (VillageOaks.IsOak(view) && VillageLayout.Overlaps(padded, new VillageLayout.Footprint { Center = view.transform.position, Rotation = Quaternion.identity, Half = Vector2.zero }))
				{
					why = "would crowd the oak at " + Coords.Of(view.transform.position);
					return(false);
				}
			}
			if (!VillageLayout.GroundUnder(footprint, design, float.MinValue, VillageCooking.BiomeAt(farm), out built, out float ground))
			{
				why = "would stand on ground too uneven for it";
				return(false);
			}
			point.y = ground;
			return(true);
		}

		/// <summary>
		/// Lists the order the designs are tried in for an abandoned house - the one drawn first, then the rest not yet
		/// used, in their order, then the ones used already, so each design is used once before any is used again while
		/// one of them fits
		/// </summary>
		/// <typeparam name="T">The kind of design</typeparam>
		/// <param name="unused">The designs not yet used, never empty</param>
		/// <param name="all">Every design</param>
		/// <param name="first">The index in unused of the one drawn first</param>
		/// <returns>Every design, each once</returns>
		internal static List<T> TryOrder<T>(List<T> unused, List<T> all, int first)
		{
			List<T> order = new List<T>();
			order.Add(unused[first]);
			foreach (T design in unused)
			{
				if (!order.Contains(design))
				{
					order.Add(design);
				}
			}
			foreach (T design in all)
			{
				if (!order.Contains(design))
				{
					order.Add(design);
				}
			}
			return(order);
		}

		/// <summary>
		/// Gets the footprint of one of a village's houses
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>Its footprint</returns>
		private static VillageLayout.Footprint HouseFootprint(VillagePaths.House house)
		{
			return(new VillageLayout.Footprint { Center = house.Center, Rotation = Quaternion.Euler(0f, house.Yaw, 0f), Half = Village.HouseHalf(house) });
		}

		/// <summary>
		/// Finds how far an abandoned house reaches from its middle - its location's exterior radius, or DefaultReach
		/// when its location isn't loaded
		/// </summary>
		/// <param name="center">The house's middle</param>
		/// <returns>The reach, in meters</returns>
		internal static float Reach(Vector3 center)
		{
			foreach (Location location in Location.s_allLocations)
			{
				if (location != null && Utils.DistanceXZ(location.transform.position, center) <= LocationMatch)
				{
					return(location.m_exteriorRadius);
				}
			}
			return(DefaultReach);
		}

		/// <summary>
		/// Tears down an abandoned house - the building pieces its location stands within reach of its middle, built by
		/// no player and not the village's own - along with the village's own pieces in the way of the house it's rebuilt
		/// as, like the beehive put up outside it, leaving any piece in another of the village's houses
		/// </summary>
		/// <param name="center">The house's middle</param>
		/// <param name="rebuilt">The footprint of the house it's rebuilt as</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="index">The house's place among them</param>
		/// <returns>How many pieces were torn down</returns>
		private static int TearDown(Vector3 center, VillageLayout.Footprint rebuilt, List<VillagePaths.House> houses, int index)
		{
			float reach = Reach(center);
			List<ZNetView> torn = new List<ZNetView>();
			foreach (ZNetView view in ZNetScene.instance.m_instances.Values)
			{
				if (view == null || !view.IsValid() || view.GetComponent<Piece>() == null || (Utils.DistanceXZ(view.transform.position, center) > reach && !Inside(rebuilt, view.transform.position)))
				{
					continue;
				}
				ZDO zdo = view.GetZDO();
				if (zdo.GetLong(ZDOVars.s_creator, 0L) != 0L || (zdo.GetBool(VillageRecords.BuiltKey) && !Inside(rebuilt, view.transform.position)))
				{
					continue;
				}
				bool other = false;
				for (int i = 0; i < houses.Count; i++)
				{
					if (i != index && Village.InHouse(houses[i], view.transform.position, 0.5f))
					{
						other = true;
						break;
					}
				}
				if (!other)
				{
					torn.Add(view);
				}
			}
			foreach (ZNetView view in torn)
			{
				view.ClaimOwnership();
				ZNetScene.instance.Destroy(view.gameObject);
			}
			return(torn.Count);
		}

		/// <summary>
		/// Checks whether a spot lies within a footprint, seen from above
		/// </summary>
		/// <param name="footprint">The footprint</param>
		/// <param name="point">The spot</param>
		/// <returns>True when it does</returns>
		private static bool Inside(VillageLayout.Footprint footprint, Vector3 point)
		{
			Vector3 local = Quaternion.Inverse(footprint.Rotation) * (point - footprint.Center);
			return(Mathf.Abs(local.x) <= footprint.Half.x && Mathf.Abs(local.z) <= footprint.Half.y);
		}

		/// <summary>
		/// Notes an abandoned house rebuilt from a blueprint in its farm's generator
		/// </summary>
		/// <param name="zdo">The generator's ZDO</param>
		/// <param name="house">The house as rebuilt</param>
		private static void Record(ZDO zdo, VillagePaths.House house)
		{
			List<VillagePaths.House> rebuilt = Read(zdo);
			rebuilt.Add(house);
			ZPackage pkg = new ZPackage();
			pkg.Write(rebuilt.Count);
			foreach (VillagePaths.House each in rebuilt)
			{
				pkg.Write(each.Center);
				pkg.Write(each.Half.x);
				pkg.Write(each.Half.y);
				pkg.Write(each.Yaw);
			}
			zdo.Set(RebuiltKey, pkg.GetArray());
		}

		/// <summary>
		/// Reads the abandoned houses rebuilt from blueprints noted in a farm's generator
		/// </summary>
		/// <param name="zdo">The generator's ZDO</param>
		/// <returns>The houses as rebuilt</returns>
		private static List<VillagePaths.House> Read(ZDO zdo)
		{
			List<VillagePaths.House> rebuilt = new List<VillagePaths.House>();
			byte[] bytes = ((zdo != null) ? zdo.GetByteArray(RebuiltKey) : null);
			if (bytes == null)
			{
				return(rebuilt);
			}
			ZPackage pkg = new ZPackage(bytes);
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				VillagePaths.House house = new VillagePaths.House();
				house.Center = pkg.ReadVector3();
				house.Half = new Vector2(pkg.ReadSingle(), pkg.ReadSingle());
				house.HalfSize = Mathf.Max(house.Half.x, house.Half.y);
				house.Yaw = pkg.ReadSingle();
				rebuilt.Add(house);
			}
			return(rebuilt);
		}

		/// <summary>
		/// Gives each abandoned house of a village that was rebuilt from a blueprint its size and turn as rebuilt, in
		/// place of the size the game's abandoned houses are found at
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="houses">The village's houses, changed in place</param>
		public static void Resize(ZDO zdo, List<VillagePaths.House> houses)
		{
			List<VillagePaths.House> rebuilt = Read(zdo);
			if (rebuilt.Count == 0)
			{
				return;
			}
			for (int i = 0; i < houses.Count; i++)
			{
				VillagePaths.House found = houses[i];
				int match = rebuilt.FindIndex((VillagePaths.House house) => Utils.DistanceXZ(house.Center, found.Center) <= LocationMatch);
				if (match >= 0)
				{
					houses[i] = rebuilt[match];
				}
			}
		}
	}
}
