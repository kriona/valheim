using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests why a city Watch viking's relief is counted as not coming in time (see VillageLife.ReliefMissWhy)
	/// </summary>
	public class WatchReliefTests
	{
		/// <summary>
		/// Checks that a relief not found, or run by another client, counts as other, whatever else is passed
		/// </summary>
		/// <param name="onWatch">Whether the relief is on its watch job</param>
		/// <param name="spotOff">How far its spot is from where the viking waits, in meters</param>
		[Theory]
		[InlineData(false, 0f)]
		[InlineData(true, 2f)]
		[InlineData(true, 40f)]
		public void UnknownReliefIsOther(bool onWatch, float spotOff)
		{
			Assert.Equal("other", VillageLife.ReliefMissWhy(false, onWatch, spotOff));
		}

		/// <summary>
		/// Checks that a relief doing something other than its watch is still on other work, however near its walk
		/// leads
		/// </summary>
		/// <param name="spotOff">How far its spot is from where the viking waits, in meters</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(3f)]
		[InlineData(50f)]
		public void OffWatchIsOtherWork(float spotOff)
		{
			Assert.Equal("still on other work", VillageLife.ReliefMissWhy(true, false, spotOff));
		}

		/// <summary>
		/// Checks that a relief on watch heading for a spot within 6 meters of the viking is near but not there in time,
		/// and one heading for a spot farther off is heading for another spot
		/// </summary>
		/// <param name="spotOff">How far its spot is from where the viking waits, in meters</param>
		/// <param name="expected">Why it's counted</param>
		[Theory]
		[InlineData(0f, "near but not there in time")]
		[InlineData(6f, "near but not there in time")]
		[InlineData(6.1f, "heading for another spot")]
		[InlineData(30f, "heading for another spot")]
		public void OnWatchBySpot(float spotOff, string expected)
		{
			Assert.Equal(expected, VillageLife.ReliefMissWhy(true, true, spotOff));
		}

		/// <summary>
		/// Checks that each line handing over the watch names the relief by the name it's given, and reads with nothing
		/// left to fill in for a relief with no name
		/// </summary>
		[Fact]
		public void HandOverNamesTheRelief()
		{
			Assert.NotEmpty(VillageLife.HandOverLines);
			foreach (string line in VillageLife.HandOverLines)
			{
				string named = VikingSpeech.Address(line, "Astrid", "", "", "", "");
				Assert.Contains("Astrid", named);
				Assert.DoesNotContain("{", named);
				string unnamed = VikingSpeech.Address(line, "", "", "", "", "");
				Assert.DoesNotContain("{", unnamed);
				Assert.DoesNotContain(" ,", unnamed);
				Assert.True(char.IsUpper(unnamed[0]));
			}
		}
	}
}
