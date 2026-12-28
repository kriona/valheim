using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Checks the ground a harbor's stairs come down on - the strip running inland from their foot, which has to be
	/// flat enough to walk, so they never lead into a cliff
	/// </summary>
	internal static class HarborLanding
	{
		/// <summary>
		/// How far inland from the stairs' foot the strip runs, how far either side of their middle, and how far apart its
		/// ground is checked, in meters. The Gate's three stairs are 6 meters wide side by side
		/// </summary>
		internal const float Inland = 16f;
		internal const float HalfWidth = 4f;
		private const float Step = 2f;

		/// <summary>
		/// The steepest the strip climbs or drops from one point checked to the next, as meters of height for each meter
		/// along - as steep as a city's banks (see CityPlan.BankRun). A player slides from 38 degrees, about 0.78
		/// </summary>
		internal const float Steepest = 0.5f;

		/// <summary>
		/// How much more two heights can differ, in meters, since the stairs are just as steep
		/// </summary>
		private const float Slack = 0.01f;

		/// <summary>
		/// Works out how much the strip rises and falls. The step off the last stair counts toward what can be walked, so
		/// stairs that end inside a bank or a cliff, with flat ground on top, don't pass
		/// </summary>
		/// <param name="ground">Gives the ground's height at a spot, or null where it isn't known</param>
		/// <param name="foot">The middle of the last stair's foot, at its height</param>
		/// <param name="inland">The way the stairs come down, level and 1 long</param>
		/// <param name="lowest">The lowest the ground can be</param>
		/// <returns>How much, in meters, infinite when any of it is too steep, too low or not known</returns>
		internal static float Rise(System.Func<Vector3, float?> ground, Vector3 foot, Vector3 inland, float lowest)
		{
			Vector3 side = new Vector3(inland.z, 0f, -inland.x);
			int rows = Mathf.RoundToInt(Inland / Step) + 1;
			int columns = Mathf.RoundToInt(HalfWidth * 2f / Step) + 1;
			float[] last = new float[columns];
			float low = float.PositiveInfinity;
			float high = float.NegativeInfinity;
			// The two rows before the first are the last stair's start and middle, which stand over any lower ground there
			for (int row = -2; row < rows; row++)
			{
				float along = ((row < 0) ? row * HarborStairs.HalfRun : row * Step);
				float stair = foot.y - along * HarborStairs.Drop / HarborStairs.Run;
				float most = Steepest * ((row <= 0) ? HarborStairs.HalfRun : Step) + Slack;
				for (int column = 0; column < columns; column++)
				{
					float? found = ground(foot + inland * along + side * (column * Step - HalfWidth));
					if (found == null || (row >= 0 && found.Value < lowest))
					{
						return(float.PositiveInfinity);
					}
					float height = ((row < 0) ? Mathf.Max(found.Value, stair) : found.Value);
					bool steep = (row > -2 && Mathf.Abs(height - last[column]) > most) || (column > 0 && Mathf.Abs(height - last[column - 1]) > Steepest * Step + Slack);
					if (steep)
					{
						return(float.PositiveInfinity);
					}
					last[column] = height;
					if (row >= 0)
					{
						low = Mathf.Min(low, height);
						high = Mathf.Max(high, height);
					}
				}
			}
			return(high - low);
		}
	}
}
