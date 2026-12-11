namespace VikingVillages
{
	/// <summary>
	/// What a city's Viking says bringing food and potions to a player who respawned in its Player House (see
	/// CityRespawnAid), each line with "{0}" for the player's name
	/// </summary>
	internal static class RespawnAidSpeech
	{
		/// <summary>
		/// What it calls out once it's at the house's door, and once more as the player comes near
		/// </summary>
		internal static readonly string[] Offer =
		{
			"{0}! Back on your feet? I've brought you food and potions.",
			"Word is you fell, {0}. Come out - I've food and potions for you.",
			"{0}, come and get these! Food and potions, to set you right.",
			"Rough day, {0}? I've brought you something to eat and drink."
		};

		/// <summary>
		/// What it says as it throws the player everything it brought
		/// </summary>
		internal static readonly string[] Luck =
		{
			"Eat up, {0}, and good luck out there.",
			"May the gods watch over you this time, {0}.",
			"There you go, {0}. Come home in one piece.",
			"Take care of yourself, {0}. Good luck!"
		};

		/// <summary>
		/// What it says as it throws the player what it brought, when the city was short of some of it
		/// </summary>
		internal static readonly string[] LuckShort =
		{
			"That's all I could find, {0}. Good luck out there.",
			"The city's short on some of it, {0}, but it's what we have. Good luck!",
			"Not everything I'd hoped for, {0}, but it'll help. May the gods watch over you."
		};
	}
}
