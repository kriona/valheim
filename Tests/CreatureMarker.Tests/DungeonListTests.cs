using UnityEngine;
using Xunit;

namespace CreatureMarker.Tests
{
	/// <summary>
	/// Tests which points are in the same place as the player, outside or inside the same dungeon (see
	/// DungeonList.SamePlace)
	/// </summary>
	public class DungeonListTests
	{
		/// <summary>
		/// Two points outside are in the same place, however far apart
		/// </summary>
		[Fact]
		public void OutsideIsOnePlace()
		{
			Assert.True(DungeonList.SamePlace(new Vector3(100f, 30f, 100f), new Vector3(900f, 30f, -700f)));
		}

		/// <summary>
		/// A point inside a dungeon is in the same place only as a player inside the same one, the one in its zone - not
		/// one inside the dungeon in the zone next to it, however near, nor one outside
		/// </summary>
		[Fact]
		public void InsideOnlyTheSameDungeon()
		{
			Vector3 monster = new Vector3(60f, 5030f, 0f);
			Assert.True(DungeonList.SamePlace(monster, new Vector3(40f, 5025f, 10f)));
			Assert.False(DungeonList.SamePlace(monster, new Vector3(100f, 5025f, 0f)));
			Assert.False(DungeonList.SamePlace(monster, new Vector3(60f, 30f, 0f)));
		}

		/// <summary>
		/// A point outside isn't in the same place as a player inside a dungeon
		/// </summary>
		[Fact]
		public void OutsideIsNotInside()
		{
			Assert.False(DungeonList.SamePlace(new Vector3(60f, 30f, 0f), new Vector3(60f, 5030f, 0f)));
		}
	}
}
