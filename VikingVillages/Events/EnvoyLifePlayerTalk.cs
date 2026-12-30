using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of a Dvergr envoy's rogues and mages answering a player who talks to it (see VillageLife.AnswerTalk) - telling
	/// them its name the first time, then chatting about the visit, and turning to them a while when it's standing,
	/// idling or strolling about
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// The least time between two answers to a player, and how long it faces one it answered, in seconds
		/// </summary>
		private const float PlayerAnswerInterval = 1.5f;
		private const float PlayerFaceTime = 4f;

		/// <summary>
		/// When it may next answer a player, in Time.time seconds, and the player it faces after answering them, until
		/// when
		/// </summary>
		private float nextPlayerAnswer;
		private Player facing;
		private float faceUntil;

		/// <summary>
		/// Answers a player talking to it, on its owner - busy in a fight, telling them its name the first time (see
		/// GameDvergrSpeech.Introduction), noted on the city when it's the Ambassador (see EnvoyAmbassador.NoteKnown), and
		/// otherwise a line about the visit (see EnvoySpeech.DvergrAnswers), a formal one from the Ambassador (see
		/// EnvoySpeech.AmbassadorAnswers), turning to them for PlayerFaceTime seconds
		/// </summary>
		/// <param name="player">The player</param>
		public void AnswerPlayer(Player player)
		{
			if (player == null || Gone() || !nview.IsOwner() || Time.time < nextPlayerAnswer)
			{
				return;
			}
			nextPlayerAnswer = Time.time + PlayerAnswerInterval;
			Character before = VikingSpeech.Speaker;
			VikingSpeech.Speaker = character;
			try
			{
				Host();
				string villageName = ((village != null) ? VillageNames.Get(village) : "");
				Dictionary<string, string> values = WithJarl(EnvoySpeech.Values(player.GetPlayerName(), villageName, "", "", FromAshlands()));
				bool ambassador = IsAmbassador();
				if (ai != null && ai.m_targetCreature != null)
				{
					Say(EnvoySpeech.Pick(Own(ambassador ? EnvoySpeech.AmbassadorBusy : EnvoySpeech.DvergrBusy), values), VikingSpeech.QuickTime);
					return;
				}
				long id = player.GetPlayerID();
				string line;
				if (VikingSpeech.Knows(character, id))
				{
					line = EnvoySpeech.Pick(Own(EnvoyAnswers(ambassador)), values);
				}
				else
				{
					VikingSpeech.Meet(character, id);
					line = GameDvergrSpeech.Introduction(VikingNames.Get(character), ambassador, PCDvergr.PastMistlands(DvergrHome()), values);
					if (ambassador)
					{
						EnvoyAmbassador.NoteKnown(village, id);
					}
				}
				if (line == null)
				{
					return;
				}
				Say(line, VikingSpeech.TalkTime);
				facing = player;
				faceUntil = Time.time + PlayerFaceTime;
			}
			finally
			{
				VikingSpeech.Speaker = before;
			}
		}

		/// <summary>
		/// Tells a player it doesn't know yet its name as they open its inventory (see AnswerPlayer)
		/// </summary>
		/// <param name="player">The player, or null</param>
		public void GreetIfStranger(Player player)
		{
			if (player != null && !VikingSpeech.Knows(character, player.GetPlayerID()))
			{
				AnswerPlayer(player);
			}
		}

		/// <summary>
		/// Turns it to a player who has its inventory open while it's free to (see UpdateFacing) - called every frame it's
		/// open, on its owner, which the player's client is
		/// </summary>
		/// <param name="player">The player, or null</param>
		public void HoldForInventory(Player player)
		{
			facing = player;
			faceUntil = Time.time + VikingInventory.HoldTime;
		}

		/// <summary>
		/// Lets it go back to its day soon after a player has closed its inventory
		/// </summary>
		public void ReleaseInventory()
		{
			faceUntil = Mathf.Min(faceUntil, Time.time + VikingInventory.LingerTime);
		}

		/// <summary>
		/// Picks the lines an envoy's Dvergr or its Ambassador answers a player from - in a city low on food, its sympathy
		/// for the city's hard times EnvoySpeech.LowFoodAnswerChance of the time, and otherwise its lines about the visit
		/// </summary>
		/// <param name="ambassador">Whether it's the Ambassador</param>
		/// <returns>The lines</returns>
		private string[] EnvoyAnswers(bool ambassador)
		{
			if (village != null && village.IsCity() && CityFood.Of(village) != CityFood.Level.Enough && Random.value < EnvoySpeech.LowFoodAnswerChance)
			{
				return(ambassador ? EnvoySpeech.AmbassadorLowFoodAnswers : EnvoySpeech.DvergrLowFoodAnswers);
			}
			return(ambassador ? EnvoySpeech.AmbassadorAnswers : EnvoySpeech.DvergrAnswers);
		}

		/// <summary>
		/// Turns it to the player it answered, holding still, while it's standing, idling or strolling about
		/// </summary>
		/// <returns>True while it faces them, so the rest of its day waits</returns>
		private bool UpdateFacing()
		{
			bool free = (doing == Doing.Idle || doing == Doing.Spot || doing == Doing.Stroll || doing == Doing.Choose);
			if (facing == null || facing.IsDead() || Time.time >= faceUntil || !free)
			{
				facing = null;
				return(false);
			}
			ai.StopMoving();
			Vector3 look = facing.GetEyePoint();
			look.y = character.m_eye.position.y;
			ai.LookAt(look);
			return(true);
		}
	}
}
