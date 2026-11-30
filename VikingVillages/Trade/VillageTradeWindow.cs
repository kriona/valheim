using System.Collections.Generic;
using Kriona.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static VikingVillages.TradeWindowParts;

namespace VikingVillages
{
	/// <summary>
	/// Trading with an NPC viking for its village, opened with TradeKey while looking at it - a window like a wandering
	/// merchant's (see TraderWindow), built from a copy of Haldor's store, with what the viking sells in its top half,
	/// each with a Buy button, and what it wants in its bottom half, each with a Sell button, in alphabetical order in
	/// columns, the player's coins at the top and the viking's under the bottom half's heading (see
	/// VillageLife.PlayerTradeOffer)
	/// </summary>
	/// <remarks>
	/// Each row trades a set at a time, at a merchant's price. The viking's owner works out what it offers and makes
	/// each trade, so the window asks it and opens once it answers, and the player pays or hands over their side of a
	/// trade first, getting it back when the owner turns it down. A button that's off says why when pointed at. The
	/// game counts the window as Haldor's store being open (see TraderWindowPatches)
	/// </remarks>
	internal class VillageTradeWindow : MonoBehaviour
	{
		/// <summary>
		/// The key that opens the trade - the game's emote key too, which it takes over while the player looks at a viking
		/// they can trade with (see VillageTradeEmotePatch)
		/// </summary>
		public const KeyCode TradeKey = KeyCode.T;

		/// <summary>
		/// How many columns each half's rows are in, how tall a row is, how wide its button is, and how tall a half's
		/// heading is
		/// </summary>
		private const int Columns = 3;
		private const float RowHeight = 64f;
		private const float ButtonWidth = 72f;
		private const float Gap = 8f;
		private const float HeadingHeight = 32f;

		/// <summary>
		/// How many rows a notch of the mouse wheel scrolls
		/// </summary>
		private const int ScrollRows = 2;

		/// <summary>
		/// How long a notice shows in place of the window's title, in seconds (see Notice)
		/// </summary>
		private const float NoticeTime = 3f;

		/// <summary>
		/// How far the player can get from the viking before the window closes, in meters, how often it's updated and the
		/// viking told the player is still trading, how often the viking is asked what it offers now, and how long the
		/// key waits on the viking's answer before it asks again, in seconds
		/// </summary>
		private const float HideDistance = 5f;
		private const float RefreshInterval = 0.5f;
		private const float OfferInterval = 3f;
		private const float AskWait = 3f;

		/// <summary>
		/// How dim a row is when the player can't trade it, the color of a price they can't afford, of a row's second line
		/// and of a row's background, which tints the store's light row sprite dark so its text stands out
		/// </summary>
		private const float NoTradeAlpha = 0.25f;
		private static readonly Color TooDear = new Color(1f, 0.3f, 0.3f);
		private const string NoteColor = "#B0B0B0";
		private static readonly Color RowColor = new Color(0.16f, 0.13f, 0.1f, 0.9f);

		/// <summary>
		/// The window, once it's built, and how many frames it has been closed
		/// </summary>
		private static VillageTradeWindow instance;
		private static int hiddenFrames = 100;

		/// <summary>
		/// The viking the key last asked to trade, and when, while its answer hasn't come
		/// </summary>
		private static VillageLife asking;
		private static float askedAt;

		/// <summary>
		/// The trades waiting on the viking's answer, by their number
		/// </summary>
		private static readonly Dictionary<int, Pending> pending = new Dictionary<int, Pending>();
		private static int nextRequest = 1;

		/// <summary>
		/// A trade waiting on the viking's answer - what it's for, how many, what was paid or will be, and whether the
		/// player is selling
		/// </summary>
		private class Pending
		{
			public string Prefab;
			public int Count;
			public int Price;
			public bool Selling;
		}

		/// <summary>
		/// One row of the window - an item the viking sells or wants, its item and name, and the parts that change
		/// </summary>
		private class Row
		{
			public VillageTradeOffer.Line Line;
			public ItemDrop.ItemData Item;
			public string Name;
			public GameObject Cell;
			public Button Button;
			public UITooltip Tip;
			public TMP_Text Label;
			public TMP_Text Price;
			public CanvasGroup Whole;
		}

		/// <summary>
		/// One half of the window - its heading, the scrolling area its rows go in, the line shown when it has none, its
		/// rows and whether they're the player's to sell
		/// </summary>
		private class Half
		{
			public RectTransform Area;
			public RectTransform Content;
			public GridLayoutGroup Grid;
			public TMP_Text Heading;
			public TMP_Text Empty;
			public readonly List<Row> Rows = new List<Row>();
			public bool Selling;
		}

		/// <summary>
		/// The window's panel, title and halves, and what its rows are made from
		/// </summary>
		private GameObject panel;
		private TMP_Text title;
		private TMP_Text coinText;
		private Half sells;
		private Half wants;
		private GameObject buttonTemplate;
		private Image backgroundTemplate;
		private TMP_Text nameTemplate;
		private TMP_Text priceTemplate;
		private Sprite coinSprite;
		private GameObject tooltipPrefab;
		private RectTransform tooltipAnchor;

		/// <summary>
		/// The window's title - the viking's name - and until when a notice shows in its place, or 0 while none does
		/// </summary>
		private string titleText = "";
		private float noticeUntil;

		/// <summary>
		/// The viking it trades with, what it offers, and when the window is next updated and the viking next asked what it
		/// offers, in Time.time seconds
		/// </summary>
		private VillageLife viking;
		private VillageTradeOffer offer;
		private float nextRefresh;
		private float nextOffer;

		/// <summary>
		/// The frame the window opened in, whose TradeKey press opened it rather than closing it - a viking this client
		/// owns answers within the frame the key was pressed (see Update)
		/// </summary>
		private int shownFrame = -1;

		/// <summary>
		/// Checks whether the window is open, or closed only this frame or the last, the way the game checks its store,
		/// so the key that closes it doesn't also open the menu or the trade again
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool IsVisible()
		{
			return(instance != null && hiddenFrames <= 1);
		}

		/// <summary>
		/// Finds the viking the player looks at when they can trade with it (see VillageLife.CanTradeWith)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>Its life, or null when they look at none</returns>
		private static VillageLife Hovered(Player player)
		{
			Character hovered = ((player != null) ? player.GetHoverCreature() : null);
			VillageLife life = ((hovered != null) ? hovered.GetComponent<VillageLife>() : null);
			return((life != null && life.CanTradeWith(player)) ? life : null);
		}

		/// <summary>
		/// Checks whether TradeKey was pressed this frame to trade with the viking the local player looks at, so the game
		/// leaves the press alone (see VillageTradeEmotePatch)
		/// </summary>
		/// <returns>True when it was</returns>
		public static bool TakesKey()
		{
			Player player = Player.m_localPlayer;
			return(player != null && ZInput.GetKeyDown(TradeKey, false) && !IsVisible() && Hovered(player) != null);
		}

		/// <summary>
		/// Gets the prompt to trade with a viking the local player looks at, the way the game's hover text does
		/// </summary>
		/// <param name="life">The viking's life</param>
		/// <returns>The prompt, or "" when they can't trade with it</returns>
		public static string Prompt(VillageLife life)
		{
			if (life == null || !life.CanTradeWith(Player.m_localPlayer))
			{
				return("");
			}
			return("[<color=yellow><b>" + TradeKey + "</b></color>] Trade");
		}

		/// <summary>
		/// Asks the viking the player looks at to trade when TradeKey is pressed - once at a time for each viking until it
		/// answers or AskWait passes - call it from the plugin's Update
		/// </summary>
		public static void UpdateKey()
		{
			Player player = Player.m_localPlayer;
			if (player == null || !ZInput.GetKeyDown(TradeKey, false) || !player.TakeInput() || IsVisible() || InventoryGui.IsVisible())
			{
				return;
			}
			VillageLife life = Hovered(player);
			if (life == null || (asking == life && Time.time - askedAt < AskWait))
			{
				return;
			}
			asking = life;
			askedAt = Time.time;
			life.AskPlayerTrade(false);
		}

		/// <summary>
		/// Takes the viking's answer to what it offers - opening the window on it, when the key asked, or bringing the open
		/// window up to date, closing it once the viking can't trade any more. An offer the key asked for that's turned
		/// down needs nothing, since the viking says why
		/// </summary>
		/// <param name="life">The viking's life</param>
		/// <param name="refresh">Whether the open window asked</param>
		/// <param name="text">What it offers, written by VillageTradeOffer.Write, or "" when it turned the player down</param>
		public static void Offered(VillageLife life, bool refresh, string text)
		{
			if (refresh)
			{
				if (!IsOpen() || instance.viking != life)
				{
					return;
				}
				if (string.IsNullOrEmpty(text))
				{
					instance.Hide();
					Message(VikingNames.Get(life.GetComponent<Character>()) + " has stopped trading");
					return;
				}
				instance.SetOffer(VillageTradeOffer.Read(text));
				return;
			}
			if (asking != life)
			{
				return;
			}
			asking = null;
			if (string.IsNullOrEmpty(text) || StoreGui.instance == null || Player.m_localPlayer == null)
			{
				return;
			}
			if (instance == null)
			{
				GameObject holder = new GameObject("VikingVillagesTradeWindow");
				holder.transform.SetParent(StoreGui.instance.transform, false);
				instance = holder.AddComponent<VillageTradeWindow>();
				instance.Build();
			}
			instance.Show(life, VillageTradeOffer.Read(text));
		}

		/// <summary>
		/// Shows a message in the middle of the screen
		/// </summary>
		/// <param name="text">The message</param>
		private static void Message(string text)
		{
			Player player = Player.m_localPlayer;
			if (player != null)
			{
				player.Message(MessageHud.MessageType.Center, text);
			}
		}

		/// <summary>
		/// Builds the window from a copy of Haldor's store - its frame, title and coins kept, its list and buttons put away,
		/// and a half for what the viking sells above one for what it wants in their place
		/// </summary>
		private void Build()
		{
			StoreGui store = StoreGui.instance;
			panel = Object.Instantiate(store.m_rootPanel, store.m_rootPanel.transform.parent);
			panel.name = "VikingVillagesTrade";
			panel.SetActive(false);
			foreach (string hidden in new[] { "SellPanel", "ItemList", "BuyButton" })
			{
				Transform child = panel.transform.Find(hidden);
				if (child != null)
				{
					child.gameObject.SetActive(false);
				}
			}
			RectTransform frame = (RectTransform)panel.transform;
			frame.anchorMin = new Vector2(0.08f, 0.08f);
			frame.anchorMax = new Vector2(0.92f, 0.92f);
			frame.pivot = new Vector2(0.5f, 0.5f);
			frame.offsetMin = Vector2.zero;
			frame.offsetMax = Vector2.zero;
			foreach (string stretched in new[] { "border (1)", "bkg" })
			{
				Transform child = panel.transform.Find(stretched);
				if (child != null)
				{
					Fill((RectTransform)child, 0f, 0f, 0f, 0f);
				}
			}
			Transform topic = panel.transform.Find("topic");
			title = ((topic != null) ? topic.GetComponent<TMP_Text>() : null);
			if (topic != null)
			{
				Place((RectTransform)topic, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(600f, 40f));
			}
			Transform coins = panel.transform.Find("coins");
			if (coins != null)
			{
				Place((RectTransform)coins, new Vector2(1f, 1f), new Vector2(-24f, -14f), ((RectTransform)coins).sizeDelta);
				Transform count = coins.Find("coins");
				coinText = ((count != null) ? count.GetComponent<TMP_Text>() : null);
			}
			Transform anchor = panel.transform.Find("TooltipAnchor");
			tooltipAnchor = ((anchor != null) ? (RectTransform)anchor : null);
			GameObject element = store.m_listElement;
			backgroundTemplate = Child<Image>(element.transform, "bkg");
			nameTemplate = Child<TMP_Text>(element.transform, "name");
			priceTemplate = Child<TMP_Text>(element.transform, "price");
			Image coinIcon = Child<Image>(element.transform, "coin icon");
			coinSprite = ((coinIcon != null) ? coinIcon.sprite : null);
			UITooltip tip = element.GetComponent<UITooltip>();
			tooltipPrefab = ((tip != null) ? tip.m_tooltipPrefab : null);
			buttonTemplate = store.m_buyButton.gameObject;
			sells = BuildHalf(store, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(24f, 8f), new Vector2(-24f, -60f), "Nothing for sale", false);
			wants = BuildHalf(store, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(24f, 24f), new Vector2(-24f, -8f), "Nothing wanted", true);
		}

		/// <summary>
		/// Builds one half of the window - its heading at the top, and under it a scrolling area its rows go in - masked,
		/// scrolled by the mouse wheel and a copy of the store's scrollbar, with a grid that grows with its rows and fills
		/// each column top to bottom before the next - and the line shown in it when it has no rows
		/// </summary>
		/// <param name="store">Haldor's store</param>
		/// <param name="anchorMin">Where its bottom left corner is, as a share of the window's size</param>
		/// <param name="anchorMax">Where its top right corner is, as a share of the window's size</param>
		/// <param name="offsetMin">How far in from its bottom left corner it starts</param>
		/// <param name="offsetMax">How far in from its top right corner it ends</param>
		/// <param name="empty">What it says when it has no rows</param>
		/// <param name="selling">Whether its rows are the player's to sell</param>
		/// <returns>The half</returns>
		private Half BuildHalf(StoreGui store, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, string empty, bool selling)
		{
			Half half = new Half { Selling = selling };
			GameObject box = new GameObject(selling ? "Wanted" : "ForSale", typeof(RectTransform));
			box.transform.SetParent(panel.transform, false);
			RectTransform boxRect = (RectTransform)box.transform;
			boxRect.anchorMin = anchorMin;
			boxRect.anchorMax = anchorMax;
			boxRect.pivot = new Vector2(0.5f, 0.5f);
			boxRect.offsetMin = offsetMin;
			boxRect.offsetMax = offsetMax;
			half.Heading = MakeText(box.transform, nameTemplate, TextAlignmentOptions.MidlineLeft);
			RectTransform heading = (RectTransform)half.Heading.transform;
			heading.anchorMin = new Vector2(0f, 1f);
			heading.anchorMax = new Vector2(1f, 1f);
			heading.pivot = new Vector2(0.5f, 1f);
			heading.offsetMin = new Vector2(4f, -HeadingHeight);
			heading.offsetMax = Vector2.zero;
			GameObject area = new GameObject("Wares", typeof(RectTransform));
			area.transform.SetParent(box.transform, false);
			half.Area = (RectTransform)area.transform;
			Fill(half.Area, 0f, 0f, 24f, HeadingHeight + 2f);
			area.AddComponent<RectMask2D>();
			Image back = area.AddComponent<Image>();
			back.color = new Color(0f, 0f, 0f, 0.25f);
			ScrollRect scroll = area.AddComponent<ScrollRect>();
			scroll.horizontal = false;
			scroll.vertical = true;
			scroll.movementType = ScrollRect.MovementType.Clamped;
			scroll.scrollSensitivity = 0f;
			scroll.viewport = half.Area;
			GameObject list = new GameObject("Content", typeof(RectTransform));
			list.transform.SetParent(area.transform, false);
			half.Content = (RectTransform)list.transform;
			half.Content.anchorMin = new Vector2(0f, 1f);
			half.Content.anchorMax = new Vector2(1f, 1f);
			half.Content.pivot = new Vector2(0.5f, 1f);
			half.Content.offsetMin = Vector2.zero;
			half.Content.offsetMax = Vector2.zero;
			half.Grid = list.AddComponent<GridLayoutGroup>();
			half.Grid.spacing = new Vector2(Gap, Gap * 0.75f);
			half.Grid.padding = new RectOffset(6, 6, 6, 6);
			half.Grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			half.Grid.constraintCount = Columns;
			half.Grid.startAxis = GridLayoutGroup.Axis.Vertical;
			half.Grid.cellSize = new Vector2(300f, RowHeight);
			ContentSizeFitter fitter = list.AddComponent<ContentSizeFitter>();
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			scroll.content = half.Content;
			if (store.m_listScroll != null)
			{
				GameObject bar = Object.Instantiate(store.m_listScroll.gameObject, box.transform);
				RectTransform barRect = (RectTransform)bar.transform;
				barRect.anchorMin = new Vector2(1f, 0f);
				barRect.anchorMax = new Vector2(1f, 1f);
				barRect.pivot = new Vector2(1f, 0.5f);
				barRect.offsetMin = new Vector2(-16f, 0f);
				barRect.offsetMax = new Vector2(0f, -(HeadingHeight + 2f));
				Scrollbar scrollbar = bar.GetComponent<Scrollbar>();
				scrollbar.onValueChanged = new Scrollbar.ScrollEvent();
				scroll.verticalScrollbar = scrollbar;
				scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
			}
			half.Empty = MakeText(box.transform, nameTemplate, TextAlignmentOptions.Center);
			Fill((RectTransform)half.Empty.transform, 0f, 0f, 24f, HeadingHeight + 2f);
			half.Empty.text = "<color=" + NoteColor + ">" + empty + "</color>";
			return(half);
		}

		/// <summary>
		/// Opens the window on what a viking offers
		/// </summary>
		/// <param name="life">The viking's life</param>
		/// <param name="offered">What it offers</param>
		private void Show(VillageLife life, VillageTradeOffer offered)
		{
			viking = life;
			string name = VikingNames.Get(life.GetComponent<Character>());
			titleText = ((name.Length > 0) ? name + " - " : "") + "Trade";
			noticeUntil = 0f;
			if (title != null)
			{
				title.text = titleText;
			}
			ZInput.ResetButtonStatus("Use");
			offer = null;
			sells.Content.anchoredPosition = Vector2.zero;
			wants.Content.anchoredPosition = Vector2.zero;
			panel.SetActive(true);
			hiddenFrames = 0;
			shownFrame = Time.frameCount;
			nextRefresh = 0f;
			nextOffer = Time.time + OfferInterval;
			SetOffer(offered);
		}

		/// <summary>
		/// Closes the window
		/// </summary>
		private void Hide()
		{
			panel.SetActive(false);
			viking = null;
			offer = null;
			UITooltip.HideTooltip();
		}

		/// <summary>
		/// Closes the window and gives the player back what they handed over for every trade still waiting on the
		/// viking's answer - the coins of a buy, the items of a sale - for when the mod is turned off and the answers
		/// would be dropped
		/// </summary>
		public static void TurnOff()
		{
			if (IsOpen())
			{
				instance.Hide();
			}
			Player player = Player.m_localPlayer;
			if (player != null)
			{
				foreach (Pending trade in pending.Values)
				{
					if (trade.Selling)
					{
						TraderTrade.Give(player.GetInventory(), trade.Prefab, trade.Count, player.transform.position);
					}
					else
					{
						TraderTrade.Give(player.GetInventory(), TraderTrade.CoinPrefab, trade.Price, player.transform.position);
					}
				}
			}
			pending.Clear();
			asking = null;
		}

		/// <summary>
		/// Checks whether the window is built and open
		/// </summary>
		/// <returns>True when it is</returns>
		private static bool IsOpen()
		{
			return(instance != null && instance.panel != null && instance.panel.activeSelf);
		}

		/// <summary>
		/// Takes what the viking offers now - making the rows again when it sells or wants other things than before, or
		/// else only bringing the rows' numbers up to date, so the halves keep where they were scrolled to and what's
		/// pointed at
		/// </summary>
		/// <param name="offered">What it offers</param>
		private void SetOffer(VillageTradeOffer offered)
		{
			bool same = (offer != null && SameItems(sells.Rows, offered.Sells) && SameItems(wants.Rows, offered.Wants));
			offer = offered;
			if (same)
			{
				foreach (Row row in sells.Rows)
				{
					row.Line = VillageTradeOffer.Find(offer.Sells, row.Line.Prefab);
				}
				foreach (Row row in wants.Rows)
				{
					row.Line = VillageTradeOffer.Find(offer.Wants, row.Line.Prefab);
				}
			}
			else
			{
				BuildRows(sells, offer.Sells);
				BuildRows(wants, offer.Wants);
			}
			Refresh();
		}

		/// <summary>
		/// Checks whether a half's rows are for the same items as a list of the offer's
		/// </summary>
		/// <param name="rows">The half's rows</param>
		/// <param name="lines">The offer's items</param>
		/// <returns>True when they are</returns>
		private static bool SameItems(List<Row> rows, List<VillageTradeOffer.Line> lines)
		{
			if (rows.Count != lines.Count)
			{
				return(false);
			}
			foreach (Row row in rows)
			{
				if (VillageTradeOffer.Find(lines, row.Line.Prefab) == null)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Makes a half's rows again - one for each of the offer's items the game has, in alphabetical order
		/// </summary>
		/// <param name="half">The half</param>
		/// <param name="lines">The offer's items</param>
		private void BuildRows(Half half, List<VillageTradeOffer.Line> lines)
		{
			foreach (Row row in half.Rows)
			{
				Object.Destroy(row.Cell);
			}
			half.Rows.Clear();
			foreach (VillageTradeOffer.Line line in lines)
			{
				ItemDrop.ItemData item = Merchant.ItemData(line.Prefab);
				if (item == null)
				{
					continue;
				}
				string name = Localization.instance.Localize(item.m_shared.m_name) + ((line.Set > 1) ? " x" + line.Set : "");
				half.Rows.Add(new Row { Line = line, Item = item, Name = name });
			}
			half.Rows.Sort((Row a, Row b) => string.Compare(a.Name, b.Name, System.StringComparison.CurrentCultureIgnoreCase));
			foreach (Row row in half.Rows)
			{
				MakeRow(half, row);
			}
			half.Empty.gameObject.SetActive(half.Rows.Count == 0);
		}

		/// <summary>
		/// Makes a row's parts - its background, its icon, name, how many are offered and its price, which tell what the
		/// item is when pointed at, and a Buy or Sell button on its right
		/// </summary>
		/// <param name="half">The half it's in</param>
		/// <param name="row">The row</param>
		private void MakeRow(Half half, Row row)
		{
			GameObject cell = new GameObject("Ware", typeof(RectTransform));
			cell.transform.SetParent(half.Content, false);
			row.Cell = cell;
			row.Whole = cell.AddComponent<CanvasGroup>();
			Image background = cell.AddComponent<Image>();
			if (backgroundTemplate != null)
			{
				background.sprite = backgroundTemplate.sprite;
				background.type = backgroundTemplate.type;
			}
			background.color = RowColor;
			bool selling = half.Selling;
			row.Button = TradeWindowParts.MakeButton(buttonTemplate, cell.transform, (selling ? "Sell" : "Buy"));
			Place((RectTransform)row.Button.transform, new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(ButtonWidth, RowHeight - 16f));
			row.Button.onClick.AddListener(() =>
			{
				if (selling)
				{
					Sell(row);
				}
				else
				{
					Buy(row);
				}
			});
			row.Tip = row.Button.GetComponent<UITooltip>();
			GameObject body = new GameObject("Body", typeof(RectTransform));
			body.transform.SetParent(cell.transform, false);
			Fill((RectTransform)body.transform, 6f, 2f, ButtonWidth + 12f, 2f);
			Image hover = body.AddComponent<Image>();
			hover.color = new Color(0f, 0f, 0f, 0f);
			UITooltip tooltip = body.AddComponent<UITooltip>();
			tooltip.m_tooltipPrefab = tooltipPrefab;
			tooltip.Set(row.Item.m_shared.m_name, row.Item.GetTooltip(row.Line.Set), tooltipAnchor);
			GameObject iconPart = new GameObject("Icon", typeof(RectTransform));
			iconPart.transform.SetParent(body.transform, false);
			Place((RectTransform)iconPart.transform, new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(RowHeight - 20f, RowHeight - 20f));
			Image icon = iconPart.AddComponent<Image>();
			icon.preserveAspect = true;
			icon.raycastTarget = false;
			icon.sprite = row.Item.GetIcon();
			row.Label = MakeText(body.transform, nameTemplate, TextAlignmentOptions.MidlineLeft);
			Fill((RectTransform)row.Label.transform, RowHeight - 12f, 0f, 70f, 0f);
			GameObject coinPart = new GameObject("Coin", typeof(RectTransform));
			coinPart.transform.SetParent(body.transform, false);
			Place((RectTransform)coinPart.transform, new Vector2(1f, 0.5f), new Vector2(-2f, 0f), new Vector2(20f, 20f));
			Image coin = coinPart.AddComponent<Image>();
			coin.sprite = coinSprite;
			coin.preserveAspect = true;
			coin.raycastTarget = false;
			row.Price = MakeText(body.transform, priceTemplate, TextAlignmentOptions.MidlineRight);
			Place((RectTransform)row.Price.transform, new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(48f, RowHeight - 16f));
			row.Price.text = row.Line.Price.ToString();
		}

		/// <summary>
		/// Updates the window - the player's coins, the viking's under the bottom half's heading, and every row: how many
		/// the viking offers, whether the player can trade a set and why not, the price in red when they can't afford it
		/// and the whole row dimmed when they can't trade it - and the rows' width to share each half's columns
		/// </summary>
		private void Refresh()
		{
			Player player = Player.m_localPlayer;
			if (player == null || offer == null)
			{
				return;
			}
			Inventory inventory = player.GetInventory();
			int coins = TraderTrade.Coins(inventory);
			if (coinText != null)
			{
				coinText.text = coins.ToString();
			}
			sells.Heading.text = "For Sale";
			wants.Heading.text = "Wanted <size=75%><color=" + NoteColor + ">- " + offer.Coins + " coins to spend</color></size>";
			foreach (Half half in new[] { sells, wants })
			{
				float width = half.Area.rect.width;
				if (width > 0f)
				{
					half.Grid.cellSize = new Vector2(Mathf.Max(200f, (width - 12f - Gap * (Columns - 1)) / Columns), RowHeight);
				}
			}
			foreach (Row row in sells.Rows)
			{
				int left = row.Line.Sets;
				bool any = (left > 0);
				bool afford = (coins >= row.Line.Price);
				bool room = TraderTrade.HasRoom(inventory, row.Line.Prefab, row.Line.Set);
				bool canBuy = (any && afford && room);
				SetButton(row.Button, row.Tip, canBuy, (!any ? "None left" : (!afford ? "Not enough coins" : "No room in your inventory")));
				row.Label.text = row.Name + "\n<size=75%><color=" + NoteColor + ">" + (left * row.Line.Set) + " for sale</color>";
				row.Price.color = ((afford || !any) ? PriceColor() : TooDear);
				row.Whole.alpha = (canBuy ? 1f : NoTradeAlpha);
			}
			foreach (Row row in wants.Rows)
			{
				int left = row.Line.Sets;
				int held = TraderTrade.Sellable(inventory, row.Line.Prefab);
				bool any = (left > 0);
				bool canSell = (any && held >= row.Line.Set);
				SetButton(row.Button, row.Tip, canSell, (!any ? "They want no more" : ((held > 0) ? "You have fewer than " + row.Line.Set + " to sell" : "You have none to sell")));
				row.Label.text = row.Name + "\n<size=75%><color=" + NoteColor + ">Wants " + (left * row.Line.Set) + "</color>";
				row.Price.color = PriceColor();
				row.Whole.alpha = (canSell ? 1f : NoTradeAlpha);
			}
		}

		/// <summary>
		/// Gets the color of a price the player can afford - the store's own
		/// </summary>
		/// <returns>The color</returns>
		private Color PriceColor()
		{
			return((priceTemplate != null) ? priceTemplate.color : Color.white);
		}

		/// <summary>
		/// Turns a button on or off, saying why it's off when pointed at
		/// </summary>
		/// <param name="button">The button</param>
		/// <param name="tip">Its tooltip, or null</param>
		/// <param name="on">Whether it's on</param>
		/// <param name="why">Why it's off</param>
		private void SetButton(Button button, UITooltip tip, bool on, string why)
		{
			button.interactable = on;
			if (tip != null)
			{
				tip.m_tooltipPrefab = ((tip.m_tooltipPrefab != null) ? tip.m_tooltipPrefab : tooltipPrefab);
				tip.Set("", (on ? "" : why), tooltipAnchor);
			}
		}

		/// <summary>
		/// Buys a set of what the viking sells - paying for it and asking the viking for it (see Traded), counting it off
		/// the row meanwhile so it isn't bought twice
		/// </summary>
		/// <param name="row">The row</param>
		private void Buy(Row row)
		{
			Player player = Player.m_localPlayer;
			if (player == null || viking == null || !row.Button.interactable)
			{
				return;
			}
			VillageTradeOffer.Line line = row.Line;
			if (!TraderTrade.Pay(player.GetInventory(), line.Price))
			{
				return;
			}
			int request = nextRequest++;
			pending[request] = new Pending { Prefab = line.Prefab, Count = line.Set, Price = line.Price, Selling = false };
			line.Sets--;
			viking.AskPlayerBuy(request, line.Prefab, 1, line.Price);
			Refresh();
		}

		/// <summary>
		/// Sells the viking a set of what it wants - taking it from the player's inventory across their stacks (see
		/// TraderTrade.Take) and asking the viking to pay for it (see Traded), counting it off the row meanwhile so it
		/// isn't sold twice
		/// </summary>
		/// <param name="row">The row</param>
		private void Sell(Row row)
		{
			Player player = Player.m_localPlayer;
			if (player == null || viking == null || !row.Button.interactable)
			{
				return;
			}
			VillageTradeOffer.Line line = row.Line;
			if (TraderTrade.Take(player.GetInventory(), line.Prefab, line.Set) == 0)
			{
				return;
			}
			int request = nextRequest++;
			pending[request] = new Pending { Prefab = line.Prefab, Count = line.Set, Price = line.Price, Selling = true };
			line.Sets--;
			viking.AskPlayerSell(request, line.Prefab, 1, line.Price);
			Refresh();
		}

		/// <summary>
		/// Takes the viking's answer to a trade - for a buy, giving the player the set, or their coins back when the
		/// viking no longer has it, and for a sale, paying them, or giving them the set back when the viking no longer
		/// wants it or can't pay - and brings the open window up to date with what it offers now
		/// </summary>
		/// <param name="life">The viking's life</param>
		/// <param name="request">The trade's number</param>
		/// <param name="done">Whether it went through</param>
		/// <param name="text">What the viking offers now, written by VillageTradeOffer.Write, or "" when it can't trade</param>
		public static void Traded(VillageLife life, int request, bool done, string text)
		{
			if (!pending.TryGetValue(request, out Pending trade))
			{
				return;
			}
			pending.Remove(request);
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return;
			}
			Inventory inventory = player.GetInventory();
			ItemDrop.ItemData item = Merchant.ItemData(trade.Prefab);
			string name = ((item != null) ? Localization.instance.Localize(item.m_shared.m_name) : trade.Prefab);
			if (trade.Selling)
			{
				if (done)
				{
					TraderTrade.Give(inventory, TraderTrade.CoinPrefab, trade.Price, player.transform.position);
					string sold = ((trade.Count > 1) ? trade.Count + "x" : "") + ((item != null) ? item.m_shared.m_name : trade.Prefab);
					player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$msg_sold", sold, trade.Price.ToString()), 0, (item != null) ? item.GetIcon() : null);
					PlaySell();
				}
				else
				{
					TraderTrade.Give(inventory, trade.Prefab, trade.Count, player.transform.position);
					Notice("They can't buy " + name + " now");
				}
			}
			else if (done)
			{
				TraderTrade.Give(inventory, trade.Prefab, trade.Count, player.transform.position);
				if (item != null)
				{
					player.ShowPickupMessage(item, trade.Count);
				}
				Notice("Bought " + name + ((trade.Count > 1) ? " x" + trade.Count : ""));
				PlayBuy();
			}
			else
			{
				TraderTrade.Give(inventory, TraderTrade.CoinPrefab, trade.Price, player.transform.position);
				Notice(name + " is no longer for sale");
			}
			if (IsOpen() && instance.viking == life && !string.IsNullOrEmpty(text))
			{
				instance.SetOffer(VillageTradeOffer.Read(text));
			}
			else if (IsOpen())
			{
				instance.Refresh();
			}
		}

		/// <summary>
		/// Tells the player how a trade went - in place of the window's title for NoticeTime, or in the middle of the
		/// screen once they've closed it
		/// </summary>
		/// <param name="text">What to tell them</param>
		private static void Notice(string text)
		{
			if (IsOpen() && instance.title != null)
			{
				instance.title.text = text;
				instance.noticeUntil = Time.time + NoticeTime;
				return;
			}
			Message(text);
		}

		/// <summary>
		/// Puts the viking's name back in the window's title once a notice has shown for NoticeTime
		/// </summary>
		private void EndNotice()
		{
			if (noticeUntil > 0f && Time.time >= noticeUntil)
			{
				noticeUntil = 0f;
				if (title != null)
				{
					title.text = titleText;
				}
			}
		}

		/// <summary>
		/// Plays the store's sound for buying
		/// </summary>
		private static void PlayBuy()
		{
			if (StoreGui.instance != null)
			{
				StoreGui.instance.m_buyEffects.Create(StoreGui.instance.transform.position, Quaternion.identity);
			}
		}

		/// <summary>
		/// Plays the store's sound for selling - the coins'
		/// </summary>
		private static void PlaySell()
		{
			if (StoreGui.instance != null)
			{
				StoreGui.instance.m_sellEffects.Create(StoreGui.instance.transform.position, Quaternion.identity);
			}
		}

		/// <summary>
		/// Scrolls the half the mouse is over ScrollRows rows for each frame the mouse wheel turns, up or down by which way
		/// it turned - the game's wheel input comes a notch a frame, in amounts too small for the ScrollRect's own
		/// scrolling
		/// </summary>
		/// <param name="wheel">How far the wheel turned this frame, from the game's input</param>
		private void Scroll(float wheel)
		{
			if (wheel == 0f)
			{
				return;
			}
			Canvas canvas = panel.GetComponentInParent<Canvas>();
			Camera camera = ((canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null);
			Vector2 pointer = ZInput.pointerPosition;
			foreach (Half half in new[] { sells, wants })
			{
				if (!RectTransformUtility.RectangleContainsScreenPoint(half.Area, pointer, camera))
				{
					continue;
				}
				float step = ScrollRows * (RowHeight + half.Grid.spacing.y);
				float most = Mathf.Max(0f, half.Content.rect.height - half.Area.rect.height);
				Vector2 at = half.Content.anchoredPosition;
				at.y = Mathf.Clamp(at.y - Mathf.Sign(wheel) * step, 0f, most);
				half.Content.anchoredPosition = at;
			}
		}

		/// <summary>
		/// While the mod is on, counts the frames it's been closed, and while it's open, closes it once the player dies,
		/// walks away from the viking, opens their inventory or map, or presses Escape, the use key, TradeKey or the gamepad's back button -
		/// and puts the title back after a notice, scrolls the halves by the mouse wheel, every RefreshInterval closes it
		/// once the viking's in danger (see VillageLife.InDanger), or else tells the viking the player is still trading,
		/// so it holds still (see VillageLife.HoldForTrade), and updates the rows, and every OfferInterval asks the
		/// viking what it offers now
		/// </summary>
		private void Update()
		{
			if (!ModSwitch.IsOn)
			{
				return;
			}
			if (panel == null || !panel.activeSelf)
			{
				hiddenFrames++;
				return;
			}
			hiddenFrames = 0;
			EndNotice();
			Player player = Player.m_localPlayer;
			Character character = ((viking != null) ? viking.GetComponent<Character>() : null);
			if (player == null || player.IsDead() || player.InCutscene() || character == null || character.IsDead() || Vector3.Distance(viking.transform.position, player.transform.position) > HideDistance || InventoryGui.IsVisible() || Minimap.IsOpen())
			{
				Hide();
				return;
			}
			bool typing = ((Chat.instance != null && Chat.instance.HasFocus()) || Console.IsVisible() || Menu.IsVisible());
			if (!typing && Time.frameCount != shownFrame && (ZInput.GetButtonDown("JoyButtonB") || ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("Use") || ZInput.GetKeyDown(TradeKey, false)))
			{
				ZInput.ResetButtonStatus("JoyButtonB");
				ZInput.ResetButtonStatus("Use");
				Hide();
				return;
			}
			if (!typing)
			{
				Scroll(ZInput.GetMouseScrollWheel());
			}
			if (Time.time >= nextRefresh)
			{
				nextRefresh = Time.time + RefreshInterval;
				if (viking.InDanger())
				{
					string name = VikingNames.Get(character);
					Hide();
					Message(((name.Length > 0) ? name : "The Viking") + " won't trade with danger about");
					return;
				}
				viking.HoldForTrade();
				Refresh();
			}
			if (Time.time >= nextOffer)
			{
				nextOffer = Time.time + OfferInterval;
				viking.AskPlayerTrade(true);
			}
		}
	}
}
