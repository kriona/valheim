using System;
using System.Collections;
using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Valheim.UI;

namespace VikingVillages
{
	/// <summary>
	/// A player's yawn, stretch, handshake and kiss, typed in chat as /yawn, /stretch, /shake and /kiss like the game's
	/// own emotes - listed with them in chat and on the emote wheel, with icons of their own there. The yawn, stretch and
	/// kiss are the same a PC viking does (see YawnPose, StretchPose and KissPose), and the handshake the same a viking
	/// leads (see HandshakePose), seen by every client with the mod. Vikings that see a yawn may catch it (see
	/// PlayerEmotes), and a handshake or kiss is aimed at someone, who has to agree to it (see PartnerEmotes). It sits on
	/// every player, keeping when each started in the player's ZDO, and bends them onto the bones once the animator has
	/// run, putting them back at the end of the frame
	/// </summary>
	[DefaultExecutionOrder(10000)]
	internal class PlayerPoses : MonoBehaviour
	{
		/// <summary>
		/// The commands, and the emotes the vikings that see them are sent
		/// </summary>
		public const string YawnCommand = "yawn";
		public const string StretchCommand = "stretch";
		public const string ShakeCommand = "shake";
		public const string KissCommand = "kiss";

		/// <summary>
		/// On a player, when their yawn and their stretch started in ZNet time ticks, or 0
		/// </summary>
		private static readonly int YawnKey = "kriona.VikingVillages.playerYawn".GetStableHashCode();
		private static readonly int StretchKey = "kriona.VikingVillages.playerStretch".GetStableHashCode();

		/// <summary>
		/// On a player, when their kiss started in ZNet time ticks, or 0, and who they kiss
		/// </summary>
		private static readonly int KissKey = "kriona.VikingVillages.playerKiss".GetStableHashCode();
		private static readonly KeyValuePair<int, int> KissPartnerKey = ZDO.GetHashZDOID("kriona.VikingVillages.playerKissPartner");

		/// <summary>
		/// The player's emote they can yawn through - sitting on the floor
		/// </summary>
		private const string SitEmote = "sit";

		/// <summary>
		/// How the chat's list of the game's emotes starts, which the commands are added to the end of
		/// </summary>
		private const string EmoteListStart = "Emotes: ";

		/// <summary>
		/// What's added to the end of the chat's list of the game's emotes
		/// </summary>
		private const string EmoteListAdded = ", " + YawnCommand + ", " + StretchCommand + ", " + ShakeCommand + ", " + KissCommand;

		/// <summary>
		/// The icons of the yawn, the stretch, the handshake and the kiss on the emote wheel, carried in the DLL (see
		/// VikingVillages.csproj)
		/// </summary>
		private const string YawnIcon = "Emotes/Icons/yawn.png";
		private const string StretchIcon = "Emotes/Icons/stretch.png";
		private const string ShakeIcon = "Emotes/Icons/shake.png";
		private const string KissIcon = "Emotes/Icons/kiss.png";

		/// <summary>
		/// The sprites made from the icons, by their name in the DLL - kept from one world to the next
		/// </summary>
		private static readonly Dictionary<string, Sprite> wheelIcons = new Dictionary<string, Sprite>();

		/// <summary>
		/// The smallest and largest font size a name written in place of an icon on the emote wheel shrinks or grows
		/// between to fit
		/// </summary>
		private const float WheelLabelSizeMin = 10f;
		private const float WheelLabelSizeMax = 28f;

		/// <summary>
		/// The player's animator float for how fast they walk forward
		/// </summary>
		private const string ForwardSpeed = "forward_speed";

		private Player player;
		private ZNetView nview;

		/// <summary>
		/// The bones the poses bend, or null where the player isn't drawn or their skeleton has no spine
		/// </summary>
		private PoseBones bones;

		/// <summary>
		/// The yawn, stretch and kiss this client is playing
		/// </summary>
		private readonly YawnPose yawn = new YawnPose();
		private readonly StretchPose stretch = new StretchPose();
		private readonly KissPose kiss = new KissPose();

		/// <summary>
		/// Who the player kisses, or null when this client doesn't have them loaded, and whether this player shows the
		/// pair's heart (see KissPose.ShowsHeart)
		/// </summary>
		private Transform kissPartner;
		private bool kissHeart;

		/// <summary>
		/// Adds the commands to the console and chat
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(YawnCommand, "emote: " + YawnCommand, RunYawn);
			new Terminal.ConsoleCommand(StretchCommand, "emote: " + StretchCommand, RunStretch);
			new Terminal.ConsoleCommand(ShakeCommand, "emote: " + ShakeCommand, RunShake);
			new Terminal.ConsoleCommand(KissCommand, "emote: " + KissCommand, RunKiss);
		}

		/// <summary>
		/// Runs the shake command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void RunShake(Terminal.ConsoleEventArgs args)
		{
			Run((Player player) => PartnerEmotes.Start(player, ShakeCommand));
		}

		/// <summary>
		/// Runs the kiss command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void RunKiss(Terminal.ConsoleEventArgs args)
		{
			Run((Player player) => PartnerEmotes.Start(player, KissCommand));
		}

		/// <summary>
		/// Runs the yawn command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void RunYawn(Terminal.ConsoleEventArgs args)
		{
			Run(StartYawn);
		}

		/// <summary>
		/// Runs the stretch command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void RunStretch(Terminal.ConsoleEventArgs args)
		{
			Run(StartStretch);
		}

		/// <summary>
		/// Does an emote as the local player, when there is one and the mod is on
		/// </summary>
		/// <param name="start">What starts it</param>
		/// <returns>True, so the emote wheel takes it as used</returns>
		private static bool Run(Func<Player, bool> start)
		{
			if (Player.m_localPlayer != null && ModSwitch.IsOn)
			{
				start(Player.m_localPlayer);
			}
			return(true);
		}

		/// <summary>
		/// Gives a player their poses and the handshake they lead (see HandshakePose), when they don't have them yet
		/// </summary>
		/// <param name="player">The player</param>
		public static void AddTo(Player player)
		{
			if (player == null)
			{
				return;
			}
			if (player.GetComponent<PlayerPoses>() == null)
			{
				player.gameObject.AddComponent<PlayerPoses>();
			}
			if (player.GetComponent<HandshakePose>() == null)
			{
				player.gameObject.AddComponent<HandshakePose>();
			}
		}

		/// <summary>
		/// Gives every player loaded their poses and lists the emotes in the chat again, for when the mod is turned on, as
		/// what loaded while it was off has neither
		/// </summary>
		public static void AddToLoaded()
		{
			foreach (Player player in Player.GetAllPlayers())
			{
				AddTo(player);
			}
			if (Chat.instance != null)
			{
				AddToEmoteList(Chat.instance);
			}
		}

		/// <summary>
		/// Takes the poses and the handshake off every player loaded, stopping a yawn, stretch, handshake or kiss, and the
		/// emotes out of the chat's list, for when the mod is turned off
		/// </summary>
		public static void RemoveFromLoaded()
		{
			foreach (Player player in Player.GetAllPlayers())
			{
				PlayerPoses poses = ((player != null) ? player.GetComponent<PlayerPoses>() : null);
				if (poses != null)
				{
					Destroy(poses);
				}
				HandshakePose handshake = ((player != null) ? player.GetComponent<HandshakePose>() : null);
				if (handshake != null)
				{
					Destroy(handshake);
				}
			}
			Chat chat = Chat.instance;
			if (chat == null)
			{
				return;
			}
			List<string> lines = chat.m_chatBuffer;
			for (int i = lines.Count - 1; i >= 0; i--)
			{
				if (lines[i].StartsWith(EmoteListStart) && lines[i].EndsWith(EmoteListAdded))
				{
					lines[i] = lines[i].Substring(0, lines[i].Length - EmoteListAdded.Length);
					chat.UpdateChat();
					return;
				}
			}
		}

		/// <summary>
		/// Adds the commands to the end of the list of the game's emotes the chat shows as it opens
		/// </summary>
		/// <param name="chat">The chat</param>
		public static void AddToEmoteList(Chat chat)
		{
			List<string> lines = chat.m_chatBuffer;
			for (int i = lines.Count - 1; i >= 0; i--)
			{
				if (lines[i].StartsWith(EmoteListStart))
				{
					if (!lines[i].EndsWith(EmoteListAdded))
					{
						lines[i] = lines[i] + EmoteListAdded;
						chat.UpdateChat();
					}
					return;
				}
			}
		}

		/// <summary>
		/// Adds the yawn, the stretch, the handshake and the kiss to the end of the emote wheel, with their icons
		/// </summary>
		/// <param name="elements">The wheel's emotes</param>
		/// <returns>The same list, with them added</returns>
		public static List<RadialMenuElement> AddToWheel(List<RadialMenuElement> elements)
		{
			EmoteElement template = ((RadialData.SO != null) ? RadialData.SO.EmoteElement : null);
			if (elements == null || template == null)
			{
				return(elements);
			}
			elements.Add(WheelElement(template, "Yawn", YawnIcon, () => Run(StartYawn)));
			elements.Add(WheelElement(template, "Stretch", StretchIcon, () => Run(StartStretch)));
			elements.Add(WheelElement(template, "Shake Hands", ShakeIcon, () => Run((Player player) => PartnerEmotes.Start(player, ShakeCommand))));
			elements.Add(WheelElement(template, "Kiss", KissIcon, () => Run((Player player) => PartnerEmotes.Start(player, KissCommand))));
			return(elements);
		}

		/// <summary>
		/// Makes a place on the emote wheel for one of the mod's emotes, with its icon - or its name written where the
		/// icon would be when the icon can't be read
		/// </summary>
		/// <param name="template">The wheel's emote element</param>
		/// <param name="name">The emote's name</param>
		/// <param name="iconName">The icon's name in the DLL</param>
		/// <param name="use">What choosing it does</param>
		/// <returns>The place</returns>
		private static EmoteElement WheelElement(EmoteElement template, string name, string iconName, Func<bool> use)
		{
			EmoteElement element = UnityEngine.Object.Instantiate(template);
			Sprite icon = WheelIcon(iconName);
			// An emote past the game's last is an empty slot, which the name and use are set on, and which shows the icon
			// it's given
			element.Init(new EmoteDataMapping { Emote = Emotes.Count, Sprite = icon });
			element.Name = name;
			element.Interact = use;
			if (icon == null)
			{
				AddWheelLabel(element, name);
			}
			return(element);
		}

		/// <summary>
		/// Gets the sprite of an icon carried in the DLL, making it the first time - with mipmaps, so it stays smooth
		/// drawn as small as the wheel draws it, and kept from being unloaded with the world's unused assets
		/// </summary>
		/// <param name="iconName">The icon's name in the DLL</param>
		/// <returns>The sprite, or null when the icon is missing or can't be read</returns>
		private static Sprite WheelIcon(string iconName)
		{
			if (wheelIcons.TryGetValue(iconName, out Sprite known) && known != null)
			{
				return(known);
			}
			byte[] data;
			using (System.IO.Stream stream = typeof(Plugin).Assembly.GetManifestResourceStream(iconName))
			{
				if (stream == null)
				{
					Plugin.Log.LogWarning("Emote wheel: no icon " + iconName + " in the DLL");
					return(null);
				}
				data = new byte[stream.Length];
				int read = 0;
				while (read < data.Length)
				{
					int got = stream.Read(data, read, data.Length - read);
					if (got <= 0)
					{
						break;
					}
					read += got;
				}
			}
			Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
			if (!texture.LoadImage(data))
			{
				UnityEngine.Object.Destroy(texture);
				Plugin.Log.LogWarning("Emote wheel: can't read the icon " + iconName);
				return(null);
			}
			texture.name = iconName;
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
			Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
			sprite.name = iconName;
			sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
			wheelIcons[iconName] = sprite;
			return(sprite);
		}

		/// <summary>
		/// Writes an emote's name where its icon would be on the emote wheel, in the HUD's font, sized to fit the icon's
		/// space
		/// </summary>
		/// <param name="element">The emote's place on the wheel</param>
		/// <param name="name">The emote's name</param>
		private static void AddWheelLabel(EmoteElement element, string name)
		{
			Image icon = element.m_icon;
			if (icon == null || icon.transform.parent == null)
			{
				return;
			}
			RectTransform iconRect = icon.rectTransform;
			GameObject labelObject = new GameObject(name + "Label", typeof(RectTransform));
			labelObject.transform.SetParent(iconRect.parent, false);
			labelObject.transform.SetSiblingIndex(iconRect.GetSiblingIndex() + 1);
			TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
			TextMeshProUGUI template = ((Hud.instance != null) ? Hud.instance.m_hoverName : null);
			if (template != null)
			{
				label.font = template.font;
				label.fontSharedMaterial = template.fontSharedMaterial;
			}
			label.text = name;
			label.color = Color.white;
			label.enableAutoSizing = true;
			label.fontSizeMin = WheelLabelSizeMin;
			label.fontSizeMax = WheelLabelSizeMax;
			label.alignment = TextAlignmentOptions.Center;
			label.textWrappingMode = TextWrappingModes.NoWrap;
			label.raycastTarget = false;
			RectTransform labelRect = label.rectTransform;
			labelRect.anchorMin = iconRect.anchorMin;
			labelRect.anchorMax = iconRect.anchorMax;
			labelRect.pivot = iconRect.pivot;
			labelRect.anchoredPosition = iconRect.anchoredPosition;
			labelRect.sizeDelta = iconRect.sizeDelta;
			labelRect.localRotation = iconRect.localRotation;
			labelRect.localScale = iconRect.localScale;
		}

		/// <summary>
		/// Checks whether the local player can start one of the mod's emotes - alive, not attacking, drawing a bow,
		/// staggering, swimming or in bed
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>True when they can</returns>
		private static bool CanEmote(Player player)
		{
			return(player.m_nview != null && player.m_nview.IsValid() && !player.IsDead() && !player.InAttack() && !player.IsDrawingBow() && !player.IsStaggering() && !player.IsSwimming() && !player.InBed());
		}

		/// <summary>
		/// Starts the local player's yawn - when they can emote (see CanEmote) and aren't still finishing a yawn -
		/// ending any emote but sitting on the floor, which they yawn from
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>True when it started</returns>
		public static bool StartYawn(Player player)
		{
			if (!CanEmote(player))
			{
				return(false);
			}
			ZDO zdo = player.m_nview.GetZDO();
			long now = NetTime.Now();
			if (YawnPose.Going(zdo.GetLong(YawnKey), now))
			{
				return(false);
			}
			string emote = zdo.GetString(ZDOVars.s_emote);
			if (emote != "" && emote != SitEmote)
			{
				player.StopEmote();
			}
			zdo.Set(YawnKey, now);
			PlayerEmotes.OnEmote(player, YawnCommand);
			return(true);
		}

		/// <summary>
		/// Starts the local player's stretch - when they can emote (see CanEmote), aren't sitting in a chair or at a
		/// ship's helm and aren't still finishing a stretch - ending any emote, so one sitting on the floor stands up to
		/// stretch
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>True when it started</returns>
		public static bool StartStretch(Player player)
		{
			if (!CanEmote(player) || player.IsAttached() || player.IsAttachedToShip())
			{
				return(false);
			}
			ZDO zdo = player.m_nview.GetZDO();
			long now = NetTime.Now();
			if (StretchPose.Going(zdo.GetLong(StretchKey), now))
			{
				return(false);
			}
			player.StopEmote();
			zdo.Set(StretchKey, now);
			PlayerEmotes.OnEmote(player, StretchCommand);
			return(true);
		}

		/// <summary>
		/// Starts the local player's kiss, leaning in to someone standing facing them - when they can emote (see
		/// CanEmote), aren't sitting in a chair or at a ship's helm and aren't still finishing a kiss - ending any emote,
		/// yawn or stretch, which would take the head and arms
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="partner">Who they kiss</param>
		/// <returns>True when it started</returns>
		public static bool StartKiss(Player player, Character partner)
		{
			if (!CanEmote(player) || player.IsAttached() || player.IsAttachedToShip() || partner == null || partner.m_nview == null || !partner.m_nview.IsValid())
			{
				return(false);
			}
			ZDO zdo = player.m_nview.GetZDO();
			long now = NetTime.Now();
			if (KissPose.Going(zdo.GetLong(KissKey), now))
			{
				return(false);
			}
			player.StopEmote();
			EndYawnAndStretch(player);
			zdo.Set(KissPartnerKey, partner.m_nview.GetZDO().m_uid);
			zdo.Set(KissKey, now);
			return(true);
		}

		/// <summary>
		/// Ends the local player's yawn and stretch on every client, for a handshake or kiss, which takes the head and arms
		/// </summary>
		/// <param name="player">The local player</param>
		public static void EndYawnAndStretch(Player player)
		{
			if (player == null || player.m_nview == null || !player.m_nview.IsValid() || !player.m_nview.IsOwner())
			{
				return;
			}
			ZDO zdo = player.m_nview.GetZDO();
			if (zdo.GetLong(YawnKey) != 0L)
			{
				zdo.Set(YawnKey, 0L);
			}
			if (zdo.GetLong(StretchKey) != 0L)
			{
				zdo.Set(StretchKey, 0L);
			}
		}

		/// <summary>
		/// Finds the player's parts
		/// </summary>
		private void Awake()
		{
			player = GetComponent<Player>();
			nview = GetComponent<ZNetView>();
		}

		/// <summary>
		/// Finds the bones, and starts putting them back at the end of each frame, except on a dedicated server
		/// </summary>
		private void Start()
		{
			if (player == null || player.m_animator == null || (ZNet.instance != null && ZNet.instance.IsDedicated()))
			{
				return;
			}
			bones = PoseBones.Find(player.m_animator, transform);
			if (bones != null)
			{
				StartCoroutine(PutBack());
			}
		}

		/// <summary>
		/// Starts a yawn, stretch or kiss written to the player's ZDO, finding who a kiss is with
		/// </summary>
		private void Update()
		{
			if (bones != null && nview != null && nview.IsValid())
			{
				ZDO zdo = nview.GetZDO();
				yawn.Notice(zdo.GetLong(YawnKey));
				stretch.Notice(zdo.GetLong(StretchKey));
				if (kiss.Notice(zdo.GetLong(KissKey)))
				{
					ZDOID partner = zdo.GetZDOID(KissPartnerKey);
					GameObject found = ((partner != ZDOID.None && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(partner) : null);
					kissPartner = ((found != null) ? found.transform : null);
					kissHeart = KissPose.ShowsHeart(zdo.m_uid, partner);
				}
			}
		}

		/// <summary>
		/// Bends the stretch, the kiss and the yawn onto the bones, on top of the pose the animator gave them this frame -
		/// the yawn last, so its hand finds the mouth. Each is cut short when the player dies, attacks, staggers or swims,
		/// the yawn and the kiss when they lie down, the stretch when they walk off or sit, and the kiss when they walk off
		/// </summary>
		private void LateUpdate()
		{
			if (bones == null)
			{
				return;
			}
			bool free = (!player.IsDead() && !player.InAttack() && !player.IsStaggering() && !player.IsSwimming());
			bool canStretch = (free && !player.IsAttached() && !player.InEmote() && player.m_animator.GetFloat(ForwardSpeed) <= StretchPose.MaxSpeed && bones.IsStanding());
			bool stretching = stretch.Advance((stretch.Waiting && canStretch && !player.m_animator.IsInTransition(0)), (stretch.Playing && canStretch), Time.deltaTime);
			bool yawning = yawn.Advance(free && !player.InBed(), Time.deltaTime);
			bool kissing = kiss.Advance(free && !player.InBed() && !player.IsAttached() && player.m_animator.GetFloat(ForwardSpeed) <= KissPose.MaxSpeed && bones.IsStanding(), Time.deltaTime);
			if (!stretching && !yawning && !kissing)
			{
				return;
			}
			bones.Save();
			if (stretching)
			{
				stretch.Bend(bones);
			}
			if (kissing)
			{
				kiss.Bend(bones, kissPartner);
				if (kiss.TakeHeart() && kissHeart)
				{
					VikingPoses.ShowHeart(KissPose.HeartSpot(bones, kissPartner));
				}
			}
			if (yawning)
			{
				yawn.Bend(bones);
			}
		}

		/// <summary>
		/// Puts back each bone the poses turned at the end of every frame, once it's been drawn - a handshake the player is
		/// in first, since it turned the bones after the poses had
		/// </summary>
		/// <returns>The coroutine</returns>
		private IEnumerator PutBack()
		{
			WaitForEndOfFrame wait = new WaitForEndOfFrame();
			while (true)
			{
				yield return wait;
				HandshakePose.PutBackFor(player);
				bones.PutBack();
			}
		}
	}
}
