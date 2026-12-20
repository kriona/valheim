using System;
using UnityEngine;
using UnityEngine.Rendering;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests of how a mesh read back from the graphics card is unpacked and checked
	/// </summary>
	public class MeshReaderTests
	{
		/// <summary>
		/// Checks that 16-bit floats turn into the floats they hold
		/// </summary>
		[Fact]
		public void TurnsHalvesIntoFloats()
		{
			Assert.Equal(1f, MeshReader.HalfToFloat(0x3C00));
			Assert.Equal(-2f, MeshReader.HalfToFloat(0xC000));
			Assert.Equal(0.5f, MeshReader.HalfToFloat(0x3800));
			Assert.Equal(0f, MeshReader.HalfToFloat(0x0000));
			Assert.Equal(65504f, MeshReader.HalfToFloat(0x7BFF));
		}

		/// <summary>
		/// Checks that each way an attribute can be held is read as its value, and takes its own size
		/// </summary>
		[Fact]
		public void ReadsEachFormat()
		{
			byte[] data = new byte[8];
			BitConverter.GetBytes(1.25f).CopyTo(data, 0);
			Assert.Equal(1.25f, MeshReader.Component(data, 0, VertexAttributeFormat.Float32));
			BitConverter.GetBytes((ushort)0x3C00).CopyTo(data, 0);
			Assert.Equal(1f, MeshReader.Component(data, 0, VertexAttributeFormat.Float16));
			data[0] = 255;
			Assert.Equal(1f, MeshReader.Component(data, 0, VertexAttributeFormat.UNorm8));
			data[0] = 0x81;
			Assert.Equal(-1f, MeshReader.Component(data, 0, VertexAttributeFormat.SNorm8));
			BitConverter.GetBytes((short)-32767).CopyTo(data, 0);
			Assert.Equal(-1f, MeshReader.Component(data, 0, VertexAttributeFormat.SNorm16));
			Assert.Equal(4, MeshReader.FormatSize(VertexAttributeFormat.Float32));
			Assert.Equal(2, MeshReader.FormatSize(VertexAttributeFormat.Float16));
			Assert.Equal(1, MeshReader.FormatSize(VertexAttributeFormat.SNorm8));
		}

		/// <summary>
		/// A triangle read from a mesh, inside bounds from -1 to 1 each way
		/// </summary>
		/// <returns>What was read</returns>
		private static MeshReader.Read Triangle()
		{
			return(new MeshReader.Read
			{
				Positions = new Vector3[] { new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f) },
				Normals = new Vector3[] { Vector3.forward, Vector3.forward, Vector3.forward },
				Parts = new int[][] { new int[] { 0, 1, 2 } }
			});
		}

		/// <summary>
		/// Checks that what was read is used only when it holds together
		/// </summary>
		[Fact]
		public void UsesOnlyWhatHoldsTogether()
		{
			Bounds bounds = new Bounds(Vector3.zero, new Vector3(2f, 2f, 2f));
			Assert.True(MeshReader.Sound(Triangle(), bounds));
			MeshReader.Read outside = Triangle();
			outside.Positions[0] = new Vector3(5f, 0f, 0f);
			Assert.False(MeshReader.Sound(outside, bounds));
			MeshReader.Read empty = Triangle();
			empty.Positions = new Vector3[3];
			empty.Normals = new Vector3[] { Vector3.forward, Vector3.forward, Vector3.forward };
			Assert.False(MeshReader.Sound(empty, bounds));
			MeshReader.Read flatNormals = Triangle();
			flatNormals.Normals[1] = Vector3.zero;
			Assert.False(MeshReader.Sound(flatNormals, bounds));
			MeshReader.Read badIndex = Triangle();
			badIndex.Parts[0][2] = 3;
			Assert.False(MeshReader.Sound(badIndex, bounds));
		}
	}
}
