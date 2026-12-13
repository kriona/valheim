using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a village's viking sailing out on a quest keeps to leave on it far from its village - how it's written
	/// and read
	/// </summary>
	public class QuestRideTests
	{
		/// <summary>
		/// Makes a ride with every value set
		/// </summary>
		/// <returns>The ride</returns>
		private static QuestRide Full()
		{
			QuestRecord record = new QuestRecord();
			record.Id = "q1";
			record.Kind = QuestKind.RaidCrypts;
			record.Item = "IronScrap";
			record.Phase = QuestPhase.Leaving;
			record.Members.AddRange(new[] { "a", "b" });
			record.Names.AddRange(new[] { "Ragna", "Ulf" });
			record.SetOutAt = 1000L;
			record.Due = 2000L;
			record.Exit = new Vector3(1f, 2f, 3f);
			return(new QuestRide { Record = record, Village = "Eikvik", Farm = new Vector3(100f, 30f, -200f), Biome = 2 });
		}

		[Fact]
		public void RideSurvivesBeingWrittenAndRead()
		{
			QuestRide ride = Full();
			QuestRide read = QuestRide.Decode(ride.Encode());
			Assert.NotNull(read);
			Assert.Equal("Eikvik", read.Village);
			Assert.Equal(ride.Farm, read.Farm);
			Assert.Equal(2, read.Biome);
			Assert.Equal("q1", read.Record.Id);
			Assert.Equal(QuestKind.RaidCrypts, read.Record.Kind);
			Assert.Equal(QuestPhase.Leaving, read.Record.Phase);
			Assert.Equal(ride.Record.Members, read.Record.Members);
			Assert.Equal(2000L, read.Record.Due);
			Assert.Equal(ride.Record.Exit, read.Record.Exit);
		}

		[Fact]
		public void NoRideReadsAsNone()
		{
			Assert.Null(QuestRide.Decode(null));
			Assert.Null(QuestRide.Decode(new byte[0]));
			Assert.Null(QuestRide.Decode(new byte[] { 1, 2 }));
		}

		[Fact]
		public void RideWrittenAnotherWayIsSkipped()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(99);
			pkg.Write(Full().Record.Encode());
			Assert.Null(QuestRide.Decode(pkg.GetArray()));
		}
	}
}
