using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's married couple kissing as one goes to bed or leaves for work (see KissSpouse and SpouseKissJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// A city viking kissing its spouse - stepping in toward them until they're KissApart from each other or
		/// SpouseKissStepTime has passed, then kissing them (see VikingPoses.Kiss) and standing still, facing them, while
		/// the kiss lasts
		/// </summary>
		private class SpouseKissJob : Job
		{
			private readonly ZDOID spouseId;
			private float stepUntil;
			private float kissedUntil = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="spouse">Its spouse's ZDO</param>
			public SpouseKissJob(VillageLife owner, ZDOID spouse) : base(owner)
			{
				spouseId = spouse;
			}

			/// <summary>
			/// Starts stepping in toward the spouse
			/// </summary>
			public override void Begin()
			{
				stepUntil = Time.time + SpouseKissStepTime;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Kiss their spouse");
			}

			/// <summary>
			/// Steps in toward the spouse, kisses them, then stands facing them until the kiss is over
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the kiss is over, or the spouse is gone</returns>
			public override bool Tick(float dt)
			{
				GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(spouseId) : null);
				Character spouse = ((found != null) ? found.GetComponent<Character>() : null);
				if (spouse == null || spouse.IsDead())
				{
					return(true);
				}
				if (kissedUntil < 0f)
				{
					if (life.StepIn(spouse, KissApart, stepUntil, "stepping in to kiss their spouse"))
					{
						return(false);
					}
					life.ai.StopMoving();
					life.Face(spouse.transform.position);
					VikingPoses.Kiss(life.humanoid, spouse);
					kissedUntil = Time.time + KissPose.Duration;
					Plugin.Log.LogInfo("City: " + life.LogName() + " kisses their spouse, " + Utils.DistanceXZ(spouse.transform.position, life.transform.position).ToString("F2") + "m from them");
					TestLog.Count("City", "Spouses kissed");
					return(false);
				}
				life.ai.StopMoving();
				life.Face(spouse.transform.position);
				return(Time.time >= kissedUntil);
			}
		}
	}
}
