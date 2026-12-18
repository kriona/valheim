using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The 4-day rotation of a city's fields (see CITIES.md's Farmer) - each field split into 4 quarters by its rows,
	/// and each day one quarter ready to harvest and plant again, the others growing. A new city's crops are planted a
	/// quarter at each stage, so the rotation runs from its first day: the last quarter grown already, the third
	/// planted RotationStep seconds before the second, the second RotationStep before the first, and the first just
	/// planted - the third no earlier than the start of the game's clock, so on a world still in its first day it
	/// ripens later on the second. The Farmers and Farm Guards only work the quarter that's ready - the Farmers
	/// harvesting, both planting - and while the city is low on food the Farmers also harvest barley that's ready in
	/// the quarters beside it
	/// </summary>
	internal static class CityFields
	{
		/// <summary>
		/// How many quarters a field has
		/// </summary>
		internal const int Quarters = 4;

		/// <summary>
		/// How far apart in age a new city's growing quarters are planted, in seconds
		/// </summary>
		internal const float RotationStep = 1800f;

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
		/// Checks whether a new city's crops in a quarter start grown, ready to harvest on the day the city is built,
		/// rather than planted
		/// </summary>
		/// <param name="quarter">The quarter</param>
		/// <returns>True for the last quarter</returns>
		internal static bool GrownAtStart(int quarter)
		{
			return(quarter >= Quarters - 1);
		}

		/// <summary>
		/// Works out how old a new city's crops in a growing quarter are made as they're planted
		/// </summary>
		/// <param name="quarter">The quarter</param>
		/// <returns>Their age, in seconds</returns>
		internal static float StartAge(int quarter)
		{
			return(quarter * RotationStep);
		}

		/// <summary>
		/// Works out when a new city's crops in a growing quarter were planted, as long ago as their age (see StartAge)
		/// but no earlier than the start of the game's clock (see NetTime.Before)
		/// </summary>
		/// <param name="now">The game's time, in ticks</param>
		/// <param name="quarter">The quarter</param>
		/// <returns>The time they were planted, in ticks</returns>
		internal static long PlantedAt(long now, int quarter)
		{
			return(NetTime.Before(now, StartAge(quarter)));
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
		/// Gets half the size a field's fence encloses, across (where its gate is) and along it (see CityFarms.FenceHalf)
		/// </summary>
		/// <param name="field">The field</param>
		/// <returns>Half its size inside its fence, in meters</returns>
		internal static Vector2 FenceHalf(CityFarms.FieldRecord field)
		{
			return(CityFarms.FenceHalf(new CityFarms.FieldSize { Crop = field.Crop, Columns = field.Columns, Rows = field.Rows }, field.Spacing));
		}

		/// <summary>
		/// How far past a field's diagonal the rays that tell whether a spot in it is fenced in reach, and how far above or
		/// below its middle a spot can be and still be in it, in meters
		/// </summary>
		private const float EnclosureSlack = 1f;
		private const float EnclosureRise = 2f;

		/// <summary>
		/// Works out how far the level rays that tell whether a spot is fenced in have to reach for a field's fence to
		/// stand in the way of every one of them, from a spot inside it - its diagonal, the farthest its fence can be from
		/// anywhere in it - so a field too big for the usual reach is fenced in all the way across, the way a pen is (see
		/// FarmPens.EnclosureReach and Village.FencedIn)
		/// </summary>
		/// <param name="field">The field</param>
		/// <param name="ground">The spot, on the ground</param>
		/// <returns>The reach in meters, or 0 when the spot isn't inside the field's fence</returns>
		internal static float FenceReach(CityFarms.FieldRecord field, Vector3 ground)
		{
			if (Mathf.Abs(ground.y - field.Center.y) > EnclosureRise)
			{
				return(0f);
			}
			Vector2 half = FenceHalf(field);
			Vector2 local = CityLayout.Turn(new Vector2(ground.x - field.Center.x, ground.z - field.Center.z), -field.Yaw);
			if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.y) > half.y)
			{
				return(0f);
			}
			return(2f * half.magnitude + EnclosureSlack);
		}

		/// <summary>
		/// Checks whether a spot of a city's fields is worked today - in the ready quarter, in any quarter while the city
		/// is behind (see Behind), or for a harvest of the low-food crop while the city is low on food, in a quarter
		/// beside it
		/// </summary>
		/// <param name="quarter">The spot's quarter</param>
		/// <param name="ready">Today's ready quarter</param>
		/// <param name="harvest">Whether it's a harvest rather than a planting</param>
		/// <param name="crop">The crop grown there</param>
		/// <param name="foodLow">Whether the city is low on food</param>
		/// <param name="behind">Whether the city is behind and its fields are worked in any quarter</param>
		/// <returns>True when it's worked</returns>
		internal static bool WorkedToday(int quarter, int ready, bool harvest, string crop, bool foodLow, bool behind)
		{
			if (quarter == ready || behind)
			{
				return(true);
			}
			int apart = Mathf.Abs(quarter - ready);
			return(harvest && foodLow && crop == LowFoodCrop && (apart == 1 || apart == Quarters - 1));
		}

		/// <summary>
		/// Works out where a field's spots in a quarter are, laid out as the city plants them (see CityPlan.AddPlants)
		/// </summary>
		/// <param name="field">The field</param>
		/// <param name="quarter">The quarter</param>
		/// <returns>The spots, at the height of the field's middle</returns>
		internal static List<Vector3> SpotsIn(CityFarms.FieldRecord field, int quarter)
		{
			List<Vector3> spots = new List<Vector3>();
			float startX = -(field.Columns - 1) * field.Spacing / 2f;
			float startZ = -(field.Rows - 1) * field.Spacing / 2f;
			for (int row = 0; row < field.Rows; row++)
			{
				if (QuarterOfRow(row, field.Rows) != quarter)
				{
					continue;
				}
				for (int column = 0; column < field.Columns; column++)
				{
					Vector2 turned = CityLayout.Turn(new Vector2(startX + column * field.Spacing, startZ + row * field.Spacing), field.Yaw);
					spots.Add(new Vector3(field.Center.x + turned.x, field.Center.y, field.Center.z + turned.y));
				}
			}
			return(spots);
		}

		/// <summary>
		/// Lists a field's spots in a quarter as the vikings plant them, laid out as the city plants them (see
		/// CityPlan.AddPlants) - each with the field's crop, one in four growing its seeds for a crop grown from seeds
		/// (see Crops.IsSeedSpot)
		/// </summary>
		/// <param name="field">The field</param>
		/// <param name="quarter">The quarter</param>
		/// <param name="seeds">Whether the field's crop is grown from seeds</param>
		/// <returns>The spots, at the height of the field's middle</returns>
		internal static List<FarmPlots.Spot> PlantSpots(CityFarms.FieldRecord field, int quarter, bool seeds)
		{
			List<FarmPlots.Spot> spots = new List<FarmPlots.Spot>();
			float startX = -(field.Columns - 1) * field.Spacing / 2f;
			float startZ = -(field.Rows - 1) * field.Spacing / 2f;
			for (int row = 0; row < field.Rows; row++)
			{
				if (QuarterOfRow(row, field.Rows) != quarter)
				{
					continue;
				}
				for (int column = 0; column < field.Columns; column++)
				{
					Vector2 turned = CityLayout.Turn(new Vector2(startX + column * field.Spacing, startZ + row * field.Spacing), field.Yaw);
					spots.Add(new FarmPlots.Spot { Position = new Vector3(field.Center.x + turned.x, field.Center.y, field.Center.z + turned.y), Crop = field.Crop, Seed = seeds && Crops.IsSeedSpot(column, row) });
				}
			}
			return(spots);
		}

		/// <summary>
		/// Finds the spot of a field a point stands on, as PlantSpots lists it - the nearest to it, for a crop standing on
		/// one, say
		/// </summary>
		/// <param name="field">The field</param>
		/// <param name="point">The point</param>
		/// <param name="seeds">Whether the field's crop is grown from seeds</param>
		/// <param name="spot">Set to the spot, at the height of the field's middle</param>
		/// <returns>False when the point is outside the field</returns>
		internal static bool SpotAt(CityFarms.FieldRecord field, Vector3 point, bool seeds, out FarmPlots.Spot spot)
		{
			spot = default(FarmPlots.Spot);
			Vector2 local = CityLayout.Turn(new Vector2(point.x - field.Center.x, point.z - field.Center.z), -field.Yaw);
			float spacing = Mathf.Max(0.01f, field.Spacing);
			if (Mathf.Abs(local.x) > field.Columns * spacing / 2f || Mathf.Abs(local.y) > field.Rows * spacing / 2f)
			{
				return(false);
			}
			float startX = -(field.Columns - 1) * field.Spacing / 2f;
			float startZ = -(field.Rows - 1) * field.Spacing / 2f;
			int column = Mathf.Clamp(Mathf.RoundToInt((local.x - startX) / spacing), 0, field.Columns - 1);
			int row = Mathf.Clamp(Mathf.RoundToInt((local.y - startZ) / spacing), 0, field.Rows - 1);
			Vector2 turned = CityLayout.Turn(new Vector2(startX + column * field.Spacing, startZ + row * field.Spacing), field.Yaw);
			spot = new FarmPlots.Spot { Position = new Vector3(field.Center.x + turned.x, field.Center.y, field.Center.z + turned.y), Crop = field.Crop, Seed = seeds && Crops.IsSeedSpot(column, row) };
			return(true);
		}

		/// <summary>
		/// Counts the spots with no crop on them, growing or grown - none within a distance of the spot, seen from above
		/// </summary>
		/// <param name="spots">The spots</param>
		/// <param name="crops">Where the crops stand</param>
		/// <param name="reach">How near a spot a crop has to stand to be on it, in meters</param>
		/// <returns>How many</returns>
		internal static int EmptySpots(List<Vector3> spots, List<Vector3> crops, float reach)
		{
			int empty = 0;
			foreach (Vector3 spot in spots)
			{
				if (!crops.Exists((Vector3 crop) => Utils.DistanceXZ(crop, spot) <= reach))
				{
					empty++;
				}
			}
			return(empty);
		}

		/// <summary>
		/// Works out the day a city's crops count as planted on once the city runs again after no one was near it - moved
		/// on as many days as it was gone, so today's ready quarter is the one that was ready the day it was left, when
		/// that quarter was left part harvested or planted, and left as it was otherwise
		/// </summary>
		/// <param name="planted">The day its crops count as planted on (see PlantedDayKey)</param>
		/// <param name="leftDay">The game's day it was left on</param>
		/// <param name="today">The game's day</param>
		/// <param name="unfinished">Whether the quarter ready the day it was left has spots left empty</param>
		/// <returns>The day</returns>
		internal static int CaughtUpPlantedDay(int planted, int leftDay, int today, bool unfinished)
		{
			if (!unfinished)
			{
				return(planted);
			}
			return(planted + ((today - leftDay) % Quarters + Quarters) % Quarters);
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
		/// Gets a village's fields as a city notes them on its anchor - none for a village that isn't a city
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Its fields</returns>
		internal static List<CityFarms.FieldRecord> Fields(Village village)
		{
			if (village == null || !village.IsCity())
			{
				return(noFields);
			}
			return(FieldsOf(village));
		}

		/// <summary>
		/// The fields of a village that isn't a city, which callers only read
		/// </summary>
		private static readonly List<CityFarms.FieldRecord> noFields = new List<CityFarms.FieldRecord>();

		/// <summary>
		/// Works out which quarter of a city's fields is ready today (see ReadyQuarter)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The quarter, or -1 for a village that isn't a city or a city whose crops aren't planted yet</returns>
		internal static int ReadyToday(Village village)
		{
			int planted = ((village != null && village.IsCity()) ? village.Zdo.GetInt(PlantedDayKey, -1) : -1);
			if (planted < 0 || EnvMan.instance == null)
			{
				return(-1);
			}
			return(ReadyQuarter(EnvMan.instance.GetDay(), planted));
		}

		/// <summary>
		/// Checks whether a spot of a village's fields is left alone today - one of a city's fields outside the quarter
		/// worked today (see WorkedToday). A village's fields, and spots outside a city's fields, are always worked
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="point">The spot</param>
		/// <param name="harvest">Whether it's a harvest rather than a planting</param>
		/// <param name="foodLow">Whether the city is low on food</param>
		/// <param name="behind">Whether the city is behind and its fields are worked in any quarter (see Behind)</param>
		/// <returns>True when it's left alone</returns>
		internal static bool LeftToday(Village village, Vector3 point, bool harvest, bool foodLow, bool behind)
		{
			int ready = ReadyToday(village);
			if (ready < 0)
			{
				return(false);
			}
			foreach (CityFarms.FieldRecord field in FieldsOf(village))
			{
				int quarter = QuarterOf(field, point);
				if (quarter >= 0)
				{
					return(!WorkedToday(quarter, ready, harvest, field.Crop, foodLow, behind));
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a city is behind on its fields - a spot outside today's quarter has nothing growing, one its
		/// Farmers missed or harvested beside the quarter while food was low - so its fields are worked in any quarter
		/// until it has caught up, today's quarter first (see WorkedToday)
		/// </summary>
		/// <param name="emptyQuarters">The quarter of each loaded spot with nothing growing</param>
		/// <param name="ready">Today's ready quarter</param>
		/// <returns>True when it's behind</returns>
		internal static bool Behind(List<int> emptyQuarters, int ready)
		{
			foreach (int quarter in emptyQuarters)
			{
				if (quarter != ready)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a spot of a city's fields to work comes before the best found so far - one in today's quarter
		/// first, then the nearer
		/// </summary>
		/// <param name="today">Whether the spot is in today's quarter</param>
		/// <param name="distance">How far the spot is, in meters</param>
		/// <param name="bestToday">Whether the best so far is in today's quarter</param>
		/// <param name="bestDistance">How far the best so far is, in meters</param>
		/// <returns>True when it comes first</returns>
		internal static bool WorkedFirst(bool today, float distance, bool bestToday, float bestDistance)
		{
			if (today != bestToday)
			{
				return(today);
			}
			return(distance < bestDistance);
		}

		/// <summary>
		/// Finds the crop of the city field a spot is in
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="point">The spot</param>
		/// <returns>The crop, like "Onion", or null for a spot outside the city's fields</returns>
		internal static string CropAt(Village village, Vector3 point)
		{
			if (village == null || !village.IsCity())
			{
				return(null);
			}
			foreach (CityFarms.FieldRecord field in FieldsOf(village))
			{
				if (QuarterOf(field, point) >= 0)
				{
					return(field.Crop);
				}
			}
			return(null);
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
