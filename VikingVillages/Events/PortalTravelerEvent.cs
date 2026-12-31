using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Portal Traveler event - every CooldownDays days, a Viking from the village or city on the other side of a
	/// village's portal comes through it in the morning, when that's in a harder biome, and goes home through it in the
	/// evening (see Traveler and EVENTS.md)
	/// </summary>
	/// <remarks>
	/// Its rolls and cooldown are kept apart from the Traveling Viking's, so neither changes when the other comes
	/// </remarks>
	internal static class PortalTravelerEvent
	{
		/// <summary>
		/// The event's ID, for the console
		/// </summary>
		internal const string Id = "portaltraveler";

		/// <summary>
		/// The chance it happens on a day it's off its cooldown, and how many days its cooldown lasts
		/// </summary>
		internal const float Chance = 1f;
		internal const int CooldownDays = 3;

		/// <summary>
		/// The time of day the traveler arrives within - 7 to 10 in the morning, once the village is up
		/// </summary>
		internal const float ArriveFrom = 7f / 24f;
		internal const float ArriveUntil = 10f / 24f;

		/// <summary>
		/// The time of day the traveler leaves within - from dusk, as the village gathers at the fire, to nightfall - and
		/// how many game hours one sent late from the console stays at least
		/// </summary>
		internal const float LeaveFrom = VillageLife.DuskStart;
		internal const float LeaveUntil = 0.75f;
		internal const float StayAtLeastHours = 3f;

		/// <summary>
		/// The event, for villages with a portal to a harder biome
		/// </summary>
		public static readonly VillageEvent Event = new VillageEvent(Id, "Portal Traveler", Chance, CooldownDays, VikingGear.IndexOf(Heightmap.Biome.Meadows), VikingGear.IndexOf(Heightmap.Biome.DeepNorth), ArriveFrom, ArriveUntil, null, (Village village) => Send(village, false))
		{
			Where = (Village village) => VillagePortals.HarderBiome(village) >= 0
		};

		/// <summary>
		/// Sends a traveler out of a village's portal, from the village or city on its other side, to stay until the
		/// evening
		/// </summary>
		/// <param name="village">The village, run by this client</param>
		/// <param name="now">Whether it comes whatever is in front of the portal, sent from the console</param>
		/// <returns>False when none could come yet - with the portal down or not joined, the other village gone or not yet
		/// heard about from the server, a raid on, or an enemy by the portal</returns>
		internal static bool Send(Village village, bool now)
		{
			int origin = VillagePortals.HarderBiome(village);
			if (origin < 0 || ZNetScene.instance == null || ZNet.instance == null || EnvMan.instance == null)
			{
				return(false);
			}
			if (!VillagePortals.Linked(village, out string home, out Heightmap.Biome _) || !VillagePortals.JoinedPortal(village, out Vector3 spot))
			{
				if (TestLog.On)
				{
					Plugin.Log.LogInfo("A traveler can't come through the portal of " + VillageNames.Get(village) + " yet - it isn't joined, or the village on its other side isn't known to be up");
				}
				return(false);
			}
			if (VillageRaids.On(village))
			{
				return(false);
			}
			if (!now && !VillageRespawn.ClearToComeInside(village, spot, out string blocked))
			{
				if (TestLog.On)
				{
					Plugin.Log.LogInfo("A traveler can't come through the portal of " + VillageNames.Get(village) + " yet - " + blocked);
				}
				return(false);
			}
			GameObject prefab = ZNetScene.instance.GetPrefab(VikingCore.PCPrefabHash);
			if (prefab == null)
			{
				return(false);
			}
			double leaveAt = EventRules.LeaveAt(ZNet.instance.GetTimeSeconds(), EnvMan.instance.m_dayLengthSec, Random.Range(LeaveFrom, LeaveUntil), StayAtLeastHours);
			TravelerEvent.Spawn(village, prefab, spot, origin, (long)(leaveAt * System.TimeSpan.TicksPerSecond), home, home, spot, false);
			TestLog.Count("Events", "Portal Traveler");
			Plugin.Log.LogInfo("A traveler from " + Traveler.HomeName(origin) + " came to " + VillageNames.Get(village) + " at " + Coords.Of(spot) + ", through the portal from " + home + ", until the evening");
			return(true);
		}
	}
}
