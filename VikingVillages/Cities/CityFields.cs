using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The 4-day rotation of a city's fields (see CITIES.md's Farmer) - each field split into 4 quarters by its rows,
	/// and each day one quarter ready to harvest and plant again, the others growing. A new city's crops are planted a
	/// quarter at each stage, so the rotation runs from its first day: the last quarter ready, the third planted
	/// RotationStep seconds before the second, the second RotationStep before the first, and the first just planted.
	/// The Farmers and Farm Guards only work the quarter that's ready - the Farmers harvesting, both planting - and
	/// while the city is low on food the Farmers also harvest barley that's ready in the quarters beside it
	/// </summary>
	internal static class CityFields
	{
		/// <summary>
		/// How many quarters a field has
		/// </summary>
		internal const int Quarters = 4;

		/// <summary>
		/// How far apart in age a new city's quarters are planted, in seconds, and how old the ready quarter's crops are
		/// made, past any crop's growing time
		/// </summary>
		internal const float RotationStep = 1800f;
		internal const float ReadyAge = 20000f;

		/// <summary>
		/// The crop the Farmers harvest from the quarters beside the ready one while the city is low on food
		/// </summary>
		internal const string LowFoodCrop = "Barley";

		/// <summary>
		/// On a city's anchor, the game's day its crops were planted, unset before they are
		/// </summary>
		public static readonly int PlantedDayKey = "kriona.VikingVillages.cityPlantedDay".GetStableHashCode();

		/// <summary>
		/// Works out which quarter of a field a row is in
		/// </summary>
		/// <param name="row">The row, from 0</param>
		/// <param name="rows">How many rows the field has</param>
		/// <returns>The quarter, from 0</returns>
		internal static int QuarterOfRow(int row, int rows)
		{
			return(Mathf.Clamp(row * Quarters / Mathf.Max(1, rows), 0, Quarters - 1));
		}

		/// <summary>
		/// Works out how old a new city's crops in a quarter are made as they're planted
		/// </summary>
		/// <param name="quarter">The quarter</param>
		/// <returns>Their age, in seconds</returns>
		internal static float StartAge(int quarter)
		{
			return((quarter >= Quarters - 1) ? ReadyAge : quarter * RotationStep);
		}

		/// <summary>
		/// Works out which quarter of the fields is ready on a day - the last on the day the crops were planted, then
		/// each before it in turn
		/// </summary>
		/// <param name="day">The game's day</param>
		/// <param name="plantedDay">The day the city's crops were planted</param>
		/// <returns>The quarter</returns>
		internal static int ReadyQuarter(int day, int plantedDay)
		{
			int back = (day - plantedDay) % Quarters;
			return(((Quarters - 1 - back) % Quarters + Quarters) % Quarters);
		}

		/// <summary>
		/// Works out which quarter of a field a point is in, by its row
		/// </summary>
		/// <param name="field">The field</param>
		/// <param name="point">The point</param>
		/// <returns>The quarter, or -1 when the point is outside the field</returns>
		internal static int QuarterOf(CityFarms.FieldRecord field, Vector3 point)
		{
			Vector2 local = CityLayout.Turn(new Vector2(point.x - field.Center.x, point.z - field.Center.z), -field.Yaw);
			float halfX = field.Columns * field.Spacing / 2f;
			float halfZ = field.Rows * field.Spacing / 2f;
			if (Mathf.Abs(local.x) > halfX || Mathf.Abs(local.y) > halfZ)
			{
				return(-1);
			}
			float startZ = -(field.Rows - 1) * field.Spacing / 2f;
			int row = Mathf.Clamp(Mathf.RoundToInt((local.y - startZ) / Mathf.Max(0.01f, field.Spacing)), 0, field.Rows - 1);
			return(QuarterOfRow(row, field.Rows));
		}

		/// <summary>
		/// Checks whether a spot of a city's fields is worked today - in the ready quarter, or for a harvest of the
		/// low-food crop while the city is low on food, in a quarter beside it
		/// </summary>
		/// <param name="quarter">The spot's quarter</param>
		/// <param name="ready">Today's ready quarter</param>
		/// <param name="harvest">Whether it's a harvest rather than a planting</param>
		/// <param name="crop">The crop grown there</param>
		/// <param name="foodLow">Whether the city is low on food</param>
		/// <returns>True when it's worked</returns>
		internal static bool WorkedToday(int quarter, int ready, bool harvest, string crop, bool foodLow)
		{
			if (quarter == ready)
			{
				return(true);
			}
			int apart = Mathf.Abs(quarter - ready);
			return(harvest && foodLow && crop == LowFoodCrop && (apart == 1 || apart == Quarters - 1));
		}

		/// <summary>
		/// Each city's fields as noted on its anchor, read once, by its anchor's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, List<CityFarms.FieldRecord>> fields = new Dictionary<ZDOID, List<CityFarms.FieldRecord>>();

		/// <summary>
		/// Reads a city's fields from its anchor, once
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Its fields, none before they're noted</returns>
		private static List<CityFarms.FieldRecord> FieldsOf(Village village)
		{
			if (fields.TryGetValue(village.Zdo.m_uid, out List<CityFarms.FieldRecord> known))
			{
				return(known);
			}
			byte[] bytes = village.Zdo.GetByteArray(CityFarms.FieldsKey);
			if (bytes == null)
			{
				return(new List<CityFarms.FieldRecord>());
			}
			known = CityFarms.ReadFields(bytes);
			fields[village.Zdo.m_uid] = known;
			return(known);
		}

		/// <summary>
		/// Checks whether a spot of a village's fields is left alone today - one of a city's fields outside the quarter
		/// worked today (see WorkedToday). A village's fields, and spots outside a city's fields, are always worked
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="point">The spot</param>
		/// <param name="harvest">Whether it's a harvest rather than a planting</param>
		/// <param name="foodLow">Whether the city is low on food</param>
		/// <returns>True when it's left alone</returns>
		internal static bool LeftToday(Village village, Vector3 point, bool harvest, bool foodLow)
		{
			int planted = ((village != null && village.IsCity()) ? village.Zdo.GetInt(PlantedDayKey, -1) : -1);
			if (planted < 0 || EnvMan.instance == null)
			{
				return(false);
			}
			int ready = ReadyQuarter(EnvMan.instance.GetDay(), planted);
			foreach (CityFarms.FieldRecord field in FieldsOf(village))
			{
				int quarter = QuarterOf(field, point);
				if (quarter >= 0)
				{
					return(!WorkedToday(quarter, ready, harvest, field.Crop, foodLow));
				}
			}
			return(false);
		}

		/// <summary>
		/// Forgets the cities' fields as the world is left
		/// </summary>
		internal static void Forget()
		{
			fields.Clear();
		}
	}
}
