using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The windmill of a village from the Plains on, which grinds its barley into flour - its spot planned as the farm is
	/// generated, on open ground among its fields and pens, and built along with its paths on a stone base of four floor
	/// pieces, raised a little off the leveled ground
	/// </summary>
	internal static class FarmMill
	{
		/// <summary>
		/// On a farm's generator, where its windmill stands and which way it's turned, in degrees about the vertical
		/// </summary>
		public static readonly int SpotKey = "kriona.VikingVillages.villageMillSpot".GetStableHashCode();
		public static readonly int YawKey = "kriona.VikingVillages.villageMillYaw".GetStableHashCode();

		/// <summary>
		/// The stone floor the windmill's base is built of
		/// </summary>
		internal const string BaseFloorPrefab = "stone_floor_2x2";

		/// <summary>
		/// Half the stone base, across and along, how far apart its floor pieces stand, how far the floors' middles stand
		/// above the ground - sunk most of the way into it - and how far the windmill stands above it, on top of them, in
		/// meters
		/// </summary>
		/// <remarks>
		/// The windmill is stone, which loses most of the support a piece under it gives over the height to its middle, so
		/// standing on the floors alone it wears away and falls. Like the game's own, it stands only while its base
		/// reaches the ground, which holds it up fully (see WearNTear.UpdateSupport), so the floors are sunk to leave their
		/// tops just above the ground and the windmill's base sits on them, near enough the ground to reach it
		/// </remarks>
		internal static readonly Vector2 BaseHalf = new Vector2(2f, 2f);
		private const float FloorStep = 2f;
		internal const float FloorLift = -0.4f;
		internal const float MillLift = 0.15f;

		/// <summary>
		/// Half the height of a stone floor, which stands at its middle, how far below the windmill's spot the bottom of
		/// its base is, and how far past its pieces a piece looks for what holds it up, in meters (see
		/// WearNTear.SetupColliders)
		/// </summary>
		internal const float FloorHalfHeight = 0.5f;
		internal const float MillBaseBottom = -0.05f;
		internal const float SupportReach = 0.15f;

		/// <summary>
		/// How many spots are tried for the windmill
		/// </summary>
		private const int Tries = 60;

		/// <summary>
		/// The windmill's prefab hash
		/// </summary>
		private static readonly int MillHash = CropUse.WindmillPrefab.GetStableHashCode();

		/// <summary>
		/// Checks whether a piece is a windmill a village or city built (see VillageRecords.MarkBuilt), which monsters
		/// don't seek out the way the game has them seek out a player's (see VillageMillTargetPatch) - they still hit one
		/// in their way when they can't get at a player
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool IsVillageMill(Piece piece)
		{
			ZNetView view = ((piece != null) ? piece.m_nview : null);
			if (view == null || !view.IsValid())
			{
				return(false);
			}
			ZDO zdo = view.GetZDO();
			return(zdo.GetPrefab() == MillHash && zdo.GetBool(VillageRecords.BuiltKey));
		}

		/// <summary>
		/// Checks whether a village of a biome has a windmill - from the Plains on, where barley grows
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True when it has</returns>
		internal static bool GetsMill(int biome)
		{
			return(biome >= ResourceBook.Plains);
		}

		/// <summary>
		/// Works out how much more ground a farm takes in for its windmill
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The ground, in square meters</returns>
		internal static float ExtraArea(int biome)
		{
			if (!GetsMill(biome))
			{
				return(0f);
			}
			Vector2 half = FarmPlots.ReservedHalf(BaseHalf);
			return(4f * half.x * half.y * FarmPlots.AreaSlack);
		}

		/// <summary>
		/// Plans where a village's windmill stands as its farm is generated, from the Plains on - open ground inside the
		/// fence clear of everything else, even enough to level - noting it on the generator
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="reach">How far from its middle its rooms can stand, in meters</param>
		/// <param name="plazaRadius">How far from its middle the plaza reaches, in meters</param>
		public static void Plan(DungeonGenerator generator, Vector3 middle, float reach, float plazaRadius)
		{
			if (!GetsMill(VillageCooking.BiomeAt(middle)))
			{
				return;
			}
			Vector2 half = FarmPlots.ReservedHalf(BaseHalf);
			for (int i = 0; i < Tries; i++)
			{
				Vector3 point = middle + Quaternion.Euler(0f, Random.Range(0, 360), 0f) * Vector3.forward * Random.Range(plazaRadius, Mathf.Max(plazaRadius, reach));
				point.y = FarmLayout.GroundHeight(point);
				float yaw = FarmPlots.YawToward(point, middle);
				if (!FarmPlots.Fits(generator, point, yaw, half, middle, reach, plazaRadius))
				{
					continue;
				}
				FarmPlots.Reserve(FarmPlots.Footprint(point, yaw, half));
				ZDO zdo = ((generator.m_nview != null) ? generator.m_nview.GetZDO() : null);
				if (zdo != null)
				{
					zdo.Set(SpotKey, point);
					zdo.Set(YawKey, yaw);
				}
				Plugin.Log.LogInfo("Planned the windmill of the farm at " + middle.ToString("F0") + " at " + point.ToString("F0"));
				return;
			}
			Plugin.Log.LogWarning("Found no room for a windmill in the farm at " + middle.ToString("F0"));
		}

		/// <summary>
		/// Keeps a village's paths, and what's put up along them, off its windmill's spot
		/// </summary>
		/// <param name="grid">The village's ground</param>
		/// <param name="generator">The farm's generator</param>
		public static void Keep(VillagePaths.Grid grid, ZDO generator)
		{
			if (!Planned(generator, out Vector3 spot, out float _))
			{
				return;
			}
			grid.Mark(new List<VillagePaths.Blocker> { new VillagePaths.Blocker { Center = spot, Radius = BaseHalf.magnitude + 1f, Kind = VillagePaths.Kind.Avoid } });
		}

		/// <summary>
		/// Gets where a village's windmill was planned
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="spot">Set to where it stands</param>
		/// <param name="yaw">Set to which way it's turned, in degrees</param>
		/// <returns>False when the village has none</returns>
		internal static bool Planned(ZDO generator, out Vector3 spot, out float yaw)
		{
			spot = generator.GetVec3(SpotKey, Vector3.zero);
			yaw = generator.GetFloat(YawKey);
			return(spot != Vector3.zero);
		}

		/// <summary>
		/// Builds a village's windmill once its ground is reshaped - leveling its ground, laying its stone base and
		/// putting the windmill on top
		/// </summary>
		/// <param name="generator">The farm's generator, owned by this client</param>
		/// <param name="farm">Where the generator stands</param>
		public static void Build(ZDO generator, Vector3 farm)
		{
			if (!Planned(generator, out Vector3 spot, out float yaw) || ZNetScene.instance == null)
			{
				return;
			}
			spot.y = FarmFields.LevelHeight(spot, yaw, BaseHalf);
			FarmFields.Level(spot, yaw, BaseHalf, false);
			if (!BuildAt(spot, yaw))
			{
				return;
			}
			generator.Set(SpotKey, spot);
			Plugin.Log.LogInfo("Built a windmill on a stone base at " + spot.ToString("F1") + " in the village at " + farm.ToString("F0"));
		}

		/// <summary>
		/// Builds a windmill on its stone base on leveled ground
		/// </summary>
		/// <param name="spot">Where it stands, at the height of the leveled ground</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <returns>False when the windmill's or its base's prefab is missing</returns>
		internal static bool BuildAt(Vector3 spot, float yaw)
		{
			GameObject mill = ZNetScene.instance.GetPrefab(CropUse.WindmillPrefab);
			GameObject floor = ZNetScene.instance.GetPrefab(BaseFloorPrefab);
			if (mill == null || floor == null)
			{
				Plugin.Log.LogWarning("Couldn't find the " + CropUse.WindmillPrefab + " or " + BaseFloorPrefab + " prefab to build a windmill");
				return(false);
			}
			Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
			for (float x = -BaseHalf.x + FloorStep / 2f; x < BaseHalf.x; x += FloorStep)
			{
				for (float z = -BaseHalf.y + FloorStep / 2f; z < BaseHalf.y; z += FloorStep)
				{
					Vector3 at = spot + FarmPlots.Turn(new Vector3(x, 0f, z), yaw) + Vector3.up * FloorLift;
					VillageRecords.MarkBuilt(Object.Instantiate(floor, at, facing));
				}
			}
			PutUp(mill, spot, yaw);
			return(true);
		}

		/// <summary>
		/// Puts the windmill up on its stone base, once the physics knows of the base
		/// </summary>
		/// <param name="mill">The windmill's prefab</param>
		/// <param name="spot">Where it stands, at the height of the leveled ground</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <returns>The windmill</returns>
		private static GameObject PutUp(GameObject mill, Vector3 spot, float yaw)
		{
			Physics.SyncTransforms();
			GameObject made = Object.Instantiate(mill, spot + Vector3.up * MillLift, Quaternion.Euler(0f, yaw, 0f));
			VillageRecords.MarkBuilt(made);
			return(made);
		}

		/// <summary>
		/// On a farm's generator, that its windmill has been looked for once its village's pieces were noted, and put back
		/// when it had fallen off its base before then
		/// </summary>
		private static readonly int CheckedKey = "kriona.VikingVillages.villageMillChecked".GetStableHashCode();

		/// <summary>
		/// How far from its spot a windmill can stand and still be the village's, in meters
		/// </summary>
		private const float MillMatch = 1.5f;

		/// <summary>
		/// Puts a village's windmill back on its stone base once its pieces are noted, when it's neither standing there nor
		/// among them - noting it so its vikings build it back after. One among them that's gone its vikings build back
		/// themselves
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with everything across it loaded</param>
		public static void EnsureBuilt(Village village)
		{
			ZDO generator = village.Zdo;
			if (generator.GetBool(CheckedKey) || !VillageRecords.IsNoted(village) || !Planned(generator, out Vector3 spot, out float yaw) || ZNetScene.instance == null)
			{
				return;
			}
			generator.Set(CheckedKey, true);
			int hash = CropUse.WindmillPrefab.GetStableHashCode();
			if (VillageRecords.Find(village, (PieceRecord record) => record.Prefab == hash && Utils.DistanceXZ(record.Position, spot) <= MillMatch).Count > 0)
			{
				return;
			}
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Key.GetPrefab() == hash && Utils.DistanceXZ(instance.Key.GetPosition(), spot) <= MillMatch)
				{
					return;
				}
			}
			GameObject mill = ZNetScene.instance.GetPrefab(CropUse.WindmillPrefab);
			if (mill == null)
			{
				return;
			}
			GameObject made = PutUp(mill, spot, yaw);
			VillageRecords.Add(village, new List<PieceRecord> { new PieceRecord { Prefab = hash, Position = made.transform.position, Rotation = made.transform.rotation, Wood = VillageRecords.WoodCost(hash) } });
			Plugin.Log.LogInfo("Put the windmill back on its stone base at " + spot.ToString("F1") + " in the village at " + village.Farm.ToString("F0"));
		}
	}
}
