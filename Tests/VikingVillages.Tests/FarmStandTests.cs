using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's PC vikings out on a farm standing by its NPC vikings against a tough monster (see
	/// VillageLife.FarmDecision and CityRange.FarmAt)
	/// </summary>
	public class FarmStandTests
	{
		/// <summary>
		/// Checks that a PC viking that would take cover from a tough monster fights it anyway while NPC vikings are still
		/// out on its farm, and takes cover once they've fled
		/// </summary>
		[Fact]
		public void FightsUntilTheNPCsHaveFled()
		{
			Assert.Equal(VillageLife.FarmStandDecision, VillageLife.FarmDecision(VillageLife.CoverDecision, true));
			Assert.False(VillageLife.KeepsClear(VillageLife.FarmStandDecision));
			Assert.Equal(VillageLife.CoverDecision, VillageLife.FarmDecision(VillageLife.CoverDecision, false));
			Assert.True(VillageLife.KeepsClear(VillageLife.CoverDecision));
		}

		/// <summary>
		/// Checks that what a PC viking does about a tough monster other than take cover - charging it, holding it off,
		/// keeping clear while the rest gather or while it's shot, or fighting it anyway - is the same on a farm with NPC
		/// vikings out
		/// </summary>
		/// <param name="decision">What it does (see VillageLife.ToughDecision)</param>
		[Theory]
		[InlineData(VillageLife.ChargeDecision)]
		[InlineData(VillageLife.HoldOffDecision)]
		[InlineData(VillageLife.GatherDecision)]
		[InlineData(VillageLife.ShotDecision)]
		[InlineData(VillageLife.FightDecision)]
		public void KeepsOtherDecisions(string decision)
		{
			Assert.Equal(decision, VillageLife.FarmDecision(decision, true));
			Assert.Equal(decision, VillageLife.FarmDecision(decision, false));
		}

		/// <summary>
		/// Checks that a PC viking only keeps clear of a tough monster while it doesn't charge it or fight it anyway, as
		/// the decision's own check has it
		/// </summary>
		[Fact]
		public void KeepsClearByDecision()
		{
			Assert.False(VillageLife.KeepsClear(VillageLife.ChargeDecision));
			Assert.False(VillageLife.KeepsClear(VillageLife.FightDecision));
			Assert.True(VillageLife.KeepsClear(VillageLife.HoldOffDecision));
			Assert.True(VillageLife.KeepsClear(VillageLife.GatherDecision));
			Assert.True(VillageLife.KeepsClear(VillageLife.ShotDecision));
		}

		/// <summary>
		/// Checks which farm a point is out on - on a farm's ground or its path, or within the reach of either, but never
		/// inside the walls, and none past the reach
		/// </summary>
		[Fact]
		public void FindsTheFarmOutsideTheWalls()
		{
			CityLayout.Box inside = CityLayout.Box.Of(new Vector2(-50f, -50f), new Vector2(50f, 50f));
			List<CityFarms.Farm> farms = new List<CityFarms.Farm>
			{
				new CityFarms.Farm
				{
					Path = CityLayout.Box.Of(new Vector2(-2f, 50f), new Vector2(2f, 70f)),
					Box = CityLayout.Box.Of(new Vector2(-40f, 70f), new Vector2(40f, 140f))
				},
				new CityFarms.Farm
				{
					Path = CityLayout.Box.Of(new Vector2(50f, -2f), new Vector2(70f, 2f)),
					Box = CityLayout.Box.Of(new Vector2(70f, -40f), new Vector2(140f, 40f))
				}
			};
			Assert.Equal(0, CityRange.FarmAt(inside, farms, new Vector2(0f, 100f), 10f));
			Assert.Equal(1, CityRange.FarmAt(inside, farms, new Vector2(100f, 0f), 10f));
			// On the path out from the gate, and just past the farm's edge
			Assert.Equal(0, CityRange.FarmAt(inside, farms, new Vector2(0f, 60f), 10f));
			Assert.Equal(0, CityRange.FarmAt(inside, farms, new Vector2(48f, 100f), 10f));
			// Past the reach, and inside the walls even within the path's reach
			Assert.Equal(-1, CityRange.FarmAt(inside, farms, new Vector2(55f, 100f), 10f));
			Assert.Equal(-1, CityRange.FarmAt(inside, farms, new Vector2(0f, 45f), 10f));
			Assert.Equal(-1, CityRange.FarmAt(inside, farms, new Vector2(-100f, -100f), 10f));
		}
	}
}
