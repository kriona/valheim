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
		/// Training its archery - how far in front of the dummy the viking stands, how much farther or nearer it can be
		/// knocked before it walks back, in meters, how often it shoots, in seconds, and how many wooden arrows it gets
		/// to train with first, from the chests or crafting them - enough for a whole session
		/// </summary>
		internal const float TrainBowStand = 8f;
		private const float TrainBowSlack = 3f;
		private const float TrainShotInterval = 2.5f;
		internal static readonly int TrainArrows = Mathf.CeilToInt(TrainSeconds / TrainShotInterval);

		/// <summary>
		/// The training dummy the viking spars with while it trains, or null, and whether it shoots at it with its bow
		/// rather than fighting it hand to hand
		/// </summary>
		private Character sparring;
		private bool sparringBow;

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
		/// Checks whether the viking holds its tongue as it trains - the skill it trains, or its Blocking, is about to
		/// reach a new level, or one of its skills just did (see DummyTrainingSpeech.HoldsTongue)
		/// </summary>
		/// <param name="skill">The skill it trains</param>
		/// <returns>True when it does</returns>
		private bool TrainingHushed(Skills.SkillType skill)
		{
			float progress = Mathf.Max(SkillProgress(skill), SkillProgress(Skills.SkillType.Blocking));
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
		/// Finds one of the village's training dummies for a PC viking to train on in its free time - when it isn't a
		/// peaceful NPC viking or a visitor, isn't wounded, has a melee weapon or a bow to train with (see
		/// VikingCore.HasSparringWeapon), hasn't trained in the last TrainRest seconds and no other viking of the village
		/// is training on the dummy (see FreeDummy)
		/// </summary>
		/// <returns>The dummy, or null when it doesn't train now</returns>
		private VillageTraining.Stand? FindTrainingDummy()
		{
			if (Peaceful() || IsTraveler() || Wounded() || Time.time < trainAgainAt || viking == null || !viking.HasSparringWeapon())
			{
				return(null);
			}
			return(FreeDummy(VillageTraining.Standing(village)));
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
		///   village's chests, then crafting the rest at the workbench the way it crafts any arrows - then stands
		///   TrainBowStand in front of the dummy and shoots only wooden arrows at it, every TrainShotInterval, holding its
		///   fire in a city while someone is in the way, until the time's up or they run out. Those left over it puts away
		///   for the next archer, unless it has no better arrows
		/// Each hit raises the weapon's skill and each block its Blocking. Knocked from its spot, it walks back in front of
		/// the dummy, which never turns, or as near as it gets in TrainCloseIn (see Approach). One viking trains on each
		/// dummy at a time, keeping it until it's done, by day, stopping at dusk - except in a city, which is lit through
		/// the night (see DayOver) - once it's wounded or when the dummy is gone
		/// </summary>
		private class TrainJob : Job
		{
			private readonly Character dummy;
			private readonly Vector3 spot;
			private readonly bool both;
			private bool bow;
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
			/// How many swings or shots it tried and how many started, and why it stopped, for the log
			/// </summary>
			private int tried;
			private int swung;
			private string stopped;

			/// <summary>
			/// Makes the job, training archery when the viking has only a bow, or its turn has come round with both
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The dummy it trains on</param>
			public TrainJob(VillageLife owner, VillageTraining.Stand target) : base(owner)
			{
				dummy = target.Dummy;
				spot = target.Spot.Position;
				bool hasBow = (owner.viking != null && owner.viking.TrainingBow() != null);
				bool hasMelee = (owner.viking != null && owner.viking.HasMeleeWeapon());
				both = (hasBow && hasMelee);
				bow = (hasBow && (!hasMelee || owner.trainBowNext));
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
					return("Train with a bow, crafting wooden arrows (" + life.TrainingArrows() + " of " + TrainArrows + ")");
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
					return(gaveUp);
				}
				// The dummy never turns, so the viking spars from in front of it, where its blows land
				Vector3 at = dummy.transform.position;
				float stand = (bow ? TrainBowStand : TrainStand);
				Vector3 front = at + dummy.transform.forward * stand;
				float distance = Utils.DistanceXZ(at, life.transform.position);
				bool away = ((until < 0f) || (bow ? Mathf.Abs(distance - stand) > TrainBowSlack : distance > holdReach));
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
			/// village's chests, nearest chest first, then crafting the rest at their station, the way it crafts any
			/// arrows (see ArrowJob). With no station or another viking at it (see TrainsWithoutBench), or crafting that ends
			/// short of TrainArrows, as when it can't get to the workbench, it trains with the arrows it has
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
					ArrowPlan plan = life.TrainingArrowPlan();
					bool benchTaken = (plan != null && !life.ClaimObject(plan.Station.GetComponent<ZNetView>()));
					if (plan == null || benchTaken)
					{
						if (TrainsWithoutBench(benchTaken))
						{
							crafted = true;
							return(true);
						}
						gaveUp = Stop(benchTaken ? "another viking is at the workbench" : "the village has no workbench to craft wooden arrows at");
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
			/// Works out whether an archer who can't craft arrows, with no workbench or another viking at it, trains all the
			/// same - with the wooden arrows it has, or in a city with another viking at the workbench, hand to hand when it
			/// has a melee weapon too, putting its wooden arrows away and keeping its turn with the bow for next time
			/// </summary>
			/// <param name="benchTaken">Whether another viking is at the workbench, rather than there being none</param>
			/// <returns>False when it has nothing to train with</returns>
			private bool TrainsWithoutBench(bool benchTaken)
			{
				if (benchTaken && both && life.village.IsCity())
				{
					bow = false;
					life.StoreTrainingArrows();
					return(true);
				}
				return(life.TrainingArrows() > 0);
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
			/// Swings at the dummy whenever its last swing is done and SwingGapMin to SwingGapMax has passed, noting each
			/// swing as the job's work (see Job.WorkedAt)
			/// </summary>
			/// <returns>False, as it keeps sparring</returns>
			private bool Swing()
			{
				life.ai.LookAt(dummy.GetCenterPoint());
				if (Time.time >= nextSwing && !life.humanoid.InAttack())
				{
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
			/// <returns>True once its wooden arrows have run out</returns>
			private bool Shoot()
			{
				if (!ReadyArrows())
				{
					return(Stop("its wooden arrows ran out"));
				}
				life.aimingBow = true;
				Vector3 aim = life.BirdAim(dummy.GetCenterPoint(), Vector3.zero);
				life.ai.LookAt(aim);
				if (Time.time >= nextSwing && !life.humanoid.InAttack())
				{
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
			/// next time when it has both a bow and a melee weapon, and waits TrainRest before it trains again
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
					Character target = life.ai.m_targetCreature;
					if (target != null)
					{
						stopped += ", its target " + Utils.GetPrefabName(target.gameObject) + " " + Utils.DistanceXZ(target.transform.position, life.transform.position).ToString("F1") + "m off";
					}
				}
				if (until >= 0f)
				{
					Plugin.Log.LogInfo("Training: " + life.LogName() + " stops sparring because " + stopped + ", after " + swung + (bow ? " shots" : " swings") + " of " + tried + " tried, wielding " + Wielding());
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
