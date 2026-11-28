using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// What Haldor, Hildir and the Dvergr say about the Vikings and their villages, added to their own lines as they
	/// spawn (see TraderSpeechPatch and DvergrNpcSpeechPatch) - said when they greet a player or now and then as a player
	/// stands near. The lines are in DIALOG.md too
	/// </summary>
	internal static class TraderSpeech
	{
		/// <summary>
		/// What Haldor says now and then, and as he greets a player
		/// </summary>
		internal static readonly string[] HaldorTalk =
		{
			"The old farms are full of Vikings again. Good for business.",
			"The Vikings in the villages trade me their amber. Where they find it, I don't ask.",
			"A merchant pulling a cart from village to village? Hmph. Competition.",
			"Vikings come all the way from their villages for my circlets. They know quality."
		};
		internal static readonly string[] HaldorGreets =
		{
			"Ah, another one from the villages? Welcome, welcome.",
			"You smell of woodsmoke and cooking. Been to one of the villages?",
			"Welcome! The Vikings in the villages buy from me, you know. You should too."
		};

		/// <summary>
		/// What Hildir says now and then, and as she greets a player
		/// </summary>
		internal static readonly string[] HildirTalk =
		{
			"The Vikings in those villages could use a little color. Send them to me.",
			"A Viking from one of the villages tried to haggle with me. Once.",
			"Some of those village Vikings have lovely braids. I'm almost jealous."
		};
		internal static readonly string[] HildirGreets =
		{
			"Hello, dear. Have you seen how they dress in those Viking villages? Dreadful."
		};

		/// <summary>
		/// What the Dvergr say now and then
		/// </summary>
		internal static readonly string[] DvergrTalk =
		{
			"We hire your Vikings to guard our towers. They eat a lot.",
			"The Vikings who work for us are loud. But they fight.",
			"Your Vikings build villages on the old farms. We build in stone."
		};

		/// <summary>
		/// Adds the lines to Haldor's or Hildir's
		/// </summary>
		/// <param name="trader">The trader</param>
		public static void AddTo(Trader trader)
		{
			if (!ServerCheck.Active)
			{
				return;
			}
			string who = NpcDialog.TraderOf(trader);
			if (who == NpcDialog.Haldor)
			{
				NpcDialog.Add(trader.m_randomTalk, HaldorTalk);
				NpcDialog.Add(trader.m_randomGreets, HaldorGreets);
			}
			else if (who == NpcDialog.Hildir)
			{
				NpcDialog.Add(trader.m_randomTalk, HildirTalk);
				NpcDialog.Add(trader.m_randomGreets, HildirGreets);
			}
		}

		/// <summary>
		/// Adds the lines to one of the Dvergr's
		/// </summary>
		/// <param name="talk">What they say</param>
		public static void AddTo(NpcTalk talk)
		{
			if (ServerCheck.Active && NpcDialog.IsDvergr(talk))
			{
				NpcDialog.Add(talk.m_randomTalk, DvergrTalk);
			}
		}
	}
}
