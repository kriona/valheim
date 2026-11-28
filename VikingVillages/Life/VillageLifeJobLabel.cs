namespace VikingVillages
{
	/// <summary>
	/// The short name of what a viking is doing, kept on its ZDO by its owner so every client shows it under its name
	/// once it knows the player (see LivingVikingBody.GetHoverName)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The ZDO key the short name of what the viking is doing is kept under, "" while it has none
		/// </summary>
		public const string JobLabelKey = "kri_vv_JobLabel";

		/// <summary>
		/// How often the owner looks at whether the viking's short job name has changed, in seconds
		/// </summary>
		private const float JobLabelInterval = 0.5f;

		/// <summary>
		/// The short job name last kept on the ZDO, and when it's looked at next
		/// </summary>
		private string keptJobLabel;
		private float nextJobLabel;

		/// <summary>
		/// Keeps the short name of what the viking is doing on its ZDO, on its owner, writing it only when it changes
		/// </summary>
		private void UpdateJobLabel()
		{
			if (UnityEngine.Time.time < nextJobLabel)
			{
				return;
			}
			nextJobLabel = UnityEngine.Time.time + JobLabelInterval;
			string label = JobLabel();
			if (label == keptJobLabel)
			{
				return;
			}
			keptJobLabel = label;
			nview.GetZDO().Set(JobLabelKey, label);
		}

		/// <summary>
		/// Works out the short name of what the viking is doing - "fight" while it has an enemy, or "flee" for a viking
		/// that doesn't fight, and otherwise its job's (see JobLabels), or "" with no job, as on the road
		/// </summary>
		/// <returns>The short name</returns>
		private string JobLabel()
		{
			if (!active)
			{
				return("");
			}
			if (ai != null && ai.GetTargetCreature() != null)
			{
				return(Peaceful() ? "flee" : "fight");
			}
			if (job == null)
			{
				return("");
			}
			return(JobLabels.For(job.GetType().Name, job.Describe(), IsMerchant() && TradesNow()));
		}
	}
}
