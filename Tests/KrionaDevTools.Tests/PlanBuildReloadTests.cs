using System;
using Xunit;

namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests which file changes PlanBuild's blueprints are read again for, where their thumbnails are, and which loaded
	/// blueprints are dropped
	/// </summary>
	public class PlanBuildReloadTests
	{
		private static readonly DateTime Written = new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);

		/// <summary>
		/// Checks that blueprints, thumbnails and folders are watched in any case, and other files aren't
		/// </summary>
		[Fact]
		public void WatchesBlueprintsThumbnailsAndFolders()
		{
			Assert.True(PlanBuildReload.IsWatched(@"C:\Valheim\BepInEx\config\PlanBuild\blueprints\Meadows_House_A_1.blueprint"));
			Assert.True(PlanBuildReload.IsWatched(@"C:\Valheim\old\House.VBUILD"));
			Assert.True(PlanBuildReload.IsWatched(@"C:\Valheim\BepInEx\config\PlanBuild\blueprints\Meadows_House_A_1.png"));
			Assert.True(PlanBuildReload.IsWatched(@"C:\Valheim\BepInEx\config\PlanBuild\blueprints\Houses"));
			Assert.False(PlanBuildReload.IsWatched(@"C:\Valheim\BepInEx\LogOutput.log"));
			Assert.False(PlanBuildReload.IsWatched(@"C:\Valheim\BepInEx\config\kriona.VikingVillages.cfg"));
		}

		/// <summary>
		/// Checks that the watchers match only blueprints and thumbnails, never every file in the search directory, which
		/// would have the game's polling watcher look at every file under the game's folder on each pass
		/// </summary>
		[Fact]
		public void WatchesOnlyBlueprintsAndThumbnails()
		{
			Assert.Equal(new[] { "*.blueprint", "*.vbuild", "*.png" }, PlanBuildReload.WatchedPatterns());
		}

		/// <summary>
		/// Checks that only .blueprint and .vbuild files are loaded as blueprints
		/// </summary>
		[Fact]
		public void LoadsOnlyBlueprintFiles()
		{
			Assert.True(PlanBuildReload.IsBlueprint("Meadows_House_A_1.blueprint"));
			Assert.True(PlanBuildReload.IsBlueprint("House.Vbuild"));
			Assert.False(PlanBuildReload.IsBlueprint("Meadows_House_A_1.png"));
			Assert.False(PlanBuildReload.IsBlueprint("Houses"));
		}

		/// <summary>
		/// A blueprint's and its thumbnail's write times
		/// </summary>
		/// <param name="blueprint">The blueprint file's</param>
		/// <param name="thumbnail">The thumbnail's, DateTime.MinValue when it isn't there</param>
		/// <returns>The write times</returns>
		private static PlanBuildReload.Written At(DateTime blueprint, DateTime thumbnail)
		{
			return(new PlanBuildReload.Written { Blueprint = blueprint, Thumbnail = thumbnail });
		}

		/// <summary>
		/// A comparison that fails the test when it's asked
		/// </summary>
		/// <returns>Never returns</returns>
		private static bool NotAsked()
		{
			throw new InvalidOperationException("Compared a file that wasn't written");
		}

		/// <summary>
		/// Checks that the thumbnail looked for is the .png beside the blueprint
		/// </summary>
		[Fact]
		public void ThumbnailIsBesideBlueprint()
		{
			Assert.Equal(@"C:\Valheim\blueprints\Meadows_House_A_1.png", PlanBuildReload.ThumbnailPath(@"C:\Valheim\blueprints\Meadows_House_A_1.blueprint"));
			Assert.Equal(@"C:\Valheim\old\House.png", PlanBuildReload.ThumbnailPath(@"C:\Valheim\old\House.vbuild"));
		}

		/// <summary>
		/// Checks that a blueprint is dropped when its file is gone, without anything being read
		/// </summary>
		[Fact]
		public void DropsWhenFileIsGone()
		{
			Assert.True(PlanBuildReload.IsStale(false, new PlanBuildReload.Written(), At(Written, Written), NotAsked, NotAsked));
		}

		/// <summary>
		/// Checks that a blueprint whose file and thumbnail weren't written since they were last looked at is kept without
		/// either being read
		/// </summary>
		[Fact]
		public void KeepsUnwrittenFilesWithoutReading()
		{
			Assert.False(PlanBuildReload.IsStale(true, At(Written, Written), At(Written, Written), NotAsked, NotAsked));
			Assert.False(PlanBuildReload.IsStale(true, At(Written, DateTime.MinValue), At(Written, DateTime.MinValue), NotAsked, NotAsked));
		}

		/// <summary>
		/// Checks that a file written since is dropped only when its lines differ from the blueprint's, so PlanBuild's own
		/// saves are kept, without its unwritten thumbnail being read
		/// </summary>
		[Fact]
		public void DropsWrittenFileOnlyWhenLinesDiffer()
		{
			DateTime later = Written.AddSeconds(5);
			Assert.True(PlanBuildReload.IsStale(true, At(later, Written), At(Written, Written), () => false, NotAsked));
			Assert.False(PlanBuildReload.IsStale(true, At(later, Written), At(Written, Written), () => true, NotAsked));
		}

		/// <summary>
		/// Checks that a thumbnail written, added or deleted since is dropped only when it isn't the blueprint's, without
		/// its unwritten file being read
		/// </summary>
		[Fact]
		public void DropsWrittenThumbnailOnlyWhenDifferent()
		{
			DateTime later = Written.AddSeconds(5);
			Assert.True(PlanBuildReload.IsStale(true, At(Written, later), At(Written, Written), NotAsked, () => false));
			Assert.False(PlanBuildReload.IsStale(true, At(Written, later), At(Written, Written), NotAsked, () => true));
			Assert.True(PlanBuildReload.IsStale(true, At(Written, later), At(Written, DateTime.MinValue), NotAsked, () => false));
			Assert.True(PlanBuildReload.IsStale(true, At(Written, DateTime.MinValue), At(Written, Written), NotAsked, () => false));
		}

		/// <summary>
		/// Checks that a blueprint never looked at has both its file and thumbnail compared, and is kept only when both
		/// match
		/// </summary>
		[Fact]
		public void ComparesBothWhenNeverLookedAt()
		{
			Assert.True(PlanBuildReload.IsStale(true, At(Written, Written), null, () => false, () => true));
			Assert.True(PlanBuildReload.IsStale(true, At(Written, Written), null, () => true, () => false));
			Assert.False(PlanBuildReload.IsStale(true, At(Written, Written), null, () => true, () => true));
		}

		/// <summary>
		/// Checks that the summary lists only the counts that aren't 0, in order
		/// </summary>
		[Fact]
		public void DescribesNonZeroCounts()
		{
			Assert.Equal("2 added, 1 reloaded, 3 removed", PlanBuildReload.Describe(2, 1, 3));
			Assert.Equal("1 reloaded", PlanBuildReload.Describe(0, 1, 0));
			Assert.Equal("1 added, 1 removed", PlanBuildReload.Describe(1, 0, 1));
		}
	}
}
