using UnityEngine;

namespace TorchChores.Fuel
{
	/// <summary>
	/// Works out how much fuel a fire takes
	/// </summary>
	internal static class FuelMath
	{
		/// <summary>
		/// How many whole pieces of fuel fit in a fire, never more than it holds - the fire clamps its fuel to the most it
		/// holds, so a piece that only partly fit would be lost
		/// </summary>
		/// <param name="fuel">The fuel in the fire</param>
		/// <param name="maxFuel">The most fuel the fire holds</param>
		/// <returns>The number of pieces, 0 when not even one fits</returns>
		public static int Space(float fuel, float maxFuel)
		{
			return(Mathf.Max(0, Mathf.FloorToInt(maxFuel - Mathf.Max(0f, fuel))));
		}
	}
}
