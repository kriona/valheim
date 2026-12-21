using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where the links across the navmesh tiles' edges are looked for
	/// </summary>
	public class SeamLinksTests
	{
		/// <summary>
		/// The middle of the tile the city's Barracks stands in, as the game places it, and the tiles' width
		/// </summary>
		private static readonly Vector3 Middle = new Vector3(-3072f, 2500f, 3296f);
		private const float TileSize = 32f;

		/// <summary>
		/// Checks that the points along a tile's edge toward +x run up its far side along z, and those toward +z across
		/// its far side along x
		/// </summary>
		[Fact]
		public void PointsAlongTheFarEdges()
		{
			Vector3 eastStart = SeamLinks.EdgePoint(Middle, TileSize, 0, 0.5f);
			Assert.Equal(-3056f, eastStart.x, 3);
			Assert.Equal(3280.5f, eastStart.z, 3);
			Vector3 northEnd = SeamLinks.EdgePoint(Middle, TileSize, 1, 31.5f);
			Assert.Equal(-3056.5f, northEnd.x, 3);
			Assert.Equal(3312f, northEnd.z, 3);
			Assert.Equal(Vector3.right, SeamLinks.Across(0));
			Assert.Equal(Vector3.forward, SeamLinks.Across(1));
		}

		/// <summary>
		/// Checks that a point found counts as on a side only past the edge that way and near the point looked from
		/// </summary>
		[Fact]
		public void OnTheSideLookedFor()
		{
			Vector3 edgePoint = new Vector3(-3088f, 38.2f, 3290.5f);
			Assert.True(SeamLinks.OnSide(edgePoint, Vector3.right, new Vector3(-3087.4f, 38.3f, 3290.6f), 0.5f));
			Assert.False(SeamLinks.OnSide(edgePoint, Vector3.right, new Vector3(-3088.3f, 38.3f, 3290.5f), 0.5f));
			Assert.True(SeamLinks.OnSide(edgePoint, Vector3.left, new Vector3(-3088.3f, 38.3f, 3290.5f), 0.5f));
			Assert.False(SeamLinks.OnSide(edgePoint, Vector3.right, new Vector3(-3087.4f, 38.3f, 3291.5f), 0.5f));
		}

		/// <summary>
		/// Checks that each kind of creature's two edges of one tile get keys of their own
		/// </summary>
		[Fact]
		public void KeysByEdgeAndKind()
		{
			Vector3Int tile = new Vector3Int(-96, 103, 1);
			Assert.Equal(new Vector3Int(-96, 103, 2), SeamLinks.Key(tile, 0));
			Assert.Equal(new Vector3Int(-96, 103, 3), SeamLinks.Key(tile, 1));
			Assert.NotEqual(SeamLinks.Key(new Vector3Int(-96, 103, 2), 0), SeamLinks.Key(tile, 1));
		}

		/// <summary>
		/// Checks that an edge is done again only once either tile was built from other sources, when the sources
		/// weren't noted, or once RedoAfter has passed - and kept when its tiles were built again from the same sources
		/// </summary>
		[Fact]
		public void RedoesOnlyWhenItsSourcesChange()
		{
			NavmeshSources.Hashes near = new NavmeshSources.Hashes { All = 11UL };
			NavmeshSources.Hashes far = new NavmeshSources.Hashes { All = 22UL };
			NavmeshSources.Hashes moved = new NavmeshSources.Hashes { All = 33UL };
			Assert.Null(SeamLinks.WhyRedo(true, 100f, 160f, true, near, far, true, near, far));
			Assert.Equal(SeamLinks.SameSources, SeamLinks.WhyRedo(false, 100f, 160f, true, near, far, true, near, far));
			Assert.Equal("something else changed", SeamLinks.WhyRedo(false, 100f, 160f, true, near, far, true, near, moved));
			Assert.Equal("something else changed", SeamLinks.WhyRedo(false, 100f, 160f, true, near, far, true, moved, far));
			Assert.Equal("its sources not noted", SeamLinks.WhyRedo(false, 100f, 160f, false, near, far, true, near, far));
			Assert.Equal("its sources not noted", SeamLinks.WhyRedo(false, 100f, 160f, true, near, far, false, near, far));
			Assert.NotNull(SeamLinks.WhyRedo(true, 100f, 100f + SeamLinks.RedoAfter, true, near, far, true, near, far));
			Assert.NotEqual(SeamLinks.SameSources, SeamLinks.WhyRedo(true, 100f, 100f + SeamLinks.RedoAfter, true, near, far, true, near, far));
		}
	}
}
