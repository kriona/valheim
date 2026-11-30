using HarmonyLib;
using Kriona.Shared;

namespace ZombieApocalypse
{
	/// <summary>
	/// Has the server sweep the zombies out of a world it starts while the mod is off (see ZombieSweep)
	/// </summary>
	[HarmonyPatch(typeof(ZNet), nameof(ZNet.ServerLoadWorld))]
	[KeepPatched]
	public static class ZombieSweepLoadPatch
	{
		/// <summary>
		/// Asks for the sweep once the world's ZDOs are loaded, when the mod is off
		/// </summary>
		private static void Postfix()
		{
			if (!ModSwitch.IsOn)
			{
				ZombieSweep.Request();
			}
		}
	}
}
