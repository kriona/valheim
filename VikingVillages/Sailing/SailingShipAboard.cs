using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a Sailing ship does with players on board - holding for one swimming up to it, welcoming them and talking
	/// with them as it sails, putting them ashore at the last land on its way they're safe in, and cheering as it sails
	/// off the edge of the world (see EVENTS.md)
	/// </summary>
	internal partial class SailingShip
	{
		/// <summary>
		/// On the ship, the hardest biome the players on board were last found safe in, by VikingGear's order, or -1 -
		/// the last land they're safe in on its way is looked for again when it changes - and the point of its way where
		/// it turns for that land and where off it it stops, or Vector3.zero when there's none
		/// </summary>
		public static readonly int SafeKey = "kriona.VikingVillages.sailingSafe".GetStableHashCode();
		public static readonly int DivertKey = "kriona.VikingVillages.sailingDivert".GetStableHashCode();
		public static readonly int LandStopKey = "kriona.VikingVillages.sailingLandStop".GetStableHashCode();

		/// <summary>
		/// On the ship, where it stops to let players off, or Vector3.zero, when it got there, in ZNet time ticks, or 0
		/// before it has, and whether it has let players off already, so it doesn't look for land again
		/// </summary>
		public static readonly int StopKey = "kriona.VikingVillages.sailingStop".GetStableHashCode();
		public static readonly int StoppedAtKey = "kriona.VikingVillages.sailingStoppedAt".GetStableHashCode();
		public static readonly int DroppedKey = "kriona.VikingVillages.sailingDropped".GetStableHashCode();

		/// <summary>
		/// On the ship, whether its Vikings have called out to see everyone in Valhalla, and told the players on board
		/// there's no land left they're safe in
		/// </summary>
		public static readonly int ValhallaKey = "kriona.VikingVillages.sailingValhalla".GetStableHashCode();
		public static readonly int NoLandKey = "kriona.VikingVillages.sailingNoLand".GetStableHashCode();

		/// <summary>
		/// How near a player swimming has to be for the ship to hold still for them to climb aboard, in meters, and the
		/// longest it holds for any one of them, in seconds
		/// </summary>
		private const float BoardReach = 15f;
		private const float BoardHoldMost = 40f;

		/// <summary>
		/// How long the crew waits between lines to the players on board, in seconds
		/// </summary>
		private const float TalkMin = 25f;
		private const float TalkMax = 40f;

		/// <summary>
		/// How the last land the players on board are safe in is looked for - how far apart the points along the ship's
		/// way it's looked for from are, how far apart the rings around each are and how many ways around, in meters, how
		/// many points are looked from each update, and how deep the water has to be where the ship stops, in meters
		/// </summary>
		private const float LandStep = 100f;
		private const float LandRing = 64f;
		private const int LandWays = 32;
		private const int LandPointsEach = 2;
		private const float StopDepth = 3f;

		/// <summary>
		/// How far around where the ship stops the water has to be deep enough for its hull, its bow and stern included,
		/// and how deep there, in meters
		/// </summary>
		private const float HullReach = 12f;
		private const float HullDepth = 1.5f;

		/// <summary>
		/// How far off where it stops the ship sails under full sail, in meters, before taking it in and braking to a stop
		/// there (see SailingRules.ArriveSail)
		/// </summary>
		private const float FullSailFrom = 120f;

		/// <summary>
		/// How near the point of its way where it turns for the land the ship has to come to turn, how near where it stops
		/// it counts as stopped once it's still, in meters, and how near each point of its way there it makes for the next
		/// </summary>
		private const float DivertReach = 100f;
		private const float StopReach = 15f;
		private const float StopWaypoint = 20f;

		/// <summary>
		/// How long the ship waits where it lets players off, in seconds, or once nobody is left on board
		/// </summary>
		internal const float StopWait = 120f;
		private const float EmptyWait = 15f;

		/// <summary>
		/// How long each Viking waits between emotes as they cheer the edge of the world, in seconds
		/// </summary>
		private const float CheerMin = 3f;
		private const float CheerMax = 7f;

		/// <summary>
		/// The emotes the Vikings cheer the edge of the world with
		/// </summary>
		private static readonly string[] Cheers = { "cheer", "headbang", "toast" };

		/// <summary>
		/// The bosses' world keys, with what the Vikings call each - Kall Fimbulbringer's being his last phase's, since
		/// defeated_frozenking is set when his first ends and the fight goes on
		/// </summary>
		private static readonly KeyValuePair<string, string>[] Bosses =
		{
			new KeyValuePair<string, string>("defeated_eikthyr", "Eikthyr"),
			new KeyValuePair<string, string>("defeated_gdking", "the Elder"),
			new KeyValuePair<string, string>("defeated_bonemass", "Bonemass"),
			new KeyValuePair<string, string>("defeated_dragon", "Moder"),
			new KeyValuePair<string, string>("defeated_goblinking", "Yagluth"),
			new KeyValuePair<string, string>("defeated_queen", "the Queen"),
			new KeyValuePair<string, string>("defeated_fader", "Fader"),
			new KeyValuePair<string, string>("defeated_frozenking_p3", "Kall Fimbulbringer")
		};

		/// <summary>
		/// The players on board at the last look, and those the crew has welcomed aboard
		/// </summary>
		private readonly HashSet<Player> aboard = new HashSet<Player>();
		private readonly HashSet<ZDOID> welcomed = new HashSet<ZDOID>();

		/// <summary>
		/// Since when the ship has held for each player swimming up to it, in Time.time seconds, or NegativeInfinity for
		/// one it came to rescue and gave up waiting for, so it doesn't hold for them
		/// </summary>
		private readonly Dictionary<ZDOID, float> heldFor = new Dictionary<ZDOID, float>();

		/// <summary>
		/// When the crew next talks to the players on board, in Time.time seconds, or -1 before they're welcomed
		/// </summary>
		private float nextTalk = -1f;

		/// <summary>
		/// The search for the last land the players on board are safe in - the points along the ship's way, the next one
		/// looked from, last first, and the biome looked for - with null for none
		/// </summary>
		private List<KeyValuePair<float, Vector3>> landPoints;
		private int landNext;
		private int landSafe;

		/// <summary>
		/// The ship's way to where it stops, and its next point, and the search for its way from there on to the edge of
		/// the world, with null for none
		/// </summary>
		private SailingRoute stopWay;
		private int stopNext;
		private SailingRoute onWay;

		/// <summary>
		/// Since when nobody has been on board while the ship waits where it lets players off, in Time.time seconds, or -1
		/// </summary>
		private float emptySince = -1f;

		/// <summary>
		/// When each of the crew next cheers the edge of the world, in Time.time seconds
		/// </summary>
		private readonly Dictionary<Character, float> nextCheer = new Dictionary<Character, float>();

		/// <summary>
		/// Checks whether the ship is waiting where it lets players off, so those getting off aren't overboard
		/// </summary>
		public bool LettingOff
		{
			get
			{
				return(Valid() && nview.GetZDO().GetLong(StoppedAtKey, 0L) != 0L);
			}
		}

		/// <summary>
		/// Checks whether the ship is near enough the edge of the world for its crew to cheer it
		/// </summary>
		public bool Celebrating
		{
			get
			{
				return(Valid() && Utils.LengthXZ(transform.position) >= SailingRules.CheerFrom);
			}
		}

		/// <summary>
		/// Gets whether the ship's way keeps out of the Ashlands' boiling water - a drakkar's doesn't
		/// </summary>
		private bool Fireproof
		{
			get
			{
				return(TravelTime.BoatSurvivesAshlands(nview.GetZDO().GetInt(BiomeKey, SailingRules.FirstBiome)));
			}
		}

		/// <summary>
		/// Looks after the players on board, on the ship's owner - welcoming each as they come aboard and wishing them luck
		/// as they get off where it lets them off, talking with them, looking for the last land they're safe in on its way
		/// and turning for it, and calling out to see everyone in Valhalla at the edge of the world
		/// </summary>
		private void UpdateAboard()
		{
			List<Player> now = new List<Player>();
			foreach (Player player in ship.m_players)
			{
				if (player != null && !player.IsDead() && !OffLimits)
				{
					now.Add(player);
				}
			}
			foreach (Player player in now)
			{
				if (welcomed.Add(player.GetZDOID()))
				{
					// The player the ship came to rescue is asked after instead (see SteerRescue)
					if (!IsRescued(player))
					{
						SayTo(player, SailingSpeech.Welcome);
					}
					nextTalk = Time.time + Random.Range(TalkMin, TalkMax);
					Plugin.Log.LogInfo("Sailing: " + player.GetPlayerName() + " came aboard " + boat.Key + " at " + Coords.Of(transform.position));
					TestLog.Count("Events", "Sailing players aboard");
				}
			}
			foreach (Player player in aboard)
			{
				if (player != null && !now.Contains(player) && LettingOff && !player.IsDead())
				{
					SayTo(player, SailingSpeech.Luck);
					Plugin.Log.LogInfo("Sailing: " + player.GetPlayerName() + " got off " + boat.Key + " at " + Coords.Of(transform.position));
					TestLog.Count("Events", "Sailing players let off");
				}
			}
			aboard.Clear();
			aboard.UnionWith(now);
			UpdateValhalla();
			if (now.Count == 0)
			{
				landPoints = null;
				return;
			}
			UpdateTalk(now);
			UpdateLastLand(now);
			UpdateDivert(now);
		}

		/// <summary>
		/// Has one of the crew but the one at the helm say a line to the players on board, when it has one
		/// </summary>
		/// <param name="line">The line</param>
		private void Say(string line)
		{
			Character speaker = Speaker(false);
			if (speaker != null && !string.IsNullOrEmpty(line))
			{
				VikingSpeech.SayFirst(speaker, line, VikingSpeech.CallTime, VikingSpeech.CallCull);
			}
		}

		/// <summary>
		/// Has one of the crew but the one at the helm say a line to a player - by name when they know them, and calling
		/// them what Vikings call a player they don't know otherwise (see VikingSpeech.WithStranger)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="line">Picks the line, from the player's name and whether the one saying it knows them</param>
		private void SayTo(Player player, System.Func<string, bool, string> line)
		{
			Character speaker = Speaker(false);
			if (speaker == null || player == null)
			{
				return;
			}
			string said = line(player.GetPlayerName(), VikingSpeech.Knows(speaker, player.GetPlayerID()));
			if (!string.IsNullOrEmpty(said))
			{
				VikingSpeech.SayFirst(speaker, said, VikingSpeech.CallTime, VikingSpeech.CallCull);
			}
		}

		/// <summary>
		/// Has one of the crew talk to one of the players on board every TalkMin to TalkMax seconds while it sails - about
		/// the bosses fallen, the villages and cities they passed through, their hunts and Valhalla - but not through a
		/// rescue, as it waits to let them off or as it cheers the edge of the world
		/// </summary>
		/// <param name="players">The players on board</param>
		private void UpdateTalk(List<Player> players)
		{
			if (Time.time < nextTalk || LettingOff || Celebrating || RescueNow != Rescue.None)
			{
				return;
			}
			nextTalk = Time.time + Random.Range(TalkMin, TalkMax);
			Player player = players[Random.Range(0, players.Count)];
			SayTo(player, TalkTo);
			TestLog.Count("Events", "Sailing talks aboard");
		}

		/// <summary>
		/// Picks what one of the crew says to a player - about a boss fallen in the world, a village they passed through,
		/// one of the world's cities, or their hunts and Valhalla (see SailingSpeech.Aboard)
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <param name="known">Whether the one saying it knows the player</param>
		/// <returns>The line</returns>
		public string TalkTo(string player, bool known)
		{
			string boss = FallenBoss();
			List<string> villages = TravelerPlaces.Candidates("");
			string village = ((villages.Count > 0) ? villages[Random.Range(0, villages.Count)] : "");
			List<string> cities = new List<string>((Valid() ? nview.GetZDO().GetString(CitiesKey, "") : "").Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries));
			string city = ((cities.Count > 0) ? cities[Random.Range(0, cities.Count)] : "");
			return(SailingSpeech.Aboard(player, known, boss, village, city));
		}

		/// <summary>
		/// Picks one of the bosses fallen in the world, at random
		/// </summary>
		/// <returns>What the Vikings call it, or "" when none has fallen</returns>
		private static string FallenBoss()
		{
			List<string> fallen = new List<string>();
			if (ZoneSystem.instance != null)
			{
				foreach (KeyValuePair<string, string> boss in Bosses)
				{
					if (ZoneSystem.instance.GetGlobalKey(boss.Key))
					{
						fallen.Add(boss.Value);
					}
				}
			}
			return((fallen.Count > 0) ? fallen[Random.Range(0, fallen.Count)] : "");
		}

		/// <summary>
		/// Works out the hardest biome every player on board is safe in, by the best piece of armor each wears (see
		/// SailingRules.SafeBiome) - the least of theirs
		/// </summary>
		/// <param name="players">The players on board</param>
		/// <returns>The biome, by VikingGear's order</returns>
		private static int SafeFor(List<Player> players)
		{
			int safe = int.MaxValue;
			foreach (Player player in players)
			{
				List<string> worn = new List<string>();
				foreach (ItemDrop.ItemData item in new[] { player.m_chestItem, player.m_legItem, player.m_helmetItem, player.m_shoulderItem })
				{
					if (item != null && item.m_dropPrefab != null)
					{
						worn.Add(item.m_dropPrefab.name);
					}
				}
				safe = Mathf.Min(safe, SailingRules.SafeBiome(worn));
			}
			return((safe == int.MaxValue) ? 0 : safe);
		}

		/// <summary>
		/// Looks along the rest of the ship's way, a few points each update starting from its end, for the last point
		/// within SailingRules.LastLandReach of land every player on board is safe in - where it turns to let them off -
		/// looking again whenever the biome they're safe in changes, until it has let them off once. With no such land,
		/// the crew tells them so once
		/// </summary>
		/// <param name="players">The players on board</param>
		private void UpdateLastLand(List<Player> players)
		{
			ZDO zdo = nview.GetZDO();
			if (zdo.GetBool(DroppedKey) || zdo.GetVec3(StopKey, Vector3.zero) != Vector3.zero || Celebrating || RescueNow != Rescue.None)
			{
				return;
			}
			int safe = SafeFor(players);
			if (landPoints == null && zdo.GetInt(SafeKey, -1) == safe)
			{
				return;
			}
			if (landPoints == null || landSafe != safe)
			{
				landSafe = safe;
				landPoints = SailingRules.Along(RestOfWay(), LandStep);
				landNext = landPoints.Count - 1;
				zdo.Set(DivertKey, Vector3.zero);
			}
			for (int i = 0; i < LandPointsEach && landNext >= 0; i++, landNext--)
			{
				Vector3 from = landPoints[landNext].Value;
				if (FindShore(from, safe, out Vector3 stop))
				{
					zdo.Set(SafeKey, safe);
					zdo.Set(DivertKey, from);
					zdo.Set(LandStopKey, stop);
					landPoints = null;
					Plugin.Log.LogInfo("Sailing: the last land on " + boat.Key + "'s way the players on board are safe in, up to " + Traveler.HomeName(safe) + ", is off " + Coords.Of(stop) + ", turned for at " + Coords.Of(from));
					return;
				}
			}
			if (landNext < 0)
			{
				zdo.Set(SafeKey, safe);
				landPoints = null;
				Plugin.Log.LogInfo("Sailing: no land on " + boat.Key + "'s way the players on board are safe in, up to " + Traveler.HomeName(safe));
				if (!zdo.GetBool(NoLandKey))
				{
					zdo.Set(NoLandKey, true);
					SayTo(players[0], SailingSpeech.NoLand);
				}
			}
		}

		/// <summary>
		/// Lists the rest of the ship's way, from where it is
		/// </summary>
		/// <returns>The points</returns>
		private List<Vector3> RestOfWay()
		{
			List<Vector3> rest = new List<Vector3> { transform.position };
			TravelRoad road = boat.Route();
			for (int i = Mathf.Max(1, boat.Leg); i < road.Count; i++)
			{
				rest.Add(road.Points[i]);
			}
			return(rest);
		}

		/// <summary>
		/// Checks whether the ship can stop at a point without its hull touching ground - StopDepth of water there, and
		/// HullDepth all around it out to HullReach, by the world's shape
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="water">The sea's surface</param>
		/// <returns>True when it can</returns>
		private static bool ClearOfShallows(Vector3 point, float water)
		{
			if (WorldGenerator.instance.GetHeight(point.x, point.z) > water - StopDepth)
			{
				return(false);
			}
			for (int i = 0; i < 8; i++)
			{
				Vector3 around = point + Quaternion.AngleAxis(45f * i, Vector3.up) * Vector3.forward * HullReach;
				if (WorldGenerator.instance.GetHeight(around.x, around.z) > water - HullDepth)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Looks around a point of the ship's way for the nearest land of a biome no harder than the one given, in rings
		/// LandRing apart out to SailingRules.LastLandReach, and for where off it the ship stops - the first water on the
		/// way back from the land toward the point where it's clear of the shallows (see ClearOfShallows)
		/// </summary>
		/// <param name="from">The point</param>
		/// <param name="safe">The hardest biome, by VikingGear's order</param>
		/// <param name="stop">Set to where the ship stops</param>
		/// <returns>True when there's such land</returns>
		private static bool FindShore(Vector3 from, int safe, out Vector3 stop)
		{
			stop = Vector3.zero;
			float water = ZoneSystem.instance.m_waterLevel;
			for (float ring = LandRing; ring <= SailingRules.LastLandReach; ring += LandRing)
			{
				for (int i = 0; i < LandWays; i++)
				{
					Vector3 way = Quaternion.AngleAxis(360f * i / LandWays, Vector3.up) * Vector3.forward;
					Vector3 land = from + way * ring;
					TravelRoute.Cell cell = TravelPlanner.Sample(land.x, land.z);
					if (!cell.Open || cell.Sea || cell.Biome > safe || WorldGenerator.instance.GetHeight(land.x, land.z) < water + 1f)
					{
						continue;
					}
					for (float back = 4f; back <= ring; back += 4f)
					{
						Vector3 point = land - way * back;
						TravelRoute.Cell at = TravelPlanner.Sample(point.x, point.z);
						if (at.Open && at.Sea && ClearOfShallows(point, water))
						{
							stop = new Vector3(point.x, water, point.z);
							return(true);
						}
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Turns the ship for the last land the players on board are safe in once it comes within DivertReach of where it
		/// turns, the crew telling them it's the last land before the edge
		/// </summary>
		/// <param name="players">The players on board</param>
		private void UpdateDivert(List<Player> players)
		{
			ZDO zdo = nview.GetZDO();
			Vector3 divert = zdo.GetVec3(DivertKey, Vector3.zero);
			if (divert == Vector3.zero || zdo.GetVec3(StopKey, Vector3.zero) != Vector3.zero || Utils.DistanceXZ(transform.position, divert) > DivertReach)
			{
				return;
			}
			zdo.Set(DivertKey, Vector3.zero);
			StopAt(zdo.GetVec3(LandStopKey, Vector3.zero));
			SayTo(players[0], SailingSpeech.LastLand);
		}

		/// <summary>
		/// Sends the ship to stop at a point to let players off, starting the search for its way there
		/// </summary>
		/// <param name="stop">Where it stops, on the water</param>
		internal void StopAt(Vector3 stop)
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(StopKey, stop);
			zdo.Set(StoppedAtKey, 0L);
			stopWay = SailingRoute.ToNearest(transform.position, Fireproof, TravelPlanner.Sample, (Vector3 point) => Utils.DistanceXZ(point, stop) <= SailingRoute.CellSize * 1.5f);
			stopNext = 1;
			onWay = null;
			emptySince = -1f;
			Plugin.Log.LogInfo("Sailing: " + boat.Key + " at " + Coords.Of(transform.position) + " turns to stop at " + Coords.Of(stop) + " and let players off");
		}

		/// <summary>
		/// Steers the ship itself in place of its way, on its owner - to where it stops to let players off and holding
		/// there while it waits, then on its new way from there to the edge of the world, through a rescue (see
		/// SteerRescue), or holding still for a player swimming up to it to climb aboard
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True while it steers</returns>
		public bool Steer(float dt)
		{
			if (!Valid())
			{
				return(false);
			}
			Vector3 stop = nview.GetZDO().GetVec3(StopKey, Vector3.zero);
			if (stop != Vector3.zero)
			{
				SteerToStop(dt, stop);
				return(true);
			}
			if (RescueNow != Rescue.None)
			{
				SteerRescue(dt);
				return(true);
			}
			return(HoldForSwimmer(dt));
		}

		/// <summary>
		/// Holds the ship still while a player not on it swims within BoardReach of it, for up to BoardHoldMost seconds
		/// each, braking to a stop so they can climb aboard - the crew calling them up the first time. A drakkar, which
		/// takes nobody aboard, holds for no one
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True while it holds</returns>
		private bool HoldForSwimmer(float dt)
		{
			if (Celebrating || OffLimits)
			{
				return(false);
			}
			bool holds = false;
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player == null || player.IsDead() || !player.IsSwimming() || ship.IsPlayerInBoat(player) || Utils.DistanceXZ(player.transform.position, transform.position) > BoardReach)
				{
					continue;
				}
				ZDOID id = player.GetZDOID();
				if (!heldFor.TryGetValue(id, out float since))
				{
					heldFor[id] = Time.time;
					since = Time.time;
					SayTo(player, SailingSpeech.ClimbAboard);
				}
				holds = (holds || Time.time - since < BoardHoldMost);
			}
			if (holds)
			{
				boat.SteerTo(dt, transform.position + transform.forward, Ship.Speed.Stop);
				boat.Brake(dt, 0f);
			}
			return(holds);
		}

		/// <summary>
		/// Sails the ship along its way to where it stops, taking in sail as it closes in and braking to a stop there (see
		/// SailingRules.ArriveSail), and holds it there StopWait seconds, or
		/// EmptyWait once nobody is on board, before finding its way on to the edge of the world and taking it. With no
		/// way there, it gives up stopping and keeps to its way
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="stop">Where it stops</param>
		private void SteerToStop(float dt, Vector3 stop)
		{
			ZDO zdo = nview.GetZDO();
			long stoppedAt = zdo.GetLong(StoppedAtKey, 0L);
			if (stoppedAt != 0L)
			{
				WaitAtStop(dt, stoppedAt);
				return;
			}
			// Taken over from another game, it finds its way there again
			if (stopWay == null)
			{
				StopAt(stop);
			}
			if (!stopWay.Done)
			{
				stopWay.Step(SailingLaunch.SearchBudget);
				boat.SteerTo(dt, stop, Ship.Speed.Stop);
				return;
			}
			if (!stopWay.Found)
			{
				Plugin.Log.LogInfo("Sailing: " + boat.Key + " found no way to stop at " + Coords.Of(stop) + ", and sails on");
				EndStop();
				return;
			}
			float distance = Utils.DistanceXZ(transform.position, stop);
			float speed = boat.FlatSpeed();
			if (distance <= StopReach && speed <= SailingRules.StoppedSpeed)
			{
				zdo.Set(StoppedAtKey, NetTime.Now());
				SayTo(PlayerAboard(), SailingSpeech.Ashore);
				Plugin.Log.LogInfo("Sailing: " + boat.Key + " stopped at " + Coords.Of(transform.position) + ", " + distance.ToString("F1") + "m from where it stops, to let players off");
				boat.SteerTo(dt, stop, Ship.Speed.Stop);
				return;
			}
			List<Vector3> points = stopWay.Points;
			while (stopNext < points.Count - 1 && Utils.DistanceXZ(transform.position, points[stopNext]) <= StopWaypoint)
			{
				stopNext++;
			}
			Vector3 target = ((stopNext < points.Count) ? points[stopNext] : stop);
			boat.SteerTo(dt, target, ((distance > FullSailFrom) ? Ship.Speed.Full : SailingRules.ArriveSail(distance, speed)));
			boat.Brake(dt, SailingRules.ArriveSpeed(distance));
		}

		/// <summary>
		/// Holds the ship where it lets players off until it has waited long enough, then finds its way on from there to
		/// the edge of the world, holding until it has it
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="stoppedAt">When it stopped, in ZNet time ticks</param>
		private void WaitAtStop(float dt, long stoppedAt)
		{
			boat.SteerTo(dt, transform.position + transform.forward, Ship.Speed.Stop);
			boat.Brake(dt, 0f);
			if (onWay == null)
			{
				emptySince = ((ship.m_players.Count > 0) ? -1f : ((emptySince < 0f) ? Time.time : emptySince));
				bool waited = (NetTime.Now() >= stoppedAt + NetTime.Ticks(StopWait));
				bool empty = (emptySince >= 0f && Time.time - emptySince >= EmptyWait);
				if (!waited && !empty)
				{
					return;
				}
				onWay = SailingRoute.ToEdge(transform.position, Fireproof, TravelPlanner.Sample);
			}
			if (!onWay.Step(SailingLaunch.SearchBudget))
			{
				return;
			}
			if (onWay.Found)
			{
				TravelRoad road = new TravelRoad();
				road.Add(transform.position, TravelLeg.Foot);
				foreach (Vector3 point in onWay.Points)
				{
					road.Add(new Vector3(point.x, transform.position.y, point.z), TravelLeg.Sea);
				}
				boat.Reroute(road);
			}
			Say(SailingSpeech.SailOn());
			Plugin.Log.LogInfo("Sailing: " + boat.Key + " sails on to the edge of the world with " + ship.m_players.Count + " players on board");
			EndStop();
		}

		/// <summary>
		/// Ends the ship's stop, so it keeps to its way and looks for land no more
		/// </summary>
		private void EndStop()
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(StopKey, Vector3.zero);
			zdo.Set(StoppedAtKey, 0L);
			zdo.Set(DroppedKey, true);
			stopWay = null;
			onWay = null;
			emptySince = -1f;
		}

		/// <summary>
		/// Gets one of the players on board, for a line to them
		/// </summary>
		/// <returns>The player, or null when there's none</returns>
		private Player PlayerAboard()
		{
			foreach (Player player in ship.m_players)
			{
				if (player != null)
				{
					return(player);
				}
			}
			return(null);
		}

		/// <summary>
		/// Has two or three of the crew call out to see everyone in Valhalla once, as the ship comes to the edge of the
		/// world
		/// </summary>
		private void UpdateValhalla()
		{
			ZDO zdo = nview.GetZDO();
			if (zdo.GetBool(ValhallaKey) || Utils.LengthXZ(transform.position) < SailingRules.ValhallaFrom)
			{
				return;
			}
			zdo.Set(ValhallaKey, true);
			List<Character> callers = new List<Character>();
			for (int seat = 0; seat < boat.Crew.Count; seat++)
			{
				Character member = boat.CrewMember(seat);
				if (member != null)
				{
					callers.Add(member);
				}
			}
			int count = Mathf.Min(callers.Count, Random.Range(2, 4));
			for (int i = 0; i < count; i++)
			{
				int pick = Random.Range(i, callers.Count);
				Character caller = callers[pick];
				callers[pick] = callers[i];
				callers[i] = caller;
				VikingSpeech.SayFirst(caller, SailingSpeech.Valhalla(), VikingSpeech.CallTime, VikingSpeech.CallCull);
			}
			Plugin.Log.LogInfo("Sailing: " + boat.Key + " sails off the edge of the world with " + ship.m_players.Count + " players on board");
			if (ship.m_players.Count > 0)
			{
				TestLog.Count("Events", "Sailing players taken over the edge");
			}
		}

		/// <summary>
		/// Has one of the crew standing at their seat cheer the edge of the world now and then as the ship nears it, or
		/// wave to a player on a leviathan as it passes them - on the viking's owner, as its life has it stand up (see
		/// Standing and VillageLife.RideAlong)
		/// </summary>
		/// <param name="viking">The viking</param>
		public void Gesture(Character viking)
		{
			if (nextCheer.TryGetValue(viking, out float next) && Time.time < next)
			{
				return;
			}
			nextCheer[viking] = Time.time + Random.Range(CheerMin, CheerMax);
			VikingPoses.Emote(viking, (Celebrating ? Cheers[Random.Range(0, Cheers.Length)] : WaveEmote));
		}
	}
}
