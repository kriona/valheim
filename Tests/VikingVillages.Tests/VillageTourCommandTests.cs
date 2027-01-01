using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a tour of the world's villages reads from the command, the order it goes in, where it puts the player
	/// and what it says it found
	/// </summary>
	public class VillageTourCommandTests
	{
		/// <summary>
		/// The biome and the count can each be given or left out, in either order
		/// </summary>
		/// <param name="typed">What's typed after the command</param>
		/// <param name="biome">The biome's index expected</param>
		/// <param name="count">The count expected</param>
		[Theory]
		[InlineData("", -1, VillageTourCommand.DefaultCount)]
		[InlineData("swamp", 2, VillageTourCommand.DefaultCount)]
		[InlineData("Swamp 15", 2, 15)]
		[InlineData("15 swamp", 2, 15)]
		[InlineData("3", -1, 3)]
		public void ReadsTheBiomeAndCount(string typed, int biome, int count)
		{
			Assert.True(VillageTourCommand.Parse(Words(typed), out int readBiome, out int readCount));
			Assert.Equal(biome, readBiome);
			Assert.Equal(count, readCount);
		}

		/// <summary>
		/// Anything else is turned down
		/// </summary>
		/// <param name="typed">What's typed after the command</param>
		[Theory]
		[InlineData("bog")]
		[InlineData("0")]
		[InlineData("-2")]
		[InlineData("swamp plains")]
		[InlineData("3 4")]
		public void TurnsDownAnythingElse(string typed)
		{
			Assert.False(VillageTourCommand.Parse(Words(typed), out int _, out int _));
		}

		/// <summary>
		/// A tour always goes on to the village nearest the last, and to no more than asked for
		/// </summary>
		[Fact]
		public void GoesToTheNearestEachTime()
		{
			Vector3 first = new Vector3(100f, 30f, 0f);
			Vector3 second = new Vector3(300f, 30f, 0f);
			Vector3 third = new Vector3(-150f, 30f, 0f);
			List<Vector3> farms = new List<Vector3> { third, second, first };
			Assert.Equal(new List<Vector3> { first, second, third }, VillageTourCommand.Route(Vector3.zero, farms, 10));
			Assert.Equal(new List<Vector3> { first, second }, VillageTourCommand.Route(Vector3.zero, farms, 2));
		}

		/// <summary>
		/// The player is put on the highest ground beside the village, or over the water when there's only water
		/// </summary>
		[Fact]
		public void StandsOnTheHighestGround()
		{
			Vector3 farm = new Vector3(1000f, 30f, 500f);
			Vector3 dry = VillageTourCommand.StandSpot(farm, (float x, float z) => 30f + (x - 1000f) * 0.1f, 30f);
			Assert.Equal(1000f + VillageTourCommand.StandOut, dry.x, 2);
			Assert.Equal(500f, dry.z, 2);
			Assert.Equal(37.5f, dry.y, 2);
			Assert.Equal(31f, VillageTourCommand.StandSpot(farm, (float x, float z) => 20f, 30f).y, 2);
		}

		/// <summary>
		/// The summary counts the bonfires in the middle and lists the villages whose isn't or that weren't set up
		/// </summary>
		[Fact]
		public void ListsTheVillagesToLookAt()
		{
			List<VillageTourCommand.Visit> visits = new List<VillageTourCommand.Visit>
			{
				new VillageTourCommand.Visit { Farm = new Vector3(1f, 30f, 2f), Biome = "Swamp", FireAway = 1.4f, Trouble = "" },
				new VillageTourCommand.Visit { Farm = new Vector3(3201f, 30f, -256f), Biome = "Swamp", FireAway = 37.5f, Trouble = "" },
				new VillageTourCommand.Visit { Farm = new Vector3(5f, 30f, 6f), Biome = "Swamp", FireAway = null, Trouble = "it's gone" }
			};
			List<string> lines = VillageTourCommand.Summary(visits);
			Assert.Equal(3, lines.Count);
			Assert.StartsWith("1 of 3 villages", lines[0]);
			Assert.Equal("  goto 3201 -256 - the Swamp village at (3201 -256 30) has its bonfire 37.5m from the middle", lines[1]);
			Assert.Equal("  goto 5 6 - the Swamp village at (5 6 30) has no bonfire - it's gone", lines[2]);
		}

		/// <summary>
		/// Splits what's typed into words
		/// </summary>
		/// <param name="typed">What's typed</param>
		/// <returns>The words</returns>
		private static List<string> Words(string typed)
		{
			return(new List<string>(typed.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)));
		}
	}
}
