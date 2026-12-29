using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Who's in a wandering merchant's party - the merchant and one to MostGuards guards by the biome they come from, each
	/// with a number, linked to each other and to their cart - and which of them pulls the cart as others die (see
	/// Merchant)
	/// </summary>
	internal static class MerchantParty
	{
		/// <summary>
		/// The most guards a merchant comes with, the number of the guard who pulls the cart in, and the merchant's number,
		/// after every guard's
		/// </summary>
		internal const int MostGuards = 4;
		internal const int LeadGuard = 0;
		internal const int MerchantNumber = MostGuards;

		/// <summary>
		/// On a guard, its number from 0, and on each of a party, how many guards it came with and which of the party it
		/// knows have died, a bit for each number
		/// </summary>
		public static readonly int NumberKey = "kriona.VikingVillages.merchantGuardNumber".GetStableHashCode();
		public static readonly int GuardsKey = "kriona.VikingVillages.merchantGuards".GetStableHashCode();
		public static readonly int DeadKey = "kriona.VikingVillages.merchantDead".GetStableHashCode();

		/// <summary>
		/// On each of a party, the links to the others by their numbers, and on the cart, the links to all of them
		/// </summary>
		private static readonly ZdoLink[] MemberLinks = MakeLinks("kriona.VikingVillages.merchantMember");
		private static readonly ZdoLink[] CartLinks = MakeLinks("kriona.VikingVillages.merchantCartMember");

		/// <summary>
		/// How far apart guards stand in the line they start in, and how much farther each guard after the first keeps from
		/// the one pulling the cart, in meters
		/// </summary>
		internal const float StartApart = 2f;
		internal const float FollowApart = 1.5f;

		/// <summary>
		/// Makes a link for each number of a party
		/// </summary>
		/// <param name="name">What the links' names start with</param>
		/// <returns>The links, by number</returns>
		private static ZdoLink[] MakeLinks(string name)
		{
			ZdoLink[] links = new ZdoLink[MerchantNumber + 1];
			for (int i = 0; i < links.Length; i++)
			{
				links[i] = new ZdoLink(name + i);
			}
			return(links);
		}

		/// <summary>
		/// Works out how many guards a merchant from a biome comes with - 2 from the Plains, 3 from the Mistlands, 4 from the
		/// Ashlands and the Deep North, and 1 from anywhere easier
		/// </summary>
		/// <param name="origin">The biome, by its index in VikingGear's tables</param>
		/// <returns>How many</returns>
		internal static int GuardsFrom(int origin)
		{
			int plains = VikingGear.IndexOf(Heightmap.Biome.Plains);
			return(Mathf.Clamp(origin - plains + 2, 1, MostGuards));
		}

		/// <summary>
		/// Works out which of a party pulls the cart - the living guard with the lowest number, or the merchant once every
		/// guard has died
		/// </summary>
		/// <param name="guards">How many guards the party came with</param>
		/// <param name="dead">Which have died, a bit for each number</param>
		/// <returns>The number, or -1 when all of them have died</returns>
		internal static int Puller(int guards, int dead)
		{
			for (int number = 0; number < guards; number++)
			{
				if ((dead & (1 << number)) == 0)
				{
					return(number);
				}
			}
			return(((dead & (1 << MerchantNumber)) == 0) ? MerchantNumber : -1);
		}

		/// <summary>
		/// Works out where a guard stands around its merchant by the fire - the first to one side and the second to the
		/// other, and the next two on the same sides but farther from the fire
		/// </summary>
		/// <param name="number">The guard's number</param>
		/// <param name="way">The way from the fire to the merchant, one meter long and flat</param>
		/// <param name="apart">How far beside the merchant, in meters</param>
		/// <returns>The spot, from the merchant's</returns>
		internal static Vector3 GuardPlace(int number, Vector3 way, float apart)
		{
			Vector3 side = Vector3.Cross(Vector3.up, way) * ((number % 2 == 0) ? apart : -apart);
			return(side + way * (apart * (number / 2)));
		}

		/// <summary>
		/// Works out how far to the side of the first guard one of a party starts - the merchant to its right, and the other
		/// guards taking turns to its left and right, so no two start in one spot
		/// </summary>
		/// <param name="number">Its number</param>
		/// <returns>How far to the right, or to the left when below zero, in meters</returns>
		internal static float StartAside(int number)
		{
			if (number == MerchantNumber)
			{
				return(StartApart);
			}
			return(StartApart * ((number % 2 == 0) ? number : -(number + 1) / 2f));
		}

		/// <summary>
		/// Works out how much farther than the merchant one of a party keeps from the one pulling the cart, so the guards
		/// walk spread out
		/// </summary>
		/// <param name="number">Its number</param>
		/// <returns>How much farther, in meters</returns>
		internal static float FollowFarther(int number)
		{
			return((number == MerchantNumber) ? 0f : number * FollowApart);
		}

		/// <summary>
		/// Gets the number of one of a party
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>The number</returns>
		internal static int NumberOf(ZDO zdo)
		{
			return(Merchant.IsMerchant(zdo) ? MerchantNumber : zdo.GetInt(NumberKey, LeadGuard));
		}

		/// <summary>
		/// Gets the number of the one of a party who pulls its cart (see Puller), as one of them knows it
		/// </summary>
		/// <param name="zdo">The ZDO of the one of them</param>
		/// <returns>The number, or -1 when all of them have died</returns>
		internal static int PullerNumber(ZDO zdo)
		{
			return(Puller(zdo.GetInt(GuardsKey, 1), zdo.GetInt(DeadKey, 0)));
		}

		/// <summary>
		/// Checks whether one of a party knows another to have died
		/// </summary>
		/// <param name="zdo">The ZDO of the one of them</param>
		/// <param name="number">The other's number</param>
		/// <returns>True when it does</returns>
		internal static bool KnowsDead(ZDO zdo, int number)
		{
			return((zdo.GetInt(DeadKey, 0) & (1 << number)) != 0);
		}

		/// <summary>
		/// Notes on one of a party, on its owner, that another has died
		/// </summary>
		/// <param name="zdo">The ZDO of the one of them</param>
		/// <param name="number">The other's number</param>
		internal static void NoteDead(ZDO zdo, int number)
		{
			zdo.Set(DeadKey, zdo.GetInt(DeadKey, 0) | (1 << number));
		}

		/// <summary>
		/// Checks whether one of a party is the last of it, every other known to have died
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		internal static bool IsLast(ZDO zdo)
		{
			return(Puller(zdo.GetInt(GuardsKey, 1), zdo.GetInt(DeadKey, 0) | (1 << NumberOf(zdo))) < 0);
		}

		/// <summary>
		/// Links a merchant and its guards to each other, giving each guard its number
		/// </summary>
		/// <param name="merchant">The merchant's ZDO</param>
		/// <param name="guards">The guards' ZDOs, the one pulling the cart first</param>
		internal static void Link(ZDO merchant, List<ZDO> guards)
		{
			for (int number = 0; number < guards.Count; number++)
			{
				guards[number].Set(NumberKey, number);
			}
			List<ZDO> party = new List<ZDO>(guards);
			party.Add(merchant);
			foreach (ZDO member in party)
			{
				member.Set(GuardsKey, guards.Count);
				foreach (ZDO other in party)
				{
					if (other != member)
					{
						MemberLinks[NumberOf(other)].Set(member, other);
					}
				}
			}
		}

		/// <summary>
		/// Links a cart to each of the party it belongs to, and them to it
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		/// <param name="merchant">The merchant's ZDO</param>
		/// <param name="guards">The guards' ZDOs</param>
		internal static void LinkCart(ZDO cart, ZDO merchant, List<ZDO> guards)
		{
			List<ZDO> party = new List<ZDO>(guards);
			party.Add(merchant);
			foreach (ZDO member in party)
			{
				CartLinks[NumberOf(member)].Set(cart, member);
				Merchant.CartLink.Set(member, cart);
			}
		}

		/// <summary>
		/// Checks whether a cart is linked to a party
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		/// <returns>True when it is</returns>
		internal static bool HasParty(ZDO cart)
		{
			return(System.Array.Exists(CartLinks, (ZdoLink link) => link.IsSet(cart)));
		}

		/// <summary>
		/// Finds whose a party's cart is, of those loaded and alive - the merchant, or else one of the guards
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		/// <returns>The viking, or null when none of them is</returns>
		internal static Character CartOwner(ZDO cart)
		{
			for (int number = MerchantNumber; number >= 0; number--)
			{
				ZDO member = CartLinks[number].Find(cart, ZdoLink.LoadedCharacters());
				GameObject found = ((member != null && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(member.m_uid) : null);
				Character owner = ((found != null) ? found.GetComponent<Character>() : null);
				if (owner != null && !owner.IsDead())
				{
					return(owner);
				}
			}
			return(null);
		}

		/// <summary>
		/// Takes a cart's links to its party off it
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		internal static void UnlinkCart(ZDO cart)
		{
			foreach (ZdoLink link in CartLinks)
			{
				link.Clear(cart);
			}
		}

		/// <summary>
		/// Checks whether any of the party a cart is linked to is left - the one last found by its ID, or else one within a
		/// distance of the cart, loaded or not
		/// </summary>
		/// <param name="cart">The cart's ZDO</param>
		/// <param name="at">Where the cart is</param>
		/// <param name="reach">The distance, in meters</param>
		/// <returns>True when one is</returns>
		internal static bool AnyLeft(ZDO cart, Vector3 at, float reach)
		{
			return(System.Array.Exists(CartLinks, (ZdoLink link) => link.Find(cart, ZdoLink.LoadedCharacters()) != null) || System.Array.Exists(CartLinks, (ZdoLink link) => link.FindNear(cart, at, reach) != null));
		}

		/// <summary>
		/// Finds the ZDO of another of a party by its number - the one it last found by its ID, loaded or not, or else one
		/// loaded here
		/// </summary>
		/// <param name="zdo">The ZDO of one of the party</param>
		/// <param name="number">The other's number</param>
		/// <returns>The other's ZDO, or null when it's lost, or the number is its own or no one's</returns>
		internal static ZDO MemberZdo(ZDO zdo, int number)
		{
			return((number >= 0 && number < MemberLinks.Length) ? MemberLinks[number].Find(zdo, ZdoLink.LoadedCharacters()) : null);
		}

		/// <summary>
		/// Finds another of a party by its number, when it's loaded
		/// </summary>
		/// <param name="zdo">The ZDO of one of the party</param>
		/// <param name="number">The other's number</param>
		/// <returns>The other, or null</returns>
		internal static Character Member(ZDO zdo, int number)
		{
			ZDO other = MemberZdo(zdo, number);
			GameObject found = ((other != null && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(other.m_uid) : null);
			return((found != null) ? found.GetComponent<Character>() : null);
		}

		/// <summary>
		/// Finds the others of a party who are loaded and alive
		/// </summary>
		/// <param name="zdo">The ZDO of one of the party</param>
		/// <returns>The others</returns>
		internal static List<Character> Others(ZDO zdo)
		{
			List<Character> others = new List<Character>();
			for (int number = 0; number < MemberLinks.Length; number++)
			{
				Character other = Member(zdo, number);
				if (other != null && !other.IsDead() && other.m_nview != null && other.m_nview.IsValid())
				{
					others.Add(other);
				}
			}
			return(others);
		}
	}
}
