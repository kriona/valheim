using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Sends a Flight of the Valkyries on the game of the player it flies over, as the server asks (see
	/// ValkyrieFlightEvent) - only in the daytime, out of the rain and with the player outdoors, unless it was asked for
	/// from the console. It picks a straight line passing over the player, coming toward them from ahead of where they
	/// look where it can and keeping as low over them as the ground allows, and puts the valkyries and their riders in
	/// the air at the edge of the ground loaded around them (see ValkyrieFlyover)
	/// </summary>
	internal static class ValkyrieFlightLaunch
	{
		/// <summary>
		/// How many ways around the player a line is tried
		/// </summary>
		private const int Headings = 12;

		/// <summary>
		/// How far in from the edge of the ground loaded around the player the last of the flight starts, the farthest out
		/// that edge is looked for, in what steps, and how far the flight flies at least before it reaches the player, in
		/// meters
		/// </summary>
		private const float StartMargin = 12f;
		private const float EdgeFarthest = 250f;
		private const float EdgeStep = 4f;
		private const float ApproachLeast = 60f;

		/// <summary>
		/// How far the line goes on past the edge of the ground loaded around the player beyond them, for a player who
		/// follows the flight, in meters
		/// </summary>
		private const float LineBeyond = 600f;

		/// <summary>
		/// How much a line coming in from away from where the player looks counts against it, against a line keeping
		/// lower over them, in meters a degree
		/// </summary>
		private const float TurnCost = 0.15f;

		/// <summary>
		/// The Fallen Valkyrie's fast flying speed, for when the valkyrie's prefab doesn't say, in meters a second
		/// </summary>
		private const float FallbackSpeed = 10f;

		/// <summary>
		/// How far around each point the flight's line is looked at for something standing on the ground - half the
		/// distance between the points looked at across the line, so nothing between them is missed - and how far above
		/// the ground, in meters (see Top)
		/// </summary>
		private const float TopRadius = ValkyrieFlightRules.ProfileHalfWidth / 4f;
		private const float TopReach = 150f;

		/// <summary>
		/// The layers of what stands on the ground, once found
		/// </summary>
		private static int standingMask;

		/// <summary>
		/// Starts sending a flight over this game's player, as the server asks - answering the server with what became of
		/// it
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="token">The server's token, sent back with the answer</param>
		/// <param name="forced">Whether it was asked for from the console, which comes whatever the weather and time</param>
		public static void OnSend(long sender, long token, bool forced)
		{
			Player player = Player.m_localPlayer;
			if (player == null || player.IsDead() || WorldGenerator.instance == null || ZoneSystem.instance == null || EnvMan.instance == null || !ValkyrieFlightEvent.Available())
			{
				ValkyrieFlightEvent.Answer(token, ValkyrieFlightEvent.Outcome.Failed);
				return;
			}
			if (!forced && (EnvMan.IsWet() || !EnvMan.IsDay() || player.InInterior()))
			{
				ValkyrieFlightEvent.Answer(token, ValkyrieFlightEvent.Outcome.NotNow);
				return;
			}
			ValkyrieFlightEvent.Answer(token, (Send(player) ? ValkyrieFlightEvent.Outcome.Sent : ValkyrieFlightEvent.Outcome.Failed));
		}

		/// <summary>
		/// Puts a flight in the air at the edge of the ground loaded around a player, on its line over them
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>False when it couldn't be</returns>
		private static bool Send(Player player)
		{
			GameObject valkyriePrefab = ZNetScene.instance.GetPrefab(ValkyrieLink.PrefabName);
			GameObject vikingPrefab = ZNetScene.instance.GetPrefab(VikingCore.PCPrefabHash);
			if (valkyriePrefab == null || vikingPrefab == null)
			{
				Plugin.Log.LogWarning(ValkyrieFlightEvent.Name + ": couldn't find the valkyries' or the Vikings' prefab");
				return(false);
			}
			int count = ValkyrieFlightRules.RiderCount(Random.value);
			float depth = ValkyrieFlightRules.Depth(count);
			if (!PlanLine(player, depth, out Vector3 start, out Vector3 direction, out float length, out float[] heights))
			{
				Plugin.Log.LogInfo(ValkyrieFlightEvent.Name + ": no line for a flight over " + player.GetPlayerName() + " at " + Coords.Of(player.transform.position));
				return(false);
			}
			Character body = valkyriePrefab.GetComponent<Character>();
			float fastest = ((body != null && body.m_flyFastSpeed > 0f) ? body.m_flyFastSpeed : FallbackSpeed);
			ValkyrieFlyover.Flight flight = new ValkyrieFlyover.Flight
			{
				Start = start,
				Direction = direction,
				Length = length,
				Heights = heights,
				LeadStart = depth,
				Speed = fastest * ValkyrieFlightRules.SpeedShare,
				SetOut = NetTime.Now()
			};
			int dvergr = ValkyrieFlightRules.DvergrCount(count, Random.value);
			float[] placeRolls = new float[dvergr];
			for (int i = 0; i < dvergr; i++)
			{
				placeRolls[i] = Random.value;
			}
			bool[] dvergrPlaces = ValkyrieFlightRules.DvergrPlaces(count, dvergr, placeRolls);
			int mistlands = VikingGear.IndexOf(Heightmap.Biome.Mistlands);
			Quaternion facing = Quaternion.LookRotation(flight.Direction, Vector3.up);
			for (int index = 0; index < count; index++)
			{
				Vector3 place = ValkyrieFlightRules.Place(flight.Start, flight.Direction, flight.Heights, flight.LeadStart, index);
				GameObject dvergrPrefab = (dvergrPlaces[index] ? ZNetScene.instance.GetPrefab(Traveler.DvergrPrefab(mistlands, Random.value, Random.value)) : null);
				bool spawned = ((dvergrPrefab != null) ? SpawnDvergrPair(valkyriePrefab, dvergrPrefab, place, facing, out ZDO mount) : SpawnPair(valkyriePrefab, vikingPrefab, place, facing, out mount, out _));
				if (spawned)
				{
					flight.Write(mount, index);
				}
			}
			Plugin.Log.LogInfo(ValkyrieFlightEvent.Name + ": " + (count - dvergr) + " Vikings and " + dvergr + " Dvergr of the Mistlands on valkyries set out from " + Coords.Of(start) + " heading " + Coords.Of(direction, "F2") + " over " + player.GetPlayerName() + " at " + Coords.Of(player.transform.position) + ", " + (ValkyrieFlightRules.HeightAt(heights, Vector3.Dot(player.transform.position - start, direction)) - player.transform.position.y).ToString("F0") + "m above them, at " + flight.Speed.ToString("F1") + "m/s");
			TestLog.Count("Events", "Valkyrie flights flown");
			return(true);
		}

		/// <summary>
		/// Puts a valkyrie in the air, tamed and saddled, with a PC Viking of the Mistlands in her saddle (see
		/// VillageLife.UpdateValkyrieRider) - for a Flight of the Valkyries or the Valkyries Drake Raid Assist, which each
		/// write what she does to her ZDO
		/// </summary>
		/// <param name="valkyriePrefab">The valkyrie's prefab</param>
		/// <param name="vikingPrefab">The PC Vikings' prefab</param>
		/// <param name="place">Where she's put</param>
		/// <param name="facing">Which way she faces</param>
		/// <param name="mount">Set to her ZDO, or null</param>
		/// <param name="rider">Set to her rider's ZDO, or null</param>
		/// <returns>False when she couldn't be put there</returns>
		internal static bool SpawnPair(GameObject valkyriePrefab, GameObject vikingPrefab, Vector3 place, Quaternion facing, out ZDO mount, out ZDO rider)
		{
			rider = null;
			if (SpawnValkyrie(valkyriePrefab, place, facing, out mount) == null)
			{
				return(false);
			}
			GameObject viking = Object.Instantiate(vikingPrefab, place + Vector3.up, facing);
			ZNetView riderView = viking.GetComponent<ZNetView>();
			if (riderView == null || VikingIdentity.Ensure(riderView).Length == 0)
			{
				return(true);
			}
			rider = riderView.GetZDO();
			rider.Persistent = false;
			rider.Set(VikingSpawnCommand.BiomeKey, VikingGear.IndexOf(Heightmap.Biome.Mistlands) + 1);
			rider.Set(VillageTravel.ConfusedKey, false);
			ValkyrieFlyover.MountLink.Set(rider, mount);
			ValkyrieFlyover.RiderLink.Set(mount, rider);
			return(true);
		}

		/// <summary>
		/// Puts a valkyrie in the air, tamed and saddled, with one of the game's Dvergr of the Mistlands sitting in her
		/// saddle (see DvergrSitPose), its AI paused while it rides - for a Flight of the Valkyries, which writes what she
		/// does to her ZDO
		/// </summary>
		/// <param name="valkyriePrefab">The valkyrie's prefab</param>
		/// <param name="dvergrPrefab">The Dvergr's prefab</param>
		/// <param name="place">Where she's put</param>
		/// <param name="facing">Which way she faces</param>
		/// <param name="mount">Set to her ZDO, or null</param>
		/// <returns>False when she couldn't be put there</returns>
		private static bool SpawnDvergrPair(GameObject valkyriePrefab, GameObject dvergrPrefab, Vector3 place, Quaternion facing, out ZDO mount)
		{
			Character valkyrie = SpawnValkyrie(valkyriePrefab, place, facing, out mount);
			if (valkyrie == null)
			{
				return(false);
			}
			GameObject dvergr = Object.Instantiate(dvergrPrefab, place + Vector3.up, facing);
			Character body = dvergr.GetComponent<Character>();
			ZNetView riderView = dvergr.GetComponent<ZNetView>();
			if (body == null || riderView == null || !riderView.IsValid())
			{
				return(true);
			}
			ZDO rider = riderView.GetZDO();
			rider.Persistent = false;
			ValkyrieFlyover.MountLink.Set(rider, mount);
			ValkyrieFlyover.RiderLink.Set(mount, rider);
			if (DvergrSitPose.SetMount(body, valkyrie))
			{
				DvergrSitPose.SitFromZDO(body, mount.m_uid);
			}
			return(true);
		}

		/// <summary>
		/// Puts a valkyrie in the air, tamed and saddled, gone from the world once the game unloads her on the client that
		/// owns her and never saved with it
		/// </summary>
		/// <param name="valkyriePrefab">The valkyrie's prefab</param>
		/// <param name="place">Where she's put</param>
		/// <param name="facing">Which way she faces</param>
		/// <param name="mount">Set to her ZDO, or null</param>
		/// <returns>The valkyrie, or null when she couldn't be put there</returns>
		private static Character SpawnValkyrie(GameObject valkyriePrefab, Vector3 place, Quaternion facing, out ZDO mount)
		{
			mount = null;
			GameObject valkyrie = Object.Instantiate(valkyriePrefab, place, facing);
			Character body = valkyrie.GetComponent<Character>();
			ZNetView mountView = valkyrie.GetComponent<ZNetView>();
			if (body == null || mountView == null || !mountView.IsValid())
			{
				return(null);
			}
			mount = mountView.GetZDO();
			mount.Persistent = false;
			body.SetTamed(true);
			mount.Set(ZDOVars.s_haveSaddleHash, true);
			mountView.InvokeRPC(ZNetView.Everybody, "SetSaddle", true);
			return(body);
		}

		/// <summary>
		/// Picks the flight's line over a player - out of Headings ways, passing PassSideMin to PassSideMax to one side of
		/// them, from StartMargin inside the edge of the ground loaded around them, at least ApproachLeast before them, to
		/// LineBeyond past that edge on their other side. The way that keeps lowest over them wins, a line coming toward
		/// them from ahead of where they look counting for it
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="depth">How far behind the lead the last of the flight flies, in meters</param>
		/// <param name="start">Set to where the line starts, where the last of them starts</param>
		/// <param name="direction">Set to which way it goes, flat and of length 1</param>
		/// <param name="length">Set to how long it is, in meters</param>
		/// <param name="heights">Set to the heights the flight keeps along it (see ValkyrieFlightRules.Profile)</param>
		/// <returns>False when there's no way</returns>
		private static bool PlanLine(Player player, float depth, out Vector3 start, out Vector3 direction, out float length, out float[] heights)
		{
			start = Vector3.zero;
			direction = Vector3.forward;
			length = 0f;
			heights = null;
			Vector3 at = player.transform.position;
			Vector3 looking = SailingLaunch.LookDirection(player);
			float water = ZoneSystem.instance.m_waterLevel;
			float here = Ground(at.x, at.z);
			float best = float.MaxValue;
			float turn = Random.value * 360f / Headings;
			for (int i = 0; i < Headings; i++)
			{
				Vector3 way = Quaternion.AngleAxis(turn + 360f * i / Headings, Vector3.up) * Vector3.forward;
				Vector3 right = new Vector3(way.z, 0f, -way.x);
				float side = Random.Range(ValkyrieFlightRules.PassSideMin, ValkyrieFlightRules.PassSideMax) * ((Random.value < 0.5f) ? -1f : 1f);
				Vector3 pass = at + right * side;
				pass.y = at.y;
				float behind = EdgeReach(pass, -way, at) - StartMargin;
				float ahead = EdgeReach(pass, way, at);
				if (behind - depth < ApproachLeast)
				{
					continue;
				}
				Vector3 from = pass - way * behind;
				float span = behind + ahead + LineBeyond;
				float[] profile = ValkyrieFlightRules.Profile(from, way, span, Ground, Top, water);
				float score = ValkyrieFlightRules.HeightAt(profile, behind) - here + Vector3.Angle(looking, -way) * TurnCost;
				if (score < best)
				{
					best = score;
					start = from;
					direction = way;
					length = span;
					heights = profile;
				}
			}
			return(heights != null);
		}

		/// <summary>
		/// Measures how far out from a point the ground loaded around the player reaches one way
		/// </summary>
		/// <param name="from">The point</param>
		/// <param name="way">The way, flat and of length 1</param>
		/// <param name="player">Where the player is</param>
		/// <returns>The distance, in meters</returns>
		internal static float EdgeReach(Vector3 from, Vector3 way, Vector3 player)
		{
			float reach = 0f;
			for (float step = EdgeStep; step <= EdgeFarthest; step += EdgeStep)
			{
				if (!ZNetScene.InActiveArea(from + way * step, player))
				{
					break;
				}
				reach = step;
			}
			return(reach);
		}

		/// <summary>
		/// Finds the ground's height at a point - the terrain where it's loaded, and the world's shape where it isn't
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">Its z</param>
		/// <returns>The height</returns>
		internal static float Ground(float x, float z)
		{
			Vector3 point = new Vector3(x, 0f, z);
			if (ZoneSystem.instance.IsZoneLoaded(point) && ZoneSystem.instance.GetGroundHeight(point, out float height))
			{
				return(height);
			}
			return(WorldGenerator.instance.GetHeight(x, z));
		}

		/// <summary>
		/// Finds the top of the highest thing standing on the ground within TopRadius of a point and TopReach above the
		/// ground there - a huge standing stone, a tree, a building - where it's loaded
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">Its z</param>
		/// <returns>The top's height, or float.MinValue when there's nothing</returns>
		internal static float Top(float x, float z)
		{
			if (standingMask == 0)
			{
				standingMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle");
			}
			Vector3 from = new Vector3(x, Ground(x, z) + TopReach, z);
			if (Physics.SphereCast(from, TopRadius, Vector3.down, out RaycastHit hit, TopReach, standingMask, QueryTriggerInteraction.Ignore))
			{
				return(hit.point.y);
			}
			return(float.MinValue);
		}
	}
}
