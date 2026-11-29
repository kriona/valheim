using BepInEx.Bootstrap;

namespace VikingVillages
{
	/// <summary>
	/// Shows a village's stock the way Chest Peek shows a chest's contents - with it installed, the stock's window has a
	/// list beside it of everything in the village's chests, stacks of the same item added together (see
	/// VillageStockSummary)
	/// </summary>
	internal static class ChestPeek
	{
		/// <summary>
		/// Chest Peek's GUID
		/// </summary>
		private const string Guid = "kriona.ChestPeek";

		/// <summary>
		/// Whether Chest Peek has been looked for, and whether it's installed
		/// </summary>
		private static bool looked;
		private static bool installed;

		/// <summary>
		/// Checks whether Chest Peek is installed, looking for it the first time
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool Installed()
		{
			if (!looked)
			{
				looked = true;
				installed = (Chainloader.PluginInfos.TryGetValue(Guid, out BepInEx.PluginInfo info) && info.Instance != null);
				Plugin.Log.LogInfo("A village's stock " + (installed ? "lists its totals beside it, as Chest Peek is installed" : "shows no totals beside it, as Chest Peek isn't installed"));
			}
			return(installed);
		}
	}
}
