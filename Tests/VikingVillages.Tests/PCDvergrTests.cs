using System.Collections.Generic;
using System.Linq;
using Kriona.Vikings;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a PC Dvergr's model follows the viking under it, where it comes from and sleeps, how hard it shoots, and
	/// the command that tries it out
	/// </summary>
	public class PCDvergrTests
	{
		/// <summary>
		/// How high a Dvergr's thighs are at rest, as a share of the player's
		/// </summary>
		private const float Scale = 0.6f;

		/// <summary>
		/// Checks that two points are in the same place
		/// </summary>
		/// <param name="expected">Where it should be</param>
		/// <param name="actual">Where it is</param>
		private static void AssertNear(Vector3 expected, Vector3 actual)
		{
			Assert.True(Vector3.Distance(expected, actual) < 0.001f, "Expected (" + expected.x + ", " + expected.y + ", " + expected.z + "), got (" + actual.x + ", " + actual.y + ", " + actual.z + ")");
		}

		/// <summary>
		/// Checks that a Dvergr's stars multiply its health, so a 2-star Ambassador has three times a mage's
		/// </summary>
		[Fact]
		public void StarsMultiplyHealth()
		{
			Assert.Equal(350f, PCDvergr.MaxHealth(PCDvergr.Health, 1));
			Assert.Equal(1050f, PCDvergr.MaxHealth(PCDvergr.Health, Envoy.AmbassadorLevel));
			Assert.Equal(3000f, PCDvergr.MaxHealth(PCDvergr.AshlandsHealth, Envoy.AmbassadorLevel));
			Assert.Equal(350f, PCDvergr.MaxHealth(PCDvergr.Health, 0));
		}

		[Fact]
		public void EachDvergrBoneFollowsOneOfThePlayers()
		{
			List<PCDvergrBones.Pair> pairs = PCDvergrBones.Pairs();
			Assert.Equal(pairs.Count, pairs.Select((PCDvergrBones.Pair pair) => pair.Dvergr).Distinct().Count());
			Assert.Equal(pairs.Count, pairs.Select((PCDvergrBones.Pair pair) => pair.Player).Distinct().Count());
			// 7 up the back, then for each side a shoulder, an arm of 3, 15 finger joints and a leg of 4
			Assert.Equal(7 + 2 * 23, pairs.Count);
		}

		[Fact]
		public void KeepsEachSideOnItsOwnSide()
		{
			foreach (PCDvergrBones.Pair pair in PCDvergrBones.Pairs())
			{
				Assert.Equal(pair.Player.StartsWith("Left"), pair.Dvergr.StartsWith("l."));
				Assert.Equal(pair.Player.StartsWith("Right"), pair.Dvergr.StartsWith("r."));
			}
		}

		[Fact]
		public void PairsTheHipsFeetAndThighsItsPlacedBy()
		{
			List<PCDvergrBones.Pair> pairs = PCDvergrBones.Pairs();
			for (int i = 0; i < PCDvergrBones.PlayerFeet.Length; i++)
			{
				Assert.Contains(pairs, (PCDvergrBones.Pair pair) => pair.Player == PCDvergrBones.PlayerFeet[i] && pair.Dvergr == PCDvergrBones.DvergrFeet[i]);
			}
			for (int i = 0; i < PCDvergrBones.PlayerThighs.Length; i++)
			{
				Assert.Contains(pairs, (PCDvergrBones.Pair pair) => pair.Player == PCDvergrBones.PlayerThighs[i] && pair.Dvergr == PCDvergrBones.DvergrThighs[i]);
			}
			// Turning the hips turns everything else, so they come first
			Assert.Equal(PCDvergrBones.DvergrHip, pairs[0].Dvergr);
		}

		[Theory]
		[InlineData(-1f, 0.05f, 0f, -0.52f, -0.85f, 0f)]
		[InlineData(0f, 1f, 0f, 0f, 0f, 2f)]
		[InlineData(0f, 1f, 0f, 0f, 3f, 0f)]
		[InlineData(1f, 0f, 0f, -1f, 0f, 0f)]
		[InlineData(0f, 0f, 1f, 0f, 0f, -1f)]
		public void TurnsOneWayToAnother(float fromX, float fromY, float fromZ, float toX, float toY, float toZ)
		{
			Vector3 from = new Vector3(fromX, fromY, fromZ);
			Vector3 to = new Vector3(toX, toY, toZ);
			AssertNear(to.normalized, PCDvergrBones.Turn(from, to) * from.normalized);
		}

		[Fact]
		public void LoweringAnArmKeepsItsFrontToTheFront()
		{
			Quaternion turn = PCDvergrBones.Turn(Vector3.left, new Vector3(-1f, -1f, 0f));
			AssertNear(Vector3.forward, turn * Vector3.forward);
		}

		[Fact]
		public void TurnsNothingWithoutADirection()
		{
			AssertNear(Vector3.up, PCDvergrBones.Turn(Vector3.zero, Vector3.right) * Vector3.up);
		}

		[Fact]
		public void UndoesATurn()
		{
			Quaternion turn = PCDvergrBones.Turn(Vector3.up, new Vector3(1f, 2f, 3f));
			Vector3 point = new Vector3(0.3f, -0.4f, 0.5f);
			AssertNear(point, PCDvergrBones.Undo(turn) * (turn * point));
		}

		[Fact]
		public void StandsOnItsShorterLegsAndSitsWhereTheVikingSits()
		{
			Vector3 player = new Vector3(0.1f, 1f, -0.2f);
			AssertNear(player * Scale, PCDvergrBones.HipSpot(player, Scale, 0f));
			AssertNear(player, PCDvergrBones.HipSpot(player, Scale, 1f));
		}

		[Fact]
		public void SetsItsFeetOnTheGround()
		{
			// Standing with the viking's feet down and its own hanging 5 cm over the ground, it comes down onto it
			Assert.Equal(-0.05f, PCDvergrBones.FootShift(0f, 0.05f, Scale, 0f), 3);
			// Both feet off the ground in a run, it's as far off it, to scale
			Assert.Equal(0.06f, PCDvergrBones.FootShift(0.1f, 0f, Scale, 0f), 3);
		}

		[Fact]
		public void MovesOnlySoFarForItsFeet()
		{
			Assert.Equal(PCDvergrBones.MostFootShift, PCDvergrBones.FootShift(2f, 0f, Scale, 0f), 3);
			Assert.Equal(-PCDvergrBones.MostFootShift, PCDvergrBones.FootShift(0f, 2f, Scale, 0f), 3);
			Assert.Equal(0f, PCDvergrBones.FootShift(0f, 0.05f, Scale, 1f), 3);
		}

		[Fact]
		public void LiftsAFootOutOfTheGround()
		{
			Assert.Equal(0.1f, PCDvergrBones.FootLift(0.1f, 0f), 3);
			Assert.Equal(0.05f, PCDvergrBones.FootLift(0.1f, 0.5f), 3);
			Assert.Equal(0f, PCDvergrBones.FootLift(-0.1f, 0f), 3);
			// A table beside the foot isn't ground it stands on
			Assert.Equal(0f, PCDvergrBones.FootLift(PCDvergrBones.MostFootLift + 0.1f, 0f), 3);
		}

		[Theory]
		[InlineData(0f)]
		[InlineData(0.05f)]
		public void BendsTheKneeForwardForALiftedFoot(float bent)
		{
			Vector3 thigh = new Vector3(0f, 0.6f, 0f);
			Vector3 knee = new Vector3(0f, 0.3f, bent);
			Vector3 foot = Vector3.zero;
			Vector3 target = new Vector3(0f, 0.15f, 0f);
			Vector3 moved = PCDvergrBones.Knee(thigh, knee, foot, target, Vector3.forward);
			Assert.Equal(Vector3.Distance(thigh, knee), Vector3.Distance(thigh, moved), 3);
			Assert.Equal(Vector3.Distance(knee, foot), Vector3.Distance(moved, target), 3);
			Assert.True(moved.z > bent);
		}

		[Fact]
		public void RollsTheModelItsMarkSays()
		{
			Assert.Equal(1, PCDvergr.ModelOf(PCDvergr.Woman));
			Assert.Equal(0, PCDvergr.ModelOf(PCDvergr.Man));
			Assert.Equal(1, PCDvergr.ModelOf(PCDvergr.Hildir));
			Assert.Equal(0, PCDvergr.ModelOf(PCDvergr.Haldor));
			Assert.Equal(-1, PCDvergr.ModelOf(0));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void MarksAWomanAsAWomanAndAManAsAMan(bool npc)
		{
			Assert.Equal(1, PCDvergr.ModelOf(PCDvergr.MarkFor(true, npc)));
			Assert.Equal(0, PCDvergr.ModelOf(PCDvergr.MarkFor(false, npc)));
		}

		[Fact]
		public void AnNPCDvergrWearsHaldorsOrHildirsModel()
		{
			Assert.Equal("Haldor", PCDvergrModel.For(PCDvergr.MarkFor(false, true)).Prefab);
			Assert.Equal("Hildir", PCDvergrModel.For(PCDvergr.MarkFor(true, true)).Prefab);
			Assert.Equal("Dverger", PCDvergrModel.For(PCDvergr.MarkFor(false, false)).Prefab);
			Assert.Equal("Dverger", PCDvergrModel.For(PCDvergr.MarkFor(true, false)).Prefab);
		}

		[Fact]
		public void NamesEachOfHaldorsBonesAsADvergrs()
		{
			PCDvergrModel haldor = PCDvergrModel.For(PCDvergr.Haldor);
			HashSet<string> follows = new HashSet<string>(PCDvergrBones.Pairs().Select((PCDvergrBones.Pair pair) => pair.Dvergr));
			Assert.All(haldor.Bones.Values, (string name) => Assert.Contains(name, follows));
			Assert.Equal(haldor.Bones.Count, haldor.Bones.Values.Distinct().Count());
			// All but the neck he doesn't have and the jaw his beard hangs from
			Assert.Equal(follows.Count - 2, haldor.Bones.Count);
			Assert.Equal("l.hand", haldor.DvergrName("Wrist.l"));
			Assert.Equal("r.little2", haldor.DvergrName("Pinky2.r"));
			Assert.Equal("CapeCenter1", haldor.DvergrName("CapeCenter1"));
			Assert.Equal("Hip", PCDvergrModel.For(PCDvergr.Hildir).DvergrName("Hip"));
		}

		[Fact]
		public void TurnsAModelHalfAround()
		{
			AssertNear(new Vector3(-1f, 2f, -3f), PCDvergrBones.HalfTurn * new Vector3(1f, 2f, 3f));
		}

		[Theory]
		[InlineData(Heightmap.Biome.Meadows, Heightmap.Biome.Mistlands)]
		[InlineData(Heightmap.Biome.Mistlands, Heightmap.Biome.Mistlands)]
		[InlineData(Heightmap.Biome.AshLands, Heightmap.Biome.AshLands)]
		[InlineData(Heightmap.Biome.DeepNorth, Heightmap.Biome.DeepNorth)]
		public void ComesFromTheMistlandsOrPastThem(Heightmap.Biome from, Heightmap.Biome home)
		{
			Assert.Equal(VikingGear.IndexOf(home), PCDvergr.HomeOf(VikingGear.IndexOf(from)));
		}

		[Fact]
		public void OneWithNoHomeNotedIsFromTheMistlands()
		{
			Assert.Equal(VikingGear.IndexOf(Heightmap.Biome.Mistlands), PCDvergr.Home(null));
			Assert.False(PCDvergr.PastMistlands(null));
		}

		[Theory]
		[InlineData(Heightmap.Biome.Mistlands, 350f, "SwordMistwalker", "CrossbowArbalest", false)]
		[InlineData(Heightmap.Biome.AshLands, 1000f, "MaceEldner", "CrossbowRipper", true)]
		[InlineData(Heightmap.Biome.DeepNorth, 1500f, "SwordGold", "CrossbowGold", true)]
		public void EachHomeHasItsHealthAndWeapons(Heightmap.Biome biome, float health, string melee, string ranged, bool past)
		{
			int home = VikingGear.IndexOf(biome);
			Assert.Equal(health, PCDvergr.HealthOf(home));
			Assert.Contains(melee, PCDvergr.MeleeOf(home));
			Assert.Contains(ranged, PCDvergr.RangedOf(home));
			Assert.Equal(past, PCDvergr.PastMistlands(home));
			Assert.Equal(biome == Heightmap.Biome.DeepNorth, PCDvergr.OfDeepNorth(home));
		}

		[Fact]
		public void TheDeepNorthsCarryNoFistsMadeForAPlayersHands()
		{
			Assert.DoesNotContain("FistGold", PCDvergr.DeepNorthMelee);
			Assert.Equal(PCDvergr.DeepNorthMelee.Length, new HashSet<string>(PCDvergr.DeepNorthMelee).Count);
		}

		[Fact]
		public void SleepsOnlyInADvergrsBed()
		{
			int dvergrs = "DvergrWoodBed".GetStableHashCode();
			int vikings = "bed".GetStableHashCode();
			Assert.True(PCDvergr.SleepsIn(true, dvergrs));
			Assert.False(PCDvergr.SleepsIn(true, vikings));
			Assert.False(PCDvergr.SleepsIn(false, dvergrs));
			Assert.True(PCDvergr.SleepsIn(false, vikings));
		}

		[Theory]
		[InlineData(200f, Heightmap.Biome.Mistlands, 0.55f)]
		[InlineData(110f, Heightmap.Biome.Mistlands, 1f)]
		[InlineData(80f, Heightmap.Biome.Mistlands, 1f)]
		[InlineData(200f, Heightmap.Biome.AshLands, 1f)]
		[InlineData(420f, Heightmap.Biome.AshLands, 0.5f)]
		[InlineData(250f, Heightmap.Biome.DeepNorth, 1f)]
		[InlineData(500f, Heightmap.Biome.DeepNorth, 0.5f)]
		public void ShootsNoHarderThanADvergrsCrossbow(float damage, Heightmap.Biome biome, float share)
		{
			Assert.Equal(share, VikingCore.ShotShare(damage, VikingGear.IndexOf(biome)), 3);
		}

		[Fact]
		public void EveryWordOfTheCommandIsUnderstood()
		{
			foreach (string word in TryDvergrCommand.Words())
			{
				Assert.True(TryDvergrCommand.Parse(word.ToUpperInvariant(), out TryOut what));
				Assert.Equal(word == "stop", what == TryOut.None);
			}
		}

		[Theory]
		[InlineData("dvergrprops_chair", -0.125f)]
		[InlineData("dvergrprops_stool", -0.08f)]
		public void SitsOnTheDvergrsSeatsAsHighAsOnAChair(string prop, float height)
		{
			Assert.Equal(height, TryOutSeat.Seats[prop].y, 3);
		}

		/// <summary>
		/// Checks that a player looking at or using a Dvergr's bed gets its own answers rather than those of the game's
		/// beds, which would let them claim it
		/// </summary>
		[Fact]
		public void NoPlayerClaimsADvergrsBed()
		{
			Assert.Equal(typeof(DvergrBed), Answers(typeof(Interactable), nameof(Interactable.Interact)));
			Assert.Equal(typeof(DvergrBed), Answers(typeof(Hoverable), nameof(Hoverable.GetHoverText)));
		}

		/// <summary>
		/// Finds the class whose method a Dvergr's bed answers the game with
		/// </summary>
		/// <param name="asked">The interface the game asks through</param>
		/// <param name="method">The method's name</param>
		/// <returns>The class</returns>
		private static System.Type Answers(System.Type asked, string method)
		{
			System.Reflection.InterfaceMapping map = typeof(DvergrBed).GetInterfaceMap(asked);
			return(map.TargetMethods[System.Array.FindIndex(map.InterfaceMethods, (System.Reflection.MethodInfo each) => each.Name == method)].DeclaringType);
		}

		/// <summary>
		/// Checks that a dying Dvergr's tools are told from the weapons it fights with, axes included
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="toolType">Whether the game counts it as a tool</param>
		/// <param name="pickaxe">Whether it's a pickaxe</param>
		/// <param name="chops">Whether it chops trees</param>
		/// <param name="expected">Whether it's a tool</param>
		[Theory]
		[InlineData("Hammer", true, false, false, true)]
		[InlineData("Scythe", false, false, false, true)]
		[InlineData("KnifeButcher", false, false, false, true)]
		[InlineData("PickaxeBlackMetal", false, true, false, true)]
		[InlineData("AxeBlackMetal", false, false, true, true)]
		[InlineData("AxeIron", false, false, true, true)]
		[InlineData("AxeJotunBane", false, false, true, false)]
		[InlineData("BattleaxeSkullSplittur", false, false, true, false)]
		[InlineData("AxeBerzerkr", false, false, true, false)]
		[InlineData("SwordMistwalker", false, false, false, false)]
		[InlineData("CrossbowArbalest", false, false, false, false)]
		public void DropsToolsButNotWeapons(string prefab, bool toolType, bool pickaxe, bool chops, bool expected)
		{
			Assert.Equal(expected, PCDvergr.IsTool(prefab, toolType, pickaxe, chops));
		}

		[Theory]
		[InlineData("")]
		[InlineData(null)]
		[InlineData("none")]
		[InlineData("3")]
		[InlineData("juggle")]
		public void OtherWordsAreNot(string word)
		{
			Assert.False(TryDvergrCommand.Parse(word, out TryOut _));
		}
	}
}
