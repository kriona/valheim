using System.Collections.Generic;
using Kriona.Vikings;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city keeps of its dead until their places are handed on and their widows and widowers hear of it
	/// </summary>
	public class CityDeathsTests
	{
		/// <summary>
		/// Makes a dead viking whose place is handed on
		/// </summary>
		/// <param name="name">Its name</param>
		/// <param name="tag">Its tag</param>
		/// <param name="spouse">Its spouse's tag, or 0</param>
		/// <returns>The dead viking</returns>
		private static CityDeaths.Dead Handed(string name, long tag, long spouse)
		{
			return(new CityDeaths.Dead { Profession = Profession.Adventurer, Name = name, Tag = tag, SpouseTag = spouse, HandedOn = true });
		}

		/// <summary>
		/// Checks that a city's dead read back as they were written
		/// </summary>
		[Fact]
		public void RoundTrips()
		{
			List<CityDeaths.Dead> dead = new List<CityDeaths.Dead>
			{
				new CityDeaths.Dead { Profession = Profession.Merchant, NPC = true, Dvergr = true, Name = "Alice", Tag = 638000000000000000L, SpouseTag = -7L, Time = 637000000000000000L, HandedOn = true },
				new CityDeaths.Dead { Profession = Profession.Jarl, NPC = false, Name = "", Tag = 0L, SpouseTag = 0L, HandedOn = false }
			};
			Assert.Equal(dead, CityDeaths.Decode(CityDeaths.Encode(dead)));
		}

		/// <summary>
		/// Checks that no dead are read from nothing, or from bytes cut short
		/// </summary>
		[Fact]
		public void ReadsNoneFromWhatCantBeRead()
		{
			Assert.Empty(CityDeaths.Decode(null));
			Assert.Empty(CityDeaths.Decode(new byte[0]));
			byte[] bytes = CityDeaths.Encode(new List<CityDeaths.Dead> { Handed("Alice", 1L, 2L) });
			System.Array.Resize(ref bytes, bytes.Length - 1);
			Assert.Empty(CityDeaths.Decode(bytes));
		}

		/// <summary>
		/// Checks that a spouse who dies as well is no longer waited for, while others are
		/// </summary>
		[Fact]
		public void ACoupleBothDeadWaitForNoOne()
		{
			List<CityDeaths.Dead> kept = new List<CityDeaths.Dead>();
			CityDeaths.Note(kept, Handed("Alice", 1L, 2L));
			CityDeaths.Note(kept, Handed("Astrid", 5L, 6L));
			CityDeaths.Note(kept, Handed("Jane", 2L, 1L));
			Assert.Equal("Astrid", Assert.Single(kept).Name);
		}

		/// <summary>
		/// Checks that a couple whose places are still to be handed on are both kept until they are, and that a dead
		/// viking with no tag matches no one
		/// </summary>
		[Fact]
		public void KeepsACoupleUntilTheirPlacesAreHandedOn()
		{
			CityDeaths.Dead alice = Handed("Alice", 1L, 2L);
			CityDeaths.Dead jane = Handed("Jane", 2L, 1L);
			alice.HandedOn = false;
			jane.HandedOn = false;
			List<CityDeaths.Dead> kept = new List<CityDeaths.Dead>();
			CityDeaths.Note(kept, alice);
			CityDeaths.Note(kept, jane);
			CityDeaths.Note(kept, Handed("Astrid", 0L, 0L));
			CityDeaths.Note(kept, Handed("Sigrid", 0L, 0L));
			Assert.Equal(4, kept.Count);
		}

		/// <summary>
		/// Makes a dead viking whose place is still to be handed on
		/// </summary>
		/// <param name="profession">Its profession</param>
		/// <param name="tag">Its tag</param>
		/// <param name="spouse">Its spouse's tag, or 0</param>
		/// <returns>The dead viking</returns>
		private static CityDeaths.Dead Waiting(Profession profession, long tag, long spouse)
		{
			return(new CityDeaths.Dead { Profession = profession, Name = "Jane", Tag = tag, SpouseTag = spouse, Time = 1000L });
		}

		/// <summary>
		/// Checks that a married viking's place waits CoupleWait, and through a raid however long, while an unmarried
		/// one's and one handed on don't
		/// </summary>
		[Fact]
		public void OnlyAMarriedVikingsPlaceWaits()
		{
			CityDeaths.Dead married = Waiting(Profession.Baker, 1L, 2L);
			long after = married.Time + NetTime.Ticks(CityDeaths.CoupleWait);
			Assert.True(CityDeaths.Waits(married, after - 1L, false));
			Assert.False(CityDeaths.Waits(married, after, false));
			Assert.True(CityDeaths.Waits(married, after * 10L, true));
			Assert.False(CityDeaths.Waits(Waiting(Profession.Baker, 1L, 0L), 1000L, true));
			Assert.False(CityDeaths.Waits(Handed("Alice", 1L, 2L), 0L, true));
		}

		/// <summary>
		/// Checks that an unmarried viking's place is handed on at once, a married one's only while the city is still
		/// getting its first vikings, and neither's twice
		/// </summary>
		[Fact]
		public void HandsOnAnUnmarriedVikingsPlaceAtOnce()
		{
			CityDeaths.Dead married = Waiting(Profession.Baker, 1L, 2L);
			Assert.True(CityDeaths.AtOnce(Waiting(Profession.Baker, 1L, 0L), true));
			Assert.False(CityDeaths.AtOnce(married, true));
			Assert.True(CityDeaths.AtOnce(married, false));
			Assert.False(CityDeaths.AtOnce(Handed("Alice", 1L, 0L), true));
			Assert.False(CityDeaths.AtOnce(Handed("Alice", 1L, 2L), false));
		}

		/// <summary>
		/// Checks that a couple both waiting are taken out together, whoever died first, and the others are left
		/// </summary>
		[Fact]
		public void TakesACoupleWhoDiedTogether()
		{
			List<CityDeaths.Dead> dead = new List<CityDeaths.Dead> { Waiting(Profession.Hunter, 2L, 1L), Waiting(Profession.Smith, 3L, 4L), Waiting(Profession.Baker, 1L, 2L), Waiting(Profession.Watch, 0L, 0L), Waiting(Profession.Watch, 0L, 0L) };
			Assert.True(CityDeaths.TakeCouple(dead, out CityDeaths.Dead first, out CityDeaths.Dead second));
			Assert.Equal(Profession.Hunter, first.Profession);
			Assert.Equal(Profession.Baker, second.Profession);
			Assert.Equal(3, dead.Count);
			Assert.False(CityDeaths.TakeCouple(dead, out first, out second));
			Assert.Equal(3, dead.Count);
		}

		/// <summary>
		/// Checks that once one of a couple's places is handed on, the other's death is settled alone - but for a Jarl
		/// whose spouse died before them, since the spouse's place was only left empty
		/// </summary>
		[Fact]
		public void ACoupleIsSettledTogetherOnlyBeforeAnyoneTakesAPlace()
		{
			CityDeaths.Dead spouse = Handed("Alice", 1L, 2L);
			Assert.False(CityDeaths.DiedTogether(spouse, Waiting(Profession.Baker, 2L, 1L)));
			Assert.True(CityDeaths.DiedTogether(spouse, Waiting(Profession.Jarl, 2L, 1L)));
			Assert.True(CityDeaths.DiedTogether(Waiting(Profession.Jarl, 2L, 1L), spouse));
			CityDeaths.Dead jarl = Waiting(Profession.Jarl, 2L, 1L);
			jarl.HandedOn = true;
			Assert.False(CityDeaths.DiedTogether(jarl, Waiting(Profession.Hunter, 1L, 2L)));
			Assert.False(CityDeaths.DiedTogether(jarl, spouse));
		}

		/// <summary>
		/// Checks that only the latest dead are kept
		/// </summary>
		[Fact]
		public void KeepsTheLatest()
		{
			List<CityDeaths.Dead> kept = new List<CityDeaths.Dead>();
			for (int i = 1; i <= CityDeaths.MaxKept + 2; i++)
			{
				CityDeaths.Note(kept, Handed("Alice", i, 1000L + i));
			}
			Assert.Equal(CityDeaths.MaxKept, kept.Count);
			Assert.Equal(3L, kept[0].Tag);
		}

		/// <summary>
		/// Checks that a viking kept out of the world gives the city its profession, kind and spouse, and one that was
		/// never a city's gives none
		/// </summary>
		[Fact]
		public void ReadsAVikingKeptOutOfTheWorld()
		{
			VillageDeparted.VikingValues values = new VillageDeparted.VikingValues();
			values.Ints.Add(new KeyValuePair<int, int>(CityProfessions.ProfessionKey, (int)Profession.Merchant));
			values.Ints.Add(new KeyValuePair<int, int>(VillageDeparted.PrefabValueKey, VikingCore.NPCPrefabHash));
			values.Longs.Add(new KeyValuePair<int, long>("kriona.VikingVillages.linkTag".GetStableHashCode(), 11L));
			values.Longs.Add(new KeyValuePair<int, long>(CityMarriage.Spouse.TagKeyOnLink, 12L));
			CityDeaths.Dead dead = CityDeaths.Of(VillageDeparted.Decode(VillageDeparted.Encode(values, new HashSet<int>())), "Alice");
			Assert.Equal(new CityDeaths.Dead { Profession = Profession.Merchant, NPC = true, Name = "Alice", Tag = 11L, SpouseTag = 12L }, dead);
			Assert.Equal(new CityDeaths.Dead { Profession = Profession.None, Name = "Jane" }, CityDeaths.Of(new VillageDeparted.VikingValues(), "Jane"));
		}
	}
}
