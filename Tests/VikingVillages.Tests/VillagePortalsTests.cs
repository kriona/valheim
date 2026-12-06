using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the portals between villages - which biomes' villages get one and which they can lead to, how a portal is
	/// named apart from the world's other portals, which way it faces and where its sign hangs
	/// </summary>
	public class VillagePortalsTests
	{
		/// <summary>
		/// Checks that only the Ashlands' and the Deep North's villages get a portal
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="expected">Whether it gets one</param>
		[Theory]
		[InlineData(Heightmap.Biome.AshLands, true)]
		[InlineData(Heightmap.Biome.DeepNorth, true)]
		[InlineData(Heightmap.Biome.Meadows, false)]
		[InlineData(Heightmap.Biome.Plains, false)]
		[InlineData(Heightmap.Biome.Mistlands, false)]
		[InlineData(Heightmap.Biome.Ocean, false)]
		[InlineData(Heightmap.Biome.None, false)]
		[InlineData(Heightmap.Biome.AshLands | Heightmap.Biome.Meadows, false)]
		public void GivesAPortalToTheHardestBiomes(Heightmap.Biome biome, bool expected)
		{
			Assert.Equal(expected, VillagePortals.GetsPortal(biome));
		}

		/// <summary>
		/// Checks that a portal leads to a village of the Plains or an easier biome, and nowhere else
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="expected">Whether a portal can lead there</param>
		[Theory]
		[InlineData(Heightmap.Biome.Meadows, true)]
		[InlineData(Heightmap.Biome.BlackForest, true)]
		[InlineData(Heightmap.Biome.Swamp, true)]
		[InlineData(Heightmap.Biome.Mountain, true)]
		[InlineData(Heightmap.Biome.Plains, true)]
		[InlineData(Heightmap.Biome.Mistlands, false)]
		[InlineData(Heightmap.Biome.AshLands, false)]
		[InlineData(Heightmap.Biome.DeepNorth, false)]
		[InlineData(Heightmap.Biome.Ocean, false)]
		[InlineData(Heightmap.Biome.None, false)]
		[InlineData(Heightmap.Biome.Plains | Heightmap.Biome.Mistlands, false)]
		public void LeadsToThePlainsOrEasier(Heightmap.Biome biome, bool expected)
		{
			Assert.Equal(expected, VillagePortals.IsDestination(biome));
		}

		/// <summary>
		/// Checks that a portal takes its village's name when no portal has it
		/// </summary>
		[Fact]
		public void NamesAPortalAfterItsVillage()
		{
			Assert.Equal("Hedeby", VillagePortals.UniqueTag("Hedeby", new List<string> { "Kaupang", "", "Hedeby #2" }));
		}

		/// <summary>
		/// Checks that a portal whose village's name another portal has gets the first number after it no portal has,
		/// whatever case the other portals' names are in
		/// </summary>
		[Fact]
		public void NumbersAPortalWhoseNameIsTaken()
		{
			Assert.Equal("Hedeby #2", VillagePortals.UniqueTag("Hedeby", new List<string> { "Hedeby" }));
			Assert.Equal("Hedeby #3", VillagePortals.UniqueTag("Hedeby", new List<string> { "hedeby", "HEDEBY #2", "Hedeby #4" }));
		}

		/// <summary>
		/// Checks that a long village name is cut short to fit a portal's name, number and all, with no space left before
		/// the number
		/// </summary>
		[Fact]
		public void CutsALongNameShortToFit()
		{
			Assert.Equal("Gamla Upps", VillagePortals.UniqueTag("Gamla Uppsala", new List<string>()));
			Assert.Equal("Gamla U #2", VillagePortals.UniqueTag("Gamla Uppsala", new List<string> { "Gamla Upps" }));
			Assert.Equal("Hedeby #2", VillagePortals.UniqueTag("Hedeby Mor", new List<string> { "Hedeby Mor" }));
			Assert.Equal("Frost", VillagePortals.FitTag("Frost   ", ""));
		}

		/// <summary>
		/// Checks that a portal's name never runs past what the box for naming a portal takes, however many portals have
		/// its village's name
		/// </summary>
		[Fact]
		public void KeepsEveryNameWithinTheLimit()
		{
			List<string> taken = new List<string>();
			for (int i = 0; i < 120; i++)
			{
				string tag = VillagePortals.UniqueTag("Njardarheimr", taken);
				Assert.True(tag.Length <= VillagePortals.TagMax, "\"" + tag + "\" is too long");
				Assert.DoesNotContain(tag, taken);
				taken.Add(tag);
			}
		}

		/// <summary>
		/// Checks that there's no nearest point among none
		/// </summary>
		[Fact]
		public void FindsNoNearestPointAmongNone()
		{
			Assert.False(VillagePortals.NearestPoint(new List<Vector3>(), Vector3.zero, out Vector3 _));
		}

		/// <summary>
		/// Checks that the nearest point is found across the ground, whatever its height
		/// </summary>
		[Fact]
		public void FindsTheNearestPointAcrossTheGround()
		{
			List<Vector3> points = new List<Vector3> { new Vector3(10f, 0f, 0f), new Vector3(3f, 50f, 4f), new Vector3(-6f, 0f, 0f) };
			Assert.True(VillagePortals.NearestPoint(points, Vector3.zero, out Vector3 nearest));
			Assert.Equal(new Vector3(3f, 50f, 4f), nearest);
		}

		/// <summary>
		/// Checks that a portal faces where its path heads, flat across the ground
		/// </summary>
		[Fact]
		public void FacesWhereItsPathHeads()
		{
			Vector3 facing = VillagePortals.Facing(new Vector3(1f, 2f, 1f), new Vector3(4f, 10f, 5f), Vector3.zero);
			Assert.Equal(0.6f, facing.x, 3);
			Assert.Equal(0f, facing.y, 3);
			Assert.Equal(0.8f, facing.z, 3);
		}

		/// <summary>
		/// Checks that a portal whose path heads to where it stands faces the fallback point, or north when that's where
		/// it stands too
		/// </summary>
		[Fact]
		public void FacesTheFallbackWhenItsPathHeadsNowhere()
		{
			Vector3 facing = VillagePortals.Facing(new Vector3(1f, 0f, 1f), new Vector3(1f, 5f, 1f), new Vector3(-3f, 0f, 1f));
			Assert.Equal(-1f, facing.x, 3);
			Assert.Equal(0f, facing.z, 3);
			Assert.Equal(Vector3.forward, VillagePortals.Facing(Vector3.one, Vector3.one, Vector3.one));
		}

		/// <summary>
		/// Checks that a portal's sign hangs where one was hung by hand on a portal of its kind in a world save - the
		/// portal's position and turn, and the sign's
		/// </summary>
		/// <param name="prefab">The portal's prefab</param>
		/// <param name="portalX">Where the portal stands, across</param>
		/// <param name="portalY">Where the portal stands, up</param>
		/// <param name="portalZ">Where the portal stands, along</param>
		/// <param name="portalYaw">Which way the portal faces, in degrees</param>
		/// <param name="signX">Where the sign hangs, across</param>
		/// <param name="signY">Where the sign hangs, up</param>
		/// <param name="signZ">Where the sign hangs, along</param>
		/// <param name="signYaw">Which way the sign faces, in degrees</param>
		[Theory]
		[InlineData(VillagePortals.StonePortal, 5404f, 52.061f, 7991f, 239f, 5402.183f, 53.776f, 7992.572f, 224.5f)]
		[InlineData(VillagePortals.WoodPortal, -1728f, 32.569f, -256f, 241.5f, -1727.487f, 33.818f, -257.511f, 67.5f)]
		public void HangsTheSignBesideThePortal(string prefab, float portalX, float portalY, float portalZ, float portalYaw, float signX, float signY, float signZ, float signYaw)
		{
			Assert.True(VillagePortals.PlaceSign(prefab, new Vector3(portalX, portalY, portalZ), Yaw(portalYaw), out Vector3 signAt, out Quaternion signRotation));
			Assert.Equal(signX, signAt.x, 2);
			Assert.Equal(signY, signAt.y, 2);
			Assert.Equal(signZ, signAt.z, 2);
			Assert.Equal(1f, Mathf.Abs(Quaternion.Dot(Yaw(signYaw), signRotation)), 4);
		}

		/// <summary>
		/// Checks that a sign turned round hangs where it otherwise would, facing the other way
		/// </summary>
		[Fact]
		public void TurnsTheSignRoundWhereItHangs()
		{
			Quaternion portal = Yaw(90f);
			Assert.True(VillagePortals.PlaceSign(VillagePortals.WoodPortal, Vector3.zero, portal, out Vector3 front, out Quaternion frontRotation));
			Assert.True(VillagePortals.PlaceSign(VillagePortals.WoodPortal, Vector3.zero, portal, out Vector3 back, out Quaternion backRotation, true));
			Assert.Equal(front.x, back.x, 3);
			Assert.Equal(front.y, back.y, 3);
			Assert.Equal(front.z, back.z, 3);
			Assert.Equal(1f, Mathf.Abs(Quaternion.Dot(frontRotation * Yaw(180f), backRotation)), 4);
		}

		/// <summary>
		/// Checks that a portal of a kind with no place for a sign gets none
		/// </summary>
		[Fact]
		public void HangsNoSignOnOtherPortals()
		{
			Assert.False(VillagePortals.PlaceSign("portal", Vector3.zero, Quaternion.identity, out Vector3 _, out Quaternion _));
		}

		/// <summary>
		/// Checks that a portal waiting to be joined is named after its place and its number
		/// </summary>
		[Fact]
		public void WaitingNameIsThePlaceAndNumber()
		{
			Assert.Equal("Birka #1", VillagePortals.WaitingTag("Birka", 1, 5, new string[0]));
			Assert.Equal("Birka #4", VillagePortals.WaitingTag("Birka", 4, 5, new string[0]));
		}

		/// <summary>
		/// Checks that a long name is cut short so the waiting name fits in a portal's name
		/// </summary>
		[Fact]
		public void LongWaitingNameIsCutShort()
		{
			string tag = VillagePortals.WaitingTag("Ravensholm", 2, 5, new string[0]);
			Assert.Equal("Ravensh #2", tag);
			Assert.True(tag.Length <= VillagePortals.TagMax);
		}

		/// <summary>
		/// Checks that a waiting name another portal has, whatever its case, gives way to the first spare number no portal
		/// has - past a city hub's four portals, or from 2 for an Ashlands or Deep North village's one
		/// </summary>
		[Fact]
		public void TakenWaitingNameCountsOnFromTheSpare()
		{
			Assert.Equal("Ravensh #5", VillagePortals.WaitingTag("Ravensholm", 1, 5, new[] { "RAVENSH #1" }));
			Assert.Equal("Ravensh #6", VillagePortals.WaitingTag("Ravenshold", 1, 5, new[] { "Ravensh #1", "Ravensh #5" }));
			Assert.Equal("Askheim #2", VillagePortals.WaitingTag("Askheim", 1, 2, new[] { "Askheim #1" }));
		}

		/// <summary>
		/// Checks that a portal waiting to be joined never has the plain name the portal in the village on its other side
		/// is first given (see UniqueTag), so the two aren't joined before that village is set up
		/// </summary>
		[Fact]
		public void WaitingNameIsNeverThePlainName()
		{
			string waiting = VillagePortals.WaitingTag("Askheim", 1, 2, new string[0]);
			Assert.NotEqual(waiting, VillagePortals.UniqueTag("Askheim", new[] { waiting }));
		}

		/// <summary>
		/// Builds a turn about the up axis without calling into the engine
		/// </summary>
		/// <param name="degrees">The turn, in degrees</param>
		/// <returns>The rotation</returns>
		private static Quaternion Yaw(float degrees)
		{
			float half = degrees * Mathf.Deg2Rad * 0.5f;
			return(new Quaternion(0f, Mathf.Sin(half), 0f, Mathf.Cos(half)));
		}
	}
}
