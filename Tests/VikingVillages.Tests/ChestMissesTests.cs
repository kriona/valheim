using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how why a viking couldn't get to a chest is laid out for the chest's hover (see ChestMisses)
	/// </summary>
	public class ChestMissesTests
	{
		/// <summary>
		/// Checks that each clause goes on a line of its own
		/// </summary>
		[Fact]
		public void PutsEachClauseOnItsOwnLine()
		{
			Assert.Equal("Eyja (Restock) couldn't get to it\nit walks to the chest\nno whole path", ChestMisses.Wrap("Eyja (Restock) couldn't get to it; it walks to the chest; no whole path", 90));
		}

		/// <summary>
		/// Checks that a long clause wraps at its spaces, the lines after the first indented, none past the width
		/// </summary>
		[Fact]
		public void WrapsALongClauseAtItsSpaces()
		{
			string wrapped = ChestMisses.Wrap("the spot is 3.1m from the viking, within the bounds of the house", 20);
			Assert.Equal("the spot is 3.1m\n  from the viking,\n  within the bounds\n  of the house", wrapped);
			foreach (string line in wrapped.Split('\n'))
			{
				Assert.True(line.Length <= 20);
			}
		}

		/// <summary>
		/// Checks that a word longer than the width stays whole on a line of its own
		/// </summary>
		[Fact]
		public void KeepsALongWordWhole()
		{
			Assert.Equal("at\n  piece_chest_wood\nnext", ChestMisses.Wrap("at piece_chest_wood; next", 10));
		}
	}
}
