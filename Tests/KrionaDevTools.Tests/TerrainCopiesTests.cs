using System.Collections.Generic;
using Xunit;

namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests which of the terrain compilers sharing a zone are extra copies
	/// </summary>
	public class TerrainCopiesTests
	{
		private static readonly object first = new object();
		private static readonly object second = new object();

		/// <summary>
		/// Checks that of two copies with the same save, the one the game keeps track of stays, whichever comes first
		/// </summary>
		/// <param name="firstTracked">Whether the game keeps track of the first copy rather than the second</param>
		/// <param name="extra">The index of the extra copy</param>
		[Theory]
		[InlineData(true, 1)]
		[InlineData(false, 0)]
		public void KeepsTheTrackedCopy(bool firstTracked, int extra)
		{
			Assert.Equal(new List<int> { extra }, TerrainCopies.Extras(new List<object> { first, first }, new List<bool> { firstTracked, !firstTracked }));
		}

		/// <summary>
		/// Checks that one copy stays when the game keeps track of none of them
		/// </summary>
		[Fact]
		public void KeepsOneWhenNoneIsTracked()
		{
			Assert.Equal(new List<int> { 1, 2 }, TerrainCopies.Extras(new List<object> { first, first, first }, new List<bool> { false, false, false }));
		}

		/// <summary>
		/// Checks that compilers with saves that differ are left to the game
		/// </summary>
		[Fact]
		public void LeavesDifferentSaves()
		{
			Assert.Empty(TerrainCopies.Extras(new List<object> { first, second }, new List<bool> { true, true }));
		}

		/// <summary>
		/// Checks that a compiler without a save, as one being unloaded, is extra, and the one with the save stays
		/// </summary>
		[Fact]
		public void DropsOneWithoutASave()
		{
			Assert.Equal(new List<int> { 0 }, TerrainCopies.Extras(new List<object> { null, first }, new List<bool> { false, true }));
		}

		/// <summary>
		/// Checks that each save keeps one copy when several zones have extras at once
		/// </summary>
		[Fact]
		public void KeepsOneCopyOfEachSave()
		{
			Assert.Equal(new List<int> { 0, 3 }, TerrainCopies.Extras(new List<object> { first, second, first, second }, new List<bool> { false, true, true, false }));
		}
	}
}
