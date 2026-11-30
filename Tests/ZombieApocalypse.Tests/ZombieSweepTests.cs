namespace ZombieApocalypse.Tests
{
	/// <summary>
	/// Tests which ZDOs the server removes from the world while the mod is off, and how it counts the items a zombie
	/// carries for a player
	/// </summary>
	public class ZombieSweepTests
	{
		/// <summary>
		/// Checks that what the mod didn't make stays - creatures and corpses that aren't zombies, and anything else
		/// </summary>
		[Fact]
		public void KeepsWhatTheModDidNotMake()
		{
			Assert.Equal(ZombieSweep.Fate.Keep, ZombieSweep.Choose(false, true, false, false, false, false));
			Assert.Equal(ZombieSweep.Fate.Keep, ZombieSweep.Choose(false, false, false, false, false, false));
		}

		/// <summary>
		/// Checks that a mark on a prefab that's neither a creature nor a corpse doesn't count, so nothing else with the
		/// same key is removed
		/// </summary>
		[Fact]
		public void KeepsMarksOnOtherPrefabs()
		{
			Assert.Equal(ZombieSweep.Fate.Keep, ZombieSweep.Choose(false, false, true, true, false, true));
		}

		/// <summary>
		/// Checks that zombies, zombies' corpses, rising corpses that carry nothing and the mod's own objects are removed
		/// </summary>
		[Fact]
		public void RemovesZombiesAndTheModsObjects()
		{
			Assert.Equal(ZombieSweep.Fate.Remove, ZombieSweep.Choose(false, true, true, false, false, false));
			Assert.Equal(ZombieSweep.Fate.Remove, ZombieSweep.Choose(false, true, false, true, false, false));
			Assert.Equal(ZombieSweep.Fate.Remove, ZombieSweep.Choose(true, false, false, false, false, false));
			Assert.Equal(ZombieSweep.Fate.Remove, ZombieSweep.Choose(true, true, true, false, false, false));
		}

		/// <summary>
		/// Checks that a tombstone zombie viking and a player's corpse waiting to rise leave a tombstone
		/// </summary>
		[Fact]
		public void LeavesTombstoneForPlayersThings()
		{
			Assert.Equal(ZombieSweep.Fate.Tombstone, ZombieSweep.Choose(true, true, true, false, false, true));
			Assert.Equal(ZombieSweep.Fate.Tombstone, ZombieSweep.Choose(false, true, false, true, false, true));
		}

		/// <summary>
		/// Checks that a corpse whose zombie has already risen with the player's things doesn't leave a second tombstone
		/// with them
		/// </summary>
		[Fact]
		public void RisenCorpseLeavesNoTombstone()
		{
			Assert.Equal(ZombieSweep.Fate.Remove, ZombieSweep.Choose(false, true, false, true, true, true));
		}

		/// <summary>
		/// Checks that the item count is read from an inventory saved in the format Inventory.Save writes
		/// </summary>
		[Fact]
		public void CountsSavedItems()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(110);
			pkg.Write((ushort)3);
			Assert.Equal(3, ZombieSweep.SavedItemCount(pkg.GetArray()));
		}

		/// <summary>
		/// Checks that a missing, cut short or old-format inventory counts as unreadable
		/// </summary>
		[Fact]
		public void UnreadableInventoryHasNoCount()
		{
			Assert.Equal(-1, ZombieSweep.SavedItemCount(null));
			Assert.Equal(-1, ZombieSweep.SavedItemCount(new byte[] { 1, 2 }));
			ZPackage pkg = new ZPackage();
			pkg.Write(106);
			pkg.Write((ushort)3);
			Assert.Equal(-1, ZombieSweep.SavedItemCount(pkg.GetArray()));
		}
	}
}
