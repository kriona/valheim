using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Hunting by day, alone or in a party (see HuntJob and HuntParty)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// A party of vikings from the Plains on hunting together (see GroupHunts) - its leader, everyone in it, the
		/// leader among them, the prey they're after, and how far along they are: gathering by the leader until every one
		/// of them is there or the time's up, then following the leader out until it's within PartyEngage of the prey,
		/// then all going for it at once
		/// </summary>
		/// <remarks>
		/// In the fight whichever of them the prey is after keeps it busy, kiting it just out of its reach, while the rest
		/// fight it (see Kites) - so when it turns on another of them, that one takes over the kiting. Everyone in a
		/// party is run by the client that owns its leader, since a party only takes vikings that client owns
		/// </remarks>
		private class HuntParty
		{
			public VillageLife Leader;
			public readonly List<VillageLife> Members = new List<VillageLife>();
			public Character Prey;
			public bool Setting;
			public bool Fighting;

			/// <summary>
			/// Whether the prey got away from the party, so each of them lets it go with nothing to gather
			/// </summary>
			public bool GotAway;
			public readonly float GatherUntil;

			/// <summary>
			/// Makes a party with its leader in it
			/// </summary>
			/// <param name="leader">The viking leading it</param>
			/// <param name="prey">The prey it's after</param>
			/// <param name="gatherUntil">Until when the leader waits for the rest to gather, in Time.time seconds</param>
			public HuntParty(VillageLife leader, Character prey, float gatherUntil)
			{
				Leader = leader;
				Members.Add(leader);
				Prey = prey;
				GatherUntil = gatherUntil;
			}

			/// <summary>
			/// Drops whoever is no longer hunting with the party, and has another of them lead it when its leader has
			/// dropped out
			/// </summary>
			public void Prune()
			{
				Members.RemoveAll((VillageLife member) => member == null || !(member.job is HuntJob hunt) || !hunt.InParty(this));
				if (!Members.Contains(Leader) && Members.Count > 0)
				{
					Leader = Members[0];
				}
			}

			/// <summary>
			/// Checks whether the prey is after one of the party, rather than running from it
			/// </summary>
			/// <returns>True when it is</returns>
			public bool PreyAfterThem()
			{
				BaseAI hunted = Prey.GetBaseAI();
				Character target = ((hunted != null) ? hunted.GetTargetCreature() : null);
				return(target != null && Members.Exists((VillageLife member) => member.humanoid == target));
			}
		}

		/// <summary>
		/// Hunting by day - going out for the nearest prey within HuntReach of the village, from its biome's prey and
		/// those before it (see HuntPrey) - a boar or neck for a viking of the Meadows, and for an archer a deer too,
		/// with greylings from the Black Forest on - or only prey and birds that drop something it's short of to craft with (see
		/// GatherFor), greydwarfs among them for their resin, fighting it and the greylings it meets, and gathering what drops from the kill and from the
		/// zombie it rises as, to cook or put away back home
		/// </summary>
		/// <remarks>
		/// An archer hunting alone shoots wild prey from afar itself (see Snipe), and otherwise its AI does the fighting,
		/// with the prey treated as an enemy (see Hunts). From the Plains on, wild prey that isn't only for archers is
		/// hunted by a party, each of them with a job of its own (see HuntParty and PartyHunt). When any other enemy
		/// comes near or goes for it, or it's below HuntRetreatShare of its health, it gives up and runs home (see
		/// UpdateFlee). A viking slaughters with the village's butcher knife when a chest holds it, and with its own
		/// weapons otherwise (see ButcherKnifeRun and VikingCore.SlaughterWeapon)
		/// </remarks>
		private class HuntJob : Job
		{
			private readonly bool archer;
			private readonly string wanted;
			private readonly bool livestock;

			/// <summary>
			/// Whether it only hunts wild prey that drops food, for a village short of it (see FindFoodWork)
			/// </summary>
			private readonly bool foodOnly;
			private Character prey;
			private Vector3 kill;
			private bool engaged;
			private bool collecting;

			/// <summary>
			/// Whether the viking has prey it's after, so the prey dying is its kill whoever struck it down - the job
			/// doesn't run while the viking's AI fights, so the AI can kill prey it took on as a threat before the viking
			/// closed in (see VillageLife.IsThreat)
			/// </summary>
			private bool chasing;

			/// <summary>
			/// Whether an archer's AI has taken over the fight with its prey from shooting it from afar (see Snipe), and
			/// how many arrows it has loosed at it from afar
			/// </summary>
			private bool handedOver;
			private int snipeShots;

			/// <summary>
			/// Whether the viking stalked its prey this update, where it's stalking toward, the prey it worked that out for
			/// and when it works it out again (see Stalk)
			/// </summary>
			private bool stalked;
			private Vector3 stalkSpot;
			private Character stalkPrey;
			private float nextStalkPlan;
			private float collectUntil;
			private float giveUpAt;
			private ZNetView drop;
			private ZDOID dropId;
			private float actAt = -1f;
			private float nextRenew;

			/// <summary>
			/// Whether the viking has to go into the pen of the livestock it's slaughtering before it strikes (see
			/// HasToGoInFor), when it next looks, and whether a strike from outside the pen has been written to the log
			/// </summary>
			private bool penApart;
			private float nextPenCheck;
			private bool outsideStrikeLogged;

			/// <summary>
			/// A viking's run to a chest for the village's butcher knife before it slaughters, or null, whether it's
			/// been checked for slaughtering without the knife once the run is over (see LogSlaughterWithoutKnife), and
			/// whether it left the slaughter then, since the animal would rise (see SlaughterWouldRise)
			/// </summary>
			private ItemRun knifeRun;
			private bool knifeChecked;
			private bool leftToRise;

			/// <summary>
			/// The items around the kill it holds claims on while it gathers them (see VillageLife.ClaimKillDrops)
			/// </summary>
			private readonly List<ZDOID> heldDrops = new List<ZDOID>();

			/// <summary>
			/// The prey whose name was last noted, and its prefab name, for counting the kill (see CountKill)
			/// </summary>
			private Character namedPrey;
			private string preyName = "";

			/// <summary>
			/// Whether the hunt began, the food and raw food the viking carried as it began, and whether it killed its
			/// prey, for the test log's count of how the hunt ended (see LogFoodRun) - a hunt left to an NPC viking before
			/// it began (see NPCFirst) isn't counted
			/// </summary>
			private bool begun;
			private int carriedAtStart;
			private bool killed;

			/// <summary>
			/// Whether the prey it's after was seen to die in a test run (see NotePreyDied), which tells a dead animal from
			/// one that unloaded once it's gone from the world
			/// </summary>
			private bool preyDied;

			/// <summary>
			/// The bird an archer is shooting for its feathers, where it last saw it, when it took off, or below 0 while
			/// it's landed, and how many arrows it has loosed at it and when it can loose the next
			/// </summary>
			private RandomFlyingBird bird;
			private ZDOID birdId;
			private Vector3 birdLast;
			private float birdFlyingSince;
			private int shots;
			private float nextShot;

			/// <summary>
			/// How far off the bird was when the archer set out after it, seen from above, in meters, for the test log
			/// </summary>
			private float birdSetOutFrom;

			/// <summary>
			/// How near the bird the archer gets before it shoots, in meters - BirdRange, or nearer while something blocks
			/// its shot at a bird that stays where it landed (see CloserBirdRange)
			/// </summary>
			private float birdRange;

			/// <summary>
			/// Whether the hunt went after a bird, and whether it shot one, for the test log's count of how the hunt ended
			/// (see WhyNothing)
			/// </summary>
			private bool wentForBird;
			private bool shotBird;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="isArcher">Whether the viking is an archer, which also hunts the prey only archers hunt and
			/// shoots birds</param>
			/// <param name="item">The prefab name of what it hunts for something to craft with, so only prey or birds that
			/// drop it are hunted (see GatherFor), or null for any prey</param>
			/// <param name="slaughter">True to take one of the village's livestock instead of wild prey</param>
			/// <param name="hunters">The hunting party the viking hunts with, or null to hunt alone</param>
			/// <param name="forFood">True to only hunt wild prey that drops food, leaving birds alone</param>
			public HuntJob(VillageLife owner, bool isArcher, string item, bool slaughter, HuntParty hunters = null, bool forFood = false) : base(owner)
			{
				archer = isArcher;
				wanted = item;
				livestock = slaughter;
				foodOnly = forFood;
				party = hunters;
				prey = ((hunters != null) ? hunters.Prey : null);
				NoteFood(prey);
			}

			/// <summary>
			/// Notes that the viking found food around the village when the wild prey it goes for drops some (see
			/// VillageLife.NoteFoodFound) - not livestock, or prey that drops none, like a greyling
			/// </summary>
			/// <param name="target">The prey, or null</param>
			private void NoteFood(Character target)
			{
				if (!livestock && target != null && QuestLoot.DropsFood(Utils.GetPrefabName(target.gameObject)))
				{
					life.NoteFoodFound();
				}
			}

			/// <summary>
			/// The hunting party the viking hunts with, or null when it hunts alone
			/// </summary>
			private readonly HuntParty party;

			/// <summary>
			/// Checks whether the viking hunts with a party
			/// </summary>
			/// <param name="hunters">The party</param>
			/// <returns>True when it does</returns>
			public bool InParty(HuntParty hunters)
			{
				return(party != null && party == hunters);
			}

			/// <summary>
			/// Checks whether the viking is fighting a creature as the prey of its hunting party
			/// </summary>
			/// <param name="creature">The creature</param>
			/// <returns>True when it is</returns>
			public bool PartyFights(Character creature)
			{
				return(party != null && party.Fighting && !party.GotAway && creature != null && creature == party.Prey);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, and what it's out for when it's after something to craft with or only food</returns>
			public override string Describe()
			{
				string name = (livestock ? "Slaughter" : ((party != null) ? "Group hunt" : "Hunt"));
				if (wanted != null)
				{
					return(name + " (" + wanted + ")");
				}
				return(foodOnly ? name + " (food)" : name);
			}

			/// <summary>
			/// Notes that the viking is hunting, so no other viking of the village starts to - or slaughtering, so no other
			/// starts to slaughter - and has a viking about to slaughter get the village's butcher knife first (see
			/// ButcherKnifeRun)
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(HuntingKey, true);
				nextRenew = Time.time + ClaimRenew;
				giveUpAt = Time.time + HuntTime;
				begun = true;
				carriedAtStart = life.LogFoodCarried();
				if (livestock)
				{
					life.SetDoing(SlaughteringKey, true);
					knifeRun = life.ButcherKnifeRun();
				}
			}

			/// <summary>
			/// Checks whether the hunter fights a creature rather than running from it - its prey, a greyling, or the
			/// zombie its kill rises as
			/// </summary>
			/// <param name="creature">The creature</param>
			/// <returns>True when it does</returns>
			public bool Allows(Character creature)
			{
				if (creature == null)
				{
					return(false);
				}
				if (creature == prey || IsHuntedMonster(creature))
				{
					return(true);
				}
				return((engaged || collecting) && ZombieState.IsZombie(creature) && Utils.DistanceXZ(creature.transform.position, kill) <= CollectRadius * 2f);
			}

			/// <summary>
			/// Checks whether the viking is shooting a creature from afar as its prey (see Snipe), which its AI leaves to
			/// it until it hands the fight over
			/// </summary>
			/// <param name="creature">The creature</param>
			/// <returns>True when it is</returns>
			public bool Snipes(Character creature)
			{
				return(creature != null && creature == prey && archer && !livestock && party == null && !handedOver && life.ai.m_targetCreature != creature);
			}

			/// <summary>
			/// Checks whether the viking is still on its way to the livestock it's slaughtering, which its AI leaves to it
			/// until it's close enough to go for it, so it gets into the pen first rather than striking through the fence
			/// </summary>
			/// <param name="creature">The creature</param>
			/// <returns>True when it is</returns>
			public bool ClosesInOn(Character creature)
			{
				return(creature != null && creature == prey && livestock && !engaged && life.ai.m_targetCreature != creature);
			}

			/// <summary>
			/// Checks whether the viking is slaughtering one of the village's livestock rather than hunting wild prey
			/// </summary>
			/// <returns>True when it is</returns>
			public bool Slaughters()
			{
				return(livestock);
			}

			/// <summary>
			/// Checks whether a creature is the prey the viking is after
			/// </summary>
			/// <param name="creature">The creature</param>
			/// <returns>True when it is</returns>
			public bool IsPreyOf(Character creature)
			{
				return(creature != null && creature == prey);
			}

			/// <summary>
			/// The prey someone called for help against while the viking was after it, or null
			/// </summary>
			private Character calledAgainst;

			/// <summary>
			/// Notes a call for help against an enemy, so when it's the viking's prey, the hunt is everyone's fight
			/// </summary>
			/// <param name="enemy">The enemy</param>
			public void NoteCall(Character enemy)
			{
				if (IsPreyOf(enemy))
				{
					calledAgainst = enemy;
				}
			}

			/// <summary>
			/// Notes where the prey is, so what it drops is looked for where it died (see Collect) - called on every update
			/// of the viking's AI, since the job itself doesn't run while the viking fights and the prey can move or be
			/// killed meanwhile
			/// </summary>
			public void FollowPrey()
			{
				if (!collecting && prey != null && !prey.IsDead())
				{
					kill = prey.transform.position;
				}
			}

			/// <summary>
			/// Notes that a creature died, so when it's the viking's prey, its kill counts even when something else ends the
			/// hunt before the viking gets to gather it (see CountLastKill)
			/// </summary>
			/// <param name="creature">The creature</param>
			public void NotePreyDied(Character creature)
			{
				if (IsPreyOf(creature))
				{
					preyDied = true;
				}
			}

			/// <summary>
			/// Checks whether a creature is the viking's prey for it and its party alone to fight - its prey, with no call
			/// for help against it
			/// </summary>
			/// <param name="creature">The creature</param>
			/// <returns>True when it is</returns>
			public bool KeepsPrey(Character creature)
			{
				return(IsPreyOf(creature) && creature != calledAgainst);
			}

			/// <summary>
			/// Gives up on the prey, leaving it alone for a while (see LetGo) - when a fence keeps the viking from it, say
			/// </summary>
			public void GiveUp()
			{
				LetGo();
			}

			/// <summary>
			/// Checks whether the hunt has the viking out of the village
			/// </summary>
			/// <returns>True when its prey or kill is outside it</returns>
			public override bool Outing()
			{
				return((prey != null && !life.village.Contains(prey.transform.position)) || (bird != null && !life.village.Contains(bird.transform.position)) || ((engaged || collecting) && !life.village.Contains(kill)));
			}

			/// <summary>
			/// Finds prey, stalks it and goes for it, then gathers what drops from the kill - crouched only while it stalks,
			/// so it stands up once it's shooting, fighting or done
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's gathered what dropped, there's no prey, it's hunted for HuntTime, or it's dusk</returns>
			public override bool Tick(float dt)
			{
				stalked = false;
				try
				{
					return(Hunt(dt));
				}
				finally
				{
					life.body.SetStalking(stalked);
				}
			}

			/// <summary>
			/// Takes the village's butcher knife from its chest first when the viking is fetching it, then finds prey,
			/// closes in on it and goes for it, then gathers what drops from the kill. While the dead rise, a viking that
			/// came away without the knife and has no silver weapon leaves the slaughter (see SlaughterWouldRise)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's gathered what dropped, there's no prey, it's hunted for HuntTime with no kill to
			/// gather from, it's dusk, or it left the slaughter</returns>
			private bool Hunt(float dt)
			{
				if (IsNight() || IsDusk())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					life.SetDoing(HuntingKey, true);
					if (livestock)
					{
						life.SetDoing(SlaughteringKey, true);
					}
					nextRenew = Time.time + ClaimRenew;
				}
				Container knifeTried = null;
				string knifeMissed = null;
				if (knifeRun != null)
				{
					if (!knifeRun.Tick(dt, out ItemDrop.ItemData _))
					{
						return(false);
					}
					knifeTried = knifeRun.Tried;
					knifeMissed = knifeRun.Missed;
					knifeRun.Release();
					knifeRun = null;
				}
				if (livestock && !knifeChecked)
				{
					knifeChecked = true;
					// While the dead rise, a viking with neither the knife nor a silver weapon leaves the slaughter for
					// later rather than strike an animal that would rise
					leftToRise = life.SlaughterWouldRise(life.OwnButcherKnife(true) != null);
					life.LogSlaughterWithoutKnife(knifeTried, knifeMissed, leftToRise);
					if (leftToRise)
					{
						return(true);
					}
				}
				if (collecting)
				{
					return(Collect(dt));
				}
				if (Time.time >= giveUpAt && !HasKillToGather())
				{
					return(true);
				}
				Vector3 position = life.transform.position;
				if (!life.village.Contains(position) && life.EnemyNear(position, ForageSafety, (Character other) => Allows(other) || IgnoredByHunter(prey, other)))
				{
					life.Flee(FleeReason.Forage);
					return(true);
				}
				if (birdId != ZDOID.None)
				{
					return(ShootBird(dt));
				}
				if (party != null)
				{
					return(PartyHunt(dt, position));
				}
				if (prey == null || prey.IsDead())
				{
					if (engaged || chasing)
					{
						collecting = true;
						collectUntil = Time.time + CollectTime;
						hunts.Remove(life.humanoid);
						CountKill();
						return(false);
					}
					prey = life.FindPrey(archer, wanted, livestock, false, foodOnly);
					// An archer goes for a bird when it's nearer than any prey, when it drops what it's after, unless it's
					// slaughtering livestock or only after food, which birds don't drop
					RandomFlyingBird nearBird = ((archer && !livestock && !foodOnly) ? life.FindBird(wanted) : null);
					if (nearBird != null && (prey == null || Vector3.Distance(nearBird.transform.position, position) < Vector3.Distance(prey.transform.position, position)))
					{
						prey = null;
						StartBird(nearBird);
						return(false);
					}
					if (prey == null)
					{
						return(true);
					}
					NoteFood(prey);
					hunts[life.humanoid] = prey;
					chasing = true;
					handedOver = false;
					snipeShots = 0;
					life.UpdateOuting(Outing());
				}
				kill = prey.transform.position;
				NamePrey(prey);
				// Prey that runs off too far, onto ground harder than the hunter's own biome, or out into deep water it would
				// have to swim after it in, is let go
				if (life.village.DistanceOutside(kill) > HuntReach + HuntChase || (!livestock && (life.TooHardToHunt(kill) || life.PreyOutInWater(prey))))
				{
					LetGo();
					return(false);
				}
				// Livestock in a pen is never struck through its fence, so the viking gets into the pen first, unless it can
				// reach the animal, or another of its kind, from the gateway
				if (livestock && Time.time >= nextPenCheck)
				{
					nextPenCheck = Time.time + SlaughterPenCheck;
					CheckPen(position);
				}
				if (livestock && penApart)
				{
					life.mover = "getting into the pen";
					life.Go(dt, kill, SlaughterReach, true);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						LetGo();
					}
					return(false);
				}
				// An archer shoots wild prey from afar until it comes close, or it's missed it too often
				if (archer && !livestock && party == null && !handedOver)
				{
					return(Snipe(dt, position));
				}
				float range = (archer ? ArcherEngage : MeleeEngage);
				if (Utils.DistanceXZ(kill, position) > range)
				{
					// Wild prey is stalked, and livestock in its pen just walked up to
					if (livestock)
					{
						life.Go(dt, kill, range * 0.8f, true);
					}
					else
					{
						Stalk(dt, position, range * 0.8f);
					}
					if (life.moveFailed)
					{
						life.moveFailed = false;
						LetGo();
					}
					return(false);
				}
				// Its AI takes it from here, and its job carries on once the fight is over
				engaged = true;
				life.ai.m_targetCreature = prey;
				life.ai.SetAlerted(true);
				return(false);
			}

			/// <summary>
			/// Notes whether the viking has to go into the pen of the livestock it's slaughtering before it strikes. When it
			/// does, it goes after the nearest other of the animal's kind it can strike from where it stands instead, if
			/// there's one free to slaughter (see FindPrey), so animals crowding the gateway don't keep it from the one it
			/// came for
			/// </summary>
			/// <param name="position">Where the viking stands</param>
			private void CheckPen(Vector3 position)
			{
				// An archer without the butcher knife shoots the animal from a spot inside the pen (see FindShotSpot)
				bool strikes = (!archer || life.OwnButcherKnife(true) != null);
				penApart = HasToGoInFor(prey, position, strikes);
				Character first = prey;
				if (penApart && strikes)
				{
					string kind = preyName;
					Character other = life.FindPrey(archer, wanted, true, false, foodOnly, false, (Character creature) => Utils.GetPrefabName(creature.gameObject) == kind && InSwingReach(creature, position) && !HasToGoInFor(creature, position, true));
					if (other != null)
					{
						prey = other;
						kill = prey.transform.position;
						hunts[life.humanoid] = prey;
						NamePrey(prey);
						penApart = false;
					}
				}
				if (!penApart)
				{
					LogOutsideStrike(first, position);
				}
			}

			/// <summary>
			/// Checks whether the viking has to go into an animal's pen before it strikes it (see
			/// SlaughterSwing.HasToGoIn)
			/// </summary>
			/// <param name="animal">The animal</param>
			/// <param name="position">Where the viking stands</param>
			/// <param name="strikes">Whether it strikes the animal rather than shoots it, so it can from the gateway</param>
			/// <returns>True when it has to</returns>
			private bool HasToGoInFor(Character animal, Vector3 position, bool strikes)
			{
				Vector3 spot = animal.transform.position;
				return(SlaughterSwing.HasToGoIn(Village.Penned(spot), Village.FencedIn(position), PieceAcross(position, spot), strikes && InSwingReach(animal, position)));
			}

			/// <summary>
			/// Checks whether an animal is within reach of the viking's swing (see VikingCore.SwingReach)
			/// </summary>
			/// <param name="animal">The animal</param>
			/// <param name="position">Where the viking stands</param>
			/// <returns>True when it is</returns>
			private bool InSwingReach(Character animal, Vector3 position)
			{
				return(life.viking != null && Vector3.Distance(animal.transform.position, position) - animal.GetRadius() <= life.viking.SwingReach());
			}

			/// <summary>
			/// Writes to the log, in test or debug mode, and counts, the viking going for livestock from outside its pen,
			/// or for another animal than the one it came for - once a slaughter
			/// </summary>
			/// <param name="first">The animal it was after, which is its prey unless it changed to another</param>
			/// <param name="position">Where the viking stands</param>
			private void LogOutsideStrike(Character first, Vector3 position)
			{
				bool changed = (first != prey);
				if (outsideStrikeLogged || (!TestLog.On && !Player.m_debugMode) || (!changed && (!Village.Penned(kill) || Village.FencedIn(position))))
				{
					return;
				}
				outsideStrikeLogged = true;
				TestLog.Count("Slaughters from where it stood", (changed ? "another animal than it came for" : "the animal it came for"));
				Plugin.Log.LogInfo("Slaughter: " + TestLog.Name(life.humanoid, "F1") + " goes for " + TestLog.Name(prey, "F1") + " from where it stands, " + Utils.DistanceXZ(kill, position).ToString("F1") + "m off" + (changed ? ", rather than going into the pen to " + TestLog.Name(first, "F1") : ", without going into its pen"));
			}

			/// <summary>
			/// Checks whether the prey the viking was after is down with its drops still to gather, which it does even when
			/// the kill took it past HuntTime, since its AI fights without the job running - in a party, only the leader
			/// gathers. A bird it's shooting isn't counted
			/// </summary>
			/// <returns>True when it is</returns>
			private bool HasKillToGather()
			{
				if (birdId != ZDOID.None || (!engaged && !chasing))
				{
					return(false);
				}
				if (party == null)
				{
					return(prey == null || prey.IsDead());
				}
				party.Prune();
				return(!party.GotAway && life == party.Leader && (party.Prey == null || party.Prey.IsDead()));
			}

			/// <summary>
			/// Hunts with the party (see HuntParty) - gathering by the leader, following it out while it stalks the prey,
			/// then going for the prey along with the rest once the leader is within PartyEngage of it, which the AI takes
			/// from there. Once the prey is down the leader gathers what dropped and the rest go back to their day. A member
			/// who can't get to the leader drops out, as does one in the fight who can't reach the prey out in deep water,
			/// and a party that's lost too many before the fight starts, or whose prey got away or out of reach, breaks up
			/// (see NextPartyStep)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="position">Where the viking stands</param>
			/// <returns>True once the viking's part in the hunt is over</returns>
			private bool PartyHunt(float dt, Vector3 position)
			{
				party.Prune();
				if (party.GotAway)
				{
					LetGo();
					return(true);
				}
				Character target = party.Prey;
				if (target == null || target.IsDead())
				{
					// The kill is where the prey was last seen
					if ((engaged || chasing) && life == party.Leader)
					{
						collecting = true;
						collectUntil = Time.time + CollectTime;
						hunts.Remove(life.humanoid);
						CountKill();
						return(false);
					}
					return(true);
				}
				if (!party.Fighting && party.Members.Count < PartyMin)
				{
					return(true);
				}
				if (prey != target)
				{
					NoteFood(target);
				}
				prey = target;
				kill = prey.transform.position;
				NamePrey(prey);
				hunts[life.humanoid] = prey;
				chasing = true;
				VillageLife leader = party.Leader;
				// The rest go where the leader leads, so its biome says which ground is too hard for them all, and until the
				// fight, whether it can reach prey out in deep water says whether they all go on
				bool tooFar = (life.village.DistanceOutside(kill) > HuntReach + HuntChase);
				PartyStep step = NextPartyStep(party.Fighting, tooFar, leader.TooHardToHunt(kill), party.PreyAfterThem(), (party.Fighting ? life : leader).PreyOutInWater(prey));
				if (step != PartyStep.Hunt)
				{
					party.GotAway = (step == PartyStep.BreakUp);
					LetGo();
					return(true);
				}
				if (party.Fighting)
				{
					engaged = true;
					life.ai.m_targetCreature = prey;
					life.ai.SetAlerted(true);
					return(false);
				}
				if (!party.Setting)
				{
					bool gathered = party.Members.TrueForAll((VillageLife member) => Utils.DistanceXZ(member.transform.position, leader.transform.position) <= PartyGatherRange);
					if (gathered || Time.time >= party.GatherUntil)
					{
						party.Setting = true;
					}
					else if (life != leader)
					{
						life.mover = "joining the hunt";
						life.Go(dt, leader.transform.position, PartyGatherRange / 2f, true);
						if (life.moveFailed)
						{
							life.moveFailed = false;
							return(true);
						}
						return(false);
					}
					else
					{
						life.mover = "gathering the hunt";
						life.ai.StopMoving();
						return(false);
					}
				}
				if (life == leader)
				{
					if (Utils.DistanceXZ(kill, position) <= PartyEngage)
					{
						party.Fighting = true;
						return(false);
					}
					life.mover = "leading the hunt after " + prey.GetHoverName();
					Stalk(dt, position, PartyEngage * 0.8f);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						party.GotAway = true;
						LetGo();
						return(true);
					}
					return(false);
				}
				life.mover = "following the hunt";
				float behind = Utils.DistanceXZ(leader.transform.position, position);
				if (behind > PartyFollow)
				{
					life.Go(dt, leader.transform.position, PartyFollow / 2f, behind > PartyGatherRange * 2f);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						return(true);
					}
				}
				else
				{
					life.ai.StopMoving();
				}
				return(false);
			}

			/// <summary>
			/// Shoots the prey from afar - closing in to within its bow's range of it (see VillageLife.SnipeRange), and
			/// nearer while something stands
			/// between them, then standing with its bow drawn, aiming ahead of it and above it for the arrow's drop the
			/// way it aims at a bird, and loosing an arrow every BirdShotInterval seconds. Once the prey comes within
			/// SnipeHandOver, or it has loosed SnipeShotsMax arrows, or a mage's cast would hit a worn piece of the village
			/// (see VillageLife.MayCastAt), its AI takes the fight over (see HandOver)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="position">Where the viking stands</param>
			/// <returns>False, so the hunt goes on</returns>
			private bool Snipe(float dt, Vector3 position)
			{
				float range = life.SnipeRange();
				float distance = Utils.DistanceXZ(kill, position);
				if (distance <= SnipeHandOver || snipeShots >= SnipeShotsMax || life.ai.m_targetCreature == prey)
				{
					HandOver();
					return(false);
				}
				Vector3 center = prey.GetCenterPoint();
				if (distance > range || !ClearShot(center))
				{
					life.aimingBow = false;
					life.mover = "stalking " + prey.GetHoverName();
					Stalk(dt, position, ((distance > range) ? range * 0.8f : SnipeHandOver));
					if (life.moveFailed)
					{
						life.moveFailed = false;
						LetGo();
					}
					return(false);
				}
				life.mover = "shooting at " + prey.GetHoverName();
				life.aimingBow = true;
				life.ai.StopMoving();
				Vector3 aim = life.BirdAim(center, prey.GetVelocity());
				life.ai.LookAt(aim);
				if (!life.MayCastAt(aim))
				{
					HandOver();
					return(false);
				}
				if (Time.time >= nextShot && life.ReadyToShoot(aim) && life.humanoid.StartAttack(null, false))
				{
					snipeShots++;
					nextShot = Time.time + BirdShotInterval;
					engaged = true;
				}
				return(false);
			}

			/// <summary>
			/// Closes in on the prey - hurrying while it's farther off than StalkRange, and from there stalking it, crouched
			/// and quiet at a walk (see PlayerLikeVikingBody.SetStalking), toward a spot standOff from it. The spot is off the
			/// prey's back when the viking can get there by swinging no more than StalkSwingMax around it from the way it's
			/// coming, on ground it can walk to - and straight from the way it's coming otherwise, rather than circling all
			/// the way around. Worked out again every StalkReplan seconds as the prey moves and turns
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="position">Where the viking stands</param>
			/// <param name="standOff">How near the prey it goes</param>
			private void Stalk(float dt, Vector3 position, float standOff)
			{
				if (Utils.DistanceXZ(kill, position) > StalkRange)
				{
					life.Go(dt, kill, standOff, true);
					return;
				}
				stalked = true;
				if (Time.time >= nextStalkPlan || stalkPrey != prey)
				{
					nextStalkPlan = Time.time + StalkReplan;
					stalkPrey = prey;
					stalkSpot = StalkSpot(position, standOff);
				}
				life.Go(dt, stalkSpot, StalkSpotReach, false);
			}

			/// <summary>
			/// Works out where the viking stalks toward (see Stalk)
			/// </summary>
			/// <param name="position">Where the viking stands</param>
			/// <param name="standOff">How far from the prey the spot is</param>
			/// <returns>The spot</returns>
			private Vector3 StalkSpot(Vector3 position, float standOff)
			{
				Vector3 from = position - kill;
				from.y = 0f;
				if (from.sqrMagnitude < 0.01f)
				{
					return(kill);
				}
				from.Normalize();
				Vector3 straight = kill + from * standOff;
				Vector3 behind = -prey.transform.forward;
				behind.y = 0f;
				if (behind.sqrMagnitude < 0.01f)
				{
					return(straight);
				}
				// How far around the prey it would have to go to come at its back, kept to StalkSwingMax so it never circles
				// all the way around to get there
				float around = Vector3.SignedAngle(from, behind.normalized, Vector3.up);
				float swing = StalkSwing(around);
				if (swing == 0f)
				{
					return(straight);
				}
				Vector3 spot = kill + Quaternion.Euler(0f, swing, 0f) * from * standOff;
				// Only where the ground lets it - a spot it can stand on and walk to
				if (!NavmeshPoints.FindValidPoint(out Vector3 valid, spot, StalkSpotReach, Pathfinding.AgentType.Humanoid) || !life.ai.HavePath(valid))
				{
					return(straight);
				}
				return(valid);
			}

			/// <summary>
			/// Checks whether nothing stands between the viking's eye and a point on the prey
			/// </summary>
			/// <param name="point">The point</param>
			/// <returns>True when the way is clear</returns>
			private bool ClearShot(Vector3 point)
			{
				Vector3 eye = life.humanoid.m_eye.position;
				return(!Physics.Linecast(eye, point, BaseAI.m_viewBlockMask, QueryTriggerInteraction.Ignore));
			}

			/// <summary>
			/// Hands the fight with the prey over to the viking's AI, which closes in and fights it with whatever suits
			/// the fight - for prey that came close, or that the viking kept missing
			/// </summary>
			private void HandOver()
			{
				handedOver = true;
				engaged = true;
				life.aimingBow = false;
				life.ai.m_targetCreature = prey;
				life.ai.SetAlerted(true);
			}

			/// <summary>
			/// Sets out after a bird, claiming it so no other archer goes for it
			/// </summary>
			/// <param name="target">The bird</param>
			private void StartBird(RandomFlyingBird target)
			{
				bird = target;
				wentForBird = true;
				birdId = target.m_nview.GetZDO().m_uid;
				birdLast = target.transform.position;
				birdSetOutFrom = Utils.DistanceXZ(birdLast, life.transform.position);
				birdRange = BirdRange;
				birdFlyingSince = -1f;
				shots = 0;
				nextShot = 0f;
				Claim(birdId);
				life.UpdateOuting(Outing());
			}

			/// <summary>
			/// Closes in on the bird to within BirdRange while it's landed, then stands with its bow drawn and looses an
			/// arrow at it every BirdShotInterval seconds - never while it's in the air, when it stands where it is with its
			/// bow drawn and waits for it to land again, for up to BirdLandWait seconds - letting it go after BirdShotsMax,
			/// when it flies too far out, lands too far off or doesn't land again in time (see NextBirdStep). While
			/// something blocks the shot (see ClearShot) it closes in further, letting the bird go when the shot is still
			/// blocked from BirdNearest or it can't get any nearer. Once the bird is down, it gathers its feathers where it
			/// fell
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>False, so the hunt goes on</returns>
			private bool ShootBird(float dt)
			{
				// A bird struck by an arrow breaks apart into its feathers
				if (bird == null)
				{
					bool hit = (shots > 0);
					ReleaseBird();
					if (hit)
					{
						shotBird = true;
						TestLog.Count("Bird hunts, by how far off the archer set out from", BirdBand(birdSetOutFrom) + ", shot");
						kill = birdLast;
						kill.y = ZoneSystem.instance.GetGroundHeight(kill);
						engaged = true;
						collecting = true;
						collectUntil = Time.time + CollectTime;
					}
					return(false);
				}
				Vector3 position = bird.transform.position;
				birdLast = position;
				bool landed = Landed(bird);
				if (landed)
				{
					birdFlyingSince = -1f;
				}
				else if (birdFlyingSince < 0f)
				{
					birdFlyingSince = Time.time;
					birdRange = BirdRange;
				}
				float flyingFor = ((birdFlyingSince < 0f) ? 0f : Time.time - birdFlyingSince);
				bool tooFar = (life.village.DistanceOutside(position) > HuntReach + HuntChase);
				float distance = Utils.DistanceXZ(position, life.transform.position);
				BirdStep step = NextBirdStep(landed, distance, birdRange, shots, flyingFor, tooFar, life.TooHardToHunt(position), out string why);
				if (step == BirdStep.LetGo)
				{
					LetGoBird(false, why);
					return(false);
				}
				Vector3 body = BirdBody(bird);
				if (step == BirdStep.Shoot && !ClearShot(body))
				{
					if (!CloserBirdRange(distance, out birdRange))
					{
						LetGoBird(false, "something blocked the shot at it");
						return(false);
					}
					step = BirdStep.Walk;
				}
				if (step == BirdStep.Walk)
				{
					life.aimingBow = false;
					Vector3 under = position;
					under.y = ZoneSystem.instance.GetGroundHeight(under);
					life.Go(dt, under, birdRange * 0.8f, true);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						// It's out of reach only when the archer never got within BirdRange of where it landed
						if (birdRange < BirdRange)
						{
							LetGoBird(false, "something blocked the shot at it, and it couldn't get closer");
						}
						else
						{
							LetGoBird(true, "couldn't get within " + BirdRange.ToString("F0") + "m of it");
						}
					}
					return(false);
				}
				life.mover = (landed ? "shooting at a bird" : "waiting for a bird to land");
				life.aimingBow = true;
				life.ai.StopMoving();
				Vector3 aim = (landed ? life.BirdAim(body, Vector3.zero) : position);
				life.ai.LookAt(aim);
				if (step == BirdStep.Shoot && !life.MayCastAt(aim))
				{
					LetGoBird(false, "a cast at it would hit a worn piece");
					return(false);
				}
				if (step == BirdStep.Shoot && Time.time >= nextShot && life.ReadyToShoot(aim) && life.humanoid.StartAttack(null, false))
				{
					shots++;
					nextShot = Time.time + BirdShotInterval;
					life.NoteBirdShot(bird.gameObject);
				}
				return(false);
			}

			/// <summary>
			/// Finds the middle of what an arrow can hit of a bird, which sits above the bird's own position - on the ground
			/// at its feet once it's landed
			/// </summary>
			/// <param name="target">The bird</param>
			/// <returns>The middle of its collider, or its position when it has none</returns>
			private static Vector3 BirdBody(RandomFlyingBird target)
			{
				return(target.TryGetComponent(out Collider collider) ? collider.bounds.center : target.transform.position);
			}

			/// <summary>
			/// Lets go of a bird, leaving it alone for a while - noted as out of reach, for the viking and its village (see
			/// Avoid), only when it couldn't walk to within BirdRange of it while it was landed, since a bird that flew off or
			/// that it missed says nothing about whether it can be reached (see LeaveAlone)
			/// </summary>
			/// <param name="unreachable">True when the viking couldn't get to it</param>
			/// <param name="why">Why it lets it go, for the test log</param>
			private void LetGoBird(bool unreachable, string why)
			{
				if (bird != null && bird.m_nview != null && bird.m_nview.IsValid())
				{
					TestLog.Count("Birds let go, by why", why);
					TestLog.Count("Bird hunts, by how far off the archer set out from", BirdBand(birdSetOutFrom) + ", let go");
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("Bird: " + TestLog.Name(life.humanoid, "F0") + " (" + life.LogJobName() + ") lets go of " + Utils.GetPrefabName(bird.gameObject) + " at " + Coords.Of(bird.transform.position, "F1") + ", " + (Landed(bird) ? "landed" : "in the air") + " - " + why + ", set out from " + birdSetOutFrom.ToString("F0") + "m off, arrows loosed: " + shots);
					}
					if (unreachable)
					{
						life.Avoid(bird.m_nview);
					}
					else
					{
						life.LeaveAlone(bird.m_nview);
					}
				}
				ReleaseBird();
			}

			/// <summary>
			/// Lets go of the bird it was after and puts its bow away
			/// </summary>
			private void ReleaseBird()
			{
				if (birdId != ZDOID.None)
				{
					Release(birdId);
					birdId = ZDOID.None;
				}
				bird = null;
				shots = 0;
				life.aimingBow = false;
			}

			/// <summary>
			/// Gives up on prey that got away or that it can't get to, leaving it alone for a while - and its AI lets go of
			/// it too, since it's no longer an enemy once it's no longer hunted
			/// </summary>
			private void LetGo()
			{
				if (prey != null && prey.m_nview != null)
				{
					life.Avoid(prey.m_nview);
				}
				if (prey != null && life.ai.m_targetCreature == prey)
				{
					life.ai.m_targetCreature = null;
				}
				hunts.Remove(life.humanoid);
				prey = null;
				preyDied = false;
				chasing = false;
				engaged = false;
				handedOver = false;
				snipeShots = 0;
				life.aimingBow = false;
			}

			/// <summary>
			/// Gathers what dropped around the kill, picking each thing up once it reaches it (see Reaches) - waiting while
			/// the kill rises as a zombie and its AI fights it, and a little longer after each thing it picks up
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once nothing more has dropped for a while</returns>
			private bool Collect(float dt)
			{
				if (actAt >= 0f)
				{
					if (Time.time < actAt)
					{
						return(false);
					}
					actAt = -1f;
					life.PickUpDrop(drop);
					ReleaseDrop();
					collectUntil = Mathf.Max(collectUntil, Time.time + ReachTime * 4f);
					return(false);
				}
				if (drop == null || !drop.IsValid())
				{
					ReleaseDrop();
					// Everything around the kill is claimed as it's gathered, so the other vikings don't go for the same
					// items and leave it turning from one to the next as they're picked up
					life.ClaimKillDrops(kill, heldDrops);
					drop = life.FindDrop(kill);
					if (drop != null)
					{
						dropId = drop.GetZDO().m_uid;
						Claim(dropId);
					}
				}
				if (drop != null)
				{
					if (!life.WalkToReach(dt, drop.gameObject, drop.transform.position, ItemReach))
					{
						if (life.moveFailed)
						{
							life.moveFailed = false;
							life.Avoid(drop);
							ReleaseDrop();
						}
						return(false);
					}
					life.Face(drop.transform.position);
					VikingPoses.Interact(life.humanoid);
					RequestItem(drop);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (VillageHazards.NearestRising(kill, CollectRadius, out VillageHazards.Rising _))
				{
					collectUntil = Mathf.Max(collectUntil, Time.time + ReachTime * 4f);
				}
				life.ai.StopMoving();
				if (Time.time < collectUntil)
				{
					return(false);
				}
				life.LogDropsLeft(kill);
				return(true);
			}

			/// <summary>
			/// Notes the prefab name of the prey it's after, for counting the kill once the prey may be gone (see
			/// CountKill)
			/// </summary>
			/// <param name="creature">The prey</param>
			private void NamePrey(Character creature)
			{
				if (creature != namedPrey)
				{
					namedPrey = creature;
					preyName = Utils.GetPrefabName(creature.gameObject);
				}
			}

			/// <summary>
			/// Counts the kill for the test log - livestock slaughtered, or wild prey hunted, by what it was
			/// </summary>
			private void CountKill()
			{
				killed = true;
				if (preyName.Length > 0)
				{
					TestLog.Count(livestock ? "Slaughtered" : "Hunted", preyName);
				}
			}

			/// <summary>
			/// Counts the kill as the hunt ends, when its prey died and the hunt hadn't come to count it yet, as when the
			/// viking drops the hunt for another enemy right after the killing blow. A party's kill is left to whoever leads
			/// it next, who counts it, so it's never counted twice
			/// </summary>
			private void CountLastKill()
			{
				if (!killed && party == null && (preyDied || (prey != null && prey.IsDead())))
				{
					CountKill();
				}
			}

			/// <summary>
			/// Works out why the hunt would have brought back nothing, for the test log (see LogFoodRun) - it killed its prey
			/// but picked nothing up, left the slaughter without the knife or a silver weapon while the dead rise, only went
			/// after a bird, which drops no food, found no prey, ran out of time, it got dark, the viking fled, or it
			/// stopped before a kill, as another job or a fight took over
			/// </summary>
			/// <returns>Why</returns>
			private string WhyNothing()
			{
				if (killed)
				{
					return("killed, but picked nothing up");
				}
				if (leftToRise)
				{
					return("no knife or silver weapon while the dead rise");
				}
				if (preyName.Length == 0 && birdId == ZDOID.None && party == null)
				{
					if (shotBird)
					{
						return("only shot a bird");
					}
					return(wentForBird ? "only went for a bird, which got away" : "no prey found");
				}
				if (Time.time >= giveUpAt)
				{
					return("ran out of time");
				}
				if (IsNight() || IsDusk())
				{
					return("dusk");
				}
				return(life.fleeing ? "fled" : "stopped before a kill");
			}

			/// <summary>
			/// Lets go of the dropped item it was after
			/// </summary>
			private void ReleaseDrop()
			{
				if (dropId != ZDOID.None)
				{
					Release(dropId);
					heldDrops.Remove(dropId);
					dropId = ZDOID.None;
				}
				drop = null;
			}

			/// <summary>
			/// Lets go of every item around the kill it claimed to gather (see VillageLife.ClaimKillDrops)
			/// </summary>
			private void ReleaseKillDrops()
			{
				foreach (ZDOID id in heldDrops)
				{
					Release(id);
				}
				heldDrops.Clear();
			}

			/// <summary>
			/// Stops hunting - letting go of its prey and what it was gathering or had claimed, standing up from stalking,
			/// putting the village's butcher knife away (see PutButcherKnifeAway), and noting it's no longer hunting or
			/// slaughtering - counting how the hunt ended for the test log when it began (see LogFoodRun)
			/// </summary>
			public override void End()
			{
				if (begun)
				{
					CountLastKill();
					life.LogFoodRun((livestock ? "slaughter" : (foodOnly ? "hunt for food" : "hunt")), carriedAtStart, WhyNothing());
				}
				life.body.SetStalking(false);
				ReleaseDrop();
				ReleaseKillDrops();
				ReleaseBird();
				hunts.Remove(life.humanoid);
				if (prey != null && life.ai.m_targetCreature == prey)
				{
					life.ai.m_targetCreature = null;
				}
				if (knifeRun != null)
				{
					knifeRun.Release();
					knifeRun = null;
				}
				if (livestock)
				{
					life.PutButcherKnifeAway();
					life.SetDoing(SlaughteringKey, false);
				}
				life.SetDoing(HuntingKey, false);
			}
		}
	}
}
