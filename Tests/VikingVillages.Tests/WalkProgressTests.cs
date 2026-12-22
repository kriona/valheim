using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a viking pacing about one spot on its walk gives up, and what counts as getting anywhere
	/// </summary>
	public class WalkProgressTests
	{
		/// <summary>
		/// Where the walks go, 10 meters north of the world's middle
		/// </summary>
		private static readonly Vector3 Spot = new Vector3(0f, 0f, 10f);

		/// <summary>
		/// Notes a viking at a point on its way to Spot, measuring how far it is from it across the ground
		/// </summary>
		/// <param name="progress">The walk</param>
		/// <param name="position">Where the viking stands</param>
		/// <param name="now">The time, in seconds</param>
		/// <returns>True when it gives up</returns>
		private static bool Note(WalkProgress progress, Vector3 position, float now)
		{
			Vector2 off = new Vector2(Spot.x - position.x, Spot.z - position.z);
			return(progress.Note(position, Spot, off.magnitude, now));
		}

		/// <summary>
		/// Paces a viking between two points 2 meters apart, a second each way, noting it every 0.1 seconds
		/// </summary>
		/// <param name="progress">The walk</param>
		/// <param name="from">The time it starts, in seconds</param>
		/// <param name="seconds">How long it paces, in seconds</param>
		/// <returns>The time it gave up, or -1 when it didn't</returns>
		private static float Pace(WalkProgress progress, float from, float seconds)
		{
			for (float t = 0f; t <= seconds; t += 0.1f)
			{
				float phase = Mathf.PingPong(t, 1f);
				Vector3 position = new Vector3(1f, 0f, 2f * phase);
				if (Note(progress, position, from + t))
				{
					return(from + t);
				}
			}
			return(-1f);
		}

		/// <summary>
		/// Checks that a viking pacing toward its spot and back gives up once it has paced for GiveUpAfter seconds past
		/// its first pass nearer
		/// </summary>
		[Fact]
		public void PacingGivesUp()
		{
			WalkProgress progress = new WalkProgress();
			float gaveUp = Pace(progress, 0f, 60f);
			Assert.InRange(gaveUp, WalkProgress.GiveUpAfter, WalkProgress.GiveUpAfter + 2f);
		}

		/// <summary>
		/// Checks that pacing for less than GiveUpAfter seconds doesn't give up
		/// </summary>
		[Fact]
		public void ShortPacingKeepsOn()
		{
			WalkProgress progress = new WalkProgress();
			Assert.Equal(-1f, Pace(progress, 0f, WalkProgress.GiveUpAfter - 5f));
		}

		/// <summary>
		/// Checks that a viking walking slowly but steadily nearer never gives up
		/// </summary>
		[Fact]
		public void SteadilyNearerKeepsOn()
		{
			WalkProgress progress = new WalkProgress();
			for (float t = 0f; t <= 120f; t += 0.1f)
			{
				Assert.False(Note(progress, new Vector3(0f, 0f, t * 0.05f), t));
			}
		}

		/// <summary>
		/// Checks that a viking walking around something, farther from its spot all along but going Reach meters from
		/// where it was, never gives up
		/// </summary>
		[Fact]
		public void GoingTheLongWayAroundKeepsOn()
		{
			WalkProgress progress = new WalkProgress();
			for (float t = 0f; t <= 120f; t += 0.1f)
			{
				Assert.False(Note(progress, new Vector3(t, 0f, -t), t));
			}
		}

		/// <summary>
		/// Checks that a new spot, a gap in the noting and a reset each start the walk over
		/// </summary>
		[Fact]
		public void NewSpotGapAndResetStartOver()
		{
			WalkProgress progress = new WalkProgress();
			Vector3 here = new Vector3(1f, 0f, 0f);
			Assert.False(Note(progress, here, 0f));
			Assert.False(progress.Note(here, new Vector3(5f, 0f, 5f), 6f, 1f));
			Assert.Equal(1f, progress.Since);
			Assert.False(progress.Note(here, new Vector3(5f, 0f, 5f), 6f, 1f + WalkProgress.Gap + 1f));
			Assert.Equal(1f + WalkProgress.Gap + 1f, progress.Since);
			progress.Reset();
			Assert.False(progress.Note(here, new Vector3(5f, 0f, 5f), 6f, 10f));
			Assert.Equal(10f, progress.Since);
		}

		/// <summary>
		/// Checks that a viking standing still, noted often, gives up after GiveUpAfter seconds
		/// </summary>
		[Fact]
		public void StandingStillGivesUp()
		{
			WalkProgress progress = new WalkProgress();
			Vector3 here = new Vector3(1f, 0f, 0f);
			for (float t = 0f; t < WalkProgress.GiveUpAfter - 0.05f; t += 0.1f)
			{
				Assert.False(Note(progress, here, t));
			}
			Assert.True(Note(progress, here, WalkProgress.GiveUpAfter + 0.1f));
		}

		/// <summary>
		/// Checks that a viking standing still while the spot it follows walks away gives up after GiveUpAfter seconds,
		/// where the same moving spot on a walk that doesn't follow it starts the walk over every time
		/// </summary>
		[Fact]
		public void HeldUpFollowingAMovingSpotGivesUp()
		{
			WalkProgress following = new WalkProgress();
			WalkProgress other = new WalkProgress();
			Vector3 here = new Vector3(1f, 0f, 0f);
			for (float t = 0f; t < WalkProgress.GiveUpAfter - 0.05f; t += 0.1f)
			{
				Vector3 spot = new Vector3(5f + t, 0f, 5f);
				float distance = Vector3.Distance(here, spot);
				Assert.False(following.Note(here, spot, distance, t, true));
				Assert.False(other.Note(here, spot, distance, t));
			}
			Vector3 last = new Vector3(5f + WalkProgress.GiveUpAfter + 0.1f, 0f, 5f);
			Assert.True(following.Note(here, last, Vector3.Distance(here, last), WalkProgress.GiveUpAfter + 0.1f, true));
			Assert.False(other.Note(here, last, Vector3.Distance(here, last), WalkProgress.GiveUpAfter + 0.1f));
		}

		/// <summary>
		/// Checks that a walk's spot counts as another, starting its count toward giving up over, when it's the first or
		/// moved more than 0.5m - but on a walk following a moving spot only the first
		/// </summary>
		/// <param name="moved">How far the spot moved, in meters</param>
		/// <param name="first">Whether it's the walk's first spot</param>
		/// <param name="followsMoving">Whether the walk follows a moving spot</param>
		/// <param name="expected">Whether it counts as another</param>
		[Theory]
		[InlineData(0.4f, false, false, false)]
		[InlineData(0.6f, false, false, true)]
		[InlineData(0.6f, false, true, false)]
		[InlineData(30f, false, true, false)]
		[InlineData(0f, true, true, true)]
		[InlineData(0f, true, false, true)]
		public void SpotMovedStartsTheCountOver(float moved, bool first, bool followsMoving, bool expected)
		{
			Assert.Equal(expected, VillageLife.StuckSpotMoved(moved, first, followsMoving));
		}
	}
}
