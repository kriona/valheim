namespace VikingVillages
{
	/// <summary>
	/// What a city's Farmer or Weaver and a gate guard say to each other as they wait at the gate for it to open in the
	/// morning (see CityGateWait) - the Farmer about starting the day or the city's food stores, the Weaver about the
	/// flax, and the guard answering in kind
	/// </summary>
	internal static class GateWaitSpeech
	{
		/// <summary>
		/// The share of the time the Farmer talks about the food stores rather than starting the day
		/// </summary>
		internal const float FoodChance = 0.5f;

		/// <summary>
		/// What the Farmer says about starting the day, with "{0}" for the guard's name
		/// </summary>
		internal static readonly string[] FarmerDay =
		{
			"Morning, {0}. Is it six yet?",
			"Quiet night, {0}?",
			"Let us out when it's light, {0}. The onions won't pull themselves.",
			"Another day in the fields, {0}. Open up when you can."
		};

		/// <summary>
		/// What the Farmer says about the city's food stores while it has enough, is low and is very low, with "{0}" for
		/// the guard's name
		/// </summary>
		internal static readonly string[] FarmerFoodEnough =
		{
			"The stores are full, {0}. We'll eat well this week.",
			"Plenty in the chests, {0}. The fields have been good to us."
		};
		internal static readonly string[] FarmerFoodLow =
		{
			"The stores are getting thin, {0}. We need a good harvest.",
			"We're low on food, {0}. Every plant counts today."
		};
		internal static readonly string[] FarmerFoodVeryLow =
		{
			"The chests are nearly empty, {0}. Pray for a good harvest.",
			"We're almost out of food, {0}. No time to lose today."
		};

		/// <summary>
		/// What the Weaver says about starting the day, waiting to harvest the flax, with "{0}" for the guard's name
		/// </summary>
		internal static readonly string[] WeaverDay =
		{
			"Morning, {0}. The flax is ready to pull today.",
			"Is it six yet, {0}? There's a loom waiting for this flax.",
			"Open up when you can, {0}. I want the flax in before the sun's high.",
			"Quiet night, {0}? I've a day of flax ahead of me."
		};

		/// <summary>
		/// What the guard answers about starting the day, with "{0}" for the name of the one waiting
		/// </summary>
		internal static readonly string[] GuardDay =
		{
			"Quiet enough, {0}. The gates open at six.",
			"Not long now, {0}.",
			"Morning, {0}. Keep an eye out for deathsquitos in the fields.",
			"A few more minutes, {0}. Then they're all yours."
		};

		/// <summary>
		/// What the guard answers about the food stores while the city has enough, is low and is very low, with "{0}" for
		/// the Farmer's name
		/// </summary>
		internal static readonly string[] GuardFoodEnough =
		{
			"Good. A full belly makes for a sharp watch, {0}.",
			"Glad to hear it, {0}. Save me some bread."
		};
		internal static readonly string[] GuardFoodLow =
		{
			"Then we'll keep the boars off your crops, {0}.",
			"We'll watch your backs, {0}. Bring in all you can."
		};
		internal static readonly string[] GuardFoodVeryLow =
		{
			"Then don't waste a moment out there, {0}. We'll keep you safe.",
			"The whole city's counting on you, {0}. Go well."
		};

		/// <summary>
		/// Picks what the Farmer says
		/// </summary>
		/// <param name="food">Whether it talks about the food stores</param>
		/// <param name="level">The city's food level</param>
		/// <returns>The lines to pick from</returns>
		internal static string[] FarmerLines(bool food, CityFood.Level level)
		{
			if (!food)
			{
				return(FarmerDay);
			}
			switch (level)
			{
				case CityFood.Level.Low:
					return(FarmerFoodLow);
				case CityFood.Level.VeryLow:
					return(FarmerFoodVeryLow);
				default:
					return(FarmerFoodEnough);
			}
		}

		/// <summary>
		/// Picks what a viking waiting at the gate says - the Weaver about the flax, a Farmer as FarmerLines picks
		/// </summary>
		/// <param name="weaver">Whether it's the Weaver</param>
		/// <param name="food">Whether it talks about the food stores</param>
		/// <param name="level">The city's food level</param>
		/// <returns>The lines to pick from</returns>
		internal static string[] WaiterLines(bool weaver, bool food, CityFood.Level level)
		{
			return(weaver ? WeaverDay : FarmerLines(food, level));
		}

		/// <summary>
		/// Picks what the guard answers
		/// </summary>
		/// <param name="food">Whether the Farmer talked about the food stores</param>
		/// <param name="level">The city's food level</param>
		/// <returns>The lines to pick from</returns>
		internal static string[] GuardLines(bool food, CityFood.Level level)
		{
			if (!food)
			{
				return(GuardDay);
			}
			switch (level)
			{
				case CityFood.Level.Low:
					return(GuardFoodLow);
				case CityFood.Level.VeryLow:
					return(GuardFoodVeryLow);
				default:
					return(GuardFoodEnough);
			}
		}

		/// <summary>
		/// Fills in a line with the other's name
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="name">The other's name</param>
		/// <returns>The line</returns>
		internal static string Fill(string line, string name)
		{
			return(line.Replace("{0}", name));
		}
	}
}
