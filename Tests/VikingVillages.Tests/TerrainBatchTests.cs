using System.Linq;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which ground points lose an operation's smoothing, so what it levels stands at the height it levels to
	/// </summary>
	public class TerrainBatchTests
	{
		private const int Size = 21;

		/// <summary>
		/// Makes the smoothing of a terrain whose every point is moved by it
		/// </summary>
		/// <returns>The smoothing of its points, row by row</returns>
		private static float[] Smoothed()
		{
			return(Enumerable.Repeat(0.4f, Size * Size).ToArray());
		}

		/// <summary>
		/// Checks that only the points within the leveled circle lose their smoothing, the rim keeping its own
		/// </summary>
		[Fact]
		public void ClearsTheCircleAndKeepsTheRim()
		{
			float[] smoothing = Smoothed();
			TerrainBatch.ClearSmoothing(smoothing, Size, 8, 11, 3.5f, false);
			for (int row = 0; row < Size; row++)
			{
				for (int column = 0; column < Size; column++)
				{
					int across = column - 8;
					int along = row - 11;
					bool leveled = (across * across + along * along <= 3.5f * 3.5f);
					Assert.Equal(leveled ? 0f : 0.4f, smoothing[row * Size + column]);
				}
			}
		}

		/// <summary>
		/// Checks that a square operation loses its smoothing out to its corners
		/// </summary>
		[Fact]
		public void ClearsASquareToItsCorners()
		{
			float[] smoothing = Smoothed();
			TerrainBatch.ClearSmoothing(smoothing, Size, 10, 10, 2f, true);
			Assert.Equal(25, smoothing.Count((float each) => each == 0f));
			Assert.Equal(0f, smoothing[8 * Size + 8]);
			Assert.Equal(0f, smoothing[12 * Size + 12]);
		}

		/// <summary>
		/// Checks that a circle reaching over the terrain's edge, or with its middle off it, clears only its points on
		/// the terrain and none on the row beside
		/// </summary>
		[Fact]
		public void StaysOnTheTerrain()
		{
			float[] smoothing = Smoothed();
			TerrainBatch.ClearSmoothing(smoothing, Size, -1, 5, 2f, false);
			Assert.Equal(new[] { 4 * Size, 5 * Size, 5 * Size + 1, 6 * Size }, Enumerable.Range(0, smoothing.Length).Where((int index) => smoothing[index] == 0f));
			smoothing = Smoothed();
			TerrainBatch.ClearSmoothing(smoothing, Size, Size + 5, Size + 5, 2f, false);
			Assert.DoesNotContain(0f, smoothing);
		}
	}
}
