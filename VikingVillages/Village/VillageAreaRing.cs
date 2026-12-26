using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Draws a village's rings (see VillageArea) - marks turning slowly around each of its zones, only where they're
	/// outside its other zones, so rings that overlap show as one outline around all of them rather than circles
	/// crossing each other
	/// </summary>
	/// <remarks>
	/// The marks are placed the way the game's CircleProjector.Update places them, on the ground and turned along it. The
	/// parts of each ring that show are worked out only when the zones change (see OutlineArcs), and a zone the others
	/// cover has no ring
	/// </remarks>
	internal class VillageAreaRing : MonoBehaviour
	{
		/// <summary>
		/// How far inside another ring a mark has to be before it's hidden, in meters, so marks right where the rings
		/// cross stay shown and the outline doesn't break there
		/// </summary>
		private const float InsideMargin = 0.25f;

		/// <summary>
		/// How many frames the marks take turns over to look for the ground under them - a mark moves about a centimeter
		/// a frame, so the height it found last still fits
		/// </summary>
		private const int GroundTurns = 4;

		/// <summary>
		/// How much farther than the next mark along the ground is looked for past an arc's ends, so rounding never
		/// leaves a mark that shows without the ground on both sides of it
		/// </summary>
		private const float NextSlack = 1.01f;

		/// <summary>
		/// How far above a ring the rays looking for the ground start, and how far down they go, in meters - the game's
		/// </summary>
		private const float RayRise = 500f;
		private const float RayLength = 1000f;

		/// <summary>
		/// The ring around one zone - where its marks show, how far it turns between marks and each second, and for each
		/// place around it the mark there, or null while it's hidden, and the height of the ground, once it's known
		/// </summary>
		private class Ring
		{
			public Vector3 Center;
			public float Radius;
			public List<OutlineArcs.Arc> Arcs;
			public float Step;
			public float Speed;
			public GameObject[] Marks;
			public float[] Heights;
			public bool[] Known;
		}

		/// <summary>
		/// The mark the rings are drawn with, how far apart the marks are at most, in meters, and the layers of the
		/// ground they lie on
		/// </summary>
		private GameObject prefab;
		private float spacing;
		private int mask;

		/// <summary>
		/// The village's zones the rings were made for, the rings, and the hidden marks kept to show again
		/// </summary>
		private List<Village.Zone> zones;
		private readonly List<Ring> rings = new List<Ring>();
		private readonly Stack<GameObject> spare = new Stack<GameObject>();

		/// <summary>
		/// Sets what the rings are drawn with
		/// </summary>
		/// <param name="mark">The mark</param>
		/// <param name="apart">How far apart the marks are at most, in meters</param>
		/// <param name="ground">The layers of the ground they lie on</param>
		public void Init(GameObject mark, float apart, int ground)
		{
			prefab = mark;
			spacing = apart;
			mask = ground;
		}

		/// <summary>
		/// Sets the zones to draw the rings around, making the rings again when the zones have changed
		/// </summary>
		/// <param name="now">The village's zones, in a list that's never changed itself</param>
		public void SetZones(List<Village.Zone> now)
		{
			if (ReferenceEquals(now, zones))
			{
				return;
			}
			// The village makes a new list whenever any of its data changes, mostly with the same zones in it
			bool same = (zones != null && OutlineArcs.SameZones(now, zones));
			zones = now;
			if (same)
			{
				return;
			}
			long start = PerfLog.Start();
			foreach (Ring ring in rings)
			{
				for (int i = 0; i < ring.Marks.Length; i++)
				{
					Hide(ring, i);
				}
			}
			rings.Clear();
			for (int i = 0; i < zones.Count; i++)
			{
				List<OutlineArcs.Arc> arcs = OutlineArcs.Outside(zones, i, InsideMargin);
				if (arcs.Count == 0)
				{
					continue;
				}
				int count = VillageArea.Segments(zones[i].Radius, spacing);
				rings.Add(new Ring { Center = zones[i].Center, Radius = zones[i].Radius, Arcs = arcs, Step = OutlineArcs.Turn / count, Speed = VillageArea.TurnSpeed(zones[i].Radius), Marks = new GameObject[count], Heights = new float[count], Known = new bool[count] });
			}
			PerfLog.End(PerfLog.ModGroup, "VillageArea outline arcs", start);
		}

		/// <summary>
		/// Moves every ring's marks along
		/// </summary>
		private void LateUpdate()
		{
			long start = PerfLog.Start();
			foreach (Ring ring in rings)
			{
				float turned = Time.time * ring.Speed;
				FindGround(ring, turned);
				PlaceMarks(ring, turned);
			}
			PerfLog.End(PerfLog.ModGroup, "VillageArea outline", start);
		}

		/// <summary>
		/// Finds the height of the ground at a ring's marks that show and the next ones past them, which the marks at the
		/// ends of an arc are turned by - at once for one that has just come that close, and in turns for the rest
		/// </summary>
		/// <param name="ring">The ring</param>
		/// <param name="turned">How far the ring has turned, in radians</param>
		private void FindGround(Ring ring, float turned)
		{
			for (int i = 0; i < ring.Marks.Length; i++)
			{
				float angle = i * ring.Step + turned;
				if (!OutlineArcs.Contains(ring.Arcs, angle, ring.Step * NextSlack))
				{
					ring.Known[i] = false;
					continue;
				}
				if (ring.Known[i] && (i + Time.frameCount) % GroundTurns != 0)
				{
					continue;
				}
				Vector3 point = ring.Center + new Vector3(Mathf.Sin(angle) * ring.Radius, 0f, Mathf.Cos(angle) * ring.Radius);
				bool found = Physics.Raycast(point + Vector3.up * RayRise, Vector3.down, out RaycastHit hit, RayLength, mask);
				ring.Heights[i] = (found ? hit.point.y : ring.Center.y);
				ring.Known[i] = true;
			}
		}

		/// <summary>
		/// Shows a ring's marks inside its arcs, on the ground and turned along the line between the marks either side,
		/// and hides the rest
		/// </summary>
		/// <param name="ring">The ring</param>
		/// <param name="turned">How far the ring has turned, in radians</param>
		private void PlaceMarks(Ring ring, float turned)
		{
			int count = ring.Marks.Length;
			// How far apart the marks either side of a mark are across the ground
			float across = 2f * ring.Radius * Mathf.Sin(ring.Step);
			for (int i = 0; i < count; i++)
			{
				float angle = i * ring.Step + turned;
				if (!OutlineArcs.Contains(ring.Arcs, angle, 0f))
				{
					Hide(ring, i);
					continue;
				}
				float sine = Mathf.Sin(angle);
				float cosine = Mathf.Cos(angle);
				float rise = ring.Heights[(i + 1) % count] - ring.Heights[(i + count - 1) % count];
				Vector3 position = new Vector3(ring.Center.x + sine * ring.Radius, ring.Heights[i], ring.Center.z + cosine * ring.Radius);
				Quaternion rotation = Quaternion.LookRotation(new Vector3(cosine * across, rise, -sine * across), Vector3.up);
				if (ring.Marks[i] == null)
				{
					ring.Marks[i] = TakeMark();
				}
				ring.Marks[i].transform.SetPositionAndRotation(position, rotation);
			}
		}

		/// <summary>
		/// Takes a hidden mark to show, or makes one when there are none
		/// </summary>
		/// <returns>The mark, shown</returns>
		private GameObject TakeMark()
		{
			if (spare.Count == 0)
			{
				return(Instantiate(prefab, transform));
			}
			GameObject mark = spare.Pop();
			mark.SetActive(true);
			return(mark);
		}

		/// <summary>
		/// Hides the mark at a place around a ring, when it has one, keeping it to show again
		/// </summary>
		/// <param name="ring">The ring</param>
		/// <param name="place">The place around it</param>
		private void Hide(Ring ring, int place)
		{
			GameObject mark = ring.Marks[place];
			if (mark == null)
			{
				return;
			}
			mark.SetActive(false);
			spare.Push(mark);
			ring.Marks[place] = null;
		}
	}
}
