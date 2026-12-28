using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The raids that can come for a player in a village or city by its biome, beside those the player's own progress
	/// allows - whatever bosses are dead and whatever the player has found, killed or used that would end one
	/// </summary>
	/// <remarks>
	/// The server picks a raid now and then from those that can come, each for a player it can come for (see
	/// RandEventSystem.StartRandomEvent). How often it rolls for one, and its odds, stay the game's
	/// </remarks>
	internal static class VillageRaidList
	{
		/// <summary>
		/// The names of the raids that can always come to a village, by its biome
		/// </summary>
		private static readonly Dictionary<Heightmap.Biome, string[]> Raids = new Dictionary<Heightmap.Biome, string[]>
		{
			{ Heightmap.Biome.Meadows, new[] { "army_eikthyr" } },
			{ Heightmap.Biome.BlackForest, new[] { "army_theelder", "foresttrolls" } },
			{ Heightmap.Biome.Swamp, new[] { "army_bonemass", "foresttrolls", "blobs", "ghosts", "skeletons", "surtlings", "bats", "hildirboss1" } },
			{ Heightmap.Biome.Mountain, new[] { "army_moder", "bats", "ghosts", "skeletons", "wolves", "hildirboss1", "hildirboss2" } },
			{ Heightmap.Biome.Plains, new[] { "army_goblin", "foresttrolls", "blobs", "ghosts", "skeletons", "surtlings", "wolves", "bats", "hildirboss1", "hildirboss2", "hildirboss3" } },
			{ Heightmap.Biome.Mistlands, new[] { "army_gjall", "army_seekers", "skeletons", "bats", "hildirboss1", "hildirboss2", "hildirboss3" } },
			{ Heightmap.Biome.AshLands, new[] { "army_charred", "army_charredspawners", "bats", "hildirboss1", "hildirboss2", "hildirboss3" } },
			{ Heightmap.Biome.DeepNorth, new[] { "army_jotuns", "army_elakingar", "bats", "hildirboss1", "hildirboss2", "hildirboss3" } }
		};

		private static readonly string[] None = new string[0];

		/// <summary>
		/// The biome of the village at each point looked up this frame, None for a point in no village, and the frame -
		/// the game asks about the same players for every raid, and finding a village goes through everything near it
		/// </summary>
		private static readonly Dictionary<Vector3, Heightmap.Biome> biomes = new Dictionary<Vector3, Heightmap.Biome>();
		private static int biomesFrame = -1;

		/// <summary>
		/// Gets the raids that can always come to a village of a biome
		/// </summary>
		/// <param name="biome">The village's biome, or None for no village</param>
		/// <returns>Their names, none for no village</returns>
		internal static string[] For(Heightmap.Biome biome)
		{
			return(Raids.TryGetValue(biome, out string[] names) ? names : None);
		}

		/// <summary>
		/// Checks whether a raid suits a village's biome
		/// </summary>
		/// <param name="raid">The biomes the game lets the raid come to, None for all of them</param>
		/// <param name="village">The village's biome, or None for no village, which every raid suits</param>
		/// <returns>True when it does</returns>
		internal static bool Suits(Heightmap.Biome raid, Heightmap.Biome village)
		{
			return(raid == Heightmap.Biome.None || village == Heightmap.Biome.None || (raid & village) != 0);
		}

		/// <summary>
		/// Takes the players in a village whose biome a raid doesn't suit out of those it can come for, whatever ground
		/// they stand on there
		/// </summary>
		/// <param name="raid">The raid</param>
		/// <param name="points">Where the players it can come for are, changed</param>
		public static void DropUnsuited(RandomEvent raid, List<Vector3> points)
		{
			if (raid.m_biome == Heightmap.Biome.None)
			{
				return;
			}
			points.RemoveAll((Vector3 point) => !Suits(raid.m_biome, VillageBiomeAt(point)));
		}

		/// <summary>
		/// Adds the raids that can always come to the villages players are in to those that can come
		/// </summary>
		/// <remarks>
		/// Being in the village stands in for the base value and the biome underfoot the game asks for. The spots still come
		/// from GetValidEventPoints, so what else keeps a raid from a spot holds here too, like a city's celebration (see
		/// CityHolidayRaidPatch) and Zombie Apocalypse's safe circle
		/// </remarks>
		/// <param name="system">The world's event system</param>
		/// <param name="possible">The raids that can come, each with the player's spot picked for it, changed</param>
		public static void AddListed(RandEventSystem system, List<KeyValuePair<RandomEvent, Vector3>> possible)
		{
			foreach (RandomEvent raid in system.m_events)
			{
				if (!raid.m_enabled || !raid.m_random)
				{
					continue;
				}
				List<RandEventSystem.PlayerEventData> players = PlayersFor(raid);
				if (players.Count == 0)
				{
					continue;
				}
				int index = possible.FindIndex((KeyValuePair<RandomEvent, Vector3> entry) => entry.Key == raid);
				List<Vector3> points = new List<Vector3>();
				if (index >= 0)
				{
					points.AddRange(system.GetValidEventPoints(raid, RandEventSystem.s_playerEventDatas));
				}
				RandomEvent anywhere = raid.Clone();
				anywhere.m_biome = Heightmap.Biome.None;
				anywhere.m_nearBaseOnly = false;
				foreach (Vector3 point in system.GetValidEventPoints(anywhere, players))
				{
					if (!points.Contains(point))
					{
						points.Add(point);
					}
				}
				if (points.Count == 0)
				{
					continue;
				}
				KeyValuePair<RandomEvent, Vector3> picked = new KeyValuePair<RandomEvent, Vector3>(raid, points[Random.Range(0, points.Count)]);
				if (index >= 0)
				{
					possible[index] = picked;
				}
				else
				{
					possible.Add(picked);
					Plugin.Log.LogInfo("Raid: " + raid.m_name + " can come to the village at " + Coords.Of(picked.Value) + ", as one of its biome's");
				}
			}
		}

		/// <summary>
		/// Finds the players in a village a raid can always come to, on ground its monsters spawn on
		/// </summary>
		/// <param name="raid">The raid</param>
		/// <returns>What the game knows of each, with the raid as the one they're ready for</returns>
		private static List<RandEventSystem.PlayerEventData> PlayersFor(RandomEvent raid)
		{
			List<RandEventSystem.PlayerEventData> players = new List<RandEventSystem.PlayerEventData>();
			foreach (RandEventSystem.PlayerEventData player in RandEventSystem.s_playerEventDatas)
			{
				if (System.Array.IndexOf(For(VillageBiomeAt(player.position)), raid.m_name) < 0 || !SpawnsOn(raid, WorldGenerator.instance.GetBiome(player.position)))
				{
					continue;
				}
				players.Add(new RandEventSystem.PlayerEventData
				{
					position = player.position,
					baseValue = player.baseValue,
					possibleEvents = new HashSet<string> { raid.m_name }
				});
			}
			return(players);
		}

		/// <summary>
		/// Checks whether any of a raid's monsters spawn on a biome's ground - a village can stand on easier ground than
		/// its biome, where a raid like the wolves would come with no monsters
		/// </summary>
		/// <param name="raid">The raid</param>
		/// <param name="ground">The ground's biome</param>
		/// <returns>True when one does</returns>
		private static bool SpawnsOn(RandomEvent raid, Heightmap.Biome ground)
		{
			return(raid.m_spawn.Exists((SpawnSystem.SpawnData spawn) => spawn.m_enabled && (spawn.m_biome & ground) != 0));
		}

		/// <summary>
		/// Finds the biome of the village or city a point is in
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The biome, or None when it's in no village</returns>
		private static Heightmap.Biome VillageBiomeAt(Vector3 point)
		{
			if (biomesFrame != Time.frameCount)
			{
				biomesFrame = Time.frameCount;
				biomes.Clear();
			}
			if (!biomes.TryGetValue(point, out Heightmap.Biome biome))
			{
				ZDO anchor = VillageSimulation.FindAnchor(point, out Vector3 _, out float _);
				biome = ((anchor != null) ? VikingGear.Get(VillageCooking.BiomeOf(anchor)).Biome : Heightmap.Biome.None);
				biomes[point] = biome;
			}
			return(biome);
		}
	}
}
