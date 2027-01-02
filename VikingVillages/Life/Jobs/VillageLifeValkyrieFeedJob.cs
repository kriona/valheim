using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Feeding a harbor's valkyries that are hurt, hungry and out of food (see ValkyrieFeedJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often a viking looks for a valkyrie to feed, in seconds
		/// </summary>
		private const float ValkyrieFeedInterval = 20f;

		/// <summary>
		/// How far from its eyes a viking reaches a valkyrie's feet to feed her, up on a perch or not, in meters
		/// </summary>
		private const float ValkyrieFeedReach = 4.5f;

		/// <summary>
		/// The spots looked at to feed a valkyrie from - on circles around her with these radiuses, in meters, this many to
		/// a circle, from this far above her feet to this far below them, and how near one the navmesh has to be. Only
		/// the nearest few to the viking are checked for a way there
		/// </summary>
		private static readonly float[] ValkyrieStandRadiuses = { 1.6f, 2.4f, 3.2f, 4f };
		private const int ValkyrieStandsPerCircle = 12;
		private const float ValkyrieStandAbove = 1f;
		private const float ValkyrieStandBelow = 5f;
		private const float ValkyrieStandNavmesh = 0.5f;
		private const int ValkyrieStandPaths = 8;

		/// <summary>
		/// When the viking next looks for a valkyrie to feed, by Time.time
		/// </summary>
		private float nextValkyrieFeedCheck;

		/// <summary>
		/// Finds a valkyrie living at the viking's harbor to feed (see HarborValkyries), looked for every
		/// ValkyrieFeedInterval seconds
		/// </summary>
		/// <returns>The job, or null when none needs food, the viking can't get to one or the chests hold nothing for
		/// her</returns>
		private Job FindValkyrieFeedWork()
		{
			if (Time.time < nextValkyrieFeedCheck || village == null || !village.IsCity() || CityKind.BaseOf(village.Zdo) != CityKind.Mistlands)
			{
				return(null);
			}
			nextValkyrieFeedCheck = Time.time + ValkyrieFeedInterval;
			return(ValkyrieToFeed((Character valkyrie) => HarborValkyries.LivesAt(valkyrie, village)));
		}

		/// <summary>
		/// Finds any valkyrie in the village to feed for the vv_job console command, a player's too but not a traveler's
		/// </summary>
		/// <returns>The job, or null when none needs food, the viking can't get to one or the chests hold nothing for
		/// her</returns>
		private Job ForcedValkyrieFeed()
		{
			return(ValkyrieToFeed((Character valkyrie) => ValkyrieLink.IsValkyrie(valkyrie) && !TravelerPets.IsPet(valkyrie.m_nview.GetZDO()) && village.Contains(valkyrie.transform.position)));
		}

		/// <summary>
		/// Finds a valkyrie to feed among those that count - one down from the air that needs food (see
		/// ValkyrieLink.NeedsFood), with no enemy keeping the viking from her, that it can get to
		/// </summary>
		/// <param name="counts">Whether a creature is a valkyrie that counts</param>
		/// <returns>The job, or null when there's none, or nothing in the chests for her</returns>
		private Job ValkyrieToFeed(System.Predicate<Character> counts)
		{
			string food = null;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || !counts(character) || !ValkyrieWaitsForFood(character))
				{
					continue;
				}
				food = (food ?? HarborValkyries.PickFood((string name) => Stored(name, UsableChests())));
				if (food == null)
				{
					return(null);
				}
				ZDOID id = character.GetZDOID();
				if (Avoided(id) || AvoidsWorkAt(character.transform.position) || !FindValkyrieStand(character, out Vector3 stand) || !ClaimWork(id))
				{
					continue;
				}
				return(new ValkyrieFeedJob(this, character, food, stand));
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a valkyrie is down from the air and needs food
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <returns>True when she is and does</returns>
		private static bool ValkyrieWaitsForFood(Character valkyrie)
		{
			return(ValkyrieLink.NeedsFood(valkyrie) && !ValkyrieLink.IsFlying(valkyrie));
		}

		/// <summary>
		/// Finds where the viking stands to feed a valkyrie - the spot nearest it that it can walk to and reach her from,
		/// beside her or on the deck under her perch
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="stand">Set to the spot</param>
		/// <returns>False when there's none</returns>
		private bool FindValkyrieStand(Character valkyrie, out Vector3 stand)
		{
			Vector3 feet = valkyrie.transform.position;
			Vector3 eyes = humanoid.GetEyePoint() - transform.position;
			List<Vector3> spots = new List<Vector3>();
			foreach (float radius in ValkyrieStandRadiuses)
			{
				for (int i = 0; i < ValkyrieStandsPerCircle; i++)
				{
					float angle = Mathf.PI * 2f * i / ValkyrieStandsPerCircle;
					Vector3 above = feet + new Vector3(Mathf.Cos(angle) * radius, ValkyrieStandAbove, Mathf.Sin(angle) * radius);
					if (Physics.Raycast(above, Vector3.down, out RaycastHit hit, ValkyrieStandAbove + ValkyrieStandBelow, JumpArc.SolidMask(), QueryTriggerInteraction.Ignore) && NavmeshPoints.FindValidPoint(out Vector3 spot, hit.point, ValkyrieStandNavmesh, Pathfinding.AgentType.Humanoid) && Vector3.Distance(spot + Vector3.up * eyes.y, feet) <= ValkyrieFeedReach)
					{
						spots.Add(spot);
					}
				}
			}
			spots.Sort((Vector3 a, Vector3 b) => Vector3.Distance(a, transform.position).CompareTo(Vector3.Distance(b, transform.position)));
			for (int i = 0; i < spots.Count && i < ValkyrieStandPaths; i++)
			{
				if (CityReaches(spots[i]) && ai.HavePath(spots[i]))
				{
					stand = spots[i];
					return(true);
				}
			}
			stand = feet;
			return(false);
		}

		/// <summary>
		/// Feeding a valkyrie - taking one of a food from a chest, walking to where the viking reaches her, and putting it
		/// in her pack for her to eat. It goes back to a chest when she no longer needs it
		/// </summary>
		private class ValkyrieFeedJob : Job
		{
			private readonly Character valkyrie;
			private readonly string food;
			private readonly Vector3 stand;
			private Container chest;
			private float actAt = -1f;
			private float nextEnemyCheck;

			/// <summary>
			/// Makes the job, with the valkyrie already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The valkyrie</param>
			/// <param name="foodPrefab">The prefab name of what it feeds her</param>
			/// <param name="spot">Where it stands to feed her</param>
			public ValkyrieFeedJob(VillageLife owner, Character target, string foodPrefab, Vector3 spot) : base(owner)
			{
				valkyrie = target;
				food = foodPrefab;
				stand = spot;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name and what it feeds her</returns>
			public override string Describe()
			{
				return("Feed a valkyrie (" + food + ")");
			}

			/// <summary>
			/// Gets the food, then walks to her and gives it to her
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once she's fed, she no longer waits for food, or the viking gave up</returns>
			public override bool Tick(float dt)
			{
				if (valkyrie == null || valkyrie.IsDead() || !ValkyrieWaitsForFood(valkyrie) || life.DropsWorkAt(valkyrie.transform.position, ref nextEnemyCheck))
				{
					life.ai.StopMoving();
					return(true);
				}
				if (life.CarriedCraft(food) <= 0)
				{
					return(Fetch(dt));
				}
				if (Vector3.Distance(stand, valkyrie.transform.position) > ValkyrieFeedReach + ArriveReach)
				{
					// She has moved to another roost, so the spot to feed her from is looked for again
					return(true);
				}
				if (actAt < 0f)
				{
					if (!life.Go(dt, stand, ArriveReach, false))
					{
						return(false);
					}
					life.ai.StopMoving();
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(valkyrie.m_nview);
						return(true);
					}
					life.Face(valkyrie.transform.position);
					VikingPoses.Interact(life.humanoid);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				Give();
				return(true);
			}

			/// <summary>
			/// Walks to the nearest chest with the food and takes one
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it gives up, with no chest holding the food, or none it can get to</returns>
			private bool Fetch(float dt)
			{
				if (chest == null || !life.Usable(chest))
				{
					chest = life.ChestWithCraft(food);
					actAt = -1f;
					if (chest == null)
					{
						return(true);
					}
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						return(true);
					}
					return(false);
				}
				if (actAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				int took = life.TakeCraft(chest, food, 1);
				actAt = -1f;
				chest = null;
				return(took <= 0);
			}

			/// <summary>
			/// Puts the food in her pack, leaving her alone for a while when she can't take it
			/// </summary>
			private void Give()
			{
				if (!ValkyrieLink.GiveFood(valkyrie, food))
				{
					life.Avoid(valkyrie.m_nview);
					return;
				}
				life.UseCarried(food, 1);
				TestLog.Count("Fed to the valkyries", food);
				FoodLedger.Out(life.village, "fed to the valkyries", food, 1);
				Plugin.Log.LogInfo("Valkyries: " + TestLog.Name(life.humanoid) + " feeds " + ValkyrieLink.Name(valkyrie) + " a " + food + " at " + Mathf.RoundToInt(valkyrie.GetHealthPercentage() * 100f) + "% health");
			}

			/// <summary>
			/// Carries food she didn't get back to a chest
			/// </summary>
			public override void End()
			{
				life.ReturnCraft();
			}
		}
	}
}
