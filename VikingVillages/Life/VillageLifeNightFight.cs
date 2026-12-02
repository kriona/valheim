using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC viking's memory of a fight it had in the night - what it fought and whether it was woken for it - kept until
	/// it gathers at the fire the next evening. On watch, it tells the viking it wakes to take over about it rather than
	/// saying it's been quiet (see VikingSpeech.WakeRelief), and the next day it talks about it now and then (see
	/// NightFightSpeech)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On a PC viking, what it fought in the night, like "a greydwarf", or "" when it hasn't since it last gathered at
		/// the fire, and whether it had been asleep and was woken for it
		/// </summary>
		private static readonly int NightFightKey = "kriona.VikingVillages.vikingNightFight".GetStableHashCode();
		private static readonly int NightWokenKey = "kriona.VikingVillages.vikingNightWoken".GetStableHashCode();

		/// <summary>
		/// How recently a viking has to have been asleep for a fight to count as having woken it, in seconds - it's often
		/// woken by the alarm or the noise a moment before it has an enemy
		/// </summary>
		private const float WokenFor = 60f;

		/// <summary>
		/// When the viking was last seen asleep, in Time.time seconds
		/// </summary>
		private float asleepSeenAt = float.MinValue;

		/// <summary>
		/// Notes the viking asleep while it is, and forgets its fight in the night once it gathers at the fire in the
		/// evening - on its owner, every update
		/// </summary>
		private void UpdateNightFight()
		{
			if (job != null && job.Resting())
			{
				asleepSeenAt = Time.time;
			}
			if (job is GatherJob gathering && gathering.Evening() && IsDusk() && NightFight().Length > 0)
			{
				ZDO zdo = nview.GetZDO();
				zdo.Set(NightFightKey, "");
				zdo.Set(NightWokenKey, false);
			}
		}

		/// <summary>
		/// Notes a fight the viking has in the night, the first since it last gathered at the fire - what it fights, and
		/// whether it had just been asleep. An NPC viking, which shelters rather than fights, notes none
		/// </summary>
		/// <param name="target">The enemy it fights, or null</param>
		private void NoteNightFight(Character target)
		{
			if (target == null || !IsNight() || Peaceful() || nview == null || !nview.IsValid() || !nview.IsOwner() || NightFight().Length > 0)
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			zdo.Set(NightFightKey, FoughtPhrase(target));
			zdo.Set(NightWokenKey, Time.time - asleepSeenAt <= WokenFor);
		}

		/// <summary>
		/// Names an enemy the viking fought in the night, for its lines - a player or zombie viking by its name, a living
		/// viking by its own name, which the vikings know whether the local player does or not, or plain "a viking" when
		/// it has none, and anything else by its kind, like "a greydwarf"
		/// </summary>
		/// <remarks>
		/// A living viking's hover name is the local player's view of it, which can be "Viking (?)" with rich text and
		/// what it's doing on a second line, none of which belongs in a spoken line
		/// </remarks>
		/// <param name="target">The enemy</param>
		/// <returns>The phrase for the lines</returns>
		private static string FoughtPhrase(Character target)
		{
			if (VikingCore.IsLivingViking(target))
			{
				string name = VikingNames.Get(target);
				return((name.Length > 0) ? name : "a viking");
			}
			return(NightFightSpeech.EnemyPhrase(target.GetHoverName(), target is Player || VikingCore.IsZombieViking(target)));
		}

		/// <summary>
		/// Gets what the viking fought in the night, since it last gathered at the fire
		/// </summary>
		/// <returns>What it fought, like "a greydwarf", or "" when it hasn't</returns>
		private string NightFight()
		{
			return((nview != null && nview.IsValid()) ? nview.GetZDO().GetString(NightFightKey, "") : "");
		}

		/// <summary>
		/// Checks whether the viking was woken for its fight in the night
		/// </summary>
		/// <returns>True when it was</returns>
		private bool NightWoken()
		{
			return(nview != null && nview.IsValid() && nview.GetZDO().GetBool(NightWokenKey));
		}
	}
}
