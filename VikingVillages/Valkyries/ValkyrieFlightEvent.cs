using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Flight of the Valkyries event, a world event run by the server - once a day the world rolls for it, and once
	/// it comes up, at a time picked in its window, 3-5 riders of the Mistlands fly over a player on valkyries in a V -
	/// PC Vikings, with at least 1 and at most a quarter of them the game's Dvergr (see ValkyrieFlightLaunch and
	/// EVENTS.md). It only happens with Flight of the Valkyrie installed and on, on the
	/// server and on the player's game
	/// </summary>
	/// <remarks>
	/// The world rolls the first time the server looks on a day while the event is off its cooldown. A flight that comes
	/// up waits for its time, then the server asks a player out in the world - not in a dungeon - to send it. Their game
	/// answers whether it was sent, or that it's raining or dark where they are, when the server asks again a little
	/// later, trying each player out in the world in turn. One that isn't sent by the end of the window is missed, and the
	/// cooldown counts only from the day one came. What's waiting is kept in a record of its own, so it carries on after
	/// the world is saved and loaded again
	/// </remarks>
	internal static class ValkyrieFlightEvent
	{
		/// <summary>
		/// The event's ID, for the console, and its name
		/// </summary>
		internal const string Id = "valkyries";
		internal const string Name = "Flight of the Valkyries";

		/// <summary>
		/// How a player's game answers the server about a flight - sent, not now because it's raining, dark or they're
		/// indoors where they are, or couldn't be sent
		/// </summary>
		internal enum Outcome
		{
			Sent = 0,
			NotNow = 1,
			Failed = 2
		}

		/// <summary>
		/// The routed RPCs - the server asking a player's game to send a flight, the game's answer, a player's game asking
		/// for a flight from the console, and asking what's waiting, with the server's answer
		/// </summary>
		private const string SendRpc = Plugin.PluginGuid + ".ValkyrieFlightSend";
		private const string AnswerRpc = Plugin.PluginGuid + ".ValkyrieFlightAnswer";
		private const string ForceRpc = Plugin.PluginGuid + ".ValkyrieFlightForce";
		private const string AskRpc = Plugin.PluginGuid + ".ValkyrieFlightAsk";
		private const string ToldRpc = Plugin.PluginGuid + ".ValkyrieFlightTold";

		/// <summary>
		/// The record the event's state is kept in, out of the world where nothing loads it
		/// </summary>
		private const string RecordPrefab = "kriona.VikingVillages.valkyrieFlightRecord";
		private static readonly Vector3 RecordPosition = new Vector3(-15000f, -1000f, -15400f);

		/// <summary>
		/// On the record, the day a flight last came, or -1, the day the world last rolled, the day a flight waits to come
		/// on, or -1 when none does, and the time of day it comes at
		/// </summary>
		private static readonly int LastDayKey = "kriona.VikingVillages.valkyrieFlightLastDay".GetStableHashCode();
		private static readonly int RolledDayKey = "kriona.VikingVillages.valkyrieFlightRolledDay".GetStableHashCode();
		private static readonly int PendingDayKey = "kriona.VikingVillages.valkyrieFlightPendingDay".GetStableHashCode();
		private static readonly int ComesAtKey = "kriona.VikingVillages.valkyrieFlightComesAt".GetStableHashCode();

		/// <summary>
		/// How often the server looks at the event, how long it waits for a player's game to answer before it asks again,
		/// and how long after one answers not now it asks again, in seconds
		/// </summary>
		private const float CheckInterval = 2f;
		private const float AnswerWait = 60f;
		private const float NotNowWait = 30f;

		/// <summary>
		/// How high a player can be and still be out in the world, not in a dungeon
		/// </summary>
		private const float WorldTop = 1000f;

		/// <summary>
		/// The server's record, when it next looks, the flight it asked a player's game to send - its token and when it
		/// asked - the soonest it asks again, and the player it asked last, so the next ask goes to the next player
		/// </summary>
		private static ZDO record;
		private static float nextCheck;
		private static long askedToken;
		private static float askedAt;
		private static float nextAsk;
		private static int askTurn;

		/// <summary>
		/// The game that asked for a flight from the console, or 0 for none
		/// </summary>
		private static long forcedPeer;

		/// <summary>
		/// Registers the RPCs with a world's routed RPC, forgetting the last world's state
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<long, bool>(SendRpc, ValkyrieFlightLaunch.OnSend);
			ZRoutedRpc.instance.Register<long, int>(AnswerRpc, OnAnswer);
			ZRoutedRpc.instance.Register(ForceRpc, OnForce);
			ZRoutedRpc.instance.Register(AskRpc, OnAsk);
			ZRoutedRpc.instance.Register<string>(ToldRpc, OnTold);
			ValkyrieFlyover.Forget();
			record = null;
			nextCheck = 0f;
			askedToken = 0L;
			nextAsk = 0f;
			askTurn = 0;
			forcedPeer = 0L;
		}

		/// <summary>
		/// Checks whether the event can happen - Flight of the Valkyrie installed and on, with its valkyries in the game
		/// </summary>
		/// <returns>True when it can</returns>
		internal static bool Available()
		{
			return(ValkyrieLink.IsOn() && ZNetScene.instance != null && ZNetScene.instance.GetPrefab(ValkyrieLink.PrefabName) != null);
		}

		/// <summary>
		/// Looks at the event on the server every CheckInterval seconds - rolling for the day, and once a flight's time
		/// has come, asking a player out in the world to send it - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			ValkyrieFlyover.Update();
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || EnvMan.instance == null || ZRoutedRpc.instance == null || Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			if ((Game.instance != null && Game.instance.IsShuttingDown()) || !Available())
			{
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
			long today = EnvMan.instance.GetDay();
			float now = EnvMan.instance.GetDayFraction();
			long pendingDay = record.GetLong(PendingDayKey, -1L);
			bool forced = (forcedPeer != 0L);
			if (pendingDay >= 0L && !forced && ValkyrieFlightRules.Missed(pendingDay, today, now))
			{
				record.Set(PendingDayKey, -1L);
				pendingDay = -1L;
				askedToken = 0L;
				Plugin.Log.LogInfo(Name + ": the flight waiting for day " + record.GetLong(RolledDayKey, -1L) + " found no player out in the world in the daytime without rain, and was missed");
				TestLog.Count("Events", "Valkyrie flights missed");
			}
			if (pendingDay < 0L && ValkyrieFlightRules.Rolls(record.GetLong(RolledDayKey, -1L), record.GetLong(LastDayKey, -1L), today))
			{
				Roll(today, now);
				pendingDay = record.GetLong(PendingDayKey, -1L);
			}
			if (pendingDay < 0L || (!forced && now < record.GetFloat(ComesAtKey, 0f)))
			{
				return;
			}
			if (askedToken != 0L)
			{
				if (Time.time - askedAt < AnswerWait)
				{
					return;
				}
				Plugin.Log.LogWarning(Name + ": the game asked for a flight gave no answer in " + AnswerWait.ToString("F0") + "s, so it's asked again");
				askedToken = 0L;
			}
			if (Time.time < nextAsk)
			{
				return;
			}
			if (FindPlayer(out long peer, out string name, out Vector3 at))
			{
				Ask(peer, name, at, forcedPeer != 0L);
			}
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
				record.Set(LastDayKey, -1L);
				record.Set(RolledDayKey, -1L);
				record.Set(PendingDayKey, -1L);
			}
			record.SetOwner(ZDOMan.GetSessionID());
		}

		/// <summary>
		/// Rolls for the event on a day, setting a flight waiting for a time picked in the window when it comes up - from
		/// now when the window has opened, and none when it has closed
		/// </summary>
		/// <param name="today">The day</param>
		/// <param name="now">The time of day now, from 0 at midnight to 1</param>
		private static void Roll(long today, float now)
		{
			record.Set(RolledDayKey, today);
			float roll = Random.value;
			bool happens = ValkyrieFlightRules.Happens(roll);
			float at = (happens ? EventRules.StartAt(now, ValkyrieFlightRules.WindowStart, ValkyrieFlightRules.WindowEnd, Random.value) : -1f);
			string outcome = "";
			if (happens)
			{
				outcome = ((at < 0f) ? " - but the day's window has closed" : " - a flight comes at " + EventRules.Clock(at));
			}
			Plugin.Log.LogInfo(Name + ": day " + today + " rolled " + EventRules.DescribeRoll(Name, ValkyrieFlightRules.Chance, roll) + outcome);
			if (at >= 0f)
			{
				record.Set(PendingDayKey, today);
				record.Set(ComesAtKey, at);
				TestLog.Count("Events", "Valkyrie flights rolled");
			}
		}

		/// <summary>
		/// Finds a player to ask to send the flight - the one who asked for it from the console, or otherwise the next
		/// player out in the world in turn, so one who can't have it now doesn't keep the rest from it
		/// </summary>
		/// <param name="peer">Set to the player's game</param>
		/// <param name="name">Set to their name, for the log</param>
		/// <param name="at">Set to where they are</param>
		/// <returns>False when no player is</returns>
		private static bool FindPlayer(out long peer, out string name, out Vector3 at)
		{
			peer = 0L;
			name = "";
			at = Vector3.zero;
			Dictionary<long, Vector3> players = Players(out Dictionary<long, string> names);
			// One who asked from the console and has left gets none, and the flight waits as rolled
			if (forcedPeer != 0L && !players.ContainsKey(forcedPeer))
			{
				forcedPeer = 0L;
			}
			List<long> outside = new List<long>();
			foreach (KeyValuePair<long, Vector3> player in players)
			{
				if (((forcedPeer != 0L) ? player.Key == forcedPeer : player.Value.y < WorldTop))
				{
					outside.Add(player.Key);
				}
			}
			if (outside.Count == 0)
			{
				return(false);
			}
			outside.Sort();
			askTurn = (askTurn + 1) % outside.Count;
			peer = outside[askTurn];
			name = names[peer];
			at = players[peer];
			return(true);
		}

		/// <summary>
		/// Lists the players in the world - the server's own, when it has one, and each connected player's game - by their
		/// game's ID, with where they are
		/// </summary>
		/// <param name="names">Set to each one's name</param>
		/// <returns>Where each one is</returns>
		internal static Dictionary<long, Vector3> Players(out Dictionary<long, string> names)
		{
			Dictionary<long, Vector3> found = new Dictionary<long, Vector3>();
			names = new Dictionary<long, string>();
			if (Player.m_localPlayer != null && !Player.m_localPlayer.IsDead())
			{
				found[ZNet.GetUID()] = Player.m_localPlayer.transform.position;
				names[ZNet.GetUID()] = Player.m_localPlayer.GetPlayerName();
			}
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				if (peer != null && peer.IsReady() && !found.ContainsKey(peer.m_uid))
				{
					found[peer.m_uid] = peer.m_refPos;
					names[peer.m_uid] = peer.m_playerName;
				}
			}
			return(found);
		}

		/// <summary>
		/// Asks a player's game to send the waiting flight over them, noting what it asked so the answer settles it
		/// </summary>
		/// <param name="peer">The player's game</param>
		/// <param name="name">The player's name, for the log</param>
		/// <param name="at">Where they are</param>
		/// <param name="forced">Whether it was asked for from the console, which comes whatever the weather and time</param>
		private static void Ask(long peer, string name, Vector3 at, bool forced)
		{
			askedToken = System.DateTime.UtcNow.Ticks;
			askedAt = Time.time;
			Plugin.Log.LogInfo(Name + ": asking " + name + "'s game to send a flight over them at " + Coords.Of(at));
			ZRoutedRpc.instance.InvokeRoutedRPC(peer, SendRpc, askedToken, forced);
		}

		/// <summary>
		/// Answers the server about a flight it asked this game to send
		/// </summary>
		/// <param name="token">The token the server asked with</param>
		/// <param name="outcome">What became of it</param>
		public static void Answer(long token, Outcome outcome)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), AnswerRpc, token, (int)outcome);
		}

		/// <summary>
		/// Settles a flight the server asked a player's game to send by its answer, on the server - sent, it starts the
		/// cooldown, and otherwise it asks again a little later
		/// </summary>
		/// <param name="sender">The game that answered</param>
		/// <param name="token">The token the server asked with</param>
		/// <param name="outcome">What became of the flight (see Outcome)</param>
		private static void OnAnswer(long sender, long token, int outcome)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || EnvMan.instance == null || token != askedToken)
			{
				return;
			}
			if (record == null)
			{
				Load();
			}
			askedToken = 0L;
			if ((Outcome)outcome == Outcome.Sent)
			{
				record.Set(LastDayKey, (long)EnvMan.instance.GetDay());
				record.Set(PendingDayKey, -1L);
				forcedPeer = 0L;
				Plugin.Log.LogInfo(Name + ": a flight was sent, and the event cools down until day " + (EnvMan.instance.GetDay() + ValkyrieFlightRules.CooldownDays));
				TestLog.Count("Events", "Valkyrie flights sent");
				return;
			}
			nextAsk = Time.time + NotNowWait;
			Plugin.Log.LogInfo(Name + ": " + (((Outcome)outcome == Outcome.NotNow) ? "it's raining or dark where the player is, or they're indoors" : "the flight couldn't be sent") + ", so it's asked for again in " + NotNowWait.ToString("F0") + "s");
		}

		/// <summary>
		/// Asks the server for a flight over this player at once, for the console - whatever the time, weather and
		/// cooldown
		/// </summary>
		public static void Force()
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), ForceRpc);
		}

		/// <summary>
		/// Sets a flight waiting to come at once over the player who asked for it from the console, on the server
		/// </summary>
		/// <param name="sender">The player's game</param>
		private static void OnForce(long sender)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || EnvMan.instance == null)
			{
				return;
			}
			if (record == null)
			{
				Load();
			}
			forcedPeer = sender;
			askedToken = 0L;
			nextAsk = 0f;
			nextCheck = 0f;
			record.Set(PendingDayKey, (long)EnvMan.instance.GetDay());
			record.Set(ComesAtKey, 0f);
			Plugin.Log.LogInfo(Name + ": a flight was asked for from the console, and comes at once");
		}

		/// <summary>
		/// Asks the server what the event has waiting, for the console, which shows the answer as it comes
		/// </summary>
		public static void AskState()
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), AskRpc);
		}

		/// <summary>
		/// Answers a player's game asking what the event has waiting, on the server
		/// </summary>
		/// <param name="sender">The game that asked</param>
		private static void OnAsk(long sender)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || EnvMan.instance == null)
			{
				return;
			}
			if (!Available())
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
		/// Describes what the event has waiting, for the console
		/// </summary>
		/// <returns>The description</returns>
		private static string Describe()
		{
			long today = EnvMan.instance.GetDay();
			long last = record.GetLong(LastDayKey, -1L);
			string text = Name + ": today is day " + today + ", " + ((last >= 0L) ? "the last flight came on day " + last : "no flight has come yet");
			text += (EventRules.OffCooldown(last, ValkyrieFlightRules.CooldownDays, today) ? ", off its cooldown" : ", cooling down until day " + (last + ValkyrieFlightRules.CooldownDays));
			text += ((record.GetLong(RolledDayKey, -1L) == today) ? ", rolled today" : ", not rolled today");
			if (record.GetLong(PendingDayKey, -1L) == today)
			{
				text += ", a flight comes at " + EventRules.Clock(record.GetFloat(ComesAtKey, 0f));
			}
			return(text);
		}

		/// <summary>
		/// Shows the server's answer about what the event has waiting in the console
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
