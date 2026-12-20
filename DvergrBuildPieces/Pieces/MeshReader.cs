using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Reads a mesh the game keeps only on the graphics card, like the 67° walls', back from its buffers there - its
	/// vertices, normals, tangents, texture coordinates, colors and triangles
	/// </summary>
	internal static class MeshReader
	{
		/// <summary>
		/// What was read of a mesh - its tangents, texture coordinates and colors when it has them, and each part's
		/// triangles numbered from the first vertex
		/// </summary>
		internal class Read
		{
			public Vector3[] Positions;
			public Vector3[] Normals;
			public Vector4[] Tangents;
			public Vector2[] Uvs;
			public Color32[] Colors;
			public int[][] Parts;
		}

		/// <summary>
		/// Reads a mesh from the graphics card
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <returns>What was read, or null without a screen to draw on, like on a dedicated server, or when it couldn't be
		/// read or what was read doesn't hold together</returns>
		public static Read From(Mesh mesh)
		{
			if (mesh == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				return(null);
			}
			try
			{
				Read read = Fetch(mesh);
				if (read == null || !Sound(read, mesh.bounds))
				{
					Plugin.Log.LogWarning("Couldn't read the mesh " + mesh.name + " from the graphics card - it keeps the game's look");
					return(null);
				}
				return(read);
			}
			catch (Exception e)
			{
				Plugin.Log.LogWarning("Couldn't read the mesh " + mesh.name + " from the graphics card - " + e.Message);
				return(null);
			}
		}

		/// <summary>
		/// Fetches a mesh's vertex and index buffers and unpacks them
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <returns>What was read, or null when it has no positions or normals, or a part that isn't triangles</returns>
		private static Read Fetch(Mesh mesh)
		{
			int count = mesh.vertexCount;
			if (count == 0 || !Find(mesh, VertexAttribute.Position, out VertexAttributeDescriptor position) || position.dimension < 3 || !Find(mesh, VertexAttribute.Normal, out VertexAttributeDescriptor normal) || normal.dimension < 3)
			{
				return(null);
			}
			Dictionary<int, byte[]> streams = new Dictionary<int, byte[]>();
			Read read = new Read();
			read.Positions = Vectors(mesh, position, count, streams);
			read.Normals = Vectors(mesh, normal, count, streams);
			if (Find(mesh, VertexAttribute.Tangent, out VertexAttributeDescriptor tangent) && tangent.dimension >= 4)
			{
				float[][] values = Floats(mesh, tangent, 4, count, streams);
				read.Tangents = Array.ConvertAll(values, (float[] value) => new Vector4(value[0], value[1], value[2], value[3]));
			}
			if (Find(mesh, VertexAttribute.TexCoord0, out VertexAttributeDescriptor uv) && uv.dimension >= 2)
			{
				float[][] values = Floats(mesh, uv, 2, count, streams);
				read.Uvs = Array.ConvertAll(values, (float[] value) => new Vector2(value[0], value[1]));
			}
			if (Find(mesh, VertexAttribute.Color, out VertexAttributeDescriptor color) && color.dimension >= 4)
			{
				read.Colors = Colors(mesh, color, count, streams);
			}
			byte[] indices;
			int indexSize;
			using (GraphicsBuffer buffer = mesh.GetIndexBuffer())
			{
				indexSize = buffer.stride;
				indices = new byte[buffer.count * buffer.stride];
				buffer.GetData(indices);
			}
			read.Parts = new int[mesh.subMeshCount][];
			for (int part = 0; part < mesh.subMeshCount; part++)
			{
				SubMeshDescriptor descriptor = mesh.GetSubMesh(part);
				if (descriptor.topology != MeshTopology.Triangles)
				{
					return(null);
				}
				int[] triangles = new int[descriptor.indexCount];
				for (int i = 0; i < triangles.Length; i++)
				{
					int at = (descriptor.indexStart + i) * indexSize;
					int index = ((indexSize == 2) ? BitConverter.ToUInt16(indices, at) : (int)BitConverter.ToUInt32(indices, at));
					triangles[i] = index + descriptor.baseVertex;
				}
				read.Parts[part] = triangles;
			}
			return(read);
		}

		/// <summary>
		/// Finds how a mesh holds one of its vertices' attributes
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <param name="attribute">The attribute</param>
		/// <param name="found">Set to how it's held</param>
		/// <returns>True when the mesh has it</returns>
		private static bool Find(Mesh mesh, VertexAttribute attribute, out VertexAttributeDescriptor found)
		{
			foreach (VertexAttributeDescriptor descriptor in mesh.GetVertexAttributes())
			{
				if (descriptor.attribute == attribute)
				{
					found = descriptor;
					return(true);
				}
			}
			found = default(VertexAttributeDescriptor);
			return(false);
		}

		/// <summary>
		/// Gets the bytes of one of a mesh's vertex buffers, fetching it the first time
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <param name="stream">The buffer</param>
		/// <param name="streams">The buffers fetched so far</param>
		/// <returns>The buffer's bytes</returns>
		private static byte[] Stream(Mesh mesh, int stream, Dictionary<int, byte[]> streams)
		{
			if (!streams.TryGetValue(stream, out byte[] data))
			{
				using (GraphicsBuffer buffer = mesh.GetVertexBuffer(stream))
				{
					data = new byte[buffer.count * buffer.stride];
					buffer.GetData(data);
				}
				streams[stream] = data;
			}
			return(data);
		}

		/// <summary>
		/// Unpacks an attribute of three or more parts for each vertex, keeping the first three
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <param name="descriptor">How the attribute is held</param>
		/// <param name="count">How many vertices there are</param>
		/// <param name="streams">The buffers fetched so far</param>
		/// <returns>Each vertex's value</returns>
		private static Vector3[] Vectors(Mesh mesh, VertexAttributeDescriptor descriptor, int count, Dictionary<int, byte[]> streams)
		{
			byte[] data = Stream(mesh, descriptor.stream, streams);
			int stride = mesh.GetVertexBufferStride(descriptor.stream);
			int offset = mesh.GetVertexAttributeOffset(descriptor.attribute);
			int size = FormatSize(descriptor.format);
			Vector3[] values = new Vector3[count];
			for (int i = 0; i < count; i++)
			{
				int at = i * stride + offset;
				values[i] = new Vector3(Component(data, at, descriptor.format), Component(data, at + size, descriptor.format), Component(data, at + size * 2, descriptor.format));
			}
			return(values);
		}

		/// <summary>
		/// Unpacks the first parts of an attribute for each vertex
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <param name="descriptor">How the attribute is held</param>
		/// <param name="parts">How many of its parts to unpack</param>
		/// <param name="count">How many vertices there are</param>
		/// <param name="streams">The buffers fetched so far</param>
		/// <returns>Each vertex's parts</returns>
		private static float[][] Floats(Mesh mesh, VertexAttributeDescriptor descriptor, int parts, int count, Dictionary<int, byte[]> streams)
		{
			byte[] data = Stream(mesh, descriptor.stream, streams);
			int stride = mesh.GetVertexBufferStride(descriptor.stream);
			int offset = mesh.GetVertexAttributeOffset(descriptor.attribute);
			int size = FormatSize(descriptor.format);
			float[][] values = new float[count][];
			for (int i = 0; i < count; i++)
			{
				int at = i * stride + offset;
				values[i] = new float[parts];
				for (int part = 0; part < parts; part++)
				{
					values[i][part] = Component(data, at + size * part, descriptor.format);
				}
			}
			return(values);
		}

		/// <summary>
		/// Unpacks each vertex's color
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <param name="descriptor">How the colors are held</param>
		/// <param name="count">How many vertices there are</param>
		/// <param name="streams">The buffers fetched so far</param>
		/// <returns>Each vertex's color</returns>
		private static Color32[] Colors(Mesh mesh, VertexAttributeDescriptor descriptor, int count, Dictionary<int, byte[]> streams)
		{
			byte[] data = Stream(mesh, descriptor.stream, streams);
			int stride = mesh.GetVertexBufferStride(descriptor.stream);
			int offset = mesh.GetVertexAttributeOffset(descriptor.attribute);
			int size = FormatSize(descriptor.format);
			Color32[] colors = new Color32[count];
			for (int i = 0; i < count; i++)
			{
				int at = i * stride + offset;
				Color color = new Color(Component(data, at, descriptor.format), Component(data, at + size, descriptor.format), Component(data, at + size * 2, descriptor.format), Component(data, at + size * 3, descriptor.format));
				colors[i] = color;
			}
			return(colors);
		}

		/// <summary>
		/// How many bytes one part of an attribute takes
		/// </summary>
		/// <param name="format">How it's held</param>
		/// <returns>Its size in bytes</returns>
		internal static int FormatSize(VertexAttributeFormat format)
		{
			switch (format)
			{
				case VertexAttributeFormat.Float16:
				case VertexAttributeFormat.UNorm16:
				case VertexAttributeFormat.SNorm16:
				case VertexAttributeFormat.UInt16:
				case VertexAttributeFormat.SInt16:
					return(2);
				case VertexAttributeFormat.UNorm8:
				case VertexAttributeFormat.SNorm8:
				case VertexAttributeFormat.UInt8:
				case VertexAttributeFormat.SInt8:
					return(1);
				default:
					return(4);
			}
		}

		/// <summary>
		/// Reads one part of an attribute
		/// </summary>
		/// <param name="data">The buffer's bytes</param>
		/// <param name="at">Where the part starts</param>
		/// <param name="format">How it's held</param>
		/// <returns>Its value</returns>
		internal static float Component(byte[] data, int at, VertexAttributeFormat format)
		{
			switch (format)
			{
				case VertexAttributeFormat.Float16:
					return(HalfToFloat(BitConverter.ToUInt16(data, at)));
				case VertexAttributeFormat.UNorm16:
					return(BitConverter.ToUInt16(data, at) / 65535f);
				case VertexAttributeFormat.SNorm16:
					return(Mathf.Max(BitConverter.ToInt16(data, at) / 32767f, -1f));
				case VertexAttributeFormat.UNorm8:
					return(data[at] / 255f);
				case VertexAttributeFormat.SNorm8:
					return(Mathf.Max((sbyte)data[at] / 127f, -1f));
				case VertexAttributeFormat.UInt8:
					return(data[at]);
				case VertexAttributeFormat.SInt8:
					return((sbyte)data[at]);
				case VertexAttributeFormat.UInt16:
					return(BitConverter.ToUInt16(data, at));
				case VertexAttributeFormat.SInt16:
					return(BitConverter.ToInt16(data, at));
				case VertexAttributeFormat.UInt32:
					return(BitConverter.ToUInt32(data, at));
				case VertexAttributeFormat.SInt32:
					return(BitConverter.ToInt32(data, at));
				default:
					return(BitConverter.ToSingle(data, at));
			}
		}

		/// <summary>
		/// Turns a 16-bit float into a float
		/// </summary>
		/// <param name="half">The 16-bit float's bits</param>
		/// <returns>Its value</returns>
		internal static float HalfToFloat(ushort half)
		{
			int sign = ((half & 0x8000) != 0) ? -1 : 1;
			int exponent = (half >> 10) & 0x1F;
			int mantissa = half & 0x3FF;
			if (exponent == 0)
			{
				return(sign * mantissa * Mathf.Pow(2f, -24f));
			}
			if (exponent == 31)
			{
				return((mantissa == 0) ? sign * float.PositiveInfinity : float.NaN);
			}
			return(sign * (1f + mantissa / 1024f) * Mathf.Pow(2f, exponent - 15));
		}

		/// <summary>
		/// Whether what was read holds together - the vertices inside the mesh's bounds, its normals of length one and its
		/// triangles on its vertices - so a buffer that came back empty or laid out otherwise isn't used
		/// </summary>
		/// <param name="read">What was read</param>
		/// <param name="bounds">The mesh's bounds, which the game keeps for meshes it can't read</param>
		/// <returns>True when it holds together</returns>
		internal static bool Sound(Read read, Bounds bounds)
		{
			float room = Mathf.Max(0.01f, bounds.size.magnitude * 0.01f);
			Vector3 min = bounds.center - bounds.extents - Vector3.one * room;
			Vector3 max = bounds.center + bounds.extents + Vector3.one * room;
			bool spread = false;
			for (int i = 0; i < read.Positions.Length; i++)
			{
				Vector3 position = read.Positions[i];
				if (position.x < min.x || position.y < min.y || position.z < min.z || position.x > max.x || position.y > max.y || position.z > max.z)
				{
					return(false);
				}
				if (Mathf.Abs(read.Normals[i].magnitude - 1f) > 0.1f)
				{
					return(false);
				}
				if (i > 0 && read.Positions[i] != read.Positions[0])
				{
					spread = true;
				}
			}
			if (!spread)
			{
				return(false);
			}
			foreach (int[] part in read.Parts)
			{
				foreach (int index in part)
				{
					if (index < 0 || index >= read.Positions.Length)
					{
						return(false);
					}
				}
			}
			return(true);
		}
	}
}
