using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The stake wall around a Mountains or Plains village, in place of the game's scattered fence sections - a ring of
	/// stake walls where its fence stands, running straight along the back of each pen put up against it (see
	/// FarmPens.PlaceAgainstWall), which has no fence of its own there. It's open wherever a path runs through it, and
	/// at the least every quarter of the way around, so the Vikings, their carts and anyone coming to the village have a
	/// way in. It's built along with the village's paths, and the Vikings repair and rebuild it as one of the village's
	/// own pieces
	/// </summary>
	internal static class VillageStakeWall
	{
		/// <summary>
		/// The stake wall's prefab, how long one is, and half how thick, in meters
		/// </summary>
		internal const string Prefab = "stake_wall";
		internal const float PieceLength = 2f;
		internal const float HalfThickness = 0.2f;

		/// <summary>
		/// How far a stake wall's middle has to be from a path for it to be put up, in meters - leaving an opening four
		/// meters wide where a path crosses the wall
		/// </summary>
		internal const float PathClear = 2f;

		/// <summary>
		/// The most of the way around, in degrees, the wall runs between two openings - an opening is made in the middle
		/// of any longer stretch, so the village has at least four ways in
		/// </summary>
		internal const float MaxStretch = 90f;

		/// <summary>
		/// How far an opening made in a long stretch reaches either side of its middle, in meters
		/// </summary>
		internal const float OpeningHalf = 2f;

		/// <summary>
		/// How far below the lowest ground under a stake wall it's set, in meters, so it stands in the ground all along
		/// it
		/// </summary>
		private const float Sink = 0.2f;

		/// <summary>
		/// Half the size of the box that has to be clear of buildings for a stake wall to go up, and how far
		/// above its foot it starts, in meters - a little short of the stake wall itself, so what only touches it
		/// doesn't count
		/// </summary>
		private static readonly Vector3 ClearHalf = new Vector3(0.9f, 1.4f, 0.15f);
		private const float ClearLift = 0.4f;

		/// <summary>
		/// A stake wall to put up - where its middle stands, in meters east and north of the village's middle, which way
		/// it's turned, in degrees about the vertical, and whether it's along the back of a pen, which is never left out
		/// </summary>
		internal struct Piece
		{
			public Vector2 Center;
			public float Yaw;
			public bool PenBack;
		}

		/// <summary>
		/// The stretch of the wall that runs along the back of a pen - where the pen's middle stands, in meters east and
		/// north of the village's middle, which way it's turned and half its size inside its fence
		/// </summary>
		internal struct PenBack
		{
			public Vector2 Center;
			public float Yaw;
			public Vector2 Half;
		}

		/// <summary>
		/// A stretch of the way around the wall, from one angle to another, in radians counterclockwise from the east
		/// </summary>
		private struct Span
		{
			public float From;
			public float To;
		}

		/// <summary>
		/// Checks whether a village of a biome has a stake wall around it
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True for the Mountains and the Plains</returns>
		internal static bool GetsWall(int biome)
		{
			return(biome == ResourceBook.Mountain || biome == ResourceBook.Plains);
		}

		/// <summary>
		/// Works out how far from a village's middle a pen stands with its back against the wall - its back corners on
		/// the wall's middle line, so the stake walls along its back run on from the rest of the wall
		/// </summary>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="half">Half the pen's size inside its fence, across and along it, in meters</param>
		/// <returns>The distance, in meters</returns>
		internal static float PenDistance(float radius, Vector2 half)
		{
			return(Mathf.Sqrt(Mathf.Max(0f, radius * radius - half.y * half.y)) - half.x - HalfThickness);
		}

		/// <summary>
		/// Lays out the stake walls of a village's wall - along the back of each pen against it, and around the rest of
		/// the ring in pieces no longer than PieceLength apart, leaving out those within PathClear of a path and enough
		/// more that it never runs more than MaxStretch between openings. A pen's are never left out
		/// </summary>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="pens">The pens against the wall</param>
		/// <param name="paths">The village's paths, each a line of points in meters east and north of its middle</param>
		/// <param name="openingAt">Picks where around the wall the first opening goes, when no path crosses it, in radians
		/// counterclockwise from the east</param>
		/// <returns>The stake walls</returns>
		internal static List<Piece> Lay(float radius, List<PenBack> pens, List<List<Vector2>> paths, System.Func<float> openingAt)
		{
			List<Piece> pieces = new List<Piece>();
			List<Span> taken = new List<Span>();
			foreach (PenBack pen in pens)
			{
				int count = Mathf.Max(1, Mathf.RoundToInt(2f * pen.Half.y / PieceLength));
				float step = 2f * pen.Half.y / count;
				for (int i = 0; i < count; i++)
				{
					Vector2 local = new Vector2(-pen.Half.x - HalfThickness, -pen.Half.y + (i + 0.5f) * step);
					pieces.Add(new Piece { Center = pen.Center + Turn(local, pen.Yaw), Yaw = pen.Yaw + 90f, PenBack = true });
				}
				Vector2 first = pen.Center + Turn(new Vector2(-pen.Half.x - HalfThickness, -pen.Half.y), pen.Yaw);
				Vector2 last = pen.Center + Turn(new Vector2(-pen.Half.x - HalfThickness, pen.Half.y), pen.Yaw);
				float a = Angle(first);
				float b = Angle(last);
				// The shorter way between its two corners, which a pen is always far narrower than half the ring
				if (Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) < 0f)
				{
					float swap = a;
					a = b;
					b = swap;
				}
				AddSpan(taken, a, b);
			}
			foreach (Span free in Complement(taken))
			{
				float length = radius * (free.To - free.From);
				int count = Mathf.CeilToInt(length / PieceLength - 0.001f);
				if (count <= 0)
				{
					continue;
				}
				float step = (free.To - free.From) / count;
				for (int i = 0; i < count; i++)
				{
					float angle = free.From + (i + 0.5f) * step;
					Vector2 center = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius * Mathf.Cos(step / 2f));
					pieces.Add(new Piece { Center = center, Yaw = -angle * Mathf.Rad2Deg - 90f });
				}
			}
			pieces.RemoveAll((Piece piece) => !piece.PenBack && NearPath(piece.Center, paths));
			OpenLongStretches(pieces, radius, openingAt);
			return(pieces);
		}

		/// <summary>
		/// Leaves out the stake walls in the middle of each stretch of the wall that runs more than MaxStretch between
		/// openings, as many times as it takes - or, when the wall has no opening at all, at the spot openingAt picks
		/// first. An opening that would fall on a pen's back moves just past the pen
		/// </summary>
		/// <param name="pieces">The stake walls, which those left out are taken from</param>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="openingAt">Picks where the first opening goes, in radians counterclockwise from the east</param>
		private static void OpenLongStretches(List<Piece> pieces, float radius, System.Func<float> openingAt)
		{
			// Stake walls stand at most PieceLength apart, so a wider step between two is an opening
			float spacing = PieceLength * 1.5f / radius;
			// Each pass opens the wall once - the first opening, then halving the longest stretch each time
			int passes = Mathf.CeilToInt(360f / MaxStretch) + 1;
			for (int pass = 0; pass < passes && pieces.Count > 0; pass++)
			{
				List<float> angles = pieces.ConvertAll((Piece piece) => Angle(piece.Center));
				angles.Sort();
				float at;
				if (!WidestStretch(angles, spacing, out float from, out float length))
				{
					at = openingAt();
				}
				else if (length <= MaxStretch * Mathf.Deg2Rad)
				{
					return;
				}
				else
				{
					at = from + length / 2f;
				}
				Open(pieces, radius, at);
			}
		}

		/// <summary>
		/// Finds the longest stretch of the wall between two openings - gaps between stake walls wider than spacing
		/// </summary>
		/// <param name="angles">Each stake wall's angle around the ring, sorted, in radians</param>
		/// <param name="spacing">The widest step between two stake walls that isn't an opening, in radians</param>
		/// <param name="from">Set to where the longest stretch starts, in radians</param>
		/// <param name="length">Set to how far around it runs, in radians</param>
		/// <returns>False when the wall has no opening</returns>
		private static bool WidestStretch(List<float> angles, float spacing, out float from, out float length)
		{
			from = 0f;
			length = 0f;
			List<int> gaps = new List<int>();
			for (int i = 0; i < angles.Count; i++)
			{
				float next = ((i + 1 < angles.Count) ? angles[i + 1] : angles[0] + 2f * Mathf.PI);
				if (next - angles[i] > spacing)
				{
					gaps.Add(i);
				}
			}
			if (gaps.Count == 0)
			{
				return(false);
			}
			for (int g = 0; g < gaps.Count; g++)
			{
				// From the stake wall just past this opening to the last before the next
				int start = (gaps[g] + 1) % angles.Count;
				int end = gaps[(g + 1) % gaps.Count];
				float startAngle = angles[start];
				float endAngle = angles[end];
				float run = endAngle - startAngle;
				while (run < 0f)
				{
					run += 2f * Mathf.PI;
				}
				if (run > length)
				{
					length = run;
					from = startAngle;
				}
			}
			return(true);
		}

		/// <summary>
		/// Leaves out the stake walls within OpeningHalf of a spot on the wall, moving the spot just past a pen's back
		/// when it falls on one, since a pen's are never left out
		/// </summary>
		/// <param name="pieces">The stake walls</param>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="at">The spot, in radians counterclockwise from the east</param>
		private static void Open(List<Piece> pieces, float radius, float at)
		{
			float reach = (OpeningHalf + PieceLength / 2f) / radius;
			for (int tries = 0; tries < pieces.Count; tries++)
			{
				int pen = pieces.FindIndex((Piece piece) => piece.PenBack && Mathf.Abs(Mathf.DeltaAngle(Angle(piece.Center) * Mathf.Rad2Deg, at * Mathf.Rad2Deg)) * Mathf.Deg2Rad < reach);
				if (pen < 0)
				{
					break;
				}
				at += reach;
			}
			pieces.RemoveAll((Piece piece) => !piece.PenBack && Mathf.Abs(Mathf.DeltaAngle(Angle(piece.Center) * Mathf.Rad2Deg, at * Mathf.Rad2Deg)) * Mathf.Deg2Rad < reach);
		}

		/// <summary>
		/// Checks whether a point is within PathClear of any of a village's paths
		/// </summary>
		/// <param name="point">The point, in meters east and north of the village's middle</param>
		/// <param name="paths">The paths, each a line of points</param>
		/// <returns>True when it is</returns>
		private static bool NearPath(Vector2 point, List<List<Vector2>> paths)
		{
			foreach (List<Vector2> path in paths)
			{
				for (int i = 0; i < path.Count; i++)
				{
					Vector2 a = path[i];
					Vector2 b = ((i + 1 < path.Count) ? path[i + 1] : a);
					if (DistanceToSegment(point, a, b) < PathClear)
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out how far a point is from a line segment
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="a">One end of the segment</param>
		/// <param name="b">The other end</param>
		/// <returns>The distance</returns>
		internal static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
		{
			Vector2 ab = b - a;
			float lengthSquared = ab.sqrMagnitude;
			float t = ((lengthSquared > 0f) ? Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSquared) : 0f);
			return((point - (a + ab * t)).magnitude);
		}

		/// <summary>
		/// Gets a point's angle around the village's middle
		/// </summary>
		/// <param name="point">The point, in meters east and north of the middle</param>
		/// <returns>The angle, from 0 to two pi radians counterclockwise from the east</returns>
		internal static float Angle(Vector2 point)
		{
			float angle = Mathf.Atan2(point.y, point.x);
			return((angle < 0f) ? angle + 2f * Mathf.PI : angle);
		}

		/// <summary>
		/// Turns a point in a pen's frame by its yaw, the way FarmPlots.Turn does, east and north
		/// </summary>
		/// <param name="local">The point, across and along the pen</param>
		/// <param name="yaw">The pen's yaw, in degrees</param>
		/// <returns>The turned point</returns>
		private static Vector2 Turn(Vector2 local, float yaw)
		{
			Vector3 turned = FarmPlots.Turn(new Vector3(local.x, 0f, local.y), yaw);
			return(new Vector2(turned.x, turned.z));
		}

		/// <summary>
		/// Adds a stretch of the way around to a list, split in two where it runs past the east
		/// </summary>
		/// <param name="spans">The list</param>
		/// <param name="from">Where it starts, from 0 to two pi radians</param>
		/// <param name="to">Where it ends, from 0 to two pi radians, before from when it runs past the east</param>
		private static void AddSpan(List<Span> spans, float from, float to)
		{
			if (to >= from)
			{
				spans.Add(new Span { From = from, To = to });
				return;
			}
			spans.Add(new Span { From = from, To = 2f * Mathf.PI });
			spans.Add(new Span { From = 0f, To = to });
		}

		/// <summary>
		/// Works out the stretches of the way around that none of a list's stretches covers
		/// </summary>
		/// <param name="taken">The stretches covered, none running past the east</param>
		/// <returns>The stretches left, in order from the east</returns>
		private static List<Span> Complement(List<Span> taken)
		{
			List<Span> sorted = new List<Span>(taken);
			sorted.Sort((Span x, Span y) => x.From.CompareTo(y.From));
			List<Span> free = new List<Span>();
			float at = 0f;
			foreach (Span span in sorted)
			{
				if (span.From > at)
				{
					free.Add(new Span { From = at, To = span.From });
				}
				at = Mathf.Max(at, span.To);
			}
			if (at < 2f * Mathf.PI)
			{
				free.Add(new Span { From = at, To = 2f * Mathf.PI });
			}
			return(free);
		}

		/// <summary>
		/// Puts up a village's stake wall once its ground is reshaped and its pens built (see Lay) - each stake wall set
		/// into the ground under it, those but a pen's left out where they'd stand in the water or in a building, and
		/// the log saying what each building in the way was
		/// </summary>
		/// <param name="farm">The village's middle</param>
		/// <param name="radius">How far its wall stands from its middle, in meters</param>
		/// <param name="pens">Its pens, of which those against the wall have the wall along their backs</param>
		/// <param name="legs">Its paths</param>
		public static void Build(Vector3 farm, float radius, List<FarmPens.Pen> pens, List<List<Vector3>> legs)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(Prefab);
			if (prefab == null)
			{
				Plugin.Log.LogWarning("Couldn't find the " + Prefab + " prefab to wall the village at " + farm.ToString("F0"));
				return;
			}
			if (radius <= 0f)
			{
				Plugin.Log.LogWarning("The village at " + farm.ToString("F0") + " has no fence distance noted to put its stake wall at");
				return;
			}
			List<PenBack> backs = new List<PenBack>();
			foreach (FarmPens.Pen pen in pens)
			{
				if (pen.AgainstWall)
				{
					backs.Add(new PenBack { Center = new Vector2(pen.Center.x - farm.x, pen.Center.z - farm.z), Yaw = pen.Yaw, Half = FarmPens.Half(pen.Animal) });
				}
			}
			List<List<Vector2>> paths = legs.ConvertAll((List<Vector3> leg) => leg.ConvertAll((Vector3 point) => new Vector2(point.x - farm.x, point.z - farm.z)));
			List<Piece> pieces = Lay(radius, backs, paths, () => Random.Range(0f, 2f * Mathf.PI));
			float water = ZoneSystem.instance.m_waterLevel;
			int built = 0;
			int wet = 0;
			Dictionary<string, int> blockedBy = new Dictionary<string, int>();
			foreach (Piece piece in pieces)
			{
				Vector3 center = farm + new Vector3(piece.Center.x, 0f, piece.Center.y);
				Quaternion rotation = Quaternion.Euler(0f, piece.Yaw, 0f);
				Vector3 along = rotation * Vector3.right * (PieceLength / 2f);
				float ground = Mathf.Min(ZoneSystem.instance.GetGroundHeight(center), Mathf.Min(ZoneSystem.instance.GetGroundHeight(center - along), ZoneSystem.instance.GetGroundHeight(center + along)));
				center.y = ground - Sink;
				if (!piece.PenBack)
				{
					if (ground < water)
					{
						wet++;
						continue;
					}
					string blocker = InTheWay(center, rotation, pens);
					if (blocker != null)
					{
						blockedBy[blocker] = (blockedBy.TryGetValue(blocker, out int count) ? count : 0) + 1;
						continue;
					}
				}
				VillageRecords.MarkBuilt(Object.Instantiate(prefab, center, rotation));
				built++;
			}
			int blocked = 0;
			List<string> blockers = new List<string>();
			foreach (KeyValuePair<string, int> entry in blockedBy)
			{
				blocked += entry.Value;
				blockers.Add(entry.Value + " by " + entry.Key);
			}
			Plugin.Log.LogInfo("Put up " + built + " stake walls " + radius.ToString("F0") + "m around the village at " + farm.ToString("F0") + ", " + backs.Count + " pens backing onto them, leaving out " + wet + " in the water and " + blocked + " in the way of a building" + ((blockers.Count > 0) ? " (" + string.Join(", ", blockers) + ")" : ""));
		}

		/// <summary>
		/// The layer of what keeps a stake wall from going up - building pieces. The wall runs on through rocks
		/// </summary>
		private static int blockMask;

		/// <summary>
		/// Finds the building piece standing where a stake wall would go - but not another stake wall or a piece of a
		/// pen's fence, wall or gate, which the wall meets at a pen's back corners
		/// </summary>
		/// <param name="foot">Where the stake wall's foot would stand</param>
		/// <param name="rotation">Which way it would be turned</param>
		/// <param name="pens">The village's pens</param>
		/// <returns>The prefab name of what's in the way, or null when nothing is</returns>
		private static string InTheWay(Vector3 foot, Quaternion rotation, List<FarmPens.Pen> pens)
		{
			if (blockMask == 0)
			{
				blockMask = LayerMask.GetMask("piece");
			}
			foreach (Collider collider in Physics.OverlapBox(foot + Vector3.up * (ClearLift + ClearHalf.y), ClearHalf, rotation, blockMask, QueryTriggerInteraction.Ignore))
			{
				ZNetView view = collider.GetComponentInParent<ZNetView>();
				GameObject root = ((view != null) ? view.gameObject : collider.gameObject);
				string name = Utils.GetPrefabName(root);
				if (name == Prefab || pens.Exists((FarmPens.Pen pen) => FarmPens.OnFence(pen, root.transform.position)))
				{
					continue;
				}
				return(name);
			}
			return(null);
		}
	}
}
