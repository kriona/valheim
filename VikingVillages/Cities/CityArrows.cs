namespace VikingVillages
{
	/// <summary>
	/// The arrows a city's Smith crafts for the barracks (see CITIES.md's Smith) - any its barracks' arrow chests keep,
	/// the good arrows and the practice arrows
	/// </summary>
	internal static class CityArrows
	{
		/// <summary>
		/// Arrows whose ammo type is the one the Smith crafts
		/// </summary>
		internal const string AmmoSample = "ArrowWood";

		/// <summary>
		/// The barracks' chests of arrows, by their roles' names - the good arrows, then the practice arrows
		/// </summary>
		internal static readonly string[] Chests = { CityDesigns.BarracksName + ":1", CityDesigns.BarracksName + ":2" };

		/// <summary>
		/// Finds the barracks' chest that keeps some arrows
		/// </summary>
		/// <param name="prefab">The arrows' prefab name</param>
		/// <returns>The chest's role's name, or null when no barracks chest keeps them</returns>
		internal static string ChestFor(string prefab)
		{
			CityChests.Facts facts = new CityChests.Facts { Prefab = prefab, MaxStack = 100 };
			foreach (string role in Chests)
			{
				CityChests.Kept[] keeps = CityChests.RoleFrom(role);
				if (keeps != null && CityChests.KeptBy(keeps, facts) != null)
				{
					return(role);
				}
			}
			return(null);
		}
	}
}
