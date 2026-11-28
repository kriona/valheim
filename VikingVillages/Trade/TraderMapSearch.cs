using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds the places a wandering merchant's maps mark for a player - the server lists the nearest of each map's
	/// locations to the village, or the leviathans that haven't sunk, since only it knows them all, and the player's own
	/// game keeps those still under their fog with no pin of theirs (see TraderMaps.Pick). The next biome's nearest spot
	/// is found on the player's own game, from the world's shape
	/// </summary>
	internal static class TraderMapSearch
	{
		/// <summary>
		/// The routed RPCs a player asks the server by, and it answers by
		/// </summary>
		private const string AskRpc = "kri_vv_TraderMapAsk";
		private const string AnswerRpc = "kri_vv_TraderMapAnswer";

		/// <summary>
		/// How many of the nearest places of each map the server sends, so there are enough left once those found are
		/// left out
		/// </summary>
		private const int PlacesSent = 30;

		/// <summary>
		/// How near a pin of the player's has to be to a place for it to count as found, in meters
		/// </summary>
		internal const float PinnedReach = 30f;

		/// <summary>
		/// How far apart the spots looked at for the next biome are, and how far from the village it's looked for, in
		/// meters
		/// </summary>
		private const float BiomeStep = 64f;
		private const float BiomeReach = 8000f;

		/// <summary>
		/// What's done with each answer, by the number it was asked with
		/// </summary>
		private static readonly Dictionary<int, System.Action<Dictionary<string, List<Vector3>>>> waiting = new Dictionary<int, System.Action<Dictionary<string, List<Vector3>>>>();
		private static int nextAsk = 1;

		/// <summary>
		/// Registers the RPCs with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<ZPackage>(AskRpc, OnAsk);
			ZRoutedRpc.instance.Register<ZPackage>(AnswerRpc, OnAnswer);
			waiting.Clear();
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
				package.Write((offer.Kind == TraderMaps.Kind.Leviathan) ? 1 : 0);
				package.Write(string.Join(",", offer.Locations));
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.instance.GetServerPeerID(), AskRpc, package);
		}

		/// <summary>
		/// Answers a player asking for the places of some maps, on the server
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
			ZPackage answer = new ZPackage();
			answer.Write(id);
			answer.Write(count);
			for (int i = 0; i < count; i++)
			{
				string offer = package.ReadString();
				bool leviathan = (package.ReadInt() == 1);
				HashSet<string> names = new HashSet<string>(package.ReadString().Split(','));
				List<Vector3> places = (leviathan ? Leviathans(names) : Locations(names));
				places.Sort((Vector3 a, Vector3 b) => Utils.DistanceXZ(a, village).CompareTo(Utils.DistanceXZ(b, village)));
				if (places.Count > PlacesSent)
				{
					places.RemoveRange(PlacesSent, places.Count - PlacesSent);
				}
				answer.Write(offer);
				answer.Write(places.Count);
				foreach (Vector3 place in places)
				{
					answer.Write(place);
				}
			}
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, AnswerRpc, answer);
		}

		/// <summary>
		/// Lists the world's locations by their names - the name the location list gives them, or the name of the prefab
		/// it notes for them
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
				if (names.Contains(location.m_location.m_name) || names.Contains(location.m_location.m_prefabName))
				{
					places.Add(location.m_position);
				}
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
					list.Add(package.ReadVector3());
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
		/// Picks the places a map marks for the local player from those the server sent (see TraderMaps.Pick)
		/// </summary>
		/// <param name="offer">The map</param>
		/// <param name="village">The village's middle</param>
		/// <param name="places">The places, nearest the village first</param>
		/// <returns>The places it marks - none when there's nothing left to find</returns>
		public static List<Vector3> Marks(TraderMaps.Offer offer, Vector3 village, List<Vector3> places)
		{
			List<float> distances = places.ConvertAll((Vector3 place) => Utils.DistanceXZ(place, village));
			List<bool> hidden = places.ConvertAll((Vector3 place) => Hidden(place));
			return(TraderMaps.Pick(distances, hidden, offer.Count, TraderMaps.NearestOnly(offer)).ConvertAll((int index) => places[index]));
		}

		/// <summary>
		/// Finds the nearest spot of the biome after a village's, rings of spots BiomeStep apart around it at a time
		/// </summary>
		/// <param name="village">The village's middle</param>
		/// <param name="biome">The village's biome, by its index in VikingGear's tables</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when there's none within BiomeReach</returns>
		public static bool NextBiomeSpot(Vector3 village, int biome, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (WorldGenerator.instance == null || biome + 1 >= VikingGear.Biomes.Length)
			{
				return(false);
			}
			Heightmap.Biome wanted = VikingGear.Biomes[biome + 1].Biome;
			for (float radius = BiomeStep; radius <= BiomeReach; radius += BiomeStep)
			{
				int steps = Mathf.Max(8, Mathf.CeilToInt(2f * Mathf.PI * radius / BiomeStep));
				for (int i = 0; i < steps; i++)
				{
					float angle = 2f * Mathf.PI * i / steps;
					float x = village.x + Mathf.Cos(angle) * radius;
					float z = village.z + Mathf.Sin(angle) * radius;
					if (WorldGenerator.instance.GetBiome(x, z) == wanted)
					{
						spot = new Vector3(x, WorldGenerator.instance.GetHeight(x, z), z);
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Puts a map's places on the local player's map, as pins of their own
		/// </summary>
		/// <param name="offer">The map</param>
		/// <param name="places">The places</param>
		public static void Pin(TraderMaps.Offer offer, List<Vector3> places)
		{
			if (Minimap.instance == null)
			{
				return;
			}
			Minimap.PinType type = ((offer.Pin == TraderMaps.Pin.Boss) ? Minimap.PinType.Boss : Minimap.PinType.Icon3);
			foreach (Vector3 place in places)
			{
				Minimap.instance.AddPin(place, type, offer.PinName, true, false, 0L);
			}
		}
	}
}
