using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Works out which of a harbor's pieces the game's support rules would break, following WearNTear.UpdateSupport, for
	/// the large Dvergr beams and poles and the tall marble pillars its decks and bridges are made of
	/// </summary>
	internal static class HarborSupport
	{
		/// <summary>
		/// How strong the pieces' support is at most, the least a beam or pole needs, and how much of it each meter takes,
		/// which is the same for them sideways and down - the numbers of WearNTear's Iron, which those prefabs are
		/// </summary>
		private const float MaxSupport = 1500f;
		private const float MinSupport = 20f;
		private const float LossPerMeter = 1f / 13f;

		/// <summary>
		/// How far apart pieces can be and still touch, as the game looks for others in a box 0.3 meters larger each way
		/// </summary>
		private const float TouchGap = 0.15f;

		/// <summary>
		/// How far apart two pieces under another have to be to hold it up between them, in degrees around it
		/// </summary>
		private const float BetweenAngle = 100f;

		/// <summary>
		/// A piece that holds another up - its number, the share of its support it passes on, and which way it is
		/// </summary>
		private struct Holder
		{
			public int Piece;
			public float Share;
			public bool Under;
			public Vector2 Way;
		}

		/// <summary>
		/// Lists the pieces that would break
		/// </summary>
		/// <param name="parts">The harbor's pieces, whose tall marble pillars stand on the seabed</param>
		/// <returns>The beams and poles that would, whatever else is among the pieces left out</returns>
		internal static List<VillageBlueprints.Part> Breaking(List<VillageBlueprints.Part> parts)
		{
			List<VillageBlueprints.Part> pieces = parts.FindAll((VillageBlueprints.Part part) => HalfSize(part) != Vector3.zero);
			List<Holder>[] holders = new List<Holder>[pieces.Count];
			float[] support = new float[pieces.Count];
			for (int i = 0; i < pieces.Count; i++)
			{
				support[i] = MaxSupport;
				holders[i] = (HarborTryLayout.IsPillar(pieces[i]) ? null : Holders(pieces, i));
			}
			// Every piece starts at the most and settles down to what it's held up by, as in the game
			bool changed = true;
			while (changed)
			{
				changed = false;
				for (int i = 0; i < pieces.Count; i++)
				{
					if (holders[i] == null || support[i] == 0f)
					{
						continue;
					}
					float held = Held(holders[i], support);
					held = ((held < MinSupport) ? 0f : held);
					changed |= support[i] - held > 0.001f;
					support[i] = held;
				}
			}
			List<VillageBlueprints.Part> breaking = new List<VillageBlueprints.Part>();
			for (int i = 0; i < pieces.Count; i++)
			{
				if (support[i] == 0f)
				{
					breaking.Add(pieces[i]);
				}
			}
			return(breaking);
		}

		/// <summary>
		/// Works out a piece's support from what holds it up - the best any one gives, or the middle of what two under it
		/// on either side do
		/// </summary>
		/// <param name="holders">What holds it up</param>
		/// <param name="support">Every piece's support</param>
		/// <returns>Its support</returns>
		private static float Held(List<Holder> holders, float[] support)
		{
			float best = 0f;
			for (int i = 0; i < holders.Count; i++)
			{
				float first = support[holders[i].Piece] * holders[i].Share;
				best = Mathf.Max(best, first);
				for (int j = i + 1; holders[i].Under && j < holders.Count; j++)
				{
					float middle = (first + support[holders[j].Piece] * holders[j].Share) / 2f;
					if (holders[j].Under && support[holders[i].Piece] > 0f && support[holders[j].Piece] > 0f && middle > best && Angle(holders[i].Way, holders[j].Way) >= BetweenAngle)
					{
						best = middle;
					}
				}
			}
			return(best);
		}

		/// <summary>
		/// Lists what touches a piece
		/// </summary>
		/// <param name="pieces">All the pieces</param>
		/// <param name="piece">The piece's number</param>
		/// <returns>What holds it up</returns>
		private static List<Holder> Holders(List<VillageBlueprints.Part> pieces, int piece)
		{
			List<Holder> holders = new List<Holder>();
			Vector3 middle = pieces[piece].Position;
			Vector3 reach = HalfSize(pieces[piece]) + Vector3.one * TouchGap;
			for (int i = 0; i < pieces.Count; i++)
			{
				Vector3 half = HalfSize(pieces[i]);
				Vector3 apart = pieces[i].Position - middle;
				if (i == piece || Mathf.Abs(apart.x) > reach.x + half.x || Mathf.Abs(apart.y) > reach.y + half.y || Mathf.Abs(apart.z) > reach.z + half.z)
				{
					continue;
				}
				Vector3 nearest = Vector3.Max(Vector3.Min(Vector3.zero, apart + half), apart - half);
				holders.Add(new Holder { Piece = i, Share = 1f - LossPerMeter * (apart.magnitude + 0.1f), Under = nearest.y < 0.05f, Way = new Vector2(nearest.x, nearest.z) });
			}
			return(holders);
		}

		/// <summary>
		/// Works out the angle between two ways
		/// </summary>
		/// <param name="first">One way</param>
		/// <param name="second">The other</param>
		/// <returns>The angle in degrees, 0 when either has no length</returns>
		private static float Angle(Vector2 first, Vector2 second)
		{
			float lengths = first.magnitude * second.magnitude;
			return((lengths < 0.0001f) ? 0f : Mathf.Acos(Mathf.Clamp(Vector2.Dot(first, second) / lengths, -1f, 1f)) * Mathf.Rad2Deg);
		}

		/// <summary>
		/// Gives how far a piece reaches from its middle, from its prefab's collider
		/// </summary>
		/// <param name="part">The piece, turned by quarter turns</param>
		/// <returns>How far each way, or 0 for a piece decks and bridges aren't held up by</returns>
		private static Vector3 HalfSize(VillageBlueprints.Part part)
		{
			if (HarborTryLayout.IsPillar(part))
			{
				return(new Vector3(1f, 4f, 1f));
			}
			if (part.Prefab == "dvergrprops_wood_pole" || part.Prefab == "DvergrWoodPoleLarge")
			{
				return(new Vector3(0.4f, 2f, 0.4f));
			}
			if (!HarborDeck.IsLargeBeam(part))
			{
				return(Vector3.zero);
			}
			Vector3 along = part.Rotation * Vector3.right;
			return(new Vector3(Mathf.Lerp(0.4f, 3f, Mathf.Abs(along.x)), Mathf.Lerp(0.4f, 3f, Mathf.Abs(along.y)), Mathf.Lerp(0.4f, 3f, Mathf.Abs(along.z))));
		}
	}
}
