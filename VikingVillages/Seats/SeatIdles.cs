using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a seated viking does now and then on any seat - a chair, a bench, a ship's stool or the floor - picked by
	/// its owner (see VikingPoses): a sip from a tankard within reach, a yawn, a stretch, a hand to its hair or a reach
	/// out in front of it. A viking listening in a talk only sips or touches its hair, and one speaking does none
	/// </summary>
	internal static class SeatIdles
	{
		/// <summary>
		/// What a seated viking does
		/// </summary>
		internal enum Idle
		{
			Drink,
			Yawn,
			Stretch,
			TouchHair,
			Reach
		}

		/// <summary>
		/// Seconds after sitting down before the first, and between one and the next
		/// </summary>
		internal const float FirstMin = 4f;
		internal const float FirstMax = 15f;
		internal const float GapMin = 12f;
		internal const float GapMax = 35f;

		/// <summary>
		/// How likely each is, against the others' weights
		/// </summary>
		internal const float DrinkWeight = 4f;
		internal const float YawnWeight = 1f;
		internal const float StretchWeight = 1f;
		internal const float TouchHairWeight = 1.5f;
		internal const float ReachWeight = 0.8f;

		/// <summary>
		/// Picks what a seated viking does
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <param name="canDrink">Whether there's a tankard within its reach and its right hand is free</param>
		/// <param name="listening">Whether it's listening in a talk</param>
		/// <returns>What it does</returns>
		internal static Idle Pick(float roll, bool canDrink, bool listening)
		{
			float drink = (canDrink ? DrinkWeight : 0f);
			float yawn = (listening ? 0f : YawnWeight);
			float stretch = (listening ? 0f : StretchWeight);
			float reach = (listening ? 0f : ReachWeight);
			float at = Mathf.Clamp01(roll) * (drink + yawn + stretch + TouchHairWeight + reach);
			if ((at -= drink) < 0f)
			{
				return(Idle.Drink);
			}
			if ((at -= yawn) < 0f)
			{
				return(Idle.Yawn);
			}
			if ((at -= stretch) < 0f)
			{
				return(Idle.Stretch);
			}
			if ((at -= reach) < 0f)
			{
				return(Idle.Reach);
			}
			return(Idle.TouchHair);
		}
	}
}
