using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests when a valkyrie is on her home perch, what she guards from it, which calls for help she hears there, and
	/// that she can be given a color others don't have
	/// </summary>
	public class ValkyriePerchTests
	{
		private static readonly Vector3 Perch = new Vector3(100f, 37f, -50f);

		[Fact]
		public void NearItsMiddleSheIsOnIt()
		{
			Assert.True(ValkyriePerch.On(Perch, Perch));
			Assert.True(ValkyriePerch.On(Perch, Perch + new Vector3(1f, 0.2f, 1f)));
		}

		[Fact]
		public void BesideOrUnderItSheIsnt()
		{
			Assert.False(ValkyriePerch.On(Perch, Perch + new Vector3(2.5f, 0f, 0f)));
			Assert.False(ValkyriePerch.On(Perch, Perch + Vector3.down * 3f));
		}

		[Fact]
		public void RestingSheGuardsOnlyWhatIsNear()
		{
			Vector3 far = Perch + Vector3.right * (ValkyriePerch.RestGuard + 1f);
			Assert.True(ValkyriePerch.Guards(Perch, far));
			Assert.False(ValkyriePerch.GuardsResting(Perch, far));
			Assert.False(ValkyriePerch.Guards(Perch, Perch + Vector3.right * (ValkyriePerch.HomeReach + 1f)));
		}

		[Fact]
		public void SheHearsACallFromAnywhereAtHome()
		{
			Vector3 call = Perch + Vector3.forward * (ValkyrieHelp.Reach * 2f);
			Assert.False(ValkyrieHelp.Hears(Perch, null, call));
			Assert.True(ValkyrieHelp.Hears(Perch, Perch, call));
			Assert.False(ValkyrieHelp.Hears(Perch, Perch, Perch + Vector3.forward * (ValkyriePerch.HomeReach + 1f)));
		}

		[Fact]
		public void AwayFromHomeSheHearsOnlyWhatIsNear()
		{
			Vector3 away = Perch + Vector3.right * 1000f;
			Assert.False(ValkyrieHelp.Hears(away, Perch, Perch));
			Assert.True(ValkyrieHelp.Hears(away, Perch, away + Vector3.right * 10f));
		}

		[Theory]
		[InlineData(0f)]
		[InlineData(0.37f)]
		[InlineData(0.99f)]
		[InlineData(1f)]
		public void NoTwoShareAColorUntilTheyRunOut(float roll)
		{
			List<int> taken = new List<int>();
			for (int i = 0; i < ValkyrieColors.Targets.Length; i++)
			{
				taken.Add(ValkyrieColors.PickApart(taken, roll));
			}
			Assert.Equal(ValkyrieColors.Targets.Length, taken.Distinct().Count());
			Assert.True(ValkyrieColors.IsOwn(ValkyrieColors.PickApart(taken, roll)));
			Assert.True(ValkyrieColors.IsOwn(ValkyrieColors.PickApart(null, roll)));
		}
	}
}
