using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what vikings call each other in passing - their first names, without their bynames
	/// </summary>
	public class CallNameTests
	{
		/// <summary>
		/// Checks that a byname or a leader's byname comes off a name, and a name without one is left as it is
		/// </summary>
		[Fact]
		public void BynameComesOff()
		{
			Assert.Equal("Rolf", VikingNames.CallName("Rolf " + VikingNames.Bynames[0]));
			Assert.Equal("Sigrid", VikingNames.CallName("Sigrid " + VikingNames.LeaderBynames[0]));
			Assert.Equal("Astrid", VikingNames.CallName("Astrid"));
			Assert.Equal("", VikingNames.CallName((string)null));
		}

		/// <summary>
		/// Checks that names joined for a quest's talk go by first names, keeping the bynames of two who share one
		/// </summary>
		[Fact]
		public void JoinedNamesGoByFirstNames()
		{
			string byname = VikingNames.Bynames[0];
			Assert.Equal("Rolf and Ulf", QuestSpeech.JoinNames(new List<string> { "Rolf " + byname, "Ulf" }));
			Assert.Equal("Rolf " + byname + " and Rolf", QuestSpeech.JoinNames(new List<string> { "Rolf " + byname, "Rolf" }));
		}
	}
}
