namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which two the kri_vv_shake command has shake hands, from those near the player
	/// </summary>
	public class ShakeCommandTests
	{
		/// <summary>
		/// Checks the pair picked from who can lead, nearest first - the nearest two when none can
		/// </summary>
		/// <param name="leads">Whether each can lead, nearest first, as 0s and 1s</param>
		/// <param name="starter">Which leads</param>
		/// <param name="partner">Whose hand they shake</param>
		[Theory]
		[InlineData("11", 0, 1)]
		[InlineData("10", 0, 1)]
		[InlineData("01", 1, 0)]
		[InlineData("011", 1, 0)]
		[InlineData("0001", 3, 0)]
		[InlineData("00", 0, 1)]
		[InlineData("000", 0, 1)]
		public void PicksTheNearestWhoCanLead(string leads, int starter, int partner)
		{
			Assert.True(ShakeCommand.PickPair(Leads(leads), out int first, out int second));
			Assert.Equal(starter, first);
			Assert.Equal(partner, second);
		}

		/// <summary>
		/// Checks that no pair is picked with fewer than two near
		/// </summary>
		/// <param name="leads">Whether each can lead, nearest first, as 0s and 1s</param>
		[Theory]
		[InlineData("")]
		[InlineData("1")]
		[InlineData("0")]
		public void PicksNoneWithoutTwo(string leads)
		{
			Assert.False(ShakeCommand.PickPair(Leads(leads), out int _, out int _));
		}

		/// <summary>
		/// Turns 0s and 1s into whether each can lead
		/// </summary>
		/// <param name="leads">The 0s and 1s</param>
		/// <returns>Whether each can lead</returns>
		private static bool[] Leads(string leads)
		{
			bool[] result = new bool[leads.Length];
			for (int i = 0; i < leads.Length; i++)
			{
				result[i] = (leads[i] == '1');
			}
			return(result);
		}
	}
}
