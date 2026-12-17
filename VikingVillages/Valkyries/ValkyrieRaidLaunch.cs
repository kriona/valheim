using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Sends the Valkyries Drake Raid Assist's valkyries to a drake raid on the game of a player in it, as the server asks
	/// (see ValkyrieRaidEvent) - putting them and their riders in the air side by side at the edge of the ground loaded
	/// around the player, ahead of where they look where it reaches far enough, to fly in to the raid (see
	/// ValkyrieRaidWing)
	/// </summary>
	internal static class ValkyrieRaidLaunch
	{
		/// <summary>
		/// How many ways out from the raid's middle are tried, starting from where the player looks
		/// </summary>
		private const int Headings = 8;

		/// <summary>
		/// How far in from the edge of the ground loaded around the player the valkyries start, and how far out from the
		/// raid's middle a way has to reach to be taken over the rest, in meters
		/// </summary>
		private const float StartMargin = 12f;
		private const float ReachLeast = 40f;

		/// <summary>
		/// How much higher than they hover the valkyries start, in meters
		/// </summary>
		private const float StartLift = 10f;

		/// <summary>
		/// Starts sending the valkyries to a raid, as the server asks - answering the server with what became of them
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="token">The server's token, sent back with the answer</param>
		/// <param name="raid">The raid's name</param>
		/// <param name="middle">Its middle</param>
		/// <param name="reach">How far it reaches from its middle, in meters</param>
		public static void OnSend(long sender, long token, string raid, Vector3 middle, float reach)
		{
			Player player = Player.m_localPlayer;
			if (player == null || player.IsDead() || WorldGenerator.instance == null || ZoneSystem.instance == null || !ValkyrieFlightEvent.Available())
			{
				ValkyrieRaidEvent.Answer(token, false);
				return;
			}
			ValkyrieRaidEvent.Answer(token, Send(player, raid, middle, reach));
		}

		/// <summary>
		/// Puts the valkyries in the air at the edge of the ground loaded around a player, side by side, facing the raid
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="raid">The raid's name</param>
		/// <param name="middle">Its middle</param>
		/// <param name="reach">How far it reaches from its middle, in meters</param>
		/// <returns>False when they couldn't be</returns>
		private static bool Send(Player player, string raid, Vector3 middle, float reach)
		{
			GameObject valkyriePrefab = ZNetScene.instance.GetPrefab(ValkyrieLink.PrefabName);
			GameObject vikingPrefab = ZNetScene.instance.GetPrefab(VikingCore.PCPrefabHash);
			if (valkyriePrefab == null || vikingPrefab == null)
			{
				Plugin.Log.LogWarning(ValkyrieRaidEvent.Name + ": couldn't find the valkyries' or the Vikings' prefab");
				return(false);
			}
			Vector3 at = player.transform.position;
			Vector3 looking = SailingLaunch.LookDirection(player);
			Vector3 outward = looking;
			float farthest = -1f;
			for (int i = 0; i < Headings; i++)
			{
				Vector3 way = Quaternion.AngleAxis(360f * i / Headings, Vector3.up) * looking;
				float distance = ValkyrieFlightLaunch.EdgeReach(middle, way, at) - StartMargin;
				if (distance > farthest)
				{
					farthest = distance;
					outward = way;
				}
				if (distance >= ReachLeast)
				{
					break;
				}
			}
			Vector3 start = middle + outward * Mathf.Max(0f, farthest);
			start.y = ValkyrieRaidWing.GroundUnder(start) + ValkyrieRaidRules.HoverHeight + StartLift;
			Vector3 cameIn = -outward;
			Quaternion facing = Quaternion.LookRotation(cameIn, Vector3.up);
			int seed = Random.Range(0, 1000);
			int sent = 0;
			for (int index = 0; index < ValkyrieRaidRules.Riders; index++)
			{
				Vector3 place = start + ValkyrieRaidRules.Side(cameIn, index) * ValkyrieRaidRules.SideGap;
				if (ValkyrieFlightLaunch.SpawnPair(valkyriePrefab, vikingPrefab, place, facing, out ZDO mount, out ZDO rider))
				{
					ValkyrieRaidWing.Write(mount, rider, index, raid, middle, reach, cameIn, seed);
					sent++;
				}
			}
			if (sent == 0)
			{
				return(false);
			}
			Plugin.Log.LogInfo(ValkyrieRaidEvent.Name + ": " + sent + " Vikings of the Mistlands on valkyries set out from " + Coords.Of(start) + " for the " + raid + " raid at " + Coords.Of(middle) + ", " + Utils.DistanceXZ(start, middle).ToString("F0") + "m off");
			TestLog.Count("Events", "Valkyrie raid assists sent");
			return(true);
		}
	}
}
