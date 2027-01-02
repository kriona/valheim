using System.Collections.Generic;
using Kriona.Modding;
using VikingVillages;

namespace Kriona.Vikings
{
	/// <summary>
	/// What Viking Villages adds to each world once its PC viking's prefab is in - the NPC viking's, dvergr viking's, PC
	/// Dvergr's and NPC Dvergr's prefabs, and the Ashlands' Dvergr mage's
	/// </summary>
	internal static partial class VikingPrefabPatch
	{
		/// <summary>
		/// Adds the NPC viking's, dvergr viking's, PC and NPC Dvergr's and Ashlands mage's prefabs once the PC viking's is in
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		static partial void AfterRegister(ZNetScene scene)
		{
			VikingCore.RegisterNPC(scene);
			VikingCore.RegisterDvergr(scene);
			VikingCore.RegisterPCDvergr(scene);
			VikingCore.RegisterNPCDvergr(scene);
			AshlandsMage.Register(scene);
		}
	}

	/// <summary>
	/// What Viking Villages adds that's held back in a world whose server doesn't have it
	/// </summary>
	internal static partial class CommandGuard
	{
		/// <summary>
		/// Names its console commands, all starting "vv_", the anchor of a village a player started, the Viking wards,
		/// the Ashlands Gate, the PC, NPC and dvergr vikings, the PC and NPC Dvergr, and the Ashlands' Dvergr mage with its suits and spells - it has no raids of its own
		/// </summary>
		/// <param name="commandPrefixes">The starts of its commands' names, added to</param>
		/// <param name="prefabs">Its prefabs and items, added to</param>
		/// <param name="raids">Its raids, added to</param>
		static partial void AddOwned(List<string> commandPrefixes, List<string> prefabs, List<string> raids)
		{
			commandPrefixes.Add("vv_");
			if (VikingCore.OwnPrefabName().Length > 0)
			{
				prefabs.Add(VikingCore.OwnPrefabName());
			}
			prefabs.Add(VillageFounding.PrefabName);
			prefabs.Add(CityAnchor.PrefabName);
			prefabs.Add(CityGround.PrefabName);
			prefabs.Add(VikingWard.PrefabName);
			prefabs.Add(VikingWard.DvergrPrefabName);
			prefabs.Add(AshlandsGate.PrefabName);
			prefabs.Add(VikingCore.NPCPrefabName);
			prefabs.Add(VikingCore.DvergrPrefabName);
			prefabs.Add(VikingCore.PCDvergrPrefabName);
			prefabs.Add(VikingCore.NPCDvergrPrefabName);
			prefabs.AddRange(AshlandsMage.Names());
		}
	}

	/// <summary>
	/// What Viking Villages compares with the server besides its version - the village events, jobs, professions and city
	/// blueprints other mods and content packs add (see VikingApi) - and what it forgets as it leaves a world
	/// </summary>
	internal static partial class ServerCheck
	{
		/// <summary>
		/// Compares what's added - the events, jobs and professions by their IDs, and the city blueprints by their names and
		/// what's in them
		/// </summary>
		private static readonly AddedCheck[] added =
		{
			new AddedCheck("kriona.VikingVillages.Events", AddedEvents.All.Ids),
			new AddedCheck("kriona.VikingVillages.Jobs", AddedJobs.All.Ids),
			new AddedCheck("kriona.VikingVillages.Professions", AddedProfessions.All.Ids),
			new AddedCheck("kriona.VikingVillages.CityBlueprints", AddedBlueprints.CityNames)
		};

		/// <summary>
		/// Listens for what a client has added
		/// </summary>
		/// <param name="client">The client's connection</param>
		static partial void OnClient(ZRpc client)
		{
			foreach (AddedCheck check in added)
			{
				check.Listen(client);
			}
		}

		/// <summary>
		/// Sends the server what this client has added
		/// </summary>
		/// <param name="server">The server's connection</param>
		static partial void OnServer(ZRpc server)
		{
			foreach (AddedCheck check in added)
			{
				check.Send(server);
			}
		}

		/// <summary>
		/// Refuses a player whose additions aren't the server's
		/// </summary>
		/// <param name="client">The player's connection</param>
		/// <param name="problem">Set to why they can't join, or left null to let them in</param>
		static partial void Compare(ZRpc client, ref string problem)
		{
			List<string> problems = new List<string>();
			foreach (AddedCheck check in added)
			{
				string difference = check.Compare(client);
				if (difference != null)
				{
					problems.Add(difference);
				}
			}
			problem = ((problems.Count > 0) ? string.Join("\n", problems) : null);
		}

		/// <summary>
		/// Forgets what a client that disconnected has added
		/// </summary>
		/// <param name="client">The client's connection</param>
		static partial void OnClientGone(ZRpc client)
		{
			foreach (AddedCheck check in added)
			{
				check.Forget(client);
			}
		}

		/// <summary>
		/// Forgets what the clients have added and what was noted in the world - the villages' timers, what was read from
		/// them and the server's answers about them, which are by the world's ZDOs, the training dummies and who spars
		/// with them, the dvergr outposts players were near, and how the crops grow and which do the villages good
		/// </summary>
		static partial void OnLeave()
		{
			foreach (AddedCheck check in added)
			{
				check.Clear();
			}
			VillageSwitch.ForgetNoted();
		}
	}
}
