using BepInEx.Bootstrap;

namespace VikingVillages
{
	/// <summary>
	/// Has vikings fill what they fuel and feed the way a player with Quick Fill does - with it installed, each time
	/// they reach in they put in all they carry that fits, rather than one at a time, the way the game has a player
	/// do: the fuel on a fire or light, and the fuel and then the ore of a smelter, kiln or the like
	/// </summary>
	internal static class QuickFill
	{
		/// <summary>
		/// Quick Fill's GUID
		/// </summary>
		private const string Guid = "kriona.QuickFill";

		/// <summary>
		/// Whether Quick Fill has been looked for, and whether it's installed
		/// </summary>
		private static bool looked;
		private static bool installed;

		/// <summary>
		/// Checks whether Quick Fill is installed, looking for it the first time
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool Installed()
		{
			if (!looked)
			{
				looked = true;
				installed = (Chainloader.PluginInfos.TryGetValue(Guid, out BepInEx.PluginInfo info) && info.Instance != null);
				Plugin.Log.LogInfo("Vikings fill what they fuel and feed " + (installed ? "in one go, as Quick Fill is installed" : "one at a time, as Quick Fill isn't installed"));
			}
			return(installed);
		}

		/// <summary>
		/// Works out how many items a viking puts in each time it reaches in
		/// </summary>
		/// <param name="carried">How many it carries</param>
		/// <param name="room">How many more fit, or are still wanted</param>
		/// <param name="quickFill">Whether Quick Fill is installed</param>
		/// <returns>How many it puts in - all that fit with Quick Fill, or else one, and none when it carries none or
		/// none fit</returns>
		internal static int PerReach(int carried, int room, bool quickFill)
		{
			int most = System.Math.Min(carried, room);
			if (most <= 0)
			{
				return(0);
			}
			return((quickFill ? most : 1));
		}
	}
}
