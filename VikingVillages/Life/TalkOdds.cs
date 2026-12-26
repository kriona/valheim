namespace VikingVillages
{
	/// <summary>
	/// How likely a viking with no work to do is to go and talk to another (see VillageLife.ChooseJob), a city's Jarl
	/// more than the rest and a PC or NPC Dvergr less
	/// </summary>
	internal static class TalkOdds
	{
		/// <summary>
		/// How likely talking is beside the other day jobs' weights
		/// </summary>
		internal const float Weight = 25f;

		/// <summary>
		/// How likely talking is for a city's Jarl - enough to start talks about twice as often over their free time. It's
		/// more than twice Weight, since the talks take up time the Jarl would pick more of them in
		/// </summary>
		internal const float JarlWeight = 65f;

		/// <summary>
		/// How likely talking is for a PC or NPC Dvergr, who has few talks and leaves most of the talking to the vikings
		/// (see VillageDvergrSpeech)
		/// </summary>
		internal const float DvergrWeight = 10f;

		/// <summary>
		/// Gets how likely a viking is to talk
		/// </summary>
		/// <param name="profession">The city profession it works at (see CityProfessions.Of), or None outside a city</param>
		/// <param name="dvergr">Whether it's a PC or NPC Dvergr</param>
		/// <returns>The weight</returns>
		internal static float WeightFor(CityProfessions.Profession profession, bool dvergr)
		{
			if (dvergr)
			{
				return(DvergrWeight);
			}
			return((profession == CityProfessions.Profession.Jarl) ? JarlWeight : Weight);
		}
	}
}
