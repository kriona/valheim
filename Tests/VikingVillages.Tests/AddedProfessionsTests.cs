using System;
using System.Collections.Generic;
using Xunit;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the professions other mods add to cities
	/// </summary>
	public class AddedProfessionsTests
	{
		/// <summary>
		/// Describes a profession that can be added
		/// </summary>
		/// <param name="id">Its ID</param>
		/// <param name="name">Its name</param>
		/// <returns>The profession</returns>
		private static VikingProfession Potter(string id = "mymod.potter", string name = "Potter")
		{
			return(new VikingProfession(id, name));
		}

		/// <summary>
		/// Checks an added profession has what its mod set, and doesn't change with what the mod sets after
		/// </summary>
		[Fact]
		public void AProfessionKeepsWhatItsModSet()
		{
			AddedProfessions professions = new AddedProfessions();
			VikingProfession potter = Potter();
			potter.Count = 3;
			potter.Who = VikingKinds.PC;
			potter.Building = " Pottery ";
			potter.RisesEarly = true;
			potter.Range = VikingRange.CityAndFarms;
			potter.Chores = VikingChores.Lights;
			Assert.Null(professions.Add(potter));
			potter.Count = 1;
			AddedProfessions.Entry added = Assert.Single(professions.Professions);
			Assert.Equal("Potter", added.Name);
			Assert.Equal(3, added.Count);
			Assert.False(added.NPC);
			Assert.Equal("Pottery", added.Building);
			Assert.True(added.RisesEarly);
			Assert.Equal(CityRange.Range.CityAndFarm, added.Range);
			Assert.Equal(new[] { "mymod.potter" }, professions.Ids());
			Assert.Same(added, professions.Of(added.Number));
			Assert.Same(added, professions.WithId("MyMod.Potter"));
			Assert.Same(added, professions.Named("POTTER"));
		}

		/// <summary>
		/// Checks a profession cities couldn't have is turned down
		/// </summary>
		[Fact]
		public void AProfessionThatCantBeHadIsTurnedDown()
		{
			AddedProfessions professions = new AddedProfessions();
			Assert.Null(professions.Add(Potter("mymod.glassblower", "Glass Blower")));
			Assert.NotNull(professions.Add(null));
			Assert.NotNull(professions.Add(Potter("potter")));
			Assert.NotNull(professions.Add(Potter("mymod.potter:2")));
			Assert.NotNull(professions.Add(Potter("MYMOD.GLASSBLOWER")));
			Assert.NotNull(professions.Add(Potter(name: " ")));
			Assert.NotNull(professions.Add(Potter(name: "farmguard")));
			Assert.NotNull(professions.Add(Potter(name: "GlassBlower")));
			foreach (int count in new[] { 0, -1, AddedProfessions.CountMost + 1 })
			{
				VikingProfession potter = Potter();
				potter.Count = count;
				Assert.NotNull(professions.Add(potter));
			}
			foreach (VikingKinds who in new[] { VikingKinds.Vikings, VikingKinds.Dvergr, (VikingKinds)0 })
			{
				VikingProfession potter = Potter();
				potter.Who = who;
				Assert.NotNull(professions.Add(potter));
			}
			VikingProfession nowhere = Potter();
			nowhere.Range = (VikingRange)9;
			Assert.NotNull(professions.Add(nowhere));
			Assert.Single(professions.Professions);
		}

		/// <summary>
		/// Checks a profession's number, which worlds are saved with, stays the same whatever its ID's case, is none of the
		/// city's own, and leaves room for a number one higher
		/// </summary>
		[Fact]
		public void ItsNumberNeverChanges()
		{
			Profession number = AddedProfessions.NumberOf("mymod.potter");
			Assert.Equal(number, AddedProfessions.NumberOf("MyMod.Potter"));
			Assert.NotEqual(number, AddedProfessions.NumberOf("mymod.tanner"));
			foreach (string id in new[] { "mymod.potter", "mymod.tanner", "example.priest", "a.b" })
			{
				Assert.True(AddedProfessions.IsAdded(AddedProfessions.NumberOf(id)));
				Assert.InRange((int)AddedProfessions.NumberOf(id), 0x20000000, int.MaxValue - 1);
			}
			foreach (Profession own in Enum.GetValues(typeof(Profession)))
			{
				Assert.False(AddedProfessions.IsAdded(own));
			}
		}

		/// <summary>
		/// Checks what a city notes of its professions reads back the same, without their mods
		/// </summary>
		[Fact]
		public void WhatACityNotesReadsBack()
		{
			AddedProfessions professions = new AddedProfessions();
			Assert.Equal("", professions.Write());
			VikingProfession guard = Potter("mymod.guide", "Guide");
			guard.Who = VikingKinds.PC;
			guard.Count = 2;
			Assert.Null(professions.Add(Potter()));
			Assert.Null(professions.Add(guard));
			Assert.Equal("mymod.potter:1:NPC;mymod.guide:2:PC", professions.Write());
			List<CityProfessions.Slot> slots = AddedProfessions.Read(professions.Write());
			Assert.Equal(2, slots.Count);
			Assert.Equal(AddedProfessions.NumberOf("mymod.potter"), slots[0].Profession);
			Assert.True(slots[0].NPC);
			Assert.Equal(1, slots[0].Count);
			Assert.Equal(AddedProfessions.NumberOf("mymod.guide"), slots[1].Profession);
			Assert.False(slots[1].NPC);
			Assert.Equal(2, slots[1].Count);
		}

		/// <summary>
		/// Checks a note that isn't written as it should be gives only the professions that are
		/// </summary>
		/// <param name="noted">The note</param>
		/// <param name="count">How many professions it gives</param>
		[Theory]
		[InlineData("", 0)]
		[InlineData(";;", 0)]
		[InlineData("mymod.potter", 0)]
		[InlineData("mymod.potter:x:NPC", 0)]
		[InlineData("mymod.potter:0:NPC", 0)]
		[InlineData(":1:NPC", 0)]
		[InlineData("mymod.potter:1:NPC;junk", 1)]
		public void ABrokenNoteIsReadAsFarAsItGoes(string noted, int count)
		{
			Assert.Equal(count, AddedProfessions.Read(noted).Count);
		}

		/// <summary>
		/// Checks a city has places for its added professions besides its own, while its kind has none
		/// </summary>
		[Fact]
		public void ACityHasPlacesForThem()
		{
			int population = CityKind.Plains.Population;
			CityKind city = CityKind.Plains.With("mymod.potter:2:NPC;mymod.guide:1:PC");
			Assert.Equal(population + 3, city.Population);
			Assert.Equal(CityKind.Plains.NPCs + 2, city.NPCs);
			Assert.Equal(CityKind.Plains.SharedSleepers + 3, city.SharedSleepers);
			Assert.Equal(CityKind.Plains.PerShift, city.PerShift);
			Assert.Equal(2, city.CountOf(AddedProfessions.NumberOf("mymod.potter"), true));
			Assert.Equal(CityKind.Plains.Id, city.Id);
			Assert.Same(city, CityKind.Plains.With("mymod.potter:2:NPC;mymod.guide:1:PC"));
			Assert.Same(CityKind.Plains, CityKind.Plains.With(""));
			Assert.Equal(population, CityKind.Plains.Population);
		}

		/// <summary>
		/// Checks a profession helps only with the chores its mod gave it
		/// </summary>
		[Fact]
		public void ItHelpsWithItsChores()
		{
			AddedProfessions professions = new AddedProfessions();
			VikingProfession potter = Potter();
			potter.Chores = VikingChores.Repairs | VikingChores.Chests;
			Assert.Null(professions.Add(potter));
			Profession number = AddedProfessions.NumberOf("mymod.potter");
			List<CityChores.Chore> taken = new List<CityChores.Chore>();
			foreach (CityChores.Chore chore in Enum.GetValues(typeof(CityChores.Chore)))
			{
				if (professions.Takes(number, chore))
				{
					taken.Add(chore);
				}
			}
			Assert.Equal(4, taken.Count);
			Assert.Contains(CityChores.Chore.Repair, taken);
			Assert.Contains(CityChores.Chore.Snow, taken);
			Assert.Contains(CityChores.Chore.Fire, taken);
			Assert.Contains(CityChores.Chore.Sort, taken);
			Assert.False(professions.Takes(Profession.Smith, CityChores.Chore.Repair));
		}

		/// <summary>
		/// Checks a profession works in its building, numbered or not, and in no other
		/// </summary>
		[Fact]
		public void ItWorksInItsBuilding()
		{
			AddedProfessions professions = new AddedProfessions();
			VikingProfession potter = Potter();
			potter.Building = "Pottery";
			Assert.Null(professions.Add(potter));
			Assert.Null(professions.Add(Potter("mymod.guide", "Guide")));
			Profession number = AddedProfessions.NumberOf("mymod.potter");
			Assert.True(professions.WorksIn(number, "Pottery"));
			Assert.True(professions.WorksIn(number, "pottery2"));
			Assert.False(professions.WorksIn(number, "Bakery"));
			Assert.False(professions.WorksIn(AddedProfessions.NumberOf("mymod.guide"), "Pottery"));
			Assert.True(professions.HasWorker("Pottery"));
			Assert.False(professions.HasWorker("Bakery"));
		}

		/// <summary>
		/// Checks a viking whose profession's mod is gone lives an ordinary day inside the walls, with no chores
		/// </summary>
		[Fact]
		public void WithoutItsModItIsTownsfolk()
		{
			Profession gone = AddedProfessions.NumberOf("mymod.gone");
			Assert.Equal(CityProfessions.UnknownName, CityProfessions.Name(gone));
			Assert.Equal(CityRange.Range.City, CityRange.Of(gone));
			Assert.Equal(CitySchedule.LateMost, CitySchedule.LateMostOf(gone));
			Assert.Equal(CitySchedule.Activity.Sleep, CitySchedule.OnTime(gone, CityProfessions.Shift.Morning, 5.5f));
			Assert.False(CityChores.Takes(gone, CityChores.Chore.Repair));
			Assert.False(CityHomes.WorksIn(gone, "Bakery"));
			Assert.Equal(CityDesigns.BarracksName, CityHomes.DesignFor(gone, false));
		}
	}
}
