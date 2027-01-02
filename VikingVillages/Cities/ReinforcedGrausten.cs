namespace VikingVillages
{
	/// <summary>
	/// The reinforced grausten charred fortresses are built of, which an Ashlands city's walls are made of too (see
	/// ASHLANDS_CITIES.md's The Walls) - the game's 2 meter wall with its corners, edges and tops. None of them is a
	/// building piece to the game
	/// </summary>
	internal static class ReinforcedGrausten
	{
		/// <summary>
		/// The plain wall's prefab name, which those of its corners, edges and tops start with
		/// </summary>
		internal const string Wall = "Ashlands_Wall_2x2";

		/// <summary>
		/// Checks whether a prefab is reinforced grausten
		/// </summary>
		/// <param name="prefab">The prefab's name, or null</param>
		/// <returns>True for the wall, its corners, edges and tops</returns>
		internal static bool Is(string prefab)
		{
			return(prefab != null && (prefab == Wall || prefab.StartsWith(Wall + "_", System.StringComparison.Ordinal)));
		}
	}
}
