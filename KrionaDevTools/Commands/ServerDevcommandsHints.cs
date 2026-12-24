using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace KrionaDevTools
{
	/// <summary>
	/// Has Server Devcommands list the words of a game command this mod adds words to as you type it. It has hints of its
	/// own for the game's commands, which show "Too many parameters!" for a word the game's command doesn't take
	/// </summary>
	/// <remarks>
	/// Server Devcommands isn't referenced - it's reached by reflection, and with it missing this does nothing
	/// </remarks>
	internal static class ServerDevcommandsHints
	{
		/// <summary>
		/// Server Devcommands' GUID, its class that keeps the hints, and its method that has a command's hints come from
		/// the command's own list of words
		/// </summary>
		private const string Guid = "server_devcommands";
		private const string HintsClass = "ServerDevcommands.AutoComplete";
		private const string UseOwnWords = "RegisterDefault";

		/// <summary>
		/// Has a command's hints come from its own list of words. It has to run after Server Devcommands sets up its
		/// hints, which its patch of Terminal.InitTerminal does at a higher priority than this mod's
		/// </summary>
		/// <param name="command">The command, which must have a list of words</param>
		internal static void UseWordsOf(string command)
		{
			if (!Chainloader.PluginInfos.TryGetValue(Guid, out PluginInfo info) || info.Instance == null)
			{
				return;
			}
			System.Type hints = info.Instance.GetType().Assembly.GetType(HintsClass);
			MethodInfo useOwnWords = ((hints != null) ? AccessTools.Method(hints, UseOwnWords, new[] { typeof(string) }) : null);
			if (useOwnWords == null)
			{
				Plugin.Log.LogWarning("Server Devcommands' hints weren't found - it may show an error as you type " + command + "'s words, which still work");
				return;
			}
			try
			{
				useOwnWords.Invoke(null, new object[] { command });
			}
			catch (TargetInvocationException exception)
			{
				Plugin.Log.LogWarning("Server Devcommands didn't take " + command + "'s words for its hints: " + exception.InnerException);
			}
		}
	}
}
