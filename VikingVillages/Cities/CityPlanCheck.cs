using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Warns for each city whose plan, worked out again from its seed, no longer lines up with what was built - a city
	/// built by an earlier version, before its layout or blueprints changed - once a session, and once more in each test
	/// run (see TestLog.BeginRun). Its vikings look for its buildings, gates, moat and farms where the plan has them,
	/// which shows up in a test run as a string of bugs
	/// </summary>
	internal static class CityPlanCheck
	{
		/// <summary>
		/// How far from a plan's gate one of its Darkwood Gates can stand and still be that gate's, in meters - the two
		/// stand either side of its opening
		/// </summary>
		internal const float GateMatch = 4f;

		/// <summary>
		/// How far from where a plan has a field one noted can lie and still be it, in meters
		/// </summary>
		internal const float FieldMatch = 1f;

		/// <summary>
		/// The cities checked since the world was loaded or a test run started
		/// </summary>
		private static readonly HashSet<ZDOID> checkedCities = new HashSet<ZDOID>();

		/// <summary>
		/// Forgets the cities checked, so each is checked again - as the world is left and as a test run starts
		/// </summary>
		public static void Forget()
		{
			checkedCities.Clear();
		}

		/// <summary>
		/// Checks a city's plan against what was built - each of the plan's buildings against the city's houses, each of
		/// its gates against the Darkwood Gates noted among its pieces, and each of its fields against those noted on its
		/// anchor - and warns when any is missing. A city whose houses or pieces aren't noted yet isn't counted as
		/// checked, so the next call tries it again
		/// </summary>
		/// <param name="village">The village, checked only when it's a city</param>
		/// <returns>The warning, or null when nothing is missing, it was checked already or it can't be checked yet</returns>
		public static string Check(Village village)
		{
			if (village == null || !village.IsCity() || checkedCities.Contains(village.Zdo.m_uid) || village.NeedsAllHouses() || village.Houses.Count == 0 || !VillageRecords.IsNoted(village))
			{
				return(null);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(null);
			}
			checkedCities.Add(village.Zdo.m_uid);
			Vector3 anchor = village.Zdo.GetPosition();
			List<KeyValuePair<string, Vector2>> buildings = plan.Buildings.ConvertAll((CityPlan.Building building) => new KeyValuePair<string, Vector2>(CityHomes.DesignName(building), building.Placed.Center));
			List<Vector2> houses = village.Houses.ConvertAll((VillagePaths.House house) => Local(house.Center, anchor));
			List<string> missingBuildings = Missing(buildings, houses, CityHomes.Match);
			List<KeyValuePair<string, Vector2>> gates = new List<KeyValuePair<string, Vector2>>();
			foreach (Vector2 gate in plan.Walls.Gates)
			{
				gates.Add(new KeyValuePair<string, Vector2>("the gate at " + Coords.Of(new Vector3(anchor.x + gate.x, anchor.y, anchor.z + gate.y)), gate));
			}
			List<Vector2> gatePieces = VillageRecords.Find(village, (PieceRecord record) => record.Prefab == CityGates.DarkwoodGateHash).ConvertAll((PieceRecord record) => Local(record.Position, anchor));
			List<string> missingGates = Missing(gates, gatePieces, GateMatch);
			List<CityFarms.FieldRecord> fields = CityFarms.PlannedFields(plan.Farms, anchor, village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y));
			List<string> missingFields = MissingFields(fields, CityFields.Fields(village));
			if (missingBuildings.Count == 0 && missingGates.Count == 0 && missingFields.Count == 0)
			{
				return(null);
			}
			string warning = Describe(Coords.Of(anchor), buildings.Count, missingBuildings, gates.Count, missingGates, fields.Count, missingFields);
			Plugin.Log.LogWarning(warning);
			return(warning);
		}

		/// <summary>
		/// Lists the fields a plan has that none noted matches - one of the same crop, as many plants across and along, and
		/// its middle within FieldMatch, seen from above
		/// </summary>
		/// <param name="wanted">The fields the plan has</param>
		/// <param name="noted">The fields noted as the city was built</param>
		/// <returns>The names of those missing, in the plan's order</returns>
		internal static List<string> MissingFields(List<CityFarms.FieldRecord> wanted, List<CityFarms.FieldRecord> noted)
		{
			List<string> missing = new List<string>();
			foreach (CityFarms.FieldRecord field in wanted)
			{
				Vector2 middle = Local(field.Center, Vector3.zero);
				if (!noted.Exists((CityFarms.FieldRecord other) => other.Crop == field.Crop && other.Columns == field.Columns && other.Rows == field.Rows && (Local(other.Center, Vector3.zero) - middle).sqrMagnitude <= FieldMatch * FieldMatch))
				{
					missing.Add("the " + field.Crop + " field at " + Coords.Of(field.Center));
				}
			}
			return(missing);
		}

		/// <summary>
		/// Gets a point in the world in a city's coordinates, seen from above
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <returns>The point in the city's coordinates</returns>
		private static Vector2 Local(Vector3 point, Vector3 anchor)
		{
			return(new Vector2(point.x - anchor.x, point.z - anchor.z));
		}

		/// <summary>
		/// Lists the names of the things a plan has that nothing found stands within a distance of
		/// </summary>
		/// <param name="wanted">Each thing the plan has, by its name and where it stands</param>
		/// <param name="found">Where the things found stand</param>
		/// <param name="match">How far from where the plan has it one found can stand and still be it, in meters</param>
		/// <returns>The names of those missing, in the plan's order</returns>
		internal static List<string> Missing(List<KeyValuePair<string, Vector2>> wanted, List<Vector2> found, float match)
		{
			List<string> missing = new List<string>();
			foreach (KeyValuePair<string, Vector2> thing in wanted)
			{
				if (!found.Exists((Vector2 point) => (point - thing.Value).sqrMagnitude <= match * match))
				{
					missing.Add(thing.Key);
				}
			}
			return(missing);
		}

		/// <summary>
		/// Writes the warning for a city whose plan no longer lines up with what was built
		/// </summary>
		/// <param name="city">Where the city's anchor stands, as written in the log</param>
		/// <param name="buildings">How many buildings the plan has</param>
		/// <param name="missingBuildings">The names of those missing</param>
		/// <param name="gates">How many gates the plan has</param>
		/// <param name="missingGates">The names of those missing</param>
		/// <param name="fields">How many fields the plan has</param>
		/// <param name="missingFields">The names of those missing</param>
		/// <returns>The warning</returns>
		internal static string Describe(string city, int buildings, List<string> missingBuildings, int gates, List<string> missingGates, int fields, List<string> missingFields)
		{
			string text = "City: the plan of the city at " + city + " no longer lines up with what was built, likely by an earlier version - " + Found(buildings, missingBuildings, "buildings");
			text += "; " + Found(gates, missingGates, "gates");
			text += "; " + Found(fields, missingFields, "fields");
			return(text);
		}

		/// <summary>
		/// Writes how many of a kind of thing in a plan were found, and which are missing
		/// </summary>
		/// <param name="count">How many the plan has</param>
		/// <param name="missing">The names of those missing</param>
		/// <param name="kind">What they are, like "buildings"</param>
		/// <returns>The text, like "9 of 13 buildings found, missing Shop, Smithy"</returns>
		private static string Found(int count, List<string> missing, string kind)
		{
			string text = (count - missing.Count) + " of " + count + " " + kind + " found";
			return((missing.Count > 0) ? text + ", missing " + string.Join(", ", missing) : text);
		}
	}
}
