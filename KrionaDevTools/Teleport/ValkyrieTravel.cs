using System;
using Kriona.Vikings;

namespace KrionaDevTools
{
	/// <summary>
	/// Asks Flight of the Valkyrie, through its Link class, whether the local player can fast travel on a
	/// valkyrie now, which the debug mode teleport leaves them on. With the mod missing or turned off, they never can
	/// </summary>
	internal static class ValkyrieTravel
	{
		private static readonly ModLink link = new ModLink("kriona.FlightOfTheValkyrie", "FlightOfTheValkyrie.Link");

		/// <summary>
		/// Checks whether the local player is on a flying valkyrie they can fast travel on
		/// </summary>
		/// <returns>True when they are</returns>
		public static bool CanTravel()
		{
			Func<bool> can = link.Get<Func<bool>>("CanFastTravel");
			return(can != null && can());
		}
	}
}
