using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vineberries a city grows up its walls rather than in its fields - where each vine is planted is noted on the
	/// city's anchor. They take no part in the fields' rotation (see CityFields): the Farmers pick berries whenever
	/// they're ripe, and plant a spot whose vine is gone
	/// </summary>
	internal static class CityVines
	{
		/// <summary>
		/// The vines' crop (see Crops.All), what they give and what they're planted with
		/// </summary>
		internal const string Crop = "Vineberry";
		internal const string Seeds = "VineberrySeeds";

		/// <summary>
		/// How far from where a vine is planted its berries still count as the city's, seen from above, in meters - a
		/// vine spreads to both sides as it climbs
		/// </summary>
		internal const float Spread = 4f;

		/// <summary>
		/// On a city's anchor, where its vines are planted (see Write), noted before its fields are
		/// </summary>
		public static readonly int VinesKey = "kriona.VikingVillages.cityVines".GetStableHashCode();

		/// <summary>
		/// The vines of a city with none, which callers only read
		/// </summary>
		private static readonly List<Vector3> noVines = new List<Vector3>();

		/// <summary>
		/// Where each city's vines are planted, read once, by its anchor's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, List<Vector3>> vines = new Dictionary<ZDOID, List<Vector3>>();

		/// <summary>
		/// Writes where a city's vines are planted for its anchor - how many there are, then each one's place
		/// </summary>
		/// <param name="spots">Where they're planted, each within half a meter of the wall it climbs</param>
		/// <returns>The bytes</returns>
		internal static byte[] Write(List<Vector3> spots)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(spots.Count);
			foreach (Vector3 spot in spots)
			{
				pkg.Write(spot);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads where a city's vines are planted
		/// </summary>
		/// <param name="bytes">What Write wrote, or null</param>
		/// <returns>The places, none when there are no bytes</returns>
		internal static List<Vector3> Read(byte[] bytes)
		{
			List<Vector3> spots = new List<Vector3>();
			if (bytes == null || bytes.Length == 0)
			{
				return(spots);
			}
			ZPackage pkg = new ZPackage(bytes);
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				spots.Add(pkg.ReadVector3());
			}
			return(spots);
		}

		/// <summary>
		/// Gets where a village's vines are planted as a city notes them on its anchor
		/// </summary>
		/// <param name="village">The village, or null</param>
		/// <returns>The places, only read, none for a village that isn't a city or a city with no vines</returns>
		internal static List<Vector3> Of(Village village)
		{
			if (village == null || !village.IsCity())
			{
				return(noVines);
			}
			if (vines.TryGetValue(village.Zdo.m_uid, out List<Vector3> known))
			{
				return(known);
			}
			byte[] bytes = village.Zdo.GetByteArray(VinesKey);
			if (bytes == null)
			{
				return(noVines);
			}
			known = Read(bytes);
			vines[village.Zdo.m_uid] = known;
			return(known);
		}

		/// <summary>
		/// Shares a city's vines out over the quarters of its fields, so a look at the fields takes them in too (see
		/// CityFields.StepScan) - which quarter one is in only says when it's looked at
		/// </summary>
		/// <param name="byQuarter">The fields' spots, by quarter, added to</param>
		/// <param name="spots">Where the vines are planted</param>
		internal static void AddTo(List<FarmPlots.Spot>[] byQuarter, List<Vector3> spots)
		{
			for (int i = 0; i < spots.Count; i++)
			{
				byQuarter[i % byQuarter.Length].Add(new FarmPlots.Spot { Position = spots[i], Crop = Crop });
			}
		}

		/// <summary>
		/// Checks whether something ripe is berries on one of a city's vines
		/// </summary>
		/// <param name="spots">Where the vines are planted</param>
		/// <param name="gives">The prefab name of what it gives</param>
		/// <param name="point">Where it is</param>
		/// <returns>True when it is</returns>
		internal static bool Bears(List<Vector3> spots, string gives, Vector3 point)
		{
			return(gives == CityFood.Vineberry && spots.Exists((Vector3 spot) => Utils.DistanceXZ(spot, point) <= Spread));
		}

		/// <summary>
		/// Finds the nearest reinforced grausten a vine planted in a city's vine spots climbs, which the game leaves out
		/// since it isn't a building piece (see Plant.GetClosestAttachObject)
		/// </summary>
		/// <param name="plant">The vine's sapling</param>
		/// <param name="from">Where it looks from</param>
		/// <returns>The wall's collider, or null when there's none near enough or the vine isn't a city's</returns>
		internal static Collider WallFor(Plant plant, Vector3 from)
		{
			List<Vector3> spots = Of(Village.Find(from));
			if (!spots.Exists((Vector3 spot) => Utils.DistanceXZ(spot, from) <= 1f))
			{
				return(null);
			}
			Collider nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Collider collider in Physics.OverlapSphere(from, plant.m_attachDistance, LayerMask.GetMask("piece")))
			{
				WearNTear wall = collider.GetComponentInParent<WearNTear>();
				float distance = Vector3.Distance(from, collider.bounds.center);
				if (wall != null && distance < nearestDistance && ReinforcedGrausten.Is(PrefabNames.Of(wall.gameObject)))
				{
					nearest = collider;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Forgets the cities' vines as the world is left
		/// </summary>
		internal static void Forget()
		{
			vines.Clear();
		}
	}
}
