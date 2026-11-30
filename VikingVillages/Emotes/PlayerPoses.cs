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
	/// A player's yawn and stretch, typed in chat as /yawn and /stretch like the game's own emotes - listed with them
	/// in chat and on the emote wheel, with their names written in place of icons there - the same yawn and stretch a
	/// PC viking does (see YawnPose and StretchPose), seen by every client with the mod. Vikings that see a yawn may
	/// catch it (see PlayerEmotes). It sits on every player, keeping when each started in the player's ZDO, and bends
	/// them onto the bones once the animator has run, putting them back at the end of the frame
	/// </summary>
	[DefaultExecutionOrder(10000)]
	internal class PlayerPoses : MonoBehaviour
	{
		/// <summary>
		/// The commands, and the emotes the vikings that see them are sent
		/// </summary>
		public const string YawnCommand = "yawn";
		public const string StretchCommand = "stretch";

		/// <summary>
		/// On a player, when their yawn and their stretch started in ZNet time ticks, or 0
		/// </summary>
		private static readonly int YawnKey = "kriona.VikingVillages.playerYawn".GetStableHashCode();
		private static readonly int StretchKey = "kriona.VikingVillages.playerStretch".GetStableHashCode();

		/// <summary>
		/// The player's emote they can yawn through - sitting on the floor
		/// </summary>
		private const string SitEmote = "sit";

		/// <summary>
		/// How the chat's list of the game's emotes starts, which the commands are added to the end of
		/// </summary>
		private const string EmoteListStart = "Emotes: ";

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
		/// The yawn and stretch this client is playing
		/// </summary>
		private readonly YawnPose yawn = new YawnPose();
		private readonly StretchPose stretch = new StretchPose();

		/// <summary>
		/// Adds the commands to the console and chat
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(YawnCommand, "emote: " + YawnCommand, RunYawn);
			new Terminal.ConsoleCommand(StretchCommand, "emote: " + StretchCommand, RunStretch);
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
		/// Gives every player loaded their poses and lists the emotes in the chat again, for when the mod is turned on, as
		/// what loaded while it was off has neither
		/// </summary>
		public static void AddToLoaded()
		{
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player != null && player.GetComponent<PlayerPoses>() == null)
				{
					player.gameObject.AddComponent<PlayerPoses>();
				}
			}
			if (Chat.instance != null)
			{
				AddToEmoteList(Chat.instance);
			}
		}

		/// <summary>
		/// Takes the poses off every player loaded, stopping a yawn or stretch, and the emotes out of the chat's list, for
		/// when the mod is turned off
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
			}
			Chat chat = Chat.instance;
			if (chat == null)
			{
				return;
			}
			string added = ", " + YawnCommand + ", " + StretchCommand;
			List<string> lines = chat.m_chatBuffer;
			for (int i = lines.Count - 1; i >= 0; i--)
			{
				if (lines[i].StartsWith(EmoteListStart) && lines[i].EndsWith(added))
				{
					lines[i] = lines[i].Substring(0, lines[i].Length - added.Length);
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
			string added = ", " + YawnCommand + ", " + StretchCommand;
			List<string> lines = chat.m_chatBuffer;
			for (int i = lines.Count - 1; i >= 0; i--)
			{
				if (lines[i].StartsWith(EmoteListStart))
				{
					if (!lines[i].EndsWith(added))
					{
						lines[i] = lines[i] + added;
						chat.UpdateChat();
					}
					return;
				}
			}
		}

		/// <summary>
		/// Adds the yawn and the stretch to the end of the emote wheel, with their names written where icons would be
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
			elements.Add(WheelElement(template, "Yawn", () => Run(StartYawn)));
			elements.Add(WheelElement(template, "Stretch", () => Run(StartStretch)));
			return(elements);
		}

		/// <summary>
		/// Makes a place on the emote wheel for one of the mod's emotes, with its name written where an icon would be
		/// </summary>
		/// <param name="template">The wheel's emote element</param>
		/// <param name="name">The emote's name</param>
		/// <param name="use">What choosing it does</param>
		/// <returns>The place</returns>
		private static EmoteElement WheelElement(EmoteElement template, string name, Func<bool> use)
		{
			EmoteElement element = UnityEngine.Object.Instantiate(template);
			// An emote past the game's last is an empty slot, which the name and use are set on
			element.Init(new EmoteDataMapping { Emote = Emotes.Count });
			element.Name = name;
			element.Interact = use;
			AddWheelLabel(element, name);
			return(element);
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
		/// Starts a yawn or stretch written to the player's ZDO
		/// </summary>
		private void Update()
		{
			if (bones != null && nview != null && nview.IsValid())
			{
				ZDO zdo = nview.GetZDO();
				yawn.Notice(zdo.GetLong(YawnKey));
				stretch.Notice(zdo.GetLong(StretchKey));
			}
		}

		/// <summary>
		/// Bends the stretch and the yawn onto the bones, on top of the pose the animator gave them this frame - the
		/// yawn last, so its hand finds the mouth. Either is cut short when the player dies, attacks, staggers or swims,
		/// the yawn when they lie down and the stretch when they walk off or sit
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
			if (!stretching && !yawning)
			{
				return;
			}
			bones.Save();
			if (stretching)
			{
				stretch.Bend(bones);
			}
			if (yawning)
			{
				yawn.Bend(bones);
			}
		}

		/// <summary>
		/// Puts back each bone the poses turned at the end of every frame, once it's been drawn
		/// </summary>
		/// <returns>The coroutine</returns>
		private IEnumerator PutBack()
		{
			WaitForEndOfFrame wait = new WaitForEndOfFrame();
			while (true)
			{
				yield return wait;
				bones.PutBack();
			}
		}
	}
}
