using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The training circle of a village from the Black Forest on - half of them get one as their paths are laid, a small
	/// circle of flattened ground painted as path, joined to the village's paths, with the game's training dummy,
	/// T.W.I.G., on its far side facing in. PC vikings train their fighting on it (see VillageLife.TrainJob), and build
	/// it back when it's destroyed. A city has a dummy wherever its designs mark one instead, like the barracks' four,
	/// each trained on by one viking at a time
	/// </summary>
	/// <remarks>
	/// T.W.I.G. is a piece players build that stands still, swings back with feeble blows and heals itself fully in 30
	/// seconds. A village's dummy spars only with whoever hit it lately (see Spars), and only a
	/// player, or a viking training on it in the middle of its swing or shooting at it, can hit it (see Hittable) - so no
	/// viking or monster ever takes it for an enemy, and the village never takes it for a threat (see
	/// VillageTrainingPatches)
	/// </remarks>
	internal static class VillageTraining
	{
		/// <summary>
		/// The game's training dummy, T.W.I.G., and the name its character goes by
		/// </summary>
		public const string DummyPrefab = "piece_TrainingDummy";
		private const string DummyName = "$piece_trainingdummy";
		private static readonly int DummyHash = DummyPrefab.GetStableHashCode();

		/// <summary>
		/// On a farm's generator, where its training dummy stands and which way it faces, in degrees about the vertical -
		/// noted once its circle is laid, and never on a village without one
		/// </summary>
		public static readonly int SpotKey = "kriona.VikingVillages.villageTrainingSpot".GetStableHashCode();
		public static readonly int YawKey = "kriona.VikingVillages.villageTrainingYaw".GetStableHashCode();

		/// <summary>
		/// On a training dummy, the farm of the village it belongs to
		/// </summary>
		public static readonly int VillageKey = "kriona.VikingVillages.trainingDummyVillage".GetStableHashCode();

		/// <summary>
		/// The chance a village from the Black Forest on gets a training circle
		/// </summary>
		public const float CircleChance = 0.5f;

		/// <summary>
		/// The circle's radius, the same as the ground flattened for it (see VillagePaths.Flatten), how far from the farm's
		/// middle it stands at the least and is looked for at the most, how far it keeps from the village's new fire, and
		/// how far in from the circle's edge the dummy stands, in meters
		/// </summary>
		public const float CircleRadius = VillagePaths.FlattenReach;
		private const float CircleLeast = 12f;
		private const float CircleSearch = 40f;
		private const float FireKeep = 5f;
		private const float DummyInset = 0.8f;

		/// <summary>
		/// How far above the ground a dummy is put up, so it settles onto it, and how far from where it was put up a
		/// village's dummy can be knocked and still be it, in meters
		/// </summary>
		private const float DummyLift = 0.1f;
		private const float DummyReach = 4f;

		/// <summary>
		/// How long after a viking last hit it a dummy spars with them, in seconds
		/// </summary>
		public const float SparTime = 10f;

		/// <summary>
		/// How long after a player last hit it a dummy fights back at them, and how long it rests between blows at a
		/// player, in seconds
		/// </summary>
		internal const float PlayerSparTime = 3f;
		internal const float PlayerBlowRest = 3f;

		/// <summary>
		/// How near a player who hit a dummy hand to hand has to stay for it to fight back, in meters - the 3 its swings
		/// are aimed from, and a player's half meter radius. Past it, its AI would throw stones at them
		/// </summary>
		internal const float PlayerSparReach = 3.5f;

		/// <summary>
		/// Someone's last hit on a dummy - when, in Time.time, whether it was from within PlayerSparReach, and whether it
		/// was a viking's rather than a player's
		/// </summary>
		private struct LastHit
		{
			public float At;
			public bool Close;
			public bool Viking;
		}

		/// <summary>
		/// Where a village's training circle goes - its middle, whether its ground is flattened first, where the dummy
		/// stands and which way it faces, in degrees about the vertical, and the path joining it to the village's paths,
		/// or null when none was found
		/// </summary>
		internal class Site
		{
			public Vector3 Center;
			public Vector3 Dummy;
			public float Yaw;
			public List<Vector3> Leg;
		}

		/// <summary>
		/// Each loaded dummy, by whether it belongs to a village, as worked out the first time it was looked at
		/// </summary>
		private static readonly Dictionary<Character, bool> known = new Dictionary<Character, bool>();

		/// <summary>
		/// Each village dummy's sparring partners, by the dummy's ZDO - who hit it, and their last hit
		/// </summary>
		private static readonly Dictionary<ZDOID, Dictionary<ZDOID, LastHit>> hits = new Dictionary<ZDOID, Dictionary<ZDOID, LastHit>>();

		/// <summary>
		/// The character whose melee swing is landing, while it lands, so a viking training on a dummy hits it (see
		/// Hittable and AttackHitPatch)
		/// </summary>
		public static Character Striking;

		/// <summary>
		/// Checks whether a village of a biome can have a training circle - from the Black Forest on
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True when it can</returns>
		internal static bool GetsCircle(int biome)
		{
			return(biome >= ResourceBook.BlackForest);
		}

		/// <summary>
		/// Works out where a training circle's dummy stands - on the far side of the circle from where its path comes in,
		/// DummyInset in from the edge, facing the circle's middle
		/// </summary>
		/// <param name="center">The circle's middle</param>
		/// <param name="toward">Where its path comes in from</param>
		/// <param name="yaw">Set to which way the dummy faces, in degrees about the vertical, the way Unity measures it</param>
		/// <returns>Where the dummy stands, at the middle's height</returns>
		internal static Vector3 DummySpot(Vector3 center, Vector3 toward, out float yaw)
		{
			Vector3 inward = Inward(center, toward);
			yaw = Mathf.Atan2(inward.x, inward.z) * Mathf.Rad2Deg;
			return(center - inward * (CircleRadius - DummyInset));
		}

		/// <summary>
		/// Gets which way across the ground a circle's path comes in from, seen from its middle
		/// </summary>
		/// <param name="center">The circle's middle</param>
		/// <param name="toward">Where its path comes in from</param>
		/// <returns>The way, flat, north when the point is the middle</returns>
		private static Vector3 Inward(Vector3 center, Vector3 toward)
		{
			Vector3 inward = new Vector3(toward.x - center.x, 0f, toward.z - center.z);
			return((inward.sqrMagnitude > 0.0001f) ? inward.normalized : Vector3.forward);
		}

		/// <summary>
		/// Checks whether a viking who hit a dummy still spars with it, SparTime seconds after their last hit
		/// </summary>
		/// <param name="hitAt">When they last hit it</param>
		/// <param name="now">The time now</param>
		/// <returns>True while they do</returns>
		internal static bool StillSparring(float hitAt, float now)
		{
			return(now - hitAt <= SparTime);
		}

		/// <summary>
		/// Checks whether a dummy still fights back at a player who hit it - for PlayerSparTime seconds after their last
		/// hit, and only until they step out of its reach when they hit it from within it
		/// </summary>
		/// <param name="hitAt">When they last hit it</param>
		/// <param name="now">The time now</param>
		/// <param name="close">Whether that hit was from within PlayerSparReach</param>
		/// <param name="distance">How far from it they are, in meters</param>
		/// <returns>True while it does</returns>
		internal static bool StillSparringPlayer(float hitAt, float now, bool close, float distance)
		{
			return(now - hitAt <= PlayerSparTime && (!close || distance <= PlayerSparReach));
		}

		/// <summary>
		/// Checks whether a village's dummy holds back its next blow - it rests PlayerBlowRest seconds between blows at a
		/// player, and goes at a viking training on it as fast as the game has it
		/// </summary>
		/// <param name="dummy">Who's about to attack</param>
		/// <param name="target">Who it's about to attack, or null</param>
		/// <returns>True when it holds back</returns>
		public static bool HoldsBack(Character dummy, Character target)
		{
			return(target != null && target.IsPlayer() && IsDummy(dummy) && dummy.GetTimeSinceLastAttack() < PlayerBlowRest);
		}

		/// <summary>
		/// Finds where a village's training circle goes as its paths are laid - the open, level ground nearest the farm's
		/// middle, CircleLeast to CircleSearch from it, with room for the whole circle, kept clear of its fire - and its
		/// path from the circle's edge to the nearest of the village's paths, or its fire when it has none, steering
		/// around what the village's paths steer around. The circle is kept clear of everything put up after it
		/// </summary>
		/// <param name="grid">The village's ground, with its paths marked</param>
		/// <param name="farm">Where the farm's generator stands</param>
		/// <param name="fire">Where the village's fire stands or goes</param>
		/// <param name="path">The points of every path the village is laid with</param>
		/// <returns>The site, or null when there's no open ground for it</returns>
		public static Site FindSite(VillagePaths.Grid grid, Vector3 farm, Vector3 fire, List<Vector3> path)
		{
			grid.Mark(new List<VillagePaths.Blocker> { new VillagePaths.Blocker { Center = fire, Radius = FireKeep, Kind = VillagePaths.Kind.Avoid } });
			if (!VillagePaths.FindLevelSpot(grid, farm, CircleRadius, CircleLeast, CircleSearch, out Vector3 spot, out bool _))
			{
				return(null);
			}
			Vector3 toward = fire;
			float nearest = float.MaxValue;
			foreach (Vector3 point in path)
			{
				float distance = Utils.DistanceXZ(point, spot);
				if (distance < nearest)
				{
					nearest = distance;
					toward = point;
				}
			}
			Site site = new Site { Center = spot };
			site.Dummy = DummySpot(spot, toward, out site.Yaw);
			grid.Mark(new List<VillagePaths.Blocker> { new VillagePaths.Blocker { Center = spot, Radius = CircleRadius, Kind = VillagePaths.Kind.Avoid } });
			Vector3 inward = Inward(spot, toward);
			VillagePaths.House from = new VillagePaths.House { Center = spot, HalfSize = CircleRadius, Doors = new List<Vector3> { spot + inward * CircleRadius } };
			site.Leg = grid.FindPath(from, new VillagePaths.House { Center = toward });
			if (site.Leg == null)
			{
				Plugin.Log.LogWarning("Couldn't find a path from the training circle at " + Coords.Of(spot) + " to the rest of the village at " + Coords.Of(farm));
			}
			return(site);
		}

		/// <summary>
		/// Lays a village's training circle where it goes, once the ground is reshaped - flattening its ground and painting
		/// it as path, then putting up its dummy and noting where on the farm's generator
		/// </summary>
		/// <param name="site">Where it goes</param>
		/// <param name="generator">The farm's generator, owned by this client</param>
		/// <param name="farm">Where the generator stands</param>
		public static void Build(Site site, ZDO generator, Vector3 farm)
		{
			VillagePaths.Flatten(site.Center);
			VillagePaths.PaintCircle(site.Center);
			Vector3 at = new Vector3(site.Dummy.x, site.Center.y, site.Dummy.z);
			generator.Set(SpotKey, at);
			generator.Set(YawKey, site.Yaw);
			Character dummy = SpawnDummy(farm, at, site.Yaw);
			Plugin.Log.LogInfo("Laid a training circle at " + Coords.Of(site.Center, "F1") + " in the village at " + Coords.Of(farm) + ((dummy != null) ? ", with its training dummy" : ", but couldn't put up its dummy") + ((site.Leg != null) ? " and a path to the village's paths" : ""));
		}

		/// <summary>
		/// Puts up a village's training dummy, noting the village on it
		/// </summary>
		/// <param name="farm">The village's farm</param>
		/// <param name="at">Where it stands, on the ground</param>
		/// <param name="yaw">Which way it faces, in degrees about the vertical</param>
		/// <returns>The dummy, or null when the game has none</returns>
		private static Character SpawnDummy(Vector3 farm, Vector3 at, float yaw)
		{
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(DummyPrefab) : null);
			if (prefab == null)
			{
				Plugin.Log.LogWarning("Couldn't find the " + DummyPrefab + " prefab for a village's training circle");
				return(null);
			}
			GameObject made = Object.Instantiate(prefab, at + Vector3.up * DummyLift, Quaternion.Euler(0f, yaw, 0f));
			ZNetView view = made.GetComponent<ZNetView>();
			Character dummy = made.GetComponent<Character>();
			if (view == null || view.GetZDO() == null || dummy == null)
			{
				return(null);
			}
			view.GetZDO().Set(VillageKey, farm);
			known[dummy] = true;
			return(dummy);
		}

		/// <summary>
		/// Checks whether a character is a village's training dummy - a T.W.I.G. with a village noted on it. One a player
		/// built stays the game's own, unless they built the village's back (see NotePlaced)
		/// </summary>
		/// <param name="character">The character, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsDummy(Character character)
		{
			if (character == null || character.m_name != DummyName)
			{
				return(false);
			}
			if (known.TryGetValue(character, out bool own))
			{
				return(own);
			}
			ZDO zdo = ((character.m_nview != null) ? character.m_nview.GetZDO() : null);
			if (zdo == null)
			{
				return(false);
			}
			if (known.Count > 64)
			{
				List<Character> gone = new List<Character>();
				foreach (Character other in known.Keys)
				{
					if (other == null)
					{
						gone.Add(other);
					}
				}
				foreach (Character other in gone)
				{
					known.Remove(other);
				}
			}
			own = (zdo.GetPrefab() == DummyHash && zdo.GetVec3(VillageKey, Vector3.zero) != Vector3.zero);
			known[character] = own;
			return(own);
		}

		/// <summary>
		/// The RPC that has the client owning a dummy stop sparring with a viking that's done training on it
		/// </summary>
		private const string StopRpc = "kriona.VikingVillages.DummyStopSparring";

		/// <summary>
		/// Registers the RPC that stops a dummy sparring (see StopSparring) - call it as the world's RPCs are set up
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<ZDOID, ZDOID>(StopRpc, OnStopSparring);
		}

		/// <summary>
		/// Has a village's dummy stop sparring with a viking at once, as the viking stops training on it - forgetting
		/// that the viking hit it and dropping it as the dummy's target, so its next blow or throw can't land on it (see
		/// Spars). It's done on the client that owns the dummy, where its AI runs, asking that client when it's another
		/// </summary>
		/// <param name="dummy">The dummy</param>
		/// <param name="viking">The viking</param>
		public static void StopSparring(Character dummy, Character viking)
		{
			if (dummy == null || viking == null || dummy.m_nview == null || !dummy.m_nview.IsValid())
			{
				return;
			}
			if (dummy.m_nview.IsOwner())
			{
				Forget(dummy, viking.GetZDOID());
			}
			else if (ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.InvokeRoutedRPC(dummy.m_nview.GetZDO().GetOwner(), StopRpc, dummy.GetZDOID(), viking.GetZDOID());
			}
		}

		/// <summary>
		/// Stops a dummy this client owns sparring with a viking, when another client asks (see StopSparring)
		/// </summary>
		/// <param name="sender">The client that asked</param>
		/// <param name="dummyId">The dummy's ZDO</param>
		/// <param name="vikingId">The viking's ZDO</param>
		private static void OnStopSparring(long sender, ZDOID dummyId, ZDOID vikingId)
		{
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(dummyId) : null);
			Character dummy = ((found != null) ? found.GetComponent<Character>() : null);
			if (dummy != null && dummy.m_nview != null && dummy.m_nview.IsOwner())
			{
				Forget(dummy, vikingId);
			}
		}

		/// <summary>
		/// Forgets a viking as one a dummy spars with, and drops it as the dummy's target
		/// </summary>
		/// <param name="dummy">The dummy, owned by this client</param>
		/// <param name="viking">The viking's ZDO</param>
		private static void Forget(Character dummy, ZDOID viking)
		{
			if (hits.TryGetValue(dummy.GetZDOID(), out Dictionary<ZDOID, LastHit> partners))
			{
				partners.Remove(viking);
			}
			MonsterAI ai = dummy.GetBaseAI() as MonsterAI;
			if (ai != null && ai.m_targetCreature != null && ai.m_targetCreature.GetZDOID() == viking)
			{
				ai.m_targetCreature = null;
			}
		}

		/// <summary>
		/// Notes who hit a village's dummy, on the client that owns it, so it spars with them (see Spars), and has it turn
		/// to face them
		/// </summary>
		/// <remarks>
		/// The dummy only swings at someone within 20 degrees of straight ahead, and it only turns while it runs - its
		/// turning speed is 0 otherwise. Its AI only has it run once it has set off along a path after someone out of its
		/// reach, so without this it could never turn to a viking knocked around to its side. It stays where it is, since
		/// its running speed is 0 too
		/// </remarks>
		/// <param name="dummy">The character hit</param>
		/// <param name="attacker">Who hit it, or null</param>
		public static void NoteHit(Character dummy, Character attacker)
		{
			if (attacker == null || !IsDummy(dummy))
			{
				return;
			}
			dummy.SetRun(true);
			ZDOID id = dummy.GetZDOID();
			if (!hits.TryGetValue(id, out Dictionary<ZDOID, LastHit> partners))
			{
				partners = new Dictionary<ZDOID, LastHit>();
				hits[id] = partners;
			}
			partners[attacker.GetZDOID()] = new LastHit { At = Time.time, Close = (Vector3.Distance(dummy.transform.position, attacker.transform.position) <= PlayerSparReach), Viking = !attacker.IsPlayer() };
		}

		/// <summary>
		/// Checks whether someone's last hit on a dummy keeps it awake - a viking's does while the dummy spars with them,
		/// and a player's never does, since the game keeps it awake for players near it
		/// </summary>
		/// <param name="viking">Whether it was a viking's hit</param>
		/// <param name="hitAt">When they last hit it</param>
		/// <param name="now">The time now</param>
		/// <returns>True when it does</returns>
		internal static bool HitKeepsAwake(bool viking, float hitAt, float now)
		{
			return(viking && StillSparring(hitAt, now));
		}

		/// <summary>
		/// Checks whether a village's dummy stays awake for a viking training on it (see HitKeepsAwake), until the viking
		/// is done (see StopSparring) or hasn't hit it for SparTime
		/// </summary>
		/// <remarks>
		/// The game puts a dummy to sleep while no player is within 5 meters of it, dropping its target, so it would
		/// hardly swing at a viking, and never throw at one shooting from farther off
		/// </remarks>
		/// <param name="dummy">The dummy, or any other creature, or null</param>
		/// <returns>True when it does</returns>
		public static bool KeepsAwake(Character dummy)
		{
			if (!IsDummy(dummy) || !hits.TryGetValue(dummy.GetZDOID(), out Dictionary<ZDOID, LastHit> partners))
			{
				return(false);
			}
			foreach (LastHit hit in partners.Values)
			{
				if (HitKeepsAwake(hit.Viking, hit.At, Time.time))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Counts an attack a village's dummy started on a viking training on it, for the test log's totals
		/// </summary>
		/// <param name="dummy">Who attacked</param>
		/// <param name="target">Who it attacked, or null</param>
		public static void CountAttack(Character dummy, Character target)
		{
			if (!TestLog.On || target == null || !IsDummy(dummy) || !target.TryGetComponent(out VillageLife life))
			{
				return;
			}
			Attack attack = ((Humanoid)dummy).m_currentAttack;
			bool thrown = (attack != null && MonsterThreat.IsShot(attack.m_attackType));
			TestLog.Count("Training dummies' attacks on Vikings, by how the Viking trains", (life.SparringWithBow() ? "with a bow" : "hand to hand") + " - " + (thrown ? "thrown" : "swung"));
		}

		/// <summary>
		/// Checks whether a village's dummy spars with someone who hit it lately (see StillSparring and, for a player,
		/// StillSparringPlayer), which makes them its enemy, to swing back at
		/// </summary>
		/// <param name="dummy">The dummy</param>
		/// <param name="other">Who it might spar with</param>
		/// <returns>True when it does</returns>
		public static bool Spars(Character dummy, Character other)
		{
			if (other == null || other.IsDead() || !hits.TryGetValue(dummy.GetZDOID(), out Dictionary<ZDOID, LastHit> partners) || !partners.TryGetValue(other.GetZDOID(), out LastHit hit))
			{
				return(false);
			}
			if (other.IsPlayer())
			{
				return(StillSparringPlayer(hit.At, Time.time, hit.Close, Vector3.Distance(dummy.transform.position, other.transform.position)));
			}
			return(StillSparring(hit.At, Time.time));
		}

		/// <summary>
		/// Checks whether someone can hit a village's dummy - any player, a viking training on it while its swing is
		/// landing (see Striking), and one shooting at it as it trains its archery, whose arrows land after the shot
		/// </summary>
		/// <param name="dummy">The dummy</param>
		/// <param name="attacker">Who'd hit it</param>
		/// <returns>True when they can</returns>
		public static bool Hittable(Character dummy, Character attacker)
		{
			if (attacker == null)
			{
				return(false);
			}
			if (attacker.IsPlayer())
			{
				return(true);
			}
			if (attacker != Striking && !archers.Contains(attacker))
			{
				return(false);
			}
			return(attacker.TryGetComponent(out VillageLife life) && life.SparringPartner() == dummy && (attacker == Striking || life.SparringWithBow()));
		}

		/// <summary>
		/// Checks whether someone's hits leave building pieces whole - a village's dummy swinging or throwing back, and a
		/// viking training on one, whose swings and arrows that miss it would otherwise wear down the floor it stands on,
		/// like the stone floor of a city's barracks yard. Asked on the client the hit comes from, which runs the viking
		/// </summary>
		/// <param name="attacker">Who hit the piece, or null</param>
		/// <returns>True when the piece takes no damage</returns>
		public static bool SparesPieces(Character attacker)
		{
			if (attacker == null)
			{
				return(false);
			}
			if (IsDummy(attacker))
			{
				return(true);
			}
			return(attacker.TryGetComponent(out VillageLife life) && life.SparringPartner() != null);
		}

		/// <summary>
		/// The vikings shooting at a dummy as they train their archery, whose arrows can hit it (see Hittable)
		/// </summary>
		private static readonly HashSet<Character> archers = new HashSet<Character>();

		/// <summary>
		/// Notes a viking starting or stopping shooting at a dummy as it trains its archery
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="shooting">True as it starts, false as it stops</param>
		public static void NoteArcher(Character viking, bool shooting)
		{
			if (viking == null)
			{
				return;
			}
			if (shooting)
			{
				archers.Add(viking);
			}
			else
			{
				archers.Remove(viking);
			}
		}

		/// <summary>
		/// A village's training dummy standing, or null when it's gone, and the spot it was put up at
		/// </summary>
		internal struct Stand
		{
			public Character Dummy;
			public CityMarks.Spot Spot;
		}

		/// <summary>
		/// Lists where a village's training dummies were put up and which way they face - the one of its training circle,
		/// or in a city every one its designs mark, like the barracks' four
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The spots, none for a village without a dummy</returns>
		private static List<CityMarks.Spot> SpotsOf(Village village)
		{
			if (village == null || village.Zdo == null)
			{
				return(new List<CityMarks.Spot>());
			}
			if (village.IsCity())
			{
				return(CityMarks.Dummies(village));
			}
			List<CityMarks.Spot> spots = new List<CityMarks.Spot>();
			Vector3 spot = village.Zdo.GetVec3(SpotKey, Vector3.zero);
			if (spot != Vector3.zero)
			{
				spots.Add(new CityMarks.Spot { Position = spot, Yaw = village.Zdo.GetFloat(YawKey) });
			}
			return(spots);
		}

		/// <summary>
		/// Finds the training dummy standing at each of a village's spots for one - among the loaded ones with the village
		/// noted on them, within DummyReach of the spot (see TrainingSpots.Match)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>A stand for each spot, its dummy null when none stands there</returns>
		private static List<Stand> StandsOf(Village village)
		{
			List<CityMarks.Spot> spots = SpotsOf(village);
			if (spots.Count == 0)
			{
				return(new List<Stand>());
			}
			List<Character> dummies = Character.GetAllCharacters().FindAll((Character character) => IsDummy(character) && !character.IsDead() && Utils.DistanceXZ(character.m_nview.GetZDO().GetVec3(VillageKey, Vector3.zero), village.Farm) < 1f);
			int[] matched = TrainingSpots.Match(spots.ConvertAll((CityMarks.Spot spot) => spot.Position), dummies.ConvertAll((Character dummy) => dummy.transform.position), DummyReach);
			List<Stand> stands = new List<Stand>();
			for (int i = 0; i < spots.Count; i++)
			{
				stands.Add(new Stand { Dummy = ((matched[i] >= 0) ? dummies[matched[i]] : null), Spot = spots[i] });
			}
			return(stands);
		}

		/// <summary>
		/// Lists a village's training dummies that stand
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The dummies with their spots, empty when none stands</returns>
		public static List<Stand> Standing(Village village)
		{
			return(StandsOf(village).FindAll((Stand stand) => stand.Dummy != null));
		}

		/// <summary>
		/// Lists a village's training dummies that are gone and need building back - those whose spot's ground has
		/// finished loading with no dummy of the village's own standing there
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The dummies as pieces to build back, taking the plain wood their recipe does</returns>
		public static List<PieceRecord> Missing(Village village)
		{
			return(StandsOf(village).FindAll((Stand stand) => stand.Dummy == null && VillageRespawn.ZoneSettled(stand.Spot.Position)).ConvertAll((Stand stand) => new PieceRecord { Prefab = DummyHash, Position = stand.Spot.Position, Rotation = Quaternion.Euler(0f, stand.Spot.Yaw, 0f), Wood = Mathf.Max(0, VillageRecords.WoodCost(DummyHash)) }));
		}

		/// <summary>
		/// Checks whether a piece to build back is a village's training dummy (see Missing)
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>True when it is</returns>
		public static bool IsDummyRecord(PieceRecord record)
		{
			return(record.Prefab == DummyHash);
		}

		/// <summary>
		/// Builds a village's training dummy back where it was put up, facing the way it did, with the place effect a
		/// player building one sees
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="record">The dummy (see Missing)</param>
		/// <returns>False when it couldn't be - one stands there already, its ground hasn't finished loading or a ward
		/// covers it</returns>
		public static bool Rebuild(Village village, PieceRecord record)
		{
			List<Stand> stands = StandsOf(village);
			int index = stands.FindIndex((Stand stand) => stand.Dummy == null && Vector3.Distance(stand.Spot.Position, record.Position) <= CityMarks.SameSpot);
			if (index < 0 || !VillageRespawn.ZoneSettled(record.Position) || VillageLife.Warded(record.Position))
			{
				return(false);
			}
			Character dummy = SpawnDummy(village.Farm, record.Position, stands[index].Spot.Yaw);
			if (dummy == null)
			{
				return(false);
			}
			Piece piece = dummy.GetComponent<Piece>();
			if (piece != null)
			{
				piece.m_placeEffect.Create(dummy.transform.position, dummy.transform.rotation, dummy.transform);
			}
			Plugin.Log.LogInfo("A viking built back the training dummy at " + Coords.Of(record.Position, "F1") + " of the village at " + Coords.Of(village.Farm));
			return(true);
		}

		/// <summary>
		/// Makes a T.W.I.G. the local player has just built the village's own, noting the village on it, when it stands
		/// where one of a village's training dummies is gone from (see RebuildGhosts) - so the vikings train on it and
		/// none of them builds a second
		/// </summary>
		/// <param name="at">Where it was built</param>
		public static void NotePlaced(Vector3 at)
		{
			foreach (Village village in Village.Loaded())
			{
				if (!StandsOf(village).Exists((Stand stand) => stand.Dummy == null && Vector3.Distance(stand.Spot.Position, at) <= CityMarks.SameSpot))
				{
					continue;
				}
				// The player's placement ghost is a T.W.I.G. at the same spot too, but without a ZDO
				Character dummy = Character.GetAllCharacters().Find((Character character) => character.m_name == DummyName && character.m_nview != null && character.m_nview.IsValid() && !IsDummy(character) && Vector3.Distance(character.transform.position, at) <= CityMarks.SameSpot);
				if (dummy != null)
				{
					dummy.m_nview.GetZDO().Set(VillageKey, village.Farm);
					known[dummy] = true;
					Plugin.Log.LogInfo("You built back the training dummy at " + Coords.Of(at, "F1") + " of the village at " + Coords.Of(village.Farm));
				}
				return;
			}
		}

		/// <summary>
		/// Forgets the dummies and sparring partners of the world being left
		/// </summary>
		public static void Forget()
		{
			known.Clear();
			hits.Clear();
			archers.Clear();
			Striking = null;
		}
	}
}
