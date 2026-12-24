using Kriona.Teleport;
using UnityEngine;
using Xunit;

namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests finding where a look meets ground that isn't loaded, and the sea
	/// </summary>
	public class LookRayTests
	{
		/// <summary>
		/// Checks that a look down at flat ground meets it where it crosses it
		/// </summary>
		[Fact]
		public void MeetsFlatGround()
		{
			float distance = LookRay.GroundDistance(new Vector3(0f, 90f, 0f), new Vector3(0.8f, -0.6f, 0f), 1000f, (Vector3 spot) => 30f);
			Assert.InRange(distance, 99.9f, 100.1f);
		}

		/// <summary>
		/// Checks that a level look meets a far hill's near side rather than passing into it
		/// </summary>
		[Fact]
		public void MeetsTheNearSideOfAHill()
		{
			float distance = LookRay.GroundDistance(new Vector3(0f, 50f, 0f), Vector3.forward, 3000f, (Vector3 spot) => ((spot.z >= 1500f) ? 200f : 30f));
			Assert.InRange(distance, 1499.9f, 1500.2f);
		}

		/// <summary>
		/// Checks that a look at the sky, and one at ground past its reach, meet nothing
		/// </summary>
		[Fact]
		public void MeetsNothingInTheSkyOrOutOfReach()
		{
			Assert.Equal(float.PositiveInfinity, LookRay.GroundDistance(new Vector3(0f, 50f, 0f), Vector3.up, 3000f, (Vector3 spot) => 30f));
			Assert.Equal(float.PositiveInfinity, LookRay.GroundDistance(new Vector3(0f, 50f, 0f), Vector3.forward, 1000f, (Vector3 spot) => ((spot.z >= 1500f) ? 200f : 30f)));
		}

		/// <summary>
		/// Checks that ground passed over isn't met, but what's past it is
		/// </summary>
		[Fact]
		public void PassesOverLoadedGround()
		{
			float distance = LookRay.GroundDistance(new Vector3(0f, 50f, 0f), Vector3.forward, 3000f, (Vector3 spot) => ((spot.z < 200f) ? float.NaN : 60f));
			Assert.InRange(distance, 199.9f, 200.2f);
		}

		/// <summary>
		/// Checks that only a look coming down from above the sea meets it
		/// </summary>
		[Fact]
		public void MeetsTheSeaOnlyFromAbove()
		{
			Assert.Equal(100f, LookRay.SeaDistance(new Vector3(0f, 90f, 0f), new Vector3(0.8f, -0.6f, 0f), 30f), 3);
			Assert.Equal(float.PositiveInfinity, LookRay.SeaDistance(new Vector3(0f, 90f, 0f), Vector3.forward, 30f));
			Assert.Equal(float.PositiveInfinity, LookRay.SeaDistance(new Vector3(0f, 20f, 0f), Vector3.down, 30f));
		}
	}
}
