using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A harbor blueprint's deck and where bridges can join it, which its signs reading Bridge mark
	/// </summary>
	/// <remarks>
	/// A deck is made of tiles 6 meters on a side, each with 2 large beams under its planks (see Bridge.blueprint), all of a
	/// deck's running the same way. A bridge leaving the way they run meets them end to end, and one leaving the other way
	/// has its own under the ends of the deck's planks, so either way each holds the other up
	/// </remarks>
	internal class HarborDeck
	{
		/// <summary>
		/// How long a tile is, and how far apart the 2 beams under it are, in meters
		/// </summary>
		internal const float Tile = 6f;
		private const float BeamsApart = 4.2f;

		/// <summary>
		/// How far a deck's top stands over the middles of the beams under its planks, how near the lowest of the large
		/// beams another's height has to be to be one of those, and half a large beam's length and thickness, in meters
		/// </summary>
		internal const float TopOverBeams = 1.2f;
		private const float SameHeight = 0.2f;
		private const float HalfBeam = 3f;
		private const float HalfThick = 0.4f;

		/// <summary>
		/// What a sign marking where a bridge can join reads, in any case
		/// </summary>
		private const string BridgeSign = "Bridge";
		internal const string SignPrefab = "sign";

		/// <summary>
		/// How high over the water a harbor's decks' tops stand, in meters
		/// </summary>
		internal const float DeckAbove = 4f;

		/// <summary>
		/// What the signs of a Valkyrie Roost read, in any case - in the middle of each perch, and where a valkyrie lands
		/// for her rider
		/// </summary>
		private const string ValkyrieSign = "Valkyrie";
		private const string LandingSign = "Landing";

		/// <summary>
		/// A place a bridge can join - the middle of a tile's side at the deck's edge, or of the deck's own (see Centered),
		/// level with its top, and the way out
		/// </summary>
		internal struct Joint
		{
			public Vector3 Spot;
			public Vector3 Outward;
		}

		/// <summary>
		/// The blueprint's pieces, with the bridge, valkyrie, landing and idle signs and their poles left out
		/// </summary>
		public readonly List<VillageBlueprints.Part> Parts;

		/// <summary>
		/// The spots marked for the Watch to stand guard at, in the blueprint, and which way each faces, read as every
		/// city's are (see CityPlan.SignMarkers)
		/// </summary>
		internal readonly List<KeyValuePair<Vector3, Quaternion>> IdleSpots;

		/// <summary>
		/// The marked places, in the signs' order in the blueprint
		/// </summary>
		public readonly List<Joint> Joints = new List<Joint>();

		/// <summary>
		/// Whether the marked places are in the middle of sides an even number of tiles long, between two tiles. A harbor
		/// moves such a deck half a tile along those sides to line them up with its grid (see HarborPlot), which only suits
		/// every bridge when they're all in the middle of a side and leave the same way or opposite ways
		/// </summary>
		internal readonly bool Centered;

		/// <summary>
		/// Everywhere a bridge can join - the marked places, or the middle of each of the 4 sides when none is marked
		/// </summary>
		internal List<Joint> Connections => ((Joints.Count > 0) ? Joints : new List<Joint> { MiddleOf(Vector3.right), MiddleOf(Vector3.left), MiddleOf(Vector3.forward), MiddleOf(Vector3.back) });

		/// <summary>
		/// The lowest x, y and z of the middles of the beams under the planks, and the highest
		/// </summary>
		public readonly Vector3 Low;
		public readonly Vector3 High;

		/// <summary>
		/// The way those beams run
		/// </summary>
		internal readonly Vector3 Along;

		/// <summary>
		/// How high the deck's top is in the blueprint
		/// </summary>
		internal float Top => Low.y + TopOverBeams;

		/// <summary>
		/// Reads a blueprint's deck
		/// </summary>
		/// <param name="parts">The blueprint's pieces, among them at least one large beam</param>
		/// <param name="low">The lowest x, y and z of the middles of the beams under its planks</param>
		/// <param name="high">The highest</param>
		/// <param name="along">The way those beams run</param>
		private HarborDeck(List<VillageBlueprints.Part> parts, Vector3 low, Vector3 high, Vector3 along)
		{
			Low = low;
			High = high;
			Along = along;
			HashSet<VillageBlueprints.Part> markers = new HashSet<VillageBlueprints.Part>();
			Centered = AllCentered(parts.FindAll((VillageBlueprints.Part part) => Reads(part, BridgeSign)));
			foreach (VillageBlueprints.Part sign in parts)
			{
				bool bridge = Reads(sign, BridgeSign);
				if (!bridge && !Reads(sign, ValkyrieSign) && !Reads(sign, LandingSign))
				{
					continue;
				}
				markers.Add(sign);
				CityPlan.PoleUnder(parts, sign, markers);
				if (bridge)
				{
					Joints.Add(JointAt(parts, (Centered ? (Low + High) / 2f : sign.Position), Cardinal(sign.Rotation * Vector3.forward), Centered));
				}
			}
			IdleSpots = CityPlan.SignMarkers(parts, markers, CityPlan.IdleSign);
			Parts = parts.FindAll((VillageBlueprints.Part part) => !markers.Contains(part));
		}

		/// <summary>
		/// Checks whether bridge signs all stand nearer the middle of their side than the middle of a tile, on sides an even
		/// number of tiles long that face the same way or opposite ways
		/// </summary>
		/// <param name="signs">The signs</param>
		/// <returns>True when they do, false with no signs</returns>
		private bool AllCentered(List<VillageBlueprints.Part> signs)
		{
			if (signs.Count == 0)
			{
				return(false);
			}
			Vector3 side = SideOf(Cardinal(signs[0].Rotation * Vector3.forward));
			if (TilesAlong(side, out _) % 2 != 0)
			{
				return(false);
			}
			float middle = Vector3.Dot((Low + High) / 2f, side);
			return(signs.TrueForAll((VillageBlueprints.Part sign) => Vector3.Dot(SideOf(Cardinal(sign.Rotation * Vector3.forward)), side) > 0.5f && Mathf.Abs(Vector3.Dot(sign.Position, side) - middle) < Tile / 4f));
		}

		/// <summary>
		/// Gives the way a side of the deck runs
		/// </summary>
		/// <param name="outward">The way out from the deck there, along x or z</param>
		/// <returns>The way along x or z, never negative</returns>
		internal static Vector3 SideOf(Vector3 outward)
		{
			return(new Vector3(Mathf.Abs(outward.z), 0f, Mathf.Abs(outward.x)));
		}

		/// <summary>
		/// Counts the deck's tiles along a side
		/// </summary>
		/// <param name="side">The way the side runs</param>
		/// <param name="first">Set to how far along it the first tile's middle is</param>
		/// <returns>How many, at least 1</returns>
		private int TilesAlong(Vector3 side, out float first)
		{
			// Along the beams a tile's middle is its beams', and across them it's halfway between the two
			float inset = ((Vector3.Dot(side, Along) > 0.5f) ? 0f : BeamsApart / 2f);
			first = Vector3.Dot(Low, side) + inset;
			return(Mathf.Max(0, Mathf.RoundToInt((Vector3.Dot(High, side) - inset - first) / Tile)) + 1);
		}

		/// <summary>
		/// Checks whether a piece is a sign with a text
		/// </summary>
		/// <param name="part">The piece</param>
		/// <param name="text">The text, in any case</param>
		/// <returns>True when it is</returns>
		private static bool Reads(VillageBlueprints.Part part, string text)
		{
			return(part.Prefab == SignPrefab && string.Equals(part.Text.Trim(), text, System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Finds a blueprint's deck
		/// </summary>
		/// <param name="parts">The blueprint's pieces</param>
		/// <returns>The deck, or null when none of the large beams that hold one up are among them</returns>
		internal static HarborDeck Find(List<VillageBlueprints.Part> parts)
		{
			List<VillageBlueprints.Part> beams = parts.FindAll(IsLargeBeam);
			if (beams.Count == 0)
			{
				return(null);
			}
			float lowest = float.MaxValue;
			foreach (VillageBlueprints.Part beam in beams)
			{
				lowest = Mathf.Min(lowest, beam.Position.y);
			}
			beams.RemoveAll((VillageBlueprints.Part beam) => beam.Position.y > lowest + SameHeight);
			Vector3 low = beams[0].Position;
			Vector3 high = beams[0].Position;
			foreach (VillageBlueprints.Part beam in beams)
			{
				low = Vector3.Min(low, beam.Position);
				high = Vector3.Max(high, beam.Position);
			}
			Vector3 way = Cardinal(beams[0].Rotation * Vector3.right);
			return(new HarborDeck(parts, low, high, new Vector3(Mathf.Abs(way.x), 0f, Mathf.Abs(way.z))));
		}

		/// <summary>
		/// Finds where a bridge joins the middle of one of the deck's sides
		/// </summary>
		/// <param name="outward">The way out from the deck there, along x or z</param>
		/// <returns>The place</returns>
		internal Joint MiddleOf(Vector3 outward)
		{
			return(JointAt(Parts, (Low + High) / 2f, outward, false));
		}

		/// <summary>
		/// Finds where a bridge joins nearest a spot - lined up with the deck's tiles, at the edge of the row it leaves
		/// </summary>
		/// <param name="parts">The blueprint's pieces</param>
		/// <param name="near">The spot</param>
		/// <param name="outward">The way out from the deck there, along x or z</param>
		/// <param name="exact">Whether it joins right at the spot instead of lined up with a tile</param>
		/// <returns>The place</returns>
		private Joint JointAt(List<VillageBlueprints.Part> parts, Vector3 near, Vector3 outward, bool exact)
		{
			Vector3 side = SideOf(outward);
			int tiles = TilesAlong(side, out float first);
			float middle = Vector3.Dot(near, side);
			if (!exact)
			{
				middle = first + Tile * Mathf.Clamp(Mathf.RoundToInt((middle - first) / Tile), 0, tiles - 1);
			}
			float edge = Edge(parts.FindAll((VillageBlueprints.Part part) => Mathf.Abs(Vector3.Dot(part.Position, side) - middle) < Tile / 2f), outward, Top);
			return(new Joint { Spot = side * middle + outward * edge + Vector3.up * Top, Outward = outward });
		}

		/// <summary>
		/// Works out how far out a deck reaches one way
		/// </summary>
		/// <param name="parts">The pieces</param>
		/// <param name="outward">The way</param>
		/// <param name="top">How high the deck's top is, over which beams aren't the deck's</param>
		/// <returns>How far along that way its edge is from the pieces' origin</returns>
		internal static float Edge(List<VillageBlueprints.Part> parts, Vector3 outward, float top)
		{
			float edge = float.MinValue;
			foreach (VillageBlueprints.Part beam in parts)
			{
				if (IsLargeBeam(beam) && beam.Position.y < top)
				{
					float share = Mathf.Abs(Vector3.Dot(beam.Rotation * Vector3.right, outward));
					edge = Mathf.Max(edge, Vector3.Dot(beam.Position, outward) + Mathf.Lerp(HalfThick, HalfBeam, share));
				}
			}
			return(edge);
		}

		/// <summary>
		/// Checks whether a piece is one of the Dvergr's large beams, the game's or Dvergr Build Pieces' copy
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool IsLargeBeam(VillageBlueprints.Part part)
		{
			return(part.Prefab == "dvergrprops_wood_beam" || part.Prefab == "DvergrWoodBeamLarge");
		}

		/// <summary>
		/// Picks whichever way along x or z a direction is nearest to
		/// </summary>
		/// <param name="way">The direction</param>
		/// <returns>The way, of length one</returns>
		internal static Vector3 Cardinal(Vector3 way)
		{
			return((Mathf.Abs(way.x) > Mathf.Abs(way.z)) ? new Vector3(Mathf.Sign(way.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(way.z)));
		}
	}
}
