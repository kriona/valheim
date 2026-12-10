using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Sailing event, a world event run by the server - once a day the world rolls for it, and once it comes up a
	/// ship of Vikings waits to come to the first player near the sea, sailing past them on its way to the edge of the
	/// world (see SailingLaunch and EVENTS.md)
	/// </summary>
	/// <remarks>
	/// The world rolls the first time the server looks on a day, while no ship is waiting and the event is off its
	/// cooldown (see SailingRules). A ship that comes up waits, across days if need be, until a player is near the sea
	/// within SailingRules.FarthestOut of the middle of the world and out of the Ashlands and the Deep North, then the
	/// server asks that player's game to send it (see SailingLaunch). Its answer settles the day: a ship sent starts the
	/// cooldown, no way to the edge from there has it try again the next day, and a ship that sailed by unseen gives the
	/// day back and tries again later that day or the next (see SailingRules.RetryAt). What's waiting is kept in a record
	/// of its own, so it carries on after the world is saved and loaded again
	/// </remarks>
	internal static class SailingEvent
	{
		/// <summary>
		/// The event's ID, for the console, and its name
		/// </summary>
		internal const string Id = "sailing";
		internal const string Name = "Sailing";

		/// <summary>
		/// What a ship comes for - to sail past a player, to pick up one stranded at sea, or past one on a leviathan
		/// </summary>
		internal enum Kind
		{
			Pass = 0,
			Rescue = 1,
			Leviathan = 2
		}

		/// <summary>
		/// How a player's game answers the server about a ship - sent, no way for it to sail to the edge, couldn't be
		/// sent, or gone again without the player ever seeing it
		/// </summary>
		internal enum Outcome
		{
			Sent = 0,
			NoRoute = 1,
			Failed = 2,
			Unseen = 3
		}

		/// <summary>
		/// The routed RPCs - the server asking a player's game to send a ship, the game's answer, a player's game asking
		/// for a ship from the console, telling the server a ship came for a rescue or a leviathan, asking for a ship
		/// past a player on a leviathan, and asking what's waiting, with the server's answer
		/// </summary>
		internal const string SendRpc = Plugin.PluginGuid + ".SailingSend";
		private const string AnswerRpc = Plugin.PluginGuid + ".SailingAnswer";
		private const string ForceRpc = Plugin.PluginGuid + ".SailingForce";
		private const string CameRpc = Plugin.PluginGuid + ".SailingCame";
		private const string LeviathanRpc = Plugin.PluginGuid + ".SailingLeviathan";
		private const string TrackRpc = Plugin.PluginGuid + ".SailingTrack";
		private const string AskRpc = Plugin.PluginGuid + ".SailingAsk";
		private const string ToldRpc = Plugin.PluginGuid + ".SailingTold";

		/// <summary>
		/// The record the event's state is kept in, out of the world where nothing loads it
		/// </summary>
		private const string RecordPrefab = "kriona.VikingVillages.sailingRecord";
		private static readonly Vector3 RecordPosition = new Vector3(-15000f, -1000f, -15300f);

		/// <summary>
		/// On the record, the day a ship last came, or -1, the day before that, given back when a ship sails by unseen,
		/// the day the world last rolled, whether a ship is waiting to come, and the soonest it may, in ZNet time ticks
		/// </summary>
		private static readonly int LastDayKey = "kriona.VikingVillages.sailingLastDay".GetStableHashCode();
		private static readonly int DayBeforeKey = "kriona.VikingVillages.sailingDayBefore".GetStableHashCode();
		private static readonly int RolledDayKey = "kriona.VikingVillages.sailingRolledDay".GetStableHashCode();
		private static readonly int PendingKey = "kriona.VikingVillages.sailingPending".GetStableHashCode();
		private static readonly int NotBeforeKey = "kriona.VikingVillages.sailingNotBefore".GetStableHashCode();

		/// <summary>
		/// How often the server looks at the event, in seconds, and how long it waits for a player's game to answer before
		/// it asks again
		/// </summary>
		private const float CheckInterval = 2f;
		private const float AnswerWait = 120f;

		/// <summary>
		/// How a player near the sea is looked for - how far out from them the sea is looked for, in what steps, and how
		/// many ways, in meters, and how high a player can be and still be out in the world, not in a dungeon
		/// </summary>
		private const float SeaReachMost = 100f;
		private const float SeaReachStep = 25f;
		private const int SeaWays = 16;
		private const float WorldTop = 1000f;

		/// <summary>
		/// The server's record, when it next looks, and the ship it asked a player's game to send - its token, the player's
		/// game and when it asked
		/// </summary>
		private static ZDO record;
		private static float nextCheck;
		private static long askedToken;
		private static long askedPeer;
		private static float askedAt;

		/// <summary>
		/// For a ship asked for from the console, the game that asked, the biome its Vikings come from or -1 to pick one,
		/// and that the area rules are left out, or 0 for none
		/// </summary>
		private static long forcedPeer;
		private static int forcedBiome = -1;

		/// <summary>
		/// Registers the RPCs with a world's routed RPC, forgetting the last world's state
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<int, int, Vector3, long, string>(SendRpc, SailingLaunch.OnSend);
			ZRoutedRpc.instance.Register<long, int, ZDOID>(AnswerRpc, OnAnswer);
			ZRoutedRpc.instance.Register<int>(ForceRpc, OnForce);
			ZRoutedRpc.instance.Register<int, ZDOID>(CameRpc, OnCame);
			ZRoutedRpc.instance.Register<Vector3, int, bool>(LeviathanRpc, OnLeviathan);
			ZRoutedRpc.instance.Register<ZDOID>(TrackRpc, OnTrack);
			ZRoutedRpc.instance.Register(AskRpc, OnAsk);
			ZRoutedRpc.instance.Register<string>(ToldRpc, OnTold);
			record = null;
			nextCheck = 0f;
			askedToken = 0L;
			askedPeer = 0L;
			forcedPeer = 0L;
			forcedBiome = -1;
			nextSweep = 0f;
			missingSince.Clear();
			SailingLaunch.Forget();
			SailingStranded.Forget();
			SailingLeviathan.Forget();
			citiesHeard = "";
		}

		/// <summary>
		/// The names of the world's cities this game last heard from the server, one a line
		/// </summary>
		private static string citiesHeard = "";

		/// <summary>
		/// Notes the names of the world's cities heard from the server with a ship it asked for
		/// </summary>
		/// <param name="cities">The names, one a line</param>
		internal static void HeardCities(string cities)
		{
			citiesHeard = (cities ?? "");
		}

		/// <summary>
		/// Gets the names of the world's cities, one a line, for a ship this game sends itself - every city's on the
		/// server, and on a client those it last heard from the server
		/// </summary>
		internal static string KnownCities
		{
			get
			{
				return((ZNet.instance != null && ZNet.instance.IsServer()) ? CityNames() : citiesHeard);
			}
		}

		/// <summary>
		/// Looks at the event on the server every CheckInterval seconds - rolling for the day, and sending a ship that's
		/// waiting to a player near the sea once one is - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			SailingLaunch.Update();
			SailingStranded.Update();
			SailingLeviathan.Update();
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null || EnvMan.instance == null || WorldGenerator.instance == null || ZRoutedRpc.instance == null || Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			if (Game.instance != null && Game.instance.IsShuttingDown())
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
			Sweep();
			long today = EnvMan.instance.GetDay();
			if (SailingRules.Rolls(record.GetLong(RolledDayKey, -1L), record.GetLong(LastDayKey, -1L), record.GetBool(PendingKey), today))
			{
				Roll(today);
			}
			if (!record.GetBool(PendingKey))
			{
				return;
			}
			if (askedToken != 0L)
			{
				if (Time.time - askedAt < AnswerWait)
				{
					return;
				}
				Plugin.Log.LogWarning("Sailing: the game asked for a ship gave no answer in " + AnswerWait.ToString("F0") + "s, so another is asked for");
				askedToken = 0L;
			}
			if (NetTime.Now() < record.GetLong(NotBeforeKey, 0L))
			{
				return;
			}
			if (FindPlayer(out long peer, out string name, out Vector3 at))
			{
				Ask(peer, name, at);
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
				record.Set(DayBeforeKey, -1L);
				record.Set(RolledDayKey, -1L);
			}
			record.SetOwner(ZDOMan.GetSessionID());
		}

		/// <summary>
		/// Rolls for the event on a day, setting a ship waiting to come when it comes up
		/// </summary>
		/// <param name="today">The day</param>
		private static void Roll(long today)
		{
			record.Set(RolledDayKey, today);
			float roll = Random.value;
			bool happens = SailingRules.Happens(roll);
			Plugin.Log.LogInfo("Sailing: day " + today + " rolled " + EventRules.DescribeRoll(Name, SailingRules.Chance, roll) + (happens ? " - a ship waits to come to the first player near the sea" : ""));
			if (happens)
			{
				SetPending(NetTime.Now());
				TestLog.Count("Events", "Sailing rolled");
			}
		}

		/// <summary>
		/// Sets a ship waiting to come, from a time on
		/// </summary>
		/// <param name="notBefore">The soonest it may come, in ZNet time ticks</param>
		private static void SetPending(long notBefore)
		{
			record.Set(PendingKey, true);
			record.Set(NotBeforeKey, notBefore);
		}

		/// <summary>
		/// Finds a player a waiting ship can come to - one asked for from the console, near the sea anywhere, or otherwise
		/// the first player out in the world near the sea where a ship may come (see SailingRules.AllowedAt)
		/// </summary>
		/// <param name="peer">Set to the player's game</param>
		/// <param name="name">Set to their name, for the log</param>
		/// <param name="at">Set to where they are</param>
		/// <returns>False when no player is</returns>
		private static bool FindPlayer(out long peer, out string name, out Vector3 at)
		{
			foreach (KeyValuePair<long, Vector3> player in Players(out Dictionary<long, string> names))
			{
				Vector3 spot = player.Value;
				bool forced = (forcedPeer != 0L && forcedPeer == player.Key);
				if (forcedPeer != 0L && !forced)
				{
					continue;
				}
				if (spot.y > WorldTop || !NearSea(spot))
				{
					continue;
				}
				if (!forced && !SailingRules.AllowedAt(spot.x, spot.z, WorldGenerator.IsAshlands(spot.x, spot.z), WorldGenerator.IsDeepnorth(spot.x, spot.z)))
				{
					continue;
				}
				peer = player.Key;
				name = names[player.Key];
				at = spot;
				return(true);
			}
			peer = 0L;
			name = "";
			at = Vector3.zero;
			return(false);
		}

		/// <summary>
		/// Lists the players in the world - the server's own, when it has one, and each connected player's game - by their
		/// game's ID, with where they are
		/// </summary>
		/// <param name="names">Set to each one's name</param>
		/// <returns>Where each one is</returns>
		private static Dictionary<long, Vector3> Players(out Dictionary<long, string> names)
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
		/// Checks whether the open sea is near a spot - a square of sea on the world's map within SeaReachMost of it, in
		/// rings out from it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when it is</returns>
		internal static bool NearSea(Vector3 spot)
		{
			for (float radius = SeaReachStep; radius <= SeaReachMost; radius += SeaReachStep)
			{
				for (int i = 0; i < SeaWays; i++)
				{
					float angle = 2f * Mathf.PI * i / SeaWays;
					float x = spot.x + Mathf.Cos(angle) * radius;
					float z = spot.z + Mathf.Sin(angle) * radius;
					TravelRoute.Cell cell = TravelPlanner.Sample(x, z);
					if (cell.Open && cell.Sea)
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Asks a player's game to send the waiting ship to them, noting what it asked so the answer settles it
		/// </summary>
		/// <param name="peer">The player's game</param>
		/// <param name="name">The player's name, for the log</param>
		/// <param name="at">Where they are</param>
		private static void Ask(long peer, string name, Vector3 at)
		{
			int biome = forcedBiome;
			forcedPeer = 0L;
			forcedBiome = -1;
			Ask(peer, name, at, Kind.Pass, biome);
		}

		/// <summary>
		/// Asks a player's game to send a ship to them, noting what it asked so the answer settles it
		/// </summary>
		/// <param name="peer">The player's game</param>
		/// <param name="name">The player's name, for the log</param>
		/// <param name="at">Where they are</param>
		/// <param name="kind">What it comes for</param>
		/// <param name="biome">The biome its Vikings come from, by VikingGear's order, or -1 to pick one</param>
		private static void Ask(long peer, string name, Vector3 at, Kind kind, int biome)
		{
			askedToken = System.DateTime.UtcNow.Ticks;
			askedPeer = peer;
			askedAt = Time.time;
			askedKind = kind;
			Plugin.Log.LogInfo("Sailing: asking " + name + "'s game to send a ship " + ((kind == Kind.Leviathan) ? "past them on a leviathan" : "to them") + ", near the sea at " + at.ToString("F0"));
			ZRoutedRpc.instance.InvokeRoutedRPC(peer, SendRpc, (int)kind, biome, at, askedToken, CityNames());
		}

		/// <summary>
		/// What the server last asked a player's game to send a ship for
		/// </summary>
		private static Kind askedKind;

		/// <summary>
		/// Asks the server for a ship to sail past this game's player, who stood on a leviathan (see SailingLeviathan)
		/// </summary>
		/// <param name="at">Where the player is</param>
		/// <param name="biome">The biome its Vikings come from, by VikingGear's order, or -1 to pick one</param>
		/// <param name="forced">Whether it was asked for from the console, which comes whatever the cooldown and wherever
		/// the player is</param>
		public static void AskLeviathan(Vector3 at, int biome, bool forced)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), LeviathanRpc, at, biome, forced);
		}

		/// <summary>
		/// Asks a player's game who stood on a leviathan to send a ship past them, on the server - the world's roll is
		/// skipped, but the ship comes only while the event is off its cooldown and where a ship may come (see
		/// SailingRules.AllowedAt), unless it was asked for from the console, and not while another is being sent
		/// </summary>
		/// <param name="sender">The player's game</param>
		/// <param name="at">Where the player is</param>
		/// <param name="biome">The biome its Vikings come from, by VikingGear's order, or -1 to pick one</param>
		/// <param name="forced">Whether it was asked for from the console</param>
		private static void OnLeviathan(long sender, Vector3 at, int biome, bool forced)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || EnvMan.instance == null || WorldGenerator.instance == null)
			{
				return;
			}
			if (record == null)
			{
				Load();
			}
			string why = "";
			if (askedToken != 0L && Time.time - askedAt < AnswerWait)
			{
				why = "another ship is being sent";
			}
			else if (!forced && !OffCooldown())
			{
				why = "the event is on its cooldown";
			}
			else if (!forced && !SailingRules.AllowedAt(at.x, at.z, WorldGenerator.IsAshlands(at.x, at.z), WorldGenerator.IsDeepnorth(at.x, at.z)))
			{
				why = "no ship comes there";
			}
			if (why.Length > 0)
			{
				Plugin.Log.LogInfo("Sailing: a player stood on a leviathan at " + at.ToString("F0") + ", but no ship comes - " + why);
				return;
			}
			Players(out Dictionary<long, string> names);
			Ask(sender, (names.TryGetValue(sender, out string name) ? name : "a player"), at, Kind.Leviathan, biome);
		}

		/// <summary>
		/// Lists the names of the world's cities that have one, for a ship's Vikings to talk about - only the server knows
		/// every city
		/// </summary>
		/// <returns>The names, one a line</returns>
		private static string CityNames()
		{
			List<string> names = new List<string>();
			foreach (ZDO anchor in CitySites.All())
			{
				string name = VillageNames.AtFire(anchor);
				if (name.Length > 0 && !names.Contains(name))
				{
					names.Add(name);
				}
			}
			return(string.Join("\n", names));
		}

		/// <summary>
		/// Settles a ship the server asked a player's game to send by its answer, on the server - sent, it starts the
		/// cooldown, given back the day before it was sent; with no way to the edge, it tries again tomorrow; unseen, it
		/// gives the day back and tries again later that day or the next; and one that couldn't be sent tries again soon
		/// </summary>
		/// <param name="sender">The game that answered</param>
		/// <param name="token">The token the server asked with</param>
		/// <param name="outcome">What became of the ship (see Outcome)</param>
		/// <param name="ship">The ship's ZDO when it was sent, or ZDOID.None</param>
		private static void OnAnswer(long sender, long token, int outcome, ZDOID ship)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || EnvMan.instance == null)
			{
				return;
			}
			if (record == null)
			{
				Load();
			}
			Outcome answer = (Outcome)outcome;
			if (answer != Outcome.Unseen && (token != askedToken || sender != askedPeer))
			{
				return;
			}
			if (answer != Outcome.Unseen)
			{
				askedToken = 0L;
			}
			double now = ZNet.instance.GetTimeSeconds();
			long dayLength = EnvMan.instance.m_dayLengthSec;
			// A ship for a leviathan that couldn't be sent is only let go, leaving any ship waiting as it was
			if (askedKind == Kind.Leviathan && answer != Outcome.Sent && answer != Outcome.Unseen)
			{
				Plugin.Log.LogInfo("Sailing: the ship for a leviathan couldn't be sent");
				return;
			}
			switch (answer)
			{
				case Outcome.Sent:
					record.Set(DayBeforeKey, record.GetLong(LastDayKey, -1L));
					record.Set(LastDayKey, (long)EnvMan.instance.GetDay());
					record.Set(PendingKey, false);
					if (ship != ZDOID.None)
					{
						List<ZDOID> ships = Ships();
						ships.Add(ship);
						SetShips(ships);
					}
					Plugin.Log.LogInfo("Sailing: a ship was sent" + ((askedKind == Kind.Leviathan) ? " past a player on a leviathan" : "") + ", and the event cools down until day " + (EnvMan.instance.GetDay() + SailingRules.CooldownDays));
					TestLog.Count("Events", ((askedKind == Kind.Leviathan) ? "Sailing leviathan ships" : "Sailing ships"));
					break;
				case Outcome.NoRoute:
					SetPending(TicksAt(SailingRules.Tomorrow(now, dayLength)));
					Plugin.Log.LogInfo("Sailing: no way to the edge of the world from the sea near the player, so the ship tries again tomorrow");
					TestLog.Count("Events", "Sailing ships with no way out");
					break;
				case Outcome.Unseen:
					// The day it came is given back, as if it never had, so the cooldown counts from the next
					record.Set(LastDayKey, record.GetLong(DayBeforeKey, -1L));
					double retry = SailingRules.RetryAt(now, dayLength, Random.value);
					SetPending(TicksAt(retry));
					Plugin.Log.LogInfo("Sailing: the ship sailed by unseen, so another tries again on day " + (long)(retry / dayLength) + " at " + (retry % dayLength / dayLength).ToString("F2"));
					TestLog.Count("Events", "Sailing ships unseen");
					break;
				default:
					SetPending(NetTime.Now() + NetTime.Ticks(30f));
					Plugin.Log.LogInfo("Sailing: the ship couldn't be sent, so it tries again shortly");
					break;
			}
		}

		/// <summary>
		/// Converts a world time in seconds to ZNet time ticks
		/// </summary>
		/// <param name="seconds">The time, in seconds</param>
		/// <returns>The ticks</returns>
		private static long TicksAt(double seconds)
		{
			return((long)(seconds * System.TimeSpan.TicksPerSecond));
		}

		/// <summary>
		/// Asks the server for a Sailing ship to come to this player at once, for the console - from a biome given or
		/// picked at random, anywhere near the sea
		/// </summary>
		/// <param name="biome">The biome its Vikings come from, by VikingGear's order, or -1 to pick one</param>
		public static void Force(int biome)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), ForceRpc, biome);
		}

		/// <summary>
		/// Sets a ship waiting to come at once to the player who asked for it from the console, on the server
		/// </summary>
		/// <param name="sender">The player's game</param>
		/// <param name="biome">The biome its Vikings come from, or -1 to pick one</param>
		private static void OnForce(long sender, int biome)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer())
			{
				return;
			}
			if (record == null)
			{
				Load();
			}
			forcedPeer = sender;
			forcedBiome = biome;
			askedToken = 0L;
			SetPending(NetTime.Now());
			nextCheck = 0f;
			Plugin.Log.LogInfo("Sailing: a ship was asked for from the console, and comes as soon as the player is near the sea");
		}

		/// <summary>
		/// Tells the server a ship came for a rescue or a leviathan, which counts as the day's ship - any ship waiting is
		/// called off, and the cooldown starts
		/// </summary>
		/// <param name="kind">What it came for (see Kind)</param>
		/// <param name="ship">The ship's ZDO, so the server takes it away once it's out of every player's reach (see
		/// Sweep)</param>
		public static void Came(Kind kind, ZDOID ship)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), CameRpc, (int)kind, ship);
		}

		/// <summary>
		/// Counts a ship that came for a rescue or a leviathan as the day's ship, on the server, noting it with the ships
		/// sent
		/// </summary>
		/// <param name="sender">The game that sent it</param>
		/// <param name="kind">What it came for (see Kind)</param>
		/// <param name="ship">The ship's ZDO</param>
		private static void OnCame(long sender, int kind, ZDOID ship)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || EnvMan.instance == null)
			{
				return;
			}
			if (record == null)
			{
				Load();
			}
			bool waiting = record.GetBool(PendingKey);
			record.Set(DayBeforeKey, record.GetLong(LastDayKey, -1L));
			record.Set(LastDayKey, (long)EnvMan.instance.GetDay());
			record.Set(PendingKey, false);
			askedToken = 0L;
			if (ship != ZDOID.None)
			{
				List<ZDOID> ships = Ships();
				ships.Add(ship);
				SetShips(ships);
			}
			TestLog.Count("Events", (((Kind)kind == Kind.Rescue) ? "Sailing rescues" : "Sailing leviathan ships"));
			Plugin.Log.LogInfo("Sailing: a ship came for " + (((Kind)kind == Kind.Rescue) ? "a rescue" : "a leviathan") + (waiting ? ", calling off the ship that was waiting," : "") + " and the event cools down until day " + (EnvMan.instance.GetDay() + SailingRules.CooldownDays));
		}

		/// <summary>
		/// Checks on the server whether the event may come today, for a ship asked for by a leviathan - off its cooldown
		/// </summary>
		/// <returns>True when it may</returns>
		internal static bool OffCooldown()
		{
			if (record == null)
			{
				Load();
			}
			return(EventRules.OffCooldown(record.GetLong(LastDayKey, -1L), SailingRules.CooldownDays, EnvMan.instance.GetDay()));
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
			string text = Name + ": today is day " + today + ", " + ((last >= 0L) ? "the last ship came on day " + last : "no ship has come yet");
			text += (EventRules.OffCooldown(last, SailingRules.CooldownDays, today) ? ", off its cooldown" : ", cooling down until day " + (last + SailingRules.CooldownDays));
			text += ((record.GetLong(RolledDayKey, -1L) == today) ? ", rolled today" : ", not rolled today");
			if (record.GetBool(PendingKey))
			{
				long notBefore = record.GetLong(NotBeforeKey, 0L);
				text += ", a ship waits to come" + ((notBefore > NetTime.Now()) ? " from " + (notBefore / (double)System.TimeSpan.TicksPerSecond / EnvMan.instance.m_dayLengthSec).ToString("F2") + " days into the world" : " to the first player near the sea");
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

		/// <summary>
		/// Answers the server about a ship it asked this game to send, or one that has sailed by unseen
		/// </summary>
		/// <param name="token">The token the server asked with</param>
		/// <param name="outcome">What became of it</param>
		/// <param name="ship">The ship's ZDO when it was sent, so the server takes it away once it's out of every player's
		/// reach (see Sweep)</param>
		public static void Answer(long token, Outcome outcome, ZDOID ship = default(ZDOID))
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), AnswerRpc, token, (int)outcome, ship);
		}

		/// <summary>
		/// Tells the server about a ship built again after it was wrecked, so it takes it away once it's out of every
		/// player's reach (see Sweep)
		/// </summary>
		/// <param name="ship">The ship's ZDO</param>
		public static void Track(ZDOID ship)
		{
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), TrackRpc, ship);
		}

		/// <summary>
		/// Notes a ship built again with the ships sent, on the server
		/// </summary>
		/// <param name="sender">The game that built it</param>
		/// <param name="ship">The ship's ZDO</param>
		private static void OnTrack(long sender, ZDOID ship)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ship == ZDOID.None)
			{
				return;
			}
			if (record == null)
			{
				Load();
			}
			List<ZDOID> ships = Ships();
			if (!ships.Contains(ship))
			{
				ships.Add(ship);
				SetShips(ships);
			}
		}

		/// <summary>
		/// On the record, the ZDOs of the ships sent and not yet gone
		/// </summary>
		private static readonly int ShipsKey = "kriona.VikingVillages.sailingShips".GetStableHashCode();

		/// <summary>
		/// How often the server looks for ships out of every player's reach, and how long a ship's ZDO can be missing,
		/// before it has reached the server or once it's gone, before it's forgotten, in seconds
		/// </summary>
		private const float SweepInterval = 10f;
		private const float MissingMost = 60f;

		/// <summary>
		/// When the server next looks for ships out of every player's reach, in Time.time seconds, and since when each
		/// ship it couldn't find has been missing
		/// </summary>
		private static float nextSweep;
		private static readonly Dictionary<ZDOID, float> missingSince = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Reads the ships sent and not yet gone from the record
		/// </summary>
		/// <returns>Their ZDOs</returns>
		private static List<ZDOID> Ships()
		{
			List<ZDOID> ships = new List<ZDOID>();
			byte[] bytes = record.GetByteArray(ShipsKey);
			if (bytes == null)
			{
				return(ships);
			}
			ZPackage package = new ZPackage(bytes);
			int count = package.ReadInt();
			for (int i = 0; i < count; i++)
			{
				ships.Add(package.ReadZDOID());
			}
			return(ships);
		}

		/// <summary>
		/// Writes the ships sent and not yet gone to the record
		/// </summary>
		/// <param name="ships">Their ZDOs</param>
		private static void SetShips(List<ZDOID> ships)
		{
			ZPackage package = new ZPackage();
			package.Write(ships.Count);
			foreach (ZDOID ship in ships)
			{
				package.Write(ship);
			}
			record.Set(ShipsKey, package.GetArray());
		}

		/// <summary>
		/// Takes away, every SweepInterval seconds, each ship sent that's out of every player's reach - left behind when
		/// the player it came to went through a portal or left the world, before it could sail out of reach itself (see
		/// SailingShip.Leave) - with its crew, and comes again later when the player it came to never saw it
		/// </summary>
		private static void Sweep()
		{
			if (Time.time < nextSweep)
			{
				return;
			}
			nextSweep = Time.time + SweepInterval;
			List<ZDOID> ships = Ships();
			if (ships.Count == 0)
			{
				return;
			}
			List<Vector3> players = new List<Vector3>(Players(out Dictionary<long, string> _).Values);
			List<ZDOID> kept = new List<ZDOID>();
			foreach (ZDOID id in ships)
			{
				ZDO ship = ZDOMan.instance.GetZDO(id);
				if (ship == null)
				{
					if (!missingSince.TryGetValue(id, out float since))
					{
						missingSince[id] = Time.time;
						kept.Add(id);
					}
					else if (Time.time - since < MissingMost)
					{
						kept.Add(id);
					}
					else
					{
						missingSince.Remove(id);
					}
					continue;
				}
				missingSince.Remove(id);
				if (players.Exists((Vector3 at) => ZNetScene.InActiveArea(ship.GetPosition(), at)))
				{
					kept.Add(id);
					continue;
				}
				TakeAway(ship);
			}
			if (kept.Count != ships.Count)
			{
				SetShips(kept);
			}
		}

		/// <summary>
		/// Takes a ship out of every player's reach away with its crew, coming again later when the player it came to never
		/// saw it
		/// </summary>
		/// <param name="ship">The ship's ZDO</param>
		private static void TakeAway(ZDO ship)
		{
			int crew = 0;
			foreach (ZDOID id in SailingShip.CrewZdos(ship))
			{
				ZDO member = ZDOMan.instance.GetZDO(id);
				if (member != null)
				{
					member.SetOwner(ZDOMan.GetSessionID());
					ZDOMan.instance.DestroyZDO(member);
					crew++;
				}
			}
			bool seen = ship.GetBool(SailingShip.SeenKey);
			Plugin.Log.LogInfo("Sailing: the ship at " + ship.GetPosition().ToString("F0") + " was left out of every player's reach, and was taken away with " + crew + " of its crew" + (seen ? "" : ", never seen"));
			TestLog.Count("Events", "Sailing ships taken away");
			if (!seen && ship.GetInt(VikingBoat.SailingKey) == (int)Kind.Pass + 1)
			{
				OnAnswer(ZNet.GetUID(), ship.GetLong(SailingShip.TokenKey, 0L), (int)Outcome.Unseen, ZDOID.None);
			}
			ship.SetOwner(ZDOMan.GetSessionID());
			ZDOMan.instance.DestroyZDO(ship);
		}
	}
}
