using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a PC viking says to a player wearing nothing on their chest or legs - asking whether they're cold, and
	/// offering to lend them something to wear, kindly and never poking fun - as it calls out to them (see
	/// VikingConcernSpeech) and now and then when they talk to it. A wandering merchant and their guard offer to sell
	/// them something instead. In the Ashlands, the lines about the cold are left out for lines about the ash. The lines
	/// are in DIALOG.md too
	/// </summary>
	internal static class VikingClothesSpeech
	{
		/// <summary>
		/// How likely a viking talks about it when a player it knows talks to it without clothes
		/// </summary>
		private const float ChatChance = 0.3f;

		/// <summary>
		/// What a viking calls out to a player it sees without clothes, with {0} for the player's name - anywhere,
		/// anywhere but the Ashlands, and only in the Ashlands
		/// </summary>
		internal static readonly string[] CallLines =
		{
			"Need something to wear, {0}? I've a spare tunic you can borrow.",
			"Lost your gear, {0}? I can lend you some clothes until you find it."
		};
		internal static readonly string[] ColdCallLines =
		{
			"Aren't you cold, {0}? I've a spare tunic if you want it.",
			"{0}, you'll catch a chill like that. Want to borrow some clothes?",
			"Not cold, {0}? You're tougher than me. Say the word if you want a cloak."
		};
		internal static readonly string[] HotCallLines =
		{
			"The ash will sting bare skin, {0}. Want to borrow something to wear?"
		};

		/// <summary>
		/// What a viking says to a player it knows without clothes who talks to it, with {0} for the player's name -
		/// anywhere, anywhere but the Ashlands, and only in the Ashlands
		/// </summary>
		internal static readonly string[] ChatLines =
		{
			"Nothing to wear, {0}? It happens to the best of us. I can lend you something.",
			"If you need clothes, {0}, I've a spare tunic. It's a bit big, but it'll do."
		};
		internal static readonly string[] ColdChatLines =
		{
			"Are you warm enough like that, {0}? I can lend you something to wear.",
			"You must be cold, {0}. Come sit by the fire, and I'll find you a tunic.",
			"Take my cloak if you're cold, {0}. I've another."
		};
		internal static readonly string[] HotChatLines =
		{
			"Bare skin and burning ash don't mix, {0}. Borrow a tunic, at least."
		};

		/// <summary>
		/// What a wandering merchant or their guard calls out to a player they see without clothes, offering to sell them
		/// something to wear rather than lend it, with {0} for the player's name - anywhere, anywhere but the Ashlands,
		/// and only in the Ashlands
		/// </summary>
		internal static readonly string[] MerchantCallLines =
		{
			"Need something to wear, {0}? We've clothes on the cart, at a fair price.",
			"Lost your gear, {0}? Come and see what we have before you lose anything else."
		};
		internal static readonly string[] ColdMerchantCallLines =
		{
			"Aren't you cold, {0}? We've warm clothes for sale, and cheap.",
			"{0}, you'll catch a chill like that. Come and buy a cloak."
		};
		internal static readonly string[] HotMerchantCallLines =
		{
			"The ash will sting bare skin, {0}. Come and buy something to wear."
		};

		/// <summary>
		/// What a wandering merchant or their guard says to a player they know without clothes who talks to them, offering
		/// to sell them something to wear, with {0} for the player's name - anywhere, anywhere but the Ashlands, and only
		/// in the Ashlands
		/// </summary>
		internal static readonly string[] MerchantChatLines =
		{
			"Nothing to wear, {0}? You've come to the right cart.",
			"If you need clothes, {0}, we have plenty. We'll even find you some that fit."
		};
		internal static readonly string[] ColdMerchantChatLines =
		{
			"Are you warm enough like that, {0}? A tunic costs less than frostbite.",
			"You must be cold, {0}. Buy a cloak, and you'll sleep warm tonight."
		};
		internal static readonly string[] HotMerchantChatLines =
		{
			"Bare skin and burning ash don't mix, {0}. Buy a tunic, at least."
		};

		/// <summary>
		/// Checks whether a player is wearing no clothes - nothing on their chest or legs, as every game sees it (see
		/// WornGear)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when they aren't</returns>
		public static bool Unclothed(Player player)
		{
			return(!WornGear.Has(player, ZDOVars.s_chestItem) && !WornGear.Has(player, ZDOVars.s_legItem));
		}

		/// <summary>
		/// Picks what a viking says to a player it knows who talks to it without clothes, now and then
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="merchant">Whether the viking is a wandering merchant or their guard, who offers to sell them
		/// something to wear</param>
		/// <returns>The line, or null when it says something else</returns>
		public static string Chat(Player player, bool merchant = false)
		{
			if (!Unclothed(player) || Random.value >= ChatChance)
			{
				return(null);
			}
			bool ashlands = VikingConcernSpeech.InAshlands(player);
			string[] lines = (merchant ? VikingConcernSpeech.Pool(MerchantChatLines, ColdMerchantChatLines, HotMerchantChatLines, ashlands) : VikingConcernSpeech.Pool(ChatLines, ColdChatLines, HotChatLines, ashlands));
			return(string.Format(LineMemory.Choose(lines), player.GetPlayerName()));
		}
	}
}
