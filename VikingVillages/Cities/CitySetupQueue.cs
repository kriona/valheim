using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Builds the cities whose maps players bought in the background, one at a time across the world, so a city is
	/// built and its vikings moved in by the time the player who bought its map gets there. Buying the map marks the
	/// city as wanted on its anchor (see CityAnchor.WantedKey), and the server runs the city's ground in the game of a
	/// player whose game is quiet (see PortalVillageQueue.Quiet), the way it runs the area around a ward (see
	/// WardSimulation), until it's built and its vikings have come. That player's game builds it a few milliseconds a
	/// frame, since none of its players is near it (see CityBuilder.Budget)
	/// </summary>
	internal static class CitySetupQueue
	{
		/// <summary>
		/// The routed RPC a player tells the server a city's map was bought by
		/// </summary>
		private const string WantRpc = "vv_CityWanted";

		/// <summary>
		/// Seconds between the server's looks at the cities wanted
		/// </summary>
		private const float CheckInterval = 1f;

		/// <summary>
		/// The most seconds the server runs a city's ground in one player's game before it gives it a rest
		/// </summary>
		private const float RunMax = 1800f;

		/// <summary>
		/// How far from a city's anchor the place a map marks can be and still be that city, in meters
		/// </summary>
		private const float AnchorMatch = 1f;

		/// <summary>
		/// On the server, the city being built in the background, whose game builds it and since when, and when it next
		/// looks at the cities wanted
		/// </summary>
		private static ZDOID current = ZDOID.None;
		private static long runner;
		private static float runSince;
		private static float nextCheck;

		/// <summary>
		/// Registers the RPC with a world's routed RPC, starting the world with no city being built
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<Vector3>(WantRpc, OnWant);
			Forget();
		}

		/// <summary>
		/// Forgets the city being built, as a world is joined or left
		/// </summary>
		public static void Forget()
		{
			current = ZDOID.None;
			runner = 0L;
			nextCheck = 0f;
		}

		/// <summary>
		/// Tells the server the cities at some places are wanted, as their map is bought, so they're built in the
		/// background (see OnWant)
		/// </summary>
		/// <param name="places">Where the map marks the cities, at their anchors</param>
		public static void Want(List<Vector3> places)
		{
			if (ZRoutedRpc.instance == null)
			{
				return;
			}
			foreach (Vector3 place in places)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), WantRpc, place);
			}
		}

		/// <summary>
		/// Notes a city as wanted on its anchor, on the server, as a player bought its map - unless it's built, or a
		/// player's game runs it already, which builds it as it is
		/// </summary>
		/// <param name="sender">The player's peer</param>
		/// <param name="place">Where the map marks the city</param>
		private static void OnWant(long sender, Vector3 place)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			ZDO anchor = CitySites.All().Find((ZDO zdo) => Utils.DistanceXZ(zdo.GetPosition(), place) <= AnchorMatch);
			if (anchor == null || CityBuilder.IsBuilt(anchor))
			{
				return;
			}
			if (anchor.HasOwner() && !anchor.IsOwner())
			{
				Plugin.Log.LogInfo("City: the map of the city at " + Coords.Of(place) + " was bought while a player's game runs it, so it's built there");
				return;
			}
			anchor.SetOwner(ZDOMan.GetSessionID());
			anchor.Set(CityAnchor.WantedKey, true);
			nextCheck = 0f;
			Plugin.Log.LogInfo("City: the map of the city at " + Coords.Of(place) + " was bought, so it's built in the background in a quiet player's game");
		}

		/// <summary>
		/// Works on the cities wanted on the server, every CheckInterval seconds - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || ZDOMan.instance == null || ZRoutedRpc.instance == null)
			{
				return;
			}
			if (!ZNet.instance.IsServer() || Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			Work();
		}

		/// <summary>
		/// Works on the cities wanted, on the server - keeping the one being built running in its player's game until
		/// it's built and its vikings have come (see Done), its player leaves or it has run RunMax seconds, then starting
		/// on the next one not built that no other player's game runs, in the game of a player whose game is quiet and
		/// isn't setting up a portal's village (see PortalVillageQueue.QuietPlayer). A wanted city the server's look
		/// through the world hasn't found yet waits until it has (see WardSimulation.CityAnchors)
		/// </summary>
		private static void Work()
		{
			if (current != ZDOID.None)
			{
				ZDO running = ZDOMan.instance.GetZDO(current);
				if (running == null)
				{
					Stop();
					return;
				}
				string where = "the city at " + Coords.Of(running.GetPosition());
				if (Done(running))
				{
					Plugin.Log.LogInfo("City: " + where + " is built and its vikings have come, " + (Time.time - runSince).ToString("F0") + "s after its ground started running in the background");
					Stop();
				}
				else if (!Connected(runner))
				{
					Plugin.Log.LogInfo("City: the player whose game was building " + where + " in the background left, so it waits for another quiet game");
					Stop();
				}
				else if (Time.time - runSince >= RunMax)
				{
					Plugin.Log.LogWarning("City: " + where + " wasn't built after " + RunMax.ToString("F0") + "s of running its ground in the background, so it waits for another quiet game to carry on");
					Stop();
				}
				return;
			}
			ZDO next = WardSimulation.CityAnchors().Find((ZDO anchor) => anchor.GetBool(CityAnchor.WantedKey) && !Done(anchor) && (!anchor.HasOwner() || anchor.IsOwner()));
			if (next == null)
			{
				return;
			}
			long session = PortalVillageQueue.QuietPlayer(0L, (long player) => PortalVillageQueue.RunningFor(player).Count == 0);
			if (session == 0L)
			{
				return;
			}
			current = next.m_uid;
			runner = session;
			runSince = Time.time;
			Plugin.Log.LogInfo("City: started building the city at " + Coords.Of(next.GetPosition()) + " in the background, running its ground in the game of a quiet player");
		}

		/// <summary>
		/// Stops building the city in the background
		/// </summary>
		private static void Stop()
		{
			current = ZDOID.None;
			runner = 0L;
		}

		/// <summary>
		/// Checks whether a city is built and every viking it starts with has come
		/// </summary>
		/// <param name="anchor">Its anchor's ZDO</param>
		/// <returns>True when it is</returns>
		private static bool Done(ZDO anchor)
		{
			return(CityBuilder.IsBuilt(anchor) && anchor.GetBool(VillageRespawn.PopulatedKey));
		}

		/// <summary>
		/// Checks whether a player is in the world on the server - the host's own game or a peer connected
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <returns>True when they are</returns>
		private static bool Connected(long session)
		{
			return((!ZNet.instance.IsDedicated() && session == ZDOMan.GetSessionID()) || ZNet.instance.GetPeer(session) != null);
		}

		/// <summary>
		/// Lists the cities a player's game runs the ground of on the server's behalf, to build them in the background
		/// (see WardSimulation)
		/// </summary>
		/// <param name="session">The player's session</param>
		/// <returns>Where their anchors stand, none when the player runs none</returns>
		internal static List<Vector3> RunningFor(long session)
		{
			List<Vector3> cities = new List<Vector3>();
			if (current == ZDOID.None || runner != session)
			{
				return(cities);
			}
			ZDO anchor = ZDOMan.instance.GetZDO(current);
			if (anchor != null)
			{
				cities.Add(anchor.GetPosition());
			}
			return(cities);
		}
	}
}
