using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Whoever pulls a cart through VillageLife.CartPull - a viking of a village, or one of the game's Dvergr guarding a
	/// wandering trader (see EnvoyLife) - walking with it and reaching out to hook it up
	/// </summary>
	internal interface ICartPuller
	{
		/// <summary>
		/// Gets the puller's body
		/// </summary>
		/// <returns>The body</returns>
		Humanoid PullerBody();

		/// <summary>
		/// Walks the puller toward a spot
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="target">The spot</param>
		/// <param name="reach">How near it has to get</param>
		/// <param name="failed">Set to whether it can't get there</param>
		/// <returns>True once it's there</returns>
		bool PullerGo(float dt, Vector3 target, float reach, out bool failed);

		/// <summary>
		/// Forgets that the puller couldn't get somewhere, so its next walk starts afresh
		/// </summary>
		void PullerClearFailed();

		/// <summary>
		/// Stops the puller where it is and has it reach out, as it hooks a cart up
		/// </summary>
		void PullerReach();
	}
}
