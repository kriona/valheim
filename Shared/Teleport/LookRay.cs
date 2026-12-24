using System;
using UnityEngine;

namespace Kriona.Teleport
{
	/// <summary>
	/// Finds where a look meets ground too far off to be loaded, whose height is known only by asking for it a spot at a
	/// time, and where it meets the sea
	/// </summary>
	internal static class LookRay
	{
		/// <summary>
		/// The shortest step along the look, in meters, and how much longer the steps get for each meter out
		/// </summary>
		private const float ShortStep = 2f;
		private const float StepGrowth = 0.01f;

		/// <summary>
		/// How many times the step that goes under the ground is halved to find where it does
		/// </summary>
		private const int Halvings = 12;

		/// <summary>
		/// Finds how far along a look it first goes under the ground
		/// </summary>
		/// <param name="from">Where it starts</param>
		/// <param name="direction">The way it goes, a meter long</param>
		/// <param name="reach">How far along it to look, in meters</param>
		/// <param name="heightAt">Gets the ground's height at a spot, or NaN to pass over it</param>
		/// <returns>How far along it is, in meters, or infinity when it never does</returns>
		internal static float GroundDistance(Vector3 from, Vector3 direction, float reach, Func<Vector3, float> heightAt)
		{
			float above = 0f;
			float distance = 0f;
			while (distance < reach)
			{
				distance = Mathf.Min(reach, distance + Mathf.Max(ShortStep, distance * StepGrowth));
				if (!IsUnder(from + direction * distance, heightAt))
				{
					above = distance;
					continue;
				}
				float under = distance;
				for (int i = 0; i < Halvings; i++)
				{
					float middle = (above + under) / 2f;
					if (IsUnder(from + direction * middle, heightAt))
					{
						under = middle;
					}
					else
					{
						above = middle;
					}
				}
				return(under);
			}
			return(float.PositiveInfinity);
		}

		/// <summary>
		/// Finds how far along a look it meets the sea from above
		/// </summary>
		/// <param name="from">Where it starts</param>
		/// <param name="direction">The way it goes, a meter long</param>
		/// <param name="level">The sea's height</param>
		/// <returns>How far along it is, in meters, or infinity when it starts under the sea or never comes down to it</returns>
		internal static float SeaDistance(Vector3 from, Vector3 direction, float level)
		{
			if (from.y <= level || direction.y >= 0f)
			{
				return(float.PositiveInfinity);
			}
			return((from.y - level) / -direction.y);
		}

		/// <summary>
		/// Checks whether a spot is under the ground
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="heightAt">Gets the ground's height at a spot, or NaN to pass over it</param>
		/// <returns>True when it is, false where the ground is passed over</returns>
		private static bool IsUnder(Vector3 spot, Func<Vector3, float> heightAt)
		{
			return(spot.y < heightAt(spot));
		}
	}
}
