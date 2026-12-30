using System.Linq;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the shape of the gold band on a Deep North mage's hat
	/// </summary>
	public class DvergrHatBrimTests
	{
		/// <summary>
		/// How many points go around a brim
		/// </summary>
		private const int Points = 14;

		[Theory]
		[InlineData(PCDvergrMage.Fire)]
		[InlineData(PCDvergrMage.Ice)]
		[InlineData(PCDvergrMage.Support)]
		public void GoesAllTheWayAroundAboveAndBelow(int kind)
		{
			DvergrHatBrim.Band band = DvergrHatBrim.Shape(kind);
			Assert.Equal(Points * 2 * 4, band.Vertices.Length);
			Assert.Equal(band.Vertices.Length, band.Points.Length);
			Assert.Equal(Points * 2 * 6, band.Triangles.Length);
			Assert.Equal(Enumerable.Range(0, Points), band.Points.Distinct().OrderBy((int point) => point));
			Assert.All(band.Triangles, (int vertex) => Assert.InRange(vertex, 0, band.Vertices.Length - 1));
		}

		[Theory]
		[InlineData(PCDvergrMage.Fire)]
		[InlineData(PCDvergrMage.Ice)]
		[InlineData(PCDvergrMage.Support)]
		public void TheTopFacesUpAndTheUndersideDown(int kind)
		{
			DvergrHatBrim.Band band = DvergrHatBrim.Shape(kind);
			float[] up = new float[2];
			for (int i = 0; i < band.Triangles.Length; i += 3)
			{
				Vector3 first = band.Vertices[band.Triangles[i]];
				Vector3 facing = Vector3.Cross(band.Vertices[band.Triangles[i + 1]] - first, band.Vertices[band.Triangles[i + 2]] - first);
				up[(i < band.Triangles.Length / 2) ? 0 : 1] += facing.y;
			}
			Assert.True(up[0] > 0f);
			Assert.True(up[1] < 0f);
		}

		[Fact]
		public void TheIceMagesIsTheFireMagesALittleHigher()
		{
			Vector3[] fire = DvergrHatBrim.Shape(PCDvergrMage.Fire).Vertices;
			Vector3[] ice = DvergrHatBrim.Shape(PCDvergrMage.Ice).Vertices;
			for (int i = 0; i < fire.Length; i++)
			{
				Assert.Equal(0.012f, (ice[i] - fire[i]).y, 4);
			}
		}

		[Fact]
		public void EachPointsWeightsAddUpWithTheMostFirst()
		{
			for (int point = 0; point < Points; point++)
			{
				BoneWeight weight = DvergrHatBrim.WeightsAt(point);
				Assert.Equal(1f, weight.weight0 + weight.weight1 + weight.weight2 + weight.weight3, 4);
				Assert.True(weight.weight0 >= weight.weight1 && weight.weight1 >= weight.weight2 && weight.weight2 >= weight.weight3);
				Assert.Equal(4, new[] { weight.boneIndex0, weight.boneIndex1, weight.boneIndex2, weight.boneIndex3 }.Distinct().Count());
			}
			// The front of the brim, which the brows lift
			Assert.Equal("l.brow", DvergrHatBrim.BoneNames[DvergrHatBrim.WeightsAt(6).boneIndex0]);
		}
	}
}
