using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where a village's vikings could go on a quest - the nearest few places of the kind the quest goes to, from the
	/// world's locations, like a burial chamber or Haldor, or else the nearest ground of the quest's biome each way out
	/// from the village - for the road search to pick the one it gets to soonest (see TravelPlanner), on the server,
	/// which has the world's locations. A city's quests look around the far ends of its joined portals too (see
	/// CityHub.FarEnds)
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
		/// How far out from a portal's far end ground of a biome is looked for, how far quests keep from the ground a city
		/// builds on, and how far from its middle that ground and CityYard past it can reach, in meters
		/// </summary>
		private const float FarEndSearchMax = 1500f;
		private const float CityYard = 30f;
		private const float CityMost = 300f;

		/// <summary>
		/// The ground of a biome found around each portal's far end, by the far end, the biome and whether it's only deep
		/// water, and how many villages there were to keep out of when it was - a world's biomes never change, so it's
		/// looked for again only once a village comes or goes
		/// </summary>
		private static readonly Dictionary<(Vector3, Heightmap.Biome, bool), List<Vector3>> farGround = new Dictionary<(Vector3, Heightmap.Biome, bool), List<Vector3>>();
		private static int farGroundVillages;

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
		/// Forgets the ground found around portals' far ends when leaving a world
		/// </summary>
		public static void Forget()
		{
			farGround.Clear();
			farGroundVillages = 0;
		}

		/// <summary>
		/// Finds the places a quest could go - around the village, and for a city, around the far ends of its joined
		/// portals. A city's foragers going to the Meadows use its portal to a Meadows village when they can (see
		/// QuestPlaces.PreferMeadowsPortal), and selling its excess goes to a village through one of its hub's portals
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="from">Where the village stands</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <returns>The places, those around the village first, nearest first, or none when there are none</returns>
		public static QuestPlaces FindAll(QuestKind kind, string item, Vector3 from, int villageBiome)
		{
			if (kind == QuestKind.SellExcess)
			{
				// One of the villages through the hub's portals, picked at random
				List<Vector3> through = CityHub.VillagesThrough(from);
				List<QuestPlaces.Place> picked = new List<QuestPlaces.Place>();
				if (through.Count > 0)
				{
					picked.Add(new QuestPlaces.Place { Spot = through[Random.Range(0, through.Count)], Biome = -1, End = -1 });
				}
				return(new QuestPlaces(picked, null));
			}
			villageBiome = QuestGame.TargetsFrom(kind, item, villageBiome);
			List<CityHub.FarEnd> ends = FarEndsFor(kind, item, from);
			List<QuestPlaces.Place> places;
			if (ResourceBook.BuysAtVillage(kind))
			{
				// Trading for food and buying barley go only to villages there are, or else to one made up, with no place to
				// go to - barley and a harbor's supplies only to a Plains village with fields
				List<Vector3> villages = FoodTrade.Villages(from, kind, villageBiome);
				places = NearestPlaces(new List<List<Vector3>> { villages }, FoodTrade.VillageChoices, from, ends);
			}
			else
			{
				places = NearestPlaces(SitesOf(kind, villageBiome).ConvertAll((string site) => Locations(site)), LocationChoices, from, ends);
			}
			if (places.Count == 0 && !ResourceBook.BuysAtVillage(kind))
			{
				places = GroundPlaces(kind, item, from, villageBiome, ends);
			}
			if (ends != null)
			{
				if (kind == QuestKind.Forage)
				{
					places = QuestPlaces.PreferMeadowsPortal(places, ends, from, TravelTime.BoatSpeed(villageBiome));
				}
				places = QuestPlaces.WithoutDoubles(places);
			}
			return(new QuestPlaces(places, ends));
		}

		/// <summary>
		/// Lists the far ends of the portals a city's quest can use, carrying what it does (see CityHub.FarEnds)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="from">Where the village stands</param>
		/// <returns>The far ends, or null for a village that isn't a city</returns>
		private static List<CityHub.FarEnd> FarEndsFor(QuestKind kind, string item, Vector3 from)
		{
			long start = PerfLog.Start();
			List<CityHub.FarEnd> ends = CityHub.FarEnds(from, Carried(kind, item).Exists((string carried) => !TravelPlanner.Teleportable(carried)));
			PerfLog.End(PerfLog.FindGroup, "a city quest's joined portals", start);
			return(ends);
		}

		/// <summary>
		/// Lists what a city's quest carries that a portal on its road has to take - what it's for or buys, and for one
		/// that trades, the coins and treasure it takes along
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <returns>The items' prefab names</returns>
		internal static List<string> Carried(QuestKind kind, string item)
		{
			List<string> carried = new List<string>();
			if (!string.IsNullOrEmpty(item))
			{
				carried.Add(item);
			}
			if (ResourceBook.IsTrade(kind))
			{
				string bought = ((kind == QuestKind.BuyBarley) ? FoodTrade.Barley : ResourceBook.BoughtItem(kind));
				if (bought != null && bought != item)
				{
					carried.Add(bought);
				}
				if (kind == QuestKind.BuySupplies)
				{
					carried.AddRange(System.Array.ConvertAll(MistlandsSupplies.FromVillage, (MistlandsSupplies.Supply supply) => supply.Item));
				}
				carried.Add(ResourceBook.Coins);
				carried.AddRange(ResourceBook.Treasure);
			}
			return(carried);
		}

		/// <summary>
		/// Lists the kinds of location a quest goes to, for the road search to pick the one it gets to soonest - the camps
		/// of every trader the village can sell treasure to, every kind of the Deep North's ruins, or the one it goes to
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <returns>The kinds, as part of their lowercase names, none for a quest that goes to ground of a biome</returns>
		internal static List<string> SitesOf(QuestKind kind, int villageBiome)
		{
			if (kind == QuestKind.SellTreasure)
			{
				return(TradersFor(villageBiome));
			}
			if (kind == QuestKind.RaidDeepNorthRuins)
			{
				return(new List<string>(RuinSites));
			}
			string location = LocationOf(kind);
			return((location != null) ? new List<string> { location } : new List<string>());
		}

		/// <summary>
		/// Picks the places a quest could go, nearest where it leaves from and nearest each far end of a city's portals
		/// </summary>
		/// <param name="found">Where every place stands, a list for each kind</param>
		/// <param name="choices">How many of each kind to pick from each of those</param>
		/// <param name="from">Where it leaves from</param>
		/// <param name="ends">The far ends, or null for a village that isn't a city</param>
		/// <returns>The places, those nearest where it leaves from first</returns>
		internal static List<QuestPlaces.Place> NearestPlaces(List<List<Vector3>> found, int choices, Vector3 from, List<CityHub.FarEnd> ends)
		{
			List<QuestPlaces.Place> places = new List<QuestPlaces.Place>();
			AddPlaces(places, found.ConvertAll((List<Vector3> spots) => Nearest(spots, from, choices)), from, -1);
			if (ends == null || ends.Count == 0 || found.Count == 0)
			{
				return(places);
			}
			long start = PerfLog.Start();
			for (int i = 0; i < ends.Count; i++)
			{
				Vector3 exit = ends[i].Exit;
				AddPlaces(places, found.ConvertAll((List<Vector3> spots) => Nearest(spots, exit, choices)), exit, i);
			}
			PerfLog.End(PerfLog.FindGroup, "quest locations by portals' far ends", start);
			return(places);
		}

		/// <summary>
		/// Adds the places found from one spot to a quest's places, nearest it first
		/// </summary>
		/// <param name="places">The places</param>
		/// <param name="found">Where those found stand, a list for each kind</param>
		/// <param name="from">Where they were looked for from</param>
		/// <param name="end">The index of the far end that is, or -1 for the village</param>
		private static void AddPlaces(List<QuestPlaces.Place> places, List<List<Vector3>> found, Vector3 from, int end)
		{
			List<Vector3> spots = new List<Vector3>();
			foreach (List<Vector3> each in found)
			{
				spots.AddRange(each);
			}
			foreach (Vector3 spot in Nearest(spots, from, spots.Count))
			{
				places.Add(new QuestPlaces.Place { Spot = spot, Biome = -1, End = end });
			}
		}

		/// <summary>
		/// Finds dry ground of the biomes a quest goes to, or for a sea hunt their deep water, around the village and
		/// around each far end of a city's portals. A city's hunters and foragers, and any quest around a far end, keep out
		/// of other villages' yards and fields
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="from">Where the village stands</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <param name="ends">The far ends, or null for a village that isn't a city</param>
		/// <returns>The places, those around the village first, nearest first</returns>
		private static List<QuestPlaces.Place> GroundPlaces(QuestKind kind, string item, Vector3 from, int villageBiome, List<CityHub.FarEnd> ends)
		{
			bool gathers = (kind == QuestKind.Hunt || kind == QuestKind.Forage);
			// Each biome whose prey or plants give it, like every one with birds for feathers
			List<int> biomes = (gathers ? QuestLoot.BiomesFor(kind, item ?? "", villageBiome) : new List<int> { BiomeOf(kind, item, villageBiome) });
			// The serpents swim the Ashlands' deep water, which the village's boat sails out on
			bool sea = (kind == QuestKind.HuntSerpents);
			System.Func<Vector3, bool> near = (Vector3 spot) => Suits(spot, sea);
			if (ends != null && gathers)
			{
				List<KeyValuePair<Vector3, ZDO>> villages = TravelPlanner.VillageSpots().FindAll((KeyValuePair<Vector3, ZDO> village) => Flat(village.Key, from) > OwnBiomeMin);
				near = (Vector3 spot) => Suits(spot, sea) && OutsideVillages(spot, villages);
			}
			if (kind == QuestKind.Hunt && string.IsNullOrEmpty(item) && ends == null && FoodTrade.GrowsNothingAt(from, villageBiome))
			{
				List<QuestPlaces.Place> best = BestHuntGround(from, villageBiome);
				if (best.Count > 0)
				{
					return(best);
				}
			}
			List<QuestPlaces.Place> places = new List<QuestPlaces.Place>();
			foreach (int biome in biomes)
			{
				float min = ((biome == villageBiome && !sea) ? OwnBiomeMin : 0f);
				foreach (Vector3 spot in NearestBiome(VikingGear.Get(biome).Biome, from, min, near))
				{
					places.Add(new QuestPlaces.Place { Spot = spot, Biome = biome, End = -1 });
				}
			}
			places.Sort((QuestPlaces.Place a, QuestPlaces.Place b) => Flat(from, a.Spot).CompareTo(Flat(from, b.Spot)));
			if (ends == null || ends.Count == 0)
			{
				return(places);
			}
			long start = PerfLog.Start();
			for (int i = 0; i < ends.Count; i++)
			{
				foreach (int biome in biomes)
				{
					foreach (Vector3 spot in FarGround(ends[i].Exit, VikingGear.Get(biome).Biome, sea))
					{
						places.Add(new QuestPlaces.Place { Spot = spot, Biome = biome, End = i });
					}
				}
			}
			PerfLog.End(PerfLog.FindGroup, "quest ground by portals' far ends", start);
			return(places);
		}

		/// <summary>
		/// Finds the ground a hunt for food of a village that grows nothing goes to - of the biomes no harder than its own
		/// whose prey has food, the one a hunter brings the most home from (see HungryVillages.BestHunt), by how far its
		/// nearest ground is, leaving out an easier biome's with the sea in between
		/// </summary>
		/// <param name="from">Where the village stands</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <returns>The places, nearest first, none when no biome leaves time for a hunt</returns>
		private static List<QuestPlaces.Place> BestHuntGround(Vector3 from, int villageBiome)
		{
			if (EnvMan.instance == null)
			{
				return(new List<QuestPlaces.Place>());
			}
			float daylight = QuestRules.Daylight(QuestRules.MorningStart, EnvMan.instance.m_dayLengthSec, false);
			float max = Mathf.Min(SearchMax, daylight * TravelTime.Speed / 2f);
			List<HungryVillages.HuntGround> grounds = new List<HungryVillages.HuntGround>();
			Dictionary<int, List<Vector3>> spots = new Dictionary<int, List<Vector3>>();
			// The village's own first, which it keeps to when an easier one is only as good
			for (int biome = villageBiome; biome >= 0; biome--)
			{
				List<HungryVillages.Prey> prey = QuestLoot.PreyFor(biome, "").ConvertAll(QuestLoot.PreyWorth);
				if (prey.Count == 0)
				{
					continue;
				}
				int huntBiome = biome;
				List<Vector3> found = NearestBiome(VikingGear.Get(biome).Biome, from, OwnBiomeMin, (Vector3 spot) => Suits(spot, false), max).FindAll((Vector3 spot) => huntBiome == villageBiome || !SeaBetween(from, spot));
				if (found.Count > 0)
				{
					spots[biome] = found;
					grounds.Add(new HungryVillages.HuntGround { Biome = biome, Worth = HungryVillages.WorthOf(prey), Away = Flat(from, found[0]) / TravelTime.Speed });
				}
			}
			int best = HungryVillages.BestHunt(grounds, daylight);
			return((best >= 0) ? spots[best].ConvertAll((Vector3 spot) => new QuestPlaces.Place { Spot = spot, Biome = best, End = -1 }) : new List<QuestPlaces.Place>());
		}

		/// <summary>
		/// Checks whether the sea lies between two spots, looking every SpotStep along the line from one to the other
		/// </summary>
		/// <param name="from">The one</param>
		/// <param name="to">The other</param>
		/// <returns>True when it does</returns>
		private static bool SeaBetween(Vector3 from, Vector3 to)
		{
			int steps = Mathf.CeilToInt(Flat(from, to) / SpotStep);
			for (int i = 1; i < steps; i++)
			{
				Vector3 at = Vector3.Lerp(from, to, (float)i / steps);
				if (TravelPlanner.Sample(at.x, at.z).Sea)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a spot suits what a quest does there - deep water for a sea hunt, and dry ground for any other
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="sea">Whether the quest is a sea hunt</param>
		/// <returns>True when it does</returns>
		private static bool Suits(Vector3 spot, bool sea)
		{
			return(sea ? TravelPlanner.Sample(spot.x, spot.z).Sea : TravelPlanner.IsDry(spot.x, spot.z));
		}

		/// <summary>
		/// Finds dry ground of a biome, or its deep water, around a portal's far end, up to FarEndSearchMax out, clear of
		/// the yards and fields of the villages there, and keeps it for the next quest
		/// </summary>
		/// <param name="exit">The far end</param>
		/// <param name="biome">The biome</param>
		/// <param name="sea">Whether it's for a sea hunt, which goes only to deep water</param>
		/// <returns>The spots, nearest first - not to be changed</returns>
		private static List<Vector3> FarGround(Vector3 exit, Heightmap.Biome biome, bool sea)
		{
			List<KeyValuePair<Vector3, ZDO>> all = TravelPlanner.VillageSpots();
			if (all.Count != farGroundVillages)
			{
				farGround.Clear();
				farGroundVillages = all.Count;
			}
			if (farGround.TryGetValue((exit, biome, sea), out List<Vector3> kept))
			{
				return(kept);
			}
			List<KeyValuePair<Vector3, ZDO>> villages = all.FindAll((KeyValuePair<Vector3, ZDO> village) => Flat(village.Key, exit) < FarEndSearchMax + CityMost);
			List<Vector3> found = NearestBiome(biome, exit, 0f, (Vector3 spot) => Suits(spot, sea) && OutsideVillages(spot, villages), FarEndSearchMax);
			farGround[(exit, biome, sea)] = found;
			return(found);
		}

		/// <summary>
		/// Checks whether a spot is clear of villages' yards and fields - OwnBiomeMin from where each stands, and for a
		/// city, CityYard from all the ground it builds on too
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="villages">Where the villages stand, with each city's anchor's ZDO (see TravelPlanner.VillageSpots)</param>
		/// <returns>True when it is</returns>
		internal static bool OutsideVillages(Vector3 spot, List<KeyValuePair<Vector3, ZDO>> villages)
		{
			foreach (KeyValuePair<Vector3, ZDO> village in villages)
			{
				if (Flat(village.Key, spot) < OwnBiomeMin)
				{
					return(false);
				}
				// Working out a city's plan the first time is slow, so only for a spot that could be on its ground
				CityPlan plan = ((village.Value != null && Flat(village.Key, spot) < CityMost) ? CityBuilder.PlanOf(village.Value) : null);
				if (plan != null && plan.Reaches(new Vector2(spot.x - village.Key.x, spot.z - village.Key.z), CityYard))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Finds where a quest goes on to after the place it goes to - Haldor's camps, nearest that place and nearest the
		/// far ends of the city's portals, for a city's trip to Hildir for fireworks that also buys a thunderstone for its
		/// show's finale
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or ""</param>
		/// <param name="home">Where the village stands</param>
		/// <param name="from">The place it goes to first</param>
		/// <returns>The spots, those nearest that place first, or none for a quest that goes nowhere after</returns>
		public static List<Vector3> SecondStops(QuestKind kind, string item, Vector3 home, Vector3 from)
		{
			if (kind == QuestKind.BuyFireworks && item == CityFireworks.Thunderstone)
			{
				List<QuestPlaces.Place> camps = NearestPlaces(new List<List<Vector3>> { Locations(TraderCamps[1]) }, LocationChoices, from, FarEndsFor(kind, item, home));
				return(QuestPlaces.WithoutDoubles(camps).ConvertAll((QuestPlaces.Place camp) => camp.Spot));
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
				case QuestKind.BuyBait:
					return("vendor_blackforest");
				case QuestKind.BuyFireworks:
					return("hildir_camp");
				case QuestKind.BuySpice:
				case QuestKind.BuyMistlandsSpice:
				case QuestKind.BuyAshlandsSpice:
				case QuestKind.BuyDeepNorthSpice:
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
				case QuestKind.FetchHook:
					return("rockspire");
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
				case QuestKind.BuyBait:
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
				case QuestKind.CollectSap:
				case QuestKind.FetchHook:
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
				case QuestKind.BuyMistlandsSpice:
				case QuestKind.BuyAshlandsSpice:
				case QuestKind.BuyDeepNorthSpice:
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
		/// Lists every one of the world's locations of a kind
		/// </summary>
		/// <param name="kind">Part of the location's lowercase name - at its start for "crypt", so a sunken crypt isn't
		/// taken for a burial chamber</param>
		/// <returns>Where they stand</returns>
		private static List<Vector3> Locations(string kind)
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
			return(found);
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
		/// Finds the nearest spots of a biome in the world that a check accepts (see NearestSpots)
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="from">Where to look from</param>
		/// <param name="min">How far out to start looking, in meters</param>
		/// <param name="accepts">Checks whether a spot of the biome will do</param>
		/// <param name="max">How far out to look, in meters</param>
		/// <returns>The spots, nearest first, or none that near</returns>
		private static List<Vector3> NearestBiome(Heightmap.Biome biome, Vector3 from, float min, System.Func<Vector3, bool> accepts, float max = SearchMax)
		{
			if (WorldGenerator.instance == null)
			{
				return(new List<Vector3>());
			}
			return(NearestSpots((Vector3 spot) => WorldGenerator.instance.GetBiome(spot.x, spot.z) == biome && accepts(spot), from, min, max));
		}

		/// <summary>
		/// Finds the nearest spot a check accepts each of BiomeSectors ways out from a spot, in rings out from it, stopping
		/// once the rings are BiomeFarther times as far out as the nearest found
		/// </summary>
		/// <param name="accepts">Checks whether a spot will do</param>
		/// <param name="from">Where to look from</param>
		/// <param name="min">How far out to start looking, in meters</param>
		/// <param name="max">How far out to look, in meters</param>
		/// <returns>The spots, nearest first, or none that near</returns>
		internal static List<Vector3> NearestSpots(System.Func<Vector3, bool> accepts, Vector3 from, float min, float max)
		{
			List<Vector3> found = new List<Vector3>();
			bool[] sectors = new bool[BiomeSectors];
			float stopAt = max;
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
					if (!accepts(spot))
					{
						continue;
					}
					sectors[sector] = true;
					found.Add(spot);
					if (found.Count == 1)
					{
						stopAt = Mathf.Min(max, radius * BiomeFarther);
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
