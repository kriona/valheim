using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's gates waiting at night for its Vikings outside, and those shut out calling at a gate (see
	/// CityGates)
	/// </summary>
	public class CityGateCallTests
	{
		/// <summary>
		/// A walls' line 100 by 80 meters around the city's middle, with gates in the middle of its north and east sides
		/// </summary>
		private static readonly CityLayout.Box Line = CityLayout.Box.Of(new Vector2(-50f, -40f), new Vector2(50f, 40f));
		private static readonly Vector2[] Gates = { new Vector2(0f, 40f), new Vector2(50f, 0f) };

		/// <summary>
		/// Checks that the gates wait half an hour for those outside, across midnight too, and no longer
		/// </summary>
		[Fact]
		public void WaitsHalfAnHour()
		{
			double nightfall = 3.0 * 24.0 + 18.0;
			Assert.True(CityGates.StillWaiting(nightfall, nightfall));
			Assert.True(CityGates.StillWaiting(nightfall, nightfall + 0.49));
			Assert.False(CityGates.StillWaiting(nightfall, nightfall + 0.5));
			double lateWave = 3.0 * 24.0 + 23.8;
			Assert.True(CityGates.StillWaiting(lateWave, 4.0 * 24.0 + 0.2));
			Assert.False(CityGates.StillWaiting(lateWave, 4.0 * 24.0 + 0.4));
		}

		/// <summary>
		/// Checks that a Viking shut out calls from straight out of the gate, just past the moat, within sight of the
		/// guards
		/// </summary>
		[Fact]
		public void CallsFromPastTheMoat()
		{
			Vector2 north = CityGates.CallPoint(Line, Gates[0], 8.5f);
			Assert.Equal(0f, north.x, 3);
			Assert.Equal(40f + 8.5f + CityGates.CallPast, north.y, 3);
			Vector2 east = CityGates.CallPoint(Line, Gates[1], 8.5f);
			Assert.Equal(50f + 8.5f + CityGates.CallPast, east.x, 3);
			Assert.Equal(0f, east.y, 3);
			Assert.True(CityGates.ShutOut(Line, 3f, north, 0f));
		}
	}
}
