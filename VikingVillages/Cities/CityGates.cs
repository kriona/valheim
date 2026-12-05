using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Opens a city's gates and lowers its drawbridges at 6:00, and closes them at night once the last of its vikings
	/// is inside the walls, or as a raid comes once they're all in (see CITIES.md's Gates) - on the client that owns the
	/// city's anchor, and only as what they should be changes, so a player opening or closing a gate between times is left
	/// to it. Opening or closing any piece of a gate moves all of them, and at night the guards open the gates for a
	/// player who waves from outside or asks one of them, closing them again once HoldOpen has passed
	/// </summary>
	internal static class CityGates
	{
		/// <summary>
		/// The gate's doors and its drawbridge
		/// </summary>
		internal static readonly string[] GatePrefabs = { "darkwood_gate", DrawbridgePrefab };
		internal const string DrawbridgePrefab = "piece_drawbridge";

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
		/// How near a gate a player outside has to be for the guards to see them wave, and to call out to them, how near
		/// the gate a guard has to be, and how long before the guards call out to a player again, in meters and seconds
		/// </summary>
		private const float WaveReach = 30f;
		private const float GreetReach = 20f;
		private const float GuardReach = 25f;
		private const float GreetAgain = 300f;

		/// <summary>
		/// What the guard on the wall shouts to a player coming to the gate at night - to a stranger, then to one it knows
		/// with "{0}" for their name - and what it calls down to the guard by the gate when the player waves, with "{0}"
		/// for that guard's name, or with no other guard there, says itself
		/// </summary>
		internal const string GreetStranger = "Greetings, traveler! Wave if you want us to let you enter the city.";
		internal const string GreetKnown = "Welcome back, {0}! Wave if you want us to let you enter again.";
		internal const string CallDown = "{0}, open the gates!";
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
		/// Whether each city's gates were last set open, and until when they're held open for a player, by its anchor,
		/// when each city's guards last called out to the local player and to a player on a drawbridge, the guards'
		/// remarks waiting to be said and when, and when the gates are next looked at
		/// </summary>
		private static readonly Dictionary<ZDOID, bool> setOpen = new Dictionary<ZDOID, bool>();
		private static readonly Dictionary<ZDOID, float> heldUntil = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, float> greetedAt = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, float> grumbledAt = new Dictionary<ZDOID, float>();
		private static readonly List<KeyValuePair<Character, float>> remarks = new List<KeyValuePair<Character, float>>();
		private static float nextCheck;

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
			setOpen.Clear();
			heldUntil.Clear();
			greetedAt.Clear();
			grumbledAt.Clear();
			remarks.Clear();
		}

		/// <summary>
		/// Works out whether a city's gates should be open - by day, from 6:00 until night falls, unless a raid is on,
		/// while any of its vikings is still outside the walls when they'd be closed or a Farmer is working late (see
		/// CityLateWork), while they're held open for a player, and through a raid once every archer has run out of
		/// arrows, so its vikings go out to fight (see CityRaid)
		/// </summary>
		/// <param name="day">Whether it's day</param>
		/// <param name="raid">Whether a raid is on the city</param>
		/// <param name="anyoneOut">Whether any of its vikings is outside the walls, or a Farmer is working late</param>
		/// <param name="held">Whether they're held open for a player</param>
		/// <param name="sally">Whether its vikings go out to fight the raid</param>
		/// <returns>True when they should</returns>
		internal static bool ShouldBeOpen(bool day, bool raid, bool anyoneOut, bool held, bool sally = false)
		{
			return((day && !raid) || anyoneOut || held || (raid && sally));
		}

		/// <summary>
		/// Opens or closes the gates of the built cities this client owns as they should be, and has the guards call out
		/// to the local player coming to a closed gate at night - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			SayRemarks();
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
		/// Opens or closes a city's gates when what they should be has changed since they were last set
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
			if (!day || raid)
			{
				List<ZDO> zdos = new List<ZDO>();
				VillageRespawn.ZdosNear(anchor, village.Radius + VillagePortals.FarmMatch, zdos);
				// A Farmer working late goes in and out with the harvest, so the gate guards keep the gates open for them
				anyoneOut = zdos.Exists((ZDO other) => CityFolk.IsTownsfolk(other) && ((!raid && other.GetBool(CityLateWork.WorkingLateKey)) || !plan.Walls.Line.Contains(new Vector2(other.GetPosition().x - anchor.x, other.GetPosition().z - anchor.z))));
				if (raid)
				{
					// Once every archer has run out of arrows, the gates open and the city's vikings go out to fight
					List<ZDO> archers = zdos.FindAll((ZDO other) => CityFolk.IsTownsfolk(other) && other.GetBool(CityRaid.BowKey));
					sally = CityRaid.AllOutOfArrows(archers.Count, archers.FindAll((ZDO other) => other.GetBool(CityRaid.NoArrowsKey)).Count);
				}
			}
			if (zdo.GetBool(CityRaid.SallyKey) != sally)
			{
				zdo.Set(CityRaid.SallyKey, sally);
				Plugin.Log.LogInfo("City: the vikings of the city at " + anchor.ToString("F0") + (sally ? " go out to fight the raid, out of arrows" : " stay inside the walls"));
			}
			bool held = (heldUntil.TryGetValue(zdo.m_uid, out float until) && Time.time < until);
			bool open = ShouldBeOpen(day, raid, anyoneOut, held, sally);
			if (setOpen.TryGetValue(zdo.m_uid, out bool was) && was == open)
			{
				return;
			}
			List<Door> doors = Doors(plan, anchor);
			if (doors == null)
			{
				// Not all loaded yet - tried again next time
				return;
			}
			// With a player standing on a lowered drawbridge, the gates stay as they are until they step off
			Door blocked = doors.Find(OnBridge);
			if (blocked != null)
			{
				Grumble(zdo.m_uid, blocked.transform.position);
				return;
			}
			int moved = SetAll(doors, open);
			setOpen[zdo.m_uid] = open;
			if (moved > 0)
			{
				Plugin.Log.LogInfo("City: " + (open ? "opened" : "closed") + " the gates of the city at " + anchor.ToString("F0") + (raid ? " for a raid" : "") + (held ? " for a player" : ""));
			}
		}

		/// <summary>
		/// Checks whether a player stands on a gate's piece while it's a lowered drawbridge - within its bounds, from a
		/// little below its deck to a player's height above it
		/// </summary>
		/// <param name="door">The gate's piece</param>
		/// <returns>True when one does</returns>
		private static bool OnBridge(Door door)
		{
			if (Utils.GetPrefabName(door.gameObject) != DrawbridgePrefab || door.m_nview.GetZDO().GetInt(ZDOVars.s_state) == 0)
			{
				return(false);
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
				return(false);
			}
			foreach (Player player in Player.GetAllPlayers())
			{
				Vector3 at = player.transform.position;
				if (!player.IsDead() && at.x >= deck.Value.min.x && at.x <= deck.Value.max.x && at.z >= deck.Value.min.z && at.z <= deck.Value.max.z && at.y >= deck.Value.min.y - BridgeBelow && at.y <= deck.Value.max.y + BridgeAbove)
				{
					return(true);
				}
			}
			return(false);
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
		/// Opens or closes doors, taking each one's ownership as needed
		/// </summary>
		/// <param name="doors">The doors</param>
		/// <param name="open">True to open them</param>
		/// <returns>How many moved</returns>
		private static int SetAll(List<Door> doors, bool open)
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
				doorZdo.Set(ZDOVars.s_state, (open ? 1 : 0));
				moved++;
			}
			return(moved);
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
		/// Finds the loaded city a door is a piece of the gates of
		/// </summary>
		/// <param name="door">The door</param>
		/// <param name="plan">The city's plan</param>
		/// <returns>The city, or null when the door isn't a city's gate</returns>
		private static Village CityOfGate(Door door, out CityPlan plan)
		{
			plan = null;
			if (door == null || door.m_nview == null || !door.m_nview.IsValid() || System.Array.IndexOf(GatePrefabs, Utils.GetPrefabName(door.gameObject)) < 0)
			{
				return(null);
			}
			Vector3 position = door.transform.position;
			foreach (Village village in Village.Loaded())
			{
				if (!village.IsCity())
				{
					continue;
				}
				CityPlan cityPlan = CityBuilder.PlanOf(village.Zdo);
				if (cityPlan == null)
				{
					continue;
				}
				Vector3 anchor = village.Zdo.GetPosition();
				foreach (CityPlan.Item item in cityPlan.Items)
				{
					if (item.Kind == CityPlan.ItemKind.Piece && item.Building < 0 && System.Array.IndexOf(GatePrefabs, item.Part.Prefab) >= 0 && Utils.DistanceXZ(anchor + new Vector3(item.Position.x, 0f, item.Position.z), position) <= PieceMatch)
					{
						plan = cityPlan;
						return(village);
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Has the rest of a city's gates follow one of its pieces someone just opened or closed - called on the client
		/// that owns the piece, once it has moved
		/// </summary>
		/// <param name="door">The piece</param>
		public static void Follow(Door door)
		{
			Village city = CityOfGate(door, out CityPlan plan);
			if (city == null)
			{
				return;
			}
			List<Door> doors = Doors(plan, city.Zdo.GetPosition());
			if (doors == null)
			{
				return;
			}
			doors.Remove(door);
			SetAll(doors, door.m_nview.GetZDO().GetInt(ZDOVars.s_state) != 0);
		}

		/// <summary>
		/// Finds the nearest of a city's gates to a point, in world space on the city's level ground
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="point">The point</param>
		/// <param name="gate">The gate's opening</param>
		/// <returns>False when the city's plan can't be made</returns>
		private static bool NearestGate(Village city, Vector3 point, out Vector3 gate)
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
		/// Checks whether a city's gates are closed, by the loaded piece nearest a gate
		/// </summary>
		/// <param name="gate">The gate's opening</param>
		/// <returns>True when they are, false too when no piece is loaded</returns>
		private static bool Closed(Vector3 gate)
		{
			Door nearest = null;
			float best = float.MaxValue;
			foreach (Door door in Object.FindObjectsByType<Door>(FindObjectsSortMode.None))
			{
				if (door.m_nview == null || !door.m_nview.IsValid() || System.Array.IndexOf(GatePrefabs, Utils.GetPrefabName(door.gameObject)) < 0)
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
		/// the next one to open the gates, and they're held open for a while
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>True when a guard saw it</returns>
		public static bool Waved(Player player)
		{
			if (!AtClosedGate(player, WaveReach, out Village city, out Vector3 gate))
			{
				return(false);
			}
			List<Character> guards = Guards(gate);
			if (guards.Count == 0)
			{
				return(false);
			}
			string line = ((guards.Count > 1) ? string.Format(CallDown, guards[1].GetHoverName()) : OpenAlone);
			VikingSpeech.Say(guards[0], line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			Open(city);
			return(true);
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
		/// Holds a city's gates open for a while on the client that owns its anchor, and opens them now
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
