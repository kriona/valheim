using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules of a village's cart - which villages keep one, what becomes of it wherever it ends up, which sides of a
	/// house it's parked beside, which ways it's tried facing on open ground away from them, and why it didn't fit where
	/// it was tried - worked out apart from the game so they can be tested
	/// </summary>
	internal static class CartRules
	{
		/// <summary>
		/// Checks whether a vikings' cart is shut to players where it stands, since what it holds comes from a harder
		/// biome (see VikingVehicles.IsShut)
		/// </summary>
		/// <param name="load">The index of the biome its load comes from</param>
		/// <param name="village">The index of the biome of the village it stands in or near, or -1 away from any</param>
		/// <param name="ground">The index of the biome it stands in, where the ocean counts as the Meadows</param>
		/// <returns>True when it is</returns>
		internal static bool Shut(int load, int village, int ground)
		{
			return(load > Mathf.Max(village, ground));
		}

		/// <summary>
		/// Words what a player is told when they try to open or pull a cart that's kept from them (see
		/// VikingVehicles.ShutRefusal)
		/// </summary>
		/// <param name="name">The name of the viking whose cart it is, as the player knows it, or null when none is near</param>
		/// <returns>The message</returns>
		internal static string ShutRefusal(string name)
		{
			return((name ?? "The Vikings") + ((name != null) ? " does" : " do") + " not want to share this with you.");
		}

		/// <summary>
		/// What a village's cart is up to, as its village sees it (see VillageCarts)
		/// </summary>
		internal enum CartState
		{
			/// <summary>
			/// The village keeps no cart - a Meadows or Ashlands village
			/// </summary>
			None,

			/// <summary>
			/// It has none, or it was destroyed or has been gone too long, so the vikings build one
			/// </summary>
			Missing,

			/// <summary>
			/// It stands in the village, where it isn't in the way (see VillageCarts.IsHome)
			/// </summary>
			Home,

			/// <summary>
			/// It stands loaded anywhere else, so a viking fetches it back
			/// </summary>
			Astray,

			/// <summary>
			/// It's out of reach - somewhere not loaded - and comes back on its own or is built anew once it has been
			/// gone a game day
			/// </summary>
			Away,

			/// <summary>
			/// It went out on a quest, and comes back with it
			/// </summary>
			OnQuest
		}

		/// <summary>
		/// What a village's vikings do with one of its carts loaded near them (see WorkFor)
		/// </summary>
		internal enum CartWork
		{
			/// <summary>
			/// They leave it as it is
			/// </summary>
			Leave,

			/// <summary>
			/// They take what it holds out of it where it stands and put it away
			/// </summary>
			Unload,

			/// <summary>
			/// They take it down
			/// </summary>
			TakeDown,

			/// <summary>
			/// They pull it home with what it holds
			/// </summary>
			Fetch
		}

		/// <summary>
		/// The weight in a cart that slows a viking pulling it as much as it's slowed at all - its "full" load, which
		/// the cart is loaded up to (see ShareWithCart) - and how much longer a trip takes pulling it full, as a share
		/// </summary>
		/// <remarks>
		/// A cart has no weight limit - the game only adds what it holds to its mass (see Vagon.UpdateMass) - so these are
		/// estimates, to be put right by the speeds the test log notes for vikings pulling carts (see CartPull)
		/// </remarks>
		internal const float FullWeight = 800f;
		internal const float FullSlowdown = 0.25f;

		/// <summary>
		/// The most a trip can be slowed by a cart, as times its length, however heavy the cart
		/// </summary>
		private const float SlowdownMost = 1.5f;

		/// <summary>
		/// How much longer a meter of rough ground counts as taking for a road a cart is pulled along, on top of its
		/// usual time (see Rough), so the road keeps off it where it can
		/// </summary>
		internal const float RoughCost = 2f;

		/// <summary>
		/// Checks whether a biome is rough ground for pulling a cart - the Swamp's mire, the Mountains' slopes and the
		/// Mistlands' cliffs
		/// </summary>
		/// <param name="biome">The biome's index (see ResourceBook)</param>
		/// <returns>True when it is</returns>
		internal static bool Rough(int biome)
		{
			return(biome == ResourceBook.Swamp || biome == ResourceBook.Mountain || biome == ResourceBook.Mistlands);
		}

		/// <summary>
		/// The weight from which an item counts as heavy for loading a cart - wood, stone, ore and metal - rather than
		/// light, like trophies, hides and feathers
		/// </summary>
		internal const float HeavyWeight = 2f;

		/// <summary>
		/// Works out how much longer a trip takes pulling a cart holding a weight
		/// </summary>
		/// <param name="load">The weight in the cart</param>
		/// <returns>How many times as long it takes, 1 for an empty cart</returns>
		internal static float Slowdown(float load)
		{
			return(Mathf.Min(SlowdownMost, 1f + FullSlowdown * Mathf.Max(0f, load) / FullWeight));
		}

		/// <summary>
		/// Works out the share of the road's time a quest's road home takes with the cart along (see
		/// TravelJourney.Stage.Pace) - Moder's power speeding them along it and the cart slowing them
		/// </summary>
		/// <param name="pace">The share it takes with Moder's power, 1 without it (see QuestRecord.PaceBack)</param>
		/// <param name="load">The weight in the cart, 0 when there's no cart along</param>
		/// <returns>The share, more than 1 when the cart slows them more than Moder's power speeds them up</returns>
		internal static float PaceHome(float pace, float load)
		{
			return(pace * Slowdown(load));
		}

		/// <summary>
		/// Works out how many of a light item go in a cart once its heavy load is in (see ShareWithCart) - a small stack,
		/// like a single trophy
		/// </summary>
		/// <param name="maxStack">How many of it make a full stack</param>
		/// <returns>How many</returns>
		internal static int SmallStack(int maxStack)
		{
			return(Mathf.Clamp(maxStack / 20, 1, 5));
		}

		/// <summary>
		/// Adds a cart's room to what a quest's vikings can carry between them, shared out evenly, for working out how
		/// much they bring home - its slots and the weight of the heavy load it takes, half its full weight
		/// </summary>
		/// <param name="spaces">Each viking's room</param>
		/// <param name="cartSlots">The cart's slots</param>
		/// <returns>Each viking's room with a share of the cart's, new copies</returns>
		internal static List<CarrySpace> Pooled(List<CarrySpace> spaces, int cartSlots)
		{
			List<CarrySpace> pooled = new List<CarrySpace>();
			int count = spaces.Count;
			for (int i = 0; i < count; i++)
			{
				pooled.Add(new CarrySpace { WeightRoom = spaces[i].WeightRoom + FullWeight / 2f / count, FreeSlots = spaces[i].FreeSlots + cartSlots / count + ((i < cartSlots % count) ? 1 : 0) });
			}
			return(pooled);
		}

		/// <summary>
		/// Shares what a quest found out among its vikings and a cart - the vikings carrying the heaviest things first,
		/// after what the quest was for, then the cart taking heavy things (see HeavyWeight) up to half its full weight,
		/// heaviest first, then light things in small stacks (see SmallStack) up to its full weight, lightest first -
		/// leaving behind what doesn't fit, so the cart is never loaded so heavy it holds the vikings back for long
		/// </summary>
		/// <param name="found">What was found, each item and how many</param>
		/// <param name="wanted">What the quest was for, which goes first, or ""</param>
		/// <param name="spaces">Each viking's room, used up as they're given things</param>
		/// <param name="cartSlots">The cart's slots</param>
		/// <param name="weightOf">Gets an item's weight</param>
		/// <param name="stackOf">Gets how many of an item make a stack</param>
		/// <param name="cartShare">Set to what goes in the cart, none when it isn't needed</param>
		/// <returns>What each viking carries home, in the order of spaces</returns>
		internal static List<Dictionary<string, int>> ShareWithCart(List<KeyValuePair<string, int>> found, string wanted, List<CarrySpace> spaces, int cartSlots, System.Func<string, float> weightOf, System.Func<string, int> stackOf, out Dictionary<string, int> cartShare)
		{
			List<Dictionary<string, int>> shares = QuestSim.Share(HeavyFirst(found, wanted, weightOf), spaces, weightOf, stackOf);
			Dictionary<string, int> left = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> entry in found)
			{
				int carried = 0;
				foreach (Dictionary<string, int> share in shares)
				{
					carried += (share.TryGetValue(entry.Key, out int count) ? count : 0);
				}
				if (entry.Value > carried)
				{
					left[entry.Key] = (left.TryGetValue(entry.Key, out int known) ? known : 0) + entry.Value - carried;
				}
			}
			cartShare = new Dictionary<string, int>();
			CarrySpace cart = new CarrySpace { WeightRoom = FullWeight / 2f, FreeSlots = cartSlots };
			foreach (KeyValuePair<string, int> entry in HeavyFirst(ToList(left), wanted, weightOf))
			{
				if (weightOf(entry.Key) >= HeavyWeight)
				{
					TakeUnits(cart, cartShare, entry.Key, weightOf(entry.Key), stackOf(entry.Key), entry.Value);
				}
			}
			cart.WeightRoom += FullWeight / 2f;
			List<KeyValuePair<string, int>> light = HeavyFirst(ToList(left), "", weightOf);
			light.Reverse();
			foreach (KeyValuePair<string, int> entry in light)
			{
				int maxStack = stackOf(entry.Key);
				if (weightOf(entry.Key) < HeavyWeight)
				{
					TakeUnits(cart, cartShare, entry.Key, weightOf(entry.Key), maxStack, Mathf.Min(entry.Value, SmallStack(maxStack)));
				}
			}
			return(shares);
		}

		/// <summary>
		/// Ranks an item by how much vikings leaving a disbanded village want it, or picking up what their broken cart
		/// dropped - food first, then wood and stone, then everything else, then trophies last
		/// </summary>
		/// <param name="food">Whether it's food</param>
		/// <param name="woodOrStone">Whether it's wood or stone</param>
		/// <param name="trophy">Whether it's a trophy</param>
		/// <returns>The rank, lowest first</returns>
		internal static int LootRank(bool food, bool woodOrStone, bool trophy)
		{
			if (food)
			{
				return(0);
			}
			if (woodOrStone)
			{
				return(1);
			}
			return(trophy ? 3 : 2);
		}

		/// <summary>
		/// Weighs up what's in a load
		/// </summary>
		/// <param name="load">Each item and how many</param>
		/// <param name="weightOf">Gets an item's weight</param>
		/// <returns>The weight</returns>
		internal static float WeightOf(IEnumerable<KeyValuePair<string, int>> load, System.Func<string, float> weightOf)
		{
			float weight = 0f;
			foreach (KeyValuePair<string, int> entry in load)
			{
				weight += weightOf(entry.Key) * entry.Value;
			}
			return(weight);
		}

		/// <summary>
		/// Orders items heaviest first, after what's wanted, keeping the order they came in between items that weigh the
		/// same
		/// </summary>
		/// <param name="items">Each item and how many</param>
		/// <param name="wanted">The item that goes first, or ""</param>
		/// <param name="weightOf">Gets an item's weight</param>
		/// <returns>The items, ordered, a new list leaving out those there are none of</returns>
		private static List<KeyValuePair<string, int>> HeavyFirst(List<KeyValuePair<string, int>> items, string wanted, System.Func<string, float> weightOf)
		{
			List<int> order = new List<int>();
			for (int i = 0; i < items.Count; i++)
			{
				if (items[i].Value > 0)
				{
					order.Add(i);
				}
			}
			order.Sort((int a, int b) =>
			{
				bool aWanted = (wanted.Length > 0 && items[a].Key == wanted);
				bool bWanted = (wanted.Length > 0 && items[b].Key == wanted);
				if (aWanted != bWanted)
				{
					return(aWanted ? -1 : 1);
				}
				int byWeight = weightOf(items[b].Key).CompareTo(weightOf(items[a].Key));
				return((byWeight != 0) ? byWeight : a.CompareTo(b));
			});
			return(order.ConvertAll((int i) => items[i]));
		}

		/// <summary>
		/// Lists a tally's items and how many of each
		/// </summary>
		/// <param name="tally">The tally</param>
		/// <returns>The items</returns>
		private static List<KeyValuePair<string, int>> ToList(Dictionary<string, int> tally)
		{
			return(new List<KeyValuePair<string, int>>(tally));
		}

		/// <summary>
		/// Puts as many of an item in a cart as it has room for, up to a number - on a stack of it already there, or in
		/// an empty slot
		/// </summary>
		/// <param name="space">The cart's room, used up</param>
		/// <param name="share">What it holds, added to</param>
		/// <param name="item">The item</param>
		/// <param name="weight">Its weight</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <param name="most">The most to put in</param>
		/// <returns>How many went in</returns>
		private static int TakeUnits(CarrySpace space, Dictionary<string, int> share, string item, float weight, int maxStack, int most)
		{
			maxStack = Mathf.Max(1, maxStack);
			int taken = 0;
			while (taken < most && space.WeightRoom >= weight)
			{
				int held = (share.TryGetValue(item, out int known) ? known : 0);
				bool newSlot = (held % maxStack == 0);
				if (newSlot && space.FreeSlots <= 0)
				{
					break;
				}
				if (newSlot)
				{
					space.FreeSlots--;
				}
				space.WeightRoom -= weight;
				share[item] = held + 1;
				taken++;
			}
			return(taken);
		}

		/// <summary>
		/// Checks whether a click in the inventory window with a cart open puts something of the player's in the cart -
		/// letting go of an item of theirs over it, letting go of one of the cart's over an item of theirs that takes its
		/// place in the cart, or moving an item of theirs across. Taking out and moving things around inside either one
		/// don't
		/// </summary>
		/// <param name="holding">Whether an item is held, picked up from either side or split off a stack</param>
		/// <param name="heldFromCart">Whether the item held is the cart's</param>
		/// <param name="onCart">Whether the click is on the cart's side</param>
		/// <param name="moving">Whether the click moves the item clicked to the other side, with none held</param>
		/// <param name="swaps">Whether the item held trades places with the one clicked (see Swaps)</param>
		/// <returns>True when it does</returns>
		internal static bool PutsIn(bool holding, bool heldFromCart, bool onCart, bool moving, bool swaps)
		{
			if (!holding)
			{
				return(moving && !onCart);
			}
			return(onCart ? !heldFromCart : (heldFromCart && swaps));
		}

		/// <summary>
		/// Checks whether an item let go of over another trades places with it, the way InventoryGrid.DropItem does - a
		/// whole stack over one it can't be stacked with
		/// </summary>
		/// <param name="held">The item held</param>
		/// <param name="amount">How many of it are held</param>
		/// <param name="onto">The item it's let go of over, or null for an empty slot</param>
		/// <returns>True when it does</returns>
		internal static bool Swaps(ItemDrop.ItemData held, int amount, ItemDrop.ItemData onto)
		{
			if (held == null || onto == null || held == onto || held.m_stack != amount)
			{
				return(false);
			}
			return(onto.m_shared.m_name != held.m_shared.m_name || (held.m_shared.m_maxQuality > 1 && onto.m_quality != held.m_quality) || onto.m_shared.m_maxStackSize == 1);
		}

		/// <summary>
		/// Checks whether a village of a biome keeps a cart - not in the Meadows or the Ashlands
		/// </summary>
		/// <param name="biome">The village's biome's index (see ResourceBook)</param>
		/// <returns>True when it does</returns>
		internal static bool Allowed(int biome)
		{
			return(biome != ResourceBook.Meadows && biome != ResourceBook.AshLands);
		}

		/// <summary>
		/// Works out what a village's cart is up to from what its village can see of it
		/// </summary>
		/// <param name="allowed">Whether the village keeps a cart (see Allowed)</param>
		/// <param name="onQuest">Whether its cart went out on a quest and hasn't come back yet</param>
		/// <param name="recorded">Whether the village has noted a cart as its own</param>
		/// <param name="known">Whether this client knows the cart's ZDO</param>
		/// <param name="lastSeenLoaded">Whether where the cart was last seen is loaded here, so a cart that isn't known
		/// there was destroyed</param>
		/// <param name="loaded">Whether the cart itself is loaded here</param>
		/// <param name="inside">Whether it stands in the village</param>
		/// <param name="awaySeconds">How long it has been out of reach, in seconds, or 0 when it hasn't</param>
		/// <param name="daySeconds">How long a game day lasts, in seconds</param>
		/// <returns>What it's up to</returns>
		internal static CartState Decide(bool allowed, bool onQuest, bool recorded, bool known, bool lastSeenLoaded, bool loaded, bool inside, double awaySeconds, double daySeconds)
		{
			if (!allowed)
			{
				return(CartState.None);
			}
			if (onQuest && !recorded)
			{
				return(CartState.OnQuest);
			}
			if (!recorded || (!known && lastSeenLoaded))
			{
				return(CartState.Missing);
			}
			if (!known || !loaded)
			{
				return((awaySeconds >= daySeconds) ? CartState.Missing : CartState.Away);
			}
			return(inside ? CartState.Home : CartState.Astray);
		}

		/// <summary>
		/// Checks whether a quest can take a village's empty cart from where it stands - at home, or astray within the
		/// village's reach where those who look after it don't go, like the wild ground beside a city's walls. One they do
		/// go to is left to them, as it may be on its way home when the quest sets out
		/// </summary>
		/// <param name="state">What the cart is up to</param>
		/// <param name="near">Whether it stands within the village's reach (see VillageCarts.Inside)</param>
		/// <param name="fetched">Whether those who look after the cart go where it stands</param>
		/// <returns>True when it can</returns>
		internal static bool QuestTakes(CartState state, bool near, bool fetched)
		{
			return(state == CartState.Home || (state == CartState.Astray && near && !fetched));
		}

		/// <summary>
		/// Works out what a village's vikings do with one of its carts - the village's own is fetched home and emptied
		/// there, while an old one is emptied wherever it stands, then taken down
		/// </summary>
		/// <param name="own">Whether it's the cart the village keeps, rather than an old one</param>
		/// <param name="inside">Whether it stands in the village</param>
		/// <param name="holds">Whether it holds anything</param>
		/// <param name="unload">Whether what it holds is marked to be put away</param>
		/// <param name="pulled">Whether anyone is pulling it</param>
		/// <param name="brought">Whether a living viking is still bringing it along, even one that let go of it for a
		/// fight</param>
		/// <returns>What they do with it</returns>
		internal static CartWork WorkFor(bool own, bool inside, bool holds, bool unload, bool pulled, bool brought)
		{
			if (pulled || (brought && !inside))
			{
				return(CartWork.Leave);
			}
			if (own && !inside)
			{
				return(CartWork.Fetch);
			}
			if (holds)
			{
				return(unload ? CartWork.Unload : CartWork.Leave);
			}
			return(own ? CartWork.Leave : CartWork.TakeDown);
		}

		/// <summary>
		/// Lists the sides of a house a cart is parked beside, in the order they're tried - the side opposite its door
		/// first, then the sides to its left and right, never the side its door is on. A house with no door found has
		/// all four sides tried, starting with its back
		/// </summary>
		/// <param name="front">Which way the house's door faces out from its middle, seen from above, or zero when it
		/// has none</param>
		/// <param name="leftFirst">True to try the left side before the right</param>
		/// <returns>Each side's way out from the house's middle, seen from above, one meter long</returns>
		internal static List<Vector2> Sides(Vector2 front, bool leftFirst)
		{
			bool noDoor = (front.sqrMagnitude < 0.0001f);
			Vector2 forward = (noDoor ? new Vector2(0f, 1f) : front.normalized);
			Vector2 back = -forward;
			Vector2 left = new Vector2(-forward.y, forward.x);
			Vector2 right = -left;
			List<Vector2> sides = new List<Vector2> { back };
			sides.Add(leftFirst ? left : right);
			sides.Add(leftFirst ? right : left);
			if (noDoor)
			{
				sides.Add(forward);
			}
			return(sides);
		}

		/// <summary>
		/// Works out how far a cart beside a house stands from the house's middle - past its walls, the gap kept from
		/// them and half the cart's own width
		/// </summary>
		/// <param name="halfSize">How far the house's walls are from its middle, in meters</param>
		/// <param name="wallGap">How far the cart keeps from the walls, in meters</param>
		/// <param name="halfWidth">Half the cart's width across, in meters</param>
		/// <returns>The distance, in meters</returns>
		internal static float SideDistance(float halfSize, float wallGap, float halfWidth)
		{
			return(halfSize + wallGap + halfWidth);
		}

		/// <summary>
		/// Checks whether a spot is too near a door - within some distance of any door or doorstep - for a cart to stand
		/// there, so it never blocks the way in
		/// </summary>
		/// <param name="spot">The spot, seen from above</param>
		/// <param name="doors">The doors and doorsteps, seen from above</param>
		/// <param name="clearance">How far from each the cart keeps, in meters</param>
		/// <returns>True when it's too near one</returns>
		internal static bool BlocksDoor(Vector2 spot, List<Vector2> doors, float clearance)
		{
			foreach (Vector2 door in doors)
			{
				if ((door - spot).magnitude < clearance)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// How steeply the ground has to rise, in meters a meter, for a cart on open ground to be turned along the slope
		/// rather than the way it's set to face on flat ground
		/// </summary>
		private const float SlopeMin = 0.05f;

		/// <summary>
		/// The compass points a direction is named by, from north round through east
		/// </summary>
		private static readonly string[] CompassPoints = { "north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest" };

		/// <summary>
		/// Works out which ways a cart is tried facing at a spot on open ground away from the houses - first along the
		/// slope, at right angles to the way the ground rises, so its length runs level across it, then 45, 90 and 135
		/// degrees round from that. Ground too flat to have a slope starts from a set heading instead. Facing the other
		/// way along each takes the same ground, so those four cover every way round
		/// </summary>
		/// <param name="rise">How far the ground rises a meter east (x) and a meter north (y)</param>
		/// <param name="flatYaw">The heading tried first on flat ground, in degrees</param>
		/// <returns>The headings, in degrees from north round through east, from 0 up to 360</returns>
		internal static float[] Headings(Vector2 rise, float flatYaw)
		{
			// A heading's way forward is (sin, cos) of it, which is at right angles to the rise when it's (-rise.y, rise.x)
			float start = ((rise.magnitude >= SlopeMin) ? Mathf.Atan2(-rise.y, rise.x) * Mathf.Rad2Deg : flatYaw);
			float[] headings = new float[4];
			for (int i = 0; i < headings.Length; i++)
			{
				headings[i] = Mathf.Repeat(start + 45f * i, 360f);
			}
			return(headings);
		}

		/// <summary>
		/// Names the compass point nearest a direction, for the log
		/// </summary>
		/// <param name="direction">The direction, seen from above - east (x) and north (y)</param>
		/// <returns>The point's name, like "north" or "southwest"</returns>
		internal static string Compass(Vector2 direction)
		{
			float angle = Mathf.Repeat(Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg, 360f);
			return(CompassPoints[Mathf.RoundToInt(angle / 45f) % CompassPoints.Length]);
		}

		/// <summary>
		/// Why a cart didn't fit at a spot, besides the ground under it (see SpotMisses.NoteGround)
		/// </summary>
		internal enum SpotMiss
		{
			/// <summary>
			/// Its middle is outside the village
			/// </summary>
			Outside,

			/// <summary>
			/// It's too near a door or doorstep (see BlocksDoor), or the way through a city's or a stake wall's gate (see
			/// CityGates.BlocksGate and VillageStakeWall.BlocksGate)
			/// </summary>
			Door,

			/// <summary>
			/// It's too near the flames of a fire
			/// </summary>
			Flames
		}

		/// <summary>
		/// Why a cart didn't fit at the spots tried in one place - a side of a house, or the open ground away from the
		/// houses - counted for the log
		/// </summary>
		internal class SpotMisses
		{
			public readonly string Where;
			public int Tried;
			public int Outside;
			public int Door;
			public int Flames;
			public int InHouse;
			public int Steep;
			public int Painted;
			public int Cleared;
			public int Blocked;
			public float Flattest = float.MaxValue;
			private readonly Dictionary<string, int> blockedBy = new Dictionary<string, int>();

			/// <summary>
			/// Starts the count for a place
			/// </summary>
			/// <param name="where">The place, for the log, like "north side"</param>
			public SpotMisses(string where)
			{
				Where = where;
			}

			/// <summary>
			/// Counts a spot that didn't fit for a reason other than the ground under it
			/// </summary>
			/// <param name="miss">Why</param>
			public void Note(SpotMiss miss)
			{
				Tried++;
				if (miss == SpotMiss.Outside)
				{
					Outside++;
				}
				else if (miss == SpotMiss.Door)
				{
					Door++;
				}
				else
				{
					Flames++;
				}
			}

			/// <summary>
			/// Counts a spot whose ground didn't fit - in a house, or else everything that was wrong with it
			/// </summary>
			/// <param name="inHouse">Whether any of it is in a house</param>
			/// <param name="rise">How far the ground under it rises, in meters</param>
			/// <param name="flatness">How far the ground under it can rise, in meters</param>
			/// <param name="painted">Whether it's on painted ground like a path where that isn't fine</param>
			/// <param name="clearable">How many things that grow or lie there are in its way</param>
			/// <param name="blockers">The names of what can't be cleared in its way</param>
			public void NoteGround(bool inHouse, float rise, float flatness, bool painted, int clearable, List<string> blockers)
			{
				Tried++;
				if (inHouse)
				{
					InHouse++;
					return;
				}
				Flattest = Mathf.Min(Flattest, rise);
				if (rise > flatness)
				{
					Steep++;
				}
				if (painted)
				{
					Painted++;
				}
				if (clearable > 0)
				{
					Cleared++;
				}
				if (blockers.Count > 0)
				{
					Blocked++;
				}
				foreach (string blocker in blockers)
				{
					blockedBy[blocker] = (blockedBy.TryGetValue(blocker, out int count) ? count : 0) + 1;
				}
			}

			/// <summary>
			/// Describes why the spots tried didn't fit, leaving out the reasons no spot had
			/// </summary>
			/// <returns>The description, like "north side: 5 tries - 3 too steep (flattest 0.82m)"</returns>
			public string Describe()
			{
				if (Tried == 0)
				{
					return(Where + ": no spots tried");
				}
				List<string> reasons = new List<string>();
				AddReason(reasons, Outside, "outside the village");
				AddReason(reasons, Door, "too near a door");
				AddReason(reasons, Flames, "near a fire");
				AddReason(reasons, InHouse, "in a house");
				AddReason(reasons, Steep, "too steep");
				if (Flattest < float.MaxValue)
				{
					reasons.Add("flattest " + Flattest.ToString("F2") + "m");
				}
				AddReason(reasons, Painted, "on painted ground");
				AddReason(reasons, Cleared, "with something growing or lying there");
				if (Blocked > 0)
				{
					List<string> names = new List<string>();
					foreach (KeyValuePair<string, int> entry in blockedBy)
					{
						names.Add(entry.Key + " x" + entry.Value);
					}
					reasons.Add(Blocked + " with something that can't be cleared in the way (" + string.Join(", ", names) + ")");
				}
				return(Where + ": " + Tried + ((Tried == 1) ? " try" : " tries") + " - " + string.Join(", ", reasons));
			}

			/// <summary>
			/// Adds a reason with how many spots had it, unless none did
			/// </summary>
			/// <param name="reasons">The reasons, added to</param>
			/// <param name="count">How many spots had it</param>
			/// <param name="reason">The reason</param>
			private static void AddReason(List<string> reasons, int count, string reason)
			{
				if (count > 0)
				{
					reasons.Add(count + " " + reason);
				}
			}
		}
	}
}
