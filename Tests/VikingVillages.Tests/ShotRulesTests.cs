using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules an archer weighs a shot by - how a tried arrow flies, which arrows it tries, its chance of
	/// hitting, and the spots it tries for a clear shot
	/// </summary>
	public class ShotRulesTests
	{
		/// <summary>
		/// Checks that an arrow aimed ahead of an enemy crossing its way meets it - both get there at the same moment
		/// </summary>
		[Fact]
		public void AimsWhereAMovingEnemyWillBe()
		{
			Vector3 toTarget = new Vector3(0f, 0f, 18f);
			Vector3 velocity = new Vector3(10f, 0f, 0f);
			Vector3 lead = ShotRules.Lead(toTarget, velocity, 60f);
			Assert.Equal((toTarget + lead).magnitude / 60f, lead.x / 10f, 3);
			Assert.InRange(lead.x, 3f, 3.1f);
			Assert.Equal(0f, lead.z, 4);
		}

		/// <summary>
		/// Checks that an archer aims right at an enemy that hardly moves, and no farther ahead of any than LeadTimeMost
		/// takes it
		/// </summary>
		[Fact]
		public void AimsOnlySoFarAhead()
		{
			Vector3 toTarget = new Vector3(0f, 0f, 20f);
			Assert.Equal(Vector3.zero, ShotRules.Lead(toTarget, new Vector3(0.5f, 0f, 0f), 60f));
			Assert.Equal(Vector3.zero, ShotRules.Lead(toTarget, new Vector3(10f, 0f, 0f), 0f));
			Assert.Equal(10f * ShotRules.LeadTimeMost, ShotRules.Lead(toTarget, new Vector3(10f, 0f, 0f), 5f).x, 3);
		}

		/// <summary>
		/// Checks that a skilled archer aims ahead more often than a new one, and judges it better
		/// </summary>
		/// <param name="level">Its skill with its bow</param>
		/// <param name="tries">Its roll for whether it aims ahead</param>
		/// <param name="judges">Its roll for how it misjudges it</param>
		/// <param name="expected">How far ahead it aims, as a share of a perfect aim</param>
		[Theory]
		[InlineData(0f, 0.1f, 0f, 1f)]
		[InlineData(0f, 0.1f, 1f, 1.5f)]
		[InlineData(0f, 0.1f, -1f, 0.5f)]
		[InlineData(0f, 0.3f, 0f, 0f)]
		[InlineData(100f, 0.9f, 1f, 1.1f)]
		[InlineData(100f, 0.9f, -1f, 0.9f)]
		[InlineData(100f, 0.96f, 0f, 0f)]
		public void AimsAheadBySkill(float level, float tries, float judges, float expected)
		{
			Assert.Equal(expected, ShotRules.LeadShare(level, tries, judges), 3);
		}

		/// <summary>
		/// Checks the odds PROGRESSION.md gives the archers of each biome, at the middle of its skills
		/// </summary>
		/// <param name="level">The skill</param>
		/// <param name="chance">The chance it aims ahead</param>
		/// <param name="off">The most it misjudges how far by</param>
		[Theory]
		[InlineData(6.5f, 0.25f, 0.47f)]
		[InlineData(19f, 0.34f, 0.42f)]
		[InlineData(31.5f, 0.44f, 0.37f)]
		[InlineData(44f, 0.53f, 0.32f)]
		[InlineData(56f, 0.62f, 0.28f)]
		[InlineData(69f, 0.72f, 0.22f)]
		[InlineData(81.5f, 0.81f, 0.17f)]
		[InlineData(94f, 0.91f, 0.12f)]
		public void AimsAheadAsTheDocsSay(float level, float chance, float off)
		{
			Assert.InRange(ShotRules.LeadChance(level), chance - 0.0051f, chance + 0.0051f);
			Assert.InRange(ShotRules.LeadOff(level), off - 0.0051f, off + 0.0051f);
		}

		/// <summary>
		/// Checks that an arrow with no gravity or drag flies straight at its speed
		/// </summary>
		[Fact]
		public void ArrowFliesStraightWithNoGravity()
		{
			Vector3 position = Vector3.zero;
			Vector3 velocity = new Vector3(0f, 0f, 50f);
			ShotRules.Step(ref position, ref velocity, 0f, 0f, 0.1f);
			Assert.Equal(5f, position.z, 4);
			Assert.Equal(0f, position.y, 4);
			Assert.Equal(50f, velocity.z, 4);
		}

		/// <summary>
		/// Checks that gravity pulls an arrow down and drag slows it, the way the game moves one
		/// </summary>
		[Fact]
		public void GravityPullsDownAndDragSlows()
		{
			Vector3 position = Vector3.zero;
			Vector3 velocity = new Vector3(0f, 0f, 50f);
			ShotRules.Step(ref position, ref velocity, 10f, 0f, 0.1f);
			Assert.Equal(-1f, velocity.y, 4);
			Assert.True(position.y < 0f);
			Vector3 dragged = new Vector3(0f, 0f, 50f);
			Vector3 at = Vector3.zero;
			ShotRules.Step(ref at, ref dragged, 0f, 0.001f, 0.1f);
			Assert.True(dragged.z < 50f);
		}

		/// <summary>
		/// Checks that turning a direction about the up axis keeps it level and of the same length
		/// </summary>
		[Fact]
		public void TurnKeepsLengthAndLevel()
		{
			Vector3 turned = ShotRules.Turn(Vector3.forward, Vector3.up, 90f);
			Assert.Equal(1f, turned.magnitude, 4);
			Assert.Equal(0f, turned.y, 4);
			Assert.Equal(1f, Mathf.Abs(turned.x), 4);
		}

		/// <summary>
		/// Checks that a launch angle tips a level shot up and leaves it alone at 0
		/// </summary>
		[Fact]
		public void LaunchAngleTipsTheShotUp()
		{
			Assert.Equal(Vector3.forward, ShotRules.Launch(Vector3.forward, 0f));
			Vector3 tipped = ShotRules.Launch(Vector3.forward, 10f);
			Assert.True(Mathf.Abs(tipped.y) > 0.1f);
			Assert.Equal(1f, tipped.magnitude, 4);
		}

		/// <summary>
		/// Checks that an archer tries the arrow straight where it aims first, and four more across a bow's spread, or
		/// only the one with none
		/// </summary>
		[Fact]
		public void TriesAcrossTheSpread()
		{
			List<Vector3> tries = ShotRules.Tries(Vector3.forward, 5f);
			Assert.Equal(5, tries.Count);
			Assert.Equal(Vector3.forward, tries[0]);
			float expected = 5f * ShotRules.SpreadShare;
			for (int i = 1; i < tries.Count; i++)
			{
				Assert.Equal(expected, Vector3.Angle(Vector3.forward, tries[i]), 1);
			}
			Assert.True(tries[3].y > 0f != tries[4].y > 0f);
			Assert.Single(ShotRules.Tries(Vector3.forward, 0f));
		}

		/// <summary>
		/// Checks the chance of a shot hitting and that it's worth shooting only from MinChance up
		/// </summary>
		[Fact]
		public void WorthShootingFromEnoughHits()
		{
			Assert.Equal(0f, ShotRules.Chance(0, 0));
			Assert.Equal(0.6f, ShotRules.Chance(3, 5), 4);
			Assert.True(ShotRules.WorthShooting(ShotRules.Chance(3, 5)));
			Assert.False(ShotRules.WorthShooting(ShotRules.Chance(2, 5)));
			Assert.False(ShotRules.WorthShooting(0f));
		}

		/// <summary>
		/// Checks that an archer aims at a weak spot only when its arrow lands on it, enough of its arrows would hit the
		/// enemy, and they'd hurt it more than ones aimed at its middle
		/// </summary>
		/// <param name="straightOn">Whether the arrow loosed straight at the spot lands on it</param>
		/// <param name="chance">The chance of hitting the enemy when aiming at the spot</param>
		/// <param name="damage">What an arrow aimed at the spot deals on average</param>
		/// <param name="middleDamage">What an arrow aimed at the enemy's middle deals on average</param>
		/// <param name="expected">Whether it aims at the spot</param>
		[Theory]
		[InlineData(true, 1f, 100f, 50f, true)]
		[InlineData(true, 0.6f, 60f, 0f, true)]
		[InlineData(false, 1f, 100f, 50f, false)]
		[InlineData(true, 0.4f, 80f, 50f, false)]
		[InlineData(true, 0.6f, 40f, 50f, false)]
		[InlineData(true, 1f, 50f, 50f, false)]
		public void AimsAtWeakSpotOnlyWhenItPays(bool straightOn, float chance, float damage, float middleDamage, bool expected)
		{
			Assert.Equal(expected, ShotRules.AimsAtWeakSpot(straightOn, chance, damage, middleDamage));
		}

		/// <summary>
		/// Checks that taking a launch angle off an aim leaves the shot flying the way it was meant to once the game tips
		/// it up
		/// </summary>
		/// <param name="launchAngle">The launch angle</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(10f)]
		[InlineData(-15f)]
		public void AllowsForTheLaunchAngle(float launchAngle)
		{
			Vector3 meant = new Vector3(3f, 1f, 12f);
			Vector3 flies = ShotRules.Launch(ShotRules.Launch(meant, -launchAngle), launchAngle);
			Assert.True(Vector3.Distance(meant, flies) < 0.001f);
		}

		/// <summary>
		/// Checks that an arrow aimed above a weak spot by its drop comes down on it, flown the way the game moves one
		/// </summary>
		[Fact]
		public void AimingAboveByTheDropLandsOnTheSpot()
		{
			float speed = 60f;
			float gravity = 5f;
			Vector3 spot = new Vector3(0f, 0f, 18f);
			Vector3 position = Vector3.zero;
			Vector3 velocity = (spot + Vector3.up * ShotRules.Drop(18f, speed, gravity)).normalized * speed;
			while (position.z < spot.z)
			{
				ShotRules.Step(ref position, ref velocity, gravity, 0f, 0.01f);
			}
			Assert.InRange(position.y, -0.05f, 0.05f);
			Assert.Equal(0f, ShotRules.Drop(18f, 0f, gravity));
		}

		/// <summary>
		/// An archer's eyes, and where its bow looses an arrow from as it faces along z
		/// </summary>
		private static readonly Vector3 eye = new Vector3(0f, 1.8f, 0f);
		private static readonly Vector3 bow = new Vector3(0.1f, 1.5f, 1f);

		/// <summary>
		/// Looses a shot the way the game does - from the bow, the way the eyes look, tipped up by the launch angle - and
		/// finds how near it comes to a target
		/// </summary>
		/// <param name="look">The point the archer looks at</param>
		/// <param name="target">Where the target is as the shot is loosed</param>
		/// <param name="velocity">How fast the target is moving</param>
		/// <param name="speed">How fast the shot flies off</param>
		/// <param name="gravity">The shot's gravity</param>
		/// <param name="launchAngle">The launch angle</param>
		/// <returns>The nearest it comes, in meters</returns>
		private static float NearestTo(Vector3 look, Vector3 target, Vector3 velocity, float speed, float gravity, float launchAngle)
		{
			const float step = 0.001f;
			Vector3 position = bow;
			Vector3 flying = ShotRules.Launch((look - eye).normalized, launchAngle) * speed;
			float nearest = Vector3.Distance(position, target);
			for (float time = step; time < 4f; time += step)
			{
				ShotRules.Step(ref position, ref flying, gravity, 0f, step);
				nearest = Mathf.Min(nearest, Vector3.Distance(position, target + velocity * time));
			}
			return(nearest);
		}

		/// <summary>
		/// Checks that a shot passes through what it's aimed at, near and far, level, uphill and downhill, from a bow and
		/// from a staff the game tips down
		/// </summary>
		/// <param name="up">How far above the archer's feet the target is</param>
		/// <param name="away">How far off it is</param>
		/// <param name="speed">How fast the shot flies off</param>
		/// <param name="gravity">Its gravity</param>
		/// <param name="launchAngle">The launch angle</param>
		[Theory]
		[InlineData(1f, 3f, 50f, 5f, 0f)]
		[InlineData(0.56f, 18f, 50f, 5f, 0f)]
		[InlineData(1f, 50f, 50f, 5f, 0f)]
		[InlineData(1f, 50f, 35f, 5f, 0f)]
		[InlineData(12f, 18f, 50f, 5f, 0f)]
		[InlineData(40f, 20f, 50f, 5f, 0f)]
		[InlineData(-12f, 18f, 50f, 5f, 0f)]
		[InlineData(-30f, 40f, 50f, 5f, 0f)]
		[InlineData(1f, 18f, 20f, 4f, -5f)]
		[InlineData(8f, 18f, 20f, 4f, -5f)]
		public void ShotPassesThroughWhatItIsAimedAt(float up, float away, float speed, float gravity, float launchAngle)
		{
			Vector3 target = new Vector3(0f, up, away);
			Vector3 look = ShotRules.LookToHit(eye, bow, target, Vector3.zero, speed, gravity, launchAngle);
			Assert.InRange(NearestTo(look, target, Vector3.zero, speed, gravity, launchAngle), 0f, 0.05f);
		}

		/// <summary>
		/// Checks that a shot meets a moving target, both getting there at the same moment
		/// </summary>
		/// <param name="across">How fast it moves across the archer's way</param>
		/// <param name="climbing">How fast it climbs</param>
		/// <param name="away">How fast it moves away</param>
		[Theory]
		[InlineData(8f, 0f, 0f)]
		[InlineData(-6f, 3f, 4f)]
		[InlineData(0f, -4f, -10f)]
		public void ShotMeetsAMovingTarget(float across, float climbing, float away)
		{
			Vector3 target = new Vector3(0f, 10f, 30f);
			Vector3 velocity = new Vector3(across, climbing, away);
			Vector3 look = ShotRules.LookToHit(eye, bow, target, velocity, 50f, 5f, 0f);
			Assert.InRange(NearestTo(look, target, velocity, 50f, 5f, 0f), 0f, 0.05f);
		}

		/// <summary>
		/// Checks that an archer never looks back or off to the side for a target nearly overhead, no farther off than its
		/// bow
		/// </summary>
		/// <param name="away">How far off the target is, seen from above</param>
		[Theory]
		[InlineData(0.5f)]
		[InlineData(1f)]
		[InlineData(1.5f)]
		[InlineData(2.1f)]
		public void LooksTowardATargetOverhead(float away)
		{
			Vector3 look = ShotRules.LookToHit(eye, bow, new Vector3(0f, 6f, away), Vector3.zero, 50f, 5f, 0f) - eye;
			Assert.True(look.z > 0f);
			// Within the 8 degrees an archer can be off facing its aim and still shoot
			Assert.InRange(Mathf.Atan2(Mathf.Abs(look.x), look.z) * Mathf.Rad2Deg, 0f, 8f);
		}

		/// <summary>
		/// Checks that an arrow has flown past its target only once it's past it and a little more
		/// </summary>
		[Fact]
		public void FlownPastOnlyBeyondTheTarget()
		{
			Assert.False(ShotRules.FlownPast(10f, 10f, 0.5f));
			Assert.True(ShotRules.FlownPast(10f + 0.5f + ShotRules.PastTarget + 0.01f, 10f, 0.5f));
		}

		/// <summary>
		/// Checks that the spots tried for a clear shot are on rings around the archer, nearest first, each within the
		/// range it shoots from, and the first on each ring off to the side of the line to the target
		/// </summary>
		[Fact]
		public void SpotsAreNearestFirstAndInRange()
		{
			Vector3 from = Vector3.zero;
			Vector3 target = new Vector3(0f, 0f, 12f);
			List<Vector3> spots = ShotRules.Spots(from, target, 4f, 18f);
			Assert.NotEmpty(spots);
			float last = 0f;
			foreach (Vector3 spot in spots)
			{
				float fromArcher = spot.magnitude;
				Assert.True(fromArcher >= last - 0.001f);
				last = fromArcher;
				float toTarget = Vector3.Distance(spot, target);
				Assert.InRange(toTarget, 4f, 18f);
			}
			Assert.Equal(ShotRules.SpotRingStep, spots[0].magnitude, 3);
			Assert.Equal(0f, spots[0].z, 3);
		}

		/// <summary>
		/// Checks that spots too near the target are left out, so an archer never steps in close to shoot
		/// </summary>
		[Fact]
		public void SpotsLeaveOutTooNear()
		{
			Vector3 target = new Vector3(0f, 0f, 5f);
			foreach (Vector3 spot in ShotRules.Spots(Vector3.zero, target, 4f, 18f))
			{
				Assert.True(Vector3.Distance(spot, target) >= 4f);
			}
		}

		/// <summary>
		/// Checks that an archer at the foot of a tower steps back for a shot at an enemy up on it - to spots no nearer the
		/// enemy than it's high and in bowshot, the nearest to the archer first
		/// </summary>
		[Fact]
		public void StepsBackFromAnEnemyUpHigh()
		{
			Vector3 target = new Vector3(2f, 8f, 1f);
			List<Vector3> spots = ShotRules.SpotsAround(Vector3.zero, target, 4f, 16f);
			Assert.NotEmpty(spots);
			float last = 0f;
			foreach (Vector3 spot in spots)
			{
				Assert.Equal(0f, spot.y, 3);
				Assert.InRange(Vector2.Distance(new Vector2(spot.x, spot.z), new Vector2(2f, 1f)), 7.99f, 16.01f);
				Assert.InRange(spot.magnitude, last - 0.001f, 16.01f);
				last = spot.magnitude;
			}
		}

		/// <summary>
		/// Checks that an archer already far off from an enemy up high has spots close by, and none that take it around to
		/// the enemy's far side
		/// </summary>
		[Fact]
		public void KeepsToItsSideOfAnEnemyUpHigh()
		{
			Vector3 from = new Vector3(0f, 0f, -17f);
			List<Vector3> spots = ShotRules.SpotsAround(from, new Vector3(0f, 10f, 0f), 4f, 15f);
			Assert.Equal(2f, Vector3.Distance(spots[0], from), 3);
			Assert.DoesNotContain(spots, (Vector3 spot) => spot.z > 0f);
		}

		/// <summary>
		/// Checks that an archer far below an enemy still has the farthest spots it shoots from to try, but none for an
		/// enemy higher than its bow reaches
		/// </summary>
		[Fact]
		public void SpotsFarBelowAreTheFarthest()
		{
			List<Vector3> spots = ShotRules.SpotsAround(Vector3.zero, new Vector3(0f, 16f, 0f), 4f, 9f);
			Assert.Equal(ShotRules.SpotsPerRingAround, spots.Count);
			Assert.All(spots, (Vector3 spot) => Assert.Equal(9f, spot.magnitude, 3));
			Assert.Empty(ShotRules.SpotsAround(Vector3.zero, new Vector3(0f, 25f, 0f), 4f, 0f));
		}

		/// <summary>
		/// Checks that an enemy counts as up high from a tower's or platform's floor, but not from a low ledge, nor when it
		/// flies
		/// </summary>
		/// <param name="above">How far above the archer's feet the enemy stands, in meters</param>
		/// <param name="flying">Whether it's flying</param>
		/// <param name="expected">Whether it counts</param>
		[Theory]
		[InlineData(8f, false, true)]
		[InlineData(2.5f, false, true)]
		[InlineData(1f, false, false)]
		[InlineData(-8f, false, false)]
		[InlineData(8f, true, false)]
		public void UpHighOnlyOnAFloorWellAbove(float above, bool flying, bool expected)
		{
			Assert.Equal(expected, ShotRules.IsUpHigh(above, flying));
		}

		/// <summary>
		/// Checks that an archer beside livestock it slaughters has a spot one ring off to step back to, and that its arrow
		/// starts outside the animal from there - with the sizes of the game's deer and lox, whose radius the game counts
		/// as their collider's times the length of their scale, and its bows, whose arrows start 1m ahead
		/// </summary>
		/// <param name="collider">The radius of the animal's collider, in meters</param>
		/// <param name="standing">How far from the animal the archer stands, in meters</param>
		[Theory]
		[InlineData(0.8f, 1.3f)]
		[InlineData(1.5f, 2f)]
		[InlineData(1.5f, 2.4f)]
		public void StepsBackFromLivestock(float collider, float standing)
		{
			const float ahead = 1f;
			float nearest = ShotRules.NearestToLivestock(collider * Vector3.one.magnitude, ahead);
			Assert.True(standing - ahead < collider);
			Assert.True(nearest - ahead > collider);
			Vector3 target = new Vector3(0f, 0f, standing);
			List<Vector3> spots = ShotRules.Spots(Vector3.zero, target, nearest, 18f);
			Assert.NotEmpty(spots);
			Assert.Equal(ShotRules.SpotRingStep, spots[0].magnitude, 3);
			Assert.True(Vector3.Distance(spots[0], target) >= nearest);
		}

		/// <summary>
		/// Checks that an archer keeping clear of a monster only shoots from nearer it than it stands when the monster is
		/// shut away from the spot
		/// </summary>
		/// <param name="spotDistance">How far the spot is from the monster</param>
		/// <param name="standing">How far the archer stands from the monster</param>
		/// <param name="shutAway">Whether the monster has no way to the spot</param>
		/// <param name="expected">Whether the archer may shoot from the spot</param>
		[Theory]
		[InlineData(20f, 17f, false, true)]
		[InlineData(17f, 17f, false, true)]
		[InlineData(8f, 17f, false, false)]
		[InlineData(8f, 17f, true, true)]
		[InlineData(20f, 17f, true, true)]
		public void SpotsNearerOnlyWhenShutAway(float spotDistance, float standing, bool shutAway, bool expected)
		{
			Assert.Equal(expected, ShotRules.SpotKeepsClear(spotDistance, standing, shutAway));
		}
	}
}
