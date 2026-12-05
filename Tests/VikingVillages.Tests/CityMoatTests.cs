using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the barrier over a city's moat (see CityMoat) - where the moat is, which bank a creature over it is put
	/// back on, and the strips it's built into the navmesh as
	/// </summary>
	public class CityMoatTests
	{
		/// <summary>
		/// A walls' line 100 by 80 meters around the city's middle, with a gate in the middle of its north side, and the
		/// moat from 4 to 8.5 meters out from it
		/// </summary>
		private static readonly CityLayout.Box Line = CityLayout.Box.Of(new Vector2(-50f, -40f), new Vector2(50f, 40f));
		private static readonly Vector2[] Gates = { new Vector2(0f, 40f) };
		private const float From = 4f;
		private const float To = 8.5f;

		/// <summary>
		/// Checks that the moat runs between its banks all around, corners too, apart from the gate's drawbridge
		/// </summary>
		[Theory]
		[InlineData(10f, 46f, true)]
		[InlineData(10f, 43f, false)]
		[InlineData(10f, 49f, false)]
		[InlineData(1f, 46f, false)]
		[InlineData(3f, 46f, true)]
		[InlineData(0f, -46f, true)]
		[InlineData(55f, 46f, true)]
		[InlineData(0f, 0f, false)]
		public void FindsTheMoat(float x, float z, bool inMoat)
		{
			Assert.Equal(inMoat, CityMoat.InMoat(Line, Gates, From, To, new Vector2(x, z)));
		}

		/// <summary>
		/// Checks that a creature over the moat goes back to the nearer bank, a little onto it
		/// </summary>
		[Fact]
		public void PutsBackOnTheNearerBank()
		{
			Vector2 near = CityMoat.BankOf(Line, From, To, new Vector2(10f, 45f), 0.05f);
			Assert.Equal(10f, near.x, 3);
			Assert.Equal(43.95f, near.y, 3);
			Vector2 far = CityMoat.BankOf(Line, From, To, new Vector2(10f, 48f), 0.05f);
			Assert.Equal(10f, far.x, 3);
			Assert.Equal(48.55f, far.y, 3);
			Vector2 west = CityMoat.BankOf(Line, From, To, new Vector2(-55f, 0f), 0.05f);
			Assert.Equal(-53.95f, west.x, 3);
			Assert.False(CityMoat.InMoat(Line, Gates, From, To, west));
		}

		/// <summary>
		/// Checks that the gate stands on the north side and a point off the line on none
		/// </summary>
		[Fact]
		public void FindsAGatesSide()
		{
			Assert.Equal(0, CityMoat.SideOf(Line, Gates[0]));
			Assert.Equal(2, CityMoat.SideOf(Line, new Vector2(10f, -40f)));
			Assert.Equal(-1, CityMoat.SideOf(Line, new Vector2(0f, 0f)));
		}

		/// <summary>
		/// Checks that the navmesh strips cover just the moat - a strip on each side, the north one broken at the
		/// drawbridge
		/// </summary>
		[Fact]
		public void StripsCoverTheMoat()
		{
			List<CityLayout.Box> strips = CityMoat.Strips(Line, Gates, From, To);
			Assert.Equal(5, strips.Count);
			for (float x = -60.13f; x < 60f; x += 0.7f)
			{
				for (float z = -50.13f; z < 50f; z += 0.7f)
				{
					Vector2 point = new Vector2(x, z);
					bool covered = strips.Exists((CityLayout.Box strip) => strip.Contains(point));
					Assert.Equal(CityMoat.InMoat(Line, Gates, From, To, point), covered);
				}
			}
		}
	}
}
