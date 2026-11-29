using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of a link from one ZDO to another - which ZDO it points at, and the tags that tell them apart
	/// </summary>
	public class ZdoLinkRulesTests
	{
		[Fact]
		public void ALinkPointsAtTheZdoCarryingItsTag()
		{
			Assert.True(ZdoLinkRules.Matches(42L, 42L));
			Assert.True(ZdoLinkRules.Matches(-7L, -7L));
		}

		[Fact]
		public void ALinkDoesntPointAtAZdoCarryingAnotherTag()
		{
			Assert.False(ZdoLinkRules.Matches(42L, 43L));
			Assert.False(ZdoLinkRules.Matches(42L, 0L));
		}

		[Fact]
		public void ALinkWithNoTagPointsAtNothing()
		{
			Assert.False(ZdoLinkRules.Matches(0L, 0L));
			Assert.False(ZdoLinkRules.Matches(0L, 42L));
		}

		[Fact]
		public void ATagIsNeverZero()
		{
			for (int seed = 0; seed < 1000; seed++)
			{
				Assert.NotEqual(0L, ZdoLinkRules.NewTag(new System.Random(seed)));
			}
		}

		[Fact]
		public void ATagIsDrawnAgainWhenItComesOutZero()
		{
			Assert.Equal(0x0101010101010101L, ZdoLinkRules.NewTag(new ZeroFirstRandom()));
		}

		[Fact]
		public void TagsDiffer()
		{
			System.Random random = new System.Random(7);
			HashSet<long> tags = new HashSet<long>();
			for (int i = 0; i < 1000; i++)
			{
				tags.Add(ZdoLinkRules.NewTag(random));
			}
			Assert.Equal(1000, tags.Count);
		}

		/// <summary>
		/// Gives all zero bytes the first time it's asked, and all ones after
		/// </summary>
		private class ZeroFirstRandom : System.Random
		{
			private bool asked;

			/// <summary>
			/// Fills the bytes with zeros the first time, and with ones after
			/// </summary>
			/// <param name="buffer">The bytes to fill</param>
			public override void NextBytes(byte[] buffer)
			{
				for (int i = 0; i < buffer.Length; i++)
				{
					buffer[i] = (byte)(asked ? 1 : 0);
				}
				asked = true;
			}
		}
	}
}
