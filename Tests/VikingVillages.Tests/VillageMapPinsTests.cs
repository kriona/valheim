using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the village pins put down on a player's map are noted in their data - each village's key, and the
	/// note read and written
	/// </summary>
	public class VillageMapPinsTests
	{
		/// <summary>
		/// Checks that a village's key is where it stands across the ground to the meter, leaving out its height, with
		/// halves rounded to the even meter
		/// </summary>
		/// <param name="x">Where it stands east to west</param>
		/// <param name="z">Where it stands north to south</param>
		/// <param name="expected">The key</param>
		[Theory]
		[InlineData(0f, 0f, "0,0")]
		[InlineData(1.6f, -1.4f, "2,-1")]
		[InlineData(2.5f, 3.5f, "2,4")]
		[InlineData(-2.5f, -3.5f, "-2,-4")]
		[InlineData(-0.5f, 0.5f, "0,0")]
		[InlineData(-1234.7f, 5678.2f, "-1235,5678")]
		public void KeyIsWhereItStandsToTheMeter(float x, float z, string expected)
		{
			Assert.Equal(expected, VillageMapPins.Key(new Vector3(x, 250f, z)));
		}

		/// <summary>
		/// Checks that a village's key reads back as where it stands, at height 0, and makes the same key again
		/// </summary>
		/// <param name="key">The key</param>
		/// <param name="x">Where it stands east to west</param>
		/// <param name="z">Where it stands north to south</param>
		[Theory]
		[InlineData("0,0", 0f, 0f)]
		[InlineData("2,-1", 2f, -1f)]
		[InlineData("-1235,5678", -1235f, 5678f)]
		public void SpotReadsBackFromTheKey(string key, float x, float z)
		{
			Assert.True(VillageMapPins.Spot(key, out Vector3 spot));
			Assert.Equal(new Vector3(x, 0f, z), spot);
			Assert.Equal(key, VillageMapPins.Key(spot));
		}

		/// <summary>
		/// Checks that a key that isn't two whole numbers split by "," doesn't read
		/// </summary>
		/// <param name="key">The key</param>
		[Theory]
		[InlineData("")]
		[InlineData("1")]
		[InlineData("1,2,3")]
		[InlineData("a,2")]
		[InlineData("1.5,2")]
		public void SpotLeavesOutKeysThatDontRead(string key)
		{
			Assert.False(VillageMapPins.Spot(key, out Vector3 _));
		}

		/// <summary>
		/// Checks that pins read back as they were written, with negative keys and hashes
		/// </summary>
		[Fact]
		public void RoundTrips()
		{
			Dictionary<string, int> pinned = new Dictionary<string, int>
			{
				{ "-120,45", -987654321 },
				{ "0,0", 0 },
				{ "3000,-2999", int.MaxValue },
				{ "-1,-1", int.MinValue }
			};
			Assert.Equal(pinned, VillageMapPins.Parse(VillageMapPins.Format(pinned)));
		}

		/// <summary>
		/// Checks that no pins are written as nothing, and nothing reads as no pins
		/// </summary>
		[Fact]
		public void NoPinsAreNothing()
		{
			Assert.Equal("", VillageMapPins.Format(new Dictionary<string, int>()));
			Assert.Empty(VillageMapPins.Parse(""));
		}

		/// <summary>
		/// Checks that entries with no key, no hash or a hash that isn't a number are left out, and the rest kept
		/// </summary>
		/// <param name="value">The note</param>
		[Theory]
		[InlineData("garbage")]
		[InlineData("1,2=")]
		[InlineData("=5")]
		[InlineData("1,2=abc")]
		[InlineData(";;")]
		public void LeavesOutBrokenEntries(string value)
		{
			Assert.Empty(VillageMapPins.Parse(value));
			Dictionary<string, int> pinned = VillageMapPins.Parse(value + ";4,5=6");
			Assert.Single(pinned);
			Assert.Equal(6, pinned["4,5"]);
		}

		/// <summary>
		/// Checks that of two entries with the same key, the last is kept
		/// </summary>
		[Fact]
		public void KeepsTheLastOfTheSameKey()
		{
			Dictionary<string, int> pinned = VillageMapPins.Parse("1,2=10;3,4=20;1,2=30");
			Assert.Equal(2, pinned.Count);
			Assert.Equal(30, pinned["1,2"]);
			Assert.Equal(20, pinned["3,4"]);
		}

		/// <summary>
		/// Checks that a key holding "=" is split at its last one, so the hash is what follows it
		/// </summary>
		[Fact]
		public void SplitsAtTheLastEquals()
		{
			Dictionary<string, int> pinned = VillageMapPins.Parse("a=b=7");
			Assert.Equal(7, pinned["a=b"]);
		}

		/// <summary>
		/// Checks that the pins taken off as the mod was turned off read back as they were written - exactly where each
		/// stood, and its name with ";" and other marks in it
		/// </summary>
		[Fact]
		public void HiddenRoundTrips()
		{
			List<KeyValuePair<Vector3, string>> pins = new List<KeyValuePair<Vector3, string>>
			{
				new KeyValuePair<Vector3, string>(new Vector3(-120.25f, 31.5f, 45.125f), "Hrafnsey"),
				new KeyValuePair<Vector3, string>(new Vector3(0.1f, 0f, -0.3f), "A;B = C, D"),
				new KeyValuePair<Vector3, string>(new Vector3(9876.543f, -2f, 1234.5678f), "Ymir's Ford")
			};
			Assert.Equal(pins, VillageMapPins.ParseHidden(VillageMapPins.FormatHidden(pins)));
		}

		/// <summary>
		/// Checks that a line break in a name is written as a space, so the pin still reads back as one
		/// </summary>
		[Fact]
		public void HiddenNameLosesLineBreaks()
		{
			List<KeyValuePair<Vector3, string>> pins = new List<KeyValuePair<Vector3, string>>
			{
				new KeyValuePair<Vector3, string>(Vector3.one, "Two\nLines\r")
			};
			List<KeyValuePair<Vector3, string>> read = VillageMapPins.ParseHidden(VillageMapPins.FormatHidden(pins));
			Assert.Single(read);
			Assert.Equal("Two Lines ", read[0].Value);
		}

		/// <summary>
		/// Checks that lines that don't read - too few parts, a number that isn't one, or no name - are left out, and the
		/// rest kept
		/// </summary>
		[Fact]
		public void HiddenLeavesOutLinesThatDontRead()
		{
			List<KeyValuePair<Vector3, string>> read = VillageMapPins.ParseHidden("1;2;3;Kept\n1;2;Short\nx;2;3;Bad\n1;2;3;\n\n4;5;6;Also");
			Assert.Equal(2, read.Count);
			Assert.Equal("Kept", read[0].Value);
			Assert.Equal(new Vector3(4f, 5f, 6f), read[1].Key);
		}

		/// <summary>
		/// Checks that the cities' keys read back as they were written, in order however they were added, and that an
		/// empty note reads as none
		/// </summary>
		[Fact]
		public void CitiesRoundTrip()
		{
			HashSet<string> cities = new HashSet<string> { "3450,-3950", "-6350,1750", "-5000,1000" };
			string note = VillageMapPins.FormatCities(cities);
			Assert.Equal("-5000,1000;-6350,1750;3450,-3950", note);
			Assert.Equal(cities, VillageMapPins.ParseCities(note));
			Assert.Empty(VillageMapPins.ParseCities(""));
			Assert.Equal("", VillageMapPins.FormatCities(new HashSet<string>()));
		}

		/// <summary>
		/// Checks that empty entries in the cities' note are left out
		/// </summary>
		[Fact]
		public void CitiesSkipEmptyEntries()
		{
			Assert.Equal(new HashSet<string> { "1,2", "3,4" }, VillageMapPins.ParseCities(";1,2;;3,4;"));
		}
	}
}
