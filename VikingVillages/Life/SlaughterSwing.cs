using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules of how near a viking gets to the livestock it's slaughtering before it swings, worked out apart from the
	/// game so they can be tested. The game's AI measures from the animal's middle and takes off a radius that's 1.7
	/// times its real one at full size (see Character.GetRadius), and a long animal like a lox reaches farther to its
	/// ends than to its sides, so the viking goes by how far it is to the animal's body itself
	/// </summary>
	internal static class SlaughterSwing
	{
		/// <summary>
		/// How much farther than the viking's own radius the animal's body can be for the two to count as touching, in
		/// meters
		/// </summary>
		internal const float TouchGap = 0.15f;

		/// <summary>
		/// How long a viking within the game's range of the animal goes without getting its swing within reach before it
		/// swings from where it stands, in seconds - with something else holding it off, like a wall the animal stands on
		/// </summary>
		internal const float HeldOffTime = 3f;

		/// <summary>
		/// How far to either side of what the game's AI measures the range it's given is set, in meters, for it to swing
		/// or to go on walking
		/// </summary>
		private const float RangeMargin = 0.1f;

		/// <summary>
		/// Checks whether a viking is near enough the animal for its swing to land - its body within the swing's reach
		/// ahead, or the two touching, since it can't get any nearer then
		/// </summary>
		/// <param name="ahead">How far the animal's body is ahead, in meters, or infinity when it isn't</param>
		/// <param name="gap">How far the nearest part of the animal's body is, in meters</param>
		/// <param name="reach">How far the swing reaches, in meters</param>
		/// <param name="ownRadius">The viking's own radius, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool NearEnough(float ahead, float gap, float reach, float ownRadius)
		{
			return(ahead <= reach || gap <= ownRadius + TouchGap);
		}

		/// <summary>
		/// Checks whether a viking has to go into an animal's pen before it strikes the animal - always with a piece of
		/// the fence between them, and otherwise unless it's in the pen too or the animal is within reach, as from the
		/// pen's gateway. A spot just outside a pen can count as fenced in too, so the piece goes ahead of that
		/// </summary>
		/// <param name="penned">Whether the animal is in a pen (see Village.Penned)</param>
		/// <param name="fencedIn">Whether the viking is fenced in (see Village.FencedIn)</param>
		/// <param name="pieceAcross">Whether a building piece stands between them</param>
		/// <param name="inReach">Whether the animal is within reach of the viking's swing</param>
		/// <returns>True when it has to</returns>
		internal static bool HasToGoIn(bool penned, bool fencedIn, bool pieceAcross, bool inReach)
		{
			return(penned && (pieceAcross || (!fencedIn && !inReach)));
		}

		/// <summary>
		/// Checks whether something holds a viking off the animal (see HeldOffTime)
		/// </summary>
		/// <param name="since">Since when it has been within the game's range without its swing in reach, or -1 when it
		/// isn't</param>
		/// <param name="now">The time now</param>
		/// <returns>True when something does</returns>
		internal static bool HeldOff(float since, float now)
		{
			return(since >= 0f && now - since >= HeldOffTime);
		}

		/// <summary>
		/// Works out the range to give the game's AI, which swings once what it measures is under it and walks on toward
		/// the animal until then
		/// </summary>
		/// <param name="measured">What the AI measures - how far the animal's middle is, less its radius as the game has
		/// it, in meters</param>
		/// <param name="reach">How far the swing reaches, in meters</param>
		/// <param name="nearEnough">Whether the swing would land (see NearEnough)</param>
		/// <param name="heldOff">Whether something holds the viking off the animal (see HeldOff)</param>
		/// <returns>The range, in meters</returns>
		internal static float Range(float measured, float reach, bool nearEnough, bool heldOff)
		{
			if (nearEnough)
			{
				return(Mathf.Max(reach, measured + RangeMargin));
			}
			return(heldOff ? reach : Mathf.Min(reach, measured - RangeMargin));
		}
	}
}
