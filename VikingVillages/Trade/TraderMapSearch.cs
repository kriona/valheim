using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds the places a wandering merchant's maps mark for a player - the server lists the nearest of each map's
	/// locations to the village, the leviathans that haven't sunk, the cities or the villages, since only it knows them
	/// all, and the player's own game keeps those still to be found (see TraderMaps.Pick). The next biome's nearest spot
	/// is found on the player's own game, from the world's shape. Buying a trader's map has the server place the camp it
	/// marks first (see PlaceCamp), so it's the one camp of theirs the world keeps
	/// </summary>
	internal static class TraderMapSearch
	{
		/// <summary>
		/// The routed RPCs a player asks the server by, and it answers by
		/// </summary>
		private const string AskRpc = "vv_TraderMapAsk";
		private const string AnswerRpc = "vv_TraderMapAnswer";

		/// <summary>
		/// How many of the nearest places of each map the server sends, so there are enough left once those found are
		/// left out
		/// </summary>
		private const int PlacesSent = 30;

		/// <summary>
		/// What the server looks through for a map's places, as a player asks for them - the world's locations, its
		/// leviathans, its cities or its villages
		/// </summary>
		private const int SearchLocations = 0;
		private const int SearchLeviathans = 1;
		private const int SearchCities = 2;
		private const int SearchVillages = 3;

		/// <summary>
		/// How near a pin of the player's has to be to a place for it to count as found, in meters
		/// </summary>
		internal const float PinnedReach = 30f;

		/// <summary>
		/// The routed RPCs a player asks the server to settle where a trader's camp is by, and it answers by
		/// </summary>
		private const string PlaceRpc = "vv_TraderCampPlace";
		private const string PlacedRpc = "vv_TraderCampPlaced";

		/// <summary>
		/// How long the server keeps trying to lay out a camp's zone before it gives up, in seconds
		/// </summary>
		private const float PlaceTimeout = 30f;

		/// <summary>
		/// A trader's camp the server is laying out the zone of for a player who bought its map (see OnPlace)
		/// </summary>
		private class Placing
		{
			public long Sender;
			public int Id;
			public string Name;
			public Vector3 Place;
			public float Until;
		}

		/// <summary>
		/// The camps the server is laying out, and on the player's game, what's done with each answer, by the number it
		/// was asked with
		/// </summary>
		private static readonly List<Placing> placing = new List<Placing>();
		private static readonly Dictionary<int, System.Action<bool>> waitingPlaced = new Dictionary<int, System.Action<bool>>();

		/// <summary>
		/// The camps shown on the local player's map until the game shows its own icon there (see AddTraderPin)
		/// </summary>
		private static readonly List<Minimap.PinData> shownCamps = new List<Minimap.PinData>();

		/// <summary>
		/// How far apart the spots looked at for the next biome are, how far from the village it's looked for, and how
		/// wide a square of the map one spot is kept for, for the road planner to reach (see NextBiomeSpots), in meters
		/// </summary>
		private const float BiomeStep = 128f;
		private const float BiomeReach = 8000f;
		private const float BiomeSpacing = 256f;

		/// <summary>
		/// What's done with each answer, by the number it was asked with
		/// </summary>
		private static readonly Dictionary<int, System.Action<Dictionary<string, List<Vector3>>>> waiting = new Dictionary<int, System.Action<Dictionary<string, List<Vector3>>>>();
		private static int nextAsk = 1;

		/// <summary>
		/// The names of the places the server's answers held that have one - the cities and villages - filtered for
		/// whoever gave each, by where it stands
		/// </summary>
		private static readonly Dictionary<Vector3, string> placeNames = new Dictionary<Vector3, string>();

		/// <summary>
		/// Registers the RPCs with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<ZPackage>(AskRpc, OnAsk);
			ZRoutedRpc.instance.Register<ZPackage>(AnswerRpc, OnAnswer);
			ZRoutedRpc.instance.Register<int, string, Vector3>(PlaceRpc, OnPlace);
			ZRoutedRpc.instance.Register<int, bool>(PlacedRpc, OnPlaced);
			waiting.Clear();
			placing.Clear();
			waitingPlaced.Clear();
			placeNames.Clear();
		}

		/// <summary>
		/// Gets the name of a place the server sent - a city's or village's
		/// </summary>
		/// <param name="place">Where it stands</param>
		/// <returns>The name, or "" when it has none</returns>
		public static string PlaceName(Vector3 place)
		{
			return(placeNames.TryGetValue(place, out string name) ? name : "");
		}

		/// <summary>
		/// Gets the name of the first place of a map that has one, for the name the map is sold as (see
		/// TraderMaps.TitleFor)
		/// </summary>
		/// <param name="places">The places the map marks</param>
		/// <returns>The name, or "" when none has one</returns>
		public static string PlaceName(List<Vector3> places)
		{
			foreach (Vector3 place in places)
			{
				string name = PlaceName(place);
				if (name.Length > 0)
				{
					return(name);
				}
			}
			return("");
		}

		/// <summary>
		/// Gives up on the answers this client is waiting for, for when the mod is turned off and they'd be dropped -
		/// each camp still being settled answered as not placed, so its map's coins go back to the player (see
		/// TraderWindow.CampSettled)
		/// </summary>
		public static void CancelWaiting()
		{
			List<System.Action<bool>> unanswered = new List<System.Action<bool>>(waitingPlaced.Values);
			waitingPlaced.Clear();
			waiting.Clear();
			foreach (System.Action<bool> answered in unanswered)
			{
				answered(false);
			}
		}

		/// <summary>
		/// Asks the server to settle a trader's camp where a map the player is buying marks it - since only one of each
		/// trader's camps the world plans is ever placed, the rest taken away once one is, a camp that hasn't been placed
		/// yet is placed then, so the map never marks a camp that goes away
		/// </summary>
		/// <param name="location">The game's name of the camp's location</param>
		/// <param name="place">Where the map marks it</param>
		/// <param name="answered">What's done with the answer - whether the camp is there for good</param>
		public static void PlaceCamp(string location, Vector3 place, System.Action<bool> answered)
		{
			if (ZRoutedRpc.instance == null)
			{
				answered(false);
				return;
			}
			int id = nextAsk++;
			waitingPlaced[id] = answered;
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), PlaceRpc, id, location, place);
		}

		/// <summary>
		/// Takes a player's ask to settle a trader's camp, on the server, to work on each frame (see Update)
		/// </summary>
		/// <param name="sender">The player's peer</param>
		/// <param name="id">The number it was asked with</param>
		/// <param name="location">The game's name of the camp's location</param>
		/// <param name="place">Where the map marks it</param>
		private static void OnPlace(long sender, int id, string location, Vector3 place)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null)
			{
				return;
			}
			placing.Add(new Placing { Sender = sender, Id = id, Name = location, Place = place, Until = Time.time + PlaceTimeout });
		}

		/// <summary>
		/// Works on the camps players asked to settle, on the server - answering each once it's placed, and showing it on
		/// every player's map (see CampIcons.Reveal), or once it can't be: taken away for another of its trader's camps,
		/// or its zone not laid out within PlaceTimeout
		/// </summary>
		public static void Update()
		{
			for (int i = placing.Count - 1; i >= 0; i--)
			{
				Placing camp = placing[i];
				bool? placed = TryPlace(camp);
				if (placed == null && Time.time < camp.Until)
				{
					continue;
				}
				placing.RemoveAt(i);
				if (placed == true)
				{
					CampIcons.Reveal(camp.Place);
				}
				else
				{
					Plugin.Log.LogWarning("Trader: " + camp.Name + " at " + Coords.Of(camp.Place) + " couldn't be placed for a bought map" + ((placed == null) ? ", as its zone wasn't laid out in time" : ", as it's no longer in the world's plan"));
				}
				if (ZRoutedRpc.instance != null)
				{
					ZRoutedRpc.instance.InvokeRoutedRPC(camp.Sender, PlacedRpc, camp.Id, placed == true);
				}
			}
		}

		/// <summary>
		/// Lays out a camp's zone the way the server does those around a player out of their sight - its terrain and
		/// what's built and grows there, without loading it - which places the camp, and takes away the trader's other
		/// planned camps
		/// </summary>
		/// <param name="camp">The camp</param>
		/// <returns>True once it's placed, false when it never will be, and null while the zone can't be laid out
		/// yet - its terrain or the camp still loading</returns>
		private static bool? TryPlace(Placing camp)
		{
			ZoneSystem zones = ZoneSystem.instance;
			if (zones == null)
			{
				return(false);
			}
			Vector2s zone = ZoneSystem.GetZone(camp.Place);
			if (!zones.m_locationInstances.TryGetValue(zone, out ZoneSystem.LocationInstance location) || location.m_location == null || location.m_location.m_name != camp.Name || Utils.DistanceXZ(location.m_position, camp.Place) > 1f)
			{
				return(false);
			}
			if (location.m_placed)
			{
				return(true);
			}
			if (zones.IsZoneGenerated(zone))
			{
				return(false);
			}
			if (!zones.SpawnZone(zone, ZoneSystem.SpawnMode.Ghost, out GameObject _))
			{
				return(null);
			}
			return(zones.m_locationInstances.TryGetValue(zone, out location) && location.m_placed);
		}

		/// <summary>
		/// Takes the server's answer to settling a camp, on the player's game
		/// </summary>
		/// <param name="sender">The server's peer</param>
		/// <param name="id">The number it was asked with</param>
		/// <param name="placed">Whether the camp is there for good</param>
		private static void OnPlaced(long sender, int id, bool placed)
		{
			if (waitingPlaced.TryGetValue(id, out System.Action<bool> answered))
			{
				waitingPlaced.Remove(id);
				answered(placed);
			}
		}

		/// <summary>
		/// Asks the server for the places of some maps nearest a village
		/// </summary>
		/// <param name="village">The village's middle</param>
		/// <param name="offers">The maps</param>
		/// <param name="answered">What's done with the places, by map ID, nearest first</param>
		public static void Ask(Vector3 village, List<TraderMaps.Offer> offers, System.Action<Dictionary<string, List<Vector3>>> answered)
		{
			if (ZRoutedRpc.instance == null)
			{
				return;
			}
			int id = nextAsk++;
			waiting[id] = answered;
			ZPackage package = new ZPackage();
			package.Write(id);
			package.Write(village);
			List<TraderMaps.Offer> asked = offers.FindAll((TraderMaps.Offer offer) => offer.Kind != TraderMaps.Kind.NextBiome);
			package.Write(asked.Count);
			foreach (TraderMaps.Offer offer in asked)
			{
				package.Write(offer.Id);
				package.Write(SearchFor(offer.Kind));
				package.Write(string.Join(",", offer.Locations));
			}
			TraderMaps.Offer next = offers.Find((TraderMaps.Offer offer) => offer.Kind == TraderMaps.Kind.NextBiome);
			package.Write((next != null) ? next.Id : "");
			package.Write((next != null) ? next.EasiestBiome : -1);
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), AskRpc, package);
		}

		/// <summary>
		/// Works out what the server looks through for the places of a kind of map
		/// </summary>
		/// <param name="kind">The kind of map</param>
		/// <returns>SearchLocations, SearchLeviathans, SearchCities or SearchVillages</returns>
		internal static int SearchFor(TraderMaps.Kind kind)
		{
			if (kind == TraderMaps.Kind.Leviathan)
			{
				return(SearchLeviathans);
			}
			if (kind == TraderMaps.Kind.Village)
			{
				return(SearchVillages);
			}
			return((kind == TraderMaps.Kind.City) ? SearchCities : SearchLocations);
		}

		/// <summary>
		/// Answers a player asking for the places of some maps, on the server - once the road to the next biome is planned,
		/// when they asked for its map (see NextBiomePlace)
		/// </summary>
		/// <param name="sender">The player's peer</param>
		/// <param name="package">What they asked</param>
		private static void OnAsk(long sender, ZPackage package)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null)
			{
				return;
			}
			int id = package.ReadInt();
			Vector3 village = package.ReadVector3();
			int count = package.ReadInt();
			List<KeyValuePair<string, List<Vector3>>> found = new List<KeyValuePair<string, List<Vector3>>>();
			Dictionary<Vector3, KeyValuePair<string, string>> named = new Dictionary<Vector3, KeyValuePair<string, string>>();
			for (int i = 0; i < count; i++)
			{
				string offer = package.ReadString();
				int search = package.ReadInt();
				HashSet<string> names = new HashSet<string>(package.ReadString().Split(','));
				List<Vector3> places = Search(search, names, village, named);
				places.Sort((Vector3 a, Vector3 b) => Utils.DistanceXZ(a, village).CompareTo(Utils.DistanceXZ(b, village)));
				if (places.Count > PlacesSent)
				{
					places.RemoveRange(PlacesSent, places.Count - PlacesSent);
				}
				found.Add(new KeyValuePair<string, List<Vector3>>(offer, places));
			}
			string next = package.ReadString();
			int biome = package.ReadInt();
			if (next.Length == 0)
			{
				SendAnswer(sender, id, found, named);
				return;
			}
			NextBiomePlace(village, biome, (List<Vector3> place) =>
			{
				found.Add(new KeyValuePair<string, List<Vector3>>(next, place));
				SendAnswer(sender, id, found, named);
			});
		}

		/// <summary>
		/// Sends a player the places of the maps they asked for, on the server - each with its name and who gave it, or
		/// two empty strings for a place with none
		/// </summary>
		/// <param name="sender">The player's peer</param>
		/// <param name="id">The number they asked with</param>
		/// <param name="found">Each map's places, nearest the village first, by its ID</param>
		/// <param name="named">The name of each place that has one and who gave it, by where it stands</param>
		private static void SendAnswer(long sender, int id, List<KeyValuePair<string, List<Vector3>>> found, Dictionary<Vector3, KeyValuePair<string, string>> named)
		{
			ZPackage answer = new ZPackage();
			answer.Write(id);
			answer.Write(found.Count);
			foreach (KeyValuePair<string, List<Vector3>> map in found)
			{
				answer.Write(map.Key);
				answer.Write(map.Value.Count);
				foreach (Vector3 place in map.Value)
				{
					answer.Write(place);
					bool hasName = named.TryGetValue(place, out KeyValuePair<string, string> name);
					answer.Write(hasName ? name.Key : "");
					answer.Write(hasName ? name.Value : "");
				}
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, AnswerRpc, answer);
		}

		/// <summary>
		/// Finds the spot of the biome after a village's that its vikings get to soonest, on the server - of the spots of
		/// that biome around it (see NextBiomeSpots), the one the road planner reaches first on foot, swimming, by the
		/// village biome's boat and through portals, keeping out of harder biomes where it can (see TravelPlanner.PlanTo),
		/// so the biome across the village's own land is picked over one nearer across the sea. When no road reaches any,
		/// the nearest in a straight line
		/// </summary>
		/// <param name="village">The village's middle</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="done">What's done with the spot - in a list of one, or empty when there's none within BiomeReach</param>
		private static void NextBiomePlace(Vector3 village, int biome, System.Action<List<Vector3>> done)
		{
			List<Vector3> spots = NextBiomeSpots(village, biome);
			if (spots.Count == 0)
			{
				done(spots);
				return;
			}
			string label = "a trader's map to the " + VikingGear.BiomeName(biome + 1);
			TravelPlanner.PlanTo(village, TravelParty.Of(biome), spots, label, false, (TravelPlanner.Answer answer) =>
			{
				done(new List<Vector3> { (answer.Found ? answer.Destination : spots[0]) });
			});
		}

		/// <summary>
		/// Lists spots of the biome after a village's around it, on dry land, nearest first - in rings BiomeStep apart out
		/// to BiomeReach, keeping one in each square BiomeSpacing wide, so the road planner has the edge of each stretch
		/// of the biome to reach without thousands of spots
		/// </summary>
		/// <param name="village">The village's middle</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The spots</returns>
		private static List<Vector3> NextBiomeSpots(Vector3 village, int biome)
		{
			List<Vector3> spots = new List<Vector3>();
			if (WorldGenerator.instance == null || biome < 0 || biome + 1 >= VikingGear.Biomes.Length)
			{
				return(spots);
			}
			Heightmap.Biome wanted = VikingGear.Biomes[biome + 1].Biome;
			float water = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : 30f);
			HashSet<long> kept = new HashSet<long>();
			for (float radius = BiomeStep; radius <= BiomeReach; radius += BiomeStep)
			{
				int steps = Mathf.Max(8, Mathf.CeilToInt(2f * Mathf.PI * radius / BiomeStep));
				for (int i = 0; i < steps; i++)
				{
					float angle = 2f * Mathf.PI * i / steps;
					float x = village.x + Mathf.Cos(angle) * radius;
					float z = village.z + Mathf.Sin(angle) * radius;
					if (WorldGenerator.instance.GetBiome(x, z) != wanted)
					{
						continue;
					}
					long square = ((long)Mathf.FloorToInt(x / BiomeSpacing) << 32) ^ (uint)Mathf.FloorToInt(z / BiomeSpacing);
					float height = WorldGenerator.instance.GetHeight(x, z);
					if (height > water && kept.Add(square))
					{
						spots.Add(new Vector3(x, height, z));
					}
				}
			}
			return(spots);
		}

		/// <summary>
		/// Lists the world's locations by the names the location list gives them - not the names of the prefabs it notes
		/// for them, since the Bog Witch's camps note Hildir's
		/// </summary>
		/// <param name="names">The names</param>
		/// <returns>Where they are</returns>
		private static List<Vector3> Locations(HashSet<string> names)
		{
			List<Vector3> places = new List<Vector3>();
			foreach (ZoneSystem.LocationInstance location in ZoneSystem.instance.GetLocationList())
			{
				if (location.m_location == null)
				{
					continue;
				}
				if (names.Contains(location.m_location.m_name))
				{
					places.Add(location.m_position);
				}
			}
			return(places);
		}

		/// <summary>
		/// Lists the places a map asks the server for
		/// </summary>
		/// <param name="search">What the server looks through (see SearchFor)</param>
		/// <param name="names">The game's names of the locations or prefabs the map marks</param>
		/// <param name="village">The trader's village's middle</param>
		/// <param name="named">Each place's name and who gave it, by where it stands, added to</param>
		/// <returns>Where they are</returns>
		private static List<Vector3> Search(int search, HashSet<string> names, Vector3 village, Dictionary<Vector3, KeyValuePair<string, string>> named)
		{
			if (search == SearchLeviathans)
			{
				return(Leviathans(names));
			}
			if (search == SearchCities)
			{
				return(Cities(named));
			}
			return((search == SearchVillages) ? Villages(village, named) : Locations(names));
		}

		/// <summary>
		/// Lists the villages within reach of a trader's village (see TraderMaps.InVillageReach) - every farm the world
		/// plans whose village isn't left abandoned, where its generator stands once it's generated, and every village a
		/// player started - noting each one's name, or for a farm not set up yet the name settled for it (see
		/// VillagePlannedNames). Cities have a map of their own
		/// </summary>
		/// <param name="village">The trader's village's middle</param>
		/// <param name="named">Each village's name and who gave it, by where it stands, added to</param>
		/// <returns>Where they are</returns>
		private static List<Vector3> Villages(Vector3 village, Dictionary<Vector3, KeyValuePair<string, string>> named)
		{
			List<Vector3> places = new List<Vector3>();
			List<ZDO> generators = TravelPlanner.AllWithPrefab(VillagePaths.GeneratorPrefab);
			foreach (Vector3 farm in FarmSpawns.PlannedFarms())
			{
				ZDO generator = generators.Find((ZDO zdo) => Utils.DistanceXZ(zdo.GetPosition(), farm) <= TravelPlanner.FarmMatch);
				if (generator != null && generator.GetBool(VillagePaths.AbandonedKey))
				{
					continue;
				}
				// A village's Home pin stands at its generator, so a bought one is kept rather than doubled
				Vector3 place = ((generator != null) ? generator.GetPosition() : farm);
				if (!TraderMaps.InVillageReach(Utils.DistanceXZ(place, village)))
				{
					continue;
				}
				if (generator != null && VillageNames.At(generator, out string name, out string author))
				{
					named[place] = new KeyValuePair<string, string>(name, author);
				}
				else
				{
					string planned = VillagePlannedNames.For(farm);
					if (planned != null)
					{
						named[place] = new KeyValuePair<string, string>(planned, "");
					}
				}
				places.Add(place);
			}
			foreach (ZDO anchor in TravelPlanner.AllWithPrefab(VillageFounding.PrefabName))
			{
				Vector3 place = anchor.GetPosition();
				if (!TraderMaps.InVillageReach(Utils.DistanceXZ(place, village)))
				{
					continue;
				}
				if (VillageNames.At(anchor, out string name, out string author))
				{
					named[place] = new KeyValuePair<string, string>(name, author);
				}
				places.Add(place);
			}
			return(places);
		}

		/// <summary>
		/// Lists the world's cities, by where their anchors stand in their plazas (see CitySites.All) - every one on the
		/// server, built yet or not - noting each one's name, and naming one that has none yet the way it's named once
		/// it's built, while no player's game runs it
		/// </summary>
		/// <param name="named">Each city's name and who gave it, by where it stands, added to</param>
		/// <returns>Where they are</returns>
		private static List<Vector3> Cities(Dictionary<Vector3, KeyValuePair<string, string>> named)
		{
			List<Vector3> places = new List<Vector3>();
			foreach (ZDO anchor in CitySites.All())
			{
				if (!VillageNames.EverNamed(anchor) && (!anchor.HasOwner() || anchor.IsOwner()))
				{
					anchor.SetOwner(ZDOMan.GetSessionID());
					VillageNames.TryAutoName(anchor, anchor.GetPosition());
				}
				Vector3 place = anchor.GetPosition();
				if (VillageNames.At(anchor, out string name, out string author))
				{
					named[place] = new KeyValuePair<string, string>(name, author);
				}
				places.Add(place);
			}
			return(places);
		}

		/// <summary>
		/// Lists the leviathans of the world that haven't sunk
		/// </summary>
		/// <param name="prefabs">Their prefabs</param>
		/// <returns>Where they are</returns>
		private static List<Vector3> Leviathans(HashSet<string> prefabs)
		{
			List<Vector3> places = new List<Vector3>();
			List<ZDO> zdos = new List<ZDO>();
			foreach (string prefab in prefabs)
			{
				zdos.Clear();
				int index = 0;
				while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(prefab, zdos, ref index))
				{
				}
				foreach (ZDO zdo in zdos)
				{
					if (!zdo.GetBool(ZDOVars.s_dead))
					{
						places.Add(zdo.GetPosition());
					}
				}
			}
			return(places);
		}

		/// <summary>
		/// Takes the server's answer, on the player's game
		/// </summary>
		/// <param name="sender">The server's peer</param>
		/// <param name="package">The answer</param>
		private static void OnAnswer(long sender, ZPackage package)
		{
			int id = package.ReadInt();
			int count = package.ReadInt();
			Dictionary<string, List<Vector3>> places = new Dictionary<string, List<Vector3>>();
			for (int i = 0; i < count; i++)
			{
				string offer = package.ReadString();
				int found = package.ReadInt();
				List<Vector3> list = new List<Vector3>();
				for (int j = 0; j < found; j++)
				{
					Vector3 place = package.ReadVector3();
					string name = package.ReadString();
					string author = package.ReadString();
					if (name.Length > 0)
					{
						placeNames[place] = VikingNames.Filter(name, author).RemoveRichTextTags().Trim();
					}
					list.Add(place);
				}
				places[offer] = list;
			}
			if (waiting.TryGetValue(id, out System.Action<Dictionary<string, List<Vector3>>> answered))
			{
				waiting.Remove(id);
				answered(places);
			}
		}

		/// <summary>
		/// Checks whether a place is still to be found by the local player - under their fog, with no pin of theirs near
		/// </summary>
		/// <param name="place">The place</param>
		/// <returns>True when it is</returns>
		public static bool Hidden(Vector3 place)
		{
			Minimap map = Minimap.instance;
			return(map != null && !map.IsExplored(place) && !map.HavePinInRange(place, PinnedReach));
		}

		/// <summary>
		/// Checks whether a place is still unmarked on the local player's map - with no pin near it that has the icon of
		/// the map's own pins, whether the player has been there or not. A trader's camp counts as marked once the game
		/// shows its icon there
		/// </summary>
		/// <param name="offer">The map</param>
		/// <param name="place">The place</param>
		/// <returns>True when it is</returns>
		public static bool Unmarked(TraderMaps.Offer offer, Vector3 place)
		{
			Minimap map = Minimap.instance;
			if (map == null)
			{
				return(false);
			}
			Sprite icon = Marker(offer);
			foreach (Minimap.PinData pin in map.m_pins)
			{
				if (!pin.m_shouldDelete && pin.m_icon == icon && Utils.DistanceXZ(pin.m_pos, place) < PinnedReach)
				{
					return(false);
				}
			}
			return(!(offer.Pin == TraderMaps.Pin.Trader && GameShowsCamp(place)));
		}

		/// <summary>
		/// Checks whether the game shows a location's own icon at a place - as it does a trader's camp once it's placed
		/// </summary>
		/// <param name="place">The place</param>
		/// <returns>True when it does</returns>
		private static bool GameShowsCamp(Vector3 place)
		{
			foreach (Vector3 shown in Minimap.instance.m_locationPins.Keys)
			{
				if (Utils.DistanceXZ(shown, place) < PinnedReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets the icon a map's pins have - the game's boss pin, the game's icon of the trader's camp, the city's icon
		/// (see CityMapIcon), or the small dot
		/// </summary>
		/// <param name="offer">The map</param>
		/// <returns>The icon, or null without a map</returns>
		public static Sprite Marker(TraderMaps.Offer offer)
		{
			Minimap map = Minimap.instance;
			if (map == null)
			{
				return(null);
			}
			if (offer.Pin == TraderMaps.Pin.City && CityMapIcon.Sprite != null)
			{
				return(CityMapIcon.Sprite);
			}
			if (offer.Pin == TraderMaps.Pin.Trader && offer.Locations.Length > 0)
			{
				Sprite icon = map.GetLocationIcon(offer.Locations[0]);
				if (icon != null)
				{
					return(icon);
				}
			}
			return(map.GetSprite(PinType(offer)));
		}

		/// <summary>
		/// Gets the game's pin type a map's places are pinned with - the boss pin, the house the mod pins villages' and
		/// cities' names with (see VillageMapPins), or the small dot
		/// </summary>
		/// <param name="offer">The map</param>
		/// <returns>The pin type</returns>
		private static Minimap.PinType PinType(TraderMaps.Offer offer)
		{
			if (offer.Pin == TraderMaps.Pin.Boss)
			{
				return(Minimap.PinType.Boss);
			}
			return((offer.Pin == TraderMaps.Pin.City || offer.Pin == TraderMaps.Pin.Village) ? Minimap.PinType.Icon1 : Minimap.PinType.Icon3);
		}

		/// <summary>
		/// Shows a trader's camp on the local player's map until the game shows its own icon there, which it does for
		/// every player once the server says the camp is found, as buying its map does (see CampIcons) - the camp's icon
		/// at double size, with no name, and not saved with their map, like the game's own
		/// </summary>
		/// <param name="location">The game's name of the camp's location</param>
		/// <param name="place">Where it is</param>
		private static void AddTraderPin(string location, Vector3 place)
		{
			Sprite icon = Minimap.instance.GetLocationIcon(location);
			Minimap.PinData pin = Minimap.instance.AddPin(place, Minimap.PinType.None, "", false, false, 0L);
			if (icon != null)
			{
				pin.m_icon = icon;
			}
			pin.m_doubleSize = true;
			shownCamps.Add(pin);
		}

		/// <summary>
		/// Takes every camp shown by AddTraderPin off the local player's map, for when the mod is turned off - the game
		/// shows its own icon there once the camp is placed
		/// </summary>
		public static void RemoveShownCamps()
		{
			Minimap map = Minimap.instance;
			if (map != null)
			{
				foreach (Minimap.PinData pin in shownCamps)
				{
					map.RemovePin(pin);
				}
			}
			shownCamps.Clear();
		}

		/// <summary>
		/// Takes the camps shown by AddTraderPin off the local player's map once the game shows its own icon there, so
		/// the two don't sit on top of each other
		/// </summary>
		public static void UpdateShownCamps()
		{
			Minimap map = Minimap.instance;
			for (int i = shownCamps.Count - 1; i >= 0; i--)
			{
				Minimap.PinData pin = shownCamps[i];
				if (map == null || !map.m_pins.Contains(pin))
				{
					shownCamps.RemoveAt(i);
				}
				else if (GameShowsCamp(pin.m_pos))
				{
					map.RemovePin(pin);
					shownCamps.RemoveAt(i);
				}
			}
		}

		/// <summary>
		/// Picks the places a map marks for the local player from those the server sent (see TraderMaps.Pick) - for a
		/// trader or boss, the nearest while it's unmarked, and for anything else, those still hidden
		/// </summary>
		/// <param name="offer">The map</param>
		/// <param name="village">The village's middle</param>
		/// <param name="places">The places, nearest the village first</param>
		/// <returns>The places it marks - none when there's nothing left to find</returns>
		public static List<Vector3> Marks(TraderMaps.Offer offer, Vector3 village, List<Vector3> places)
		{
			List<float> distances = places.ConvertAll((Vector3 place) => Utils.DistanceXZ(place, village));
			bool nearestOnly = TraderMaps.NearestOnly(offer);
			List<bool> hidden = places.ConvertAll((Vector3 place) => (nearestOnly ? Unmarked(offer, place) : Hidden(place)));
			return(TraderMaps.Pick(distances, hidden, offer.Count, nearestOnly).ConvertAll((int index) => places[index]));
		}

		/// <summary>
		/// Puts a map's places on the local player's map, as pins of their own - a trader's camp, once the server has
		/// placed it (see PlaceCamp), until the game shows its own icon there (see AddTraderPin)
		/// </summary>
		/// <param name="offer">The map</param>
		/// <param name="places">The places</param>
		public static void Pin(TraderMaps.Offer offer, List<Vector3> places)
		{
			if (Minimap.instance == null)
			{
				return;
			}
			if (offer.Pin == TraderMaps.Pin.Trader)
			{
				foreach (Vector3 place in places)
				{
					AddTraderPin(offer.Locations[0], place);
				}
				return;
			}
			Minimap.PinType type = PinType(offer);
			foreach (Vector3 place in places)
			{
				string name = TraderMaps.PinNameFor(offer, PlaceName(place));
				Minimap.PinData pin = Minimap.instance.AddPin(place, type, name, true, false, 0L);
				if (offer.Kind == TraderMaps.Kind.City)
				{
					CityMapIcon.Apply(pin);
					VillageMapPins.Note(place, name, true);
				}
				else if (offer.Kind == TraderMaps.Kind.Village)
				{
					VillageMapPins.Note(place, name, false);
				}
			}
		}
	}
}
