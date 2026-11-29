using System.Collections.Generic;
using Kriona.Talk;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests who a player's emote is aimed at - the one they face and what they point at - and how often the same emote
	/// is answered
	/// </summary>
	public class EmoteAimTests
	{
		/// <summary>
		/// Checks that the viking a player looks at is picked over a nearer one off to the side
		/// </summary>
		[Fact]
		public void FacedPicksTheOneLookedAt()
		{
			List<Vector3> vikings = new List<Vector3> { new Vector3(2f, 0f, 0f), new Vector3(0f, 0f, 6f) };
			Assert.Equal(1, EmoteAim.Faced(Vector3.zero, Vector3.forward, vikings, EmoteAim.FaceRange, EmoteAim.FaceCone));
		}

		/// <summary>
		/// Checks that with no viking where a player looks, the nearest in range is picked, and none out of range
		/// </summary>
		[Fact]
		public void FacedFallsBackToTheNearest()
		{
			List<Vector3> vikings = new List<Vector3> { new Vector3(5f, 0f, 0f), new Vector3(-3f, 0f, 0f), new Vector3(0f, 0f, 20f) };
			Assert.Equal(1, EmoteAim.Faced(Vector3.zero, Vector3.forward, vikings, EmoteAim.FaceRange, EmoteAim.FaceCone));
			Assert.Equal(-1, EmoteAim.Faced(Vector3.zero, Vector3.forward, new List<Vector3> { new Vector3(0f, 0f, 9f) }, EmoteAim.FaceRange, EmoteAim.FaceCone));
		}

		/// <summary>
		/// Checks that where a player looks up or down doesn't change who they face, since it's worked out on the ground
		/// </summary>
		[Fact]
		public void FacedIgnoresLookingUp()
		{
			List<Vector3> vikings = new List<Vector3> { new Vector3(-4f, 0f, 1f), new Vector3(0f, 1f, 5f) };
			Assert.Equal(1, EmoteAim.Faced(Vector3.zero, new Vector3(0f, -0.8f, 0.2f), vikings, EmoteAim.FaceRange, EmoteAim.FaceCone));
		}

		/// <summary>
		/// Checks that a point picks what lies nearest the line pointed along, ahead and in range, and nothing behind or
		/// too far to the side
		/// </summary>
		[Fact]
		public void PointedPicksWhatLiesAlongTheLine()
		{
			List<Vector3> things = new List<Vector3> { new Vector3(0f, 0f, -5f), new Vector3(3f, 0f, 10f), new Vector3(0.2f, 0f, 20f) };
			Assert.Equal(2, EmoteAim.Pointed(Vector3.zero, Vector3.forward, things, EmoteAim.PointRange, EmoteAim.PointWidth, EmoteAim.PointWidthGrowth));
			Assert.Equal(-1, EmoteAim.Pointed(Vector3.zero, Vector3.forward, new List<Vector3> { new Vector3(0f, 0f, -5f), new Vector3(3f, 0f, 10f) }, EmoteAim.PointRange, EmoteAim.PointWidth, EmoteAim.PointWidthGrowth));
			Assert.Equal(-1, EmoteAim.Pointed(Vector3.zero, Vector3.forward, new List<Vector3> { new Vector3(0f, 0f, 50f) }, EmoteAim.PointRange, EmoteAim.PointWidth, EmoteAim.PointWidthGrowth));
			Assert.Equal(-1, EmoteAim.Pointed(Vector3.zero, Vector3.zero, things, EmoteAim.PointRange, EmoteAim.PointWidth, EmoteAim.PointWidthGrowth));
		}

		/// <summary>
		/// Checks that something far off can be farther to the side of the line and still be pointed at
		/// </summary>
		[Fact]
		public void PointedAllowsMoreToTheSideFarOff()
		{
			Assert.Equal(-1, EmoteAim.Pointed(Vector3.zero, Vector3.forward, new List<Vector3> { new Vector3(1f, 0f, 5f) }, EmoteAim.PointRange, EmoteAim.PointWidth, EmoteAim.PointWidthGrowth));
			Assert.Equal(0, EmoteAim.Pointed(Vector3.zero, Vector3.forward, new List<Vector3> { new Vector3(1f, 0f, 30f) }, EmoteAim.PointRange, EmoteAim.PointWidth, EmoteAim.PointWidthGrowth));
		}

		/// <summary>
		/// Checks that the same emote isn't answered again within the gap, while another is
		/// </summary>
		[Fact]
		public void ReadyKeepsTheGapForEachEmote()
		{
			Dictionary<string, float> answered = new Dictionary<string, float>();
			Assert.True(EmoteAim.Ready(answered, "wave", 100f, 30f));
			Assert.False(EmoteAim.Ready(answered, "wave", 120f, 30f));
			Assert.True(EmoteAim.Ready(answered, "laugh", 120f, 30f));
			Assert.True(EmoteAim.Ready(answered, "wave", 130f, 30f));
		}
	}
}
