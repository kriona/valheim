using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Tough monsters and poison blobs, which a viking keeps out of reach of while its fellows gather to charge them
	/// together, lures while they're shot, holds off behind its shield, or takes cover from when it can't - and when it
	/// takes its bow to an enemy instead
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How many of its fellows already fighting an enemy hand to hand make it too crowded for another to get at it,
		/// and how close to the enemy, past its size, they count as at it, in meters
		/// </summary>
		private const int CrowdCount = 3;
		private const float CrowdReach = 2.5f;

		/// <summary>
		/// Checks whether the viking would rather shoot an enemy than fight it hand to hand - one it can't reach, out in
		/// deep water, flying or with no way to it, one up high that only a ladder leads to (see UpOutOfReach), one too many
		/// of its fellows are already at, a tough monster or poison blob it keeps away from (see Kites), or one outside its
		/// city's walls while it stands up on them (see OnCityWalls) - never one it holds off behind its shield (see
		/// HoldsOff)
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it would</returns>
		public bool WantsBow(Character enemy)
		{
			if (enemy == null || HoldsOff(enemy))
			{
				return(false);
			}
			return(KeepsOutOfMelee(enemy) || Crowded(enemy) || (ai != null && (!ai.HavePath(enemy.transform.position) || UpOutOfReach(enemy))));
		}

		/// <summary>
		/// Checks whether an enemy is one the viking never goes up to hand to hand while it can shoot - out in deep water,
		/// flying, one it keeps away from (see Kites), or outside its city's walls while it stands up on them (see
		/// OnCityWalls)
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it is</returns>
		private bool KeepsOutOfMelee(Character enemy)
		{
			return(InDeepWater(enemy) || enemy.IsFlying() || Kites(enemy) || OnCityWalls(enemy.transform.position));
		}

		/// <summary>
		/// Checks whether CrowdCount of the viking's fellows are already at an enemy, while it isn't one of them
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when they are</returns>
		private bool Crowded(Character enemy)
		{
			float reach = enemy.GetRadius() + CrowdReach;
			if (Utils.DistanceXZ(enemy.transform.position, transform.position) <= reach)
			{
				return(false);
			}
			List<Character> near = crowdSearch;
			near.Clear();
			Character.GetCharactersInRange(enemy.transform.position, reach, near);
			int at = 0;
			foreach (Character other in near)
			{
				if (other != humanoid && !other.IsDead() && VikingCore.IsPCViking(other) && Utils.DistanceXZ(other.transform.position, enemy.transform.position) <= reach)
				{
					at++;
				}
			}
			return(at >= CrowdCount);
		}

		/// <summary>
		/// How far past a tough monster's reach the viking it's after lures it - backing away once the monster is within
		/// LureNear, and standing its ground again once it's past LureFar - in meters
		/// </summary>
		private const float LureNear = 1.5f;
		private const float LureFar = 4f;

		/// <summary>
		/// How far past a tough monster's reach the rest keep while they shoot it, how much farther from it than the
		/// viking luring it, so it stays after the lure, which it takes as the nearest, and the farthest out that keeps
		/// them, so they're still in bowshot, in meters
		/// </summary>
		private const float SupportKeep = 8f;
		private const float SupportBehindLure = 3f;
		private const float SupportKeepMax = 22f;

		/// <summary>
		/// How far each step a viking keeping away from a tough monster takes, in meters, how far it turns off straight
		/// away when it's cornered, in degrees, and how far from a tough monster the viking or a fellow who can shoot
		/// counts as there to shoot it, in meters
		/// </summary>
		private const float KiteStep = 4f;
		private const float KiteTurn = 70f;
		private const float ShooterRange = 30f;

		/// <summary>
		/// How often a monster the viking fights is weighed up again for whether it kites it, in seconds
		/// </summary>
		private const float ToughCheckInterval = 2f;

		/// <summary>
		/// The monster the viking last weighed up, whether it kites it, and when that was, in Time.time seconds
		/// </summary>
		private Character toughChecked;
		private bool toughResult;
		private float toughCheckedAt;

		/// <summary>
		/// Whether the viking is backing away from a tough monster, how far off straight away it backs, in degrees, and
		/// whether every way back was blocked when it last tried (see BackAway)
		/// </summary>
		private bool kiteBacking;
		private float kiteTurn;
		private bool kiteCornered;

		/// <summary>
		/// How the viking last kept clear of a monster, for the log (see UpdateKite and LogKiteHit) - which monster, when,
		/// in Time.time seconds, whether it was the lure, what it did, how near the monster has to come for it to back
		/// away, in meters, and what moved it, as mover had it then
		/// </summary>
		private Character keptOff;
		private float keptOffAt;
		private bool keptOffLure;
		private string keptOffDid;
		private float keptOffNear;
		private string keptOffMover;

		/// <summary>
		/// When the viking last started backing away from the monster it keeps clear of, in Time.time seconds, and how far
		/// off the monster was then, in meters, for the log (see LogKiteHit)
		/// </summary>
		private float backingSince;
		private float backingFrom;

		/// <summary>
		/// What a viking keeping clear of a monster does, for the log (see LogKiteHit) - backs away, fights it with every
		/// way back blocked, holds still, or leaves the update to the rest of its fight, which shoots or walks it in
		/// </summary>
		private const string KiteBacks = "backing away";
		private const string KiteStands = "cornered";
		private const string KiteHolds = "holding still";
		private const string KiteLeaves = "not backing away";

		/// <summary>
		/// Whether the viking keeps clear of the tough monster it last weighed up while its fellows gather against it,
		/// whether it takes cover from it, and whether it shoots or throws (see KeepsClear)
		/// </summary>
		private bool gathering;
		private bool takingCover;
		private bool toughShoots;

		/// <summary>
		/// Whether the monster the viking last weighed up throws it far (see Flings)
		/// </summary>
		private bool toughFlings;

		/// <summary>
		/// How fast a monster's hardest push has to throw a viking for it to count as flinging vikings (see Flings), in
		/// meters a second - a stone golem's or abomination's 32, a troll's, bear's or brute's 25 and an iron sledge's 50
		/// do, an iron mace's 22, a battleaxe's 17 and the rest of the weapons a zombie viking fights with don't
		/// </summary>
		private const float FlingSpeed = 24f;

		/// <summary>
		/// Each monster's hardest push (see MonsterThreat.HardestPush), by its ZDO, all forgotten once there are more
		/// than RangedCacheMax
		/// </summary>
		private static readonly Dictionary<ZDOID, float> pushCache = new Dictionary<ZDOID, float>();

		/// <summary>
		/// How many vikings it takes to fight the tough monster the viking last weighed up, by its own count (see
		/// VikingCore.FightersNeeded), which monster that was, and when, in Time.time seconds - read by its fellows, who
		/// pool what each of them gathered against it brings (see GroupNeeded)
		/// </summary>
		private int ownNeeded;
		private Character ownNeededFor;
		private float ownNeededAt;

		/// <summary>
		/// The tough monster the viking is charging with its fellows, which it keeps charging while it's no more than one
		/// short of those it takes (see Charges)
		/// </summary>
		private Character chargingAt;

		/// <summary>
		/// The monster that shoots or throws the viking is shooting with its fellows, which it keeps shooting while the
		/// archers near it are no more than one short of those it takes (see VolleyDecision)
		/// </summary>
		private Character volleyAt;

		/// <summary>
		/// The tough monster the viking is taking cover from (see UpdateCover), and when it last did, in Time.time seconds
		/// </summary>
		private Character coverFrom;
		private float coverSeenAt;

		/// <summary>
		/// How long the viking can go without taking cover from a monster before it starts over, picking its shelter
		/// again, in seconds
		/// </summary>
		private const float CoverGap = 1f;

		/// <summary>
		/// Whether the viking holds the tough monster it last weighed up off behind its shield (see KeepsClear), how many
		/// of that monster's blocked hits it could take, read by its fellows, who leave holding it off to the one that
		/// can take the most (see BlockHitsAgainst), and the shield it blocks with
		/// </summary>
		private bool holdingOff;
		private float ownBlockHits;
		private ItemDrop.ItemData blockShield;

		/// <summary>
		/// The tough monster the viking is holding off behind its shield (see UpdateHoldOff), when it last did, in
		/// Time.time seconds, whether that monster was attacking at the last update, and until when it's open to a
		/// swing after an attack
		/// </summary>
		private Character holdingOffAt;
		private float holdOffSeenAt;
		private bool holdOffWasAttacking;
		private float holdOffOpenUntil = -1f;

		/// <summary>
		/// How long a viking keeps clear of a tough monster that's after no one without getting anywhere against it before
		/// it lets the monster go, as the game's own monsters give up a fight they haven't attacked in for a minute, and
		/// how long after that it leaves the monster alone, in seconds (see GivesUpOn)
		/// </summary>
		private const float KeepClearGiveUp = 60f;
		private const float LetGoTime = 600f;

		/// <summary>
		/// The tough monster the viking is keeping clear of while it waits on its fellows or on someone shooting it (see
		/// WaitsOn), since when without getting anywhere against it, in Time.time seconds, the most of its fellows that
		/// have gathered against it since then, and its health when it was last weighed up (see GivesUpOn)
		/// </summary>
		private Character keptClearOf;
		private float keptClearSince;
		private int keptClearGathered;
		private float keptClearHealth;

		/// <summary>
		/// The tough monster the viking last let go (see LetGo), until when it leaves it alone, in Time.time seconds, and
		/// whether it let it go for being too far off to take cover from (see CoverByDistance and LetsGoOf)
		/// </summary>
		private Character letGo;
		private float letGoUntil;
		private bool letGoAfar;

		/// <summary>
		/// How long after a monster's attack ends a viking holding it off behind its shield takes for a swing, while
		/// it's still recovering, in seconds
		/// </summary>
		private const float HoldOffOpening = 0.8f;

		/// <summary>
		/// What a viking does about a tough monster (see ToughDecision) - charges it with its fellows, holds it off
		/// behind its shield, keeps clear while they gather, keeps clear while it's shot, shoots one that shoots back
		/// together with the other archers, takes cover, or fights it anyway
		/// </summary>
		internal const string ChargeDecision = "charges it together";
		internal const string HoldOffDecision = "holds it off behind its shield";
		internal const string GatherDecision = "keeps clear while the rest gather";
		internal const string ShotDecision = "keeps clear while it's shot";
		internal const string VolleyDecision = "shoots it together from out of its reach";
		internal const string CoverDecision = "takes cover";
		internal const string FightDecision = "fights it anyway, with too few and no one to shoot it";

		/// <summary>
		/// What a viking does about a tough monster it would take cover from that's too far off to take cover from and
		/// after no viking (see CoverByDistance) - it lets the monster go
		/// </summary>
		internal const string AfarDecision = "lets it go, too far off to take cover from and after no viking";

		/// <summary>
		/// How far past a tough monster's reach a fellow after it counts as gathered against it, in meters - as far out
		/// as the vikings keeping clear of it stand, and a little more (see CountsAsGathered)
		/// </summary>
		private const float GatherReach = SupportKeepMax + LureFar;

		/// <summary>
		/// Checks whether the viking keeps away from a monster rather than fight it hand to hand - it's a poison blob the
		/// viking doesn't resist and someone near can shoot it (see KitesBlob), or it's tough for the viking (see
		/// VikingCore.IsTough) or throws vikings far (see Flings) and it can't block it, and it isn't charging it with its
		/// fellows (see KeepsClear) - holding one off behind its shield counts too (see UpdateHoldOff). A hunting party's
		/// prey is kited only by the one it's after (see HuntParty), and one of the village's livestock the viking is
		/// slaughtering never is, however big or hard it hits, since a tamed animal doesn't fight back (see Tough) - nor
		/// is one an archer shoots from up on its city's walls (see ShootsFromWalls), out of its reach there
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it does</returns>
		private bool Kites(Character monster)
		{
			if (monster == null || viking == null || MonsterThreat.IsRoot(monster) || monster.IsDead() || Slaughtering(monster))
			{
				return(false);
			}
			// A hunting party's prey is kited by whichever of them it's after, while the rest fight it (see HuntParty)
			if (job is HuntJob hunt && hunt.PartyFights(monster))
			{
				BaseAI hunted = monster.GetBaseAI();
				return(hunted != null && hunted.GetTargetCreature() == humanoid);
			}
			// One waiting for the rest weighs it up again at once when it goes after anyone, so it gets away or helps
			if (monster != toughChecked || Time.time - toughCheckedAt >= ToughCheckInterval || (meetingFor == monster && HasTarget(monster)))
			{
				toughChecked = monster;
				toughCheckedAt = Time.time;
				bool fromWalls = ShootsFromWalls(monster);
				if (!fromWalls && KitesBlob(monster))
				{
					gathering = false;
					takingCover = false;
					holdingOff = false;
					toughShoots = false;
					toughFlings = false;
					chargingAt = null;
					volleyAt = null;
					ForgetGoingIn();
					toughResult = true;
				}
				// One that throws vikings far but isn't tough is fought like any other by a viking that can block it
				else if (!fromWalls && (Tough(monster) || (Flings(monster) && viking.WhyCantBlock(monster, FlingSpeed, out ItemDrop.ItemData _, out float _) != null)))
				{
					toughResult = KeepsClear(monster);
				}
				else
				{
					gathering = false;
					takingCover = false;
					holdingOff = false;
					toughShoots = false;
					toughFlings = false;
					chargingAt = null;
					volleyAt = null;
					ForgetGoingIn();
					toughResult = false;
				}
			}
			return(toughResult);
		}

		/// <summary>
		/// Checks whether the viking kites a blob - one whose attacks poison (see VikingPowers.ElementsOf), when nothing
		/// it wears or has taken resists poison and it or a fellow near the blob can shoot it (see KitesBlob(bool, bool,
		/// HitData.DamageModifier, bool))
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it kites it</returns>
		private bool KitesBlob(Character monster)
		{
			bool blob = IsBlob(Utils.GetPrefabName(monster.gameObject));
			bool poisons = (blob && (VikingPowers.ElementsOf(monster) & VikingPowers.Elements.Poison) != 0);
			HitData.DamageModifier poison = humanoid.GetDamageModifiers().GetModifier(HitData.DamageType.Poison);
			return(KitesBlob(blob, poisons, poison, (blob && poisons && ShootersNear(monster))));
		}

		/// <summary>
		/// Checks whether a viking kites a blob rather than fight it hand to hand - one whose attacks poison, when it
		/// doesn't resist poison and someone can shoot the blob. With no one to shoot it, the viking fights it anyway
		/// </summary>
		/// <param name="blob">Whether the monster is a blob</param>
		/// <param name="poisons">Whether its attacks poison</param>
		/// <param name="poison">How the viking takes poison damage</param>
		/// <param name="shooters">Whether the viking or a fellow near the blob can shoot it</param>
		/// <returns>True when it kites it</returns>
		internal static bool KitesBlob(bool blob, bool poisons, HitData.DamageModifier poison, bool shooters)
		{
			return(blob && poisons && shooters && !ResistsPoison(poison));
		}

		/// <summary>
		/// Checks whether a creature's prefab is a blob - a blob, oozer, growth or any other of the game's blobs
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsBlob(string prefab)
		{
			return(prefab != null && prefab.StartsWith("Blob", System.StringComparison.Ordinal));
		}

		/// <summary>
		/// Checks whether a poison damage modifier resists poison at all, or shrugs it off
		/// </summary>
		/// <param name="poison">The modifier</param>
		/// <returns>True when it does</returns>
		internal static bool ResistsPoison(HitData.DamageModifier poison)
		{
			return(poison == HitData.DamageModifier.SlightlyResistant || poison == HitData.DamageModifier.Resistant || poison == HitData.DamageModifier.VeryResistant || poison == HitData.DamageModifier.Immune || poison == HitData.DamageModifier.Ignore);
		}

		/// <summary>
		/// Weighs up who's with the viking against a tough monster - how many of its village's vikings it takes to fight
		/// it hand to hand together, pooling what it and each fellow gathered against it bring (see
		/// VikingCore.FightersNeeded and GroupNeeded), how many have gathered within GatherReach past its reach and are
		/// after it (see CountsAsGathered), how many are there or within DefendRange of the viking, where its shouts for
		/// help call them in, whatever they're after, or taking cover from the same monster, and how many of its
		/// village's PC vikings are loaded to fight it - whether it can be kited (see Kitable), whether the
		/// viking can block its hits (see VikingCore.WhyCantBlock) better than any fellow within call, so it holds it off
		/// behind its shield, or a fellow does - and checks whether it keeps clear of the monster for now (see
		/// ToughDecision), letting it go at once when it would take cover from one too far off and after no viking (see
		/// CoverByDistance). Only a fellow that can come counts as gathered or within call (see Answers), and not one
		/// too weak to count (see TooWeakToCount), which takes cover itself. A viking with no village counts only itself.
		/// A flying monster is never held off. Against one that throws vikings far, an archer waits for the rest before
		/// going in (see WeighGoingIn)
		/// </summary>
		/// <param name="monster">The tough monster</param>
		/// <returns>True when it keeps clear</returns>
		private bool KeepsClear(Character monster)
		{
			int own = viking.FightersNeeded(monster);
			ownNeeded = own;
			ownNeededFor = monster;
			ownNeededAt = Time.time;
			string cantBlock = (monster.m_flying ? "it flies" : viking.WhyCantBlock(monster, FlingSpeed, out blockShield, out ownBlockHits));
			bool blocks = (cantBlock == null);
			if (!blocks)
			{
				ownBlockHits = 0f;
			}
			float reach = MonsterThreat.Reach(monster) + GatherReach;
			int gathered = 0;
			int called = 0;
			int weak = 0;
			int fighters = 0;
			bool outblocked = false;
			bool heldOff = false;
			bool shoots = HasRangedAttack(monster);
			bool faster = Outruns(monster);
			bool kitable = Kitable(shoots, faster);
			float fling = FlingSpeedOf(monster);
			bool flings = (fling > FlingSpeed);
			bool weakEnough = (flings && WeakEnough(monster.GetHealth(), monster.GetMaxHealth()));
			bool goesIn = (flings && !shoots && ShootsOrCharges(faster, weakEnough) && HasBow(humanoid));
			// The archers gathered against it that go in together, and all that are after it, wherever they are
			int archersReady = 0;
			int coming = 0;
			bool fellowWaits = false;
			List<int> counts = new List<int>();
			List<Character> fellows = ((village != null) ? village.Vikings() : new List<Character> { humanoid });
			// The fighters are counted first, since whether a fellow is too weak to count goes by how many there are
			foreach (Character fellow in fellows)
			{
				if (fellow == humanoid || VikingCore.IsPCViking(fellow))
				{
					fighters++;
				}
			}
			foreach (Character fellow in fellows)
			{
				if (fellow != humanoid && !Answers(fellow))
				{
					continue;
				}
				VillageLife life = ((fellow != humanoid) ? fellow.GetComponent<VillageLife>() : null);
				int count = ((life != null) ? life.NeededAgainst(monster) : 0);
				bool tooWeak = TooWeakToCount(count, fighters);
				bool near = (Utils.DistanceXZ(fellow.transform.position, monster.transform.position) <= reach);
				bool elsewhere = (fellow != humanoid && (life == null || !life.active));
				bool after = (fellow == humanoid || (!elsewhere && life.IsAfter(monster)));
				bool joins = CountsAsGathered(near, after, elsewhere);
				if (flings && !tooWeak)
				{
					coming += ((after && (life == null || !life.CoversFrom(monster))) ? 1 : 0);
					fellowWaits = (fellowWaits || (after && life != null && life.meetingFor == monster));
					if (joins)
					{
						bool archer = ((fellow == humanoid) ? goesIn : (elsewhere ? HasBow(fellow) : life.GoesInWith(monster)));
						archersReady += (archer ? 1 : 0);
					}
				}
				if (joins)
				{
					if (tooWeak)
					{
						weak++;
					}
					else
					{
						gathered++;
						if (life != null)
						{
							counts.Add(count);
						}
					}
				}
				// One taking cover from it in a house farther off still comes out to gather once enough can
				if (near || Vector3.Distance(fellow.transform.position, transform.position) <= DefendRange || (life != null && life.CoversFrom(monster)))
				{
					if (!tooWeak)
					{
						called++;
					}
					if (life != null)
					{
						heldOff = (heldOff || life.HoldsOffNow(monster));
						outblocked = (outblocked || BlocksBetter(life.BlockHitsAgainst(monster), life.GetInstanceID(), ownBlockHits, GetInstanceID()));
					}
				}
			}
			int needed = GroupNeeded(own, counts, fighters);
			bool charging = (chargingAt == monster && humanoid.GetHealthPercentage() >= badlyHurtLine);
			bool holder = (blocks && !outblocked);
			// Someone to shoot it only counts when it would be kited or a fellow holds it off, so they're only looked for
			// then
			bool shotAt = (flings || heldOff || (!Charges(needed, gathered, charging) && needed <= fighters && called < needed));
			bool shooters = (shotAt && (kitable || heldOff) && ShootersNear(monster));
			// An archer it's faster than couldn't keep away from it to shoot
			int archers = ((shoots && !faster && HasBow(humanoid)) ? ArchersNear(monster) : 0);
			bool volleys = (archers > 0 && Charges(needed, archers, volleyAt == monster));
			bool sent = (monster == clearingWayAt && monster == ai.m_targetCreature);
			bool meets = WeighGoingIn(monster, goesIn, faster, needed, archersReady, ExpectsOthers(sent, fellowWaits, coming, needed));
			string decision = ToughDecision(needed, gathered, called, shooters, kitable, fighters, charging, flings, holder, heldOff, volleys, weakEnough, meets);
			decision = CoverByDistance(decision, Utils.DistanceXZ(monster.transform.position, transform.position), AfterViking(monster));
			// Only checked when it would take cover, since it goes through all of the village's vikings
			if (decision == CoverDecision)
			{
				decision = FarmDecision(decision, StandsByFarmNPCs());
			}
			if (decision != MeetDecision)
			{
				meetingFor = null;
			}
			gathering = (decision == GatherDecision);
			takingCover = (decision == CoverDecision);
			holdingOff = (decision == HoldOffDecision);
			toughShoots = shoots;
			toughFlings = flings;
			chargingAt = ((decision == ChargeDecision) ? monster : null);
			volleyAt = ((decision == VolleyDecision) ? monster : null);
			if (TestLog.On || Player.m_debugMode)
			{
				string block = (blocks ? ", blocks it with " + TestLog.ItemName(blockShield) : ", can't block it - " + cantBlock);
				if (archers > 0)
				{
					block += ", " + archers + " archers near it";
				}
				if (flings)
				{
					block += ", " + archersReady + " archers going in together" + (weakEnough ? ", weak enough to charge" : "");
				}
				LogTough(monster, needed, own, gathered, weak, called, fighters, shooters, shoots, faster, (flings ? fling : 0f), charging, block, decision);
			}
			if (decision == AfarDecision || GivesUpOn(monster, decision, gathered))
			{
				LetGo(monster, decision, gathered, needed);
				return(false);
			}
			return(KeepsClear(decision));
		}

		/// <summary>
		/// Checks whether a viking counts as gathered against a tough monster - it's near it and after it, since one
		/// fighting another monster beside it won't charge it with the rest. What one whose life runs on another client
		/// is after isn't known here, so that one counts when it's near
		/// </summary>
		/// <param name="near">Whether it's within GatherReach past the monster's reach</param>
		/// <param name="after">Whether it's known to be after the monster, keeping clear of it included (see IsAfter)</param>
		/// <param name="elsewhere">Whether its life runs on another client</param>
		/// <returns>True when it counts</returns>
		internal static bool CountsAsGathered(bool near, bool after, bool elsewhere)
		{
			return(near && (after || elsewhere));
		}

		/// <summary>
		/// Works out what a viking does about a tough monster it would take cover from by how far off it is - it takes
		/// cover only when it's near enough or after a viking (see TakesCoverAt), and lets it go otherwise, so a monster
		/// idling at the far edge of a city doesn't send its vikings indoors from across it. Anything else it does stays
		/// </summary>
		/// <param name="decision">What it does (see ToughDecision)</param>
		/// <param name="distance">How far the monster is from the viking, in meters</param>
		/// <param name="afterViking">Whether the monster is after a viking (see AfterViking)</param>
		/// <returns>What it does</returns>
		internal static string CoverByDistance(string decision, float distance, bool afterViking)
		{
			if (decision == CoverDecision && !TakesCoverAt(distance, afterViking))
			{
				return(AfarDecision);
			}
			return(decision);
		}

		/// <summary>
		/// Checks whether a viking takes cover from a tough monster - one within DefendRange of it, where its shouts for
		/// help reach, or one after a viking, wherever it is
		/// </summary>
		/// <param name="distance">How far the monster is from the viking, in meters</param>
		/// <param name="afterViking">Whether the monster is after a viking (see AfterViking)</param>
		/// <returns>True when it does</returns>
		internal static bool TakesCoverAt(float distance, bool afterViking)
		{
			return(distance <= DefendRange || afterViking);
		}

		/// <summary>
		/// Checks whether a monster is after a viking - a PC, NPC or Dvergr viking. One no game runs (see RunByNobody) is
		/// after no one, whatever its AI last held, as it stands frozen
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it is</returns>
		private static bool AfterViking(Character monster)
		{
			BaseAI theirs = monster.GetBaseAI();
			if (theirs == null || RunByNobody(monster))
			{
				return(false);
			}
			return(VikingCore.IsLivingViking(theirs.GetTargetCreature()));
		}

		/// <summary>
		/// Checks whether the viking gives up waiting on a tough monster it fights - once it has kept clear of it, waiting
		/// on its fellows to gather or on someone shooting it (see WaitsOn), for KeepClearGiveUp seconds without getting
		/// anywhere against it (see KeepClearHeadway), so a monster idling where none of them can get at it, like one
		/// outside a city's walls, doesn't hold them from their lives for good
		/// </summary>
		/// <param name="monster">The tough monster</param>
		/// <param name="decision">What the viking does about it (see ToughDecision)</param>
		/// <param name="gathered">How many have gathered against it, the viking among them</param>
		/// <returns>True when it gives up</returns>
		private bool GivesUpOn(Character monster, string decision, int gathered)
		{
			if (monster != ai.m_targetCreature)
			{
				return(false);
			}
			bool waits = WaitsOn(decision);
			float health = monster.GetHealth();
			float distance = Utils.DistanceXZ(monster.transform.position, transform.position);
			bool nearer = (decision == MeetDecision && GotNearer(distance, keptClearNearest));
			bool headway = KeepClearHeadway(gathered > keptClearGathered, health < keptClearHealth, AfterSomeone(monster), ai.m_timeSinceHurt < AttackedTime, nearer);
			keptClearHealth = health;
			if (!waits || monster != keptClearOf || headway)
			{
				keptClearOf = (waits ? monster : null);
				keptClearSince = Time.time;
				keptClearGathered = gathered;
				keptClearNearest = distance;
				return(false);
			}
			return(KeepClearGivesUp(keptClearSince, Time.time));
		}

		/// <summary>
		/// Checks whether a viking waits on a tough monster for what it does about it - keeping clear while its fellows
		/// gather, while it's shot or taking cover from it, or waiting for the rest to go in with it - rather than
		/// fighting it, charging it or holding it off
		/// </summary>
		/// <param name="decision">What it does (see ToughDecision and FarmDecision)</param>
		/// <returns>True when it waits</returns>
		internal static bool WaitsOn(string decision)
		{
			return(decision == GatherDecision || decision == ShotDecision || decision == VolleyDecision || decision == CoverDecision || decision == MeetDecision);
		}

		/// <summary>
		/// Checks whether a viking waiting on a tough monster got anywhere against it since it last weighed it up - more of
		/// its fellows gathered against it than ever since it started waiting, it was hurt, it's after someone, the
		/// viking was hurt, or it got nearer on its way to meet the rest - which starts its wait over
		/// </summary>
		/// <param name="gatheredMore">Whether more have gathered against it than the most since the wait started</param>
		/// <param name="weakened">Whether the monster has less health than when it was last weighed up</param>
		/// <param name="afterSomeone">Whether the monster is after anyone or anything (see AfterSomeone)</param>
		/// <param name="hurt">Whether the viking was hurt lately</param>
		/// <param name="nearer">Whether it got nearer the monster on its way to meet the rest (see GotNearer)</param>
		/// <returns>True when it did</returns>
		internal static bool KeepClearHeadway(bool gatheredMore, bool weakened, bool afterSomeone, bool hurt, bool nearer = false)
		{
			return(gatheredMore || weakened || afterSomeone || hurt || nearer);
		}

		/// <summary>
		/// Checks whether a viking has waited on a tough monster long enough without getting anywhere against it to give it
		/// up - KeepClearGiveUp seconds
		/// </summary>
		/// <param name="since">When the wait started, in seconds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True when it gives up</returns>
		internal static bool KeepClearGivesUp(float since, float now)
		{
			return(now - since >= KeepClearGiveUp);
		}

		/// <summary>
		/// Checks whether a monster is after anyone or anything - its AI has a creature or a piece it's after, or it's
		/// alerted. One no game runs (see RunByNobody) is after no one, whatever its AI last held, as it stands frozen
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it is</returns>
		internal static bool AfterSomeone(Character monster)
		{
			BaseAI theirs = monster.GetBaseAI();
			if (theirs == null || RunByNobody(monster))
			{
				return(false);
			}
			return(theirs.GetTargetCreature() != null || theirs.IsAlerted() || (theirs is MonsterAI monsterAI && monsterAI.m_targetStatic != null));
		}

		/// <summary>
		/// Lets a tough monster go that the viking gave up waiting on (see GivesUpOn), or would take cover from too far off
		/// (see CoverByDistance) - forgetting it as its target, calming down and going back to its life, and leaving the
		/// monster alone for LetGoTime seconds unless it comes after someone, or for one let go from afar, until it's near
		/// enough to take cover from or after a viking (see LetsGoOf)
		/// </summary>
		/// <param name="monster">The tough monster</param>
		/// <param name="decision">What the viking was doing about it (see ToughDecision), or AfarDecision</param>
		/// <param name="gathered">How many have gathered against it, the viking among them</param>
		/// <param name="needed">How many vikings it takes to fight it hand to hand together, as the group goes by</param>
		private void LetGo(Character monster, string decision, int gathered, int needed)
		{
			bool afar = (decision == AfarDecision);
			if (TestLog.On || Player.m_debugMode)
			{
				float distance = Utils.DistanceXZ(monster.transform.position, transform.position);
				string why = (afar ? "too far off to take cover from, the monster after no viking" : "it " + decision + " for " + (Time.time - keptClearSince).ToString("F0") + "s with " + gathered + " of the " + needed + " it takes gathered, the monster after no one");
				Plugin.Log.LogInfo("Let go: " + LogName() + " lets " + TestLog.Name(monster) + " go, " + distance.ToString("F0") + "m off - " + why + " - and leaves it alone for " + LetGoTime.ToString("F0") + "s");
				TestLog.Count("Tough monsters let go, by what the vikings did", decision);
			}
			letGo = monster;
			letGoUntil = Time.time + LetGoTime;
			letGoAfar = afar;
			keptClearOf = null;
			gathering = false;
			takingCover = false;
			holdingOff = false;
			chargingAt = null;
			volleyAt = null;
			ForgetGoingIn();
			if (grudge == monster)
			{
				grudge = null;
			}
			ai.m_targetCreature = null;
			ai.SetAlerted(false);
		}

		/// <summary>
		/// Checks whether the viking leaves a monster it let go alone (see LetGo) - for LetGoTime seconds after, while the
		/// monster is after no one, or for one let go from afar, while it's still too far off to take cover from and after
		/// no viking (see TakesCoverAt)
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it does</returns>
		private bool LetsGoOf(Character monster)
		{
			if (monster == null || monster != letGo)
			{
				return(false);
			}
			bool drawsBack = (letGoAfar ? TakesCoverAt(Utils.DistanceXZ(monster.transform.position, transform.position), AfterViking(monster)) : AfterSomeone(monster));
			return(LetsGoOf(true, letGoUntil, Time.time, drawsBack));
		}

		/// <summary>
		/// Checks whether a viking leaves a monster alone - the one it let go, until it stops leaving it alone, while the
		/// monster doesn't draw it back
		/// </summary>
		/// <param name="isLetGo">Whether the monster is the one it let go</param>
		/// <param name="until">Until when it leaves that monster alone, in seconds</param>
		/// <param name="now">The time now, in seconds</param>
		/// <param name="drawsBack">Whether the monster draws the viking back - it's after anyone or anything (see
		/// AfterSomeone), or for one let go from afar, it's near enough to take cover from or after a viking (see
		/// TakesCoverAt)</param>
		/// <returns>True when it does</returns>
		internal static bool LetsGoOf(bool isLetGo, float until, float now, bool drawsBack)
		{
			return(isLetGo && now < until && !drawsBack);
		}

		/// <summary>
		/// Checks whether a fellow is better at blocking a tough monster than the viking, so it holds the monster off
		/// rather than the viking - it can take more of its blocked hits, or as many with the lower instance ID, so only
		/// one of them does
		/// </summary>
		/// <param name="fellowHits">How many blocked hits the fellow could take, or 0 when it can't block them</param>
		/// <param name="fellowId">The fellow's instance ID</param>
		/// <param name="ownHits">How many the viking could take, or 0 when it can't block them</param>
		/// <param name="ownId">The viking's instance ID</param>
		/// <returns>True when the fellow is better</returns>
		internal static bool BlocksBetter(float fellowHits, int fellowId, float ownHits, int ownId)
		{
			if (fellowHits <= 0f)
			{
				return(false);
			}
			return(fellowHits > ownHits || (fellowHits == ownHits && fellowId < ownId));
		}

		/// <summary>
		/// Gets how many of a tough monster's blocked hits the viking could take when it last weighed it up (see
		/// VikingCore.WhyCantBlock), while that's no more than two weigh-ups ago
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>The hits, or 0 when it can't block them or hasn't weighed that monster up lately</returns>
		private float BlockHitsAgainst(Character monster)
		{
			if (!active || ownNeededFor != monster || Time.time - ownNeededAt > ToughCheckInterval * 2f)
			{
				return(0f);
			}
			return(ownBlockHits);
		}

		/// <summary>
		/// Checks whether the viking holds an enemy off behind its shield, so it fights it with a one-handed weapon
		/// beside its shield rather than its bow (see UpdateHoldOff) - never one it shoots while it hangs back (see
		/// ShootHangingBack)
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True while it does</returns>
		public bool HoldsOff(Character enemy)
		{
			return(enemy != null && enemy != hurtShot && holdingOff && toughChecked == enemy);
		}

		/// <summary>
		/// Checks whether the viking is holding a monster off behind its shield now (see UpdateHoldOff), for its fellows
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it is</returns>
		private bool HoldsOffNow(Character monster)
		{
			return(active && holdingOffAt == monster && Time.time - holdOffSeenAt <= CoverGap);
		}

		/// <summary>
		/// Works out how fast a monster's hardest push throws the viking (see MonsterThreat.PushSpeed), its push read
		/// once for each monster
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>The speed, in meters a second</returns>
		private float FlingSpeedOf(Character monster)
		{
			ZDOID id = monster.GetZDOID();
			if (!pushCache.TryGetValue(id, out float push))
			{
				if (pushCache.Count > RangedCacheMax)
				{
					pushCache.Clear();
				}
				push = MonsterThreat.HardestPush(monster);
				pushCache[id] = push;
			}
			float mass = ((humanoid.m_body != null) ? humanoid.m_body.mass : 0f);
			return(MonsterThreat.PushSpeed(push, humanoid.GetEquipmentMovementModifier(), mass));
		}

		/// <summary>
		/// Checks whether a monster throws the viking far with its hardest push - faster than FlingSpeed, like a stone
		/// golem or troll - so the vikings charge it only once it's weak (see ChargesFlinger) and never lure it close,
		/// wherever a hit could send them. A player never counts, whatever they carry
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it does</returns>
		private bool Flings(Character monster)
		{
			return(monster != null && !monster.IsPlayer() && FlingSpeedOf(monster) > FlingSpeed);
		}

		/// <summary>
		/// Checks whether a fellow can come to a fight against a tough monster - a PC viking that isn't badly hurt (see
		/// BadlyHurtLine), and, when its life runs on this client, isn't in bed or resting. An NPC viking never fights, and
		/// what a fellow whose life runs on another client is doing isn't known here, so it's counted
		/// </summary>
		/// <param name="fellow">The fellow</param>
		/// <returns>True when it can</returns>
		private static bool Answers(Character fellow)
		{
			if (!VikingCore.IsPCViking(fellow) || fellow.GetHealthPercentage() < BadlyHurtLineOf(fellow))
			{
				return(false);
			}
			VillageLife life = fellow.GetComponent<VillageLife>();
			if (life == null || !life.active)
			{
				return(true);
			}
			return(!life.inBed && !(life.job != null && life.job.Resting()));
		}

		/// <summary>
		/// Gets how many vikings the viking itself counted on to fight a tough monster when it last weighed it up, while
		/// that's no more than two weigh-ups ago
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>The count, or 0 when it hasn't weighed that monster up lately</returns>
		private int NeededAgainst(Character monster)
		{
			if (!active || ownNeededFor != monster || Time.time - ownNeededAt > ToughCheckInterval * 2f)
			{
				return(0);
			}
			return(ownNeeded);
		}

		/// <summary>
		/// Checks whether the viking is taking cover from a monster now (see UpdateCover)
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it is</returns>
		private bool CoversFrom(Character monster)
		{
			return(active && coverFrom == monster && TakingCover());
		}

		/// <summary>
		/// Works out how many vikings a group gathered against a tough monster goes by, the same for all of them so they
		/// charge together. Each viking that counts on c vikings like itself brings 1/c of what the fight takes, so the
		/// group pools those shares and goes by the harmonic mean of their counts, rounded up - enough once the shares
		/// add up to the whole of it. A viking too weak to count (see TooWeakToCount) brings no share and goes by its own
		/// count, so it takes cover itself rather than hold the rest back
		/// </summary>
		/// <param name="own">How many the viking itself counts on</param>
		/// <param name="fellows">How many each fellow gathered against it counts on, 0 for one that hasn't weighed it up</param>
		/// <param name="fighters">How many of the village's PC vikings are loaded, the viking among them</param>
		/// <returns>How many vikings</returns>
		internal static int GroupNeeded(int own, List<int> fellows, int fighters)
		{
			if (TooWeakToCount(own, fighters))
			{
				return(own);
			}
			int counted = 1;
			double shares = 1.0 / System.Math.Max(1, own);
			foreach (int count in fellows)
			{
				if (count <= 0 || TooWeakToCount(count, fighters))
				{
					continue;
				}
				counted++;
				shares += 1.0 / count;
			}
			// A little off before rounding up, so shares that add up to a whole number don't round up past it
			return((int)System.Math.Ceiling(counted / shares - GroupShareSlack));
		}

		/// <summary>
		/// How far below a whole number the group's count can come out from rounding in its shares and still be taken as
		/// that number (see GroupNeeded)
		/// </summary>
		private const double GroupShareSlack = 0.0001;

		/// <summary>
		/// Checks whether a viking is too weak to count in a group against a tough monster - it counts on more vikings
		/// like itself than the village has loaded, so no group of them could take it on, and it takes cover itself (see
		/// ToughDecision) while the rest go by what they bring (see GroupNeeded)
		/// </summary>
		/// <param name="count">How many vikings like itself it counts on, 0 when it hasn't weighed the monster up</param>
		/// <param name="fighters">How many of the village's PC vikings are loaded</param>
		/// <returns>True when it is</returns>
		internal static bool TooWeakToCount(int count, int fighters)
		{
			return(count > fighters);
		}

		/// <summary>
		/// Checks whether a viking charges a tough monster with its fellows - once enough have gathered, and, once it's
		/// charging, while it's no more than one short of that, so it doesn't break off when one falls back or the count
		/// shifts
		/// </summary>
		/// <param name="needed">How many vikings it takes to fight the monster hand to hand together</param>
		/// <param name="gathered">How many have gathered against it, the viking among them</param>
		/// <param name="charging">Whether the viking is already charging it, and isn't badly hurt</param>
		/// <returns>True when it charges</returns>
		internal static bool Charges(int needed, int gathered, bool charging)
		{
			return(gathered >= needed || (charging && gathered >= needed - 1));
		}

		/// <summary>
		/// Checks whether a monster runs faster than the viking (see Outruns(float, float)), each at its top speed (see
		/// TopSpeed) with what speeds or slows it, like the viking's Run skill and gear
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it does</returns>
		private bool Outruns(Character monster)
		{
			return(Outruns(SpeedOf(monster), OwnSpeed()));
		}

		/// <summary>
		/// Gets how fast the viking runs, with what speeds or slows it, like its Run skill and gear
		/// </summary>
		/// <returns>The speed, in meters a second</returns>
		private float OwnSpeed()
		{
			return(humanoid.m_runSpeed * humanoid.GetRunSpeedFactor());
		}

		/// <summary>
		/// Gets how fast a monster goes at its fastest (see TopSpeed), with what speeds or slows it
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>The speed, in meters a second</returns>
		private static float SpeedOf(Character monster)
		{
			return(TopSpeed(monster.m_flying, monster.m_runSpeed, monster.m_flyFastSpeed) * monster.GetRunSpeedFactor());
		}

		/// <summary>
		/// Gets how fast a creature goes at its fastest - a flyer's fast flight, like a deathsquito's or bat's 10, a
		/// hatchling's 12 or a volture's 13, and anything else's run
		/// </summary>
		/// <param name="flying">Whether it flies</param>
		/// <param name="runSpeed">Its run speed</param>
		/// <param name="flyFastSpeed">Its fast flying speed</param>
		/// <returns>The speed, in meters a second</returns>
		internal static float TopSpeed(bool flying, float runSpeed, float flyFastSpeed)
		{
			return(flying ? flyFastSpeed : runSpeed);
		}

		/// <summary>
		/// Checks whether a monster runs faster than a viking - more than FasterBy times its speed, so the viking can't
		/// keep out of its reach by backing away
		/// </summary>
		/// <param name="monsterSpeed">The monster's run speed, in meters a second</param>
		/// <param name="vikingSpeed">The viking's run speed, in meters a second</param>
		/// <returns>True when it does</returns>
		internal static bool Outruns(float monsterSpeed, float vikingSpeed)
		{
			return(monsterSpeed > vikingSpeed * FasterBy);
		}

		/// <summary>
		/// Checks whether a tough monster can be kited - lured and shot while the viking keeps out of its reach - which
		/// it can't when it shoots or throws, since out of its reach is still within its shot, or when it outruns the
		/// viking, which can't back away from it
		/// </summary>
		/// <param name="shoots">Whether it shoots or throws (see MonsterThreat.Shoots)</param>
		/// <param name="faster">Whether it outruns the viking (see Outruns)</param>
		/// <returns>True when it can</returns>
		internal static bool Kitable(bool shoots, bool faster)
		{
			return(!shoots && !faster);
		}

		/// <summary>
		/// The tough monster the viking last wrote what it does about, and what that was (see ToughDecision)
		/// </summary>
		private Character logToughMonster;
		private string logToughDecision;

		/// <summary>
		/// Writes what the viking does about a tough monster when it changes - which monster, how tough it weighs it up
		/// as and why (see VikingCore.FightersNeeded), what its hit is weighed by (see MonsterThreat.HitSource), whether it
		/// shoots, how fast it and the viking run, whether it outruns the viking or throws it far, whether the viking can
		/// block it, who's with it, and whether it charges, holds it off, keeps clear, takes cover or fights it anyway -
		/// counted by what it does
		/// </summary>
		/// <param name="monster">The tough monster</param>
		/// <param name="needed">How many vikings it takes to fight the monster hand to hand together, as the group goes by</param>
		/// <param name="ownNeed">How many the viking itself counts on</param>
		/// <param name="gathered">How many of them have gathered against it, the viking among them</param>
		/// <param name="weak">How many fellows near it are left out of the gathered as too weak to count (see
		/// TooWeakToCount)</param>
		/// <param name="called">How many are gathered or within call, the viking among them</param>
		/// <param name="fighters">How many of the village's PC vikings are loaded, the viking among them</param>
		/// <param name="shooters">Whether the viking or a fellow near the monster can shoot it, as KeepsClear weighs it</param>
		/// <param name="shoots">Whether the monster shoots or throws</param>
		/// <param name="faster">Whether the monster outruns the viking</param>
		/// <param name="fling">How fast the monster throws the viking, in meters a second, when it flings it (see Flings),
		/// or 0</param>
		/// <param name="charging">Whether the viking was already charging it</param>
		/// <param name="block">Whether the viking blocks its hits and with what, or why it can't, as ", blocks it with
		/// ..." or ", can't block it - ..."</param>
		/// <param name="decision">What the viking does (see ToughDecision)</param>
		private void LogTough(Character monster, int needed, int ownNeed, int gathered, int weak, int called, int fighters, bool shooters, bool shoots, bool faster, float fling, bool charging, string block, string decision)
		{
			if (monster == logToughMonster && decision == logToughDecision)
			{
				return;
			}
			logToughMonster = monster;
			logToughDecision = decision;
			int stars = monster.GetLevel() - 1;
			string starred = ((stars > 0) ? ", " + stars + ((stars == 1) ? " star" : " stars") : "");
			float hit = MonsterThreat.Hit(monster);
			float monsterArmor = monster.GetBodyArmor();
			float swing = viking.SwingDamage(monster.GetDamageModifiers());
			float armor = viking.BodyArmor();
			string theirs = "health " + monster.GetHealth().ToString("F0") + "/" + monster.GetMaxHealth().ToString("F0") + ", hitting for " + hit.ToString("F0") + " with " + MonsterThreat.HitSource(monster) + " (" + HitData.DamageTypes.ApplyArmor(hit, armor).ToString("F0") + " through its armor of " + armor.ToString("F0") + "), armor " + monsterArmor.ToString("F0") + (shoots ? ", shoots" : "") + ", runs at " + SpeedOf(monster).ToString("F1") + " m/s against its " + OwnSpeed().ToString("F1") + (faster ? ", runs faster than it" : "") + ((fling > 0f) ? ", throws it at " + fling.ToString("F0") + " m/s" : "");
			string own = "its swing of " + swing.ToString("F0") + " (" + HitData.DamageTypes.ApplyArmor(swing, monsterArmor).ToString("F0") + " through the armor), health " + humanoid.GetHealth().ToString("F0") + "/" + humanoid.GetMaxHealth().ToString("F0") + block;
			string with = "takes " + needed + ((ownNeed != needed) ? " (" + ownNeed + " by its own count)" : "") + (charging ? ", already charging" : "") + ", " + gathered + " gathered" + ((weak > 0) ? " and " + weak + " too weak to count" : "") + ", " + called + " within call, " + fighters + " of the village loaded, " + (shooters ? "someone to shoot it" : "no one counted on to shoot it");
			Plugin.Log.LogInfo("Tough: " + LogName() + " weighs " + TestLog.Name(monster) + starred + " - " + theirs + " - against " + own + " - " + with + " - so it " + decision);
			TestLog.Count("Tough monsters, by what the vikings did", decision);
		}

		/// <summary>
		/// Says what a viking does about a tough monster - an archer shoots one that shoots or throws, like a troll, from
		/// out of its reach once enough archers can. One that throws vikings far (see Flings) it charges only once it's
		/// weak and enough are there (see ChargesFlinger), and until enough archers are there to go in together, an archer
		/// waits out of its reach (see WeighGoingIn). Any other it charges once enough have gathered (see Charges). Short
		/// of that, the viking that blocks its hits best holds it off behind its shield, and while a fellow does, the rest
		/// keep clear while it's shot when someone can shoot it. Otherwise one that throws vikings far is kept clear of while it's shot, when it can be kited and
		/// someone can shoot it, and taken cover from when it can't. Any other the viking takes cover from when it takes
		/// more than the village has loaded, keeps clear of while enough within call gather, takes cover from when it
		/// can't be kited (see Kitable), keeps clear of while it's shot when someone can shoot it, and otherwise fights
		/// it anyway
		/// </summary>
		/// <param name="needed">How many vikings it takes to fight the monster hand to hand together</param>
		/// <param name="gathered">How many of them have gathered against it, the viking among them (see
		/// CountsAsGathered)</param>
		/// <param name="called">How many are gathered or within call, the viking among them</param>
		/// <param name="shooters">Whether the viking or a fellow near the monster can shoot it</param>
		/// <param name="kitable">Whether the monster can be kited</param>
		/// <param name="fighters">How many of the village's PC vikings are loaded, the viking among them</param>
		/// <param name="charging">Whether the viking is already charging it, and isn't badly hurt</param>
		/// <param name="flings">Whether the monster throws vikings far</param>
		/// <param name="holder">Whether the viking can block its hits, and no fellow within call blocks them better</param>
		/// <param name="heldOff">Whether a fellow is holding it off behind its shield</param>
		/// <param name="volleys">Whether the viking is an archer, the monster shoots or throws without outrunning it, and
		/// as many archers can shoot it as it takes to fight it</param>
		/// <param name="weak">Whether the monster is weak enough to charge though it throws vikings far (see
		/// WeakEnough)</param>
		/// <param name="meets">Whether the viking is an archer that waits for the rest to go in with it (see
		/// WeighGoingIn)</param>
		/// <returns>What it does, in a few words</returns>
		internal static string ToughDecision(int needed, int gathered, int called, bool shooters, bool kitable, int fighters, bool charging, bool flings, bool holder, bool heldOff, bool volleys = false, bool weak = false, bool meets = false)
		{
			if (volleys)
			{
				return(VolleyDecision);
			}
			if (flings ? ChargesFlinger(weak, needed, gathered, charging) : Charges(needed, gathered, charging))
			{
				return(ChargeDecision);
			}
			if (meets)
			{
				return(MeetDecision);
			}
			if (holder)
			{
				return(HoldOffDecision);
			}
			if (heldOff && shooters)
			{
				return(ShotDecision);
			}
			if (flings)
			{
				return((shooters && kitable) ? ShotDecision : CoverDecision);
			}
			if (needed > fighters)
			{
				return(CoverDecision);
			}
			if (called >= needed)
			{
				return(GatherDecision);
			}
			if (!kitable)
			{
				return(CoverDecision);
			}
			if (shooters)
			{
				return(ShotDecision);
			}
			return(FightDecision);
		}

		/// <summary>
		/// Checks whether a viking keeps clear of a tough monster for now (see ToughDecision) - not once enough of its
		/// fellows have gathered against one it can charge, when they all charge it together, nor with too few to take
		/// it on and no one to shoot a monster it could kite, when it fights it anyway, but while it takes cover, while
		/// enough are within call to gather, or while someone near can shoot it, so it can be brought down while it's
		/// kept busy - or holds it off behind its shield, which it handles in place of the AI's own fighting
		/// </summary>
		/// <param name="needed">How many vikings it takes to fight the monster hand to hand together</param>
		/// <param name="gathered">How many of them have gathered against it, the viking among them</param>
		/// <param name="called">How many are gathered or within call, the viking among them</param>
		/// <param name="shooters">Whether the viking or a fellow near the monster can shoot it</param>
		/// <param name="kitable">Whether the monster can be kited</param>
		/// <param name="fighters">How many of the village's PC vikings are loaded, the viking among them</param>
		/// <param name="charging">Whether the viking is already charging it, and isn't badly hurt</param>
		/// <param name="flings">Whether the monster throws vikings far</param>
		/// <param name="holder">Whether the viking can block its hits, and no fellow within call blocks them better</param>
		/// <param name="heldOff">Whether a fellow is holding it off behind its shield</param>
		/// <returns>True when it keeps clear</returns>
		internal static bool KeepsClear(int needed, int gathered, int called, bool shooters, bool kitable, int fighters, bool charging, bool flings, bool holder, bool heldOff)
		{
			return(KeepsClear(ToughDecision(needed, gathered, called, shooters, kitable, fighters, charging, flings, holder, heldOff)));
		}

		/// <summary>
		/// Checks whether a viking keeps clear of a tough monster for what it does about it - all but charging it and
		/// fighting it anyway, on a city's farm too (see FarmDecision)
		/// </summary>
		/// <param name="decision">What it does (see ToughDecision and FarmDecision)</param>
		/// <returns>True when it keeps clear</returns>
		internal static bool KeepsClear(string decision)
		{
			return(decision != ChargeDecision && decision != FightDecision && decision != FarmStandDecision);
		}

		/// <summary>
		/// Checks whether a monster is too tough for the viking to bring down alone (see VikingCore.IsTough), weighed
		/// again every ToughCheckInterval seconds. One of the village's livestock the viking is slaughtering never is,
		/// however big, since a tamed animal doesn't fight back
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it is</returns>
		private bool Tough(Character monster)
		{
			if (monster == null || viking == null || MonsterThreat.IsRoot(monster) || monster.IsDead() || Slaughtering(monster))
			{
				return(false);
			}
			if (monster != hardChecked || Time.time - hardCheckedAt >= ToughCheckInterval)
			{
				hardChecked = monster;
				hardCheckedAt = Time.time;
				hardResult = viking.IsTough(monster);
			}
			return(hardResult);
		}

		/// <summary>
		/// The monster last weighed for how tough it is for the viking, whether it was, and when
		/// </summary>
		private Character hardChecked;
		private bool hardResult;
		private float hardCheckedAt;

		/// <summary>
		/// Joins a fight the viking sees one of its fellows in - while it has no enemy of its own, isn't in bed, resting
		/// or badly hurt - every JoinCheckInterval seconds: the nearest enemy within DefendRange of it that a PC viking
		/// within JoinRange it can see is fighting, the way it comes to a call for help (see OnDistress). Through a raid
		/// it's ready for, it's the nearest enemy any of its village's vikings is fighting where its fight reaches it (see
		/// Hears), seen or not. A fellow's prey is left to the hunter, and an enemy enough of its fellows are already after
		/// is left to them (see LeavesToOthers)
		/// </summary>
		/// <remarks>
		/// Only the vikings this client runs are known to be fighting, by the enemy their AI is after - those near it
		/// mostly are, since the clients near a place run what's there
		/// </remarks>
		private void TryJoinFight()
		{
			if (Time.time < nextJoinCheck || ai == null || humanoid == null)
			{
				return;
			}
			nextJoinCheck = Time.time + JoinCheckInterval;
			// An NPC viking never joins a fight
			if (inBed || (job != null && job.Resting()) || Wounded() || Peaceful())
			{
				return;
			}
			// Through a raid it joins any fellow fighting in the village, seen or not
			bool raid = RaidReady();
			List<Character> near = new List<Character>();
			if (raid)
			{
				near = village.Vikings();
			}
			else
			{
				Character.GetCharactersInRange(transform.position, JoinRange, near);
			}
			Character joined = null;
			float nearest = float.MaxValue;
			foreach (Character other in near)
			{
				if (other == humanoid || other.IsDead() || !VikingCore.IsPCViking(other) || !other.m_nview.IsOwner())
				{
					continue;
				}
				Character enemy = ((other.GetBaseAI() is MonsterAI theirs) ? theirs.GetTargetCreature() : null);
				if (enemy == null || enemy.IsDead() || !BaseAI.IsEnemy(humanoid, enemy) || LeftOutsideAtNight(enemy.transform.position))
				{
					continue;
				}
				float distance = Vector3.Distance(enemy.transform.position, transform.position);
				bool reaches = (raid ? Hears(other.transform.position) : (distance <= DefendRange && ai.CanSeeTarget(other)));
				if (reaches && distance < nearest && LeavesToOthers(enemy))
				{
					TestLog.Count("Fights left to others, by how it would have joined", "a fellow's fight");
					continue;
				}
				if (reaches && distance < nearest)
				{
					joined = enemy;
					nearest = distance;
				}
			}
			if (joined == null)
			{
				return;
			}
			Interrupt("joining a fight");
			grudge = joined;
			grudgeUntil = Time.time + GrudgeTime;
			Engage(joined);
		}

		/// <summary>
		/// How far a viking sees its fellows fighting from to join them, in meters, and how often it looks, in seconds
		/// </summary>
		private const float JoinRange = 20f;
		private const float JoinCheckInterval = 1f;

		/// <summary>
		/// When the viking next looks for a fight its fellows are in
		/// </summary>
		private float nextJoinCheck;

		/// <summary>
		/// How far around the viking it looks for a monster coming at it while it fights another, in meters - as far as a
		/// lox sees - how often it looks, in seconds, and how much nearer than the enemy it's after that monster has to be
		/// for it to turn on it, in meters, so two coming at it from much the same distance don't turn it back and forth
		/// </summary>
		private const float AttackerScanRange = 25f;
		private const float AttackerCheckInterval = 0.5f;
		private const float AttackerSwitchMargin = 3f;

		/// <summary>
		/// When the viking next looks for a monster coming at it (see SwitchToNearerAttacker), in Time.time seconds
		/// </summary>
		private float nextAttackerCheck;

		/// <summary>
		/// The characters SwitchToNearerAttacker looks through, kept between its calls
		/// </summary>
		private static readonly List<Character> attackerSearch = new List<Character>();

		/// <summary>
		/// Turns the viking on the nearest monster within AttackerScanRange coming at it - one whose AI is after it - when
		/// that's nearer than the enemy it's after (see TurnOnAttacker), every AttackerCheckInterval seconds while it
		/// fights, so it keeps clear of, lures or fights the one about to reach it rather than one farther off, like a lox
		/// down in a moat while another walks up behind it
		/// </summary>
		private void SwitchToNearerAttacker()
		{
			if (Time.time < nextAttackerCheck || ai == null || ai.m_targetCreature == null)
			{
				return;
			}
			nextAttackerCheck = Time.time + AttackerCheckInterval;
			List<Character> near = attackerSearch;
			near.Clear();
			Character.GetCharactersInRange(transform.position, AttackerScanRange, near);
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character other in near)
			{
				if (other == humanoid || other == ai.m_targetCreature || other.IsDead() || !BaseAI.IsEnemy(humanoid, other))
				{
					continue;
				}
				BaseAI theirs = other.GetBaseAI();
				if (theirs == null || theirs.GetTargetCreature() != humanoid)
				{
					continue;
				}
				float distance = Vector3.Distance(other.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = other;
					nearestDistance = distance;
				}
			}
			if (nearest != null)
			{
				TurnOnAttacker(nearest, "coming at it");
			}
		}

		/// <summary>
		/// Turns the viking on a monster coming at it or hurting it in place of the enemy it's after, when the monster is
		/// enough nearer (see SwitchesTo) - not one that isn't its enemy, one it can't reach (see OutOfReach), one no game
		/// runs (see RunByNobody) or one its leash would have it let go of at once (see LetsGoOfTarget), leaving it with no
		/// enemy - writing it to the log, counted. One that hurt it is judged by the grudge it holds already (see OnHurt)
		/// </summary>
		/// <param name="attacker">The monster</param>
		/// <param name="why">Why it turns on it, for the log, like "coming at it"</param>
		private void TurnOnAttacker(Character attacker, string why)
		{
			Character target = ((ai != null) ? ai.m_targetCreature : null);
			if (target == null || attacker == null || attacker == target || attacker.IsDead() || !BaseAI.IsEnemy(humanoid, attacker) || RunByNobody(attacker) || OutOfReach(attacker))
			{
				return;
			}
			float attackerDistance = Vector3.Distance(attacker.transform.position, transform.position);
			float targetDistance = Vector3.Distance(target.transform.position, transform.position);
			if (!SwitchesTo(attackerDistance, targetDistance) || LetsGoOfTarget(attacker))
			{
				return;
			}
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Turn: " + LogName() + " turns from " + TestLog.Name(target) + ", " + targetDistance.ToString("F0") + "m off, to " + TestLog.Name(attacker) + ", " + attackerDistance.ToString("F0") + "m off and " + why + " - " + LogDoing());
				TestLog.Count("Turned on a nearer monster, by why", why);
			}
			Engage(attacker);
		}

		/// <summary>
		/// Checks whether a viking turns on a monster coming at it or hurting it in place of the enemy it's after - when
		/// the monster is more than AttackerSwitchMargin nearer
		/// </summary>
		/// <param name="attackerDistance">How far the monster is from the viking, in meters</param>
		/// <param name="targetDistance">How far the enemy it's after is, in meters</param>
		/// <returns>True when it turns on the monster</returns>
		internal static bool SwitchesTo(float attackerDistance, float targetDistance)
		{
			return(attackerDistance + AttackerSwitchMargin < targetDistance);
		}

		/// <summary>
		/// Checks whether the viking or one of its PC fellows can shoot a monster (see CountsAsShooter) - with a bow,
		/// within ShooterRange of it, and with a shot at it, or not yet having weighed one (see ShotBlockedAt) - or the
		/// viking itself from wherever it is, sent after the monster to clear the way for its village or city (see
		/// clearingWayAt)
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when one can</returns>
		private bool ShootersNear(Character monster)
		{
			bool clearing = (monster == clearingWayAt && ai != null && monster == ai.m_targetCreature);
			if (clearing && CountsAsShooter(HasBow(humanoid), Vector3.Distance(transform.position, monster.transform.position), ShotBlockedAt(monster), true))
			{
				return(true);
			}
			List<Character> near = shooterSearch;
			near.Clear();
			Character.GetCharactersInRange(monster.transform.position, ShooterRange, near);
			foreach (Character other in near)
			{
				if (ShootsAt(other, monster))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Counts the archers that can shoot a monster together - the viking and each of its PC fellows that can come (see
		/// Answers) and shoot it (see ShootsAt)
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>How many</returns>
		private int ArchersNear(Character monster)
		{
			List<Character> near = shooterSearch;
			near.Clear();
			Character.GetCharactersInRange(monster.transform.position, ShooterRange, near);
			int archers = 0;
			foreach (Character other in near)
			{
				if (ShootsAt(other, monster) && Answers(other))
				{
					archers++;
				}
			}
			return(archers);
		}

		/// <summary>
		/// Checks whether a creature near a monster is the viking or one of its PC fellows and can shoot the monster (see
		/// CountsAsShooter)
		/// </summary>
		/// <param name="other">The creature</param>
		/// <param name="monster">The monster</param>
		/// <returns>True when it can</returns>
		private bool ShootsAt(Character other, Character monster)
		{
			if (other.IsDead() || (other != humanoid && !VikingCore.IsPCViking(other)))
			{
				return(false);
			}
			VillageLife life = ((other == humanoid) ? this : other.GetComponent<VillageLife>());
			bool blocked = (life != null && life.ShotBlockedAt(monster));
			return(CountsAsShooter(HasBow(other), Vector3.Distance(other.transform.position, monster.transform.position), blocked, false));
		}

		/// <summary>
		/// Checks whether a viking counts as someone to shoot a monster - it has a bow, it's within ShooterRange of the
		/// monster or was sent after it to clear the way (see clearingWayAt), so it walks into bowshot, and its shot at it isn't
		/// blocked with nowhere to shoot it from, as one that hasn't weighed a shot at it yet still counts
		/// </summary>
		/// <param name="hasBow">Whether the viking has a bow</param>
		/// <param name="distance">How far it is from the monster, in meters</param>
		/// <param name="blocked">Whether its shot at the monster is blocked with nowhere to shoot it from (see
		/// ShotBlockedAt)</param>
		/// <param name="clearing">Whether it was sent after the monster to clear the way for its village or city (see
		/// clearingWayAt)</param>
		/// <returns>True when it counts</returns>
		internal static bool CountsAsShooter(bool hasBow, float distance, bool blocked, bool clearing)
		{
			return(hasBow && (clearing || distance <= ShooterRange) && !blocked);
		}

		/// <summary>
		/// The characters ShootersNear and Crowded look through, kept between their calls as the vikings in a fight weigh
		/// them every update
		/// </summary>
		private static readonly List<Character> shooterSearch = new List<Character>();
		private static readonly List<Character> crowdSearch = new List<Character>();

		/// <summary>
		/// Kites a tough monster or poison blob (see Kites) - the viking it's after lures it, staying just out of its reach, past
		/// LureNear and backing off whenever it gets closer, while the rest keep SupportKeep past its reach and farther
		/// from it than the lure, so it stays after the lure, and shoot it. One who can't shoot holds its ground out of
		/// reach rather than walk in. From one that throws vikings far (see Flings), the one it's after keeps SupportKeep
		/// past its reach too, and an archer waiting for the rest to go after it keeps MeetKeep past its reach without
		/// shooting (see WeighGoingIn). While they gather against one that shoots or throws, they all keep
		/// RangedHangBackDistance from it and hold there rather than walk in to shoot, one taking cover from a monster runs inside instead (see
		/// UpdateCover), and one holding it off behind its shield stands in close instead (see UpdateHoldOff). One with
		/// every way back blocked is cornered and fights it (see BackAway). An archer doesn't back away from one shut
		/// away from it in a pen (see ShutAwayFromHere)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The viking's target</param>
		/// <returns>True while it's moving or holding off, so the AI's own update is skipped</returns>
		private bool UpdateKite(float dt, Character target)
		{
			if (!Kites(target))
			{
				kiteBacking = false;
				kiteTurn = 0f;
				kiteCornered = false;
				EndCover();
				EndHoldOff();
				return(false);
			}
			if (holdingOff && !Peaceful())
			{
				kiteBacking = false;
				kiteTurn = 0f;
				kiteCornered = false;
				EndCover();
				return(UpdateHoldOff(dt, target));
			}
			EndHoldOff();
			if (takingCover && !Peaceful())
			{
				kiteBacking = false;
				kiteTurn = 0f;
				kiteCornered = false;
				return(UpdateCover(dt, target));
			}
			EndCover();
			BaseAI enemyAI = target.GetBaseAI();
			Character chasing = ((enemyAI != null) ? enemyAI.GetTargetCreature() : null);
			bool lure = (chasing == humanoid);
			float reach = MonsterThreat.Reach(target);
			float near = reach + LureNear;
			if (!lure)
			{
				float behindLure = ((chasing != null) ? Utils.DistanceXZ(chasing.transform.position, target.transform.position) + SupportBehindLure : 0f);
				near = Mathf.Max(reach + SupportKeep, Mathf.Min(behindLure, SupportKeepMax));
			}
			// One that throws vikings far is kept as far off by the one it's after, wherever a hit could send it
			if (toughFlings)
			{
				near = Mathf.Max(near, reach + SupportKeep);
			}
			bool meeting = (meetingFor == target);
			if (meeting)
			{
				near = Mathf.Max(near, reach + MeetKeep);
			}
			// Gathering against one that shoots, out of its reach is still within its shot
			bool holdOff = (gathering && toughShoots);
			if (holdOff)
			{
				near = Mathf.Max(near, RangedHangBackDistance);
			}
			float far = near + (LureFar - LureNear);
			float distance = Utils.DistanceXZ(target.transform.position, transform.position);
			mover = (lure ? "luring " : (meeting ? "waiting for the rest to go after " : (gathering ? "gathering against " : "keeping clear of "))) + target.GetHoverName();
			keptOff = target;
			keptOffAt = Time.time;
			keptOffLure = lure;
			keptOffNear = near;
			keptOffMover = mover;
			// An archer comes as near as it needs for a clear shot at one shut away from it in a pen (see FindShotSpot)
			bool backs = (distance < near || (kiteBacking && distance < far));
			if (backs && !(HasBow(humanoid) && ShutAwayFromHere(target)))
			{
				if (!kiteBacking)
				{
					backingSince = Time.time;
					backingFrom = distance;
				}
				kiteBacking = true;
				// Cornered, it's left to the AI's own update, which fights the monster - unless it's waiting for the rest and
				// the monster isn't after it, when it stands still
				bool backedAway = BackAway(dt, target);
				keptOffDid = (backedAway ? KiteBacks : KiteStands);
				if (!backedAway && meeting && !lure)
				{
					ai.StopMoving();
					ai.LookAt(target.GetCenterPoint());
					return(true);
				}
				return(backedAway);
			}
			kiteBacking = false;
			// One waiting for the rest farther off than that walks in as far as they meet
			if (!HasBow(humanoid) || holdOff || (meeting && distance <= far))
			{
				keptOffDid = KiteHolds;
				ai.StopMoving();
				ai.LookAt(target.GetCenterPoint());
				return(true);
			}
			keptOffDid = KiteLeaves;
			return(false);
		}

		/// <summary>
		/// Has the viking take cover from a tough monster it can't kite, or that takes more than its village has loaded
		/// (see ToughDecision) - running inside its house the way an NPC viking shelters (see MoveToShelter), shouting for
		/// help, and fighting back only once caught. It stays there while the weigh-up says so, so it comes out to charge
		/// with its fellows once enough have gathered, and goes back to what it was doing once the monster is gone
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="monster">The monster</param>
		/// <returns>True while it's taking cover, so the AI's own update is skipped, and false once it's caught and
		/// fights back</returns>
		private bool UpdateCover(float dt, Character monster)
		{
			if (coverFrom != monster || !sheltering || Time.time - coverSeenAt > CoverGap)
			{
				coverFrom = monster;
				BeginShelter(monster);
				if (TestLog.On || Player.m_debugMode)
				{
					LogCover(monster);
				}
			}
			coverSeenAt = Time.time;
			return(MoveToShelter(dt, monster) != ShelterMove.Fight);
		}

		/// <summary>
		/// Stops the viking taking cover from a tough monster (see UpdateCover), leaving an NPC viking's shelter from
		/// danger as it is
		/// </summary>
		private void EndCover()
		{
			if (coverFrom == null)
			{
				return;
			}
			coverFrom = null;
			if (!Peaceful())
			{
				sheltering = false;
				hasShelterSpot = false;
			}
		}

		/// <summary>
		/// How long the viking holding a monster off holds its shield up each time it's told to, in seconds - a little
		/// longer than between its updates, so it lowers soon after it stops
		/// </summary>
		private const float HoldOffShieldTime = 0.5f;

		/// <summary>
		/// Holds a tough monster off behind the viking's shield (see ToughDecision) - it walks in to the reach of its
		/// one-handed weapon and stands there facing the monster with its shield up, so its hits land on the shield
		/// while the archers shoot it, and swings only while it's open: staggered, or still recovering for
		/// HoldOffOpening seconds after an attack, and not attacking again - and once the viking faces it (see
		/// VikingCore.FacesToSwing), keeping the shield up as it turns. It shouts for help as it goes
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="monster">The monster</param>
		/// <returns>True, as it handles the AI's update</returns>
		private bool UpdateHoldOff(float dt, Character monster)
		{
			if (holdingOffAt != monster || Time.time - holdOffSeenAt > CoverGap)
			{
				holdingOffAt = monster;
				holdOffWasAttacking = false;
				holdOffOpenUntil = -1f;
				viking.EquipWeapon();
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Hold off: " + LogName() + " holds " + TestLog.Name(monster) + " at " + Coords.Of(monster.transform.position) + " off behind its " + ((blockShield != null) ? TestLog.ItemName(blockShield) : "shield") + ", able to take " + ownBlockHits.ToString("F0") + " of its blocked hits - " + LogDoing());
					TestLog.Count("Held tough monsters off behind a shield", Utils.GetPrefabName(monster.gameObject));
				}
			}
			holdOffSeenAt = Time.time;
			mover = "holding off " + monster.GetHoverName();
			ShoutForHelp(monster);
			bool attacking = monster.InAttack();
			if (holdOffWasAttacking && !attacking)
			{
				holdOffOpenUntil = Time.time + HoldOffOpening;
			}
			holdOffWasAttacking = attacking;
			// Mid-swing, the shield stays down until the swing is done
			if (humanoid.InAttack())
			{
				viking.HoldShield(0f);
				return(true);
			}
			float distance = Mathf.Max(0f, Utils.DistanceXZ(monster.transform.position, transform.position) - monster.GetRadius());
			float swingReach = viking.SwingReach();
			if (distance > swingReach)
			{
				viking.HoldShield(HoldOffShieldTime);
				Go(dt, monster.transform.position, swingReach * 0.8f + monster.GetRadius(), false);
				moveFailed = false;
				return(true);
			}
			ai.StopMoving();
			ai.LookAt(monster.GetCenterPoint());
			bool open = (!attacking && (monster.IsStaggering() || Time.time < holdOffOpenUntil));
			if (open && viking.FacesToSwing(monster))
			{
				viking.HoldShield(0f);
				if (humanoid.StartAttack(monster, false))
				{
					holdOffOpenUntil = -1f;
				}
				return(true);
			}
			viking.HoldShield(HoldOffShieldTime);
			return(true);
		}

		/// <summary>
		/// Stops the viking holding a tough monster off behind its shield (see UpdateHoldOff), lowering its shield
		/// </summary>
		private void EndHoldOff()
		{
			if (holdingOffAt == null)
			{
				return;
			}
			holdingOffAt = null;
			if (viking != null)
			{
				viking.HoldShield(0f);
				viking.EquipWeapon();
			}
		}

		/// <summary>
		/// Checks whether the viking is taking cover from a tough monster now (see UpdateCover)
		/// </summary>
		/// <returns>True when it is</returns>
		private bool TakingCover()
		{
			return(coverFrom != null && Time.time - coverSeenAt <= CoverGap);
		}

		/// <summary>
		/// Writes that the viking takes cover from a tough monster, and where it runs to, counted
		/// </summary>
		/// <param name="monster">The monster</param>
		private void LogCover(Character monster)
		{
			string where = (hasShelterSpot ? "runs for cover at " + Coords.Of(shelterSpot, "F1") : "has nowhere to run, so it stands where it is");
			Plugin.Log.LogInfo("Cover: " + LogName() + " takes cover from " + TestLog.Name(monster) + " at " + Coords.Of(monster.transform.position) + " and " + where + " - " + LogDoing());
			TestLog.Count("Took cover from tough monsters", "ran for cover");
		}

		/// <summary>
		/// Backs the viking away from a monster at a run, KiteStep at a time - keeping to the way it's going while that
		/// stays on the ground it walks on (see WayOpen), and otherwise going straight away, or turning KiteTurn off to
		/// the side it turned to last or to the other side (see KiteTurns), so it doesn't back into a city's moat or off
		/// the navmesh's edge. With every way blocked it's cornered, and stands and fights. A walk that gets nowhere turns
		/// it to the other side too
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="monster">The monster</param>
		/// <returns>True while it backs away, and false when it's cornered</returns>
		private bool BackAway(float dt, Character monster)
		{
			Vector3 away = transform.position - monster.transform.position;
			away.y = 0f;
			away = ((away.sqrMagnitude < 0.01f) ? -transform.forward : away.normalized);
			int count = KiteTurns(kiteTurn, KiteTurn, kiteTurnsTried);
			float turn = float.NaN;
			for (int i = 0; i < count; i++)
			{
				if (WayOpen(Quaternion.Euler(0f, kiteTurnsTried[i], 0f) * away, KiteStep))
				{
					turn = kiteTurnsTried[i];
					break;
				}
			}
			bool cornered = float.IsNaN(turn);
			if ((TestLog.On || Player.m_debugMode) && (cornered ? !kiteCornered : turn != kiteTurn))
			{
				LogKiteWay(monster, transform.position + Quaternion.Euler(0f, kiteTurn, 0f) * away * KiteStep, turn);
			}
			kiteCornered = cornered;
			if (cornered)
			{
				return(false);
			}
			kiteTurn = turn;
			Vector3 heading = Quaternion.Euler(0f, kiteTurn, 0f) * away;
			Vector3 spot = transform.position + heading * KiteStep;
			if (tickingJob)
			{
				// A job's walk through Go checks the gates, which is what has a viking outside them back away (see KeepOffEnemy)
				GoStraight(dt, spot, 1f, true);
			}
			else
			{
				Go(dt, spot, 1f, true);
			}
			if (moveFailed)
			{
				moveFailed = false;
				kiteTurn = ((kiteTurn > 0f) ? -KiteTurn : KiteTurn);
			}
			return(true);
		}

		/// <summary>
		/// The turns BackAway tries, kept between its calls
		/// </summary>
		private static readonly float[] kiteTurnsTried = new float[4];

		/// <summary>
		/// Lists the turns off straight away a viking backing away from a monster tries, in order, each once - the turn
		/// it's taking, straight away, the side turn toward the side it turned to last, or to the right when it hasn't
		/// turned, and the side turn toward the other side
		/// </summary>
		/// <param name="current">The turn it's taking, in degrees, 0 for straight away</param>
		/// <param name="side">How far a side turn turns, in degrees</param>
		/// <param name="turns">Filled with the turns, in degrees, with room for 4</param>
		/// <returns>How many turns it filled in</returns>
		internal static int KiteTurns(float current, float side, float[] turns)
		{
			float toward = ((current < 0f) ? -side : side);
			int count = AddKiteTurn(turns, 0, current);
			count = AddKiteTurn(turns, count, 0f);
			count = AddKiteTurn(turns, count, toward);
			return(AddKiteTurn(turns, count, -toward));
		}

		/// <summary>
		/// Adds a turn to the turns a viking backing away tries (see KiteTurns), unless it's there already
		/// </summary>
		/// <param name="turns">The turns so far</param>
		/// <param name="count">How many there are</param>
		/// <param name="turn">The turn, in degrees</param>
		/// <returns>How many there are now</returns>
		private static int AddKiteTurn(float[] turns, int count, float turn)
		{
			if (System.Array.IndexOf(turns, turn, 0, count) >= 0)
			{
				return(count);
			}
			turns[count] = turn;
			return(count + 1);
		}

		/// <summary>
		/// Writes that the viking backing away from a monster found the way it was going blocked, and whether it turns or
		/// is cornered and stands and fights, counted
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <param name="blocked">Where the way it was going led, KiteStep on</param>
		/// <param name="turn">The turn it takes, in degrees, or NaN when it's cornered</param>
		private void LogKiteWay(Character monster, Vector3 blocked, float turn)
		{
			bool cornered = float.IsNaN(turn);
			string where = (CityMoat.OverMoat(blocked) ? "over the city's moat" : "off the ground it walks on");
			string what = (cornered ? ", and every other way back blocked too - so it's cornered and stands and fights it" : " - so it " + ((turn == 0f) ? "backs straight away" : "turns " + Mathf.Abs(turn).ToString("F0") + " degrees to its " + ((turn > 0f) ? "right" : "left")));
			Plugin.Log.LogInfo("Kite: " + LogName() + " backing away from " + TestLog.Name(monster) + " finds its way back, to " + Coords.Of(blocked) + ", leading " + where + what + " - " + LogDoing());
			TestLog.Count("Kiting ways blocked, by what the viking did", (cornered ? "cornered, stood and fought" : "turned"));
		}
	}
}
