using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Valkyries Drake Raid Assist event, a world event run by the server - each drake raid rolls for it once as it
	/// starts, and once it comes up, 2 PC Vikings of the Mistlands fly in on valkyries to fight it (see ValkyrieRaidLaunch,
	/// ValkyrieRaidWing and EVENTS.md). It only happens with Flight of the Valkyrie installed and on, on the server and on
	/// the player's game
	/// </summary>
	/// <remarks>
	/// A drake raid is one whose creatures are drakes. The server asks the game of a player in the raid to send the
	/// valkyries, each player in it in turn until one does. The raid it rolled for is kept in a record of its own, since
	/// the game saves a raid with the world, so a raid that carries on after the world is loaded again isn't rolled for
	/// twice
	/// </remarks>
	internal static class ValkyrieRaidEvent
	{
		/// <summary>
		/// The event's ID, for the console, and its name
		/// </summary>
		internal const string Id = "drakeassist";
		internal const string Name = "Valkyries Drake Raid Assist";

		/// <summary>
		/// What the server has done about the raid it rolled for - the valkyries don't come, wait to be sent, or were sent
		/// </summary>
		private enum State
		{
			None = 0,
			Waiting = 1,
			Sent = 2
		}

		/// <summary>
		/// The creature a drake raid sends
		/// </summary>
		private const string DrakePrefab = "Hatchling";

		/// <summary>
		/// The routed RPCs - the server asking a player's game to send the valkyries, the game's answer, a player's game
		/// asking for them from the console, and asking what's happening, with the server's answer
		/// </summary>
		private const string SendRpc = Plugin.PluginGuid + ".ValkyrieRaidSend";
		private const string AnswerRpc = Plugin.PluginGuid + ".ValkyrieRaidAnswer";
		private const string ForceRpc = Plugin.PluginGuid + ".ValkyrieRaidForce";
		private const string AskRpc = Plugin.PluginGuid + ".ValkyrieRaidAsk";
		private const string ToldRpc = Plugin.PluginGuid + ".ValkyrieRaidTold";

		/// <summary>
		/// The record the event's state is kept in, out of the world where nothing loads it
		/// </summary>
		private const string RecordPrefab = "kriona.VikingVillages.valkyrieRaidRecord";
		private static readonly Vector3 RecordPosition = new Vector3(-15000f, -1000f, -15500f);

		/// <summary>
		/// On the record, the raid last rolled for - its name and middle - and what was done about it (see State)
		/// </summary>
		private static readonly int RaidKey = "kriona.VikingVillages.valkyrieRaidRolledName".GetStableHashCode();
		private static readonly int MiddleKey = "kriona.VikingVillages.valkyrieRaidRolledMiddle".GetStableHashCode();
		private static readonly int StateKey = "kriona.VikingVillages.valkyrieRaidState".GetStableHashCode();

		/// <summary>
		/// How often the server looks at the event, how long it waits for a player's game to answer before it asks again,
		/// and how long after one couldn't send them it asks again, in seconds
		/// </summary>
		private const float CheckInterval = 2f;
		private const float AnswerWait = 60f;
		private const float FailedWait = 30f;

		/// <summary>
		/// How high a player can be and still be in a raid, as the game judges it (see RandEventSystem.IsInsideRandomEventArea)
		/// </summary>
		private const float RaidTop = 3000f;

		/// <summary>
		/// The server's record, when it next looks, the token it asked a player's game with and when, the soonest it asks
		/// again, the player it asked last, so the next ask goes to the next player, and the game that asked for the
		/// valkyries from the console, or 0 for none
		/// </summary>
		private static ZDO record;
		private static float nextCheck;
		private static long askedToken;
		private static float askedAt;
		private static float nextAsk;
		private static int askTurn;
		private static long forcedPeer;

		/// <summary>
		/// Registers the RPCs with a world's routed RPC, forgetting the last world's state
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<long, string, Vector3, float>(SendRpc, ValkyrieRaidLaunch.OnSend);
			ZRoutedRpc.instance.Register<long, bool>(AnswerRpc, OnAnswer);
			ZRoutedRpc.instance.Register(ForceRpc, OnForce);
			ZRoutedRpc.instance.Register(AskRpc, OnAsk);
			ZRoutedRpc.instance.Register<string>(ToldRpc, OnTold);
			record = null;
			nextCheck = 0f;
			askedToken = 0L;
			nextAsk = 0f;
			askTurn = 0;
			forcedPeer = 0L;
		}

		/// <summary>
		/// Looks at the event on the server every CheckInterval seconds - rolling for a drake raid as it starts, and while
		/// its valkyries wait to be sent, asking a player in the raid to send them - and flies the valkyries this client
		/// owns - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			ValkyrieRaidWing.Update();
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || ZRoutedRpc.instance == null || Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			if ((Game.instance != null && Game.instance.IsShuttingDown()) || !ValkyrieFlightEvent.Available())
			{
				return;
			}
			RandomEvent raid = Current();
			if (raid == null)
			{
				askedToken = 0L;
				forcedPeer = 0L;
				return;
			}
			if (record == null)
			{
				if (!ZNet.instance.IsDedicated() && Player.m_localPlayer == null)
				{
					return;
				}
				Load();
			}
			if (!ValkyrieRaidRules.SameRaid(raid.m_name, raid.m_pos, record.GetString(RaidKey, ""), record.GetVec3(MiddleKey, Vector3.zero)))
			{
				Roll(raid);
			}
			if ((State)record.GetInt(StateKey) != State.Waiting)
			{
				return;
			}
			if (askedToken != 0L)
			{
				if (Time.time - askedAt < AnswerWait)
				{
					return;
				}
				Plugin.Log.LogWarning(Name + ": the game asked to send the valkyries gave no answer in " + AnswerWait.ToString("F0") + "s, so it's asked again");
				askedToken = 0L;
			}
			if (Time.time >= nextAsk && FindPlayer(raid, out long peer, out string name))
			{
				Ask(peer, name, raid);
			}
		}

		/// <summary>
		/// Finds the drake raid the world is running, on the server
		/// </summary>
		/// <returns>The raid, or null when none is on</returns>
		private static RandomEvent Current()
		{
			RandomEvent raid = ((RandEventSystem.instance != null) ? RandEventSystem.instance.GetCurrentRandomEvent() : null);
			return((raid != null && IsDrakeRaid(raid)) ? raid : null);
		}

		/// <summary>
		/// Checks whether a raid is a drake raid - one that sends drakes
		/// </summary>
		/// <param name="raid">The raid</param>
		/// <returns>True when it is</returns>
		private static bool IsDrakeRaid(RandomEvent raid)
		{
			foreach (SpawnSystem.SpawnData spawn in raid.m_spawn)
			{
				if (spawn.m_prefab != null && spawn.m_prefab.name == DrakePrefab)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the record the event's state is kept in, or makes it
		/// </summary>
		private static void Load()
		{
			List<ZDO> found = new List<ZDO>();
			int index = 0;
			while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(RecordPrefab, found, ref index))
			{
			}
			record = ((found.Count > 0) ? found[0] : null);
			if (record == null)
			{
				int prefab = RecordPrefab.GetStableHashCode();
				record = ZDOMan.instance.CreateNewZDO(RecordPosition, prefab);
				record.SetPrefab(prefab);
				record.Persistent = true;
			}
			record.SetOwner(ZDOMan.GetSessionID());
		}

		/// <summary>
		/// Rolls for the event as a drake raid starts, setting its valkyries waiting to be sent when it comes up - or at
		/// once, when they were asked for from the console
		/// </summary>
		/// <param name="raid">The raid</param>
		private static void Roll(RandomEvent raid)
		{
			record.Set(RaidKey, raid.m_name);
			record.Set(MiddleKey, raid.m_pos);
			askedToken = 0L;
			nextAsk = 0f;
			if (AtCity(raid))
			{
				record.Set(StateKey, (int)State.None);
				Plugin.Log.LogInfo(Name + ": the " + raid.m_name + " raid at " + Coords.Of(raid.m_pos) + " reaches a city, so the valkyries don't come");
				return;
			}
			float roll = Random.value;
			bool happens = ValkyrieRaidRules.Happens(roll);
			record.Set(StateKey, (int)(happens ? State.Waiting : State.None));
			Plugin.Log.LogInfo(Name + ": the " + raid.m_name + " raid at " + Coords.Of(raid.m_pos) + " rolled " + EventRules.DescribeRoll(Name, ValkyrieRaidRules.Chance, roll));
			if (happens)
			{
				TestLog.Count("Events", "Valkyrie raid assists rolled");
			}
		}

		/// <summary>
		/// Checks whether a raid's area reaches over any city (see ValkyrieRaidRules.ReachesCity)
		/// </summary>
		/// <param name="raid">The raid</param>
		/// <returns>True when it does</returns>
		private static bool AtCity(RandomEvent raid)
		{
			foreach (CityMoat.Site site in CityMoat.Sites())
			{
				if (ValkyrieRaidRules.ReachesCity(site.Plan.Site, site.Origin, raid.m_pos, raid.m_eventRange))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds a player in the raid to ask to send the valkyries - the one who asked for them from the console, while
		/// they're in it, or otherwise the next player in it in turn, so one whose game can't doesn't keep the rest from it
		/// </summary>
		/// <param name="raid">The raid</param>
		/// <param name="peer">Set to the player's game</param>
		/// <param name="name">Set to their name, for the log</param>
		/// <returns>False when no player is in it</returns>
		private static bool FindPlayer(RandomEvent raid, out long peer, out string name)
		{
			peer = 0L;
			name = "";
			Dictionary<long, Vector3> players = ValkyrieFlightEvent.Players(out Dictionary<long, string> names);
			List<long> inside = new List<long>();
			foreach (KeyValuePair<long, Vector3> player in players)
			{
				if (player.Value.y < RaidTop && Utils.DistanceXZ(player.Value, raid.m_pos) < raid.m_eventRange)
				{
					inside.Add(player.Key);
				}
			}
			if (inside.Count == 0)
			{
				return(false);
			}
			if (forcedPeer != 0L && inside.Contains(forcedPeer))
			{
				peer = forcedPeer;
			}
			else
			{
				inside.Sort();
				askTurn = (askTurn + 1) % inside.Count;
				peer = inside[askTurn];
			}
			name = names[peer];
			return(true);
		}

		/// <summary>
		/// Asks a player's game to send the valkyries to the raid, noting what it asked so the answer settles it
		/// </summary>
		/// <param name="peer">The player's game</param>
		/// <param name="name">The player's name, for the log</param>
		/// <param name="raid">The raid</param>
		private static void Ask(long peer, string name, RandomEvent raid)
		{
			askedToken = System.DateTime.UtcNow.Ticks;
			askedAt = Time.time;
			Plugin.Log.LogInfo(Name + ": asking " + name + "'s game to send the valkyries to the " + raid.m_name + " raid at " + Coords.Of(raid.m_pos));
			ZRoutedRpc.instance.InvokeRoutedRPC(peer, SendRpc, askedToken, raid.m_name, raid.m_pos, raid.m_eventRange);
		}

		/// <summary>
		/// Answers the server about valkyries it asked this game to send
		/// </summary>
		/// <param name="token">The token the server asked with</param>
		/// <param name="sent">Whether they were sent</param>
		public static void Answer(long token, bool sent)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), AnswerRpc, token, sent);
		}

		/// <summary>
		/// Settles valkyries the server asked a player's game to send by its answer, on the server - sent, they're done
		/// with, and otherwise it asks again a little later
		/// </summary>
		/// <param name="sender">The game that answered</param>
		/// <param name="token">The token the server asked with</param>
		/// <param name="sent">Whether they were sent</param>
		private static void OnAnswer(long sender, long token, bool sent)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || token != askedToken)
			{
				return;
			}
			if (record == null)
			{
				Load();
			}
			askedToken = 0L;
			if (sent)
			{
				record.Set(StateKey, (int)State.Sent);
				forcedPeer = 0L;
				Plugin.Log.LogInfo(Name + ": the valkyries were sent");
				return;
			}
			nextAsk = Time.time + FailedWait;
			Plugin.Log.LogInfo(Name + ": the valkyries couldn't be sent, so they're asked for again in " + FailedWait.ToString("F0") + "s");
		}

		/// <summary>
		/// Asks the server to send the valkyries to the drake raid on now, for the console, whatever the roll
		/// </summary>
		public static void Force()
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), ForceRpc);
		}

		/// <summary>
		/// Sets the valkyries waiting to be sent at once to the drake raid on, on the server, through the player who asked
		/// for them from the console while they're in it - telling them when no drake raid is on
		/// </summary>
		/// <param name="sender">The player's game</param>
		private static void OnForce(long sender)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			RandomEvent raid = Current();
			if (raid == null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(sender, ToldRpc, Name + ": no drake raid is on - start one first, like with the game's event army_moder");
				return;
			}
			if (AtCity(raid))
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(sender, ToldRpc, Name + ": the " + raid.m_name + " raid reaches a city, which the valkyries never come to");
				return;
			}
			if (record == null)
			{
				Load();
			}
			record.Set(RaidKey, raid.m_name);
			record.Set(MiddleKey, raid.m_pos);
			record.Set(StateKey, (int)State.Waiting);
			forcedPeer = sender;
			askedToken = 0L;
			nextAsk = 0f;
			nextCheck = 0f;
			Plugin.Log.LogInfo(Name + ": the valkyries were asked for from the console, and are sent at once");
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, ToldRpc, Name + ": the valkyries are on their way to the " + raid.m_name + " raid");
		}

		/// <summary>
		/// Asks the server what the event is doing, for the console, which shows the answer as it comes
		/// </summary>
		public static void AskState()
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), AskRpc);
		}

		/// <summary>
		/// Answers a player's game asking what the event is doing, on the server
		/// </summary>
		/// <param name="sender">The game that asked</param>
		private static void OnAsk(long sender)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			if (!ValkyrieFlightEvent.Available())
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(sender, ToldRpc, Name + ": needs Flight of the Valkyrie installed and on, on the server");
				return;
			}
			if (record == null)
			{
				Load();
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, ToldRpc, Describe());
		}

		/// <summary>
		/// Describes what the event is doing, for the console
		/// </summary>
		/// <returns>The description</returns>
		private static string Describe()
		{
			RandomEvent raid = Current();
			if (raid == null)
			{
				return(Name + ": no drake raid is on");
			}
			string text = Name + ": the " + raid.m_name + " raid is on at " + Coords.Of(raid.m_pos);
			if (AtCity(raid))
			{
				return(text + ", reaching a city, so the valkyries don't come");
			}
			if (!ValkyrieRaidRules.SameRaid(raid.m_name, raid.m_pos, record.GetString(RaidKey, ""), record.GetVec3(MiddleKey, Vector3.zero)))
			{
				return(text + ", not rolled for yet");
			}
			switch ((State)record.GetInt(StateKey))
			{
				case State.Waiting:
					return(text + ", and the valkyries wait for a player in it to send them");
				case State.Sent:
					return(text + ", and the valkyries were sent");
				default:
					return(text + ", and the valkyries don't come");
			}
		}

		/// <summary>
		/// Shows the server's answer about what the event is doing in the console
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="text">The answer</param>
		private static void OnTold(long sender, string text)
		{
			if (Console.instance != null)
			{
				Console.instance.AddString(text);
			}
		}
	}
}
