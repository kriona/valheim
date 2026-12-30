using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The gold band around the brim of a Deep North mage's hat, which the hat's texture has no room for - its brim shares
	/// its pixels with the rest of the hat. It's a thin strip over the brim's edge, above and below, that bends with the
	/// hat's own bones
	/// </summary>
	internal static class DvergrHatBrim
	{
		/// <summary>
		/// The Dvergr's bones the hat bends with
		/// </summary>
		internal static readonly string[] BoneNames = { "head", "hat1", "l.brow", "r.brow" };

		/// <summary>
		/// How far above the fire mage's brim the ice mage's is, in millimeters
		/// </summary>
		private const int IceRise = 12;

		/// <summary>
		/// The points around the fire mage's brim, from the back, in millimeters from the Dvergr's root as it stands at
		/// rest - its edge, then the band's end on top of the brim, then its end under it, each as x, y and z
		/// </summary>
		private static readonly int[][] FirePoints =
		{
			new[] { 0, 1267, -260, 0, 1296, -238, 0, 1273, -237 },
			new[] { 86, 1271, -215, 71, 1303, -204, 72, 1277, -197 },
			new[] { 183, 1308, -119, 163, 1337, -116, 161, 1310, -110 },
			new[] { 175, 1383, 58, 165, 1415, 42, 152, 1382, 57 },
			new[] { 155, 1448, 177, 132, 1467, 155, 135, 1439, 169 },
			new[] { 96, 1451, 253, 77, 1465, 224, 83, 1442, 235 },
			new[] { 0, 1454, 285, 0, 1467, 249, 0, 1444, 263 },
			new[] { -96, 1451, 253, -77, 1465, 224, -83, 1442, 235 },
			new[] { -155, 1448, 177, -132, 1467, 155, -135, 1439, 168 },
			new[] { -185, 1387, 73, -171, 1415, 54, -164, 1391, 78 },
			new[] { -156, 1377, 53, -161, 1410, 35, -140, 1387, 42 },
			new[] { -189, 1368, 51, -176, 1398, 37, -171, 1363, 38 },
			new[] { -183, 1308, -119, -162, 1338, -116, -161, 1310, -110 },
			new[] { -86, 1271, -215, -71, 1303, -204, -72, 1277, -198 }
		};

		/// <summary>
		/// The points around the support mage's brim, the same way
		/// </summary>
		private static readonly int[][] SupportPoints =
		{
			new[] { 1, 1177, -262, 1, 1212, -248, 1, 1184, -239 },
			new[] { 119, 1181, -213, 109, 1216, -205, 107, 1188, -194 },
			new[] { 253, 1223, -106, 233, 1254, -105, 231, 1225, -97 },
			new[] { 242, 1306, 90, 224, 1335, 74, 219, 1304, 88 },
			new[] { 214, 1377, 221, 194, 1401, 201, 194, 1370, 212 },
			new[] { 133, 1381, 306, 118, 1402, 279, 121, 1373, 287 },
			new[] { 1, 1384, 341, 1, 1405, 310, 1, 1375, 319 },
			new[] { -130, 1381, 306, -115, 1402, 279, -119, 1373, 287 },
			new[] { -211, 1377, 222, -192, 1401, 200, -192, 1369, 211 },
			new[] { -254, 1310, 106, -236, 1338, 90, -233, 1314, 112 },
			new[] { -214, 1299, 84, -216, 1333, 67, -198, 1309, 72 },
			new[] { -259, 1289, 82, -242, 1317, 70, -241, 1284, 68 },
			new[] { -250, 1223, -106, -230, 1254, -105, -229, 1225, -96 },
			new[] { -116, 1181, -213, -106, 1217, -205, -104, 1188, -194 }
		};

		/// <summary>
		/// How much each of BoneNames moves each point of a brim, out of about 100 - the same on all three hats
		/// </summary>
		private static readonly int[][] Weights =
		{
			new[] { 78, 22, 0, 0 }, new[] { 77, 23, 0, 0 }, new[] { 73, 26, 0, 2 }, new[] { 56, 28, 2, 14 }, new[] { 18, 21, 8, 53 },
			new[] { 10, 15, 16, 59 }, new[] { 9, 14, 46, 30 }, new[] { 9, 15, 63, 13 }, new[] { 16, 21, 56, 7 }, new[] { 37, 31, 30, 2 },
			new[] { 45, 34, 19, 1 }, new[] { 53, 32, 15, 0 }, new[] { 70, 25, 4, 0 }, new[] { 76, 23, 0, 0 }
		};

		/// <summary>
		/// The band's mesh for each kind of mage, and its material, made the first time each is worn
		/// </summary>
		private static readonly Dictionary<int, Mesh> Meshes = new Dictionary<int, Mesh>();
		private static Material gold;

		/// <summary>
		/// Puts the band on a mage's hat
		/// </summary>
		/// <param name="suit">The mage's suit, on the Dvergr</param>
		/// <param name="kind">The kind of mage (see PCDvergrMage.Key)</param>
		/// <param name="bones">The Dvergr's bones, in BoneNames' order</param>
		/// <param name="binds">What turns a place from the Dvergr's root into one from each bone, as it stands at rest</param>
		public static void Put(GameObject suit, int kind, Transform[] bones, Matrix4x4[] binds)
		{
			SkinnedMeshRenderer hat = suit.GetComponentInChildren<SkinnedMeshRenderer>(true);
			if (hat == null)
			{
				return;
			}
			if (!Meshes.TryGetValue(kind, out Mesh mesh) || mesh == null)
			{
				mesh = MakeMesh(kind, binds);
				Meshes[kind] = mesh;
			}
			GameObject band = new GameObject("PCDvergrHatBrim");
			band.layer = hat.gameObject.layer;
			band.transform.SetParent(suit.transform, false);
			SkinnedMeshRenderer renderer = band.AddComponent<SkinnedMeshRenderer>();
			renderer.sharedMesh = mesh;
			renderer.bones = bones;
			renderer.rootBone = hat.rootBone;
			renderer.localBounds = hat.localBounds;
			renderer.shadowCastingMode = hat.shadowCastingMode;
			renderer.sharedMaterial = GoldFrom(hat.sharedMaterial);
		}

		/// <summary>
		/// Gets the band's material, made from the suit's the first time
		/// </summary>
		/// <param name="suit">The suit's material</param>
		/// <returns>The material</returns>
		private static Material GoldFrom(Material suit)
		{
			if (gold == null)
			{
				Texture2D plain = new Texture2D(1, 1, TextureFormat.RGBA32, false);
				plain.SetPixel(0, 0, DvergrDyes.Shaded(DvergrDyes.Gold, DvergrDyes.EdgeGlow));
				plain.Apply(false, true);
				gold = new Material(suit);
				gold.name = "PCDvergrHatBrim_mat";
				gold.SetTexture(DvergrTraderDress.MainTexture, plain);
				gold.SetTexture("_BumpMap", null);
			}
			return(gold);
		}

		/// <summary>
		/// Makes the band's mesh for a kind of mage
		/// </summary>
		/// <param name="kind">The kind</param>
		/// <param name="binds">What turns a place from the Dvergr's root into one from each bone</param>
		/// <returns>The mesh</returns>
		private static Mesh MakeMesh(int kind, Matrix4x4[] binds)
		{
			Band band = Shape(kind);
			Mesh mesh = new Mesh();
			mesh.name = "PCDvergrHatBrim" + kind;
			mesh.vertices = band.Vertices;
			mesh.uv = new Vector2[band.Vertices.Length];
			mesh.triangles = band.Triangles;
			mesh.boneWeights = System.Array.ConvertAll(band.Points, WeightsAt);
			mesh.bindposes = binds;
			mesh.RecalculateNormals();
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();
			return(mesh);
		}

		/// <summary>
		/// The shape of a band
		/// </summary>
		internal struct Band
		{
			/// <summary>
			/// Its vertices, in meters from the Dvergr's root, and the point around the brim each is by
			/// </summary>
			public Vector3[] Vertices;
			public int[] Points;

			/// <summary>
			/// Its triangles, three vertices each, clockwise as seen from outside the hat
			/// </summary>
			public int[] Triangles;
		}

		/// <summary>
		/// Works out the shape of the band for a kind of mage - a strip over the brim's edge and one under it, each side
		/// with its own vertices so the edges stay crisp
		/// </summary>
		/// <param name="kind">The kind (see PCDvergrMage.Key)</param>
		/// <returns>The shape</returns>
		internal static Band Shape(int kind)
		{
			int[][] points = ((kind == PCDvergrMage.Support) ? SupportPoints : FirePoints);
			float rise = ((kind == PCDvergrMage.Ice) ? IceRise : 0f);
			List<Vector3> vertices = new List<Vector3>();
			List<int> by = new List<int>();
			List<int> triangles = new List<int>();
			for (int end = 1; end <= 2; end++)
			{
				for (int i = 0; i < points.Length; i++)
				{
					int first = vertices.Count;
					foreach (int point in new[] { i, (i + 1) % points.Length })
					{
						vertices.Add(PlaceOf(points[point], 0, rise));
						vertices.Add(PlaceOf(points[point], end, rise));
						by.Add(point);
						by.Add(point);
					}
					triangles.AddRange((end == 1) ? new[] { first, first + 1, first + 2, first + 2, first + 1, first + 3 } : new[] { first, first + 2, first + 1, first + 2, first + 3, first + 1 });
				}
			}
			return(new Band { Vertices = vertices.ToArray(), Points = by.ToArray(), Triangles = triangles.ToArray() });
		}

		/// <summary>
		/// Reads one of the three places at a point around the brim
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="which">0 for the edge, 1 for the end on top, 2 for the end under it</param>
		/// <param name="rise">How far to raise it, in millimeters</param>
		/// <returns>The place, in meters</returns>
		private static Vector3 PlaceOf(int[] point, int which, float rise)
		{
			return(new Vector3(point[which * 3], point[which * 3 + 1] + rise, point[which * 3 + 2]) / 1000f);
		}

		/// <summary>
		/// Gets how much each bone moves a point around the brim, the most first, since the game's lower quality settings
		/// leave out the last ones
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The weights, adding up to 1</returns>
		internal static BoneWeight WeightsAt(int point)
		{
			int[] weights = Weights[point];
			int[] order = { 0, 1, 2, 3 };
			System.Array.Sort(order, (int one, int other) => weights[other].CompareTo(weights[one]));
			float total = weights[0] + weights[1] + weights[2] + weights[3];
			return(new BoneWeight
			{
				boneIndex0 = order[0], weight0 = weights[order[0]] / total,
				boneIndex1 = order[1], weight1 = weights[order[1]] / total,
				boneIndex2 = order[2], weight2 = weights[order[2]] / total,
				boneIndex3 = order[3], weight3 = weights[order[3]] / total
			});
		}
	}
}
