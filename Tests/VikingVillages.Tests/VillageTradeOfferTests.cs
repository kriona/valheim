using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what an NPC viking offers a player for its village - how many sets of what it wants it offers to buy, and
	/// writing the offer to a string and reading it back
	/// </summary>
	public class VillageTradeOfferTests
	{
		/// <summary>
		/// Checks that the viking offers to buy as many sets as it wants, its coins pay for and it can carry, whichever is
		/// fewest
		/// </summary>
		[Fact]
		public void BuysAsFarAsCoinsAndRoomGo()
		{
			Assert.Equal(3, VillageTradeOffer.WantedSets(3, 1000, 50, 500, 20));
			Assert.Equal(2, VillageTradeOffer.WantedSets(3, 100, 50, 500, 20));
			Assert.Equal(1, VillageTradeOffer.WantedSets(3, 1000, 50, 39, 20));
			Assert.Equal(0, VillageTradeOffer.WantedSets(3, 49, 50, 500, 20));
			Assert.Equal(3, VillageTradeOffer.WantedSets(3, 0, 0, 500, 20));
		}

		/// <summary>
		/// Checks that an offer reads back from its string as it was written
		/// </summary>
		[Fact]
		public void ReadsBackWhatWasWritten()
		{
			VillageTradeOffer offer = new VillageTradeOffer { Coins = 125 };
			offer.Sells.Add(new VillageTradeOffer.Line { Prefab = "Wood", Set = 50, Price = 50, Sets = 2 });
			offer.Sells.Add(new VillageTradeOffer.Line { Prefab = "Ruby", Set = 1, Price = 20, Sets = 3 });
			offer.Wants.Add(new VillageTradeOffer.Line { Prefab = "ArrowFlint", Set = 100, Price = 40, Sets = 1 });
			VillageTradeOffer read = VillageTradeOffer.Read(offer.Write());
			Assert.Equal(125, read.Coins);
			Assert.Equal(2, read.Sells.Count);
			Assert.Single(read.Wants);
			VillageTradeOffer.Line ruby = VillageTradeOffer.Find(read.Sells, "Ruby");
			Assert.NotNull(ruby);
			Assert.Equal(1, ruby.Set);
			Assert.Equal(20, ruby.Price);
			Assert.Equal(3, ruby.Sets);
			Assert.Equal(100, read.Wants[0].Set);
			Assert.Equal(100, read.Wants[0].Total);
		}

		/// <summary>
		/// Checks that a line's count of the item reads back, even short of a whole set, and that a line without one
		/// offers its whole sets
		/// </summary>
		[Fact]
		public void ReadsBackItsCount()
		{
			VillageTradeOffer offer = new VillageTradeOffer();
			offer.Sells.Add(new VillageTradeOffer.Line { Prefab = "Wood", Set = 50, Price = 50, Sets = 0, Count = 30 });
			offer.Sells.Add(new VillageTradeOffer.Line { Prefab = "Stone", Set = 50, Price = 50, Sets = 1, Count = 70 });
			VillageTradeOffer read = VillageTradeOffer.Read(offer.Write());
			Assert.Equal(30, VillageTradeOffer.Find(read.Sells, "Wood").Total);
			Assert.Equal(0, VillageTradeOffer.Find(read.Sells, "Wood").Sets);
			Assert.Equal(70, VillageTradeOffer.Find(read.Sells, "Stone").Total);
			Assert.Equal(40, VillageTradeOffer.Read("0\nResin,20,20,2\n").Sells[0].Total);
		}

		/// <summary>
		/// Checks that an offer with nothing either way reads back empty, and that an empty or broken string reads as an
		/// empty offer, leaving out the items it can't read
		/// </summary>
		[Fact]
		public void EmptyAndBrokenOffersReadAsNothing()
		{
			Assert.True(VillageTradeOffer.Read(new VillageTradeOffer { Coins = 10 }.Write()).IsEmpty());
			Assert.True(VillageTradeOffer.Read("").IsEmpty());
			Assert.True(VillageTradeOffer.Read(null).IsEmpty());
			VillageTradeOffer broken = VillageTradeOffer.Read("x\nWood,50,50;Stone,50,50,0;Resin,20,20,1\n,1,1,1");
			Assert.Equal(0, broken.Coins);
			Assert.Single(broken.Sells);
			Assert.Equal("Resin", broken.Sells[0].Prefab);
			Assert.Empty(broken.Wants);
		}
	}
}
