using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's gate guards opening and closing the gates - which of a gate's two does it, and where they stand
	/// (see CityGates.WorksGates and CityWatch.GatePoint)
	/// </summary>
	public class CityGateWorkTests
	{
		/// <summary>
		/// A walls' line 100 by 80 meters around the city's middle, with a gate in the middle of its north side
		/// </summary>
		private static readonly CityLayout.Box Line = CityLayout.Box.Of(new Vector2(-50f, -40f), new Vector2(50f, 40f));
		private static readonly Vector2 Gate = new Vector2(0f, 40f);

		/// <summary>
		/// Checks that the guard on the ground works the gates at once, and the one on the wall only once they've waited
		/// for the other a while
		/// </summary>
		[Fact]
		public void WallGuardBacksUp()
		{
			Assert.True(CityGates.WorksGates(0, 0.0));
			Assert.False(CityGates.WorksGates(1, 0.0));
			Assert.False(CityGates.WorksGates(1, CityGates.BackupAfter - 0.1));
			Assert.True(CityGates.WorksGates(1, CityGates.BackupAfter));
		}

		/// <summary>
		/// Checks that a guard shouts the lines for what it's doing - opening by day or night, going out to fight a
		/// raid, and closing for the night or a raid
		/// </summary>
		[Fact]
		public void ShoutsWhatItDoes()
		{
			Assert.Same(CityGates.OpenLines, CityGates.WorkLines(true, false, false));
			Assert.Same(CityGates.NightOpenLines, CityGates.WorkLines(true, false, true));
			Assert.Same(CityGates.SallyLines, CityGates.WorkLines(true, true, false));
			Assert.Same(CityGates.SallyLines, CityGates.WorkLines(true, true, true));
			Assert.Same(CityGates.CloseLines, CityGates.WorkLines(false, false, true));
			Assert.Same(CityGates.RaidCloseLines, CityGates.WorkLines(false, true, false));
			Assert.Same(CityGates.RaidCloseLines, CityGates.WorkLines(false, true, true));
		}

		/// <summary>
		/// Checks that a guard stands to work the gates straight in from its post, on the same side of the way in, nearer
		/// the gate
		/// </summary>
		[Fact]
		public void StandsInFrontOfItsPost()
		{
			for (int place = 0; place < 2; place++)
			{
				Vector2 post = CityWatch.GatePoint(Line, Gate, place, 6f);
				Vector2 work = CityWatch.GatePoint(Line, Gate, place, CityWatch.GateWorkIn);
				Assert.Equal(post.x, work.x, 3);
				Assert.Equal(40f - CityWatch.GateWorkIn, work.y, 3);
				Assert.Equal(2f, Mathf.Abs(work.x), 3);
			}
			Assert.NotEqual(CityWatch.GatePoint(Line, Gate, 0, CityWatch.GateWorkIn).x, CityWatch.GatePoint(Line, Gate, 1, CityWatch.GateWorkIn).x);
		}
	}
}
