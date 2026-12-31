using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The perches of a harbor's Valkyrie Roost, one for each of its valkyries, the spot on its deck they come down on for
	/// their riders, and giving a valkyrie her perch
	/// </summary>
	internal static class HarborPerches
	{
		/// <summary>
		/// What the signs of a Valkyrie Roost read, in any case - in the middle of each perch, facing the way she looks, and
		/// where a valkyrie lands for her rider
		/// </summary>
		internal const string PerchSign = "Valkyrie";
		internal const string LandingSign = "Landing";

		/// <summary>
		/// How the pieces of a roost note its perches and its landing spot
		/// </summary>
		private static readonly DeckSpots.Kind Perch = new DeckSpots.Kind("valkyriePerch");
		private static readonly DeckSpots.Kind Landing = new DeckSpots.Kind("valkyrieLanding");

		/// <summary>
		/// On a harbor's valkyrie, the middle of her perch's top
		/// </summary>
		private static readonly int PerchKey = "kriona.VikingVillages.valkyriePerch".GetStableHashCode();

		/// <summary>
		/// How far a perch can be from the landing spot its valkyrie uses, and how near two spots are to be the same perch,
		/// in meters
		/// </summary>
		private const float RoostReach = 20f;
		private const float SameReach = 1f;

		/// <summary>
		/// Notes a perch on the piece under it
		/// </summary>
		/// <param name="spot">The middle of its top</param>
		/// <param name="way">Which way its valkyrie looks</param>
		/// <returns>False when there's no piece under it</returns>
		internal static bool NotePerch(Vector3 spot, Vector3 way)
		{
			return(DeckSpots.Note(Perch, spot, way));
		}

		/// <summary>
		/// Notes a landing spot on the piece under it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="way">Which way its sign faced</param>
		/// <returns>False when there's no piece under it</returns>
		internal static bool NoteLanding(Vector3 spot, Vector3 way)
		{
			return(DeckSpots.Note(Landing, spot, way));
		}

		/// <summary>
		/// Lists the perches around a point
		/// </summary>
		/// <param name="from">The point</param>
		/// <param name="reach">How far off they can be, in meters</param>
		/// <returns>The perches, nearest first</returns>
		internal static List<DeckSpots.Spot> Near(Vector3 from, float reach)
		{
			return(DeckSpots.Near(Perch, from, reach));
		}

		/// <summary>
		/// Finds where a valkyrie comes down for her rider
		/// </summary>
		/// <param name="perch">Her perch</param>
		/// <param name="landing">Set to the nearest landing spot to it</param>
		/// <returns>False when her roost has none</returns>
		internal static bool LandingOf(Vector3 perch, out DeckSpots.Spot landing)
		{
			List<DeckSpots.Spot> spots = DeckSpots.Near(Landing, perch, RoostReach);
			landing = ((spots.Count > 0) ? spots[0] : default(DeckSpots.Spot));
			return(spots.Count > 0);
		}

		/// <summary>
		/// Gives a valkyrie her perch, with a color none of those sharing her roost have (see ValkyrieLink)
		/// </summary>
		/// <param name="valkyrie">The valkyrie, on the client that owns her</param>
		/// <param name="perch">Her perch</param>
		/// <param name="others">The harbor's other valkyries</param>
		/// <returns>False when Flight of the Valkyrie can't give her one</returns>
		internal static bool MoveIn(Character valkyrie, DeckSpots.Spot perch, List<Character> others)
		{
			if (!ValkyrieLink.SetPerch(valkyrie, perch.Stand, perch.Way))
			{
				return(false);
			}
			valkyrie.m_nview.GetZDO().Set(PerchKey, perch.Stand);
			ValkyrieLink.PickColor(valkyrie, others.ConvertAll(ValkyrieLink.Color));
			return(true);
		}

		/// <summary>
		/// Finds a valkyrie's perch
		/// </summary>
		/// <param name="zdo">Her ZDO</param>
		/// <param name="perch">Set to the middle of its top</param>
		/// <returns>False when she has none</returns>
		internal static bool PerchOf(ZDO zdo, out Vector3 perch)
		{
			perch = zdo.GetVec3(PerchKey, Vector3.zero);
			return(perch != Vector3.zero);
		}

		/// <summary>
		/// Checks whether a perch is a valkyrie's
		/// </summary>
		/// <param name="zdo">Her ZDO</param>
		/// <param name="perch">The perch</param>
		/// <returns>True when it is</returns>
		internal static bool Holds(ZDO zdo, DeckSpots.Spot perch)
		{
			return(PerchOf(zdo, out Vector3 own) && Vector3.Distance(own, perch.Stand) <= SameReach);
		}
	}
}
