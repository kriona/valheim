using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out when a city's gates should be open - from 6:00 until night falls, at night only while one of its
	/// vikings is within PassReach of a gate on its way through them (see PassingKey), and shut for a raid once they're
	/// all in (see CITIES.md's Gates) - on the client that owns the city's anchor, noting it on the anchor (see
	/// WantOpenKey). A city just built starts with them as they should be, and after that a gate guard on watch opens or
	/// closes them (see VillageLife.FindGateWork and Work) - the gates never move on their own. Every piece of every gate moves together, each gate's two Darkwood Gates swinging
	/// inward side by side, and at night the guards open the gates for a player or one of the city's vikings who waves
	/// from outside, a Farmer working late or their guard waiting inside to go out, or a player who asks one of them,
	/// closing them again once HoldOpen has passed and no viking near is on its way through. While an enemy outside the
	/// walls is near one of the gates at night, they open only for players and a viking coming in who is nearer a gate
	/// than the enemy is (see CountsPassing). They're held as they are while a player or viking
	/// stands on a lowered drawbridge, and shut while one stands where a raised one would come down. Players can't move
	/// a gate's piece (see CityGateUsePatch), and the vikings only move them all through a guard working the gates (see
	/// KeptFromVikings)
	/// </summary>
	internal static class CityGates
	{
		/// <summary>
		/// The gate's doors and its drawbridge
		/// </summary>
		internal static readonly string[] GatePrefabs = { DarkwoodGatePrefab, DrawbridgePrefab };
		internal const string DarkwoodGatePrefab = "darkwood_gate";
		internal const string DrawbridgePrefab = "piece_drawbridge";
		internal static readonly int DarkwoodGateHash = DarkwoodGatePrefab.GetStableHashCode();
		internal static readonly int DrawbridgeHash = DrawbridgePrefab.GetStableHashCode();

		/// <summary>
		/// How far out from a Darkwood Gate the point it's opened away from stands, in meters, so it swings into the city
		/// </summary>
		private const float SwingFrom = 2f;

		/// <summary>
		/// On a door, that it's a piece of a city's gates (see CityBuilder)
		/// </summary>
		internal static readonly int GateKey = "kriona.VikingVillages.cityGatePiece".GetStableHashCode();

		/// <summary>
		/// On a city's anchor, whether its gates should be open, and when that was last set, in ZNet time ticks - 0 before
		/// it ever was
		/// </summary>
		private static readonly int WantOpenKey = "kriona.VikingVillages.cityGatesWantOpen".GetStableHashCode();
		private static readonly int WantedAtKey = "kriona.VikingVillages.cityGatesWantedAt".GetStableHashCode();

		/// <summary>
		/// How long the gates wait for the guard of a gate's first place - the one on the ground - to open or close them
		/// before the one on the wall comes down to, in seconds (see WorksGates)
		/// </summary>
		internal const float BackupAfter = 15f;

		/// <summary>
		/// How far below a lowered drawbridge's deck and above it a player still stands on it, in meters
		/// </summary>
		private const float BridgeBelow = 0.5f;
		private const float BridgeAbove = 2f;

		/// <summary>
		/// What a guard shouts at a player standing on the drawbridge while the gates should open or close, at most every
		/// GrumbleAgain seconds, and what the next guard remarks a RemarkDelay later, RemarkChance of the time
		/// </summary>
		internal const string MakeUpYourMind = "In or out, make up your mind!";
		internal static readonly string[] SameThing = { "My cat does the same thing.", "My dog does the same thing." };
		private const float GrumbleAgain = 15f;
		private const float RemarkDelay = 3f;
		private const float RemarkChance = 0.5f;

		/// <summary>
		/// The RPC asking the client that owns a city's anchor to hold its gates open
		/// </summary>
		private const string OpenRpc = "kriona.VikingVillages.CityGateOpen";

		/// <summary>
		/// Seconds between looks at the gates, how near where the plan puts a gate's piece the built one has to be, in
		/// meters, and how long the gates stay open for a player let through, in seconds
		/// </summary>
		private const float CheckInterval = 5f;
		private const float PieceMatch = 0.5f;
		private const float HoldOpen = 20f;

		/// <summary>
		/// On a city's viking, when it last found itself at night within PassReach of a gate on its way through the gates
		/// - outside the walls heading in, or a Farmer working late or the gate guard going out with them inside heading
		/// out - in ZNet time ticks (see VillageLife.CallAtGate). The gates stay open, or open, for it while that's within
		/// PassFresh, unless an enemy near a gate keeps it from counting (see CountsPassing)
		/// </summary>
		internal static readonly int PassingKey = "kriona.VikingVillages.cityGatePassing".GetStableHashCode();

		/// <summary>
		/// How near a gate one of the city's vikings has to be at night, on its way through the gates, for them to stay
		/// open for it, in meters, and how long its note that it's passing through counts, in seconds - longer than the
		/// gates' CheckInterval and the viking's look, so a note sent from another client is still fresh as it arrives
		/// </summary>
		internal const float PassReach = 50f;
		internal const double PassFresh = 10.0;

		/// <summary>
		/// How near a city's gate an enemy outside its walls holds back the way in and out through it, and how near the
		/// way from a spot outside to the gate nearest it, in meters (see WayInHeldBy)
		/// </summary>
		internal const float WayGateReach = 30f;
		internal const float WayClear = 20f;

		/// <summary>
		/// How far past the moat's far bank a city's viking shut out at night stands to call up to the guards, in meters
		/// </summary>
		internal const float CallPast = 3f;

		/// <summary>
		/// How far past the side of a gate's drawbridge a city's viking shut out on the stakes' strip between the walls and
		/// the moat stands to call up to the guards, in meters - clear of where the deck comes down and short of the
		/// nearest stakes (see CityPlan.StakeGateClear)
		/// </summary>
		internal const float StripCallAside = 1f;

		/// <summary>
		/// What a city's viking shut out at night shouts up to the guards as it waves
		/// </summary>
		internal static readonly string[] LetMeIn =
		{
			"Open the gates!",
			"Hey, up on the wall! Let me in!",
			"It's late - open up, will you?"
		};

		/// <summary>
		/// How near a gate a player's wave is written to the log with what came of it, in meters
		/// </summary>
		private const float WaveLogReach = 60f;

		/// <summary>
		/// How near a gate a player outside has to be for the guards to see them wave, and to call out to them, how near
		/// the gate a guard has to be, and how long before the guards call out to a player again, in meters and seconds
		/// </summary>
		internal const float WaveReach = 30f;
		private const float GreetReach = 20f;
		private const float GuardReach = 25f;
		private const float GreetAgain = 300f;

		/// <summary>
		/// What the guard on the wall shouts to a player coming to the gate at night - to a stranger, then to one it knows
		/// with "{0}" for their name - and what it calls down to the guard by the gate when the player waves, with "{name}"
		/// for that guard's name (see VikingSpeech.Address), or with no other guard there, says itself
		/// </summary>
		internal const string GreetStranger = "Greetings, traveler! Wave if you want us to let you enter the city.";
		internal const string GreetKnown = "Welcome back, {0}! Wave if you want us to let you enter again.";
		internal const string CallDown = "{name}, open the gates!";
		internal const string OpenAlone = "Hold on, I'll open the gates!";

		/// <summary>
		/// What a gate guard says when a player asks it at night to open the gates, with "{0}" for the player's name
		/// </summary>
		internal static readonly string[] OpenAnswers =
		{
			"Right away, {0}. Mind the drawbridge.",
			"Opening the gates for you, {0}. Don't dawdle.",
			"Out you go, {0}. We'll shut them behind you."
		};

		/// <summary>
		/// What a gate guard shouts as it reaches out to open or close the gates (see WorkLines) - opening them by day,
		/// at night, and through a raid for the vikings to go out and fight, and closing them at night and for a raid
		/// </summary>
		internal static readonly string[] OpenLines = { "Opening the gates!", "Lowering the drawbridge - stand clear!", "Gates opening!" };
		internal static readonly string[] NightOpenLines = { "Opening up - be quick about it!", "Gates opening - quickly now!", "Lowering the drawbridge! Mind your step in the dark!" };
		internal static readonly string[] SallyLines = { "Open the gates - out we go!", "Lower the drawbridge! At them!", "Gates opening - charge!" };
		internal static readonly string[] CloseLines = { "Closing the gates!", "Raising the drawbridge - stand clear!", "Gates closing for the night!" };
		internal static readonly string[] RaidCloseLines = { "Shut the gates! Raise the drawbridge!", "Bar the gates - they're coming!", "Gates closing! Let them come!" };

		/// <summary>
		/// Until when each city's gates are held open for a player, by its anchor, when each city's guards last called out
		/// to the local player and to a player on a drawbridge, the guards' remarks waiting to be said and when, the
		/// cities whose gates are held as they are for someone on or under a drawbridge, and when the gates are next
		/// looked at
		/// </summary>
		private static readonly Dictionary<ZDOID, float> heldUntil = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, float> greetedAt = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, float> grumbledAt = new Dictionary<ZDOID, float>();
		private static readonly List<KeyValuePair<Character, float>> remarks = new List<KeyValuePair<Character, float>>();
		private static readonly HashSet<ZDOID> heldBack = new HashSet<ZDOID>();
		private static float nextCheck;

		/// <summary>
		/// The viking each city's gates were last kept open at night for, by its anchor, so it's written to the log once
		/// </summary>
		private static readonly Dictionary<ZDOID, ZDOID> keptOpenFor = new Dictionary<ZDOID, ZDOID>();

		/// <summary>
		/// The viking and the enemy near a gate that each city's gates last weren't kept open at night over, by its anchor,
		/// so it's written to the log once
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<ZDOID, ZDOID>> keptShutOver = new Dictionary<ZDOID, KeyValuePair<ZDOID, ZDOID>>();

		/// <summary>
		/// The enemies outside each city's walls near one of its gates as last looked for, by its anchor, with when they're
		/// looked for again, in Time.time seconds, and how long that is after a look, in seconds (see EnemiesByGates)
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, List<Character>>> enemiesByGates = new Dictionary<ZDOID, KeyValuePair<float, List<Character>>>();
		private const float EnemyLookInterval = 1f;

		/// <summary>
		/// Each city's gate pieces as last found, by its anchor, kept while every one is still loaded (see DoorsOf)
		/// </summary>
		private static readonly Dictionary<ZDOID, List<Door>> doorsKept = new Dictionary<ZDOID, List<Door>>();

		/// <summary>
		/// For each city whose gates this client has seen all open, by its anchor, when the anchor last said whether they
		/// should be open (see WantedAtKey), in ZNet time ticks, and when this client first saw them all open after that,
		/// in Time.time seconds (see ReadyForQuests)
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<long, float>> openSince = new Dictionary<ZDOID, KeyValuePair<long, float>>();

		/// <summary>
		/// How far around each of a city's gate pieces the navmesh has to be built again since the gates opened before its
		/// quests work out their way out through them, and how far around one that moved it's built again next (see
		/// CityGateNavmesh), in meters - past the end of a lowered drawbridge's deck
		/// </summary>
		internal const float QuestTileReach = 10f;

		/// <summary>
		/// The colliders found in a drawbridge's crush box, and the layers of the characters it crushes, looked up on first
		/// use
		/// </summary>
		private static readonly Collider[] crushHits = new Collider[32];
		private static int crushMask;

		/// <summary>
		/// Registers the RPC for holding the gates open, as the game connects
		/// </summary>
		public static void Register()
		{
			if (ZRoutedRpc.instance == null)
			{
				return;
			}
			ZRoutedRpc.instance.Register<ZDOID>(OpenRpc, OnOpen);
		}

		/// <summary>
		/// Forgets the gates as the world is left
		/// </summary>
		public static void Forget()
		{
			heldUntil.Clear();
			greetedAt.Clear();
			grumbledAt.Clear();
			remarks.Clear();
			heldBack.Clear();
			keptOpenFor.Clear();
			keptShutOver.Clear();
			enemiesByGates.Clear();
			doorsKept.Clear();
			openSince.Clear();
			CityGateNavmesh.Forget();
		}

		/// <summary>
		/// Checks whether one of a city's vikings still counts as passing through the gates at night, from when it last
		/// noted it was (see PassingKey)
		/// </summary>
		/// <param name="at">When it last noted it, in ZNet time ticks - 0 when it never has</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <returns>True while it does</returns>
		internal static bool StillPassing(long at, long now)
		{
			return(at != 0L && now - at < System.TimeSpan.FromSeconds(PassFresh).Ticks);
		}

		/// <summary>
		/// Works out whether one of a city's vikings passing through the gates at night has them open for it - any with no
		/// enemy outside the walls near a gate, and otherwise only one coming in that's nearer its gate than the enemy is
		/// to the gate it's by, so it's in before the enemy is. The gates all open together, so an enemy by any of them
		/// counts
		/// </summary>
		/// <param name="outside">Whether the viking is outside the walls, coming in, rather than heading out</param>
		/// <param name="fromGate">How far the viking is from the gate nearest it, in meters</param>
		/// <param name="enemyFromGate">How far the enemy nearest a gate is from it, in meters, or null with none near one</param>
		/// <returns>True when it has</returns>
		internal static bool CountsPassing(bool outside, float fromGate, float? enemyFromGate)
		{
			return(!enemyFromGate.HasValue || (outside && fromGate < enemyFromGate.Value));
		}

		/// <summary>
		/// Works out how far a point is from the nearest of a city's gates
		/// </summary>
		/// <param name="gates">Where the gates stand, in the city's coordinates</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>The distance, in meters</returns>
		internal static float FromNearestGate(Vector2[] gates, Vector2 point)
		{
			float nearest = float.MaxValue;
			foreach (Vector2 gate in gates)
			{
				nearest = Mathf.Min(nearest, Vector2.Distance(gate, point));
			}
			return(nearest);
		}

		/// <summary>
		/// Finds the enemies outside a city's walls within WayGateReach of any of its gates that would hold the city back
		/// (see Village.FindHoldingEnemies), looking for them every EnemyLookInterval seconds
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>The enemies, none when the city's plan can't be made - not to be changed, and one may have died or
		/// unloaded since the look</returns>
		internal static List<Character> EnemiesByGates(Village city)
		{
			ZDOID id = city.Zdo.m_uid;
			if (enemiesByGates.TryGetValue(id, out KeyValuePair<float, List<Character>> kept) && Time.time < kept.Key)
			{
				return(kept.Value);
			}
			List<Character> enemies = new List<Character>();
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			if (plan != null)
			{
				Vector3 anchor = city.Zdo.GetPosition();
				enemies = city.FindHoldingEnemies((Vector3 at) => WithinGate(plan.Walls.Gates, new Vector2(at.x - anchor.x, at.z - anchor.z), WayGateReach) && !CityBounds.Inside(city, at));
				enemies.RemoveAll((Character enemy) => VillageLife.RunByNobody(enemy));
			}
			enemiesByGates[id] = new KeyValuePair<float, List<Character>>(Time.time + EnemyLookInterval, enemies);
			return(enemies);
		}

		/// <summary>
		/// Finds which of the enemies near a city's gates (see EnemiesByGates) is nearest one
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="fromGate">Set to how far it is from that gate, in meters, or null with no enemy</param>
		/// <returns>The enemy, or null when there's none</returns>
		internal static Character EnemyNearestGate(Village city, out float? fromGate)
		{
			fromGate = null;
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			if (plan == null)
			{
				return(null);
			}
			Vector3 anchor = city.Zdo.GetPosition();
			Character nearest = null;
			foreach (Character enemy in EnemiesByGates(city))
			{
				if (enemy == null || enemy.IsDead())
				{
					continue;
				}
				Vector3 at = enemy.transform.position;
				float distance = FromNearestGate(plan.Walls.Gates, new Vector2(at.x - anchor.x, at.z - anchor.z));
				if (!fromGate.HasValue || distance < fromGate.Value)
				{
					nearest = enemy;
					fromGate = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds the enemy that keeps a city's gates from opening at night for one of its vikings outside the walls coming
		/// in (see CountsPassing)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="position">Where the viking stands</param>
		/// <returns>The enemy, or null when the gates open for the viking</returns>
		internal static Character KeepsGatesShut(Village city, Vector3 position)
		{
			Character enemy = EnemyNearestGate(city, out float? enemyFromGate);
			if (enemy == null)
			{
				return(null);
			}
			Vector3 anchor = city.Zdo.GetPosition();
			float fromGate = FromNearestGate(CityBuilder.PlanOf(city.Zdo).Walls.Gates, new Vector2(position.x - anchor.x, position.z - anchor.z));
			return((CountsPassing(true, fromGate, enemyFromGate) ? null : enemy));
		}

		/// <summary>
		/// Checks whether a point is within PassReach of any of a city's gates
		/// </summary>
		/// <param name="gates">Where the gates stand, in the city's coordinates</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		internal static bool NearGate(Vector2[] gates, Vector2 point)
		{
			foreach (Vector2 gate in gates)
			{
				if ((gate - point).sqrMagnitude <= PassReach * PassReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out where a city's viking shut out at night stands to call up to the guards - straight out of the gate,
		/// CallPast beyond the moat
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gate">Where the gate stands on the line</param>
		/// <param name="moatTo">How far out from the line the moat's far bank is, in meters</param>
		/// <returns>The spot, in the city's coordinates</returns>
		internal static Vector2 CallPoint(CityLayout.Box line, Vector2 gate, float moatTo)
		{
			int side = CityMoat.SideOf(line, gate);
			Vector2 outward = ((side >= 0) ? CityLayout.Sides[side] : (gate - line.Center).normalized);
			return(gate + outward * (moatTo + CallPast));
		}

		/// <summary>
		/// Works out where a city's viking shut out at night stands to call up to the guards from where it is - on the
		/// stakes' strip between the walls and the moat, beside the gate's drawbridge on its own side of it, halfway
		/// across the strip, since the only way past the moat from there runs under the raised drawbridge, and otherwise
		/// CallPast beyond the moat (see CallPoint)
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gate">Where the gate stands on the line</param>
		/// <param name="stakesFrom">How far out from the line the stakes' strip starts, at the walls' outer face, in
		/// meters</param>
		/// <param name="moatFrom">How far out from the line the moat's near bank is, in meters</param>
		/// <param name="moatTo">How far out from the line the moat's far bank is, in meters</param>
		/// <param name="here">Where the viking stands, in the city's coordinates</param>
		/// <returns>The spot, in the city's coordinates</returns>
		internal static Vector2 CallPoint(CityLayout.Box line, Vector2 gate, float stakesFrom, float moatFrom, float moatTo, Vector2 here)
		{
			int side = CityMoat.SideOf(line, gate);
			if (side < 0 || line.Contains(here) || !line.Grow(moatFrom).Contains(here))
			{
				return(CallPoint(line, gate, moatTo));
			}
			Vector2 axis = CityWalls.AxisOf(side);
			float aside = CityPlan.DrawbridgeHalf + StripCallAside;
			float along = ((Vector2.Dot(here - gate, axis) < 0f) ? -aside : aside);
			return(gate + CityLayout.Sides[side] * ((stakesFrom + moatFrom) / 2f) + axis * along);
		}

		/// <summary>
		/// Works out whether a city's gates should be open - by day, from 6:00 until night falls, unless a raid is on,
		/// while one of its vikings is near a gate on its way through them at night, or is outside at all through a raid,
		/// while they're held open for a player, and through a raid once every archer has run out of arrows, so its
		/// vikings go out to fight (see CityRaid)
		/// </summary>
		/// <param name="day">Whether it's day</param>
		/// <param name="raid">Whether a raid is on the city</param>
		/// <param name="anyoneOut">Whether one of its vikings is kept the gates open for</param>
		/// <param name="held">Whether they're held open for a player</param>
		/// <param name="sally">Whether its vikings go out to fight the raid</param>
		/// <returns>True when they should</returns>
		internal static bool ShouldBeOpen(bool day, bool raid, bool anyoneOut, bool held, bool sally = false)
		{
			return((day && !raid) || anyoneOut || held || (raid && sally));
		}

		/// <summary>
		/// Checks whether closing a city's gates would shut one of its vikings out - one past the walls' line, but not one
		/// up on the walls or a tower jutting out past it (see CityRaid.OnWalls), or on a tower's lower floors where it
		/// juts out (see InTower)
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="moatFrom">How far out from the line the moat's near bank is, in meters</param>
		/// <param name="point">Where the viking stands, in the city's coordinates</param>
		/// <param name="rise">How far above the city's ground it stands, in meters</param>
		/// <returns>True when it would</returns>
		internal static bool ShutOut(CityLayout.Box line, float moatFrom, Vector2 point, float rise)
		{
			return(!line.Contains(point) && !CityRaid.OnWalls(line, moatFrom, 0f, point, rise) && !InTower(line, moatFrom, point, rise));
		}

		/// <summary>
		/// Checks whether a point is at least a depth inside a city's walls' line, clear of a gateway in it
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="depth">How far inside the line it has to be, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool InsideBy(CityLayout.Box line, Vector2 point, float depth)
		{
			return(line.Grow(-depth).Contains(point));
		}

		/// <summary>
		/// How far above the city's ground a tower's lowest floor stands at least, and how far from a corner of the walls'
		/// line a tower juts out past it, in meters - well short of the nearest gate, which stands at least a tower's arm
		/// from a corner (see CityWalls.Corners)
		/// </summary>
		internal const float TowerFloorRise = 1f;
		internal const float TowerReach = 4f;

		/// <summary>
		/// Checks whether a spot is inside one of a city's towers, on any of its floors, where it juts out past the walls'
		/// line at a corner - off the ground, out to the moat's near bank and within TowerReach of a corner. Only near a
		/// corner, as a gate's floors and drawbridge stand about as high as a tower's lowest floor, and one standing in a
		/// gateway outside the gates is shut out
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="moatFrom">How far out from the line the moat's near bank is, in meters</param>
		/// <param name="point">The spot, in the city's coordinates</param>
		/// <param name="rise">How far above the city's ground it is, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool InTower(CityLayout.Box line, float moatFrom, Vector2 point, float rise)
		{
			if (rise < TowerFloorRise || !line.Grow(moatFrom).Contains(point))
			{
				return(false);
			}
			Vector2[] corners = { line.Min, new Vector2(line.Max.x, line.Min.y), line.Max, new Vector2(line.Min.x, line.Max.y) };
			foreach (Vector2 corner in corners)
			{
				if (Vector2.Distance(corner, point) <= TowerReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out whether the gates of the built cities this client owns should be open, has the guards call out to the
		/// local player coming to a closed gate at night, and has the navmesh around gate pieces that have moved built
		/// again (see CityGateNavmesh) - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			SayRemarks();
			CityGateNavmesh.Update();
			if (Time.time < nextCheck || ZNetScene.instance == null || EnvMan.instance == null)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Value != null && CityAnchor.IsAnchor(instance.Key.GetPrefab()) && instance.Value.IsOwner() && CityBuilder.IsBuilt(instance.Key))
				{
					Check(instance.Key);
				}
			}
			Greet(Player.m_localPlayer);
		}

		/// <summary>
		/// Works out whether a city's gates should be open, noting it on its anchor for a gate guard to open or close them
		/// (see WantOpenKey), or the first time, once every gate piece is loaded, opening or closing them itself unless
		/// someone on or under a drawbridge holds them - and holds them open for a player who asked until HoldOpen after
		/// they've opened
		/// </summary>
		/// <param name="zdo">The city's anchor's ZDO</param>
		private static void Check(ZDO zdo)
		{
			CityPlan plan = CityBuilder.PlanOf(zdo);
			Village village = Village.ForFarm(zdo.GetPosition());
			if (plan == null || village == null)
			{
				return;
			}
			Vector3 anchor = zdo.GetPosition();
			bool day = !EnvMan.IsNight();
			bool raid = VillageRaids.On(village);
			bool anyoneOut = false;
			bool sally = false;
			ZDO outside = null;
			if (!day || raid)
			{
				List<ZDO> zdos = new List<ZDO>();
				VillageRespawn.ZdosNear(anchor, village.Radius + VillagePortals.FarmMatch, zdos);
				float level = zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
				long now = ZNet.instance.GetTime().Ticks;
				System.Predicate<ZDO> pastWalls = (ZDO other) => ShutOut(plan.Walls.Line, plan.MoatFrom, new Vector2(other.GetPosition().x - anchor.x, other.GetPosition().z - anchor.z), other.GetPosition().y - level);
				if (!raid)
				{
					// At night they stay open only for one near a gate on its way through, and any farther off waves to be let
					// in once it gets there - and with an enemy near a gate, only for one coming in ahead of it
					Character enemy = EnemyNearestGate(village, out float? enemyFromGate);
					System.Predicate<ZDO> counts = (ZDO other) => CountsPassing(pastWalls(other), FromNearestGate(plan.Walls.Gates, new Vector2(other.GetPosition().x - anchor.x, other.GetPosition().z - anchor.z)), enemyFromGate);
					List<ZDO> passing = zdos.FindAll((ZDO other) => CityFolk.IsTownsfolk(other) && StillPassing(other.GetLong(PassingKey), now));
					outside = passing.Find(counts);
					NoteKeptShut(zdo.m_uid, anchor, passing.Find((ZDO other) => !counts(other)), enemy, enemyFromGate);
				}
				else
				{
					// Through a raid they stay open until everyone is in
					outside = zdos.Find((ZDO other) => CityFolk.IsTownsfolk(other) && pastWalls(other));
				}
				anyoneOut = (outside != null);
				if (raid)
				{
					// Once every archer has run out of arrows, the gates open and the city's vikings go out to fight
					List<ZDO> archers = zdos.FindAll((ZDO other) => CityFolk.IsTownsfolk(other) && other.GetBool(CityRaid.BowKey));
					sally = CityRaid.AllOutOfArrows(archers.Count, archers.FindAll((ZDO other) => other.GetBool(CityRaid.NoArrowsKey)).Count);
				}
			}
			NoteKeptOpen(zdo.m_uid, anchor, outside, raid);
			if (zdo.GetBool(CityRaid.SallyKey) != sally)
			{
				zdo.Set(CityRaid.SallyKey, sally);
				Plugin.Log.LogInfo("City: the vikings of the city at " + Coords.Of(anchor) + (sally ? " go out to fight the raid, out of arrows" : " stay inside the walls"));
			}
			bool held = (heldUntil.TryGetValue(zdo.m_uid, out float until) && Time.time < until);
			// The gates are held open for a player from when they've opened, however long a guard took to get to them
			if (held)
			{
				List<Door> doors = DoorsOf(zdo, plan);
				if (doors == null || !AllAre(doors, true))
				{
					heldUntil[zdo.m_uid] = Time.time + HoldOpen;
				}
			}
			bool open = ShouldBeOpen(day, raid, anyoneOut, held, sally);
			bool first = (zdo.GetLong(WantedAtKey) == 0L);
			if (!first && zdo.GetBool(WantOpenKey) == open)
			{
				return;
			}
			// A city just built starts with its gates as they should be, before its guards have taken their posts
			List<Door> startDoors = (first ? DoorsOf(zdo, plan) : null);
			if (first && startDoors == null)
			{
				return;
			}
			zdo.Set(WantOpenKey, open);
			zdo.Set(WantedAtKey, ZNet.instance.GetTime().Ticks);
			if (first && HeldBy(village, open) == null)
			{
				int moved = SetAll(startDoors, open, anchor);
				Plugin.Log.LogInfo("City: the gates of the city at " + Coords.Of(anchor) + " start " + (open ? "open" : "shut") + ", moving " + moved + " of their " + startDoors.Count + " pieces");
				return;
			}
			Plugin.Log.LogInfo("City: the gates of the city at " + Coords.Of(anchor) + " should " + (open ? "open" : "close") + (raid ? " for a raid" : "") + (held ? " for a player" : "") + ", for a gate guard to " + (open ? "open" : "close") + " them");
		}

		/// <summary>
		/// Checks whether every one of a city's gate pieces is open, or every one closed
		/// </summary>
		/// <param name="doors">The pieces</param>
		/// <param name="open">True to check they're all open</param>
		/// <returns>True when they are</returns>
		private static bool AllAre(List<Door> doors, bool open)
		{
			return(doors.TrueForAll((Door door) => (door.m_nview.GetZDO().GetInt(ZDOVars.s_state) != 0) == open));
		}

		/// <summary>
		/// Finds a city's gate pieces, kept from the last time while every one is still loaded, so a piece built back
		/// after it broke is found again
		/// </summary>
		/// <param name="anchorZdo">The city's anchor's ZDO</param>
		/// <param name="plan">The city's plan</param>
		/// <returns>The pieces, or null while not all of them are loaded</returns>
		private static List<Door> DoorsOf(ZDO anchorZdo, CityPlan plan)
		{
			if (doorsKept.TryGetValue(anchorZdo.m_uid, out List<Door> kept) && kept.TrueForAll((Door door) => door != null && door.m_nview != null && door.m_nview.IsValid()))
			{
				return(kept);
			}
			List<Door> doors = Doors(plan, anchorZdo.GetPosition());
			if (doors == null)
			{
				doorsKept.Remove(anchorZdo.m_uid);
				return(null);
			}
			doorsKept[anchorZdo.m_uid] = doors;
			return(doors);
		}

		/// <summary>
		/// Checks whether the guard of a gate's place opens or closes the gates - the one on the ground at once, and the
		/// one on the wall once they've waited BackupAfter for that one
		/// </summary>
		/// <param name="place">The guard's place at its gate, 0 on the ground or 1 on the wall</param>
		/// <param name="waited">How long the gates have waited to be opened or closed, in seconds</param>
		/// <returns>True when it does</returns>
		internal static bool WorksGates(int place, double waited)
		{
			return(place == 0 || waited >= BackupAfter);
		}

		/// <summary>
		/// Picks the lines a gate guard shouts from as it reaches out to open or close the gates
		/// </summary>
		/// <param name="open">True when it opens them</param>
		/// <param name="raid">Whether a raid is on the city</param>
		/// <param name="night">Whether it's night</param>
		/// <returns>The lines</returns>
		internal static string[] WorkLines(bool open, bool raid, bool night)
		{
			if (open)
			{
				if (raid)
				{
					return(SallyLines);
				}
				return((night ? NightOpenLines : OpenLines));
			}
			return((raid ? RaidCloseLines : CloseLines));
		}

		/// <summary>
		/// Checks whether a city's gates are waiting for a guard to open or close them - any of their pieces isn't as
		/// the city's anchor says they should be (see WantOpenKey), one built back after it broke among them, which comes
		/// back shut
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="open">Set to whether they should be open</param>
		/// <param name="waited">Set to how long since that was set, in seconds</param>
		/// <returns>True when they are, false too while not all the pieces are loaded</returns>
		internal static bool NeedsWorking(Village city, out bool open, out double waited)
		{
			open = false;
			waited = 0.0;
			ZDO zdo = ((city != null) ? city.Zdo : null);
			if (zdo == null || ZNet.instance == null)
			{
				return(false);
			}
			long at = zdo.GetLong(WantedAtKey);
			CityPlan plan = CityBuilder.PlanOf(zdo);
			if (at == 0L || plan == null)
			{
				return(false);
			}
			open = zdo.GetBool(WantOpenKey);
			waited = (ZNet.instance.GetTime() - new System.DateTime(at)).TotalSeconds;
			List<Door> doors = DoorsOf(zdo, plan);
			return(doors != null && !AllAre(doors, open));
		}

		/// <summary>
		/// Checks whether a city's quests can work out their way out through its gates - every piece open, and the navmesh
		/// within QuestTileReach of each built again since this client first saw them all open, poking the tiles that
		/// haven't been so the game builds them. A city whose pieces aren't all loaded, as when one is broken, is ready,
		/// so its way out is worked out from the navmesh as it stands
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="why">Set to why it isn't ready, like "shut", or null when it is</param>
		/// <returns>True when it is</returns>
		internal static bool ReadyForQuests(Village city, out string why)
		{
			why = null;
			ZDO zdo = ((city != null) ? city.Zdo : null);
			CityPlan plan = ((zdo != null) ? CityBuilder.PlanOf(zdo) : null);
			List<Door> doors = ((plan != null) ? DoorsOf(zdo, plan) : null);
			if (doors == null)
			{
				return(true);
			}
			if (!AllAre(doors, true))
			{
				openSince.Remove(zdo.m_uid);
				why = "shut";
				return(false);
			}
			// The anchor notes a new time whenever the gates are to close or open, so with a new one they may have closed and
			// opened again unseen, and count as opened when they're first seen open after it
			long wantedAt = zdo.GetLong(WantedAtKey);
			if (!openSince.TryGetValue(zdo.m_uid, out KeyValuePair<long, float> seen) || seen.Key != wantedAt)
			{
				seen = new KeyValuePair<long, float>(wantedAt, Time.time);
				openSince[zdo.m_uid] = seen;
			}
			int stale = 0;
			foreach (Door door in doors)
			{
				if (!NavmeshPoints.TilesBuiltSince(door.transform.position, QuestTileReach, seen.Value, Pathfinding.AgentType.Humanoid))
				{
					stale++;
				}
			}
			if (stale > 0)
			{
				why = "open " + (Time.time - seen.Value).ToString("F0") + "s, with the navmesh around " + stale + " of their " + doors.Count + " pieces not built since";
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Finds why a city's gates can't open or close now - someone stands on a lowered drawbridge, which holds them as
		/// they are until they step off, with the guards shouting at a player, or, for opening, someone stands where a
		/// raised one would come down and crush them - writing it in the log once each time they're held
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="open">True when they're to open</param>
		/// <returns>Why, or null when they can</returns>
		internal static string HeldBy(Village city, bool open)
		{
			ZDO zdo = ((city != null) ? city.Zdo : null);
			CityPlan plan = ((zdo != null) ? CityBuilder.PlanOf(zdo) : null);
			List<Door> doors = ((plan != null) ? DoorsOf(zdo, plan) : null);
			if (doors == null)
			{
				return("not all of their pieces are loaded");
			}
			Vector3 anchor = zdo.GetPosition();
			foreach (Door door in doors)
			{
				Character standing = OnBridge(door);
				if (standing != null)
				{
					string why = TestLog.Name(standing, "F1") + " stands on the drawbridge at " + Coords.Of(door.transform.position, "F1");
					HoldBack(zdo.m_uid, anchor, "as they are - " + why);
					if (standing is Player)
					{
						Grumble(zdo.m_uid, door.transform.position);
					}
					return(why);
				}
			}
			if (open)
			{
				foreach (Door door in doors)
				{
					if (door.m_nview.GetZDO().GetInt(ZDOVars.s_state) != 0)
					{
						continue;
					}
					Character under = UnderBridge(door);
					if (under != null)
					{
						string why = TestLog.Name(under, "F1") + " stands where the drawbridge at " + Coords.Of(door.transform.position, "F1") + " comes down";
						HoldBack(zdo.m_uid, anchor, "shut - " + why);
						return(why);
					}
				}
			}
			heldBack.Remove(zdo.m_uid);
			return(null);
		}

		/// <summary>
		/// Has a gate guard open or close every piece of a city's gates together, as it works one of them - unless
		/// they're held as they are (see HeldBy)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="open">True to open them</param>
		/// <param name="guard">The guard working them</param>
		/// <returns>Why they didn't move, or null when they did</returns>
		internal static string Work(Village city, bool open, Character guard)
		{
			string why = HeldBy(city, open);
			if (why != null)
			{
				return(why);
			}
			ZDO zdo = city.Zdo;
			List<Door> doors = DoorsOf(zdo, CityBuilder.PlanOf(zdo));
			int moved = SetAll(doors, open, zdo.GetPosition());
			Plugin.Log.LogInfo("City: " + TestLog.Name(guard) + " " + (open ? "opened" : "closed") + " the gates of the city at " + Coords.Of(zdo.GetPosition()) + ", moving " + moved + " of their " + doors.Count + " pieces");
			TestLog.Count("City", "Gate guards " + (open ? "opened" : "closed") + " the gates");
			return(null);
		}

		/// <summary>
		/// Writes in the log that a city's gates are held for someone on or under a drawbridge, once each time they're
		/// held
		/// </summary>
		/// <param name="city">The city's anchor</param>
		/// <param name="anchor">Where its anchor stands</param>
		/// <param name="why">How they're held and for whom, like "shut - Ylva at (...) stands where ..."</param>
		private static void HoldBack(ZDOID city, Vector3 anchor, string why)
		{
			if (heldBack.Add(city))
			{
				Plugin.Log.LogInfo("City: holds the gates of the city at " + Coords.Of(anchor) + " " + why);
			}
		}

		/// <summary>
		/// Writes in the log which of a city's vikings its gates are kept open for at night or through a raid, once each
		/// time that changes
		/// </summary>
		/// <param name="city">The city's anchor</param>
		/// <param name="anchor">Where its anchor stands</param>
		/// <param name="outside">The viking outside the walls through a raid or passing through the gates at night, or null
		/// when there's none</param>
		/// <param name="raid">Whether a raid is on the city</param>
		private static void NoteKeptOpen(ZDOID city, Vector3 anchor, ZDO outside, bool raid)
		{
			if (outside == null)
			{
				keptOpenFor.Remove(city);
				return;
			}
			if (keptOpenFor.TryGetValue(city, out ZDOID kept) && kept == outside.m_uid)
			{
				return;
			}
			keptOpenFor[city] = outside.m_uid;
			string why = (raid ? "outside the walls" : "on their way through" + (outside.GetBool(CityLateWork.WorkingLateKey) ? ", working late" : ""));
			Plugin.Log.LogInfo("City: keeps the gates of the city at " + Coords.Of(anchor) + " open " + (raid ? "through a raid" : "at night") + " for " + TestLog.Name(outside) + " at " + Coords.Of(outside.GetPosition(), "F1") + ", " + why);
		}

		/// <summary>
		/// Writes in the log which of a city's vikings passing through its gates at night they aren't kept open for, and
		/// the enemy near a gate they're kept shut over (see CountsPassing), once each time either changes
		/// </summary>
		/// <param name="city">The city's anchor</param>
		/// <param name="anchor">Where its anchor stands</param>
		/// <param name="passing">The viking, or null when there's none</param>
		/// <param name="enemy">The enemy nearest a gate, or null when there's none</param>
		/// <param name="enemyFromGate">How far the enemy is from that gate, in meters, or null with none</param>
		private static void NoteKeptShut(ZDOID city, Vector3 anchor, ZDO passing, Character enemy, float? enemyFromGate)
		{
			if (passing == null || enemy == null)
			{
				keptShutOver.Remove(city);
				return;
			}
			KeyValuePair<ZDOID, ZDOID> over = new KeyValuePair<ZDOID, ZDOID>(passing.m_uid, enemy.GetZDOID());
			if (keptShutOver.TryGetValue(city, out KeyValuePair<ZDOID, ZDOID> kept) && kept.Equals(over))
			{
				return;
			}
			keptShutOver[city] = over;
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("City: doesn't keep the gates of the city at " + Coords.Of(anchor) + " open at night for " + TestLog.Name(passing) + " at " + Coords.Of(passing.GetPosition(), "F1") + ", with " + TestLog.Name(enemy) + ", " + enemyFromGate.GetValueOrDefault().ToString("F0") + "m from a gate");
			}
			TestLog.Count("City", "Vikings passing at night the gates weren't kept open for, an enemy near one");
		}

		/// <summary>
		/// Checks whether a door is one the vikings leave alone - any drawbridge, which crushes whoever stands where its
		/// deck comes down, and every piece of a city's gates, which move only all together (see CityGates)
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True when it is</returns>
		public static bool KeptFromVikings(Door door)
		{
			if (door == null || door.m_nview == null || !door.m_nview.IsValid())
			{
				return(false);
			}
			ZDO zdo = door.m_nview.GetZDO();
			return(KeptFromVikings(zdo.GetPrefab(), zdo.GetBool(GateKey)));
		}

		/// <summary>
		/// Checks whether a door is one the vikings leave alone, from its prefab and whether it's marked a piece of a
		/// city's gates
		/// </summary>
		/// <param name="prefab">The door's prefab hash</param>
		/// <param name="gatePiece">Whether it's marked a piece of a city's gates (see GateKey)</param>
		/// <returns>True when it is</returns>
		internal static bool KeptFromVikings(int prefab, bool gatePiece)
		{
			return(prefab == DrawbridgeHash || gatePiece);
		}

		/// <summary>
		/// Finds a player or living viking standing where a gate's piece that's a raised drawbridge would come down -
		/// in the box its crush hits as it's lowered, the way the game's Aoe looks for what it hits
		/// </summary>
		/// <param name="door">The gate's piece</param>
		/// <returns>The one standing there, or null when there's none or the piece isn't a raised drawbridge</returns>
		private static Character UnderBridge(Door door)
		{
			ZDO zdo = door.m_nview.GetZDO();
			if (zdo.GetPrefab() != DrawbridgeHash || zdo.GetInt(ZDOVars.s_state) != 0 || door.m_openEnable == null)
			{
				return(null);
			}
			Aoe crush = door.m_openEnable.GetComponent<Aoe>();
			if (crush == null || crush.m_useCollider == null)
			{
				return(null);
			}
			if (crushMask == 0)
			{
				crushMask = LayerMask.GetMask("character", "character_net", "character_ghost");
			}
			Transform box = crush.transform;
			int count = Physics.OverlapBoxNonAlloc(box.position + crush.m_useCollider.center, crush.m_useCollider.size / 2f, crushHits, box.rotation, crushMask);
			for (int i = 0; i < count; i++)
			{
				Character character = crushHits[i].GetComponentInParent<Character>();
				if (character != null && !character.IsDead() && (character is Player || VikingCore.IsLivingViking(character)))
				{
					return(character);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds a player or living viking standing on a gate's piece while it's a lowered drawbridge - within its bounds,
		/// from a little below its deck to a player's height above it - a player first
		/// </summary>
		/// <param name="door">The gate's piece</param>
		/// <returns>The one standing there, or null when there's none or the piece isn't a lowered drawbridge</returns>
		private static Character OnBridge(Door door)
		{
			if (door.m_nview.GetZDO().GetPrefab() != DrawbridgeHash || door.m_nview.GetZDO().GetInt(ZDOVars.s_state) == 0)
			{
				return(null);
			}
			Bounds? deck = null;
			foreach (Collider collider in door.GetComponentsInChildren<Collider>())
			{
				if (collider.enabled && !collider.isTrigger)
				{
					Bounds bounds = collider.bounds;
					if (deck.HasValue)
					{
						bounds.Encapsulate(deck.Value);
					}
					deck = bounds;
				}
			}
			if (!deck.HasValue)
			{
				return(null);
			}
			foreach (Player player in Player.GetAllPlayers())
			{
				if (!player.IsDead() && OnDeck(deck.Value, player.transform.position))
				{
					return(player);
				}
			}
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character != null && !character.IsDead() && VikingCore.IsLivingViking(character) && OnDeck(deck.Value, character.transform.position))
				{
					return(character);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a point stands on a lowered drawbridge's deck - within its bounds, from a little below it to a
		/// player's height above it
		/// </summary>
		/// <param name="deck">The bounds of the drawbridge's colliders</param>
		/// <param name="at">The point</param>
		/// <returns>True when it does</returns>
		private static bool OnDeck(Bounds deck, Vector3 at)
		{
			return(at.x >= deck.min.x && at.x <= deck.max.x && at.z >= deck.min.z && at.z <= deck.max.z && at.y >= deck.min.y - BridgeBelow && at.y <= deck.max.y + BridgeAbove);
		}

		/// <summary>
		/// Has the guard nearest a drawbridge a player stands on shout at them, at most every GrumbleAgain for each city -
		/// and now and then the next guard remark on it a moment later
		/// </summary>
		/// <param name="anchor">The city's anchor</param>
		/// <param name="bridge">Where the drawbridge stands</param>
		private static void Grumble(ZDOID anchor, Vector3 bridge)
		{
			if (grumbledAt.TryGetValue(anchor, out float at) && Time.time - at < GrumbleAgain)
			{
				return;
			}
			List<Character> guards = Guards(bridge);
			if (guards.Count == 0)
			{
				return;
			}
			grumbledAt[anchor] = Time.time;
			VikingSpeech.Say(guards[0], MakeUpYourMind, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			if (guards.Count > 1 && Random.value < RemarkChance)
			{
				remarks.Add(new KeyValuePair<Character, float>(guards[1], Time.time + RemarkDelay));
			}
		}

		/// <summary>
		/// Has the guards say the remarks waiting to be said once their time comes (see Grumble)
		/// </summary>
		private static void SayRemarks()
		{
			for (int i = remarks.Count - 1; i >= 0; i--)
			{
				if (Time.time < remarks[i].Value)
				{
					continue;
				}
				if (remarks[i].Key != null && !remarks[i].Key.IsDead())
				{
					VikingSpeech.Say(remarks[i].Key, SameThing[Random.Range(0, SameThing.Length)], VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
				remarks.RemoveAt(i);
			}
		}

		/// <summary>
		/// Finds every built piece of a city's gates
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="anchor">Where its anchor stands</param>
		/// <returns>The gates' doors and drawbridges, or null when any of them isn't loaded</returns>
		private static List<Door> Doors(CityPlan plan, Vector3 anchor)
		{
			List<Door> doors = new List<Door>();
			foreach (CityPlan.Item item in plan.Items)
			{
				if (item.Kind != CityPlan.ItemKind.Piece || item.Building >= 0 || System.Array.IndexOf(GatePrefabs, item.Part.Prefab) < 0)
				{
					continue;
				}
				Door door = FindDoor(anchor + new Vector3(item.Position.x, 0f, item.Position.z));
				if (door == null)
				{
					return(null);
				}
				doors.Add(door);
			}
			return(doors);
		}

		/// <summary>
		/// Opens or closes a city's gate pieces, taking each one's ownership as needed - a Darkwood Gate swinging into the
		/// city, so a gate's two swing the same way, side by side - and starts each moving at once rather than when the
		/// game next looks at it, so they all move together
		/// </summary>
		/// <param name="doors">The doors</param>
		/// <param name="open">True to open them</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <returns>How many moved</returns>
		private static int SetAll(List<Door> doors, bool open, Vector3 anchor)
		{
			int moved = 0;
			foreach (Door door in doors)
			{
				ZDO doorZdo = door.m_nview.GetZDO();
				int state = doorZdo.GetInt(ZDOVars.s_state);
				if ((state != 0) == open)
				{
					continue;
				}
				if (!door.m_nview.IsOwner())
				{
					door.m_nview.ClaimOwnership();
				}
				doorZdo.Set(ZDOVars.s_state, (open ? OpenState(door, anchor) : 0));
				door.UpdateState();
				moved++;
			}
			return(moved);
		}

		/// <summary>
		/// Works out the state a gate piece opens to - a Darkwood Gate's away from a point out past it from the city's
		/// middle, so it swings into the city, and a drawbridge's lowered
		/// </summary>
		/// <param name="door">The piece</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <returns>The state</returns>
		private static int OpenState(Door door, Vector3 anchor)
		{
			if (door.m_nview.GetZDO().GetPrefab() != DarkwoodGateHash)
			{
				return(1);
			}
			Vector3 position = door.transform.position;
			return(SwingInState(door.transform.forward, position, anchor));
		}

		/// <summary>
		/// Works out the state that swings a door into a city, the way the game opens it away from someone standing outside
		/// it (see DoorGeometry.OpenState)
		/// </summary>
		/// <param name="forward">The door's forward direction</param>
		/// <param name="position">The door's position</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <returns>1 or -1</returns>
		internal static int SwingInState(Vector3 forward, Vector3 position, Vector3 anchor)
		{
			Vector3 outward = new Vector3(position.x - anchor.x, 0f, position.z - anchor.z).normalized;
			return(DoorGeometry.OpenState(forward, position, position + outward * SwingFrom));
		}

		/// <summary>
		/// Finds the built door standing at a spot
		/// </summary>
		/// <param name="spot">The spot, its height ignored</param>
		/// <returns>The door, or null when none is loaded there</returns>
		private static Door FindDoor(Vector3 spot)
		{
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Value == null || Utils.DistanceXZ(instance.Key.GetPosition(), spot) > PieceMatch)
				{
					continue;
				}
				Door door = instance.Value.GetComponent<Door>();
				if (door != null && door.m_nview != null && door.m_nview.IsValid())
				{
					return(door);
				}
			}
			return(null);
		}

		/// <summary>
		/// Marks a gate piece a city's vikings just built back as a piece of its gates again, as the city built it (see
		/// GateKey) - it comes back shut whatever the rest are, so a gate guard puts it right (see NeedsWorking)
		/// </summary>
		/// <param name="instance">The piece just built back</param>
		/// <param name="village">Its village</param>
		/// <returns>True when it was a piece of the city's gates</returns>
		public static bool Restore(GameObject instance, Village village)
		{
			if (village == null || !village.IsCity() || village.Zdo == null || instance.GetComponent<Door>() == null || System.Array.IndexOf(GatePrefabs, Utils.GetPrefabName(instance)) < 0)
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			ZNetView view = instance.GetComponent<ZNetView>();
			if (plan == null || view == null || view.GetZDO() == null)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector3 at = instance.transform.position;
			bool gate = plan.Items.Exists((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Piece && item.Building < 0 && item.Part.Prefab == Utils.GetPrefabName(instance) && Utils.DistanceXZ(anchor + new Vector3(item.Position.x, 0f, item.Position.z), at) <= PieceMatch);
			if (!gate)
			{
				return(false);
			}
			view.GetZDO().Set(GateKey, true);
			return(true);
		}

		/// <summary>
		/// Checks whether a door is a piece of a city's gates - a Darkwood Gate or drawbridge the city built at a gate,
		/// which only a gate guard working the gates moves, so players can't open or close it (see CityGateUsePatch)
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True when it is</returns>
		public static bool IsGatePiece(Door door)
		{
			return(door != null && door.m_nview != null && door.m_nview.IsValid() && door.m_nview.GetZDO().GetBool(GateKey));
		}

		/// <summary>
		/// Finds the nearest of a city's gates to a point, in world space on the city's level ground
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="point">The point</param>
		/// <param name="gate">The gate's opening</param>
		/// <returns>False when the city's plan can't be made</returns>
		internal static bool NearestGate(Village city, Vector3 point, out Vector3 gate)
		{
			gate = Vector3.zero;
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			if (plan == null)
			{
				return(false);
			}
			Vector3 anchor = city.Zdo.GetPosition();
			float level = city.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			float best = float.MaxValue;
			foreach (Vector2 opening in plan.Walls.Gates)
			{
				Vector3 at = new Vector3(anchor.x + opening.x, level, anchor.z + opening.y);
				float distance = Utils.DistanceXZ(at, point);
				if (distance < best)
				{
					best = distance;
					gate = at;
				}
			}
			return(true);
		}

		/// <summary>
		/// Finds an enemy outside a city's walls that holds back the way into it from a spot outside - one that would hold
		/// the city back (see Village.FindHoldingEnemy) on the way from the spot to the gate nearest it (see OnWayIn) - so
		/// a viking coming to the city, or a quest setting out, uses a spot by another gate
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="spot">The spot outside</param>
		/// <param name="gate">Set to the gate nearest the spot, in world space on the city's level ground</param>
		/// <returns>The enemy, or null when none holds the way, or the city's plan can't be made or has no gates</returns>
		internal static Character WayInHeldBy(Village city, Vector3 spot, out Vector3 gate)
		{
			gate = Vector3.zero;
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			if (plan == null || plan.Walls.Gates.Length == 0 || !NearestGate(city, spot, out gate))
			{
				return(null);
			}
			Vector2 from = new Vector2(spot.x, spot.z);
			Vector2 to = new Vector2(gate.x, gate.z);
			return(city.FindHoldingEnemy((Vector3 at) => OnWayIn(from, to, new Vector2(at.x, at.z), WayGateReach, WayClear) && !CityBounds.Inside(city, at)));
		}

		/// <summary>
		/// Checks whether an enemy stands on the way into a city from a spot outside - within a reach of the gate the way
		/// goes through, or within a distance of the straight way from the spot to the gate
		/// </summary>
		/// <param name="spot">The spot outside</param>
		/// <param name="gate">The gate</param>
		/// <param name="enemy">Where the enemy stands</param>
		/// <param name="gateReach">How near the gate holds the way, in meters</param>
		/// <param name="wayClear">How near the way holds it, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool OnWayIn(Vector2 spot, Vector2 gate, Vector2 enemy, float gateReach, float wayClear)
		{
			if ((enemy - gate).sqrMagnitude <= gateReach * gateReach)
			{
				return(true);
			}
			Vector2 way = gate - spot;
			float length = way.sqrMagnitude;
			float along = ((length > 0f) ? Mathf.Clamp01(Vector2.Dot(enemy - spot, way) / length) : 0f);
			return((enemy - (spot + way * along)).sqrMagnitude <= wayClear * wayClear);
		}

		/// <summary>
		/// Finds the enemies outside a city's walls holding back the way through each of its gates - those that would hold
		/// the city back (see Village.FindHoldingEnemies) within WayGateReach of the gate
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>The enemies by each gate, in the order of the plan's gates, or null when the city's plan can't be made
		/// or has no gates</returns>
		internal static List<List<Character>> GateHolders(Village city)
		{
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			if (plan == null || plan.Walls.Gates.Length == 0)
			{
				return(null);
			}
			Vector3 anchor = city.Zdo.GetPosition();
			Vector2[] gates = new Vector2[plan.Walls.Gates.Length];
			List<List<Character>> byGate = new List<List<Character>>();
			for (int i = 0; i < gates.Length; i++)
			{
				gates[i] = new Vector2(anchor.x + plan.Walls.Gates[i].x, anchor.z + plan.Walls.Gates[i].y);
				byGate.Add(new List<Character>());
			}
			foreach (Character enemy in city.FindHoldingEnemies((Vector3 at) => WithinGate(gates, new Vector2(at.x, at.z), WayGateReach) && !CityBounds.Inside(city, at)))
			{
				Vector2 stands = new Vector2(enemy.transform.position.x, enemy.transform.position.z);
				for (int i = 0; i < gates.Length; i++)
				{
					if ((gates[i] - stands).sqrMagnitude <= WayGateReach * WayGateReach)
					{
						byGate[i].Add(enemy);
					}
				}
			}
			return(byGate);
		}

		/// <summary>
		/// Checks whether a point is within a reach of any of a city's gates
		/// </summary>
		/// <param name="gates">Where the gates stand</param>
		/// <param name="point">The point</param>
		/// <param name="reach">The reach, in meters</param>
		/// <returns>True when it is</returns>
		private static bool WithinGate(Vector2[] gates, Vector2 point, float reach)
		{
			foreach (Vector2 gate in gates)
			{
				if ((gate - point).sqrMagnitude <= reach * reach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a city's gates are closed, by the loaded piece nearest a gate - looked for among the doors that
		/// have woken (see VikingDoors.Loaded), since a search of the whole scene takes tens of milliseconds in a city
		/// </summary>
		/// <param name="gate">The gate's opening</param>
		/// <returns>True when they are, false too when no piece is loaded</returns>
		internal static bool Closed(Vector3 gate)
		{
			Door nearest = null;
			float best = float.MaxValue;
			foreach (Door door in VikingDoors.Loaded())
			{
				if (!door || door.m_nview == null || !door.m_nview.IsValid())
				{
					continue;
				}
				int prefab = door.m_nview.GetZDO().GetPrefab();
				if (prefab != DarkwoodGateHash && prefab != DrawbridgeHash)
				{
					continue;
				}
				float distance = Utils.DistanceXZ(door.transform.position, gate);
				if (distance < best)
				{
					best = distance;
					nearest = door;
				}
			}
			return(nearest != null && best <= GuardReach && nearest.m_nview.GetZDO().GetInt(ZDOVars.s_state) == 0);
		}

		/// <summary>
		/// Finds the Watch vikings of a city near a gate, nearest first
		/// </summary>
		/// <param name="gate">The gate's opening</param>
		/// <returns>The guards</returns>
		private static List<Character> Guards(Vector3 gate)
		{
			List<Character> guards = new List<Character>();
			foreach (Character character in Character.GetAllCharacters())
			{
				ZNetView view = character.GetComponent<ZNetView>();
				ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
				if (zdo != null && !character.IsDead() && CityFolk.IsTownsfolk(zdo) && CityProfessions.Of(zdo) == CityProfessions.Profession.Watch && Utils.DistanceXZ(character.transform.position, gate) <= GuardReach)
				{
					guards.Add(character);
				}
			}
			guards.Sort((Character a, Character b) => Utils.DistanceXZ(a.transform.position, gate).CompareTo(Utils.DistanceXZ(b.transform.position, gate)));
			return(guards);
		}

		/// <summary>
		/// Finds the city whose closed gate a player stands outside, near enough to be seen, at night
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="reach">How near the gate they have to be</param>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's opening</param>
		/// <returns>False when they're at no such gate</returns>
		private static bool AtClosedGate(Player player, float reach, out Village city, out Vector3 gate)
		{
			gate = Vector3.zero;
			city = null;
			if (player == null || !EnvMan.IsNight())
			{
				return(false);
			}
			Vector3 position = player.transform.position;
			foreach (Village village in Village.Loaded())
			{
				if (village.IsCity() && !CityBounds.Inside(village, position) && NearestGate(village, position, out gate) && Utils.DistanceXZ(gate, position) <= reach && Closed(gate))
				{
					city = village;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Has the guard nearest a closed gate call out to the local player coming to it from outside at night, at most
		/// every GreetAgain for each city
		/// </summary>
		/// <param name="player">The local player</param>
		private static void Greet(Player player)
		{
			if (!AtClosedGate(player, GreetReach, out Village city, out Vector3 gate))
			{
				return;
			}
			if (greetedAt.TryGetValue(city.Zdo.m_uid, out float at) && Time.time - at < GreetAgain)
			{
				return;
			}
			List<Character> guards = Guards(gate);
			if (guards.Count == 0)
			{
				return;
			}
			greetedAt[city.Zdo.m_uid] = Time.time;
			bool known = VikingSpeech.Knows(guards[0], player.GetPlayerID());
			string line = (known ? string.Format(GreetKnown, player.GetPlayerName()) : GreetStranger);
			VikingSpeech.Say(guards[0], line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
		}

		/// <summary>
		/// Has the guards let in the local player waving outside a city's closed gate at night - the nearest guard calls to
		/// the next one to open the gates, and they're held open for a while. A wave within WaveLogReach of a city's gate
		/// is written to the log with what came of it (see WaveRefusal)
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>True when a guard saw it</returns>
		public static bool Waved(Player player)
		{
			if (player == null || !NearestCityGate(player.transform.position, out Village city, out Vector3 gate))
			{
				return(false);
			}
			float distance = Utils.DistanceXZ(gate, player.transform.position);
			string why = LetIn(city, gate, player.transform.position, player.GetPlayerName());
			if (why != null && distance <= WaveLogReach)
			{
				Plugin.Log.LogInfo("City: " + player.GetPlayerName() + " waved " + distance.ToString("F0") + "m from the gate at " + Coords.Of(gate) + " of the city at " + Coords.Of(city.Zdo.GetPosition()) + ", but " + why);
			}
			return(why == null);
		}

		/// <summary>
		/// Has the guards let in one of a city's vikings shut out at night, waving outside a closed gate the way a player
		/// does (see Waved), unless an enemy near a gate keeps them shut for it (see KeepsGatesShut)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>Why the guards didn't open the gates, or null when they did</returns>
		public static string VikingWaved(Character viking)
		{
			if (viking == null || !NearestCityGate(viking.transform.position, out Village city, out Vector3 gate))
			{
				return("no city is loaded");
			}
			Character enemy = KeepsGatesShut(city, viking.transform.position);
			if (enemy != null)
			{
				return(TestLog.Label(enemy) + " is nearer a gate than they are");
			}
			return(LetIn(city, gate, viking.transform.position, TestLog.Name(viking)));
		}

		/// <summary>
		/// Has the guards let in someone waving outside a city's closed gate at night - the nearest guard calls to the next
		/// one to open the gates, or opens them itself with no other there, and they're held open for a while (see
		/// WaveRefusal)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's opening</param>
		/// <param name="position">Where the one waving stands</param>
		/// <param name="who">Who waved, for the log</param>
		/// <returns>Why the guards didn't open the gates, or null when they did</returns>
		private static string LetIn(Village city, Vector3 gate, Vector3 position, string who)
		{
			string why = WaveRefusal(city, gate, position, out List<Character> guards);
			if (why != null)
			{
				return(why);
			}
			string line = ((guards.Count > 1) ? VikingSpeech.Address(CallDown, VikingNames.CallName(guards[1]), "", "", "", "") : OpenAlone);
			VikingSpeech.Say(guards[0], line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			Plugin.Log.LogInfo("City: " + who + " waved " + Utils.DistanceXZ(gate, position).ToString("F0") + "m from the gate at " + Coords.Of(gate) + " of the city at " + Coords.Of(city.Zdo.GetPosition()) + ", and " + TestLog.Name(guards[0]) + " has the gates opened");
			Open(city);
			return(null);
		}

		/// <summary>
		/// Finds the loaded city with a gate nearest a point, and that gate
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="city">The city</param>
		/// <param name="gate">Its gate's opening</param>
		/// <returns>False when no city is loaded</returns>
		private static bool NearestCityGate(Vector3 point, out Village city, out Vector3 gate)
		{
			city = null;
			gate = Vector3.zero;
			float best = float.MaxValue;
			foreach (Village village in Village.Loaded())
			{
				if (village.IsCity() && NearestGate(village, point, out Vector3 at) && Utils.DistanceXZ(at, point) < best)
				{
					best = Utils.DistanceXZ(at, point);
					city = village;
					gate = at;
				}
			}
			return(city != null);
		}

		/// <summary>
		/// Works out why the guards don't open a city's gates for a player waving near one - it's day, the player is
		/// inside the walls or farther than WaveReach from the gate, the gate isn't closed, or no guard is within GuardReach
		/// of it, naming the nearest of the city's Watch
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's opening</param>
		/// <param name="position">Where the player stands</param>
		/// <param name="guards">Set to the guards near the gate, nearest first</param>
		/// <returns>Why, or null when they open them</returns>
		private static string WaveRefusal(Village city, Vector3 gate, Vector3 position, out List<Character> guards)
		{
			guards = new List<Character>();
			if (!EnvMan.IsNight())
			{
				return("it's day, and the guards only open the gates for a wave at night");
			}
			if (CityBounds.Inside(city, position))
			{
				return("they're inside the walls");
			}
			if (Utils.DistanceXZ(gate, position) > WaveReach)
			{
				return("they're farther than " + WaveReach.ToString("F0") + "m from it for the guards to see");
			}
			if (!Closed(gate))
			{
				return("the gate isn't closed, or none of its pieces is loaded");
			}
			guards = Guards(gate);
			if (guards.Count > 0)
			{
				return(null);
			}
			Character nearest = null;
			foreach (Character character in Character.GetAllCharacters())
			{
				ZNetView view = character.GetComponent<ZNetView>();
				ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
				if (zdo != null && !character.IsDead() && CityFolk.IsTownsfolk(zdo) && CityProfessions.Of(zdo) == CityProfessions.Profession.Watch && (nearest == null || Utils.DistanceXZ(character.transform.position, gate) < Utils.DistanceXZ(nearest.transform.position, gate)))
				{
					nearest = character;
				}
			}
			return("no gate guard is within " + GuardReach.ToString("F0") + "m of it to see - " + ((nearest != null) ? "the nearest of the Watch is " + TestLog.Name(nearest) + ", " + Utils.DistanceXZ(nearest.transform.position, gate).ToString("F0") + "m away" : "none of the Watch is loaded"));
		}

		/// <summary>
		/// Checks whether a city's gates are closed at night where one of its guards stands, for asking the guard to open
		/// them
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="guard">Where the guard stands</param>
		/// <returns>True when they are</returns>
		public static bool ClosedNear(Village city, Vector3 guard)
		{
			return(EnvMan.IsNight() && NearestGate(city, guard, out Vector3 gate) && Utils.DistanceXZ(gate, guard) <= GuardReach && Closed(gate));
		}

		/// <summary>
		/// Asks the client that owns a city's anchor to hold its gates open for a player for a while
		/// </summary>
		/// <param name="city">The city</param>
		public static void Open(Village city)
		{
			if (ZRoutedRpc.instance != null && city != null && city.Zdo != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, OpenRpc, city.Zdo.m_uid);
			}
		}

		/// <summary>
		/// Holds a city's gates open for a while on the client that owns its anchor, and has a gate guard open them now
		/// </summary>
		/// <param name="sender">Who asked</param>
		/// <param name="anchor">The city's anchor</param>
		private static void OnOpen(long sender, ZDOID anchor)
		{
			ZDO zdo = ((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(anchor) : null);
			if (zdo == null || !zdo.IsOwner())
			{
				return;
			}
			heldUntil[anchor] = Time.time + HoldOpen;
			Check(zdo);
		}
	}
}
