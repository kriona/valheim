using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_spawnvillage console command, which spawns an abandoned farm picked at random centered where the player
	/// stands, its village called the name given when one is, for it to be built and set up the way one found in the
	/// world is - leaving the player where they are as it goes
	/// up, and moving them to the open ground nearest them only when they're caught in it: inside something built, by
	/// the bonfire's flames, under the farm's ground or fenced in a pen
	/// </summary>
	/// <remarks>
	/// Only the server places locations, so it works in single player and for the host, and an admin of a server asks the
	/// server to place it where they stand, which it does as a ghost placement, the way it generates the zones around its
	/// players. The farm is added to the world's plan of its locations too, when its zone has no location planned already,
	/// so it counts as one of the world's farms
	/// </remarks>
	internal static class VillageSpawnCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		internal const string Command = "kri_vv_spawnvillage";

		/// <summary>
		/// The start of the names of the game's farm locations
		/// </summary>
		private const string FarmPrefix = "WoodFarm";

		/// <summary>
		/// How long the player is watched after the village's pieces are all placed and noted, so the last of them are
		/// in the scene, in seconds
		/// </summary>
		private const float WatchAfter = 2f;

		/// <summary>
		/// How long the player is watched at most, for a village that's never set up, in seconds
		/// </summary>
		private const float WatchMax = 300f;

		/// <summary>
		/// How far from the farm the player can go and still be watched, in meters - farther than that, they've left it
		/// </summary>
		private const float WatchReach = 150f;

		/// <summary>
		/// Seconds between looks for the village while it isn't among the loaded ones yet
		/// </summary>
		private const float FindInterval = 0.25f;

		/// <summary>
		/// How the player's body is checked against what's built, in meters - how far above their feet the check starts,
		/// so the ground or floor they stand on doesn't count, and how much narrower than their body it is, so what they
		/// only brush against doesn't either
		/// </summary>
		private const float BodyLift = 0.3f;
		private const float BodyShrink = 0.1f;

		/// <summary>
		/// How far under the ground the player's feet can be before they're moved, in meters - the farm's ground can rise
		/// over them as it's leveled
		/// </summary>
		private const float BuriedDepth = 0.5f;

		/// <summary>
		/// The layers of what's built and placed that the player can be caught inside
		/// </summary>
		private static int bodyMask;

		/// <summary>
		/// A village being set up around the player who spawned it
		/// </summary>
		private class Watch
		{
			/// <summary>
			/// Where the farm was spawned
			/// </summary>
			public Vector3 Farm;

			/// <summary>
			/// When the player stops being watched
			/// </summary>
			public float Until;

			/// <summary>
			/// Whether the village's pieces are all placed and noted
			/// </summary>
			public bool Noted;

			/// <summary>
			/// When to look for the village again while it isn't among the loaded ones
			/// </summary>
			public float NextFind;

			/// <summary>
			/// The name the village is still to be given, once its farm's generator is found, or ""
			/// </summary>
			public string Name = "";
		}

		/// <summary>
		/// The village being set up around the player, or null when there's none to watch
		/// </summary>
		private static Watch watch;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[name] - spawns a village where you stand, called the name given, moving you a little only if it's built on you (single player, host or admin)", Run, isCheat: true);
		}

		/// <summary>
		/// Watches the player who spawned a village while it goes up, and moves them to the open ground nearest them (see
		/// Village.OpenSpotNear) whenever they're caught in it (see Trouble), putting them out when it was the bonfire - until WatchAfter after its pieces are all
		/// placed and noted (see VillageRecords.IsNoted), WatchMax at most, or until they go more than WatchReach from it
		/// - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (watch == null)
			{
				return;
			}
			Player player = Player.m_localPlayer;
			if (player == null || ZoneSystem.instance == null || Time.time >= watch.Until || Utils.DistanceXZ(player.transform.position, watch.Farm) > WatchReach)
			{
				watch = null;
				return;
			}
			Village village = FindVillage();
			if (village == null)
			{
				return;
			}
			if (watch.Name.Length > 0 && village.Zdo != null && village.Zdo.IsOwner())
			{
				GiveName(village.Zdo, watch.Farm, watch.Name);
				watch.Name = "";
			}
			if (!watch.Noted && VillageRecords.IsNoted(village))
			{
				watch.Noted = true;
				watch.Until = Time.time + WatchAfter;
			}
			Vector3 from = player.transform.position;
			string trouble = Trouble(player, from);
			if (trouble == null || player.IsTeleporting())
			{
				return;
			}
			// The navmesh under what was just built isn't rebuilt yet, so each spot is checked for room for the player too.
			// With none found, the navmesh there may still be building, so it's looked for again next frame
			if (!village.OpenSpotNear(from, out Vector3 spot, (Vector3 at) => Trouble(player, at) == null))
			{
				return;
			}
			Nudge(player, spot);
			// Moved out of the bonfire, they're put out too, rather than burning on where nothing burns them
			if (trouble == FireTrouble)
			{
				player.GetSEMan().RemoveStatusEffect(SEMan.s_statusEffectBurning, true);
			}
			Plugin.Log.LogInfo("Moved the player " + Utils.DistanceXZ(spot, from).ToString("F1") + "m from " + from.ToString("F1") + " to " + spot.ToString("F1") + " in the village at " + watch.Farm.ToString("F0") + ", as they were " + trouble);
		}

		/// <summary>
		/// Finds the village being watched, looking for the loaded villages again every FindInterval while it isn't among
		/// them yet, since a farm just generated isn't until the next look
		/// </summary>
		/// <returns>The village, or null</returns>
		private static Village FindVillage()
		{
			Village village = Village.ForFarm(watch.Farm);
			if (village == null && Time.time >= watch.NextFind)
			{
				watch.NextFind = Time.time + FindInterval;
				Village.RefreshSoon();
				village = Village.ForFarm(watch.Farm);
			}
			return(village);
		}

		/// <summary>
		/// What the player is caught in when the village's bonfire went up on them, for the log
		/// </summary>
		private const string FireTrouble = "by the fire";

		/// <summary>
		/// Checks whether the player would be caught at a spot in the village going up around them - by the flames of
		/// its bonfire, under its ground, inside something built or placed, or fenced in a pen
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="feet">Where their feet are, or would be</param>
		/// <returns>What they're caught in, for the log, or null when they aren't</returns>
		private static string Trouble(Player player, Vector3 feet)
		{
			if (Village.NearFlames(feet))
			{
				return(FireTrouble);
			}
			if (feet.y < ZoneSystem.instance.GetGroundHeight(feet) - BuriedDepth)
			{
				return("under the ground");
			}
			Collider inside = Inside(player, feet);
			if (inside != null)
			{
				return("inside " + Utils.GetPrefabName(inside.transform.root.gameObject));
			}
			if (Village.FencedIn(feet))
			{
				return("fenced in");
			}
			return(null);
		}

		/// <summary>
		/// Finds something built or placed that the player's body is, or would be, inside at a spot - checked a little
		/// narrower than their body, from a little above their feet, so the floor they stand on and what they brush
		/// against don't count
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="feet">Where their feet are, or would be</param>
		/// <returns>Its collider, or null when there's none</returns>
		private static Collider Inside(Player player, Vector3 feet)
		{
			CapsuleCollider body = player.m_collider;
			if (body == null)
			{
				return(null);
			}
			if (bodyMask == 0)
			{
				bodyMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
			}
			float radius = Mathf.Max(0.05f, body.radius - BodyShrink);
			Vector3 bottom = feet + Vector3.up * (BodyLift + radius);
			Vector3 top = feet + Vector3.up * Mathf.Max(BodyLift + radius, body.height - radius);
			Collider[] hits = Physics.OverlapCapsule(bottom, top, radius, bodyMask, QueryTriggerInteraction.Ignore);
			return((hits.Length > 0) ? hits[0] : null);
		}

		/// <summary>
		/// Moves the player a short way at once, keeping the way they face - rather than teleporting them, which fades
		/// the screen and won't go again within 2 seconds of the last teleport (see Player.TeleportTo)
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="spot">Where they go</param>
		internal static void Nudge(Player player, Vector3 spot)
		{
			player.transform.position = spot;
			if (player.m_body != null)
			{
				player.m_body.position = spot;
				player.m_body.linearVelocity = Vector3.zero;
			}
		}

		/// <summary>
		/// Registers the RPCs with a world's routed RPC - an admin's request to the server to spawn a village, and the
		/// server's answer
		/// </summary>
		public static void RegisterRpc()
		{
			ZRoutedRpc.instance.Register<Vector3, float, string>(SpawnRpc, OnSpawnAsked);
			ZRoutedRpc.instance.Register<bool, string>(SpawnedRpc, OnSpawned);
		}

		/// <summary>
		/// The RPCs an admin of a server asks it to spawn a village with, and it answers with
		/// </summary>
		private const string SpawnRpc = Plugin.PluginGuid + ".SpawnVillage";
		private const string SpawnedRpc = Plugin.PluginGuid + ".VillageSpawned";

		/// <summary>
		/// Runs the command - spawning a farm picked at random, its village called the name given, when one is - the
		/// rest of the command line, spaces and all. The server spawns it at once, and an admin of a server asks the
		/// server to
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZoneSystem.instance == null || ZNet.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			// Whether a client may is left to the server (see SpawnAskedTrouble), which matches its admin list the way the
			// game does, taking a Steam ID with or without "Steam_" in front - the game's check on the client, against the
			// list it's sent, only takes one with it
			bool server = ZNet.instance.IsServer();
			if (!server && !ServerCheck.Active)
			{
				args.Context.AddString("The server doesn't run " + Plugin.PluginName);
				return;
			}
			string name = "";
			if (args.Length > 1)
			{
				string trouble = VillageNames.NameTrouble(string.Join(" ", args.Args, 1, args.Length - 1), out name);
				if (trouble != null)
				{
					args.Context.AddString(trouble);
					return;
				}
			}
			if (FarmLocations().Count == 0)
			{
				args.Context.AddString("Found no farm location to spawn");
				return;
			}
			Vector3 center = player.transform.position;
			if (StartClearance.NearStart(center))
			{
				args.Context.AddString("Too close to the world's start location - move farther away to spawn a village");
				return;
			}
			// The ground is found where the player stands, since a dedicated server has none loaded there
			center.y = ZoneSystem.instance.GetGroundHeight(center);
			float yaw = Random.Range(0, 16) * 22.5f;
			watch = new Watch { Farm = center, Until = Time.time + WatchMax };
			if (!server)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), SpawnRpc, center, yaw, name);
				args.Context.AddString("Asked the server to spawn a village at " + center.ToString("F0") + ((name.Length > 0) ? ", called " + name : ""));
				return;
			}
			args.Context.AddString(Spawn(center, yaw, name, false, out bool named) + ", and you're moved a little if it's built on you");
			watch.Name = (named ? "" : name);
		}

		/// <summary>
		/// Spawns a farm picked at random on the server, naming its village before it's ever loaded when it's given a
		/// name and its generator is the server's, and adds it to the world's plan of its locations when its zone has
		/// none planned already - moved a few meters at most, when it would stand where a farm is left abandoned (see
		/// FarmSpawns.StaysAbandoned), so it always gets its village
		/// </summary>
		/// <param name="center">Where the farm's middle goes, on the ground</param>
		/// <param name="yaw">Which way it faces, in degrees</param>
		/// <param name="name">What its village is called, or ""</param>
		/// <param name="ghost">Whether it's placed as a ghost, saving its pieces without showing them - for a spot the
		/// server may not have loaded, as it does for the zones around the players</param>
		/// <param name="named">Set to whether its village was given the name</param>
		/// <returns>What was spawned and where, for the console</returns>
		private static string Spawn(Vector3 center, float yaw, string name, bool ghost, out bool named)
		{
			List<ZoneSystem.ZoneLocation> farms = FarmLocations();
			ZoneSystem.ZoneLocation location = farms[Random.Range(0, farms.Count)];
			if (WorldGenerator.instance != null)
			{
				center = FarmSpawns.VillageSpot(WorldGenerator.instance.GetSeed(), center);
			}
			Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
			List<GameObject> ghosts = new List<GameObject>();
			ZoneSystem.instance.SpawnLocation(location, Random.Range(0, 99999), center, rotation, (ghost ? ZoneSystem.SpawnMode.Ghost : ZoneSystem.SpawnMode.Full), ghosts, false);
			// A ghost placement's objects go once their ZDOs are saved, the way the game's own ghost zones do
			foreach (GameObject placed in ghosts)
			{
				Object.Destroy(placed);
			}
			// Named before it's ever loaded, so it never takes the name it would otherwise be given
			ZDO generator = ((name.Length > 0) ? VillageRespawn.FindGenerator(center) : null);
			named = (generator != null && generator.IsOwner());
			if (named)
			{
				GiveName(generator, center, name);
			}
			Vector2s zone = ZoneSystem.GetZone(center);
			bool planned = !ZoneSystem.instance.m_locationInstances.ContainsKey(zone);
			if (planned)
			{
				ZoneSystem.instance.RegisterLocation(location, center, true);
			}
			string where = center.ToString("F0");
			Plugin.Log.LogInfo("Spawned the farm " + Name(location) + " at " + where + " with " + Command + (planned ? ", adding it to the world's plan" : ", leaving it out of the world's plan, whose zone already has a location"));
			return("Spawned " + Name(location) + " at " + where + ((name.Length > 0) ? ", called " + name : "") + (planned ? "" : ", not added to the world's plan since its zone already has a location") + " - its village is set up over the next few seconds");
		}

		/// <summary>
		/// Spawns a village on the server for an admin who asked for one with the command, answering them with what was
		/// spawned or why it wasn't
		/// </summary>
		/// <param name="sender">The admin's peer</param>
		/// <param name="center">Where the farm's middle goes, on the ground where they stand</param>
		/// <param name="yaw">Which way it faces, in degrees</param>
		/// <param name="name">What its village is called, or ""</param>
		private static void OnSpawnAsked(long sender, Vector3 center, float yaw, string name)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null)
			{
				return;
			}
			string trouble = SpawnAskedTrouble(sender, center, name);
			if (trouble != null)
			{
				Plugin.Log.LogInfo("Refused to spawn a village at " + center.ToString("F0") + " for peer " + sender + ": " + trouble);
				ZRoutedRpc.instance.InvokeRoutedRPC(sender, SpawnedRpc, false, trouble);
				return;
			}
			string answer = Spawn(center, yaw, name, true, out bool _);
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, SpawnedRpc, true, answer + ", and you're moved a little if it's built on you");
		}

		/// <summary>
		/// Checks whether the server spawns a village a peer asked for - only for an admin of it, while the mod is on,
		/// away from the world's start, with a farm location to spawn and a name the village can go by
		/// </summary>
		/// <param name="sender">The peer who asked</param>
		/// <param name="center">Where the farm's middle would go</param>
		/// <param name="name">What its village would be called, or ""</param>
		/// <returns>Why it doesn't, or null when it does</returns>
		private static string SpawnAskedTrouble(long sender, Vector3 center, string name)
		{
			if (!CommandAdmin.IsAdmin(sender))
			{
				return("Only an admin of the server can place a village");
			}
			if (!ModSwitch.IsOn)
			{
				return(Plugin.PluginName + " is turned off on the server");
			}
			if (StartClearance.NearStart(center))
			{
				return("Too close to the world's start location - move farther away to spawn a village");
			}
			if (FarmLocations().Count == 0)
			{
				return("Found no farm location to spawn");
			}
			return((name.Length > 0) ? VillageNames.NameTrouble(name, out string _) : null);
		}

		/// <summary>
		/// Shows the server's answer to the admin who asked it to spawn a village, and stops watching for the village when
		/// it wasn't spawned
		/// </summary>
		/// <param name="sender">The server's peer</param>
		/// <param name="spawned">Whether it was spawned</param>
		/// <param name="answer">What was spawned and where, or why it wasn't</param>
		private static void OnSpawned(long sender, bool spawned, string answer)
		{
			if (!spawned)
			{
				watch = null;
			}
			if (Console.instance != null)
			{
				Console.instance.Print(answer);
			}
			Plugin.Log.LogInfo("The server answered " + Command + ": " + answer);
		}

		/// <summary>
		/// Names a spawned village, unless it already has a name
		/// </summary>
		/// <param name="generator">Its farm's generator, owned by this client</param>
		/// <param name="farm">Where its farm stands</param>
		/// <param name="name">The name</param>
		private static void GiveName(ZDO generator, Vector3 farm, string name)
		{
			if (!VillageNames.EverNamed(generator))
			{
				VillageNames.Give(generator, farm, name);
			}
		}

		/// <summary>
		/// Lists the game's farm locations whose prefab is there to place
		/// </summary>
		/// <returns>The locations</returns>
		internal static List<ZoneSystem.ZoneLocation> FarmLocations()
		{
			List<ZoneSystem.ZoneLocation> farms = new List<ZoneSystem.ZoneLocation>();
			if (ZoneSystem.instance == null)
			{
				return(farms);
			}
			foreach (ZoneSystem.ZoneLocation location in ZoneSystem.instance.m_locations)
			{
				if (location != null && location.m_prefab.IsValid && Name(location).StartsWith(FarmPrefix, System.StringComparison.OrdinalIgnoreCase))
				{
					farms.Add(location);
				}
			}
			return(farms);
		}

		/// <summary>
		/// Gets a location's prefab name
		/// </summary>
		/// <param name="location">The location</param>
		/// <returns>The name</returns>
		private static string Name(ZoneSystem.ZoneLocation location)
		{
			return(!string.IsNullOrEmpty(location.m_prefabName) ? location.m_prefabName : location.m_prefab.name);
		}
	}
}
