namespace VikingVillages
{
	/// <summary>
	/// A city's orders for the Smith (see CITIES.md's Smith) - a weapon for a Viking missing one of the two every viking
	/// carries comes first, and then its goal picks who asks the Smith next and for what: a new piece of gear, an
	/// upgrade of one they wear, or lining a weapon of theirs with silver. Once the city has
	/// everything the piece takes, the Viking it's for walks to the Smith and asks, handing over the piece for an
	/// upgrade or lining, the Smith crafts or upgrades it, then walks it back to them. A piece whose Viking has died or
	/// gone is put away in a chest, like any loot. A city has one order at a time, kept on its Smith's ZDO
	/// </summary>
	internal static class CityOrders
	{
		/// <summary>
		/// What an order is for - the goal's new piece, upgrade or lining, or the weapon a Viking is missing of the two
		/// every viking carries
		/// </summary>
		internal enum Kind
		{
			None = 0,
			Craft,
			Upgrade,
			Line,
			Sidearm
		}

		/// <summary>
		/// Where an order is - none, the Viking it's for on their way to ask the Smith, the Smith at work on it, or the
		/// Smith bringing the piece back
		/// </summary>
		internal enum State
		{
			None = 0,
			Asking,
			Working,
			Delivering
		}

		/// <summary>
		/// On the Smith's ZDO, the city's order - what it's for, the piece's prefab name, the quality it's to be at, the
		/// Viking it's for, where it is and since when, in NetTime ticks
		/// </summary>
		internal static readonly int KindKey = "kriona.VikingVillages.cityOrderKind".GetStableHashCode();
		internal static readonly int PrefabKey = "kriona.VikingVillages.cityOrderPrefab".GetStableHashCode();
		internal static readonly int QualityKey = "kriona.VikingVillages.cityOrderQuality".GetStableHashCode();
		internal static readonly System.Collections.Generic.KeyValuePair<int, int> AskerKey = ZDO.GetHashZDOID("kriona.VikingVillages.cityOrderAsker");
		internal static readonly int StateKey = "kriona.VikingVillages.cityOrderState".GetStableHashCode();
		internal static readonly int SinceKey = "kriona.VikingVillages.cityOrderSince".GetStableHashCode();

		/// <summary>
		/// How long an order may wait for its Viking to come and ask - half a day, longer than a watch shift - and for
		/// the Smith to finish it - a day - in seconds, before it's dropped, the piece handed over going back to its
		/// Viking
		/// </summary>
		internal const float AskingMost = 900f;
		internal const float WorkingMost = 1800f;

		/// <summary>
		/// Works out the order a city's goal makes
		/// </summary>
		/// <param name="goal">The goal's prefab name, with its prefix, or ""</param>
		/// <param name="quality">The quality it's to be at</param>
		/// <param name="prefab">Set to the piece's prefab name, or null</param>
		/// <returns>What the order is for, or None for a goal that isn't gear for a Viking</returns>
		internal static Kind OfGoal(string goal, int quality, out string prefab)
		{
			prefab = null;
			// Building back a piece, the butcher knife and the Farmhouses' tools aren't gear for a Viking
			if (string.IsNullOrEmpty(goal) || goal.StartsWith(VillageLife.BuildGoalPrefix) || goal == VillageLife.ButcherKnifePrefab || goal.StartsWith(VillageLife.ToolGoalPrefix))
			{
				return(Kind.None);
			}
			if (goal.StartsWith(VillageLife.LiningGoalPrefix))
			{
				prefab = goal.Substring(VillageLife.LiningGoalPrefix.Length);
				return((prefab.Length > 0) ? Kind.Line : Kind.None);
			}
			prefab = goal;
			return((quality > 1) ? Kind.Upgrade : Kind.Craft);
		}

		/// <summary>
		/// Checks whether an order has waited too long where it is
		/// </summary>
		/// <param name="state">Where it is</param>
		/// <param name="seconds">How long it has been there, in seconds</param>
		/// <returns>True when it has</returns>
		internal static bool TimedOut(State state, float seconds)
		{
			switch (state)
			{
				case State.Asking:
					return(seconds > AskingMost);
				case State.Working:
					return(seconds > WorkingMost);
				default:
					return(false);
			}
		}

		/// <summary>
		/// Checks whether an order's piece is handed back as the Viking's own, kept beside their other weapon, rather
		/// than taken up as better gear
		/// </summary>
		/// <param name="kind">What the order is for</param>
		/// <returns>True for a missing weapon</returns>
		internal static bool KeptAsOwn(Kind kind)
		{
			return(kind == Kind.Sidearm);
		}

		/// <summary>
		/// Checks whether an order crafts a new piece, rather than working on one the Viking hands over
		/// </summary>
		/// <param name="kind">What the order is for</param>
		/// <returns>True for a new piece or a missing weapon</returns>
		internal static bool Crafts(Kind kind)
		{
			return(kind == Kind.Craft || kind == Kind.Sidearm);
		}

		/// <summary>
		/// Checks whether an order hands the Viking's own piece to the Smith
		/// </summary>
		/// <param name="kind">What the order is for</param>
		/// <returns>True for an upgrade or a lining</returns>
		internal static bool HandsOver(Kind kind)
		{
			return(kind == Kind.Upgrade || kind == Kind.Line);
		}
	}
}
