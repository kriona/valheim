namespace Kriona.Vikings
{
	/// <summary>
	/// What Viking Villages changes of the gear its vikings are rolled with, which zombie vikings still carry
	/// </summary>
	internal static partial class VikingGear
	{
		/// <summary>
		/// The weapons of the tables a Viking Villages viking never starts with - Skoll and Hati, a Plains weapon only
		/// the black forge repairs, which Plains villages don't have
		/// </summary>
		private static readonly string[] LeftOutOfVillages = { "KnifeSkollAndHati" };

		/// <summary>
		/// Leaves the weapons in LeftOutOfVillages out of the gear a Viking Villages viking is rolled with
		/// </summary>
		/// <param name="name">The weapon's prefab name</param>
		/// <param name="leftOut">Set to true to leave it out</param>
		static partial void LeavesOut(string name, ref bool leftOut)
		{
			if (System.Array.IndexOf(LeftOutOfVillages, name) >= 0)
			{
				leftOut = true;
			}
		}

		/// <summary>
		/// Lets a Viking Villages viking start with a weapon that deals spirit damage, since it's a living one
		/// </summary>
		/// <param name="bears">Set to true</param>
		static partial void BearsSpirit(ref bool bears)
		{
			bears = true;
		}
	}
}
