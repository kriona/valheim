using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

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
			"A trader pulling a cart from village to village? Hmph. Competition.",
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
			"We hire some of your Vikings to guard our towers, you know. Good fighters. They eat like trolls, though.",
			"The Vikings who work for us never stop singing. At least they can swing an axe.",
			"Your Vikings are building villages on the old farms, I hear. In wood! We'd have used stone.",
			"One of your Vikings asked me about Nidavellir. Took an hour to tell, and they still wanted more."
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
		/// Adds the lines to one of the Dvergr's - the Ashlands' Dvergr's own to theirs (see AshlandsDvergrSpeech) - but for
		/// a Dvergr envoy's, which says the envoy's lines (see VikingVillages.DvergrTalk), and an imprisoned Dvergr's, which
		/// keeps the game's
		/// </summary>
		/// <param name="talk">What they say</param>
		public static void AddTo(NpcTalk talk)
		{
			string prefab = Utils.GetPrefabName(talk.gameObject);
			if (ServerCheck.Active && NpcDialog.IsDvergr(talk) && talk.GetComponent<EnvoyLife>() == null && !DvergrNames.IsImprisoned(prefab))
			{
				NpcDialog.Add(talk.m_randomTalk, AshlandsDvergrSpeech.For(DvergrTalk, DvergrNames.IsAshlandsPrefab(prefab)));
			}
		}

		/// <summary>
		/// Adds the lines to every trader and Dvergr loaded, for when the mod is turned on, as those that spawned while it
		/// was off don't have them
		/// </summary>
		public static void AddToLoaded()
		{
			foreach (Trader trader in Object.FindObjectsByType<Trader>(FindObjectsSortMode.None))
			{
				AddTo(trader);
			}
			foreach (NpcTalk talk in Object.FindObjectsByType<NpcTalk>(FindObjectsSortMode.None))
			{
				AddTo(talk);
			}
		}

		/// <summary>
		/// Takes the lines out of every trader's and Dvergr's loaded, for when the mod is turned off
		/// </summary>
		public static void RemoveFromLoaded()
		{
			foreach (Trader trader in Object.FindObjectsByType<Trader>(FindObjectsSortMode.None))
			{
				Remove(trader.m_randomTalk, HaldorTalk, HildirTalk);
				Remove(trader.m_randomGreets, HaldorGreets, HildirGreets);
			}
			foreach (NpcTalk talk in Object.FindObjectsByType<NpcTalk>(FindObjectsSortMode.None))
			{
				Remove(talk.m_randomTalk, DvergrTalk, AshlandsDvergrSpeech.AboutVikings);
			}
		}

		/// <summary>
		/// Takes the mod's lines out of one of a trader's or Dvergr's lists of what they say
		/// </summary>
		/// <param name="list">The list, or null</param>
		/// <param name="lines">The mod's lines that may be in it</param>
		private static void Remove(List<string> list, params string[][] lines)
		{
			if (list == null)
			{
				return;
			}
			foreach (string[] each in lines)
			{
				list.RemoveAll((string line) => System.Array.IndexOf(each, line) >= 0);
			}
		}
	}
}
