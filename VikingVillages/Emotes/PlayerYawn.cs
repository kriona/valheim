using System.Collections;
using System.Collections.Generic;
using Kriona.Vikings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Valheim.UI;

namespace VikingVillages
{
	/// <summary>
	/// A player's yawn, with the yawn command typed in chat as /yawn like the game's own emotes - listed with them in
	/// chat and on the emote wheel, with its name written in place of an icon there - the same yawn a PC viking does (see YawnPose), seen by every
	/// client with the mod, and answered by the vikings that see it (see PlayerEmotes). It sits on every player, keeping
	/// when the yawn started in the player's ZDO, and bends it onto the bones once the animator has run, putting them
	/// back at the end of the frame
	/// </summary>
	[DefaultExecutionOrder(10000)]
	internal class PlayerYawn : MonoBehaviour
	{
		/// <summary>
		/// The command, and the emote the vikings that see it are sent
		/// </summary>
		public const string Command = "yawn";

		/// <summary>
		/// On a player, when their yawn started in ZNet time ticks, or 0
		/// </summary>
		private static readonly int YawnKey = "kriona.VikingVillages.playerYawn".GetStableHashCode();

		/// <summary>
		/// The player's emote they can yawn through - sitting on the floor
		/// </summary>
		private const string SitEmote = "sit";

		/// <summary>
		/// How the chat's list of the game's emotes starts, which the yawn is added to the end of, and the yawn's name on
		/// the emote wheel
		/// </summary>
		private const string EmoteListStart = "Emotes: ";
		private const string WheelName = "Yawn";

		/// <summary>
		/// The smallest and largest font size the name written in place of an icon on the emote wheel shrinks or grows
		/// between to fit
		/// </summary>
		private const float WheelLabelSizeMin = 10f;
		private const float WheelLabelSizeMax = 28f;

		private Player player;
		private ZNetView nview;

		/// <summary>
		/// The bones the yawn bends, or null where the player isn't drawn or their skeleton has no spine
		/// </summary>
		private PoseBones bones;

		/// <summary>
		/// The yawn this client is playing
		/// </summary>
		private readonly YawnPose yawn = new YawnPose();

		/// <summary>
		/// Adds the command to the console and chat
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "emote: " + Command, Run);
		}

		/// <summary>
		/// Runs the command, yawning as the local player
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			if (Player.m_localPlayer != null)
			{
				StartYawn(Player.m_localPlayer);
			}
		}

		/// <summary>
		/// Adds the yawn to the end of the list of the game's emotes the chat shows as it opens
		/// </summary>
		/// <param name="chat">The chat</param>
		public static void AddToEmoteList(Chat chat)
		{
			List<string> lines = chat.m_chatBuffer;
			for (int i = lines.Count - 1; i >= 0; i--)
			{
				if (lines[i].StartsWith(EmoteListStart))
				{
					if (!lines[i].EndsWith(", " + Command))
					{
						lines[i] = lines[i] + ", " + Command;
						chat.UpdateChat();
					}
					return;
				}
			}
		}

		/// <summary>
		/// Adds the yawn to the end of the emote wheel, with its name written where an icon would be
		/// </summary>
		/// <param name="elements">The wheel's emotes</param>
		/// <returns>The same list, with the yawn added</returns>
		public static List<RadialMenuElement> AddToWheel(List<RadialMenuElement> elements)
		{
			EmoteElement template = ((RadialData.SO != null) ? RadialData.SO.EmoteElement : null);
			if (elements == null || template == null)
			{
				return(elements);
			}
			EmoteElement element = Object.Instantiate(template);
			// An emote past the game's last is an empty slot, which the name and use are set on
			element.Init(new EmoteDataMapping { Emote = Emotes.Count });
			element.Name = WheelName;
			element.Interact = YawnFromWheel;
			AddWheelLabel(element);
			elements.Add(element);
			return(elements);
		}

		/// <summary>
		/// Writes the yawn's name where its icon would be on the emote wheel, in the HUD's font, sized to fit the icon's
		/// space
		/// </summary>
		/// <param name="element">The yawn's place on the wheel</param>
		private static void AddWheelLabel(EmoteElement element)
		{
			Image icon = element.m_icon;
			if (icon == null || icon.transform.parent == null)
			{
				return;
			}
			RectTransform iconRect = icon.rectTransform;
			GameObject labelObject = new GameObject("YawnLabel", typeof(RectTransform));
			labelObject.transform.SetParent(iconRect.parent, false);
			labelObject.transform.SetSiblingIndex(iconRect.GetSiblingIndex() + 1);
			TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
			TextMeshProUGUI template = ((Hud.instance != null) ? Hud.instance.m_hoverName : null);
			if (template != null)
			{
				label.font = template.font;
				label.fontSharedMaterial = template.fontSharedMaterial;
			}
			label.text = WheelName;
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
		/// Yawns as the local player, chosen on the emote wheel
		/// </summary>
		/// <returns>True, so the wheel takes it as used</returns>
		private static bool YawnFromWheel()
		{
			if (Player.m_localPlayer != null)
			{
				StartYawn(Player.m_localPlayer);
			}
			return(true);
		}

		/// <summary>
		/// Starts the local player's yawn - not while they're dead, attacking, drawing a bow, staggering, swimming, in
		/// bed or still finishing a yawn - ending any emote but sitting on the floor, which they yawn from
		/// </summary>
		/// <param name="player">The local player</param>
		/// <returns>True when it started</returns>
		public static bool StartYawn(Player player)
		{
			if (player.m_nview == null || !player.m_nview.IsValid() || player.IsDead() || player.InAttack() || player.IsDrawingBow() || player.IsStaggering() || player.IsSwimming() || player.InBed())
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
			PlayerEmotes.OnEmote(player, Command);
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
		/// Starts a yawn written to the player's ZDO
		/// </summary>
		private void Update()
		{
			if (bones != null && nview != null && nview.IsValid())
			{
				yawn.Notice(nview.GetZDO().GetLong(YawnKey));
			}
		}

		/// <summary>
		/// Bends the yawn onto the bones, on top of the pose the animator gave them this frame - cutting it short when
		/// the player dies, attacks, staggers, swims or lies down
		/// </summary>
		private void LateUpdate()
		{
			if (bones == null)
			{
				return;
			}
			bool allowed = (!player.IsDead() && !player.InAttack() && !player.IsStaggering() && !player.IsSwimming() && !player.InBed());
			if (!yawn.Advance(allowed, Time.deltaTime))
			{
				return;
			}
			bones.Save();
			yawn.Bend(bones);
		}

		/// <summary>
		/// Puts back each bone the yawn turned at the end of every frame, once it's been drawn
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
