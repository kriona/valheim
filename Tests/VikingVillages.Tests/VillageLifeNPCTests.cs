using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules an NPC viking's village life goes by - how long a PC viking leaves a chore to an NPC viking,
	/// when an NPC viking running from an enemy is caught, which house a viking shelters in and until when, what keeps
	/// one woken by danger up, and which enemies keep NPC and PC vikings off work near them
	/// </summary>
	public class VillageLifeNPCTests
	{
		/// <summary>
		/// Checks that any enemy that fights back and isn't left alone keeps an NPC viking off work near it, and a PC
		/// viking only an alerted one that isn't out in deep water
		/// </summary>
		/// <param name="peaceful">Whether the viking is an NPC viking</param>
		/// <param name="fightsBack">Whether the enemy fights back</param>
		/// <param name="leftAlone">Whether it's left alone</param>
		/// <param name="alerted">Whether it's alerted</param>
		/// <param name="deepWater">Whether it's out in deep water</param>
		/// <param name="expected">Whether it keeps the viking off</param>
		[Theory]
		[InlineData(true, true, false, false, false, true)]
		[InlineData(true, true, false, true, true, true)]
		[InlineData(true, false, false, false, false, false)]
		[InlineData(true, true, true, true, false, false)]
		[InlineData(false, true, false, true, false, true)]
		[InlineData(false, true, false, false, false, false)]
		[InlineData(false, true, false, true, true, false)]
		[InlineData(false, false, false, true, false, false)]
		[InlineData(false, true, true, true, false, false)]
		public void KeptOffWorkByEnemies(bool peaceful, bool fightsBack, bool leftAlone, bool alerted, bool deepWater, bool expected)
		{
			Assert.Equal(expected, VillageLife.KeepsOffWork(peaceful, fightsBack, leftAlone, alerted, deepWater));
		}

		/// <summary>
		/// Checks that a PC viking leaves a chore it keeps finding to an NPC viking until DeferLimit has passed since it
		/// first found it, then takes it on
		/// </summary>
		[Fact]
		public void LeavesAChoreForAWhile()
		{
			float first = -1f;
			float last = -1f;
			Assert.True(VillageLife.Defers(ref first, ref last, 100f));
			Assert.Equal(100f, first, 3);
			Assert.True(VillageLife.Defers(ref first, ref last, 105f));
			Assert.True(VillageLife.Defers(ref first, ref last, 100f + VillageLife.DeferLimit - 1f));
			Assert.False(VillageLife.Defers(ref first, ref last, 100f + VillageLife.DeferLimit + 1f));
			Assert.Equal(100f, first, 3);
		}

		/// <summary>
		/// Checks that a chore that went unseen for longer than DeferGap starts its wait over
		/// </summary>
		[Fact]
		public void StartsOverAfterAGap()
		{
			float first = 100f;
			float last = 100f;
			float later = 100f + VillageLife.DeferGap + 1f;
			Assert.True(VillageLife.Defers(ref first, ref last, later));
			Assert.Equal(later, first, 3);
			Assert.Equal(later, last, 3);
		}

		/// <summary>
		/// Checks when an NPC viking trying to get away is caught - always when it can't get away with the enemy close,
		/// and otherwise only when it was hit while getting less than CornerGain farther in CornerTime
		/// </summary>
		/// <param name="hit">Whether it was hit</param>
		/// <param name="stuck">Whether it can't get away</param>
		/// <param name="gained">How much farther it got</param>
		/// <param name="trying">How long it has tried</param>
		/// <param name="expected">True when it's caught</param>
		[Theory]
		[InlineData(false, true, 5f, 0f, true)]
		[InlineData(true, false, 0f, 3f, true)]
		[InlineData(true, false, 0.5f, 4f, true)]
		[InlineData(true, false, 2f, 3f, false)]
		[InlineData(true, false, 0f, 1f, false)]
		[InlineData(false, false, 0f, 5f, false)]
		public void KnowsWhenCaught(bool hit, bool stuck, float gained, float trying, bool expected)
		{
			Assert.Equal(expected, VillageLife.IsCaught(hit, stuck, gained, trying));
		}

		/// <summary>
		/// Checks that a viking shelters in its own house while that's ShelterClearance or more from the enemy, its height
		/// left out
		/// </summary>
		[Fact]
		public void OwnHouseWhileClear()
		{
			Vector3 home = new Vector3(0f, 0f, 0f);
			Assert.True(VillageLife.ShelterClear(home, new Vector3(VillageLife.ShelterClearance, 30f, 0f)));
			Assert.False(VillageLife.ShelterClear(home, new Vector3(VillageLife.ShelterClearance - 1f, 0f, 0f)));
			List<Vector3> houses = new List<Vector3> { home, new Vector3(50f, 0f, 0f) };
			Assert.Equal(-1, VillageLife.ShelterPick(home, houses, new Vector3(0f, 0f, 30f), new Vector3(0f, 0f, 60f)));
		}

		/// <summary>
		/// Checks that a viking whose house the enemy stands by runs to the house clear of the enemy nearest it, as
		/// Plains-22's city vikings ran from across the city into the house a zombie viking stood by - and keeps its own
		/// when no house is clear
		/// </summary>
		[Fact]
		public void AnotherHouseWhenTheEnemyIsByIt()
		{
			Vector3 home = new Vector3(22f, 0f, 38f);
			Vector3 zombie = new Vector3(15f, 0f, 39f);
			Vector3 viking = new Vector3(-3f, 0f, -59f);
			List<Vector3> houses = new List<Vector3> { home, new Vector3(13f, 0f, -37f), new Vector3(-30f, 0f, 0f), new Vector3(20f, 0f, 25f) };
			Assert.Equal(1, VillageLife.ShelterPick(home, houses, zombie, viking));
			List<Vector3> near = new List<Vector3> { home, new Vector3(20f, 0f, 25f) };
			Assert.Equal(-1, VillageLife.ShelterPick(home, near, zombie, viking));
		}

		/// <summary>
		/// Checks which creature near the village keeps an NPC viking woken by danger up - in a city only one inside its
		/// walls, even a threat outside them, and elsewhere only a threat
		/// </summary>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="insideWalls">Whether the creature is inside the city's walls</param>
		/// <param name="threat">Whether the creature is a threat</param>
		/// <param name="expected">True when it keeps the viking up</param>
		[Theory]
		[InlineData(true, true, false, true)]
		[InlineData(true, false, true, false)]
		[InlineData(true, false, false, false)]
		[InlineData(false, false, true, true)]
		[InlineData(false, false, false, false)]
		public void KeepsUpOnlyForDanger(bool city, bool insideWalls, bool threat, bool expected)
		{
			Assert.Equal(expected, VillageLife.KeepsUp(city, insideWalls, threat));
		}

		/// <summary>
		/// Checks that an NPC viking shelters on while there's danger, and until ShelterLinger seconds after the last of it
		/// </summary>
		[Fact]
		public void SheltersUntilTheDangerHasPassed()
		{
			float until = VillageLife.ShelterEnd(true, 0f, 100f);
			Assert.Equal(100f + VillageLife.ShelterLinger, until, 3);
			until = VillageLife.ShelterEnd(true, until, 110f);
			Assert.Equal(110f + VillageLife.ShelterLinger, until, 3);
			until = VillageLife.ShelterEnd(false, until, 115f);
			Assert.Equal(110f + VillageLife.ShelterLinger, until, 3);
		}

		/// <summary>
		/// Checks that a city's NPC viking inside the walls carries on with its work only while the enemy is outside them
		/// and hasn't just hurt it, and that one outside the walls runs from any enemy
		/// </summary>
		/// <param name="insideWalls">Whether the viking is inside the walls</param>
		/// <param name="enemyInside">Whether the enemy is inside them</param>
		/// <param name="sinceHurt">Seconds since the viking was last hurt</param>
		/// <param name="expected">True when it carries on</param>
		[Theory]
		[InlineData(true, false, 100f, true)]
		[InlineData(true, false, 1f, false)]
		[InlineData(true, true, 100f, false)]
		[InlineData(false, false, 100f, false)]
		[InlineData(false, true, 100f, false)]
		public void CarriesOnWithTheEnemyOutsideTheWalls(bool insideWalls, bool enemyInside, float sinceHurt, bool expected)
		{
			Assert.Equal(expected, VillageLife.CarriesOnInside(insideWalls, enemyInside, sinceHurt));
		}

		/// <summary>
		/// Checks that a PC viking holds off slaughtering for a busy butcher knife until the wait's limit, found busy
		/// at checks further apart than the NPC chores' gap, and starts the wait over once it's gone unseen for its gap
		/// </summary>
		[Fact]
		public void WaitsForTheButcherKnifeUpToItsLimit()
		{
			float first = -1f;
			float last = -1f;
			Assert.True(VillageLife.Defers(ref first, ref last, 100f, VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitGap));
			Assert.True(VillageLife.Defers(ref first, ref last, 100f + VillageLife.KnifeWaitLimit / 2f, VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitGap));
			Assert.True(VillageLife.Defers(ref first, ref last, 100f + VillageLife.KnifeWaitLimit - 1f, VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitGap));
			Assert.False(VillageLife.Defers(ref first, ref last, 100f + VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitGap));
			float later = last + VillageLife.KnifeWaitGap + 1f;
			Assert.True(VillageLife.Defers(ref first, ref last, later, VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitGap));
		}
	}
}
