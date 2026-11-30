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
	}
}
