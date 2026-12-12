using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Writes what kri_vv_navmesh says in the console to the log as well, so it can be copied from there
	/// </summary>
	[HarmonyPatch(typeof(Terminal), nameof(Terminal.AddString), new[] { typeof(string) })]
	public static class NavmeshConsoleLogPatch
	{
		/// <summary>
		/// Logs a line the console was given while the command runs
		/// </summary>
		/// <param name="text">The line</param>
		private static void Postfix(string text)
		{
			if (NavmeshView.Logging)
			{
				Plugin.Log.LogInfo("Navmesh: " + text);
			}
		}
	}
}
