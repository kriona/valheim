using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out when a city's gates should be open - from 6:00 until night falls, at night each only while it's held for
	/// someone who waved at it (see CityGateHolds), and shut for a raid but for the gate nearest each of its vikings
	/// still outside (see PLAINS_CITIES.md's Gates) - on the client that owns the city's anchor, noting it on the anchor (see
	/// WantOpenKey). A city just built starts with them as they should be, and after that a gate guard on watch opens or
	/// closes them (see VillageLife.FindGateWork and Work) - the gates never move on their own. By day, as they close at
	/// nightfall, and through a raid while they should all be open or all shut, every piece of every gate moves together
	/// (see TogetherKey), each gate's two Darkwood Gates swinging inward side by side. Through a raid with only some to
	/// be open, each gate's guards see to their own. At night the guards of a gate open only that one, for a player or
	/// viking who waves from outside, a Farmer working late or their guard waving inside to go out, or a player who asks
	/// one of them, closing it again behind them. While an enemy outside the walls is near a gate at night, it opens only
	/// for players and a viking coming in who is nearer it than the enemy is (see CountsPassing). The gates are held as
	/// they are while a player or viking stands on a lowered drawbridge, or at night in the gateway of one closing, and
	/// shut while one stands where a raised drawbridge would come down (see HeldBy). Players can't move a gate's piece
	/// (see CityGateUsePatch), and the vikings only move them through a guard working the gates (see KeptFromVikings)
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
		/// On a city's anchor, which of its gates should be open, as a bit for each, when that was last set for each of
		/// them, in ZNet time ticks - 0 before it ever was - and whether they all move together (see MovesTogether)
		/// </summary>
		private static readonly int WantOpenKey = "kriona.VikingVillages.cityGatesWantOpen".GetStableHashCode();
		private static readonly int[] WantedAtKeys =
		{
			"kriona.VikingVillages.cityGateWantedAt0".GetStableHashCode(),
			"kriona.VikingVillages.cityGateWantedAt1".GetStableHashCode(),
			"kriona.VikingVillages.cityGateWantedAt2".GetStableHashCode(),
			"kriona.VikingVillages.cityGateWantedAt3".GetStableHashCode()
		};
		private static readonly int TogetherKey = "kriona.VikingVillages.cityGatesTogether".GetStableHashCode();

		/// <summary>
		/// How long the gates wait for the guard of a gate's first place - the one on the ground - to open or close them
		/// before the one on the wall comes down to, and how long a gate waits at night for its own guards before those of
		/// another see to it, in seconds (see WorksGates)
		/// </summary>
		internal const float BackupAfter = 15f;
		internal const float OthersAfter = 30f;

		/// <summary>
		/// How far in from the walls' line a gateway reaches, short of where the guards stand to work the gates, and how
		/// far above the city's ground, below the walkway over it, in meters (see InGateway)
		/// </summary>
		internal const float GatewayIn = 3f;
		internal const float GatewayRise = 3f;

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
		/// The RPCs asking the client that owns a city's anchor to hold one of its gates open for someone, and to let go of
		/// the gates held for them
		/// </summary>
		private const string OpenRpc = "kriona.VikingVillages.CityGateOpen";
		private const string LetGoRpc = "kriona.VikingVillages.CityGateLetGo";

		/// <summary>
		/// Seconds between looks at the gates, and how near where the plan puts a gate's piece the built one has to be, in
		/// meters
		/// </summary>
		private const float CheckInterval = 5f;
		private const float PieceMatch = 0.5f;

		/// <summary>
		/// How near a city's gate an enemy outside its walls holds back the way in and out through it, and how near the
		/// way from a spot outside to the gate nearest it, in meters (see WayInHeldBy)
		/// </summary>
		internal const float WayGateReach = 30f;
		internal const float WayClear = 20f;

		/// <summary>
		/// How far past the moat's far bank a city's viking shut out at night stands to call up to the guards, in meters -
		/// far enough that one stopping VillageLife.GateCallReach short of it is clear of where the drawbridge comes down
		/// (see UnderLanding)
		/// </summary>
		internal const float CallPast = 5f;

		/// <summary>
		/// How near the spot on the stakes' strip a viking or guest shut out there calls from, in meters - nearer than
		/// past the moat, since the drawbridge comes down beside it
		/// </summary>
		internal const float StripCallReach = 0.5f;

		/// <summary>
		/// Where a drawbridge's deck comes down, from the prefab - how far out from the walls' line a gate's drawbridge
		/// stands, how far out from there its lowered deck reaches and how much farther counts, and how far below where it
		/// stands its crush reaches and how far above someone still stands under it, in meters
		/// </summary>
		internal const float BridgeOut = 1.25f;
		internal const float BridgeLength = 9.56f;
		internal const float LandingMargin = 0.3f;
		internal const float LandingBelow = 0.85f;
		internal const float LandingAbove = 2f;

		/// <summary>
		/// How long someone about to call at a gate steps out from where its drawbridge comes down before giving up on the
		/// gate, in seconds
		/// </summary>
		internal const float StepClearMost = 5f;

		/// <summary>
		/// How long a viking that isn't calling waits at most, clear of where a drawbridge comes down, for a gate that
		/// should open to - long enough for another gate's guards to step in (see OthersAfter) - how long it, or one that
		/// called (see WaitsForDeck), stays there once the gate opens, as the deck comes down, and how long after giving up
		/// it isn't stopped again, in seconds
		/// </summary>
		internal const float BridgeWaitMost = 40f;
		internal const float BridgeFall = 1.5f;
		internal const float BridgeWaitAgain = 60f;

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
		/// What a city's viking on its way out at night calls to the guards from inside the gate as it waves
		/// </summary>
		internal static readonly string[] LetMeOut =
		{
			"Let me out, will you?",
			"Heading out! Open the gate!",
			"I still have work out there. Open up!",
			"Open the gate, I won't be long!"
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
		internal const float GuardReach = 25f;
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
		/// When each city's guards last called out to the local player and to a player on a drawbridge, by its anchor, the
		/// guards' remarks waiting to be said and when, the gates held as they are for someone in the way, by the anchor
		/// and the gate's index, or -1 for all of them moving together, and when the gates are next looked at
		/// </summary>
		private static readonly Dictionary<ZDOID, float> greetedAt = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, float> grumbledAt = new Dictionary<ZDOID, float>();
		private static readonly List<KeyValuePair<Character, float>> remarks = new List<KeyValuePair<Character, float>>();
		private static readonly HashSet<KeyValuePair<ZDOID, int>> heldBack = new HashSet<KeyValuePair<ZDOID, int>>();
		private static float nextCheck;

		/// <summary>
		/// The index of the gate kept open through a raid for each of a city's vikings outside its walls, by the city's
		/// anchor and then the viking (see KeptOpen)
		/// </summary>
		private static readonly Dictionary<ZDOID, Dictionary<ZDOID, int>> keptOpenFor = new Dictionary<ZDOID, Dictionary<ZDOID, int>>();

		/// <summary>
		/// Which of each city's gates have a guard near as last looked for, by its anchor, with when they're looked for
		/// again, in Time.time seconds (see Guarded)
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, bool[]>> guardedGates = new Dictionary<ZDOID, KeyValuePair<float, bool[]>>();

		/// <summary>
		/// The enemies outside each city's walls near one of its gates as last looked for, by its anchor, with when they're
		/// looked for again, in Time.time seconds, and how long that is after a look, in seconds (see EnemiesByGates)
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, List<Character>>> enemiesByGates = new Dictionary<ZDOID, KeyValuePair<float, List<Character>>>();
		private const float EnemyLookInterval = 1f;

		/// <summary>
		/// A city's gate pieces, all of them and those of each gate, by its index
		/// </summary>
		private class Pieces
		{
			public List<Door> All = new List<Door>();
			public List<List<Door>> ByGate = new List<List<Door>>();
		}

		/// <summary>
		/// Each city's gate pieces as last found, by its anchor, kept while every one is still loaded (see PiecesOf)
		/// </summary>
		private static readonly Dictionary<ZDOID, Pieces> piecesKept = new Dictionary<ZDOID, Pieces>();

		/// <summary>
		/// For each city whose gates this client has seen all open, by its anchor, when the anchor last said whether any
		/// of them should be open (see WantedAt), in ZNet time ticks, and when this client first saw them all open after
		/// that, in Time.time seconds (see ReadyForQuests)
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<long, float>> openSince = new Dictionary<ZDOID, KeyValuePair<long, float>>();

		/// <summary>
		/// How far around each of a city's gate pieces the navmesh has to be built again since the gates opened before its
		/// quests work out their way out through them, and how far around one that moved it's built again next (see
		/// CityGateNavmesh), in meters - past the end of a lowered drawbridge's deck
		/// </summary>
		internal const float QuestTileReach = 10f;

		/// <summary>
		/// The colliders found where a drawbridge comes down, and the layers of the characters it crushes, looked up on
		/// first use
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
			ZRoutedRpc.instance.Register<ZDOID, int, ZDOID, bool, bool>(OpenRpc, OnOpen);
			ZRoutedRpc.instance.Register<ZDOID, ZDOID>(LetGoRpc, OnLetGo);
		}

		/// <summary>
		/// Forgets the gates as the world is left
		/// </summary>
		public static void Forget()
		{
			CityGateHolds.Forget();
			greetedAt.Clear();
			grumbledAt.Clear();
			remarks.Clear();
			heldBack.Clear();
			keptOpenFor.Clear();
			guardedGates.Clear();
			enemiesByGates.Clear();
			piecesKept.Clear();
			openSince.Clear();
			CityGateNavmesh.Forget();
		}

		/// <summary>
		/// Works out whether a gate opens at night for one of a city's vikings passing through it - any with no enemy
		/// outside the walls near that gate, and otherwise only one outside that's nearer the gate than the enemy is, so
		/// it's in before the enemy is
		/// </summary>
		/// <param name="outside">Whether the viking is outside the walls</param>
		/// <param name="fromGate">How far the viking is from the gate, in meters</param>
		/// <param name="enemyFromGate">How far the enemy nearest the gate is from it, in meters, or null with none near it</param>
		/// <returns>True when it does</returns>
		internal static bool CountsPassing(bool outside, float fromGate, float? enemyFromGate)
		{
			return(!enemyFromGate.HasValue || (outside && fromGate < enemyFromGate.Value));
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
		/// Finds which of the enemies near a city's gates (see EnemiesByGates) is nearest one of the gates, within
		/// WayGateReach of it
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="plan">Its plan</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="fromGate">Set to how far it is from the gate, in meters, or null with no enemy</param>
		/// <returns>The enemy, or null when there's none</returns>
		internal static Character EnemyNearGate(Village city, CityPlan plan, int gate, out float? fromGate)
		{
			fromGate = null;
			Vector3 anchor = city.Zdo.GetPosition();
			Character nearest = null;
			foreach (Character enemy in EnemiesByGates(city))
			{
				if (enemy == null || enemy.IsDead())
				{
					continue;
				}
				Vector3 at = enemy.transform.position;
				float distance = Vector2.Distance(plan.Walls.Gates[gate], new Vector2(at.x - anchor.x, at.z - anchor.z));
				if (distance <= WayGateReach && (!fromGate.HasValue || distance < fromGate.Value))
				{
					nearest = enemy;
					fromGate = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds the enemy that keeps one of a city's gates from opening at night for one of its vikings (see
		/// CountsPassing)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="plan">Its plan</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="outside">Whether the viking is outside the walls</param>
		/// <returns>The enemy, or null when the gate opens for the viking</returns>
		internal static Character KeepsGateShut(Village city, CityPlan plan, int gate, Vector3 position, bool outside)
		{
			Character enemy = EnemyNearGate(city, plan, gate, out float? enemyFromGate);
			if (enemy == null)
			{
				return(null);
			}
			Vector3 anchor = city.Zdo.GetPosition();
			float fromGate = Vector2.Distance(plan.Walls.Gates[gate], new Vector2(position.x - anchor.x, position.z - anchor.z));
			return((CountsPassing(outside, fromGate, enemyFromGate) ? null : enemy));
		}

		/// <summary>
		/// Gets where one of a city's gates stands, in world space on the city's level ground
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="plan">Its plan</param>
		/// <param name="gate">The gate's index</param>
		/// <returns>The gate's opening</returns>
		internal static Vector3 GateAt(Village city, CityPlan plan, int gate)
		{
			Vector3 anchor = city.Zdo.GetPosition();
			Vector2 at = plan.Walls.Gates[gate];
			return(new Vector3(anchor.x + at.x, city.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y), anchor.z + at.y));
		}

		/// <summary>
		/// Finds which of a city's gates have a guard near to see a wave (see Guards), looking every EnemyLookInterval
		/// seconds
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="plan">Its plan</param>
		/// <returns>Whether each gate has one, by its index</returns>
		internal static bool[] Guarded(Village city, CityPlan plan)
		{
			ZDOID id = city.Zdo.m_uid;
			if (guardedGates.TryGetValue(id, out KeyValuePair<float, bool[]> kept) && Time.time < kept.Key && kept.Value.Length == plan.Walls.Gates.Length)
			{
				return(kept.Value);
			}
			bool[] guarded = new bool[plan.Walls.Gates.Length];
			for (int gate = 0; gate < guarded.Length; gate++)
			{
				guarded[gate] = (Guards(city, GateAt(city, plan, gate)).Count > 0);
			}
			guardedGates[id] = new KeyValuePair<float, bool[]>(Time.time + EnemyLookInterval, guarded);
			return(guarded);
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
		/// Works out how near the spot it calls from (see CallPoint) someone shut out at night has to get
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="moatFrom">How far out from the line the moat's near bank is, in meters</param>
		/// <param name="here">Where they stand, in the city's coordinates</param>
		/// <returns>StripCallReach on the stakes' strip, and otherwise VillageLife.GateCallReach, in meters</returns>
		internal static float CallReach(CityLayout.Box line, float moatFrom, Vector2 here)
		{
			bool onStrip = (!line.Contains(here) && line.Grow(moatFrom).Contains(here));
			return(onStrip ? StripCallReach : VillageLife.GateCallReach);
		}

		/// <summary>
		/// Works out whether someone at a gate that has just opened stays where they called from until its drawbridge's deck
		/// is down, for BridgeFall seconds from when they saw it open, unless they're in danger
		/// </summary>
		/// <param name="called">Whether they stood where they call from, waiting for it</param>
		/// <param name="openFor">How long since they first saw it open, in seconds</param>
		/// <param name="danger">Whether they're fighting, running from danger or were hurt lately</param>
		/// <returns>True while they do</returns>
		internal static bool WaitsForDeck(bool called, float openFor, bool danger)
		{
			return(called && !danger && openFor < BridgeFall);
		}

		/// <summary>
		/// Checks whether someone outside a city's gate stands where its drawbridge comes down, their body reaching into
		/// the box UnderBridge looks in, seen from above
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gate">Where the gate stands on the line</param>
		/// <param name="here">Where they stand, in the city's coordinates</param>
		/// <param name="body">How far their body reaches out from its middle, in meters</param>
		/// <returns>True when they do</returns>
		internal static bool UnderLanding(CityLayout.Box line, Vector2 gate, Vector2 here, float body)
		{
			int side = CityMoat.SideOf(line, gate);
			if (side < 0)
			{
				return(false);
			}
			Vector2 offset = here - gate;
			float outward = Vector2.Dot(offset, CityLayout.Sides[side]) - BridgeOut;
			float along = Mathf.Abs(Vector2.Dot(offset, CityWalls.AxisOf(side)));
			return(outward > -body && outward < BridgeLength + LandingMargin + body && along < CityPlan.DrawbridgeHalf + body);
		}

		/// <summary>
		/// Checks whether a viking or guest outside one of a city's gates stands where its drawbridge comes down, which
		/// holds the gate shut (see HeldBy)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="character">The viking or guest</param>
		/// <returns>True when it does</returns>
		internal static bool UnderLanding(Village city, int gate, Character character)
		{
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			if (plan == null || gate < 0 || gate >= plan.Walls.Gates.Length)
			{
				return(false);
			}
			Vector3 anchor = city.Zdo.GetPosition();
			Vector3 offset = character.transform.position - anchor;
			// One up on the walls over the gate, or down in the moat, isn't where the deck lands
			if (Mathf.Abs(character.transform.position.y - city.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y)) > LandingAbove)
			{
				return(false);
			}
			return(UnderLanding(plan.Walls.Line, plan.Walls.Gates[gate], new Vector2(offset.x, offset.z), FireSafety.Body(character)));
		}

		/// <summary>
		/// Works out which of a city's gates should be open - all of them by day, from 6:00 until night falls, unless a raid
		/// is on. Through a raid only those its vikings outside come in through (see KeptOpen) and those held open for a
		/// player are, or all of them once every archer has run out of arrows, so its vikings go out to fight (see
		/// CityRaid). At night outside a raid, only those held open for someone who waved are (see CityGateHolds)
		/// </summary>
		/// <param name="gates">How many gates it has</param>
		/// <param name="day">Whether it's day</param>
		/// <param name="raid">Whether a raid is on the city</param>
		/// <param name="held">The gates held open, a bit for each</param>
		/// <param name="wayIn">The gates its vikings outside come in through in a raid, a bit for each</param>
		/// <param name="sally">Whether its vikings go out to fight the raid</param>
		/// <returns>The gates that should, a bit for each</returns>
		internal static int ShouldBeOpen(int gates, bool day, bool raid, int held, int wayIn = 0, bool sally = false)
		{
			int all = (1 << gates) - 1;
			if (raid)
			{
				return(sally ? all : (held | wayIn));
			}
			return(day ? all : held);
		}

		/// <summary>
		/// Works out whether a city's gates all move together - by day, through a raid while they should all be open or all
		/// shut, and afterward until they've all shut for the night, unless one of them is to open for someone first
		/// </summary>
		/// <param name="gates">How many gates it has</param>
		/// <param name="day">Whether it's day</param>
		/// <param name="raid">Whether a raid is on the city</param>
		/// <param name="was">Whether they moved together at the last look</param>
		/// <param name="allShut">Whether every piece of them is shut</param>
		/// <param name="open">The gates that should be open, a bit for each</param>
		/// <returns>True when they do, false when each gate's guards see to their own</returns>
		internal static bool MovesTogether(int gates, bool day, bool raid, bool was, bool allShut, int open)
		{
			if (raid)
			{
				return(open == 0 || open == (1 << gates) - 1);
			}
			return(day || (was && !allShut && open == 0));
		}

		/// <summary>
		/// Checks whether a point is in a gate's gateway - between the ends of its drawbridge's sides, from GatewayIn inside
		/// the walls' line, past where its Darkwood Gates' ends swing, out to the moat, and under the walkway
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gate">Where the gate stands on the line</param>
		/// <param name="moatFrom">How far out from the line the moat's near bank is, in meters</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="rise">How far above the city's ground it is, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool InGateway(CityLayout.Box line, Vector2 gate, float moatFrom, Vector2 point, float rise)
		{
			int side = CityMoat.SideOf(line, gate);
			if (side < 0 || rise > GatewayRise)
			{
				return(false);
			}
			Vector2 offset = point - gate;
			float outward = Vector2.Dot(offset, CityLayout.Sides[side]);
			return(outward >= -GatewayIn && outward <= moatFrom && Mathf.Abs(Vector2.Dot(offset, CityWalls.AxisOf(side))) <= CityPlan.DrawbridgeHalf);
		}

		/// <summary>
		/// Checks whether something at a point is in the way through a gate - in its gateway or on its lowered drawbridge,
		/// from GatewayIn inside the walls' line out to the deck's far end, but not down in the moat or up on the walkway
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gate">Where the gate stands on the line</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="rise">How far above the city's ground it is, in meters</param>
		/// <param name="margin">How far past the way's edges still counts, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool BlocksGate(CityLayout.Box line, Vector2 gate, Vector2 point, float rise, float margin)
		{
			int side = CityMoat.SideOf(line, gate);
			if (side < 0 || rise > GatewayRise || rise < -CityMoat.DownBelow)
			{
				return(false);
			}
			Vector2 offset = point - gate;
			float outward = Vector2.Dot(offset, CityLayout.Sides[side]);
			float along = Mathf.Abs(Vector2.Dot(offset, CityWalls.AxisOf(side)));
			return(outward >= -GatewayIn - margin && outward <= BridgeOut + BridgeLength + margin && along <= CityPlan.DrawbridgeHalf + margin);
		}

		/// <summary>
		/// Checks whether something at a point is in the way through any of a village's city gates (see the overload for
		/// one gate)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="point">The point</param>
		/// <param name="margin">How far past the way's edges still counts, in meters</param>
		/// <returns>True when it is, false for a village that isn't a city or when its plan can't be made</returns>
		internal static bool BlocksGate(Village village, Vector3 point, float margin)
		{
			CityPlan plan = (village.IsCity() ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float rise = point.y - village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector2 here = new Vector2(point.x - anchor.x, point.z - anchor.z);
			foreach (Vector2 gate in plan.Walls.Gates)
			{
				if (BlocksGate(plan.Walls.Line, gate, here, rise, margin))
				{
					return(true);
				}
			}
			return(false);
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
		/// Finds the first of a city's gates a path leads through - passing within half a drawbridge's width of where it
		/// stands, heights ignored
		/// </summary>
		/// <param name="gates">Where the gates stand, from the city's anchor</param>
		/// <param name="anchor">Where the anchor stands</param>
		/// <param name="from">Where the walker stands, which the path goes on from</param>
		/// <param name="path">The path, its next point first</param>
		/// <returns>The gate's index, or -1 when it leads through none</returns>
		internal static int GateAlong(Vector2[] gates, Vector3 anchor, Vector3 from, List<Vector3> path)
		{
			Vector2 start = new Vector2(from.x - anchor.x, from.z - anchor.z);
			foreach (Vector3 point in path)
			{
				Vector2 end = new Vector2(point.x - anchor.x, point.z - anchor.z);
				int first = -1;
				float nearest = float.MaxValue;
				for (int gate = 0; gate < gates.Length; gate++)
				{
					// One stretch can pass two gates, and the one nearer its start comes first
					float distance = Vector2.Distance(gates[gate], start);
					if (distance < nearest && VillageStakeWall.DistanceToSegment(gates[gate], start, end) <= CityPlan.DrawbridgeHalf)
					{
						first = gate;
						nearest = distance;
					}
				}
				if (first >= 0)
				{
					return(first);
				}
				start = end;
			}
			return(-1);
		}

		/// <summary>
		/// Describes how one of a city's gates stands, for the log - whether it's open, whether its pieces are moving,
		/// whether it waits for a guard, and when the navmesh there was built - from the pieces as last found (see
		/// PiecesOf), as looking for them again searches the whole scene
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="plan">Its plan</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="agent">The agent whose navmesh it is</param>
		/// <returns>The words, like "open, its navmesh built 12.3s ago"</returns>
		internal static string StateNote(Village city, CityPlan plan, int gate, Pathfinding.AgentType agent)
		{
			Vector3 at = GateAt(city, plan, gate);
			string navmesh = "";
			if (Pathfinding.instance != null)
			{
				float size = Pathfinding.instance.m_tileSize;
				navmesh = ", its navmesh " + NavmeshPoints.DescribeTile(new Vector2Int(NavmeshPoints.TileIndex(at.x, size), NavmeshPoints.TileIndex(at.z, size)), agent);
			}
			if (!piecesKept.TryGetValue(city.Zdo.m_uid, out Pieces pieces) || !pieces.All.TrueForAll((Door door) => door != null && door.m_nview != null && door.m_nview.IsValid()))
			{
				return((Closed(at) ? "shut by its nearest piece" : "not known to be shut") + ", as not all of the gates' pieces are found" + navmesh);
			}
			List<Door> doors = pieces.ByGate[gate];
			int open = doors.FindAll((Door door) => door.m_nview.GetZDO().GetInt(ZDOVars.s_state) != 0).Count;
			string state = ((open == 0) ? "shut" : ((open == doors.Count) ? "open" : open + " of its " + doors.Count + " pieces open"));
			string moving = (doors.Exists((Door door) => CityGateNavmesh.Moving(door)) ? ", still moving" : "");
			string waits = (NeedsWorking(city, gate, out bool toOpen, out double waited) ? ", waiting " + waited.ToString("F0") + "s for a guard to " + (toOpen ? "open" : "close") + " it" : "");
			string held = ((heldBack.Contains(new KeyValuePair<ZDOID, int>(city.Zdo.m_uid, gate)) || heldBack.Contains(new KeyValuePair<ZDOID, int>(city.Zdo.m_uid, -1))) ? ", held as it is for someone in the way" : "");
			return(state + moving + waits + held + navmesh);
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
		/// Works out which of a city's gates should be open, noting it on its anchor for a gate guard to open or close them
		/// (see WantOpenKey), or the first time, once every gate piece is loaded, opening or closing them itself unless
		/// someone on or under a drawbridge holds them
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
			int wayIn = 0;
			bool sally = false;
			if (raid)
			{
				List<ZDO> zdos = new List<ZDO>();
				VillageRespawn.ZdosNear(anchor, village.Radius + VillagePortals.FarmMatch, zdos);
				float level = zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
				// Each one outside has a gate kept open until it's in
				wayIn = KeptOpen(zdo.m_uid, anchor, plan, zdos.FindAll((ZDO other) => CityFolk.IsTownsfolk(other) && ShutOut(plan.Walls.Line, plan.MoatFrom, new Vector2(other.GetPosition().x - anchor.x, other.GetPosition().z - anchor.z), other.GetPosition().y - level)));
				// Once every archer has run out of arrows, the gates open and the city's vikings go out to fight
				List<ZDO> archers = zdos.FindAll((ZDO other) => CityFolk.IsTownsfolk(other) && other.GetBool(CityRaid.BowKey));
				sally = CityRaid.AllOutOfArrows(archers.Count, archers.FindAll((ZDO other) => other.GetBool(CityRaid.NoArrowsKey)).Count);
			}
			else
			{
				keptOpenFor.Remove(zdo.m_uid);
			}
			if (zdo.GetBool(CityRaid.SallyKey) != sally)
			{
				zdo.Set(CityRaid.SallyKey, sally);
				Plugin.Log.LogInfo("City: the vikings of the city at " + Coords.Of(anchor) + (sally ? " go out to fight the raid, out of arrows" : " stay inside the walls"));
			}
			int gates = plan.Walls.Gates.Length;
			Pieces pieces = PiecesOf(zdo, plan);
			int held = 0;
			if (day && !raid)
			{
				CityGateHolds.Clear(zdo.m_uid);
			}
			else
			{
				held = CityGateHolds.Wanted(village, plan, raid, (int gate) => pieces != null && AllAre(pieces.ByGate[gate], true));
			}
			int open = ShouldBeOpen(gates, day, raid, held, wayIn, sally);
			bool first = (WantedAt(zdo, gates) == 0L);
			// A city just built starts with its gates as they should be, before its guards have taken their posts
			if (first && pieces == null)
			{
				return;
			}
			bool was = zdo.GetBool(TogetherKey);
			bool together = MovesTogether(gates, day, raid, was, pieces != null && AllAre(pieces.All, false), open);
			if (together != was)
			{
				zdo.Set(TogetherKey, together);
			}
			int wanted = zdo.GetInt(WantOpenKey);
			if (!first && wanted == open)
			{
				return;
			}
			zdo.Set(WantOpenKey, open);
			for (int gate = 0; gate < gates; gate++)
			{
				if (first || WantsOpen(wanted, gate) != WantsOpen(open, gate))
				{
					zdo.Set(WantedAtKeys[gate], ZNet.instance.GetTime().Ticks);
					if (!first && !together)
					{
						string work = (WantsOpen(open, gate) ? "open" : "close");
						Plugin.Log.LogInfo("City: the gate at " + Coords.Of(GateAt(village, plan, gate)) + " of the city at " + Coords.Of(anchor) + " should " + work + (raid ? " through a raid" : " at night") + ", for its guard to " + work + " it");
					}
				}
			}
			if (first && HeldBy(village, plan, pieces.All, -1, open != 0, null) == null)
			{
				int moved = SetAll(pieces.All, open != 0, anchor);
				Plugin.Log.LogInfo("City: the gates of the city at " + Coords.Of(anchor) + " start " + ((open != 0) ? "open" : "shut") + ", moving " + moved + " of their " + pieces.All.Count + " pieces");
				return;
			}
			if (first || together)
			{
				string work = ((open != 0) ? "open" : "close");
				Plugin.Log.LogInfo("City: the gates of the city at " + Coords.Of(anchor) + " should " + work + (raid ? " for a raid" : "") + ((held != 0) ? " for a player" : "") + ", for a gate guard to " + work + " them");
			}
		}

		/// <summary>
		/// Checks whether a gate should be open, by the gates that should (see WantOpenKey)
		/// </summary>
		/// <param name="open">The gates that should, a bit for each</param>
		/// <param name="gate">The gate's index</param>
		/// <returns>True when it should</returns>
		internal static bool WantsOpen(int open, int gate)
		{
			return((open & (1 << gate)) != 0);
		}

		/// <summary>
		/// Gets when it was last set whether any of a city's gates should be open
		/// </summary>
		/// <param name="zdo">The city's anchor's ZDO</param>
		/// <param name="gates">How many gates it has</param>
		/// <returns>The time, in ZNet time ticks, or 0 before it ever was</returns>
		private static long WantedAt(ZDO zdo, int gates)
		{
			long latest = 0L;
			for (int gate = 0; gate < gates; gate++)
			{
				latest = System.Math.Max(latest, zdo.GetLong(WantedAtKeys[gate]));
			}
			return(latest);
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
		/// after it broke is found again, each with the gate it stands nearest
		/// </summary>
		/// <param name="anchorZdo">The city's anchor's ZDO</param>
		/// <param name="plan">The city's plan</param>
		/// <returns>The pieces, or null while not all of them are loaded</returns>
		private static Pieces PiecesOf(ZDO anchorZdo, CityPlan plan)
		{
			if (piecesKept.TryGetValue(anchorZdo.m_uid, out Pieces kept) && kept.All.TrueForAll((Door door) => door != null && door.m_nview != null && door.m_nview.IsValid()))
			{
				return(kept);
			}
			Vector3 anchor = anchorZdo.GetPosition();
			List<Door> doors = Doors(plan, anchor);
			if (doors == null)
			{
				piecesKept.Remove(anchorZdo.m_uid);
				return(null);
			}
			Pieces pieces = new Pieces { All = doors };
			Vector2[] gates = plan.Walls.Gates;
			for (int gate = 0; gate < gates.Length; gate++)
			{
				int index = gate;
				pieces.ByGate.Add(doors.FindAll((Door door) => CityGateWait.GateFor(gates, gates.Length, new Vector2(door.transform.position.x - anchor.x, door.transform.position.z - anchor.z)) == index));
			}
			piecesKept[anchorZdo.m_uid] = pieces;
			return(pieces);
		}

		/// <summary>
		/// Checks whether a gate guard opens or closes a gate waiting for it - the one on the ground at the gate at once,
		/// and the one on the wall once it has waited BackupAfter for that one, or at once while that one is away. A guard
		/// of another gate only does once it has waited OthersAfter for both
		/// </summary>
		/// <param name="own">Whether it's the guard's own gate, or all the gates move together</param>
		/// <param name="place">The guard's place at its gate, 0 on the ground or 1 on the wall</param>
		/// <param name="waited">How long the gate has waited to be opened or closed, in seconds</param>
		/// <param name="groundAway">Whether the guard on the ground is away from the gate</param>
		/// <returns>True when it does</returns>
		internal static bool WorksGates(bool own, int place, double waited, bool groundAway)
		{
			return(own ? (place == 0 || groundAway || waited >= BackupAfter) : (waited >= OthersAfter));
		}

		/// <summary>
		/// Checks whether a city's gates all move together now (see MovesTogether)
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>True when they do, false when each gate's guards see to their own</returns>
		internal static bool Together(Village city)
		{
			return(city.Zdo.GetBool(TogetherKey));
		}

		/// <summary>
		/// Picks the lines a gate guard shouts from as it reaches out to open or close the gates
		/// </summary>
		/// <param name="open">True when it opens them</param>
		/// <param name="raid">Whether a raid is on the city</param>
		/// <param name="night">Whether it's night</param>
		/// <param name="sally">Whether the city's vikings go out to fight the raid</param>
		/// <returns>The lines</returns>
		internal static string[] WorkLines(bool open, bool raid, bool night, bool sally)
		{
			if (open)
			{
				if (raid && sally)
				{
					return(SallyLines);
				}
				return((night ? NightOpenLines : OpenLines));
			}
			return((raid ? RaidCloseLines : CloseLines));
		}

		/// <summary>
		/// Checks whether one of a city's gates is waiting for a guard to open or close it, or any of them while they all
		/// move together (see Together) - any of its pieces isn't as the city's anchor says it should be (see
		/// WantOpenKey), one built back after it broke among them, which comes back shut
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="open">Set to whether it should be open</param>
		/// <param name="waited">Set to how long since that was set, in seconds</param>
		/// <returns>True when it is, false too while not all the pieces are loaded</returns>
		internal static bool NeedsWorking(Village city, int gate, out bool open, out double waited)
		{
			open = false;
			waited = 0.0;
			ZDO zdo = ((city != null) ? city.Zdo : null);
			CityPlan plan = ((zdo != null) ? CityBuilder.PlanOf(zdo) : null);
			if (plan == null || ZNet.instance == null)
			{
				return(false);
			}
			long at = (Together(city) ? WantedAt(zdo, plan.Walls.Gates.Length) : zdo.GetLong(WantedAtKeys[gate]));
			if (at == 0L)
			{
				return(false);
			}
			open = WantsOpen(zdo.GetInt(WantOpenKey), gate);
			waited = (ZNet.instance.GetTime() - new System.DateTime(at)).TotalSeconds;
			Pieces pieces = PiecesOf(zdo, plan);
			return(pieces != null && !AllAre(Worked(city, pieces, gate), open));
		}

		/// <summary>
		/// Finds the shut gate of a city that's waiting for a guard to open it (see NeedsWorking) whose drawbridge would
		/// come down on a viking (see UnderLanding)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="character">The viking</param>
		/// <returns>The gate's index, or -1 when there's none</returns>
		internal static int OpeningOver(Village city, Character character)
		{
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			int gates = ((plan != null) ? plan.Walls.Gates.Length : 0);
			for (int gate = 0; gate < gates; gate++)
			{
				if (UnderLanding(city, gate, character) && WaitsToOpen(city, plan, gate))
				{
					return(gate);
				}
			}
			return(-1);
		}

		/// <summary>
		/// Checks whether a gate is shut and waiting for a guard to open it
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="plan">Its plan</param>
		/// <param name="gate">The gate's index</param>
		/// <returns>True when it is</returns>
		internal static bool WaitsToOpen(Village city, CityPlan plan, int gate)
		{
			return(NeedsWorking(city, gate, out bool open, out double _) && open && Closed(GateAt(city, plan, gate)));
		}

		/// <summary>
		/// Gets the pieces a guard working a gate moves - the gate's own, or every gate's while they all move together
		/// (see Together)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="pieces">Its gate pieces</param>
		/// <param name="gate">The gate's index</param>
		/// <returns>The pieces</returns>
		private static List<Door> Worked(Village city, Pieces pieces, int gate)
		{
			return(Together(city) ? pieces.All : pieces.ByGate[gate]);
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
			Pieces pieces = ((plan != null) ? PiecesOf(zdo, plan) : null);
			if (pieces == null)
			{
				return(true);
			}
			List<Door> doors = pieces.All;
			if (!AllAre(doors, true))
			{
				openSince.Remove(zdo.m_uid);
				why = "shut";
				return(false);
			}
			// The anchor notes a new time whenever the gates are to close or open, so with a new one they may have closed and
			// opened again unseen, and count as opened when they're first seen open after it
			long wantedAt = WantedAt(zdo, plan.Walls.Gates.Length);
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
		/// Finds why a guard working a gate can't open or close it now, or all of them while they move together (see
		/// Worked)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="open">True when it's to open</param>
		/// <param name="guard">The guard working it</param>
		/// <returns>Why, or null when they can</returns>
		internal static string HeldBy(Village city, int gate, bool open, Character guard)
		{
			ZDO zdo = ((city != null) ? city.Zdo : null);
			CityPlan plan = ((zdo != null) ? CityBuilder.PlanOf(zdo) : null);
			Pieces pieces = ((plan != null) ? PiecesOf(zdo, plan) : null);
			if (pieces == null)
			{
				return("not all of their pieces are loaded");
			}
			return(HeldBy(city, plan, Worked(city, pieces, gate), (Together(city) ? -1 : gate), open, guard));
		}

		/// <summary>
		/// Finds why some of a city's gate pieces can't open or close now - someone stands on a lowered drawbridge, which
		/// holds them as they are until they step off, with the guards shouting at a player, for opening, someone stands
		/// where a raised one would come down and crush them, or for closing at night outside a raid, someone is in the
		/// gateway - writing it in the log once each time they're held
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="plan">Its plan</param>
		/// <param name="doors">The pieces</param>
		/// <param name="gate">The index of the gate they're of, or -1 for every gate's</param>
		/// <param name="open">True when they're to open</param>
		/// <param name="guard">The guard working them, who may stand in the gateway, or null for none</param>
		/// <returns>Why, or null when they can</returns>
		private static string HeldBy(Village city, CityPlan plan, List<Door> doors, int gate, bool open, Character guard)
		{
			ZDO zdo = city.Zdo;
			KeyValuePair<ZDOID, int> held = new KeyValuePair<ZDOID, int>(zdo.m_uid, gate);
			Vector3 anchor = zdo.GetPosition();
			foreach (Door door in doors)
			{
				Character standing = OnBridge(door);
				if (standing != null)
				{
					string why = TestLog.Name(standing, "F1") + " stands on the drawbridge at " + Coords.Of(door.transform.position, "F1");
					HoldBack(held, anchor, "as they are - " + why);
					if (standing is Player)
					{
						Grumble(city, door.transform.position);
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
						HoldBack(held, anchor, "shut - " + why);
						return(why);
					}
				}
			}
			else if (EnvMan.IsNight() && !VillageRaids.On(city))
			{
				Character crossing = InGateways(city, plan, gate, guard);
				if (crossing != null)
				{
					string why = TestLog.Name(crossing, "F1") + " is in the gateway";
					HoldBack(held, anchor, "open - " + why);
					return(why);
				}
			}
			heldBack.Remove(held);
			return(null);
		}

		/// <summary>
		/// Checks whether a creature is one a city's gates and drawbridges never move on - a player, a living viking, one of
		/// the game's Dvergr visiting (see EnvoyLife), or a traveler's animal
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is</returns>
		private static bool HoldsGates(Character character)
		{
			if (character is Player || VikingCore.IsLivingViking(character) || EnvoyLife.Of(character) != null)
			{
				return(true);
			}
			return(character.GetComponent<TravelerPet>() != null);
		}

		/// <summary>
		/// Finds a player, viking or guest in the gateway of one of a city's gates, or of any of them (see InGateway and
		/// HoldsGates)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="plan">Its plan</param>
		/// <param name="gate">The gate's index, or -1 for any</param>
		/// <param name="guard">The guard working the gate, who doesn't count</param>
		/// <returns>The one there, or null when there's none</returns>
		private static Character InGateways(Village city, CityPlan plan, int gate, Character guard)
		{
			Vector3 anchor = city.Zdo.GetPosition();
			float level = city.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character == guard || character.IsDead() || !HoldsGates(character))
				{
					continue;
				}
				Vector3 at = character.transform.position;
				Vector2 here = new Vector2(at.x - anchor.x, at.z - anchor.z);
				for (int i = 0; i < plan.Walls.Gates.Length; i++)
				{
					if ((gate < 0 || i == gate) && InGateway(plan.Walls.Line, plan.Walls.Gates[i], plan.MoatFrom, here, at.y - level))
					{
						return(character);
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Has a gate guard open or close every piece of a gate together, or of all the city's gates while they move
		/// together (see Worked) - unless they're held as they are (see HeldBy)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="open">True to open it</param>
		/// <param name="guard">The guard working it</param>
		/// <returns>Why it didn't move, or null when it did</returns>
		internal static string Work(Village city, int gate, bool open, Character guard)
		{
			string why = HeldBy(city, gate, open, guard);
			if (why != null)
			{
				return(why);
			}
			ZDO zdo = city.Zdo;
			CityPlan plan = CityBuilder.PlanOf(zdo);
			List<Door> doors = Worked(city, PiecesOf(zdo, plan), gate);
			int moved = SetAll(doors, open, zdo.GetPosition());
			string which = (Together(city) ? "the gates" : "the gate at " + Coords.Of(GateAt(city, plan, gate)));
			Plugin.Log.LogInfo("City: " + TestLog.Name(guard) + " " + (open ? "opened " : "closed ") + which + " of the city at " + Coords.Of(zdo.GetPosition()) + ", moving " + moved + " of " + doors.Count + " pieces");
			TestLog.Count("City", "Gate guards " + (open ? "opened " : "closed ") + (Together(city) ? "the gates" : (VillageRaids.On(city) ? "their gate through a raid" : "their gate at night")));
			return(null);
		}

		/// <summary>
		/// Writes in the log that a gate, or all of a city's, are held for someone in the way, once each time they're held
		/// </summary>
		/// <param name="held">The city's anchor and the gate's index, or -1 for all of them</param>
		/// <param name="anchor">Where the anchor stands</param>
		/// <param name="why">How they're held and for whom, like "shut - Ylva at (...) stands where ..."</param>
		private static void HoldBack(KeyValuePair<ZDOID, int> held, Vector3 anchor, string why)
		{
			if (heldBack.Add(held))
			{
				Plugin.Log.LogInfo("City: holds the gates of the city at " + Coords.Of(anchor) + " " + why);
			}
		}

		/// <summary>
		/// Works out which of a city's gates are kept open through a raid for its vikings outside the walls - the one
		/// nearest each, keeping to the gate it had until another is much nearer (see CityGateWait.NearestGate) - writing
		/// it in the log each time a viking's gate changes
		/// </summary>
		/// <param name="city">The city's anchor</param>
		/// <param name="anchor">Where its anchor stands</param>
		/// <param name="plan">Its plan</param>
		/// <param name="outside">The vikings outside the walls</param>
		/// <returns>The gates, a bit for each</returns>
		private static int KeptOpen(ZDOID city, Vector3 anchor, CityPlan plan, List<ZDO> outside)
		{
			keptOpenFor.TryGetValue(city, out Dictionary<ZDOID, int> were);
			Dictionary<ZDOID, int> kept = new Dictionary<ZDOID, int>();
			int open = 0;
			foreach (ZDO viking in outside)
			{
				int was = ((were != null && were.TryGetValue(viking.m_uid, out int before)) ? before : -1);
				Vector3 at = viking.GetPosition();
				int gate = CityGateWait.NearestGate(plan.Walls.Gates, new Vector2(at.x - anchor.x, at.z - anchor.z), was);
				if (gate < 0)
				{
					continue;
				}
				kept[viking.m_uid] = gate;
				open |= (1 << gate);
				if (gate != was)
				{
					Vector2 stands = plan.Walls.Gates[gate];
					Plugin.Log.LogInfo("City: keeps the gate at " + Coords.Of(new Vector3(anchor.x + stands.x, anchor.y, anchor.z + stands.y)) + " of the city at " + Coords.Of(anchor) + " open through a raid for " + TestLog.Name(viking) + " at " + Coords.Of(at, "F1") + ", outside the walls");
				}
			}
			keptOpenFor[city] = kept;
			return(open);
		}

		/// <summary>
		/// Checks whether a door is one the vikings leave alone - any drawbridge, which crushes whoever stands where its
		/// deck comes down, and every piece of a city's gates, which only a guard working them moves (see CityGates)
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
		/// Works out the middle of the box over the ground a drawbridge's deck comes down on (see LandingHalf), out from
		/// the drawbridge the way it faces
		/// </summary>
		/// <param name="bridge">Where the drawbridge stands</param>
		/// <param name="rotation">Which way it's turned, its deck reaching along its x axis</param>
		/// <returns>The middle</returns>
		internal static Vector3 LandingMiddle(Vector3 bridge, Quaternion rotation)
		{
			return(bridge + rotation * new Vector3((BridgeLength + LandingMargin) / 2f, (LandingAbove - LandingBelow) / 2f, 0f));
		}

		/// <summary>
		/// Works out half the size of the box over the ground a drawbridge's deck comes down on, along the drawbridge's
		/// axes
		/// </summary>
		/// <returns>Half its size</returns>
		internal static Vector3 LandingHalf()
		{
			return(new Vector3((BridgeLength + LandingMargin) / 2f, (LandingAbove + LandingBelow) / 2f, CityPlan.DrawbridgeHalf));
		}

		/// <summary>
		/// Finds a player, viking or guest (see HoldsGates) standing where a gate's piece that's a raised drawbridge would
		/// come down - over the ground its deck lands on, as well as down where its crush hits. The crush's box lies under
		/// the ground there, and the deck pushes whoever stands under it down into it
		/// </summary>
		/// <param name="door">The gate's piece</param>
		/// <returns>The one standing there, or null when there's none or the piece isn't a raised drawbridge</returns>
		private static Character UnderBridge(Door door)
		{
			ZDO zdo = door.m_nview.GetZDO();
			if (zdo.GetPrefab() != DrawbridgeHash || zdo.GetInt(ZDOVars.s_state) != 0)
			{
				return(null);
			}
			if (crushMask == 0)
			{
				crushMask = LayerMask.GetMask("character", "character_net", "character_ghost");
			}
			Transform bridge = door.transform;
			int count = Physics.OverlapBoxNonAlloc(LandingMiddle(bridge.position, bridge.rotation), LandingHalf(), crushHits, bridge.rotation, crushMask);
			for (int i = 0; i < count; i++)
			{
				Character character = crushHits[i].GetComponentInParent<Character>();
				if (character != null && !character.IsDead() && HoldsGates(character))
				{
					return(character);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds a player, viking or guest (see HoldsGates) standing on a gate's piece while it's a lowered drawbridge -
		/// within its bounds, from a little below its deck to a player's height above it - a player first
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
				if (character != null && !character.IsDead() && OnDeck(deck.Value, character.transform.position) && HoldsGates(character))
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
		/// <param name="city">The city</param>
		/// <param name="bridge">Where the drawbridge stands</param>
		private static void Grumble(Village city, Vector3 bridge)
		{
			ZDOID anchor = city.Zdo.m_uid;
			if (grumbledAt.TryGetValue(anchor, out float at) && Time.time - at < GrumbleAgain)
			{
				return;
			}
			List<Character> guards = Guards(city, bridge);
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
					VikingSpeech.Say(remarks[i].Key, LineMemory.ChooseFor(remarks[i].Key, SameThing), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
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
		/// Finds the built door or drawbridge standing at a spot, among the doors that have woken (see
		/// VikingDoors.Loaded), since a search of the whole scene takes several milliseconds in a city
		/// </summary>
		/// <param name="spot">The spot, its height ignored</param>
		/// <returns>The door, or null when none is loaded there</returns>
		private static Door FindDoor(Vector3 spot)
		{
			foreach (Door door in VikingDoors.Loaded())
			{
				if (door && door.m_nview != null && door.m_nview.IsValid() && Utils.DistanceXZ(door.m_nview.GetZDO().GetPosition(), spot) <= PieceMatch)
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
		/// Finds the Watch vikings of a city near a gate, nearest first - inside the walls or up on them, not out past them
		/// with a Farmer
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's opening</param>
		/// <param name="waver">One waving at the gate, who doesn't see to it themselves, or null for none</param>
		/// <returns>The guards</returns>
		private static List<Character> Guards(Village city, Vector3 gate, Character waver = null)
		{
			List<Character> guards = new List<Character>();
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			if (plan == null)
			{
				return(guards);
			}
			Vector3 anchor = city.Zdo.GetPosition();
			float level = city.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character == waver || Utils.DistanceXZ(character.transform.position, gate) > GuardReach)
				{
					continue;
				}
				ZNetView view = character.GetComponent<ZNetView>();
				ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
				if (zdo == null || character.IsDead() || !CityFolk.IsTownsfolk(zdo) || CityProfessions.Of(zdo) != CityProfessions.Profession.Watch)
				{
					continue;
				}
				Vector3 at = character.transform.position;
				if (!ShutOut(plan.Walls.Line, plan.MoatFrom, new Vector2(at.x - anchor.x, at.z - anchor.z), at.y - level))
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
			List<Character> guards = Guards(city, gate);
			if (guards.Count == 0)
			{
				return;
			}
			greetedAt[city.Zdo.m_uid] = Time.time;
			bool known = VikingSpeech.Knows(guards[0], player.GetPlayerID());
			string written = LineMemory.ChooseFor(guards[0], new[] { (known ? GreetKnown : GreetStranger) });
			string line = (known ? string.Format(written, player.GetPlayerName()) : written);
			VikingSpeech.Say(guards[0], line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
		}

		/// <summary>
		/// Has the guards let in the local player waving outside a city's gate at night - the nearest guard calls to the
		/// next one to open that gate, and it's held open for them (see CityGateHolds). A wave within WaveLogReach of a
		/// city's gate is written to the log with what came of it (see WaveRefusal)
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
			string why = LetThrough(city, GateNear(city, gate), gate, player, player.GetPlayerName(), false);
			if (why != null && distance <= WaveLogReach)
			{
				Plugin.Log.LogInfo("City: " + player.GetPlayerName() + " waved " + distance.ToString("F0") + "m from the gate at " + Coords.Of(gate) + " of the city at " + Coords.Of(city.Zdo.GetPosition()) + ", but " + why);
			}
			return(why == null);
		}

		/// <summary>
		/// Has the guards let one of a city's vikings or guests through a gate at night, waving at it the way a player does
		/// (see Waved) - from outside, or from inside on its way out - unless an enemy near the gate keeps it shut for it (see
		/// KeepsGateShut)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The index of the gate it waves at</param>
		/// <param name="viking">The viking</param>
		/// <param name="leaving">Whether it's inside heading out</param>
		/// <returns>Why the guards don't open the gate for it, or null when they do</returns>
		internal static string VikingWaved(Village city, int gate, Character viking, bool leaving)
		{
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			if (plan == null || gate < 0 || gate >= plan.Walls.Gates.Length)
			{
				return("the city has no such gate");
			}
			Character enemy = KeepsGateShut(city, plan, gate, viking.transform.position, !leaving);
			if (enemy != null)
			{
				return(TestLog.Label(enemy) + " is " + (leaving ? "near it" : "nearer it than they are"));
			}
			return(LetThrough(city, gate, GateAt(city, plan, gate), viking, TestLog.Name(viking), leaving));
		}

		/// <summary>
		/// Has the guards let someone waving at a city's gate at night through it - the nearest guard calls to the next one
		/// to open the gate, or opens it itself with no other there, and it's held open for them (see CityGateHolds). A
		/// wave at a gate that's open already only holds it open for them too (see WaveRefusal)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="gateAt">The gate's opening</param>
		/// <param name="waver">The one waving</param>
		/// <param name="who">Who waved, for the log</param>
		/// <param name="leaving">Whether they're inside heading out</param>
		/// <returns>Why the guards don't open the gate, or null when they do</returns>
		private static string LetThrough(Village city, int gate, Vector3 gateAt, Character waver, string who, bool leaving)
		{
			Vector3 position = waver.transform.position;
			string why = WaveRefusal(city, gateAt, waver, leaving, out List<Character> guards);
			if (why != null)
			{
				return(why);
			}
			if (Closed(gateAt))
			{
				string written = LineMemory.ChooseFor(guards[0], new[] { ((guards.Count > 1) ? CallDown : OpenAlone) });
				string line = ((guards.Count > 1) ? VikingSpeech.Address(written, VikingNames.CallName(guards[1]), "", "", "", "") : written);
				VikingSpeech.Say(guards[0], line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				Plugin.Log.LogInfo("City: " + who + " waved " + Utils.DistanceXZ(gateAt, position).ToString("F0") + "m from the gate at " + Coords.Of(gateAt) + " of the city at " + Coords.Of(city.Zdo.GetPosition()) + (leaving ? " to go out" : "") + ", and " + TestLog.Name(guards[0]) + " has it opened");
			}
			Open(city, gate, waver, leaving);
			return(null);
		}

		/// <summary>
		/// Finds which of a city's gates is nearest a point
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="point">The point</param>
		/// <returns>The gate's index, or -1 when the city's plan can't be made</returns>
		private static int GateNear(Village city, Vector3 point)
		{
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			Vector3 anchor = city.Zdo.GetPosition();
			return((plan != null) ? CityGateWait.GateFor(plan.Walls.Gates, plan.Walls.Gates.Length, new Vector2(point.x - anchor.x, point.z - anchor.z)) : -1);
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
		/// Works out why the guards don't open a city's gate for someone waving near it - it's day, they're inside the walls
		/// without heading out or farther than WaveReach from the gate, or no guard but them is within GuardReach of it,
		/// naming the nearest of the city's Watch
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's opening</param>
		/// <param name="waver">The one waving</param>
		/// <param name="leaving">Whether they're inside heading out</param>
		/// <param name="guards">Set to the guards near the gate, nearest first</param>
		/// <returns>Why, or null when they open it</returns>
		private static string WaveRefusal(Village city, Vector3 gate, Character waver, bool leaving, out List<Character> guards)
		{
			guards = new List<Character>();
			Vector3 position = waver.transform.position;
			if (!EnvMan.IsNight())
			{
				return("it's day, and the guards only open the gates for a wave at night");
			}
			if (!leaving && CityBounds.Inside(city, position))
			{
				return("they're inside the walls");
			}
			if (Utils.DistanceXZ(gate, position) > WaveReach)
			{
				return("they're farther than " + WaveReach.ToString("F0") + "m from it for the guards to see");
			}
			if (VillageRaids.On(city) && !Closed(gate))
			{
				return("the gates are open through a raid already, or none of the gate's pieces is loaded");
			}
			guards = Guards(city, gate, waver);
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
		/// Checks whether one of a city's gates is closed at night with one of its guards by it, for asking the guard to open
		/// it
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="guard">Where the guard stands</param>
		/// <returns>True when it is</returns>
		public static bool ClosedNear(Village city, int gate, Vector3 guard)
		{
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			if (!EnvMan.IsNight() || plan == null || gate >= plan.Walls.Gates.Length)
			{
				return(false);
			}
			Vector3 at = GateAt(city, plan, gate);
			return(Utils.DistanceXZ(at, guard) <= GuardReach && Closed(at));
		}

		/// <summary>
		/// Asks the client that owns a city's anchor to hold one of its gates open for someone (see CityGateHolds)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="who">Who it's opened for</param>
		/// <param name="leaving">Whether they head out rather than in</param>
		public static void Open(Village city, int gate, Character who, bool leaving)
		{
			if (ZRoutedRpc.instance != null && city != null && city.Zdo != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, OpenRpc, city.Zdo.m_uid, gate, who.GetZDOID(), who is Player, leaving);
			}
		}

		/// <summary>
		/// Holds one of a city's gates open for someone on the client that owns its anchor, and has a gate guard open it now
		/// </summary>
		/// <param name="sender">Who asked</param>
		/// <param name="anchor">The city's anchor</param>
		/// <param name="gate">The gate's index</param>
		/// <param name="who">Who it's opened for</param>
		/// <param name="player">Whether they're a player</param>
		/// <param name="leaving">Whether they head out rather than in</param>
		private static void OnOpen(long sender, ZDOID anchor, int gate, ZDOID who, bool player, bool leaving)
		{
			ZDO zdo = ((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(anchor) : null);
			CityPlan plan = ((zdo != null && zdo.IsOwner()) ? CityBuilder.PlanOf(zdo) : null);
			if (plan == null || gate < 0 || gate >= plan.Walls.Gates.Length)
			{
				return;
			}
			CityGateHolds.Add(anchor, gate, who, player, leaving);
			Check(zdo);
		}

		/// <summary>
		/// Asks the client that owns a city's anchor to let go of the gates held open for someone who is through
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="who">Who they're held for</param>
		public static void LetGo(Village city, Character who)
		{
			if (ZRoutedRpc.instance != null && city != null && city.Zdo != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, LetGoRpc, city.Zdo.m_uid, who.GetZDOID());
			}
		}

		/// <summary>
		/// Lets go of the gates of a city held open for someone, on the client that owns its anchor
		/// </summary>
		/// <param name="sender">Who asked</param>
		/// <param name="anchor">The city's anchor</param>
		/// <param name="who">Who they're held for</param>
		private static void OnLetGo(long sender, ZDOID anchor, ZDOID who)
		{
			CityGateHolds.LetGo(anchor, who);
		}
	}
}
