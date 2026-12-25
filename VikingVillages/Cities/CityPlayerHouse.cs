using System.Collections.Generic;
using System.Globalization;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Player House (see CITIES.md's Player House) - built from its blueprint like the city's other buildings,
	/// but no viking's home: its doors start closed to the vikings and its chests are never theirs, before it's sold or
	/// after. A player buys it from the Jarl by pressing BuyKey at them, which their hover text shows while it's for sale,
	/// or by using coins on them, once they've introduced themselves to half the vikings living in the city, for Price
	/// coins or as many as the Shop's coin chests, the city's treasury, have room for (see PriceNow). Its doors and chests
	/// then become the player's, as if they had built them, so they can open its doors to the vikings. Until it's sold, no
	/// player can use its chests, beds, fires and lights, portals or workstations (see CityPlayerHousePatches), and its
	/// fires and lights stand empty until the sale fills them from the city's chests
	/// </summary>
	/// <remarks>
	/// Who owns it is kept on its pieces rather than the city's anchor, which another client may own - a house whose
	/// doors and chests a player built is theirs
	/// </remarks>
	internal static class CityPlayerHouse
	{
		/// <summary>
		/// On each piece of a city's Player House, that it's one of its pieces
		/// </summary>
		public static readonly int PieceKey = "kriona.VikingVillages.playerHousePiece".GetStableHashCode();

		/// <summary>
		/// On each door and chest of a sold Player House, the name of the player who bought it
		/// </summary>
		private static readonly int OwnerNameKey = "kriona.VikingVillages.playerHouseOwner".GetStableHashCode();

		/// <summary>
		/// On each door, chest and piece a player can't use until the house is sold (see Locked) of a sold Player House,
		/// that it's sold
		/// </summary>
		private static readonly int SoldKey = "kriona.VikingVillages.playerHouseSold".GetStableHashCode();

		/// <summary>
		/// On each of the Shop's coin chests, that it's the city's treasury, which the Player House's price is paid into
		/// </summary>
		public static readonly int TreasuryKey = "kriona.VikingVillages.cityTreasury".GetStableHashCode();

		/// <summary>
		/// On a city's generator, that the sale signs of its sold Player House and the post they hang on have been
		/// written over and handed to its owner (see MarkSold)
		/// </summary>
		private static readonly int SignsSoldKey = "kriona.VikingVillages.playerHouseSignsSold".GetStableHashCode();

		/// <summary>
		/// On a city's generator, that the pieces of its sold Player House have been taken out of the city's noted pieces
		/// (see LeaveToOwner)
		/// </summary>
		private static readonly int LeftToOwnerKey = "kriona.VikingVillages.playerHouseLeftToOwner".GetStableHashCode();

		/// <summary>
		/// How far past a Player House's walls a noted piece still counts as the house's, in meters - its walls stand on
		/// its edge
		/// </summary>
		private const float PiecePadding = 1f;

		/// <summary>
		/// The start of the prefab names of the wood poles a Player House's sale signs can hang on, and how far a sign
		/// hangs from one across the ground, in meters
		/// </summary>
		private const string PostPrefix = "wood_pole";
		private const float PostReach = 1f;

		/// <summary>
		/// What the sale signs say once the house is sold - the For Sale sign's words, picked out by them, written over as
		/// sold, and the other's as a welcome to its owner, "{0}" standing for their name
		/// </summary>
		internal const string ForSaleWords = "For Sale";
		internal const string SoldText = "<color=white>Sold!<color=yellow>💰";
		internal const string WelcomeText = "<color=white>Welcome, {0}";

		/// <summary>
		/// What a player is told, on the hover text and on using it, about a piece of the house they can't use until it's
		/// sold
		/// </summary>
		internal const string LockedNote = "Buy the house from the Jarl to use this";

		/// <summary>
		/// What the house costs when the treasury has room for it (see PriceNow), and the coins it's paid in
		/// </summary>
		internal const int Price = 4000;
		internal const string CoinPrefab = "Coins";

		/// <summary>
		/// The key that buys the house from the Jarl the player looks at - one the game leaves free, which the village debug
		/// panel only takes at a village's fire
		/// </summary>
		public const KeyCode BuyKey = KeyCode.H;

		/// <summary>
		/// How often the hover text looks again at whether the house of the Jarl the player looks at is for sale, in
		/// seconds, since it's asked every frame and finding the house's pieces looks through the ZDOs around it
		/// </summary>
		private const float ForSaleRecheck = 1f;

		/// <summary>
		/// The Jarl whose house's sale was last looked at, when, whether it was for sale, and the price shown for it
		/// </summary>
		private static ZDOID checkedJarl = ZDOID.None;
		private static float checkedAt;
		private static bool checkedForSale;
		private static int checkedPrice;

		/// <summary>
		/// The Jarl last asked with the key, and when, so holding it or pressing it again doesn't have them answer again
		/// until AskWait passes
		/// </summary>
		private static ZDOID askedJarl = ZDOID.None;
		private static float askedAt;
		private const float AskWait = 2f;

		/// <summary>
		/// How many of the vikings a player hasn't met the Jarl names
		/// </summary>
		private const int UnmetNamed = 2;

		/// <summary>
		/// The share of the vikings living in the city a player has to have introduced themselves to before the Jarl sells
		/// them the house
		/// </summary>
		internal const float MetShare = 0.5f;

		/// <summary>
		/// The share of the time the Jarl offers the house to a player talking to them while it's for sale
		/// </summary>
		private const float OfferChance = 0.3f;

		/// <summary>
		/// What the Jarl says - offering the house, for less with "{2}" for the price when the treasury hasn't room for all
		/// of it, or for nothing when it's full, sending a player to meet everyone first with "{1}" for the names of those
		/// they haven't met, turning down too few coins with "{1}" for how many they have and "{2}" for the price, selling
		/// it, giving it away while the treasury is full, and to the player who owns it or to another once it's sold, with
		/// "{1}" for its owner's name - each with "{0}" for the player's name
		/// </summary>
		internal static readonly string[] Offer =
		{
			"The empty house in town is for sale, {0}. Four thousand coins, paid to me, and it's yours.",
			"We've a house no one lives in, {0}. Bring me four thousand coins and the key is yours.",
			"A friend of this city should have a roof here, {0}. The empty house is yours for four thousand coins."
		};
		internal static readonly string[] OfferLess =
		{
			"The empty house in town is for sale, {0}. The treasury is nearly full, so {2} will do.",
			"We've a house no one lives in, {0}. We've little room left for coins, so it's yours for {2}."
		};
		internal static readonly string[] OfferFree =
		{
			"The empty house in town needs an owner, {0}. The treasury is full, so it won't cost you a coin.",
			"We've a house no one lives in, {0}. We've no room for more coins, so just ask and it's yours."
		};
		internal static readonly string[] MeetFirst =
		{
			"I only sell to someone this city knows, {0}. You haven't met {1} yet.",
			"Get to know our people first, {0}. Start with {1}.",
			"Not yet, {0}. Introduce yourself around first - {1}, for one."
		};
		internal static readonly string[] TooFew =
		{
			"The house is {2}, {0}. You have {1}.",
			"That's only {1}, {0}. The price is {2}."
		};
		internal static readonly string[] Sold =
		{
			"Done, {0}! The house is yours.",
			"Welcome home, {0}. The house is yours - make it your own."
		};
		internal static readonly string[] SoldFree =
		{
			"Keep your coins, {0}, the treasury is full. The house is yours.",
			"We've no room for more coins, {0}. The house is yours, and welcome home."
		};
		internal static readonly string[] Owned =
		{
			"The house is already yours, {0}.",
			"You've a home here already, {0}."
		};
		internal static readonly string[] SoldToOther =
		{
			"The house is sold, {0}. It's {1}'s now."
		};

		/// <summary>
		/// Checks whether a piece is one of a Player House's
		/// </summary>
		/// <param name="zdo">The piece's ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsPiece(ZDO zdo)
		{
			return(zdo != null && zdo.GetBool(PieceKey));
		}

		/// <summary>
		/// Checks whether a bed is in a city's Player House, which no viking sleeps in or calls its own - one of the
		/// house's own beds, or one standing inside its walls, like a bed a player built there
		/// </summary>
		/// <param name="places">The city's buildings (see CityHomes.Places)</param>
		/// <param name="bed">The bed's ZDO</param>
		/// <returns>True when it is</returns>
		internal static bool HasBed(List<CityHomes.Place> places, ZDO bed)
		{
			if (IsPiece(bed))
			{
				return(true);
			}
			Vector3 position = bed.GetPosition();
			foreach (CityHomes.Place place in places)
			{
				if (IsDesign(place.Design) && Village.InHouse(place.House, position, 0.5f))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a design is the Player House's
		/// </summary>
		/// <param name="file">The design's file name</param>
		/// <returns>True when it is</returns>
		internal static bool IsDesign(string file)
		{
			return(file != null && CityDesigns.Is(file, CityHomes.PlayerHouseName));
		}

		/// <summary>
		/// Checks whether one of a city's items is part of its Player House
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		internal static bool Has(CityPlan plan, CityPlan.Item item)
		{
			return(item.Building >= 0 && IsDesign(System.IO.Path.GetFileNameWithoutExtension(plan.Buildings[item.Building].Design.File ?? "")));
		}

		/// <summary>
		/// Marks a piece just built in a Player House as its piece - a door as closed to the vikings, a fire or light as
		/// empty, to be filled when the house is sold (see StockFires), and a portal with a random name, so it leads
		/// nowhere (see CityPlayerHousePortals)
		/// </summary>
		/// <param name="instance">The piece</param>
		/// <param name="zdo">Its ZDO</param>
		public static void Mark(GameObject instance, ZDO zdo)
		{
			zdo.Set(PieceKey, true);
			if (instance.GetComponent<Door>() != null)
			{
				VikingDoors.MarkClosed(zdo);
			}
			Fireplace fire = instance.GetComponent<Fireplace>();
			if (fire != null && !fire.m_infiniteFuel)
			{
				zdo.Set(ZDOVars.s_fuel, 0f);
			}
			if (instance.GetComponent<TeleportWorld>() != null)
			{
				CityPlayerHousePortals.NameBuilt(zdo);
			}
		}

		/// <summary>
		/// Marks a portal just built back in a city's Player House as its piece again while the house is for sale (see
		/// Mark), so no one can use it and it's joined to no other portal
		/// </summary>
		/// <param name="instance">The piece just built back, owned by this client</param>
		/// <param name="village">Its village</param>
		/// <returns>True when it was a portal of a house for sale</returns>
		public static bool RestorePortal(GameObject instance, Village village)
		{
			ZNetView view = instance.GetComponent<ZNetView>();
			if (village == null || !village.IsCity() || view == null || view.GetZDO() == null || instance.GetComponent<TeleportWorld>() == null)
			{
				return(false);
			}
			if (!Find(village, out VillagePaths.House house) || !Village.InHouse(house, instance.transform.position, PortalPadding) || OwnerOf(village, house) != 0L)
			{
				return(false);
			}
			Mark(instance, view.GetZDO());
			return(true);
		}

		/// <summary>
		/// Checks whether a player can't use something until its Player House is sold - its chests, beds, fires and
		/// lights, portals and workstations, while the house is for sale
		/// </summary>
		/// <param name="target">What the player looks at or uses, or null</param>
		/// <returns>True when they can't</returns>
		public static bool Locked(GameObject target)
		{
			ZNetView view = ((target != null) ? target.GetComponentInParent<ZNetView>() : null);
			if (view == null || !view.IsValid() || !IsPiece(view.GetZDO()) || view.GetZDO().GetBool(SoldKey))
			{
				return(false);
			}
			return(Lockable(view.gameObject));
		}

		/// <summary>
		/// Checks whether a piece is one a player can't use until its Player House is sold - a chest, bed, fire or light,
		/// portal or workstation
		/// </summary>
		/// <param name="piece">The piece or its prefab</param>
		/// <returns>True when it is</returns>
		private static bool Lockable(GameObject piece)
		{
			return(piece != null && (piece.GetComponent<Container>() != null || piece.GetComponent<Bed>() != null || piece.GetComponent<Fireplace>() != null || piece.GetComponent<TeleportWorld>() != null || piece.GetComponent<CraftingStation>() != null || piece.GetComponent<CookingStation>() != null || piece.GetComponent<Smelter>() != null || piece.GetComponent<Fermenter>() != null));
		}

		/// <summary>
		/// Tells a player they can't use a piece of a Player House until it's sold
		/// </summary>
		/// <param name="player">The player</param>
		public static void Refuse(Player player)
		{
			player.Message(MessageHud.MessageType.Center, LockedNote);
		}

		/// <summary>
		/// Picks a line for the Jarl to offer the house with at its price now, OfferChance of the time while it's for sale
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="jarl">The Jarl's ZDO</param>
		/// <param name="viking">The Jarl</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null</returns>
		public static string OfferFor(Village village, ZDO jarl, Character viking, string player)
		{
			if (!IsJarlOf(village, jarl) || !Find(village, out VillagePaths.House house) || OwnerOf(village, house) != 0L || Random.value >= OfferChance)
			{
				return(null);
			}
			int price = PriceNow(village);
			string[] lines = ((price >= Price) ? Offer : ((price > 0) ? OfferLess : OfferFree));
			return(Line(viking, lines, player, "", PriceWords(price)));
		}

		/// <summary>
		/// Works out what the house costs now - as many coins as the treasury's chests have room for, whoever has them
		/// open, up to Price - or Price when none of them is loaded here
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The coins, 0 when the treasury is full</returns>
		private static int PriceNow(Village village)
		{
			ItemDrop.ItemData coin = CoinData();
			List<Container> treasury = Treasury(village);
			return((coin != null && treasury.Count > 0) ? PriceFor(Room(treasury, coin)) : Price);
		}

		/// <summary>
		/// Works out what the house costs for the room the treasury has
		/// </summary>
		/// <param name="room">How many coins it has room for</param>
		/// <returns>The coins, from 0 to Price</returns>
		internal static int PriceFor(int room)
		{
			return(Mathf.Clamp(room, 0, Price));
		}

		/// <summary>
		/// Gets the price a player looking at a Jarl is shown on their hover text (see Prompt)
		/// </summary>
		/// <param name="jarl">The Jarl's ZDO</param>
		/// <returns>The coins, or Price when none was shown just now</returns>
		private static int ShownPrice(ZDO jarl)
		{
			return((checkedForSale && jarl.m_uid == checkedJarl && Time.time - checkedAt < 2f * ForSaleRecheck) ? checkedPrice : Price);
		}

		/// <summary>
		/// Writes a price for the hover text
		/// </summary>
		/// <param name="price">The coins</param>
		/// <returns>The text, like "4,000 coins", or "free" for none</returns>
		internal static string PriceText(int price)
		{
			if (price <= 0)
			{
				return("free");
			}
			return(price.ToString("N0", CultureInfo.InvariantCulture) + ((price == 1) ? " coin" : " coins"));
		}

		/// <summary>
		/// Writes a price the way the Jarl says it
		/// </summary>
		/// <param name="price">The coins</param>
		/// <returns>The words - Price spelled out, or a lower one as the hover text has it (see PriceText)</returns>
		internal static string PriceWords(int price)
		{
			return((price >= Price) ? "four thousand coins" : PriceText(price));
		}

		/// <summary>
		/// Gets the key's line for the hover text of a city's Jarl while its house is for sale, with its price, looking
		/// again at whether it is and what it costs at most every ForSaleRecheck seconds
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="viking">The viking looked at</param>
		/// <returns>The line, or "" when it isn't the Jarl of a city whose house is for sale</returns>
		public static string Prompt(Village village, Character viking)
		{
			ZDO jarl = ZdoOf(viking);
			if (!IsJarlOf(village, jarl))
			{
				return("");
			}
			if (jarl.m_uid != checkedJarl || Time.time - checkedAt >= ForSaleRecheck)
			{
				checkedJarl = jarl.m_uid;
				checkedAt = Time.time;
				checkedForSale = (Find(village, out VillagePaths.House house) && OwnerOf(village, house) == 0L);
				checkedPrice = (checkedForSale ? PriceNow(village) : Price);
			}
			return(checkedForSale ? "[<color=yellow><b>" + BuyKey + "</b></color>] Buy the house (" + PriceText(checkedPrice) + ")" : "");
		}

		/// <summary>
		/// Checks whether BuyKey was pressed this frame at a city's Jarl, so the game leaves the press alone (see KeyClaims)
		/// </summary>
		/// <returns>True when it was</returns>
		public static bool KeyTaken()
		{
			return(HoveredJarl(Player.m_localPlayer) != null);
		}

		/// <summary>
		/// Asks the Jarl the player looks at to sell them the house when BuyKey is pressed (see VillageLife.BuyHouse) -
		/// call it from the plugin's Update
		/// </summary>
		public static void UpdateKey()
		{
			Player player = Player.m_localPlayer;
			VillageLife life = HoveredJarl(player);
			if (life == null || !player.TakeInput() || InventoryGui.IsVisible())
			{
				return;
			}
			ZDOID jarl = life.GetComponent<ZNetView>().GetZDO().m_uid;
			if (jarl == askedJarl && Time.time - askedAt < AskWait)
			{
				return;
			}
			askedJarl = jarl;
			askedAt = Time.time;
			life.BuyHouse(player);
		}

		/// <summary>
		/// Finds the city's Jarl the player looks at when BuyKey was just pressed and they can talk to them
		/// </summary>
		/// <param name="player">The local player, or null</param>
		/// <returns>The Jarl's life, or null</returns>
		private static VillageLife HoveredJarl(Player player)
		{
			if (player == null || !KeyClaims.Down(BuyKey))
			{
				return(null);
			}
			Character hovered = player.GetHoverCreature();
			VillageLife life = ((hovered != null) ? hovered.GetComponent<VillageLife>() : null);
			return((life != null && life.SellsHouse(player)) ? life : null);
		}

		/// <summary>
		/// Gets a viking's ZDO
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>Its ZDO, or null when it has none</returns>
		private static ZDO ZdoOf(Character viking)
		{
			return((viking != null && viking.m_nview != null && viking.m_nview.IsValid()) ? viking.m_nview.GetZDO() : null);
		}

		/// <summary>
		/// Checks whether a viking is the Jarl of a city with a Player House, who sells it or answers about it
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="viking">The viking</param>
		/// <returns>True when it is</returns>
		public static bool Sells(Village village, Character viking)
		{
			return(IsJarlOf(village, ZdoOf(viking)) && Find(village, out VillagePaths.House _));
		}

		/// <summary>
		/// Takes coins a player uses on the Jarl as asking to buy the house (see Sell)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="viking">The viking the coins were used on</param>
		/// <param name="player">The player</param>
		/// <param name="item">The item used</param>
		/// <returns>True when it was coins used on the Jarl of a city with a Player House, so the game does nothing
		/// more with them</returns>
		public static bool Buy(Village village, Character viking, Player player, ItemDrop.ItemData item)
		{
			if (item == null || item.m_dropPrefab == null || item.m_dropPrefab.name != CoinPrefab)
			{
				return(false);
			}
			return(Sell(village, viking, player));
		}

		/// <summary>
		/// Sells the house to a player who asks the Jarl - when they've met MetShare of the vikings living in the city and
		/// have its price on them, the lower of what they were shown and what it costs now - paying the coins into the
		/// treasury and making its doors and chests theirs, with the Jarl saying how it went and the trader's buy sound on
		/// a sale. The Jarl puts away the coins that don't go in a chest here, like those for one someone has open (see
		/// VillageLife.TakeHouseCoins), and those no chest has room for are gone (see VillageLife.LoseCoins). Runs on the
		/// player's own client
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="viking">The viking asked</param>
		/// <param name="player">The player</param>
		/// <returns>True when the viking is the Jarl of a city with a Player House, who answered</returns>
		public static bool Sell(Village village, Character viking, Player player)
		{
			ItemDrop.ItemData item = CoinData();
			ZDO jarl = ZdoOf(viking);
			if (item == null || !IsJarlOf(village, jarl) || !Find(village, out VillagePaths.House house))
			{
				return(false);
			}
			int shown = ShownPrice(jarl);
			checkedJarl = ZDOID.None;
			string name = player.GetPlayerName();
			long owner = OwnerOf(village, house);
			if (owner == player.GetPlayerID())
			{
				Say(viking, Owned, name, "");
				return(true);
			}
			if (owner != 0L)
			{
				Say(viking, SoldToOther, name, OwnerName(house));
				return(true);
			}
			List<string> unmet = Unmet(village, player.GetPlayerID(), out int living);
			if (!MetEnough(living - unmet.Count, living))
			{
				Say(viking, MeetFirst, name, NameList(unmet));
				return(true);
			}
			Inventory inventory = player.GetInventory();
			int coins = inventory.CountItems(item.m_shared.m_name);
			int price = Mathf.Min(shown, PriceNow(village));
			if (coins < price)
			{
				Say(viking, TooFew, name, coins.ToString(), PriceWords(price));
				return(true);
			}
			int carried = 0;
			int lost = 0;
			if (price > 0)
			{
				inventory.RemoveItem(item.m_shared.m_name, price);
				int left = Pay(village, FreeTreasury(village), price, "the Player House");
				carried = VillageLife.StoresCoins(village, left);
				lost = left - carried;
				VillageLife.LoseCoins(village, lost, "the Player House");
				if (carried > 0)
				{
					viking.GetComponent<VillageLife>().TakeHouseCoins(carried);
				}
			}
			int handed = HandOver(house, player.GetPlayerID(), name);
			string stocked = StockFires(village, house);
			// The city's noted pieces can only be changed by the client that owns the city, which otherwise marks the
			// signs sold and leaves the house to its owner on its next look at the city (see VillageRespawn.Update)
			if (village.IsOwner())
			{
				MarkSold(village);
				LeaveToOwner(village);
			}
			Say(viking, ((price > 0) ? Sold : SoldFree), name, "");
			if (StoreGui.instance != null)
			{
				StoreGui.instance.m_buyEffects.Create(StoreGui.instance.transform.position, Quaternion.identity);
			}
			Plugin.Log.LogInfo("City: " + name + " bought the Player House at " + Coords.Of(house.Center) + " in " + VillageNames.Get(village) + " for " + price + " coins, " + carried + " of them left for the Jarl to put away and " + lost + " gone with no room for them, taking " + handed + " of its pieces, " + stocked);
			return(true);
		}

		/// <summary>
		/// Checks whether a viking is a city's Jarl
		/// </summary>
		/// <param name="village">Its village</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		private static bool IsJarlOf(Village village, ZDO zdo)
		{
			return(village != null && village.IsCity() && zdo != null && CityProfessions.OwnOf(zdo) == CityProfessions.Profession.Jarl);
		}

		/// <summary>
		/// Gets the coins' item, for their name and stack size
		/// </summary>
		/// <returns>The item, or null when the game has no coins</returns>
		internal static ItemDrop.ItemData CoinData()
		{
			GameObject prefab = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(CoinPrefab) : null);
			ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			return((drop != null) ? drop.m_itemData : null);
		}

		/// <summary>
		/// Finds a city's Player House
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="house">Its house</param>
		/// <returns>False when the city has none</returns>
		internal static bool Find(Village village, out VillagePaths.House house)
		{
			foreach (CityHomes.Place place in CityHomes.Places(village))
			{
				if (IsDesign(place.Design))
				{
					house = place.House;
					return(true);
				}
			}
			house = default(VillagePaths.House);
			return(false);
		}

		/// <summary>
		/// How far past a Player House's walls a portal still counts as in it, in meters - a portal on a wall stands a
		/// little out from it
		/// </summary>
		internal const float PortalPadding = 2f;

		/// <summary>
		/// Checks whether either of two joined portals is in a Player House
		/// </summary>
		/// <param name="houses">The Player Houses' footprints (see AllInWorld)</param>
		/// <param name="portal">Where one portal stands</param>
		/// <param name="other">Where the one it leads to stands</param>
		/// <returns>True when one is</returns>
		internal static bool HasPortal(List<VillagePaths.House> houses, Vector3 portal, Vector3 other)
		{
			return(houses.Exists((VillagePaths.House house) => Village.InHouse(house, portal, PortalPadding) || Village.InHouse(house, other, PortalPadding)));
		}

		/// <summary>
		/// Lists the Player Houses of every city in the world, from the cities' anchors and plans - on the server, which
		/// has every ZDO, so quests' roads leave out the portals in them (see TravelPlanner.UsablePortals)
		/// </summary>
		/// <returns>Their footprints</returns>
		internal static List<VillagePaths.House> AllInWorld()
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House>();
			if (ZDOMan.instance == null)
			{
				return(houses);
			}
			List<ZDO> anchors = new List<ZDO>();
			int index = 0;
			while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(CityAnchor.PrefabName, anchors, ref index))
			{
			}
			foreach (ZDO anchor in anchors)
			{
				CityPlan plan = CityBuilder.PlanOf(anchor);
				if (plan == null)
				{
					continue;
				}
				Vector3 at = anchor.GetPosition();
				float level = anchor.GetFloat(CityAnchor.LevelKey, at.y);
				foreach (CityPlan.Building building in plan.Buildings)
				{
					string file = ((building.Design.File != null) ? System.IO.Path.GetFileNameWithoutExtension(building.Design.File) : building.Design.Name);
					if (IsDesign(file))
					{
						Vector2 half = building.Design.Half;
						houses.Add(new VillagePaths.House { Center = at + new Vector3(building.Placed.Center.x, level - at.y, building.Placed.Center.y), HalfSize = half.magnitude, Half = half, Yaw = building.Placed.Yaw });
					}
				}
			}
			return(houses);
		}

		/// <summary>
		/// Lists the pieces of a Player House this client has, by their ZDOs, that the sale changes - its doors and chests,
		/// which become the buyer's, and the pieces no one can use until it's sold (see Lockable)
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>Their ZDOs</returns>
		private static List<ZDO> Pieces(VillagePaths.House house)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(house.Center, house.HalfSize + 2f, zdos);
			// The game keeps portals apart from the zones' other ZDOs
			zdos.AddRange(ZDOMan.instance.GetPortalList().FindAll((ZDO portal) => Village.InHouse(house, portal.GetPosition(), PortalPadding)));
			return(zdos.FindAll((ZDO zdo) => IsPiece(zdo) && (Handed(zdo.GetPrefab()) || Lockable(PrefabOf(zdo)))));
		}

		/// <summary>
		/// Gets a piece's prefab
		/// </summary>
		/// <param name="zdo">The piece's ZDO</param>
		/// <returns>The prefab, or null when the game has none by its hash</returns>
		private static GameObject PrefabOf(ZDO zdo)
		{
			return((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(zdo.GetPrefab()) : null);
		}

		/// <summary>
		/// Checks whether a piece of a Player House is handed to the player who buys it, as if they had built it - a door
		/// or a chest
		/// </summary>
		/// <param name="prefab">The piece's prefab hash</param>
		/// <returns>True when it is</returns>
		private static bool Handed(int prefab)
		{
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefab) : null);
			return(found != null && (found.GetComponent<Door>() != null || found.GetComponent<Container>() != null));
		}

		/// <summary>
		/// The city whose Player House's sale was last looked at for its beds (see IsSold), when, and whether it was sold
		/// </summary>
		private static ZDOID soldCity = ZDOID.None;
		private static float soldCheckedAt;
		private static bool soldWas;

		/// <summary>
		/// Checks whether a city's Player House has been sold, so players may claim its beds - from its last check when
		/// that's within ForSaleRecheck, since a bed's hover text asks every frame and finding the house's pieces looks
		/// through the ZDOs around it
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>True when it has a Player House that's been sold</returns>
		internal static bool IsSold(Village village)
		{
			if (village.Zdo.m_uid == soldCity && Time.time - soldCheckedAt < ForSaleRecheck)
			{
				return(soldWas);
			}
			soldWas = (Find(village, out VillagePaths.House house) && OwnerOf(village, house) != 0L);
			soldCity = village.Zdo.m_uid;
			soldCheckedAt = Time.time;
			return(soldWas);
		}

		/// <summary>
		/// Finds who owns a city's Player House - the player who built its doors and chests, once it's sold
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="house">The house</param>
		/// <returns>The player's ID, or 0 while it's for sale</returns>
		internal static long OwnerOf(Village village, VillagePaths.House house)
		{
			foreach (ZDO zdo in Pieces(house))
			{
				long creator = zdo.GetLong(ZDOVars.s_creator, 0L);
				if (creator != 0L)
				{
					return(creator);
				}
			}
			return(0L);
		}

		/// <summary>
		/// Gets the name of the player who bought a Player House, as noted on its doors and chests
		/// </summary>
		/// <param name="house">The house</param>
		/// <returns>The name, or "someone" when none is noted</returns>
		private static string OwnerName(VillagePaths.House house)
		{
			foreach (ZDO zdo in Pieces(house))
			{
				string name = zdo.GetString(OwnerNameKey);
				if (name.Length > 0)
				{
					return(name);
				}
			}
			return("someone");
		}

		/// <summary>
		/// Lists the names of the vikings living in a city that a player hasn't introduced themselves to
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="playerId">The player's ID</param>
		/// <param name="living">How many vikings live in the city, met or not</param>
		/// <returns>Their names, "one of the Vikings" for any with none</returns>
		private static List<string> Unmet(Village village, long playerId, out int living)
		{
			List<ZDO> residents = VillageAcquaintances.Residents(village);
			List<string> names = new List<string>();
			living = residents.Count;
			foreach (ZDO zdo in residents)
			{
				if (VikingSpeech.Knows(zdo, playerId))
				{
					continue;
				}
				string name = VikingNames.Get(zdo);
				names.Add((name.Length > 0) ? name : "one of the Vikings");
			}
			return(names);
		}

		/// <summary>
		/// Checks whether a player has met enough of the vikings living in a city to buy its house - MetShare of them,
		/// rounded up
		/// </summary>
		/// <param name="met">How many they've met</param>
		/// <param name="living">How many live there</param>
		/// <returns>True when they have</returns>
		internal static bool MetEnough(int met, int living)
		{
			return(met >= Mathf.CeilToInt(living * MetShare));
		}

		/// <summary>
		/// Names up to UnmetNamed of the vikings a player hasn't met, picked at random, joined with "and"
		/// </summary>
		/// <param name="unmet">Their names, at least one</param>
		/// <returns>The names</returns>
		private static string NameList(List<string> unmet)
		{
			List<string> left = new List<string>(unmet);
			List<string> picked = new List<string>();
			while (picked.Count < UnmetNamed && left.Count > 0)
			{
				int index = Random.Range(0, left.Count);
				picked.Add(left[index]);
				left.RemoveAt(index);
			}
			return(string.Join(" and ", picked));
		}

		/// <summary>
		/// Finds the loaded chests of a city's treasury - the Shop's coin chests - whether or not someone has them open
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The chests</returns>
		internal static List<Container> Treasury(Village village)
		{
			List<Container> chests = new List<Container>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Value == null || !instance.Key.GetBool(TreasuryKey) || !village.Contains(instance.Value.transform.position))
				{
					continue;
				}
				Container chest = instance.Value.GetComponent<Container>();
				if (chest != null && chest.GetInventory() != null)
				{
					chests.Add(chest);
				}
			}
			return(chests);
		}

		/// <summary>
		/// Finds the loaded chests of a city's treasury that no player or viking has open, which coins can be put in here -
		/// changes made to an open chest anywhere but on its owner are lost
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The chests</returns>
		internal static List<Container> FreeTreasury(Village village)
		{
			return(Treasury(village).FindAll((Container chest) => !chest.IsInUse() && chest.m_nview.GetZDO().GetInt(ZDOVars.s_inUse) == 0 && !VillageLife.HeldByPlayer(chest)));
		}

		/// <summary>
		/// Works out how many coins the treasury has room for
		/// </summary>
		/// <param name="chests">Its chests</param>
		/// <param name="coin">The coins, for their stack size</param>
		/// <returns>How many</returns>
		internal static int Room(List<Container> chests, ItemDrop.ItemData coin)
		{
			int room = 0;
			foreach (Container chest in chests)
			{
				room += RoomIn(chest, coin);
			}
			return(room);
		}

		/// <summary>
		/// Works out how many coins a chest has room for, in its empty slots and on its unfinished stacks of them
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="coin">The coins, for their stack size</param>
		/// <returns>How many</returns>
		private static int RoomIn(Container chest, ItemDrop.ItemData coin)
		{
			Inventory inventory = chest.GetInventory();
			return(inventory.GetEmptySlots() * coin.m_shared.m_maxStackSize + inventory.FindFreeStackSpace(coin.m_shared.m_name, Game.m_worldLevel));
		}

		/// <summary>
		/// Puts coins a player paid into the treasury's chests, as many as each has room for, leaving room for those the
		/// city's vikings already carry there (see VillageLife.StoresCoins), taking each over to change what it holds, and
		/// notes them all for the test log's gold ledger (see GoldLedger)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="chests">Its chests no one has open (see FreeTreasury)</param>
		/// <param name="coins">How many</param>
		/// <param name="paidFor">What the player paid for, like "the Player House"</param>
		/// <returns>How many didn't fit</returns>
		internal static int Pay(Village village, List<Container> chests, int coins, string paidFor)
		{
			GoldLedger.In(village, "paid by players", paidFor, coins);
			int stores = VillageLife.StoresCoins(village, coins);
			int over = coins - stores;
			coins = stores;
			ItemDrop.ItemData coin = CoinData();
			foreach (Container chest in chests)
			{
				chest.m_nview.ClaimOwnership();
				chest.Load();
				int fits = Mathf.Min(coins, RoomIn(chest, coin));
				while (fits > 0)
				{
					int stack = Mathf.Min(fits, coin.m_shared.m_maxStackSize);
					if (chest.GetInventory().AddItem(CoinPrefab, stack, 1, 0, 0L, "", false) == null)
					{
						break;
					}
					fits -= stack;
					coins -= stack;
				}
				if (coins <= 0)
				{
					break;
				}
			}
			return(coins + over);
		}

		/// <summary>
		/// Makes a Player House's doors and chests a player's, as if they had built them, noting the player's name on them,
		/// lets players use the pieces they couldn't while it was for sale (see Locked), and has the server name its
		/// portals (see CityPlayerHousePortals)
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="playerId">The player's ID</param>
		/// <param name="name">The player's name</param>
		/// <returns>How many pieces were handed over or let be used</returns>
		private static int HandOver(VillagePaths.House house, long playerId, string name)
		{
			List<ZDO> pieces = Pieces(house);
			foreach (ZDO zdo in pieces)
			{
				ZNetView view = TakeOver(zdo);
				zdo.Set(SoldKey, true);
				zdo.Set(OwnerNameKey, name);
				if (Game.instance.PortalPrefabHash.Contains(zdo.GetPrefab()))
				{
					CityPlayerHousePortals.AwaitName(zdo);
				}
				if (!Handed(zdo.GetPrefab()))
				{
					continue;
				}
				zdo.Set(ZDOVars.s_creator, playerId);
				Piece piece = ((view != null) ? view.GetComponent<Piece>() : null);
				if (piece != null)
				{
					piece.m_creator = playerId;
				}
			}
			return(pieces.Count);
		}

		/// <summary>
		/// Makes this client the owner of a piece, so what it sets on the piece sticks
		/// </summary>
		/// <param name="zdo">The piece's ZDO</param>
		/// <returns>The piece, or null when it isn't loaded</returns>
		private static ZNetView TakeOver(ZDO zdo)
		{
			ZNetView view = ZNetScene.instance.FindInstance(zdo);
			if (view != null && view.IsValid())
			{
				view.ClaimOwnership();
				return(view);
			}
			zdo.SetOwner(ZDOMan.GetSessionID());
			return(null);
		}

		/// <summary>
		/// Fills a sold Player House's fires and lights, which it was built with empty, with as much of their fuel as the
		/// city's chests hold, up to all each holds - the fuel taken out of the chests no one has open, the way the
		/// vikings take it (not their own carried items)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="house">The house</param>
		/// <returns>What it filled, for the log</returns>
		private static string StockFires(Village village, VillagePaths.House house)
		{
			List<Container> chests = VillageLife.VillageChests(village).FindAll((Container chest) => chest.GetInventory() != null && !chest.IsInUse());
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(house.Center, house.HalfSize + 2f, zdos);
			int fires = 0;
			int filled = 0;
			int fuel = 0;
			foreach (ZDO zdo in zdos)
			{
				GameObject prefab = (IsPiece(zdo) ? PrefabOf(zdo) : null);
				Fireplace fire = ((prefab != null) ? prefab.GetComponent<Fireplace>() : null);
				if (fire == null || fire.m_infiniteFuel || fire.m_fuelItem == null)
				{
					continue;
				}
				fires++;
				float held = Mathf.Max(0f, zdo.GetFloat(ZDOVars.s_fuel));
				int taken = TakeFuel(chests, fire.m_fuelItem.gameObject.name, Mathf.FloorToInt(fire.m_maxFuel - held));
				if (taken <= 0)
				{
					continue;
				}
				TakeOver(zdo);
				zdo.Set(ZDOVars.s_fuel, held + taken);
				filled++;
				fuel += taken;
			}
			return("filling " + filled + " of its " + fires + " fires and lights with " + fuel + " fuel from the city's chests");
		}

		/// <summary>
		/// Marks the sale signs in front of a sold Player House sold - each of the house's wood poles with a sign no player
		/// built within PostReach of it across the ground, and those signs - writing the For Sale sign over as SoldText and
		/// the other as WelcomeText to its owner, making the signs and post the owner's, as if they had built them, and
		/// taking them out of the city's noted pieces, so its vikings never build them back. Done once, the first time the
		/// house is found sold
		/// </summary>
		/// <param name="village">The city, whose generator this client owns</param>
		/// <returns>How many pieces it marked</returns>
		internal static int MarkSold(Village village)
		{
			if (!village.IsCity() || village.Zdo.GetBool(SignsSoldKey) || !Find(village, out VillagePaths.House house))
			{
				return(0);
			}
			long owner = OwnerOf(village, house);
			if (owner == 0L)
			{
				return(0);
			}
			string ownerName = OwnerName(house);
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(house.Center, house.HalfSize + 2f, zdos);
			List<ZDO> signs = zdos.FindAll(IsSaleSign);
			List<ZDO> down = new List<ZDO>();
			foreach (ZDO post in zdos)
			{
				GameObject prefab = (IsPiece(post) ? PrefabOf(post) : null);
				if (prefab == null || !prefab.name.StartsWith(PostPrefix))
				{
					continue;
				}
				List<ZDO> hung = signs.FindAll((ZDO sign) => Utils.DistanceXZ(sign.GetPosition(), post.GetPosition()) <= PostReach);
				if (hung.Count == 0)
				{
					continue;
				}
				down.Add(post);
				foreach (ZDO sign in hung)
				{
					if (!down.Contains(sign))
					{
						down.Add(sign);
					}
				}
			}
			foreach (ZDO zdo in down)
			{
				int prefab = zdo.GetPrefab();
				Vector3 position = zdo.GetPosition();
				VillageRecords.Remove(village, (PieceRecord record) => record.Prefab == prefab && VillageRecords.Matches(prefab, record.Position, position));
				ZNetView view = TakeOver(zdo);
				zdo.Set(ZDOVars.s_creator, owner);
				Piece piece = ((view != null) ? view.GetComponent<Piece>() : null);
				if (piece != null)
				{
					piece.m_creator = owner;
				}
				if (signs.Contains(zdo))
				{
					zdo.Set(ZDOVars.s_text, SoldSignText(zdo.GetString(ZDOVars.s_text), ownerName));
					Sign sign = ((view != null) ? view.GetComponent<Sign>() : null);
					if (sign != null)
					{
						sign.UpdateText();
					}
				}
			}
			village.Zdo.Set(SignsSoldKey, true);
			Plugin.Log.LogInfo("City: marked " + down.Count + " sale signs and posts of the Player House at " + Coords.Of(house.Center) + " in " + VillageNames.Get(village) + " sold to " + ownerName + ", leaving them to them");
			return(down.Count);
		}

		/// <summary>
		/// Works out what a sale sign says once its house is sold - the For Sale sign, picked out by its words, says
		/// SoldText, and any other WelcomeText to the owner
		/// </summary>
		/// <param name="text">What it said while the house was for sale</param>
		/// <param name="ownerName">The name of the player who bought it</param>
		/// <returns>What it says</returns>
		internal static string SoldSignText(string text, string ownerName)
		{
			if (text.IndexOf(ForSaleWords, System.StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return(SoldText);
			}
			return(WelcomeText.Replace("{0}", ownerName));
		}

		/// <summary>
		/// Takes every piece of a sold Player House out of the city's noted pieces - its walls, roof, doors, chests, beds
		/// and the rest within PiecePadding of its walls - so its vikings never build back what its owner takes down, or
		/// what's destroyed, as they never build back a piece a player built. Done once, the first time the house is
		/// found sold after the city's pieces are noted
		/// </summary>
		/// <param name="village">The city, whose generator this client owns</param>
		/// <returns>How many noted pieces it took out</returns>
		internal static int LeaveToOwner(Village village)
		{
			if (!village.IsCity() || village.Zdo.GetBool(LeftToOwnerKey) || !VillageRecords.IsNoted(village) || !Find(village, out VillagePaths.House house) || OwnerOf(village, house) == 0L)
			{
				return(0);
			}
			int forgotten = VillageRecords.Remove(village, (PieceRecord record) => Village.InHouse(house, record.Position, PiecePadding));
			village.Zdo.Set(LeftToOwnerKey, true);
			Plugin.Log.LogInfo("City: left the sold Player House at " + Coords.Of(house.Center) + " in " + VillageNames.Get(village) + " to its owner, taking its " + forgotten + " pieces out of those the Vikings build back");
			return(forgotten);
		}

		/// <summary>
		/// Checks whether a ZDO is a sign no player built, which a Player House's sale signs are - not by its PieceKey,
		/// since a sign slid clear of its post is put up again without it (see VillageSigns.TrySwap)
		/// </summary>
		/// <param name="zdo">The ZDO</param>
		/// <returns>True when it is</returns>
		private static bool IsSaleSign(ZDO zdo)
		{
			GameObject prefab = PrefabOf(zdo);
			return(prefab != null && prefab.GetComponent<Sign>() != null && zdo.GetLong(ZDOVars.s_creator, 0L) == 0L);
		}

		/// <summary>
		/// Takes fuel out of chests, taking each over to change what it holds, and leaving the vikings' own carried items
		/// </summary>
		/// <param name="chests">The chests</param>
		/// <param name="fuel">The fuel's prefab name</param>
		/// <param name="wanted">How many to take</param>
		/// <returns>How many it took</returns>
		private static int TakeFuel(List<Container> chests, string fuel, int wanted)
		{
			int taken = 0;
			foreach (Container chest in chests)
			{
				if (taken >= wanted)
				{
					break;
				}
				Inventory store = chest.GetInventory();
				List<ItemDrop.ItemData> found = store.m_inventory.FindAll((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && stored.m_dropPrefab.name == fuel && !VikingItems.IsCarried(stored));
				if (found.Count == 0)
				{
					continue;
				}
				chest.m_nview.ClaimOwnership();
				foreach (ItemDrop.ItemData item in found)
				{
					if (taken >= wanted)
					{
						break;
					}
					int took = Mathf.Min(wanted - taken, item.m_stack);
					store.RemoveItem(item, took);
					taken += took;
				}
			}
			return(taken);
		}

		/// <summary>
		/// Has the Jarl say one of a set of lines
		/// </summary>
		/// <param name="viking">The Jarl</param>
		/// <param name="lines">The lines</param>
		/// <param name="player">The player's name</param>
		/// <param name="detail">What goes in for "{1}"</param>
		/// <param name="price">What goes in for "{2}"</param>
		private static void Say(Character viking, string[] lines, string player, string detail, string price = "")
		{
			VikingSpeech.Say(viking, Line(viking, lines, player, detail, price), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
		}

		/// <summary>
		/// Picks one of a set of lines for the Jarl, filled in
		/// </summary>
		/// <param name="viking">The Jarl</param>
		/// <param name="lines">The lines</param>
		/// <param name="player">The player's name</param>
		/// <param name="detail">What goes in for "{1}"</param>
		/// <param name="price">What goes in for "{2}"</param>
		/// <returns>The line</returns>
		private static string Line(Character viking, string[] lines, string player, string detail, string price)
		{
			return(LineMemory.ChooseFor(viking, lines).Replace("{0}", player).Replace("{1}", detail).Replace("{2}", price));
		}
	}
}
