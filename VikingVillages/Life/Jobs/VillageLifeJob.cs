using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The job a viking is doing with nothing to fight, which every job builds on (see Job)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Something the viking does with nothing to fight, one AI update at a time
		/// </summary>
		private abstract class Job
		{
			protected readonly VillageLife life;

			/// <summary>
			/// The work claimed for the job (see ClaimWork), let go of as it ends
			/// </summary>
			internal readonly List<object> claims = new List<object>();

			/// <summary>
			/// The job the job's claims are held for - the job itself, or the job being carried on as it was made, like a
			/// meal made partway through a round of cooking
			/// </summary>
			private readonly Job claimsFor;

			/// <summary>
			/// Makes the job for a viking, taking on what its look for work claimed for it, or when it's made while another
			/// job is being carried on, holding its claims for that job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			protected Job(VillageLife owner)
			{
				life = owner;
				StartedAt = Time.time;
				claimsFor = ((owner.tickingJob && owner.job != null) ? owner.job : this);
				if (claimsFor == this)
				{
					owner.TakePendingClaims(this);
				}
			}

			/// <summary>
			/// Claims a piece of work for the job (see ClaimWork)
			/// </summary>
			/// <param name="key">What's claimed</param>
			/// <returns>False when another viking has claimed it</returns>
			protected bool Claim(object key)
			{
				return(life.ClaimFor(key, claimsFor));
			}

			/// <summary>
			/// Lets go of a piece of work claimed for the job
			/// </summary>
			/// <param name="key">What's claimed</param>
			protected void Release(object key)
			{
				life.ReleaseFor(key, claimsFor);
			}

			/// <summary>
			/// Lets go of every piece of work claimed for the job, as it ends or is passed over
			/// </summary>
			internal void ReleaseClaims()
			{
				foreach (object key in claims.ToArray())
				{
					life.ReleaseFor(key, this);
				}
			}

			/// <summary>
			/// What the job crafts, upgrades or lines, whose materials are spoken for until it's done (see
			/// PromisedToOthers), or null for a job that crafts nothing or isn't counted
			/// </summary>
			public virtual ArrowPlan Making
			{
				get
				{
					return(null);
				}
			}

			/// <summary>
			/// When the job was made, for the debug hover text
			/// </summary>
			public readonly float StartedAt;

			/// <summary>
			/// When the viking last did a piece of the job's work where it stands, like putting food on a cooking station
			/// or standing at the post it keeps watch, guard or shop from, so standing still to do it isn't taken for being
			/// stuck (see LogIfStuck), nor a step back and forth between pieces of it for being held up (see
			/// CountWalkingStill) - below 0 before it has
			/// </summary>
			public float WorkedAt { get; private set; } = -1f;

			/// <summary>
			/// Notes that the viking just did a piece of the job's work where it stands (see WorkedAt)
			/// </summary>
			protected void Worked()
			{
				WorkedAt = Time.time;
			}

			/// <summary>
			/// Starts the job
			/// </summary>
			public virtual void Begin()
			{
			}

			/// <summary>
			/// Carries the job on
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done</returns>
			public abstract bool Tick(float dt);

			/// <summary>
			/// Ends the job, whether it's done or was interrupted, letting go of what it claimed and ending its poses
			/// </summary>
			public virtual void End()
			{
			}

			/// <summary>
			/// Checks whether the viking is resting at night in this job, with its senses dulled
			/// </summary>
			/// <returns>True while it rests</returns>
			public virtual bool Resting()
			{
				return(false);
			}

			/// <summary>
			/// Checks whether the viking sits in this job, on the floor or a chair, which rests it by a fire
			/// </summary>
			/// <returns>True while it sits</returns>
			public virtual bool Sitting()
			{
				return(false);
			}

			/// <summary>
			/// Checks whether the job has the viking heading out of the village - for wood, food or loot outside it
			/// </summary>
			/// <returns>True while it does</returns>
			public virtual bool Outing()
			{
				return(false);
			}

			/// <summary>
			/// Checks whether the job takes loot the viking carries somewhere other than the village's chests that keep it,
			/// like raw meat to a cooking station, so no room is left for it there (see HaulOf)
			/// </summary>
			/// <param name="item">The loot</param>
			/// <returns>True when it does</returns>
			public virtual bool TakesElsewhere(ItemDrop.ItemData item)
			{
				return(false);
			}

			/// <summary>
			/// Checks whether the job walks the viking to a spot that moves with what it follows, like a Farmer it guards,
			/// so the spot moving doesn't start its count toward giving up its walk over (see CheckStuck)
			/// </summary>
			/// <returns>True for a job that does</returns>
			public virtual bool FollowsMovingSpot()
			{
				return(false);
			}

			/// <summary>
			/// Checks whether the viking jogs about the city at this job rather than walks (see CityPace)
			/// </summary>
			/// <returns>True for a job it jogs at</returns>
			public virtual bool Jogs()
			{
				return(false);
			}

			/// <summary>
			/// Finds the creature the job is about, which the viking walks right up to rather than around - the viking
			/// it's talking with, or the animal it's petting
			/// </summary>
			/// <returns>The creature, or null for a job that's about none</returns>
			public virtual Character Focus()
			{
				return(null);
			}

			/// <summary>
			/// Lists the city's work orders the job works on (see CityWorkOrders), for the debug hover text (see
			/// DescribeOrders)
			/// </summary>
			/// <param name="orders">The orders, added to, each with only its kind and item</param>
			public virtual void AddOrders(List<CityWorkOrders.Order> orders)
			{
			}

			/// <summary>
			/// Describes the job for the debug hover text. It's also called once Tick has ended the job, when what the
			/// job was about may already be destroyed or unloaded, so an override checks each Unity object it reads from
			/// </summary>
			/// <returns>Its name, and how far along it is for a job that says</returns>
			public virtual string Describe()
			{
				string name = GetType().Name;
				return(name.EndsWith("Job") ? name.Substring(0, name.Length - 3) : name);
			}
		}
	}
}
