using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules a harbor's Fishers fish by (see HarborFishing)
	/// </summary>
	public class HarborFishingTests
	{
		/// <summary>
		/// Checks that a catch rolls its stars at the odds in MISTLANDS_CITIES.md, and averages 3.75 raw fish
		/// </summary>
		[Fact]
		public void RollsStarsAtTheGamesOdds()
		{
			const int Rolls = 100000;
			int[] counts = new int[HarborFishing.MostStars + 1];
			float raw = 0f;
			for (int i = 0; i < Rolls; i++)
			{
				int stars = HarborFishing.Stars((i + 0.5f) / Rolls);
				counts[stars]++;
				raw += HarborFishing.RawFrom(stars);
			}
			float[] expected = { 0.8f, 0.16f, 0.032f, 0.0064f, 0.0016f };
			for (int i = 0; i < expected.Length; i++)
			{
				Assert.Equal(expected[i], (float)counts[i] / Rolls, 3);
			}
			Assert.InRange(raw / Rolls, 3.74f, 3.76f);
			Assert.Equal(15, HarborFishing.RawFrom(4));
		}

		/// <summary>
		/// Checks that a Fisher moves to a spot it isn't at and no one else has, reaches each of them, and stays put with
		/// none free
		/// </summary>
		[Fact]
		public void MovesToAFreeSpot()
		{
			HashSet<int> picked = new HashSet<int>();
			for (float roll = 0f; roll <= 1f; roll += 0.05f)
			{
				picked.Add(HarborFishing.NextSpot(4, 1, (int spot) => spot == 3, roll));
			}
			picked.Add(HarborFishing.NextSpot(4, 1, (int spot) => spot == 3, 1f));
			Assert.Equal(new HashSet<int> { 0, 2 }, picked);
			Assert.Equal(1, HarborFishing.NextSpot(2, 1, (int spot) => spot == 0, 0.5f));
			Assert.Equal(-1, HarborFishing.NextSpot(1, -1, (int spot) => true, 0.5f));
			Assert.Equal(-1, HarborFishing.NextSpot(0, -1, (int spot) => false, 0.5f));
		}

		/// <summary>
		/// Checks that a float thrown from a rod over a deck comes down where it was aimed
		/// </summary>
		[Fact]
		public void ThrowsTheFloatWhereItsAimed()
		{
			Vector3 from = new Vector3(2f, 36f, -3f);
			Vector3 to = new Vector3(2f, 30f, 6f);
			const float Time = 1.2f;
			const float Gravity = 9.81f;
			Vector3 velocity = HarborFishing.Throw(from, to, Time, Gravity);
			Vector3 landed = from + velocity * Time + Vector3.down * (Gravity * Time * Time / 2f);
			Assert.True(Vector3.Distance(to, landed) < 0.001f);
		}
	}
}
