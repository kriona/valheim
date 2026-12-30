using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the beds that brought a village its vikings are written and read, how the building a bed stands in is
	/// worked out from the walls around it, and which beds a prop bed is swapped for
	/// </summary>
	/// <remarks>
	/// Runs apart from the other tests that make ZDOIDs, since ZDOID keeps a table of user IDs that isn't safe to add to
	/// from tests running at once
	/// </remarks>
	[Collection("ZDOID")]
	public class VillageBedsTests
	{
		/// <summary>
		/// Checks that beds read back with everything they were written with, in the order they were written
		/// </summary>
		[Fact]
		public void BedsReadBackWhole()
		{
			List<VillageBeds.NotedBed> beds = TwoBeds();
			Assert.True(VillageBeds.TryDecodeBeds(VillageBeds.EncodeBeds(beds), out List<VillageBeds.NotedBed> read));
			Assert.Equal(2, read.Count);
			for (int i = 0; i < beds.Count; i++)
			{
				Assert.Equal(beds[i].Id, read[i].Id);
				Assert.Equal(beds[i].Position, read[i].Position);
				Assert.Equal(beds[i].Added, read[i].Added);
				Assert.Equal(beds[i].House.Center, read[i].House.Center);
				Assert.Equal(beds[i].House.HalfSize, read[i].House.HalfSize);
			}
		}

		/// <summary>
		/// Checks that a village's viking can be given any free bed as its own, and a city's only one in its home that
		/// isn't the barracks' or the taverns' shared beds or the Player House's
		/// </summary>
		[Fact]
		public void CityBedsGivenOnlyAtHome()
		{
			Assert.True(VillageBeds.Assignable(false, null, false));
			Assert.True(VillageBeds.Assignable(false, CityDesigns.BarracksName, true));
			Assert.True(VillageBeds.Assignable(true, "Bakery", true));
			Assert.False(VillageBeds.Assignable(true, CityDesigns.TavernName + "_2", true));
			Assert.False(VillageBeds.Assignable(true, CityDesigns.BarracksName, true));
			Assert.False(VillageBeds.Assignable(true, CityDesigns.TavernName, false));
			Assert.False(VillageBeds.Assignable(true, "Bakery", false));
			Assert.False(VillageBeds.Assignable(true, CityHomes.PlayerHouseName, true));
		}

		/// <summary>
		/// Checks that the bed a Bed sign marks goes to the one who works in its building - the Tavernkeeper in either
		/// tavern, each shopkeeper in their own shop and the Jarl in the Jarl's house - and that no one works in the
		/// barracks or the Player House, where a Bed sign marks no one's bed
		/// </summary>
		[Fact]
		public void MarkedBedsGoToWhoWorksThere()
		{
			Assert.True(CityHomes.WorksIn(CityProfessions.Profession.Tavernkeeper, CityDesigns.TavernName));
			Assert.True(CityHomes.WorksIn(CityProfessions.Profession.Tavernkeeper, CityDesigns.TavernName + "_2"));
			Assert.True(CityHomes.WorksIn(CityProfessions.Profession.Baker, "Bakery"));
			Assert.True(CityHomes.WorksIn(CityProfessions.Profession.Smith, CityHomes.SmithName));
			Assert.True(CityHomes.WorksIn(CityProfessions.Profession.Jarl, "Jarl"));
			Assert.False(CityHomes.WorksIn(CityProfessions.Profession.Farmer, CityDesigns.TavernName));
			Assert.False(CityHomes.WorksIn(CityProfessions.Profession.Baker, "Brewery"));
			Assert.False(CityHomes.WorksIn(CityProfessions.Profession.Watch, CityDesigns.BarracksName));
			Assert.False(CityHomes.WorksIn(CityProfessions.Profession.Tavernkeeper, null));
			Assert.True(CityHomes.HasWorker(CityDesigns.TavernName));
			Assert.True(CityHomes.HasWorker("Weaver"));
			Assert.False(CityHomes.HasWorker(CityDesigns.BarracksName));
			Assert.False(CityHomes.HasWorker(CityHomes.PlayerHouseName));
			Assert.False(CityHomes.HasWorker(null));
		}

		/// <summary>
		/// Checks which of a city's two taverns a viking calls home - a Tavernkeeper the one with no Tavernkeeper, however
		/// many others live there, and anyone who doesn't work in it, or a Tavernkeeper with as many in each, the one the
		/// fewest call home
		/// </summary>
		/// <param name="firstWorkers">How many Tavernkeepers call the first tavern home, 0 for another viking</param>
		/// <param name="firstVikings">How many vikings do in all</param>
		/// <param name="secondWorkers">How many Tavernkeepers call the second tavern home, 0 for another viking</param>
		/// <param name="secondVikings">How many vikings do in all</param>
		/// <param name="expected">The tavern it calls home, 0 or 1</param>
		[Theory]
		[InlineData(1, 1, 0, 4, 1)]
		[InlineData(0, 4, 1, 1, 0)]
		[InlineData(0, 3, 0, 2, 1)]
		[InlineData(1, 2, 1, 3, 0)]
		[InlineData(0, 2, 0, 2, 0)]
		public void HomeIsTheTavernWithTheFewestWorkersFirst(int firstWorkers, int firstVikings, int secondWorkers, int secondVikings, int expected)
		{
			Assert.Equal(expected, CityHomes.PickHome(new List<(int Workers, int Vikings)> { (firstWorkers, firstVikings), (secondWorkers, secondVikings) }));
		}

		/// <summary>
		/// Checks that a viking whose building the city doesn't have gets none
		/// </summary>
		[Fact]
		public void NoHomeWithNoBuilding()
		{
			Assert.Equal(-1, CityHomes.PickHome(new List<(int Workers, int Vikings)>()));
		}

		/// <summary>
		/// Checks how many of a full city's Adventurers a barracks has room for through the night, by its beds and how many
		/// of the city's Hunters married into houses - all 7 in the city's 36 beds, and 3 in 29 with no Hunter married,
		/// since the Watch asleep at once and the rest need 26 - and that the count is the same whichever hour of the night
		/// an Adventurer goes to bed
		/// </summary>
		/// <param name="beds">How many beds the barracks has</param>
		/// <param name="married">How many Hunters live in a spouse's house</param>
		/// <param name="hour">The hour the Adventurers go to bed</param>
		/// <param name="expected">How many of the 7 get a bed in the barracks</param>
		[Theory]
		[InlineData(BarracksBeds, 0, 22f, 7)]
		[InlineData(BarracksBeds, 0, 23.75f, 7)]
		[InlineData(BarracksBeds, 0, 3f, 7)]
		[InlineData(29, 0, 22f, 3)]
		[InlineData(29, 0, 23.75f, 3)]
		[InlineData(29, 0, 3f, 3)]
		[InlineData(29, 2, 22f, 5)]
		[InlineData(29, 4, 22f, 7)]
		public void AdventurersTakeBarracksBedsLast(int beds, int married, float hour, int expected)
		{
			CityProfessions.Profession[] spouses = new CityProfessions.Profession[married];
			System.Array.Fill(spouses, CityProfessions.Profession.Hunter);
			Assert.Equal(expected, AdventurersInBarracks(beds, spouses, 7, hour));
		}

		/// <summary>
		/// How many beds the city's barracks has
		/// </summary>
		private const int BarracksBeds = 36;

		/// <summary>
		/// Checks that whoever a new city's Jarl and shopkeepers marry, the taverns' 12 shared beds hold the NPC vikings not
		/// married, the Adventurers the barracks has no bed for and 3 guests, with at least 2 beds left for players
		/// </summary>
		[Fact]
		public void BedsFitWhoeverMarries()
		{
			for (int seed = 1; seed <= 500; seed++)
			{
				System.Func<int, int> pick = CityLayoutTests.Seeded(seed);
				CityProfessions.Profession[] spouses = CityMarriage.PickSpouses(CityKind.Plains, CityMarriage.PickJarlSpouse(CityKind.Plains, pick), null, pick);
				int adventurers = 0;
				int npcs = 0;
				foreach (CityProfessions.Slot slot in CityKind.Plains.Slots)
				{
					if (!CityMarriage.IsCandidate(slot.Profession, slot.NPC))
					{
						continue;
					}
					int unmarried = slot.Count - System.Array.FindAll(spouses, (CityProfessions.Profession spouse) => spouse == slot.Profession).Length;
					npcs += (slot.NPC ? unmarried : 0);
					adventurers += ((slot.Profession == CityProfessions.Profession.Adventurer) ? unmarried : 0);
				}
				Assert.InRange(npcs + adventurers - AdventurersInBarracks(BarracksBeds, spouses, adventurers, 22f) + 3, 0, 10);
			}
		}

		/// <summary>
		/// Counts the Adventurers a full city's barracks has room for through the night
		/// </summary>
		/// <param name="beds">How many beds the barracks has</param>
		/// <param name="spouses">The professions of those who live in a spouse's house instead</param>
		/// <param name="adventurers">How many Adventurers live in the barracks</param>
		/// <param name="hour">The hour the Adventurers go to bed</param>
		/// <returns>How many of them get a bed there</returns>
		private static int AdventurersInBarracks(int beds, CityProfessions.Profession[] spouses, int adventurers, float hour)
		{
			List<KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>> others = BarracksVikings(spouses);
			float hours = CitySchedule.UntilPartEnd(CityProfessions.Profession.Adventurer, CityProfessions.Shift.Morning, hour);
			int held = 0;
			while (held < adventurers && CityHomes.SparesBarracksBed(beds, held, others, hour, hours))
			{
				held++;
			}
			return(held);
		}

		/// <summary>
		/// Checks that a barracks with no beds spares none, and that one with a single bed spares it only with no one else
		/// living there who sleeps while the Adventurer does
		/// </summary>
		[Fact]
		public void BarracksSparesOnlyWhatIsLeft()
		{
			List<KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>> others = new List<KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>>();
			Assert.False(CityHomes.SparesBarracksBed(0, 0, others, 22f, 8f));
			Assert.True(CityHomes.SparesBarracksBed(1, 0, others, 22f, 8f));
			Assert.False(CityHomes.SparesBarracksBed(1, 1, others, 22f, 8f));
			others.Add(new KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>(CityProfessions.Profession.Watch, CityProfessions.Shift.Night));
			Assert.True(CityHomes.SparesBarracksBed(1, 0, others, 22f, 8f));
			// The Afternoon shift goes to bed at midnight, after the Adventurer
			others.Add(new KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>(CityProfessions.Profession.Watch, CityProfessions.Shift.Afternoon));
			Assert.False(CityHomes.SparesBarracksBed(1, 0, others, 22f, 8f));
			Assert.True(CityHomes.SparesBarracksBed(1, 0, others, 22f, 1f));
		}

		/// <summary>
		/// Lists the vikings of a full city who live in the barracks, but its Adventurers
		/// </summary>
		/// <param name="spouses">The professions of those who live in a spouse's house instead, a Forager's an NPC viking's</param>
		/// <returns>Each one's profession and shift</returns>
		private static List<KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>> BarracksVikings(CityProfessions.Profession[] spouses)
		{
			List<KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>> vikings = new List<KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>>();
			foreach (CityProfessions.Slot slot in CityKind.Plains.Slots)
			{
				if (slot.NPC || slot.Profession == CityProfessions.Profession.Adventurer)
				{
					continue;
				}
				int married = (CityMarriage.IsCandidate(slot.Profession, slot.NPC) ? System.Array.FindAll(spouses, (CityProfessions.Profession spouse) => spouse == slot.Profession).Length : 0);
				int count = slot.Count - married;
				for (int i = 0; i < count; i++)
				{
					vikings.Add(new KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>(slot.Profession, (CityProfessions.Shift)(i % CityProfessions.Shifts)));
				}
			}
			return(vikings);
		}

		/// <summary>
		/// Checks that a player may claim a village's beds, but in a city only those in its Player House once it's sold
		/// </summary>
		[Fact]
		public void CityBedsNotClaimable()
		{
			Assert.True(CityHomes.PlayerMayClaim(false, false));
			Assert.True(CityHomes.PlayerMayClaim(true, true));
			Assert.False(CityHomes.PlayerMayClaim(true, false));
		}

		/// <summary>
		/// Checks that beds written the first way - their count, then each one's ZDO and where it stands - read back
		/// with no house added for them
		/// </summary>
		[Fact]
		public void FirstWayBedsReadWithNoHouse()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(2);
			pkg.Write(new ZDOID(5L, 11u));
			pkg.Write(new Vector3(10.5f, 31.25f, -7.75f));
			pkg.Write(new ZDOID(7L, 3u));
			pkg.Write(new Vector3(-100f, 0f, 250f));
			Assert.True(VillageBeds.TryDecodeBeds(pkg.GetArray(), out List<VillageBeds.NotedBed> read));
			Assert.Equal(2, read.Count);
			Assert.Equal(new ZDOID(5L, 11u), read[0].Id);
			Assert.Equal(new Vector3(10.5f, 31.25f, -7.75f), read[0].Position);
			Assert.Equal(new ZDOID(7L, 3u), read[1].Id);
			Assert.Equal(new Vector3(-100f, 0f, 250f), read[1].Position);
			foreach (VillageBeds.NotedBed bed in read)
			{
				Assert.False(bed.Added);
				Assert.Equal(Vector3.zero, bed.House.Center);
				Assert.Equal(0f, bed.House.HalfSize);
			}
		}

		/// <summary>
		/// Checks that no beds read back as none
		/// </summary>
		[Fact]
		public void NoBedsReadBackAsNone()
		{
			Assert.True(VillageBeds.TryDecodeBeds(VillageBeds.EncodeBeds(new List<VillageBeds.NotedBed>()), out List<VillageBeds.NotedBed> read));
			Assert.Empty(read);
		}

		/// <summary>
		/// Checks that no beds written the first way, as a count of 0, read as none
		/// </summary>
		[Fact]
		public void FirstWayNoBedsReadAsNone()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(0);
			Assert.True(VillageBeds.TryDecodeBeds(pkg.GetArray(), out List<VillageBeds.NotedBed> read));
			Assert.Empty(read);
		}

		/// <summary>
		/// Checks that beds cut short read as none, rather than as some of them or failing
		/// </summary>
		/// <param name="cut">How many bytes are cut off the end</param>
		[Theory]
		[InlineData(1)]
		[InlineData(4)]
		[InlineData(30)]
		public void BedsCutShortReadAsNone(int cut)
		{
			byte[] bytes = VillageBeds.EncodeBeds(TwoBeds());
			byte[] shortened = new byte[bytes.Length - cut];
			System.Array.Copy(bytes, shortened, shortened.Length);
			Assert.False(VillageBeds.TryDecodeBeds(shortened, out List<VillageBeds.NotedBed> read));
			Assert.Empty(read);
		}

		/// <summary>
		/// Checks that a list with too few bytes for its first number reads as none
		/// </summary>
		[Fact]
		public void TooFewBytesReadAsNone()
		{
			Assert.False(VillageBeds.TryDecodeBeds(new byte[] { 1, 2 }, out List<VillageBeds.NotedBed> read));
			Assert.Empty(read);
		}

		/// <summary>
		/// Checks that a bed with fewer walls found around it than it takes to be a building gets the smallest house,
		/// around where the rays were cast from, at the height of its floor
		/// </summary>
		[Fact]
		public void TooFewWallsGiveTheSmallestHouse()
		{
			List<Vector3> walls = Square(new Vector3(100f, 6f, 200f), 6f);
			walls.RemoveAt(walls.Count - 1);
			VillagePaths.House house = VillageBeds.FitHouse(walls, new Vector3(101f, 6f, 199f), 5f);
			Assert.Equal(new Vector3(101f, 5f, 199f), house.Center);
			Assert.Equal(2f, house.HalfSize);
		}

		/// <summary>
		/// Checks that a bed with walls found all round it gets a house centered on them, at the height of its floor,
		/// reaching half a meter past the farthest of them
		/// </summary>
		[Fact]
		public void WallsAllRoundGiveAHouseAroundThem()
		{
			List<Vector3> walls = Square(new Vector3(100f, 6f, 200f), 4f);
			VillagePaths.House house = VillageBeds.FitHouse(walls, new Vector3(101f, 6f, 199f), 5f);
			Assert.Equal(new Vector3(100f, 5f, 200f), house.Center);
			Assert.Equal(4.5f, house.HalfSize);
		}

		/// <summary>
		/// Checks that a house is kept from 2 to 12 meters across each way from its middle, however near or far its walls
		/// are
		/// </summary>
		/// <param name="half">How far the walls are from the middle each way, in meters</param>
		/// <param name="expected">How far the house reaches from its middle</param>
		[Theory]
		[InlineData(1f, 2f)]
		[InlineData(1.5f, 2f)]
		[InlineData(4f, 4.5f)]
		[InlineData(11.5f, 12f)]
		[InlineData(15f, 12f)]
		public void HouseSizeIsClamped(float half, float expected)
		{
			VillagePaths.House house = VillageBeds.FitHouse(Square(Vector3.zero, half), Vector3.zero, 0f);
			Assert.Equal(expected, house.HalfSize);
		}

		/// <summary>
		/// Checks that more walls found on one side of a bed than the other pull the house's middle toward them, and the
		/// house reaches the walls on the far side
		/// </summary>
		[Fact]
		public void UnevenWallsShiftTheMiddle()
		{
			List<Vector3> walls = new List<Vector3>();
			foreach (float z in new[] { -2f, -1f, 0f, 0f, 1f, 2f })
			{
				walls.Add(new Vector3(104f, 6f, 200f + z));
			}
			foreach (float z in new[] { -1f, -1f, 1f, 1f })
			{
				walls.Add(new Vector3(96f, 6f, 200f + z));
			}
			VillagePaths.House house = VillageBeds.FitHouse(walls, new Vector3(100f, 6f, 200f), 5f);
			// The middle is (6 * 104 + 4 * 96) / 10 = 100.8 east, 4.8 from the far walls
			Assert.Equal(100.8f, house.Center.x, 0.001f);
			Assert.Equal(5f, house.Center.y);
			Assert.Equal(200f, house.Center.z, 0.001f);
			Assert.Equal(5.3f, house.HalfSize, 0.001f);
		}

		/// <summary>
		/// Checks that a prop bed is swapped for its own kind named without "prop_" in any case, then with "piece_"
		/// before that, then the plain wood bed
		/// </summary>
		/// <param name="name">The prop's prefab name</param>
		/// <param name="bare">Its name without "prop_"</param>
		[Theory]
		[InlineData("prop_bed02", "bed02")]
		[InlineData("PROP_Bed", "Bed")]
		[InlineData("Prop_bed_rug", "bed_rug")]
		[InlineData("bed_rug", "bed_rug")]
		[InlineData("my_prop_bed", "my_prop_bed")]
		public void CandidatesDropThePropPrefix(string name, string bare)
		{
			Assert.Equal(new[] { bare, "piece_" + bare, "bed" }, VillageBeds.BedCandidates(name));
		}

		/// <summary>
		/// Checks that a prop bed is something that can be broken with "bed" in its name and no bed in it, so a bed's
		/// placement effect, a real bed and other props aren't
		/// </summary>
		/// <param name="name">The prefab's name</param>
		/// <param name="isBed">Whether it has a bed in it</param>
		/// <param name="breaks">Whether it can be broken</param>
		/// <param name="expected">Whether it's a prop bed</param>
		[Theory]
		[InlineData("goblin_bed", false, true, true)]
		[InlineData("prop_bed02", false, true, true)]
		[InlineData("Morkhalla_Bedroll1", false, true, true)]
		[InlineData("vfx_Place_bed", false, false, false)]
		[InlineData("bed", true, true, false)]
		[InlineData("dvergrprops_bed", true, true, false)]
		[InlineData("piece_chest_wood", false, true, false)]
		public void PropBedsCanBeBrokenAndAreNoBeds(string name, bool isBed, bool breaks, bool expected)
		{
			Assert.Equal(expected, VillageBeds.IsPropBed(name, isBed, breaks));
		}

		/// <summary>
		/// Checks that a new bed goes to one of its kind over the village's head count, and that one of the other kind, or
		/// one with a bed that brought it, never keeps the bed from bringing another
		/// </summary>
		/// <param name="dvergr">Whether it's a Dvergr's bed</param>
		/// <param name="vikings">How many vikings the village has, Dvergr included</param>
		/// <param name="dvergrs">How many of them are Dvergr</param>
		/// <param name="heads">The village's head count</param>
		/// <param name="dvergrBeds">How many Dvergr's beds brought it one</param>
		/// <param name="expected">Whether there's one to give the bed to</param>
		[Theory]
		[InlineData(false, 5, 0, 5, 0, false)]
		[InlineData(false, 6, 0, 5, 0, true)]
		[InlineData(false, 6, 1, 5, 0, false)]
		[InlineData(false, 7, 1, 6, 1, true)]
		[InlineData(true, 6, 0, 5, 0, false)]
		[InlineData(true, 6, 1, 5, 0, true)]
		[InlineData(true, 7, 1, 6, 1, false)]
		[InlineData(true, 6, 1, 6, 0, false)]
		public void NewBedsGoToSparesOfTheirKind(bool dvergr, int vikings, int dvergrs, int heads, int dvergrBeds, bool expected)
		{
			Assert.Equal(expected, VillageBeds.HasSpare(dvergr, vikings, dvergrs, heads, dvergrBeds));
		}

		/// <summary>
		/// Checks that a bed only has those coming back of its own kind take it, and a dead viking's place either kind
		/// </summary>
		[Fact]
		public void ThoseComingBackTakeTheirKindsBeds()
		{
			foreach (int dvergr in new[] { Kriona.Vikings.VikingCore.PCDvergrPrefabHash, Kriona.Vikings.VikingCore.NPCDvergrPrefabHash })
			{
				Assert.True(VillageDeparted.IsKind(dvergr, true));
				Assert.False(VillageDeparted.IsKind(dvergr, false));
				Assert.True(VillageDeparted.IsKind(dvergr, null));
			}
			foreach (int viking in new[] { Kriona.Vikings.VikingCore.PCPrefabHash, Kriona.Vikings.VikingCore.NPCPrefabHash })
			{
				Assert.False(VillageDeparted.IsKind(viking, true));
				Assert.True(VillageDeparted.IsKind(viking, false));
				Assert.True(VillageDeparted.IsKind(viking, null));
			}
		}

		/// <summary>
		/// Makes two beds - one with a house added for it, and one without
		/// </summary>
		/// <returns>The beds</returns>
		private static List<VillageBeds.NotedBed> TwoBeds()
		{
			return(new List<VillageBeds.NotedBed>
			{
				new VillageBeds.NotedBed
				{
					Id = new ZDOID(5L, 11u),
					Position = new Vector3(10.5f, 31.25f, -7.75f),
					Added = true,
					House = new VillagePaths.House { Center = new Vector3(12f, 31f, -6f), HalfSize = 4.5f }
				},
				new VillageBeds.NotedBed
				{
					Id = new ZDOID(7L, 3u),
					Position = new Vector3(-100f, 0f, 250f),
					Added = false
				}
			});
		}

		/// <summary>
		/// Makes the ten walls a bed's rays find in a square room - one in the middle of each side, one in each corner and
		/// one more on each of two opposite sides, evenly around its middle
		/// </summary>
		/// <param name="middle">The room's middle</param>
		/// <param name="half">How far the walls are from the middle each way, in meters</param>
		/// <returns>The walls</returns>
		private static List<Vector3> Square(Vector3 middle, float half)
		{
			List<Vector3> walls = new List<Vector3>();
			float[,] offsets = { { 1f, 0f }, { -1f, 0f }, { 0f, 1f }, { 0f, -1f }, { 1f, 1f }, { 1f, -1f }, { -1f, 1f }, { -1f, -1f }, { 1f, 0.5f }, { -1f, -0.5f } };
			for (int i = 0; i < offsets.GetLength(0); i++)
			{
				walls.Add(middle + new Vector3(offsets[i, 0] * half, 0f, offsets[i, 1] * half));
			}
			return(walls);
		}
	}
}
