using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;

namespace ChestPeek
{
	/// <summary>
	/// Asks Viking Villages, when it's installed, whether its vikings couldn't get to a chest lately, through its Link
	/// class's ChestMissedLately - found by reflection, so Chest Peek runs the same without it or with a version that
	/// doesn't have it
	/// </summary>
	internal static class VillageReach
	{
		private const string Guid = "kriona.VikingVillages";
		private const string LinkType = "VikingVillages.Link";
		private const string MethodName = "ChestMissedLately";

		/// <summary>
		/// Whether Viking Villages has been looked for, and its ChestMissedLately, or null without it
		/// </summary>
		private static bool looked;
		private static Func<Container, bool> missed;

		/// <summary>
		/// Whether Viking Villages can say which chests its vikings couldn't get to
		/// </summary>
		/// <returns>True when it can</returns>
		public static bool Available()
		{
			Find();
			return(missed != null);
		}

		/// <summary>
		/// Checks whether a viking couldn't get to a chest lately
		/// </summary>
		/// <param name="container">The chest</param>
		/// <returns>True when one couldn't, false when none missed it or Viking Villages can't say</returns>
		public static bool Missed(Container container)
		{
			Find();
			return(missed != null && missed(container));
		}

		/// <summary>
		/// Looks for Viking Villages' ChestMissedLately the first time it's asked for once a world is loaded, when every
		/// plugin has loaded
		/// </summary>
		private static void Find()
		{
			if (looked || ZNet.instance == null)
			{
				return;
			}
			looked = true;
			if (!Chainloader.PluginInfos.TryGetValue(Guid, out PluginInfo info) || info.Instance == null)
			{
				return;
			}
			Type link = info.Instance.GetType().Assembly.GetType(LinkType);
			MethodInfo method = link?.GetMethod(MethodName, BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Container) }, null);
			if (method != null && method.ReturnType == typeof(bool))
			{
				missed = (Func<Container, bool>)Delegate.CreateDelegate(typeof(Func<Container, bool>), method, false);
			}
		}
	}
}
