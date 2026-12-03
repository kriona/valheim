using Kriona.Tests;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests that Harmony finds the target of every patch in Viking Villages, since one it can't find stops the mod
	/// applying the rest
	/// </summary>
	public class PatchTargetTests
	{
		[Fact]
		public void EveryPatchFindsItsTarget()
		{
			Assert.Empty(PatchTargets.Unresolved(typeof(Plugin).Assembly));
		}
	}
}
