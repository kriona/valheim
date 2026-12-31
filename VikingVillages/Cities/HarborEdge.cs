using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// The invisible barrier at the edges of a harbor's decks and bridges - the Vikings, the Dvergr and the traveler's
	/// animals can't walk or fall off into the water, while players and monsters pass (see HarborEdgePatches). A hit can
	/// knock a PC or NPC Viking off, who then gets out of the water by themselves or is fetched by boat (see
	/// VillageLife.UpdateHarbor), and anyone else in the water is lifted onto the nearest deck
	/// </summary>
	/// <remarks>
	/// A harbor is where the water is kept calm (see CalmWater). The barrier follows whatever stands there: each creature
	/// is put back by the last spot it had a deck under it, a little in from the edge, so a hole in a broken deck has no
	/// barrier under it, and the shore, which counts as a deck out to where it's WadeDepth deep, has none either. It lets
	/// a creature through onto a boat, and off one until it next stands on a deck. A PC or NPC Viking's paths leave the
	/// harbor's deep water out (see Mark), and they stop short of a deck's edge (see Ledges) - but one with no bridge left
	/// to where it's going is let through to swim there (see HarborCrossing)
	/// </remarks>
	internal static class HarborEdge
	{
		/// <summary>
		/// The navmesh area a harbor's deep water is built into, after JumpLinks' area - costing what water costs, so the
		/// paths of the creatures that swim there are the game's
		/// </summary>
		public const int WaterArea = 12;

		/// <summary>
		/// Whether the area's cost has been set
		/// </summary>
		private static bool costSet;

		/// <summary>
		/// How deep the shore can be for a creature to wade there, in meters
		/// </summary>
		internal const float WadeDepth = 1.2f;

		/// <summary>
		/// How wide around its middle a creature is held up by a deck, in meters - wide enough to cross the gaps between a
		/// bridge's planks - and how much nearer the deck its middle has to be for the spot to be one it's put back on
		/// </summary>
		private const float HeldRadius = 0.3f;
		private const float SpotRadius = 0.2f;

		/// <summary>
		/// How far over a creature's feet the deck under them is looked for from, in meters - enough that the stairs it's
		/// climbing don't reach up to there beside it
		/// </summary>
		private const float LookAbove = 0.5f;

		/// <summary>
		/// The farthest from a creature its last spot on a deck can be for it to be put back there, in meters - farther,
		/// it got where it is some other way, like through a portal
		/// </summary>
		private const float SlipMost = 8f;

		/// <summary>
		/// How far a deck is looked for from a creature in the water, in meters, how far over the water decks are looked
		/// for from and stand at least, and how long until another look when there's none, in seconds
		/// </summary>
		private const float DeckFarthest = 40f;
		private const float DeckHighest = HarborDeck.DeckAbove + 1.5f;
		private const float DeckLowest = 0.3f;
		private const float LookInterval = 2f;

		/// <summary>
		/// How flat a deck has to be to put a creature on, as its normal's height, and the size of the room it needs over
		/// it, in meters
		/// </summary>
		private const float FlatEnough = 0.7f;
		private const float BodyRadius = 0.4f;
		private const float BodyHeight = 1.9f;

		/// <summary>
		/// How far in from a deck's edges a creature is put back or lifted to, and a dying viking's things are dropped, in
		/// meters
		/// </summary>
		private const float LiftClear = 0.5f;
		private const float DropClear = 1f;

		/// <summary>
		/// How far a creature's feet can sink below its last spot as it slips over an edge before it's put back, in meters
		/// </summary>
		private const float SinkMost = 0.1f;

		/// <summary>
		/// How far below a deck's highest point under it the middle of a corpse lying on the deck can be, in meters, as on
		/// a slope
		/// </summary>
		internal const float CorpseBelow = 0.2f;

		/// <summary>
		/// How far in from its last spot a creature is put back at most, how far apart the rings of spots tried are, how
		/// many spots a ring has, and how much higher or lower than its last spot they can be, in meters
		/// </summary>
		private const float InwardMost = 1.5f;
		private const float InwardStep = 0.25f;
		private const int InwardWays = 12;
		private const float InwardRise = 0.3f;

		/// <summary>
		/// The side of the squares the harbor's water is marked in on the navmesh, how far under the water it's marked
		/// and how far over it, in meters
		/// </summary>
		private const float CellSize = 1f;
		private const float MarkBelow = 60f;
		private const float MarkAbove = 0.3f;

		/// <summary>
		/// What's under a creature
		/// </summary>
		internal enum Footing
		{
			None,
			Deck,
			Ship
		}

		/// <summary>
		/// What the barrier does with a creature - nothing, only lifts it out of the water, or keeps it on the decks too
		/// </summary>
		internal enum Keeping
		{
			Free,
			Lifted,
			Held
		}

		/// <summary>
		/// A spot a Viking can jump into the water from, and where it lands, on the water
		/// </summary>
		internal struct JumpSpot
		{
			public Vector3 Stand;
			public Vector3 Landing;
		}

		/// <summary>
		/// How far out a Viking jumps, how deep the water under a deck has to be for that, in meters, and how many ways
		/// around a landing the deck is looked for
		/// </summary>
		private const float JumpOut = 1.5f;
		private const float JumpDepth = 3f;
		private const int JumpWays = 8;

		/// <summary>
		/// How long after a hit a Viking it pushes over an edge isn't put back, in seconds
		/// </summary>
		private const float KnockTime = 1f;

		/// <summary>
		/// The last spot a creature had something under it, whether that was a deck, whether it has had a deck under it
		/// since it was last on a boat or in the water, when a deck is next looked for to lift it onto, and until when a hit
		/// can knock it off, in Time.time seconds
		/// </summary>
		private class Stand
		{
			public Vector3 Spot;
			public bool OnDeck;
			public bool Known;
			public float NextLook;
			public float KnockedUntil;
		}

		/// <summary>
		/// Each creature's last spot, forgotten with its body
		/// </summary>
		private static readonly ConditionalWeakTable<Character, Stand> stands = new ConditionalWeakTable<Character, Stand>();

		/// <summary>
		/// The layers of what can be stood on, looked up on first use
		/// </summary>
		private static int solidMask;

		/// <summary>
		/// Works out what the barrier does with one of the vikings crossing the sea - one boarding or on a boat is let
		/// through, or swims back to its boat, and one jumping off onto the dock is only lifted out of the water
		/// </summary>
		/// <param name="crossing">How far along crossing the sea it is</param>
		/// <returns>What the barrier does with it</returns>
		internal static Keeping KeepingOf(Crossing crossing)
		{
			switch (crossing)
			{
				case Crossing.Boarding:
				case Crossing.Aboard:
				case Crossing.Overboard:
				case Crossing.Passenger:
					return(Keeping.Free);
				case Crossing.Landing:
					return(Keeping.Lifted);
				default:
					return(Keeping.Held);
			}
		}

		/// <summary>
		/// Works out what the barrier does with a creature
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>What it does with it</returns>
		internal static Keeping KeepingOf(Character character)
		{
			if (!CityMoat.KeepsOut(character) || character.IsDead() || character.IsAttached() || VillageLife.OffDecks(character))
			{
				return(Keeping.Free);
			}
			return(KeepingOf(VikingBoat.BoardOf(character.m_nview.GetZDO())));
		}

		/// <summary>
		/// Notes that a hit pushes a creature, so it can knock it off a deck (see KnockTime)
		/// </summary>
		/// <param name="character">The creature</param>
		internal static void NoteHit(Character character)
		{
			if (stands.TryGetValue(character, out Stand stand))
			{
				stand.KnockedUntil = Time.time + KnockTime;
			}
		}

		/// <summary>
		/// Finds the last spot on a deck a creature stood at
		/// </summary>
		/// <param name="character">The creature</param>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when it hasn't stood on one, or it stood on something else since</returns>
		internal static bool LastDeck(Character character, out Vector3 spot)
		{
			bool found = (stands.TryGetValue(character, out Stand stand) && stand.OnDeck);
			spot = (found ? stand.Spot : Vector3.zero);
			return(found);
		}

		/// <summary>
		/// Finds the spot on a deck or the shore nearest a point that a Viking can stand on
		/// </summary>
		/// <param name="from">The point</param>
		/// <param name="farthest">How far off it can be, in meters</param>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when there's none</returns>
		internal static bool DeckBy(Vector3 from, float farthest, out Vector3 spot)
		{
			return(NearestDeck(from, LiftClear, out spot, farthest));
		}

		/// <summary>
		/// Finds the spots at the edges of the decks around a point where a Viking can jump into deep water, at the height
		/// of the point or lower, with nothing in the way
		/// </summary>
		/// <param name="from">The point</param>
		/// <param name="farthest">How far off they can be, in meters</param>
		/// <returns>The spots, nearest first</returns>
		internal static List<JumpSpot> JumpSpots(Vector3 from, float farthest)
		{
			List<JumpSpot> spots = new List<JumpSpot>();
			float water = ZoneSystem.instance.m_waterLevel;
			foreach (Vector2 offset in Around(farthest))
			{
				Vector3 landing = new Vector3(from.x + offset.x, from.y, from.z + offset.y);
				if (!OverWater(landing) || !Heightmap.GetHeight(landing, out float ground))
				{
					continue;
				}
				for (int i = 0; i < JumpWays; i++)
				{
					float turn = 2f * Mathf.PI * i / JumpWays;
					Vector3 way = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));
					Vector3 stand = landing - way * JumpOut;
					if (Under(stand, SpotRadius, out float height) != Footing.Deck || water - ground < DepthToJump(height - water))
					{
						continue;
					}
					stand.y = height;
					Vector3 low = stand + Vector3.up * (BodyRadius + LookAbove);
					Vector3 high = stand + Vector3.up * (BodyHeight - BodyRadius);
					if (!HasRoom(stand) || Physics.CapsuleCast(low, high, BodyRadius, way, JumpOut, solidMask, QueryTriggerInteraction.Ignore))
					{
						continue;
					}
					spots.Add(new JumpSpot { Stand = stand, Landing = new Vector3(landing.x, water, landing.z) });
					break;
				}
			}
			return(spots);
		}

		/// <summary>
		/// Works out how deep the water has to be for a Viking to jump in without hitting the bottom
		/// </summary>
		/// <param name="over">How far over the water it jumps from, in meters</param>
		/// <returns>The depth, in meters</returns>
		internal static float DepthToJump(float over)
		{
			return((over > WadeDepth) ? JumpDepth : WadeDepth);
		}

		/// <summary>
		/// Finds where a creature in a harbor that has left its decks is put, noting where it stands while it hasn't
		/// </summary>
		/// <param name="character">The creature</param>
		/// <param name="position">Where its feet are</param>
		/// <param name="spot">Where it's put</param>
		/// <param name="lifted">Set to whether it's lifted out of the water, rather than put back by the edge</param>
		/// <returns>False when it stays where it is</returns>
		internal static bool OffDeck(Character character, Vector3 position, out Vector3 spot, out bool lifted)
		{
			spot = position;
			lifted = false;
			if (!CalmWater.Near(position, 0f))
			{
				return(false);
			}
			Keeping keeping = KeepingOf(character);
			if (keeping == Keeping.Free)
			{
				if (stands.TryGetValue(character, out Stand left))
				{
					left.Known = false;
				}
				return(false);
			}
			Stand stand = stands.GetOrCreateValue(character);
			Footing footing = Under(position, SpotRadius, out float height);
			if (footing != Footing.None)
			{
				stand.OnDeck = (footing == Footing.Deck);
				stand.Known = stand.OnDeck;
				stand.Spot = new Vector3(position.x, height, position.z);
				return(false);
			}
			float water = ZoneSystem.instance.m_waterLevel;
			bool above = (Under(position, HeldRadius, out height) != Footing.None);
			if (!above && stand.Known && Time.time < stand.KnockedUntil && VillageLife.GetsOutOfWater(character))
			{
				// Knocked over the edge, it falls rather than being put back
				stand.Known = false;
			}
			if (keeping == Keeping.Held && stand.Known && Utils.DistanceXZ(stand.Spot, position) <= SlipMost && Under(stand.Spot, SpotRadius, out height) == Footing.Deck)
			{
				if (above && position.y >= stand.Spot.y - SinkMost)
				{
					return(false);
				}
				spot = Inward(stand.Spot);
				spot.y = Mathf.Max(spot.y, position.y);
				return(true);
			}
			bool dry = (position.y > water - WadeDepth);
			if (above || (dry && character.IsOnGround()))
			{
				return(false);
			}
			if (position.y >= water || Time.time < stand.NextLook)
			{
				return(false);
			}
			if (keeping == Keeping.Held && VillageLife.GetsOutOfWater(character))
			{
				return(false);
			}
			stand.NextLook = Time.time + LookInterval;
			lifted = NearestDeck(position, LiftClear, out spot);
			return(lifted);
		}

		/// <summary>
		/// Finds the spot on a deck nearest one at its edge that's LiftClear in from the edges, level with it, with room for
		/// a body and no wall between them
		/// </summary>
		/// <param name="edge">The spot at the edge</param>
		/// <returns>The spot farther in, or the one at the edge when there's none within InwardMost</returns>
		private static Vector3 Inward(Vector3 edge)
		{
			for (float ring = 0f; ring <= InwardMost; ring += InwardStep)
			{
				for (int i = 0; i < ((ring > 0f) ? InwardWays : 1); i++)
				{
					float turn = 2f * Mathf.PI * i / InwardWays;
					Vector3 spot = edge + new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)) * ring;
					if (Under(spot, SpotRadius, out float height) != Footing.Deck || Mathf.Abs(height - edge.y) > InwardRise)
					{
						continue;
					}
					spot.y = height;
					if (HasRoom(spot) && ClearAround(spot, LiftClear) && !Physics.Linecast(edge + Vector3.up, spot + Vector3.up, solidMask, QueryTriggerInteraction.Ignore))
					{
						return(spot);
					}
				}
			}
			return(edge);
		}

		/// <summary>
		/// Checks whether a creature's body fits standing on a spot
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when it does</returns>
		private static bool HasRoom(Vector3 spot)
		{
			Vector3 low = spot + Vector3.up * (BodyRadius + 0.1f);
			Vector3 high = spot + Vector3.up * (BodyHeight - BodyRadius);
			return(!Physics.CheckCapsule(low, high, BodyRadius, solidMask, QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Checks whether a step takes a creature off a harbor's decks into the water, for one the barrier would stop
		/// </summary>
		/// <param name="character">The creature</param>
		/// <param name="ahead">Where the step takes it, at the height it stands at</param>
		/// <returns>True when it does</returns>
		internal static bool StepsOff(Character character, Vector3 ahead)
		{
			return(KeepingOf(character) == Keeping.Held && OverWater(ahead));
		}

		/// <summary>
		/// Checks whether a point lies in a harbor's deep water, where no Viking goes
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it does</returns>
		internal static bool InWater(Vector3 point)
		{
			if (!CalmWater.Any || ZoneSystem.instance == null || point.y > ZoneSystem.instance.m_waterLevel + MarkAbove || !CalmWater.Near(point, 0f))
			{
				return(false);
			}
			return(Heightmap.GetHeight(point, out float ground) && Deep(ground, ZoneSystem.instance.m_waterLevel));
		}

		/// <summary>
		/// Checks whether a point is over a harbor's deep water with no deck or boat between them
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool OverWater(Vector3 point)
		{
			return(ZoneSystem.instance != null && InWater(new Vector3(point.x, ZoneSystem.instance.m_waterLevel, point.z)) && Under(point, HeldRadius, out float _) == Footing.None);
		}

		/// <summary>
		/// Finds where a dying viking's things are dropped so they don't fall into a harbor's water - from past or within
		/// DropClear of a deck's edge, onto the nearest spot farther in, a meter above it
		/// </summary>
		/// <param name="position">Where the viking died</param>
		/// <param name="spot">Where its things are dropped</param>
		/// <returns>False when they're dropped where it died</returns>
		internal static bool OffEdge(Vector3 position, out Vector3 spot)
		{
			spot = position;
			if (!CalmWater.Near(position, 0f))
			{
				return(false);
			}
			Footing footing = Under(position, HeldRadius, out float height);
			if (footing == Footing.Ship || (footing == Footing.Deck && ClearAround(new Vector3(position.x, height, position.z), DropClear)) || !NearestDeck(position, DropClear, out Vector3 deck))
			{
				return(false);
			}
			spot = deck + Vector3.up;
			return(true);
		}

		/// <summary>
		/// Checks whether ground is too deep under the water to wade
		/// </summary>
		/// <param name="ground">The ground's height</param>
		/// <param name="water">The water's height</param>
		/// <returns>True when it is</returns>
		internal static bool Deep(float ground, float water)
		{
			return(ground < water - WadeDepth);
		}

		/// <summary>
		/// Checks whether a corpse lies on a deck over the water or on a boat, in a harbor or anywhere else, rather than
		/// floating
		/// </summary>
		/// <param name="body">The middle of the corpse</param>
		/// <returns>True when it does</returns>
		internal static bool LiesOnDeck(Vector3 body)
		{
			Footing footing = Under(body, HeldRadius, out float height);
			return(footing == Footing.Ship || (footing == Footing.Deck && OnTopOf(body.y, height, ZoneSystem.instance.m_waterLevel)));
		}

		/// <summary>
		/// Checks whether a corpse lies on top of what's under or by it - at least DeckLowest over the water, so one
		/// floating over a sunken piece doesn't, and no more than CorpseBelow above the corpse, so one floating under a
		/// deck doesn't. It goes by the calm water rather than the waves
		/// </summary>
		/// <param name="body">How high the middle of the corpse is</param>
		/// <param name="deck">How high the top of what's under or by it is</param>
		/// <param name="water">The calm water's height</param>
		/// <returns>True when it does</returns>
		internal static bool OnTopOf(float body, float deck, float water)
		{
			return(deck >= water + DeckLowest && body >= deck - CorpseBelow);
		}

		/// <summary>
		/// Finds what's under a creature - a deck, a boat, or nothing it could stand on short of water too deep to wade
		/// </summary>
		/// <param name="feet">Where its feet are</param>
		/// <param name="radius">How wide around its middle to look, in meters</param>
		/// <param name="height">Set to how high what's under it is there</param>
		/// <returns>What's under it</returns>
		private static Footing Under(Vector3 feet, float radius, out float height)
		{
			if (solidMask == 0)
			{
				solidMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			height = feet.y;
			float down = feet.y + LookAbove - (ZoneSystem.instance.m_waterLevel - WadeDepth);
			if (down <= 0f || !Physics.SphereCast(feet + Vector3.up * (LookAbove + radius), radius, Vector3.down, out RaycastHit hit, down, solidMask, QueryTriggerInteraction.Ignore))
			{
				return(Footing.None);
			}
			height = hit.point.y;
			return((hit.rigidbody != null && hit.rigidbody.GetComponent<Ship>() != null) ? Footing.Ship : Footing.Deck);
		}

		/// <summary>
		/// Finds the spot nearest a point to put a creature on - on a deck or the shore, dry, flat, with room for its body
		/// and clear of the edges
		/// </summary>
		/// <param name="from">The point</param>
		/// <param name="clear">How far in from the edges the spot has to be, in meters</param>
		/// <param name="spot">Set to the spot</param>
		/// <param name="farthest">How far off it can be, in meters</param>
		/// <returns>False when there's none that near</returns>
		private static bool NearestDeck(Vector3 from, float clear, out Vector3 spot, float farthest = DeckFarthest)
		{
			float water = ZoneSystem.instance.m_waterLevel;
			foreach (Vector2 offset in Around(farthest))
			{
				Vector3 above = new Vector3(from.x + offset.x, water + DeckHighest, from.z + offset.y);
				if (Under(new Vector3(above.x, water + DeckHighest - LookAbove, above.z), SpotRadius, out float _) != Footing.Deck)
				{
					continue;
				}
				if (!Physics.Raycast(above, Vector3.down, out RaycastHit hit, DeckHighest - DeckLowest, solidMask, QueryTriggerInteraction.Ignore) || hit.normal.y < FlatEnough || hit.rigidbody != null)
				{
					continue;
				}
				if (!HasRoom(hit.point) || !ClearAround(hit.point, clear))
				{
					continue;
				}
				spot = hit.point;
				return(true);
			}
			spot = from;
			return(false);
		}

		/// <summary>
		/// Checks whether a deck goes on a distance out from a spot on all four sides
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="clear">The distance, in meters</param>
		/// <returns>True when it does</returns>
		private static bool ClearAround(Vector3 spot, float clear)
		{
			foreach (Vector3 way in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
			{
				if (Under(spot + way * clear, SpotRadius, out float _) != Footing.Deck)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Lists offsets to look for a deck at, nearest first - in rings a meter apart, and 2 meters apart past 10 meters
		/// </summary>
		/// <param name="farthest">How far out the last ring is at most, in meters</param>
		/// <returns>The offsets, x east and y north</returns>
		internal static IEnumerable<Vector2> Around(float farthest)
		{
			yield return(Vector2.zero);
			for (float ring = 1f; ring <= farthest; ring += ((ring < 10f) ? 1f : 2f))
			{
				int ways = Mathf.Clamp(Mathf.CeilToInt(ring * 4f), 8, 48);
				for (int i = 0; i < ways; i++)
				{
					float turn = 2f * Mathf.PI * i / ways;
					yield return(new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * ring);
				}
			}
		}

		/// <summary>
		/// Puts the deep water of the harbors in a navmesh tile into WaterArea, which the Vikings' paths leave out, setting
		/// the area's cost the first time - leaving out the tiles of a creature that can't walk, which have no walkable
		/// sources
		/// </summary>
		/// <param name="sources">The tile's sources</param>
		/// <param name="bounds">The tile's bounds, in the world</param>
		public static void Mark(List<NavMeshBuildSource> sources, Bounds bounds)
		{
			if (!CalmWater.Any || ZoneSystem.instance == null || Pathfinding.instance == null || !CalmWater.Near(bounds.center, new Vector2(bounds.extents.x, bounds.extents.z).magnitude) || !sources.Exists((NavMeshBuildSource source) => source.area == 0))
			{
				return;
			}
			if (!costSet)
			{
				NavMesh.SetAreaCost(WaterArea, Pathfinding.instance.m_waterCost);
				costSet = true;
			}
			float water = ZoneSystem.instance.m_waterLevel;
			int columns = Mathf.CeilToInt(bounds.size.x / CellSize);
			int rows = Mathf.CeilToInt(bounds.size.z / CellSize);
			bool[] deep = new bool[columns];
			for (int row = 0; row < rows; row++)
			{
				float z = bounds.min.z + (row + 0.5f) * CellSize;
				for (int column = 0; column < columns; column++)
				{
					Vector3 point = new Vector3(bounds.min.x + (column + 0.5f) * CellSize, water, z);
					deep[column] = (CalmWater.Near(point, 0f) && Heightmap.GetHeight(point, out float ground) && Deep(ground, water));
				}
				foreach (Vector2Int run in Runs(deep))
				{
					NavMeshBuildSource box = new NavMeshBuildSource();
					box.shape = NavMeshBuildSourceShape.ModifierBox;
					Vector3 center = new Vector3(bounds.min.x + (run.x + run.y + 1) * CellSize / 2f, water + (MarkAbove - MarkBelow) / 2f, z);
					box.transform = Matrix4x4.TRS(center, Quaternion.identity, Vector3.one);
					box.size = new Vector3((run.y - run.x + 1) * CellSize, MarkAbove + MarkBelow, CellSize);
					box.area = WaterArea;
					sources.Add(box);
				}
			}
		}

		/// <summary>
		/// Joins the marked squares of a row that lie side by side
		/// </summary>
		/// <param name="marked">Whether each square is marked</param>
		/// <returns>Each run's first and last square</returns>
		internal static List<Vector2Int> Runs(bool[] marked)
		{
			List<Vector2Int> runs = new List<Vector2Int>();
			int start = -1;
			for (int i = 0; i <= marked.Length; i++)
			{
				bool on = (i < marked.Length && marked[i]);
				if (on && start < 0)
				{
					start = i;
				}
				else if (!on && start >= 0)
				{
					runs.Add(new Vector2Int(start, i - 1));
					start = -1;
				}
			}
			return(runs);
		}
	}
}
