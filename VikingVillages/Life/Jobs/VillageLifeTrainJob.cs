using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Training on one of the village's training dummies (see TrainJob and VillageTraining)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How likely training is when the viking picks what to do with no work to do (see the other day jobs' weights),
		/// how long it trains, and how long before it trains again, in seconds
		/// </summary>
		internal const float TrainWeight = 15f;
		private const float TrainSeconds = 180f;
		private const float TrainRest = 600f;

		/// <summary>
		/// How far in front of the dummy the viking stands to train hand to hand, how near that spot it starts, how far
		/// from the dummy it can be and still swing at it, in meters, how near the spot walking gets it before it steps
		/// straight onto it, in meters, how long it steps toward the spot before it starts from where it is, in seconds,
		/// how much farther than where it got to it can be knocked before it walks back, in meters, and the least and
		/// most it waits between one swing ending and the next, in seconds
		/// </summary>
		internal const float TrainStand = 1.5f;
		private const float TrainFront = 0.6f;
		private const float TrainReach = 2.5f;
		private const float TrainStepIn = 2.5f;
		private const float TrainCloseIn = 3f;
		private const float TrainKnockSlack = 1f;
		private const float SwingGapMin = 0.4f;
		private const float SwingGapMax = 1.5f;

		/// <summary>
		/// Training its archery - how far from the dummy the viking stands at most (see FindBowStand), how far from that
		/// spot it can be knocked before it walks back, how high above its feet its shot is checked from for walls, how far
		/// above or below the dummy's feet its ground is looked for, in meters, how often it shoots, in seconds, and how
		/// many wooden arrows it gets to train with first, from the chests or crafting them - enough for a whole session
		/// </summary>
		internal const float TrainBowStand = 8f;
		private const float TrainBowSlack = 3f;
		private const float TrainBowHeight = 1.5f;
		private const float TrainBowRise = 1f;
		private const float TrainShotInterval = 2.5f;
		internal static readonly int TrainArrows = Mathf.CeilToInt(TrainSeconds / TrainShotInterval);

		/// <summary>
		/// The training dummy the viking spars with while it trains, or null, whether it shoots at it with its bow
		/// rather than fighting it hand to hand, and the weapon or bow it trains with
		/// </summary>
		private Character sparring;
		private bool sparringBow;
		private ItemDrop.ItemData sparringWeapon;

		/// <summary>
		/// When the viking may next train, in Time.time, and whether a viking with both a bow and a melee weapon trains
		/// its archery next, so it takes turns between them
		/// </summary>
		private float trainAgainAt;
		private bool trainBowNext;

		/// <summary>
		/// When one of the viking's skills last reached a new level, in Time.time
		/// </summary>
		private float leveledAt = float.MinValue;

		/// <summary>
		/// Notes that one of the viking's skills just reached a new level, so it holds its tongue as it trains for a
		/// while (see DummyTrainingSpeech.HoldsTongue)
		/// </summary>
		public void NoteLevelUp()
		{
			leveledAt = Time.time;
		}

		/// <summary>
		/// Checks whether the viking rolls out of the way of an attack, or is about to and holds its swing for it (see
		/// VikingDodge.HoldsSwing)
		/// </summary>
		/// <param name="target">What it would swing at</param>
		/// <returns>True while it does</returns>
		private bool Rolls(Character target)
		{
			return(humanoid is LivingVikingBody body && (body.InDodge() || body.Dodge.HoldsSwing(target)));
		}

		/// <summary>
		/// Checks whether the viking holds its tongue as it trains - the skill it trains, or its Blocking or Dodge, is about
		/// to reach a new level, or one of its skills just did (see DummyTrainingSpeech.HoldsTongue)
		/// </summary>
		/// <param name="skill">The skill it trains</param>
		/// <returns>True when it does</returns>
		private bool TrainingHushed(Skills.SkillType skill)
		{
			float progress = Mathf.Max(SkillProgress(skill), Mathf.Max(SkillProgress(Skills.SkillType.Blocking), SkillProgress(Skills.SkillType.Dodge)));
			return(DummyTrainingSpeech.HoldsTongue(progress, Time.time - leveledAt));
		}

		/// <summary>
		/// Works out how far a skill of the viking's has come toward its next level
		/// </summary>
		/// <param name="skill">The skill</param>
		/// <returns>The share, from 0 to 1 - 0 for one at its top level, or a viking with no skills yet</returns>
		private float SkillProgress(Skills.SkillType skill)
		{
			float level = ((viking != null && skill != Skills.SkillType.None) ? viking.ExactSkillLevel(skill) : -1f);
			return((level < 0f || level >= 100f) ? 0f : level - Mathf.Floor(level));
		}

		/// <summary>
		/// Has the viking say a line as it trains now and then, unless it holds its tongue (see TrainingHushed)
		/// </summary>
		/// <param name="lines">The lines (see DummyTrainingSpeech)</param>
		/// <param name="skill">The skill it trains</param>
		private void TrainingTalk(string[] lines, Skills.SkillType skill)
		{
			if (TrainingHushed(skill))
			{
				return;
			}
			string line = DummyTrainingSpeech.Talk(lines);
			if (line != null)
			{
				VikingSpeech.Say(humanoid, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
		}

		/// <summary>
		/// Picks what the viking says to a player who talks to it as it trains, unless it holds its tongue (see
		/// TrainingHushed)
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when it isn't training or says something else</returns>
		private string TrainingAnswer(string player)
		{
			if (!(job is TrainJob training) || TrainingHushed(training.Skill()))
			{
				return(null);
			}
			return(DummyTrainingSpeech.Answer(player, training.Skill()));
		}

		/// <summary>
		/// Gets the training dummy the viking spars with, which it wields its melee weapon or bow against and blocks the
		/// blows of (see VikingCore.SparringWeapon)
		/// </summary>
		/// <returns>The dummy, or null while it isn't training</returns>
		public Character SparringPartner()
		{
			return((sparring != null && !sparring.IsDead()) ? sparring : null);
		}

		/// <summary>
		/// Checks whether the viking is shooting at a training dummy with its bow, training its archery
		/// </summary>
		/// <returns>True while it is</returns>
		public bool SparringWithBow()
		{
			return(sparringBow && SparringPartner() != null);
		}

		/// <summary>
		/// Gets the weapon or bow the viking trains with, which it keeps to all session (see TrainJob)
		/// </summary>
		/// <returns>The weapon, or null while it isn't training</returns>
		public ItemDrop.ItemData SparringWeapon()
		{
			return(sparringWeapon);
		}

		/// <summary>
		/// Checks whether a weapon is fit to train with by its wear - its next swing doesn't take it under its reserve
		/// (see RepairsBeforeSwing), and it hasn't worn below GearWornShare while a station can repair it, which comes
		/// first. One no station can repair is trained with down to its reserve, and then not until it's repaired
		/// </summary>
		/// <param name="spent">Whether its next swing would take it under its reserve</param>
		/// <param name="share">The share of its durability left (see DurabilityShare)</param>
		/// <param name="repairable">Whether a station can repair it</param>
		/// <returns>True when it is</returns>
		internal static bool FitToTrain(bool spent, float share, bool repairable)
		{
			return(!spent && (share >= GearWornShare || !repairable));
		}

		/// <summary>
		/// Checks whether one of the viking's weapons is fit to train with (see FitToTrain above), looking for a station
		/// only once it has worn below GearWornShare
		/// </summary>
		/// <param name="weapon">The weapon</param>
		/// <returns>True when it is</returns>
		private bool FitToTrain(ItemDrop.ItemData weapon)
		{
			float share = (weapon.m_shared.m_useDurability ? DurabilityShare(weapon.m_durability, weapon.GetMaxDurability()) : 1f);
			return(FitToTrain(RepairsBeforeSwing(weapon), share, share < GearWornShare && FindRepairStation(weapon) != null));
		}

		/// <summary>
		/// Finds the weapon the viking would train with - the best fit for it (see FitToTrain)
		/// </summary>
		/// <param name="bow">Whether it trains its archery rather than hand to hand</param>
		/// <param name="dummy">The dummy it trains on, or null before it has one</param>
		/// <returns>The weapon, or null when it has none fit to train with</returns>
		private ItemDrop.ItemData TrainingWeapon(bool bow, Character dummy)
		{
			if (viking == null)
			{
				return(null);
			}
			return(bow ? viking.TrainingBow(FitToTrain) : viking.TrainingMelee(dummy, FitToTrain));
		}

		/// <summary>
		/// Checks whether the viking has anything fit to train with on a training dummy - a melee weapon, or a bow with
		/// arrows to be had for it (see HasArrowsToTrain)
		/// </summary>
		/// <returns>True when it has</returns>
		private bool HasTrainingWeapon()
		{
			return(TrainingWeapon(false, null) != null || (TrainingWeapon(true, null) != null && HasArrowsToTrain()));
		}

		/// <summary>
		/// Checks whether the viking can get wooden arrows to train its archery with - its own, those in the chests, which
		/// a city's Smith keeps stocked (see PlanPracticeArrows), or outside a city, a batch it crafts at a station with
		/// wood the village can spare
		/// </summary>
		/// <returns>True when it can</returns>
		private bool HasArrowsToTrain()
		{
			if (TrainingArrows() > 0 || FindTrainingArrowChest() != null)
			{
				return(true);
			}
			ArrowPlan plan = (village.IsCity() ? null : TrainingArrowPlan());
			return(plan != null && WantsTrainingArrows(plan.Wood));
		}

		/// <summary>
		/// Checks whether the viking crafts another batch of wooden arrows to train with - it has fewer than TrainArrows
		/// and the village can spare the wood (see WoodRules.Spares)
		/// </summary>
		/// <param name="wood">The wood a batch takes</param>
		/// <returns>True when it does</returns>
		private bool WantsTrainingArrows(int wood)
		{
			return(TrainingArrows() < TrainArrows && WoodRules.Spares(VillageWood(), wood));
		}

		/// <summary>
		/// Finds one of the village's training dummies for a PC viking to train on in its free time - when it isn't a
		/// peaceful NPC viking or a visitor, isn't wounded, has a melee weapon or a bow fit to train with (see
		/// HasTrainingWeapon), hasn't trained in the last TrainRest seconds and no other viking of the village is training
		/// on the dummy (see FreeDummy). When none of the dummies has anywhere it could train at (see TrainableDummies), it
		/// waits TrainRest before it looks again
		/// </summary>
		/// <returns>The dummy, or null when it doesn't train now</returns>
		private VillageTraining.Stand? FindTrainingDummy()
		{
			if (Peaceful() || IsDvergr() || IsTraveler() || Wounded() || Time.time < trainAgainAt || !HasTrainingWeapon())
			{
				return(null);
			}
			List<VillageTraining.Stand> standing = VillageTraining.Standing(village);
			List<VillageTraining.Stand> trainable = TrainableDummies(standing);
			if (standing.Count > 0 && trainable.Count == 0)
			{
				trainAgainAt = Time.time + TrainRest;
				TestLog.Count("Training put off", "only a bow, and no clear spot to shoot from at any dummy");
				return(null);
			}
			return(FreeDummy(trainable));
		}

		/// <summary>
		/// Picks out the training dummies the viking can train on with the weapons it has fit for it - all of them with a
		/// melee weapon, or with only a bow, those with a clear spot to shoot from (see FindBowStand)
		/// </summary>
		/// <param name="standing">The village's dummies standing</param>
		/// <returns>The dummies it can train on</returns>
		private List<VillageTraining.Stand> TrainableDummies(List<VillageTraining.Stand> standing)
		{
			if (TrainingWeapon(false, null) != null)
			{
				return(standing);
			}
			return(standing.FindAll((VillageTraining.Stand stand) => FindBowStand(stand, out Vector3 _)));
		}

		/// <summary>
		/// Finds where the viking stands to shoot at a training dummy - as far from it as it has a clear shot, up to
		/// TrainBowStand and no nearer than ShotRules.SpotMinRange (see TrainingSpots.FarthestClear), out the way the dummy
		/// was put up facing, or else the way it faces now, since it turns as it spars
		/// </summary>
		/// <param name="target">The dummy, with the spot it was put up at</param>
		/// <param name="stand">Set to the spot, on the ground, or to where the dummy stands when there's none</param>
		/// <returns>False when there's no clear spot far enough from it</returns>
		private static bool FindBowStand(VillageTraining.Stand target, out Vector3 stand)
		{
			Vector3 at = target.Dummy.transform.position;
			Vector3 center = target.Dummy.GetCenterPoint();
			Vector3 facing = target.Dummy.transform.forward;
			facing.y = 0f;
			List<Vector3> ways = new List<Vector3> { CityPlan.Yaw(target.Spot.Yaw) * Vector3.forward, facing.normalized };
			Vector3 ground = at;
			float distance = TrainingSpots.FarthestClear(ways, TrainBowStand, ShotRules.SpotMinRange, (Vector3 way, float along) =>
			{
				ground = at + way * along;
				ground.y = JumpArc.GroundUnder(ground, at.y + TrainBowRise, TrainBowRise * 2f, out Collider under);
				return(under != null && RoomToStand(ground) && !SolidInTheWay(ground + Vector3.up * TrainBowHeight, center, target.Dummy));
			});
			stand = ((distance > 0f) ? ground : at);
			return(distance > 0f);
		}

		/// <summary>
		/// Checks whether an archer's body has room at a spot, clear of walls and furniture
		/// </summary>
		/// <param name="ground">The spot, on the ground</param>
		/// <returns>True when it has</returns>
		private static bool RoomToStand(Vector3 ground)
		{
			return(!Physics.CheckCapsule(ground + Vector3.up * (JumpArc.StepClearance + JumpArc.BodyRadius), ground + Vector3.up * (JumpArc.BodyHeight - JumpArc.BodyRadius), JumpArc.BodyRadius, JumpArc.SolidMask(), QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Checks whether a wall, another training dummy or anything else solid an arrow would hit stands between an
		/// archer's spot and its dummy - players, vikings and creatures aside, since they move on (see TrainingShotBlocked)
		/// </summary>
		/// <param name="from">Where it's shot from</param>
		/// <param name="to">The dummy's middle</param>
		/// <param name="dummy">The dummy, which the look stops short of</param>
		/// <returns>True when something does</returns>
		private static bool SolidInTheWay(Vector3 from, Vector3 to, Character dummy)
		{
			Vector3 line = to - from;
			float length = line.magnitude;
			int count = Physics.SphereCastNonAlloc(from, JumpArc.BodyRadius, line / length, shotHits, Mathf.Max(0f, length - dummy.GetRadius() - JumpArc.BodyRadius), ShotMask(), QueryTriggerInteraction.Ignore);
			for (int i = 0; i < count; i++)
			{
				Character hit = shotHits[i].collider.GetComponentInParent<Character>();
				if (hit == null || (hit != dummy && VillageTraining.IsDummy(hit)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Picks the training dummy the viking trains on among those no other viking of the village trains on, on any
		/// client (see TrainingSpots.Pick)
		/// </summary>
		/// <param name="standing">The village's dummies standing</param>
		/// <returns>The dummy, or null when none is free</returns>
		private VillageTraining.Stand? FreeDummy(List<VillageTraining.Stand> standing)
		{
			if (standing.Count == 0)
			{
				return(null);
			}
			List<Vector3> taken = new List<Vector3>();
			long now = NetTime.Now();
			foreach (Character other in village.Vikings())
			{
				if (other != humanoid && other.m_nview != null && other.m_nview.IsValid() && other.m_nview.GetZDO().GetLong(TrainingKey) > now)
				{
					taken.Add(other.m_nview.GetZDO().GetVec3(TrainingSpotKey, Vector3.zero));
				}
			}
			int free = TrainingSpots.Pick(standing.ConvertAll((VillageTraining.Stand stand) => stand.Spot.Position), taken, transform.position);
			return((free >= 0) ? standing[free] : (VillageTraining.Stand?)null);
		}

		/// <summary>
		/// Checks whether a player or viking stands in the way of the viking's shot at its training dummy in a city, where
		/// others walk by to the dummies beside it (see TrainingSpots.InTheWay)
		/// </summary>
		/// <param name="dummy">The dummy</param>
		/// <returns>True when one does</returns>
		private bool TrainingShotBlocked(Character dummy)
		{
			return(village.IsCity() && Character.GetAllCharacters().Exists((Character other) => other != humanoid && !other.IsDead() && (other.IsPlayer() || VikingCore.IsLivingViking(other)) && TrainingSpots.InTheWay(transform.position, dummy.transform.position, other.transform.position)));
		}

		/// <summary>
		/// Counts the wooden arrows the viking has of its own, which it trains its archery with
		/// </summary>
		/// <returns>How many</returns>
		internal int TrainingArrows()
		{
			int count = 0;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (IsTrainingArrow(item))
				{
					count += item.m_stack;
				}
			}
			return(count);
		}

		/// <summary>
		/// Finds a stack of the viking's own wooden arrows, to ready as it trains its archery
		/// </summary>
		/// <returns>The stack, or null when it has none</returns>
		private ItemDrop.ItemData TrainingArrowStack()
		{
			return(humanoid.GetInventory().GetAllItems().Find(IsTrainingArrow));
		}

		/// <summary>
		/// Checks whether an item is one of the viking's own wooden arrows - not carried for a chest or held for show
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsTrainingArrow(ItemDrop.ItemData item)
		{
			return(item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == ArrowPrefab && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item));
		}

		/// <summary>
		/// Finds the chest the viking takes wooden arrows from next (see NearestArrowChest), among those it hasn't given up
		/// on
		/// </summary>
		/// <returns>The chest, or null when there's none</returns>
		private Container FindTrainingArrowChest()
		{
			return(NearestArrowChest(UsableChests().FindAll((Container chest) => chest.GetInventory().GetAllItems().Exists(IsStoredTrainingArrow))));
		}

		/// <summary>
		/// Checks whether an item in a chest is wooden arrows
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsStoredTrainingArrow(ItemDrop.ItemData item)
		{
			return(item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == ArrowPrefab);
		}

		/// <summary>
		/// Takes wooden arrows from a chest the viking has reached as its own, as many as it's short of and has room for
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="wanted">How many it's short of</param>
		/// <returns>How many it took</returns>
		private int TakeTrainingArrows(Container chest, int wanted)
		{
			if (wanted <= 0 || !OpenChest(chest))
			{
				return(0);
			}
			Inventory own = humanoid.GetInventory();
			Inventory store = chest.GetInventory();
			int taken = 0;
			foreach (ItemDrop.ItemData item in store.m_inventory.FindAll(IsStoredTrainingArrow))
			{
				if (taken >= wanted)
				{
					break;
				}
				int count = Mathf.Min(item.m_stack, wanted - taken);
				ItemDrop.ItemData copy = item.Clone();
				copy.m_stack = count;
				copy.m_equipped = false;
				copy.m_customData.Remove(VikingItems.CarryKey);
				if (!own.CanAddItem(copy) || !own.AddItem(copy))
				{
					break;
				}
				store.RemoveItem(item, count);
				taken += count;
			}
			if (taken > 0)
			{
				own.Changed();
				Plugin.Log.LogInfo("Training: " + LogName() + " took " + taken + " wooden arrows from a chest to train with");
			}
			return(taken);
		}

		/// <summary>
		/// Checks whether the viking would rather shoot wooden arrows than any other it has - it has no arrows of its own
		/// for its bow that hit harder
		/// </summary>
		/// <returns>True when it would</returns>
		private bool PrefersTrainingArrows()
		{
			string ammoType = BowAmmo();
			ItemDrop.ItemData wooden = ItemOf(ArrowPrefab);
			if (ammoType == null || wooden == null)
			{
				return(true);
			}
			float woodDamage = AmmoDamage(wooden);
			return(!humanoid.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => IsAmmoOf(item, ammoType) && !IsTrainingArrow(item) && !VikingItems.IsCarried(item) && AmmoDamage(item) > woodDamage));
		}

		/// <summary>
		/// Puts the viking's wooden arrows left over from training away, carrying them to a chest as loot for the next
		/// archer to train with, unless it would rather shoot them than any other it has (see PrefersTrainingArrows)
		/// </summary>
		private void StoreTrainingArrows()
		{
			if (PrefersTrainingArrows())
			{
				return;
			}
			int stored = 0;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems().FindAll(IsTrainingArrow))
			{
				if (humanoid.GetAmmoItem() == item)
				{
					humanoid.UnequipItem(item, false);
				}
				item.m_customData[VikingItems.CarryKey] = CarryLoot;
				stored += item.m_stack;
			}
			if (stored > 0)
			{
				humanoid.GetInventory().Changed();
				ReadyBestArrows();
				Plugin.Log.LogInfo("Training: " + LogName() + " puts away " + stored + " wooden arrows left over from training");
			}
		}

		/// <summary>
		/// Works out how the viking crafts wooden arrows to train with - at the station their recipe takes, when the
		/// village has one of its level, for the recipe's wood
		/// </summary>
		/// <returns>The plan, or null when the village has no station for them</returns>
		private ArrowPlan TrainingArrowPlan()
		{
			ItemDrop.ItemData arrow = ItemOf(ArrowPrefab);
			Recipe recipe = ((arrow != null && ObjectDB.instance != null) ? ObjectDB.instance.GetRecipe(arrow) : null);
			if (recipe == null || recipe.m_craftingStation == null)
			{
				return(null);
			}
			CraftingStation station = FindStation(recipe.m_craftingStation.gameObject.name.GetStableHashCode());
			if (station == null || station.GetLevel() < recipe.m_minStationLevel)
			{
				return(null);
			}
			ArrowRecipe(out int batch, out int wood);
			return(new ArrowPlan { Prefab = ArrowPrefab, Batch = batch, Wood = wood, Station = station, Damage = AmmoDamage(arrow), Training = true });
		}

		/// <summary>
		/// Training on one of the village's training dummies, in turns between hand to hand and archery for a viking with
		/// both a melee weapon and a bow:
		/// - Hand to hand, it walks to the spot TrainStand in front of the dummy and spars with it for TrainSeconds with
		///   the melee weapon it would fight it with, swinging whenever it's within TrainReach and its last swing is done,
		///   and raising its shield against the dummy's blows
		/// - Training its archery, it first gets TrainArrows wooden arrows, enough for the whole session - those in the
		///   village's chests, then outside a city, crafting the rest at the workbench the way it crafts any arrows, while
		///   the village can spare the wood (see WantsTrainingArrows) - then stands up to TrainBowStand from the dummy, as
		///   far as no wall is in the way (see FindBowStand), and shoots only wooden arrows at it, every TrainShotInterval,
		///   holding its fire in a city while someone is in the way, until the time's up or they run out. Those left over it
		///   puts away for the next archer, unless it has no better arrows. With no clear spot to shoot from, or no arrows
		///   to be had, it trains hand to hand instead
		/// It keeps to the one weapon all session, one fit to train with (see FitToTrain), and stops before a swing or shot
		/// that would take it under its reserve (see SparesWeapon). Each hit raises the weapon's skill and each block its
		/// Blocking. Knocked from its spot, it walks back in front of the dummy, or to its spot to shoot from, or as near
		/// as it gets in TrainCloseIn (see Approach). One viking trains on each dummy at a time, keeping it until it's done,
		/// by day, stopping at dusk - or in a city, which is lit through the night (see DayOver), once its schedule has it in
		/// bed or on watch (see CitySchedule.EndsTraining) - once it's wounded or when the dummy is gone
		/// </summary>
		private class TrainJob : Job
		{
			private readonly Character dummy;
			private readonly Vector3 spot;
			private readonly bool both;
			private readonly bool bow;
			private readonly Vector3 bowStand;
			private ItemDrop.ItemData weapon;
			private ArrowJob craft;
			private bool crafted;
			private Container arrowChest;
			private float takeAt = -1f;
			private bool chestsDone;
			private float until = -1f;
			private float closingSince = -1f;
			private float closingFrom;
			private float holdReach = TrainReach;
			private float nextSwing;
			private float nextRenew;
			private float nextTalk;

			/// <summary>
			/// How many swings or shots it tried and how many started, its Dodge skill's level as it started sparring, and
			/// why it stopped, for the log - and why in fewer words for the test log's totals, or null when it's the same
			/// </summary>
			private int tried;
			private int swung;
			private float dodgeBefore;
			private string stopped;
			private string stoppedKind;

			/// <summary>
			/// Makes the job, training archery when the viking has only a bow fit to train with, or its turn has come round
			/// with both - from a spot settled here for the whole session (see FindBowStand), or hand to hand when no spot
			/// is clear or it has no arrows to train with (see HasArrowsToTrain), its bow's turn waiting
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The dummy it trains on</param>
			public TrainJob(VillageLife owner, VillageTraining.Stand target) : base(owner)
			{
				dummy = target.Dummy;
				spot = target.Spot.Position;
				bool bowFit = (owner.TrainingWeapon(true, dummy) != null);
				bool hasBow = (bowFit && owner.HasArrowsToTrain());
				bool hasMelee = (owner.TrainingWeapon(false, dummy) != null);
				if (bowFit && !hasBow && hasMelee && owner.trainBowNext)
				{
					TestLog.Count("Spots to train archery from", "no wooden arrows to be had, so hand to hand");
				}
				both = (hasBow && hasMelee);
				bool archery = (hasBow && (!hasMelee || owner.trainBowNext));
				bow = (archery && FindBowStand(target, out bowStand));
				if (!archery)
				{
					return;
				}
				string clear = (bow ? Utils.DistanceXZ(bowStand, dummy.transform.position).ToString("F1") + "m from the dummy" : "none clear, so hand to hand");
				TestLog.Count("Spots to train archery from", clear);
				if (!bow)
				{
					Plugin.Log.LogInfo("Training: " + owner.LogName() + " has no clear spot to shoot from within " + TrainBowStand.ToString("F0") + "m of the dummy at " + Coords.Of(dummy.transform.position, "F1") + ", so it trains hand to hand");
				}
			}

			/// <summary>
			/// Notes that the viking is training and on which dummy, so no other viking of the village takes it
			/// </summary>
			public override void Begin()
			{
				if (life.nview != null && life.nview.IsValid() && life.nview.IsOwner())
				{
					life.nview.GetZDO().Set(TrainingSpotKey, spot);
				}
				life.SetDoing(TrainingKey, true);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				if (craft != null)
				{
					return("Train with a bow, getting wooden arrows (" + life.TrainingArrows() + " of " + TrainArrows + ")");
				}
				string left = ((until >= 0f) ? ", " + Mathf.Max(0f, until - Time.time).ToString("F0") + "s left" : "");
				return("Train " + (bow ? "with a bow" : "hand to hand") + " on the dummy at " + ((dummy != null) ? Coords.Of(dummy.transform.position) : "nowhere") + left);
			}

			/// <summary>
			/// Crafts wooden arrows first when it trains its archery and has too few, walks to its spot in front of the
			/// dummy, then spars with it until the time's up
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done, or it stops</returns>
			public override bool Tick(float dt)
			{
				if (dummy == null || dummy.IsDead())
				{
					return(Stop("the dummy is gone"));
				}
				if (life.DayOver())
				{
					return(Stop("it's dusk"));
				}
				CitySchedule.Activity? activity = life.CityActivity();
				if (CitySchedule.EndsTraining(activity, CityProfessions.Of(life.nview.GetZDO()) == CityProfessions.Profession.Watch))
				{
					string due = ((activity == CitySchedule.Activity.Sleep) ? "bed" : "its watch");
					TestLog.Count("Training ended by a city's schedule, by what it's time for", due + ((until >= 0f) ? ", sparring" : ", before it got to the dummy"));
					// Getting arrows can take up all its free time, so a turn with the bow that ran out before it shot counts as
					// taken, or it would never train hand to hand
					if (bow && until < 0f)
					{
						life.trainBowNext = false;
					}
					return(Stop("it's time for " + due));
				}
				if (life.Wounded())
				{
					return(Stop("it's wounded"));
				}
				if (Time.time >= nextRenew)
				{
					life.SetDoing(TrainingKey, true);
					nextRenew = Time.time + ClaimRenew;
				}
				if (bow && until < 0f && !crafted && !CraftArrows(dt, out bool gaveUp))
				{
					// A turn with the bow given up for want of arrows counts as taken, so it trains hand to hand next
					if (gaveUp)
					{
						life.trainBowNext = false;
					}
					return(gaveUp);
				}
				if (!HasWeapon())
				{
					return(Stop("it has no " + (bow ? "bow" : "melee weapon") + " fit to train with"));
				}
				// Hand to hand, the viking spars from in front of the dummy, where its blows land
				Vector3 at = dummy.transform.position;
				Vector3 front = (bow ? bowStand : at + dummy.transform.forward * TrainStand);
				bool away = ((until < 0f) || (bow ? Utils.DistanceXZ(bowStand, life.transform.position) > TrainBowSlack : Utils.DistanceXZ(at, life.transform.position) > holdReach));
				if (away && !Approach(dt, front, at))
				{
					return(life.moveFailed && Stop("it couldn't get in front of the dummy"));
				}
				if (until < 0f)
				{
					Start(at);
				}
				if (Time.time >= until)
				{
					TestLog.Count("Work done", "training sessions");
					return(Stop("its time was up"));
				}
				life.mover = "sparring with the training dummy";
				life.ai.StopMoving();
				life.Face(at);
				if (Time.time >= nextTalk)
				{
					nextTalk = Time.time + Random.Range(DummyTrainingSpeech.TalkGapMin, DummyTrainingSpeech.TalkGapMax);
					life.TrainingTalk((bow ? DummyTrainingSpeech.ShootLines : DummyTrainingSpeech.SparLines), Skill());
				}
				return(bow ? Shoot() : Swing());
			}

			/// <summary>
			/// Gets the skill the viking trains - Bows with its bow, or else the skill of the weapon in its hand
			/// </summary>
			/// <returns>The skill, or None with nothing in its hand yet</returns>
			public Skills.SkillType Skill()
			{
				if (bow)
				{
					return(Skills.SkillType.Bows);
				}
				ItemDrop.ItemData weapon = life.humanoid.GetCurrentWeapon();
				return((weapon != null) ? weapon.m_shared.m_skillType : Skills.SkillType.None);
			}

			/// <summary>
			/// Gets the wooden arrows the viking trains with until it has TrainArrows of them - first those in the
			/// village's chests, nearest chest first, then outside a city, crafting the rest at their station, the way it
			/// crafts any arrows (see ArrowJob). In a city, with no station, or with crafting that ends short of TrainArrows,
			/// as when the village can't spare more wood or it can't get to the workbench, it trains with the arrows it has
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="gaveUp">Set to true when it gives up training for want of arrows</param>
			/// <returns>True once it has enough arrows, or has some and crafted all it could</returns>
			private bool CraftArrows(float dt, out bool gaveUp)
			{
				gaveUp = false;
				if (craft == null)
				{
					if (life.TrainingArrows() >= TrainArrows)
					{
						crafted = true;
						return(true);
					}
					if (!chestsDone && !FetchArrows(dt))
					{
						return(false);
					}
					if (life.TrainingArrows() >= TrainArrows)
					{
						crafted = true;
						return(true);
					}
					bool city = life.village.IsCity();
					ArrowPlan plan = (city ? null : life.TrainingArrowPlan());
					if (plan == null || !life.WantsTrainingArrows(plan.Wood))
					{
						if (life.TrainingArrows() > 0)
						{
							crafted = true;
							return(true);
						}
						string without = ((plan != null) ? "the village can't spare the wood for wooden arrows" : "the village has no workbench to craft wooden arrows at");
						gaveUp = Stop(city ? "no chest holds wooden arrows it could take" : without);
						return(false);
					}
					craft = new ArrowJob(life, plan);
					craft.Begin();
					life.TrainingTalk(DummyTrainingSpeech.CraftLines, Skills.SkillType.Bows);
				}
				if (!craft.Tick(dt))
				{
					return(false);
				}
				craft.End();
				craft = null;
				crafted = true;
				// A walk to the workbench given up ends with the crafting, so the walk to the dummy is judged on its own
				bool unreached = life.moveFailed;
				life.moveFailed = false;
				if (life.TrainingArrows() <= 0)
				{
					gaveUp = Stop(unreached ? "it couldn't get to the workbench" : "it couldn't craft wooden arrows");
					return(false);
				}
				return(true);
			}

			/// <summary>
			/// Walks to the nearest of the village's chests with wooden arrows in it and takes as many as the viking is
			/// short of, then the next, until it has enough or no chest holds any - leaving a chest it can't get to
			/// alone for a while
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done with the chests</returns>
			private bool FetchArrows(float dt)
			{
				if (arrowChest == null || !life.Usable(arrowChest))
				{
					arrowChest = life.FindTrainingArrowChest();
					takeAt = -1f;
					if (arrowChest == null)
					{
						chestsDone = true;
						return(true);
					}
				}
				if (!life.AtChest(arrowChest))
				{
					life.mover = "getting wooden arrows to train with";
					life.GoToChest(dt, arrowChest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(arrowChest.m_nview);
						arrowChest = null;
					}
					return(false);
				}
				if (takeAt < 0f)
				{
					life.Face(arrowChest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(arrowChest);
					takeAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < takeAt)
				{
					return(false);
				}
				// A chest it took none from - no room to carry them, say - is left alone for a while
				if (life.TakeTrainingArrows(arrowChest, TrainArrows - life.TrainingArrows()) <= 0)
				{
					life.Avoid(arrowChest.m_nview);
				}
				arrowChest = null;
				takeAt = -1f;
				return(life.TrainingArrows() >= TrainArrows);
			}

			/// <summary>
			/// Checks whether the viking still has the weapon it trains with, picking one when it hasn't yet or the one it
			/// had is gone, like one given up for a better one from a player
			/// </summary>
			/// <returns>False when it has none fit to train with</returns>
			private bool HasWeapon()
			{
				if (weapon != null && life.humanoid.GetInventory().ContainsItem(weapon))
				{
					return(true);
				}
				weapon = life.TrainingWeapon(bow, dummy);
				life.sparringWeapon = weapon;
				if (weapon != null && until >= 0f)
				{
					life.viking.EquipWeapon();
				}
				return(weapon != null);
			}

			/// <summary>
			/// Stops training when the next swing or shot would take the weapon under its reserve (see RepairsBeforeSwing),
			/// so it never breaks on the dummy, whether its swings or its blocks wore it down. The viking repairs it next
			/// when a station can (see FindGearWork)
			/// </summary>
			/// <returns>True when it stops</returns>
			private bool SparesWeapon()
			{
				if (!RepairsBeforeSwing(weapon))
				{
					return(false);
				}
				bool repairable = (life.FindRepairStation(weapon) != null);
				TestLog.Count("Training sessions cut short to spare a worn weapon, by whether a station can repair it", (repairable ? "one can" : "none can"));
				string why = ((!repairable && (TestLog.On || Player.m_debugMode)) ? " - " + life.RepairMissWhy(weapon) : "");
				stoppedKind = "its weapon was worn down";
				return(Stop("its " + Localization.instance.Localize(weapon.m_shared.m_name) + " is worn down to " + Mathf.RoundToInt(DurabilityShare(weapon.m_durability, weapon.GetMaxDurability()) * 100f) + "%" + why));
			}

			/// <summary>
			/// Starts sparring - noting the dummy as the one it spars with, so it draws the weapon or bow it trains with
			/// </summary>
			/// <param name="at">Where the dummy stands</param>
			private void Start(Vector3 at)
			{
				until = Time.time + TrainSeconds;
				nextSwing = Time.time + SwingGapMax;
				nextTalk = Time.time + Random.Range(DummyTrainingSpeech.TalkGapMin / 2f, DummyTrainingSpeech.TalkGapMax);
				life.sparring = dummy;
				life.sparringBow = bow;
				dodgeBefore = DodgeLevel();
				if (bow)
				{
					VillageTraining.NoteArcher(life.humanoid, true);
					ReadyArrows();
				}
				if (life.viking != null)
				{
					life.viking.EquipWeapon();
				}
				Plugin.Log.LogInfo("Training: " + life.LogName() + " starts sparring with the dummy at " + Coords.Of(at, "F1") + ", " + Utils.DistanceXZ(at, life.transform.position).ToString("F1") + "m from it, wielding " + Wielding() + (bow ? " with " + life.TrainingArrows() + " wooden arrows" : ""));
			}

			/// <summary>
			/// Swings at the dummy whenever its last swing is done and not still waiting to begin, it isn't blocking or rolling
			/// and SwingGapMin to SwingGapMax has passed, noting each swing as the job's work (see Job.WorkedAt)
			/// </summary>
			/// <returns>True once its weapon is too worn for another swing (see SparesWeapon)</returns>
			private bool Swing()
			{
				life.ai.LookAt(dummy.GetCenterPoint());
				bool awaits = (life.humanoid is LivingVikingBody body && body.AwaitsSwing());
				if (Time.time >= nextSwing && !life.humanoid.InAttack() && !awaits && !life.viking.HoldsSwing(dummy) && !life.Rolls(dummy))
				{
					if (SparesWeapon())
					{
						return(true);
					}
					tried++;
					if (life.humanoid.StartAttack(dummy, false))
					{
						swung++;
						// Each swing is the job's work, so sparring from one spot all session isn't taken for being stuck
						Worked();
						nextSwing = Time.time + Random.Range(SwingGapMin, SwingGapMax);
					}
				}
				return(false);
			}

			/// <summary>
			/// Shoots a wooden arrow at the dummy every TrainShotInterval, aiming over it for the arrow's drop, noting each
			/// shot as the job's work (see Job.WorkedAt) - and waiting for one while someone is in the way too
			/// </summary>
			/// <returns>True once its wooden arrows have run out, or its bow is too worn for another shot (see
			/// SparesWeapon)</returns>
			private bool Shoot()
			{
				if (!ReadyArrows())
				{
					return(Stop("its wooden arrows ran out"));
				}
				life.aimingBow = true;
				Vector3 aim = life.BirdAim(dummy.GetCenterPoint(), Vector3.zero);
				life.ai.LookAt(aim);
				if (Time.time >= nextSwing && !life.humanoid.InAttack() && !life.Rolls(dummy))
				{
					if (SparesWeapon())
					{
						return(true);
					}
					if (life.TrainingShotBlocked(dummy))
					{
						Worked();
						return(false);
					}
					tried++;
					if (life.ReadyToShoot(aim) && life.humanoid.StartAttack(null, false))
					{
						swung++;
						// Each shot is the job's work, so shooting from one spot all session isn't taken for being stuck
						Worked();
						nextSwing = Time.time + TrainShotInterval;
					}
				}
				return(false);
			}

			/// <summary>
			/// Readies the viking's wooden arrows, in place of any better ones, so they're all it shoots at the dummy
			/// </summary>
			/// <returns>False when it has none left</returns>
			private bool ReadyArrows()
			{
				ItemDrop.ItemData arrows = life.TrainingArrowStack();
				if (arrows == null)
				{
					return(false);
				}
				if (life.humanoid.GetAmmoItem() != arrows)
				{
					life.humanoid.EquipItem(arrows, false);
				}
				return(true);
			}

			/// <summary>
			/// Notes why the viking stops training, for the log
			/// </summary>
			/// <param name="why">Why</param>
			/// <returns>True, ending the job</returns>
			private bool Stop(string why)
			{
				stopped = why;
				return(true);
			}

			/// <summary>
			/// Gets the viking's Dodge skill's level, with how far it has come toward the next, for the log
			/// </summary>
			/// <returns>The level, or 0 for a viking with no skills</returns>
			private float DodgeLevel()
			{
				return((life.viking != null) ? Mathf.Max(0f, life.viking.ExactSkillLevel(Skills.SkillType.Dodge)) : 0f);
			}

			/// <summary>
			/// Names the weapon the viking holds, for the log
			/// </summary>
			/// <returns>The weapon's prefab name, or "nothing"</returns>
			private string Wielding()
			{
				ItemDrop.ItemData weapon = life.humanoid.GetCurrentWeapon();
				return((weapon != null && weapon.m_dropPrefab != null) ? weapon.m_dropPrefab.name : "nothing");
			}

			/// <summary>
			/// Walks the viking to its spot in front of the dummy - along its path until it's as near as walking gets it,
			/// then stepping straight onto the spot, within TrainFront, for up to TrainCloseIn seconds, and starting from
			/// wherever it got to then. Hand to hand, walking gets it within TrainStepIn, since the navmesh can stop short
			/// of the spot by the dummy, where a walk would get no nearer and be given up. An archer's spot lies out in
			/// the open, so walking gets it within ArriveReach. Sparring hand to hand from short of the spot, it walks
			/// back only once it's knocked TrainKnockSlack farther from the dummy than that, so it doesn't keep stepping
			/// and stopping at the edge of its reach. Once walking has got it near, its stuck and pacing checks start
			/// over, so each walk back after it's knocked away is judged on its own
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="front">The spot</param>
			/// <param name="at">Where the dummy stands</param>
			/// <returns>True once it's there</returns>
			private bool Approach(float dt, Vector3 front, Vector3 at)
			{
				float off = Utils.DistanceXZ(front, life.transform.position);
				if (off <= TrainFront)
				{
					life.ResetStuck();
					closingSince = -1f;
					holdReach = TrainReach;
					return(true);
				}
				// Walking counts as there within ArriveReach of the spot, or TrainStepIn hand to hand, farther than it
				// stands to spar - and once it's stepping onto the spot, it keeps stepping unless it's knocked well away
				float near = (bow ? ArriveReach : TrainStepIn);
				if (off > near + ((closingSince < 0f) ? 0f : TrainKnockSlack))
				{
					closingSince = -1f;
					life.mover = "walking to the training dummy";
					life.Go(dt, front, TrainFront, false);
					return(false);
				}
				// Walking has got it as near as walking gets, which Go never sees, as it isn't called this near the spot -
				// so each walk back to the dummy is a walk of its own for the stuck and pacing checks (see WalkProgress)
				life.ResetStuck();
				if (closingSince < 0f)
				{
					closingSince = Time.time;
					closingFrom = off;
				}
				if (Time.time - closingSince >= TrainCloseIn)
				{
					closingSince = -1f;
					float distance = Utils.DistanceXZ(at, life.transform.position);
					holdReach = Mathf.Max(TrainReach, distance + TrainKnockSlack);
					Humanoid body = life.humanoid;
					Plugin.Log.LogInfo("Training: " + life.LogName() + " stepped toward its spot in front of the dummy for " + TrainCloseIn.ToString("F0") + "s, from " + closingFrom.ToString("F2") + "m off it to " + off.ToString("F2") + "m, so it trains from " + distance.ToString("F2") + "m from the dummy until it's knocked past " + holdReach.ToString("F2") + "m - " + (body.InAttack() ? "in a swing" : "not swinging") + ", " + (body.IsBlocking() ? "blocking" : "not blocking") + (body.IsStaggering() ? ", staggered" : "") + (body.IsKnockedBack() ? ", knocked back" : ""));
					return(true);
				}
				life.mover = "stepping in front of the training dummy";
				life.walkedThisUpdate = true;
				life.ai.MoveTowards(front - life.transform.position, false);
				return(false);
			}

			/// <summary>
			/// Checks whether the wood it's after for its arrows lies outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(craft != null && craft.Outing());
			}

			/// <summary>
			/// Stops crafting and sparring, so the viking sheathes its weapon again and readies its best arrows, putting
			/// away its wooden ones left over when it has better (see StoreTrainingArrows), has the dummy stop sparring
			/// with it (see VillageTraining.StopSparring), lets go of the dummy for the next viking, takes the other turn
			/// next time when it has both a bow and a melee weapon - still its archery's when it trained hand to hand for want
			/// of a clear spot to shoot from - and waits TrainRest before it trains again. A session that ends before it
			/// spars leaves the turn as it is, except one with its bow ended by a city's schedule or for want of arrows (see
			/// Tick)
			/// </summary>
			public override void End()
			{
				if (craft != null)
				{
					craft.End();
					craft = null;
				}
				if (stopped == null)
				{
					stopped = ((life.stoppingFor != null) ? "it was interrupted by " + life.stoppingFor : "it was stopped for no reason it noted");
					stoppedKind = stopped;
					Character target = life.ai.m_targetCreature;
					if (target != null)
					{
						stopped += ", its target " + Utils.GetPrefabName(target.gameObject) + " " + Utils.DistanceXZ(target.transform.position, life.transform.position).ToString("F1") + "m off";
					}
				}
				if (until >= 0f)
				{
					Plugin.Log.LogInfo("Training: " + life.LogName() + " stops sparring because " + stopped + ", after " + swung + (bow ? " shots" : " swings") + " of " + tried + " tried, wielding " + Wielding() + ", Dodge " + dodgeBefore.ToString("F2") + " -> " + DodgeLevel().ToString("F2"));
					string how = (bow ? "with a bow" : "hand to hand");
					TestLog.Count("Training sessions ended, by how the Viking trained and why", how + " - " + (stoppedKind ?? stopped));
					TestLog.Count("Minutes spent sparring with a training dummy", how, (Time.time - (until - TrainSeconds)) / 60f);
					if (both)
					{
						life.trainBowNext = !bow;
					}
				}
				else
				{
					Plugin.Log.LogInfo("Training: " + life.LogName() + " stops training before it got to the dummy, because " + stopped + ", at " + Coords.Of(life.transform.position, "F1") + ((dummy != null) ? ", " + Utils.DistanceXZ(dummy.transform.position, life.transform.position).ToString("F1") + "m from the dummy" : ""));
				}
				if (bow)
				{
					VillageTraining.NoteArcher(life.humanoid, false);
					life.aimingBow = false;
				}
				// The dummy stops swinging at it the moment it's done, rather than for SparTime after its last hit
				VillageTraining.StopSparring(dummy, life.humanoid);
				life.sparring = null;
				life.sparringBow = false;
				life.sparringWeapon = null;
				life.SetDoing(TrainingKey, false);
				life.trainAgainAt = Time.time + TrainRest;
				if (bow)
				{
					life.ReadyBestArrows();
					life.StoreTrainingArrows();
				}
			}
		}
	}
}
