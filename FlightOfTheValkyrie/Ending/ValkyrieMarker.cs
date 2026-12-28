using BepInEx.Configuration;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Marks where the valkyrie from the end of the game is on every player's map (see ValkyrieEnding), with her portrait
	/// in her color, except while they ride her
	/// </summary>
	/// <remarks>
	/// A client only has the ZDOs of the places it's been near, so the server, which has them all, tells every client
	/// where she is as she moves. A client asks the server for it as it joins, and one with her loaded goes by where it
	/// sees her. The marker is never saved with the player's map
	/// </remarks>
	internal static class ValkyrieMarker
	{
		/// <summary>
		/// The setting's name, which each player keeps their own value of (see ConfigSync)
		/// </summary>
		public const string SettingName = "MapMarker";

		/// <summary>
		/// The routed RPCs that tell clients where she is, with a package of a sighting, that ask the server for it, and
		/// that tell the server which ZDO is hers as she's spawned
		/// </summary>
		private const string SeenRpc = Plugin.PluginGuid + ".EndingSeen";
		private const string AskRpc = Plugin.PluginGuid + ".EndingAsk";
		private const string SpawnedRpc = Plugin.PluginGuid + ".EndingSpawned";

		/// <summary>
		/// Seconds between the server's looks at where she is, as often as the game sends where players are, and between a
		/// client's asks for it until the server answers
		/// </summary>
		private const float LookInterval = 2f;
		private const float AskInterval = 10f;

		private static ConfigEntry<bool> enabled;

		/// <summary>
		/// Her ZDO and when she's next looked at, on the server
		/// </summary>
		private static ZDOID followed = ZDOID.None;
		private static float nextLook;

		/// <summary>
		/// Where she was last seen, or null when there's no such valkyrie, and on a client, whether the server has told it
		/// yet and when it next asks
		/// </summary>
		private static ValkyrieSighting seen;
		private static bool received;
		private static float nextAsk;

		/// <summary>
		/// Her marker, or null while it isn't shown, and the color it shows her in
		/// </summary>
		private static Minimap.PinData pin;
		private static int pinColor;

		/// <summary>
		/// Binds the setting
		/// </summary>
		/// <param name="config">The plugin's config</param>
		public static void Init(ConfigFile config)
		{
			enabled = config.Bind("Map", SettingName, true, "Shows where the valkyrie from the end of the game is on the map");
		}

		/// <summary>
		/// Listens for where she is, for clients asking and for her being spawned in a world, once its routed RPC is up
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance?.Register<ZPackage>(SeenRpc, OnSeen);
			ZRoutedRpc.instance?.Register(AskRpc, OnAsk);
			ZRoutedRpc.instance?.Register<ZDOID>(SpawnedRpc, OnSpawned);
		}

		/// <summary>
		/// Has the server follow her by her ZDO
		/// </summary>
		/// <param name="id">Her ZDO</param>
		public static void Follow(ZDOID id)
		{
			followed = id;
		}

		/// <summary>
		/// Tells the server which ZDO is hers, on the client that spawned her
		/// </summary>
		/// <param name="id">Her ZDO</param>
		public static void Tell(ZDOID id)
		{
			ZRoutedRpc.instance?.InvokeRoutedRPC(SpawnedRpc, id);
		}

		/// <summary>
		/// Forgets her when leaving a world
		/// </summary>
		public static void Forget()
		{
			Hide();
			followed = ZDOID.None;
			seen = null;
			received = false;
			nextLook = 0f;
			nextAsk = 0f;
		}

		/// <summary>
		/// Looks at where she is on the server, or asks the server for it on a client that hasn't been told, and keeps up
		/// her marker - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (ZNet.instance == null || ZDOMan.instance == null || ZRoutedRpc.instance == null || !ServerCheck.Active)
			{
				return;
			}
			if (ZNet.instance.IsServer())
			{
				if (Time.time >= nextLook)
				{
					nextLook = Time.time + LookInterval;
					Look();
				}
			}
			else if (!received && Time.time >= nextAsk)
			{
				nextAsk = Time.time + AskInterval;
				ZRoutedRpc.instance.InvokeRoutedRPC(AskRpc);
			}
			Show();
		}

		/// <summary>
		/// Takes her marker off the map
		/// </summary>
		public static void Hide()
		{
			if (pin != null && Minimap.instance != null)
			{
				Minimap.instance.RemovePin(pin);
			}
			pin = null;
		}

		/// <summary>
		/// Looks at where she is on the server, and tells every client when that's changed
		/// </summary>
		private static void Look()
		{
			ZDO zdo = (followed.IsNone() ? null : ZDOMan.instance.GetZDO(followed));
			ValkyrieSighting sighting = null;
			if (zdo != null && zdo.IsValid())
			{
				sighting = new ValkyrieSighting();
				sighting.Id = zdo.m_uid;
				sighting.Position = zdo.GetPosition();
				sighting.Color = ValkyrieColor.OwnColor(zdo);
				sighting.AddedColor = ValkyrieColor.AddedColor(zdo);
				sighting.Name = zdo.GetString(ValkyrieTalk.NameKey);
				sighting.Known = KnownPlayers.Read(zdo.GetByteArray(ValkyrieTalk.KnownKey));
			}
			if (ValkyrieSighting.Same(sighting, seen))
			{
				return;
			}
			seen = sighting;
			Send(ZRoutedRpc.Everybody);
		}

		/// <summary>
		/// Tells clients where she is, from the server
		/// </summary>
		/// <param name="target">The peer to tell, or ZRoutedRpc.Everybody</param>
		private static void Send(long target)
		{
			ZPackage pkg = new ZPackage();
			ValkyrieSighting.Write(pkg, seen);
			ZRoutedRpc.instance.InvokeRoutedRPC(target, SeenRpc, pkg);
		}

		/// <summary>
		/// Notes where the server says she is, on a client
		/// </summary>
		/// <param name="sender">The peer that sent it</param>
		/// <param name="pkg">The sighting</param>
		private static void OnSeen(long sender, ZPackage pkg)
		{
			if (ZNet.instance == null || ZNet.instance.IsServer() || sender != ZRoutedRpc.instance.GetServerPeerID())
			{
				return;
			}
			seen = ValkyrieSighting.Read(pkg);
			received = true;
		}

		/// <summary>
		/// Answers a client that asks where she is, on the server
		/// </summary>
		/// <param name="sender">The client</param>
		private static void OnAsk(long sender)
		{
			if (ZNet.instance != null && ZNet.instance.IsServer())
			{
				Send(sender);
			}
		}

		/// <summary>
		/// Follows her once a client has spawned her, on the server
		/// </summary>
		/// <param name="sender">The client</param>
		/// <param name="id">Her ZDO, which may arrive after this</param>
		private static void OnSpawned(long sender, ZDOID id)
		{
			if (ZNet.instance != null && ZNet.instance.IsServer())
			{
				Follow(id);
			}
		}

		/// <summary>
		/// Puts her marker on the local player's map, moves it to where she is, or takes it off when it isn't wanted
		/// </summary>
		private static void Show()
		{
			Minimap map = Minimap.instance;
			// The game clears every marker as it loads the player's map, and each world has its own map
			if (pin != null && (map == null || !map.m_pins.Contains(pin)))
			{
				pin = null;
			}
			Player player = Player.m_localPlayer;
			if (map == null)
			{
				return;
			}
			if (seen == null || player == null || !enabled.Value || Rides(player))
			{
				Hide();
				return;
			}
			string label = seen.Label(player.GetPlayerID());
			int color = ValkyrieColors.Resolve(seen.Color, seen.AddedColor, ValkyrieColors.Added);
			if (pin != null && (pin.m_name != label || pinColor != color))
			{
				Hide();
			}
			GameObject loaded = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(seen.Id) : null);
			Vector3 spot = ((loaded != null) ? loaded.transform.position : seen.Position);
			if (pin == null)
			{
				Add(map, spot, label, color);
				return;
			}
			Vector3 next = ((loaded != null) ? spot : ValkyrieSighting.Glide(pin.m_pos, spot, Time.deltaTime));
			if (next != pin.m_pos)
			{
				pin.m_pos = next;
				map.m_pinUpdateRequired = true;
			}
		}

		/// <summary>
		/// Adds her marker to the map, with one of the game's icons when her portrait couldn't be taken
		/// </summary>
		/// <param name="map">The map</param>
		/// <param name="spot">Where she is</param>
		/// <param name="label">The name it shows</param>
		/// <param name="color">Her color's index, or -1 when she has none yet</param>
		private static void Add(Minimap map, Vector3 spot, string label, int color)
		{
			Sprite portrait = ValkyrieIcon.Get(color);
			pin = map.AddPin(spot, Minimap.PinType.None, label, false, false);
			pin.m_icon = ((portrait != null) ? portrait : map.GetSprite(Minimap.PinType.Icon3));
			pin.m_doubleSize = portrait != null;
			pinColor = color;
		}

		/// <summary>
		/// Checks whether a player rides her, where her marker would cover their own
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when they do</returns>
		private static bool Rides(Player player)
		{
			return(player.m_doodadController is Sadle saddle && saddle.IsValid() && ValkyrieEnding.Is(saddle.m_character));
		}
	}
}
