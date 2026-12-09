using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of a Dvergr envoy holding still, facing a city's viking going to shake its hand or shaking it (see
	/// VillageLife.ShakeHandsWith) - the Merchant once their deal is struck, and the Jarl with the Ambassador at the gate
	/// as it comes in and as it leaves
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// How long it holds still once it was last told to, in seconds - the one shaking its hand tells it every update
		/// </summary>
		private const float ShakeHoldTime = 0.5f;

		/// <summary>
		/// The viking going to shake its hand or shaking it, and until when it holds still facing them, in Time.time
		/// seconds
		/// </summary>
		private Character shakenBy;
		private float shakenUntil;

		/// <summary>
		/// Whether the Ambassador has shaken the Jarl's hand at the gate as it leaves, or the Jarl was asked to
		/// </summary>
		private bool shookAtGate;

		/// <summary>
		/// Has it hold still, facing a viking going to shake its hand or shaking it, for ShakeHoldTime more
		/// </summary>
		/// <param name="by">The viking</param>
		public void HoldForShake(Character by)
		{
			shakenBy = by;
			shakenUntil = Time.time + ShakeHoldTime;
		}

		/// <summary>
		/// Keeps it still, facing the viking shaking its hand, in place of the rest of its day - letting go once they stop
		/// telling it to
		/// </summary>
		/// <returns>True while it holds still</returns>
		private bool UpdateShaken()
		{
			if (shakenBy == null || Time.time >= shakenUntil || shakenBy.IsDead())
			{
				shakenBy = null;
				return(false);
			}
			Face(shakenBy.transform.position);
			return(true);
		}

		/// <summary>
		/// Has the Jarl shake the Ambassador's hand as it parts from them at the gate, once - and checks whether they're
		/// still at it
		/// </summary>
		/// <param name="jarl">The Jarl's life</param>
		/// <returns>True while the Jarl is going to shake its hand or shaking it, so it waits</returns>
		private bool ShakeAtGate(VillageLife jarl)
		{
			if (!shookAtGate)
			{
				shookAtGate = true;
				jarl.ShakeHandsWith(character, "as the Dvergr Ambassador leaves");
			}
			return(jarl.ShakesHandsWith(character));
		}
	}
}
