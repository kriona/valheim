using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// An envoy's rogues and mages staying alert, their weapons drawn (see DvergrSheathe), from when a raid on the city
	/// they visit begins until it's over, with an enemy in sight or not (see CITIES.md's Dvergr Envoy)
	/// </summary>
	/// <remarks>
	/// The game's AI senses all around it and runs once it's alerted, and calms down 30 seconds after it last sensed an
	/// enemy. So the raid's alert is only what everyone sees: the game's AI is given back the alert it would have without
	/// the raid whenever it runs (see LetGoOfAlert), which has it notice, go after and give up on enemies as it always
	/// does, and the raid's alert is put back right after (see HoldAlert). It's set without the game's own SetAlerted, so
	/// it plays no sound
	/// </remarks>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// On its owner, whether a raid keeps it alert, whether the game's AI would have it alerted without the raid, and
		/// whether the game's AI has that back now while it runs
		/// </summary>
		private bool raidAlert;
		private bool ownAlert;
		private bool letGo;

		/// <summary>
		/// Whether its owner has shown everyone whether it's alerted since it loaded
		/// </summary>
		private bool alertShown;

		/// <summary>
		/// Checks whether it's one that a raid on its city has alert unless it's sitting (see CityRaid.EnvoyAlert)
		/// </summary>
		/// <param name="seated">Whether it's sitting</param>
		/// <returns>True when it is</returns>
		private bool AlertInRaid(bool seated)
		{
			if (character == null || character is LivingVikingBody || Zdo() == null || !ServerCheck.Active)
			{
				return(false);
			}
			Village host = Host();
			return(host != null && CityRaid.EnvoyAlert(host.IsCity(), IsTraveler() || InMerchantParty(), seated, VillageRaids.On(host)));
		}

		/// <summary>
		/// Checks whether it's sitting in a tavern, or on its way to a chair there, with a raid on that has it up and alert
		/// </summary>
		/// <returns>True when it is</returns>
		private bool LeavesTavernForRaid()
		{
			return((doing == Doing.TavernSit || inTavernChair) && AlertInRaid(false));
		}

		/// <summary>
		/// Gives the game's AI back the alert it would have without the raid, before it runs
		/// </summary>
		/// <returns>True when it did, so the raid's alert has to be put back after (see HoldAlert)</returns>
		public bool LetGoOfAlert()
		{
			if (!raidAlert || letGo)
			{
				return(false);
			}
			letGo = true;
			ai.m_alerted = ownAlert;
			return(true);
		}

		/// <summary>
		/// Puts the raid's alert back once the game's AI has run, on its owner, noting what the game's AI made of its own -
		/// starting it as the raid begins, or as it comes, loads or gets up from its chair during one, and going back to the
		/// game's own alert once the raid is over
		/// </summary>
		public void HoldAlert()
		{
			if (ai == null)
			{
				return;
			}
			if (letGo)
			{
				letGo = false;
				ownAlert = ai.m_alerted;
			}
			if (nview == null || !nview.IsValid() || !nview.IsOwner())
			{
				raidAlert = false;
				return;
			}
			if (!character.IsDead() && AlertInRaid(Seated()))
			{
				if (!raidAlert)
				{
					raidAlert = true;
					ownAlert = ai.m_alerted;
					Plugin.Log.LogInfo(LogName() + " is alert for the raid on " + VillageNames.Get(village));
				}
				ShowAlert(true);
			}
			else if (raidAlert)
			{
				raidAlert = false;
				ShowAlert(ownAlert);
			}
			else if (!alertShown)
			{
				// One saved during a raid loads with its ZDO still alerted, though the game's AI starts out calm
				ShowAlert(ai.m_alerted);
			}
			alertShown = true;
		}

		/// <summary>
		/// Sets whether it's alerted for every client to see, as the game's BaseAI.SetAlerted does, but without its sound
		/// </summary>
		/// <param name="alert">Whether it's alerted</param>
		private void ShowAlert(bool alert)
		{
			ai.m_alerted = alert;
			ai.m_animator.SetBool("alert", alert);
			nview.GetZDO().Set(ZDOVars.s_alert, alert);
		}

		/// <summary>
		/// Has it look calm while the game's talk looks for a player to greet or chat to, on any client, when a raid keeps
		/// it alert - so it sees only those in front of it, and doesn't talk to more of them for being alert
		/// </summary>
		/// <returns>True when it did, so its alert has to be put back after</returns>
		public bool CalmForTalk()
		{
			if (ai == null || !ai.m_alerted || !AlertInRaid(Seated()))
			{
				return(false);
			}
			ai.m_alerted = false;
			return(true);
		}

		/// <summary>
		/// Puts its alert back after the game's talk has looked for a player (see CalmForTalk)
		/// </summary>
		public void AlertAfterTalk()
		{
			ai.m_alerted = true;
		}
	}
}
