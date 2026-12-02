using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The barrels outside a village's houses, from the Black Forest on - a cluster of 2 or 3 against a wall of most
	/// houses of its core, which are village chests like any other, starting out with its wood, stone and resin (see
	/// VillageFurnishing.StockChests). A destroyed barrel is built back only with a barrel hoop, which Haldor sells, so a
	/// village with none buys them from him, going for the coins first when it's short (see VillageQuests.HoopsChoice)
	/// </summary>
	/// <remarks>
	/// The barrels are put up once, as the village is furnished, after its cart is parked, so a cluster never stands by
	/// the wall the cart is beside, or by a wall with a door. Each is one of the village's own pieces, which its vikings
	/// build back
	/// </remarks>
	internal static class VillageBarrels
	{
		/// <summary>
		/// The barrel
		/// </summary>
		public const string BarrelPrefab = "piece_chest_barrel";
		private static readonly int BarrelHash = BarrelPrefab.GetStableHashCode();

		/// <summary>
		/// On a farm's generator, that its village has been given its barrels, which happens once
		/// </summary>
		public static readonly int PlacedKey = "kriona.VikingVillages.villageBarrelsPlaced".GetStableHashCode();

		/// <summary>
		/// The chance a house of a village's core gets a cluster of barrels, and the fewest and most barrels in one
		/// </summary>
		private const float HouseChance = 0.75f;
		private const int ClusterMin = 2;
		private const int ClusterMax = 3;

		/// <summary>
		/// How far a cluster's back row keeps from the house's wall past the barrels' own half width, which keeps their
		/// corners outside the house (see VillageFurnishing.OpenGround), the gap between barrels, how far from every door
		/// and doorstep a barrel keeps past its own half width, and how far the ground under one can rise, in meters
		/// </summary>
		private const float WallGap = 0.6f;
		private const float BarrelGap = 0.05f;
		private const float DoorClearance = 1.5f;
		private const float Flatness = 0.5f;

		/// <summary>
		/// How far along a wall from its middle a cluster is moved each time it doesn't fit, and how far past a house's
		/// walls a cart still stands beside it, in meters
		/// </summary>
		private const float ShiftStep = 1f;
		private const float CartReach = 4f;

		/// <summary>
		/// Checks whether a village of a biome has barrels - from the Black Forest on, where Haldor sells the hoops they're
		/// built back with
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True when it does</returns>
		internal static bool GetsBarrels(int biome)
		{
			return(biome >= ResourceBook.BlackForest);
		}

		/// <summary>
		/// Checks whether a prefab is the barrel
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>True when it is</returns>
		public static bool IsBarrel(int prefab)
		{
			return(prefab == BarrelHash);
		}

		/// <summary>
		/// Gets what a village's piece takes to build back besides its wood - a barrel hoop for a barrel, and nothing for
		/// any other piece
		/// </summary>
		/// <param name="prefab">The piece's prefab hash</param>
		/// <returns>Each item's prefab name and how many, empty for nothing</returns>
		public static List<KeyValuePair<string, int>> RebuildNeeds(int prefab)
		{
			List<KeyValuePair<string, int>> needs = new List<KeyValuePair<string, int>>();
			if (IsBarrel(prefab))
			{
				needs.Add(new KeyValuePair<string, int>(ResourceBook.BarrelHoops, 1));
			}
			return(needs);
		}

		/// <summary>
		/// Checks whether an item is one that some piece takes to build back besides its wood (see RebuildNeeds) - a
		/// barrel hoop
		/// </summary>
		/// <param name="prefabName">The item's prefab name, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsRebuildNeed(string prefabName)
		{
			return(prefabName == ResourceBook.BarrelHoops);
		}

		/// <summary>
		/// Counts the barrel hoops a village wants - one for each of its barrels that no longer stands, in ruins or not,
		/// less the hoops it has in its chests and its vikings carry
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="holdings">What the village has</param>
		/// <returns>How many, 0 when it wants none</returns>
		public static int HoopsWanted(Village village, VillageHoldings holdings)
		{
			int missing = VillageRecords.Missing(village).FindAll((PieceRecord record) => IsBarrel(record.Prefab)).Count;
			missing += VillageRecords.MissingInRuins(village).FindAll((PieceRecord record) => IsBarrel(record.Prefab)).Count;
			return(Mathf.Max(0, missing - holdings.Count(ResourceBook.BarrelHoops)));
		}

		/// <summary>
		/// Works out how many purchases at Haldor's bring some hoops, each bringing a stack of them
		/// </summary>
		/// <param name="hoops">How many hoops are wanted</param>
		/// <param name="stack">How many each purchase brings</param>
		/// <returns>How many purchases, 0 for no hoops</returns>
		internal static int PurchasesFor(int hoops, int stack)
		{
			int each = Mathf.Max(1, stack);
			return((hoops <= 0) ? 0 : (hoops + each - 1) / each);
		}

		/// <summary>
		/// Works out where each barrel of a cluster stands, seen from the cluster's middle against the wall - along the
		/// wall (x) and out from it (y), from the back row's middle. Two stand side by side against the wall, three with
		/// the third in front between them, and more in a row
		/// </summary>
		/// <param name="count">How many barrels</param>
		/// <param name="across">How far apart two barrels' middles are, in meters</param>
		/// <returns>Each barrel's place</returns>
		internal static List<Vector2> ClusterOffsets(int count, float across)
		{
			List<Vector2> offsets = new List<Vector2>();
			if (count == 3)
			{
				offsets.Add(new Vector2(-across / 2f, 0f));
				offsets.Add(new Vector2(across / 2f, 0f));
				offsets.Add(new Vector2(0f, across * 0.866f));
				return(offsets);
			}
			for (int i = 0; i < count; i++)
			{
				offsets.Add(new Vector2((i - (count - 1) / 2f) * across, 0f));
			}
			return(offsets);
		}

		/// <summary>
		/// Gets which way a side of a house faces, seen from its middle as it's turned (see Village.HouseLocal) - 0 across
		/// it (x), 1 the other way across, 2 along it (y), 3 the other way along
		/// </summary>
		/// <param name="side">The side</param>
		/// <returns>Which way it faces</returns>
		internal static Vector2 SideNormal(int side)
		{
			switch (side)
			{
				case 0:
					return(new Vector2(1f, 0f));
				case 1:
					return(new Vector2(-1f, 0f));
				case 2:
					return(new Vector2(0f, 1f));
				default:
					return(new Vector2(0f, -1f));
			}
		}

		/// <summary>
		/// Works out which side of a house a point is on - the wall it's farthest past or nearest, by its share of the
		/// house's half width each way
		/// </summary>
		/// <param name="local">The point, seen from the house's middle as it's turned (see Village.HouseLocal)</param>
		/// <param name="half">How far the house's walls reach across it and along it</param>
		/// <returns>The side (see SideNormal)</returns>
		internal static int SideOf(Vector2 local, Vector2 half)
		{
			float across = Mathf.Abs(local.x) / Mathf.Max(0.01f, half.x);
			float along = Mathf.Abs(local.y) / Mathf.Max(0.01f, half.y);
			if (across >= along)
			{
				return((local.x >= 0f) ? 0 : 1);
			}
			return((local.y >= 0f) ? 2 : 3);
		}

		/// <summary>
		/// Works out where a point seen from a house's middle as it's turned stands in the world - the other way round from
		/// Village.HouseLocal
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="local">How far the point is across the house (x) and along it (y), in meters</param>
		/// <returns>The point, at the height of the house's middle</returns>
		internal static Vector3 HouseWorld(VillagePaths.House house, Vector2 local)
		{
			float yaw = house.Yaw * Mathf.Deg2Rad;
			float cos = Mathf.Cos(yaw);
			float sin = Mathf.Sin(yaw);
			return(house.Center + new Vector3(local.x * cos + local.y * sin, 0f, -local.x * sin + local.y * cos));
		}

		/// <summary>
		/// Lists the sides of a house a cluster of barrels can stand by - those with none of its doors, leaving out the side
		/// a cart stands beside
		/// </summary>
		/// <param name="half">How far the house's walls reach across it and along it</param>
		/// <param name="doors">Its doors, each seen from its middle as it's turned</param>
		/// <param name="cart">The cart beside it, seen the same way, or null for none</param>
		/// <returns>The sides (see SideNormal)</returns>
		internal static List<int> OpenSides(Vector2 half, List<Vector2> doors, Vector2? cart)
		{
			List<int> sides = new List<int> { 0, 1, 2, 3 };
			foreach (Vector2 door in doors)
			{
				sides.Remove(SideOf(door, half));
			}
			if (cart.HasValue)
			{
				sides.Remove(SideOf(cart.Value, half));
			}
			return(sides);
		}

		/// <summary>
		/// Puts up a village's barrels as it's furnished, once, when its biome has them (see GetsBarrels) - for each house
		/// of its core, at HouseChance, a cluster of ClusterMin to ClusterMax barrels by a side with no door that its cart
		/// isn't beside, on open ground clear of every door (see TryCluster) - and notes them among its pieces
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with everything across it loaded</param>
		public static void PlaceGenerated(Village village)
		{
			if (village.Zdo.GetBool(PlacedKey))
			{
				return;
			}
			village.Zdo.Set(PlacedKey, true);
			if (!GetsBarrels(VillageCooking.VillageBiome(village)) || ZNetScene.instance == null || !VillageFurnishing.Footprint(BarrelPrefab, out Bounds size))
			{
				return;
			}
			Vagon cart = VillageCarts.Of(village).Cart;
			List<Vector2> doorPoints = VillageCarts.DoorPoints(village);
			List<PieceRecord> placed = new List<PieceRecord>();
			int clusters = 0;
			foreach (VillagePaths.House house in village.Houses.FindAll((VillagePaths.House each) => village.IsCore(each)))
			{
				if (Random.value >= HouseChance)
				{
					continue;
				}
				Vector2 half = Village.HouseHalf(house);
				List<Vector2> doors = Village.Doors(house).ConvertAll((Vector3 door) => Village.HouseLocal(house, door));
				Vector2? beside = null;
				if (cart != null && Village.HouseDepth(house, cart.transform.position) >= -CartReach)
				{
					beside = Village.HouseLocal(house, cart.transform.position);
				}
				List<int> sides = OpenSides(half, doors, beside);
				Shuffle(sides);
				int count = Random.Range(ClusterMin, ClusterMax + 1);
				foreach (int side in sides)
				{
					if (TryCluster(village, house, side, count, size, doorPoints, placed))
					{
						clusters++;
						break;
					}
				}
			}
			VillageRecords.Add(village, placed);
			Plugin.Log.LogInfo("Put up " + placed.Count + " barrels in " + clusters + " clusters beside the houses of the village at " + village.Farm.ToString("F0"));
		}

		/// <summary>
		/// Puts up a cluster of barrels by a side of a house, when it fits - its back row WallGap out from the wall, tried
		/// at the wall's middle and then ShiftStep at a time to either side along it, every barrel inside the village,
		/// away from the fire's flames, clear of every door and doorstep, on open ground off the paths (see
		/// VillageFurnishing.OpenGround), turned the way the house is
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="house">The house</param>
		/// <param name="side">The side (see SideNormal)</param>
		/// <param name="count">How many barrels</param>
		/// <param name="size">A barrel's size, around its origin</param>
		/// <param name="doors">Every door and doorstep in the village, seen from above</param>
		/// <param name="placed">The barrels put up, added to</param>
		/// <returns>False when it doesn't fit anywhere along the wall</returns>
		private static bool TryCluster(Village village, VillagePaths.House house, int side, int count, Bounds size, List<Vector2> doors, List<PieceRecord> placed)
		{
			Vector2 half = Village.HouseHalf(house);
			Vector2 normal = SideNormal(side);
			Vector2 tangent = new Vector2(-normal.y, normal.x);
			float wall = ((side < 2) ? half.x : half.y);
			float length = ((side < 2) ? half.y : half.x);
			float radius = Mathf.Max(size.extents.x, size.extents.z);
			float across = radius * 2f + BarrelGap;
			List<Vector2> offsets = ClusterOffsets(count, across);
			float reach = 0f;
			foreach (Vector2 offset in offsets)
			{
				reach = Mathf.Max(reach, Mathf.Abs(offset.x) + radius);
			}
			Quaternion rotation = Quaternion.Euler(0f, house.Yaw + 90f * Random.Range(0, 4), 0f);
			float first = ((Random.value < 0.5f) ? 1f : -1f);
			for (float shift = 0f; shift + reach <= length; shift += ShiftStep)
			{
				foreach (float sign in new[] { first, -first })
				{
					if (FitCluster(village, house, normal * (wall + WallGap + radius) + tangent * (shift * sign), normal, tangent, offsets, rotation, size, radius, doors, out List<Vector3> spots))
					{
						foreach (Vector3 spot in spots)
						{
							VillageWisps.Place(BarrelPrefab, spot, rotation, placed);
						}
						return(true);
					}
					if (shift == 0f)
					{
						break;
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether every barrel of a cluster fits (see TryCluster), working out where each stands
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="house">The house</param>
		/// <param name="middle">The back row's middle, seen from the house's middle as it's turned</param>
		/// <param name="normal">Which way the side faces</param>
		/// <param name="tangent">Which way is along the wall</param>
		/// <param name="offsets">Each barrel's place from the back row's middle (see ClusterOffsets)</param>
		/// <param name="rotation">Which way the barrels are turned</param>
		/// <param name="size">A barrel's size, around its origin</param>
		/// <param name="radius">Half a barrel's width, in meters</param>
		/// <param name="doors">Every door and doorstep in the village, seen from above</param>
		/// <param name="spots">Set to where each barrel's origin stands, on the ground</param>
		/// <returns>True when they all fit</returns>
		private static bool FitCluster(Village village, VillagePaths.House house, Vector2 middle, Vector2 normal, Vector2 tangent, List<Vector2> offsets, Quaternion rotation, Bounds size, float radius, List<Vector2> doors, out List<Vector3> spots)
		{
			spots = new List<Vector3>();
			foreach (Vector2 offset in offsets)
			{
				Vector3 center = HouseWorld(house, middle + tangent * offset.x + normal * offset.y);
				// The barrel's own middle may be off its origin, so its origin is put where its middle comes out there
				Vector3 origin = center - rotation * new Vector3(size.center.x, 0f, size.center.z);
				if (!village.Contains(center) || Village.NearFlames(center) || CartRules.BlocksDoor(new Vector2(center.x, center.z), doors, DoorClearance + radius))
				{
					return(false);
				}
				if (!VillageFurnishing.OpenGround(village, origin, rotation, size, Flatness, false, out float ground))
				{
					return(false);
				}
				spots.Add(new Vector3(origin.x, ground, origin.z));
			}
			return(true);
		}

		/// <summary>
		/// Puts a list in a random order
		/// </summary>
		/// <param name="list">The list</param>
		private static void Shuffle(List<int> list)
		{
			for (int i = list.Count - 1; i > 0; i--)
			{
				int j = Random.Range(0, i + 1);
				int swap = list[i];
				list[i] = list[j];
				list[j] = swap;
			}
		}
	}
}
