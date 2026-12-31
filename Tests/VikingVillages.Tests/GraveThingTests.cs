using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a viking tells the thing it picked in a tombstone once the game has made the tombstone's items anew
	/// </summary>
	public class GraveThingTests
	{
		/// <summary>
		/// Checks that an item made anew with the same values is the same thing
		/// </summary>
		[Fact]
		public void AnItemMadeAnewIsTheSameThing()
		{
			Assert.True(VillageLife.SameThing(Thing(), Thing()));
		}

		/// <summary>
		/// Checks that a stack is still the same thing once part of it has been taken
		/// </summary>
		[Fact]
		public void APartlyTakenStackIsTheSameThing()
		{
			ItemDrop.ItemData left = Thing();
			left.m_stack = 3;
			Assert.True(VillageLife.SameThing(left, Thing()));
		}

		/// <summary>
		/// Checks that two stacks of the same item in different slots are told apart, so one isn't taken for the other
		/// </summary>
		/// <param name="x">The other stack's column</param>
		/// <param name="y">The other stack's row</param>
		[Theory]
		[InlineData(3, 1)]
		[InlineData(2, 2)]
		[InlineData(1, 2)]
		public void TheSameItemInAnotherSlotIsAnotherThing(int x, int y)
		{
			ItemDrop.ItemData other = Thing();
			other.m_gridPos = new Vector2i(x, y);
			Assert.False(VillageLife.SameThing(other, Thing()));
		}

		/// <summary>
		/// Checks that another kind of item that has come into the slot isn't taken for the one that was there
		/// </summary>
		[Fact]
		public void AnotherKindInTheSlotIsAnotherThing()
		{
			ItemDrop.ItemData name = Thing();
			name.m_shared.m_name = "$item_arrow_wood";
			ItemDrop.ItemData quality = Thing();
			quality.m_quality = 2;
			ItemDrop.ItemData variant = Thing();
			variant.m_variant = 1;
			ItemDrop.ItemData worldLevel = Thing();
			worldLevel.m_worldLevel = 1;
			Assert.False(VillageLife.SameThing(name, Thing()));
			Assert.False(VillageLife.SameThing(quality, Thing()));
			Assert.False(VillageLife.SameThing(variant, Thing()));
			Assert.False(VillageLife.SameThing(worldLevel, Thing()));
		}

		/// <summary>
		/// Makes a stack of arrows in a slot of a tombstone
		/// </summary>
		/// <returns>The stack, a new object each time</returns>
		private static ItemDrop.ItemData Thing()
		{
			ItemDrop.ItemData item = new ItemDrop.ItemData();
			item.m_shared = new ItemDrop.ItemData.SharedData();
			item.m_shared.m_name = "$item_arrow_bronze";
			item.m_stack = 20;
			item.m_quality = 1;
			item.m_gridPos = new Vector2i(2, 1);
			return(item);
		}
	}
}
