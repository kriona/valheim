using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// A valkyrie's home perch - a spot another mod gives her to live on (see Link.SetPerch), like one in a harbor of
	/// Viking Villages. With nothing to fight, she flies back to it rather than to a roof, she guards everything within
	/// HomeReach of it as she would a city, and she rests on it when she's badly hurt. No player can ride her
	/// </summary>
	/// <remarks>
	/// The perch is kept in her ZDO, so whichever client owns her goes by it
	/// </remarks>
	internal static class ValkyriePerch
	{
		/// <summary>
		/// The ZDO keys holding the perch's top, and which way she looks from it, zero for a valkyrie with no perch
		/// </summary>
		private static readonly int SpotKey = "fv_valkyrie_perch".GetStableHashCode();
		private static readonly int FacingKey = "fv_valkyrie_perch_facing".GetStableHashCode();

		/// <summary>
		/// How far from her perch she guards and answers calls for help, in meters - as far as from one end of a harbor to
		/// the other
		/// </summary>
		internal const float HomeReach = 160f;

		/// <summary>
		/// How near her perch an enemy has to be for her to fight it while she's resting badly hurt, in meters
		/// </summary>
		internal const float RestGuard = 20f;

		/// <summary>
		/// How far from the perch's middle she can stand and still be on it, across the ground and up or down, in meters
		/// </summary>
		internal const float OnReach = 1.5f;
		internal const float OnHeight = 1f;

		/// <summary>
		/// Gives a valkyrie her perch
		/// </summary>
		/// <param name="zdo">Her ZDO, on the client that owns it</param>
		/// <param name="spot">The middle of the perch's top</param>
		/// <param name="facing">Which way she looks from it</param>
		public static void Set(ZDO zdo, Vector3 spot, Vector3 facing)
		{
			facing.y = 0f;
			zdo.Set(SpotKey, spot);
			zdo.Set(FacingKey, ((facing.sqrMagnitude > 0.0001f) ? facing.normalized : Vector3.forward));
		}

		/// <summary>
		/// Finds a valkyrie's perch
		/// </summary>
		/// <param name="view">Her ZNetView</param>
		/// <param name="spot">Set to the middle of the perch's top</param>
		/// <param name="facing">Set to which way she looks from it, level and 1 long</param>
		/// <returns>False when she has none</returns>
		public static bool Find(ZNetView view, out Vector3 spot, out Vector3 facing)
		{
			spot = Vector3.zero;
			facing = Vector3.zero;
			if (view == null || !view.IsValid())
			{
				return(false);
			}
			facing = view.GetZDO().GetVec3(FacingKey, Vector3.zero);
			spot = view.GetZDO().GetVec3(SpotKey, Vector3.zero);
			return(facing != Vector3.zero);
		}

		/// <summary>
		/// Checks whether a creature is a valkyrie with a perch
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when she is</returns>
		public static bool Has(Character character)
		{
			return(character != null && character.GetComponent<ValkyrieFlight>() != null && Find(character.m_nview, out Vector3 _, out Vector3 _));
		}

		/// <summary>
		/// Checks whether a valkyrie stands on her perch
		/// </summary>
		/// <param name="spot">The middle of the perch's top</param>
		/// <param name="position">Where she stands</param>
		/// <returns>True when she does</returns>
		internal static bool On(Vector3 spot, Vector3 position)
		{
			return(Across(spot, position) <= OnReach && Mathf.Abs(position.y - spot.y) <= OnHeight);
		}

		/// <summary>
		/// Checks whether a point is near enough a perch for its valkyrie to guard it
		/// </summary>
		/// <param name="spot">The middle of the perch's top</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool Guards(Vector3 spot, Vector3 point)
		{
			return(Across(spot, point) <= HomeReach);
		}

		/// <summary>
		/// Checks whether a point is near enough a perch for its valkyrie to fight an enemy there while she rests
		/// </summary>
		/// <param name="spot">The middle of the perch's top</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool GuardsResting(Vector3 spot, Vector3 point)
		{
			return(Across(spot, point) <= RestGuard);
		}

		/// <summary>
		/// Measures how far apart two points are across the ground
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		private static float Across(Vector3 a, Vector3 b)
		{
			return(new Vector2(a.x - b.x, a.z - b.z).magnitude);
		}
	}
}
