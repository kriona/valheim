using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests the metal bands along the Dvergr gates' post and beams
	/// </summary>
	public class GateBandsTests
	{
		/// <summary>
		/// Checks that every face is wound to show from the side its normals point to
		/// </summary>
		[Fact]
		public void EveryFaceShowsFromOutside()
		{
			GateBands.Shape shape = GateBands.Build(GateBands.DoorStrips().Concat(GateBands.PostStrips()).ToList());
			Assert.NotEmpty(shape.Rims);
			Assert.NotEmpty(shape.Plates);
			List<int> triangles = shape.Rims.Concat(shape.Plates).ToList();
			for (int i = 0; i < triangles.Count; i += 3)
			{
				Vector3 a = shape.Positions[triangles[i]];
				Vector3 b = shape.Positions[triangles[i + 1]];
				Vector3 c = shape.Positions[triangles[i + 2]];
				Vector3 wound = Vector3.Cross(b - a, c - a);
				// Vector3.normalized gives zero for a vector as short as a thin face's, and a rim's corners are lit as a
				// curve, a little off from the way its flat faces look
				Assert.True(Vector3.Dot(wound / wound.magnitude, shape.Normals[triangles[i]]) > 0.85f);
			}
		}

		/// <summary>
		/// Checks a band's size, that its faces point away from the wood, and that its rims stand out from its middle
		/// </summary>
		[Fact]
		public void ABandIsAPlateBetweenTwoRims()
		{
			GateBands.Shape shape = GateBands.Build(new List<GateBands.Strip> { new GateBands.Strip { From = Vector3.zero, To = new Vector3(0f, 2f, 0f), Out = new Vector3(0f, 0f, 1f) } });
			Assert.Equal(GateBands.Width, shape.Positions.Max(p => p.x) - shape.Positions.Min(p => p.x), 4);
			Assert.Equal(0f, shape.Positions.Min(p => p.y), 4);
			Assert.Equal(2f, shape.Positions.Max(p => p.y), 4);
			Assert.InRange(shape.Positions.Max(p => p.z), GateBands.RimHeight * 0.95f, GateBands.RimHeight);
			Assert.Equal(-GateBands.Sunk, shape.Positions.Min(p => p.z), 4);
			List<Vector3> plate = shape.Plates.Select(i => shape.Positions[i]).ToList();
			Assert.Equal(GateBands.PlateHeight, plate.Max(p => p.z), 4);
			Assert.InRange(plate.Max(p => p.x), GateBands.Width * 0.5f - GateBands.RimWidth, GateBands.Width * 0.5f - GateBands.RimWidth * 0.9f);
			Assert.DoesNotContain(shape.Normals, normal => normal.z < -0.0001f);
		}

		/// <summary>
		/// Checks that each cross beam's band ends under the rim of the end beam's band, so its end doesn't show
		/// </summary>
		[Fact]
		public void CrossBandsEndUnderTheEndBeamsRim()
		{
			List<GateBands.Strip> front = GateBands.DoorStrips().Where(strip => strip.Out.z > 0f).ToList();
			GateBands.Strip end = front.Single(strip => strip.From.x == strip.To.x);
			List<GateBands.Strip> cross = front.Where(strip => strip.From.x != strip.To.x).ToList();
			Assert.Equal(3, cross.Count);
			float rimEnd = end.From.x + GateBands.Width * 0.5f;
			foreach (GateBands.Strip strip in cross)
			{
				Assert.InRange(strip.From.x, rimEnd - GateBands.RimWidth, rimEnd);
				Assert.True(strip.From.z < end.From.z);
			}
		}

		/// <summary>
		/// Checks that only the Dvergr Wood Gate and the Dvergr Town Gate have bands, and each costs a copper for them
		/// </summary>
		[Fact]
		public void BothGatesHaveBandsAndCostACopper()
		{
			List<DvergrPieces.Kind> banded = DvergrPieces.Kinds.Where(kind => kind.Bands || kind.ExtraCost != null).ToList();
			Assert.Equal(new[] { "DvergrWoodGate", "DvergrTownGate" }, banded.Select(kind => kind.PrefabName));
			foreach (DvergrPieces.Kind kind in banded)
			{
				Assert.True(kind.Bands);
				DvergrProps.Price price = Assert.Single(kind.ExtraCost);
				Assert.Equal("Copper", price.Item);
				Assert.Equal(1, price.Amount);
			}
		}

		/// <summary>
		/// Checks that only the Dvergr Wood Gate and the Dvergr Town Gate are stronger than the piece they're made from, as
		/// strong as a darkwood gate
		/// </summary>
		[Fact]
		public void BothGatesAreAsStrongAsADarkwoodGate()
		{
			List<DvergrPieces.Kind> strong = DvergrPieces.Kinds.Where(kind => kind.Health > 0f || kind.Support != null).ToList();
			Assert.Equal(new[] { "DvergrWoodGate", "DvergrTownGate" }, strong.Select(kind => kind.PrefabName));
			Assert.All(strong, kind => Assert.Equal(1000f, kind.Health));
			Assert.All(strong, kind => Assert.Equal(WearNTear.MaterialType.HardWood, kind.Support));
		}
	}
}
