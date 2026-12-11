using System.Collections.Generic;
using UnityEngine;
using Entry = VikingVillages.VillageSignTexts.Entry;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how what's written on a village's signs is noted, so one the vikings build back says the same
	/// </summary>
	public class VillageSignTextsTests
	{
		/// <summary>
		/// Makes what's noted of a sign
		/// </summary>
		/// <param name="x">Where it stands across</param>
		/// <param name="text">What's written on it</param>
		/// <returns>The entry</returns>
		private static Entry Sign(float x, string text)
		{
			return(new Entry { Position = new Vector3(x, 30f, 0f), Text = text, Author = "", AuthorName = "" });
		}

		/// <summary>
		/// Checks that a standing sign's text takes the place of what was noted there, keeping its place, that a gone
		/// sign's is kept, and that a new sign's is added at the end
		/// </summary>
		[Fact]
		public void KeepsWhatGoneSignsSaid()
		{
			List<Entry> kept = new List<Entry> { Sign(0f, "Asgard"), Sign(10f, "Midgard") };
			List<Entry> merged = VillageSignTexts.Merge(kept, new List<Entry> { Sign(0.2f, "Valhalla"), Sign(20f, "Swamp") }, null);
			Assert.Equal(3, merged.Count);
			Assert.Equal("Valhalla", merged[0].Text);
			Assert.Equal("Midgard", merged[1].Text);
			Assert.Equal("Swamp", merged[2].Text);
			Assert.Equal("Asgard", kept[0].Text);
		}

		/// <summary>
		/// Checks that once the village's pieces are noted, only the signs where a noted sign stands are kept
		/// </summary>
		[Fact]
		public void DropsSignsNoLongerNoted()
		{
			List<Entry> kept = new List<Entry> { Sign(0f, "Asgard"), Sign(10f, "Midgard") };
			List<Entry> merged = VillageSignTexts.Merge(kept, new List<Entry>(), new List<Vector3> { new Vector3(10f, 30f, 0f) });
			Assert.Single(merged);
			Assert.Equal("Midgard", merged[0].Text);
		}

		/// <summary>
		/// Checks that the same signs seen again change nothing, so the generator isn't written to
		/// </summary>
		[Fact]
		public void SeesNoChangeInTheSameSigns()
		{
			List<Entry> kept = new List<Entry> { Sign(0f, "Asgard"), Sign(10f, "Midgard") };
			Assert.True(VillageSignTexts.Same(kept, VillageSignTexts.Merge(kept, new List<Entry> { Sign(10f, "Midgard"), Sign(0f, "Asgard") }, null)));
			Assert.False(VillageSignTexts.Same(kept, VillageSignTexts.Merge(kept, new List<Entry> { Sign(10f, "Plains") }, null)));
		}

		/// <summary>
		/// Checks that the sign noted where one stood is found, the nearest when two are near, and none farther off
		/// </summary>
		[Fact]
		public void FindsWhatASignSaid()
		{
			List<Entry> entries = new List<Entry> { Sign(0f, "Asgard"), Sign(0.4f, "Midgard"), Sign(10f, "Swamp") };
			Assert.True(VillageSignTexts.Find(entries, new Vector3(0.3f, 30f, 0f), out Entry found));
			Assert.Equal("Midgard", found.Text);
			Assert.True(VillageSignTexts.Find(entries, new Vector3(10f, 30f, 0f), out found));
			Assert.Equal("Swamp", found.Text);
			Assert.False(VillageSignTexts.Find(entries, new Vector3(5f, 30f, 0f), out found));
		}

		/// <summary>
		/// Checks that what's noted reads back as it was written, who wrote it included
		/// </summary>
		[Fact]
		public void ReadsBackWhatsWritten()
		{
			List<Entry> entries = new List<Entry> { Sign(0f, "Asgard"), new Entry { Position = new Vector3(1f, 2f, 3f), Text = "Home", Author = "Steam_1", AuthorName = "Astrid" } };
			List<Entry> read = VillageSignTexts.Read(VillageSignTexts.Write(entries));
			Assert.True(VillageSignTexts.Same(entries, read));
			Assert.Empty(VillageSignTexts.Read(null));
		}
	}
}
