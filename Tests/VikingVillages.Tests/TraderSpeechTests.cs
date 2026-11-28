namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the lines Haldor, Hildir and the Dvergr say about the Vikings
	/// </summary>
	public class TraderSpeechTests
	{
		/// <summary>
		/// Checks that every set of lines has some, each said as it is, with no token for the game to fill in
		/// </summary>
		[Fact]
		public void EveryLineIsSaidAsItIs()
		{
			foreach (string[] lines in new[] { TraderSpeech.HaldorTalk, TraderSpeech.HaldorGreets, TraderSpeech.HildirTalk, TraderSpeech.HildirGreets, TraderSpeech.DvergrTalk })
			{
				Assert.NotEmpty(lines);
				foreach (string line in lines)
				{
					Assert.False(line.Contains("$") || line.Contains("{"), "\"" + line + "\" has a token");
				}
			}
		}
	}
}
