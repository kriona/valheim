using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a Sailing event's ship does beyond any other vikings' boat (see VikingBoat) - its crew taking up torches at
	/// night, using Moder's power for the wind halfway through its time in reach and every five minutes after, shouting
	/// to a player near it, noting whether the player it came to ever sees it, and leaving the world once it sails out of
	/// every player's reach or over the edge of the world (see SailingLaunch and EVENTS.md)
	/// </summary>
	/// <remarks>
	/// It runs on the client that owns the ship - the game of the player it came to, which sent it - and everything about
	/// it is kept in the ship's ZDO, so it carries on where a player on board takes it over. Neither it nor its crew is
	/// kept in the world: the game takes each out of it as it unloads on the client that owns it, like when the player it
	/// came to goes through a portal, or as that player leaves the world, and never saves them (see OnDestroy)
	/// </remarks>
	internal partial class SailingShip : MonoBehaviour
	{
		/// <summary>
		/// On the ship, the server's token, the biome its Vikings come from, by VikingGear's order, when it was put on the
		/// water and the next time one of them uses Moder's power, in ZNet time ticks, how long it's expected to be in
		/// reach, in seconds, whether the player it came to has seen it, which seats hold torches at night, and the ZDOs
		/// of its crew
		/// </summary>
		public static readonly int TokenKey = "kriona.VikingVillages.sailingToken".GetStableHashCode();
		public static readonly int BiomeKey = "kriona.VikingVillages.sailingBiome".GetStableHashCode();
		public static readonly int SpawnedAtKey = "kriona.VikingVillages.sailingSpawnedAt".GetStableHashCode();
		public static readonly int NextModerKey = "kriona.VikingVillages.sailingNextModer".GetStableHashCode();
		public static readonly int TransitKey = "kriona.VikingVillages.sailingTransit".GetStableHashCode();
		public static readonly int SeenKey = "kriona.VikingVillages.sailingSeen".GetStableHashCode();
		public static readonly int TorchSeatsKey = "kriona.VikingVillages.sailingTorchSeats".GetStableHashCode();
		public static readonly int CrewZdosKey = "kriona.VikingVillages.sailingCrewZdos".GetStableHashCode();

		/// <summary>
		/// On the ship, the names of the world's cities, one a line, for its Vikings to talk about
		/// </summary>
		public static readonly int CitiesKey = "kriona.VikingVillages.sailingCities".GetStableHashCode();

		/// <summary>
		/// On one of a ship's crew, that it has been given its torch, or had its light taken away, for the night (see
		/// Outfit)
		/// </summary>
		public static readonly int OutfittedKey = "kriona.VikingVillages.sailingOutfitted".GetStableHashCode();

		/// <summary>
		/// How long after one use of Moder's power the next comes, in seconds - as long as the power lasts, so a ship in
		/// reach keeps the wind behind it - and how often a use that didn't come off is tried again
		/// </summary>
		internal const float ModerEvery = 300f;
		private const float ModerRetry = 2f;

		/// <summary>
		/// How a ship's Vikings shout to a player near it - how near the player has to be, in meters, and how long they
		/// wait before the first shout and between shouts, in seconds
		/// </summary>
		private const float ShoutReach = 60f;
		private const float FirstShoutMin = 2f;
		private const float FirstShoutMax = 5f;
		private const float ShoutMin = 18f;
		private const float ShoutMax = 32f;

		/// <summary>
		/// How the player's seeing the ship is checked - how often, in seconds, and how far off it can be, in meters
		/// </summary>
		private const float SeenInterval = 0.25f;
		private const float SeenReach = 300f;

		/// <summary>
		/// How far ahead of the ship it looks for leaving every player's reach, in meters
		/// </summary>
		private const float LeaveAhead = 16f;

		/// <summary>
		/// How far from the middle of the world, or how far below the sea's surface, a ship has gone over the edge, in
		/// meters
		/// </summary>
		private const float GoneOut = 10500f;
		private const float GoneDown = 15f;

		/// <summary>
		/// The ship's boat, view and ship
		/// </summary>
		private VikingBoat boat;
		private ZNetView nview;
		private Ship ship;

		/// <summary>
		/// When the crew next shouts, and next checks whether the player sees the ship, in Time.time seconds, and the
		/// next time a use of Moder's power that didn't come off is tried again
		/// </summary>
		private float nextShout = -1f;
		private float nextSeenCheck;
		private float nextModerTry;

		/// <summary>
		/// Whether the ship has left the world, so its going isn't handled twice
		/// </summary>
		private bool gone;

		/// <summary>
		/// What the ship last was here, for telling the server as the game unloads it (see OnDestroy) - whether this game
		/// owned it, whether the player it came to had seen it, whether it came to pass them, and the server's token
		/// </summary>
		private bool owned;
		private bool seen;
		private bool passing;
		private long token;

		/// <summary>
		/// Notes the ship's parts as it loads, and watches for it breaking
		/// </summary>
		private void Awake()
		{
			boat = GetComponent<VikingBoat>();
			nview = GetComponent<ZNetView>();
			ship = GetComponent<Ship>();
			WatchForWreck();
		}

		/// <summary>
		/// Checks whether the ship's view is there
		/// </summary>
		/// <returns>True when it is</returns>
		private bool Valid()
		{
			return(nview != null && nview.IsValid() && boat != null && ship != null);
		}

		/// <summary>
		/// Gets what the ship came for
		/// </summary>
		public SailingEvent.Kind Kind
		{
			get
			{
				return((SailingEvent.Kind)Mathf.Max(0, (Valid() ? nview.GetZDO().GetInt(VikingBoat.SailingKey) : 1) - 1));
			}
		}

		/// <summary>
		/// Runs the ship on its owner - its crew's torches, Moder's power and shouts, whether the player sees it, and its
		/// leaving the world - and on every client, keeps this game's player off a drakkar (see TurnAway)
		/// </summary>
		private void Update()
		{
			TurnAway();
			owned = (Valid() && nview.IsOwner());
			if (!owned || gone || (Game.instance != null && Game.instance.IsShuttingDown()))
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			seen = zdo.GetBool(SeenKey);
			passing = (Kind == SailingEvent.Kind.Pass);
			token = zdo.GetLong(TokenKey, 0L);
			// Over the edge of the world, a player still on board falls with it, as the game has them fall from a ship of
			// their own, and it leaves once none is
			if (OverTheEdge())
			{
				if (ship.m_players.Count == 0)
				{
					Leave("sailed off the edge of the world", true);
				}
				return;
			}
			UpdateSeen();
			Outfit();
			UpdateModer();
			UpdateShouts();
			UpdateAboard();
			if (LeavingReach())
			{
				Leave("sailed out of every player's reach", false);
			}
		}

		/// <summary>
		/// Takes the ship out of the world once nobody of its crew has been on it a while, on its owner
		/// </summary>
		public void Crewless()
		{
			if (Valid() && nview.IsOwner() && !gone && ship.m_players.Count == 0)
			{
				Leave("has nobody left to sail it", false);
			}
		}

		/// <summary>
		/// Keeps the ship in the world as a player takes it for their own, on its owner - saved with the world like any
		/// ship, and no longer the event's
		/// </summary>
		public void Kept()
		{
			gone = true;
			if (Valid())
			{
				nview.GetZDO().Persistent = true;
			}
		}

		/// <summary>
		/// Notes the ship going as the game unloads it on the client that owns it, which takes it out of the world for good
		/// (see VikingBoat.Build) - telling the server when the player it came to never saw it, so the event comes again
		/// later. A ship that left the world itself, or was wrecked or taken by a player, has been seen to already
		/// </summary>
		private void OnDestroy()
		{
			if (!owned || gone || ZRoutedRpc.instance == null || Game.instance == null || Game.instance.IsShuttingDown())
			{
				return;
			}
			Plugin.Log.LogInfo("Sailing: a ship unloaded at " + Coords.Of(transform.position) + ", leaving the world with its crew" + (seen ? "" : ", never seen"));
			TestLog.Count("Events", "Sailing ships unloaded");
			if (!seen && passing)
			{
				SailingEvent.Answer(token, SailingEvent.Outcome.Unseen);
			}
		}

		/// <summary>
		/// Checks whether the ship has gone over the edge of the world - past where the water ends, or fallen below the
		/// sea's surface past where the game takes it over
		/// </summary>
		/// <returns>True when it has</returns>
		private bool OverTheEdge()
		{
			Vector3 at = transform.position;
			float out1 = Utils.LengthXZ(at);
			float water = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : 30f);
			return(out1 >= GoneOut || (out1 > SailingRules.EdgeKill && at.y < water - GoneDown));
		}

		/// <summary>
		/// Checks whether the ship, past the player it came to, with no player on board and not coming to or waiting for a
		/// player it rescues, is about to sail out of the reach of every player loaded here - the ground loaded around
		/// each, where the game runs the world (see ZNetScene.InActiveArea)
		/// </summary>
		/// <returns>True when it is</returns>
		private bool LeavingReach()
		{
			if (boat.Leg < 2 || ship.m_players.Count > 0 || RescueNow == Rescue.Coming || RescueNow == Rescue.Waiting)
			{
				return(false);
			}
			Vector3 ahead = transform.position + transform.forward * LeaveAhead;
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player != null && ZNetScene.InActiveArea(ahead, player.transform.position))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks, every SeenInterval seconds until it has, whether this game's player sees the ship - on screen, near
		/// enough to make out and not hidden behind land - noting it once they do
		/// </summary>
		private void UpdateSeen()
		{
			ZDO zdo = nview.GetZDO();
			if (zdo.GetBool(SeenKey) || Time.time < nextSeenCheck)
			{
				return;
			}
			nextSeenCheck = Time.time + SeenInterval;
			if (!InView())
			{
				return;
			}
			zdo.Set(SeenKey, true);
			Plugin.Log.LogInfo("Sailing: " + PlayerName() + " saw the ship " + boat.Key + " at " + Coords.Of(transform.position));
			TestLog.Count("Events", "Sailing ships seen");
		}

		/// <summary>
		/// Checks whether this game's player sees the ship - its hull within SeenReach and on screen, and its hull or the
		/// top of its mast not hidden behind the ground
		/// </summary>
		/// <returns>True when they do</returns>
		private bool InView()
		{
			Camera camera = Utils.GetMainCamera();
			if (camera == null || Player.m_localPlayer == null)
			{
				return(false);
			}
			Bounds bounds = ((ship.m_floatCollider != null) ? ship.m_floatCollider.bounds : new Bounds(transform.position, Vector3.one * 8f));
			bounds.Expand(new Vector3(0f, 8f, 0f));
			Vector3 eye = camera.transform.position;
			if (Vector3.Distance(eye, bounds.center) > SeenReach || !GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera), bounds))
			{
				return(false);
			}
			int ground = LayerMask.GetMask("terrain");
			Vector3 hull = transform.position + Vector3.up * 1.5f;
			Vector3 mast = transform.position + Vector3.up * 8f;
			return(!Physics.Linecast(eye, hull, ground) || !Physics.Linecast(eye, mast, ground));
		}

		/// <summary>
		/// Gets this game's player's name, for the log
		/// </summary>
		/// <returns>The name, or "the player"</returns>
		private static string PlayerName()
		{
			return((Player.m_localPlayer != null) ? Player.m_localPlayer.GetPlayerName() : "the player");
		}

		/// <summary>
		/// Gives each of the crew loaded here, owned by this client and rolled up, its light for the night once - a torch
		/// for those whose seats hold one (see SailingLaunch.TorchSeats) and none for the rest, the one at the helm among
		/// them, and no dverger circlet for any, so only those few are lit after dark
		/// </summary>
		private void Outfit()
		{
			HashSet<int> torchSeats = TorchSeats(nview.GetZDO().GetString(TorchSeatsKey, ""));
			for (int seat = 0; seat < boat.Crew.Count; seat++)
			{
				Character member = boat.CrewMember(seat);
				if (!(member is Humanoid humanoid) || member.m_nview == null || !member.m_nview.IsOwner())
				{
					continue;
				}
				ZDO zdo = member.m_nview.GetZDO();
				VikingCore core = member.GetComponent<VikingCore>();
				if (zdo.GetBool(OutfittedKey) || core == null || core.GetData() == null || humanoid.GetInventory().NrOfItems() == 0)
				{
					continue;
				}
				bool holds = torchSeats.Contains(seat);
				Inventory inventory = humanoid.GetInventory();
				bool hasTorch = false;
				foreach (ItemDrop.ItemData item in new List<ItemDrop.ItemData>(inventory.GetAllItems()))
				{
					bool torch = (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch);
					if (VikingCore.IsCirclet(item) || (torch && (!holds || hasTorch)))
					{
						if (humanoid.IsItemEquiped(item))
						{
							humanoid.UnequipItem(item, false);
						}
						inventory.RemoveItem(item);
						continue;
					}
					hasTorch = (hasTorch || torch);
				}
				if (holds && !hasTorch)
				{
					inventory.AddItem(TorchPrefab, 1, 1, 0, 0L, "", false);
				}
				zdo.Set(OutfittedKey, true);
			}
		}

		/// <summary>
		/// The torch a ship's Vikings hold at night
		/// </summary>
		private const string TorchPrefab = "Torch";

		/// <summary>
		/// Reads which seats hold torches at night
		/// </summary>
		/// <param name="saved">The seats, separated by commas</param>
		/// <returns>The seats</returns>
		internal static HashSet<int> TorchSeats(string saved)
		{
			HashSet<int> seats = new HashSet<int>();
			foreach (string part in saved.Split(','))
			{
				if (int.TryParse(part, out int seat))
				{
					seats.Add(seat);
				}
			}
			return(seats);
		}

		/// <summary>
		/// Has one of the crew but the one at the helm use Moder's power for the ship's wind once it's due - halfway
		/// through the ship's expected time in reach, then every ModerEvery seconds - trying again every ModerRetry seconds
		/// until one does
		/// </summary>
		private void UpdateModer()
		{
			ZDO zdo = nview.GetZDO();
			long due = zdo.GetLong(NextModerKey, 0L);
			if (due == 0L || NetTime.Now() < due || Time.time < nextModerTry || !boat.Sails())
			{
				return;
			}
			nextModerTry = Time.time + ModerRetry;
			List<int> seats = new List<int>();
			for (int seat = 1; seat < boat.Crew.Count; seat++)
			{
				seats.Add(seat);
			}
			// Whichever of them is picked first, so it isn't always the same Viking
			for (int i = seats.Count - 1; i > 0; i--)
			{
				int j = Random.Range(0, i + 1);
				int kept = seats[i];
				seats[i] = seats[j];
				seats[j] = kept;
			}
			foreach (int seat in seats)
			{
				Character member = boat.CrewMember(seat);
				LivingVikingBody body = member as LivingVikingBody;
				ZDO theirs = ((member != null && member.m_nview != null && member.m_nview.IsValid()) ? member.m_nview.GetZDO() : null);
				if (body == null || body.Powers == null || theirs == null || !member.m_nview.IsOwner() || VikingBoat.BoardOf(theirs) != Crossing.Aboard)
				{
					continue;
				}
				if (body.Powers.Use(VikingPowers.Moder, null, true))
				{
					zdo.Set(NextModerKey, NetTime.Now() + NetTime.Ticks(ModerEvery));
					Plugin.Log.LogInfo("Sailing: " + TestLog.Name(member) + " used Moder's power for the wind on " + boat.Key);
					TestLog.Count("Events", "Sailing Moder uses");
					return;
				}
			}
		}

		/// <summary>
		/// Has one of the crew but the one at the helm shout to a player near the ship who isn't on it - about the sea
		/// serpents they hunt, the leviathans they look for or the edge of the world - FirstShoutMin to FirstShoutMax
		/// seconds after one first comes within ShoutReach, and every ShoutMin to ShoutMax seconds while one is
		/// </summary>
		private void UpdateShouts()
		{
			Player near = PlayerNear();
			if (near == null)
			{
				nextShout = -1f;
				return;
			}
			if (nextShout < 0f)
			{
				nextShout = Time.time + Random.Range(FirstShoutMin, FirstShoutMax);
				return;
			}
			if (Time.time < nextShout)
			{
				return;
			}
			nextShout = Time.time + Random.Range(ShoutMin, ShoutMax);
			Character speaker = Speaker(false);
			if (speaker != null)
			{
				string line = ((Kind == SailingEvent.Kind.Leviathan) ? SailingSpeech.Leviathan(near.GetPlayerName(), VikingSpeech.Knows(speaker, near.GetPlayerID())) : SailingSpeech.Passing());
				VikingSpeech.Say(speaker, line, VikingSpeech.CallTime, VikingSpeech.CallCull);
				TestLog.Count("Events", "Sailing shouts");
			}
		}

		/// <summary>
		/// Finds a player who isn't on the ship within ShoutReach of it, while no player is on it - those on board have
		/// the crew's talk instead (see UpdateAboard) - and it isn't through a rescue, which has calls of its own (see
		/// SteerRescue)
		/// </summary>
		/// <returns>The nearest, or null when there's none</returns>
		private Player PlayerNear()
		{
			if (!Valid() || ship.m_players.Count > 0 || RescueNow != Rescue.None)
			{
				return(null);
			}
			Player nearest = null;
			float best = ShoutReach;
			foreach (Player player in Player.GetAllPlayers())
			{
				float distance = ((player != null) ? Vector3.Distance(player.transform.position, transform.position) : float.MaxValue);
				if (player != null && !player.IsDead() && !ship.IsPlayerInBoat(player) && distance <= best)
				{
					best = distance;
					nearest = player;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether the ship sailing past a player on a leviathan is near them - within ShoutReach - where it slows
		/// to half sail and its Vikings wave to them (see VikingBoat.UpdateSailing and VillageLife.RideAlong)
		/// </summary>
		public bool PassingLeviathan
		{
			get
			{
				return(Kind == SailingEvent.Kind.Leviathan && boat.Leg <= 2 && PlayerNear() != null);
			}
		}

		/// <summary>
		/// Checks whether the ship's Vikings but the one at the helm stand at their seats - to cheer the edge of the world,
		/// or to wave to a player on a leviathan
		/// </summary>
		public bool Standing
		{
			get
			{
				return(Celebrating || PassingLeviathan);
			}
		}

		/// <summary>
		/// The emote the Vikings wave to a player on a leviathan with
		/// </summary>
		private const string WaveEmote = "wave";

		/// <summary>
		/// Picks one of the crew sitting on board and loaded here to say something, at random
		/// </summary>
		/// <param name="helm">Whether the one at the helm may be picked</param>
		/// <returns>The Viking, or null when there's none</returns>
		internal Character Speaker(bool helm)
		{
			List<Character> aboard = new List<Character>();
			for (int seat = (helm ? 0 : 1); seat < boat.Crew.Count; seat++)
			{
				Character member = boat.CrewMember(seat);
				if (member != null && VikingBoat.BoardOf(member.m_nview.GetZDO()) == Crossing.Aboard)
				{
					aboard.Add(member);
				}
			}
			return((aboard.Count > 0) ? aboard[Random.Range(0, aboard.Count)] : null);
		}

		/// <summary>
		/// Takes the ship and its crew out of the world, on its owner - over the edge of the world, or out of every
		/// player's reach, telling the server when the player it came to never saw it, so the event comes again later
		/// (see SailingEvent)
		/// </summary>
		/// <param name="why">Why it goes, for the log</param>
		/// <param name="edge">Whether it went over the edge of the world, which takes its whole crew with it</param>
		private void Leave(string why, bool edge)
		{
			gone = true;
			ZDO zdo = nview.GetZDO();
			bool seen = zdo.GetBool(SeenKey);
			int crew = RemoveCrew(zdo, edge);
			Plugin.Log.LogInfo("Sailing: ship " + boat.Key + " " + why + " at " + Coords.Of(transform.position) + ", taking " + crew + " of its crew with it" + (seen ? "" : ", never seen"));
			TestLog.Count("Events", (edge ? "Sailing ships over the edge" : "Sailing ships gone"));
			if (!seen && Kind == SailingEvent.Kind.Pass)
			{
				SailingEvent.Answer(zdo.GetLong(TokenKey, 0L), SailingEvent.Outcome.Unseen);
			}
			nview.Destroy();
		}

		/// <summary>
		/// Takes the ship's crew out of the world with it - all of it over the edge of the world, and otherwise all but
		/// any swimming within sight of a player, who go their own way like any Viking whose boat is gone
		/// </summary>
		/// <param name="zdo">The ship's ZDO</param>
		/// <param name="edge">Whether it went over the edge</param>
		/// <returns>How many were taken out</returns>
		private int RemoveCrew(ZDO zdo, bool edge)
		{
			int removed = 0;
			foreach (ZDOID id in CrewZdos(zdo))
			{
				ZDO member = ZDOMan.instance.GetZDO(id);
				if (member == null)
				{
					continue;
				}
				if (!edge && VikingBoat.BoardOf(member) != Crossing.Aboard && Player.IsPlayerInRange(member.GetPosition(), ShoutReach))
				{
					continue;
				}
				member.SetOwner(ZDOMan.GetSessionID());
				ZDOMan.instance.DestroyZDO(member);
				removed++;
			}
			return(removed);
		}

		/// <summary>
		/// Reads the ZDOs of the ship's crew
		/// </summary>
		/// <param name="zdo">The ship's ZDO</param>
		/// <returns>The crew's ZDO IDs</returns>
		internal static List<ZDOID> CrewZdos(ZDO zdo)
		{
			List<ZDOID> ids = new List<ZDOID>();
			byte[] bytes = zdo.GetByteArray(CrewZdosKey);
			if (bytes == null)
			{
				return(ids);
			}
			ZPackage package = new ZPackage(bytes);
			int count = package.ReadInt();
			for (int i = 0; i < count; i++)
			{
				ids.Add(package.ReadZDOID());
			}
			return(ids);
		}

		/// <summary>
		/// Writes the ZDOs of the ship's crew
		/// </summary>
		/// <param name="zdo">The ship's ZDO</param>
		/// <param name="ids">The crew's ZDO IDs</param>
		internal static void SetCrewZdos(ZDO zdo, List<ZDOID> ids)
		{
			ZPackage package = new ZPackage();
			package.Write(ids.Count);
			foreach (ZDOID id in ids)
			{
				package.Write(id);
			}
			zdo.Set(CrewZdosKey, package.GetArray());
		}
	}
}
