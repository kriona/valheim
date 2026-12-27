using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of a Dvergr envoy holding still, facing a city's viking going to shake its hand or shaking it (see
	/// VillageLife.ShakeHandsWith) - the Merchant once their deal is struck, and at the gate as it comes in and as it
	/// leaves, the Jarl with the Ambassador and the Jarl's spouse with the other mage keeping with the Jarl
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
		/// Whether it has shaken its escort's hand at the gate as it leaves, or they were asked to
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
		/// Gets it up out of its chair for a handshake on command (see ShakeCommand)
		/// </summary>
		public void StandForShake()
		{
			LeaveSeat();
		}

		/// <summary>
		/// Has it hold still, facing a player holding out their hand, for them to shake its hand as they step up (see
		/// PartnerEmotes), on its owner - unless it's sitting
		/// </summary>
		/// <param name="player">The player</param>
		public void ShakeWith(Player player)
		{
			if (seated)
			{
				return;
			}
			shakenBy = player;
			shakenUntil = Time.time + PartnerEmotes.HoldTime(character, player);
			PartnerEmotes.SendAgree(character, player, PlayerPoses.ShakeCommand);
		}

		/// <summary>
		/// Keeps it still, facing the viking or player shaking its hand, in place of the rest of its day - letting go once
		/// its time is up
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
		/// Has its escort - the Jarl, or the Jarl's spouse - shake its hand as it parts from them at the gate, once, and
		/// checks whether they're still at it
		/// </summary>
		/// <param name="escort">The escort's life</param>
		/// <returns>True while its escort is going to shake its hand or shaking it, so it waits</returns>
		private bool ShakeAtGate(VillageLife escort)
		{
			if (!shookAtGate)
			{
				shookAtGate = true;
				escort.ShakeHandsWith(character, (IsAmbassador() ? "as the Dvergr Ambassador leaves" : "as the Ambassador's fellow mage leaves"));
			}
			return(escort.ShakesHandsWith(character));
		}
	}
}
