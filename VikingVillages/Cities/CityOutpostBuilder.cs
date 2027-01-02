using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Builds a city's farm in the Meadows once its ground has loaded (see CityOutpost), in the game that runs the city
	/// and with it the ground around the farm (see WardSimulation) - clearing and leveling it, then putting up its fields'
	/// fences, planting its crops, and putting up the chest for its tools and seeds and the portal to the city
	/// </summary>
	/// <remarks>
	/// Both portals go by the same name, kept on the city's anchor, which no other portal has, so the game joins them
	/// whichever goes up first
	/// </remarks>
	internal static class CityOutpostBuilder
	{
		/// <summary>
		/// The name of both portals, on the city's anchor
		/// </summary>
		public static readonly int TagKey = "kriona.VikingVillages.cityOutpostTag".GetStableHashCode();

		/// <summary>
		/// The chest that holds the farm's tools and seeds, and marks it as the farm's
		/// </summary>
		internal const string ChestPrefab = "piece_chest";

		/// <summary>
		/// What the chest starts with - a cultivator each for the Farmer and the Farm Guard, a scythe, and seeds for each
		/// crop
		/// </summary>
		private static readonly List<CityStock.Entry> Starting = new List<CityStock.Entry>
		{
			new CityStock.Entry { Item = VillageLife.CultivatorPrefab, Count = 2 },
			new CityStock.Entry { Item = VillageLife.ScythePrefab, Count = 1 },
			new CityStock.Entry { Item = "PoteitrSeeds", Count = 50 },
			new CityStock.Entry { Item = "OatSeeds", Count = 50 },
			new CityStock.Entry { Item = "KaleSeeds", Count = 50 }
		};

		/// <summary>
		/// How often the cities' farms are looked at, and how long their ground settles between leveling it and building
		/// on it, in seconds
		/// </summary>
		private const float CheckInterval = 1f;
		private const float GroundSettle = 2f;

		/// <summary>
		/// How far past the farm's ground is cleared of what grows wild, and how far apart its ground is checked for
		/// having loaded, in meters
		/// </summary>
		private const float ClearPast = 2f;
		private const float LoadedStep = 16f;

		/// <summary>
		/// How far a portal can stand from where it's noted and still be it, in meters
		/// </summary>
		private const float PortalMatch = 1f;

		/// <summary>
		/// When each city's farm was leveled, by Time.time, and when the farms are next looked at
		/// </summary>
		private static readonly Dictionary<ZDOID, float> leveledAt = new Dictionary<ZDOID, float>();
		private static float nextCheck;

		/// <summary>
		/// Forgets the farms being built, as the world is left
		/// </summary>
		public static void Forget()
		{
			leveledAt.Clear();
			waitedSince.Clear();
			nextCheck = 0f;
		}

		/// <summary>
		/// Takes the next farm of a loaded city this client owns on to its next stage - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextCheck || ZNetScene.instance == null || ZoneSystem.instance == null || ZDOMan.instance == null || !ServerCheck.Active)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			foreach (Village village in Village.Loaded())
			{
				ZDO anchor = village.Zdo;
				if (anchor == null || !anchor.IsValid() || !village.IsCity() || !anchor.IsOwner() || !CityBuilder.IsBuilt(anchor))
				{
					continue;
				}
				CityOutpost.Stage stage = CityOutpost.StageOf(anchor);
				if ((stage == CityOutpost.Stage.Sited && Level(anchor)) || (stage == CityOutpost.Stage.Leveled && Build(anchor)))
				{
					return;
				}
			}
		}

		/// <summary>
		/// Gets how far apart a crop's plants stand, the way a village's beds space them (see Crops.GrowthOf)
		/// </summary>
		/// <param name="key">The crop's key</param>
		/// <returns>The spacing, in meters, or a meter when the game has no sapling for it</returns>
		internal static float SpacingOf(string key)
		{
			Crops.Growth growth = Crops.GrowthOf(Crops.Find(key));
			return((growth != null) ? growth.Spacing : 1f);
		}

		/// <summary>
		/// Lists what a farm's fields are planted with - each crop's seeds, and the crop itself for one with spots that grow
		/// its seeds
		/// </summary>
		/// <returns>The items' prefab names</returns>
		internal static HashSet<string> Seeds()
		{
			HashSet<string> seeds = new HashSet<string>();
			foreach (CityFarms.FieldSize field in CityOutpost.Fields)
			{
				Crops.Growth growth = Crops.GrowthOf(Crops.Find(field.Crop));
				if (growth == null)
				{
					continue;
				}
				seeds.Add(growth.Cost);
				if (growth.SeedCost != null)
				{
					seeds.Add(growth.SeedCost);
				}
			}
			return(seeds);
		}

		/// <summary>
		/// How long a city's farm is waited for to load before its vikings are counted without those at it, in seconds
		/// </summary>
		private const float ArriveWait = 120f;

		/// <summary>
		/// When each city's farm was first waited for to load, by Time.time
		/// </summary>
		private static readonly Dictionary<ZDOID, float> waitedSince = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Checks whether everyone at a city's farm has loaded, so the city's vikings can be counted - or the farm has been
		/// waited for ArriveWait seconds
		/// </summary>
		/// <param name="anchor">The city's anchor</param>
		/// <returns>True when they have, or the city has no farm built</returns>
		internal static bool Arrived(ZDO anchor)
		{
			if (CityOutpost.StageOf(anchor) != CityOutpost.Stage.Built || Settled(CityOutpost.SiteOf(anchor), CityOutpost.Lay(SpacingOf).Half))
			{
				waitedSince.Remove(anchor.m_uid);
				return(true);
			}
			if (!waitedSince.TryGetValue(anchor.m_uid, out float since))
			{
				since = Time.time;
				waitedSince[anchor.m_uid] = since;
			}
			return(Time.time - since >= ArriveWait);
		}

		/// <summary>
		/// Checks whether everything on a farm's ground has loaded
		/// </summary>
		/// <param name="site">The farm's middle</param>
		/// <param name="half">Half its size</param>
		/// <returns>True when it has</returns>
		private static bool Settled(Vector3 site, Vector2 half)
		{
			for (float x = -half.x; x < half.x + LoadedStep; x += LoadedStep)
			{
				for (float z = -half.y; z < half.y + LoadedStep; z += LoadedStep)
				{
					if (!VillageRespawn.ZoneSettled(CityOutpost.At(site, new Vector2(Mathf.Min(x, half.x), Mathf.Min(z, half.y)))))
					{
						return(false);
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// Clears a farm's ground of what grows and roams there, levels it and tills its fields, noting the height it's
		/// leveled to
		/// </summary>
		/// <param name="anchor">The city's anchor, owned by this client</param>
		/// <returns>False while its ground hasn't loaded</returns>
		private static bool Level(ZDO anchor)
		{
			Vector3 site = CityOutpost.SiteOf(anchor);
			CityOutpost.Layout layout = CityOutpost.Lay(SpacingOf);
			if (!Settled(site, layout.Half))
			{
				return(false);
			}
			StepTimer timer = new StepTimer();
			System.Func<Vector3, bool> inside = (Vector3 at) => Mathf.Abs(at.x - site.x) <= layout.Half.x + ClearPast && Mathf.Abs(at.z - site.z) <= layout.Half.y + ClearPast;
			int cleared = 0;
			HashSet<int> wilds = VillagePaths.WildPrefabs();
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(site, layout.Half.magnitude + ClearPast * 2f, zdos);
			foreach (ZDO zdo in zdos)
			{
				if (zdo.IsValid() && wilds.Contains(zdo.GetPrefab()) && inside(zdo.GetPosition()))
				{
					VillagePaths.RemoveWild(zdo);
					cleared++;
				}
			}
			cleared += VillagePaths.ClearCreatures(inside, null);
			timer.Lap("clearing");
			FarmFields.LeveledPlot ground = new FarmFields.LeveledPlot { Center = site, Half = layout.Half };
			FarmFields.LevelAll(new List<FarmFields.LeveledPlot> { ground });
			site.y = ground.Center.y;
			TerrainBatch.Begin();
			foreach (CityOutpost.Bed bed in layout.Beds)
			{
				FarmFields.Level(CityOutpost.At(site, bed.Center), bed.Yaw, bed.Half, true);
			}
			TerrainBatch.End();
			timer.Lap("leveling and tilling");
			anchor.Set(CityOutpost.SiteKey, site);
			anchor.Set(CityOutpost.StageKey, (int)CityOutpost.Stage.Leveled);
			leveledAt[anchor.m_uid] = Time.time;
			Plugin.Log.LogInfo("City farm: cleared " + cleared + " things off the ground of the farm at " + Coords.Of(site) + " of the city at " + Coords.Of(anchor.GetPosition()) + " and leveled it, taking " + timer.Describe());
			return(true);
		}

		/// <summary>
		/// Builds a farm on its leveled ground - its fields' fences and crops, its chest and its portal - and notes its
		/// fields among the city's
		/// </summary>
		/// <param name="anchor">The city's anchor, owned by this client</param>
		/// <returns>False while its ground hasn't loaded or settled</returns>
		private static bool Build(ZDO anchor)
		{
			Vector3 site = CityOutpost.SiteOf(anchor);
			CityOutpost.Layout layout = CityOutpost.Lay(SpacingOf);
			if ((leveledAt.TryGetValue(anchor.m_uid, out float at) && Time.time < at + GroundSettle) || !Settled(site, layout.Half) || !NameOf(anchor, out string name))
			{
				return(false);
			}
			StepTimer timer = new StepTimer();
			if (anchor.GetInt(CityFields.PlantedDayKey, -1) < 0 && EnvMan.instance != null)
			{
				anchor.Set(CityFields.PlantedDayKey, EnvMan.instance.GetDay());
			}
			int ready = ((EnvMan.instance != null) ? CityFields.ReadyQuarter(EnvMan.instance.GetDay(), anchor.GetInt(CityFields.PlantedDayKey)) : 0);
			int biome = VillageCooking.BiomeAt(site);
			List<CityFarms.FieldRecord> fields = CityOutpost.Records(layout, site);
			int plants = 0;
			for (int i = 0; i < fields.Count; i++)
			{
				FarmFields.BuildFence(fields[i].Center, fields[i].Yaw, layout.Beds[i].Half, FarmFields.FencePrefab, 0f, biome);
				Crops.Crop crop = Crops.Find(fields[i].Crop);
				for (int quarter = 0; quarter < CityFields.Quarters; quarter++)
				{
					foreach (FarmPlots.Spot spot in CityFields.PlantSpots(fields[i], quarter, crop != null && crop.SeedSapling != null))
					{
						CityBuilder.Plant(new CityPlan.Item { Kind = CityPlan.ItemKind.Plant, Prefab = spot.Crop, Seed = spot.Seed, Quarter = CityOutpost.StartsLike(quarter, ready) }, spot.Position);
						plants++;
					}
				}
			}
			timer.Lap("its fields");
			BuildChest(CityOutpost.At(site, layout.Building));
			GameObject portal = PutPortal(CityOutpost.At(site, layout.Portal), PortalRotation(), TagOf(anchor, name), name);
			timer.Lap("its chest and portal");
			anchor.Set(CityFarms.FieldsKey, CityFarms.WriteFields(CityOutpost.WithFarm(CityFarms.ReadFields(anchor.GetByteArray(CityFarms.FieldsKey)), fields)));
			anchor.Set(CityOutpost.StageKey, (int)CityOutpost.Stage.Built);
			Plugin.Log.LogInfo("City farm: built the farm of " + name + " at " + Coords.Of(site) + ", with " + fields.Count + " fields of " + plants + " plants" + ((portal == null) ? " but no portal" : "") + ", taking " + timer.Describe());
			return(true);
		}

		/// <summary>
		/// Gets a city's name, naming it first when it can be
		/// </summary>
		/// <param name="anchor">The city's anchor, owned by this client</param>
		/// <param name="name">Set to the name</param>
		/// <returns>False while it has none</returns>
		internal static bool NameOf(ZDO anchor, out string name)
		{
			VillageNames.TryAutoName(anchor, anchor.GetPosition());
			return(VillageNames.At(anchor, out name, out string _) && name.Length > 0);
		}

		/// <summary>
		/// Gets the name a city's farm's portals go by, picking one no other portal has the first time
		/// </summary>
		/// <param name="anchor">The city's anchor, owned by this client</param>
		/// <param name="city">The city's name</param>
		/// <returns>The name</returns>
		internal static string TagOf(ZDO anchor, string city)
		{
			string tag = anchor.GetString(TagKey);
			if (tag.Length == 0)
			{
				tag = VillagePortals.UniqueTag(city, VillagePortals.PortalTags(null));
				anchor.Set(TagKey, tag);
			}
			return(tag);
		}

		/// <summary>
		/// Puts up the chest for a farm's tools and seeds in the middle of its building's ground, facing its aisle
		/// </summary>
		/// <param name="at">Where it goes</param>
		private static void BuildChest(Vector3 at)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(ChestPrefab);
			if (prefab == null)
			{
				Plugin.Log.LogWarning("City farm: no " + ChestPrefab + " prefab for the farm's chest");
				return;
			}
			GameObject chest = Object.Instantiate(prefab, at, Quaternion.Euler(0f, CityOutpost.PortalYaw + 180f, 0f));
			VillageRecords.MarkBuilt(chest);
			Container container = chest.GetComponent<Container>();
			if (container != null)
			{
				List<CityStock.Entry> entries = new List<CityStock.Entry>(Starting);
				foreach (KeyValuePair<string, int> spare in Spares())
				{
					entries.Add(new CityStock.Entry { Item = spare.Key, Count = spare.Value });
				}
				CityStock.Fill(container, entries);
			}
		}

		/// <summary>
		/// Gets which way a farm's portal faces
		/// </summary>
		/// <returns>The rotation</returns>
		private static Quaternion PortalRotation()
		{
			return(Quaternion.Euler(0f, CityOutpost.PortalYaw, 0f));
		}

		/// <summary>
		/// Lists what the farm's chest keeps to build its portal back with - what a player pays for the portal and its sign
		/// </summary>
		/// <returns>Each item's prefab name and how many</returns>
		internal static List<KeyValuePair<string, int>> Spares()
		{
			return(PieceCosts.Sum(PieceCosts.Of(VillagePortals.WoodPortal), PieceCosts.Of(VillagePortals.SignPrefab)));
		}

		/// <summary>
		/// Checks whether a farm's portal is gone, so it's to be built back
		/// </summary>
		/// <param name="anchor">The city's anchor</param>
		/// <param name="record">Set to the portal, as it's built back</param>
		/// <returns>False while it stands, with no farm built, or before everything where it stood has loaded</returns>
		internal static bool PortalGone(ZDO anchor, out PieceRecord record)
		{
			record = default;
			if (CityOutpost.StageOf(anchor) != CityOutpost.Stage.Built || ZDOMan.instance == null)
			{
				return(false);
			}
			Vector3 at = CityOutpost.At(CityOutpost.SiteOf(anchor), CityOutpost.Lay(SpacingOf).Portal);
			record = new PieceRecord { Prefab = VillagePortals.WoodPortal.GetStableHashCode(), Position = at, Rotation = PortalRotation() };
			return(VillageRespawn.ZoneSettled(at) && !ZDOMan.instance.GetPortalList().Exists((ZDO zdo) => zdo.IsValid() && Utils.DistanceXZ(zdo.GetPosition(), at) <= PortalMatch));
		}

		/// <summary>
		/// Checks whether a piece to build back is a farm's portal (see PortalGone)
		/// </summary>
		/// <param name="anchor">The city's anchor</param>
		/// <param name="record">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool IsPortal(ZDO anchor, PieceRecord record)
		{
			return(record.Prefab == VillagePortals.WoodPortal.GetStableHashCode() && CityOutpost.IsAt(CityOutpost.SiteOf(anchor), record.Position));
		}

		/// <summary>
		/// Gets what it takes to build a farm's portal back - with its sign's price when that's gone too
		/// </summary>
		/// <param name="record">The portal (see PortalGone)</param>
		/// <returns>Each item's prefab name and how many</returns>
		internal static List<KeyValuePair<string, int>> PortalNeeds(PieceRecord record)
		{
			bool sign = VillagePortals.HasSign(VillagePortals.WoodPortal, record.Position + Vector3.down * VillagePortals.PortalSink, record.Rotation);
			return(sign ? PieceCosts.Of(VillagePortals.WoodPortal) : Spares());
		}

		/// <summary>
		/// Builds a farm's portal back under its name, so the game joins it to the city's again, with its sign when that's
		/// gone too
		/// </summary>
		/// <param name="anchor">The city's anchor</param>
		/// <returns>False when it still stands or an active ward covers it</returns>
		internal static bool RebuildPortal(ZDO anchor)
		{
			string tag = anchor.GetString(TagKey);
			if (tag.Length == 0 || !PortalGone(anchor, out PieceRecord record) || VillageLife.Warded(record.Position))
			{
				return(false);
			}
			VillageNames.At(anchor, out string name, out string _);
			GameObject portal = PutPortal(record.Position, record.Rotation, tag, name);
			if (portal == null)
			{
				return(false);
			}
			WearNTear wear = portal.GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.OnPlaced();
			}
			ReinforcedGrausten.PlaceEffect(portal)?.Create(portal.transform.position, record.Rotation, portal.transform);
			Plugin.Log.LogInfo("City farm: the portal of the farm of " + name + " is built back at " + Coords.Of(record.Position));
			return(true);
		}

		/// <summary>
		/// Puts up one of a farm's portals with its sign
		/// </summary>
		/// <param name="at">Where it goes, on the ground</param>
		/// <param name="rotation">Which way it faces</param>
		/// <param name="tag">Its name</param>
		/// <param name="sign">What its sign says</param>
		/// <returns>The portal, or null when the game has no such prefab</returns>
		internal static GameObject PutPortal(Vector3 at, Quaternion rotation, string tag, string sign)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(VillagePortals.WoodPortal);
			if (prefab == null)
			{
				return(null);
			}
			GameObject portal = Object.Instantiate(prefab, at + Vector3.down * VillagePortals.PortalSink, rotation);
			VillageRecords.MarkBuilt(portal);
			ZNetView view = portal.GetComponent<ZNetView>();
			if (view != null && view.GetZDO() != null)
			{
				view.GetZDO().Set(ZDOVars.s_tag, tag);
			}
			if (!VillagePortals.HasSign(portal, VillagePortals.WoodPortal))
			{
				VillagePortals.PutSign(portal, VillagePortals.WoodPortal, sign, out Vector3 _);
			}
			return(portal);
		}

		/// <summary>
		/// Gets what the sign on a city's portal to its farm says
		/// </summary>
		/// <param name="city">The city's name</param>
		/// <returns>The text</returns>
		internal static string SignFor(string city)
		{
			return(city + " Outpost");
		}

		/// <summary>
		/// Finds a loaded portal between a city and its farm that leads to the other
		/// </summary>
		/// <param name="anchor">The city's anchor</param>
		/// <param name="atFarm">True for the one at the farm, false for the one in the city</param>
		/// <returns>The portal, or null when it's gone, not loaded or leads nowhere</returns>
		internal static TeleportWorld Portal(ZDO anchor, bool atFarm)
		{
			Vector3 at = (atFarm ? CityOutpost.At(CityOutpost.SiteOf(anchor), CityOutpost.Lay(SpacingOf).Portal) : anchor.GetVec3(CityOutpost.CityPortalKey, Vector3.zero));
			if (at == Vector3.zero || ZNetScene.instance == null || ZDOMan.instance == null)
			{
				return(null);
			}
			foreach (ZDO zdo in ZDOMan.instance.GetPortalList())
			{
				if (Utils.DistanceXZ(zdo.GetPosition(), at) > PortalMatch)
				{
					continue;
				}
				ZNetView view = ZNetScene.instance.FindInstance(zdo);
				TeleportWorld portal = ((view != null) ? view.GetComponent<TeleportWorld>() : null);
				if (portal != null && portal.HaveTarget())
				{
					return(portal);
				}
			}
			return(null);
		}
	}
}
