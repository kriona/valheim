using System.Collections.Generic;
using Kriona.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static VikingVillages.TradeWindowParts;

namespace VikingVillages
{
	/// <summary>
	/// A wandering merchant's wares, opened by talking to them - a window like Haldor's store, built from a copy of it,
	/// that takes up most of the screen: every item the merchant trades and every map they have for the player in
	/// alphabetical order, in columns, each with a Buy button on its left and a Sell button on its right, how many the
	/// merchant has and what a set costs, the player's coins at the top, a "Sell Treasure" button at the bottom left and,
	/// when an item the player could buy has no room in their inventory, a note saying so at the bottom in the middle
	/// (see TRADER.md). A city's Merchant's shop opens in it too, selling the city's excess, buying what it needs and
	/// selling maps of the world's other cities and Yagluth's (see VillageLife.ShopOffer and TraderMaps.ShopMaps) - what
	/// it needs first, under a "Looking to Purchase" header across the window, where the player can buy back what they sold it until they close the window
	/// (see ShopReturns), and the rest under "Other Goods", where they can sell back what they bought until then
	/// </summary>
	/// <remarks>
	/// A row the merchant has none of is dimmed, one the player can't afford shows its price in red, and a button that's
	/// off says why when pointed at. Buy and Sell trade any number of the item, picked on a copy of the game's Split Stack
	/// dialog when there's more than one to pick from (see TraderAmountPicker). The game counts the window as Haldor's store being open (see TraderWindowPatches),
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
		/// How many rows a notch of the mouse wheel scrolls
		/// </summary>
		private const int ScrollRows = 2;

		/// <summary>
		/// How long a notice shows in place of the window's title, in seconds (see Notice)
		/// </summary>
		private const float NoticeTime = 3f;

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
		/// How dim a row the merchant has none of is - its item, not its buttons - and how dim a whole row is, buttons
		/// and all, when the player can neither buy nor sell it, and the colors of a price the player can't afford, of a
		/// row's second line and of a row's background, which tints the store's light row sprite dark so its text stands
		/// out
		/// </summary>
		private const float OutOfStockAlpha = 0.5f;
		private const float NoTradeAlpha = 0.25f;
		private static readonly Color TooDear = new Color(1f, 0.3f, 0.3f);
		private const string NoteColor = "#B0B0B0";
		private static readonly Color RowColor = new Color(0.16f, 0.13f, 0.1f, 0.9f);

		/// <summary>
		/// The window, once it's built, and how many frames it has been closed
		/// </summary>
		private static TraderWindow instance;
		private static int hiddenFrames = 100;

		/// <summary>
		/// The trades waiting on the merchant's answer, by their number
		/// </summary>
		private static readonly Dictionary<int, Pending> pending = new Dictionary<int, Pending>();
		private static int nextRequest = 1;

		/// <summary>
		/// The city's Merchant whose shop was last asked to open, and when, while their answer hasn't come, how long
		/// that waits before asking again, and how often the open shop asks what it offers now, in seconds
		/// </summary>
		private static VillageLife shopAsking;
		private static float shopAskedAt;
		private const float ShopAskWait = 3f;
		private const float ShopOfferInterval = 3f;

		/// <summary>
		/// The traders' maps bought and waiting on the server to settle their camp, by ID, which can't be bought again
		/// meanwhile
		/// </summary>
		private static readonly HashSet<string> settling = new HashSet<string>();

		/// <summary>
		/// The maps of one copy a visit bought and waiting on the merchant's answer (see TraderMaps.IsOneCopy), with the
		/// places each marks, by the buy's number
		/// </summary>
		private static readonly Dictionary<int, KeyValuePair<TraderMaps.Offer, List<Vector3>>> pendingMaps = new Dictionary<int, KeyValuePair<TraderMaps.Offer, List<Vector3>>>();

		/// <summary>
		/// A trade waiting on the merchant's answer - what it's for, what was paid or is to be, whether the player is
		/// selling to a city's shop, which pays them once the Merchant takes it, buying back what they sold it or selling
		/// back what they bought from it, and the opening of the window it was made in (see visit)
		/// </summary>
		private class Pending
		{
			public string Prefab;
			public int Count;
			public int Price;
			public bool Selling;
			public bool BuyBack;
			public bool SellBack;
			public int Visit;
		}

		/// <summary>
		/// One row of the window - an item of the merchant's or a map, its name, whether it's in what a city's shop is looking to purchase,
		/// and the parts that change
		/// </summary>
		private class Row
		{
			public TraderTrade.Ware Ware;
			public TraderMaps.Offer Map;
			public bool Need;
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
			public CanvasGroup Whole;
		}

		/// <summary>
		/// The window's panel and its parts - the scrolling area, what scrolls in it, a city's shop's "Looking to
		/// Purchase" header and the grid of its rows, its "Other Goods" header, and the grid of every other row - and what
		/// its rows are made from
		/// </summary>
		private GameObject panel;
		private RectTransform wares;
		private RectTransform content;
		private GameObject purchaseHeader;
		private GridLayoutGroup purchaseGrid;
		private GameObject otherHeader;
		private GridLayoutGroup grid;
		private TMP_Text title;

		/// <summary>
		/// How tall a city's shop's headers are, and how much larger their text is than a row's
		/// </summary>
		private const float HeaderHeight = 44f;
		private const float HeaderTextScale = 1.35f;

		/// <summary>
		/// What the player sold a city's shop since its window opened, which they can buy back until it closes, what they
		/// bought from it, which they can sell back, each item's ware, for a row once the city no longer trades it, and
		/// which opening of the window this is, so a trade answered after it closed isn't added to the next
		/// </summary>
		private readonly ShopReturns buyBacks = new ShopReturns();
		private readonly ShopReturns sellBacks = new ShopReturns();
		private readonly Dictionary<string, TraderTrade.Ware> tradedWares = new Dictionary<string, TraderTrade.Ware>();
		private int visit;

		/// <summary>
		/// The window's title - the merchant's name - and until when a notice shows in its place, or 0 while none does
		/// (see Notice)
		/// </summary>
		private string titleText = "";
		private float noticeUntil;
		private TMP_Text coinText;

		/// <summary>
		/// The line in the middle of the window while it's waiting on the server's map places (see Show)
		/// </summary>
		private TMP_Text loading;

		/// <summary>
		/// The note at the bottom of the window while an item the player could buy has no room in their inventory, and its
		/// width
		/// </summary>
		private TMP_Text noRoom;
		private const float NoRoomWidth = 420f;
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
		/// What picks how many of an item to buy or sell, or null when the game's Split Stack dialog wasn't there to copy
		/// and a set is traded at a time
		/// </summary>
		private TraderAmountPicker picker;

		/// <summary>
		/// The merchant it trades with - a wandering trader, viking or Dvergr, or a city's Merchant (see ShopLife) - the
		/// village's biome its wares go by, the village's middle, its rows, and what its maps mark for the player once the
		/// server has answered
		/// </summary>
		private IWares merchant;
		private ZDO merchantZdo;
		private int biome;
		private Vector3 middle;

		/// <summary>
		/// Whether it's a city's Merchant's shop, what the shop offers, as the Merchant's owner last said, where their
		/// city's anchor stands, and when the shop next asks what it offers, in Time.time seconds
		/// </summary>
		private bool shop;
		private VillageTradeOffer shopOffer;
		private Vector3 home;
		private float nextShopAsk;
		private readonly List<Row> rows = new List<Row>();
		private Dictionary<string, List<Vector3>> mapPlaces;
		private int mapAsk;

		/// <summary>
		/// Since when the window has been waiting on the server's map places to open, or -1 when it isn't (see Show)
		/// </summary>
		private float waitingSince = -1f;

		/// <summary>
		/// How long the places of a merchant's maps the server sent are kept, how near a merchant the player has to be for
		/// them to be asked for ahead, how often that's looked at, and the longest the window says it's loading before it
		/// shows the wares without them, in seconds and meters
		/// </summary>
		private const float PlacesKeep = 300f;
		private const float PrefetchReach = 20f;
		private const float PrefetchInterval = 1f;
		private const float OpenWait = 3f;

		/// <summary>
		/// The places of each merchant's maps the server sent and when, what's waiting on those asked for, by the
		/// merchant's ZDO, and when merchants near the player are next looked at
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, Dictionary<string, List<Vector3>>>> placesCache = new Dictionary<ZDOID, KeyValuePair<float, Dictionary<string, List<Vector3>>>>();
		private static readonly Dictionary<ZDOID, List<System.Action<Dictionary<string, List<Vector3>>>>> placesWaiting = new Dictionary<ZDOID, List<System.Action<Dictionary<string, List<Vector3>>>>>();
		private static float nextPrefetch;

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
		/// Checks whether an Enter key was pressed this frame to pick how many to buy or sell, so the game leaves the press
		/// alone (see KeyClaims)
		/// </summary>
		/// <param name="key">The Enter key - the main one or the keypad's</param>
		/// <returns>True when it was</returns>
		public static bool TakesEnter(KeyCode key)
		{
			return(instance != null && instance.picker != null && instance.picker.TakesEnter(key));
		}

		/// <summary>
		/// Opens a wandering trader's wares for the local player
		/// </summary>
		/// <param name="wares">The trader</param>
		public static void Open(IWares wares)
		{
			if (MakeWindow() && Wares.Here(wares))
			{
				instance.Show(wares, null);
			}
		}

		/// <summary>
		/// Gets the city's Merchant whose shop is open, when it's a shop
		/// </summary>
		/// <returns>The Merchant's life, or null when it's a wandering trader's wares or nothing is open</returns>
		private VillageLife ShopLife()
		{
			VillageLife life = merchant as VillageLife;
			return((shop && life != null) ? life : null);
		}

		/// <summary>
		/// Checks whether the merchant the window is open on is still there
		/// </summary>
		/// <returns>True when it is</returns>
		private bool HasMerchant()
		{
			return(Wares.Here(merchant));
		}

		/// <summary>
		/// Builds the window the first time it's needed
		/// </summary>
		/// <returns>False when there's no store to build it from, or no local player</returns>
		private static bool MakeWindow()
		{
			if (StoreGui.instance == null || Player.m_localPlayer == null)
			{
				return(false);
			}
			if (instance == null)
			{
				GameObject holder = new GameObject("VikingVillagesMerchantWindow");
				holder.transform.SetParent(StoreGui.instance.transform, false);
				instance = holder.AddComponent<TraderWindow>();
				instance.Build();
			}
			return(true);
		}

		/// <summary>
		/// Asks a city's Merchant to open their shop for the local player (see VillageLife.AskShop) - once at a time
		/// until they answer or ShopAskWait passes. The shop opens with their answer (see ShopOffered)
		/// </summary>
		/// <param name="life">The Merchant's life</param>
		public static void AskShop(VillageLife life)
		{
			if (life == null || IsVisible() || (shopAsking == life && Time.time - shopAskedAt < ShopAskWait))
			{
				return;
			}
			shopAsking = life;
			shopAskedAt = Time.time;
			life.AskShop(false);
		}

		/// <summary>
		/// Takes a city's Merchant's answer to what their shop offers - opening the shop on it, when the player asked, or
		/// bringing the open shop up to date, closing it once the Merchant can't trade any more. A shop the player asked
		/// for that's turned down needs nothing, since the Merchant says why
		/// </summary>
		/// <param name="life">The Merchant's life</param>
		/// <param name="refresh">Whether the open shop asked</param>
		/// <param name="text">What it offers, written by VillageTradeOffer.Write, or "" when the Merchant turned the
		/// player down</param>
		public static void ShopOffered(VillageLife life, bool refresh, string text)
		{
			if (refresh)
			{
				if (IsOpen() && instance.shop && ReferenceEquals(instance.merchant, life))
				{
					instance.SetShopOffer(life, text);
				}
				return;
			}
			if (shopAsking != life)
			{
				return;
			}
			shopAsking = null;
			if (!string.IsNullOrEmpty(text) && MakeWindow())
			{
				instance.Show(life, VillageTradeOffer.Read(text));
			}
		}

		/// <summary>
		/// Brings the open shop up to date with what it offers now - its rows again when what it trades changed, and
		/// otherwise only what they show - closing it once the Merchant can't trade any more
		/// </summary>
		/// <param name="life">The Merchant's life</param>
		/// <param name="text">What it offers, written by VillageTradeOffer.Write, or "" when the Merchant can't trade</param>
		private void SetShopOffer(VillageLife life, string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				Hide();
				Player player = Player.m_localPlayer;
				if (player != null)
				{
					player.Message(MessageHud.MessageType.Center, VikingNames.Get(life.GetComponent<Character>()) + " has stopped trading");
				}
				return;
			}
			VillageTradeOffer offer = VillageTradeOffer.Read(text);
			bool same = SameWares(shopOffer, offer);
			shopOffer = offer;
			if (same)
			{
				Refresh();
			}
			else if (waitingSince < 0f)
			{
				BuildRows();
			}
		}

		/// <summary>
		/// Checks whether two of a shop's offers trade the same items the same ways, so its rows stay as they are
		/// </summary>
		/// <param name="a">One offer, or null</param>
		/// <param name="b">The other</param>
		/// <returns>True when they do</returns>
		private static bool SameWares(VillageTradeOffer a, VillageTradeOffer b)
		{
			if (a == null || b == null || a.Sells.Count != b.Sells.Count || a.Wants.Count != b.Wants.Count)
			{
				return(false);
			}
			return(a.Sells.TrueForAll((VillageTradeOffer.Line line) => VillageTradeOffer.Find(b.Sells, line.Prefab) != null) && a.Wants.TrueForAll((VillageTradeOffer.Line line) => VillageTradeOffer.Find(b.Wants, line.Prefab) != null));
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
				coinText = PlaceCoins(coins);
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
			// On the Sell Treasure button's line, in the middle
			noRoom = MakeText(panel.transform, nameTemplate, TextAlignmentOptions.Center);
			Place((RectTransform)noRoom.transform, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(NoRoomWidth, 44f));
			noRoom.color = TooDear;
			noRoom.text = "No room in your inventory";
			noRoom.gameObject.SetActive(false);
			BuildWares(store);
			picker = TraderAmountPicker.Make(panel.transform.parent, coinSprite);
		}

		/// <summary>
		/// Builds the scrolling area the rows go in - masked, scrolled by the mouse wheel and a copy of the store's
		/// scrollbar, holding a city's shop's "Looking to Purchase" header across the top with the grid of its rows under
		/// it, then its "Other Goods" header and the grid of every other row, each grid growing with its rows and filling
		/// each column top to bottom before the next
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
			scroll.scrollSensitivity = 0f;
			scroll.viewport = wares;
			GameObject list = new GameObject("Content", typeof(RectTransform));
			list.transform.SetParent(area.transform, false);
			content = (RectTransform)list.transform;
			content.anchorMin = new Vector2(0f, 1f);
			content.anchorMax = new Vector2(1f, 1f);
			content.pivot = new Vector2(0.5f, 1f);
			content.offsetMin = Vector2.zero;
			content.offsetMax = Vector2.zero;
			VerticalLayoutGroup stack = list.AddComponent<VerticalLayoutGroup>();
			stack.padding = new RectOffset(6, 6, 6, 6);
			stack.spacing = Gap * 0.75f;
			stack.childControlWidth = true;
			stack.childControlHeight = true;
			stack.childForceExpandWidth = true;
			stack.childForceExpandHeight = false;
			purchaseHeader = MakeHeader(content, "Looking to Purchase");
			purchaseGrid = MakeGrid(content, "Purchase");
			otherHeader = MakeHeader(content, "Other Goods");
			grid = MakeGrid(content, "Wares");
			purchaseHeader.SetActive(false);
			purchaseGrid.gameObject.SetActive(false);
			otherHeader.SetActive(false);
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
			loading = MakeText(panel.transform, nameTemplate, TextAlignmentOptions.Center);
			Fill((RectTransform)loading.transform, 24f, 76f, 48f, 60f);
			loading.text = "Loading inventory...";
			loading.gameObject.SetActive(false);
		}

		/// <summary>
		/// Makes a grid of rows in the scrolling area, as tall as its rows, filling each column top to bottom before the
		/// next
		/// </summary>
		/// <param name="parent">The scrolling area's content</param>
		/// <param name="name">The grid's name</param>
		/// <returns>The grid</returns>
		private static GridLayoutGroup MakeGrid(Transform parent, string name)
		{
			GameObject holder = new GameObject(name, typeof(RectTransform));
			holder.transform.SetParent(parent, false);
			GridLayoutGroup made = holder.AddComponent<GridLayoutGroup>();
			made.spacing = new Vector2(Gap, Gap * 0.75f);
			made.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			made.constraintCount = Columns;
			made.startAxis = GridLayoutGroup.Axis.Vertical;
			made.cellSize = new Vector2(300f, RowHeight);
			return(made);
		}

		/// <summary>
		/// Makes a header across the scrolling area - its title on the left, larger than a row's name, on a row's
		/// background
		/// </summary>
		/// <param name="parent">The scrolling area's content</param>
		/// <param name="text">Its title</param>
		/// <returns>The header</returns>
		private GameObject MakeHeader(Transform parent, string text)
		{
			GameObject header = new GameObject(text + "Header", typeof(RectTransform));
			header.transform.SetParent(parent, false);
			LayoutElement size = header.AddComponent<LayoutElement>();
			size.minHeight = HeaderHeight;
			size.preferredHeight = HeaderHeight;
			Image background = header.AddComponent<Image>();
			if (backgroundTemplate != null)
			{
				background.sprite = backgroundTemplate.sprite;
				background.type = backgroundTemplate.type;
			}
			background.color = RowColor;
			background.raycastTarget = false;
			TMP_Text label = MakeText(header.transform, nameTemplate, TextAlignmentOptions.MidlineLeft);
			Fill((RectTransform)label.transform, 12f, 0f, 12f, 0f);
			label.fontSize *= HeaderTextScale;
			label.text = "<b>" + text + "</b>";
			return(header);
		}

		/// <summary>
		/// Makes a button from a copy of the store's buy button (see TradeWindowParts.MakeButton)
		/// </summary>
		/// <param name="parent">Where it goes</param>
		/// <param name="label">What it says</param>
		/// <returns>The button</returns>
		private Button MakeButton(Transform parent, string label)
		{
			return(TradeWindowParts.MakeButton(buttonTemplate, parent, label));
		}

		/// <summary>
		/// Opens the window on a merchant's wares, with the places its maps lead to - at once when they were asked for ahead
		/// (see Prefetch), or else saying it's loading until the server has answered, for up to OpenWait seconds
		/// </summary>
		/// <param name="life">The merchant</param>
		/// <param name="offer">What a city's Merchant's shop offers, or null for a wandering merchant</param>
		private void Show(IWares life, VillageTradeOffer offer)
		{
			merchant = life;
			merchantZdo = life.WaresView().GetZDO();
			shop = (offer != null);
			shopOffer = offer;
			ForgetSales();
			nextShopAsk = Time.time + ShopOfferInterval;
			biome = merchantZdo.GetInt(Merchant.WaresBiomeKey, 0);
			home = HomeOf(life);
			Village village = Village.ForFarm(home);
			middle = ((village != null) ? village.Middle : life.WaresBody().transform.position);
			if (treasure != null)
			{
				treasure.gameObject.SetActive(!shop);
			}
			string name = Traveler.NameOf(merchantZdo);
			titleText = ((name.Length > 0) ? name + " - " : "") + (shop ? "Merchant" : "Trader");
			noticeUntil = 0f;
			if (title != null)
			{
				title.text = titleText;
			}
			ZInput.ResetButtonStatus("Use");
			// The rows are only built once the map places are in, so adding the maps doesn't move the wares about - until
			// then the window says it's loading
			if (CachedPlaces(merchantZdo.m_uid, out Dictionary<string, List<Vector3>> cached))
			{
				Reveal(cached);
				if (shop)
				{
					Recheck(life);
				}
				return;
			}
			int ask = ++mapAsk;
			waitingSince = Time.time;
			mapPlaces = null;
			ClearRows();
			if (loading != null)
			{
				loading.gameObject.SetActive(true);
			}
			panel.SetActive(true);
			hiddenFrames = 0;
			AskPlaces(life, (Dictionary<string, List<Vector3>> places) =>
			{
				if (ask != mapAsk || merchant != life)
				{
					return;
				}
				if (waitingSince >= 0f)
				{
					Reveal(places);
				}
				else if (panel.activeSelf && mapPlaces == null)
				{
					mapPlaces = places;
					BuildRows();
				}
			});
		}

		/// <summary>
		/// Asks the server again for the places of a city's shop's maps, opened on places asked for ahead, and lists its
		/// rows again when they've changed - the world's cities can be added after the places were asked for, as when a
		/// world with too few has more picked as it loads (see CitySites.Update)
		/// </summary>
		/// <param name="life">The Merchant</param>
		private void Recheck(IWares life)
		{
			int ask = ++mapAsk;
			AskPlaces(life, (Dictionary<string, List<Vector3>> places) =>
			{
				if (ask != mapAsk || merchant != life || !panel.activeSelf || SamePlaces(mapPlaces, places))
				{
					return;
				}
				mapPlaces = places;
				BuildRows();
			});
		}

		/// <summary>
		/// Checks whether two answers of map places hold the same places for the same maps
		/// </summary>
		/// <param name="a">One answer, or null</param>
		/// <param name="b">The other, or null</param>
		/// <returns>True when they do</returns>
		internal static bool SamePlaces(Dictionary<string, List<Vector3>> a, Dictionary<string, List<Vector3>> b)
		{
			if (a == null || b == null)
			{
				return(a == b);
			}
			if (a.Count != b.Count)
			{
				return(false);
			}
			foreach (KeyValuePair<string, List<Vector3>> pair in a)
			{
				if (!b.TryGetValue(pair.Key, out List<Vector3> other) || other.Count != pair.Value.Count)
				{
					return(false);
				}
				for (int i = 0; i < other.Count; i++)
				{
					if (other[i] != pair.Value[i])
					{
						return(false);
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// Shows the window's rows, with the maps' places, or none yet, in place of its loading line
		/// </summary>
		/// <param name="places">The places the server sent, by map ID, or null when they're not in yet</param>
		private void Reveal(Dictionary<string, List<Vector3>> places)
		{
			waitingSince = -1f;
			if (loading != null)
			{
				loading.gameObject.SetActive(false);
			}
			mapPlaces = places;
			panel.SetActive(true);
			hiddenFrames = 0;
			BuildRows();
		}

		/// <summary>
		/// Gets the places of a merchant's maps the server sent within PlacesKeep seconds
		/// </summary>
		/// <param name="id">The merchant's ZDO</param>
		/// <param name="places">Set to the places, by map ID</param>
		/// <returns>False when there are none that recent</returns>
		private static bool CachedPlaces(ZDOID id, out Dictionary<string, List<Vector3>> places)
		{
			places = null;
			if (!placesCache.TryGetValue(id, out KeyValuePair<float, Dictionary<string, List<Vector3>>> kept) || Time.time - kept.Key > PlacesKeep)
			{
				return(false);
			}
			places = kept.Value;
			return(true);
		}

		/// <summary>
		/// Gets where a merchant's village stands - the village a wandering merchant came to, or a city's Merchant's own
		/// city, by its anchor
		/// </summary>
		/// <param name="life">The merchant</param>
		/// <returns>Where its farm or anchor stands</returns>
		private static Vector3 HomeOf(IWares life)
		{
			ZDO zdo = life.WaresView().GetZDO();
			return(IsCityMerchant(life) ? zdo.GetVec3(Village.VillageKey, Vector3.zero) : Traveler.HostOf(zdo));
		}

		/// <summary>
		/// Checks whether a merchant is a city's Merchant, with a shop, rather than a wandering trader
		/// </summary>
		/// <param name="life">The merchant</param>
		/// <returns>True when it is</returns>
		private static bool IsCityMerchant(IWares life)
		{
			VillageLife viking = life as VillageLife;
			return(viking != null && viking.IsCityMerchant());
		}

		/// <summary>
		/// Asks the server for the places of a merchant's maps for its village (see TraderMapSearch.Ask) - a city's
		/// Merchant's, of the world's cities - keeping the answer for PlacesKeep seconds, once at a time for each merchant
		/// </summary>
		/// <param name="life">The merchant</param>
		/// <param name="answered">What's done with the places once they're in, or null</param>
		private static void AskPlaces(IWares life, System.Action<Dictionary<string, List<Vector3>>> answered)
		{
			ZDO zdo = life.WaresView().GetZDO();
			ZDOID id = zdo.m_uid;
			if (!placesWaiting.TryGetValue(id, out List<System.Action<Dictionary<string, List<Vector3>>>> waiting))
			{
				waiting = new List<System.Action<Dictionary<string, List<Vector3>>>>();
				placesWaiting[id] = waiting;
				Village village = Village.ForFarm(HomeOf(life));
				Vector3 middle = ((village != null) ? village.Middle : life.WaresBody().transform.position);
				List<TraderMaps.Offer> maps = (IsCityMerchant(life) ? TraderMaps.ShopMaps() : TraderMaps.For(zdo.GetInt(Merchant.WaresBiomeKey, 0)));
				TraderMapSearch.Ask(middle, maps, (Dictionary<string, List<Vector3>> places) =>
				{
					placesCache[id] = new KeyValuePair<float, Dictionary<string, List<Vector3>>>(Time.time, places);
					if (placesWaiting.TryGetValue(id, out List<System.Action<Dictionary<string, List<Vector3>>>> callbacks))
					{
						placesWaiting.Remove(id);
						foreach (System.Action<Dictionary<string, List<Vector3>>> callback in callbacks)
						{
							callback(places);
						}
					}
				});
			}
			if (answered != null)
			{
				waiting.Add(answered);
			}
		}

		/// <summary>
		/// Asks ahead for the places of the maps of a merchant trading, or a city's Merchant, within PrefetchReach of the
		/// local player, so its window opens with them in - every PrefetchInterval seconds, call it from the plugin's Update
		/// </summary>
		public static void Prefetch()
		{
			if (Time.time < nextPrefetch)
			{
				return;
			}
			nextPrefetch = Time.time + PrefetchInterval;
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return;
			}
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character.IsDead() || Vector3.Distance(character.transform.position, player.transform.position) > PrefetchReach)
				{
					continue;
				}
				VillageLife viking = character.GetComponent<VillageLife>();
				IWares life = ((viking != null && viking.IsCityMerchant()) ? viking : Wares.Of(character));
				if (life == null || !(IsCityMerchant(life) || life.TradesNow()))
				{
					continue;
				}
				ZDOID id = character.m_nview.GetZDO().m_uid;
				if (!CachedPlaces(id, out Dictionary<string, List<Vector3>> _) && !placesWaiting.ContainsKey(id))
				{
					AskPlaces(life, null);
				}
			}
		}

		/// <summary>
		/// Closes the window and gives the player back the coins of every buy still waiting on an answer, and what they
		/// were selling a city's shop, for when the mod is turned off and the answers would be dropped - a trader's map whose camp is being settled through
		/// TraderMapSearch.CancelWaiting, which answers it
		/// </summary>
		public static void TurnOff()
		{
			if (IsOpen())
			{
				instance.Hide();
			}
			TraderMapSearch.CancelWaiting();
			Player player = Player.m_localPlayer;
			if (player != null)
			{
				int coins = 0;
				foreach (Pending trade in pending.Values)
				{
					if (trade.Selling)
					{
						TraderTrade.Give(player.GetInventory(), trade.Prefab, trade.Count, player.transform.position);
					}
					else
					{
						coins += trade.Price;
					}
				}
				foreach (KeyValuePair<TraderMaps.Offer, List<Vector3>> map in pendingMaps.Values)
				{
					coins += map.Key.Price;
				}
				TraderTrade.Give(player.GetInventory(), TraderTrade.CoinPrefab, coins, player.transform.position);
			}
			pending.Clear();
			pendingMaps.Clear();
			settling.Clear();
			placesWaiting.Clear();
			shopAsking = null;
		}

		/// <summary>
		/// Closes the window - and a city's shop's, telling the Merchant, so what the player traded with it can't be
		/// traded back
		/// </summary>
		private void Hide()
		{
			if (picker != null)
			{
				picker.Close();
			}
			if (shop && ShopLife() != null)
			{
				ShopLife().TellShopClosed();
			}
			ForgetSales();
			panel.SetActive(false);
			merchant = null;
			shopOffer = null;
			waitingSince = -1f;
			UITooltip.HideTooltip();
		}

		/// <summary>
		/// Forgets what the player sold a city's shop and bought from it, as its window opens or closes, so a trade
		/// answered after that isn't added to the next opening's
		/// </summary>
		private void ForgetSales()
		{
			buyBacks.Clear();
			sellBacks.Clear();
			tradedWares.Clear();
			visit++;
		}

		/// <summary>
		/// Takes the window's rows away
		/// </summary>
		private void ClearRows()
		{
			foreach (Row row in rows)
			{
				Object.Destroy(row.Cell);
			}
			rows.Clear();
		}

		/// <summary>
		/// Lists the window's rows again - the merchant's wares, or what a city's shop sells and buys, and its maps once
		/// the server has answered with what they'd mark for the player (see TraderMapSearch.Marks, and for a shop,
		/// TraderMaps.ShopCities) - in alphabetical order, a shop's under its headers, what it's looking to purchase first
		/// and its other goods after, and makes their parts
		/// </summary>
		private void BuildRows()
		{
			ClearRows();
			foreach (TraderTrade.Ware ware in (shop ? ShopWares() : TraderTrade.WaresOf(merchantZdo)))
			{
				string name = Localization.instance.Localize(ware.Item.m_shared.m_name) + ((ware.Set > 1) ? " x" + ware.Set : "");
				rows.Add(new Row { Ware = ware, Name = name, Need = (shop && IsNeed(ware.Prefab)) });
			}
			if (shop)
			{
				AddCityMaps();
			}
			if (mapPlaces != null)
			{
				foreach (TraderMaps.Offer offer in (shop ? TraderMaps.ShopPlaceMaps() : TraderMaps.For(biome)))
				{
					List<Vector3> places = MapPlaces(offer);
					if (places.Count > 0)
					{
						rows.Add(new Row { Map = offer, Places = places, Name = TraderMaps.TitleFor(offer, TraderMapSearch.PlaceName(places)) });
					}
				}
			}
			rows.Sort((Row a, Row b) => ((a.Need != b.Need) ? (a.Need ? -1 : 1) : string.Compare(a.Name, b.Name, System.StringComparison.CurrentCultureIgnoreCase)));
			bool needs = rows.Exists((Row row) => row.Need);
			purchaseHeader.SetActive(needs);
			purchaseGrid.gameObject.SetActive(needs);
			otherHeader.SetActive(shop && rows.Exists((Row row) => !row.Need));
			foreach (Row row in rows)
			{
				MakeRow(row);
			}
			Refresh();
		}

		/// <summary>
		/// Checks whether an item goes in what a city's shop is looking to purchase - the city buys it, or the player sold
		/// it some since the window opened and can buy it back
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>True when it does</returns>
		private bool IsNeed(string prefab)
		{
			return((shopOffer != null && VillageTradeOffer.Find(shopOffer.Wants, prefab) != null) || buyBacks.Count(prefab) > 0);
		}

		/// <summary>
		/// Checks whether an item has a row in a city's shop - it trades it, or the player can trade some back
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>True when it does</returns>
		private bool Listed(string prefab)
		{
			return(IsNeed(prefab) || sellBacks.Count(prefab) > 0 || (shopOffer != null && VillageTradeOffer.Find(shopOffer.Sells, prefab) != null));
		}

		/// <summary>
		/// Lists what a city's shop trades - what it sells and what it buys, each once, at a wandering merchant's set and
		/// price - and what the player can still trade back, which it may no longer trade
		/// </summary>
		/// <returns>The wares</returns>
		private List<TraderTrade.Ware> ShopWares()
		{
			List<TraderTrade.Ware> wares = new List<TraderTrade.Ware>();
			if (shopOffer == null)
			{
				return(wares);
			}
			List<VillageTradeOffer.Line> lines = new List<VillageTradeOffer.Line>(shopOffer.Sells);
			lines.AddRange(shopOffer.Wants);
			foreach (VillageTradeOffer.Line line in lines)
			{
				ItemDrop.ItemData item = QuestGame.ItemData(line.Prefab);
				if (item != null && !wares.Exists((TraderTrade.Ware ware) => ware.Prefab == line.Prefab))
				{
					wares.Add(new TraderTrade.Ware { Prefab = line.Prefab, Item = item, Set = line.Set, Price = line.Price });
				}
			}
			List<string> traded = buyBacks.Prefabs();
			traded.AddRange(sellBacks.Prefabs());
			foreach (string prefab in traded)
			{
				if (tradedWares.TryGetValue(prefab, out TraderTrade.Ware back) && !wares.Exists((TraderTrade.Ware ware) => ware.Prefab == prefab))
				{
					wares.Add(back);
				}
			}
			return(wares);
		}

		/// <summary>
		/// Adds a row for the map of each of the world's other cities a city's shop sells the player (see
		/// TraderMaps.ShopCities), once the server has answered with where they stand
		/// </summary>
		private void AddCityMaps()
		{
			TraderMaps.Offer map = TraderMaps.CityMap();
			if (mapPlaces == null || map == null || !mapPlaces.TryGetValue(map.Id, out List<Vector3> cities))
			{
				return;
			}
			List<bool> hidden = cities.ConvertAll((Vector3 place) => TraderMapSearch.Hidden(place));
			List<int> sold = TraderMaps.ShopCities(cities, home, hidden);
			foreach (int index in sold)
			{
				List<Vector3> places = new List<Vector3> { cities[index] };
				rows.Add(new Row { Map = map, Places = places, Name = TraderMaps.TitleFor(map, TraderMapSearch.PlaceName(places)) });
			}
			string seen = "City shop: the world has " + cities.Count + " cities, " + (cities.Count - hidden.FindAll((bool unfound) => unfound).Count) + " of them found on your map, and sells maps of " + sold.Count;
			if (seen != lastCityMaps)
			{
				lastCityMaps = seen;
				Plugin.Log.LogInfo(seen);
			}
		}

		/// <summary>
		/// What was last logged of the cities a shop sells maps of, so it's logged only as it changes
		/// </summary>
		private static string lastCityMaps = "";

		/// <summary>
		/// Works out which places a map marks for the player, from those the server sent - for the next biome's, the spot
		/// the village's vikings get to soonest, while it's still under the player's fog
		/// </summary>
		/// <param name="offer">The map</param>
		/// <returns>The places - none when it has nothing they haven't found</returns>
		private List<Vector3> MapPlaces(TraderMaps.Offer offer)
		{
			if (!mapPlaces.TryGetValue(offer.Id, out List<Vector3> places))
			{
				return(new List<Vector3>());
			}
			if (offer.Kind == TraderMaps.Kind.NextBiome)
			{
				return(places.FindAll((Vector3 place) => TraderMapSearch.Hidden(place)));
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
			cell.transform.SetParent((row.Need ? purchaseGrid : grid).transform, false);
			row.Cell = cell;
			row.Whole = cell.AddComponent<CanvasGroup>();
			Image background = cell.AddComponent<Image>();
			if (backgroundTemplate != null)
			{
				background.sprite = backgroundTemplate.sprite;
				background.type = backgroundTemplate.type;
			}
			background.color = RowColor;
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
				tooltip.Set(row.Name, "Marks " + row.Places.Count + ((row.Places.Count == 1) ? " place" : " places") + " on your map that you haven't found yet", tooltipAnchor);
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
			icon.sprite = ((row.Map != null) ? TraderMapSearch.Marker(row.Map) : row.Ware.Item.GetIcon());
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
		/// Updates every row - what the merchant has, or for a city's shop, what it sells or buys, whether the player can
		/// buy or sell any and why not, the set's price in red when they can't afford it, a row dimmed when the merchant
		/// has none - the player's coins, the Sell Treasure button, and the rows' width to share the window's columns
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
				purchaseGrid.cellSize = grid.cellSize;
			}
			Inventory inventory = player.GetInventory();
			int coins = TraderTrade.Coins(inventory);
			if (coinText != null)
			{
				coinText.text = coins.ToString();
			}
			Dictionary<string, int> stock = (shop ? new Dictionary<string, int>() : TraderTrade.StockOf(merchantZdo));
			bool anyTreasure = false;
			bool roomShort = false;
			foreach (Row row in rows)
			{
				if (row.Map != null)
				{
					bool canPay = (coins >= row.Map.Price);
					bool waiting = settling.Contains(row.Map.Id);
					// Most maps are one copy a visit, sold out once anyone has bought it - but a city's shop has no limit
					bool oneCopy = (!shop && TraderMaps.IsOneCopy(row.Map));
					bool soldOut = (oneCopy && !waiting && (!stock.TryGetValue(TraderMaps.StockKey(row.Map), out int copies) || copies <= 0));
					string copy = (oneCopy ? (soldOut ? ", sold out" : ", 1 copy") : "");
					row.Label.text = row.Name + "\n<size=75%><color=" + NoteColor + ">Marks " + row.Places.Count + ((row.Places.Count == 1) ? " place" : " places") + copy + "</color>";
					bool canBuyMap = (canPay && !waiting && !soldOut);
					SetButton(row.Buy, row.BuyTip, canBuyMap, (waiting ? "Marking your map" : (soldOut ? "Sold out" : "Not enough coins")));
					row.Price.color = ((canPay || waiting || soldOut) ? PriceColor() : TooDear);
					row.Body.alpha = 1f;
					row.Whole.alpha = (canBuyMap ? 1f : NoTradeAlpha);
					continue;
				}
				TraderTrade.Ware ware = row.Ware;
				int has = (shop ? ShopCount(shopOffer.Sells, ware.Prefab) : (stock.TryGetValue(ware.Prefab, out int count) ? count : 0));
				bool inStock = (has >= 1);
				// What the shop doesn't sell, a row of what it's looking to purchase buys back from what the player sold it
				int back = ((row.Need && !inStock) ? buyBacks.Count(ware.Prefab) : 0);
				bool buyingBack = (back > 0);
				bool selling = (buyingBack && TradePending(ware.Prefab, true));
				bool afford = (buyingBack ? coins >= buyBacks.Cost(ware.Prefab, 1) : coins >= TraderAmounts.BuyCost(ware.Set, ware.Price, 1));
				bool room = TraderTrade.HasRoom(inventory, ware.Prefab, 1);
				bool canBuy = ((inStock || buyingBack) && !selling && afford && room);
				roomShort |= ((inStock || buyingBack) && afford && !room);
				SetButton(row.Buy, row.BuyTip, canBuy, BuyRefusal(row, inStock, buyingBack, selling, afford));
				int held = TraderTrade.Sellable(inventory, ware.Prefab);
				int least = TraderAmounts.LeastSale(ware.Set, ware.Price);
				// A city's shop buys only what the city needs, as far as its coins go - and what else the player bought from
				// it, it takes back
				int wanted = (shop ? ShopCount(shopOffer.Wants, ware.Prefab) : int.MaxValue);
				int bought = ((shop && wanted < least) ? sellBacks.Count(ware.Prefab) : 0);
				bool sellingBack = (bought > 0 && held > 0);
				bool buying = (sellingBack && TradePending(ware.Prefab, false));
				bool canSell = (sellingBack ? !buying : (held >= least && wanted >= least));
				SetButton(row.Sell, row.SellTip, canSell, SellRefusal(wanted, least, held, bought, buying));
				string note = (row.Need ? NeedNote(wanted, back) : StockNote(has, bought));
				row.Label.text = row.Name + "\n<size=75%><color=" + NoteColor + ">" + note + "</color>";
				// The price is the set's, red while the player's coins don't pay for a whole set, or for one bought back
				row.Price.color = ((buyingBack ? afford : (coins >= ware.Price || !inStock)) ? PriceColor() : TooDear);
				bool noTrade = (!canBuy && !canSell);
				row.Body.alpha = ((inStock || row.Need || bought > 0 || noTrade) ? 1f : OutOfStockAlpha);
				row.Whole.alpha = (noTrade ? NoTradeAlpha : 1f);
				if (held > 0 && TraderStock.Treasure.ContainsKey(ware.Prefab))
				{
					anyTreasure = true;
				}
			}
			if (shop)
			{
				anyTreasure = false;
			}
			SetButton(treasure, treasureTip, anyTreasure, "You have no treasure");
			if (noRoom != null && noRoom.gameObject.activeSelf != roomShort)
			{
				noRoom.gameObject.SetActive(roomShort);
			}
		}

		/// <summary>
		/// Says why a row's Buy button is off
		/// </summary>
		/// <param name="row">The row</param>
		/// <param name="inStock">Whether the merchant has any</param>
		/// <param name="buyingBack">Whether it buys back what the player sold a city's shop</param>
		/// <param name="selling">Whether a sale of the item to the shop is waiting on the Merchant's answer</param>
		/// <param name="afford">Whether the player can pay for one</param>
		/// <returns>Why</returns>
		private static string BuyRefusal(Row row, bool inStock, bool buyingBack, bool selling, bool afford)
		{
			if (!inStock && !buyingBack)
			{
				return(row.Need ? "Only what you sold here can be bought back" : "Out of stock");
			}
			if (selling)
			{
				return("Waiting for the Merchant");
			}
			return(!afford ? "Not enough coins" : "No room in your inventory");
		}

		/// <summary>
		/// Says why a row's Sell button is off
		/// </summary>
		/// <param name="wanted">How many the merchant buys</param>
		/// <param name="least">The fewest worth selling</param>
		/// <param name="held">How many the player has to sell</param>
		/// <param name="bought">How many the player bought from a city's shop that it doesn't buy, which they can sell
		/// back</param>
		/// <param name="buying">Whether a buy of the item from the shop is waiting on the Merchant's answer</param>
		/// <returns>Why</returns>
		private static string SellRefusal(int wanted, int least, int held, int bought, bool buying)
		{
			if (buying)
			{
				return("Waiting for the Merchant");
			}
			if (held <= 0)
			{
				return("You have none to sell");
			}
			if (wanted < least && bought <= 0)
			{
				return("The city doesn't need any");
			}
			return("You have fewer than " + least + " to sell");
		}

		/// <summary>
		/// Writes the second line of a row of a merchant's goods - how many they have, and how many the player bought from
		/// a city's shop and can sell back
		/// </summary>
		/// <param name="has">How many the merchant has</param>
		/// <param name="back">How many the player can sell back</param>
		/// <returns>The line</returns>
		internal static string StockNote(int has, int back)
		{
			string note = has + " in stock";
			return((back > 0) ? note + ", " + back + " to sell back" : note);
		}

		/// <summary>
		/// Writes the second line of a row of what a city's shop is looking to purchase - how many the city buys, and how
		/// many the player can buy back
		/// </summary>
		/// <param name="wanted">How many the city buys</param>
		/// <param name="back">How many the player can buy back</param>
		/// <returns>The line</returns>
		internal static string NeedNote(int wanted, int back)
		{
			string note = ((wanted > 0) ? "Buying " + wanted : "Has enough");
			return((back > 0) ? note + ", " + back + " to buy back" : note);
		}

		/// <summary>
		/// Checks whether a sale of an item to a city's shop, or a buy of it, is waiting on the Merchant's answer, so it
		/// isn't traded back until the Merchant has noted it
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="selling">Whether it's a sale, or else a buy</param>
		/// <returns>True when one is</returns>
		private static bool TradePending(string prefab, bool selling)
		{
			foreach (Pending trade in pending.Values)
			{
				if (trade.Selling == selling && trade.Prefab == prefab)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Counts how many of an item a city's shop sells or buys
		/// </summary>
		/// <param name="lines">What it sells, or what it buys</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>How many, or 0 when it doesn't trade it that way</returns>
		private static int ShopCount(List<VillageTradeOffer.Line> lines, string prefab)
		{
			VillageTradeOffer.Line line = VillageTradeOffer.Find(lines, prefab);
			return((line != null) ? line.Total : 0);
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
		/// Buys a row's item, or its map - for an item, as many as the player picks (see TraderAmountPicker), up to what
		/// the merchant has, their coins pay for and fits in their inventory, starting at a set, or the one when only one
		/// can be bought (see BuyCount), and for a map, paying for it, marking its places on the player's map at once and
		/// taking it off sale for them
		/// </summary>
		/// <param name="row">The row</param>
		private void Buy(Row row)
		{
			Player player = Player.m_localPlayer;
			if (player == null || !HasMerchant() || !row.Buy.interactable)
			{
				return;
			}
			Inventory inventory = player.GetInventory();
			if (row.Map != null)
			{
				if (settling.Contains(row.Map.Id) || !TraderTrade.Pay(inventory, row.Map.Price))
				{
					return;
				}
				// A map of one copy a visit is the merchant's one copy, which its owner hands over to the first to ask (see
				// Traded) - a city's shop sells as many as are bought
				if (!shop && TraderMaps.IsOneCopy(row.Map))
				{
					int asked = nextRequest++;
					pendingMaps[asked] = new KeyValuePair<TraderMaps.Offer, List<Vector3>>(row.Map, row.Places);
					settling.Add(row.Map.Id);
					merchant.AskTrade(asked, TraderMaps.StockKey(row.Map), -1);
					Refresh();
					return;
				}
				if (row.Map.Pin == TraderMaps.Pin.Trader && row.Places.Count > 0)
				{
					TraderMaps.Offer map = row.Map;
					List<Vector3> places = row.Places;
					VillageLife paidTo = ShopLife();
					settling.Add(map.Id);
					TraderMapSearch.PlaceCamp(map.Locations[0], places[0], (bool placed) => CampSettled(map, places, placed, paidTo));
					Refresh();
					return;
				}
				BoughtMap(row.Map, row.Places, ShopLife());
				return;
			}
			if (BuysBack(row))
			{
				BuyBack(row);
				return;
			}
			int most = MostBought(row.Ware);
			if (most <= 0)
			{
				return;
			}
			if (most == 1 || picker == null)
			{
				BuyCount(row, Mathf.Min(most, row.Ware.Set));
				return;
			}
			TraderTrade.Ware ware = row.Ware;
			string name = Localization.instance.Localize(ware.Item.m_shared.m_name);
			int coins = TraderTrade.Coins(inventory);
			picker.Open(name, ware.Item.GetIcon(), 1, most, ware.Set, TraderAmounts.Each(ware.Set, ware.Price), "Cost:", (int count) => TraderAmounts.BuyCost(ware.Set, ware.Price, count), coins, (int count) => BuyCount(row, count));
		}

		/// <summary>
		/// Checks whether a row's Buy button buys back what the player sold a city's shop - a row of what it's looking to
		/// purchase that the shop doesn't sell, with some to buy back
		/// </summary>
		/// <param name="row">The row</param>
		/// <returns>True when it does</returns>
		private bool BuysBack(Row row)
		{
			return(shop && row.Need && row.Ware != null && ShopCount(shopOffer.Sells, row.Ware.Prefab) <= 0 && buyBacks.Count(row.Ware.Prefab) > 0);
		}

		/// <summary>
		/// Buys back what the player sold a city's shop since its window opened - as many as they pick (see
		/// TraderAmountPicker), up to what they can buy back, their coins pay for and fits in their inventory, starting at
		/// all of those, or a set at a time without the picker (see BuyBackCount)
		/// </summary>
		/// <param name="row">The row</param>
		private void BuyBack(Row row)
		{
			int most = MostBoughtBack(row.Ware);
			if (most <= 0)
			{
				return;
			}
			if (most == 1 || picker == null)
			{
				BuyBackCount(row, ((picker == null) ? Mathf.Min(most, row.Ware.Set) : most));
				return;
			}
			TraderTrade.Ware ware = row.Ware;
			string name = Localization.instance.Localize(ware.Item.m_shared.m_name);
			int coins = TraderTrade.Coins(Player.m_localPlayer.GetInventory());
			picker.Open(name, ware.Item.GetIcon(), 1, most, most, TraderAmounts.Each(ware.Set, ware.Price), "Cost:", (int count) => buyBacks.Cost(ware.Prefab, count), coins, (int count) => BuyBackCount(row, count));
		}

		/// <summary>
		/// Works out the most of what the player sold a city's shop they can buy back - what they sold, their coins pay for
		/// and fits in their inventory
		/// </summary>
		/// <param name="ware">The ware</param>
		/// <returns>How many</returns>
		private int MostBoughtBack(TraderTrade.Ware ware)
		{
			Player player = Player.m_localPlayer;
			if (player == null || TradePending(ware.Prefab, true))
			{
				return(0);
			}
			Inventory inventory = player.GetInventory();
			return(TraderTrade.Room(inventory, ware.Prefab, buyBacks.MostAffordable(ware.Prefab, TraderTrade.Coins(inventory))));
		}

		/// <summary>
		/// Buys back a number of what the player sold a city's shop - paying their share of what the sales paid (see
		/// ShopReturns.Cost) and asking the Merchant for them (see Traded and ShopTraded) - as long as they can still buy
		/// back that many
		/// </summary>
		/// <param name="row">The row</param>
		/// <param name="count">How many</param>
		private void BuyBackCount(Row row, int count)
		{
			Player player = Player.m_localPlayer;
			if (player == null || !HasMerchant() || count <= 0 || count > MostBoughtBack(row.Ware))
			{
				return;
			}
			string prefab = row.Ware.Prefab;
			int cost = buyBacks.Cost(prefab, count);
			if (cost < 0 || !TraderTrade.Pay(player.GetInventory(), cost))
			{
				return;
			}
			buyBacks.Take(prefab, count);
			int request = nextRequest++;
			pending[request] = new Pending { Prefab = prefab, Count = count, Price = cost, BuyBack = true, Visit = visit };
			ShopLife().AskShopBuyBack(request, prefab, count, cost);
			Refresh();
		}

		/// <summary>
		/// Works out the most of a ware the local player can buy - what the merchant has, or a city's shop sells, their
		/// coins pay for and fits in their inventory
		/// </summary>
		/// <param name="ware">The ware</param>
		/// <returns>How many</returns>
		private int MostBought(TraderTrade.Ware ware)
		{
			Player player = Player.m_localPlayer;
			if (player == null || merchantZdo == null || !merchantZdo.IsValid())
			{
				return(0);
			}
			Inventory inventory = player.GetInventory();
			int has = (shop ? ShopCount(shopOffer.Sells, ware.Prefab) : (TraderTrade.StockOf(merchantZdo).TryGetValue(ware.Prefab, out int count) ? count : 0));
			int most = Mathf.Min(has, TraderAmounts.MostAffordable(ware.Set, ware.Price, TraderTrade.Coins(inventory)));
			return(TraderTrade.Room(inventory, ware.Prefab, most));
		}

		/// <summary>
		/// Buys a number of a row's item - paying for them and asking the merchant, or a city's Merchant, for them (see
		/// Traded and ShopTraded) - as long as the player can still buy that many
		/// </summary>
		/// <param name="row">The row</param>
		/// <param name="count">How many</param>
		private void BuyCount(Row row, int count)
		{
			Player player = Player.m_localPlayer;
			if (player == null || !HasMerchant() || count <= 0 || count > MostBought(row.Ware))
			{
				return;
			}
			TraderTrade.Ware ware = row.Ware;
			int cost = TraderAmounts.BuyCost(ware.Set, ware.Price, count);
			if (!TraderTrade.Pay(player.GetInventory(), cost))
			{
				return;
			}
			int request = nextRequest++;
			pending[request] = new Pending { Prefab = ware.Prefab, Count = count, Price = cost, Visit = visit };
			if (shop)
			{
				tradedWares[ware.Prefab] = ware;
				ShopLife().AskShopBuy(request, ware.Prefab, count, cost);
			}
			else
			{
				merchant.AskTrade(request, ware.Prefab, -count);
			}
			Refresh();
		}

		/// <summary>
		/// Marks a bought map's places on the player's map, tells them and takes it off sale for them - for a city's map,
		/// has the city built in the background before they get there (see CitySetupQueue), and for one a city's shop
		/// sold, pays its coins into the city's chests (see VillageLife.PayShopMap)
		/// </summary>
		/// <param name="map">The map</param>
		/// <param name="places">The places it marks</param>
		/// <param name="paidTo">The city's Merchant whose shop sold it, or null for a wandering trader</param>
		private static void BoughtMap(TraderMaps.Offer map, List<Vector3> places, VillageLife paidTo)
		{
			TraderMapSearch.Pin(map, places);
			if (map.Kind == TraderMaps.Kind.City)
			{
				CitySetupQueue.Want(places);
			}
			string title = TraderMaps.TitleFor(map, TraderMapSearch.PlaceName(places));
			if (paidTo != null)
			{
				paidTo.PayShopMap(map.Id, title);
			}
			Notice("Bought " + title);
			if (IsOpen())
			{
				instance.PlayBuy();
				instance.BuildRows();
			}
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
		/// Tells the player how a buy went - in place of the window's title for NoticeTime, over the merchant's name and
		/// clear of the wares, or in the middle of the screen once they've closed it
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
			Player player = Player.m_localPlayer;
			if (player != null)
			{
				player.Message(MessageHud.MessageType.Center, text);
			}
		}

		/// <summary>
		/// Puts the merchant's name back in the window's title once a notice has shown for NoticeTime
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
		/// Takes the server's answer to settling the trader's camp a map marks (see TraderMapSearch.PlaceCamp) - marking
		/// it once it's placed for good, or giving the player their coins back when it can't be, as when another of the
		/// trader's camps was placed first
		/// </summary>
		/// <param name="map">The trader's map</param>
		/// <param name="places">The camp it marks</param>
		/// <param name="placed">Whether the camp is there for good</param>
		/// <param name="paidTo">The city's Merchant whose shop sold it, or null for a wandering trader</param>
		private static void CampSettled(TraderMaps.Offer map, List<Vector3> places, bool placed, VillageLife paidTo)
		{
			settling.Remove(map.Id);
			if (placed)
			{
				BoughtMap(map, places, paidTo);
				return;
			}
			Player player = Player.m_localPlayer;
			if (player != null)
			{
				TraderTrade.Give(player.GetInventory(), TraderTrade.CoinPrefab, map.Price, player.transform.position);
				Notice("That map is out of date");
			}
			if (IsOpen())
			{
				instance.BuildRows();
			}
		}

		/// <summary>
		/// Takes the merchant's answer to the buy of a map of one copy a visit - marking the map's places when the player got its copy, or
		/// giving them their coins back when someone else bought it first
		/// </summary>
		/// <param name="map">The map</param>
		/// <param name="places">The places it marks</param>
		/// <param name="done">Whether the merchant still had its copy</param>
		private static void MapTraded(TraderMaps.Offer map, List<Vector3> places, bool done)
		{
			settling.Remove(map.Id);
			if (done)
			{
				BoughtMap(map, places, null);
				return;
			}
			Player player = Player.m_localPlayer;
			if (player != null)
			{
				TraderTrade.Give(player.GetInventory(), TraderTrade.CoinPrefab, map.Price, player.transform.position);
				Notice("Sold out");
			}
			if (IsOpen())
			{
				instance.BuildRows();
			}
		}

		/// <summary>
		/// Takes the merchant's answer to a buy - giving the player the set, or their coins back when the merchant had run
		/// out - or to a map of one copy a visit's (see MapTraded)
		/// </summary>
		/// <param name="request">The buy's number</param>
		/// <param name="done">Whether the merchant had the set</param>
		public static void Traded(int request, bool done)
		{
			if (pendingMaps.TryGetValue(request, out KeyValuePair<TraderMaps.Offer, List<Vector3>> map))
			{
				pendingMaps.Remove(request);
				MapTraded(map.Key, map.Value, done);
				return;
			}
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
			bool open = (IsOpen() && instance.visit == buy.Visit);
			if (buy.Selling)
			{
				Sold(player, buy, done);
			}
			else if (!done && buy.BuyBack)
			{
				// The Merchant's owner no longer has the sale to check it against, as when someone else's game runs them now
				TraderTrade.Give(inventory, TraderTrade.CoinPrefab, buy.Price, player.transform.position);
				if (open)
				{
					instance.buyBacks.Remove(buy.Prefab);
				}
				Notice("That can't be bought back now");
			}
			else if (!done)
			{
				TraderTrade.Give(inventory, TraderTrade.CoinPrefab, buy.Price, player.transform.position);
				Notice("Sold out");
			}
			else
			{
				TraderTrade.Give(inventory, buy.Prefab, buy.Count, player.transform.position);
				// What's bought from a city's shop, not back, can be sold back while the window is open
				if (open && instance.shop && !buy.BuyBack)
				{
					instance.sellBacks.Add(buy.Prefab, buy.Count, buy.Price);
				}
				ItemDrop.ItemData item = Merchant.ItemData(buy.Prefab);
				if (item != null)
				{
					player.ShowPickupMessage(item, buy.Count);
					string name = Localization.instance.Localize(item.m_shared.m_name);
					Notice("Bought " + name + ((buy.Count > 1) ? " x" + buy.Count : ""));
				}
				if (instance != null)
				{
					instance.PlayBuy();
				}
			}
			if (open && (buy.BuyBack || buy.SellBack) && !instance.Listed(buy.Prefab))
			{
				instance.BuildRows();
			}
			else if (instance != null && instance.panel.activeSelf)
			{
				instance.Refresh();
			}
		}

		/// <summary>
		/// Takes a city's Merchant's answer to a trade in their shop - as Traded does - and brings the shop up to date with
		/// what it offers now, closing it once the Merchant can't trade any more
		/// </summary>
		/// <param name="life">The Merchant's life</param>
		/// <param name="request">The trade's number</param>
		/// <param name="done">Whether it went through</param>
		/// <param name="text">What the shop offers now, written by VillageTradeOffer.Write, or "" when the Merchant can't
		/// trade</param>
		public static void ShopTraded(VillageLife life, int request, bool done, string text)
		{
			Traded(request, done);
			if (IsOpen() && instance.shop && ReferenceEquals(instance.merchant, life))
			{
				instance.SetShopOffer(life, text);
			}
		}

		/// <summary>
		/// Finishes a sale to a city's shop once the Merchant has answered - paying the player when the Merchant took it,
		/// which they can buy back while the window that sold it is open unless they were selling back what they bought,
		/// and giving back what they sold when the city no longer needed it, couldn't pay or can't take it back
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="sale">The sale</param>
		/// <param name="done">Whether the Merchant took it</param>
		private static void Sold(Player player, Pending sale, bool done)
		{
			Inventory inventory = player.GetInventory();
			bool open = (IsOpen() && instance.shop && instance.visit == sale.Visit);
			if (!done)
			{
				TraderTrade.Give(inventory, sale.Prefab, sale.Count, player.transform.position);
				if (sale.SellBack)
				{
					// The Merchant's owner no longer has the buy to check it against, or the city's coins are short
					if (open)
					{
						instance.sellBacks.Remove(sale.Prefab);
					}
					Notice("That can't be sold back now");
					return;
				}
				Notice("The city no longer needs that");
				return;
			}
			TraderTrade.Give(inventory, TraderTrade.CoinPrefab, sale.Price, player.transform.position);
			if (open && !sale.SellBack)
			{
				instance.buyBacks.Add(sale.Prefab, sale.Count, sale.Price);
			}
			ItemDrop.ItemData item = Merchant.ItemData(sale.Prefab);
			if (item != null)
			{
				string text = ((sale.Count > 1) ? sale.Count + "x" : "") + item.m_shared.m_name;
				player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$msg_sold", text, sale.Price.ToString()), 0, item.GetIcon());
			}
			if (instance != null)
			{
				instance.PlaySell();
			}
		}

		/// <summary>
		/// Sells a row's item to the merchant - as many as the player picks (see TraderAmountPicker), from the fewest that
		/// pay a coin (see TraderAmounts.LeastSale) to all they can sell, starting at a set, or those when that's all
		/// they can pick (see SellCount)
		/// </summary>
		/// <param name="row">The row</param>
		private void Sell(Row row)
		{
			Player player = Player.m_localPlayer;
			if (player == null || !HasMerchant() || row.Ware == null || !row.Sell.interactable)
			{
				return;
			}
			if (SellsBack(row))
			{
				SellBack(row);
				return;
			}
			Inventory inventory = player.GetInventory();
			TraderTrade.Ware ware = row.Ware;
			int held = SellableNow(inventory, ware);
			int least = TraderAmounts.LeastSale(ware.Set, ware.Price);
			if (held < least)
			{
				return;
			}
			if (held == least || picker == null)
			{
				SellCount(row, ((picker == null) ? Mathf.Min(held, Mathf.Max(least, ware.Set)) : held));
				return;
			}
			string name = Localization.instance.Localize(ware.Item.m_shared.m_name);
			int start = Mathf.Clamp(ware.Set, least, held);
			picker.Open(name, ware.Item.GetIcon(), least, held, start, TraderAmounts.Each(ware.Set, ware.Price), "You Get:", (int count) => TraderAmounts.SalePay(ware.Set, ware.Price, count), TraderTrade.Coins(inventory), (int count) => SellCount(row, count));
		}

		/// <summary>
		/// Checks whether a row's Sell button sells back what the player bought from a city's shop - one the city doesn't
		/// buy, with some to sell back
		/// </summary>
		/// <param name="row">The row</param>
		/// <returns>True when it does</returns>
		private bool SellsBack(Row row)
		{
			if (!shop || row.Ware == null || sellBacks.Count(row.Ware.Prefab) <= 0)
			{
				return(false);
			}
			return(ShopCount(shopOffer.Wants, row.Ware.Prefab) < TraderAmounts.LeastSale(row.Ware.Set, row.Ware.Price));
		}

		/// <summary>
		/// Sells back what the player bought from a city's shop since its window opened - as many as they pick (see
		/// TraderAmountPicker), up to what they bought and still have, starting at all of those, or a set at a time without
		/// the picker (see SellBackCount)
		/// </summary>
		/// <param name="row">The row</param>
		private void SellBack(Row row)
		{
			int most = MostSoldBack(row.Ware);
			if (most <= 0)
			{
				return;
			}
			if (most == 1 || picker == null)
			{
				SellBackCount(row, ((picker == null) ? Mathf.Min(most, row.Ware.Set) : most));
				return;
			}
			TraderTrade.Ware ware = row.Ware;
			string name = Localization.instance.Localize(ware.Item.m_shared.m_name);
			int coins = TraderTrade.Coins(Player.m_localPlayer.GetInventory());
			picker.Open(name, ware.Item.GetIcon(), 1, most, most, TraderAmounts.Each(ware.Set, ware.Price), "You Get:", (int count) => sellBacks.Refund(ware.Prefab, count), coins, (int count) => SellBackCount(row, count));
		}

		/// <summary>
		/// Works out the most of what the player bought from a city's shop they can sell back - what they bought and still
		/// have
		/// </summary>
		/// <param name="ware">The ware</param>
		/// <returns>How many</returns>
		private int MostSoldBack(TraderTrade.Ware ware)
		{
			Player player = Player.m_localPlayer;
			if (player == null || TradePending(ware.Prefab, false))
			{
				return(0);
			}
			return(Mathf.Min(sellBacks.Count(ware.Prefab), TraderTrade.Sellable(player.GetInventory(), ware.Prefab)));
		}

		/// <summary>
		/// Sells back a number of what the player bought from a city's shop - taking them from their inventory and asking
		/// the Merchant to pay their share of what the buys cost (see ShopReturns.Refund), which they're paid once the
		/// Merchant takes them (see Sold) - as long as they can still sell back that many
		/// </summary>
		/// <param name="row">The row</param>
		/// <param name="count">How many</param>
		private void SellBackCount(Row row, int count)
		{
			Player player = Player.m_localPlayer;
			if (player == null || !HasMerchant() || count <= 0 || count > MostSoldBack(row.Ware))
			{
				return;
			}
			string prefab = row.Ware.Prefab;
			int refund = sellBacks.Refund(prefab, count);
			if (refund < 0 || TraderTrade.Take(player.GetInventory(), prefab, count) == 0)
			{
				return;
			}
			sellBacks.TakeRefund(prefab, count);
			int request = nextRequest++;
			pending[request] = new Pending { Prefab = prefab, Count = count, Price = refund, Selling = true, SellBack = true, Visit = visit };
			ShopLife().AskShopSellBack(request, prefab, count, refund);
			Refresh();
		}

		/// <summary>
		/// Works out how many of a ware the player can sell now - all they have, or to a city's shop, as many as the city
		/// buys
		/// </summary>
		/// <param name="inventory">The player's inventory</param>
		/// <param name="ware">The ware</param>
		/// <returns>How many</returns>
		private int SellableNow(Inventory inventory, TraderTrade.Ware ware)
		{
			int held = TraderTrade.Sellable(inventory, ware.Prefab);
			return(shop ? Mathf.Min(held, ShopCount(shopOffer.Wants, ware.Prefab)) : held);
		}

		/// <summary>
		/// Sells a number of a row's item to the merchant - taking them from the player's inventory across their stacks
		/// (see TraderTrade.Take), paying them and putting them in the merchant's stock - as long as they still have that
		/// many and they pay a coin. To a city's shop, the player is paid once the Merchant takes them (see Sold)
		/// </summary>
		/// <param name="row">The row</param>
		/// <param name="count">How many</param>
		private void SellCount(Row row, int count)
		{
			Player player = Player.m_localPlayer;
			if (player == null || !HasMerchant())
			{
				return;
			}
			Inventory inventory = player.GetInventory();
			TraderTrade.Ware ware = row.Ware;
			int paid = TraderAmounts.SalePay(ware.Set, ware.Price, count);
			if (paid <= 0 || count > SellableNow(inventory, ware) || TraderTrade.Take(inventory, ware.Prefab, count) == 0)
			{
				return;
			}
			if (shop)
			{
				int request = nextRequest++;
				pending[request] = new Pending { Prefab = ware.Prefab, Count = count, Price = paid, Selling = true, Visit = visit };
				tradedWares[ware.Prefab] = ware;
				ShopLife().AskShopSell(request, ware.Prefab, count, paid);
				Refresh();
				return;
			}
			TraderTrade.Give(inventory, TraderTrade.CoinPrefab, paid, player.transform.position);
			merchant.AskTrade(0, ware.Prefab, count);
			PlaySell();
			string text = ((count > 1) ? count + "x" : "") + ware.Item.m_shared.m_name;
			player.Message(MessageHud.MessageType.TopLeft, Localization.instance.Localize("$msg_sold", text, paid.ToString()), 0, ware.Item.GetIcon());
			Refresh();
		}

		/// <summary>
		/// Sells all of the player's treasure the merchant buys at once, at what it's worth - the coins' sound once for
		/// each stack sold, up to SoundsMax times, a little apart, as if the sell button were clicked again and again
		/// </summary>
		private void SellTreasure()
		{
			Player player = Player.m_localPlayer;
			if (player == null || !HasMerchant())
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
		/// Scrolls the wares ScrollRows rows for each frame the mouse wheel turns, up or down by which way it turned -
		/// the game's wheel input comes a notch a frame, in amounts too small for the ScrollRect's own scrolling
		/// </summary>
		/// <param name="wheel">How far the wheel turned this frame, from the game's input</param>
		private void Scroll(float wheel)
		{
			if (wheel == 0f || content == null || wares == null)
			{
				return;
			}
			float step = ScrollRows * (RowHeight + grid.spacing.y);
			float most = Mathf.Max(0f, content.rect.height - wares.rect.height);
			Vector2 at = content.anchoredPosition;
			at.y = Mathf.Clamp(at.y - Mathf.Sign(wheel) * step, 0f, most);
			content.anchoredPosition = at;
		}

		/// <summary>
		/// While the mod is on, counts the frames it's been closed, and while it's open, closes it once the player dies, walks away from the
		/// merchant, opens their inventory or map, or presses Escape, the use key or the gamepad's back button - which
		/// while the amount picker is open go to it instead (see TraderAmountPicker.Update) - and
		/// puts the title back after a notice, scrolls the wares by the mouse wheel, plays the coins' sounds selling
		/// treasure queued, and every RefreshInterval closes it once the merchant's in danger (see VillageLife.InDanger),
		/// or else tells the merchant the player is still trading, so it holds still (see VillageLife.Browse, and for a
		/// city's Merchant VillageLife.HoldForTrade, also asked every ShopOfferInterval what their shop offers now), and
		/// updates the rows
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
			// Waiting on the map places, the wares show once OpenWait has passed, and the maps are added when they come in
			if (waitingSince >= 0f && Time.time - waitingSince >= OpenWait)
			{
				Reveal(null);
			}
			Player player = Player.m_localPlayer;
			if (player == null || player.IsDead() || player.InCutscene() || !HasMerchant() || merchant.WaresBody().IsDead() || Vector3.Distance(merchant.WaresBody().transform.position, player.transform.position) > HideDistance || InventoryGui.IsVisible() || Minimap.IsOpen())
			{
				Hide();
				return;
			}
			bool keys = ((Chat.instance == null || !Chat.instance.HasFocus()) && !Console.IsVisible() && !Menu.IsVisible());
			if (picker != null && picker.IsOpen())
			{
				if (keys)
				{
					picker.Update();
				}
			}
			else if (keys && (ZInput.GetButtonDown("JoyButtonB") || ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("Use")))
			{
				ZInput.ResetButtonStatus("JoyButtonB");
				ZInput.ResetButtonStatus("Use");
				Hide();
				return;
			}
			else if (keys)
			{
				Scroll(ZInput.GetMouseScrollWheel());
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
				if (merchant.InDanger())
				{
					Hide();
					player.Message(MessageHud.MessageType.Center, (shop ? "The Merchant" : "The trader") + " won't trade with danger about");
					return;
				}
				if (shop)
				{
					ShopLife().HoldForTrade();
					if (Time.time >= nextShopAsk)
					{
						nextShopAsk = Time.time + ShopOfferInterval;
						ShopLife().AskShop(true);
					}
				}
				else
				{
					merchant.Browse();
				}
				Refresh();
			}
		}
	}
}
