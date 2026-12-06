using Kriona.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static VikingVillages.TradeWindowParts;

namespace VikingVillages
{
	/// <summary>
	/// Picks how many of an item to buy from or sell to a wandering merchant, on a copy of the game's Split Stack dialog
	/// in the middle of the screen - the item's name at the top, its icon in the middle with what one costs and what the
	/// count picked comes to, labeled, centered on its left, the player's coins under "Your Money:" centered on its
	/// right, and the game's count, slider, Cancel and OK below (see TraderWindow)
	/// </summary>
	/// <remarks>
	/// Like the game's own, it takes typed numbers, the arrow keys, Enter for OK, and Escape or the gamepad's back
	/// button for Cancel (see InventoryGui.UpdateSplitDialog). Enter is claimed (see TakesEnter), since the game opens
	/// the chat on it while its store is open
	/// </remarks>
	internal class TraderAmountPicker
	{
		/// <summary>
		/// How much wider the dialog is than the game's, how narrow each side of the icon can be, how far from the icon
		/// and from the dialog's edge a side keeps, how tall a line of it is, how big its coins and text are, and how far
		/// apart a line's parts are
		/// </summary>
		private const float ExtraWidth = 112f;
		private const float SideWidth = 170f;
		private const float SideGap = 12f;
		private const float EdgeGap = 28f;
		private const float LineHeight = 30f;
		private const float CoinSize = 22f;
		private const float FontSize = 22f;
		private const float PartGap = 4f;

		/// <summary>
		/// The dialog and its parts
		/// </summary>
		private GameObject root;
		private SplitDialog dialog;
		private TMP_Text title;
		private TMP_Text each;
		private TMP_Text total;
		private TMP_Text totalLabel;
		private TMP_Text coins;

		/// <summary>
		/// What a count comes to, what's done with the count once it's picked, and the number being typed and when its
		/// last digit was
		/// </summary>
		private System.Func<int, int> totalOf;
		private System.Action<int> accepted;
		private string typed = "";
		private float lastTyped;

		/// <summary>
		/// The frame Enter picked the count on, which the game still finds Enter not pressed in once the picker has
		/// closed, so it doesn't open the chat (see TakesEnter)
		/// </summary>
		private int enterFrame = -1;

		/// <summary>
		/// Makes the picker from a copy of the game's Split Stack dialog, closed
		/// </summary>
		/// <param name="parent">Where it goes - over the merchant's window</param>
		/// <param name="coinSprite">The coin's icon</param>
		/// <returns>The picker, or null when the game's dialog isn't there to copy</returns>
		internal static TraderAmountPicker Make(Transform parent, Sprite coinSprite)
		{
			if (InventoryGui.instance == null || InventoryGui.instance.m_splitDialog == null)
			{
				return(null);
			}
			TraderAmountPicker picker = new TraderAmountPicker();
			picker.Build(parent, coinSprite);
			return((picker.dialog != null) ? picker : null);
		}

		/// <summary>
		/// Copies the game's dialog, widens it and pins it to the middle of the screen, and adds the parts beside its icon
		/// </summary>
		/// <param name="parent">Where it goes</param>
		/// <param name="coinSprite">The coin's icon</param>
		private void Build(Transform parent, Sprite coinSprite)
		{
			root = Object.Instantiate(InventoryGui.instance.m_splitDialog.gameObject, parent);
			root.name = "VikingVillagesTraderAmount";
			root.SetActive(false);
			dialog = root.GetComponent<SplitDialog>();
			if (dialog == null || dialog.m_panel == null || dialog.m_splitIcon == null)
			{
				Object.Destroy(root);
				dialog = null;
				return;
			}
			dialog.SplitAccepted += Accept;
			dialog.SplitCanceled += Cancel;
			dialog.m_splitSlider.onValueChanged.AddListener((float value) => ShowTotal());
			// The dialog takes its panel's place from these when it opens
			foreach (RectTransform place in new[] { dialog.m_panel, dialog.m_panelNormalPosition, dialog.m_panelTouchPosition })
			{
				if (place != null)
				{
					place.anchorMin = new Vector2(0.5f, 0.5f);
					place.anchorMax = new Vector2(0.5f, 0.5f);
					place.anchoredPosition = Vector2.zero;
				}
			}
			dialog.m_panel.sizeDelta = new Vector2(dialog.m_panel.sizeDelta.x + ExtraWidth, dialog.m_panel.sizeDelta.y);
			Transform heading = dialog.m_panel.Find("Text");
			title = ((heading != null) ? heading.GetComponent<TMP_Text>() : null);
			if (dialog.m_splitIconName != null)
			{
				dialog.m_splitIconName.gameObject.SetActive(false);
			}
			RectTransform icon = (RectTransform)dialog.m_splitIcon.transform.parent;
			TMP_Text template = dialog.m_splitAmount;
			// The icon stands in the middle of the dialog, so each side reaches from it out to near the dialog's edge
			float width = Mathf.Max(SideWidth, dialog.m_panel.sizeDelta.x / 2f - icon.rect.width / 2f - SideGap - EdgeGap);
			RectTransform left = Side(icon, true, width);
			each = Line(left, template, coinSprite, LineHeight / 2f, null, " per", out TMP_Text _);
			total = Line(left, template, coinSprite, -LineHeight / 2f, "", null, out totalLabel);
			RectTransform right = Side(icon, false, width);
			Label(right, template, LineHeight / 2f, "Your Money:");
			coins = Line(right, template, coinSprite, -LineHeight / 2f, null, null, out TMP_Text _);
		}

		/// <summary>
		/// Makes one side of the icon, as tall as it, SideGap from it
		/// </summary>
		/// <param name="icon">The icon's background</param>
		/// <param name="left">Whether it's the left side</param>
		/// <param name="width">How wide it is</param>
		/// <returns>The side</returns>
		private static RectTransform Side(RectTransform icon, bool left, float width)
		{
			GameObject part = new GameObject(left ? "Price" : "Coins", typeof(RectTransform));
			part.transform.SetParent(icon, false);
			RectTransform rect = (RectTransform)part.transform;
			rect.anchorMin = new Vector2((left ? 0f : 1f), 0.5f);
			rect.anchorMax = rect.anchorMin;
			rect.pivot = new Vector2((left ? 1f : 0f), 0.5f);
			rect.anchoredPosition = new Vector2((left ? -SideGap : SideGap), 0f);
			rect.sizeDelta = new Vector2(width, icon.sizeDelta.y);
			return(rect);
		}

		/// <summary>
		/// Makes a line of a side, centered across it - maybe a word before, a number, a coin and maybe a word after
		/// </summary>
		/// <param name="side">The side</param>
		/// <param name="template">The dialog's text the line's look like</param>
		/// <param name="coinSprite">The coin's icon</param>
		/// <param name="y">How far above the side's middle the line's middle is</param>
		/// <param name="before">The word before the number, or null</param>
		/// <param name="after">The word after the coin, or null</param>
		/// <param name="label">Set to the word before the number, or null with none</param>
		/// <returns>The line's number</returns>
		private static TMP_Text Line(RectTransform side, TMP_Text template, Sprite coinSprite, float y, string before, string after, out TMP_Text label)
		{
			Transform line = Row(side, y);
			label = ((before != null) ? Word(line, template, before) : null);
			TMP_Text number = Word(line, template, "");
			GameObject coinPart = new GameObject("Coin", typeof(RectTransform));
			coinPart.transform.SetParent(line, false);
			Image coin = coinPart.AddComponent<Image>();
			coin.sprite = coinSprite;
			coin.preserveAspect = true;
			coin.raycastTarget = false;
			LayoutElement size = coinPart.AddComponent<LayoutElement>();
			size.preferredWidth = CoinSize;
			size.preferredHeight = CoinSize;
			if (after != null)
			{
				Word(line, template, after);
			}
			return(number);
		}

		/// <summary>
		/// Makes a line of a side with only a word on it, centered across it
		/// </summary>
		/// <param name="side">The side</param>
		/// <param name="template">The dialog's text the line's look like</param>
		/// <param name="y">How far above the side's middle the line's middle is</param>
		/// <param name="text">What it says</param>
		private static void Label(RectTransform side, TMP_Text template, float y, string text)
		{
			Word(Row(side, y), template, text);
		}

		/// <summary>
		/// Makes a line across a side, its parts side by side and centered
		/// </summary>
		/// <param name="side">The side</param>
		/// <param name="y">How far above the side's middle the line's middle is</param>
		/// <returns>The line</returns>
		private static Transform Row(RectTransform side, float y)
		{
			GameObject line = new GameObject("Line", typeof(RectTransform));
			line.transform.SetParent(side, false);
			RectTransform rect = (RectTransform)line.transform;
			rect.anchorMin = new Vector2(0f, 0.5f);
			rect.anchorMax = new Vector2(1f, 0.5f);
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.anchoredPosition = new Vector2(0f, y);
			rect.sizeDelta = new Vector2(0f, LineHeight);
			HorizontalLayoutGroup layout = line.AddComponent<HorizontalLayoutGroup>();
			layout.childAlignment = TextAnchor.MiddleCenter;
			layout.spacing = PartGap;
			layout.childControlWidth = true;
			layout.childControlHeight = true;
			layout.childForceExpandWidth = false;
			layout.childForceExpandHeight = false;
			return(line.transform);
		}

		/// <summary>
		/// Makes a word of a line, as wide as its text
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="template">The dialog's text it looks like</param>
		/// <param name="text">What it says</param>
		/// <returns>The word</returns>
		private static TMP_Text Word(Transform line, TMP_Text template, string text)
		{
			TMP_Text word = MakeText(line, template, TextAlignmentOptions.Midline);
			word.fontSize = FontSize;
			word.overflowMode = TextOverflowModes.Overflow;
			word.text = text;
			return(word);
		}

		/// <summary>
		/// Checks whether the picker is open
		/// </summary>
		/// <returns>True when it is</returns>
		internal bool IsOpen()
		{
			return(root != null && root.activeSelf);
		}

		/// <summary>
		/// Checks whether an Enter key was pressed this frame to pick the count, so the game leaves the press alone (see
		/// KeyClaims)
		/// </summary>
		/// <param name="key">The Enter key - the main one or the keypad's</param>
		/// <returns>True when it was</returns>
		internal bool TakesEnter(KeyCode key)
		{
			return((IsOpen() || enterFrame == Time.frameCount) && KeyClaims.Down(key));
		}

		/// <summary>
		/// Opens the picker on an item, in front of everything else in its parent
		/// </summary>
		/// <param name="name">The item's name</param>
		/// <param name="icon">The item's icon</param>
		/// <param name="least">The fewest that can be picked</param>
		/// <param name="most">The most that can be picked</param>
		/// <param name="start">How many are picked when it opens</param>
		/// <param name="price">What one costs, as it's shown</param>
		/// <param name="totalName">What the count's coins are, before them - like "Cost:" for buying</param>
		/// <param name="total">What a count comes to, in coins</param>
		/// <param name="held">The coins the player has</param>
		/// <param name="done">What's done with the count once it's picked</param>
		internal void Open(string name, Sprite icon, int least, int most, int start, string price, string totalName, System.Func<int, int> total, int held, System.Action<int> done)
		{
			totalOf = total;
			accepted = done;
			typed = "";
			dialog.UpdateIcon(icon, name);
			if (title != null)
			{
				title.text = name;
			}
			each.text = price;
			totalLabel.text = totalName;
			coins.text = held.ToString();
			root.transform.SetAsLastSibling();
			root.SetActive(true);
			dialog.m_splitSlider.wholeNumbers = true;
			dialog.m_splitSlider.minValue = least;
			dialog.m_splitSlider.maxValue = most;
			dialog.SliderValue = Mathf.Clamp(start, least, most);
			ShowTotal();
		}

		/// <summary>
		/// Shows what the count picked comes to
		/// </summary>
		private void ShowTotal()
		{
			if (total != null && totalOf != null)
			{
				total.text = totalOf(Picked()).ToString();
			}
		}

		/// <summary>
		/// Gets the count picked
		/// </summary>
		/// <returns>How many</returns>
		private int Picked()
		{
			return(Mathf.RoundToInt(dialog.m_splitSlider.value));
		}

		/// <summary>
		/// Closes the picker without picking
		/// </summary>
		internal void Close()
		{
			accepted = null;
			totalOf = null;
			if (root != null)
			{
				root.SetActive(false);
			}
		}

		/// <summary>
		/// Takes the count picked, from the dialog's OK, closing the picker
		/// </summary>
		private void Accept()
		{
			System.Action<int> done = accepted;
			int count = Picked();
			Close();
			if (done != null)
			{
				done(count);
			}
		}

		/// <summary>
		/// Closes the picker from the dialog's Cancel
		/// </summary>
		private void Cancel()
		{
			Close();
		}

		/// <summary>
		/// While it's open, takes the keys the game's own dialog takes - typed digits making a number, which the count is
		/// set to as far as it goes, the left and right arrows for one fewer or more, Enter for OK, and Escape or the
		/// gamepad's back button for Cancel
		/// </summary>
		internal void Update()
		{
			if (!IsOpen())
			{
				return;
			}
			Slider slider = dialog.m_splitSlider;
			for (int digit = 0; digit < 10; digit++)
			{
				if (ZInput.GetKeyDown(KeyCode.Keypad0 + digit) || ZInput.GetKeyDown(KeyCode.Alpha0 + digit))
				{
					float timeout = ((InventoryGui.instance != null) ? InventoryGui.instance.m_splitNumInputTimeoutSec : 0.5f);
					if (Time.unscaledTime - lastTyped > timeout)
					{
						typed = "";
					}
					lastTyped = Time.unscaledTime;
					typed += digit;
					if (int.TryParse(typed, out int number))
					{
						dialog.SliderValue = Mathf.Clamp(number, slider.minValue, slider.maxValue);
					}
				}
			}
			if (ZInput.GetKeyDown(KeyCode.LeftArrow) && slider.value > slider.minValue)
			{
				dialog.SliderValue = slider.value - 1f;
			}
			if (ZInput.GetKeyDown(KeyCode.RightArrow) && slider.value < slider.maxValue)
			{
				dialog.SliderValue = slider.value + 1f;
			}
			if (KeyClaims.Down(KeyCode.KeypadEnter) || KeyClaims.Down(KeyCode.Return))
			{
				enterFrame = Time.frameCount;
				Accept();
				return;
			}
			if (ZInput.GetButtonDown("JoyButtonB") || ZInput.GetKeyDown(KeyCode.Escape))
			{
				ZInput.ResetButtonStatus("JoyButtonB");
				Cancel();
			}
		}
	}
}
