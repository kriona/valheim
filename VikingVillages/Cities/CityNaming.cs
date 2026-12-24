using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Names the world's cities on the server as soon as the names are known, long before they're built - only the server
	/// knows every city, which settling their colors as they're named needs (see CityColors.Named), and a city's build
	/// waits for its name, so it's built in its colors (see CityBuilder)
	/// </summary>
	internal static class CityNaming
	{
		/// <summary>
		/// Seconds between looks for cities with no name
		/// </summary>
		private const float CheckInterval = 5f;

		private static float nextCheck;

		/// <summary>
		/// Names the cities with no name yet whose anchors no other game has, every CheckInterval seconds on the server -
		/// call it from the plugin's Update. A city the server's look through the world hasn't found yet waits until it
		/// has (see WardSimulation.CityAnchors)
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || !ServerCheck.Active || Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			if (!VillagePlannedNames.Ready || !VillageNameList.Ready)
			{
				return;
			}
			foreach (ZDO anchor in WardSimulation.CityAnchors())
			{
				if (VillageNames.EverNamed(anchor) || (anchor.HasOwner() && !anchor.IsOwner()))
				{
					continue;
				}
				anchor.SetOwner(ZDOMan.GetSessionID());
				VillageNames.TryAutoName(anchor, anchor.GetPosition());
			}
		}
	}
}
