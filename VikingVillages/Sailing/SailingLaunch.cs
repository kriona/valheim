using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Sends a Sailing ship on the game of the player it comes to, as the server asks (see SailingEvent) - finding where
	/// it passes them out on the sea, ahead of where they look, and its way from there to the edge of the world
	/// </summary>
	/// <remarks>
	/// The way is planned a little at a time (see SailingRoute), and once it's found the ship is sent and the server told,
	/// or told there's no way to the edge when there's none - like from a lake the sea fills with no way out
	/// </remarks>
	internal static class SailingLaunch
	{
		/// <summary>
		/// How many squares of the map the search for a ship's way looks at each update
		/// </summary>
		internal const int SearchBudget = 3000;

		/// <summary>
		/// Where a ship passes a player is looked for - how near and far from them, in what steps, in meters, how many ways
		/// around them, and how deep the water there has to be, in meters
		/// </summary>
		private const float PassNearest = 30f;
		private const float PassFarthest = 90f;
		private const float PassStep = 15f;
		private const int PassWays = 24;
		private const float PassDepth = 4f;

		/// <summary>
		/// How much a spot farther from the player counts against it, against one more in front of where they look, in
		/// degrees a meter
		/// </summary>
		private const float PassFarCost = 0.5f;

		/// <summary>
		/// A ship being sent - what it comes for, the biome its Vikings come from, the server's token, the player it comes
		/// to, where it passes them, the world's cities its Vikings talk about and the search for its way from there
		/// </summary>
		private class Sending
		{
			public SailingEvent.Kind Kind;
			public int Biome;
			public long Token;
			public Player Player;
			public Vector3 Pass;
			public string Cities;
			public SailingRoute Route;
		}

		/// <summary>
		/// The ship being sent, or null
		/// </summary>
		private static Sending sending;

		/// <summary>
		/// Forgets the ship being sent, as a world is left
		/// </summary>
		public static void Forget()
		{
			sending = null;
		}

		/// <summary>
		/// Starts sending a ship to this game's player, as the server asks - its Vikings from the biome given or one
		/// picked at random (see SailingRules.PickBiome), finding where it passes them and starting the search for its way
		/// on from there to the edge of the world
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="kind">What it comes for (see SailingEvent.Kind)</param>
		/// <param name="biome">The biome its Vikings come from, by VikingGear's order, or -1 to pick one</param>
		/// <param name="at">Where the server last had the player</param>
		/// <param name="token">The server's token, sent back with the answer</param>
		/// <param name="cities">The names of the world's cities, one a line, for its Vikings to talk about</param>
		public static void OnSend(long sender, int kind, int biome, Vector3 at, long token, string cities)
		{
			Player player = Player.m_localPlayer;
			if (player == null || player.IsDead() || WorldGenerator.instance == null || ZoneSystem.instance == null)
			{
				SailingEvent.Answer(token, SailingEvent.Outcome.Failed);
				return;
			}
			SailingEvent.HeardCities(cities);
			Begin((SailingEvent.Kind)kind, ((biome < 0) ? SailingRules.PickBiome(Random.value) : biome), token, player, cities);
		}

		/// <summary>
		/// Checks whether a ship is being sent already, so another waits
		/// </summary>
		public static bool Busy
		{
			get
			{
				return(sending != null);
			}
		}

		/// <summary>
		/// Starts sending a ship to rescue this game's player, stranded at sea (see SailingStranded) - its Vikings from the
		/// biome given, or one picked by where the player is (see SailingRules.RescueBiome)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="biome">The biome its Vikings come from, by VikingGear's order, or -1 to pick one</param>
		public static void SendRescue(Player player, int biome)
		{
			if (WorldGenerator.instance == null || ZoneSystem.instance == null)
			{
				return;
			}
			if (biome < 0)
			{
				biome = SailingRules.RescueBiome(VikingGear.IndexOf(player.GetCurrentBiome()), SailingStranded.Boils(player), Random.value);
			}
			Plugin.Log.LogInfo("Sailing: sending a ship to rescue " + player.GetPlayerName() + " at " + Coords.Of(player.transform.position));
			TestLog.Count("Events", "Sailing rescues asked for");
			Begin(SailingEvent.Kind.Rescue, biome, 0L, player, SailingEvent.KnownCities);
		}

		/// <summary>
		/// Starts sending a ship to a player - finding where it passes them and starting the search for its way on from
		/// there to the edge of the world
		/// </summary>
		/// <param name="kind">What it comes for</param>
		/// <param name="biome">The biome its Vikings come from, by VikingGear's order</param>
		/// <param name="token">The server's token, or 0 for a ship this game sends itself</param>
		/// <param name="player">The player</param>
		/// <param name="cities">The names of the world's cities, one a line</param>
		private static void Begin(SailingEvent.Kind kind, int biome, long token, Player player, string cities)
		{
			if (!FindPass(player, out Vector3 pass))
			{
				Plugin.Log.LogInfo("Sailing: no water deep enough for a ship near " + player.GetPlayerName() + " at " + Coords.Of(player.transform.position) + Retry(kind));
				Finish(kind, token, SailingEvent.Outcome.NoRoute);
				return;
			}
			// A rescue keeps out of the boiling sea unless the player is in it, so it never takes them to the Ashlands
			bool boiling = (TravelTime.BoatSurvivesAshlands(biome) && (kind != SailingEvent.Kind.Rescue || SailingStranded.Boils(player)));
			sending = new Sending
			{
				Kind = kind,
				Biome = biome,
				Token = token,
				Player = player,
				Pass = pass,
				Cities = cities,
				Route = SailingRoute.ToEdge(pass, boiling, TravelPlanner.Sample)
			};
			Plugin.Log.LogInfo("Sailing: a " + TravelTime.BoatName(biome) + " from " + Traveler.HomeName(biome) + " is coming to " + player.GetPlayerName() + ", passing them at " + Coords.Of(pass) + " - planning its way to the edge of the world");
		}

		/// <summary>
		/// Says what comes of a ship that couldn't be sent, for the log
		/// </summary>
		/// <param name="kind">What it came for</param>
		/// <returns>The words, starting with a comma</returns>
		private static string Retry(SailingEvent.Kind kind)
		{
			return((kind == SailingEvent.Kind.Pass) ? ", so it tries again tomorrow" : ", so none comes");
		}

		/// <summary>
		/// Settles what became of a ship - answering the server about one it asked for, or telling it about one this game
		/// sent itself that's on the water, which counts as the day's ship (see SailingEvent.Came)
		/// </summary>
		/// <param name="kind">What it came for</param>
		/// <param name="token">The server's token, or 0 for a ship this game sent itself</param>
		/// <param name="outcome">What became of it</param>
		private static void Finish(SailingEvent.Kind kind, long token, SailingEvent.Outcome outcome)
		{
			if (kind == SailingEvent.Kind.Pass)
			{
				SailingEvent.Answer(token, outcome);
			}
			else if (outcome == SailingEvent.Outcome.Sent)
			{
				SailingEvent.Came(kind);
			}
		}

		/// <summary>
		/// Goes on with the search for a ship's way, sending it once it's found, or telling the server there's no way -
		/// call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (sending == null)
			{
				return;
			}
			if (sending.Player == null || WorldGenerator.instance == null)
			{
				Finish(sending.Kind, sending.Token, SailingEvent.Outcome.Failed);
				sending = null;
				return;
			}
			if (!sending.Route.Step(SearchBudget))
			{
				return;
			}
			Sending done = sending;
			sending = null;
			if (!done.Route.Found)
			{
				Plugin.Log.LogInfo("Sailing: no way to the edge of the world from " + Coords.Of(done.Pass) + " after looking at " + done.Route.Looked + " squares of the sea" + Retry(done.Kind));
				Finish(done.Kind, done.Token, SailingEvent.Outcome.NoRoute);
				return;
			}
			Finish(done.Kind, done.Token, Launch(done));
		}

		/// <summary>
		/// How far in from the edge of the ground loaded around the player a ship starts, in meters, the farthest out it's
		/// looked for, in what steps, and how many ways around them
		/// </summary>
		private const float StartMargin = 10f;
		private const float StartFarthest = 200f;
		private const float StartStep = 4f;
		private const int StartWays = 24;

		/// <summary>
		/// How far a ship has to sail at least to reach where it passes the player, in meters, and how much its turning off
		/// the way on from there counts against where it starts, against how far that is from where the player looks
		/// </summary>
		private const float StartLeast = 40f;
		private const float TurnCost = 0.5f;

		/// <summary>
		/// How far along its way past the player a ship's heading is read from, in meters
		/// </summary>
		private const float HeadingAhead = 60f;

		/// <summary>
		/// The most Vikings who hold torches at night on a ship
		/// </summary>
		internal const int TorchesMost = 4;

		/// <summary>
		/// Puts the ship on the water with its crew on board, once its way is found - starting from the edge of the ground
		/// loaded around the player, ahead of where they look when its way allows (see FindStart), sailing past them and
		/// on to the edge of the world
		/// </summary>
		/// <param name="done">The ship being sent</param>
		/// <returns>What became of it, for the server</returns>
		private static SailingEvent.Outcome Launch(Sending done)
		{
			if (ZNetScene.instance == null)
			{
				return(SailingEvent.Outcome.Failed);
			}
			GameObject shipPrefab = ZNetScene.instance.GetPrefab(TravelTime.BoatPrefab(done.Biome));
			GameObject vikingPrefab = ZNetScene.instance.GetPrefab(VikingCore.PCPrefabHash);
			if (shipPrefab == null || vikingPrefab == null)
			{
				Plugin.Log.LogWarning("Sailing: couldn't find the ship's or the Vikings' prefab");
				return(SailingEvent.Outcome.Failed);
			}
			List<Vector3> way = done.Route.Points;
			if (!FindStart(done.Player, done.Pass, Heading(way), out Vector3 start))
			{
				Plugin.Log.LogInfo("Sailing: no open water at the edge of the ground loaded around " + done.Player.GetPlayerName() + " for the ship to come from" + Retry(done.Kind));
				return(SailingEvent.Outcome.NoRoute);
			}
			TravelRoad road = new TravelRoad();
			road.Add(start, TravelLeg.Foot);
			// Its way starts where it passes the player, the first point it makes for
			foreach (Vector3 point in way)
			{
				road.Add(new Vector3(point.x, start.y, point.z), TravelLeg.Sea);
			}
			Vector3 last = road.Points[road.Count - 1];
			// A ship this game sends itself has no token from the server, so the time it's sent keeps its group its own
			string group = "sailing" + ((done.Token != 0L) ? done.Token : NetTime.Now());
			VikingBoat boat = VikingBoat.Build(shipPrefab, start, done.Pass - start, group, 0, new List<string>(), road, last, 0, 0, (int)done.Kind + 1);
			if (boat == null)
			{
				return(SailingEvent.Outcome.Failed);
			}
			// It comes in already riding the water and under sail, as if it had been sailing all along, with its crew
			// seated where it rides
			boat.Afloat();
			int crew = Mathf.Min(SailingRules.CrewSize(Random.value), boat.SeatCount);
			List<string> ids = new List<string>();
			List<ZDOID> zdos = new List<ZDOID>();
			for (int seat = 0; seat < crew; seat++)
			{
				SpawnCrew(vikingPrefab, boat, group, done.Biome, ids, zdos);
			}
			boat.SetCrew(ids);
			boat.SetUnderWay();
			ZDO zdo = boat.GetComponent<ZNetView>().GetZDO();
			float transit = Transit(road, done.Player.transform.position) / TravelTime.BoatSpeed(done.Biome);
			long now = NetTime.Now();
			zdo.Set(SailingShip.TokenKey, done.Token);
			zdo.Set(SailingShip.CitiesKey, done.Cities ?? "");
			zdo.Set(SailingShip.BiomeKey, done.Biome);
			zdo.Set(SailingShip.SpawnedAtKey, now);
			zdo.Set(SailingShip.TransitKey, transit);
			zdo.Set(SailingShip.NextModerKey, now + NetTime.Ticks(transit / 2f));
			zdo.Set(SailingShip.TorchSeatsKey, string.Join(",", TorchSeats(ids.Count, Random.value)));
			SailingShip.SetCrewZdos(zdo, zdos);
			if (done.Kind == SailingEvent.Kind.Rescue && boat.Sailing != null)
			{
				boat.Sailing.StartRescue(done.Player);
			}
			Plugin.Log.LogInfo("Sailing: a " + TravelTime.BoatName(done.Biome) + " with " + ids.Count + " Vikings from " + Traveler.HomeName(done.Biome) + " set out from " + Coords.Of(start) + " to pass " + done.Player.GetPlayerName() + " at " + Coords.Of(done.Pass) + ", " + Vector3.Distance(start, done.Player.transform.position).ToString("F0") + "m from them, and sail " + way.Count + " legs to the edge of the world, in reach for about " + transit.ToString("F0") + "s");
			TestLog.Count("Events", "Sailing ships sent");
			return(SailingEvent.Outcome.Sent);
		}

		/// <summary>
		/// Puts one of a ship's crew in its seat - a PC Viking rolled up for the ship's biome (see
		/// VikingSpawnCommand.BiomeFor), on no road and of no village
		/// </summary>
		/// <param name="prefab">The PC Vikings' prefab</param>
		/// <param name="boat">The ship</param>
		/// <param name="group">The ship's group</param>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <param name="ids">The crew's IDs so far, added to</param>
		/// <param name="zdos">The crew's ZDOs so far, added to</param>
		private static void SpawnCrew(GameObject prefab, VikingBoat boat, string group, int biome, List<string> ids, List<ZDOID> zdos)
		{
			Transform seat = boat.Seat(ids.Count);
			GameObject instance = Object.Instantiate(prefab, seat.position, seat.rotation);
			ZNetView view = instance.GetComponent<ZNetView>();
			string id = VikingIdentity.Ensure(view);
			if (id.Length == 0)
			{
				return;
			}
			ZDO zdo = view.GetZDO();
			// Like its ship, it's gone from the world once the game unloads it, never saved with it (see VikingBoat.Build)
			zdo.Persistent = false;
			zdo.Set(VikingSpawnCommand.BiomeKey, biome + 1);
			zdo.Set(VillageTravel.ConfusedKey, false);
			zdo.Set(VillageTravel.GroupKey, group);
			zdo.Set(VikingBoat.BoatKey, boat.Key);
			zdo.Set(VikingBoat.BoardKey, (int)Crossing.Aboard);
			NoLoot.Mark(zdo);
			ids.Add(id);
			zdos.Add(zdo.m_uid);
			VillageLife life = instance.GetComponent<VillageLife>();
			if (life != null)
			{
				life.SeatAt(boat, ids.Count - 1);
			}
		}

		/// <summary>
		/// Works out which way a ship heads as it passes the player - from the start of its way to the point
		/// HeadingAhead along it
		/// </summary>
		/// <param name="way">Its way, from where it passes the player</param>
		/// <returns>The heading, flat</returns>
		private static Vector3 Heading(List<Vector3> way)
		{
			Vector3 from = way[0];
			Vector3 to = way[way.Count - 1];
			float along = 0f;
			for (int i = 1; i < way.Count; i++)
			{
				along += Utils.DistanceXZ(way[i - 1], way[i]);
				if (along >= HeadingAhead)
				{
					to = way[i];
					break;
				}
			}
			Vector3 heading = to - from;
			heading.y = 0f;
			return((heading.sqrMagnitude > 0.01f) ? heading.normalized : Vector3.forward);
		}

		/// <summary>
		/// Finds where a ship starts - on water deep enough for it StartMargin in from the edge of the ground loaded
		/// around the player, at least StartLeast from where it passes them with nothing but open sea between, in the way
		/// that's as near where they look as it can be and turns the ship least to head on from there
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="pass">Where it passes them</param>
		/// <param name="heading">Which way it heads on from there</param>
		/// <param name="start">Set to where it starts, on the water</param>
		/// <returns>False when there's nowhere</returns>
		private static bool FindStart(Player player, Vector3 pass, Vector3 heading, out Vector3 start)
		{
			start = Vector3.zero;
			Vector3 at = player.transform.position;
			Vector3 looking = LookDirection(player);
			float water = ZoneSystem.instance.m_waterLevel;
			float best = float.MaxValue;
			for (int i = 0; i < StartWays; i++)
			{
				Vector3 way = Quaternion.AngleAxis(360f * i / StartWays, Vector3.up) * Vector3.forward;
				float reach = 0f;
				for (float out1 = StartStep; out1 <= StartFarthest; out1 += StartStep)
				{
					if (!ZNetScene.InActiveArea(at + way * out1, at))
					{
						break;
					}
					reach = out1;
				}
				Vector3 point = at + way * (reach - StartMargin);
				point.y = water;
				Vector3 toPass = pass - point;
				toPass.y = 0f;
				if (reach - StartMargin < PassNearest || toPass.magnitude < StartLeast || !DeepAt(point, water) || !OpenSeaBetween(point, pass, water))
				{
					continue;
				}
				float score = Vector3.Angle(looking, way) + Vector3.Angle(toPass, heading) * TurnCost;
				if (score < best)
				{
					best = score;
					start = point;
				}
			}
			return(best < float.MaxValue);
		}

		/// <summary>
		/// Checks whether the water at a point is deep enough for a ship, on the sea
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="water">The sea's surface</param>
		/// <returns>True when it is</returns>
		private static bool DeepAt(Vector3 point, float water)
		{
			TravelRoute.Cell cell = TravelPlanner.Sample(point.x, point.z);
			return(cell.Open && cell.Sea && WorldGenerator.instance.GetHeight(point.x, point.z) <= water - PassDepth);
		}

		/// <summary>
		/// Checks whether nothing but water deep enough for a ship lies between two points, looking every few meters
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <param name="water">The sea's surface</param>
		/// <returns>True when it does</returns>
		private static bool OpenSeaBetween(Vector3 a, Vector3 b, float water)
		{
			float length = Utils.DistanceXZ(a, b);
			int samples = Mathf.Max(1, Mathf.CeilToInt(length / 8f));
			for (int i = 0; i <= samples; i++)
			{
				if (!DeepAt(Vector3.Lerp(a, b, (float)i / samples), water))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Measures how far a ship sails along its way while it's within the ground loaded around the player - from where
		/// it starts to the first point of its way out of it, for how long it's expected to be in reach
		/// </summary>
		/// <param name="road">The ship's way</param>
		/// <param name="player">Where the player is</param>
		/// <returns>The distance, in meters</returns>
		private static float Transit(TravelRoad road, Vector3 player)
		{
			float length = 0f;
			for (int i = 1; i < road.Count; i++)
			{
				Vector3 from = road.Points[i - 1];
				Vector3 to = road.Points[i];
				float leg = Utils.DistanceXZ(from, to);
				if (ZNetScene.InActiveArea(to, player))
				{
					length += leg;
					continue;
				}
				// Partway along the leg it leaves the ground loaded around the player
				for (float along = StartStep; along < leg; along += StartStep)
				{
					if (!ZNetScene.InActiveArea(Vector3.Lerp(from, to, along / leg), player))
					{
						break;
					}
					length += StartStep;
				}
				break;
			}
			return(length);
		}

		/// <summary>
		/// Picks which seats hold torches at night - up to TorchesMost, never more than half the crew, never the helm's
		/// </summary>
		/// <param name="crew">How many Vikings sail on the ship</param>
		/// <param name="roll">A random number from 0 to 1, to pick them by</param>
		/// <returns>The seats, the helm being 0</returns>
		internal static List<int> TorchSeats(int crew, float roll)
		{
			int count = Mathf.Min(TorchesMost, crew / 2);
			List<int> seats = new List<int>();
			for (int seat = 1; seat < crew; seat++)
			{
				seats.Add(seat);
			}
			// A shuffle seeded by the roll, so the same roll always picks the same seats
			System.Random random = new System.Random((int)(Mathf.Clamp01(roll) * int.MaxValue));
			for (int i = seats.Count - 1; i > 0; i--)
			{
				int j = random.Next(i + 1);
				int kept = seats[i];
				seats[i] = seats[j];
				seats[j] = kept;
			}
			List<int> picked = seats.GetRange(0, Mathf.Min(count, seats.Count));
			picked.Sort();
			return(picked);
		}

		/// <summary>
		/// Finds where a ship passes a player - water deep enough for it, from PassNearest to PassFarthest from them, as far
		/// in front of where they look and as near them as it can be
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="pass">Set to the spot, on the water</param>
		/// <returns>False when there's none</returns>
		private static bool FindPass(Player player, out Vector3 pass)
		{
			pass = Vector3.zero;
			Vector3 at = player.transform.position;
			Vector3 looking = LookDirection(player);
			float water = ZoneSystem.instance.m_waterLevel;
			float best = float.MaxValue;
			for (float radius = PassNearest; radius <= PassFarthest; radius += PassStep)
			{
				for (int i = 0; i < PassWays; i++)
				{
					float angle = 360f * i / PassWays;
					Vector3 way = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;
					Vector3 point = at + way * radius;
					TravelRoute.Cell cell = TravelPlanner.Sample(point.x, point.z);
					if (!cell.Open || !cell.Sea || WorldGenerator.instance.GetHeight(point.x, point.z) > water - PassDepth)
					{
						continue;
					}
					float score = Vector3.Angle(looking, way) + radius * PassFarCost;
					if (score < best)
					{
						best = score;
						pass = new Vector3(point.x, water, point.z);
					}
				}
			}
			return(best < float.MaxValue);
		}

		/// <summary>
		/// Gets which way a player looks, across the ground - the camera's, for this game's own player
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The direction, flat</returns>
		internal static Vector3 LookDirection(Player player)
		{
			Vector3 forward = ((player == Player.m_localPlayer && GameCamera.instance != null) ? GameCamera.instance.transform.forward : player.transform.forward);
			forward.y = 0f;
			return((forward.sqrMagnitude > 0.0001f) ? forward.normalized : Vector3.forward);
		}
	}
}
