using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What the vv_tryharbor command does with a test harbor's Valkyrie Roost (see HarborTryCommand) - a valkyrie on each
	/// perch, and riders flying out on them and back
	/// </summary>
	internal static class HarborTryRoost
	{
		/// <summary>
		/// On a rider the command placed, that they are one, so they're taken away once they've got off
		/// </summary>
		private static readonly int RiderKey = "kriona.VikingVillages.tryHarborRider".GetStableHashCode();

		/// <summary>
		/// How far from the landing spot a rider waits, and how far out a valkyrie flies them, in meters
		/// </summary>
		private const float WaitOff = 6f;
		private const float FlyOut = 150f;

		/// <summary>
		/// Puts a valkyrie on each perch of the test harbor's roost that has none, each a different color
		/// </summary>
		/// <param name="from">Where the player stands</param>
		/// <returns>How many came, or why none did</returns>
		internal static string Settle(Vector3 from)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(ValkyrieLink.PrefabName);
			if (!ValkyrieLink.HasPerches() || prefab == null)
			{
				return("Valkyries need the latest version of Flight of the Valkyrie, turned on");
			}
			List<DeckSpots.Spot> perches = HarborPerches.Near(from, HarborTryCommand.ClearReach);
			if (perches.Count == 0)
			{
				return("No roost of a test harbor stands within " + HarborTryCommand.ClearReach.ToString("F0") + " meters - build one with " + HarborTryCommand.Command);
			}
			List<Character> living = Living();
			int came = 0;
			foreach (DeckSpots.Spot perch in perches)
			{
				if (living.Exists((Character valkyrie) => HarborPerches.Holds(valkyrie.m_nview.GetZDO(), perch)))
				{
					continue;
				}
				GameObject instance = Object.Instantiate(prefab, perch.Stand + Vector3.up * 0.1f, Quaternion.LookRotation(perch.Way));
				HarborTryCommand.Mark(instance);
				Character valkyrie = instance.GetComponent<Character>();
				valkyrie.SetTamed(true);
				if (!HarborPerches.MoveIn(valkyrie, perch, living))
				{
					valkyrie.m_nview.Destroy();
					return("Flight of the Valkyrie couldn't give a valkyrie her perch");
				}
				living.Add(valkyrie);
				came++;
			}
			return((came == 0) ? "Every perch has its valkyrie already" : came + " valkyries came to live on the perches");
		}

		/// <summary>
		/// Has the test harbor's valkyries carry riders out over the sea and home again, taking away the riders of earlier
		/// flights that got off
		/// </summary>
		/// <param name="from">Where the player stands</param>
		/// <param name="all">Whether all of them do, or the nearest to the player</param>
		/// <returns>Who flies, or why no one does</returns>
		internal static string Fly(Vector3 from, bool all)
		{
			List<Character> ready = Living().FindAll((Character valkyrie) => Utils.DistanceXZ(valkyrie.transform.position, from) <= HarborTryCommand.ClearReach && HarborFlights.PhaseOf(valkyrie.m_nview.GetZDO()) == HarborFlightRules.Phase.None && HarborValkyries.CanCarry(valkyrie.GetHealthPercentage()));
			if (ready.Count == 0)
			{
				return("No valkyrie of the test harbor is home and well enough to fly within " + HarborTryCommand.ClearReach.ToString("F0") + " meters - bring some with " + HarborTryCommand.Command + " " + HarborTryCommand.ValkyriesWord);
			}
			foreach (ZDO zdo in HarborTryCommand.Placed(from).FindAll((ZDO one) => one.GetBool(RiderKey) && !HarborFlights.IsRider(one)))
			{
				HarborTryCommand.Remove(zdo);
			}
			ready.Sort((Character a, Character b) => Utils.DistanceXZ(a.transform.position, from).CompareTo(Utils.DistanceXZ(b.transform.position, from)));
			if (!all)
			{
				ready.RemoveRange(1, ready.Count - 1);
			}
			int[] kinds = { VikingCore.PCPrefabHash, VikingCore.NPCPrefabHash, VikingCore.PCDvergrPrefabHash, VikingCore.NPCDvergrPrefabHash };
			int flying = 0;
			foreach (Character valkyrie in ready)
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(kinds[flying % kinds.Length]);
				if (prefab == null || !HarborPerches.PerchOf(valkyrie.m_nview.GetZDO(), out Vector3 perch) || !HarborPerches.LandingOf(perch, out DeckSpots.Spot landing))
				{
					continue;
				}
				Vector3 wait = HarborFlightRules.WaitSpot(landing.Stand, landing.Way, flying, WaitOff);
				GameObject instance = Object.Instantiate(prefab, wait + Vector3.up * 0.1f, Quaternion.LookRotation(landing.Stand - wait));
				ZNetView view = instance.GetComponent<ZNetView>();
				HarborTryCommand.Mark(instance);
				view.GetZDO().Set(RiderKey, true);
				VikingIdentity.Ensure(view);
				view.GetZDO().Set(VillageTravel.ConfusedKey, false);
				HarborFlights.Call(valkyrie, view.GetZDO(), landing.Stand, FlyOut);
				flying++;
			}
			if (flying == 0)
			{
				return("No sign reading " + HarborPerches.LandingSign + " marks where the valkyries come down for their riders");
			}
			return(flying + ((flying == 1) ? " rider flies" : " riders fly") + " out over the sea on a valkyrie and back" + ((flying > 1) ? ", getting on one at a time" : ""));
		}

		/// <summary>
		/// Lists the valkyries the command placed that are loaded and alive
		/// </summary>
		/// <returns>The valkyries</returns>
		private static List<Character> Living()
		{
			return(Character.GetAllCharacters().FindAll((Character character) => character != null && !character.IsDead() && character.m_nview != null && character.m_nview.IsValid() && HarborTryCommand.Placed(character.m_nview.GetZDO()) && ValkyrieLink.IsValkyrie(character)));
		}
	}
}
