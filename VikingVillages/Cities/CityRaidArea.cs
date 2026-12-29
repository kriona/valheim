using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Grows a raid that reaches a city's ground to cover all of it (see PLAINS_CITIES.md's Raids), so a player anywhere in
	/// the city is in the raid - its spawns, its music and keeping it running - and the map's circle shows the whole city
	/// </summary>
	/// <remarks>
	/// The server and each client run their own copy of the world's raid, made from the game's own when it starts, so
	/// each grows its copy for itself. The new range is worked out only from the raid's middle and the cities' plans,
	/// so every side that has a city's anchor gets the same one. Villages still judge a raid by the range it started
	/// with (see VillageRaids)
	/// </remarks>
	internal static class CityRaidArea
	{
		/// <summary>
		/// The raid whose range was noted, and the range it started with, in meters
		/// </summary>
		private static RandomEvent noted;
		private static float startRange;

		/// <summary>
		/// The range last logged for the noted raid, in meters
		/// </summary>
		private static float loggedRange;

		/// <summary>
		/// Grows the world's raid to cover every city whose ground it reaches, or puts it back to the range it started
		/// with once it reaches none
		/// </summary>
		/// <param name="raid">The world's raid, or null when there's none</param>
		public static void Update(RandomEvent raid)
		{
			if (raid == null)
			{
				noted = null;
				return;
			}
			if (raid != noted)
			{
				noted = raid;
				startRange = raid.m_eventRange;
				loggedRange = startRange;
			}
			float range = startRange;
			foreach (CityMoat.Site site in CityMoat.Sites())
			{
				range = Mathf.Max(range, Grown(site.Plan.Site, site.Origin, raid.m_pos, startRange));
			}
			raid.m_eventRange = range;
			if (Mathf.Abs(range - loggedRange) >= 1f)
			{
				loggedRange = range;
				Plugin.Log.LogInfo("City: the " + raid.m_name + " raid at " + Coords.Of(raid.m_pos) + " reaches " + range.ToString("F0") + "m" + ((range > startRange) ? ", over all of a city's ground" : ", reaching no city"));
			}
		}

		/// <summary>
		/// Finds how far a raid reaches without the cities it was grown over
		/// </summary>
		/// <param name="raid">The raid</param>
		/// <returns>The range it started with, in meters</returns>
		public static float StartRange(RandomEvent raid)
		{
			return(((raid == noted) ? startRange : raid.m_eventRange));
		}

		/// <summary>
		/// Puts the world's raid back to the range it started with
		/// </summary>
		public static void PutBack()
		{
			if (noted != null)
			{
				noted.m_eventRange = startRange;
			}
			noted = null;
		}

		/// <summary>
		/// Works out how far a raid reaches with a city - out to the city's ground's farthest corner when its area reaches
		/// over any of that ground, and as far as it did otherwise
		/// </summary>
		/// <param name="site">The city's ground, in its own coordinates</param>
		/// <param name="origin">Where the city's coordinates start in the world</param>
		/// <param name="middle">The raid's middle</param>
		/// <param name="range">How far the raid reaches from its middle, in meters</param>
		/// <returns>How far it reaches, in meters</returns>
		internal static float Grown(CityLayout.Box site, Vector3 origin, Vector3 middle, float range)
		{
			if (!ValkyrieRaidRules.ReachesCity(site, origin, middle, range))
			{
				return(range);
			}
			Vector2 point = new Vector2(middle.x - origin.x, middle.z - origin.z);
			return(Mathf.Max(range, Farthest(site, point)));
		}

		/// <summary>
		/// Works out how far a box's farthest corner is from a point
		/// </summary>
		/// <param name="box">The box</param>
		/// <param name="point">The point</param>
		/// <returns>The distance, in meters</returns>
		internal static float Farthest(CityLayout.Box box, Vector2 point)
		{
			float x = Mathf.Max(Mathf.Abs(point.x - box.Min.x), Mathf.Abs(box.Max.x - point.x));
			float y = Mathf.Max(Mathf.Abs(point.y - box.Min.y), Mathf.Abs(box.Max.y - point.y));
			return(new Vector2(x, y).magnitude);
		}
	}
}
