using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Plains feasts of a city on the feast diet (see CITYFOOD.md) - made by the Baker, kept in the Bakery's chest and
	/// set out in the barracks and taverns where the city's designs have one, each with Servings servings for those on
	/// the PC vikings' diet to eat a day's of. The Mountains feast in the Jarl's house is decoration, which no one eats
	/// and nothing counts
	/// </summary>
	internal static class CityFeasts
	{
		/// <summary>
		/// The feast as it's carried and kept in a chest, and the Serving Tray one is set out with
		/// </summary>
		internal const string Item = "FeastPlains_Material";
		internal const string TrayPrefab = "Feaster";

		/// <summary>
		/// How many servings a feast has
		/// </summary>
		internal const int Servings = 10;

		/// <summary>
		/// The chest the feasts, the pies for them and their spice are kept in (see CityChests.Roles), how many feasts and
		/// pies it keeps, and the chest the spare Serving Tray is kept in
		/// </summary>
		internal const string Chest = "Bakery:2";
		internal const int Kept = 29;
		internal const int PiesKept = 20;
		internal const string TrayChest = "Bakery:5";

		/// <summary>
		/// How near a spot a feast stands to be the one set out there, in meters
		/// </summary>
		internal const float SpotReach = 0.5f;

		/// <summary>
		/// On a feast of a city's, that it's the city's own rather than one a player put down
		/// </summary>
		public static readonly int FeastKey = "kriona.VikingVillages.cityFeast".GetStableHashCode();

		/// <summary>
		/// The Plains feast's prefab hash once it's set out
		/// </summary>
		private static readonly int feastHash = CityFood.PlainsFeast.GetStableHashCode();

		/// <summary>
		/// A place in a city's barracks or taverns a feast is set out at - where it stands, how it's turned and which of
		/// the city's buildings it's in
		/// </summary>
		internal struct Spot
		{
			public Vector3 Position;
			public Quaternion Rotation;
			public int Building;
		}

		/// <summary>
		/// A feast set out, for picking the one a viking eats from (see Pick) - the servings left once those on their way
		/// to it have eaten, the building it's in, whether the viking lives there and how far off it is, in meters
		/// </summary>
		internal struct Stand
		{
			public int Left;
			public int Building;
			public bool Home;
			public float Distance;
		}

		/// <summary>
		/// Picks the feast a viking eats from - in the building they live in while it has any left, and otherwise in the
		/// building of the nearest with any. Of a building's feasts it's the one with the fewest servings left, so at most
		/// one in each is partly eaten, and of those alike the nearest
		/// </summary>
		/// <param name="stands">The feasts set out</param>
		/// <returns>The feast's index in the list, or -1 when none has a serving left</returns>
		internal static int Pick(List<Stand> stands)
		{
			int first = -1;
			for (int i = 0; i < stands.Count; i++)
			{
				if (stands[i].Left <= 0)
				{
					continue;
				}
				if (first < 0 || (stands[i].Home && !stands[first].Home) || (stands[i].Home == stands[first].Home && stands[i].Distance < stands[first].Distance))
				{
					first = i;
				}
			}
			int best = first;
			for (int i = 0; first >= 0 && i < stands.Count; i++)
			{
				if (stands[i].Left <= 0 || stands[i].Building != stands[first].Building)
				{
					continue;
				}
				if (stands[i].Left < stands[best].Left || (stands[i].Left == stands[best].Left && stands[i].Distance < stands[best].Distance))
				{
					best = i;
				}
			}
			return(best);
		}

		/// <summary>
		/// Works out the servings a city has - those of its feasts set out and those in its chests and its vikings' hands
		/// </summary>
		/// <param name="setOut">The servings left on the feasts set out</param>
		/// <param name="feasts">How many whole feasts it has</param>
		/// <returns>The servings</returns>
		internal static int ServingsIn(int setOut, int feasts)
		{
			return(Mathf.Max(0, setOut) + Mathf.Max(0, feasts) * Servings);
		}

		/// <summary>
		/// Lists the places in a city's plan its feasts are set out at, from its anchor across the ground and from its
		/// level in height
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <returns>The places</returns>
		internal static List<Spot> SpotsIn(CityPlan plan)
		{
			List<Spot> spots = new List<Spot>();
			foreach (CityPlan.Item item in plan.Items)
			{
				if (item.Kind == CityPlan.ItemKind.Piece && item.Part != null && item.Part.Prefab == CityFood.PlainsFeast)
				{
					spots.Add(new Spot { Position = item.Position, Rotation = item.Rotation, Building = item.Building });
				}
			}
			return(spots);
		}

		/// <summary>
		/// The places SpotsIn last found, and the plan it found them in, since a city's plan has thousands of items
		/// </summary>
		private static CityPlan spotsPlan;
		private static List<Spot> planSpots;

		/// <summary>
		/// Lists where in the world a city's feasts are set out
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The places, none when its plan can't be made</returns>
		internal static List<Spot> Spots(Village village)
		{
			CityPlan plan = ((village != null && village.IsCity()) ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null)
			{
				return(new List<Spot>());
			}
			if (!ReferenceEquals(plan, spotsPlan))
			{
				planSpots = SpotsIn(plan);
				spotsPlan = plan;
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector3 origin = new Vector3(anchor.x, village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y), anchor.z);
			return(planSpots.ConvertAll((Spot spot) => new Spot { Position = origin + spot.Position, Rotation = spot.Rotation, Building = spot.Building }));
		}

		/// <summary>
		/// Marks a feast as a city's own and has the game count it as a piece, so it wears and can be repaired like one -
		/// nothing changes for a piece that's no feast
		/// </summary>
		/// <param name="instance">The piece just built, owned by this client</param>
		internal static void Mark(GameObject instance)
		{
			ZNetView view = instance.GetComponent<ZNetView>();
			if (instance.GetComponent<Feast>() == null || view == null || !view.IsValid())
			{
				return;
			}
			view.GetZDO().Set(FeastKey, true);
			ItemDrop drop = instance.GetComponent<ItemDrop>();
			if (drop != null)
			{
				drop.MakePiece();
			}
		}

		/// <summary>
		/// Checks whether a feast is a city's own (see Mark), its Jarl's Mountains feast among them
		/// </summary>
		/// <param name="view">The feast's networked object, or null</param>
		/// <returns>True when it is</returns>
		internal static bool IsCitys(ZNetView view)
		{
			return(view != null && view.IsValid() && view.GetZDO().GetBool(FeastKey));
		}

		/// <summary>
		/// Lists the loaded feasts a city has set out for its vikings to eat, the empty ones among them
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The feasts</returns>
		internal static List<Feast> SetOut(Village village)
		{
			List<Feast> feasts = new List<Feast>();
			foreach (Feast feast in LoadedObjects.Feasts.Loaded())
			{
				if (IsCitys(feast.m_nview) && feast.m_nview.GetZDO().GetPrefab() == feastHash && village.OwnsPiece(feast.transform.position))
				{
					feasts.Add(feast);
				}
			}
			return(feasts);
		}

		/// <summary>
		/// Counts the servings left on the feasts a city has set out
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>How many</returns>
		internal static int ServingsSetOut(Village village)
		{
			int servings = 0;
			foreach (Feast feast in SetOut(village))
			{
				servings += Mathf.Max(0, feast.GetStack());
			}
			return(servings);
		}
	}
}
