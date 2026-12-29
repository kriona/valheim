using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a PC viking has eaten, the way a player's foods work - up to MaxMeals different foods at once, each
	/// lasting its burn time at the world's food rate, adding its health to the viking's max health, fading as it
	/// wears off, and healing its food regen every TickTime seconds, boosted by resting and being rested the same as a
	/// player's, and eaten again or making way for a better one once half of it has worn off while it's wounded, or once
	/// it has nearly run out to keep its foods up (see TopUpShare)
	/// </summary>
	/// <remarks>
	/// The meals are noted in the viking's ZDO, so they carry over to whichever client owns it next. The food adds to
	/// a base of 25, the same as a player's, so its max health is only ever what it has eaten - what its village grows,
	/// keeps, hunts and cooks. Its food's healing comes on top of the game's own for any creature, which heals all its
	/// health over m_regenAllHPTime, an hour, whether or not it has eaten (see BaseAI.UpdateRegeneration)
	/// </remarks>
	internal class VikingFood
	{
		/// <summary>
		/// On a PC viking, the foods it has eaten - each food's prefab and until when in ZNet time ticks it lasts
		/// </summary>
		internal static readonly int MealsKey = "kriona.VikingVillages.vikingMeals".GetStableHashCode();

		/// <summary>
		/// On a PC viking, when its owner last noted it was loaded, in ZNet time ticks - so its food doesn't wear off
		/// while it's out of every player's reach, when it does nothing (see CatchUp)
		/// </summary>
		internal static readonly int SeenKey = "kriona.VikingVillages.vikingFoodSeen".GetStableHashCode();

		/// <summary>
		/// How often a viking's owner notes it's loaded, and how long it goes unnoted before its food counts as having
		/// been put away the while, in seconds - longer than the first, so the moment ownership passes to another client
		/// doesn't count
		/// </summary>
		private const float SeenInterval = 10f;
		private const float UnseenGap = 30f;

		/// <summary>
		/// How many foods a viking can have eaten at once, and how often its food heals it, in seconds - the same as a
		/// player
		/// </summary>
		private const int MaxMeals = 3;
		private const float TickTime = 10f;

		/// <summary>
		/// The share of a food's burn time left at which a viking that isn't wounded eats it again to keep its foods up -
		/// once it has nearly run out, so the village's food lasts
		/// </summary>
		internal const float TopUpShare = 0.1f;

		/// <summary>
		/// The share of a food's burn time left at which a viking can eat it again - once half of it has worn off, the
		/// same as a player (see Player.Food.CanEatAgain)
		/// </summary>
		internal const float EatAgainShare = 0.5f;

		/// <summary>
		/// The share of a food's burn time left at which a city's viking eats it again to keep its foods up - once it's
		/// 60% worn off, since a city keeps its folk fed (see PLAINS_CITIES.md's Food)
		/// </summary>
		internal const float CityTopUpShare = 0.4f;

		/// <summary>
		/// How far through the day dawn breaks, ending the night (see EnvMan.CalculateNight)
		/// </summary>
		internal const float DawnFraction = 0.25f;

		/// <summary>
		/// The least a food has to raise a viking's max health by for it to eat the food to keep its foods up at full
		/// health (see CanTopUp)
		/// </summary>
		internal const float RaiseLeast = 1f;

		/// <summary>
		/// A food a viking has eaten
		/// </summary>
		internal struct Meal
		{
			public int Prefab;
			public long Until;
		}

		/// <summary>
		/// What a viking eats a food for - its wounds, keeping its foods up, or keeping them up on stamina food
		/// </summary>
		internal enum EatFor
		{
			Wounds,
			KeepUp,
			Stamina
		}

		/// <summary>
		/// How often a viking's max health follows its food as the food wears off, in seconds - the same as a player's
		/// </summary>
		private const float MaxHealthInterval = 1f;

		/// <summary>
		/// The health a viking's food adds to - the same as a player's base health (Player.m_baseHP)
		/// </summary>
		internal const float BaseHealth = 25f;

		/// <summary>
		/// The viking whose food this is
		/// </summary>
		private readonly PlayerLikeVikingBody viking;

		/// <summary>
		/// How long since the viking was last healed by its food on this client, and since its max health last followed
		/// its food, in seconds
		/// </summary>
		private float sinceTick;
		private float sinceMaxHealth;

		/// <summary>
		/// Whether the viking's food has caught up with the time it was out of reach since this client began owning it
		/// (see CatchUp), and how long since this client last noted it's loaded, in seconds
		/// </summary>
		private bool caughtUp;
		private float sinceSeen;

		/// <summary>
		/// Starts a PC viking's food
		/// </summary>
		/// <param name="viking">The viking</param>
		public VikingFood(PlayerLikeVikingBody viking)
		{
			this.viking = viking;
		}

		/// <summary>
		/// Checks whether an item is food a viking can eat - something a player eats for health
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		public static bool IsFood(ItemDrop.ItemData item)
		{
			return(item != null && item.m_shared != null && item.m_dropPrefab != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && item.m_shared.m_food > 0f);
		}

		/// <summary>
		/// Checks whether an item is stamina food - food that gives more stamina than health, like carrot soup
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		public static bool IsStaminaFood(ItemDrop.ItemData item)
		{
			return(IsFood(item) && IsStamina(item.m_shared.m_food, item.m_shared.m_foodStamina));
		}

		/// <summary>
		/// Checks whether a food with a health and stamina is stamina food, giving more stamina than health
		/// </summary>
		/// <param name="health">The food's health</param>
		/// <param name="stamina">Its stamina</param>
		/// <returns>True when it is</returns>
		internal static bool IsStamina(float health, float stamina)
		{
			return(stamina > health);
		}

		/// <summary>
		/// Checks whether an item is eitr food - food that gives more eitr than health or stamina, like seeker aspic (see
		/// MageDiet.KindOf)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		public static bool IsEitrFood(ItemDrop.ItemData item)
		{
			return(IsFood(item) && KindOf(item.m_shared) == FoodKind.Eitr);
		}

		/// <summary>
		/// Gets what kind of food one is (see MageDiet.KindOf)
		/// </summary>
		/// <param name="food">The food</param>
		/// <returns>The kind</returns>
		internal static FoodKind KindOf(ItemDrop.ItemData.SharedData food)
		{
			return(MageDiet.KindOf(food.m_food, food.m_foodStamina, food.m_foodEitr));
		}

		/// <summary>
		/// Works out how well a food feeds, for choosing what to cook first - its health, stamina and eitr together
		/// </summary>
		/// <param name="food">The food</param>
		/// <returns>How well</returns>
		internal static float Feeds(ItemDrop.ItemData.SharedData food)
		{
			return(food.m_food + food.m_foodStamina + food.m_foodEitr);
		}

		/// <summary>
		/// Ranks a food by how much the viking, a mage, wants it now, by the other foods it has eaten that still last (see
		/// MageDiet.Rank)
		/// </summary>
		/// <param name="item">The food</param>
		/// <param name="wounded">Whether it's eating for its wounds</param>
		/// <returns>The rank, 0 for what it wants most</returns>
		public int MageRank(ItemDrop.ItemData item, bool wounded)
		{
			return(MageRank(item.m_shared, PrefabNames.HashOf(item.m_dropPrefab), wounded));
		}

		/// <summary>
		/// Ranks a food by how much the viking, a mage, wants it with one of the foods it has eaten left out (see
		/// MageDiet.Rank)
		/// </summary>
		/// <param name="ranked">The food</param>
		/// <param name="leftOut">The prefab hash of the food eaten that doesn't count</param>
		/// <param name="wounded">Whether it's eating for its wounds</param>
		/// <returns>The rank, 0 for what it wants most</returns>
		private int MageRank(ItemDrop.ItemData.SharedData ranked, int leftOut, bool wounded)
		{
			int eitr = 0;
			int health = 0;
			if (viking.m_nview != null && viking.m_nview.IsValid() && ObjectDB.instance != null)
			{
				foreach (Meal meal in ReadShared(viking.m_nview.GetZDO()))
				{
					ItemDrop.ItemData food = ((meal.Prefab != leftOut) ? FoodOf(meal) : null);
					if (food == null)
					{
						continue;
					}
					FoodKind kind = KindOf(food.m_shared);
					eitr += ((kind == FoodKind.Eitr) ? 1 : 0);
					health += ((kind == FoodKind.Health) ? 1 : 0);
				}
			}
			return(MageDiet.Rank(KindOf(ranked), eitr, health, wounded));
		}

		/// <summary>
		/// Checks whether the viking is eating a stamina food now
		/// </summary>
		/// <returns>True when it is</returns>
		public bool EatingStamina()
		{
			if (viking.m_nview == null || !viking.m_nview.IsValid() || ObjectDB.instance == null)
			{
				return(false);
			}
			long now = NetTime.Now();
			return(Read(viking.m_nview.GetZDO()).Exists((Meal meal) =>
			{
				// A prefab's own item data has no drop prefab set, so it's judged by its health and stamina alone
				ItemDrop.ItemData food = FoodOf(meal);
				return(meal.Until > now && food != null && food.m_shared.m_food > 0f && IsStamina(food.m_shared.m_food, food.m_shared.m_foodStamina));
			}));
		}

		/// <summary>
		/// Checks whether the viking has a place free for another food, eating fewer than MaxMeals
		/// </summary>
		/// <returns>True when it has</returns>
		public bool HasFreePlace()
		{
			if (viking.m_nview == null || !viking.m_nview.IsValid())
			{
				return(false);
			}
			return(ReadShared(viking.m_nview.GetZDO()).Count < MaxMeals);
		}

		/// <summary>
		/// Counts the places the viking has free for another food, out of MaxMeals
		/// </summary>
		/// <returns>How many</returns>
		public int FreePlaces()
		{
			if (viking.m_nview == null || !viking.m_nview.IsValid())
			{
				return(0);
			}
			return(Mathf.Max(0, MaxMeals - ReadShared(viking.m_nview.GetZDO()).Count));
		}

		/// <summary>
		/// Checks whether the viking eats a stamina food to keep its foods up - one that fits beside its others or gives
		/// more stamina than the one it takes the place of (see Fits), eaten again once it has nearly run out (see
		/// TopUpShare), or once it wouldn't last as long as it has to (see AgainShare), whatever it does for its max
		/// health, the way an NPC viking keeps its foods up (see VillageLife.FoodIn)
		/// </summary>
		/// <param name="item">The food</param>
		/// <param name="lastFor">How long its foods have to last, in seconds - until dawn at dusk and at night, or 0</param>
		/// <returns>True when it does</returns>
		public bool CanTopUpStamina(ItemDrop.ItemData item, float lastFor = 0f)
		{
			return(!viking.IsVillageDvergr() && IsStaminaFood(item) && Fits(item, EatFor.Stamina, lastFor));
		}

		/// <summary>
		/// Checks whether the viking is one of a city's
		/// </summary>
		/// <returns>True when it is</returns>
		private bool InCity()
		{
			return(viking.m_nview != null && viking.m_nview.IsValid() && CityFolk.IsTownsfolk(viking.m_nview.GetZDO()));
		}

		/// <summary>
		/// Works out the share of a food's burn time left at which a viking keeping its foods up eats it again - a city's
		/// viking no later than CityTopUpShare, and otherwise as AgainShare works it out
		/// </summary>
		/// <param name="city">Whether the viking is one of a city's</param>
		/// <param name="lastFor">How long the food has to last, in seconds</param>
		/// <param name="burnTime">How long the food lasts, in seconds</param>
		/// <returns>The share</returns>
		internal static float TopUpAt(bool city, float lastFor, float burnTime)
		{
			float share = AgainShare(lastFor, burnTime);
			return((city ? Mathf.Max(share, CityTopUpShare) : share));
		}

		/// <summary>
		/// Checks whether the viking eats a food for its wounds now - a food it hasn't eaten that fits beside the others,
		/// one it has eaten that's half worn off, or one that heals it faster than the half worn off food it takes the
		/// place of (see Fits)
		/// </summary>
		/// <param name="item">The food</param>
		/// <returns>True when it does</returns>
		public bool CanEat(ItemDrop.ItemData item)
		{
			return(Fits(item, EatFor.Wounds, 0f));
		}

		/// <summary>
		/// Checks whether the viking eats a food to keep its foods up when it isn't wounded - a food it hasn't eaten that
		/// fits beside the others, or one it has eaten that has nearly run out (see TopUpShare), or that wouldn't last as
		/// long as it has to (see AgainShare), or for a city's viking, that's 60% worn off (see TopUpAt), or a stronger
		/// food in the place of one worn off that far (see Fits) - when it does the viking good: raising its max health,
		/// or healing it while it's below its max health. A food that does neither is left for the wounded, and a PC or NPC
		/// Dvergr, who eats only to heal, keeps none up
		/// </summary>
		/// <param name="item">The food</param>
		/// <param name="lastFor">How long its foods have to last, in seconds - until dawn at dusk and at night, or 0</param>
		/// <returns>True when it does</returns>
		public bool CanTopUp(ItemDrop.ItemData item, float lastFor = 0f)
		{
			if (viking.IsVillageDvergr() || !Fits(item, EatFor.KeepUp, lastFor))
			{
				return(false);
			}
			return(viking.GetHealth() < viking.GetMaxHealth() || RaisesMaxHealth(item));
		}

		/// <summary>
		/// Works out the share of a food's burn time left at which a viking keeping its foods up eats it again - once
		/// what's left of it wouldn't last as long as it has to, but never before half of it has worn off (see
		/// EatAgainShare), and once it has nearly run out (see TopUpShare) when it needn't last any longer
		/// </summary>
		/// <param name="lastFor">How long the food has to last, in seconds</param>
		/// <param name="burnTime">How long the food lasts, in seconds</param>
		/// <returns>The share, from TopUpShare to EatAgainShare</returns>
		internal static float AgainShare(float lastFor, float burnTime)
		{
			if (burnTime <= 0f)
			{
				return(TopUpShare);
			}
			return(Mathf.Clamp(lastFor / burnTime, TopUpShare, EatAgainShare));
		}

		/// <summary>
		/// Works out how long it is until the next dawn
		/// </summary>
		/// <param name="dayFraction">The time of day on the clock, from 0 at midnight</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>How long, in seconds, from 0 as dawn breaks</returns>
		internal static float SecondsToDawn(float dayFraction, float dayLength)
		{
			float left = DayClock.Unscaled(DawnFraction) - DayClock.Unscaled(dayFraction);
			return((left - Mathf.Floor(left)) * dayLength);
		}

		/// <summary>
		/// Checks whether eating a food raises the viking's max health, by what it has eaten - the food's health in place
		/// of what's left of the one it takes the place of, if any (see PlaceFor and RaisesMaxHealth)
		/// </summary>
		/// <param name="item">The food, which fits (see Fits)</param>
		/// <returns>True when it does</returns>
		private bool RaisesMaxHealth(ItemDrop.ItemData item)
		{
			long now = NetTime.Now();
			List<Meal> meals = ReadShared(viking.m_nview.GetZDO());
			int place = PlaceFor(meals, PrefabNames.HashOf(item.m_dropPrefab), now, HalfLeft);
			ItemDrop.ItemData food = ((place >= 0 && place < meals.Count) ? FoodOf(meals[place]) : null);
			float replaced = 0f;
			if (food != null && food.m_shared.m_foodBurnTime > 0f)
			{
				replaced = food.m_shared.m_food * HealthShare((float)(meals[place].Until - now) / System.TimeSpan.TicksPerSecond, BurnTime(food));
			}
			return(RaisesMaxHealth(FoodHealth(), replaced, item.m_shared.m_food));
		}

		/// <summary>
		/// Checks whether eating a food raises a viking's max health by at least RaiseLeast - its max health with the
		/// food's health on top of what its foods add, less what's left of the one it takes the place of, against its max
		/// health now (see MaxHealth)
		/// </summary>
		/// <param name="foodHealth">What its foods add now (see FoodHealth)</param>
		/// <param name="replaced">What's left of the food eaten already that this one takes the place of, 0 for none</param>
		/// <param name="added">The food's health</param>
		/// <returns>True when it does</returns>
		internal static bool RaisesMaxHealth(float foodHealth, float replaced, float added)
		{
			return(MaxHealth(foodHealth - replaced + added) >= MaxHealth(foodHealth) + RaiseLeast);
		}

		/// <summary>
		/// Checks whether the viking has a place for a food (see PlaceFor) and it's worth eating there - in a free place,
		/// or in place of a food worn off as far as it lets one wear off (see AgainAt), the same food or a better one (see
		/// IsBetterThan)
		/// </summary>
		/// <param name="item">The food</param>
		/// <param name="reason">What it eats it for</param>
		/// <param name="lastFor">How long its foods have to last when keeping them up, in seconds, or 0</param>
		/// <returns>True when it fits</returns>
		private bool Fits(ItemDrop.ItemData item, EatFor reason, float lastFor)
		{
			if (!IsFood(item) || viking.m_nview == null || !viking.m_nview.IsValid() || ObjectDB.instance == null)
			{
				return(false);
			}
			List<Meal> meals = ReadShared(viking.m_nview.GetZDO());
			long now = NetTime.Now();
			int prefab = PrefabNames.HashOf(item.m_dropPrefab);
			int place = PlaceFor(meals, prefab, now, HalfLeft);
			if (place < 0 || place >= meals.Count)
			{
				return(place >= 0);
			}
			Meal worn = meals[place];
			ItemDrop.ItemData food = FoodOf(worn);
			float burn = ((food != null) ? BurnTime(food) : 0f);
			if (worn.Until - now >= NetTime.Ticks(burn * AgainAt(reason, InCity(), lastFor, burn)))
			{
				return(false);
			}
			return(worn.Prefab == prefab || IsBetterThan(item.m_shared, food.m_shared, worn.Prefab, reason));
		}

		/// <summary>
		/// Finds the place a food takes among those a viking has eaten, the way a player's does (see Player.EatFood) - for
		/// one it has eaten, its own once it's half worn off, and for one it hasn't, a free place, or with MaxMeals eaten,
		/// that of the half worn off food that runs out soonest
		/// </summary>
		/// <param name="meals">The meals that still last</param>
		/// <param name="prefab">The food's prefab hash</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <param name="halfOf">Gives how much of a food is left once it's half worn off, in ticks, by its prefab
		/// hash</param>
		/// <returns>The place in the list of the meal it replaces, the list's count for a free place, or -1 for
		/// none</returns>
		internal static int PlaceFor(List<Meal> meals, int prefab, long now, System.Func<int, long> halfOf)
		{
			int worn = -1;
			for (int i = 0; i < meals.Count; i++)
			{
				bool half = (meals[i].Until - now < halfOf(meals[i].Prefab));
				if (meals[i].Prefab == prefab)
				{
					return(half ? i : -1);
				}
				if (half && (worn < 0 || meals[i].Until < meals[worn].Until))
				{
					worn = i;
				}
			}
			return((meals.Count < MaxMeals) ? meals.Count : worn);
		}

		/// <summary>
		/// Works out how much of a food is left once it's half worn off, when a player can eat another in its place (see
		/// EatAgainShare)
		/// </summary>
		/// <param name="prefab">The food's prefab hash</param>
		/// <returns>How much, in ZNet time ticks, or 0 when the food can't be found</returns>
		private static long HalfLeft(int prefab)
		{
			ItemDrop.ItemData food = FoodOf(ObjectDB.instance.GetItemPrefab(prefab));
			return((food != null) ? NetTime.Ticks(BurnTime(food) * EatAgainShare) : 0L);
		}

		/// <summary>
		/// Works out the share of a food's burn time left at which a viking eats another in its place - as a player can
		/// when it's wounded (see EatAgainShare), and otherwise as TopUpAt works it out
		/// </summary>
		/// <param name="reason">What it eats for</param>
		/// <param name="city">Whether the viking is one of a city's</param>
		/// <param name="lastFor">How long its foods have to last when keeping them up, in seconds, or 0</param>
		/// <param name="burnTime">How long the food lasts, in seconds</param>
		/// <returns>The share</returns>
		private static float AgainAt(EatFor reason, bool city, float lastFor, float burnTime)
		{
			return((reason == EatFor.Wounds) ? EatAgainShare : TopUpAt(city, lastFor, burnTime));
		}

		/// <summary>
		/// Checks whether a food the viking hasn't eaten is better for it than one it has - for a mage, the one its diet
		/// is shorter of with neither eaten (see MageDiet), and for anyone else or when it's as short of both, as IsBetter
		/// has it
		/// </summary>
		/// <param name="food">The food</param>
		/// <param name="worn">The one it has eaten</param>
		/// <param name="wornPrefab">The prefab hash of the one it has eaten</param>
		/// <param name="reason">What it eats it for</param>
		/// <returns>True when it is</returns>
		private bool IsBetterThan(ItemDrop.ItemData.SharedData food, ItemDrop.ItemData.SharedData worn, int wornPrefab, EatFor reason)
		{
			if (viking.TryGetComponent(out VikingCore core) && core.IsMage())
			{
				int rank = MageRank(food, wornPrefab, (reason == EatFor.Wounds));
				int wornRank = MageRank(worn, wornPrefab, (reason == EatFor.Wounds));
				if (rank != wornRank)
				{
					return(rank < wornRank);
				}
			}
			return(IsBetter(food, worn, reason));
		}

		/// <summary>
		/// Checks whether a food is better than another for what it's eaten for - for wounds, the one that heals faster, or
		/// of two alike the one with more health, for keeping foods up, the stronger one (see StrongestOrder), and for
		/// stamina, the one giving more of it
		/// </summary>
		/// <param name="food">The food</param>
		/// <param name="other">The other food</param>
		/// <param name="reason">What it's eaten for</param>
		/// <returns>True when it is</returns>
		internal static bool IsBetter(ItemDrop.ItemData.SharedData food, ItemDrop.ItemData.SharedData other, EatFor reason)
		{
			if (reason == EatFor.Stamina)
			{
				return(food.m_foodStamina > other.m_foodStamina);
			}
			if (reason == EatFor.Wounds && food.m_foodRegen != other.m_foodRegen)
			{
				return(food.m_foodRegen > other.m_foodRegen);
			}
			return(StrongestOrder(food.m_food, food.m_foodRegen, other.m_food, other.m_foodRegen) < 0);
		}

		/// <summary>
		/// Checks whether any food could fit beside the meals a viking has eaten (see Fits) - with fewer than MaxMeals
		/// foods eaten, or with one of them less than its share left - so when it's false, no food fits
		/// </summary>
		/// <param name="meals">The meals that still last</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <param name="eatAgainOf">Gives how much of a food it has eaten is left when it eats it again, in ticks, by the
		/// food's prefab hash</param>
		/// <returns>True when one could</returns>
		internal static bool AnyRoom(List<Meal> meals, long now, System.Func<int, long> eatAgainOf)
		{
			if (meals.Count < MaxMeals)
			{
				return(true);
			}
			foreach (Meal meal in meals)
			{
				if (meal.Until - now < eatAgainOf(meal.Prefab))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether the viking could eat any food now (see AnyRoom), for a look through the chests to skip when it
		/// couldn't - eating again at the share CanTopUp and CanTopUpStamina use while keeping its foods up, and at the
		/// share CanEat uses while wounded. A PC or NPC Dvergr never keeps its foods up, since it eats only to heal
		/// </summary>
		/// <param name="topUp">True when it's keeping its foods up rather than eating for its wounds</param>
		/// <param name="lastFor">How long its foods have to last when keeping them up, in seconds - until dawn at dusk
		/// and at night, or 0</param>
		/// <returns>True when it could</returns>
		public bool MightEat(bool topUp, float lastFor)
		{
			if ((topUp && viking.IsVillageDvergr()) || viking.m_nview == null || !viking.m_nview.IsValid() || ObjectDB.instance == null)
			{
				return(false);
			}
			bool city = InCity();
			return(AnyRoom(ReadShared(viking.m_nview.GetZDO()), NetTime.Now(), (int prefab) =>
			{
				ItemDrop.ItemData food = FoodOf(ObjectDB.instance.GetItemPrefab(prefab));
				if (food == null)
				{
					return(0L);
				}
				float burn = BurnTime(food);
				return(NetTime.Ticks(burn * AgainAt((topUp ? EatFor.KeepUp : EatFor.Wounds), city, lastFor, burn)));
			}));
		}

		/// <summary>
		/// Orders foods for a viking keeping its foods up, or packing for a trip - the weakest first, by health, then the
		/// slowest to heal, so the strongest food is left for the wounded and fights. Every food raises its max health, so
		/// any of them keeps its foods up
		/// </summary>
		/// <param name="healthA">The first food's health</param>
		/// <param name="regenA">How much the first food heals every TickTime seconds</param>
		/// <param name="healthB">The second food's health</param>
		/// <param name="regenB">How much the second food heals every TickTime seconds</param>
		/// <returns>Less than 0 when the first comes first, more than 0 when the second does, and 0 when they're alike</returns>
		internal static int TopUpOrder(float healthA, float regenA, float healthB, float regenB)
		{
			return(-StrongestOrder(healthA, regenA, healthB, regenB));
		}

		/// <summary>
		/// Orders foods strongest first - by health, then by how fast it heals - for a viking packing for a fight
		/// </summary>
		/// <param name="healthA">The first food's health</param>
		/// <param name="regenA">How much the first food heals every TickTime seconds</param>
		/// <param name="healthB">The second food's health</param>
		/// <param name="regenB">How much the second food heals every TickTime seconds</param>
		/// <returns>Less than 0 when the first comes first, more than 0 when the second does, and 0 when they're alike</returns>
		internal static int StrongestOrder(float healthA, float regenA, float healthB, float regenB)
		{
			if (healthA != healthB)
			{
				return((healthA > healthB) ? -1 : 1);
			}
			if (regenA != regenB)
			{
				return((regenA > regenB) ? -1 : 1);
			}
			return(0);
		}

		/// <summary>
		/// Has the viking eat a food, when it has a place for it (see PlaceFor) - lasting the food's burn time from now
		/// </summary>
		/// <param name="item">The food</param>
		/// <returns>False when it can't eat it, or this client doesn't own it</returns>
		public bool Eat(ItemDrop.ItemData item)
		{
			if (!IsFood(item) || viking.m_nview == null || !viking.m_nview.IsValid() || ObjectDB.instance == null || !viking.m_nview.IsOwner())
			{
				return(false);
			}
			ZDO zdo = viking.m_nview.GetZDO();
			List<Meal> meals = Read(zdo);
			int prefab = PrefabNames.HashOf(item.m_dropPrefab);
			int place = PlaceFor(meals, prefab, NetTime.Now(), HalfLeft);
			if (place < 0)
			{
				return(false);
			}
			if (place < meals.Count)
			{
				meals.RemoveAt(place);
			}
			meals.Add(new Meal { Prefab = prefab, Until = NetTime.Now() + NetTime.Ticks(BurnTime(item)) });
			Write(zdo, meals);
			UpdateMaxHealth();
			return(true);
		}

		/// <summary>
		/// Notes the foods a viking being rolled up starts out having eaten, each with a share of its burn time left
		/// (see VikingStartFood), and that it was last seen now (see CatchUp)
		/// </summary>
		/// <param name="zdo">The viking's ZDO, owned by this client</param>
		/// <param name="foods">Each food's prefab name and the share of its burn time it has left, from 0 to 1 - up to
		/// MaxMeals of them, leaving out any that isn't food or comes twice</param>
		internal static void StartFed(ZDO zdo, List<KeyValuePair<string, float>> foods)
		{
			if (zdo == null || ObjectDB.instance == null)
			{
				return;
			}
			long now = NetTime.Now();
			List<Meal> meals = new List<Meal>();
			foreach (KeyValuePair<string, float> eaten in foods)
			{
				ItemDrop.ItemData food = FoodOf(ObjectDB.instance.GetItemPrefab(eaten.Key));
				int prefab = eaten.Key.GetStableHashCode();
				if (meals.Count >= MaxMeals || food == null || food.m_shared.m_foodBurnTime <= 0f || meals.Exists((Meal meal) => meal.Prefab == prefab))
				{
					continue;
				}
				meals.Add(new Meal { Prefab = prefab, Until = now + NetTime.Ticks(BurnTime(food) * Mathf.Clamp01(eaten.Value)) });
			}
			Write(zdo, meals);
			zdo.Set(SeenKey, now);
		}

		/// <summary>
		/// Works out how much the viking's foods add to its max health, the way a player's do - each food's health,
		/// fading as it wears off, slowly at first and quickly at the end
		/// </summary>
		/// <returns>The health its food adds</returns>
		public float FoodHealth()
		{
			if (viking.m_nview == null || !viking.m_nview.IsValid() || ObjectDB.instance == null)
			{
				return(0f);
			}
			long now = NetTime.Now();
			float health = 0f;
			foreach (Meal meal in ReadShared(viking.m_nview.GetZDO()))
			{
				ItemDrop.ItemData food = FoodOf(meal);
				if (food == null || food.m_shared.m_foodBurnTime <= 0f)
				{
					continue;
				}
				float left = (float)(meal.Until - now) / System.TimeSpan.TicksPerSecond;
				health += food.m_shared.m_food * HealthShare(left, BurnTime(food));
			}
			return(health);
		}

		/// <summary>
		/// Works out how much the viking's foods add to its stamina, the way a player's do - each food's stamina, fading
		/// as it wears off like its health (see FoodHealth) - for how long it can swim (see BoatRules.SwimSeconds)
		/// </summary>
		/// <returns>The stamina its food adds</returns>
		public float FoodStamina()
		{
			if (viking.m_nview == null || !viking.m_nview.IsValid() || ObjectDB.instance == null)
			{
				return(0f);
			}
			long now = NetTime.Now();
			float stamina = 0f;
			foreach (Meal meal in Read(viking.m_nview.GetZDO()))
			{
				ItemDrop.ItemData food = FoodOf(meal);
				if (food == null || food.m_shared.m_foodBurnTime <= 0f)
				{
					continue;
				}
				float left = (float)(meal.Until - now) / System.TimeSpan.TicksPerSecond;
				stamina += food.m_shared.m_foodStamina * HealthShare(left, BurnTime(food));
			}
			return(stamina);
		}

		/// <summary>
		/// Works out how long a food lasts on a viking, the way it does on a player - its burn time, worn off faster or
		/// slower by the world's food rate
		/// </summary>
		/// <param name="food">The food</param>
		/// <returns>How long it lasts, in seconds</returns>
		private static float BurnTime(ItemDrop.ItemData food)
		{
			return(Lasts(food.m_shared.m_foodBurnTime, Game.m_foodRate));
		}

		/// <summary>
		/// Works out how long a food lasts at a food rate - its burn time divided by the rate, the way a player's food
		/// counts down by the rate each second, or its burn time when the rate isn't above 0
		/// </summary>
		/// <param name="burnTime">The food's burn time, in seconds</param>
		/// <param name="foodRate">The world's food rate, 1 for the usual</param>
		/// <returns>How long it lasts, in seconds</returns>
		internal static float Lasts(float burnTime, float foodRate)
		{
			return((foodRate > 0f) ? burnTime / foodRate : burnTime);
		}

		/// <summary>
		/// Works out how much of a food's health it still adds, the way a player's does - all of it when it's just eaten,
		/// fading slowly at first and quickly at the end, and none once it has worn off
		/// </summary>
		/// <param name="left">How long the food has left, in seconds</param>
		/// <param name="burnTime">How long the food lasts, in seconds, more than 0</param>
		/// <returns>The share of its health, from 0 to 1</returns>
		internal static float HealthShare(float left, float burnTime)
		{
			return(Mathf.Pow(Mathf.Clamp01(left / burnTime), 0.3f));
		}

		/// <summary>
		/// Lists the foods the viking has eaten that still last, with their health, how long each lasts and how long it
		/// has left, for working out what it eats on a quest (see QuestSim.Eat)
		/// </summary>
		/// <returns>The foods</returns>
		public List<QuestMeal> Eating()
		{
			if (viking.m_nview == null || !viking.m_nview.IsValid())
			{
				return(new List<QuestMeal>());
			}
			return(Eating(Read(viking.m_nview.GetZDO()), NetTime.Now()));
		}

		/// <summary>
		/// Lists meals as the foods a viking has eaten, with their health, healing, how long each lasts and how long it
		/// has left at a moment, for working out what it eats on a quest or trip (see QuestSim.Eat)
		/// </summary>
		/// <param name="meals">The meals</param>
		/// <param name="at">The moment, in ZNet time ticks</param>
		/// <returns>The foods, leaving out those that can't be found or have worn off by then</returns>
		public static List<QuestMeal> Eating(List<Meal> meals, long at)
		{
			List<QuestMeal> eating = new List<QuestMeal>();
			if (ObjectDB.instance == null)
			{
				return(eating);
			}
			foreach (Meal meal in meals)
			{
				GameObject prefab = PrefabOf(meal);
				ItemDrop.ItemData food = FoodOf(prefab);
				float left = (float)(meal.Until - at) / System.TimeSpan.TicksPerSecond;
				if (food != null && food.m_shared.m_foodBurnTime > 0f && left > 0f)
				{
					eating.Add(new QuestMeal { Item = prefab.name, Health = food.m_shared.m_food, Regen = food.m_shared.m_foodRegen, Burn = BurnTime(food), Kind = KindOf(food.m_shared), Left = left });
				}
			}
			return(eating);
		}

		/// <summary>
		/// Notes the foods a viking still has eaten as it comes home from a quest (see QuestSim.Eat), so its max health
		/// follows them once it's back, and that it was last seen as it got there, so the time it's away doesn't put
		/// them off (see CatchUp)
		/// </summary>
		/// <param name="zdo">The viking's ZDO, owned by this client</param>
		/// <param name="lasting">The foods it still has eaten at the quest's end, each with the time it has left</param>
		/// <param name="end">When the quest ends, in ZNet time ticks</param>
		public static void Note(ZDO zdo, List<QuestMeal> lasting, long end)
		{
			Write(zdo, MealsFrom(lasting, end));
			zdo.Set(SeenKey, end);
		}

		/// <summary>
		/// Works out the meals a viking has from foods it has eaten, each lasting the time it has left past a moment
		/// </summary>
		/// <param name="eating">The foods, each with the time it has left</param>
		/// <param name="from">The moment, in ZNet time ticks</param>
		/// <returns>The meals, leaving out those with no time left</returns>
		internal static List<Meal> MealsFrom(List<QuestMeal> eating, long from)
		{
			List<Meal> meals = new List<Meal>();
			foreach (QuestMeal meal in eating)
			{
				if (meal.Left > 0f)
				{
					meals.Add(new Meal { Prefab = meal.Item.GetStableHashCode(), Until = from + (long)(meal.Left * System.TimeSpan.TicksPerSecond) });
				}
			}
			return(meals);
		}

		/// <summary>
		/// Works out a viking's max health - the base health and what its food adds, the way a player's is
		/// </summary>
		/// <param name="foodHealth">What its food adds (see FoodHealth)</param>
		/// <returns>The max health</returns>
		internal static float MaxHealth(float foodHealth)
		{
			return(BaseHealth + foodHealth);
		}

		/// <summary>
		/// Works out the viking's max health from what it has eaten (see MaxHealth) - or a PC or NPC Dvergr's, which is set
		/// by where it's from and its stars, whatever it eats (see PCDvergr.MaxHealth)
		/// </summary>
		/// <returns>The max health, or 0 before its data is read</returns>
		public float MaxHealth()
		{
			VikingCore core = viking.GetComponent<VikingCore>();
			if (core == null || core.GetData() == null)
			{
				return(0f);
			}
			return(viking.IsVillageDvergr() ? PCDvergr.MaxHealth(core.GetData().MaxHealth, viking.GetLevel()) : MaxHealth(FoodHealth()));
		}

		/// <summary>
		/// Sets the viking's max health from its food, the way a player's follows its food - its health drops
		/// with the max as food wears off, while a higher max fills in as it heals - on its owner
		/// </summary>
		public void UpdateMaxHealth()
		{
			float max = MaxHealth();
			if (max <= 0f || viking.m_nview == null || !viking.m_nview.IsOwner())
			{
				return;
			}
			if (Mathf.Abs(max - viking.GetMaxHealth()) > 0.05f)
			{
				viking.SetMaxHealth(max);
			}
		}

		/// <summary>
		/// Heals the viking by its foods' regen every TickTime seconds while they last, boosted by a multiplier, and
		/// keeps its max health following its food every MaxHealthInterval seconds, first catching its food up with the
		/// time it was out of every player's reach (see CatchUp) - call it while this client owns it
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="multiplier">How much faster it heals, from resting and being rested</param>
		public void Update(float dt, float multiplier)
		{
			if (viking.m_nview != null && viking.m_nview.IsValid())
			{
				if (!caughtUp)
				{
					caughtUp = true;
					CatchUp(viking.m_nview.GetZDO());
				}
				sinceSeen += dt;
				if (sinceSeen >= SeenInterval)
				{
					sinceSeen = 0f;
					viking.m_nview.GetZDO().Set(SeenKey, NetTime.Now());
				}
			}
			sinceMaxHealth += dt;
			if (sinceMaxHealth >= MaxHealthInterval)
			{
				sinceMaxHealth = 0f;
				UpdateMaxHealth();
			}
			sinceTick += dt;
			if (sinceTick < TickTime)
			{
				return;
			}
			sinceTick = 0f;
			if (viking.m_nview == null || !viking.m_nview.IsValid() || ObjectDB.instance == null)
			{
				return;
			}
			float regen = 0f;
			foreach (Meal meal in Read(viking.m_nview.GetZDO()))
			{
				ItemDrop.ItemData food = FoodOf(meal);
				if (food != null)
				{
					regen += food.m_shared.m_foodRegen;
				}
			}
			if (regen > 0f && viking.GetHealth() < viking.GetMaxHealth())
			{
				viking.Heal(regen * multiplier, false);
			}
		}

		/// <summary>
		/// Describes what the viking has eaten for the debug hover text - each food that still lasts and how long it has
		/// left, the health they add over the base, and how much they heal it
		/// together every TickTime seconds
		/// </summary>
		/// <returns>The description</returns>
		public string Describe()
		{
			if (viking.m_nview == null || !viking.m_nview.IsValid() || ObjectDB.instance == null)
			{
				return("unknown");
			}
			List<Meal> meals = Read(viking.m_nview.GetZDO());
			if (meals.Count == 0)
			{
				return("nothing");
			}
			long now = NetTime.Now();
			List<string> foods = new List<string>();
			float regen = 0f;
			foreach (Meal meal in meals)
			{
				ItemDrop.ItemData food = FoodOf(meal);
				string name = ((food != null) ? Localization.instance.Localize(food.m_shared.m_name) : "unknown food");
				if (food != null)
				{
					regen += food.m_shared.m_foodRegen;
				}
				foods.Add(name + " (" + Duration((float)(meal.Until - now) / System.TimeSpan.TicksPerSecond) + " left)");
			}
			return(string.Join(", ", foods) + " - +" + FoodHealth().ToString("0") + " health over the base " + BaseHealth.ToString("0") + ", heals " + regen.ToString("0.#") + " every " + TickTime.ToString("0") + "s");
		}

		/// <summary>
		/// Writes a time in minutes and seconds
		/// </summary>
		/// <param name="seconds">The time, in seconds</param>
		/// <returns>The time, like "4m 12s"</returns>
		public static string Duration(float seconds)
		{
			int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
			return((total >= 60) ? (total / 60) + "m " + (total % 60) + "s" : total + "s");
		}

		/// <summary>
		/// Finds the prefab of the food a meal was of
		/// </summary>
		/// <param name="meal">The meal</param>
		/// <returns>The food's prefab, or null when it can't be found</returns>
		private static GameObject PrefabOf(Meal meal)
		{
			return(ObjectDB.instance.GetItemPrefab(meal.Prefab));
		}

		/// <summary>
		/// Finds the food a meal was of
		/// </summary>
		/// <param name="meal">The meal</param>
		/// <returns>The food's item data, or null when its prefab can't be found</returns>
		private static ItemDrop.ItemData FoodOf(Meal meal)
		{
			return(FoodOf(PrefabOf(meal)));
		}

		/// <summary>
		/// Gets the item data of a food's prefab - the prefab's own, whose m_dropPrefab the game leaves unset, so its
		/// name comes from the prefab
		/// </summary>
		/// <param name="prefab">The food's prefab, or null</param>
		/// <returns>The food's item data, or null when there's no prefab or it isn't an item</returns>
		private static ItemDrop.ItemData FoodOf(GameObject prefab)
		{
			ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			return((drop != null) ? drop.m_itemData : null);
		}

		/// <summary>
		/// Reads the foods a viking has eaten that still last
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The meals</returns>
		private static List<Meal> Read(ZDO zdo)
		{
			return(Lasting(ReadAll(zdo), NetTime.Now()));
		}

		/// <summary>
		/// Reads the foods a viking has eaten that still last for a caller that only looks at them, without making a new
		/// list - one list shared by every such read, worked out again once the meals or the time change, so it's never
		/// changed, kept, or read again while it's being gone through
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The meals</returns>
		private static List<Meal> ReadShared(ZDO zdo)
		{
			byte[] bytes = zdo.GetByteArray(MealsKey);
			long now = NetTime.Now();
			if (bytes != sharedBytes || now != sharedAt)
			{
				sharedBytes = bytes;
				sharedAt = now;
				sharedMeals.Clear();
				if (bytes != null)
				{
					if (bytes != lastBytes)
					{
						lastBytes = bytes;
						lastMeals = Decode(bytes);
					}
					LastingInto(lastMeals, now, sharedMeals);
				}
			}
			return(sharedMeals);
		}

		/// <summary>
		/// The bytes and the time ReadShared last worked its meals out from, and the meals
		/// </summary>
		private static byte[] sharedBytes;
		private static long sharedAt = -1L;
		private static readonly List<Meal> sharedMeals = new List<Meal>();

		/// <summary>
		/// Adds the meals that still last to a list, in their order - those that last until later than now (see Lasting)
		/// </summary>
		/// <param name="meals">The meals, left as they are</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <param name="into">The list they're added to</param>
		internal static void LastingInto(List<Meal> meals, long now, List<Meal> into)
		{
			foreach (Meal meal in meals)
			{
				if (meal.Until > now)
				{
					into.Add(meal);
				}
			}
		}

		/// <summary>
		/// Leaves out the meals that have worn off - those that last until now or earlier
		/// </summary>
		/// <param name="meals">The meals, taken from</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <returns>The same list, holding the meals that still last</returns>
		internal static List<Meal> Lasting(List<Meal> meals, long now)
		{
			meals.RemoveAll((Meal meal) => meal.Until <= now);
			return(meals);
		}

		/// <summary>
		/// Reads every food noted in a viking's ZDO, worn off or not
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The meals</returns>
		private static List<Meal> ReadAll(ZDO zdo)
		{
			// A ZDO gives the same bytes until its meals are written again, so the bytes last read are only read once -
			// a viking choosing what to eat reads its meals for every stack of food in a chest
			byte[] bytes = zdo.GetByteArray(MealsKey);
			if (bytes == null || bytes != lastBytes)
			{
				lastBytes = bytes;
				lastMeals = Decode(bytes);
			}
			return(new List<Meal>(lastMeals));
		}

		/// <summary>
		/// The bytes last read by ReadAll and the meals read from them
		/// </summary>
		private static byte[] lastBytes;
		private static List<Meal> lastMeals = new List<Meal>();

		/// <summary>
		/// Reads meals from the bytes they're noted as - none when there are no bytes or they can't be read, since this
		/// is read every second
		/// </summary>
		/// <param name="bytes">The bytes (see Encode), or null</param>
		/// <returns>The meals</returns>
		internal static List<Meal> Decode(byte[] bytes)
		{
			List<Meal> meals = new List<Meal>();
			if (bytes == null)
			{
				return(meals);
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				int count = pkg.ReadInt();
				for (int i = 0; i < count; i++)
				{
					meals.Add(new Meal { Prefab = pkg.ReadInt(), Until = pkg.ReadLong() });
				}
			}
			catch (System.Exception)
			{
				meals.Clear();
			}
			return(meals);
		}

		/// <summary>
		/// Writes meals as bytes, each one's prefab and until when it lasts
		/// </summary>
		/// <param name="meals">The meals</param>
		/// <returns>The bytes</returns>
		internal static byte[] Encode(List<Meal> meals)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(meals.Count);
			foreach (Meal meal in meals)
			{
				pkg.Write(meal.Prefab);
				pkg.Write(meal.Until);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Puts off the end of each food a viking has eaten by the time it went unnoted as loaded (see Unseen) - out of
		/// every player's reach, where it does nothing, so its food lasts as long as it would have had no time passed -
		/// and notes it's loaded now
		/// </summary>
		/// <param name="zdo">The viking's ZDO, owned by this client</param>
		private static void CatchUp(ZDO zdo)
		{
			long now = NetTime.Now();
			long unseen = Unseen(zdo.GetLong(SeenKey, 0L), now, NetTime.Ticks(UnseenGap));
			if (unseen > 0L)
			{
				Postpone(zdo, unseen);
			}
			zdo.Set(SeenKey, now);
		}

		/// <summary>
		/// Works out how long a viking went unnoted as loaded - from when it was last noted until now, when that's longer
		/// than a gap, and otherwise none, as for a viking never noted
		/// </summary>
		/// <param name="seen">When it was last noted as loaded, in ZNet time ticks, or 0 when it never was</param>
		/// <param name="now">The time now, in ticks</param>
		/// <param name="gap">The longest it goes unnoted while loaded, in ticks</param>
		/// <returns>How long it went unnoted, in ticks</returns>
		internal static long Unseen(long seen, long now, long gap)
		{
			return((seen > 0L && now - seen > gap) ? now - seen : 0L);
		}

		/// <summary>
		/// Puts off the end of each food a viking has eaten by the time the world skipped ahead while players slept, so
		/// its food lasts as long as it would have, the way a player's does - leaving alone what had already worn off
		/// before the skip
		/// </summary>
		/// <param name="zdo">The viking's ZDO, owned by this client</param>
		/// <param name="skipped">How far the world skipped ahead, in ZNet time ticks</param>
		public static void Postpone(ZDO zdo, long skipped)
		{
			if (skipped <= 0L || zdo.GetByteArray(MealsKey) == null)
			{
				return;
			}
			List<Meal> meals = Postponed(ReadAll(zdo), NetTime.Now(), skipped);
			if (meals.Count > 0)
			{
				Write(zdo, meals);
			}
		}

		/// <summary>
		/// Works out the meals a viking has eaten once their ends are put off by the time the world skipped ahead -
		/// leaving out what had already worn off before the skip
		/// </summary>
		/// <param name="meals">The meals, worn off or not, left as they are</param>
		/// <param name="now">The time now, after the skip, in ZNet time ticks</param>
		/// <param name="skipped">How far the world skipped ahead, in ticks</param>
		/// <returns>The meals that still lasted as the skip began, each lasting skipped longer - none when nothing was
		/// skipped</returns>
		internal static List<Meal> Postponed(List<Meal> meals, long now, long skipped)
		{
			if (skipped <= 0L)
			{
				return(new List<Meal>());
			}
			long before = now - skipped;
			List<Meal> postponed = meals.FindAll((Meal meal) => meal.Until > before);
			for (int i = 0; i < postponed.Count; i++)
			{
				Meal meal = postponed[i];
				meal.Until += skipped;
				postponed[i] = meal;
			}
			return(postponed);
		}

		/// <summary>
		/// Writes the foods a viking has eaten
		/// </summary>
		/// <param name="zdo">The viking's ZDO, owned by this client</param>
		/// <param name="meals">The meals</param>
		private static void Write(ZDO zdo, List<Meal> meals)
		{
			zdo.Set(MealsKey, Encode(meals));
		}
	}
}
