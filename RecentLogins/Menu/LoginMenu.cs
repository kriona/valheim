using System.Collections.Generic;
using RecentLogins.Logins;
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
	/// time the menu shows. It only shows while the menu's buttons do and no popup is open. The title takes the font
	/// and size of the menu's buttons, and the cards the font of the world list. The menu fades in through the alpha
	/// of the canvas groups above its buttons, which the list copies, and the list sits just after the menu among the
	/// canvas's children, so the black screen the menu fades in from and the loading screen that fades in over it
	/// when joining a server cover the list as they cover the menu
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
		private static readonly Color CardColor = new Color(0f, 0f, 0f, 0.5f);
		private static readonly Color CardHoverColor = new Color(0.22f, 0.22f, 0.22f, 0.65f);
		private static readonly Color CardPressedColor = new Color(0.12f, 0.12f, 0.12f, 0.75f);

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
		/// When the cards' text is next written again, so how long ago each was played stays up to date
		/// </summary>
		private float nextTextRefresh;

		private int shownVersion = -1;
		private int shownCount = -1;
		private int shownFontSize = -1;

		/// <summary>
		/// Makes the list once the main menu exists, shows it while the menu's buttons show and there are logins to
		/// list, and makes the cards again when the list or the settings change
		/// </summary>
		/// <param name="count">The most logins to show</param>
		/// <param name="corner">The corner the list sits in</param>
		/// <param name="fontSize">Size of the cards' text</param>
		/// <param name="margin">Gap between the list and the edges of the screen</param>
		public void Update(int count, Corner corner, int fontSize, int margin)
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
			}
			bool show = cards.Count > 0 && menu.m_menuList.activeInHierarchy && !UnifiedPopup.IsVisible();
			if (root.gameObject.activeSelf != show)
			{
				root.gameObject.SetActive(show);
			}
			if (!show)
			{
				return;
			}
			FollowFade();
			if (fontSize != shownFontSize)
			{
				shownFontSize = fontSize;
				foreach (TextMeshProUGUI text in cardTexts)
				{
					text.fontSize = fontSize;
				}
			}
			Place(corner, margin);
			if (Time.unscaledTime >= nextTextRefresh)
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
		}

		/// <summary>
		/// Writes each card's text as it stands now, and when to write it again
		/// </summary>
		private void WriteCardTexts()
		{
			System.DateTime now = System.DateTime.UtcNow;
			for (int i = 0; i < cardTexts.Count; i++)
			{
				cardTexts[i].text = LoginText.Card(cardLogins[i], now);
			}
			nextTextRefresh = Time.unscaledTime + TextRefreshSeconds;
		}

		/// <summary>
		/// Makes the list's column and title on the main menu's canvas, first giving the servers in the list the names
		/// the Join menu has for them
		/// </summary>
		/// <param name="menu">The main menu</param>
		private void Create(FejdStartup menu)
		{
			ClearCards();
			LoginStore.NameServers();
			Canvas canvas = menu.m_mainMenu.GetComponentInParent<Canvas>();
			Transform parent = (canvas != null ? canvas.rootCanvas.transform : menu.m_mainMenu.transform.parent);
			GameObject go = new GameObject("RecentLogins", typeof(RectTransform));
			go.transform.SetParent(parent, false);
			Transform menuChild = ChildHolding(parent, menu.m_mainMenu.transform);
			if (menuChild != null)
			{
				go.transform.SetSiblingIndex(menuChild.GetSiblingIndex() + 1);
			}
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
		/// The child of a parent that holds an object somewhere beneath it
		/// </summary>
		/// <param name="parent">The parent</param>
		/// <param name="item">The object</param>
		/// <returns>The parent's child that is or holds the object, or null when the parent doesn't hold it</returns>
		private static Transform ChildHolding(Transform parent, Transform item)
		{
			Transform current = item;
			while (current != null && current.parent != parent)
			{
				current = current.parent;
			}
			return(current);
		}

		/// <summary>
		/// Fades the list with the menu's buttons - as see-through as they are, and only clickable while they are
		/// </summary>
		private void FollowFade()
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
			fade.interactable = interactable;
			fade.blocksRaycasts = blocksRaycasts;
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
		/// Makes a login's card - a half see-through black box that lightens under the mouse, with the login's text,
		/// and starts the login with the main menu buttons' click sound when clicked anywhere on it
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
			if (menuSounds != null)
			{
				ButtonSfx sounds = card.AddComponent<ButtonSfx>();
				sounds.m_sfxPrefab = menuSounds.m_sfxPrefab;
				sounds.m_sfxPrefabVibrationOnly = menuSounds.m_sfxPrefabVibrationOnly;
			}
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
			text.alignment = title.alignment;
			cards.Add(card);
			cardTexts.Add(text);
			cardLogins.Add(login);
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
				foreach (TextMeshProUGUI text in cardTexts)
				{
					text.alignment = alignment;
				}
			}
		}
	}
}
