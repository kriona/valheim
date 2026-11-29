namespace VikingVillages
{
	/// <summary>
	/// What an NPC viking says when a player asks to trade with it for its village (see VillageTradeWindow) - opening
	/// the trade, or turning it down with nothing to trade, danger about or no village to trade for
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them
	/// </remarks>
	internal static class VillageTradeSpeech
	{
		/// <summary>
		/// What the viking says as it opens the trade
		/// </summary>
		internal static readonly string[] OpenLines =
		{
			"Have a look - it's what the village can spare.",
			"We've a few things to trade, and a few we need.",
			"Coins are welcome here. So is a fair trade.",
			"Trade's a fine thing between neighbors. What'll it be?"
		};

		/// <summary>
		/// What the viking says when the village has nothing it sells and wants nothing it can pay for
		/// </summary>
		internal static readonly string[] NothingLines =
		{
			"We've nothing to spare, and nothing we need just now.",
			"Nothing to trade today, I'm afraid. Come back another time.",
			"The village has all it needs, and nothing more to sell.",
			"Our chests are only just full enough for us. Try again another day."
		};

		/// <summary>
		/// What the viking says when there's danger about
		/// </summary>
		internal static readonly string[] DangerLines =
		{
			"Not now! There's danger about.",
			"Trade can wait until it's safe!"
		};

		/// <summary>
		/// What the viking says when it has no village to trade for - on the road, or its village disbanded
		/// </summary>
		internal static readonly string[] HomelessLines =
		{
			"I've no village to trade for.",
			"Trade? All I have is what I carry, and I need every bit of it."
		};

		/// <summary>
		/// Picks what the viking says as it opens the trade
		/// </summary>
		/// <returns>The line</returns>
		public static string Open()
		{
			return(VikingSpeech.Pick(OpenLines, ""));
		}

		/// <summary>
		/// Picks what the viking says when the village has nothing to trade
		/// </summary>
		/// <returns>The line</returns>
		public static string Nothing()
		{
			return(VikingSpeech.Pick(NothingLines, ""));
		}

		/// <summary>
		/// Picks what the viking says when there's danger about
		/// </summary>
		/// <returns>The line</returns>
		public static string Danger()
		{
			return(VikingSpeech.Pick(DangerLines, ""));
		}

		/// <summary>
		/// Picks what the viking says when it has no village to trade for
		/// </summary>
		/// <returns>The line</returns>
		public static string Homeless()
		{
			return(VikingSpeech.Pick(HomelessLines, ""));
		}
	}
}
