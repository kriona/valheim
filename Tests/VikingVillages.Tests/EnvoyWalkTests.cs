using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when one of a Dvergr envoy gives up its walk to a spot
	/// </summary>
	public class EnvoyWalkTests
	{
		/// <summary>
		/// How fast the envoy walks, in meters a second, and how long between two notes of its walk, in seconds
		/// </summary>
		private const float Speed = 1.3f;
		private const float Step = 0.1f;

		/// <summary>
		/// Checks that a walk of 200 meters, which takes over two minutes, is walked to its end
		/// </summary>
		[Fact]
		public void ALongWalkGetsThere()
		{
			EnvoyWalk walk = new EnvoyWalk();
			Vector3 spot = new Vector3(0f, 0f, 200f);
			for (float t = 0f; t * Speed < 200f; t += Step)
			{
				Assert.False(walk.Note(new Vector3(0f, 0f, t * Speed), spot, t));
			}
		}

		/// <summary>
		/// Checks that a walk leading away from its spot for 80 meters first, as around a city's walls, goes on
		/// </summary>
		[Fact]
		public void ALongWayRoundKeepsOn()
		{
			EnvoyWalk walk = new EnvoyWalk();
			Vector3 spot = new Vector3(0f, 0f, 100f);
			for (float t = 0f; t * Speed < 80f; t += Step)
			{
				Assert.False(walk.Note(new Vector3(t * Speed, 0f, 0f), spot, t));
			}
		}

		/// <summary>
		/// Checks that one standing still gives up after WalkProgress.GiveUpAfter seconds, whether its spot stays put or
		/// is something it follows that moves
		/// </summary>
		/// <param name="moves">Whether the spot moves</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void HeldUpGivesUp(bool moves)
		{
			EnvoyWalk walk = new EnvoyWalk();
			for (float t = 0f; t < WalkProgress.GiveUpAfter - 0.5f; t += Step)
			{
				Assert.False(walk.Note(Vector3.zero, new Vector3(0f, 0f, 20f + (moves ? t : 0f)), t, moves));
			}
			float late = WalkProgress.GiveUpAfter + 0.5f;
			Assert.True(walk.Note(Vector3.zero, new Vector3(0f, 0f, 20f + (moves ? late : 0f)), late, moves));
		}

		/// <summary>
		/// Checks that one walking around in a wide circle, always getting somewhere but never there, gives up after Most
		/// seconds
		/// </summary>
		[Fact]
		public void WalkingInCirclesGivesUpInTheEnd()
		{
			EnvoyWalk walk = new EnvoyWalk();
			Vector3 spot = new Vector3(0f, 0f, 100f);
			float gaveUp = -1f;
			for (float t = 0f; t < EnvoyWalk.Most * 2f && gaveUp < 0f; t += Step)
			{
				float angle = t * Speed / 20f;
				if (walk.Note(new Vector3(20f * Mathf.Cos(angle), 0f, 20f * Mathf.Sin(angle)), spot, t))
				{
					gaveUp = t;
				}
			}
			Assert.InRange(gaveUp, EnvoyWalk.Most, EnvoyWalk.Most + 1f);
		}

		/// <summary>
		/// Checks that a walk to another spot, one taken up again after a wait, and one after a reset each get their whole
		/// time
		/// </summary>
		[Fact]
		public void AnotherWalkStartsOver()
		{
			Vector3 gate = new Vector3(0f, 0f, 20f);
			Vector3 house = new Vector3(40f, 0f, 20f);
			float late = WalkProgress.GiveUpAfter + 0.5f;
			EnvoyWalk other = HeldUp(gate);
			Assert.False(other.Note(Vector3.zero, house, late));
			EnvoyWalk waited = HeldUp(gate);
			Assert.False(waited.Note(Vector3.zero, gate, late + WalkProgress.Gap));
			EnvoyWalk reset = HeldUp(gate);
			reset.Reset();
			Assert.False(reset.Note(Vector3.zero, gate, late));
			Assert.True(HeldUp(gate).Note(Vector3.zero, gate, late));
		}

		/// <summary>
		/// Makes a walk held up in the world's middle until just before it gives up
		/// </summary>
		/// <param name="spot">Where it goes</param>
		/// <returns>The walk</returns>
		private static EnvoyWalk HeldUp(Vector3 spot)
		{
			EnvoyWalk walk = new EnvoyWalk();
			for (float t = 0f; t < WalkProgress.GiveUpAfter - 0.5f; t += Step)
			{
				Assert.False(walk.Note(Vector3.zero, spot, t));
			}
			return(walk);
		}
	}
}
