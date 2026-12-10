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
		private const int SearchBudget = 3000;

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
		/// to, where it passes them and the search for its way from there
		/// </summary>
		private class Sending
		{
			public SailingEvent.Kind Kind;
			public int Biome;
			public long Token;
			public Player Player;
			public Vector3 Pass;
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
		public static void OnSend(long sender, int kind, int biome, Vector3 at, long token)
		{
			Player player = Player.m_localPlayer;
			if (player == null || player.IsDead() || WorldGenerator.instance == null || ZoneSystem.instance == null)
			{
				SailingEvent.Answer(token, SailingEvent.Outcome.Failed);
				return;
			}
			if (biome < 0)
			{
				biome = SailingRules.PickBiome(Random.value);
			}
			if (!FindPass(player, out Vector3 pass))
			{
				Plugin.Log.LogInfo("Sailing: no water deep enough for a ship near " + player.GetPlayerName() + " at " + player.transform.position.ToString("F0") + ", so it tries again tomorrow");
				SailingEvent.Answer(token, SailingEvent.Outcome.NoRoute);
				return;
			}
			sending = new Sending
			{
				Kind = (SailingEvent.Kind)kind,
				Biome = biome,
				Token = token,
				Player = player,
				Pass = pass,
				Route = SailingRoute.ToEdge(pass, TravelTime.BoatSurvivesAshlands(biome), TravelPlanner.Sample)
			};
			Plugin.Log.LogInfo("Sailing: a " + TravelTime.BoatName(biome) + " from " + Traveler.HomeName(biome) + " is coming to " + player.GetPlayerName() + ", passing them at " + pass.ToString("F0") + " - planning its way to the edge of the world");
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
				SailingEvent.Answer(sending.Token, SailingEvent.Outcome.Failed);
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
				Plugin.Log.LogInfo("Sailing: no way to the edge of the world from " + done.Pass.ToString("F0") + " after looking at " + done.Route.Looked + " squares of the sea, so the ship tries again tomorrow");
				SailingEvent.Answer(done.Token, SailingEvent.Outcome.NoRoute);
				return;
			}
			Plugin.Log.LogInfo("Sailing: the ship's way to the edge of the world from " + done.Pass.ToString("F0") + " has " + done.Route.Points.Count + " points, after looking at " + done.Route.Looked + " squares of the sea");
			SailingEvent.Answer(done.Token, SailingEvent.Outcome.Sent);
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
