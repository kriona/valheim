using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vikings of a village who see to its food first - one for every VikingsPerProvider of its vikings or part of
	/// it, picked from its PC vikings while it has any, since only they hunt, and otherwise from its NPC vikings. Each is
	/// picked by the client running the village from the vikings it runs, and noted on the viking's ZDO, so it stays a
	/// Provider through world loads, renames and trips away. A village that has fewer than it wants picks more - one
	/// whose Provider is out on a quest picks another meanwhile - and once every viking is home, one with more than it
	/// wants lets the extra go, its NPC vikings first. A city has its professions instead, and no Providers. What a
	/// Provider does is in VillageLife.FindProviderWork
	/// </summary>
	internal static class VillageProviders
	{
		/// <summary>
		/// On a viking, whether it's one of its village's Providers
		/// </summary>
		private static readonly int ProviderKey = "kriona.VikingVillages.provider".GetStableHashCode();

		/// <summary>
		/// How many of a village's vikings there are for each Provider, and how often the villages are looked at, in
		/// seconds
		/// </summary>
		internal const int VikingsPerProvider = 5;
		private const float CheckInterval = 5f;

		/// <summary>
		/// When the villages are next looked at, in Time.time seconds
		/// </summary>
		private static float nextCheck;

		/// <summary>
		/// Checks whether a viking is one of its village's Providers
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when it is</returns>
		public static bool IsProvider(Character viking)
		{
			return(viking != null && viking.m_nview != null && viking.m_nview.IsValid() && viking.m_nview.GetZDO().GetBool(ProviderKey));
		}

		/// <summary>
		/// Works out how many Providers a village wants - one for every VikingsPerProvider of its vikings or part of it,
		/// and none with no vikings
		/// </summary>
		/// <param name="vikings">How many vikings the village's food has to go around (see Village.Eaters), those away on
		/// its quests included</param>
		/// <returns>How many</returns>
		internal static int Wanted(int vikings)
		{
			if (vikings <= 0)
			{
				return(0);
			}
			return(Mathf.CeilToInt(vikings / (float)VikingsPerProvider));
		}

		/// <summary>
		/// Has each village this client runs pick the Providers it's short of, or let go of those it has too many of -
		/// call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo != null && village.Zdo.IsOwner() && !village.IsCity() && VillageRespawn.Settled(village))
				{
					Check(village);
				}
			}
		}

		/// <summary>
		/// Picks a village's missing Providers, or lets go of its extra ones once none of its vikings is out on a quest
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		private static void Check(Village village)
		{
			List<Character> vikings = village.Vikings();
			List<ZDO> zdos = new List<ZDO>();
			int providers = 0;
			foreach (Character viking in vikings)
			{
				if (viking == null || viking.m_nview == null || !viking.m_nview.IsValid())
				{
					continue;
				}
				zdos.Add(viking.m_nview.GetZDO());
				if (IsProvider(viking))
				{
					providers++;
				}
			}
			int away = VillageQuests.AwayCount(village, zdos);
			int wanted = Wanted(village.Eaters() + away);
			if (providers < wanted)
			{
				Pick(village, vikings, wanted - providers);
			}
			else if (providers > wanted && !VillageQuests.AnyOut(village))
			{
				LetGo(village, vikings, providers - wanted);
			}
		}

		/// <summary>
		/// Picks Providers from a village's living vikings this client runs that aren't one already - PC vikings first,
		/// at random, then NPC vikings
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="vikings">Its vikings</param>
		/// <param name="count">How many to pick</param>
		private static void Pick(Village village, List<Character> vikings, int count)
		{
			List<Character> candidates = vikings.FindAll((Character viking) => viking != null && !viking.IsDead() && viking.m_nview != null && viking.m_nview.IsValid() && viking.m_nview.IsOwner() && !IsProvider(viking));
			foreach (Character provider in Ordered(candidates, true))
			{
				if (count <= 0)
				{
					break;
				}
				provider.m_nview.GetZDO().Set(ProviderKey, true);
				count--;
				Plugin.Log.LogInfo(VikingNames.Get(provider) + " is a Provider for the village at " + Coords.Of(village.Farm));
			}
		}

		/// <summary>
		/// Lets go of Providers of a village's this client runs - NPC vikings first, at random, then PC vikings
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="vikings">Its vikings</param>
		/// <param name="count">How many to let go of</param>
		private static void LetGo(Village village, List<Character> vikings, int count)
		{
			List<Character> providers = vikings.FindAll((Character viking) => IsProvider(viking) && viking.m_nview.IsOwner());
			foreach (Character provider in Ordered(providers, false))
			{
				if (count <= 0)
				{
					break;
				}
				provider.m_nview.GetZDO().Set(ProviderKey, false);
				count--;
				Plugin.Log.LogInfo(VikingNames.Get(provider) + " is no longer a Provider for the village at " + Coords.Of(village.Farm));
			}
		}

		/// <summary>
		/// Shuffles vikings, then puts their PC vikings first or last
		/// </summary>
		/// <param name="vikings">The vikings</param>
		/// <param name="pcFirst">True to put the PC vikings first, false to put the NPC vikings first</param>
		/// <returns>The vikings, in a new list</returns>
		private static List<Character> Ordered(List<Character> vikings, bool pcFirst)
		{
			List<Character> shuffled = new List<Character>(vikings);
			for (int i = shuffled.Count - 1; i > 0; i--)
			{
				int j = Random.Range(0, i + 1);
				Character swap = shuffled[i];
				shuffled[i] = shuffled[j];
				shuffled[j] = swap;
			}
			List<Character> ordered = shuffled.FindAll((Character viking) => VikingCore.IsPCViking(viking) == pcFirst);
			ordered.AddRange(shuffled.FindAll((Character viking) => VikingCore.IsPCViking(viking) != pcFirst));
			return(ordered);
		}
	}
}
