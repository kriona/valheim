using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a cart being pulled counts as snagged, how far its puller walks on without it, and which way behind the
	/// puller it's set down
	/// </summary>
	public class CartProgressTests
	{
		/// <summary>
		/// Notes a viking walking north at a steady speed, every 0.1 seconds
		/// </summary>
		/// <param name="progress">The pull</param>
		/// <param name="from">The time it starts, in seconds</param>
		/// <param name="seconds">How long it walks, in seconds</param>
		/// <param name="speed">How fast, in meters a second</param>
		/// <param name="waiting">Whether it stands still on purpose</param>
		/// <returns>How long in the cart counted as snagged, in seconds, or -1 when it didn't</returns>
		private static float Pull(CartProgress progress, float from, float seconds, float speed, bool waiting = false)
		{
			for (int i = 0; i <= Mathf.RoundToInt(seconds * 10f); i++)
			{
				float t = i * 0.1f;
				if (progress.Snagged(new Vector3(0f, 0f, speed * t), from + t, waiting))
				{
					return(t);
				}
			}
			return(-1f);
		}

		/// <summary>
		/// Checks that a cart holding its puller in place counts as snagged after SnagTime
		/// </summary>
		[Fact]
		public void SnagsOnceItHoldsThePullerInPlace()
		{
			Assert.InRange(Pull(new CartProgress(), 100f, 10f, 0f), CartProgress.SnagTime - 0.05f, CartProgress.SnagTime + 0.15f);
		}

		/// <summary>
		/// Checks that a puller jumping and stepping about on the spot, less than SnagReach away, still counts as held
		/// </summary>
		[Fact]
		public void ShufflingOnTheSpotIsStillSnagged()
		{
			CartProgress progress = new CartProgress();
			bool snagged = false;
			for (int i = 0; i <= 40; i++)
			{
				snagged = progress.Snagged(new Vector3(((i % 10 < 5) ? 0f : 1.2f), ((i % 10 < 5) ? 0f : 3f), 0f), 100f + i * 0.1f, false);
			}
			Assert.True(snagged);
		}

		/// <summary>
		/// Checks that a cart pulled along slowly doesn't count as snagged
		/// </summary>
		[Fact]
		public void PullingAlongSlowlyIsNotSnagged()
		{
			Assert.Equal(-1f, Pull(new CartProgress(), 100f, 30f, 0.8f));
		}

		/// <summary>
		/// Checks that waiting, as at a door, never counts, and the time starts over after it
		/// </summary>
		[Fact]
		public void WaitingIsNotSnagged()
		{
			CartProgress progress = new CartProgress();
			Assert.Equal(-1f, Pull(progress, 100f, 20f, 0f, true));
			Assert.Equal(-1f, Pull(progress, 120.1f, 2.5f, 0f));
		}

		/// <summary>
		/// Checks that a pull left for a while, or forgotten, starts over
		/// </summary>
		[Fact]
		public void StartsOverAfterAPauseOrAReset()
		{
			CartProgress progress = new CartProgress();
			Assert.Equal(-1f, Pull(progress, 100f, 2.5f, 0f));
			Assert.Equal(-1f, Pull(progress, 102.5f + CartProgress.Gap + 0.5f, 2.5f, 0f));
			progress.Reset();
			Assert.Equal(-1f, Pull(progress, 106.6f, 2.5f, 0f));
		}

		/// <summary>
		/// Checks that the puller walks on WalkOnDistance across the ground, or until it's there
		/// </summary>
		[Fact]
		public void WalksOnFarEnoughOrUntilItIsThere()
		{
			Vector3 snaggedAt = new Vector3(1f, 5f, 1f);
			Assert.False(CartProgress.WalkedOn(snaggedAt, new Vector3(1f, 15f, 5f), false));
			Assert.True(CartProgress.WalkedOn(snaggedAt, new Vector3(1f, 5f, 1.1f + CartProgress.WalkOnDistance), false));
			Assert.True(CartProgress.WalkedOn(snaggedAt, new Vector3(1f, 5f, 2f), true));
		}

		/// <summary>
		/// Checks that the cart is set down toward the point 3 meters back along the way, past one nearer
		/// </summary>
		[Fact]
		public void SetsDownAlongTheWayItCame()
		{
			List<Vector3> trail = new List<Vector3> { new Vector3(-9f, 0f, 0f), new Vector3(-3f, 0f, 0f), new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, -0.5f) };
			Assert.Equal(new Vector3(-3f, 0f, 0f), CartProgress.Behind(trail, Vector3.zero, Vector3.forward));
		}

		/// <summary>
		/// Checks that a short way uses its farthest point, and one shorter than a meter the fallback
		/// </summary>
		[Fact]
		public void AShortWayUsesItsFarthestPointOrTheFallback()
		{
			List<Vector3> trail = new List<Vector3> { new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, -1.2f) };
			Assert.Equal(new Vector3(0f, 0f, -2f), CartProgress.Behind(trail, Vector3.zero, Vector3.forward));
			Assert.Equal(Vector3.forward, CartProgress.Behind(new List<Vector3> { new Vector3(0f, 0f, -0.5f) }, Vector3.zero, Vector3.forward));
		}
	}
}
