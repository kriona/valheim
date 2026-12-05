namespace VikingVillages
{
	/// <summary>
	/// What's said in the plaza on the evening of a city's Harvest Festival - the Jarl's speech, a line for each part of
	/// it in turn (see CityFestival.SpeechLineAt), the crowd's answer to the toast, and the Jarl's call as the fireworks
	/// go up
	/// </summary>
	/// <remarks>
	/// Every line here is listed in the mod's DIALOG.md, which changes along with them
	/// </remarks>
	internal static class FestivalSpeech
	{
		/// <summary>
		/// The speech's first line, greeting the city
		/// </summary>
		internal static readonly string[] JarlOpening =
		{
			"Friends! Gather close, all of you.",
			"Everyone, listen! Come closer to the fire.",
			"People of the city! A few words, then the mead."
		};

		/// <summary>
		/// The speech's second line, on the harvest - with the city's stores full, or low
		/// </summary>
		internal static readonly string[] JarlGoodHarvest =
		{
			"The fields were kind to us this year. Our stores are full, and no one here will go hungry.",
			"What a harvest! The barley stands tall, the lox are fat, and the larders are bursting.",
			"Every chest in the city is full of bread and meat. That's the work of your hands."
		};
		internal static readonly string[] JarlLowHarvest =
		{
			"It's been a lean season, I won't pretend otherwise. But we're still here, and still together.",
			"The stores are thinner than I'd like. Next season's harvest will be better, I promise you that.",
			"We've had leaner years than this, and we came through them. We'll come through this one too."
		};

		/// <summary>
		/// The speech's third line, thanking the city and the gods - or praying to them, with the stores low
		/// </summary>
		internal static readonly string[] JarlThanks =
		{
			"Thanks to our farmers, our hunters, our bakers and brewers - and to the gods, who smiled on our fields.",
			"Freyr gave us sun and rain in their seasons, and you did the rest. I'm proud of every one of you.",
			"We owe this to the gods, and to every one of you who worked from dawn to dusk."
		};
		internal static readonly string[] JarlPrayer =
		{
			"Freyr, hear us tonight. Bless our fields, and send us a better harvest.",
			"We ask the gods for sun and rain, and full fields when the barley comes in.",
			"Let the gods see us gathered here, and grant us plenty in the season to come."
		};

		/// <summary>
		/// The speech's last line, raising the Jarl's horn for the toast
		/// </summary>
		internal static readonly string[] JarlToast =
		{
			"Raise your tankards! To the harvest, and to the city! Skål!",
			"Drink with me! To our fields, our hearths and our people! Skål!",
			"Tankards up! To the harvest - and to the next one! Skål!"
		};

		/// <summary>
		/// What some of the crowd say as they drink to the toast
		/// </summary>
		internal static readonly string[] CrowdToast =
		{
			"Skål!",
			"To the harvest!",
			"To the city!",
			"Skål! Skål!"
		};

		/// <summary>
		/// What the Jarl says as they set off the fireworks
		/// </summary>
		internal static readonly string[] JarlFireworks =
		{
			"Now, watch the sky!",
			"And now, the fireworks!",
			"Eyes up, everyone!"
		};
	}
}
