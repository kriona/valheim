namespace VikingVillages
{
	/// <summary>
	/// What debug mode shows of a chest - what a city's chest is for (see CityStock) and why a viking couldn't get to it
	/// lately (see ChestMisses) - for its hover and for copying it (see DebugCopy)
	/// </summary>
	internal static class ChestDebug
	{
		/// <summary>
		/// Describes what debug mode shows of a chest, as rich text
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="width">How many characters a line of why it was missed runs to before it wraps</param>
		/// <returns>The lines, or null when there's nothing to show</returns>
		internal static string Lines(Container chest, int width)
		{
			if (chest == null)
			{
				return(null);
			}
			ZDO zdo = ((chest.m_nview != null && chest.m_nview.IsValid()) ? chest.m_nview.GetZDO() : null);
			string lines = ((zdo != null) ? zdo.GetString(CityStock.RoleKey) : "");
			CityChests.Kept[] keeps = ((lines.Length > 0) ? CityChests.KeepsOf(chest) : null);
			if (keeps != null)
			{
				lines += "\n" + CityChests.Describe(keeps, chest);
			}
			string missed = ChestMisses.HoverLines(chest, width);
			if (missed != null)
			{
				lines = ((lines.Length > 0) ? lines + "\n" + missed : missed);
			}
			return((lines.Length > 0) ? lines : null);
		}
	}
}
