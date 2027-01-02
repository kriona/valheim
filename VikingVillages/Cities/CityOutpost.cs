using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The farm a city has in the Meadows, through a portal, when nothing it eats grows where it stands (see
	/// DEEP_NORTH_CITIES.md) - how it's laid out, and what the city's anchor notes about it. Its fields are noted among
	/// the city's own (see CityFarms.FieldsKey), so they're worked and planted in the same rotation
	/// </summary>
	/// <remarks>
	/// The farm is laid out around an aisle running east from its portal to the ground kept for its building, with its
	/// fields on both sides of the aisle, each with its gate toward it
	/// </remarks>
	internal static class CityOutpost
	{
		/// <summary>
		/// What's done of a city's farm - none of it, its site picked, its ground cleared and leveled, and all of it built
		/// </summary>
		internal enum Stage
		{
			None,
			Sited,
			Leveled,
			Built
		}

		/// <summary>
		/// On a city's anchor, where the middle of its farm stands, how far its building has got (see Stage), and where
		/// the portal to it stands in the city
		/// </summary>
		public static readonly int SiteKey = "kriona.VikingVillages.cityOutpost".GetStableHashCode();
		public static readonly int StageKey = "kriona.VikingVillages.cityOutpostStage".GetStableHashCode();
		public static readonly int CityPortalKey = "kriona.VikingVillages.cityOutpostPortal".GetStableHashCode();

		/// <summary>
		/// The side noted for the farm's fields, which are at none of the city's own sides
		/// </summary>
		internal const int Side = -1;

		/// <summary>
		/// The farm's fields, half of them on each side of its aisle
		/// </summary>
		internal static readonly CityFarms.FieldSize[] Fields =
		{
			new CityFarms.FieldSize { Crop = "Poteitr", Columns = 7, Rows = 7 },
			new CityFarms.FieldSize { Crop = "Oats", Columns = 7, Rows = 7 },
			new CityFarms.FieldSize { Crop = "Kale", Columns = 6, Rows = 6 },
			new CityFarms.FieldSize { Crop = "Kale", Columns = 6, Rows = 6 }
		};

		/// <summary>
		/// How wide the aisle between the fields is, how much ground is kept between two fields and between them and the
		/// building's ground, how large that ground is each way, how much room the portal has along the aisle, and how
		/// much level ground goes around it all, in meters
		/// </summary>
		internal const float AisleWidth = 4f;
		internal const float Gap = 2f;
		internal const float BuildingSize = 12f;
		internal const float PortalRoom = 5f;
		internal const float Margin = 1f;

		/// <summary>
		/// How far from the farm's middle still counts as at the farm, in meters - far enough for a fight past its edge
		/// </summary>
		internal const float Reach = 60f;

		/// <summary>
		/// The hours of the day those who work the farm last set out for it and leave it for home, ahead of the tavern
		/// </summary>
		internal const float LastTripHour = 15f;
		internal const float HomeHour = 16f;

		/// <summary>
		/// How many of each crop's seeds the farm's chest keeps, and below how many more are brought from the city
		/// </summary>
		internal const int SeedsKept = 50;
		internal const int SeedsLow = 20;

		/// <summary>
		/// Checks whether it's early enough to set out for the farm
		/// </summary>
		/// <param name="hour">The hour of the day</param>
		/// <returns>True when it is</returns>
		internal static bool SetsOut(float hour)
		{
			return(hour < LastTripHour);
		}

		/// <summary>
		/// Checks whether it's time to leave the farm for home
		/// </summary>
		/// <param name="hour">The hour of the day</param>
		/// <returns>True when it is</returns>
		internal static bool DayOver(float hour)
		{
			return(hour >= HomeHour);
		}

		/// <summary>
		/// Works out how many of a crop's seeds to bring from the city - enough to fill the farm's chest up to SeedsKept
		/// once it's below SeedsLow
		/// </summary>
		/// <param name="held">How many the farm's chest holds</param>
		/// <returns>How many</returns>
		internal static int SeedsToBring(int held)
		{
			return((held < SeedsLow) ? SeedsKept - held : 0);
		}

		/// <summary>
		/// Works out how many of a crop's seeds stay in the farm's chest as someone goes home
		/// </summary>
		/// <param name="held">How many the farm's chest holds</param>
		/// <param name="carried">How many they carry</param>
		/// <returns>How many</returns>
		internal static int SeedsToLeave(int held, int carried)
		{
			return(ToLeave(SeedsKept, held, carried));
		}

		/// <summary>
		/// Works out how many of something stay in the farm's chest as someone goes home
		/// </summary>
		/// <param name="kept">How many the chest keeps</param>
		/// <param name="held">How many it holds</param>
		/// <param name="carried">How many they carry</param>
		/// <returns>How many</returns>
		internal static int ToLeave(int kept, int held, int carried)
		{
			return(Mathf.Clamp(kept - held, 0, carried));
		}

		/// <summary>
		/// A field as it's laid out - its middle from the farm's, which way it's turned, in degrees, and half its size
		/// inside its fence, across (where its gate is) and along it
		/// </summary>
		internal class Bed
		{
			public CityFarms.FieldSize Field;
			public float Spacing;
			public Vector2 Center;
			public float Yaw;
			public Vector2 Half;
		}

		/// <summary>
		/// A farm's layout, from its middle, x east and y north - half its size, its fields, where its portal stands,
		/// facing east along the aisle, and the middle of the ground kept for its building
		/// </summary>
		internal class Layout
		{
			public Vector2 Half;
			public List<Bed> Beds = new List<Bed>();
			public Vector2 Portal;
			public Vector2 Building;
		}

		/// <summary>
		/// Which way the farm's portal faces, in degrees clockwise from north
		/// </summary>
		internal const float PortalYaw = 90f;

		/// <summary>
		/// Lays out a farm
		/// </summary>
		/// <param name="spacing">How far apart a crop's plants stand, by its key, in meters</param>
		/// <returns>The layout</returns>
		internal static Layout Lay(System.Func<string, float> spacing)
		{
			Layout layout = new Layout();
			int pairs = (Fields.Length + 1) / 2;
			float[] widths = new float[pairs];
			float deepest = BuildingSize / 2f;
			for (int i = 0; i < Fields.Length; i++)
			{
				float apart = spacing(Fields[i].Crop);
				Vector2 half = CityFarms.FenceHalf(Fields[i], apart);
				layout.Beds.Add(new Bed { Field = Fields[i], Spacing = apart, Half = half });
				widths[i / 2] = Mathf.Max(widths[i / 2], (half.y + FarmPlots.FenceReach) * 2f);
				deepest = Mathf.Max(deepest, AisleWidth / 2f + (half.x + FarmPlots.FenceReach) * 2f);
			}
			float length = PortalRoom + BuildingSize;
			foreach (float width in widths)
			{
				length += width + Gap;
			}
			layout.Half = new Vector2(length / 2f + Margin, deepest + Margin);
			float x = -length / 2f;
			layout.Portal = new Vector2(x + PortalRoom / 2f - 1f, 0f);
			x += PortalRoom;
			for (int pair = 0; pair < pairs; pair++)
			{
				for (int i = pair * 2; i < Mathf.Min(Fields.Length, pair * 2 + 2); i++)
				{
					Bed bed = layout.Beds[i];
					// The first of each pair lies north of the aisle with its gate to the south, the second the other way
					float side = ((i % 2 == 0) ? 1f : -1f);
					bed.Center = new Vector2(x + widths[pair] / 2f, side * (AisleWidth / 2f + FarmPlots.FenceReach + bed.Half.x));
					bed.Yaw = side * 90f;
				}
				x += widths[pair] + Gap;
			}
			layout.Building = new Vector2(x + BuildingSize / 2f, 0f);
			return(layout);
		}

		/// <summary>
		/// Works out where a point of a farm's layout stands in the world
		/// </summary>
		/// <param name="site">The farm's middle, at the height it's leveled to</param>
		/// <param name="local">The point, from the farm's middle</param>
		/// <returns>Where it stands</returns>
		internal static Vector3 At(Vector3 site, Vector2 local)
		{
			return(new Vector3(site.x + local.x, site.y, site.z + local.y));
		}

		/// <summary>
		/// Lists a farm's fields the way they're noted on the city's anchor
		/// </summary>
		/// <param name="layout">The farm's layout</param>
		/// <param name="site">Its middle, at the height it's leveled to</param>
		/// <returns>The fields</returns>
		internal static List<CityFarms.FieldRecord> Records(Layout layout, Vector3 site)
		{
			return(layout.Beds.ConvertAll((Bed bed) => new CityFarms.FieldRecord { Center = At(site, bed.Center), Yaw = bed.Yaw, Crop = bed.Field.Crop, Columns = bed.Field.Columns, Rows = bed.Field.Rows, Spacing = bed.Spacing, Side = Side }));
		}

		/// <summary>
		/// Puts a farm's fields in place of those noted for a farm like it before, keeping the city's own
		/// </summary>
		/// <param name="noted">The fields noted on the city's anchor</param>
		/// <param name="farm">The farm's fields</param>
		/// <returns>The fields to note</returns>
		internal static List<CityFarms.FieldRecord> WithFarm(List<CityFarms.FieldRecord> noted, List<CityFarms.FieldRecord> farm)
		{
			List<CityFarms.FieldRecord> all = noted.FindAll((CityFarms.FieldRecord field) => field.Side != Side);
			all.AddRange(farm);
			return(all);
		}

		/// <summary>
		/// Works out how far along the rotation a quarter planted today starts out, as the quarter of a city built today
		/// that's as old - so a farm built on a later day is in step with the city's own days (see CityFields.ReadyQuarter)
		/// </summary>
		/// <param name="quarter">The quarter</param>
		/// <param name="ready">The quarter ready today</param>
		/// <returns>The quarter it starts out like, the last for the one ready today</returns>
		internal static int StartsLike(int quarter, int ready)
		{
			return(((quarter - ready - 1) % CityFields.Quarters + CityFields.Quarters) % CityFields.Quarters);
		}

		/// <summary>
		/// Checks whether a point is at a farm, by where its middle stands
		/// </summary>
		/// <param name="site">The farm's middle, or the zero vector for none</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool IsAt(Vector3 site, Vector3 point)
		{
			return(site != Vector3.zero && Utils.DistanceXZ(site, point) <= Reach);
		}

		/// <summary>
		/// Gets where a city's farm stands
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO, or null</param>
		/// <returns>Its middle, or the zero vector when it has none</returns>
		internal static Vector3 SiteOf(ZDO anchor)
		{
			return((anchor != null) ? anchor.GetVec3(SiteKey, Vector3.zero) : Vector3.zero);
		}

		/// <summary>
		/// Gets how far the building of a city's farm has got
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO, or null</param>
		/// <returns>What's done of it</returns>
		internal static Stage StageOf(ZDO anchor)
		{
			return((anchor != null) ? (Stage)anchor.GetInt(StageKey) : Stage.None);
		}
	}
}
