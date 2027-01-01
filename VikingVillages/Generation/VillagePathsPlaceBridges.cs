using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The bridges a Swamp village's vikings build out to a place they'd have to swim to, like a hut standing in the water
	/// whose pieces they repair (see VillageLife.BridgeJob) - a walkway of floors on poles from the village's dry ground,
	/// with stairs down into the shallows at its far end
	/// </summary>
	internal static partial class VillagePaths
	{
		/// <summary>
		/// On a farm's generator, the bridges its vikings built out to places across the water (see WritePlaceBridges)
		/// </summary>
		private static readonly int PlaceBridgesKey = "kriona.VikingVillages.villagePlaceBridges".GetStableHashCode();

		/// <summary>
		/// The message a viking's client sends to whoever runs its village once it has built a bridge to a place
		/// </summary>
		private const string PlaceBridgedRpc = "kriona.VikingVillages.VillagePlaceBridged";

		/// <summary>
		/// How near where a swim ends another ends to be at the same place, and how near a bridge's piece a spot is to be
		/// on it, in meters
		/// </summary>
		internal const float PlaceReach = 10f;
		private const float PlacePieceReach = 3f;

		/// <summary>
		/// How long a village's vikings wait for a bridge to a place before they swim there, and how long they swim there
		/// once it's given up on, in seconds
		/// </summary>
		internal const float PlaceBridgeWait = 1200f;
		internal const float PlaceBridgeLeft = 1800f;

		/// <summary>
		/// Seconds before a bridge is planned again when the ground around it hadn't loaded
		/// </summary>
		private const float PlaceBridgeRetry = 30f;

		/// <summary>
		/// How many of a bridge's floors there are for each one on poles, as a floor holds up a few out from one on poles,
		/// and how high a viking steps up without a stair, in meters
		/// </summary>
		internal const int PlaceBridgePoles = 3;
		internal const float PlaceBridgeStep = 0.3f;

		/// <summary>
		/// How far past a bridge's reach the ground is read for it, in meters, and how many cells of it are read at a time
		/// </summary>
		private const float PlaceBridgeMargin = 3f;
		private const int PlaceBridgeCells = 500;

		/// <summary>
		/// How far from where a swim starts the shallows or ground it starts from is looked for, in meters
		/// </summary>
		private const float NearGroundReach = 3f;

		/// <summary>
		/// How near a noted piece has to stand to a bridge's piece to be it, in meters, as noted pieces stand on whole
		/// centimeters
		/// </summary>
		private const float SamePieceReach = 0.1f;

		/// <summary>
		/// A place a village's vikings would have to swim to - where the swim starts on the village's side and where it
		/// ends, how deep they can wade, when a bridge there was first wanted, and the bridge once it's planned, or why
		/// there can't be one. Times are in Time.time seconds
		/// </summary>
		internal class PlaceBridge
		{
			public Vector3 Near;
			public Vector3 Far;
			public float Wade;
			public float WantedAt;
			public float RetryAt;
			public float LeftUntil;
			public bool Built;
			public PlaceBridgePlan Plan;
			public string Why;

			/// <summary>
			/// Checks whether the vikings swim there for now, as a bridge there was given up on
			/// </summary>
			/// <param name="now">The time, in Time.time seconds</param>
			/// <returns>True while they do</returns>
			public bool Left(float now)
			{
				return(now < LeftUntil);
			}
		}

		/// <summary>
		/// A bridge to a place - where it meets the village's dry ground, its pieces and the wood they take
		/// </summary>
		internal class PlaceBridgePlan
		{
			public Vector3 Landing;
			public int Wood;
			public readonly List<KeyValuePair<string, KeyValuePair<Vector3, Quaternion>>> Pieces = new List<KeyValuePair<string, KeyValuePair<Vector3, Quaternion>>>();
		}

		/// <summary>
		/// A floor or stair of a bridge to a place - its middle, at the height of its top, the way it runs toward the
		/// village, flat, and whether it's a stair, and a floor on poles
		/// </summary>
		internal struct PlaceBridgePart
		{
			public Vector3 Spot;
			public Vector3 Along;
			public bool Stair;
			public bool OnPoles;
		}

		/// <summary>
		/// A bridge to a place as it's noted in a generator - where the swim it saves ends, and where its pieces stand
		/// </summary>
		internal class BuiltPlaceBridge
		{
			public Vector3 Far;
			public readonly List<Vector3> Pieces = new List<Vector3>();
		}

		/// <summary>
		/// The places each village's vikings want a bridge to, have just built one to or gave one up for, by its
		/// generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, List<PlaceBridge>> placeBridges = new Dictionary<ZDOID, List<PlaceBridge>>();

		/// <summary>
		/// Registers the message a viking's client sends once it has built a bridge to a place, forgetting the places of
		/// the world being left
		/// </summary>
		private static void RegisterPlaceBridges()
		{
			ZRoutedRpc.instance?.Register<ZPackage>(PlaceBridgedRpc, OnPlaceBridged);
			placeBridges.Clear();
		}

		/// <summary>
		/// Lists the places a village's vikings want a bridge to, have just built one to or gave one up for, dropping those
		/// given up on long enough ago to try again
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The places, a list kept between calls</returns>
		internal static List<PlaceBridge> PlacesOf(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			if (!placeBridges.TryGetValue(id, out List<PlaceBridge> places))
			{
				places = new List<PlaceBridge>();
				placeBridges[id] = places;
			}
			places.RemoveAll((PlaceBridge place) => !place.Built && place.LeftUntil > 0f && !place.Left(Time.time));
			return(places);
		}

		/// <summary>
		/// Checks whether a village's vikings have built a bridge to a place, or a spot is on one
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">The spot</param>
		/// <returns>True when they have</returns>
		internal static bool IsBridged(Village village, Vector3 spot)
		{
			return(ReadPlaceBridges(village.Zdo.GetByteArray(PlaceBridgesKey)).Exists((BuiltPlaceBridge bridge) => Utils.DistanceXZ(bridge.Far, spot) <= PlaceReach || bridge.Pieces.Exists((Vector3 piece) => Utils.DistanceXZ(piece, spot) <= PlacePieceReach)));
		}

		/// <summary>
		/// Gives up on a bridge to a place for PlaceBridgeLeft, so the village's vikings swim there
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="place">The place</param>
		/// <param name="why">Why, for the log</param>
		internal static void LeavePlaceBridge(Village village, PlaceBridge place, string why)
		{
			place.LeftUntil = Time.time + PlaceBridgeLeft;
			place.Plan = null;
			TestLog.Count("Bridges to places given up on, by why", why);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Bridge: the village at " + Coords.Of(village.Farm) + " gives up on a bridge to " + Coords.Of(place.Far) + " for " + (PlaceBridgeLeft / 60f).ToString("F0") + " minutes, so its vikings swim there - " + why);
			}
		}

		/// <summary>
		/// Finds the water to swim on a way - where the first swim starts and the last one ends
		/// </summary>
		/// <param name="way">The points the way goes through</param>
		/// <param name="step">How far apart the way is looked at, in meters</param>
		/// <param name="deep">Checks whether a spot on the way has to be swum</param>
		/// <param name="near">Set to the last spot before the first swim</param>
		/// <param name="far">Set to the first spot past the last swim</param>
		/// <returns>False when there's no swim on it, or it starts or ends in one</returns>
		internal static bool FindSwim(List<Vector3> way, float step, System.Func<Vector3, bool> deep, out Vector3 near, out Vector3 far)
		{
			near = Vector3.zero;
			far = Vector3.zero;
			if (way.Count < 2 || deep(way[0]))
			{
				return(false);
			}
			Vector3 last = way[0];
			bool swum = false;
			bool swimming = false;
			for (int i = 1; i < way.Count; i++)
			{
				int steps = Mathf.Max(1, Mathf.CeilToInt(Utils.DistanceXZ(way[i - 1], way[i]) / step));
				for (int s = 1; s <= steps; s++)
				{
					Vector3 spot = Vector3.Lerp(way[i - 1], way[i], (float)s / steps);
					bool swims = deep(spot);
					if (swims && !swum)
					{
						near = last;
						swum = true;
					}
					else if (!swims && swimming)
					{
						far = spot;
					}
					swimming = swims;
					last = spot;
				}
			}
			return(swum && !swimming);
		}

		/// <summary>
		/// Plans the bridge to a place a part at a time, so no frame does it all - the ground around the place is read,
		/// then what stands on it, then the shortest way from where the swim ends to dry ground the village's vikings can
		/// get to without swimming. It sets the place's plan, or why there can't be one, or when to try again once the
		/// ground has loaded
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="place">The place</param>
		/// <returns>The parts to step through</returns>
		internal static IEnumerator<bool> PlanPlaceBridge(Village village, PlaceBridge place)
		{
			float reach = BoardwalkReach + PlaceBridgeMargin;
			Vector3 min = new Vector3(Mathf.Floor(place.Far.x - reach), 0f, Mathf.Floor(place.Far.z - reach));
			int side = Mathf.CeilToInt(2f * reach / CellSize) + 1;
			Vector3 max = min + new Vector3((side - 1) * CellSize, 0f, (side - 1) * CellSize);
			if (!AreaLoaded(min, max))
			{
				place.RetryAt = Time.time + PlaceBridgeRetry;
				yield break;
			}
			float[] heights = new float[side * side];
			for (int i = 0; i < heights.Length; i++)
			{
				if (i > 0 && i % PlaceBridgeCells == 0)
				{
					yield return(true);
				}
				heights[i] = ZoneSystem.instance.GetGroundHeight(min + new Vector3((i % side) * CellSize, 0f, (i / side) * CellSize));
			}
			yield return(true);
			Grid grid = new Grid(min, max, ZoneSystem.instance.m_waterLevel, (Vector3 point) => heights[Mathf.RoundToInt((point.z - min.z) / CellSize) * side + Mathf.RoundToInt((point.x - min.x) / CellSize)]);
			yield return(true);
			grid.Mark(FindBlockers(min, max));
			yield return(true);
			Vector3 start = new Vector3(place.Far.x, ZoneSystem.instance.GetGroundHeight(place.Far), place.Far.z);
			if (!FindPlaceBridgeRoute(grid, start, place.Near, village.Houses, place.Wade, out List<Vector3> route, out place.Why))
			{
				yield break;
			}
			if (!VillageDocks.MaterialsOf(ResourceBook.Meadows, out VillageDocks.Materials materials) || !VillageFurnishing.Footprint(materials.Floor, out Bounds floor) || !VillageFurnishing.Footprint(materials.LongPole, out Bounds longPole) || !VillageFurnishing.Footprint(materials.ShortPole, out Bounds shortPole))
			{
				place.Why = "its pieces couldn't be found";
				yield break;
			}
			PlaceBridgePlan plan = new PlaceBridgePlan { Landing = route[route.Count - 1] };
			float deck = BoardwalkDeck(float.MinValue, ZoneSystem.instance.m_waterLevel);
			foreach (PlaceBridgePart part in PlaceBridgeParts(route, deck))
			{
				if (part.Stair)
				{
					// A stair stands at the height of its lower end, which it faces
					AddPiece(plan, materials.Stair, part.Spot + Vector3.down * (floor.max.y + VillageDocks.StairDrop), Quaternion.LookRotation(-part.Along));
					continue;
				}
				Quaternion rotation = Quaternion.LookRotation(part.Along);
				AddPiece(plan, materials.Floor, part.Spot + Vector3.down * floor.max.y, rotation);
				if (!part.OnPoles)
				{
					continue;
				}
				float top = deck - floor.size.y;
				foreach (bool isLong in VillageDocks.PoleStack(top - VillageShoreBoat.GroundHeight(part.Spot.x, part.Spot.z), longPole.size.y, shortPole.size.y))
				{
					Bounds size = (isLong ? longPole : shortPole);
					AddPiece(plan, (isLong ? materials.LongPole : materials.ShortPole), new Vector3(part.Spot.x, top - size.max.y, part.Spot.z), rotation);
					top -= size.size.y;
				}
			}
			place.Plan = plan;
		}

		/// <summary>
		/// Adds a piece to a bridge's plan, and its wood
		/// </summary>
		/// <param name="plan">The plan</param>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="position">Where it goes</param>
		/// <param name="rotation">Which way it's turned</param>
		private static void AddPiece(PlaceBridgePlan plan, string prefab, Vector3 position, Quaternion rotation)
		{
			plan.Pieces.Add(new KeyValuePair<string, KeyValuePair<Vector3, Quaternion>>(prefab, new KeyValuePair<Vector3, Quaternion>(position, rotation)));
			plan.Wood += Mathf.Max(0, VillageRecords.WoodCost(prefab.GetStableHashCode()));
		}

		/// <summary>
		/// Finds the way a bridge runs from where a swim ends to the nearest dry ground the village's vikings get to
		/// without swimming, across water they'd swim
		/// </summary>
		/// <param name="grid">The ground around it, marked</param>
		/// <param name="start">Where the swim ends, on the ground</param>
		/// <param name="near">Where the swim starts, on the village's side</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="wade">How deep a viking can wade, in meters</param>
		/// <param name="route">Set to the turns of its way, from start to the dry ground</param>
		/// <param name="why">Set to why there's none, for the log, or null</param>
		/// <returns>False when there's none</returns>
		internal static bool FindPlaceBridgeRoute(Grid grid, Vector3 start, Vector3 near, List<House> houses, float wade, out List<Vector3> route, out string why)
		{
			why = null;
			bool[] joined = grid.JoinedTo(near, wade);
			if (!grid.FindBoardwalkRoute(start, houses, BoardwalkReach, out route, joined))
			{
				why = "no dry ground of the village's within reach";
				return(false);
			}
			if (!grid.CrossesDeep(route, wade))
			{
				why = "the nearest dry ground isn't across the water";
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Lays out a bridge along its way - stairs from the ground where it starts up to its deck, then floors out to its
		/// landing, the first, every PlaceBridgePoles-th and the last on poles. The stairs take up the start of its way, or
		/// reach back past it where its first stretch is too short for them
		/// </summary>
		/// <param name="route">The turns of its way, the first on the ground where it starts</param>
		/// <param name="deck">The deck's height</param>
		/// <returns>Its stairs, top first, then its floors in order</returns>
		internal static List<PlaceBridgePart> PlaceBridgeParts(List<Vector3> route, float deck)
		{
			List<PlaceBridgePart> parts = new List<PlaceBridgePart>();
			List<Vector3> turns = route.ConvertAll((Vector3 turn) => new Vector3(turn.x, deck, turn.z));
			Vector3 first = (turns[1] - turns[0]).normalized;
			int stairs = Mathf.Max(0, Mathf.CeilToInt((deck - route[0].y - PlaceBridgeStep) / VillageDocks.StairDrop - 0.01f));
			turns[0] += first * Mathf.Min(stairs * VillageDocks.StairRun, Vector3.Distance(turns[0], turns[1]));
			for (int step = 0; step < stairs; step++)
			{
				Vector3 spot = turns[0] - first * ((step + 0.5f) * VillageDocks.StairRun) + Vector3.down * (step * VillageDocks.StairDrop);
				parts.Add(new PlaceBridgePart { Spot = spot, Along = first, Stair = true });
			}
			int floors = 0;
			for (int i = 1; i < turns.Count; i++)
			{
				foreach (Vector3 spot in StretchFloors(turns[i - 1], turns[i]))
				{
					parts.Add(new PlaceBridgePart { Spot = spot, Along = (turns[i] - turns[i - 1]).normalized, OnPoles = (floors % PlaceBridgePoles == 0) });
					floors++;
				}
			}
			if (floors > 0)
			{
				PlaceBridgePart last = parts[parts.Count - 1];
				last.OnPoles = true;
				parts[parts.Count - 1] = last;
			}
			return(parts);
		}

		/// <summary>
		/// Builds the bridge to a place a viking has got the wood for, and has whoever runs the village note it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="place">The place, with its bridge planned</param>
		internal static void BuildPlaceBridge(Village village, PlaceBridge place)
		{
			List<PieceRecord> placed = new List<PieceRecord>();
			foreach (KeyValuePair<string, KeyValuePair<Vector3, Quaternion>> piece in place.Plan.Pieces)
			{
				VillageDocks.Place(piece.Key, piece.Value.Key, piece.Value.Value, placed);
				Piece prefab = ZNetScene.instance.GetPrefab(piece.Key)?.GetComponent<Piece>();
				if (prefab != null)
				{
					prefab.m_placeEffect.Create(piece.Value.Key, piece.Value.Value);
				}
			}
			place.Built = true;
			List<PieceRecord> noted = placed.FindAll((PieceRecord piece) => village.OwnsPiece(piece.Position));
			if (village.Zdo.IsOwner())
			{
				NotePlaceBridge(village, place.Far, noted);
			}
			else
			{
				ZPackage pkg = new ZPackage();
				pkg.Write(village.Farm);
				pkg.Write(place.Far);
				pkg.Write(noted.Count);
				foreach (PieceRecord piece in noted)
				{
					pkg.Write(piece.Prefab);
					pkg.Write(piece.Position);
					pkg.Write(piece.Rotation);
				}
				ZRoutedRpc.instance?.InvokeRoutedRPC(ZRoutedRpc.Everybody, PlaceBridgedRpc, pkg);
			}
			TestLog.Count("Work done", "bridges built to places across water");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Bridge: a viking built a bridge of " + placed.Count + " pieces and " + place.Plan.Wood + " wood from " + Coords.Of(place.Plan.Landing) + " to " + Coords.Of(place.Far) + " in the village at " + Coords.Of(village.Farm) + ", " + noted.Count + " of them near enough for its vikings to keep up");
			}
		}

		/// <summary>
		/// Notes a bridge a viking on another client built to a place, on the client that runs its village
		/// </summary>
		/// <param name="sender">The viking's client</param>
		/// <param name="pkg">Where the village's farm stands, where the swim the bridge saves ends, and its pieces</param>
		private static void OnPlaceBridged(long sender, ZPackage pkg)
		{
			Village village = Village.ForFarm(pkg.ReadVector3());
			if (village == null || !village.Zdo.IsOwner())
			{
				return;
			}
			Vector3 far = pkg.ReadVector3();
			List<PieceRecord> pieces = new List<PieceRecord>();
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				PieceRecord piece = new PieceRecord { Prefab = pkg.ReadInt(), Position = pkg.ReadVector3(), Rotation = pkg.ReadQuaternion() };
				piece.Wood = VillageRecords.WoodCost(piece.Prefab);
				pieces.Add(piece);
			}
			NotePlaceBridge(village, far, pieces);
		}

		/// <summary>
		/// Notes a bridge to a place in a village's generator and its pieces among the village's, so its vikings repair
		/// and rebuild them - the bridge first, so the pieces are known as a bridge's when the village's zones are worked
		/// out with them
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="far">Where the swim the bridge saves ends</param>
		/// <param name="pieces">The bridge's pieces</param>
		private static void NotePlaceBridge(Village village, Vector3 far, List<PieceRecord> pieces)
		{
			List<BuiltPlaceBridge> bridges = ReadPlaceBridges(village.Zdo.GetByteArray(PlaceBridgesKey));
			BuiltPlaceBridge bridge = new BuiltPlaceBridge { Far = far };
			bridge.Pieces.AddRange(pieces.ConvertAll((PieceRecord piece) => piece.Position));
			bridges.Add(bridge);
			village.Zdo.Set(PlaceBridgesKey, WritePlaceBridges(bridges));
			VillageRecords.Add(village, pieces);
		}

		/// <summary>
		/// Writes a village's bridges to places the way its generator notes them - how many there are, then each one's far
		/// end and where its pieces stand
		/// </summary>
		/// <param name="bridges">The bridges</param>
		/// <returns>The bridges, written</returns>
		internal static byte[] WritePlaceBridges(List<BuiltPlaceBridge> bridges)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(bridges.Count);
			foreach (BuiltPlaceBridge bridge in bridges)
			{
				pkg.Write(bridge.Far);
				pkg.Write(bridge.Pieces.Count);
				foreach (Vector3 piece in bridge.Pieces)
				{
					pkg.Write(piece);
				}
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads a village's bridges to places, as WritePlaceBridges writes them
		/// </summary>
		/// <param name="bytes">The bridges, written, or null for none</param>
		/// <returns>The bridges</returns>
		internal static List<BuiltPlaceBridge> ReadPlaceBridges(byte[] bytes)
		{
			List<BuiltPlaceBridge> bridges = new List<BuiltPlaceBridge>();
			if (bytes == null || bytes.Length == 0)
			{
				return(bridges);
			}
			ZPackage pkg = new ZPackage(bytes);
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				BuiltPlaceBridge bridge = new BuiltPlaceBridge { Far = pkg.ReadVector3() };
				int pieces = pkg.ReadInt();
				for (int p = 0; p < pieces; p++)
				{
					bridge.Pieces.Add(pkg.ReadVector3());
				}
				bridges.Add(bridge);
			}
			return(bridges);
		}

		/// <summary>
		/// Leaves the pieces of a village's bridges to places out of its noted pieces, so its zones don't reach out along
		/// them and take in more of the swamp to look after
		/// </summary>
		/// <param name="zdo">The village's generator</param>
		/// <param name="pieces">Its noted pieces</param>
		/// <returns>The rest of them, or the same list with no bridges</returns>
		internal static List<PieceRecord> WithoutPlaceBridges(ZDO zdo, List<PieceRecord> pieces)
		{
			return(WithoutPlaceBridges(ReadPlaceBridges(zdo.GetByteArray(PlaceBridgesKey)), pieces));
		}

		/// <summary>
		/// Leaves the pieces of bridges to places out of a village's noted pieces
		/// </summary>
		/// <param name="bridges">The bridges</param>
		/// <param name="pieces">The noted pieces</param>
		/// <returns>The rest of them, or the same list with no bridges</returns>
		internal static List<PieceRecord> WithoutPlaceBridges(List<BuiltPlaceBridge> bridges, List<PieceRecord> pieces)
		{
			if (bridges.Count == 0)
			{
				return(pieces);
			}
			return(pieces.FindAll((PieceRecord piece) => !bridges.Exists((BuiltPlaceBridge bridge) => bridge.Pieces.Exists((Vector3 spot) => (spot - piece.Position).sqrMagnitude <= SamePieceReach * SamePieceReach))));
		}

		internal partial class Grid
		{
			/// <summary>
			/// Finds the cells a viking gets to from a spot without swimming - over dry ground and water shallow enough to
			/// wade, around what paths steer around
			/// </summary>
			/// <param name="from">The spot, or within NearGroundReach of ground to start from</param>
			/// <param name="wade">How deep a viking can wade, in meters</param>
			/// <returns>Whether it gets to each cell</returns>
			public bool[] JoinedTo(Vector3 from, float wade)
			{
				bool[] joined = new bool[heights.Length];
				int start = -1;
				float nearest = NearGroundReach;
				for (int i = 0; i < heights.Length; i++)
				{
					float away = Utils.DistanceXZ(CellPoint(i), from);
					if (away <= nearest && !solid[i] && heights[i] >= waterLevel - wade)
					{
						nearest = away;
						start = i;
					}
				}
				if (start < 0)
				{
					return(joined);
				}
				Queue<int> next = new Queue<int>();
				next.Enqueue(start);
				joined[start] = true;
				while (next.Count > 0)
				{
					int cell = next.Dequeue();
					int x = cell % width;
					int z = cell / width;
					foreach (int neighbor in new[] { (x > 0) ? cell - 1 : -1, (x < width - 1) ? cell + 1 : -1, (z > 0) ? cell - width : -1, (z < depth - 1) ? cell + width : -1 })
					{
						if (neighbor >= 0 && !joined[neighbor] && !solid[neighbor] && heights[neighbor] >= waterLevel - wade)
						{
							joined[neighbor] = true;
							next.Enqueue(neighbor);
						}
					}
				}
				return(joined);
			}

			/// <summary>
			/// Checks whether a bridge's way crosses water too deep to wade
			/// </summary>
			/// <param name="route">The turns of its way</param>
			/// <param name="wade">How deep a viking can wade, in meters</param>
			/// <returns>True when it does</returns>
			public bool CrossesDeep(List<Vector3> route, float wade)
			{
				bool[] deep = new bool[heights.Length];
				for (int i = 0; i < deep.Length; i++)
				{
					deep[i] = (heights[i] < waterLevel - wade);
				}
				for (int i = 1; i < route.Count; i++)
				{
					if (Crosses(route[i - 1], route[i], deep))
					{
						return(true);
					}
				}
				return(false);
			}
		}
	}
}
