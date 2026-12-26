using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Marks a PC viking as a PC Dvergr - one who lives, works and fights as any PC viking does, in a Dvergr's body (see
	/// PCDvergrLook), with its own words (see VillageDvergrSpeech)
	/// </summary>
	internal static class PCDvergr
	{
		/// <summary>
		/// On a PC Dvergr, and on its corpse, whether it's a man or a woman, by the values below - missing on anyone else
		/// </summary>
		public static readonly int Key = "kriona.VikingVillages.pcDvergr".GetStableHashCode();
		internal const int Man = 1;
		internal const int Woman = 2;

		/// <summary>
		/// Makes a new PC viking a PC Dvergr, a man or a woman as likely, with a Dvergr's name - before it's rolled
		/// </summary>
		/// <param name="zdo">The viking's ZDO, owned by this client, not rolled yet</param>
		public static void Make(ZDO zdo)
		{
			bool woman = (Random.value < 0.5f);
			string[] names = (woman ? DvergrNames.WomenNames : DvergrNames.Names);
			zdo.Set(Key, (woman ? Woman : Man));
			VikingNames.Preset(zdo, names[Random.Range(0, names.Length)]);
		}

		/// <summary>
		/// Checks whether a viking is a PC Dvergr
		/// </summary>
		/// <param name="zdo">The viking's ZDO, or null</param>
		/// <returns>True when it is</returns>
		public static bool Is(ZDO zdo)
		{
			return(zdo != null && zdo.GetInt(Key, 0) != 0);
		}

		/// <summary>
		/// Gets the player's model a PC Dvergr is rolled with, which its voice goes by
		/// </summary>
		/// <param name="mark">What Key holds</param>
		/// <returns>1 for a woman, 0 for a man, or -1 for anyone who isn't a PC Dvergr</returns>
		internal static int ModelOf(int mark)
		{
			if (mark == Woman)
			{
				return(1);
			}
			return((mark == Man) ? 0 : -1);
		}

		/// <summary>
		/// Gives a PC Dvergr's corpse its look, marked in the corpse's ZDO so every client's has it
		/// </summary>
		/// <param name="dying">The viking</param>
		/// <param name="ragdoll">Its corpse, just made by this client</param>
		public static void DressCorpse(Character dying, Ragdoll ragdoll)
		{
			ZDO zdo = ((dying != null && dying.m_nview != null) ? dying.m_nview.GetZDO() : null);
			ZDO corpse = ((ragdoll != null && ragdoll.m_nview != null) ? ragdoll.m_nview.GetZDO() : null);
			if (!Is(zdo) || corpse == null)
			{
				return;
			}
			corpse.Set(Key, zdo.GetInt(Key, 0));
			PCDvergrLook.Attach(ragdoll.gameObject);
		}
	}
}
