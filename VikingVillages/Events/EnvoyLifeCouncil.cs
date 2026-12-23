using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Dvergr Ambassador holding its talks with the Jarl in the Jarl's house through the visit - one talk of the
	/// visit's script after another, CouncilPauseMin to CouncilPauseMax seconds apart, the other mage keeping with the
	/// Jarl and the Jarl's spouse joining in from their chairs (see EnvoyCouncilSpeech). The other mage starts no talks of
	/// its own there, and sits at its spot between them
	/// </summary>
	/// <remarks>
	/// The script and the next talk are kept on the Ambassador's ZDO, so a client taking the Ambassador over goes on from
	/// where the last left off. A talk is counted as had once it starts, so one a fight breaks off isn't started again
	/// </remarks>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// On the Ambassador's ZDO, the script its visit follows (see EnvoyCouncilSpeech.Scripts) and the place in it of
		/// the next talk it could have
		/// </summary>
		public static readonly int CouncilScriptKey = "kriona.VikingVillages.envoyCouncilScript".GetStableHashCode();
		public static readonly int CouncilNextKey = "kriona.VikingVillages.envoyCouncilNext".GetStableHashCode();

		/// <summary>
		/// How long the Ambassador sits between its talks with the Jarl, at least and at most, in seconds
		/// </summary>
		internal const float CouncilPauseMin = 5f;
		internal const float CouncilPauseMax = 10f;

		/// <summary>
		/// How long the Ambassador waits at most for the Jarl's spouse to take their seat before its first talk, and how
		/// often it looks whether they have, in seconds
		/// </summary>
		private const float CouncilSpouseWait = 60f;
		private const float CouncilSpouseLook = 2f;

		/// <summary>
		/// The professions of the shopkeepers the talks name, in the order EnvoyCouncilSpeech.Shopkeepers has them
		/// </summary>
		internal static readonly CityProfessions.Profession[] ShopkeeperProfessions = { CityProfessions.Profession.Merchant, CityProfessions.Profession.Brewer, CityProfessions.Profession.Smith, CityProfessions.Profession.Chef, CityProfessions.Profession.Weaver };

		/// <summary>
		/// Whether the Ambassador has just had a talk with the Jarl, and sits a while before the next
		/// </summary>
		private bool councilPause;

		/// <summary>
		/// When the Ambassador started waiting for the Jarl's spouse before its first talk, in Time.time seconds, or -1
		/// before it has
		/// </summary>
		private float councilWaitSince = -1f;

		/// <summary>
		/// How long it stands or sits at its spot the next time, in seconds, or -1 for a while picked at random (see
		/// RunSpot)
		/// </summary>
		private float spotFor = -1f;

		/// <summary>
		/// Picks what one keeping with the Jarl does in the Jarl's house - the Ambassador starting the next talk once it
		/// has sat a while after the last, sitting a while first for the Jarl's spouse on their way (see WaitsForSpouse),
		/// and the other mage, or the Ambassador with no talk to have, sitting at its spot
		/// </summary>
		/// <param name="jarl">The Jarl, when this client runs them</param>
		/// <param name="free">Whether the Jarl has come to their place in the house, near enough to talk with</param>
		private void ChooseWithJarl(VillageLife jarl, bool free)
		{
			if (IsAmbassador() && free)
			{
				if (councilPause)
				{
					councilPause = false;
					spotFor = Random.Range(CouncilPauseMin, CouncilPauseMax);
				}
				else if (WaitsForSpouse())
				{
					spotFor = CouncilSpouseLook;
				}
				else if (StartCouncilTalk(jarl))
				{
					councilPause = true;
					return;
				}
			}
			until = -1f;
			SetDoing(Doing.Spot);
		}

		/// <summary>
		/// Checks whether the Ambassador holds off its first talk for the Jarl's spouse - for CouncilSpouseWait at most,
		/// while they're free to come and not in their seat yet (see VillageLife.ComingToEnvoy). A spouse who comes later
		/// joins in from the next talk on
		/// </summary>
		/// <returns>True while it waits, false once the talks have begun, or with no spouse on their way that this client
		/// runs</returns>
		private bool WaitsForSpouse()
		{
			ZDO zdo = Zdo();
			if (zdo == null || zdo.GetInt(CouncilNextKey, 0) > 0)
			{
				return(false);
			}
			VillageLife spouse = VillageLife.JarlSpouseIn(village);
			if (spouse == null || !spouse.ComingToEnvoy())
			{
				return(false);
			}
			if (councilWaitSince < 0f)
			{
				councilWaitSince = Time.time;
				Plugin.Log.LogInfo(EscortedName() + " waits for " + spouse.LogName() + " to sit down before talking with the Jarl");
			}
			return(Time.time - councilWaitSince < CouncilSpouseWait);
		}

		/// <summary>
		/// Starts the next talk of the visit's script with the Jarl, the other mage keeping with the Jarl and the Jarl's
		/// spouse joining in when they're there - picking the script first when the Ambassador has none (see
		/// EnvoyAmbassador.Dress)
		/// </summary>
		/// <param name="jarl">The Jarl</param>
		/// <returns>False once the script has no talk left</returns>
		private bool StartCouncilTalk(VillageLife jarl)
		{
			ZDO zdo = Zdo();
			if (zdo == null)
			{
				return(false);
			}
			int script = zdo.GetInt(CouncilScriptKey, -1);
			if (script < 0 || script >= EnvoyCouncilSpeech.Scripts.Length)
			{
				script = EnvoyCouncilSpeech.PickScript(-1, Random.value);
				zdo.Set(CouncilScriptKey, script);
			}
			EnvoyLife mage = CouncilMage();
			VillageLife spouse = VillageLife.JarlSpouseIn(village);
			if (spouse != null && (!spouse.HostsEnvoySettled() || Utils.DistanceXZ(spouse.transform.position, transform.position) > ShopTalkReach))
			{
				spouse = null;
			}
			Character jarlBody = jarl.Body();
			string dead = EnvoyCouncilSpeech.DeadNames(VillageFallen.Names(village));
			EnvoyCouncilSpeech.Facts facts = new EnvoyCouncilSpeech.Facts
			{
				Ashlands = FromAshlands(),
				// The Jarl is an Elsa whatever their byname
				Elsa = VikingNames.IsElsa(VikingNames.Get(jarlBody)),
				MageMark = EnvoyCouncilSpeech.MageMarkOf(Utils.GetPrefabName(gameObject)),
				HasDead = (dead.Length > 0),
				HasMage = (mage != null),
				HasSpouse = (spouse != null)
			};
			Dictionary<string, string> names = new Dictionary<string, string>
			{
				{ EnvoyCouncilSpeech.JarlToken, VikingNames.CallName(jarlBody) },
				{ EnvoyCouncilSpeech.AmbassadorToken, zdo.GetString(DvergrNames.NameKey) },
				{ EnvoyCouncilSpeech.VillageToken, VillageNames.Get(village) },
				{ EnvoyCouncilSpeech.DeadToken, dead }
			};
			for (int i = 0; i < EnvoyCouncilSpeech.Shopkeepers.Length; i++)
			{
				EnvoyCouncilSpeech.AddShopkeeper(names, EnvoyCouncilSpeech.Shopkeepers[i], VillageLife.CityProfessionName(village, ShopkeeperProfessions[i]));
			}
			int index = EnvoyCouncilSpeech.NextTalk(script, zdo.GetInt(CouncilNextKey, 0), facts, names, out List<EnvoyCouncilSpeech.Line> lines);
			if (index < 0)
			{
				return(false);
			}
			zdo.Set(CouncilNextKey, index + 1);
			string[] texts = new string[lines.Count];
			Character[] speakers = new Character[lines.Count];
			for (int i = 0; i < lines.Count; i++)
			{
				texts[i] = lines[i].Text;
				speakers[i] = SpeakerOf(lines[i].Speaker, jarlBody, mage, spouse);
			}
			EnvoyTalk session = new EnvoyTalk(character, jarlBody, texts, speakers);
			jarl.JoinEnvoyTalk(session);
			if (spouse != null)
			{
				spouse.JoinFromSeat(session);
			}
			if (mage != null)
			{
				mage.JoinCouncil(session);
			}
			talk = session;
			SetDoing(Doing.Talk);
			return(true);
		}

		/// <summary>
		/// Finds who says a line of the Ambassador's talk with the Jarl
		/// </summary>
		/// <param name="speaker">Who says it, by its letter (see EnvoyCouncilSpeech.Ambassador and the rest)</param>
		/// <param name="jarl">The Jarl</param>
		/// <param name="mage">The other mage keeping with the Jarl, or null</param>
		/// <param name="spouse">The Jarl's spouse, or null</param>
		/// <returns>The one who says it</returns>
		private Character SpeakerOf(char speaker, Character jarl, EnvoyLife mage, VillageLife spouse)
		{
			switch (speaker)
			{
				case EnvoyCouncilSpeech.Jarl:
					return(jarl);
				case EnvoyCouncilSpeech.Mage:
					return((mage != null) ? mage.Body() : null);
				case EnvoyCouncilSpeech.Spouse:
					return((spouse != null) ? spouse.Body() : null);
				default:
					return(character);
			}
		}

		/// <summary>
		/// Finds the other mage keeping with the Jarl, when it's in the Jarl's house near the Ambassador
		/// </summary>
		/// <returns>Its life, or null</returns>
		private EnvoyLife CouncilMage()
		{
			foreach (EnvoyLife other in KeepingWith(village, Envoy.CityJarl))
			{
				if (other != this && !other.IsAmbassador() && Utils.DistanceXZ(other.transform.position, transform.position) <= ShopTalkReach)
				{
					return(other);
				}
			}
			return(null);
		}

		/// <summary>
		/// Has the other mage keeping with the Jarl join in the Ambassador's talk with the Jarl from its chair, when this
		/// client runs it and it's sitting at its spot or picking what to do - turning to whoever speaks
		/// </summary>
		/// <param name="session">The talk</param>
		/// <returns>True when it joined in</returns>
		internal bool JoinCouncil(EnvoyTalk session)
		{
			if (nview == null || !nview.IsOwner() || Gone() || (doing != Doing.Spot && doing != Doing.Choose))
			{
				return(false);
			}
			SetDoing(Doing.Talk);
			talk = session;
			return(true);
		}
	}
}
