using Kriona.Tests;
using Xunit;

namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests that Harmony finds the target of every patch in Kriona Dev Tools, since one it can't find stops the mod
	/// applying the rest
	/// </summary>
	public class PatchTargetTests
	{
		/// <summary>
		/// Checks that no patch is left without a target
		/// </summary>
		[Fact]
		public void EveryPatchFindsItsTarget()
		{
			Assert.Empty(PatchTargets.Unresolved(typeof(Plugin).Assembly));
		}
	}
}
