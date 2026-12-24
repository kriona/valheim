using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the server's copies of the groups it handed to other players' games - which of their vikings are still owed
	/// </summary>
	public class TravelHandOverTests
	{
		/// <summary>
		/// Makes a copy of a group handed over, each viking's snapshot one byte, its place in the group from 1
		/// </summary>
		/// <param name="number">The hand-over's number</param>
		/// <param name="ids">The GUIDs of its vikings</param>
		/// <returns>The copy</returns>
		private static TravelHandOver Copy(long number, params string[] ids)
		{
			TravelEntry entry = new TravelEntry();
			for (int i = 0; i < ids.Length; i++)
			{
				entry.Vikings.Add(new byte[] { (byte)(i + 1) });
			}
			return(new TravelHandOver(number, 77L, entry, new List<string>(ids)));
		}

		/// <summary>
		/// Checks which vikings a copy still owes, and that its group holds the same ones
		/// </summary>
		/// <param name="copy">The copy</param>
		/// <param name="ids">The GUIDs expected</param>
		/// <param name="snapshots">The snapshots' bytes expected</param>
		private static void AssertOwed(TravelHandOver copy, string[] ids, byte[] snapshots)
		{
			Assert.Equal(ids, copy.Owed);
			Assert.Equal(snapshots, copy.Entry.Vikings.ConvertAll((byte[] snapshot) => snapshot[0]).ToArray());
		}

		[Theory]
		[InlineData("a,b,c", "", "0,1,2")]
		[InlineData("a,b,c", "b", "0,2")]
		[InlineData("a,b,c", "c,a,b", "")]
		[InlineData("a,b,c", "x", "0,1,2")]
		[InlineData("a,-,-", "a", "1,2")]
		[InlineData("a,-,-", "-", "0,2")]
		[InlineData("a,-,-", "-,-", "0")]
		public void StillOwedLeavesOutThoseThatArrived(string owed, string arrived, string expected)
		{
			Assert.Equal(expected, string.Join(",", TravelHandOver.StillOwed(Ids(owed), Ids(arrived))));
		}

		/// <summary>
		/// Reads a list of GUIDs
		/// </summary>
		/// <param name="list">The GUIDs, separated by commas, "-" for a viking with none</param>
		/// <returns>The GUIDs</returns>
		private static List<string> Ids(string list)
		{
			return((list.Length == 0) ? new List<string>() : new List<string>(list.Split(',')).ConvertAll((string id) => ((id == "-") ? "" : id)));
		}

		[Fact]
		public void VikingsThatArrivedAreTakenOffTheCopy()
		{
			TravelHandOver copy = Copy(1L, "a", "b", "c");
			copy.Strike(new List<string> { "b" });
			AssertOwed(copy, new string[] { "a", "c" }, new byte[] { 1, 3 });
			copy.Strike(new List<string> { "b", "c" });
			AssertOwed(copy, new string[] { "a" }, new byte[] { 1 });
		}

		[Fact]
		public void VikingsAreHandedBackOnlyOnce()
		{
			TravelHandOver copy = Copy(1L, "a", "b", "c");
			copy.Strike(new List<string> { "a" });
			Assert.Equal(new List<int> { 1 }, copy.TakeBack(new List<string> { "a", "b" }));
			AssertOwed(copy, new string[] { "c" }, new byte[] { 3 });
			Assert.Empty(copy.TakeBack(new List<string> { "a", "b" }));
			AssertOwed(copy, new string[] { "c" }, new byte[] { 3 });
		}

		[Fact]
		public void VikingsWithNoGuidAreHandedBackOnlyOnce()
		{
			TravelHandOver copy = Copy(1L, "", "");
			Assert.Equal(new List<int> { 0 }, copy.TakeBack(new List<string> { "" }));
			Assert.Single(copy.Owed);
			Assert.Single(copy.TakeBack(new List<string> { "", "" }));
			Assert.Empty(copy.Entry.Vikings);
		}

		[Fact]
		public void VikingsFoundElsewhereAreNoLongerOwed()
		{
			TravelHandOver copy = Copy(1L, "a", "b", "");
			TravelHandOver.Settle(new List<TravelHandOver> { copy }, new HashSet<string> { "b", "", "x" });
			AssertOwed(copy, new string[] { "a", "" }, new byte[] { 1, 3 });
		}

		[Fact]
		public void VikingInTwoCopiesIsOwedOnlyByTheLater()
		{
			TravelHandOver earlier = Copy(1L, "a", "b");
			TravelHandOver later = Copy(2L, "b", "c");
			TravelHandOver.Settle(new List<TravelHandOver> { earlier, later }, new HashSet<string>());
			AssertOwed(earlier, new string[] { "a" }, new byte[] { 1 });
			AssertOwed(later, new string[] { "b", "c" }, new byte[] { 1, 2 });
		}

		[Fact]
		public void OnlyTheVikingsStillOwedAreSaved()
		{
			TravelHandOver some = Copy(1L, "a", "b");
			TravelHandOver none = Copy(2L, "c");
			some.Strike(new List<string> { "a" });
			none.Strike(new List<string> { "c" });
			List<TravelEntry> read = TravelEntry.DecodeAll(TravelEntry.EncodeAll(TravelEntry.ToSave(new List<TravelEntry>(), new List<TravelEntry> { some.Entry, none.Entry })));
			Assert.Equal(new byte[] { 2 }, Assert.Single(Assert.Single(read).Vikings));
		}
	}
}
