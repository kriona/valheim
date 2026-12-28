using Kriona.Tests;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Lists every member other mods are built against. A new member is added to its list here. One that's listed never
	/// changes or goes once it's released, since a mod built against it would stop working
	/// </summary>
	public class VikingApiTests
	{
		/// <summary>
		/// Checks VikingApi's members
		/// </summary>
		[Fact]
		public void TheApiKeepsItsMembers()
		{
			Assert.Equal(new[]
			{
				"Boolean AddBlueprints(String folder)"
			}, PublicMembers.List(typeof(VikingApi)));
		}
	}
}
