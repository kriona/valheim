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
		/// Finds where a viking stands to cook at a cooking station - within reach of it, or when it stands over a fire,
		/// outside the fire's flames on the station's side, since a station over a fire is out of reach from outside its
		/// flames
		/// </summary>
		/// <param name="station">Where the station stands</param>
		/// <param name="from">Where the viking stands, the side it goes to when the station is right over the fire's middle</param>
		/// <param name="reach">How near the station a viking cooks from when there's no fire under it, in meters</param>
		/// <param name="spot">Where to stand</param>
		/// <param name="within">How near the spot is near enough, in meters</param>
		public static void CookSpot(Vector3 station, Vector3 from, float reach, out Vector3 spot, out float within)
		{
			spot = station;
			within = reach;
			if (!FlamesNear(station + Vector3.up * LookHeight, reach, out Vector3 middle, out float flames))
			{
				return;
			}
			spot = SpotAround(station, from, middle, flames);
			within = 0.5f;
		}

		/// <summary>
		/// Works out where a viking stands to cook at a cooking station over a fire - CookMargin past the fire's flames on
		/// the station's side, or the viking's when the station is right over the fire's middle, or along the world's
		/// forward axis when the viking is too, at the station's height
		/// </summary>
		/// <param name="station">Where the station stands</param>
		/// <param name="from">Where the viking stands</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="flames">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>Where to stand</returns>
		internal static Vector3 SpotAround(Vector3 station, Vector3 from, Vector3 middle, float flames)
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
			Vector3 spot = middle + side.normalized * (flames + CookMargin);
			spot.y = station.y;
			return(spot);
		}
	}
}
