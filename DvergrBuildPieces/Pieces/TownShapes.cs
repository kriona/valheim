using System;
using System.Collections.Generic;
using UnityEngine;
using Vertex = DvergrBuildPieces.MeshSlice.Vertex;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The shapes of the Dvergr Town walls, poles, beams and roof crosses, each made from the boards and studded metal
	/// band of the Dvergr towns' 2x2 wall and the post of their 2 m pole (see TownWood, which shows them)
	/// </summary>
	/// <remarks>
	/// Everything here is lists of triangles, three corners each. The wall and pole are measured from their middles, so
	/// each runs from -1 to 1 in height, and the shapes are in the space of the game's piece they're shown on
	/// </remarks>
	internal static class TownShapes
	{
		/// <summary>
		/// How many boards the wall has, how far apart they are, and how wide and thick the pole is drawn, in meters
		/// </summary>
		internal const int BoardCount = 5;
		internal const float BoardPitch = 0.405f;
		private const float PostSize = 0.41f;

		/// <summary>
		/// How small a part of the wood is, in meters, when it's a plug behind one of the band's studs, which would show
		/// once the band is moved
		/// </summary>
		private const float PlugSize = 0.3f;

		/// <summary>
		/// Where a shortened wall's or pole's two parts meet, from its middle, which the band goes over
		/// </summary>
		internal const float Seam = 0.1f;

		/// <summary>
		/// How far the wall's band moves on a half wall from where it is on the full wall, both measured from the walls'
		/// middles, how far the broken look's does, and where the pole's band is, in meters
		/// </summary>
		private const float HalfBandShift = -0.175f;
		private const float BrokenHalfBandShift = -0.13f;
		private const float PoleBand = 0.279f;

		/// <summary>
		/// How tall and thick an angled wall's diagonal is, thick enough that the boards' band ends behind it, and how thick
		/// a slanted beam is, in meters
		/// </summary>
		private const float SlantHeight = 0.6f;
		private const float DiagonalDepth = 0.78f;
		private const float BeamSize = 0.4f;

		/// <summary>
		/// The longest a pole is stretched to, in meters - a longer one is two poles end to end - and how much of each
		/// pole's height is kept from its middle to where they meet, leaving out their rounded ends
		/// </summary>
		private const float LongestStretch = 3f;
		private const float JoinAt = 0.9f;

		/// <summary>
		/// How far apart a roof cross' two beams are in depth, in meters, so their faces don't flicker where they cross
		/// </summary>
		private const float CrossGap = 0.01f;

		/// <summary>
		/// How many times larger than where a roof cross' beams overlap the metal over it is, so its rims lie just past it,
		/// and how many times as deep the band along the second beam is as the first's, so only its rims show
		/// </summary>
		private const float JointReach = 1.12f;
		private const float SecondBandDepth = 0.98f;

		/// <summary>
		/// How much lower every other board of a curved wall is, in meters, and how much shorter, so the tops of boards
		/// overlapping near the pole don't flicker
		/// </summary>
		private const float StaggerDrop = 0.004f;
		private const float StaggerScale = 0.996f;

		/// <summary>
		/// Triangles of wood and of metal
		/// </summary>
		internal class Soup
		{
			public readonly List<Vertex> Wood = new List<Vertex>();
			public readonly List<Vertex> Metal = new List<Vertex>();

			/// <summary>
			/// Adds another's triangles
			/// </summary>
			/// <param name="other">The other</param>
			public void Add(Soup other)
			{
				Wood.AddRange(other.Wood);
				Metal.AddRange(other.Metal);
			}
		}

		/// <summary>
		/// One look of the wall and pole at one level of detail - the whole wall, each of its boards with its part of the
		/// band, moved to the middle, the pole, and whether it's the broken look
		/// </summary>
		internal class Source
		{
			public readonly Soup Wall = new Soup();
			public readonly Soup[] Boards = new Soup[BoardCount];
			public readonly Soup Pole = new Soup();
			public readonly bool Broken;

			/// <summary>
			/// Takes a wall and a pole apart
			/// </summary>
			/// <param name="wall">The wall's triangles, from its middle</param>
			/// <param name="pole">The pole's triangles, from its middle</param>
			/// <param name="broken">Whether it's the broken look</param>
			public Source(Soup wall, Soup pole, bool broken)
			{
				Broken = broken;
				for (int i = 0; i < BoardCount; i++)
				{
					Boards[i] = new Soup();
				}
				foreach (List<Vertex> part in Parts(wall.Wood))
				{
					if (!IsPlug(part))
					{
						Wall.Wood.AddRange(part);
						Boards[BoardAt(part)].Wood.AddRange(part);
					}
				}
				foreach (List<Vertex> part in Parts(wall.Metal))
				{
					Wall.Metal.AddRange(part);
					Boards[BoardAt(part)].Metal.AddRange(part);
				}
				for (int i = 0; i < BoardCount; i++)
				{
					Boards[i] = Place(Boards[i], Vector3.one, 0f, 0f, new Vector3(-BoardMiddle(i), 0f, 0f));
				}
				foreach (List<Vertex> part in Parts(pole.Wood))
				{
					if (!IsPlug(part))
					{
						Pole.Wood.AddRange(part);
					}
				}
				Pole.Metal.AddRange(pole.Metal);
			}
		}

		/// <summary>
		/// A shape a Dvergr Town piece has - its name, how it's made, whether it's thicker than the game's piece, whose
		/// colliders are thickened to match (see TownWood), and whether it's a wall with a flat top, whose snow is
		/// </summary>
		internal class Shape
		{
			public string Name;
			public Func<Source, Soup> Make;
			public bool Thick;
			public bool FlatTop;
		}

		/// <summary>
		/// The shapes, by the game's piece they're shown on
		/// </summary>
		private static readonly Dictionary<string, Shape> shapes = new Dictionary<string, Shape>
		{
			{ "wood_wall_half", new Shape { Name = "half", Make = source => HalfOf(source.Wall, source.Broken), Thick = true, FlatTop = true } },
			{ "wood_wall_quarter", new Shape { Name = "quarter", Make = Quarter, Thick = true, FlatTop = true } },
			{ "wood_wall_roof_a", Sloped("sloped 26", 1f, 0f, false) },
			{ "wood_wall_roof_45", Sloped("sloped 45", 2f, 0f, false) },
			{ "wood_wall_roof_67_a", Sloped("sloped 67", 4f, 0f, false) },
			{ "wood_wall_roof_upsidedown", Sloped("inverted 26", 1f, 0.25f, true) },
			{ "wood_wall_roof_45_upsidedown", Sloped("inverted 45", 2f, 0.25f, true) },
			{ "wood_wall_roof_67_upsidedown", Sloped("inverted 67", 4f, -4f, true) },
			{ "wood_pole", new Shape { Name = "pole", Make = ShortPole } },
			{ "wood_beam_1", new Shape { Name = "beam 1", Make = source => Beam(source, 1f, BeamSize, 0f, 0f) } },
			{ "wood_beam", new Shape { Name = "beam 2", Make = source => Beam(source, 2f, BeamSize, 0f, 0f) } },
			{ "wood_beam_26", new Shape { Name = "beam 26", Make = source => Slant(source, 1f, 0.5f) } },
			{ "wood_beam_45", new Shape { Name = "beam 45", Make = source => Slant(source, 2f, 0f) } },
			{ "wood_beam_67", new Shape { Name = "beam 67", Make = source => Slant(source, 4f, 2f) } },
			{ "wood_wall_roof_top", new Shape { Name = "cross 26", Make = source => Cross(source, 1f, 2.52f), Thick = true } },
			{ "wood_wall_roof_top_45", new Shape { Name = "cross 45", Make = source => Cross(source, 2f, 2.96f), Thick = true } },
			{ "wood_wall_roof_top_67", new Shape { Name = "cross 67", Make = source => Cross(source, 4f, 4.57f), Thick = true } }
		};

		/// <summary>
		/// The beam the shorter curved beam's two 1 m beams are bent from, which are stretched to twice their length (see
		/// CurvedBeam.Stretch)
		/// </summary>
		internal static readonly Shape JoinedBeam = new Shape
		{
			Name = "beam joined",
			Make = source => Place(Beam(source, 2f, BeamSize, 0f, 0f), new Vector3(0.5f, 1f, 1f), 0f, 0f, Vector3.zero)
		};

		/// <summary>
		/// Finds the shape of the Dvergr Town piece shown on one of the game's pieces
		/// </summary>
		/// <param name="source">The game piece's prefab name</param>
		/// <returns>The shape, or null when it has none of its own</returns>
		public static Shape Of(string source)
		{
			return(shapes.TryGetValue(source, out Shape shape) ? shape : null);
		}

		/// <summary>
		/// The shape of an angled wall - the wall's boards cut along the slope under a diagonal post, or over it for an
		/// inverted one, with bands where the full walls beside it have theirs
		/// </summary>
		/// <param name="name">Its name</param>
		/// <param name="rise">How far the slope rises over the wall's 2 meters</param>
		/// <param name="bottom">How high its bottom is in the piece</param>
		/// <param name="inverted">Whether the boards are over the slope, which then falls the other way</param>
		/// <returns>The shape</returns>
		private static Shape Sloped(string name, float rise, float bottom, bool inverted)
		{
			return(new Shape { Name = name, Make = source => SlopedWall(source, rise, bottom, inverted), Thick = true });
		}

		/// <summary>
		/// Makes an angled wall (see Sloped)
		/// </summary>
		/// <param name="source">The look it's made from</param>
		/// <param name="rise">How far the slope rises over the wall's 2 meters</param>
		/// <param name="bottom">How high its bottom is in the piece</param>
		/// <param name="inverted">Whether the boards are over the slope</param>
		/// <returns>The wall</returns>
		internal static Soup SlopedWall(Source source, float rise, float bottom, bool inverted)
		{
			Soup walls = new Soup();
			if (rise < 2f)
			{
				// Too short for the full wall's band to reach
				walls.Wood.AddRange(Place(source.Wall.Wood, Vector3.one, 0f, 0f, new Vector3(0f, (inverted ? (bottom + rise - 1f) : (bottom + 1f)), 0f)));
			}
			for (float at = bottom + 1f; rise >= 2f && at < bottom + rise; at += 2f)
			{
				walls.Add(Place(source.Wall, Vector3.one, 0f, 0f, new Vector3(0f, at, 0f)));
			}
			float angle = Mathf.Atan2(rise, 2f) * (inverted ? -1f : 1f);
			Vector3 under = new Vector3(Mathf.Sin(angle), -Mathf.Cos(angle), 0f) * (inverted ? -1f : 1f);
			Vector3 middle = new Vector3(0f, bottom + rise * 0.5f, 0f);
			Soup made = new Soup();
			made.Wood.AddRange(Clip(walls.Wood, under, Vector3.Dot(under, middle)));
			made.Metal.AddRange(Clip(walls.Metal, under, Vector3.Dot(under, middle)));
			float length = Mathf.Sqrt(4f + rise * rise);
			Soup post = Post(source, length, 0f, true);
			made.Add(Place(post, new Vector3(SlantHeight / PostSize, 1f, DiagonalDepth / PostSize), angle * Mathf.Rad2Deg - 90f, 0f, middle));
			return(made);
		}

		/// <summary>
		/// Makes a wall or board half as tall. A broken one is squashed, which keeps its splintered ends behind the band
		/// </summary>
		/// <param name="wall">The full wall or board</param>
		/// <param name="broken">Whether it's the broken look</param>
		/// <returns>The half, from its middle</returns>
		internal static Soup HalfOf(Soup wall, bool broken)
		{
			Soup made = new Soup();
			made.Wood.AddRange(broken ? Place(wall.Wood, new Vector3(1f, 0.5f, 1f), 0f, 0f, Vector3.zero) : Shorten(wall.Wood, 1f));
			made.Metal.AddRange(Place(wall.Metal, Vector3.one, 0f, 0f, new Vector3(0f, (broken ? BrokenHalfBandShift : HalfBandShift), 0f)));
			return(made);
		}

		/// <summary>
		/// Makes the 1x1 wall, of two boards, standing on the piece's origin
		/// </summary>
		/// <param name="source">The look it's made from</param>
		/// <returns>The wall</returns>
		private static Soup Quarter(Source source)
		{
			Soup made = new Soup();
			for (int i = 0; i < 2; i++)
			{
				made.Add(Place(HalfOf(source.Boards[i + 1], source.Broken), new Vector3(0.5f / BoardPitch, 1f, 1f), 0f, 0f, new Vector3(i * 0.5f - 0.25f, 0.5f, 0f)));
			}
			return(made);
		}

		/// <summary>
		/// Makes a curved wall, or half of one, a board in each place around the curve
		/// </summary>
		/// <param name="source">The look it's made from</param>
		/// <param name="arc">The curve</param>
		/// <param name="side">Which way the curve faces (see CurvedWall.Part)</param>
		/// <param name="halves">Where each half shown sits in the piece's space</param>
		/// <param name="mirrors">Which half each is, +1 for the first and -1 for the second</param>
		/// <param name="height">How tall the wall is, 1 or 2 meters</param>
		/// <param name="middle">How high its middle is in the piece</param>
		/// <returns>The wall</returns>
		internal static Soup Curved(Source source, CurveLayout arc, int side, List<CurveLayout.Pose> halves, List<int> mirrors, float height, float middle)
		{
			Soup made = new Soup();
			float width = arc.Width(0f, TownWood.WallThickness * 0.5f, side) / BoardPitch;
			for (int h = 0; h < halves.Count; h++)
			{
				for (int segment = 0; segment < arc.SegmentsPerHalf; segment++)
				{
					Soup board = source.Boards[(segment + ((mirrors[h] > 0) ? 0 : 2)) % BoardCount];
					if (height < 1.5f)
					{
						board = HalfOf(board, source.Broken);
					}
					bool low = (segment % 2 == 1);
					CurveLayout.Pose pose = CurveLayout.Compose(halves[h], arc.Place(segment, middle - (low ? StaggerDrop : 0f), 0f, side, mirrors[h]));
					Soup placed = Place(board, new Vector3(width, (low ? StaggerScale : 1f), 1f), 0f, pose.Yaw, pose.Position);
					made.Add(placed);
				}
			}
			return(made);
		}

		/// <summary>
		/// Makes the 1 m pole, from its middle
		/// </summary>
		/// <param name="source">The look it's made from</param>
		/// <returns>The pole</returns>
		private static Soup ShortPole(Source source)
		{
			return(Post(source, 1f, Seam, true));
		}

		/// <summary>
		/// Makes a post of any length, from its middle, upright. A broken one is stretched or squashed whole, with its band
		/// staying where it's split
		/// </summary>
		/// <param name="source">The look it's made from</param>
		/// <param name="length">How long it is</param>
		/// <param name="bandAt">How high its band is from its middle</param>
		/// <param name="band">Whether it has its band</param>
		/// <returns>The post</returns>
		internal static Soup Post(Source source, float length, float bandAt, bool band)
		{
			List<Vertex> wood = source.Pole.Wood;
			Soup made = new Soup();
			if (source.Broken || (length >= 2f && length <= LongestStretch))
			{
				made.Wood.AddRange(Place(wood, new Vector3(1f, length * 0.5f, 1f), 0f, 0f, Vector3.zero));
			}
			else if (length < 2f)
			{
				made.Wood.AddRange(Shorten(wood, length));
			}
			else
			{
				List<Vertex> joined = Place(Clip(wood, Vector3.down, -JoinAt), Vector3.one, 0f, 0f, new Vector3(0f, -JoinAt, 0f));
				joined.AddRange(Place(Clip(wood, Vector3.up, -JoinAt), Vector3.one, 0f, 0f, new Vector3(0f, JoinAt, 0f)));
				made.Wood.AddRange(Place(joined, new Vector3(1f, length / (2f + 2f * JoinAt), 1f), 0f, 0f, Vector3.zero));
			}
			if (band)
			{
				float at = (source.Broken ? (PoleBand * length * 0.5f) : bandAt);
				made.Metal.AddRange(Place(source.Pole.Metal, Vector3.one, 0f, 0f, new Vector3(0f, at - PoleBand, 0f)));
			}
			return(made);
		}

		/// <summary>
		/// Makes a beam, which has no band, so it lies flat against floors and roofs
		/// </summary>
		/// <param name="source">The look it's made from</param>
		/// <param name="length">How long it is</param>
		/// <param name="height">How tall it is across its length</param>
		/// <param name="angle">How far its +x end is tilted up, in degrees</param>
		/// <param name="middle">How high its middle is in the piece</param>
		/// <returns>The beam</returns>
		private static Soup Beam(Source source, float length, float height, float angle, float middle)
		{
			return(Place(Post(source, length, 0f, false), new Vector3(height / PostSize, 1f, BeamSize / PostSize), angle - 90f, 0f, new Vector3(0f, middle, 0f)));
		}

		/// <summary>
		/// Makes a slanted beam
		/// </summary>
		/// <param name="source">The look it's made from</param>
		/// <param name="rise">How far it rises over 2 meters</param>
		/// <param name="middle">How high its middle is in the piece</param>
		/// <returns>The beam</returns>
		private static Soup Slant(Source source, float rise, float middle)
		{
			return(Beam(source, Mathf.Sqrt(4f + rise * rise), SlantHeight, Mathf.Atan2(rise, 2f) * Mathf.Rad2Deg, middle));
		}

		/// <summary>
		/// Makes a roof cross, two slanted beams as thick as an angled wall's diagonal crossing in their middles, with metal
		/// over where they overlap
		/// </summary>
		/// <param name="source">The look it's made from</param>
		/// <param name="rise">How far each beam rises over 2 meters</param>
		/// <param name="length">How long each beam is</param>
		/// <returns>The cross</returns>
		private static Soup Cross(Source source, float rise, float length)
		{
			float angle = Mathf.Atan2(rise, 2f) * Mathf.Rad2Deg;
			Vector3 thicker = new Vector3(1f, 1f, DiagonalDepth / BeamSize);
			Soup made = Place(Beam(source, length, SlantHeight, angle, rise * 0.5f), thicker, 0f, 0f, new Vector3(0f, 0f, CrossGap * 0.5f));
			made.Add(Place(Beam(source, length, SlantHeight, -angle, rise * 0.5f), thicker, 0f, 0f, new Vector3(0f, 0f, -CrossGap * 0.5f)));
			made.Metal.AddRange(Joint(source.Pole.Metal, angle, rise * 0.5f));
			return(made);
		}

		/// <summary>
		/// Makes the metal over where a roof cross' beams overlap, from the pole's band slanted to fit between the beams'
		/// edges - one along each beam, so there's a rim on all four sides
		/// </summary>
		/// <param name="band">The pole's band</param>
		/// <param name="angle">How far each beam is tilted up, in degrees</param>
		/// <param name="middle">How high the beams' crossing is in the piece</param>
		/// <returns>The metal</returns>
		internal static List<Vertex> Joint(List<Vertex> band, float angle, float middle)
		{
			Box(band, out Vector3 least, out Vector3 most);
			Vector3 size = most - least;
			float cos = Mathf.Cos(angle * Mathf.Deg2Rad);
			float sin = Mathf.Sin(angle * Mathf.Deg2Rad);
			// The overlap is a diamond, each side this long and running along one of the beams
			float side = SlantHeight / Mathf.Sin(2f * angle * Mathf.Deg2Rad) * JointReach;
			Vector2 rising = new Vector2(cos, sin) * side;
			Vector2 falling = new Vector2(cos, -sin) * side;
			List<Vertex> centered = Place(band, Vector3.one, 0f, 0f, (least + most) * -0.5f);
			float depth = DiagonalDepth / PostSize;
			Vector3 at = new Vector3(0f, middle, 0f);
			List<Vertex> made = Slant(centered, falling / size.x, rising / size.y, depth, at);
			made.AddRange(Slant(centered, -rising / size.x, falling / size.y, depth * SecondBandDepth, at));
			return(made);
		}

		/// <summary>
		/// Slants triangles, so what ran along x and y runs along two other ways that needn't be square to each other
		/// </summary>
		/// <param name="triangles">The triangles</param>
		/// <param name="x">Where a meter along x goes</param>
		/// <param name="y">Where a meter along y goes, counterclockwise from x</param>
		/// <param name="depth">How many times deeper they're made along z</param>
		/// <param name="at">Where their middle goes</param>
		/// <returns>A copy, slanted</returns>
		private static List<Vertex> Slant(List<Vertex> triangles, Vector2 x, Vector2 y, float depth, Vector3 at)
		{
			float area = x.x * y.y - x.y * y.x;
			List<Vertex> made = new List<Vertex>(triangles.Count);
			foreach (Vertex vertex in triangles)
			{
				Vertex moved = vertex;
				Vector3 position = vertex.Position;
				Vector3 normal = vertex.Normal;
				moved.Position = new Vector3(x.x * position.x + y.x * position.y, x.y * position.x + y.y * position.y, position.z * depth) + at;
				// Normals move by the inverse transpose, so a slanted face keeps facing square to itself
				moved.Normal = new Vector3((y.y * normal.x - x.y * normal.y) / area, (x.x * normal.y - y.x * normal.x) / area, normal.z / depth).normalized;
				made.Add(moved);
			}
			return(made);
		}

		/// <summary>
		/// Takes the middle out of wood two meters tall and moves its top and bottom together to meet at Seam
		/// </summary>
		/// <param name="wood">The wood, from its middle</param>
		/// <param name="length">How tall it's left</param>
		/// <returns>The shortened wood, from its middle</returns>
		internal static List<Vertex> Shorten(List<Vertex> wood, float length)
		{
			float shift = (2f - length) * 0.5f;
			List<Vertex> made = Place(Clip(wood, Vector3.up, Seam + shift), Vector3.one, 0f, 0f, new Vector3(0f, -shift, 0f));
			made.AddRange(Place(Clip(wood, Vector3.down, shift - Seam), Vector3.one, 0f, 0f, new Vector3(0f, shift, 0f)));
			return(made);
		}

		/// <summary>
		/// Keeps the part of triangles on one side of a plane
		/// </summary>
		/// <param name="triangles">The triangles</param>
		/// <param name="normal">The way from the plane to the side kept</param>
		/// <param name="offset">How far along the normal the plane is</param>
		/// <returns>The part kept, facing the same way</returns>
		internal static List<Vertex> Clip(List<Vertex> triangles, Vector3 normal, float offset)
		{
			List<Vertex> made = new List<Vertex>();
			List<Vertex> kept = new List<Vertex>();
			for (int t = 0; t + 2 < triangles.Count; t += 3)
			{
				kept.Clear();
				for (int i = 0; i < 3; i++)
				{
					Vertex a = triangles[t + i];
					Vertex b = triangles[t + (i + 1) % 3];
					float da = Vector3.Dot(normal, a.Position) - offset;
					float db = Vector3.Dot(normal, b.Position) - offset;
					if (da >= 0f)
					{
						kept.Add(a);
					}
					if ((da > 0f && db < 0f) || (da < 0f && db > 0f))
					{
						kept.Add(Vertex.Between(a, b, da / (da - db)));
					}
				}
				for (int i = 1; i + 1 < kept.Count; i++)
				{
					made.Add(kept[0]);
					made.Add(kept[i]);
					made.Add(kept[i + 1]);
				}
			}
			return(made);
		}

		/// <summary>
		/// Moves wood and metal (see the other Place)
		/// </summary>
		/// <param name="soup">The wood and metal</param>
		/// <param name="scale">How many times larger it's made along each axis</param>
		/// <param name="roll">How far it's then turned about z, in degrees</param>
		/// <param name="yaw">How far it's then turned about y, in degrees</param>
		/// <param name="at">Where its middle goes</param>
		/// <returns>A copy, moved</returns>
		internal static Soup Place(Soup soup, Vector3 scale, float roll, float yaw, Vector3 at)
		{
			Soup made = new Soup();
			made.Wood.AddRange(Place(soup.Wood, scale, roll, yaw, at));
			made.Metal.AddRange(Place(soup.Metal, scale, roll, yaw, at));
			return(made);
		}

		/// <summary>
		/// Moves triangles - scaled, turned about z, turned about y, then moved
		/// </summary>
		/// <param name="triangles">The triangles</param>
		/// <param name="scale">How many times larger they're made along each axis</param>
		/// <param name="roll">How far they're then turned about z, in degrees</param>
		/// <param name="yaw">How far they're then turned about y, in degrees</param>
		/// <param name="at">Where their middle goes</param>
		/// <returns>A copy, moved</returns>
		internal static List<Vertex> Place(List<Vertex> triangles, Vector3 scale, float roll, float yaw, Vector3 at)
		{
			float cos = Mathf.Cos(roll * Mathf.Deg2Rad);
			float sin = Mathf.Sin(roll * Mathf.Deg2Rad);
			List<Vertex> made = new List<Vertex>(triangles.Count);
			foreach (Vertex vertex in triangles)
			{
				Vertex moved = vertex;
				Vector3 position = Vector3.Scale(vertex.Position, scale);
				// Normals scale the other way, so a stretched face keeps facing square to itself
				Vector3 normal = new Vector3(vertex.Normal.x / scale.x, vertex.Normal.y / scale.y, vertex.Normal.z / scale.z).normalized;
				moved.Position = CurveLayout.Turn(new Vector3(position.x * cos - position.y * sin, position.x * sin + position.y * cos, position.z), yaw) + at;
				moved.Normal = CurveLayout.Turn(new Vector3(normal.x * cos - normal.y * sin, normal.x * sin + normal.y * cos, normal.z), yaw);
				made.Add(moved);
			}
			return(made);
		}

		/// <summary>
		/// Splits triangles into the parts whose corners touch
		/// </summary>
		/// <param name="triangles">The triangles</param>
		/// <returns>Each part's triangles</returns>
		internal static List<List<Vertex>> Parts(List<Vertex> triangles)
		{
			Dictionary<Vector3Int, int> corners = new Dictionary<Vector3Int, int>();
			List<int> parents = new List<int>();
			int[] ids = new int[triangles.Count];
			for (int i = 0; i < triangles.Count; i++)
			{
				Vector3 position = triangles[i].Position * 10000f;
				Vector3Int corner = new Vector3Int(Mathf.RoundToInt(position.x), Mathf.RoundToInt(position.y), Mathf.RoundToInt(position.z));
				if (!corners.TryGetValue(corner, out ids[i]))
				{
					ids[i] = parents.Count;
					corners[corner] = ids[i];
					parents.Add(ids[i]);
				}
			}
			for (int t = 0; t + 2 < triangles.Count; t += 3)
			{
				parents[Root(parents, ids[t + 1])] = Root(parents, ids[t]);
				parents[Root(parents, ids[t + 2])] = Root(parents, ids[t]);
			}
			Dictionary<int, List<Vertex>> parts = new Dictionary<int, List<Vertex>>();
			List<List<Vertex>> made = new List<List<Vertex>>();
			for (int t = 0; t + 2 < triangles.Count; t += 3)
			{
				int root = Root(parents, ids[t]);
				if (!parts.TryGetValue(root, out List<Vertex> part))
				{
					part = new List<Vertex>();
					parts[root] = part;
					made.Add(part);
				}
				part.Add(triangles[t]);
				part.Add(triangles[t + 1]);
				part.Add(triangles[t + 2]);
			}
			return(made);
		}

		/// <summary>
		/// Finds the corner that stands for all the corners joined to one, shortening the way to it
		/// </summary>
		/// <param name="parents">The corner each corner is joined to, or itself</param>
		/// <param name="at">The corner</param>
		/// <returns>The corner standing for it</returns>
		private static int Root(List<int> parents, int at)
		{
			while (parents[at] != at)
			{
				parents[at] = parents[parents[at]];
				at = parents[at];
			}
			return(at);
		}

		/// <summary>
		/// The box around triangles
		/// </summary>
		/// <param name="triangles">The triangles</param>
		/// <param name="least">Set to its lowest corner</param>
		/// <param name="most">Set to its highest corner</param>
		internal static void Box(List<Vertex> triangles, out Vector3 least, out Vector3 most)
		{
			least = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
			most = -least;
			foreach (Vertex vertex in triangles)
			{
				least = Vector3.Min(least, vertex.Position);
				most = Vector3.Max(most, vertex.Position);
			}
		}

		/// <summary>
		/// Checks whether a part of the wood is a plug behind a stud (see PlugSize)
		/// </summary>
		/// <param name="part">The part</param>
		/// <returns>True when it is</returns>
		private static bool IsPlug(List<Vertex> part)
		{
			Box(part, out Vector3 least, out Vector3 most);
			Vector3 size = most - least;
			return(size.x < PlugSize && size.y < PlugSize && size.z < PlugSize);
		}

		/// <summary>
		/// Finds which board a part of the wall is on
		/// </summary>
		/// <param name="part">The part</param>
		/// <returns>The board, from 0 at the wall's -x end</returns>
		private static int BoardAt(List<Vertex> part)
		{
			Box(part, out Vector3 least, out Vector3 most);
			return(Mathf.Clamp(Mathf.RoundToInt((least.x + most.x) * 0.5f / BoardPitch + (BoardCount - 1) * 0.5f), 0, BoardCount - 1));
		}

		/// <summary>
		/// Where a board's middle is along the wall
		/// </summary>
		/// <param name="board">The board</param>
		/// <returns>Its x</returns>
		private static float BoardMiddle(int board)
		{
			return((board - (BoardCount - 1) * 0.5f) * BoardPitch);
		}
	}
}
