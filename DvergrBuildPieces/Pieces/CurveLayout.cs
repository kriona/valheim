using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Where the parts of a curved wall go - an arc around a spiral staircase's pole, Radius out from it, built as two of
	/// the game's walls around the stairs, each of which shows half of the arc (see CurvedWall). Arc90 is a quarter circle
	/// from two 2m walls in an L, and Arc45 an eighth of a circle from two 1m walls
	/// </summary>
	/// <remarks>
	/// Everything is in a wall's own space: its middle at the origin, running along x from -HalfWall to HalfWall, its
	/// slats facing along z and its cross boards behind them on -z. The side is +1 for a curve whose slats face the pole,
	/// with the cross boards outside, and -1 for one whose cross boards face it. The mirror is +1 for the first wall,
	/// whose end at -x is one end of the curve, and -1 for the second, whose end at +x is the other - the second is the
	/// first mirrored across the line from the pole through the middle of the curve. Each wall lies along the curve's
	/// tangent at its end, and its half of the curve runs from there, at angle 0, to the middle of the curve, at
	/// SegmentsPerHalf times Step
	/// </remarks>
	internal class CurveLayout
	{
		/// <summary>
		/// How far the middle of the curve's slats is from the pole
		/// </summary>
		public const float Radius = 2f;

		/// <summary>
		/// How far apart the game wall's slats are, which a curved slat is widened or narrowed from
		/// </summary>
		public const float SlatPitch = 0.5f;

		/// <summary>
		/// The quarter circle of two 2m walls, three slats of 15° each, and the eighth of a circle of two 1m walls, two
		/// slats of 11.25° each
		/// </summary>
		public static readonly CurveLayout Arc90 = new CurveLayout(1f, 15f, 3);
		public static readonly CurveLayout Arc45 = new CurveLayout(0.5f, 11.25f, 2);

		/// <summary>
		/// Half a wall's length, how many degrees each slat covers and how many slats each wall's half has
		/// </summary>
		public readonly float HalfWall;
		public readonly float Step;
		public readonly int SegmentsPerHalf;

		/// <summary>
		/// A place and a turn about the up axis, in degrees as Quaternion.Euler(0, Yaw, 0) takes them
		/// </summary>
		internal struct Pose
		{
			public Vector3 Position;
			public float Yaw;
		}

		/// <summary>
		/// Makes a curve's layout
		/// </summary>
		/// <param name="halfWall">Half the length of the walls it's built from</param>
		/// <param name="step">How many degrees each slat covers</param>
		/// <param name="segmentsPerHalf">How many slats each wall's half has</param>
		private CurveLayout(float halfWall, float step, int segmentsPerHalf)
		{
			HalfWall = halfWall;
			Step = step;
			SegmentsPerHalf = segmentsPerHalf;
		}

		/// <summary>
		/// How many degrees the whole curve covers
		/// </summary>
		public float Angle
		{
			get
			{
				return(2f * SegmentsPerHalf * Step);
			}
		}

		/// <summary>
		/// The spiral staircase's pole, in a wall's space
		/// </summary>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <param name="mirror">+1 for the first wall, -1 for the second</param>
		/// <returns>The point on the ground plane of the wall's middle</returns>
		public Vector3 Pivot(int side, int mirror)
		{
			return(new Vector3(-mirror * HalfWall, 0f, side * Radius));
		}

		/// <summary>
		/// The way out from the pole to a point on a wall's half of the curve
		/// </summary>
		/// <param name="angle">Degrees from the wall's end of the curve</param>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <param name="mirror">+1 for the first wall, -1 for the second</param>
		/// <returns>The unit direction</returns>
		public static Vector3 Out(float angle, int side, int mirror)
		{
			float radians = angle * Mathf.Deg2Rad;
			return(new Vector3(mirror * Mathf.Sin(radians), 0f, -side * Mathf.Cos(radians)));
		}

		/// <summary>
		/// The angle of the middle of a slat
		/// </summary>
		/// <param name="segment">The slat, counted from the wall's end of the curve</param>
		/// <returns>Degrees from the wall's end of the curve</returns>
		public float SegmentAngle(int segment)
		{
			return(Step * (segment + 0.5f));
		}

		/// <summary>
		/// The turn about the up axis that lines a wall's part up with the curve at an angle
		/// </summary>
		/// <param name="angle">Degrees from the wall's end of the curve</param>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <param name="mirror">+1 for the first wall, -1 for the second</param>
		/// <returns>The turn, in degrees</returns>
		public static float YawAt(float angle, int side, int mirror)
		{
			return(-mirror * side * angle);
		}

		/// <summary>
		/// Where one of a wall's parts goes in one of its slats' places on the curve - at the same height, and as far in
		/// front of or behind the curve as it is in front of or behind the wall
		/// </summary>
		/// <param name="segment">The slat, counted from the wall's end of the curve</param>
		/// <param name="height">The part's middle, up from the wall's</param>
		/// <param name="depth">The part's middle along the wall's z</param>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <param name="mirror">+1 for the first wall, -1 for the second</param>
		/// <returns>The part's middle and turn, in the wall's space</returns>
		public Pose Place(int segment, float height, float depth, int side, int mirror)
		{
			float angle = SegmentAngle(segment);
			Vector3 position = Pivot(side, mirror) + (Out(angle, side, mirror) * (Radius - (side * depth))) + new Vector3(0f, height, 0f);
			return(new Pose { Position = position, Yaw = YawAt(angle, side, mirror) });
		}

		/// <summary>
		/// How wide a part is made in one slat's place, so that its face farther from the pole meets the next one's - its
		/// nearer face overlaps the next one's, inside it
		/// </summary>
		/// <param name="depth">The part's middle along the wall's z</param>
		/// <param name="halfThickness">Half the part's thickness along the wall's z</param>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <returns>The width, in meters</returns>
		public float Width(float depth, float halfThickness, int side)
		{
			float far = Radius - (side * depth) + halfThickness;
			return(2f * far * Mathf.Tan(Step * 0.5f * Mathf.Deg2Rad));
		}

		/// <summary>
		/// Where the second wall goes in the first wall's space - along the curve's tangent at its far end, its end of the
		/// curve there
		/// </summary>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <returns>The second wall's middle and turn</returns>
		public Pose Partner(int side)
		{
			float radians = Angle * Mathf.Deg2Rad;
			float sin = Mathf.Sin(radians);
			float cos = Mathf.Cos(radians);
			Vector3 position = new Vector3(-HalfWall + (Radius * sin) - (HalfWall * cos), 0f, side * ((Radius * (1f - cos)) - (HalfWall * sin)));
			return(new Pose { Position = position, Yaw = -Angle * side });
		}

		/// <summary>
		/// Where a pose in an inner space lands in the outer space that space sits in
		/// </summary>
		/// <param name="outer">Where the inner space sits in the outer one</param>
		/// <param name="inner">The pose in the inner space</param>
		/// <returns>The pose in the outer space</returns>
		public static Pose Compose(Pose outer, Pose inner)
		{
			return(new Pose { Position = outer.Position + Turn(inner.Position, outer.Yaw), Yaw = outer.Yaw + inner.Yaw });
		}

		/// <summary>
		/// Where the outer space sits in an inner space, from where the inner space sits in the outer one
		/// </summary>
		/// <param name="pose">Where the inner space sits in the outer one</param>
		/// <returns>Where the outer space sits in the inner one</returns>
		public static Pose Inverse(Pose pose)
		{
			return(new Pose { Position = Turn(-pose.Position, -pose.Yaw), Yaw = -pose.Yaw });
		}

		/// <summary>
		/// Where the other half of a curved wall sits in a half's space
		/// </summary>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <param name="mirror">+1 for the first half, -1 for the second</param>
		/// <returns>The other half's pose</returns>
		public Pose OtherHalf(int side, int mirror)
		{
			return(((mirror > 0) ? Partner(side) : Inverse(Partner(side))));
		}

		/// <summary>
		/// Turns a point or direction about the up axis, as Quaternion.Euler(0, yaw, 0) does
		/// </summary>
		/// <param name="vector">The point or direction</param>
		/// <param name="yaw">The turn, in degrees</param>
		/// <returns>The turned point or direction</returns>
		public static Vector3 Turn(Vector3 vector, float yaw)
		{
			float radians = yaw * Mathf.Deg2Rad;
			float cos = Mathf.Cos(radians);
			float sin = Mathf.Sin(radians);
			return(new Vector3((vector.x * cos) + (vector.z * sin), vector.y, (-vector.x * sin) + (vector.z * cos)));
		}

		/// <summary>
		/// Where a point of a straight wall lands on its half of the curve - its place along the wall becomes its place
		/// along the half, from the wall's end of the curve to the curve's middle, and its height and its depth in front of
		/// or behind the wall are kept
		/// </summary>
		/// <param name="point">The point, in the wall's space</param>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <param name="mirror">+1 for the first wall, -1 for the second</param>
		/// <returns>The point on the curve</returns>
		public Vector3 Bend(Vector3 point, int side, int mirror)
		{
			float angle = BendAngle(point, mirror);
			return(Pivot(side, mirror) + (Out(angle, side, mirror) * (Radius - (side * point.z))) + new Vector3(0f, point.y, 0f));
		}

		/// <summary>
		/// The angle on the curve a point of a straight wall lands at (see Bend)
		/// </summary>
		/// <param name="point">The point, in the wall's space</param>
		/// <param name="mirror">+1 for the first wall, -1 for the second</param>
		/// <returns>Degrees from the wall's end of the curve</returns>
		public float BendAngle(Vector3 point, int mirror)
		{
			float along = ((mirror * point.x) + HalfWall) / (2f * HalfWall);
			return(along * SegmentsPerHalf * Step);
		}

		/// <summary>
		/// The two ends of a wall's half of the curve, at the wall's middle height - its own end and the curve's middle
		/// </summary>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <param name="mirror">+1 for the first wall, -1 for the second</param>
		/// <param name="end">Set to the wall's end of the curve</param>
		/// <param name="middle">Set to the middle of the curve</param>
		public void Ends(int side, int mirror, out Vector3 end, out Vector3 middle)
		{
			Vector3 pivot = Pivot(side, mirror);
			end = pivot + (Out(0f, side, mirror) * Radius);
			middle = pivot + (Out(SegmentsPerHalf * Step, side, mirror) * Radius);
		}

		/// <summary>
		/// The far end of the curve from the first wall, in the first wall's space, at its middle height - where the
		/// second wall's end of the curve is
		/// </summary>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <returns>The point</returns>
		public Vector3 FarEnd(int side)
		{
			return(Pivot(side, 1) + (Out(Angle, side, 1) * Radius));
		}

		/// <summary>
		/// How far a box reaches from its middle along each of a wall's axes - a cube of size 1 turned and scaled
		/// </summary>
		/// <param name="rotation">The box's turn in the wall's space</param>
		/// <param name="scale">The box's scale</param>
		/// <returns>Half its size along x, y and z</returns>
		public static Vector3 HalfExtents(Quaternion rotation, Vector3 scale)
		{
			Vector3 x = rotation * new Vector3(scale.x, 0f, 0f);
			Vector3 y = rotation * new Vector3(0f, scale.y, 0f);
			Vector3 z = rotation * new Vector3(0f, 0f, scale.z);
			return(0.5f * new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z)));
		}

		/// <summary>
		/// Which of a box's own axes runs most nearly along the wall
		/// </summary>
		/// <param name="rotation">The box's turn in the wall's space</param>
		/// <returns>0, 1 or 2 for its x, y or z</returns>
		public static int AlongAxis(Quaternion rotation)
		{
			float x = Mathf.Abs((rotation * Vector3.right).x);
			float y = Mathf.Abs((rotation * Vector3.up).x);
			float z = Mathf.Abs((rotation * Vector3.forward).x);
			if (x >= y && x >= z)
			{
				return(0);
			}
			return((y >= z) ? 1 : 2);
		}

		/// <summary>
		/// Which of a box's own axes runs most nearly up
		/// </summary>
		/// <param name="rotation">The box's turn in the wall's space</param>
		/// <returns>0, 1 or 2 for its x, y or z</returns>
		public static int UpAxis(Quaternion rotation)
		{
			float x = Mathf.Abs((rotation * Vector3.right).y);
			float y = Mathf.Abs((rotation * Vector3.up).y);
			float z = Mathf.Abs((rotation * Vector3.forward).y);
			if (x >= y && x >= z)
			{
				return(0);
			}
			return((y >= z) ? 1 : 2);
		}
	}
}
