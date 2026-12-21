using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the hash of a navmesh tile's sources - that it tells a change to any source apart, and not the order of
	/// the sources or a place off by a fraction of a millimeter - and the words for what changed
	/// </summary>
	public class NavmeshSourcesTests
	{
		/// <summary>
		/// The numbers of Unity's NavMeshBuildSourceShape Mesh and Box
		/// </summary>
		private const int MeshShape = 0;
		private const int BoxShape = 2;

		/// <summary>
		/// A door's leaf, a box 1.2 meters wide, 2 high and 0.1 thick
		/// </summary>
		private static readonly Vector3 LeafSize = new Vector3(1.2f, 2f, 0.1f);

		/// <summary>
		/// Where the door stands - whole steps of NavmeshSources' rounding, so a fraction of a millimeter off rounds back
		/// to it
		/// </summary>
		private static readonly Vector3 DoorAt = new Vector3(12.25f, 41.25f, -30.5f);

		/// <summary>
		/// Makes a place in the world at a point, turned about the up axis a quarter turn or not
		/// </summary>
		/// <param name="at">The point</param>
		/// <param name="turned">Whether it's turned a quarter</param>
		/// <returns>The place</returns>
		private static Matrix4x4 Place(Vector3 at, bool turned)
		{
			if (!turned)
			{
				return(Matrix4x4.Translate(at));
			}
			return(new Matrix4x4(new Vector4(0f, 0f, -1f, 0f), new Vector4(0f, 1f, 0f, 0f), new Vector4(1f, 0f, 0f, 0f), new Vector4(at.x, at.y, at.z, 1f)));
		}

		/// <summary>
		/// Hashes a box source with the game's walkable area
		/// </summary>
		/// <param name="size">The box's size</param>
		/// <param name="place">Its place</param>
		/// <returns>The hash</returns>
		private static ulong Box(Vector3 size, Matrix4x4 place)
		{
			return(NavmeshSources.SourceHash(BoxShape, 0, size, place, 0, 0));
		}

		/// <summary>
		/// Checks that the sources added up in any order give the same hash
		/// </summary>
		[Fact]
		public void IgnoresTheOrder()
		{
			ulong door = Box(LeafSize, Place(DoorAt, false));
			ulong wall = Box(new Vector3(2f, 2f, 0.2f), Place(DoorAt + new Vector3(2f, 0f, 0f), false));
			ulong floor = NavmeshSources.SourceHash(MeshShape, 0, Vector3.zero, Place(DoorAt, false), 1234, 0);
			ulong one = NavmeshSources.Combine(NavmeshSources.Combine(NavmeshSources.Combine(0UL, door), wall), floor);
			ulong other = NavmeshSources.Combine(NavmeshSources.Combine(NavmeshSources.Combine(0UL, floor), door), wall);
			Assert.Equal(one, other);
		}

		/// <summary>
		/// Checks that two sources the same don't cancel each other out
		/// </summary>
		[Fact]
		public void CountsASourceTwice()
		{
			ulong door = Box(LeafSize, Place(DoorAt, false));
			ulong once = NavmeshSources.Combine(0UL, door);
			ulong twice = NavmeshSources.Combine(once, door);
			Assert.NotEqual(once, twice);
			Assert.NotEqual(0UL, twice);
		}

		/// <summary>
		/// Checks that a door swung back to a place off by a fraction of a millimeter hashes the same, and one swung
		/// open a quarter turn doesn't
		/// </summary>
		[Fact]
		public void TellsADoorSwung()
		{
			ulong shut = Box(LeafSize, Place(DoorAt, false));
			Assert.Equal(shut, Box(LeafSize, Place(DoorAt + new Vector3(0.0001f, 0f, 0f), false)));
			Assert.NotEqual(shut, Box(LeafSize, Place(DoorAt, true)));
			Assert.NotEqual(shut, Box(LeafSize, Place(DoorAt + new Vector3(0.01f, 0f, 0f), false)));
		}

		/// <summary>
		/// Checks that a source's shape, area, size, mesh and its mesh's rebuilds each change the hash
		/// </summary>
		[Fact]
		public void TellsEachPartApart()
		{
			Matrix4x4 place = Place(DoorAt, false);
			ulong mesh = NavmeshSources.SourceHash(MeshShape, 0, Vector3.zero, place, 1234, 0);
			Assert.NotEqual(mesh, NavmeshSources.SourceHash(MeshShape, 4, Vector3.zero, place, 1234, 0));
			Assert.NotEqual(mesh, NavmeshSources.SourceHash(MeshShape, 0, Vector3.zero, place, 1235, 0));
			Assert.NotEqual(mesh, NavmeshSources.SourceHash(MeshShape, 0, Vector3.zero, place, 1234, 1));
			Assert.NotEqual(mesh, NavmeshSources.SourceHash(BoxShape, 0, Vector3.zero, place, 1234, 0));
			Assert.NotEqual(Box(LeafSize, place), Box(LeafSize + new Vector3(0.1f, 0f, 0f), place));
		}

		/// <summary>
		/// Checks the words for what changed between two builds - nothing for the same sources, and anything but the
		/// ground and the doors' leaves first, then the doors' leaves, then the ground
		/// </summary>
		[Fact]
		public void SaysWhatChanged()
		{
			ulong wall = Box(new Vector3(2f, 2f, 0.2f), Place(DoorAt + new Vector3(2f, 0f, 0f), false));
			ulong shut = Box(LeafSize, Place(DoorAt, false));
			ulong open = Box(LeafSize, Place(DoorAt, true));
			ulong ground = NavmeshSources.SourceHash(MeshShape, 0, Vector3.zero, Place(DoorAt, false), 1234, 1);
			ulong dug = NavmeshSources.SourceHash(MeshShape, 0, Vector3.zero, Place(DoorAt, false), 1234, 2);
			NavmeshSources.Hashes was = Build(wall, shut, ground);
			Assert.Null(NavmeshSources.WhatChanged(was, Build(wall, shut, ground)));
			Assert.Equal("a door swung", NavmeshSources.WhatChanged(was, Build(wall, open, ground)));
			Assert.Equal("the ground changed", NavmeshSources.WhatChanged(was, Build(wall, shut, dug)));
			Assert.Equal("something else changed", NavmeshSources.WhatChanged(was, Build(0UL, open, dug)));
		}

		/// <summary>
		/// Hashes a build of a wall or other piece, a door's leaf and the ground the way NavmeshSources.Note does
		/// </summary>
		/// <param name="piece">The piece's hash, or 0 for none</param>
		/// <param name="door">The door's leaf's hash</param>
		/// <param name="ground">The ground's hash</param>
		/// <returns>The build hashed</returns>
		private static NavmeshSources.Hashes Build(ulong piece, ulong door, ulong ground)
		{
			NavmeshSources.Hashes hashes = new NavmeshSources.Hashes();
			hashes.All = NavmeshSources.Combine(NavmeshSources.Combine(NavmeshSources.Combine(0UL, piece), door), ground);
			hashes.Doors = door;
			hashes.Ground = ground;
			return(hashes);
		}
	}
}
