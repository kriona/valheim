using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Which creatures a viking hunts - its biome's prey, the birds it shoots and the hunting parties of the Plains -
	/// and how far off it shoots them from
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether a viking on this client is hunting a creature, which its AI treats as an enemy
		/// </summary>
		/// <param name="hunter">The viking</param>
		/// <param name="prey">The creature</param>
		/// <returns>True when it is</returns>
		public static bool Hunts(Character hunter, Character prey)
		{
			return(hunter != null && prey != null && hunts.TryGetValue(hunter, out Character hunted) && hunted == prey);
		}

		/// <summary>
		/// Notes a call for help against an enemy for the vikings this client runs that are hunting it, so the others
		/// don't leave it to them (see LeftToHunter)
		/// </summary>
		/// <param name="enemy">The enemy</param>
		public static void NoteCallAgainst(Character enemy)
		{
			foreach (VillageLife other in All)
			{
				if (other != null && other.job is HuntJob hunt)
				{
					hunt.NoteCall(enemy);
				}
			}
		}

		/// <summary>
		/// Notes a creature's death for the vikings this client runs that are hunting it, for the test log's count of
		/// kills (see HuntJob.NotePreyDied)
		/// </summary>
		/// <param name="creature">The creature dying</param>
		public static void NotePreyDied(Character creature)
		{
			foreach (VillageLife other in All)
			{
				if (other != null && other.job is HuntJob hunt)
				{
					hunt.NotePreyDied(creature);
				}
			}
		}

		/// <summary>
		/// Checks whether the viking takes a hit from a creature as part of hunting it, rather than calling for help - its
		/// own prey, with no call for help against it yet, while the viking is well enough to go on with the hunt
		/// </summary>
		/// <param name="attacker">Who hurt it</param>
		/// <returns>True when it does</returns>
		public bool HuntsOn(Character attacker)
		{
			return(job is HuntJob hunt && hunt.KeepsPrey(attacker) && !humanoid.IsDead() && humanoid.GetHealthPercentage() >= HuntRetreatShare);
		}

		/// <summary>
		/// Checks whether the viking leaves an enemy to the fellow hunting it, and that fellow's hunting party - not its
		/// own prey, nor prey someone has called for help against (see NoteCallAgainst) or that's after someone who isn't
		/// hunting it, or after a piece (see LeavesPrey)
		/// </summary>
		/// <remarks>
		/// Only the hunts of the vikings this client runs are known, and who the prey is after only while this client runs
		/// it - prey that hurts someone who isn't hunting it is known from their call for help either way
		/// </remarks>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it does</returns>
		private bool LeftToHunter(Character enemy)
		{
			if (job is HuntJob own && own.IsPreyOf(enemy))
			{
				return(false);
			}
			bool hunted = false;
			foreach (VillageLife other in All)
			{
				if (other != null && other.job is HuntJob hunt && hunt.KeepsPrey(enemy) && other.humanoid != null && !other.humanoid.IsDead())
				{
					hunted = true;
					break;
				}
			}
			if (!hunted)
			{
				return(false);
			}
			BaseAI theirs = enemy.GetBaseAI();
			Character after = ((theirs != null) ? theirs.GetTargetCreature() : null);
			bool afterPiece = (theirs is MonsterAI monster && monster.m_targetStatic != null);
			return(LeavesPrey(FightsBack(enemy), after != null && !Hunts(after, enemy), afterPiece));
		}

		/// <summary>
		/// Works out whether the vikings leave prey to those hunting it, by what it's doing - always while it only runs,
		/// since what its AI is after then is what it's running from, and otherwise unless it's after someone who isn't
		/// hunting it, or after a piece
		/// </summary>
		/// <param name="fightsBack">Whether it fights back (see FightsBack)</param>
		/// <param name="afterOther">Whether its AI is after someone who isn't hunting it</param>
		/// <param name="afterPiece">Whether it's after a piece</param>
		/// <returns>True when they do</returns>
		internal static bool LeavesPrey(bool fightsBack, bool afterOther, bool afterPiece)
		{
			return(!fightsBack || (!afterOther && !afterPiece));
		}

		/// <summary>
		/// Checks whether a viking is an archer, fighting with a bow, a crossbow or a mage's staff (see VikingCore.IsArcher)
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when it is</returns>
		public static bool HasBow(Character viking)
		{
			VikingCore archer = ((viking != null) ? viking.GetComponent<VikingCore>() : null);
			return(archer != null && archer.IsArcher());
		}

		/// <summary>
		/// Checks whether prey is out in deep water where the viking would have to swim after it - always for one
		/// without a bow, and for an archer once it's swimming itself rather than shooting from the shore (see
		/// WaterOutOfReach)
		/// </summary>
		/// <param name="prey">The prey</param>
		/// <returns>True when it is</returns>
		public bool PreyOutInWater(Character prey)
		{
			return(WaterOutOfReach(InDeepWater(prey), HasBow(humanoid), humanoid.IsSwimming(), 0f));
		}

		/// <summary>
		/// Checks whether the viking may hunt - an archer always, or anyone when none of its village's vikings is one
		/// </summary>
		/// <param name="archer">Set to whether it's an archer, which also hunts the prey only archers hunt (see
		/// HuntPrey)</param>
		/// <returns>True when it may</returns>
		private bool MayHunt(out bool archer)
		{
			archer = HasBow(humanoid);
			return(archer || !village.Vikings().Exists((Character other) => HasBow(other)));
		}

		/// <summary>
		/// Checks whether a creature is prey the viking hunts - untamed prey of a biome within its reach (see
		/// HuntPrey.Hunts), living or risen as a zombie, that's alive and not one of the village's livestock
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <param name="archer">Whether the viking is an archer</param>
		/// <param name="wanted">The prefab name of what the prey has to drop, or null for any prey</param>
		/// <returns>True when it is</returns>
		private bool IsPrey(Character creature, bool archer, string wanted)
		{
			if (creature == null || creature.IsDead() || creature.IsTamed() || FarmSpawns.IsLivestock(creature))
			{
				return(false);
			}
			int biome = ((viking != null) ? viking.BiomeIndex() : 0);
			return(HuntPrey.Hunts(Utils.GetPrefabName(creature.gameObject), archer, biome, wanted));
		}

		/// <summary>
		/// Checks whether the viking is aiming its bow at a bird or at prey it's shooting from afar, or shooting an enemy
		/// while it hangs back badly hurt (see ShootHangingBack), so it keeps its bow in its hands
		/// </summary>
		/// <returns>True while it is</returns>
		public bool AimingBow()
		{
			return(aimingBow || hurtShot != null);
		}

		/// <summary>
		/// Checks whether the viking hunts wild prey as a party - from the Plains on, by the biome its gear comes from,
		/// where the prey fights back hard enough that one viking alone shouldn't take it on (see HuntParty)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool GroupHunts()
		{
			return(viking != null && viking.BiomeIndex() >= VikingGear.IndexOf(Heightmap.Biome.Plains));
		}

		/// <summary>
		/// Lists the other vikings of the village this client owns that are free to join a hunting party - strolling
		/// or standing about, with nothing to fight and not hurt, within PartyRecruitRange - nearest first. In a city
		/// only those whose profession takes them anywhere (see KeptToCity), since the party follows its leader out past
		/// the walls
		/// </summary>
		/// <returns>The vikings</returns>
		private List<VillageLife> FreeHunters()
		{
			List<VillageLife> free = new List<VillageLife>();
			foreach (VillageLife other in All)
			{
				// An NPC viking never hunts, so it's never one of a hunting party
				if (other == this || other.Peaceful() || !other.active || other.village != village || other.ai == null || other.ai.m_targetCreature != null || other.inBed || other.Wounded())
				{
					continue;
				}
				if (other.job != null && !(other.job is StrollJob) && !(other.job is IdleJob))
				{
					continue;
				}
				if (other.KeptToCity())
				{
					continue;
				}
				if (Vector3.Distance(other.transform.position, transform.position) <= PartyRecruitRange)
				{
					free.Add(other);
				}
			}
			free.Sort((VillageLife a, VillageLife b) => Vector3.Distance(a.transform.position, transform.position).CompareTo(Vector3.Distance(b.transform.position, transform.position)));
			return(free);
		}

		/// <summary>
		/// Checks whether the viking could lead a hunting party out now - there's prey for a party (see FindPrey) and
		/// enough free vikings to go with it (see FreeHunters)
		/// </summary>
		/// <param name="wanted">The prefab name of what the prey has to drop, or null for any prey</param>
		/// <param name="food">True to take only prey that drops food, like meat (see QuestLoot.DropsFood)</param>
		/// <returns>True when it could</returns>
		private bool CanLeadParty(string wanted, bool food = false)
		{
			return(GroupHunts() && FreeHunters().Count >= PartyMin - 1 && FindPrey(false, wanted, false, true, food) != null);
		}

		/// <summary>
		/// Leads a hunting party out - picking the prey and bringing the nearest free vikings, up to PartyMax with the
		/// leader, each of them taking up the party's hunt (see HuntParty)
		/// </summary>
		/// <param name="wanted">The prefab name of what the prey has to drop, or null for any prey</param>
		/// <param name="food">True to take only prey that drops food, like meat (see QuestLoot.DropsFood)</param>
		/// <returns>The leader's job, or null when there's no prey or too few to go</returns>
		private Job LeadParty(string wanted, bool food = false)
		{
			List<VillageLife> free = FreeHunters();
			Character target = ((free.Count >= PartyMin - 1) ? FindPrey(false, wanted, false, true, food) : null);
			if (target == null)
			{
				return(null);
			}
			HuntParty party = new HuntParty(this, target, Time.time + PartyGatherTime);
			for (int i = 0; i < free.Count && party.Members.Count < PartyMax; i++)
			{
				VillageLife member = free[i];
				party.Members.Add(member);
				member.StopJobFor("joining a hunting party");
				member.job = new HuntJob(member, HasBow(member.humanoid), wanted, false, party, food);
				member.job.Begin();
			}
			return(new HuntJob(this, HasBow(humanoid), wanted, false, party, food));
		}

		/// <summary>
		/// Checks whether the viking is out hunting or slaughtering livestock
		/// </summary>
		/// <returns>True when it is</returns>
		public bool Hunting()
		{
			return(job is HuntJob);
		}

		/// <summary>
		/// Checks whether a creature is prey that isn't dangerous (see HuntPrey.IsHarmless) or doesn't fight back, like a
		/// hen or a piglet (see FightsBack), which a hunter doesn't mind near the prey it's after or near itself - while a
		/// dangerous one, like a lox, means a fight with one could become a fight with all of them
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>True when it is</returns>
		private static bool IsHarmlessPrey(Character creature)
		{
			return(creature != null && (!FightsBack(creature) || HuntPrey.IsHarmless(Utils.GetPrefabName(creature.gameObject))));
		}

		/// <summary>
		/// Checks whether a hunter doesn't mind a creature near the prey it's after or near itself - one that doesn't
		/// fight back (see FightsBack), prey that isn't dangerous, or another of its prey's kind when that kind doesn't
		/// herd (see HuntPrey.Ignores)
		/// </summary>
		/// <param name="prey">The prey, or null with none picked yet</param>
		/// <param name="creature">The other creature</param>
		/// <returns>True when it doesn't mind it</returns>
		private static bool IgnoredByHunter(Character prey, Character creature)
		{
			if (creature == null)
			{
				return(false);
			}
			string preyName = ((prey != null) ? Utils.GetPrefabName(prey.gameObject) : null);
			return(!FightsBack(creature) || HuntPrey.Ignores(preyName, Utils.GetPrefabName(creature.gameObject)));
		}

		/// <summary>
		/// Checks whether a creature is a monster a hunter fights rather than runs from - a greyling
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>True when it is</returns>
		private static bool IsHuntedMonster(Character creature)
		{
			return(creature != null && Utils.GetPrefabName(creature.gameObject) == HuntPrey.FoughtOnTheWay);
		}

		/// <summary>
		/// Finds the nearest prey within HuntReach of the village that no other viking is after and with no enemy near it
		/// but what a hunter doesn't mind (see IgnoredByHunter), so dangerous prey is only hunted alone - only in the
		/// village while the viking may not leave it (see MayLeave), wild prey only on a city's own ground, whose Hunters
		/// go on quests for it (see CityNeeds.HuntMeat), and out in deep water only for an archer. For resin it's the prey
		/// expected to drop the most of it, and the nearest of those expected to drop as much (see HuntPrey.Compare)
		/// </summary>
		/// <param name="archer">Whether the viking is an archer, which also hunts the prey only archers hunt (see
		/// HuntPrey)</param>
		/// <param name="wanted">The prefab name of what the prey has to drop, like resin from a greyling or
		/// greydwarf, or null for any prey</param>
		/// <param name="livestock">True to take only the village's own livestock, which it slaughters when nothing wild
		/// drops what it's after (see GatherFor)</param>
		/// <param name="party">True for prey a hunting party goes after - from the Plains on, a viking hunts wild prey
		/// that isn't only for archers only as a party, and alone only what is (see GroupHunts)</param>
		/// <param name="food">True to take only prey that drops food, like meat (see QuestLoot.DropsFood)</param>
		/// <param name="anyones">True to count prey another viking is after too, and prey past the village's edge even
		/// while this viking may not leave it, for whether the village has any near (see WildFoodNear)</param>
		/// <param name="only">Checks whether prey that passes all the rest will do, or null when any will</param>
		/// <returns>The prey, or null when there's none</returns>
		private Character FindPrey(bool archer, string wanted, bool livestock, bool party = false, bool food = false, bool anyones = false, System.Predicate<Character> only = null)
		{
			float reach = (((anyones || MayLeave()) && (livestock || !village.IsCity())) ? HuntReach : 0f);
			bool grouped = (!livestock && GroupHunts());
			List<Character> found = new List<Character>();
			foreach (Character creature in Character.GetAllCharacters())
			{
				bool prey = (livestock ? (creature != null && !creature.IsDead() && FarmSpawns.IsLivestock(creature) && !ZombieState.IsZombie(creature)) : IsPrey(creature, archer, wanted));
				if (!prey || (wanted != null && !Drops(creature.gameObject, wanted)) || village.DistanceOutside(creature.transform.position) > reach || (!anyones && hunts.ContainsValue(creature)))
				{
					continue;
				}
				if (food && !QuestLoot.DropsFood(Utils.GetPrefabName(creature.gameObject)))
				{
					continue;
				}
				// Wild prey is only hunted on ground no harder than the hunter's own biome
				if (!livestock && TooHardToHunt(creature.transform.position))
				{
					continue;
				}
				// Prey out in deep water is only for an archer, who shoots it from the shore
				if (!livestock && !archer && InDeepWater(creature))
				{
					continue;
				}
				if (grouped && HuntPrey.ForParty(Utils.GetPrefabName(creature.gameObject)) != party)
				{
					continue;
				}
				if (creature.m_nview != null && creature.m_nview.IsValid() && Avoided(creature.m_nview.GetZDO().m_uid))
				{
					continue;
				}
				if (only != null && !only(creature))
				{
					continue;
				}
				found.Add(creature);
			}
			// Greylings and greydwarfs both drop resin, so a hunt for it goes by how much each one can be expected to drop
			bool forResin = (!livestock && wanted == HuntPrey.ResinDrop);
			Dictionary<Character, float> expected = new Dictionary<Character, float>();
			foreach (Character prey in found)
			{
				expected[prey] = (forResin ? QuestLoot.ExpectedFrom(Utils.GetPrefabName(prey.gameObject), prey.GetLevel(), wanted) : 0f);
			}
			found.Sort((Character a, Character b) => HuntPrey.Compare(expected[a], Vector3.Distance(a.transform.position, transform.position), expected[b], Vector3.Distance(b.transform.position, transform.position)));
			foreach (Character prey in found)
			{
				if (!EnemyNear(prey.transform.position, ForageSafety, (Character other) => other == prey || IgnoredByHunter(prey, other)))
				{
					return(prey);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether there's wild prey about that drops food for the village's hunters - the prey only archers hunt
		/// too when the village has an archer, hunted alone or by a party (see FindPrey)
		/// </summary>
		/// <param name="anyones">True to count prey another viking is after too, and prey past the village's edge even
		/// while this viking may not leave it</param>
		/// <returns>True when there is</returns>
		private bool WildFoodNear(bool anyones = false)
		{
			bool archers = village.Vikings().Exists((Character other) => HasBow(other));
			return(FindPrey(archers, null, false, false, true, anyones) != null || FindPrey(archers, null, false, true, true, anyones) != null);
		}

		/// <summary>
		/// Checks whether a village has wild prey about that drops food, whoever is after it, as one of its loaded PC
		/// vikings sees it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it has, or null with no PC viking loaded to look</returns>
		private static bool? WildFoodNear(Village village)
		{
			foreach (VillageLife life in All)
			{
				if (life != null && life.active && life.village == village && !life.Peaceful())
				{
					return(life.WildFoodNear(true));
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a spot is on ground harder than the viking's own biome - the one its gear comes from - which it
		/// doesn't go hunting on, so a hunter of the Meadows doesn't go after prey out on the Plains
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>True when it's harder</returns>
		private bool TooHardToHunt(Vector3 point)
		{
			if (WorldGenerator.instance == null || viking == null)
			{
				return(false);
			}
			return(VikingGear.IndexOf(WorldGenerator.instance.GetBiome(point)) > viking.BiomeIndex());
		}

		/// <summary>
		/// Finds the nearest bird within HuntReach of the village and BirdReach of the viking for an archer to shoot for
		/// its feathers - a seagull, crow or the like, landed on the ground, since the vikings never shoot at one in the
		/// air - that no other viking is after and with no enemy near it but prey that isn't dangerous (see
		/// IsHarmlessPrey), only in the village while the viking may not leave it (see MayLeave) and always in a city
		/// </summary>
		/// <param name="wanted">The prefab name of what the bird has to drop, like feathers, or null for any bird</param>
		/// <returns>The bird, or null when there's none</returns>
		private RandomFlyingBird FindBird(string wanted)
		{
			float reach = ((MayLeave() && !village.IsCity()) ? HuntReach : 0f);
			List<KeyValuePair<float, RandomFlyingBird>> found = new List<KeyValuePair<float, RandomFlyingBird>>();
			foreach (IMonoUpdater updater in RandomFlyingBird.Instances)
			{
				RandomFlyingBird bird = updater as RandomFlyingBird;
				ZNetView view = ((bird != null) ? bird.m_nview : null);
				if (view == null || !view.IsValid() || !Landed(bird) || Utils.DistanceXZ(view.transform.position, transform.position) > BirdReach || village.DistanceOutside(view.transform.position) > reach)
				{
					continue;
				}
				ZDOID id = view.GetZDO().m_uid;
				if (Avoided(id) || (wanted != null && !Drops(view.gameObject, wanted)))
				{
					continue;
				}
				if (view.GetComponent<Destructible>() == null || TooHardToHunt(view.transform.position))
				{
					continue;
				}
				if (HeldByOther(id))
				{
					continue;
				}
				found.Add(new KeyValuePair<float, RandomFlyingBird>(Vector3.Distance(view.transform.position, transform.position), bird));
			}
			found.Sort((KeyValuePair<float, RandomFlyingBird> a, KeyValuePair<float, RandomFlyingBird> b) => a.Key.CompareTo(b.Key));
			foreach (KeyValuePair<float, RandomFlyingBird> entry in found)
			{
				if (!EnemyNear(entry.Value.transform.position, ForageSafety, (Character other) => IsHarmlessPrey(other)))
				{
					return(entry.Value);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a bird has landed on the ground, as the game notes it for every client (see
		/// RandomFlyingBird.CustomFixedUpdate)
		/// </summary>
		/// <param name="bird">The bird</param>
		/// <returns>True while it's landed</returns>
		private static bool Landed(RandomFlyingBird bird)
		{
			return(bird.m_nview != null && bird.m_nview.IsValid() && bird.m_nview.GetZDO().GetBool(ZDOVars.s_landed));
		}

		/// <summary>
		/// What an archer does next about the bird it's after - shoots at it, walks toward it, waits where it stands for
		/// it to land, or lets it go (see NextBirdStep)
		/// </summary>
		internal enum BirdStep
		{
			Shoot,
			Walk,
			Wait,
			LetGo
		}

		/// <summary>
		/// Works out what an archer does next about the bird it's after - it lets it go after BirdShotsMax arrows, once
		/// it's flown more than HuntChase past HuntReach out or onto ground harder than the archer's biome, once it's been
		/// in the air for BirdLandWait seconds, or once it's landed more than BirdReach away. While it's in the air the
		/// archer waits where it stands, since a bird flies faster than it runs and lands anywhere around where it took
		/// off, and once it's landed the archer walks to within its range of it and shoots
		/// </summary>
		/// <param name="landed">Whether the bird has landed</param>
		/// <param name="distance">How far the bird is from the archer, seen from above, in meters</param>
		/// <param name="range">How near the archer gets before it shoots, in meters - BirdRange, or nearer once something
		/// blocked its shot (see CloserBirdRange)</param>
		/// <param name="shotsLoosed">How many arrows the archer has loosed at it</param>
		/// <param name="flyingFor">How long the bird has been in the air, in seconds, or 0 while it's landed</param>
		/// <param name="tooFar">Whether the bird is more than HuntChase past HuntReach out of the village</param>
		/// <param name="harderGround">Whether the bird is over ground harder than the archer's biome</param>
		/// <param name="why">Why the archer lets it go, for the test log, or null when it doesn't</param>
		/// <returns>What the archer does</returns>
		internal static BirdStep NextBirdStep(bool landed, float distance, float range, int shotsLoosed, float flyingFor, bool tooFar, bool harderGround, out string why)
		{
			why = null;
			if (shotsLoosed >= BirdShotsMax)
			{
				why = "missed it with " + BirdShotsMax + " arrows";
			}
			else if (tooFar)
			{
				why = "it flew too far out";
			}
			else if (harderGround)
			{
				why = "it flew over harder ground";
			}
			else if (!landed && flyingFor > BirdLandWait)
			{
				why = "it didn't land again within " + BirdLandWait.ToString("F0") + "s";
			}
			else if (landed && distance > BirdReach)
			{
				why = "it landed too far off";
			}
			if (why != null)
			{
				return(BirdStep.LetGo);
			}
			if (!landed)
			{
				return(BirdStep.Wait);
			}
			return((distance > range) ? BirdStep.Walk : BirdStep.Shoot);
		}

		/// <summary>
		/// Works out how near an archer gets to a landed bird before it looks again, once something blocks its shot from
		/// where it stands - BirdCloserBy nearer than it is, but no nearer than BirdNearest. Each blocked look brings it
		/// nearer and a clear one leaves it where it is, so a view that comes and goes never has it step back and forth
		/// </summary>
		/// <param name="distance">How far the bird is from the archer, seen from above, in meters</param>
		/// <param name="range">Set to how near it gets, in meters</param>
		/// <returns>False when it's as near as it gets already</returns>
		internal static bool CloserBirdRange(float distance, out float range)
		{
			range = Mathf.Max(distance - BirdCloserBy, BirdNearest);
			return(distance > BirdNearest);
		}

		/// <summary>
		/// Names the 10 meters a distance falls in, like "40-50m", for the test log's count of how bird hunts end by how
		/// far off the archer set out from
		/// </summary>
		/// <param name="distance">The distance, in meters</param>
		/// <returns>The band</returns>
		internal static string BirdBand(float distance)
		{
			int from = Mathf.FloorToInt(distance / 10f) * 10;
			return(from + "-" + (from + 10) + "m");
		}

		/// <summary>
		/// What a viking of a hunting party does next about the party's prey - hunts on, drops out and leaves it to the
		/// rest, or breaks the party up, letting the prey go (see NextPartyStep)
		/// </summary>
		internal enum PartyStep
		{
			Hunt,
			DropOut,
			BreakUp
		}

		/// <summary>
		/// Works out what a viking of a hunting party does next about the party's prey - the party breaks up once the prey
		/// is more than HuntChase past HuntReach out, or on ground harder than their biome, unless it's after one of them,
		/// when they fight it wherever it is. Prey out in deep water breaks the party up before the fight, and in the fight
		/// has only those who can't reach it drop out, leaving it to the archers on the shore
		/// </summary>
		/// <param name="fighting">Whether the party is fighting the prey already</param>
		/// <param name="tooFar">Whether the prey is more than HuntChase past HuntReach out of the village</param>
		/// <param name="harderGround">Whether the prey is on ground harder than the party's biome</param>
		/// <param name="afterThem">Whether the prey is after one of the party</param>
		/// <param name="outInWater">Whether the prey is out in deep water (see PreyOutInWater), for the leader before the
		/// fight and for the viking itself in it</param>
		/// <returns>What the viking does</returns>
		internal static PartyStep NextPartyStep(bool fighting, bool tooFar, bool harderGround, bool afterThem, bool outInWater)
		{
			if (tooFar || (harderGround && !afterThem))
			{
				return(PartyStep.BreakUp);
			}
			if (outInWater)
			{
				return(fighting ? PartyStep.DropOut : PartyStep.BreakUp);
			}
			return(PartyStep.Hunt);
		}

		/// <summary>
		/// Works out where an archer looks to hit a bird, or anything else its AI isn't fighting - so its shot, loosed the
		/// way its eyes look but from its bow (see ShotStart), meets the target (see ShotRules.LookToHit)
		/// </summary>
		/// <param name="target">Where the bird is</param>
		/// <param name="velocity">How fast it's flying, in meters a second</param>
		/// <returns>The point to look at from its eyes</returns>
		private Vector3 BirdAim(Vector3 target, Vector3 velocity)
		{
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			if (!VikingCore.IsRanged(weapon) || !ReadShot(weapon, out ShotSetup setup))
			{
				return(target);
			}
			return(ShotRules.LookToHit(humanoid.m_eye.position, ShotStart(transform.position, target, setup), target, velocity, setup.Speed, setup.Gravity, setup.LaunchAngle));
		}

		/// <summary>
		/// Works out how near the viking gets to prey before it stops to shoot it from afar, from the bow it shoots
		/// with and the ammo it has for it (see SnipeRangeFor) - SnipeRangeMin when it has none
		/// </summary>
		/// <returns>The range, in meters</returns>
		private float SnipeRange()
		{
			ItemDrop.ItemData bow = ((viking != null) ? viking.Bow() : null);
			Attack attack = ((bow != null) ? bow.m_shared.m_attack : null);
			if (attack == null)
			{
				return(SnipeRangeMin);
			}
			float speed = attack.m_projectileVel;
			float spread = attack.m_projectileAccuracy;
			ItemDrop.ItemData ammo = (VikingItems.IsAttackStaff(bow) ? null : humanoid.GetInventory().GetAmmoItem(bow.m_shared.m_ammoType));
			if (ammo != null && ammo.m_shared.m_attack != null)
			{
				speed += ammo.m_shared.m_attack.m_projectileVel;
				spread += ammo.m_shared.m_attack.m_projectileAccuracy;
			}
			return(SnipeRangeFor(speed, spread));
		}

		/// <summary>
		/// Works out how near an archer gets to prey before it stops to shoot it from afar - as far as its arrows fly in
		/// SnipeFlightTime, and no farther than they stray SnipeSpreadTolerance from where it aims, between
		/// SnipeRangeMin and SightRange. A viking always draws its bow fully, so its arrows fly at the bow's full speed
		/// and spread as little as the bow lets them (see VikingDrawPatch)
		/// </summary>
		/// <param name="speed">How fast its arrows fly, in meters a second</param>
		/// <param name="spread">How far its arrows stray from where it aims, either way, in degrees</param>
		/// <returns>The range, in meters</returns>
		internal static float SnipeRangeFor(float speed, float spread)
		{
			float range = speed * SnipeFlightTime;
			if (spread > 0f)
			{
				range = Mathf.Min(range, SnipeSpreadTolerance / Mathf.Tan(spread * Mathf.Deg2Rad));
			}
			return(Mathf.Clamp(range, SnipeRangeMin, SightRange));
		}

		/// <summary>
		/// Checks whether an archer is ready to loose an arrow at a point - its bow is in its hands with arrows for it, or
		/// a mage's staff is, with a cast there sparing the village's worn pieces (see MayCastAt), and it faces the point
		/// </summary>
		/// <param name="aim">The point</param>
		/// <returns>True when it is</returns>
		private bool ReadyToShoot(Vector3 aim)
		{
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			if (!VikingCore.IsRanged(weapon) || humanoid.InAttack() || (!VikingItems.IsAttackStaff(weapon) && humanoid.GetInventory().GetAmmoItem(weapon.m_shared.m_ammoType) == null))
			{
				return(false);
			}
			Vector3 toward = aim - transform.position;
			toward.y = 0f;
			Vector3 facing = transform.forward;
			facing.y = 0f;
			return((toward.sqrMagnitude < 0.01f || Vector3.Angle(toward, facing) <= BirdAimAngle) && MayCastAt(aim));
		}
	}
}
