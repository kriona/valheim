using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests who's in a wandering trader's party - how many guards come from each biome, which of the party pulls the cart
	/// as others die, and where the guards stand
	/// </summary>
	public class MerchantPartyTests
	{
		/// <summary>
		/// Checks how many guards come with a trader from each biome
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="guards">How many should come</param>
		[Theory]
		[InlineData(Heightmap.Biome.Meadows, 1)]
		[InlineData(Heightmap.Biome.BlackForest, 1)]
		[InlineData(Heightmap.Biome.Swamp, 1)]
		[InlineData(Heightmap.Biome.Mountain, 1)]
		[InlineData(Heightmap.Biome.Plains, 2)]
		[InlineData(Heightmap.Biome.Mistlands, 3)]
		[InlineData(Heightmap.Biome.AshLands, 4)]
		[InlineData(Heightmap.Biome.DeepNorth, 4)]
		public void HarderBiomesSendMoreGuards(Heightmap.Biome biome, int guards)
		{
			Assert.Equal(guards, MerchantParty.GuardsFrom(VikingGear.IndexOf(biome)));
		}

		/// <summary>
		/// Checks that the cart goes to the next living guard as each dies, then to the merchant, then to no one
		/// </summary>
		[Fact]
		public void TheCartPassesDownTheParty()
		{
			for (int guards = 1; guards <= MerchantParty.MostGuards; guards++)
			{
				int dead = 0;
				for (int number = 0; number < guards; number++)
				{
					Assert.Equal(number, MerchantParty.Puller(guards, dead));
					dead |= 1 << number;
				}
				Assert.Equal(MerchantParty.MerchantNumber, MerchantParty.Puller(guards, dead));
				Assert.Equal(-1, MerchantParty.Puller(guards, dead | (1 << MerchantParty.MerchantNumber)));
			}
		}

		/// <summary>
		/// Checks that the first guard keeps the cart while others die, the merchant among them
		/// </summary>
		[Fact]
		public void TheFirstGuardKeepsTheCart()
		{
			Assert.Equal(MerchantParty.LeadGuard, MerchantParty.Puller(3, (1 << 1) | (1 << 2) | (1 << MerchantParty.MerchantNumber)));
		}

		/// <summary>
		/// Checks that no two of a full party stand in one spot by the fire, or start in one
		/// </summary>
		[Fact]
		public void NoTwoShareASpot()
		{
			List<Vector3> places = new List<Vector3> { Vector3.zero };
			HashSet<float> starts = new HashSet<float> { MerchantParty.StartAside(MerchantParty.MerchantNumber) };
			for (int number = 0; number < MerchantParty.MostGuards; number++)
			{
				Vector3 place = MerchantParty.GuardPlace(number, Vector3.forward, 2.5f);
				Assert.All(places, (Vector3 other) => Assert.True(Vector3.Distance(place, other) >= 2.49f));
				places.Add(place);
				Assert.True(starts.Add(MerchantParty.StartAside(number)));
			}
			Assert.Equal(0f, MerchantParty.StartAside(MerchantParty.LeadGuard));
		}

		/// <summary>
		/// Checks that the guards never stand nearer the fire than their trader
		/// </summary>
		[Fact]
		public void GuardsStandNoNearerTheFire()
		{
			for (int number = 0; number < MerchantParty.MostGuards; number++)
			{
				Assert.True(MerchantParty.GuardPlace(number, Vector3.forward, 2.5f).z >= 0f);
			}
		}
	}
}
