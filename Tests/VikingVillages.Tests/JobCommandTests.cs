using System.Collections.Generic;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the jobs the kri_vv_job command can have a viking take up
	/// </summary>
	public class JobCommandTests
	{
		/// <summary>
		/// Checks that every job has a name of its own, typed in lowercase with no spaces, so the console completes it
		/// </summary>
		[Fact]
		public void EveryJobHasItsOwnName()
		{
			List<string> names = VillageLife.ForcedJobNames();
			Assert.NotEmpty(names);
			Assert.Equal(names.Count, new HashSet<string>(names).Count);
			foreach (string name in names)
			{
				Assert.Equal(name.ToLowerInvariant(), name);
				Assert.DoesNotContain(" ", name);
			}
			Assert.Contains("train", names);
			Assert.Contains("repair", names);
		}
	}
}
