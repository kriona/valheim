using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a village's pieces from breaking for want of support where they were generated over uneven ground - a fence
	/// section or beehive left floating is lowered onto the ground, or taken away when the ground falls away too far
	/// under it,
	/// a house's floor, wall, stair or pole that reaches neither the ground nor a piece under it gets a column of stone
	/// under it, down into the ground, but for a raised blueprint house's, which stands on its stilts, a wall torch the ground around its house comes up over is raised out of it (see
	/// Raise), a standing torch is moved up or down onto the ground (see VillageLighting.SettleTorches),
	/// a blueprint house's fire that stands on the ground is set on it as it's laid out (see SettleFires), and a piece
	/// wholly under the ground, which nothing can hold up, is taken away (see Buried) - and a piece
	/// of the farm's that burns fuel, like a torch in one of its houses,
	/// starts out full of it, the way the mod's own pieces do (see VillageRecords.StartFull)
	/// </summary>
	/// <remarks>
	/// A piece is held up when it touches the ground or rests on one that is, and breaks within seconds when it isn't.
	/// The pieces are put right on the client that owns the village, once its paths are laid and the ground they reshape
	/// has settled (see SupportDelay), so until then a farm's own pieces are kept from wearing at all, for HoldMax seconds
	/// at most. Each farm is put right once, noted in its generator's ZDO
	/// </remarks>
	internal static class VillageSupport
	{
		/// <summary>
		/// On a farm's generator, that its pieces have been put right
		/// </summary>
		private static readonly int SupportedKey = "kriona.VikingVillages.villageSupported".GetStableHashCode();

		/// <summary>
		/// The start of the names of the game's farm locations
		/// </summary>
		private const string FarmPrefix = "WoodFarm";

		/// <summary>
		/// How far from a farm's location its pieces can stand to be kept from wearing until it's put right - its widest
		/// fence and the empty houses near it it takes in - and the most seconds they're kept from it, in case it never is
		/// </summary>
		private const float HoldReach = 110f;
		private const float HoldMax = 120f;

		/// <summary>
		/// Seconds after a village's paths are laid before its pieces are put right, so the ground they reshaped is in
		/// place
		/// </summary>
		private const float SupportDelay = 2f;

		/// <summary>
		/// How far past its houses' walls a piece still counts as one of them, and past the widest fence the fence
		/// stands, in meters
		/// </summary>
		private const float HouseMargin = 2f;
		private const float FenceMargin = 12f;

		/// <summary>
		/// How deep under a piece's bottom what holds it up is looked for, how far a fence section or beehive can be
		/// lowered before it's taken away instead, how high a stone column can stand, and how far under the ground the top
		/// of its lowest block can be - within GameReach, so the ground holds it up - in meters
		/// </summary>
		private const float UnderDepth = 0.15f;
		private const float FenceDropMax = 2f;
		private const float ColumnMax = 4f;
		private const float ColumnSink = 0.1f;

		/// <summary>
		/// How far past each of a piece's colliders the game looks for the ground or a piece that holds it up, in meters
		/// (see WearNTear.SetupColliders)
		/// </summary>
		private const float GameReach = 0.15f;

		/// <summary>
		/// How far off its height on the ground a fire can stand and be left there, in meters (see SettleFires)
		/// </summary>
		private const float FireTolerance = 0.01f;

		/// <summary>
		/// The stone piece a column is stacked of, a meter on each side with its pivot in its middle
		/// </summary>
		private const string ColumnPiece = "stone_wall_1x1";

		/// <summary>
		/// The pieces kept from wearing, with the farm each belongs to and when it started being kept, whether each farm
		/// loaded is put right yet, by its location, and when each village's paths were laid on this client
		/// </summary>
		private struct Held
		{
			public Location Farm;
			public float Since;
		}
		private static readonly Dictionary<WearNTear, Held> held = new Dictionary<WearNTear, Held>();
		private static readonly Dictionary<Location, bool> supported = new Dictionary<Location, bool>();
		private static readonly Dictionary<ZDOID, float> laidAt = new Dictionary<ZDOID, float>();

		private static int solidMask;
		private static int terrainLayer = -1;

		/// <summary>
		/// Keeps a piece no player built from wearing as it wakes, when it stands at a farm that hasn't been put right yet
		/// </summary>
		/// <param name="piece">The piece</param>
		public static void OnAwake(WearNTear piece)
		{
			if (piece == null || piece.m_nview == null || !piece.m_nview.IsValid() || piece.m_nview.GetZDO().GetLong(ZDOVars.s_creator, 0L) != 0L)
			{
				return;
			}
			Location farm = FarmNear(piece.transform.position);
			if (farm != null && !IsSupported(farm))
			{
				held[piece] = new Held { Farm = farm, Since = Time.time };
			}
		}

		/// <summary>
		/// Checks whether a piece is kept from wearing - letting it go once it has been for HoldMax seconds
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it is</returns>
		public static bool Holds(WearNTear piece)
		{
			if (held.Count == 0 || !held.TryGetValue(piece, out Held hold))
			{
				return(false);
			}
			if (Time.time - hold.Since < HoldMax)
			{
				return(true);
			}
			held.Remove(piece);
			return(false);
		}

		/// <summary>
		/// Checks whether a village's pieces are done being put right - its farm's have been (see TrySupport), or it has
		/// no farm to put right, like a village a player started
		/// </summary>
		/// <param name="generator">The village's generator, or its anchor for a village a player started</param>
		/// <returns>True when they are</returns>
		public static bool Done(ZDO generator)
		{
			return(generator == null || generator.GetPrefab() != VillagePaths.GeneratorHash || generator.GetBool(SupportedKey));
		}

		/// <summary>
		/// Notes that a village's paths were just laid, so its pieces are put right SupportDelay seconds later
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		public static void NoteLaid(ZDO generator)
		{
			laidAt[generator.m_uid] = Time.time;
		}

		/// <summary>
		/// Forgets the pieces and farms of the world being left
		/// </summary>
		public static void Forget()
		{
			held.Clear();
			supported.Clear();
			laidAt.Clear();
		}

		/// <summary>
		/// Puts a village's pieces right once, on the client that owns it, once its paths are laid and SupportDelay has
		/// passed since - then lets its pieces wear again
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		public static void TrySupport(Village village)
		{
			ZDO zdo = village.Zdo;
			if (zdo == null || zdo.GetBool(SupportedKey) || zdo.GetPrefab() != VillagePaths.GeneratorHash || !VillagePaths.Laid(zdo))
			{
				return;
			}
			if (laidAt.TryGetValue(zdo.m_uid, out float laid) && Time.time - laid < SupportDelay)
			{
				return;
			}
			zdo.Set(SupportedKey, true);
			GameObject column = ZNetScene.instance.GetPrefab(ColumnPiece);
			float fence = zdo.GetFloat(VillageFarmhouses.FenceKey, VillageFarmhouses.FenceRadiusMax) + FenceMargin;
			List<WearNTear> pieces = new List<WearNTear>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZNetView view = instance.Value;
				WearNTear piece = ((view != null) ? view.GetComponent<WearNTear>() : null);
				if (piece == null || instance.Key.GetLong(ZDOVars.s_creator, 0L) != 0L)
				{
					continue;
				}
				Vector3 position = view.transform.position;
				if (Utils.DistanceXZ(position, village.Farm) <= fence || village.Houses.Exists((VillagePaths.House house) => Village.InHouse(house, position, HouseMargin)))
				{
					pieces.Add(piece);
				}
			}
			int lowered = 0;
			int hives = 0;
			int removed = 0;
			int buried = 0;
			int columns = 0;
			int columned = 0;
			int unsnowed = 0;
			int filled = 0;
			int raised = 0;
			foreach (WearNTear piece in pieces)
			{
				if (piece != null && ClearSnow(piece))
				{
					unsnowed++;
				}
				// The game's torches, fires and the like start out as full as the ones the mod puts up
				if (piece != null && VillageRecords.StartFull(piece.gameObject))
				{
					filled++;
				}
			}
			// A standing torch the ground came up over is raised out of it before it could count as buried, and one left
			// floating is lowered onto it before the pieces wear again
			int settled = VillageLighting.SettleTorches(village);
			// The same goes for a blueprint house's fire on the ground, which can hold up the cauldron over it
			int fires = SettleFires(village, pieces);
			// A raised blueprint house, like a Swamp house on stilts, is held up by its stilts, which reach the ground
			// fitted under them as the paths were laid (see VillagePaths.Grid.FitToRaised), and one that keeps room under
			// its floors, like a Mountains house clear of the snow, by the ground at their edges and its stair - their
			// floors have nothing right under them, so their frames are left as they were designed rather than given
			// columns
			List<VillagePaths.House> raisedHouses = village.Houses.FindAll((VillagePaths.House house) => VillageBlueprints.IsRaisedHouse(zdo, house) || VillageBlueprints.HouseGround(zdo, house, out float _));
			foreach (WearNTear piece in pieces)
			{
				if (piece == null || !Bounds(piece, out Bounds bounds))
				{
					continue;
				}
				string name = Utils.GetPrefabName(piece.gameObject).ToLowerInvariant();
				// A wall torch the ground around its house came up over is raised out of it, still on its wall, before it
				// could count as buried
				if (RisesOutOfGround(name) && Raise(piece, bounds))
				{
					raised++;
					continue;
				}
				// A piece wholly under the ground has nothing to hold it up, so the game would break it at once - a buried
				// treasure chest stays the world's
				if (piece.GetComponent<Container>() == null && Buried(piece, bounds))
				{
					piece.m_nview.ClaimOwnership();
					ZNetScene.instance.Destroy(piece.gameObject);
					buried++;
					continue;
				}
				if (Underneath(piece, bounds))
				{
					continue;
				}
				if (SettlesOnGround(name))
				{
					if (Lower(piece, bounds))
					{
						if (IsFence(name))
						{
							lowered++;
						}
						else
						{
							hives++;
						}
					}
					else
					{
						piece.m_nview.ClaimOwnership();
						ZNetScene.instance.Destroy(piece.gameObject);
						removed++;
					}
					continue;
				}
				if (column != null && Foundational(piece, name) && !raisedHouses.Exists((VillagePaths.House house) => Village.InHouse(house, piece.transform.position, HouseMargin)))
				{
					int stacked = Column(bounds, column);
					if (stacked > 0)
					{
						columns += stacked;
						columned++;
					}
				}
			}
			Physics.SyncTransforms();
			// The stone blocks are noted among the village's pieces with the rest as it's set up, so they're built back too
			Release(village.Farm);
			Plugin.Log.LogInfo("Supported the pieces of the village at " + Coords.Of(village.Farm) + ": " + pieces.Count + " looked at, " + lowered + " fence sections and " + hives + " beehives lowered onto the ground, " + raised + " wall torches raised out of it, " + settled + " standing torches and " + fires + " fires settled onto it, " + removed + " taken away over ground that falls too far, " + buried + " taken away wholly under the ground, " + columns + " stone blocks under " + columned + " house pieces, " + filled + " pieces that burn fuel filled, and the snow cleared off " + unsnowed + " pieces in the Deep North");
		}

		/// <summary>
		/// Sets each fire of a village's blueprint houses that stands on the ground rather than a floor (see
		/// VillageBlueprints.GroundFireKey) on the ground as the village's paths laid it out, which can be well over or
		/// under where the fire was built - it would be buried or left floating, and break along with a cauldron it
		/// holds up
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="pieces">The village's pieces</param>
		/// <returns>How many fires were moved</returns>
		private static int SettleFires(Village village, List<WearNTear> pieces)
		{
			List<ZNetView> moved = new List<ZNetView>();
			foreach (WearNTear piece in pieces)
			{
				if (piece == null || piece.m_nview == null || !piece.m_nview.IsValid() || !piece.m_nview.GetZDO().GetBool(VillageBlueprints.GroundFireKey))
				{
					continue;
				}
				Vector3 from = piece.transform.position;
				if (!ZoneSystem.instance.GetGroundHeight(from, out float ground))
				{
					continue;
				}
				Vector3 to = new Vector3(from.x, BlueprintPlan.FireHeight(ground), from.z);
				float change = to.y - from.y;
				if (Mathf.Abs(change) <= FireTolerance)
				{
					continue;
				}
				piece.m_nview.ClaimOwnership();
				piece.transform.position = to;
				piece.m_nview.GetZDO().SetPosition(to);
				// It works out what holds it up again from where it stands now
				piece.m_colliders = null;
				moved.Add(piece.m_nview);
				Plugin.Log.LogInfo("Moved a " + Utils.GetPrefabName(piece.gameObject) + " of the village at " + Coords.Of(village.Farm) + " " + ((change > 0f) ? "up out of" : "down onto") + " the ground by " + Mathf.Abs(change).ToString("F2") + "m, to " + Coords.Of(to, "F1"));
			}
			if (moved.Count > 0)
			{
				Physics.SyncTransforms();
				VillagePaths.SendMoved(moved);
			}
			return(moved.Count);
		}

		/// <summary>
		/// Clears the snow a farm's piece in the Deep North starts with - the game has every piece of a generated room
		/// start fully snowed over - so its houses don't start out buried. Snow builds up on it again from there as it
		/// does on any piece out in the open, which the vikings clear off (see VillageSnow)
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it was in the Deep North and had snow to clear</returns>
		private static bool ClearSnow(WearNTear piece)
		{
			Vector3 position = piece.transform.position;
			if (!WorldGenerator.IsDeepnorth(position.x, position.z))
			{
				return(false);
			}
			ZDO zdo = piece.m_nview.GetZDO();
			bool snowed = (piece.m_addPreSnow || zdo.GetBool(ZDOVars.s_preSnow) || zdo.GetFloat(ZDOVars.s_snow) > 0f);
			if (!snowed)
			{
				return(false);
			}
			piece.m_addPreSnow = false;
			zdo.Set(ZDOVars.s_preSnow, false);
			piece.ChangeSnow(-1f);
			return(true);
		}

		/// <summary>
		/// Lets go of the pieces kept from wearing at the farm a village stands at, and notes the farm as put right
		/// </summary>
		/// <param name="farm">Where the village's farm stands</param>
		private static void Release(Vector3 farm)
		{
			List<WearNTear> gone = new List<WearNTear>();
			foreach (KeyValuePair<WearNTear, Held> entry in held)
			{
				if (entry.Key == null || entry.Value.Farm == null || Utils.DistanceXZ(entry.Value.Farm.transform.position, farm) <= HoldReach)
				{
					gone.Add(entry.Key);
					if (entry.Value.Farm != null)
					{
						supported[entry.Value.Farm] = true;
					}
				}
			}
			foreach (WearNTear piece in gone)
			{
				held.Remove(piece);
			}
			Location location = FarmNear(farm);
			if (location != null)
			{
				supported[location] = true;
			}
		}

		/// <summary>
		/// Finds the farm location a point stands near enough for its pieces to be the farm's - not one left abandoned,
		/// which has no village
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The farm, or null when there's none that near</returns>
		private static Location FarmNear(Vector3 point)
		{
			foreach (Location location in Location.s_allLocations)
			{
				if (location != null && Utils.DistanceXZ(location.transform.position, point) <= HoldReach && Utils.GetPrefabName(location.gameObject).StartsWith(FarmPrefix, System.StringComparison.OrdinalIgnoreCase) && !FarmSpawns.StaysAbandoned(location.transform.position))
				{
					return(location);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a farm has been put right - or never needs to be, as one whose paths were laid before farms
		/// were put right - by its generator, once it's there
		/// </summary>
		/// <param name="farm">The farm's location</param>
		/// <returns>True when it has</returns>
		private static bool IsSupported(Location farm)
		{
			if (supported.TryGetValue(farm, out bool known))
			{
				return(known);
			}
			ZDO generator = VillageRespawn.FindGenerator(farm.transform.position);
			if (generator == null)
			{
				return(false);
			}
			bool done = (generator.GetBool(SupportedKey) || (VillagePaths.Laid(generator) && !laidAt.ContainsKey(generator.m_uid)));
			supported[farm] = done;
			return(done);
		}

		/// <summary>
		/// Measures a piece's solid colliders, in the world
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="bounds">Set to the space they take</param>
		/// <returns>False when it has none</returns>
		private static bool Bounds(WearNTear piece, out Bounds bounds)
		{
			bounds = new Bounds();
			bool any = false;
			foreach (Collider collider in piece.GetComponentsInChildren<Collider>())
			{
				if (collider == null || collider.isTrigger || !collider.enabled)
				{
					continue;
				}
				if (any)
				{
					bounds.Encapsulate(collider.bounds);
				}
				else
				{
					bounds = collider.bounds;
					any = true;
				}
			}
			return(any);
		}

		/// <summary>
		/// Checks whether anything holds a piece up from underneath - the ground, a building piece or anything else solid
		/// just under its bottom, the way the game looks for what supports it - or the piece reaches into the ground or
		/// touches something solid that isn't a building piece (see Grounded)
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="bounds">The space it takes</param>
		/// <returns>True when something does</returns>
		private static bool Underneath(WearNTear piece, Bounds bounds)
		{
			SetUpMasks();
			Vector3 center = new Vector3(bounds.center.x, bounds.min.y - UnderDepth / 2f, bounds.center.z);
			Vector3 half = new Vector3(Mathf.Max(0.05f, bounds.extents.x * 0.9f), UnderDepth, Mathf.Max(0.05f, bounds.extents.z * 0.9f));
			foreach (Collider hit in Physics.OverlapBox(center, half, Quaternion.identity, solidMask, QueryTriggerInteraction.Ignore))
			{
				if (hit != null && hit.attachedRigidbody == null && hit.GetComponentInParent<WearNTear>() != piece)
				{
					return(true);
				}
			}
			// A box finds only the ground's surface, so for a piece whose bottom is in the ground the box under it finds
			// nothing, and the ground is looked for around the whole piece
			return(Grounded(piece));
		}

		/// <summary>
		/// Sets up the layers what holds a piece up is found on - the ones the game looks on - and the terrain's layer
		/// </summary>
		private static void SetUpMasks()
		{
			if (solidMask == 0)
			{
				solidMask = LayerMask.GetMask("piece", "Default", "static_solid", "Default_small", "terrain");
			}
			if (terrainLayer < 0)
			{
				terrainLayer = LayerMask.NameToLayer("terrain");
			}
		}

		/// <summary>
		/// Checks whether the ground, or something solid that isn't a building piece, holds a piece up the way the game
		/// gives a piece all the support it can have - following WearNTear.SetupColliders and WearNTear.UpdateSupport, each
		/// of its solid colliders grown by GameReach on every side, a box collider turned with it, overlapping the terrain
		/// or such a collider
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when one does</returns>
		internal static bool Grounded(WearNTear piece)
		{
			SetUpMasks();
			Collider[] own = piece.GetComponentsInChildren<Collider>();
			foreach (Collider collider in own)
			{
				if (collider == null || collider.isTrigger || !collider.enabled || collider.attachedRigidbody != null)
				{
					continue;
				}
				Shape(collider, out Vector3 center, out Vector3 size, out Quaternion rotation);
				Vector3 half = (size + Vector3.one * GameReach * 2f) * 0.5f;
				foreach (Collider hit in Physics.OverlapBox(center, half, rotation, solidMask, QueryTriggerInteraction.Ignore))
				{
					if (hit == null || hit.isTrigger || hit.attachedRigidbody != null || System.Array.IndexOf(own, hit) >= 0)
					{
						continue;
					}
					if (hit.gameObject.layer == terrainLayer || hit.GetComponentInParent<WearNTear>() == null)
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the box a collider takes up in the world - a box collider's own, turned with it, and any other's bounds
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <param name="center">Given the box's middle</param>
		/// <param name="size">Given its size along each of its sides</param>
		/// <param name="rotation">Given which way it's turned</param>
		private static void Shape(Collider collider, out Vector3 center, out Vector3 size, out Quaternion rotation)
		{
			BoxCollider box = collider as BoxCollider;
			if (box != null)
			{
				Vector3 scale = box.transform.lossyScale;
				center = box.transform.position + box.transform.TransformVector(box.center);
				size = new Vector3(scale.x * box.size.x, scale.y * box.size.y, scale.z * box.size.z);
				rotation = box.transform.rotation;
				return;
			}
			center = collider.bounds.center;
			size = collider.bounds.size;
			rotation = Quaternion.identity;
		}

		/// <summary>
		/// Finds the four corners of a box's bottom, turned with it
		/// </summary>
		/// <param name="center">The box's middle</param>
		/// <param name="size">Its size along each of its sides</param>
		/// <param name="rotation">Which way it's turned</param>
		/// <returns>The corners</returns>
		internal static Vector3[] BottomCorners(Vector3 center, Vector3 size, Quaternion rotation)
		{
			Vector3 half = size * 0.5f;
			return(new[]
			{
				center + rotation * new Vector3(-half.x, -half.y, -half.z),
				center + rotation * new Vector3(-half.x, -half.y, half.z),
				center + rotation * new Vector3(half.x, -half.y, -half.z),
				center + rotation * new Vector3(half.x, -half.y, half.z)
			});
		}

		/// <summary>
		/// Checks whether a piece stands wholly under the ground, where nothing holds it up - touching neither the ground
		/// nor anything solid that isn't a building piece (see Grounded), with its top under the ground at its middle -
		/// so the game breaks it as soon as it wears
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="bounds">The space it takes</param>
		/// <returns>True when it does</returns>
		private static bool Buried(WearNTear piece, Bounds bounds)
		{
			return(bounds.max.y < ZoneSystem.instance.GetGroundHeight(bounds.center) && !Grounded(piece));
		}

		/// <summary>
		/// Checks whether a piece just built back stands wholly under the ground, where nothing holds it up (see Buried)
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it does</returns>
		internal static bool BuriedBuiltBack(WearNTear piece)
		{
			Physics.SyncTransforms();
			return(Bounds(piece, out Bounds bounds) && Buried(piece, bounds));
		}

		/// <summary>
		/// Checks whether a piece is a fence section, which is lowered onto the ground when it's left floating rather than
		/// held up by a column
		/// </summary>
		/// <param name="name">Its prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsFence(string name)
		{
			return(name.ToLowerInvariant().Contains("fence"));
		}

		/// <summary>
		/// Checks whether a piece stands on the ground on its own - a fence section or a beehive - so it's lowered onto the
		/// ground when it's left floating, or taken away when the ground is more than FenceDropMax down (see Lower)
		/// </summary>
		/// <param name="name">Its prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool SettlesOnGround(string name)
		{
			return(IsFence(name) || name.ToLowerInvariant() == VillageHives.HivePrefab);
		}

		/// <summary>
		/// Whether each prefab stands on the ground on its own, by its hash, worked out once (see SettlesOnGround)
		/// </summary>
		internal static readonly Dictionary<int, bool> SettlesByPrefab = new Dictionary<int, bool>();

		/// <summary>
		/// Checks whether a piece stands on the ground on its own, by its prefab's hash
		/// </summary>
		/// <param name="prefab">Its prefab's hash</param>
		/// <returns>True when it does, false when it doesn't or the prefab isn't known</returns>
		internal static bool SettlesOnGround(int prefab)
		{
			if (SettlesByPrefab.TryGetValue(prefab, out bool settles))
			{
				return(settles);
			}
			GameObject asset = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			if (asset == null)
			{
				return(false);
			}
			settles = SettlesOnGround(asset.name);
			SettlesByPrefab[prefab] = settles;
			return(settles);
		}

		/// <summary>
		/// Works out how far a fence section or beehive is lowered to touch the ground - until the highest ground under it meets its
		/// bottom, sinking it a little into it - never raising one whose bottom is in the ground already, which would lift
		/// it off the spot it was noted at
		/// </summary>
		/// <param name="bottom">How high its bottom is</param>
		/// <param name="ground">How high the highest ground under it is</param>
		/// <returns>How far down it goes, in meters, 0 when the ground is at its bottom or above</returns>
		internal static float DropOnto(float bottom, float ground)
		{
			return(Mathf.Max(0f, bottom - ground + 0.05f));
		}

		/// <summary>
		/// Checks whether a fence section or beehive is lowered that far, rather than taken away - no more than
		/// FenceDropMax
		/// </summary>
		/// <param name="drop">How far down it would go, in meters</param>
		/// <returns>True when it's lowered</returns>
		internal static bool Lowers(float drop)
		{
			return(drop <= FenceDropMax);
		}

		/// <summary>
		/// Puts a fence section or beehive just built back onto the ground when nothing holds it up where it was noted (see
		/// Underneath), lowering it the way a farm's are as it's put right (see Lower)
		/// </summary>
		/// <param name="piece">The fence section or beehive</param>
		/// <param name="drop">Set to how far down it would have to go to touch the ground, or 0 when it's held up where it
		/// stands</param>
		/// <returns>False when the ground is more than FenceDropMax down, so it isn't built back there</returns>
		internal static bool SettleBuiltBack(WearNTear piece, out float drop)
		{
			drop = 0f;
			Physics.SyncTransforms();
			if (!Bounds(piece, out Bounds bounds) || Underneath(piece, bounds))
			{
				return(true);
			}
			drop = DropOnto(bounds.min.y, GroundUnder(piece, bounds));
			if (!Lower(piece, bounds))
			{
				return(false);
			}
			Physics.SyncTransforms();
			return(true);
		}

		/// <summary>
		/// Finds the highest ground under a piece - at its middle and the corners of each of its solid colliders' bottoms,
		/// turned with the piece (see Shape), so a turned fence section is settled against the ground it stands over, not
		/// what lies under the corners of the square around it
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="bounds">The space it takes</param>
		/// <returns>How high the ground is</returns>
		private static float GroundUnder(WearNTear piece, Bounds bounds)
		{
			float ground = ZoneSystem.instance.GetGroundHeight(bounds.center);
			foreach (Collider collider in piece.GetComponentsInChildren<Collider>())
			{
				if (collider == null || collider.isTrigger || !collider.enabled)
				{
					continue;
				}
				Shape(collider, out Vector3 center, out Vector3 size, out Quaternion rotation);
				foreach (Vector3 corner in BottomCorners(center, size, rotation))
				{
					ground = Mathf.Max(ground, ZoneSystem.instance.GetGroundHeight(corner));
				}
			}
			return(ground);
		}

		/// <summary>
		/// The wall torch, raised out of the ground when the ground around its house comes up over it (see Raise)
		/// </summary>
		private const string WallTorch = "piece_walltorch";

		/// <summary>
		/// Checks whether a piece is raised out of the ground when the ground comes up over it - a wall torch
		/// </summary>
		/// <param name="name">Its prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool RisesOutOfGround(string name)
		{
			return(name.ToLowerInvariant() == WallTorch);
		}

		/// <summary>
		/// Works out how far a wall torch is raised so its bottom stands at the ground - never lowering one whose bottom
		/// is above it already
		/// </summary>
		/// <param name="bottom">How high its bottom is</param>
		/// <param name="ground">How high the highest ground under it is</param>
		/// <returns>How far up it goes, in meters, 0 when its bottom is at the ground or above</returns>
		internal static float RaiseOnto(float bottom, float ground)
		{
			return(Mathf.Max(0f, ground - bottom));
		}

		/// <summary>
		/// Raises a wall torch whose bottom is under the ground straight up until it stands at the highest ground under
		/// it (see RaiseOnto), staying on its wall
		/// </summary>
		/// <param name="piece">The wall torch</param>
		/// <param name="bounds">The space it takes</param>
		/// <returns>True when it was raised</returns>
		private static bool Raise(WearNTear piece, Bounds bounds)
		{
			float rise = RaiseOnto(bounds.min.y, GroundUnder(piece, bounds));
			if (rise <= 0f)
			{
				return(false);
			}
			piece.m_nview.ClaimOwnership();
			piece.transform.position += new Vector3(0f, rise, 0f);
			piece.m_nview.GetZDO().SetPosition(piece.transform.position);
			// It works out what holds it up again from where it stands now
			piece.m_colliders = null;
			return(true);
		}

		/// <summary>
		/// Lowers a fence section or beehive left floating onto the ground - until the highest ground under it meets its
		/// bottom - so it touches it, unless that's more than FenceDropMax down
		/// </summary>
		/// <param name="piece">The fence section or beehive</param>
		/// <param name="bounds">The space it takes</param>
		/// <returns>False when it would have to go too far down, so it's taken away instead</returns>
		internal static bool Lower(WearNTear piece, Bounds bounds)
		{
			float drop = DropOnto(bounds.min.y, GroundUnder(piece, bounds));
			if (!Lowers(drop))
			{
				return(false);
			}
			piece.m_nview.ClaimOwnership();
			piece.transform.position -= new Vector3(0f, drop, 0f);
			piece.m_nview.GetZDO().SetPosition(piece.transform.position);
			// It works out what holds it up again from where it stands now
			piece.m_colliders = null;
			return(true);
		}

		/// <summary>
		/// Checks whether a piece is part of a house's frame that a column holds up - a floor, wall, stair or pole, not a
		/// roof, decoration or piece of furniture
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="name">Its prefab name, in lowercase</param>
		/// <returns>True when it is</returns>
		private static bool Foundational(WearNTear piece, string name)
		{
			Piece part = piece.GetComponent<Piece>();
			if (part == null || (part.m_category != Piece.PieceCategory.BuildingWorkbench && part.m_category != Piece.PieceCategory.BuildingStonecutter) || name.Contains("roof"))
			{
				return(false);
			}
			return(name.Contains("floor") || name.Contains("wall") || name.Contains("stair") || name.Contains("pole"));
		}

		/// <summary>
		/// Stacks stone blocks under the middle of a piece from its bottom down until the lowest reaches into the ground
		/// (see ColumnBlocks), as pieces no player built
		/// </summary>
		/// <param name="bounds">The space the piece takes</param>
		/// <param name="column">The stone block</param>
		/// <returns>How many blocks were stacked, or 0 when the ground is too far down or the piece's bottom is in it
		/// already</returns>
		private static int Column(Bounds bounds, GameObject column)
		{
			Vector3 under = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
			int stacked = ColumnBlocks(bounds.min.y, ZoneSystem.instance.GetGroundHeight(under));
			for (int i = 0; i < stacked; i++)
			{
				float top = bounds.min.y - i;
				GameObject block = Object.Instantiate(column, new Vector3(under.x, top - 0.5f, under.z), Quaternion.identity);
				VillageRecords.MarkBuilt(block);
				WearNTear wear = block.GetComponent<WearNTear>();
				if (wear != null)
				{
					wear.OnPlaced();
				}
			}
			return(stacked);
		}

		/// <summary>
		/// Works out how many meter-high stone blocks a column under a piece takes - stacked from the piece's bottom down
		/// while a block's top is above ColumnSink under the ground, so the lowest reaches into the ground with its top
		/// near enough the surface for the ground to hold it up, and none stands wholly under the ground
		/// </summary>
		/// <param name="bottom">How high the piece's bottom is</param>
		/// <param name="ground">How high the ground under its middle is</param>
		/// <returns>How many blocks, or 0 when the ground is more than ColumnMax down or the piece's bottom is in the ground
		/// already</returns>
		internal static int ColumnBlocks(float bottom, float ground)
		{
			if (bottom - ground > ColumnMax)
			{
				return(0);
			}
			int blocks = 0;
			for (float top = bottom; top > ground - ColumnSink; top -= 1f)
			{
				blocks++;
			}
			return(blocks);
		}
	}
}
