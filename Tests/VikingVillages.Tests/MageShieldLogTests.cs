using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log describes a mage's shield once it's over
	/// </summary>
	public class MageShieldLogTests
	{
		/// <summary>
		/// Checks the line for a Staff of Protection, with what each one's shield soaked up
		/// </summary>
		[Fact]
		public void AShieldsLineGivesWhatItSoakedUp()
		{
			List<MageShieldLog.Cover> covers = new List<MageShieldLog.Cover>
			{
				new MageShieldLog.Cover { Who = "Alice", Taken = 530f, Holds = 515f, Seconds = 12.2f, Ended = "broke" },
				new MageShieldLog.Cover { Who = "Jane", Taken = 40f, Holds = 515f, Seconds = 60f, Ended = "ran out" }
			};
			Assert.Equal("Mage shield: Alice's StaffShield covered 2 - Alice's soaked up 530 of 515 damage and broke after 12s, Jane's soaked up 40 of 515 damage and ran out after 60s", MageShieldLog.Describe("Alice", "StaffShield", covers));
		}

		/// <summary>
		/// Checks the line for Northern Vengeance, with the orbs it loosed, and for a cast that reached no one
		/// </summary>
		[Fact]
		public void AnOrbShieldsLineGivesItsOrbs()
		{
			List<MageShieldLog.Cover> covers = new List<MageShieldLog.Cover> { new MageShieldLog.Cover { Who = "Alice", Orbs = 1, Seconds = 60f, Ended = "ran out" } };
			Assert.Equal("Mage shield: Alice's StaffFrostOrbs covered 1 - Alice's loosed 1 orb and ran out after 60s", MageShieldLog.Describe("Alice", "StaffFrostOrbs", covers));
			Assert.Equal("Mage shield: Alice's StaffShield covered 0, reaching no one", MageShieldLog.Describe("Alice", "StaffShield", new List<MageShieldLog.Cover>()));
		}
	}
}
