using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_spawncity console command, for trying out cities - saving a city's anchor where the player stands,
	/// with its plaza there, to be built once its ground loads (see CityBuilder) - or with the layout option, only its
	/// buildings, never becoming a village. It refuses a spot whose ground a city couldn't be placed on in a world (see
	/// CitySites.GroundProblem), saying why, unless the confirm option is given - and always one near Hildir's camp or
	/// one of her quests' dungeons (see NearHildir), since building the city would take it away, and one near enough
	/// another city for a player running either to run both (see NearCity)
	/// </summary>
	internal static class CitySpawnCommand
	{
		/// <summary>
		/// The command's name, the option that builds only the city's layout, and the one that builds it on ground a
		/// city wouldn't go on
		/// </summary>
		internal const string Command = "vv_spawncity";
		internal const string LayoutOption = "layout";
		internal const string ConfirmOption = "confirm";

		/// <summary>
		/// The start of the names of Hildir's locations - her camp and the dungeons of her quests - and how far a city's
		/// ground keeps clear of one, past its reach, in meters, as a world's cities keep clear of the locations they keep
		/// (see CitySites.KeptLocations)
		/// </summary>
		private const string HildirPrefix = "Hildir_";
		private const float HildirGap = 30f;

		/// <summary>
		/// The farthest a location reaches from its middle, in meters
		/// </summary>
		private const float MostLocationReach = 64f;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[seed] [layout] [confirm] - starts a city with its plaza where you stand, leveling the ground, digging the moat and building it once all of its ground has loaded - a seed lays it out the same each time, layout builds only its buildings, with no Vikings, village or portal links, and confirm builds it on ground a world's cities wouldn't go on", Run, isCheat: true, optionsFetcher: () => new System.Collections.Generic.List<string> { LayoutOption, ConfirmOption });
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZoneSystem.instance == null || ZNetScene.instance == null || WorldGenerator.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			CityDesigns designs = CityDesigns.Get(CityKind.Plains);
			if (designs == null || designs.Missing != null)
			{
				args.Context.AddString("A city can't be built: " + ((designs == null) ? "the game's prefabs aren't loaded" : designs.Missing));
				return;
			}
			int seed = Random.Range(1, int.MaxValue);
			bool layout = false;
			bool confirmed = false;
			for (int i = 1; i < args.Length; i++)
			{
				if (string.Equals(args[i], LayoutOption, System.StringComparison.OrdinalIgnoreCase))
				{
					layout = true;
				}
				else if (string.Equals(args[i], ConfirmOption, System.StringComparison.OrdinalIgnoreCase))
				{
					confirmed = true;
				}
				else if (!int.TryParse(args[i], out seed))
				{
					args.Context.AddString("The seed has to be a whole number");
					return;
				}
			}
			Vector3 spot = player.transform.position;
			spot.y = ZoneSystem.instance.GetGroundHeight(spot);
			CitySize size = CityBuilder.SizeAt(CityKind.Plains, seed, spot);
			string hildir = NearHildir(spot, size);
			if (hildir != null)
			{
				args.Context.AddString(hildir);
				return;
			}
			string city = NearCity(spot, size);
			if (city != null)
			{
				args.Context.AddString(city);
				return;
			}
			string problem = CitySites.GroundProblem(spot, size);
			if (problem != null && !confirmed)
			{
				args.Context.AddString("A city wouldn't go here: " + problem + ". Add " + ConfirmOption + " to build it anyway");
				return;
			}
			if (CityAnchor.Save(CityKind.Plains, spot, seed, size, layout) == null)
			{
				args.Context.AddString("Couldn't find the city's anchor's prefab");
				return;
			}
			string message = "Started a " + (layout ? "city's layout" : "city") + " at " + Coords.Of(spot) + " with seed " + seed + ((problem != null) ? ", though " + problem : "") + " - it's built once all of its ground has loaded, so stay near its middle";
			Plugin.Log.LogInfo("City: " + message);
			args.Context.AddString(message);
		}

		/// <summary>
		/// Checks whether a city started at a spot would come near one of Hildir's locations - within HildirGap of its
		/// reach - whose creatures and quest the city's clearing would take away. The world's planned locations are
		/// looked through, and the location proxies loaded around the spot, since a client knows only those
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <param name="size">How far the city may reach</param>
		/// <returns>Why a city can't go there, or null when it can</returns>
		internal static string NearHildir(Vector3 spot, CitySize size)
		{
			if (ZoneSystem.instance == null)
			{
				return(null);
			}
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				string found = HildirTooNear(instance.m_location, instance.m_position, spot, size);
				if (found != null)
				{
					return(found);
				}
			}
			GameObject proxy = ZoneSystem.instance.m_locationProxyPrefab;
			if (proxy == null)
			{
				return(null);
			}
			int proxyHash = proxy.name.GetStableHashCode();
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(spot, size.SiteRadius + MostLocationReach + HildirGap, zdos);
			foreach (ZDO zdo in zdos)
			{
				if (zdo.GetPrefab() != proxyHash)
				{
					continue;
				}
				string found = HildirTooNear(ZoneSystem.instance.GetLocation(zdo.GetInt(ZDOVars.s_location)), zdo.GetPosition(), spot, size);
				if (found != null)
				{
					return(found);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a city started at a spot would stand near enough another city, or a city's layout, for a player
		/// running either to run both (see CitySize.RunGap) - on the server every city in the world, on a client those
		/// loaded, since a client knows only those
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <param name="size">How far the city may reach</param>
		/// <returns>Why a city can't go there, or null when it can</returns>
		internal static string NearCity(Vector3 spot, CitySize size)
		{
			if (ZDOMan.instance == null)
			{
				return(null);
			}
			List<ZDO> anchors = CitySites.All();
			int index = 0;
			while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(CityAnchor.LayoutPrefabName, anchors, ref index))
			{
			}
			anchors.Sort((ZDO a, ZDO b) => Utils.DistanceXZ(a.GetPosition(), spot).CompareTo(Utils.DistanceXZ(b.GetPosition(), spot)));
			foreach (ZDO anchor in anchors)
			{
				string found = CityTooNear(anchor.GetPosition(), CityAnchor.IsLayout(anchor.GetPrefab()), spot, CitySize.RunGap(size, CitySize.Of(anchor)));
				if (found != null)
				{
					return(found);
				}
			}
			return(null);
		}

		/// <summary>
		/// Says why a city can't go at a spot near another city, when the two would stand nearer than a gap
		/// </summary>
		/// <param name="other">Where the other city's anchor stands</param>
		/// <param name="layout">Whether the other is only a city's layout</param>
		/// <param name="spot">Where the new city's plaza would stand</param>
		/// <param name="gap">How far apart the two have to be, in meters (see CitySize.RunGap)</param>
		/// <returns>Why a city can't go there, or null when it can</returns>
		internal static string CityTooNear(Vector3 other, bool layout, Vector3 spot, float gap)
		{
			float distance = Utils.DistanceXZ(other, spot);
			if (distance >= gap)
			{
				return(null);
			}
			return("A city can't go here: the " + (layout ? "city's layout" : "city") + " at " + Coords.Of(other) + " is " + distance.ToString("F0") + " meters away, near enough that a player running either city would run both - move at least " + gap.ToString("F0") + " meters from it");
		}

		/// <summary>
		/// Checks whether a location is one of Hildir's, near enough a city's spot for the city to reach it
		/// </summary>
		/// <param name="location">The location, or null</param>
		/// <param name="position">Where it stands</param>
		/// <param name="spot">Where the city's plaza would stand</param>
		/// <param name="size">How far the city may reach</param>
		/// <returns>Why a city can't go there, or null when it can</returns>
		private static string HildirTooNear(ZoneSystem.ZoneLocation location, Vector3 position, Vector3 spot, CitySize size)
		{
			if (location == null || location.m_prefabName == null || !location.m_prefabName.StartsWith(HildirPrefix, System.StringComparison.OrdinalIgnoreCase))
			{
				return(null);
			}
			float least = size.SiteRadius + Mathf.Max(location.m_exteriorRadius, location.m_interiorRadius) + HildirGap;
			float distance = Utils.DistanceXZ(position, spot);
			if (distance >= least)
			{
				return(null);
			}
			return("A city can't go here: Hildir's " + location.m_prefabName + " at " + Coords.Of(position) + " is " + distance.ToString("F0") + " meters away, and building the city would take it away with its creatures - move at least " + least.ToString("F0") + " meters from it");
		}
	}
}
