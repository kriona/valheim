using System.Collections.Generic;
using RecentLogins.Logins;
using RecentLogins.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecentLogins.Menu
{
	/// <summary>
	/// The recent logins in a corner of the main menu - a title, then a card per login that starts it when clicked
	/// </summary>
	/// <remarks>
	/// The list sits on the main menu's canvas, so it goes when the menu's scene unloads and is made again the next
	/// time the menu shows. It only shows while the menu's buttons do, and can't be clicked while a popup is open.
	/// The title takes the font
	/// and size of the menu's buttons, and the cards the font of the world list. The menu fades in through the alpha
	/// of the canvas groups above its buttons, which the list copies, and the list sits just after the menu in the
	/// menu's own parent, so the black screen the menu fades in from and the loading screen that fades in over it
	/// when joining a server, which come later in that parent, cover the list as they cover the menu
	/// </remarks>
	internal class LoginMenu
	{
		private const float Spacing = 6f;
		private const float CardMinWidth = 220f;

		/// <summary>
		/// Seconds between writing the cards' text again
		/// </summary>
		private const float TextRefreshSeconds = 30f;
		private static readonly RectOffset CardPadding = new RectOffset(14, 14, 8, 8);
		private static readonly Color CardColor = new Color(0f, 0f, 0f, 0.75f);
		private static readonly Color CardHoverColor = new Color(0.22f, 0.22f, 0.22f, 0.85f);
		private static readonly Color CardPressedColor = new Color(0.12f, 0.12f, 0.12f, 0.9f);

		/// <summary>
		/// Thickness of the border showing the latest boss a card's character has killed (see BossBorders)
		/// </summary>
		private const float BorderWidth = 2f;

		/// <summary>
		/// Size of the red X in a card's top inner corner that removes its login, and its gap from the card's top and
		/// inner side
		/// </summary>
		private const float RemoveSize = 16f;
		private const float RemoveInset = 5f;

		/// <summary>
		/// Length and thickness of the red X's two strokes
		/// </summary>
		private const float StrokeLength = 15f;
		private const float StrokeWidth = 3f;
		private static readonly Color RemoveColor = new Color32(220, 50, 40, 255);
		private static readonly Color RemoveHoverColor = new Color(0f, 0f, 0f, 0.6f);
		private static readonly Color RemovePressedColor = new Color(0f, 0f, 0f, 0.85f);

		/// <summary>
		/// Top and bottom of the gold to orange gradient of the main menu's "Merch Store" lettering, which is drawn in
		/// its image rather than as text
		/// </summary>
		private static readonly Color TitleTopColor = new Color32(242, 182, 96, 255);
		private static readonly Color TitleBottomColor = new Color32(230, 133, 56, 255);

		/// <summary>
		/// Thickness of the title's outline, as a share of TextMeshPro's largest
		/// </summary>
		private const float TitleOutlineWidth = 0.15f;

		private RectTransform root;

		/// <summary>
		/// The list's own canvas group, set to the menu's fade
		/// </summary>
		private CanvasGroup fade;

		/// <summary>
		/// The canvas groups above the menu's buttons, nearest first, whose alpha fades the menu in and out
		/// </summary>
		private CanvasGroup[] menuGroups = new CanvasGroup[0];

		private TextMeshProUGUI title;
		private TMP_Text cardStyle;

		/// <summary>
		/// A main menu button's sounds, whose click sound the cards play, or null when the menu has none
		/// </summary>
		private ButtonSfx menuSounds;
		private readonly List<GameObject> cards = new List<GameObject>();
		private readonly List<TextMeshProUGUI> cardTexts = new List<TextMeshProUGUI>();

		/// <summary>
		/// The login each card shows, in the cards' order
		/// </summary>
		private readonly List<Login> cardLogins = new List<Login>();

		/// <summary>
		/// Whether each card's character could use dev mode when the cards' text was last written, in the cards' order
		/// </summary>
		private readonly List<bool> cardDevAllowed = new List<bool>();

		/// <summary>
		/// Each card's border, its top, bottom, left and right edges, in the cards' order
		/// </summary>
		private readonly List<Image[]> cardBorders = new List<Image[]>();

		/// <summary>
		/// Each card's red X, in the cards' order
		/// </summary>
		private readonly List<RectTransform> cardRemoves = new List<RectTransform>();

		/// <summary>
		/// The border settings' and name colors' versions the borders were last colored for, and the main menu's list of
		/// characters, whose stats show the bosses each has killed, they were colored from
		/// </summary>
		private int shownBorderVersion = -1;
		private int shownColorsVersion = -1;
		private List<PlayerProfile> shownProfiles;

		/// <summary>
		/// When the cards' text is next written again, so how long ago each was played stays up to date
		/// </summary>
		private float nextTextRefresh;

		private int shownVersion = -1;
		private int shownCount = -1;
		private int shownFontSize = -1;

		/// <summary>
		/// Makes the list once the main menu exists, shows it while the menu's buttons show and there are logins to
		/// list, makes the cards again when the list or the settings change, and colors their borders again when the
		/// border settings, the name colors or the menu's characters change
		/// </summary>
		/// <param name="count">The most logins to show</param>
		/// <param name="corner">The corner the list sits in</param>
		/// <param name="fontSize">Size of the cards' text</param>
		/// <param name="margin">Gap between the list and the edges of the screen</param>
		/// <param name="borders">The boss border settings</param>
		public void Update(int count, Corner corner, int fontSize, int margin, BossBorders borders)
		{
			FejdStartup menu = FejdStartup.instance;
			if (menu == null)
			{
				return;
			}
			if (root == null)
			{
				Create(menu);
			}
			int version = LoginStore.Version;
			if (version != shownVersion || count != shownCount)
			{
				shownVersion = version;
				shownCount = count;
				MakeCards(menu, LoginStore.Recent(count));
				shownBorderVersion = -1;
			}
			if (borders.Version != shownBorderVersion || SettingsFile.ColorsVersion != shownColorsVersion || menu.m_profiles != shownProfiles)
			{
				shownBorderVersion = borders.Version;
				shownColorsVersion = SettingsFile.ColorsVersion;
				shownProfiles = menu.m_profiles;
				ColorBorders(borders, SettingsFile.Colors, shownProfiles);
			}
			bool show = cards.Count > 0 && menu.m_menuList.activeInHierarchy;
			if (root.gameObject.activeSelf != show)
			{
				root.gameObject.SetActive(show);
			}
			if (!show)
			{
				return;
			}
			FollowFade(UnifiedPopup.IsVisible());
			if (fontSize != shownFontSize)
			{
				shownFontSize = fontSize;
				foreach (TextMeshProUGUI text in cardTexts)
				{
					text.fontSize = fontSize;
				}
			}
			Place(corner, margin);
			if (Time.unscaledTime >= nextTextRefresh || DevAllowedChanged())
			{
				WriteCardTexts();
			}
		}

		/// <summary>
		/// Removes the list, so the next update makes it again
		/// </summary>
		public void Destroy()
		{
			if (root != null)
			{
				Object.Destroy(root.gameObject);
			}
			root = null;
			ClearCards();
		}

		/// <summary>
		/// Forgets the cards, which have been or are about to be destroyed
		/// </summary>
		private void ClearCards()
		{
			cards.Clear();
			cardTexts.Clear();
			cardLogins.Clear();
			cardDevAllowed.Clear();
			cardBorders.Clear();
			cardRemoves.Clear();
		}

		/// <summary>
		/// Colors each card's border in the color given to its names (see NameColors), or else for the latest boss
		/// its character has killed - the one its login noted, or a later one the character's profile counts as killed -
		/// hiding it when the card has no name color and the boss border is turned off
		/// </summary>
		/// <param name="borders">The boss border settings</param>
		/// <param name="nameColors">The colors given to names</param>
		/// <param name="profiles">The main menu's characters, or null before it has listed them</param>
		private void ColorBorders(BossBorders borders, NameColors nameColors, List<PlayerProfile> profiles)
		{
			for (int i = 0; i < cardBorders.Count; i++)
			{
				Login login = cardLogins[i];
				Color? color = nameColors.ColorFor(login);
				if (!color.HasValue)
				{
					PlayerProfile profile = profiles?.Find(p => p != null && Login.SameName(p.GetFilename(), login.CharacterFile));
					color = borders.ColorFor(Bosses.Strongest(login.Boss, BossReader.Killed(profile)));
				}
				foreach (Image edge in cardBorders[i])
				{
					edge.gameObject.SetActive(color.HasValue);
					if (color.HasValue)
					{
						edge.color = color.Value;
					}
				}
			}
		}

		/// <summary>
		/// Checks whether Kriona Dev Tools' settings changed which cards' characters can use it since the cards' text was
		/// last written
		/// </summary>
		/// <returns>True when a card of a login in dev mode or with natural spawning off has to be written again</returns>
		private bool DevAllowedChanged()
		{
			for (int i = 0; i < cardDevAllowed.Count; i++)
			{
				if ((cardLogins[i].DevMode || cardLogins[i].NoSpawn) && DevTools.Allows(cardLogins[i].CharacterName) != cardDevAllowed[i])
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Writes each card's text as it stands now, and when to write it again
		/// </summary>
		private void WriteCardTexts()
		{
			System.DateTime now = System.DateTime.UtcNow;
			cardDevAllowed.Clear();
			for (int i = 0; i < cardTexts.Count; i++)
			{
				bool devAllowed = DevTools.Allows(cardLogins[i].CharacterName);
				cardDevAllowed.Add(devAllowed);
				cardTexts[i].text = LoginText.Card(cardLogins[i], now, cardTexts[i].spriteAsset != null, devAllowed);
			}
			nextTextRefresh = Time.unscaledTime + TextRefreshSeconds;
		}

		/// <summary>
		/// Makes the list's column and title just after the main menu, first giving the servers in the list the names
		/// the Join menu has for them
		/// </summary>
		/// <param name="menu">The main menu</param>
		private void Create(FejdStartup menu)
		{
			ClearCards();
			LoginStore.NameServers();
			Transform mainMenu = menu.m_mainMenu.transform;
			GameObject go = new GameObject("RecentLogins", typeof(RectTransform));
			go.transform.SetParent(mainMenu.parent, false);
			go.transform.SetSiblingIndex(mainMenu.GetSiblingIndex() + 1);
			root = (RectTransform)go.transform;
			fade = go.AddComponent<CanvasGroup>();
			menuGroups = menu.m_menuList.GetComponentsInParent<CanvasGroup>(true);
			VerticalLayoutGroup layout = go.AddComponent<VerticalLayoutGroup>();
			layout.spacing = Spacing;
			layout.childControlWidth = true;
			layout.childControlHeight = true;
			layout.childForceExpandWidth = true;
			layout.childForceExpandHeight = false;
			ContentSizeFitter fitter = go.AddComponent<ContentSizeFitter>();
			fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			title = MakeTitle(menu);
			cardStyle = FindCardStyle(menu);
			menuSounds = menu.m_menuList.GetComponentInChildren<ButtonSfx>(true);
			shownVersion = -1;
			shownFontSize = -1;
		}

		/// <summary>
		/// Fades the list with the menu's buttons - as see-through as they are, and only clickable while they are and no
		/// popup is open
		/// </summary>
		/// <param name="popupOpen">Whether one of the game's popups is open</param>
		private void FollowFade(bool popupOpen)
		{
			float alpha = 1f;
			bool interactable = true;
			bool blocksRaycasts = true;
			foreach (CanvasGroup group in menuGroups)
			{
				if (group == null)
				{
					continue;
				}
				alpha *= group.alpha;
				interactable &= group.interactable;
				blocksRaycasts &= group.blocksRaycasts;
				if (group.ignoreParentGroups)
				{
					break;
				}
			}
			fade.alpha = alpha;
			fade.interactable = interactable && !popupOpen;
			fade.blocksRaycasts = blocksRaycasts && !popupOpen;
		}

		/// <summary>
		/// Makes the title in bold in the font and size of the main menu's buttons, colored like the menu's "Merch Store"
		/// with a thin black outline so it reads over the menu's background
		/// </summary>
		/// <param name="menu">The main menu</param>
		/// <returns>The title's text</returns>
		private TextMeshProUGUI MakeTitle(FejdStartup menu)
		{
			GameObject go = new GameObject("Title", typeof(RectTransform));
			go.transform.SetParent(root, false);
			TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
			TMP_Text style = null;
			foreach (Button button in menu.m_menuList.GetComponentsInChildren<Button>(true))
			{
				style = button.GetComponentInChildren<TMP_Text>(true);
				if (style != null)
				{
					break;
				}
			}
			if (style == null)
			{
				style = menu.m_versionLabel;
			}
			text.font = style.font;
			text.fontSharedMaterial = style.fontSharedMaterial;
			text.fontSize = (style.enableAutoSizing ? style.fontSizeMax : style.fontSize);
			text.fontStyle = style.fontStyle | FontStyles.Bold;
			text.color = Color.white;
			text.enableVertexGradient = true;
			text.colorGradient = new VertexGradient(TitleTopColor, TitleTopColor, TitleBottomColor, TitleBottomColor);
			// The outline goes on the title's own copy of the font's material, which setting it makes, so the menu's
			// text sharing the font doesn't get one
			text.outlineColor = Color.black;
			text.outlineWidth = TitleOutlineWidth;
			text.textWrappingMode = TextWrappingModes.NoWrap;
			text.raycastTarget = false;
			text.text = LoginText.Title;
			return(text);
		}

		/// <summary>
		/// The text the cards take their font from - a name in the world list, or the version label when it has none
		/// </summary>
		/// <param name="menu">The main menu</param>
		/// <returns>The text to copy the font of</returns>
		private static TMP_Text FindCardStyle(FejdStartup menu)
		{
			Transform name = (menu.m_worldListElement != null ? menu.m_worldListElement.transform.Find("name") : null);
			TMP_Text style = (name != null ? name.GetComponent<TMP_Text>() : null);
			return(style != null ? style : menu.m_versionLabel);
		}

		/// <summary>
		/// Replaces the cards with one per login, most recent first
		/// </summary>
		/// <param name="menu">The main menu</param>
		/// <param name="logins">The logins to show</param>
		private void MakeCards(FejdStartup menu, List<Login> logins)
		{
			foreach (GameObject card in cards)
			{
				Object.Destroy(card);
			}
			ClearCards();
			foreach (Login login in logins)
			{
				MakeCard(menu, login);
			}
			WriteCardTexts();
			shownFontSize = -1;
		}

		/// <summary>
		/// Makes a login's card - a mostly opaque black box that lightens under the mouse, with the login's text,
		/// and starts the login with the main menu buttons' click sound when clicked anywhere on it but its red X, which
		/// shows in its top inner corner while it's under the mouse
		/// </summary>
		/// <param name="menu">The main menu</param>
		/// <param name="login">The login</param>
		private void MakeCard(FejdStartup menu, Login login)
		{
			GameObject card = new GameObject("Login", typeof(RectTransform));
			card.transform.SetParent(root, false);
			// White, so the button's tint colors are the card's colors as they are
			Image background = card.AddComponent<Image>();
			background.color = Color.white;
			Button button = card.AddComponent<Button>();
			button.targetGraphic = background;
			button.navigation = new Navigation { mode = Navigation.Mode.None };
			ColorBlock colors = button.colors;
			colors.normalColor = CardColor;
			colors.highlightedColor = CardHoverColor;
			colors.pressedColor = CardPressedColor;
			colors.selectedColor = CardColor;
			colors.disabledColor = CardColor;
			colors.colorMultiplier = 1f;
			colors.fadeDuration = 0.1f;
			button.colors = colors;
			button.onClick.AddListener(() => LoginStarter.Start(menu, login));
			AddSounds(card);
			VerticalLayoutGroup padding = card.AddComponent<VerticalLayoutGroup>();
			padding.padding = CardPadding;
			padding.childControlWidth = true;
			padding.childControlHeight = true;
			padding.childForceExpandWidth = true;
			padding.childForceExpandHeight = false;
			LayoutElement size = card.AddComponent<LayoutElement>();
			size.minWidth = CardMinWidth;
			GameObject textObject = new GameObject("Text", typeof(RectTransform));
			textObject.transform.SetParent(card.transform, false);
			TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
			text.font = cardStyle.font;
			text.fontSharedMaterial = cardStyle.fontSharedMaterial;
			text.fontStyle = FontStyles.Normal;
			text.color = Color.white;
			text.textWrappingMode = TextWrappingModes.NoWrap;
			text.raycastTarget = false;
			text.spriteAsset = ServerIcon.Get(cardStyle.font);
			cards.Add(card);
			cardTexts.Add(text);
			cardLogins.Add(login);
			cardBorders.Add(new[]
			{
				MakeEdge(card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, BorderWidth)),
				MakeEdge(card, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, BorderWidth)),
				MakeEdge(card, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(BorderWidth, 0f)),
				MakeEdge(card, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(BorderWidth, 0f))
			});
			cardRemoves.Add(MakeRemove(card, login));
			FitToSide(cards.Count - 1, title.alignment == TextAlignmentOptions.Right);
		}

		/// <summary>
		/// Gives an object the main menu buttons' sounds, when the menu has them
		/// </summary>
		/// <param name="go">The object, with a button</param>
		private void AddSounds(GameObject go)
		{
			if (menuSounds == null)
			{
				return;
			}
			ButtonSfx sounds = go.AddComponent<ButtonSfx>();
			sounds.m_sfxPrefab = menuSounds.m_sfxPrefab;
			sounds.m_sfxPrefabVibrationOnly = menuSounds.m_sfxPrefabVibrationOnly;
		}

		/// <summary>
		/// Makes a card's red X, which asks whether to remove its login when clicked and darkens behind under the mouse,
		/// left out of the card's layout and shown only while the card is under the mouse
		/// </summary>
		/// <param name="card">The card</param>
		/// <param name="login">The card's login</param>
		/// <returns>The red X, placed in a corner later (see FitToSide)</returns>
		private RectTransform MakeRemove(GameObject card, Login login)
		{
			GameObject go = new GameObject("Remove", typeof(RectTransform));
			go.transform.SetParent(card.transform, false);
			RectTransform rect = (RectTransform)go.transform;
			rect.sizeDelta = new Vector2(RemoveSize, RemoveSize);
			go.AddComponent<LayoutElement>().ignoreLayout = true;
			// White, so the button's tint colors are the backdrop's colors as they are
			Image background = go.AddComponent<Image>();
			background.color = Color.white;
			Button button = go.AddComponent<Button>();
			button.targetGraphic = background;
			button.navigation = new Navigation { mode = Navigation.Mode.None };
			ColorBlock colors = button.colors;
			colors.normalColor = Color.clear;
			colors.highlightedColor = RemoveHoverColor;
			colors.pressedColor = RemovePressedColor;
			colors.selectedColor = Color.clear;
			colors.disabledColor = Color.clear;
			colors.colorMultiplier = 1f;
			colors.fadeDuration = 0.1f;
			button.colors = colors;
			button.onClick.AddListener(() => ConfirmRemove(login));
			AddSounds(go);
			MakeStroke(go, 45f);
			MakeStroke(go, -45f);
			go.SetActive(false);
			card.AddComponent<HoverShow>().Target = go;
			return(rect);
		}

		/// <summary>
		/// Makes one of the two crossed strokes of a red X, letting clicks through to the X
		/// </summary>
		/// <param name="remove">The red X</param>
		/// <param name="angle">The stroke's angle, in degrees counterclockwise from level</param>
		private static void MakeStroke(GameObject remove, float angle)
		{
			GameObject go = new GameObject("Stroke", typeof(RectTransform));
			go.transform.SetParent(remove.transform, false);
			RectTransform rect = (RectTransform)go.transform;
			Vector2 center = new Vector2(0.5f, 0.5f);
			rect.anchorMin = center;
			rect.anchorMax = center;
			rect.pivot = center;
			rect.sizeDelta = new Vector2(StrokeLength, StrokeWidth);
			rect.anchoredPosition = Vector2.zero;
			rect.localRotation = Quaternion.Euler(0f, 0f, angle);
			Image image = go.AddComponent<Image>();
			image.color = RemoveColor;
			image.raycastTarget = false;
		}

		/// <summary>
		/// Asks in the game's yes/no popup, with Yes on the left, whether to remove a login from the list, and removes it
		/// on yes - the list then shows the next most recent login in its place
		/// </summary>
		/// <param name="login">The login</param>
		private static void ConfirmRemove(Login login)
		{
			UnifiedPopup.Push(new YesNoPopup(LoginText.RemoveHeader, LoginText.RemoveQuestion(login), () =>
			{
				LoginStore.Remove(login);
				PopupSides.Restore();
				UnifiedPopup.Pop();
			}, () =>
			{
				PopupSides.Restore();
				UnifiedPopup.Pop();
			}, false));
			PopupSides.YesOnLeft();
		}

		/// <summary>
		/// Lines a card's text up with the side of the screen the list is on, and puts its red X in its top inner corner,
		/// which the character's line, shorter than the card's widest, leaves clear
		/// </summary>
		/// <param name="index">The card's place in the list</param>
		/// <param name="right">Whether the list is on the right of the screen</param>
		private void FitToSide(int index, bool right)
		{
			cardTexts[index].alignment = (right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);
			RectTransform remove = cardRemoves[index];
			Vector2 corner = new Vector2((right ? 0f : 1f), 1f);
			remove.anchorMin = corner;
			remove.anchorMax = corner;
			remove.pivot = corner;
			remove.anchoredPosition = new Vector2((right ? RemoveInset : -RemoveInset), -RemoveInset);
		}

		/// <summary>
		/// Makes one edge of a card's border, inside the card along one of its sides, left out of the card's layout and
		/// letting clicks through to the card
		/// </summary>
		/// <param name="card">The card</param>
		/// <param name="anchorMin">The edge's lower left anchor on the card</param>
		/// <param name="anchorMax">The edge's upper right anchor on the card</param>
		/// <param name="size">Its thickness, across the side it runs along</param>
		/// <returns>The edge's image, colored later (see ColorBorders)</returns>
		private static Image MakeEdge(GameObject card, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
		{
			GameObject go = new GameObject("Border", typeof(RectTransform));
			go.transform.SetParent(card.transform, false);
			RectTransform rect = (RectTransform)go.transform;
			rect.anchorMin = anchorMin;
			rect.anchorMax = anchorMax;
			rect.pivot = new Vector2((anchorMin.x + anchorMax.x) / 2f, (anchorMin.y + anchorMax.y) / 2f);
			rect.sizeDelta = size;
			rect.anchoredPosition = Vector2.zero;
			go.AddComponent<LayoutElement>().ignoreLayout = true;
			Image image = go.AddComponent<Image>();
			image.raycastTarget = false;
			go.SetActive(false);
			return(image);
		}

		/// <summary>
		/// Pins the list to the corner and lines its title and text up with it, so the list runs down from a top corner
		/// and up from a bottom one
		/// </summary>
		/// <param name="corner">The corner the list sits in</param>
		/// <param name="margin">Gap between the list and the edges of the screen</param>
		private void Place(Corner corner, int margin)
		{
			bool right = (corner == Corner.TopRight || corner == Corner.BottomRight);
			bool top = (corner == Corner.TopRight || corner == Corner.TopLeft);
			Vector2 anchor = new Vector2((right ? 1f : 0f), (top ? 1f : 0f));
			root.anchorMin = anchor;
			root.anchorMax = anchor;
			root.pivot = anchor;
			root.anchoredPosition = new Vector2((right ? -margin : margin), (top ? -margin : margin));
			TextAlignmentOptions alignment = (right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);
			if (title.alignment != alignment)
			{
				title.alignment = alignment;
				for (int i = 0; i < cards.Count; i++)
				{
					FitToSide(i, right);
				}
			}
		}
	}
}
