using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which zones count as near enough a player for a trader's camp there to be found, and how the camps found
	/// are written to the server's record
	/// </summary>
	public class CampIconsTests
	{
		/// <summary>
		/// The game's zone size, in meters
		/// </summary>
		private const float ZoneSize = 64f;

		/// <summary>
		/// Checks that the classic simulation distance reaches every zone of the square around the player
		/// </summary>
		[Fact]
		public void ClassicReachIsTheWholeSquare()
		{
			Vector2s player = new Vector2s(10, -5);
			Assert.True(CampIcons.InReach(player, new Vector2s(14, -1), 4, true, ZoneSize));
			Assert.True(CampIcons.InReach(player, new Vector2s(6, -9), 4, true, ZoneSize));
			Assert.False(CampIcons.InReach(player, new Vector2s(15, -5), 4, true, ZoneSize));
			Assert.False(CampIcons.InReach(player, new Vector2s(10, -10), 4, true, ZoneSize));
		}

		/// <summary>
		/// Checks that the circular simulation distance leaves out the square's corners, as the game's ghost zones do
		/// </summary>
		[Fact]
		public void CircularReachCutsTheCorners()
		{
			Vector2s player = new Vector2s(0, 0);
			// 4 zones and 0.8 of one: 307.2 meters
			Assert.True(CampIcons.InReach(player, new Vector2s(4, 0), 4, false, ZoneSize));
			Assert.True(CampIcons.InReach(player, new Vector2s(3, 3), 4, false, ZoneSize));
			Assert.True(CampIcons.InReach(player, new Vector2s(4, 1), 4, false, ZoneSize));
			Assert.False(CampIcons.InReach(player, new Vector2s(4, 4), 4, false, ZoneSize));
			Assert.False(CampIcons.InReach(player, new Vector2s(4, 3), 4, false, ZoneSize));
			Assert.False(CampIcons.InReach(player, new Vector2s(5, 0), 4, false, ZoneSize));
		}

		/// <summary>
		/// Checks that a camp in the player's own zone is always in reach
		/// </summary>
		[Fact]
		public void PlayersOwnZoneIsInReach()
		{
			Assert.True(CampIcons.InReach(new Vector2s(3, 3), new Vector2s(3, 3), 0, false, ZoneSize));
			Assert.True(CampIcons.InReach(new Vector2s(3, 3), new Vector2s(3, 3), 0, true, ZoneSize));
		}

		/// <summary>
		/// Checks that the record reads back what's written of it, in order of the zones
		/// </summary>
		[Fact]
		public void FormatSortsAndParseReadsItBack()
		{
			List<Vector2s> zones = new List<Vector2s> { new Vector2s(7, -3), new Vector2s(-12, 40), new Vector2s(7, -8) };
			string text = CampIcons.Format(zones);
			Assert.Equal("-12,40;7,-8;7,-3", text);
			List<Vector2s> read = CampIcons.Parse(text);
			Assert.Equal(3, read.Count);
			Assert.Contains(new Vector2s(-12, 40), read);
			Assert.Contains(new Vector2s(7, -8), read);
			Assert.Contains(new Vector2s(7, -3), read);
		}

		/// <summary>
		/// Checks that reading the record skips what isn't a zone
		/// </summary>
		[Fact]
		public void ParseSkipsWhatIsNotAZone()
		{
			Assert.Empty(CampIcons.Parse(""));
			Assert.Empty(CampIcons.Parse(null));
			List<Vector2s> read = CampIcons.Parse("1,2;x,3;4;;5,6,7;-8,9");
			Assert.Equal(2, read.Count);
			Assert.Contains(new Vector2s(1, 2), read);
			Assert.Contains(new Vector2s(-8, 9), read);
		}

		/// <summary>
		/// Checks that a record with no camps found is empty
		/// </summary>
		[Fact]
		public void FormatOfNothingIsEmpty()
		{
			Assert.Equal("", CampIcons.Format(new List<Vector2s>()));
		}
	}
}
