using System.Collections.Generic;
using UnityEngine;

namespace Kriona.Ground
{
	/// <summary>
	/// Where the PC and NPC vikings stand to cook and add fuel from outside a fire's flames - the rest of keeping out
	/// of them is shared with Flight of the Valkyrie (see Shared\Ground\FireSafety.cs)
	/// </summary>
	internal static partial class FireSafety
	{
		/// <summary>
		/// How far past a fire's flames a viking stands to cook over it or add fuel, in meters - past where its path
		/// bends around them and where one running out of them stops (see Body), PathMargin and FlameEscape's Clear past
		/// its body's 0.49 meters
		/// </summary>
		private const float CookMargin = 1.75f;

		/// <summary>
		/// How high above a spot on the ground flames are looked for, in meters, since a fire's flames rise from its
		/// middle
		/// </summary>
		private const float LookHeight = 0.5f;

		/// <summary>
		/// Checks whether a spot keeps as clear of the flames of every fire loaded on this client, lit or not, as a
		/// viking's path does - PathMargin past them (see ByFire)
		/// </summary>
		/// <param name="point">The spot, at its feet</param>
		/// <returns>True when it does</returns>
		public static bool ClearOfFires(Vector3 point)
		{
			return(!ByFire(point, PathMargin));
		}

		/// <summary>
		/// Works out how near a fire's middle a viking can walk - outside its flames and where paths bend around them,
		/// with room to spare
		/// </summary>
		/// <param name="fire">The fire</param>
		/// <returns>The distance from its middle, in meters</returns>
		public static float StandOff(Fireplace fire)
		{
			return(AreaReach(fire, EffectArea.Type.Burning) + CookMargin);
		}

		/// <summary>
		/// Checks whether a spot is by a fire loaded on this client, lit or not - nearer its middle than where a viking
		/// stands to cook over it (see StandOff), with the fire within ByFireHeight above or below, or below it by less
		/// than its flames rise - so a viking standing there isn't in the flames when it's lit
		/// </summary>
		/// <param name="point">The spot, at its feet</param>
		/// <returns>True when it is</returns>
		public static bool ByFire(Vector3 point)
		{
			return(ByFire(point, CookMargin));
		}

		/// <summary>
		/// Checks whether a spot is within some distance past the flames of a fire loaded on this client, lit or not,
		/// seen from above, with the fire within ByFireHeight above or below, or below it by less than its flames rise
		/// </summary>
		/// <param name="point">The spot</param>
		/// <param name="margin">How far past the flames, in meters</param>
		/// <returns>True when it is</returns>
		public static bool ByFire(Vector3 point, float margin)
		{
			foreach (NotedFire entry in fires)
			{
				if (entry.Fire != null && WithinFlames(point, entry.Fire.transform.position, entry.Reach, entry.Top, margin))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a spot is nearer a fire's middle than CookMargin past its flames, seen from above, with the fire
		/// within ByFireHeight above or below it, or below it by less than its flames rise
		/// </summary>
		/// <param name="point">The spot, at its feet</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <param name="top">How high the fire's flames rise above its middle, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool WithinStandOff(Vector3 point, Vector3 middle, float flames, float top)
		{
			return(WithinFlames(point, middle, flames, top, CookMargin));
		}

		/// <summary>
		/// Checks whether a spot is nearer a fire's middle than some distance past its flames, seen from above, with the
		/// fire within ByFireHeight above or below it, or below it by less than its flames rise - so a spot on the top
		/// of a bonfire's path blocker, which the navmesh runs over 2 meters up inside its flames, counts
		/// </summary>
		/// <param name="point">The spot</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <param name="top">How high the fire's flames rise above its middle, in meters</param>
		/// <param name="margin">How far past the flames, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool WithinFlames(Vector3 point, Vector3 middle, float flames, float top, float margin)
		{
			if (!SameStory(point.y - middle.y, top))
			{
				return(false);
			}
			Vector2 across = new Vector2(point.x - middle.x, point.z - middle.z);
			return(across.magnitude < flames + margin);
		}

		/// <summary>
		/// How far apart the sides around a fire a viking tries to cook from are, in degrees (see SpotSides)
		/// </summary>
		private const float SideStep = 30f;

		/// <summary>
		/// How high above the spot a viking cooks from the way to it from the fire's middle is looked along for walls, in
		/// meters - above the hearth and what stands on it, below the top of the walls around it
		/// </summary>
		private const float OpenLook = 1f;

		/// <summary>
		/// Finds the fire a cooking station or cauldron stands over - of the fires loaded on this client, lit or not, whose
		/// flames come within a distance of it, the one whose middle is nearest, so a station between two hearths is
		/// cooked at from its own. With none, any other flames that near count
		/// </summary>
		/// <param name="station">Where the station stands</param>
		/// <param name="reach">How far from it the flames can be, in meters</param>
		/// <param name="middle">Set to the fire's middle</param>
		/// <param name="flames">Set to how far the fire's flames reach from its middle, in meters</param>
		/// <returns>False when it stands over none</returns>
		public static bool FireUnder(Vector3 station, float reach, out Vector3 middle, out float flames)
		{
			middle = station;
			flames = 0f;
			bool found = false;
			foreach (NotedFire entry in fires)
			{
				if (entry.Fire == null)
				{
					continue;
				}
				Vector3 at = entry.Fire.transform.position;
				if (WithinFlames(station, at, entry.Reach, entry.Top, reach) && (!found || NearerFire(station, at, middle)))
				{
					found = true;
					middle = at;
					flames = entry.Reach;
				}
			}
			return(found || FlamesNear(station + Vector3.up * LookHeight, reach, out middle, out flames));
		}

		/// <summary>
		/// Checks whether one fire's middle is nearer a cooking station than another's, seen from above
		/// </summary>
		/// <param name="station">Where the station stands</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="other">The other's</param>
		/// <returns>True when it is</returns>
		internal static bool NearerFire(Vector3 station, Vector3 middle, Vector3 other)
		{
			return(Utils.DistanceXZ(station, middle) < Utils.DistanceXZ(station, other));
		}

		/// <summary>
		/// Finds where a viking walks to cook over a fire when it could reach the station from no spot around it (see
		/// VillageLife.FindStand) - outside the flames on the station's side, or when something solid stands between the
		/// fire and that side, like the back of a hearth set in a wall, on the nearest side with nothing in the way (see
		/// SpotSides), or on the station's side when every side has something
		/// </summary>
		/// <param name="station">Where the station stands</param>
		/// <param name="from">Where the viking stands, the side it goes to when the station is right over the fire's middle</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>Where to stand</returns>
		public static Vector3 CookSpot(Vector3 station, Vector3 from, Vector3 middle, float flames)
		{
			Vector3 side = StationSide(station, from, middle);
			foreach (Vector3 turned in SpotSides(side))
			{
				Vector3 candidate = SpotOn(turned, station, middle, flames);
				if (OpenTo(middle, candidate, flames))
				{
					return(candidate);
				}
			}
			return(SpotOn(side, station, middle, flames));
		}

		/// <summary>
		/// Works out where a viking stands to cook at a cooking station over a fire with nothing in the way -
		/// CookMargin past the fire's flames on the station's side, or the viking's when the station is right over the
		/// fire's middle, or along the world's forward axis when the viking is too, at the station's height
		/// </summary>
		/// <param name="station">Where the station stands</param>
		/// <param name="from">Where the viking stands</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>Where to stand</returns>
		internal static Vector3 SpotAround(Vector3 station, Vector3 from, Vector3 middle, float flames)
		{
			return(SpotOn(StationSide(station, from, middle), station, middle, flames));
		}

		/// <summary>
		/// Works out which side of a fire a viking cooks at a station over it from - the station's, or the viking's when
		/// the station is right over the fire's middle, or along the world's forward axis when the viking is too
		/// </summary>
		/// <param name="station">Where the station stands</param>
		/// <param name="from">Where the viking stands</param>
		/// <param name="middle">The fire's middle</param>
		/// <returns>The way out to the side from the fire's middle, flat and a meter long</returns>
		internal static Vector3 StationSide(Vector3 station, Vector3 from, Vector3 middle)
		{
			Vector3 side = station - middle;
			side.y = 0f;
			if (side.sqrMagnitude < 0.01f)
			{
				side = from - middle;
				side.y = 0f;
			}
			if (side.sqrMagnitude < 0.01f)
			{
				side = Vector3.forward;
			}
			return(side.normalized);
		}

		/// <summary>
		/// Works out where a viking stands to cook at a station over a fire from one side - CookMargin past the fire's
		/// flames, at the station's height
		/// </summary>
		/// <param name="side">The way out to the side from the fire's middle, flat and a meter long</param>
		/// <param name="station">Where the station stands</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>Where to stand</returns>
		internal static Vector3 SpotOn(Vector3 side, Vector3 station, Vector3 middle, float flames)
		{
			Vector3 spot = middle + side * (flames + CookMargin);
			spot.y = station.y;
			return(spot);
		}

		/// <summary>
		/// Works out the sides of a fire a viking tries to cook from, in order - the station's first, then turning from
		/// it SideStep degrees at a time, one way and then the other, around to the side opposite it
		/// </summary>
		/// <param name="side">The station's side, flat and a meter long (see StationSide)</param>
		/// <returns>The sides, flat and a meter long</returns>
		internal static List<Vector3> SpotSides(Vector3 side)
		{
			List<Vector3> sides = new List<Vector3> { side };
			for (float turn = SideStep; turn <= 180f; turn += SideStep)
			{
				foreach (float angle in ((turn < 180f) ? new[] { turn, -turn } : new[] { turn }))
				{
					float cos = Mathf.Cos(angle * Mathf.Deg2Rad);
					float sin = Mathf.Sin(angle * Mathf.Deg2Rad);
					sides.Add(new Vector3(side.x * cos - side.z * sin, 0f, side.x * sin + side.z * cos));
				}
			}
			return(sides);
		}

		/// <summary>
		/// Checks whether nothing solid stands between a fire and a spot to cook from, OpenLook above the spot - leaving
		/// out what stands in the flames, like a cauldron on a hearth
		/// </summary>
		/// <param name="middle">The fire's middle</param>
		/// <param name="spot">The spot</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>True when nothing does</returns>
		private static bool OpenTo(Vector3 middle, Vector3 spot, float flames)
		{
			return(!Walled(new Vector3(middle.x, spot.y, middle.z), spot, OpenLook, middle, flames));
		}
	}
}
