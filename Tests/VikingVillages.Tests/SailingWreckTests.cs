using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a wrecked Sailing ship keeps for being built again - its record, who builds it and its way back
	/// </summary>
	public class SailingWreckTests
	{
		/// <summary>
		/// Checks that a wrecked ship's record reads back as it was written
		/// </summary>
		[Fact]
		public void RecordReadsBack()
		{
			SailingWreck.Record record = new SailingWreck.Record
			{
				Kind = 1,
				Biome = 6,
				Token = 638123456789L,
				Cities = "Arendelle\nSkalavik",
				Seen = true,
				TorchSeats = "2,5",
				NextModer = 12345L,
				Dropped = true,
				Group = "sailing638123456789",
				Index = 0,
				Crew = new List<string> { "a1", "b2", "c3" },
				CrewZdos = new List<ZDOID> { new ZDOID(7L, 11u), new ZDOID(7L, 12u) },
				At = new Vector3(5000f, 30f, -2000f),
				Way = new List<Vector3> { new Vector3(5100f, 30f, -2100f), new Vector3(10560f, 30f, -4000f) },
				Riders = new List<long> { 99L }
			};
			SailingWreck.Record read = SailingWreck.Record.Read(record.Write());
			Assert.Equal(record.Kind, read.Kind);
			Assert.Equal(record.Biome, read.Biome);
			Assert.Equal(record.Token, read.Token);
			Assert.Equal(record.Cities, read.Cities);
			Assert.Equal(record.Seen, read.Seen);
			Assert.Equal(record.TorchSeats, read.TorchSeats);
			Assert.Equal(record.NextModer, read.NextModer);
			Assert.Equal(record.Dropped, read.Dropped);
			Assert.Equal(record.Group, read.Group);
			Assert.Equal(record.Index, read.Index);
			Assert.Equal(record.Crew, read.Crew);
			Assert.Equal(record.CrewZdos, read.CrewZdos);
			Assert.Equal(record.At, read.At);
			Assert.Equal(record.Way, read.Way);
			Assert.Equal(record.Riders, read.Riders);
		}

		/// <summary>
		/// Checks that no bytes read as no record
		/// </summary>
		[Fact]
		public void NothingReadsAsNone()
		{
			Assert.Null(SailingWreck.Record.Read(null));
			Assert.Null(SailingWreck.Record.Read(new byte[0]));
		}

		/// <summary>
		/// Checks that the one at the helm builds the ship again, or the first of the rest loaded, and none with none
		/// </summary>
		[Fact]
		public void HelmBuildsFirst()
		{
			Assert.Equal(0, SailingWreck.PickBuilder(new List<bool> { true, true, false }));
			Assert.Equal(2, SailingWreck.PickBuilder(new List<bool> { false, false, true, true }));
			Assert.Equal(-1, SailingWreck.PickBuilder(new List<bool> { false, false }));
		}

		/// <summary>
		/// Checks that a ship built again sails from where it's put in the water back to where it went down, then on along
		/// the rest of its way
		/// </summary>
		[Fact]
		public void WayBackGoesThroughTheWreck()
		{
			SailingWreck.Record record = new SailingWreck.Record
			{
				At = new Vector3(100f, 30f, 100f),
				Way = new List<Vector3> { new Vector3(200f, 30f, 200f), new Vector3(300f, 30f, 300f) }
			};
			List<Vector3> way = SailingWreck.WayBack(new Vector3(0f, 30f, 0f), record);
			Assert.Equal(new[] { new Vector3(0f, 30f, 0f), record.At, record.Way[0], record.Way[1] }, way.ToArray());
		}
	}
}
