using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where a village's vikings could go on a quest - the nearest few places of the kind the quest goes to, from the
	/// world's locations, like a burial chamber or Haldor, or else the nearest ground of the quest's biome each way out
	/// from the village - for the road search to pick the one it gets to soonest (see TravelPlanner), on the server,
	/// which has the world's locations
	/// </summary>
	internal static class QuestTargets
	{
		/// <summary>
		/// How far out the nearest ground of a biome is looked for, how far apart the rings of the search are, how far
		/// apart the spots on each ring, and how far from the village the nearest ground of its own biome is, all in
		/// meters
		/// </summary>
		private const float SearchMax = 6000f;
		private const float RingStep = 64f;
		private const float SpotStep = 64f;
		private const float OwnBiomeMin = 150f;

		/// <summary>
		/// How many of the nearest locations of a kind a quest could go to, how many ways out from the village the nearest
		/// ground of a biome is looked for, and how much farther than the nearest a spot can be to still be tried
		/// </summary>
		private const int LocationChoices = 6;
		private const int BiomeSectors = 8;
		private const float BiomeFarther = 2f;

		/// <summary>
		/// The traders who buy treasure - each one's camp, as part of the location's lowercase name, what the vikings call
		/// them, and the biome the camp stands in, which is also the easiest biome a village can be to sell to them: Hildir
		/// in the Meadows, Haldor in the Black Forest and the Bog Witch in the Swamp. Any trader buys treasure in the game,
		/// each for what it's worth
		/// </summary>
		internal static readonly string[] TraderCamps = { "hildir_camp", "vendor_blackforest", "bogwitch_camp" };
		internal static readonly string[] TraderNames = { "Hildir", "Haldor", "the Bog Witch" };
		internal static readonly int[] TraderBiomes = { ResourceBook.Meadows, ResourceBook.BlackForest, ResourceBook.Swamp };

		/// <summary>
		/// The Deep North's ruins a raid on them goes to, as part of their locations' lowercase names - the memorial places
		/// with their buried chests, the darkest holes the Elaking crawl out of, and the holes with timber halls
		/// </summary>
		internal static readonly string[] RuinSites = { "northmemorialplace", "thedarkesthole", "thehole" };

		/// <summary>
		/// Lists the camps of the traders a village can sell its treasure to - those whose biome is no harder than its own
		/// </summary>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <returns>The camps, as part of their locations' lowercase names</returns>
		internal static List<string> TradersFor(int villageBiome)
		{
			List<string> camps = new List<string>();
			for (int i = 0; i < TraderCamps.Length; i++)
			{
				if (TraderBiomes[i] <= villageBiome)
				{
					camps.Add(TraderCamps[i]);
				}
			}
			return(camps);
		}

		/// <summary>
		/// Gets what the vikings call the trader whose camp stands in a biome
		/// </summary>
		/// <param name="biome">The camp's biome, by VikingGear's order</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order, for the trader to name when the camp's
		/// biome isn't known - the one of the hardest biome it can sell to</param>
		/// <returns>The trader's name</returns>
		internal static string TraderName(int biome, int villageBiome)
		{
			int found = System.Array.IndexOf(TraderBiomes, biome);
			if (found >= 0)
			{
				return(TraderNames[found]);
			}
			int best = 0;
			for (int i = 0; i < TraderBiomes.Length; i++)
			{
				best = ((TraderBiomes[i] <= villageBiome) ? i : best);
			}
			return(TraderNames[best]);
		}

		/// <summary>
		/// Finds the places a quest could go
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="from">Where the village stands</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <returns>The spots, nearest first, or none when there are none</returns>
		public static List<Vector3> FindAll(QuestKind kind, string item, Vector3 from, int villageBiome)
		{
			// Trading for food and buying barley go only to villages there are, or else to one made up, with no place to go
			// to - barley only to a Plains village with fields
			if (ResourceBook.BuysAtVillage(kind))
			{
				return(FoodTrade.Villages(from, FoodTrade.TradeBiome(kind, villageBiome), kind == QuestKind.BuyBarley));
			}
			// Selling a city's excess goes to the village through one of its hub's portals, picked at random
			if (kind == QuestKind.SellExcess)
			{
				List<Vector3> through = CityHub.VillagesThrough(from);
				return((through.Count > 0) ? new List<Vector3> { through[Random.Range(0, through.Count)] } : through);
			}
			if (kind == QuestKind.SellTreasure)
			{
				// The camps of every trader the village can sell to, for the road search to pick the one it gets to soonest
				List<Vector3> camps = new List<Vector3>();
				foreach (string camp in TradersFor(villageBiome))
				{
					camps.AddRange(NearestLocations(camp, from));
				}
				if (camps.Count > 0)
				{
					camps.Sort((Vector3 a, Vector3 b) => Utils.DistanceXZ(from, a).CompareTo(Utils.DistanceXZ(from, b)));
					return(camps);
				}
			}
			if (kind == QuestKind.RaidDeepNorthRuins)
			{
				// Every kind of ruin, for the road search to pick the one it gets to soonest
				List<Vector3> ruins = new List<Vector3>();
				foreach (string site in RuinSites)
				{
					ruins.AddRange(NearestLocations(site, from));
				}
				if (ruins.Count > 0)
				{
					ruins.Sort((Vector3 a, Vector3 b) => Utils.DistanceXZ(from, a).CompareTo(Utils.DistanceXZ(from, b)));
					return(ruins);
				}
			}
			if (kind == QuestKind.HuntSerpents)
			{
				// The serpents swim the Ashlands' deep water, which the village's boat sails out on
				return(NearestBiome(Heightmap.Biome.AshLands, from, 0f, (Vector3 spot) => TravelPlanner.Sample(spot.x, spot.z).Sea));
			}
			string location = LocationOf(kind);
			if (location != null)
			{
				List<Vector3> locations = NearestLocations(location, from);
				if (locations.Count > 0)
				{
					return(locations);
				}
			}
			if (kind == QuestKind.Hunt || kind == QuestKind.Forage)
			{
				// Each biome whose prey or plants give it, like every one with birds for feathers
				List<Vector3> spots = new List<Vector3>();
				foreach (int each in QuestLoot.BiomesFor(kind, item ?? "", villageBiome))
				{
					spots.AddRange(NearestBiome(VikingGear.Get(each).Biome, from, ((each == villageBiome) ? OwnBiomeMin : 0f)));
				}
				spots.Sort((Vector3 a, Vector3 b) => Utils.DistanceXZ(from, a).CompareTo(Utils.DistanceXZ(from, b)));
				return(spots);
			}
			int biome = BiomeOf(kind, item, villageBiome);
			return(NearestBiome(VikingGear.Get(biome).Biome, from, ((biome == villageBiome) ? OwnBiomeMin : 0f)));
		}

		/// <summary>
		/// Finds where a quest goes on to after the place it goes to - Haldor's camps, nearest that place, for a city's
		/// trip to Hildir for fireworks that also buys a thunderstone for its show's finale
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="from">The place it goes to first</param>
		/// <returns>The spots, nearest first, or none for a quest that goes nowhere after</returns>
		public static List<Vector3> SecondStops(QuestKind kind, string item, Vector3 from)
		{
			if (kind == QuestKind.BuyFireworks && item == CityFireworks.Thunderstone)
			{
				return(NearestLocations(TraderCamps[1], from));
			}
			return(new List<Vector3>());
		}

		/// <summary>
		/// Gets the kind of location a quest goes to, as part of the location's lowercase name - selling treasure, which
		/// goes to whichever trader it can sell to, aside (see TradersFor)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>The name, or null for a quest that goes to ground of a biome</returns>
		internal static string LocationOf(QuestKind kind)
		{
			switch (kind)
			{
				case QuestKind.RaidCrypts:
					return("sunkencrypt");
				case QuestKind.RaidBurialChambers:
				case QuestKind.HuntGhosts:
					return("crypt");
				case QuestKind.HuntTrolls:
					return("trollcave");
				case QuestKind.HuntGoblins:
					return("goblincamp");
				case QuestKind.RaidFrostCaves:
					return("mountaincave");
				case QuestKind.RaidPutridHoles:
					return("morgenhole");
				case QuestKind.RaidInfestedMines:
					return("dvergrtownentrance");
				case QuestKind.RaidCharredFortresses:
					return("charredfortress");
				case QuestKind.RaidMorkhalla:
					return("morkborg");
				case QuestKind.BuyCirclet:
				case QuestKind.BuyBelt:
				case QuestKind.BuyWiderPockets:
				case QuestKind.BuyDeeperPockets:
				case QuestKind.BuyBarrelHoops:
				case QuestKind.BuyYmirFlesh:
					return("vendor_blackforest");
				case QuestKind.BuyFireworks:
					return("hildir_camp");
				case QuestKind.BuySpice:
					return("bogwitch_camp");
				case QuestKind.KillEikthyr:
					return("eikthyrnir");
				case QuestKind.KillElder:
					return("gdking");
				case QuestKind.KillBonemass:
					return("bonemass");
				case QuestKind.KillModer:
					return("dragonqueen");
				case QuestKind.KillYagluth:
					return("goblinking");
				case QuestKind.KillQueen:
					return("dvergrbossentrance");
				case QuestKind.KillFader:
					return("faderlocation");
				case QuestKind.GatherTar:
					return("tarpit");
				default:
					return(null);
			}
		}

		/// <summary>
		/// Gets the biome a quest goes to, by VikingGear's order - the ore's, the tree's, or for hunting and foraging, where
		/// the prey or plants give what it's for (see QuestLoot.TargetBiome)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="villageBiome">The village's biome</param>
		/// <returns>The biome</returns>
		internal static int BiomeOf(QuestKind kind, string item, int villageBiome)
		{
			switch (kind)
			{
				case QuestKind.MineCopper:
				case QuestKind.MineTin:
				case QuestKind.RaidBurialChambers:
				case QuestKind.HuntGhosts:
				case QuestKind.HuntTrolls:
				case QuestKind.HuntGreydwarfs:
				case QuestKind.RaidGreydwarfNests:
				case QuestKind.BuyCirclet:
				case QuestKind.BuyBelt:
				case QuestKind.BuyWiderPockets:
				case QuestKind.BuyDeeperPockets:
				case QuestKind.BuyBarrelHoops:
				case QuestKind.BuyYmirFlesh:
				case QuestKind.HuntBears:
				case QuestKind.KillElder:
					return(ResourceBook.BlackForest);
				case QuestKind.SellTreasure:
					// The hardest biome with a trader the village can sell to, when the world has none of their camps
					return(TraderBiomes[System.Math.Max(0, TradersFor(villageBiome).Count - 1)]);
				case QuestKind.MineSilver:
				case QuestKind.RaidFrostCaves:
				case QuestKind.HuntFenrings:
				case QuestKind.HuntGolems:
				case QuestKind.KillModer:
					return(ResourceBook.Mountain);
				case QuestKind.HuntSeekers:
				case QuestKind.RaidInfestedMines:
				case QuestKind.HuntGjall:
				case QuestKind.MineSoftTissue:
				case QuestKind.KillQueen:
					return(ResourceBook.Mistlands);
				case QuestKind.RaidPutridHoles:
				case QuestKind.HuntLavaBlobs:
				case QuestKind.RaidCharredFortresses:
				case QuestKind.HuntSerpents:
				case QuestKind.KillFader:
					return(ResourceBook.AshLands);
				case QuestKind.HuntJotnar:
				case QuestKind.HuntMoles:
				case QuestKind.RaidMorkhalla:
				case QuestKind.HuntElaking:
				case QuestKind.HuntBarka:
				case QuestKind.RaidDeepNorthRuins:
				case QuestKind.BlastGold:
					return(ResourceBook.DeepNorth);
				case QuestKind.RaidCrypts:
				case QuestKind.HuntAbominations:
				case QuestKind.HuntWrithans:
				case QuestKind.KillBonemass:
				case QuestKind.BuySpice:
					return(ResourceBook.Swamp);
				case QuestKind.HuntGoblins:
				case QuestKind.HuntViles:
				case QuestKind.KillYagluth:
				case QuestKind.GatherTar:
					return(ResourceBook.Plains);
				case QuestKind.BuyFireworks:
					// A trip for a thunderstone goes on from Hildir's to Haldor's
					return((item == CityFireworks.Thunderstone) ? ResourceBook.BlackForest : ResourceBook.Meadows);
				case QuestKind.KillEikthyr:
				case QuestKind.FindBees:
				case QuestKind.HuntGreylings:
					return(ResourceBook.Meadows);
				case QuestKind.ChopTrees:
					return(TreeBiome(item, villageBiome));
				case QuestKind.MineStone:
					return(StoneBiome(villageBiome));
				case QuestKind.Hunt:
				case QuestKind.Forage:
					return(QuestLoot.BiomeFor(kind, item ?? "", villageBiome));
				default:
					return(villageBiome);
			}
		}

		/// <summary>
		/// Gets the biome a quest mines stone in - the village's own, where boulders stand nearly everywhere, but for a
		/// Swamp village, which has few, mining in the Black Forest, and an Ashlands village, whose rocks break into
		/// grausten, mining in the Mistlands
		/// </summary>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int StoneBiome(int villageBiome)
		{
			switch (villageBiome)
			{
				case ResourceBook.Swamp:
					return(ResourceBook.BlackForest);
				case ResourceBook.AshLands:
					return(ResourceBook.Mistlands);
				default:
					return(villageBiome);
			}
		}

		/// <summary>
		/// Gets the biome a quest cuts the trees a kind of wood comes from in - the village's own when trees there give
		/// it, by the game's vegetation (see TreeGrowth), or else the hardest biome easier than the village's that has
		/// them, or else where that wood usually grows (see UsualTreeBiome). Resin is cut from the trees any axe cuts that
		/// give the most of it for the chopping, in whichever biome no harder than the village's they grow, since those
		/// that give some grow nearly everywhere (see TreeGrowth.RichestBiome)
		/// </summary>
		/// <param name="item">The wood's prefab name, or resin's</param>
		/// <param name="villageBiome">The village's biome</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int TreeBiome(string item, int villageBiome)
		{
			if (item == VillageLighting.ResinPrefab)
			{
				int richest = TreeGrowth.RichestBiome(item, villageBiome, 0);
				return((richest >= 0) ? richest : UsualTreeBiome(item, villageBiome));
			}
			return(TreeBiome(item, villageBiome, TreeGrowth.Grows));
		}

		/// <summary>
		/// Gets the biome a quest cuts the trees a kind of wood comes from in (see TreeBiome), by which biomes grow them
		/// </summary>
		/// <param name="item">The wood's prefab name</param>
		/// <param name="villageBiome">The village's biome</param>
		/// <param name="grows">Whether a biome, by VikingGear's order, grows trees that give an item, or null when that
		/// isn't known</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int TreeBiome(string item, int villageBiome, System.Func<string, int, bool?> grows)
		{
			bool? own = grows(item, villageBiome);
			if (own == null)
			{
				return(UsualTreeBiome(item, villageBiome));
			}
			if (own.Value)
			{
				return(villageBiome);
			}
			for (int biome = villageBiome - 1; biome >= 0; biome--)
			{
				if (grows(item, biome) == true)
				{
					return(biome);
				}
			}
			return(UsualTreeBiome(item, villageBiome));
		}

		/// <summary>
		/// Gets the biome the trees a kind of wood or resin comes from usually grow in, for when the game's vegetation
		/// can't say - for resin, the Black Forest's pines, or a Meadows village's own trees
		/// </summary>
		/// <param name="item">The wood's prefab name, or resin's</param>
		/// <param name="villageBiome">The village's biome, for plain wood, which grows nearly everywhere</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int UsualTreeBiome(string item, int villageBiome)
		{
			switch (item)
			{
				case VillageLighting.ResinPrefab:
					return(System.Math.Min(villageBiome, ResourceBook.BlackForest));
				case "FineWood":
					return(ResourceBook.Meadows);
				case "RoundLog":
					return(ResourceBook.BlackForest);
				case "ElderBark":
					return(ResourceBook.Swamp);
				case "YggdrasilWood":
					return(ResourceBook.Mistlands);
				case "Blackwood":
					return(ResourceBook.AshLands);
				case "Frostwood":
					return(ResourceBook.DeepNorth);
				default:
					return(villageBiome);
			}
		}

		/// <summary>
		/// Finds the nearest LocationChoices of the world's locations of a kind
		/// </summary>
		/// <param name="kind">Part of the location's lowercase name - at its start for "crypt", so a sunken crypt isn't
		/// taken for a burial chamber</param>
		/// <param name="from">Where to look from</param>
		/// <returns>Where they stand, nearest first</returns>
		private static List<Vector3> NearestLocations(string kind, Vector3 from)
		{
			List<Vector3> found = new List<Vector3>();
			if (ZoneSystem.instance == null)
			{
				return(found);
			}
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				// The location's own name first, as the Bog Witch's camp has Hildir's camp's prefab name in the game's list
				ZoneSystem.ZoneLocation location = instance.m_location;
				string name = ((location != null) ? (!string.IsNullOrEmpty(location.m_name) ? location.m_name : location.m_prefabName) : null);
				if (name != null && Matches(name.ToLowerInvariant(), kind))
				{
					found.Add(instance.m_position);
				}
			}
			return(Nearest(found, from, LocationChoices));
		}

		/// <summary>
		/// Picks the nearest of a list of spots
		/// </summary>
		/// <param name="spots">The spots</param>
		/// <param name="from">Where to measure from</param>
		/// <param name="count">How many to pick</param>
		/// <returns>The nearest, nearest first</returns>
		internal static List<Vector3> Nearest(List<Vector3> spots, Vector3 from, int count)
		{
			List<Vector3> sorted = new List<Vector3>(spots);
			sorted.Sort((Vector3 a, Vector3 b) => Flat(a, from).CompareTo(Flat(b, from)));
			if (sorted.Count > count)
			{
				sorted.RemoveRange(count, sorted.Count - count);
			}
			return(sorted);
		}

		/// <summary>
		/// Measures the distance between two points across the ground, leaving out height
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		private static float Flat(Vector3 a, Vector3 b)
		{
			float dx = a.x - b.x;
			float dz = a.z - b.z;
			return(Mathf.Sqrt(dx * dx + dz * dz));
		}

		/// <summary>
		/// Checks whether a location's name is of a kind
		/// </summary>
		/// <param name="name">The location's lowercase name</param>
		/// <param name="kind">Part of the name - at its start for "crypt"</param>
		/// <returns>True when it is</returns>
		internal static bool Matches(string name, string kind)
		{
			return((kind == "crypt") ? name.StartsWith(kind, System.StringComparison.Ordinal) : name.Contains(kind));
		}

		/// <summary>
		/// Finds the nearest spot of a biome each of BiomeSectors ways out from a spot, in rings out from it - any of its
		/// ground or water, or only those a check accepts, like the Ashlands' deep water - stopping once the rings are
		/// BiomeFarther times as far out as the nearest found
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="from">Where to look from</param>
		/// <param name="min">How far out to start looking, in meters</param>
		/// <param name="accepts">Checks whether a spot of the biome will do, or null when any will</param>
		/// <returns>The spots, nearest first, or none within SearchMax</returns>
		private static List<Vector3> NearestBiome(Heightmap.Biome biome, Vector3 from, float min, System.Func<Vector3, bool> accepts = null)
		{
			List<Vector3> found = new List<Vector3>();
			if (WorldGenerator.instance == null)
			{
				return(found);
			}
			bool[] sectors = new bool[BiomeSectors];
			float stopAt = SearchMax;
			for (float radius = Mathf.Max(RingStep, min); radius <= stopAt; radius += RingStep)
			{
				int spots = Mathf.Max(8, Mathf.CeilToInt(2f * Mathf.PI * radius / SpotStep));
				for (int i = 0; i < spots; i++)
				{
					int sector = SectorOf(i, spots, BiomeSectors);
					if (sectors[sector])
					{
						continue;
					}
					float angle = 2f * Mathf.PI * i / spots;
					Vector3 spot = from + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
					if (WorldGenerator.instance.GetBiome(spot.x, spot.z) != biome || (accepts != null && !accepts(spot)))
					{
						continue;
					}
					sectors[sector] = true;
					found.Add(spot);
					if (found.Count == 1)
					{
						stopAt = Mathf.Min(SearchMax, radius * BiomeFarther);
					}
				}
			}
			return(found);
		}

		/// <summary>
		/// Gets which of a number of equal slices of a circle a spot on a ring falls in
		/// </summary>
		/// <param name="index">The spot's index on the ring</param>
		/// <param name="spots">How many spots the ring has</param>
		/// <param name="sectors">How many slices the circle is cut into</param>
		/// <returns>The slice's index</returns>
		internal static int SectorOf(int index, int spots, int sectors)
		{
			return(Mathf.Clamp(index * sectors / Mathf.Max(1, spots), 0, sectors - 1));
		}
	}
}
