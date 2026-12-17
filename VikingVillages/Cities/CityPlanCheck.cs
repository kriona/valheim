using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Warns once a session for each city whose plan, worked out again from its seed, no longer lines up with what was
	/// built - a city built by an earlier version, before its layout or blueprints changed. Its vikings look for its
	/// buildings, gates and moat where the plan has them, which shows up in a test run as a string of bugs
	/// </summary>
	internal static class CityPlanCheck
	{
		/// <summary>
		/// How far from a plan's gate one of its Darkwood Gates can stand and still be that gate's, in meters - the two
		/// stand either side of its opening
		/// </summary>
		internal const float GateMatch = 4f;

		/// <summary>
		/// The cities checked this session
		/// </summary>
		private static readonly HashSet<ZDOID> checkedCities = new HashSet<ZDOID>();

		/// <summary>
		/// Forgets the cities checked as the world is left
		/// </summary>
		public static void Forget()
		{
			checkedCities.Clear();
		}

		/// <summary>
		/// Checks a city's plan against what was built, once its pieces are noted - each of the plan's buildings against
		/// the city's houses, and each of its gates against the Darkwood Gates noted among its pieces - and warns when any
		/// is missing
		/// </summary>
		/// <param name="village">The village, checked only when it's a city</param>
		public static void Check(Village village)
		{
			if (village == null || !village.IsCity() || checkedCities.Contains(village.Zdo.m_uid) || !VillageRecords.IsNoted(village))
			{
				return;
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return;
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
			if (missingBuildings.Count == 0 && missingGates.Count == 0)
			{
				return;
			}
			Plugin.Log.LogWarning(Describe(Coords.Of(anchor), buildings.Count, missingBuildings, gates.Count, missingGates));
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
		/// <returns>The warning</returns>
		internal static string Describe(string city, int buildings, List<string> missingBuildings, int gates, List<string> missingGates)
		{
			string text = "City: the plan of the city at " + city + " no longer lines up with what was built, likely by an earlier version - " + Found(buildings, missingBuildings, "buildings");
			text += "; " + Found(gates, missingGates, "gates");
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
