using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the jobs other mods add, and when a mod can have a viking do something at one
	/// </summary>
	public class AddedJobsTests
	{
		/// <summary>
		/// Describes a job that can be added
		/// </summary>
		/// <param name="id">Its ID</param>
		/// <returns>The job</returns>
		private static VikingJob Sweep(string id = "mymod.sweep")
		{
			return(new VikingJob(id, "Sweep", (VikingWorker worker) => true, (VikingWorker worker) => false));
		}

		/// <summary>
		/// Makes a worker with no viking behind it, for what never reaches the viking
		/// </summary>
		/// <returns>The worker, looking for work</returns>
		private static VikingWorker Worker()
		{
			return(new VikingWorker(null, null, null, "mymod.sweep"));
		}

		/// <summary>
		/// Lists the IDs of the jobs a PC viking of a Meadows village could do after its chores
		/// </summary>
		/// <param name="jobs">The jobs added</param>
		/// <returns>The IDs</returns>
		private static List<string> AfterChores(AddedJobs jobs)
		{
			return(jobs.For(VikingJobTime.AfterChores, VikingKinds.PC, false, Heightmap.Biome.Meadows).ConvertAll((AddedJobs.Entry job) => job.Id));
		}

		/// <summary>
		/// Checks an added job has what its mod set, and doesn't change with what the mod sets after
		/// </summary>
		[Fact]
		public void AJobKeepsWhatItsModSet()
		{
			AddedJobs jobs = new AddedJobs((Exception e) => { });
			VikingJob sweep = Sweep();
			sweep.Who = VikingKinds.NPC;
			sweep.When = VikingJobTime.WhenIdle;
			sweep.Biomes = Heightmap.Biome.Swamp;
			sweep.InCities = false;
			sweep.Chance = 0.5f;
			sweep.Pause = 60f;
			sweep.Longest = 20f;
			Assert.Null(jobs.Add(sweep));
			sweep.Longest = 90f;
			AddedJobs.Entry added = jobs.Jobs[0];
			Assert.Equal("mymod.sweep", added.Id);
			Assert.Equal("Sweep", added.Name);
			Assert.Equal(VikingKinds.NPC, added.Who);
			Assert.Equal(VikingJobTime.WhenIdle, added.When);
			Assert.Equal(Heightmap.Biome.Swamp, added.Biomes);
			Assert.True(added.InVillages);
			Assert.False(added.InCities);
			Assert.Equal(0.5f, added.Chance);
			Assert.Equal(60f, added.Pause);
			Assert.Equal(20f, added.Longest);
			Assert.Equal(new[] { "mymod.sweep" }, jobs.Ids());
		}

		/// <summary>
		/// Checks an ID that isn't its mod's alone, or couldn't be sent, is turned down
		/// </summary>
		/// <param name="id">The ID</param>
		[Theory]
		[InlineData(null)]
		[InlineData("sweep")]
		[InlineData("mymod.sweep,dust")]
		[InlineData("MYMOD.TAKEN")]
		public void AnIdThatCantBeUsedIsTurnedDown(string id)
		{
			AddedJobs jobs = new AddedJobs((Exception e) => { });
			Assert.Null(jobs.Add(Sweep("mymod.taken")));
			Assert.NotNull(jobs.Add(Sweep(id)));
			Assert.Single(jobs.Jobs);
		}

		/// <summary>
		/// Checks numbers no viking could go by are turned down
		/// </summary>
		/// <param name="chance">The chance</param>
		/// <param name="pause">The pause</param>
		/// <param name="longest">The longest time at it</param>
		/// <param name="fits">Whether it can be added</param>
		[Theory]
		[InlineData(1f, 1f, 1f, true)]
		[InlineData(0f, 30f, 300f, false)]
		[InlineData(25f, 30f, 300f, false)]
		[InlineData(float.NaN, 30f, 300f, false)]
		[InlineData(1f, 0f, 300f, false)]
		[InlineData(1f, float.NaN, 300f, false)]
		[InlineData(1f, 30f, 0f, false)]
		[InlineData(1f, 30f, float.NaN, false)]
		public void ItsNumbersAreChecked(float chance, float pause, float longest, bool fits)
		{
			VikingJob sweep = Sweep();
			sweep.Chance = chance;
			sweep.Pause = pause;
			sweep.Longest = longest;
			Assert.Equal(fits, new AddedJobs((Exception e) => { }).Add(sweep) == null);
		}

		/// <summary>
		/// Checks a job no one could do is turned down
		/// </summary>
		[Fact]
		public void AJobNoOneCouldDoIsTurnedDown()
		{
			AddedJobs jobs = new AddedJobs((Exception e) => { });
			Assert.NotNull(jobs.Add(null));
			Assert.NotNull(jobs.Add(new VikingJob("mymod.sweep", " ", (VikingWorker worker) => true, (VikingWorker worker) => true)));
			Assert.NotNull(jobs.Add(new VikingJob("mymod.sweep", "Sweep", null, (VikingWorker worker) => true)));
			Assert.NotNull(jobs.Add(new VikingJob("mymod.sweep", "Sweep", (VikingWorker worker) => true, null)));
			VikingJob nobody = Sweep();
			nobody.Who = 0;
			Assert.NotNull(jobs.Add(nobody));
			VikingJob never = Sweep();
			never.When = (VikingJobTime)9;
			Assert.NotNull(jobs.Add(never));
			VikingJob atSea = Sweep();
			atSea.Biomes = Heightmap.Biome.Ocean;
			Assert.NotNull(jobs.Add(atSea));
			VikingJob nowhere = Sweep();
			nowhere.InVillages = false;
			nowhere.InCities = false;
			Assert.NotNull(jobs.Add(nowhere));
			Assert.Empty(jobs.Jobs);
		}

		/// <summary>
		/// Checks a viking is only given the jobs for its kind, its village and the time of its day
		/// </summary>
		[Fact]
		public void JobsGoToWhoTheyAreFor()
		{
			AddedJobs jobs = new AddedJobs((Exception e) => { });
			VikingJob sweep = Sweep();
			sweep.Who = VikingKinds.NPC | VikingKinds.Dvergr;
			sweep.Biomes = Heightmap.Biome.Plains;
			sweep.InVillages = false;
			Assert.Null(jobs.Add(sweep));
			Assert.Single(jobs.For(VikingJobTime.AfterChores, VikingKinds.NPC, true, Heightmap.Biome.Plains));
			Assert.Single(jobs.For(VikingJobTime.AfterChores, VikingKinds.Dvergr, true, Heightmap.Biome.Plains));
			Assert.Empty(jobs.For(VikingJobTime.AfterChores, VikingKinds.PC, true, Heightmap.Biome.Plains));
			Assert.Empty(jobs.For(VikingJobTime.BeforeChores, VikingKinds.NPC, true, Heightmap.Biome.Plains));
			Assert.Empty(jobs.For(VikingJobTime.AfterChores, VikingKinds.NPC, false, Heightmap.Biome.Plains));
			Assert.Empty(jobs.For(VikingJobTime.AfterChores, VikingKinds.NPC, true, Heightmap.Biome.Meadows));
		}

		/// <summary>
		/// Checks a job for a profession is only given to its vikings, and turned down when the profession hasn't been
		/// added or none of its vikings could do it
		/// </summary>
		[Fact]
		public void AProfessionsJobGoesToItsVikings()
		{
			AddedProfessions professions = new AddedProfessions();
			AddedJobs jobs = new AddedJobs((Exception e) => { }, professions);
			VikingJob sweep = Sweep();
			sweep.Profession = "mymod.sweeper";
			Assert.NotNull(jobs.Add(sweep));
			Assert.Null(professions.Add(new VikingProfession("mymod.sweeper", "Sweeper")));
			sweep.Who = VikingKinds.PC;
			Assert.NotNull(jobs.Add(sweep));
			sweep.Who = VikingKinds.Vikings;
			sweep.InCities = false;
			Assert.NotNull(jobs.Add(sweep));
			sweep.InCities = true;
			Assert.Null(jobs.Add(sweep));
			Assert.Single(jobs.For(VikingJobTime.AfterChores, VikingKinds.NPC, true, Heightmap.Biome.Plains, AddedProfessions.NumberOf("mymod.sweeper")));
			Assert.Empty(jobs.For(VikingJobTime.AfterChores, VikingKinds.NPC, true, Heightmap.Biome.Plains, CityProfessions.Profession.Baker));
			Assert.Empty(AfterChores(jobs));
			Assert.Null(jobs.Add(Sweep("mymod.dust")));
			Assert.Equal(2, jobs.For(VikingJobTime.AfterChores, VikingKinds.NPC, true, Heightmap.Biome.Plains, AddedProfessions.NumberOf("mymod.sweeper")).Count);
		}

		/// <summary>
		/// Checks a job whose mod's code fails is told of once and left out from then on, while others are still done
		/// </summary>
		[Fact]
		public void AJobThatFailsIsLeftOut()
		{
			int failures = 0;
			AddedJobs jobs = new AddedJobs((Exception e) => failures++);
			Assert.Null(jobs.Add(new VikingJob("mymod.nofind", "No Find", (VikingWorker worker) => throw new InvalidOperationException(), (VikingWorker worker) => true)));
			Assert.Null(jobs.Add(new VikingJob("mymod.nowork", "No Work", (VikingWorker worker) => true, (VikingWorker worker) => throw new InvalidOperationException())));
			Assert.Null(jobs.Add(new VikingJob("mymod.noend", "No End", (VikingWorker worker) => true, (VikingWorker worker) => true)
			{
				Ended = (VikingWorker worker) => throw new InvalidOperationException()
			}));
			Assert.Null(jobs.Add(Sweep()));
			Assert.Equal(4, AfterChores(jobs).Count);
			// A look that fails finds nothing, and work that fails is over
			Assert.False(jobs.Find(jobs.Jobs[0], Worker()));
			Assert.True(jobs.Work(jobs.Jobs[1], Worker()));
			jobs.End(jobs.Jobs[2], Worker());
			Assert.Equal(3, failures);
			Assert.Equal(new[] { "mymod.sweep" }, AfterChores(jobs));
			Assert.True(jobs.Find(jobs.Jobs[3], Worker()));
			Assert.False(jobs.Work(jobs.Jobs[3], Worker()));
			jobs.End(jobs.Jobs[3], Worker());
			Assert.Equal(3, failures);
		}

		/// <summary>
		/// Checks a mod can't have a viking walk, take or give anything while it's only looking for work, or once the work
		/// has ended
		/// </summary>
		/// <param name="ended">Whether the work has ended</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void AWorkerNotAtWorkDoesNothing(bool ended)
		{
			VikingWorker worker = Worker();
			if (ended)
			{
				worker.End(true);
			}
			worker.Step(0.05f);
			Assert.Equal(VikingStep.Failed, worker.WalkTo(Vector3.zero));
			Assert.Equal(VikingStep.Failed, worker.TakeFrom(null, "Wood", 1));
			Assert.Equal(VikingStep.Failed, worker.PutIn(null, "Wood", 1));
			Assert.Equal(VikingStep.Failed, worker.SitOn(null));
			Assert.Equal(0, worker.Carry("Wood", 1));
			Assert.False(worker.Use("Wood", 1));
			worker.Face(Vector3.zero);
			worker.Sit();
			worker.StandUp();
			worker.Hold("Hammer");
			worker.Swing();
			worker.Interact();
			worker.Emote("cheer");
			worker.Say("Hail!");
			Assert.False(worker.Walked);
		}

		/// <summary>
		/// Checks nothing more is claimed, looked up or counted once the work has ended
		/// </summary>
		[Fact]
		public void AWorkerWhoseWorkEndedClaimsNothing()
		{
			VikingWorker worker = Worker();
			worker.End(true);
			Assert.False(worker.Claim("bell"));
			Assert.False(worker.WorksAt(Vector3.zero));
			Assert.Null(worker.FindChestWith("Wood"));
			Assert.Equal(0, worker.Carried("Wood"));
		}

		/// <summary>
		/// Checks a worker who hasn't started has worked for no time
		/// </summary>
		[Fact]
		public void AWorkerLookingHasNotWorkedYet()
		{
			Assert.Equal(0f, Worker().WorkedFor);
		}
	}
}
