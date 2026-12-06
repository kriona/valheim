using System.Collections.Generic;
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
		/// The routed RPCs a player tells the server a city's map was bought by, and that their game is quiet by
		/// </summary>
		private const string WantRpc = "kri_vv_CityWanted";
		private const string QuietRpc = "kri_vv_CityQuiet";

		/// <summary>
		/// Seconds between a player's games telling the server it's quiet, and between the server's looks at the cities
		/// wanted
		/// </summary>
		private const float QuietInterval = 5f;
		private const float CheckInterval = 1f;

		/// <summary>
		/// How long after a player's game last said it was quiet the server still starts a city in it, and the most
		/// seconds it runs a city's ground in one player's game before it gives it a rest, in seconds
		/// </summary>
		private const float QuietAge = QuietInterval * 2f + CheckInterval;
		private const float RunMax = 1800f;

		/// <summary>
		/// How far from a city's anchor the place a map marks can be and still be that city, in meters
		/// </summary>
		private const float AnchorMatch = 1f;

		/// <summary>
		/// On the server, when each player's game last said it was quiet, by their session, the city being built in the
		/// background, whose game builds it and since when, and when it next looks at the cities wanted - and on a
		/// player's game, when it next says it's quiet
		/// </summary>
		private static readonly Dictionary<long, float> quietAt = new Dictionary<long, float>();
		private static ZDOID current = ZDOID.None;
		private static long runner;
		private static float runSince;
		private static float nextCheck;
		private static float nextQuiet;

		/// <summary>
		/// Registers the RPCs with a world's routed RPC, starting the world with no city being built
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<Vector3>(WantRpc, OnWant);
			ZRoutedRpc.instance.Register(QuietRpc, OnQuiet);
			Forget();
		}

		/// <summary>
		/// Forgets the city being built and the players' quiet games, as a world is joined or left
		/// </summary>
		public static void Forget()
		{
			quietAt.Clear();
			current = ZDOID.None;
			runner = 0L;
			nextCheck = 0f;
			nextQuiet = 0f;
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
				Plugin.Log.LogInfo("City: the map of the city at " + place.ToString("F0") + " was bought while a player's game runs it, so it's built there");
				return;
			}
			anchor.SetOwner(ZDOMan.GetSessionID());
			anchor.Set(CityAnchor.WantedKey, true);
			nextCheck = 0f;
			Plugin.Log.LogInfo("City: the map of the city at " + place.ToString("F0") + " was bought, so it's built in the background in a quiet player's game");
		}

		/// <summary>
		/// Notes that a player's game is quiet, on the server
		/// </summary>
		/// <param name="sender">The player's peer</param>
		private static void OnQuiet(long sender)
		{
			if (ZNet.instance != null && ZNet.instance.IsServer())
			{
				quietAt[sender] = Time.time;
			}
		}

		/// <summary>
		/// Tells the server every QuietInterval seconds while this game is quiet, and on the server, every CheckInterval
		/// seconds, works on the cities wanted - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || ZDOMan.instance == null || ZRoutedRpc.instance == null)
			{
				return;
			}
			if (PortalVillageQueue.Quiet && Time.time >= nextQuiet)
			{
				nextQuiet = Time.time + QuietInterval;
				if (ZNet.instance.IsServer())
				{
					quietAt[ZDOMan.GetSessionID()] = Time.time;
				}
				else
				{
					ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), QuietRpc);
				}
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
		/// on the next one not built that no other player's game runs, in the game of a player whose game said it was
		/// quiet within QuietAge and isn't setting up a portal's village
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
				string where = "the city at " + running.GetPosition().ToString("F0");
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
			ZDO next = CitySites.All().Find((ZDO anchor) => anchor.GetBool(CityAnchor.WantedKey) && !Done(anchor) && (!anchor.HasOwner() || anchor.IsOwner()));
			if (next == null)
			{
				return;
			}
			long session = QuietPlayer();
			if (session == 0L)
			{
				return;
			}
			current = next.m_uid;
			runner = session;
			runSince = Time.time;
			Plugin.Log.LogInfo("City: started building the city at " + next.GetPosition().ToString("F0") + " in the background, running its ground in the game of a quiet player");
		}

		/// <summary>
		/// Finds a player whose game said it was quiet within QuietAge, who's still in the world and isn't setting up a
		/// portal's village (see PortalVillageQueue.RunningFor)
		/// </summary>
		/// <returns>Their session, or 0 when there's none</returns>
		private static long QuietPlayer()
		{
			foreach (KeyValuePair<long, float> quiet in quietAt)
			{
				if (Time.time - quiet.Value <= QuietAge && Connected(quiet.Key) && PortalVillageQueue.RunningFor(quiet.Key).Count == 0)
				{
					return(quiet.Key);
				}
			}
			return(0L);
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
