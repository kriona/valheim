using System;
using Kriona.Vikings;

namespace KrionaDevTools
{
	/// <summary>
	/// Asks Flight of the Valkyrie, through its Link class, whether Ctrl + middle-click is its fast travel now, which
	/// wins over the debug mode teleport. With the mod missing or turned off, it never is
	/// </summary>
	internal static class ValkyrieTravel
	{
		private static readonly ModLink link = new ModLink("kriona.FlightOfTheValkyrie", "FlightOfTheValkyrie.Link");

		/// <summary>
		/// Checks whether the local player is on a flying valkyrie they can fast travel on
		/// </summary>
		/// <returns>True when they are</returns>
		public static bool TakesClick()
		{
			Func<bool> can = link.Get<Func<bool>>("CanFastTravel");
			return(can != null && can());
		}
	}
}
