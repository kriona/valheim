namespace VikingVillages
{
	/// <summary>
	/// What a Viking, or one of a Dvergr envoy, says as a player's Staff of Protection shields them (see
	/// VikingProtection.Comment), each line with "{0}" for the player's name
	/// </summary>
	internal static class ShieldSpeech
	{
		/// <summary>
		/// What a PC, NPC or Dvergr Viking, or the envoy's Ambassador, says
		/// </summary>
		internal static readonly string[] Thanks =
		{
			"A ward! Thank you, {0}.",
			"I feel safer already. Thanks, {0}.",
			"Is this your doing, {0}? It tingles.",
			"Look at me, glowing like a hall at Yule! Thank you, {0}.",
			"A bubble around me? I'll take it. Thanks, {0}.",
			"That's fine staff-work, {0}. I won't forget it.",
			"You've wrapped me in light, {0}. Is that safe?",
			"Now that's a gift I can't drop in the mud. Thank you, {0}."
		};

		/// <summary>
		/// What the envoy's Dvergr rogues and mages say, in their few gruff words, with no name
		/// </summary>
		internal static readonly string[] DvergrThanks =
		{
			"Hm. Shield. Good.",
			"Ward. Thank you.",
			"Hm. Strong magic.",
			"Shield? For me? Hm. Kind."
		};
	}
}
