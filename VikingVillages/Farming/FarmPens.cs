using System.Collections.Generic;
using System.Linq;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A village's pens for its livestock - one for each animal it keeps (see Livestock.Wanted), fenced with roundpole
	/// fence, or with stone for lox and Asksvin, around a gate facing the farm's middle (see FarmFields.BuildFence), with
	/// two spawners inside, or four for the small hens, that bring the animals back the way the game's pens bring back
	/// their boars. They take the place of the game's own pens, planned as the farm is generated, out by its edge, and
	/// built along with its paths
	/// </summary>
	internal static class FarmPens
	{
		/// <summary>
		/// On a farm's generator, its village's pens (see Write)
		/// </summary>
		public static readonly int PensKey = "kriona.VikingVillages.villagePens".GetStableHashCode();

		/// <summary>
		/// Half the size inside the fence of a pen and of a big one, for lox, Asksvin and moose, in meters
		/// </summary>
		internal static readonly Vector2 SmallHalf = new Vector2(4f, 4f);
		internal static readonly Vector2 BigHalf = new Vector2(6f, 6f);

		/// <summary>
		/// The most the ground can rise and fall under a pen in the Mountains before it's leveled, in meters, as much as
		/// under the houses there (see BlueprintPlan.MountainsUnevenness)
		/// </summary>
		internal const float MountainsUnevenness = 4f;

		/// <summary>
		/// Gets the most the ground can rise and fall under a pen in a biome before it's leveled
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>MountainsUnevenness in the Mountains, and FarmPlots.MaxUnevenness elsewhere, in meters</returns>
		internal static float Unevenness(int biome)
		{
			return((biome == ResourceBook.Mountain) ? MountainsUnevenness : FarmPlots.MaxUnevenness);
		}

		/// <summary>
		/// The roundpole fence a pen is built with, and how far its middle is off the middle of its length, in meters
		/// </summary>
		internal const string WoodFencePrefab = "wood_fence";
		internal const float WoodFenceShift = 0.1f;

		/// <summary>
		/// How far past its fence water has to be for a pen kept by the water, and how far apart the spots looked at for
		/// it are, in meters
		/// </summary>
		private const float WaterReach = 9f;
		private const float WaterStep = 3f;

		/// <summary>
		/// A pen - where its middle stands, which way it's turned in degrees about the vertical, the prefab name of the
		/// animal it keeps, and whether its back is against the village's stake wall, which stands in for its fence there
		/// (see VillageStakeWall)
		/// </summary>
		internal sealed class Pen
		{
			public Vector3 Center;
			public float Yaw;
			public string Animal;
			public bool AgainstWall;
		}

		/// <summary>
		/// Gets half the size inside the fence of a pen for an animal
		/// </summary>
		/// <param name="animal">The animal's prefab name</param>
		/// <returns>Half its size across and along it, in meters</returns>
		internal static Vector2 Half(string animal)
		{
			Livestock.Animal kind = Livestock.Find(animal);
			return((kind != null && kind.Big) ? BigHalf : SmallHalf);
		}

		/// <summary>
		/// How far apart the two rows of spawners stand across a pen that has four, in meters
		/// </summary>
		private const float SpawnerRowGap = 1.5f;

		/// <summary>
		/// Gets where a pen's spawners stand in its frame, toward the side away from its gate - two, or four in two rows
		/// for an animal kept four to a pen, like the small hens
		/// </summary>
		/// <param name="animal">The animal's prefab name</param>
		/// <returns>The spots</returns>
		internal static List<Vector2> SpawnerSpots(string animal)
		{
			Vector2 half = Half(animal);
			float across = -half.x / 2f;
			float along = half.y / 2f - 0.5f;
			List<Vector2> spots = new List<Vector2> { new Vector2(across, -along), new Vector2(across, along) };
			Livestock.Animal kind = Livestock.Find(animal);
			if (kind != null && kind.Count >= 4)
			{
				spots.Add(new Vector2(across + SpawnerRowGap, -along));
				spots.Add(new Vector2(across + SpawnerRowGap, along));
			}
			return(spots);
		}

		/// <summary>
		/// Gets where a point in a pen's frame stands in the world, at the height of its middle
		/// </summary>
		/// <param name="pen">The pen</param>
		/// <param name="local">The point, across and along it</param>
		/// <returns>The point in the world</returns>
		internal static Vector3 ToWorld(Pen pen, Vector2 local)
		{
			return(pen.Center + FarmPlots.Turn(new Vector3(local.x, 0f, local.y), pen.Yaw));
		}

		/// <summary>
		/// How far past a pen's diagonal the rays that tell whether a spot in it is fenced in reach, and how far above or
		/// below its middle a spot can be and still be in it, in meters
		/// </summary>
		private const float EnclosureSlack = 1f;
		private const float EnclosureRise = 2f;

		/// <summary>
		/// Works out how far the level rays that tell whether a spot is fenced in have to reach for a pen's fence to stand
		/// in the way of every one of them, from a spot inside it - its diagonal, the farthest its fence can be from
		/// anywhere in it - so a big pen is fenced in all the way across (see Village.FencedIn)
		/// </summary>
		/// <param name="pen">The pen</param>
		/// <param name="ground">The spot, on the ground</param>
		/// <returns>The reach in meters, or 0 when the spot isn't inside the pen's fence</returns>
		internal static float EnclosureReach(Pen pen, Vector3 ground)
		{
			return(Contains(pen, ground, 0f) ? 2f * Half(pen.Animal).magnitude + EnclosureSlack : 0f);
		}

		/// <summary>
		/// Checks whether a point is in a pen - inside its fence, or no more than some slack past it, and within
		/// EnclosureRise above or below its middle
		/// </summary>
		/// <param name="pen">The pen</param>
		/// <param name="point">The point</param>
		/// <param name="slack">How far past the fence still counts, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool Contains(Pen pen, Vector3 point, float slack)
		{
			if (Mathf.Abs(point.y - pen.Center.y) > EnclosureRise)
			{
				return(false);
			}
			Vector2 half = Half(pen.Animal);
			Vector3 local = FarmPlots.Turn(point - pen.Center, -pen.Yaw);
			return(Mathf.Abs(local.x) <= half.x + slack && Mathf.Abs(local.z) <= half.y + slack);
		}

		/// <summary>
		/// How much room an animal wandering its pen leaves between its body and the fence, and the least it wanders from
		/// the pen's middle however big it is, in meters
		/// </summary>
		internal const float RoamMargin = 0.5f;
		internal const float RoamLeast = 1.5f;

		/// <summary>
		/// Works out how far from its pen's middle an animal can wander with its whole body inside the fence, whichever
		/// way it goes
		/// </summary>
		/// <param name="half">Half the pen's size inside its fence, across and along it, in meters</param>
		/// <param name="radius">How far the animal's body reaches from its middle, in meters</param>
		/// <returns>How far in meters, RoamLeast at least</returns>
		internal static float RoamRange(Vector2 half, float radius)
		{
			return(Mathf.Max(RoamLeast, Mathf.Min(half.x, half.y) - radius - RoamMargin));
		}

		/// <summary>
		/// How far to either side of the line a pen's fence runs along a piece of it can stand, and how far above the
		/// pen's middle, in meters - its gate and the 2x1 stone walls stacked two high included
		/// </summary>
		private const float FenceBand = 0.75f;
		private const float FenceRise = 2.5f;

		/// <summary>
		/// Checks whether a point is where a piece of a pen's fence, wall or gate stands - on the line around the pen's
		/// inside, within FenceBand of it, and no more than FenceBand below the pen's middle nor FenceRise above it
		/// </summary>
		/// <param name="pen">The pen</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool OnFence(Pen pen, Vector3 point)
		{
			float rise = point.y - pen.Center.y;
			if (rise < -FenceBand || rise > FenceRise)
			{
				return(false);
			}
			Vector2 half = Half(pen.Animal);
			Vector3 local = FarmPlots.Turn(point - pen.Center, -pen.Yaw);
			float across = Mathf.Abs(local.x);
			float along = Mathf.Abs(local.z);
			bool side = (Mathf.Abs(across - half.x) <= FenceBand && along <= half.y + FenceBand);
			bool end = (Mathf.Abs(along - half.y) <= FenceBand && across <= half.x + FenceBand);
			return(side || end);
		}

		/// <summary>
		/// Writes a village's pens for its generator's ZDO
		/// </summary>
		/// <param name="pens">The pens</param>
		/// <returns>The bytes</returns>
		internal static byte[] Write(List<Pen> pens)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(pens.Count);
			foreach (Pen pen in pens)
			{
				pkg.Write(pen.Center);
				pkg.Write(pen.Yaw);
				pkg.Write(pen.Animal);
				pkg.Write(pen.AgainstWall);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads a village's pens written by Write
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The pens, none for null or bytes that can't be read</returns>
		internal static List<Pen> Read(byte[] bytes)
		{
			List<Pen> pens = new List<Pen>();
			if (bytes == null || bytes.Length == 0)
			{
				return(pens);
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				int count = pkg.ReadInt();
				for (int i = 0; i < count; i++)
				{
					pens.Add(new Pen { Center = pkg.ReadVector3(), Yaw = pkg.ReadSingle(), Animal = pkg.ReadString(), AgainstWall = pkg.ReadBool() });
				}
			}
			catch (System.Exception e)
			{
				Plugin.Log.LogWarning("Couldn't read a village's pens: " + e.Message);
			}
			return(pens);
		}

		/// <summary>
		/// Gets the pens noted on a farm's generator
		/// </summary>
		/// <param name="generator">The generator's ZDO, or null</param>
		/// <returns>The pens, none for a village without them</returns>
		public static List<Pen> Of(ZDO generator)
		{
			return(Read((generator != null) ? generator.GetByteArray(PensKey) : null));
		}

		/// <summary>
		/// Works out how much more ground a farm takes in for the pens of its animals - the ground each keeps, with some to
		/// spare for placing them
		/// </summary>
		/// <param name="animals">The animals it keeps</param>
		/// <returns>The ground, in square meters</returns>
		internal static float ExtraArea(List<Livestock.Animal> animals)
		{
			float area = 0f;
			foreach (Livestock.Animal animal in animals)
			{
				Vector2 half = FarmPlots.ReservedHalf(animal.Big ? BigHalf : SmallHalf);
				area += 4f * half.x * half.y;
			}
			return(area * FarmPlots.AreaSlack);
		}

		/// <summary>
		/// Places the big or the small pens of a village's farm being generated - one for each animal of that size it
		/// keeps, with its back against the village's stake wall when it has one and there's room there (see
		/// PlaceAgainstWall), or else as near the farm's edge as there's room, on open ground clear of everything else, even
		/// enough to level and dry, one kept by the water only where there's water just past its fence. The big pens go
		/// before the farm's fields, since they need the most open ground in one piece, and the small ones after (see
		/// VillageLayout.PlanGrounds)
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="reach">How far from its middle its rooms can stand, in meters</param>
		/// <param name="plazaRadius">How far from its middle the plaza reaches, in meters</param>
		/// <param name="wallRadius">How far from its middle its stake wall stands, in meters, or 0 when it has none</param>
		/// <param name="big">True for the big pens, false for the small ones</param>
		/// <param name="pens">The pens placed, added to</param>
		public static void PlaceSized(DungeonGenerator generator, Vector3 middle, float reach, float plazaRadius, float wallRadius, bool big, List<Pen> pens)
		{
			foreach (Livestock.Animal animal in Livestock.Wanted(VillageCooking.BiomeAt(middle)))
			{
				if (animal.Big != big)
				{
					continue;
				}
				SpotTally tally = new SpotTally();
				Pen pen = ((wallRadius > 0f) ? PlaceAgainstWall(generator, middle, wallRadius, plazaRadius, animal, tally) : null) ?? PlaceOne(generator, middle, reach, plazaRadius, animal, tally);
				if (pen != null)
				{
					pens.Add(pen);
				}
				else
				{
					Plugin.Log.LogInfo("Pen room: no room for a pen of " + animal.Prefab + " in the farm at " + Coords.Of(middle) + " " + tally.Describe());
				}
			}
		}

		/// <summary>
		/// Notes the pens placed in a village's farm being generated on its generator (see PlaceSized)
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="pens">Its pens, big and small</param>
		public static void Note(DungeonGenerator generator, Vector3 middle, List<Pen> pens)
		{
			int wanted = Livestock.Wanted(VillageCooking.BiomeAt(middle)).Count;
			ZDO zdo = ((generator.m_nview != null) ? generator.m_nview.GetZDO() : null);
			if (zdo != null && pens.Count > 0)
			{
				zdo.Set(PensKey, Write(pens));
			}
			if (wanted > 0)
			{
				Plugin.Log.LogInfo("Planned " + pens.Count + " pens in the farm at " + Coords.Of(middle) + " for its " + wanted + " animals: " + ((pens.Count > 0) ? string.Join(", ", pens.Select((Pen pen) => pen.Animal + (pen.AgainstWall ? " against the wall" : ""))) : "no room for any"));
			}
		}

		/// <summary>
		/// Places a pen for an animal at the spot nearest the farm's edge that fits (see FarmPlots.SpotsOutward), facing the
		/// farm's middle
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="reach">How far from its middle its rooms can stand, in meters</param>
		/// <param name="plazaRadius">How far from its middle the plaza reaches, in meters</param>
		/// <param name="animal">The animal</param>
		/// <param name="tally">Counts what ruled out the spots</param>
		/// <returns>The pen, or null when no spot had room for it</returns>
		private static Pen PlaceOne(DungeonGenerator generator, Vector3 middle, float reach, float plazaRadius, Livestock.Animal animal, SpotTally tally)
		{
			Vector2 half = FarmPlots.ReservedHalf(animal.Big ? BigHalf : SmallHalf);
			float unevenness = Unevenness(VillageCooking.BiomeAt(middle));
			foreach (Vector3 spot in FarmPlots.SpotsOutward(middle, plazaRadius, reach, reach, FarmPlots.RandomTurn))
			{
				Vector3 point = spot;
				point.y = VillageLayout.GroundHeight(point);
				float yaw = FarmPlots.YawToward(point, middle);
				if (!FarmPlots.Fits(generator, point, yaw, half, middle, reach, plazaRadius, unevenness, tally))
				{
					continue;
				}
				if (animal.ByWater && !WaterBeside(point, yaw, half))
				{
					tally.Add(SpotRefusal.NoWater);
					continue;
				}
				FarmPlots.Reserve(FarmPlots.Footprint(point, yaw, half));
				return(new Pen { Center = point, Yaw = yaw, Animal = animal.Prefab });
			}
			return(null);
		}

		/// <summary>
		/// Places a pen for an animal with its back against the village's stake wall, facing the farm's middle, at the
		/// first spot around the wall with room for it - the ground it keeps reaching no farther back than its fence,
		/// since nothing can stand past the wall
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="wallRadius">How far from its middle the stake wall stands, in meters</param>
		/// <param name="plazaRadius">How far from its middle the plaza reaches, in meters</param>
		/// <param name="animal">The animal</param>
		/// <param name="tally">Counts what ruled out the spots</param>
		/// <returns>The pen, or null when no spot along the wall had room for it</returns>
		private static Pen PlaceAgainstWall(DungeonGenerator generator, Vector3 middle, float wallRadius, float plazaRadius, Livestock.Animal animal, SpotTally tally)
		{
			Vector2 half = (animal.Big ? BigHalf : SmallHalf);
			Vector2 reserved = FarmPlots.ReservedHalf(half);
			float margin = reserved.x - half.x;
			// The ground kept is flush with the back of the pen, so its middle is half the margin in from the pen's
			Vector2 kept = new Vector2(half.x + margin / 2f, reserved.y);
			float unevenness = Unevenness(VillageCooking.BiomeAt(middle));
			float distance = VillageStakeWall.PenDistance(wallRadius, half);
			int count = FarmPlots.RingSpots(distance);
			float first = FarmPlots.RandomTurn();
			for (int i = 0; i < count; i++)
			{
				float angle = (first + i * 360f / count) * Mathf.Deg2Rad;
				Vector3 point = middle + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * distance;
				point.y = VillageLayout.GroundHeight(point);
				float yaw = FarmPlots.YawToward(point, middle);
				Vector3 keptCenter = point + FarmPlots.Turn(new Vector3(margin / 2f, 0f, 0f), yaw);
				// The corners of the ground kept beside the pen's back reach a little past the wall's line
				if (!FarmPlots.Fits(generator, keptCenter, yaw, kept, middle, wallRadius + margin, plazaRadius, unevenness, tally))
				{
					continue;
				}
				if (animal.ByWater && !WaterBeside(point, yaw, reserved))
				{
					tally.Add(SpotRefusal.NoWater);
					continue;
				}
				FarmPlots.Reserve(FarmPlots.Footprint(keptCenter, yaw, kept));
				return(new Pen { Center = point, Yaw = yaw, Animal = animal.Prefab, AgainstWall = true });
			}
			return(null);
		}

		/// <summary>
		/// Checks whether there's water within WaterReach past the ground a pen keeps, on any side, for a pen kept by the
		/// water
		/// </summary>
		/// <param name="center">The pen's middle</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">Half the ground it keeps, across and along it, in meters</param>
		/// <returns>True when there is</returns>
		private static bool WaterBeside(Vector3 center, float yaw, Vector2 half)
		{
			float water = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : 0f);
			for (float beyond = WaterStep; beyond <= WaterReach; beyond += WaterStep)
			{
				for (int side = 0; side < 8; side++)
				{
					float angle = side * Mathf.PI / 4f;
					Vector3 local = new Vector3(Mathf.Cos(angle) * (half.x + beyond), 0f, Mathf.Sin(angle) * (half.y + beyond));
					if (VillageLayout.GroundHeight(center + FarmPlots.Turn(local, yaw)) < water)
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Keeps a village's paths, and what's put up along them, off its pens
		/// </summary>
		/// <param name="grid">The village's ground</param>
		/// <param name="pens">Its pens</param>
		public static void Keep(VillagePaths.Grid grid, List<Pen> pens)
		{
			List<VillagePaths.Blocker> blockers = new List<VillagePaths.Blocker>();
			foreach (Pen pen in pens)
			{
				Vector2 half = Half(pen.Animal);
				blockers.Add(new VillagePaths.Blocker { Center = pen.Center, Radius = half.magnitude + FarmPlots.FenceReach + 0.7f, Kind = VillagePaths.Kind.Avoid });
			}
			grid.Mark(blockers);
		}

		/// <summary>
		/// Builds a village's pens once its ground is reshaped - each leveled, with the ground in front of its gate sloped
		/// to it, fenced but for a back against the stake wall, its gate put up, and its two spawners set to the animal it
		/// keeps
		/// </summary>
		/// <param name="pens">The village's pens</param>
		/// <param name="generator">The farm's generator, owned by this client</param>
		/// <param name="farm">Where the generator stands</param>
		public static void Build(List<Pen> pens, ZDO generator, Vector3 farm)
		{
			if (pens.Count == 0 || ZNetScene.instance == null)
			{
				return;
			}
			GameObject spawner = ZNetScene.instance.GetPrefab(Livestock.SpawnerPrefab);
			int biome = VillageCooking.BiomeAt(farm);
			foreach (Pen pen in pens)
			{
				Vector2 half = Half(pen.Animal);
				pen.Center.y = FarmFields.LevelHeight(pen.Center, pen.Yaw, half);
				FarmFields.Level(pen.Center, pen.Yaw, half, false);
				FarmFields.LevelGateWay(pen.Center, pen.Yaw, half);
				Livestock.Animal animal = Livestock.Find(pen.Animal);
				if (animal != null && animal.Walled)
				{
					FarmFields.BuildWall(pen.Center, pen.Yaw, half, biome, pen.AgainstWall);
				}
				else
				{
					FarmFields.BuildFence(pen.Center, pen.Yaw, half, (animal != null && animal.Stone) ? FarmFields.FencePrefab : WoodFencePrefab, (animal != null && animal.Stone) ? 0f : WoodFenceShift, biome, pen.AgainstWall);
				}
				if (spawner == null)
				{
					continue;
				}
				foreach (Vector2 spot in SpawnerSpots(pen.Animal))
				{
					Vector3 at = ToWorld(pen, spot);
					at.y = pen.Center.y;
					GameObject made = Object.Instantiate(spawner, at, Quaternion.Euler(0f, pen.Yaw, 0f));
					ZNetView view = made.GetComponent<ZNetView>();
					if (view != null && view.GetZDO() != null)
					{
						view.GetZDO().Set(Livestock.KindKey, pen.Animal);
					}
					CreatureSpawner creatureSpawner = made.GetComponent<CreatureSpawner>();
					if (creatureSpawner != null)
					{
						Livestock.ApplyKind(creatureSpawner);
					}
				}
			}
			generator.Set(PensKey, Write(pens));
			Plugin.Log.LogInfo("Built " + pens.Count + " pens in the village at " + Coords.Of(farm) + ": " + string.Join(", ", pens.Select((Pen pen) => pen.Animal)));
		}
	}
}
