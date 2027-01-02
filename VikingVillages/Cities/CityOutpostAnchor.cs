using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds the city of a viking at its farm in the Meadows (see CityOutpost) while no game runs the city, so the viking
	/// works on and goes home on time. What the city's anchor notes is all that takes, and a client that hasn't been sent
	/// the anchor asks the server for it
	/// </summary>
	internal static class CityOutpostAnchor
	{
		private const string AskRpc = "kriona.VikingVillages.CityOutpostAnchor";

		/// <summary>
		/// How long a client waits before it asks for an anchor again, in seconds - which brings it up to date, as the
		/// server sends one again only once it has changed
		/// </summary>
		private const float AskInterval = 10f;

		/// <summary>
		/// When this client next asks for an anchor
		/// </summary>
		private static float nextAsk;

		/// <summary>
		/// Registers the RPC with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			nextAsk = 0f;
			if (ZRoutedRpc.instance != null)
			{
				ZRoutedRpc.instance.Register<Vector3>(AskRpc, OnAsk);
			}
		}

		/// <summary>
		/// Finds the city of a Farmer or Farm Guard at its farm
		/// </summary>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>The city, loaded or not, or null for a viking anywhere else or while the anchor hasn't been sent</returns>
		internal static Village CityOf(ZDO viking)
		{
			CityProfessions.Profession profession = CityProfessions.Of(viking);
			Vector3 at = viking.GetVec3(Village.VillageKey, Vector3.zero);
			if (at == Vector3.zero || (profession != CityProfessions.Profession.Farmer && profession != CityProfessions.Profession.FarmGuard))
			{
				return(null);
			}
			if (ZNet.instance != null && !ZNet.instance.IsServer() && ZRoutedRpc.instance != null && Time.time >= nextAsk)
			{
				nextAsk = Time.time + AskInterval;
				ZRoutedRpc.instance.InvokeRoutedRPC(AskRpc, at);
			}
			ZDO anchor = VillageRespawn.FindGenerator(at);
			return(CityOutpost.IsAt(CityOutpost.SiteOf(anchor), viking.GetPosition()) ? Village.Unloaded(anchor) : null);
		}

		/// <summary>
		/// On the server, sends a client the anchor of a city with a farm
		/// </summary>
		/// <param name="sender">The client</param>
		/// <param name="at">Where the anchor stands</param>
		private static void OnAsk(long sender, Vector3 at)
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || ZDOMan.instance == null)
			{
				return;
			}
			ZDO anchor = VillageRespawn.FindGenerator(at);
			if (CityOutpost.SiteOf(anchor) != Vector3.zero)
			{
				ZDOMan.instance.ForceSendZDO(sender, anchor.m_uid);
			}
		}
	}
}
