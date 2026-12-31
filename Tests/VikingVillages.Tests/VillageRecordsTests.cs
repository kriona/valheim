using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a village's noted pieces are written and read, told apart from what stands, and how its houses are
	/// judged standing or in ruins
	/// </summary>
	public class VillageRecordsTests
	{
		/// <summary>
		/// One step of a written angle - a 65536th of a turn, in degrees
		/// </summary>
		private const float AngleStep = 360f / 65536f;

		/// <summary>
		/// Has prefab 111 be a fence section, which is lowered onto the ground, and 444 a wall, which isn't
		/// </summary>
		static VillageRecordsTests()
		{
			VillageSupport.SettlesByPrefab[111] = VillageSupport.SettlesOnGround("wood_fence");
			VillageSupport.SettlesByPrefab[444] = VillageSupport.SettlesOnGround("woodwall");
		}

		/// <summary>
		/// Checks that angles are written as 65536ths of a turn, wrapping angles below zero or past a full turn
		/// </summary>
		/// <param name="degrees">The angle, in degrees</param>
		/// <param name="expected">The angle as written</param>
		[Theory]
		[InlineData(0f, 0)]
		[InlineData(90f, 16384)]
		[InlineData(180f, 32768)]
		[InlineData(270f, 49152)]
		[InlineData(360f, 0)]
		[InlineData(450f, 16384)]
		[InlineData(-90f, 49152)]
		[InlineData(-360f, 0)]
		public void AngleWritesFractionsOfATurn(float degrees, int expected)
		{
			Assert.Equal(expected, VillageRecords.Angle(degrees));
		}

		/// <summary>
		/// Checks that an angle a hair short of a full turn wraps round to zero rather than overflowing
		/// </summary>
		[Fact]
		public void AngleWrapsJustShortOfAFullTurn()
		{
			Assert.Equal(0, VillageRecords.Angle(359.999f));
		}

		/// <summary>
		/// Checks that pieces read back where they stood, to the centimeter, and facing the way they faced, to a step of
		/// the written angles, in the order they were written
		/// </summary>
		[Fact]
		public void PiecesReadBackWhereTheyStood()
		{
			Vector3 origin = new Vector3(1000f, 30f, -2000f);
			List<VillageRecords.WrittenPiece> pieces = new List<VillageRecords.WrittenPiece>
			{
				Piece(111, new Vector3(1012.343f, 31.502f, -1987.658f), new Vector3(0f, 90.5f, 0f), 4),
				Piece(222, new Vector3(990.001f, 29.997f, -2003.212f), new Vector3(10f, 271.25f, 359.5f), 7),
				Piece(111, new Vector3(1000f, 30f, -2000f), new Vector3(45f, 0f, 180f), 4)
			};
			List<VillageRecords.WrittenPiece> read = VillageRecords.Decode(VillageRecords.Encode(origin, pieces));
			Assert.Equal(pieces.Count, read.Count);
			for (int i = 0; i < pieces.Count; i++)
			{
				Assert.Equal(pieces[i].Prefab, read[i].Prefab);
				AssertNear(pieces[i].Position, read[i].Position, 0.005f);
				AssertSameAngles(pieces[i].Angles, read[i].Angles);
			}
		}

		/// <summary>
		/// Checks that each prefab's wood is written once, so every piece of a prefab reads back with the wood of the
		/// first of them written, and two prefabs keep a wood of their own
		/// </summary>
		[Fact]
		public void EachPrefabKeepsItsWood()
		{
			Vector3 origin = Vector3.zero;
			List<VillageRecords.WrittenPiece> pieces = new List<VillageRecords.WrittenPiece>
			{
				Piece(111, new Vector3(1f, 0f, 0f), Vector3.zero, 4),
				Piece(222, new Vector3(2f, 0f, 0f), Vector3.zero, 7),
				Piece(111, new Vector3(3f, 0f, 0f), Vector3.zero, 99)
			};
			List<VillageRecords.WrittenPiece> read = VillageRecords.Decode(VillageRecords.Encode(origin, pieces));
			Assert.Equal(new[] { 111, 222, 111 }, read.ConvertAll((VillageRecords.WrittenPiece piece) => piece.Prefab));
			Assert.Equal(new[] { 4, 7, 4 }, read.ConvertAll((VillageRecords.WrittenPiece piece) => piece.Wood));
		}

		/// <summary>
		/// Checks that Dvergr Build Pieces' pieces read back with their skins, and one of the game's prefabs with 2 skins
		/// keeps a wood for each
		/// </summary>
		[Fact]
		public void EachSkinReadsBackWithItsWood()
		{
			VillageRecords.WrittenPiece plain = Piece(111, new Vector3(1f, 0f, 0f), Vector3.zero, 4);
			VillageRecords.WrittenPiece dvergr = Piece(111, new Vector3(2f, 0f, 0f), Vector3.zero, 0);
			dvergr.Skin = 1;
			VillageRecords.WrittenPiece half = Piece(111, new Vector3(3f, 0f, 0f), Vector3.zero, 0);
			half.Skin = 11;
			List<VillageRecords.WrittenPiece> read = VillageRecords.Decode(VillageRecords.Encode(Vector3.zero, new List<VillageRecords.WrittenPiece> { plain, dvergr, half, plain }));
			Assert.Equal(new[] { 111, 111, 111, 111 }, read.ConvertAll((VillageRecords.WrittenPiece piece) => piece.Prefab));
			Assert.Equal(new[] { 0, 1, 11, 0 }, read.ConvertAll((VillageRecords.WrittenPiece piece) => piece.Skin));
			Assert.Equal(new[] { 4, 0, 0, 4 }, read.ConvertAll((VillageRecords.WrittenPiece piece) => piece.Wood));
		}

		/// <summary>
		/// Checks that a piece's kind tells one of Dvergr Build Pieces' pieces from the game's piece it's placed as, and
		/// is the game's prefab for the rest
		/// </summary>
		[Fact]
		public void KindTellsSkinsApart()
		{
			int wall = "woodwall".GetStableHashCode();
			PieceRecord plain = new PieceRecord { Prefab = wall, Position = Vector3.one };
			PieceRecord dvergr = new PieceRecord { Prefab = wall, Skin = 1 };
			PieceRecord half = new PieceRecord { Prefab = wall, Skin = 11 };
			Assert.Equal(wall, plain.Kind);
			Assert.NotEqual(plain.Kind, dvergr.Kind);
			Assert.NotEqual(dvergr.Kind, half.Kind);
			Assert.Equal(dvergr.Kind, new PieceRecord { Prefab = wall, Skin = 1, Position = Vector3.one }.Kind);
		}

		/// <summary>
		/// Checks that pieces as far from the generator as a position can be written, either way on each axis, read back
		/// where they stood
		/// </summary>
		[Fact]
		public void PiecesAtTheEdgeOfReachReadBack()
		{
			Vector3 origin = new Vector3(500f, 0f, 500f);
			List<VillageRecords.WrittenPiece> pieces = new List<VillageRecords.WrittenPiece>
			{
				Piece(111, new Vector3(820f, -320f, 180f), Vector3.zero, 1),
				Piece(111, new Vector3(180f, 320f, 820f), Vector3.zero, 1)
			};
			List<VillageRecords.WrittenPiece> read = VillageRecords.Decode(VillageRecords.Encode(origin, pieces));
			Assert.Equal(2, read.Count);
			AssertNear(new Vector3(820f, -320f, 180f), read[0].Position, 0.005f);
			AssertNear(new Vector3(180f, 320f, 820f), read[1].Position, 0.005f);
		}

		/// <summary>
		/// Checks that a piece too far from the generator for its position to be written is left out, rather than read
		/// back somewhere else, and the pieces around it are kept
		/// </summary>
		[Fact]
		public void PiecesOutOfReachAreLeftOut()
		{
			Vector3 origin = new Vector3(500f, 0f, 500f);
			List<VillageRecords.WrittenPiece> pieces = new List<VillageRecords.WrittenPiece>
			{
				Piece(111, new Vector3(510f, 0f, 500f), Vector3.zero, 1),
				Piece(222, new Vector3(900f, 0f, 500f), Vector3.zero, 2),
				Piece(333, new Vector3(500f, 0f, 120f), Vector3.zero, 3),
				Piece(444, new Vector3(490f, 5f, 500f), Vector3.zero, 4)
			};
			List<VillageRecords.WrittenPiece> read = VillageRecords.Decode(VillageRecords.Encode(origin, pieces));
			Assert.Equal(new[] { 111, 444 }, read.ConvertAll((VillageRecords.WrittenPiece piece) => piece.Prefab));
			AssertNear(new Vector3(510f, 0f, 500f), read[0].Position, 0.005f);
			AssertNear(new Vector3(490f, 5f, 500f), read[1].Position, 0.005f);
		}

		/// <summary>
		/// Checks that a piece is in reach of the generator up to 320 meters from it on every axis, and out of reach past
		/// that on any of them
		/// </summary>
		/// <param name="x">How far east of the generator the piece stands, in meters</param>
		/// <param name="y">How far above it</param>
		/// <param name="z">How far north of it</param>
		/// <param name="expected">Whether it's in reach</param>
		[Theory]
		[InlineData(0f, 0f, 0f, true)]
		[InlineData(320f, 320f, 320f, true)]
		[InlineData(-320f, -320f, -320f, true)]
		[InlineData(320.5f, 0f, 0f, false)]
		[InlineData(0f, -320.5f, 0f, false)]
		[InlineData(0f, 0f, 400f, false)]
		public void InReachUpToMaxOffset(float x, float y, float z, bool expected)
		{
			Vector3 origin = new Vector3(100f, 20f, -100f);
			Assert.Equal(expected, VillageRecords.InReach(origin, origin + new Vector3(x, y, z)));
		}

		/// <summary>
		/// Checks that no pieces read back as none
		/// </summary>
		[Fact]
		public void NoPiecesReadBackAsNone()
		{
			Assert.Empty(VillageRecords.Decode(VillageRecords.Encode(Vector3.zero, new List<VillageRecords.WrittenPiece>())));
		}

		/// <summary>
		/// Checks that pieces written by another version read as none, so they're noted again
		/// </summary>
		[Fact]
		public void PiecesOfAnotherVersionReadAsNone()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(2);
			pkg.Write(Vector3.zero);
			pkg.Write(1);
			pkg.Write(111);
			pkg.Write(4);
			pkg.Write(1);
			pkg.Write((ushort)0);
			pkg.Write((short)100);
			pkg.Write((short)0);
			pkg.Write((short)0);
			pkg.Write((ushort)0);
			pkg.Write((ushort)0);
			pkg.Write((ushort)0);
			Assert.Empty(VillageRecords.Decode(pkg.GetArray()));
		}

		/// <summary>
		/// Checks that a noted piece stands only when one of its prefab stands within half a meter of where it stood
		/// </summary>
		/// <param name="prefab">The prefab of the piece standing</param>
		/// <param name="x">How far east of where the noted piece stood it stands, in meters</param>
		/// <param name="expected">Whether the noted piece stands</param>
		[Theory]
		[InlineData(111, 0f, true)]
		[InlineData(111, 0.5f, true)]
		[InlineData(111, 0.51f, false)]
		[InlineData(222, 0f, false)]
		public void StandsWithinHalfAMeter(int prefab, float x, bool expected)
		{
			StandingPieces standing = Standing(prefab, new Vector3(30f, 0f, 30f), new Vector3(10f + x, 2f, 10f));
			PieceRecord record = new PieceRecord { Prefab = 111, Position = new Vector3(10f, 2f, 10f) };
			Assert.Equal(expected, VillageRecords.Stands(standing, record));
		}

		/// <summary>
		/// Checks that a noted piece stands when one of its prefab stands straight below where it was noted, by no more
		/// than a fence section is lowered onto the ground, but not above it, too far below, or off to the side
		/// </summary>
		/// <param name="x">How far east of where the noted piece stood it stands, in meters</param>
		/// <param name="down">How far below where the noted piece stood it stands, in meters</param>
		/// <param name="expected">Whether the noted piece stands</param>
		[Theory]
		[InlineData(0f, 1.6f, true)]
		[InlineData(0.3f, 2.4f, true)]
		[InlineData(0f, 2.6f, false)]
		[InlineData(0f, -1.6f, false)]
		[InlineData(1f, 1.6f, false)]
		public void StandsWhenLoweredOntoTheGround(float x, float down, bool expected)
		{
			StandingPieces standing = Standing(111, new Vector3(10f + x, 2f - down, 10f));
			PieceRecord record = new PieceRecord { Prefab = 111, Position = new Vector3(10f, 2f, 10f) };
			Assert.Equal(expected, VillageRecords.Stands(standing, record));
		}

		/// <summary>
		/// Checks that the upper of 2 stacked pieces is missing while only the lower stands, and isn't taken for the lower
		/// one's noted spot either
		/// </summary>
		/// <param name="apart">How far apart they're stacked, in meters</param>
		[Theory]
		[InlineData(1f)]
		[InlineData(2f)]
		public void MissesTheUpperOfAStack(float apart)
		{
			Vector3 lower = new Vector3(10f, 2f, 10f);
			Vector3 upper = lower + new Vector3(0f, apart, 0f);
			StandingPieces standing = Standing(444, lower);
			Assert.True(VillageRecords.Stands(standing, new PieceRecord { Prefab = 444, Position = lower }));
			Assert.False(VillageRecords.Stands(standing, new PieceRecord { Prefab = 444, Position = upper }));
			List<PieceRecord> records = new List<PieceRecord> { new PieceRecord { Prefab = 444, Position = upper } };
			Assert.False(VillageRecords.IsNotedAt(records, 444, lower));
			Assert.False(VillageRecords.IsNotedAt(VillageRecords.NotedSpots(records), 444, lower));
		}

		/// <summary>
		/// Checks that a piece standing where one of its prefab was noted, or straight below it, is a noted piece, and one
		/// raised above that spot, off to the side or of another prefab isn't - so a piece built back and settled away
		/// from its spot is left out rather than piling up
		/// </summary>
		/// <param name="prefab">The standing piece's prefab hash</param>
		/// <param name="x">How far east of where the piece was noted it stands, in meters</param>
		/// <param name="up">How far above where the piece was noted it stands, in meters</param>
		/// <param name="expected">Whether it's a noted piece</param>
		[Theory]
		[InlineData(111, 0f, 0f, true)]
		[InlineData(111, 0f, -1.2f, true)]
		[InlineData(111, 0f, 0.4f, true)]
		[InlineData(111, 0f, 0.6f, false)]
		[InlineData(111, 0.8f, 0f, false)]
		[InlineData(222, 0f, 0f, false)]
		public void TellsNotedPiecesFromOthers(int prefab, float x, float up, bool expected)
		{
			List<PieceRecord> records = new List<PieceRecord>
			{
				new PieceRecord { Prefab = 111, Position = new Vector3(1294.8f, 45.5f, 899f) },
				new PieceRecord { Prefab = 333, Position = new Vector3(1294.8f, 45.5f, 899f) }
			};
			Assert.Equal(expected, VillageRecords.IsNotedAt(records, prefab, new Vector3(1294.8f + x, 45.5f + up, 899f)));
		}

		/// <summary>
		/// Checks that where a village's pieces were noted tells noted pieces from others the same way its list does - a
		/// piece where one of its prefab was noted, or straight below it, is noted, and one raised above that spot, off to
		/// the side or of another prefab isn't
		/// </summary>
		/// <param name="prefab">The standing piece's prefab hash</param>
		/// <param name="x">How far east of where the piece was noted it stands, in meters</param>
		/// <param name="up">How far above where the piece was noted it stands, in meters</param>
		/// <param name="expected">Whether it's a noted piece</param>
		[Theory]
		[InlineData(111, 0f, 0f, true)]
		[InlineData(111, 0f, -1.2f, true)]
		[InlineData(111, 0f, 0.4f, true)]
		[InlineData(111, 0f, 0.6f, false)]
		[InlineData(111, 0.8f, 0f, false)]
		[InlineData(222, 0f, 0f, false)]
		public void NotedSpotsTellNotedPiecesFromOthers(int prefab, float x, float up, bool expected)
		{
			List<PieceRecord> records = new List<PieceRecord>
			{
				new PieceRecord { Prefab = 111, Position = new Vector3(1294.8f, 45.5f, 899f) },
				new PieceRecord { Prefab = 333, Position = new Vector3(1294.8f, 45.5f, 899f) }
			};
			StandingPieces noted = VillageRecords.NotedSpots(records);
			Assert.Equal(expected, VillageRecords.IsNotedAt(noted, prefab, new Vector3(1294.8f + x, 45.5f + up, 899f)));
		}

		/// <summary>
		/// Checks that a piece standing across the edge of a square of the ground from where one of its prefab was noted,
		/// either way on either axis, level with it or lowered onto the ground, is noted, and one just too far off in the
		/// next square isn't
		/// </summary>
		/// <param name="notedX">How far east the noted piece stood, in meters</param>
		/// <param name="notedZ">How far north it stood</param>
		/// <param name="x">How far east of it the piece standing is</param>
		/// <param name="z">How far north of it</param>
		/// <param name="down">How far below it</param>
		/// <param name="expected">Whether the piece standing is noted</param>
		[Theory]
		[InlineData(10.45f, 10.2f, 0.1f, 0f, 0f, true)]
		[InlineData(10.05f, 10.2f, -0.1f, 0f, 0f, true)]
		[InlineData(10.2f, 10.45f, 0f, 0.1f, 0f, true)]
		[InlineData(10.2f, 10.05f, 0f, -0.1f, 0f, true)]
		[InlineData(10.45f, 10.45f, 0.3f, 0.3f, 0f, true)]
		[InlineData(10.45f, 10.2f, 0.4f, 0f, 2f, true)]
		[InlineData(-0.05f, -0.05f, 0.1f, 0.1f, 0f, true)]
		[InlineData(-3750.05f, -2750.45f, 0.1f, -0.1f, 0f, true)]
		[InlineData(-3750.45f, -2750.05f, -0.1f, 0.1f, 1.5f, true)]
		[InlineData(-3750.05f, -2750.45f, -0.55f, 0f, 0f, false)]
		[InlineData(10.45f, 10.2f, 0.55f, 0f, 0f, false)]
		[InlineData(10.05f, 10.2f, -0.55f, 0f, 0f, false)]
		[InlineData(10.45f, 10.45f, 0.4f, 0.4f, 0f, false)]
		[InlineData(10.45f, 10.2f, 0.1f, 0f, -0.6f, false)]
		public void NotedAcrossTheEdgeOfASquare(float notedX, float notedZ, float x, float z, float down, bool expected)
		{
			Vector3 spot = new Vector3(notedX, 2f, notedZ);
			List<PieceRecord> records = new List<PieceRecord> { new PieceRecord { Prefab = 111, Position = spot } };
			StandingPieces noted = VillageRecords.NotedSpots(records);
			Assert.Equal(expected, VillageRecords.IsNotedAt(noted, 111, spot + new Vector3(x, -down, z)));
		}

		/// <summary>
		/// Checks that where a village's pieces were noted gives the same answer as its list for pieces standing all
		/// around and above and below a few noted ones, of their prefabs and another
		/// </summary>
		[Fact]
		public void NotedSpotsAgreeWithTheList()
		{
			List<PieceRecord> records = new List<PieceRecord>
			{
				new PieceRecord { Prefab = 111, Position = new Vector3(10.45f, 2f, 10.05f) },
				new PieceRecord { Prefab = 111, Position = new Vector3(11.2f, 3f, 10.3f) },
				new PieceRecord { Prefab = 222, Position = new Vector3(-0.02f, 2f, 0.48f) }
			};
			StandingPieces noted = VillageRecords.NotedSpots(records);
			foreach (int prefab in new[] { 111, 222, 333 })
			{
				for (float x = -1f; x <= 12.5f; x += 0.15f)
				{
					for (float z = -1f; z <= 11.5f; z += 0.15f)
					{
						for (float y = -1f; y <= 4f; y += 0.35f)
						{
							Vector3 position = new Vector3(x, y, z);
							Assert.Equal(VillageRecords.IsNotedAt(records, prefab, position), VillageRecords.IsNotedAt(noted, prefab, position));
						}
					}
				}
			}
		}

		/// <summary>
		/// Checks that a noted piece doesn't stand when nothing of its prefab was found
		/// </summary>
		[Fact]
		public void DoesNotStandWithNoneOfItsPrefab()
		{
			StandingPieces standing = new StandingPieces();
			PieceRecord record = new PieceRecord { Prefab = 111, Position = new Vector3(10f, 2f, 10f) };
			Assert.False(VillageRecords.Stands(standing, record));
		}

		/// <summary>
		/// Checks that once the pieces found are cleared, a noted piece no longer stands, and stands again once a piece of
		/// its prefab is found there again
		/// </summary>
		[Fact]
		public void ClearedPiecesNoLongerStand()
		{
			StandingPieces standing = Standing(111, new Vector3(10f, 2f, 10f));
			PieceRecord record = new PieceRecord { Prefab = 111, Position = new Vector3(10f, 2f, 10f) };
			Assert.True(VillageRecords.Stands(standing, record));
			standing.Clear();
			Assert.False(VillageRecords.Stands(standing, record));
			standing.Add(111, new Vector3(10.2f, 2f, 10f));
			Assert.True(VillageRecords.Stands(standing, record));
		}

		/// <summary>
		/// Checks that a noted piece stands when one of its prefab stands across the edge of a square of the ground from
		/// where it was noted, either way on either axis, level with it or lowered onto the ground, and not when one stands
		/// just too far off in the next square
		/// </summary>
		/// <param name="notedX">How far east the noted piece stood, in meters</param>
		/// <param name="notedZ">How far north it stood</param>
		/// <param name="x">How far east of it the piece standing is</param>
		/// <param name="z">How far north of it</param>
		/// <param name="down">How far below it</param>
		/// <param name="expected">Whether the noted piece stands</param>
		[Theory]
		[InlineData(10.45f, 10.2f, 0.1f, 0f, 0f, true)]
		[InlineData(10.05f, 10.2f, -0.1f, 0f, 0f, true)]
		[InlineData(10.2f, 10.45f, 0f, 0.1f, 0f, true)]
		[InlineData(10.2f, 10.05f, 0f, -0.1f, 0f, true)]
		[InlineData(10.45f, 10.45f, 0.3f, 0.3f, 0f, true)]
		[InlineData(10.45f, 10.2f, 0.4f, 0f, 2f, true)]
		[InlineData(-0.05f, -0.05f, 0.1f, 0.1f, 0f, true)]
		[InlineData(-3750.05f, -2750.45f, 0.1f, -0.1f, 0f, true)]
		[InlineData(-3750.45f, -2750.05f, -0.1f, 0.1f, 1.5f, true)]
		[InlineData(-3750.05f, -2750.45f, -0.55f, 0f, 0f, false)]
		[InlineData(10.45f, 10.2f, 0.55f, 0f, 0f, false)]
		[InlineData(10.05f, 10.2f, -0.55f, 0f, 0f, false)]
		[InlineData(10.45f, 10.45f, 0.4f, 0.4f, 0f, false)]
		public void StandsAcrossTheEdgeOfASquare(float notedX, float notedZ, float x, float z, float down, bool expected)
		{
			Vector3 noted = new Vector3(notedX, 2f, notedZ);
			StandingPieces standing = Standing(111, noted + new Vector3(x, -down, z));
			PieceRecord record = new PieceRecord { Prefab = 111, Position = noted };
			Assert.Equal(expected, VillageRecords.Stands(standing, record));
		}

		/// <summary>
		/// Checks that a noted piece doesn't stand when only a piece of another prefab stands where it was noted
		/// </summary>
		[Fact]
		public void DoesNotStandForAnotherPrefabInItsPlace()
		{
			StandingPieces standing = Standing(222, new Vector3(10f, 2f, 10f));
			PieceRecord record = new PieceRecord { Prefab = 111, Position = new Vector3(10f, 2f, 10f) };
			Assert.False(VillageRecords.Stands(standing, record));
		}

		/// <summary>
		/// Checks that among thousands of pieces of one prefab, a row of walls a meter apart, each noted piece is taken
		/// for the one standing in its place, and a gap left by one gone shows it missing
		/// </summary>
		[Fact]
		public void FindsEachPieceAmongManyOfItsPrefab()
		{
			StandingPieces standing = new StandingPieces();
			for (int i = 0; i < 3000; i++)
			{
				if (i != 1234)
				{
					standing.Add(111, new Vector3(i, 2f, 5f));
				}
			}
			for (int i = 0; i < 3000; i++)
			{
				PieceRecord record = new PieceRecord { Prefab = 111, Position = new Vector3(i, 2f, 5f) };
				Assert.Equal(i != 1234, VillageRecords.Stands(standing, record));
			}
		}

		/// <summary>
		/// Checks that a house stands with half of its noted pieces standing or more, with none noted, or while not all of
		/// them have loaded
		/// </summary>
		/// <param name="noted">How many of the village's noted pieces are in the house</param>
		/// <param name="stands">How many of those stand</param>
		/// <param name="settled">Whether they've all loaded</param>
		/// <param name="expected">Whether the house stands</param>
		[Theory]
		[InlineData(4, 2, true, true)]
		[InlineData(4, 1, true, false)]
		[InlineData(3, 2, true, true)]
		[InlineData(3, 1, true, false)]
		[InlineData(1, 0, true, false)]
		[InlineData(1, 1, true, true)]
		[InlineData(0, 0, true, true)]
		[InlineData(4, 0, false, true)]
		public void HouseStandsWithHalfItsPieces(int noted, int stands, bool settled, bool expected)
		{
			Assert.Equal(expected, VillageRecords.HouseStands(noted, stands, settled));
		}

		/// <summary>
		/// Checks that a house is judged by its own noted pieces alone, whatever stands or is gone in the rest of the
		/// village - standing with half of them, fallen with fewer, and standing again once enough are built back
		/// </summary>
		[Fact]
		public void HouseStandsByItsOwnPieces()
		{
			List<PieceRecord> records = new List<PieceRecord>();
			for (int i = 0; i < 6; i++)
			{
				records.Add(new PieceRecord { Prefab = 444, Position = new Vector3(i * 2f, 2f, 5f) });
			}
			List<int> inHouse = new List<int> { 0, 1, 2, 3 };
			List<int> next = new List<int> { 4, 5 };
			StandingPieces standing = Standing(444, records[0].Position, records[4].Position, records[5].Position);
			Assert.False(VillageRecords.HouseStands(standing, records, inHouse, (Vector3 point) => true));
			Assert.True(VillageRecords.HouseStands(standing, records, next, (Vector3 point) => true));
			standing.Add(444, records[3].Position);
			Assert.True(VillageRecords.HouseStands(standing, records, inHouse, (Vector3 point) => true));
			Assert.True(VillageRecords.HouseStands(standing, records, new List<int>(), (Vector3 point) => true));
		}

		/// <summary>
		/// Checks that a house with none of its pieces found counts as standing while any of them lies in a zone still
		/// loading
		/// </summary>
		[Fact]
		public void HouseStandsWhileAPieceIsLoading()
		{
			List<PieceRecord> records = new List<PieceRecord>
			{
				new PieceRecord { Prefab = 444, Position = new Vector3(0f, 2f, 5f) },
				new PieceRecord { Prefab = 444, Position = new Vector3(2f, 2f, 5f) }
			};
			List<int> inHouse = new List<int> { 0, 1 };
			StandingPieces standing = new StandingPieces();
			Assert.True(VillageRecords.HouseStands(standing, records, inHouse, (Vector3 point) => point.x < 1f));
			Assert.False(VillageRecords.HouseStands(standing, records, inHouse, (Vector3 point) => true));
		}

		/// <summary>
		/// Checks that a village's standing houses are used until StandingMaxAge seconds have gone by, and not once its
		/// core's houses have been read again
		/// </summary>
		[Fact]
		public void StandingHousesAreOutdatedByAgeOrNewHouses()
		{
			List<VillagePaths.House> core = new List<VillagePaths.House>();
			Assert.False(VillageRecords.StandingOutdated(core, core, 0f));
			Assert.False(VillageRecords.StandingOutdated(core, core, VillageRecords.StandingMaxAge - 0.1f));
			Assert.True(VillageRecords.StandingOutdated(core, core, VillageRecords.StandingMaxAge));
			Assert.True(VillageRecords.StandingOutdated(core, new List<VillagePaths.House>(), 0f));
		}

		/// <summary>
		/// Checks that a damaged piece is left while the rain wears it above the rain's floor, and repaired when it's dry
		/// or at the floor, and that one under water is left until it's lower than the water wears it
		/// </summary>
		/// <param name="wet">Whether the wet wears it</param>
		/// <param name="underWater">Whether it's under water</param>
		/// <param name="healthShare">Its health, as a share of its most</param>
		/// <param name="expected">Whether it's left for now</param>
		[Theory]
		[InlineData(true, false, 0.95f, true)]
		[InlineData(true, false, 0.51f, true)]
		[InlineData(true, false, 0.5f, false)]
		[InlineData(true, false, 0.3f, false)]
		[InlineData(false, false, 0.95f, false)]
		[InlineData(false, false, 0.5f, false)]
		[InlineData(true, true, 0.95f, true)]
		[InlineData(true, true, 0.5f, true)]
		[InlineData(true, true, 0.45f, true)]
		[InlineData(true, true, 0.44f, false)]
		[InlineData(true, true, 0.3f, false)]
		public void RainWornPiecesWaitUntilDry(bool wet, bool underWater, float healthShare, bool expected)
		{
			Assert.Equal(expected, VillageRecords.RainWorn(wet, underWater, healthShare));
		}

		/// <summary>
		/// Checks that the water alone never makes a piece due for repair, wearing it a step at a time while it's above
		/// the floor as WearNTear.UpdateWear does - from full health, and from a hair over each step, where the last one
		/// takes it lowest
		/// </summary>
		/// <param name="most">The most health the piece can have</param>
		[Theory]
		[InlineData(100f)]
		[InlineData(140f)]
		[InlineData(200f)]
		[InlineData(400f)]
		[InlineData(733f)]
		[InlineData(1500f)]
		public void WaterAloneNeverMakesAPieceDueForRepair(float most)
		{
			foreach (float start in new float[] { 1f, 0.9500001f, 0.7000001f, 0.5500001f, 0.5000001f, 0.5001f, 0.52f })
			{
				float health = most * start;
				while (health / most > VillageRecords.RainWearFloor)
				{
					health -= 5f / 100f * most;
					Assert.True(VillageRecords.RainWorn(true, true, health / most), "Due at " + health + " of " + most + ", from " + start);
				}
			}
		}

		/// <summary>
		/// Checks that a house is in ruins only with noted pieces, all of them loaded and none of them standing
		/// </summary>
		/// <param name="noted">How many of the village's noted pieces are in the house</param>
		/// <param name="stands">How many of those stand</param>
		/// <param name="settled">Whether they've all loaded</param>
		/// <param name="expected">Whether the house is in ruins</param>
		[Theory]
		[InlineData(3, 0, true, true)]
		[InlineData(1, 0, true, true)]
		[InlineData(3, 1, true, false)]
		[InlineData(0, 0, true, false)]
		[InlineData(3, 0, false, false)]
		public void RuinHasNothingStanding(int noted, int stands, bool settled, bool expected)
		{
			Assert.Equal(expected, VillageRecords.IsRuin(noted, stands, settled));
		}

		/// <summary>
		/// Checks that a piece built back is taken out of a list of missing pieces, leaving a piece of another prefab in
		/// its place and one of its prefab noted nearby
		/// </summary>
		[Fact]
		public void RemoveRecordTakesOutOnlyThePieceBuiltBack()
		{
			PieceRecord built = new PieceRecord { Prefab = 111, Position = new Vector3(-2043.5f, 42.4f, 4812.5f) };
			PieceRecord other = new PieceRecord { Prefab = 222, Position = built.Position };
			PieceRecord near = new PieceRecord { Prefab = 111, Position = built.Position + new Vector3(0.3f, 0f, 0f) };
			List<PieceRecord> records = new List<PieceRecord> { other, built, near };
			Assert.Equal(1, VillageRecords.RemoveRecord(records, built));
			Assert.Equal(2, records.Count);
			Assert.Equal(222, records[0].Prefab);
			Assert.Equal(near.Position, records[1].Position);
			Assert.Equal(0, VillageRecords.RemoveRecord(records, built));
		}

		/// <summary>
		/// Checks that of the pieces written to the log as missing, only those standing again are forgotten - not those
		/// still missing, in ruins or not, nor those in zones still loading, which weren't looked at
		/// </summary>
		[Fact]
		public void DropStandingForgetsOnlyPiecesStandingAgain()
		{
			PieceRecord missing = new PieceRecord { Prefab = 111, Position = new Vector3(-2043.5f, 42.4f, 4812.5f) };
			PieceRecord ruin = new PieceRecord { Prefab = 222, Position = new Vector3(-2010.3f, 40.1f, 4700.7f) };
			PieceRecord standsAgain = new PieceRecord { Prefab = 111, Position = new Vector3(-1990.2f, 39.8f, 4650.4f) };
			PieceRecord loading = new PieceRecord { Prefab = 111, Position = new Vector3(-1500.6f, 30.2f, 4650.4f) };
			HashSet<(int, Vector3Int)> reported = new HashSet<(int, Vector3Int)>();
			foreach (PieceRecord record in new[] { missing, ruin, standsAgain, loading })
			{
				reported.Add(VillageRecords.MissingKey(record));
			}
			VillageRecords.DropStanding(reported, new List<PieceRecord> { missing }, new List<PieceRecord> { ruin }, (Vector3 point) => point.x < -1800f);
			Assert.Equal(3, reported.Count);
			Assert.Contains(VillageRecords.MissingKey(missing), reported);
			Assert.Contains(VillageRecords.MissingKey(ruin), reported);
			Assert.Contains(VillageRecords.MissingKey(loading), reported);
			Assert.DoesNotContain(VillageRecords.MissingKey(standsAgain), reported);
		}

		/// <summary>
		/// Makes a piece as it's written
		/// </summary>
		/// <param name="prefab">Its prefab's hash</param>
		/// <param name="position">Where it stands</param>
		/// <param name="angles">Its angles, in degrees</param>
		/// <param name="wood">The wood it takes to build</param>
		/// <returns>The piece</returns>
		private static VillageRecords.WrittenPiece Piece(int prefab, Vector3 position, Vector3 angles, int wood)
		{
			return(new VillageRecords.WrittenPiece { Prefab = prefab, Position = position, Angles = angles, Wood = wood });
		}

		/// <summary>
		/// Makes the pieces standing across a village, all of one prefab
		/// </summary>
		/// <param name="prefab">Their prefab's hash</param>
		/// <param name="positions">Where they stand</param>
		/// <returns>The pieces standing</returns>
		private static StandingPieces Standing(int prefab, params Vector3[] positions)
		{
			StandingPieces standing = new StandingPieces();
			foreach (Vector3 position in positions)
			{
				standing.Add(prefab, position);
			}
			return(standing);
		}

		/// <summary>
		/// Checks that two points are within a distance of each other on every axis
		/// </summary>
		/// <param name="expected">The point expected</param>
		/// <param name="actual">The point found</param>
		/// <param name="tolerance">How far apart they can be on each axis</param>
		private static void AssertNear(Vector3 expected, Vector3 actual, float tolerance)
		{
			Assert.Equal(expected.x, actual.x, tolerance);
			Assert.Equal(expected.y, actual.y, tolerance);
			Assert.Equal(expected.z, actual.z, tolerance);
		}

		/// <summary>
		/// Checks that two sets of angles face the same way, to a step of the written angles, whichever turn they're
		/// given in
		/// </summary>
		/// <param name="expected">The angles expected, in degrees</param>
		/// <param name="actual">The angles found, in degrees</param>
		private static void AssertSameAngles(Vector3 expected, Vector3 actual)
		{
			Assert.InRange(Mathf.Abs(Mathf.DeltaAngle(expected.x, actual.x)), 0f, AngleStep);
			Assert.InRange(Mathf.Abs(Mathf.DeltaAngle(expected.y, actual.y)), 0f, AngleStep);
			Assert.InRange(Mathf.Abs(Mathf.DeltaAngle(expected.z, actual.z)), 0f, AngleStep);
		}

		/// <summary>
		/// Checks that the noted pieces found in each house are exactly those Village.InHouse finds there, in order -
		/// for a turned house with its own width and depth, a square one, and one overlapping it, where a piece in both
		/// counts for both
		/// </summary>
		[Fact]
		public void HouseMembersMatchInHouse()
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House>
			{
				new VillagePaths.House { Center = new Vector3(0f, 0f, 0f), HalfSize = 6f, Half = new Vector2(3f, 6f), Yaw = 35f },
				new VillagePaths.House { Center = new Vector3(20f, 0f, 5f), HalfSize = 4f },
				new VillagePaths.House { Center = new Vector3(24f, 0f, 5f), HalfSize = 3f, Half = new Vector2(3f, 2f), Yaw = 90f }
			};
			List<PieceRecord> records = new List<PieceRecord>();
			for (float x = -12f; x <= 32f; x += 0.75f)
			{
				for (float z = -12f; z <= 14f; z += 0.75f)
				{
					records.Add(new PieceRecord { Position = new Vector3(x, 1f, z) });
				}
			}
			const float padding = 1f;
			List<int>[] members = VillageRecords.HouseMembers(houses, records, padding);
			Assert.Equal(houses.Count, members.Length);
			int shared = 0;
			for (int h = 0; h < houses.Count; h++)
			{
				List<int> expected = new List<int>();
				for (int i = 0; i < records.Count; i++)
				{
					if (Village.InHouse(houses[h], records[i].Position, padding))
					{
						expected.Add(i);
					}
				}
				Assert.NotEmpty(expected);
				Assert.Equal(expected, members[h]);
			}
			foreach (int index in members[1])
			{
				shared += (members[2].Contains(index) ? 1 : 0);
			}
			Assert.True(shared > 0);
		}
	}
}
