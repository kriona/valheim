using BepInEx.Configuration;
using Kriona.Shared;
using Kriona.Teleport;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Fast travel for the local player on the back of a flying valkyrie - Ctrl + middle-click on the map or at what they
	/// look at flies them off toward it, and once the world there has loaded, flies them in high above it
	/// </summary>
	/// <remarks>
	/// The game's own teleport moves only the player, and leaves them on the ground, so this takes its place (see
	/// FastTravelStepPatch) while the player still counts as teleporting - it keeps them from harm, holds back their keys
	/// and has the game load faster. She's flown by FlyAt, as other code flies her, with the player staying in her seat.
	/// Should she be lost on the way, the game's teleport takes the player the rest of it
	/// </remarks>
	internal static class FastTravel
	{
		/// <summary>
		/// How many spots along her way in are looked at for what she has to clear
		/// </summary>
		private const int PathSamples = 6;

		/// <summary>
		/// How far above the ground the player is put when she's lost on the way, in meters
		/// </summary>
		private const float DropLift = 0.5f;

		/// <summary>
		/// How long the player's view takes to turn the way she's going, in seconds
		/// </summary>
		private const float TurnTime = 0.75f;

		/// <summary>
		/// Whether players can fast travel
		/// </summary>
		private static ConfigEntry<bool> enabled;

		/// <summary>
		/// The trip - who's on it, the valkyrie and her seat, the part it's in and how long that has gone on, in seconds
		/// </summary>
		private static Player traveler;
		private static Character valkyrie;
		private static ValkyrieFlight flight;
		private static Sadle seat;
		private static FastTravelStage stage;
		private static float elapsed;

		/// <summary>
		/// The way she's going across the ground, of length 1, how far, in meters, and where she comes in from and arrives
		/// </summary>
		private static Vector3 way;
		private static float distance;
		private static Vector3 start;
		private static Vector3 end;

		/// <summary>
		/// Binds the setting and claims the clicks that fast travel. Call it before ModSwitch.Start
		/// </summary>
		/// <param name="config">The plugin's config</param>
		public static void Init(ConfigFile config)
		{
			enabled = config.Bind("Flying", "FastTravel", true, "Ctrl + middle-click on the map, or at what you're looking at, fast travels there while you're flying on a valkyrie");
			TeleportClick.Claim((Player player) => CanTravel());
		}

		/// <summary>
		/// Sets off to where the player looks when they've just clicked - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Player.m_localPlayer == null || !TeleportClick.Pressed())
			{
				return;
			}
			if (!LookSpot.Find(Player.m_localPlayer, out Vector3 spot))
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, "Nothing to fly to there");
				return;
			}
			Begin(spot);
		}

		/// <summary>
		/// Checks whether the local player can fast travel now - it's turned on, and they ride a valkyrie who's in the air
		/// and aren't on their way somewhere already
		/// </summary>
		/// <returns>True when they can</returns>
		public static bool CanTravel()
		{
			Player player = Player.m_localPlayer;
			return(ModSwitch.IsOn && enabled != null && enabled.Value && player != null && !player.IsDead() && !player.IsTeleporting() && Mount(player, out Sadle _, out ValkyrieFlight ridden) && ridden.IsFlying());
		}

		/// <summary>
		/// Checks whether a player is on a fast trip
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>True when they are</returns>
		public static bool Active(Player player)
		{
			return(stage != FastTravelStage.None && player != null && player == traveler);
		}

		/// <summary>
		/// Checks whether a creature is the valkyrie the local player is on a fast trip on
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when she is</returns>
		public static bool Carries(Character character)
		{
			return(Active(Player.m_localPlayer) && character == valkyrie);
		}

		/// <summary>
		/// Sets off for a destination, when the local player can (see CanTravel)
		/// </summary>
		/// <param name="spot">The destination - its height doesn't matter</param>
		public static void Begin(Vector3 spot)
		{
			Player player = Player.m_localPlayer;
			if (!CanTravel() || !Mount(player, out Sadle saddle, out ValkyrieFlight ridden))
			{
				return;
			}
			traveler = player;
			seat = saddle;
			flight = ridden;
			valkyrie = saddle.m_character;
			end = FastTravelRules.InWorld(spot);
			Vector3 offset = end - valkyrie.transform.position;
			offset.y = 0f;
			distance = offset.magnitude;
			Vector3 forward = valkyrie.transform.forward;
			forward.y = 0f;
			way = ((distance > 1f) ? offset / distance : forward.normalized);
			player.m_teleporting = true;
			player.m_distantTeleport = true;
			player.m_teleportTimer = 0f;
			player.m_teleportCooldown = 0f;
			player.m_teleportFromPos = player.transform.position;
			player.m_teleportFromRot = player.transform.rotation;
			player.SetLookDir(way, TurnTime);
			Enter(FastTravelStage.Depart);
			Plugin.Log.LogInfo("Fast traveling " + Mathf.RoundToInt(distance) + " meters to " + Coords.Of(end));
		}

		/// <summary>
		/// Carries a trip on, in place of the game's teleport (see FastTravelStepPatch)
		/// </summary>
		/// <param name="dt">The time since the last update, in seconds</param>
		public static void Step(float dt)
		{
			if (Lost())
			{
				Stop();
				return;
			}
			elapsed += dt;
			if (Minimap.instance != null && Minimap.instance.m_mode == Minimap.MapMode.Large)
			{
				Minimap.instance.SetMapMode(Minimap.MapMode.Small);
			}
			// Near other players, the server may hand her to one of them as she's moved
			if (!valkyrie.m_nview.IsOwner())
			{
				valkyrie.m_nview.ClaimOwnership();
			}
			switch (stage)
			{
				case FastTravelStage.Depart:
				{
					flight.FlyAt(way * FastTravelRules.Speed(distance, valkyrie.m_flyFastSpeed, FastTravelRules.DepartTime) + Vector3.up * FastTravelRules.ClimbSpeed);
					if (elapsed >= FastTravelRules.DepartTime)
					{
						PlanArrival();
						Place();
						traveler.SetLookDir(way);
						SendPosition();
						Enter(FastTravelStage.Dark);
					}
					break;
				}
				case FastTravelStage.Dark:
				{
					flight.FlyAt(Vector3.zero);
					Place();
					EnvMan.instance.ForceInstantEnvironmentSwitch();
					if (elapsed >= FastTravelRules.DarkTime && ZNetScene.instance.IsAreaReady(start) && ZNetScene.instance.IsAreaReady(end))
					{
						// What's built or grown there is only known now it's loaded
						PlanArrival();
						Place();
						traveler.ResetCloth();
						Enter(FastTravelStage.Arrive);
					}
					break;
				}
				case FastTravelStage.Arrive:
				{
					flight.FlyAt(FastTravelRules.ArriveVelocity(end - valkyrie.transform.position, FastTravelRules.ArriveTime - elapsed));
					if (elapsed >= FastTravelRules.ArriveTime)
					{
						Finish();
					}
					break;
				}
			}
		}

		/// <summary>
		/// Ends a trip early - before she's been moved, the player is left where they are, and after, the game's teleport
		/// sets them down on the ground at the destination once it's loaded
		/// </summary>
		public static void Stop()
		{
			if (!Active(Player.m_localPlayer))
			{
				stage = FastTravelStage.None;
				return;
			}
			if (stage == FastTravelStage.Depart || traveler.IsDead())
			{
				Finish();
				return;
			}
			Vector3 ground = new Vector3(end.x, HeightAt(end) + DropLift, end.z);
			traveler.m_teleportTargetPos = ground;
			traveler.m_teleportTargetRot = Quaternion.LookRotation(way, Vector3.up);
			traveler.m_teleportTimer = FastTravelRules.DepartTime;
			stage = FastTravelStage.None;
		}

		/// <summary>
		/// Shows the trip on the loading screen, in place of the game's - clear as she flies off and in, and black between,
		/// with the game's teleport animation once it takes long to load
		/// </summary>
		/// <param name="hud">The HUD</param>
		public static void ShowScreen(Hud hud)
		{
			float darkness = FastTravelRules.Darkness(stage, elapsed);
			hud.m_loadingScreen.gameObject.SetActive(darkness > 0f);
			hud.m_loadingScreen.alpha = darkness;
			hud.m_loadingProgress.SetActive(false);
			hud.m_sleepingProgress.SetActive(false);
			hud.m_teleportingProgress.SetActive(stage == FastTravelStage.Dark && elapsed > FastTravelRules.SlowTime);
		}

		/// <summary>
		/// Finds the valkyrie a player rides, run by this client
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="saddle">Set to her seat, or null</param>
		/// <param name="ridden">Set to her flight, or null</param>
		/// <returns>True when they ride one</returns>
		private static bool Mount(Player player, out Sadle saddle, out ValkyrieFlight ridden)
		{
			ridden = null;
			saddle = player.m_doodadController as Sadle;
			return(saddle != null && saddle.m_character != null && !saddle.m_character.IsDead() && saddle.m_character.IsOwner() && player.IsAttached() && saddle.m_character.TryGetComponent(out ridden));
		}

		/// <summary>
		/// Checks whether the player is off her or dead, or she's dead or gone
		/// </summary>
		/// <returns>True when the trip can't go on</returns>
		private static bool Lost()
		{
			return(traveler.IsDead() || seat == null || flight == null || valkyrie == null || valkyrie.IsDead() || !valkyrie.m_nview.IsValid() || !ReferenceEquals(traveler.m_doodadController, seat) || !traveler.IsAttached());
		}

		/// <summary>
		/// Starts a part of the trip
		/// </summary>
		/// <param name="next">The part</param>
		private static void Enter(FastTravelStage next)
		{
			stage = next;
			elapsed = 0f;
		}

		/// <summary>
		/// Ends the trip, giving the player their keys back, with her carrying on the way she flew if she was flying on when
		/// it began
		/// </summary>
		private static void Finish()
		{
			stage = FastTravelStage.None;
			traveler.m_teleporting = false;
			traveler.m_teleportTimer = 0f;
			traveler.m_teleportCooldown = 0f;
			if (seat != null && seat.m_controlDir != Vector3.zero)
			{
				seat.m_controlDir = way;
			}
		}

		/// <summary>
		/// Works out where she arrives, ArriveHeight above the destination, and where she comes in from, as far short of it
		/// as she flies in ArriveTime and clear of what's on the way
		/// </summary>
		private static void PlanArrival()
		{
			end.y = HeightAt(end) + FastTravelRules.ArriveHeight;
			start = end - way * (FastTravelRules.Speed(distance, valkyrie.m_flyFastSpeed, FastTravelRules.ArriveTime) * FastTravelRules.ArriveTime);
			float highest = float.MinValue;
			for (int i = 0; i < PathSamples; i++)
			{
				highest = Mathf.Max(highest, HeightAt(Vector3.Lerp(start, end, i / (PathSamples - 1f))));
			}
			start.y = FastTravelRules.StartHeight(end.y, highest);
		}

		/// <summary>
		/// Gets the height of what's at a spot - the highest solid thing where the world is loaded, the ground as the world
		/// made it where it isn't, and the sea when that's higher
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The height</returns>
		private static float HeightAt(Vector3 spot)
		{
			float height = WorldGenerator.instance.GetHeight(spot.x, spot.z);
			if (ZoneSystem.instance.IsZoneLoaded(spot) && ZoneSystem.instance.GetSolidHeight(new Vector3(spot.x, 0f, spot.z), out float solid))
			{
				height = solid;
			}
			return(Mathf.Max(height, ZoneSystem.c_WaterLevel));
		}

		/// <summary>
		/// Puts her where she comes in from, still and facing her way, with the player in her seat - noted in both their
		/// ZDOs and as where the world loads around at once, since the game takes away whatever isn't near that
		/// </summary>
		private static void Place()
		{
			Quaternion facing = Quaternion.LookRotation(way, Vector3.up);
			valkyrie.transform.SetPositionAndRotation(start, facing);
			valkyrie.m_body.position = start;
			valkyrie.m_body.rotation = facing;
			valkyrie.m_body.linearVelocity = Vector3.zero;
			valkyrie.m_currentVel = Vector3.zero;
			valkyrie.m_maxAirAltitude = start.y;
			valkyrie.InvalidateCachedLiquidDepth();
			valkyrie.m_nview.GetZDO().SetPosition(start);
			valkyrie.m_nview.GetZDO().SetRotation(facing);
			Vector3 at = seat.m_attachPoint.position;
			traveler.transform.SetPositionAndRotation(at, seat.m_attachPoint.rotation);
			traveler.m_body.position = at;
			traveler.m_body.linearVelocity = Vector3.zero;
			traveler.m_maxAirAltitude = at.y;
			traveler.InvalidateCachedLiquidDepth();
			traveler.m_nview.GetZDO().SetPosition(at);
			ZNet.instance.SetReferencePosition(at);
		}

		/// <summary>
		/// Has the game tell the server where the player is on its next update rather than up to 2 seconds later, so what's
		/// there is sent sooner
		/// </summary>
		private static void SendPosition()
		{
			if (!ZNet.instance.IsServer())
			{
				ZNet.instance.m_periodicSendTimer = 2f;
			}
		}
	}
}
