using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VikingVillages
{
	/// <summary>
	/// A wandering merchant's wares, opened by talking to them - a window like Haldor's store, built from a copy of it,
	/// that takes up most of the screen: every item the merchant trades and every map they have for the player in
	/// alphabetical order, in columns, each with a Buy button on its left and a Sell button on its right, how many the
	/// merchant has and what a set costs, the player's coins at the top and a "Sell Treasure" button at the bottom left
	/// (see TRADER.md)
	/// </summary>
	/// <remarks>
	/// A row the merchant has none of is dimmed, one the player can't afford shows its price in red, and a button that's
	/// off says why when pointed at. The game counts the window as Haldor's store being open (see TraderWindowPatches),
	/// so it frees the mouse and keeps the player's keys from moving them while it's up
	/// </remarks>
	internal class TraderWindow : MonoBehaviour
	{
		/// <summary>
		/// How many columns the wares are in, how tall a row is, and how wide its buttons are
		/// </summary>
		private const int Columns = 3;
		private const float RowHeight = 64f;
		private const float ButtonWidth = 72f;
		private const float Gap = 8f;

		/// <summary>
		/// How far the player can get from the merchant before the window closes, in meters, and how often it's updated,
		/// in seconds
		/// </summary>
		private const float HideDistance = 5f;
		private const float RefreshInterval = 0.5f;

		/// <summary>
		/// How many times selling treasure plays the coins' sound at most, and how far apart, in seconds
		/// </summary>
		private const int SoundsMax = 5;
		private const float SoundGap = 0.15f;

		/// <summary>
		/// How dim a row the merchant has none of is, and the colors of a price the player can't afford and of a row's
		/// second line
		/// </summary>
		private const float OutOfStockAlpha = 0.4f;
		private static readonly Color TooDear = new Color(1f, 0.3f, 0.3f);
		private const string NoteColor = "#B0B0B0";

		/// <summary>
		/// The window, once it's built, and how many frames it has been closed
		/// </summary>
		private static TraderWindow instance;
		private static int hiddenFrames = 100;

		/// <summary>
		/// The buys waiting on the merchant's answer, by their number
		/// </summary>
		private static readonly Dictionary<int, Pending> pending = new Dictionary<int, Pending>();
		private static int nextRequest = 1;

		/// <summary>
		/// A buy waiting on the merchant's answer - what it's for, and what was paid
		/// </summary>
		private class Pending
		{
			public string Prefab;
			public int Count;
			public int Price;
		}

		/// <summary>
		/// One row of the window - an item of the merchant's or a map, its name, and the parts that change
		/// </summary>
		private class Row
		{
			public TraderTrade.Ware Ware;
			public TraderMaps.Offer Map;
			public List<Vector3> Places;
			public string Name;
			public GameObject Cell;
			public Button Buy;
			public Button Sell;
			public UITooltip BuyTip;
			public UITooltip SellTip;
			public TMP_Text Label;
			public TMP_Text Price;
			public CanvasGroup Body;
		}

		/// <summary>
		/// The window's panel and its parts, and what its rows are made from
		/// </summary>
		private GameObject panel;
		private RectTransform wares;
		private RectTransform content;
		private GridLayoutGroup grid;
		private TMP_Text title;
		private TMP_Text coinText;
		private Button treasure;
		private UITooltip treasureTip;
		private GameObject buttonTemplate;
		private Image backgroundTemplate;
		private TMP_Text nameTemplate;
		private TMP_Text priceTemplate;
		private Sprite coinSprite;
		private GameObject tooltipPrefab;
		private RectTransform tooltipAnchor;

		/// <summary>
		/// The merchant it trades with, the village's biome its wares go by, the village's middle, its rows, and what its
		/// maps mark for the player once the server has answered
		/// </summary>
		private VillageLife merchant;
		private ZDO merchantZdo;
		private int biome;
		private Vector3 middle;
		private readonly List<Row> rows = new List<Row>();
		private Dictionary<string, List<Vector3>> mapPlaces;
		private int mapAsk;

		/// <summary>
		/// When it's next updated, and when the coins' sound is still to be played, in Time.time seconds
		/// </summary>
		private float nextRefresh;
		private readonly List<float> sounds = new List<float>();

		/// <summary>
		/// Checks whether the window is open, or closed only this frame or the last, the way the game checks its store,
		/// so the key that closes it doesn't also open the menu
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool IsVisible()
		{
			return(instance != null && hiddenFrames <= 1);
		}

		/// <summary>
		/// Opens a merchant's wares for the local player
		/// </summary>
		/// <param name="life">The merchant's life</param>
		public static void Open(VillageLife life)
		{
			if (StoreGui.instance == null || Player.m_localPlayer == null || life == null)
			{
				return;
			}
			if (instance == null)
			{
				GameObject holder = new GameObject("VikingVillagesMerchantWindow");
				holder.transform.SetParent(StoreGui.instance.transform, false);
				instance = holder.AddComponent<TraderWindow>();
				instance.Build();
			}
			instance.Show(life);
		}

		/// <summary>
		/// Builds the window from a copy of Haldor's store - its frame, title and coins kept, its list and buttons put away,
		/// a grid of rows in a scrolling area in their place, and a copy of its buy button for selling treasure
		/// </summary>
		private void Build()
		{
			StoreGui store = StoreGui.instance;
			panel = Object.Instantiate(store.m_rootPanel, store.m_rootPanel.transform.parent);
			panel.name = "VikingVillagesMerchant";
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
			treasure = MakeButton(panel.transform, "Sell Treasure");
			Place((RectTransform)treasure.transform, new Vector2(0f, 0f), new Vector2(24f, 18f), new Vector2(220f, 44f));
			treasure.onClick.AddListener(SellTreasure);
			treasureTip = treasure.GetComponent<UITooltip>();
			BuildWares(store);
		}

		/// <summary>
		/// Builds the scrolling area the rows go in - masked, scrolled by the mouse wheel and a copy of the store's
		/// scrollbar, with a grid that grows with its rows
		/// </summary>
		/// <param name="store">Haldor's store</param>
		private void BuildWares(StoreGui store)
		{
			GameObject area = new GameObject("Wares", typeof(RectTransform));
			area.transform.SetParent(panel.transform, false);
			wares = (RectTransform)area.transform;
			Fill(wares, 24f, 76f, 48f, 60f);
			area.AddComponent<RectMask2D>();
			Image back = area.AddComponent<Image>();
			back.color = new Color(0f, 0f, 0f, 0.25f);
			ScrollRect scroll = area.AddComponent<ScrollRect>();
			scroll.horizontal = false;
			scroll.vertical = true;
			scroll.movementType = ScrollRect.MovementType.Clamped;
			scroll.scrollSensitivity = 40f;
			scroll.viewport = wares;
			GameObject list = new GameObject("Content", typeof(RectTransform));
			list.transform.SetParent(area.transform, false);
			content = (RectTransform)list.transform;
			content.anchorMin = new Vector2(0f, 1f);
			content.anchorMax = new Vector2(1f, 1f);
			content.pivot = new Vector2(0.5f, 1f);
			content.offsetMin = Vector2.zero;
			content.offsetMax = Vector2.zero;
			grid = list.AddComponent<GridLayoutGroup>();
			grid.spacing = new Vector2(Gap, Gap * 0.75f);
			grid.padding = new RectOffset(6, 6, 6, 6);
			grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			grid.constraintCount = Columns;
			grid.cellSize = new Vector2(300f, RowHeight);
			ContentSizeFitter fitter = list.AddComponent<ContentSizeFitter>();
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			scroll.content = content;
			if (store.m_listScroll != null)
			{
				GameObject bar = Object.Instantiate(store.m_listScroll.gameObject, panel.transform);
				RectTransform barRect = (RectTransform)bar.transform;
				barRect.anchorMin = new Vector2(1f, 0f);
				barRect.anchorMax = new Vector2(1f, 1f);
				barRect.pivot = new Vector2(1f, 0.5f);
				barRect.offsetMin = new Vector2(-40f, 76f);
				barRect.offsetMax = new Vector2(-24f, -60f);
				Scrollbar scrollbar = bar.GetComponent<Scrollbar>();
				scrollbar.onValueChanged = new Scrollbar.ScrollEvent();
				scroll.verticalScrollbar = scrollbar;
				scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
			}
		}

		/// <summary>
		/// Stretches a part over its parent, with margins
		/// </summary>
		/// <param name="rect">The part</param>
		/// <param name="left">The left margin</param>
		/// <param name="bottom">The bottom margin</param>
		/// <param name="right">The right margin</param>
		/// <param name="top">The top margin</param>
		private static void Fill(RectTransform rect, float left, float bottom, float right, float top)
		{
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.offsetMin = new Vector2(left, bottom);
			rect.offsetMax = new Vector2(-right, -top);
		}

		/// <summary>
		/// Pins a part to a point of its parent, at an offset and a size
		/// </summary>
		/// <param name="rect">The part</param>
		/// <param name="point">The point, as a share of the parent's size, which is also the part's own pivot</param>
		/// <param name="offset">How far from the point</param>
		/// <param name="size">Its size</param>
		private static void Place(RectTransform rect, Vector2 point, Vector2 offset, Vector2 size)
		{
			rect.anchorMin = point;
			rect.anchorMax = point;
			rect.pivot = point;
			rect.anchoredPosition = offset;
			rect.sizeDelta = size;
		}

		/// <summary>
		/// Finds a component on a part of a hierarchy by the part's name
		/// </summary>
		/// <typeparam name="T">The component's type</typeparam>
		/// <param name="root">The hierarchy</param>
		/// <param name="name">The part's name</param>
		/// <returns>The component, or null</returns>
		private static T Child<T>(Transform root, string name) where T : Component
		{
			Transform found = Utils.FindChild(root, name);
			return((found != null) ? found.GetComponent<T>() : null);
		}

		/// <summary>
		/// Makes a button from a copy of the store's buy button - its gamepad binding and the store's own action taken off
		/// </summary>
		/// <param name="parent">Where it goes</param>
		/// <param name="label">What it says</param>
		/// <returns>The button</returns>
		private Button MakeButton(Transform parent, string label)
		{
			GameObject made = Object.Instantiate(buttonTemplate, parent);
			made.SetActive(true);
			foreach (UIGamePad pad in made.GetComponentsInChildren<UIGamePad>(true))
			{
				Object.Destroy(pad);
			}
			Transform hint = Utils.FindChild(made.transform, "gamepad_hint");
			if (hint != null)
			{
				Object.Destroy(hint.gameObject);
			}
			TMP_Text text = Child<TMP_Text>(made.transform, "Text");
			if (text != null)
			{
				text.text = label;
			}
			Button button = made.GetComponent<Button>();
			button.onClick = new Button.ButtonClickedEvent();
			return(button);
		}

		/// <summary>
		/// Opens the window on a merchant's wares, and asks the server where its maps lead (see TraderMapSearch)
		/// </summary>
		/// <param name="life">The merchant's life</param>
		private void Show(VillageLife life)
		{
			merchant = life;
			merchantZdo = life.GetComponent<ZNetView>().GetZDO();
			biome = merchantZdo.GetInt(Merchant.WaresBiomeKey, 0);
			Village village = Village.ForFarm(Traveler.HostOf(merchantZdo));
			middle = ((village != null) ? village.Middle : life.transform.position);
			if (title != null)
			{
				string name = VikingNames.Get(merchantZdo);
				title.text = ((name.Length > 0) ? name + " - " : "") + "Merchant";
			}
			panel.SetActive(true);
			hiddenFrames = 0;
			ZInput.ResetButtonStatus("Use");
			mapPlaces = null;
			BuildRows();
			int ask = ++mapAsk;
			TraderMapSearch.Ask(middle, TraderMaps.For(biome), (Dictionary<string, List<Vector3>> places) =>
			{
				if (ask == mapAsk && panel.activeSelf)
				{
					mapPlaces = places;
					BuildRows();
				}
			});
		}

		/// <summary>
		/// Closes the window
		/// </summary>
		private void Hide()
		{
			panel.SetActive(false);
			merchant = null;
			UITooltip.HideTooltip();
		}

		/// <summary>
		/// Lists the window's rows again - the merchant's wares, and its maps once the server has answered with what
		/// they'd mark for the player (see TraderMapSearch.Marks) - in alphabetical order, and makes their parts
		/// </summary>
		private void BuildRows()
		{
			foreach (Row row in rows)
			{
				Object.Destroy(row.Cell);
			}
			rows.Clear();
			foreach (TraderTrade.Ware ware in TraderTrade.Wares(biome))
			{
				string name = Localization.instance.Localize(ware.Item.m_shared.m_name) + ((ware.Set > 1) ? " x" + ware.Set : "");
				rows.Add(new Row { Ware = ware, Name = name });
			}
			if (mapPlaces != null)
			{
				foreach (TraderMaps.Offer offer in TraderMaps.For(biome))
				{
					List<Vector3> places = MapPlaces(offer);
					if (places.Count > 0)
					{
						rows.Add(new Row { Map = offer, Places = places, Name = offer.Title });
					}
				}
			}
			rows.Sort((Row a, Row b) => string.Compare(a.Name, b.Name, System.StringComparison.CurrentCultureIgnoreCase));
			foreach (Row row in rows)
			{
				MakeRow(row);
			}
			Refresh();
		}

		/// <summary>
		/// Works out which places a map marks for the player
		/// </summary>
		/// <param name="offer">The map</param>
		/// <returns>The places - none when it has nothing they haven't found</returns>
		private List<Vector3> MapPlaces(TraderMaps.Offer offer)
		{
			if (offer.Kind == TraderMaps.Kind.NextBiome)
			{
				List<Vector3> spot = new List<Vector3>();
				if (TraderMapSearch.NextBiomeSpot(middle, biome, out Vector3 found) && TraderMapSearch.Hidden(found))
				{
					spot.Add(found);
				}
				return(spot);
			}
			if (!mapPlaces.TryGetValue(offer.Id, out List<Vector3> places))
			{
				return(new List<Vector3>());
			}
			return(TraderMapSearch.Marks(offer, middle, places));
		}

		/// <summary>
		/// Makes a row's parts - its background, a Buy button on its left and a Sell button on its right, and between them
		/// its icon, name, what the merchant has and its price, which tell what the item is when pointed at
		/// </summary>
		/// <param name="row">The row</param>
		private void MakeRow(Row row)
		{
			GameObject cell = new GameObject("Ware", typeof(RectTransform));
			cell.transform.SetParent(content, false);
			row.Cell = cell;
			Image background = cell.AddComponent<Image>();
			if (backgroundTemplate != null)
			{
				background.sprite = backgroundTemplate.sprite;
				background.type = backgroundTemplate.type;
				background.color = backgroundTemplate.color;
			}
			row.Buy = MakeButton(cell.transform, "Buy");
			Place((RectTransform)row.Buy.transform, new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(ButtonWidth, RowHeight - 16f));
			row.Buy.onClick.AddListener(() => Buy(row));
			row.BuyTip = row.Buy.GetComponent<UITooltip>();
			row.Sell = MakeButton(cell.transform, "Sell");
			Place((RectTransform)row.Sell.transform, new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(ButtonWidth, RowHeight - 16f));
			row.Sell.onClick.AddListener(() => Sell(row));
			row.SellTip = row.Sell.GetComponent<UITooltip>();
			row.Sell.gameObject.SetActive(row.Map == null);
			GameObject body = new GameObject("Body", typeof(RectTransform));
			body.transform.SetParent(cell.transform, false);
			Fill((RectTransform)body.transform, ButtonWidth + 12f, 2f, ButtonWidth + 12f, 2f);
			row.Body = body.AddComponent<CanvasGroup>();
			Image hover = body.AddComponent<Image>();
			hover.color = new Color(0f, 0f, 0f, 0f);
			UITooltip tooltip = body.AddComponent<UITooltip>();
			tooltip.m_tooltipPrefab = tooltipPrefab;
			if (row.Map != null)
			{
				tooltip.Set(row.Map.Title, "Marks " + row.Places.Count + ((row.Places.Count == 1) ? " place" : " places") + " on your map that you haven't found yet", tooltipAnchor);
			}
			else
			{
				tooltip.Set(row.Ware.Item.m_shared.m_name, row.Ware.Item.GetTooltip(row.Ware.Set), tooltipAnchor);
			}
			GameObject iconPart = new GameObject("Icon", typeof(RectTransform));
			iconPart.transform.SetParent(body.transform, false);
			Place((RectTransform)iconPart.transform, new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(RowHeight - 20f, RowHeight - 20f));
			Image icon = iconPart.AddComponent<Image>();
			icon.preserveAspect = true;
			icon.raycastTarget = false;
			icon.sprite = ((row.Map != null) ? ((Minimap.instance != null) ? Minimap.instance.GetSprite((row.Map.Pin == TraderMaps.Pin.Boss) ? Minimap.PinType.Boss : Minimap.PinType.Icon3) : null) : row.Ware.Item.GetIcon());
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
			row.Price.text = ((row.Map != null) ? row.Map.Price : row.Ware.Price).ToString();
		}

		/// <summary>
		/// Makes a text part like one of the store's
		/// </summary>
		/// <param name="parent">Where it goes</param>
		/// <param name="template">The store's text it looks like, or null</param>
		/// <param name="alignment">How it's aligned</param>
		/// <returns>The text</returns>
		private static TMP_Text MakeText(Transform parent, TMP_Text template, TextAlignmentOptions alignment)
		{
			GameObject part = new GameObject("Text", typeof(RectTransform));
			part.transform.SetParent(parent, false);
			TextMeshProUGUI text = part.AddComponent<TextMeshProUGUI>();
			if (template != null)
			{
				text.font = template.font;
				text.fontSize = template.fontSize;
				text.color = template.color;
			}
			text.alignment = alignment;
			text.enableWordWrapping = false;
			text.overflowMode = TextOverflowModes.Ellipsis;
			text.raycastTarget = false;
			text.richText = true;
			return(text);
		}

		/// <summary>
		/// Updates every row - what the merchant has, whether the player can buy or sell a set and why not, the price in
		/// red when they can't afford it, a row dimmed when the merchant has none - the player's coins, the Sell Treasure
		/// button, and the rows' width to share the window's columns
		/// </summary>
		private void Refresh()
		{
			Player player = Player.m_localPlayer;
			if (player == null || merchantZdo == null || !merchantZdo.IsValid())
			{
				return;
			}
			float width = wares.rect.width;
			if (width > 0f)
			{
				grid.cellSize = new Vector2(Mathf.Max(200f, (width - 12f - Gap * (Columns - 1)) / Columns), RowHeight);
			}
			Inventory inventory = player.GetInventory();
			int coins = TraderTrade.Coins(inventory);
			if (coinText != null)
			{
				coinText.text = coins.ToString();
			}
			Dictionary<string, int> stock = TraderTrade.StockOf(merchantZdo);
			bool anyTreasure = false;
			foreach (Row row in rows)
			{
				if (row.Map != null)
				{
					bool canPay = (coins >= row.Map.Price);
					row.Label.text = row.Name + "\n<size=75%><color=" + NoteColor + ">Marks " + row.Places.Count + ((row.Places.Count == 1) ? " place" : " places") + "</color>";
					SetButton(row.Buy, row.BuyTip, canPay, "Not enough coins");
					row.Price.color = (canPay ? PriceColor() : TooDear);
					row.Body.alpha = 1f;
					continue;
				}
				TraderTrade.Ware ware = row.Ware;
				int has = (stock.TryGetValue(ware.Prefab, out int count) ? count : 0);
				bool inStock = (has >= ware.Set);
				bool afford = (coins >= ware.Price);
				bool room = TraderTrade.HasRoom(inventory, ware.Prefab, ware.Set);
				SetButton(row.Buy, row.BuyTip, inStock && afford && room, (!inStock ? "Out of stock" : (!afford ? "Not enough coins" : "No room in your inventory")));
				int held = TraderTrade.Sellable(inventory, ware.Prefab);
				SetButton(row.Sell, row.SellTip, held >= ware.Set, ((held > 0) ? "You have fewer than " + ware.Set + " to sell" : "You have none to sell"));
				row.Label.text = row.Name + "\n<size=75%><color=" + NoteColor + ">" + has + " in stock</color>";
				row.Price.color = (afford ? PriceColor() : TooDear);
				row.Body.alpha = (inStock ? 1f : OutOfStockAlpha);
				if (held > 0 && TraderStock.Treasure.ContainsKey(ware.Prefab))
				{
					anyTreasure = true;
				}
			}
			SetButton(treasure, treasureTip, anyTreasure, "You have no treasure");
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
		/// Buys a row's set, or its map - paying for it and, for an item, asking the merchant for it (see Traded), or for a
		/// map, marking its places on the player's map at once and taking it off sale for them
		/// </summary>
		/// <param name="row">The row</param>
		private void Buy(Row row)
		{
			Player player = Player.m_localPlayer;
			if (player == null || merchant == null || !row.Buy.interactable)
			{
				return;
			}
			Inventory inventory = player.GetInventory();
			if (row.Map != null)
			{
				if (!TraderTrade.Pay(inventory, row.Map.Price))
				{
					return;
				}
				TraderMapSearch.Pin(row.Map, row.Places);
				PlayBuy();
				player.Message(MessageHud.MessageType.Center, "Bought " + row.Map.Title + " - " + row.Places.Count + ((row.Places.Count == 1) ? " place marks your map" : " places mark your map"));
				BuildRows();
				return;
			}
			TraderTrade.Ware ware = row.Ware;
			if (!TraderTrade.Pay(inventory, ware.Price))
			{
				return;
			}
			int request = nextRequest++;
			pending[request] = new Pending { Prefab = ware.Prefab, Count = ware.Set, Price = ware.Price };
			merchant.AskTrade(request, ware.Prefab, -ware.Set);
			Refresh();
		}

		/// <summary>
		/// Takes the merchant's answer to a buy - giving the player the set, or their coins back when the merchant had run
		/// out
		/// </summary>
		/// <param name="request">The buy's number</param>
		/// <param name="done">Whether the merchant had the set</param>
		public static void Traded(int request, bool done)
		{
			if (!pending.TryGetValue(request, out Pending buy))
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
			if (!done)
			{
				TraderTrade.Give(inventory, TraderTrade.CoinPrefab, buy.Price, player.transform.position);
				player.Message(MessageHud.MessageType.Center, "Sold out");
			}
			else
			{
				TraderTrade.Give(inventory, buy.Prefab, buy.Count, player.transform.position);
				ItemDrop.ItemData item = Merchant.ItemData(buy.Prefab);
				if (item != null)
				{
					player.ShowPickupMessage(item, buy.Count);
				}
				if (instance != null)
				{
					instance.PlayBuy();
				}
			}
			if (instance != null && instance.panel.activeSelf)
			{
				instance.Refresh();
			}
		}

		/// <summary>
		/// Sells a set of a row's item to the merchant - taking it from the player's inventory across their stacks (see
		/// TraderTrade.Take), paying them and putting it in the merchant's stock
		/// </summary>
		/// <param name="row">The row</param>
		private void Sell(Row row)
		{
			Player player = Player.m_localPlayer;
			if (player == null || merchant == null || row.Ware == null || !row.Sell.interactable)
			{
				return;
			}
			Inventory inventory = player.GetInventory();
			TraderTrade.Ware ware = row.Ware;
			if (TraderTrade.Take(inventory, ware.Prefab, ware.Set) == 0)
			{
				return;
			}
			TraderTrade.Give(inventory, TraderTrade.CoinPrefab, ware.Price, player.transform.position);
			merchant.AskTrade(0, ware.Prefab, ware.Set);
			PlaySell();
			string text = ((ware.Set > 1) ? ware.Set + "x" : "") + ware.Item.m_shared.m_name;
			player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$msg_sold", text, ware.Price.ToString()), 0, ware.Item.GetIcon());
			Refresh();
		}

		/// <summary>
		/// Sells all of the player's treasure the merchant buys at once, at what it's worth - the coins' sound once for
		/// each stack sold, up to SoundsMax times, a little apart, as if the sell button were clicked again and again
		/// </summary>
		private void SellTreasure()
		{
			Player player = Player.m_localPlayer;
			if (player == null || merchant == null)
			{
				return;
			}
			Inventory inventory = player.GetInventory();
			int paid = 0;
			int stacks = 0;
			foreach (Row row in rows)
			{
				if (row.Ware == null || !TraderStock.Treasure.TryGetValue(row.Ware.Prefab, out int worth))
				{
					continue;
				}
				int held = TraderTrade.Sellable(inventory, row.Ware.Prefab);
				if (held <= 0)
				{
					continue;
				}
				int taken = TraderTrade.Take(inventory, row.Ware.Prefab, held);
				if (taken == 0)
				{
					continue;
				}
				stacks += taken;
				paid += worth * held;
				merchant.AskTrade(0, row.Ware.Prefab, held);
			}
			if (paid <= 0)
			{
				return;
			}
			TraderTrade.Give(inventory, TraderTrade.CoinPrefab, paid, player.transform.position);
			for (int i = 0; i < Mathf.Min(stacks, SoundsMax); i++)
			{
				sounds.Add(Time.time + i * SoundGap);
			}
			player.Message(MessageHud.MessageType.TopLeft, "Sold your treasure for " + paid + " coins");
			Refresh();
		}

		/// <summary>
		/// Plays the store's sound for buying
		/// </summary>
		private void PlayBuy()
		{
			if (StoreGui.instance != null)
			{
				StoreGui.instance.m_buyEffects.Create(StoreGui.instance.transform.position, Quaternion.identity);
			}
		}

		/// <summary>
		/// Plays the store's sound for selling - the coins'
		/// </summary>
		private void PlaySell()
		{
			if (StoreGui.instance != null)
			{
				StoreGui.instance.m_sellEffects.Create(StoreGui.instance.transform.position, Quaternion.identity);
			}
		}

		/// <summary>
		/// Counts the frames it's been closed, and while it's open, closes it once the player dies, walks away from the
		/// merchant, opens their inventory or map, or presses Escape, the use key or the gamepad's back button - and
		/// plays the coins' sounds selling treasure queued, and updates the rows every RefreshInterval
		/// </summary>
		private void Update()
		{
			if (panel == null || !panel.activeSelf)
			{
				hiddenFrames++;
				return;
			}
			hiddenFrames = 0;
			Player player = Player.m_localPlayer;
			if (player == null || player.IsDead() || player.InCutscene() || merchant == null || merchant.GetComponent<Character>().IsDead() || Vector3.Distance(merchant.transform.position, player.transform.position) > HideDistance || InventoryGui.IsVisible() || Minimap.IsOpen())
			{
				Hide();
				return;
			}
			if ((Chat.instance == null || !Chat.instance.HasFocus()) && !Console.IsVisible() && !Menu.IsVisible() && (ZInput.GetButtonDown("JoyButtonB") || ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("Use")))
			{
				ZInput.ResetButtonStatus("JoyButtonB");
				ZInput.ResetButtonStatus("Use");
				Hide();
				return;
			}
			for (int i = sounds.Count - 1; i >= 0; i--)
			{
				if (Time.time >= sounds[i])
				{
					sounds.RemoveAt(i);
					PlaySell();
				}
			}
			if (Time.time >= nextRefresh)
			{
				nextRefresh = Time.time + RefreshInterval;
				Refresh();
			}
		}
	}
}
