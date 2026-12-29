using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the homes of the boats a village's quests take (see BoatHome)
	/// </summary>
	public class BoatHomesTests
	{
		/// <summary>
		/// Checks what's become of a boat
		/// </summary>
		/// <param name="away">Whether its quest is still on or it's still sailing in</param>
		/// <param name="standing">Whether it's by the village</param>
		/// <param name="crewed">Whether a crew sails it</param>
		/// <param name="distance">How far it is from its home</param>
		/// <param name="state">The state's name</param>
		[Theory]
		[InlineData(true, false, false, 0f, "Out")]
		[InlineData(true, true, false, 0f, "Out")]
		[InlineData(true, true, true, 50f, "Out")]
		[InlineData(false, true, true, 50f, "Out")]
		[InlineData(false, true, true, 0f, "Out")]
		[InlineData(false, true, false, 0f, "Home")]
		[InlineData(false, true, false, 6f, "Home")]
		[InlineData(false, true, false, 6.1f, "Astray")]
		[InlineData(false, false, false, 0f, "Lost")]
		public void KnowsWhatBecameOfABoat(bool away, bool standing, bool crewed, float distance, string state)
		{
			Assert.Equal(state, BoatHome.StateOf(away, standing, crewed, distance).ToString());
		}

		/// <summary>
		/// Checks that homes survive being written and read
		/// </summary>
		[Fact]
		public void HomesSurviveBeingWrittenAndRead()
		{
			List<BoatHome> homes = new List<BoatHome>();
			homes.Add(new BoatHome { Prefab = "Karve", Spot = new Vector3(10f, 30f, -4f), Facing = Vector3.right, Quest = "q1", SailingIn = 12345678901L });
			homes.Add(new BoatHome { Prefab = "VikingShip", Spot = new Vector3(40f, 30f, 8f), Facing = Vector3.back, Quest = "q2" });
			List<BoatHome> read = BoatHome.Decode(BoatHome.Encode(homes));
			Assert.Equal(2, read.Count);
			Assert.Equal("Karve", read[0].Prefab);
			Assert.Equal(new Vector3(10f, 30f, -4f), read[0].Spot);
			Assert.Equal(Vector3.right, read[0].Facing);
			Assert.Equal("q1", read[0].Quest);
			Assert.Equal(12345678901L, read[0].SailingIn);
			Assert.Equal("VikingShip", read[1].Prefab);
			Assert.Equal(0L, read[1].SailingIn);
		}

		/// <summary>
		/// Checks that a village with no homes noted has none
		/// </summary>
		[Fact]
		public void NothingNotedReadsAsNoHomes()
		{
			Assert.Empty(BoatHome.Decode(null));
			Assert.Empty(BoatHome.Decode(new byte[0]));
		}

		/// <summary>
		/// Checks that a home is found by its spot, however high the water is there, and berths side by side are told apart
		/// </summary>
		[Fact]
		public void FindsAHomeByItsSpot()
		{
			List<BoatHome> homes = new List<BoatHome> { new BoatHome { Prefab = "Karve", Spot = new Vector3(0f, 30f, 0f) }, new BoatHome { Prefab = "Raft", Spot = new Vector3(5f, 30f, 0f) } };
			Assert.Equal("Raft", BoatHome.At(homes, new Vector3(5.5f, 28f, 0f)).Prefab);
			Assert.Equal("Karve", BoatHome.At(homes, new Vector3(0f, 30f, 0.5f)).Prefab);
			Assert.Null(BoatHome.At(homes, new Vector3(2.5f, 30f, 0f)));
		}
	}
}
