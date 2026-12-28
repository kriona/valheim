using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a living viking steps around its enemy to keep its swing off a city's trees and bushes
	/// </summary>
	public class CityTreeRulesTests
	{
		/// <summary>
		/// Checks that a swing that cuts nothing does no harm, that fewer bushes are better than more, and that any number
		/// of bushes a swing could meet is better than a tree
		/// </summary>
		[Fact]
		public void TreesAreWorseToCutThanBushes()
		{
			Assert.Equal(0, CityTreeRules.Harm(0, 0));
			Assert.True(CityTreeRules.Harm(0, 1) > 0);
			Assert.True(CityTreeRules.Harm(0, 1) < CityTreeRules.Harm(0, 2));
			Assert.True(CityTreeRules.Harm(0, 50) < CityTreeRules.Harm(1, 0));
			Assert.True(CityTreeRules.Harm(1, 0) < CityTreeRules.Harm(1, 1));
		}

		/// <summary>
		/// Checks which trees a swing at an enemy 2 meters ahead meets, reaching 2.5 meters with trunks 0.5 meters thick
		/// from their middle
		/// </summary>
		/// <param name="x">How far to the right of the viking the tree is, in meters</param>
		/// <param name="z">How far ahead of it the tree is, in meters</param>
		/// <param name="halfArc">How far to either side the swing goes, in degrees</param>
		/// <param name="expected">Whether it meets the tree</param>
		[Theory]
		[InlineData(0f, 2.9f, 45f, true)]
		[InlineData(0f, 3.1f, 45f, false)]
		[InlineData(1.5f, 1.5f, 45f, true)]
		[InlineData(-1.5f, 1.5f, 45f, true)]
		[InlineData(2f, 0f, 45f, false)]
		[InlineData(0f, -2f, 45f, false)]
		[InlineData(1.5f, 1.5f, 0f, false)]
		[InlineData(0.3f, 2f, 0f, true)]
		[InlineData(0.2f, -0.2f, 0f, true)]
		public void MeetsTreesAlongTheSwing(float x, float z, float halfArc, bool expected)
		{
			Assert.Equal(expected, CityTreeRules.Meets(Vector3.zero, new Vector3(0f, 0f, 2f), new Vector3(x, 0f, z), 0.5f, 2.5f, halfArc));
		}

		/// <summary>
		/// Checks that the height of the tree and the enemy makes no difference
		/// </summary>
		[Fact]
		public void HeightMakesNoDifference()
		{
			Assert.True(CityTreeRules.Meets(Vector3.zero, new Vector3(0f, 1f, 2f), new Vector3(0f, -3f, 2f), 0.5f, 2.5f, 45f));
		}

		/// <summary>
		/// Checks that the spots around the enemy are all as far from it as the viking stands, at the viking's height, and
		/// nearest first
		/// </summary>
		[Fact]
		public void TriesTheNearestSpotsFirst()
		{
			Vector3 from = new Vector3(10f, 5f, 10f);
			Vector3 enemy = new Vector3(10f, 4f, 12f);
			List<Vector3> spots = CityTreeRules.Spots(from, enemy);
			Assert.Equal(10, spots.Count);
			float last = 0f;
			foreach (Vector3 spot in spots)
			{
				Assert.Equal(5f, spot.y, 3);
				Assert.Equal(2f, Vector3.Distance(new Vector3(spot.x, enemy.y, spot.z), enemy), 3);
				float walk = Vector3.Distance(spot, from);
				Assert.True(walk >= last - 0.001f);
				last = walk;
			}
		}

		/// <summary>
		/// Checks whether some spot around an enemy 2 meters ahead gives a swing that misses a tree the swing would meet from
		/// where the viking stands - there is with the tree beside the enemy, but not with the enemy right up against it
		/// </summary>
		/// <param name="x">How far to the right of the viking the tree is, in meters</param>
		/// <param name="z">How far ahead of it the tree is, in meters</param>
		/// <param name="expected">Whether there's a spot</param>
		[Theory]
		[InlineData(1.2f, 1.8f, true)]
		[InlineData(-1.2f, 1.8f, true)]
		[InlineData(0f, 2.8f, false)]
		public void FindsASwingPastATree(float x, float z, bool expected)
		{
			Vector3 enemy = new Vector3(0f, 0f, 2f);
			Vector3 tree = new Vector3(x, 0f, z);
			Assert.True(CityTreeRules.Meets(Vector3.zero, enemy, tree, 0.3f, 2.5f, 45f));
			Assert.Equal(expected, CityTreeRules.Spots(Vector3.zero, enemy).Exists((Vector3 spot) => !CityTreeRules.Meets(spot, enemy, tree, 0.3f, 2.5f, 45f)));
		}

		/// <summary>
		/// Checks that a viking standing right where its enemy does has no spots to step to
		/// </summary>
		[Fact]
		public void HasNoSpotsOnTopOfTheEnemy()
		{
			Assert.Empty(CityTreeRules.Spots(Vector3.one, Vector3.one));
		}
	}
}
