using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// What Haldor, Hildir and the Dvergr say about the dead rising, added to their own lines as they spawn (see
	/// TraderTalkPatch and DvergrTalkPatch) - said when they greet a player or now and then as a player stands near
	/// </summary>
	internal static class TraderTalk
	{
		/// <summary>
		/// What Haldor says now and then, and as he greets a player
		/// </summary>
		internal static readonly string[] HaldorTalk =
		{
			"The dead walk at night now. Keep your silver close.",
			"I don't sell to the dead. They never have any coins.",
			"Something dead shambled past my camp last night. I stayed very, very still."
		};
		internal static readonly string[] HaldorGreets =
		{
			"Still breathing? Good. You'd be surprised how many aren't.",
			"Hold there - let me see your face. Ah, good, a living one.",
			"Welcome, welcome! You didn't bring any of the dead with you, I hope?"
		};

		/// <summary>
		/// What Hildir says now and then, and as she greets a player
		/// </summary>
		internal static readonly string[] HildirTalk =
		{
			"A zombie tried on one of my dresses once. I had to burn it.",
			"The dead have no taste. Rags and rot, every one of them.",
			"Burn your dead, dear, or they'll come back for you."
		};
		internal static readonly string[] HildirGreets =
		{
			"Oh good, you're alive. Come in, come in."
		};

		/// <summary>
		/// What the Dvergr say now and then
		/// </summary>
		internal static readonly string[] DvergrTalk =
		{
			"Even in the mist, the dead get back up. We burn them.",
			"We lost three at the outpost last week. They came back the same night. We burned them too.",
			"The dead don't fear our lanterns. Fire, though..."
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

		/// <summary>
		/// Adds the lines to the traders and Dvergr already loaded, as the mod is turned on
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
		/// Takes the lines out of what the loaded traders and Dvergr say, as the mod is turned off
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
				Remove(talk.m_randomTalk, DvergrTalk);
			}
		}

		/// <summary>
		/// Takes lines out of one of what someone says
		/// </summary>
		/// <param name="list">What they say, or null</param>
		/// <param name="lines">The sets of lines to take out</param>
		internal static void Remove(List<string> list, params string[][] lines)
		{
			if (list == null)
			{
				return;
			}
			foreach (string[] set in lines)
			{
				list.RemoveAll((string line) => System.Array.IndexOf(set, line) >= 0);
			}
		}
	}
}
