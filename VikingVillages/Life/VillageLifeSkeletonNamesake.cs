using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A viking walking past a player's Skelett, raised with the Dead Raiser, that a player named after it - its whole
	/// name or its first name - and remarking on it (see SkeletonNamesakeSpeech)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often the viking looks for a Skelett with its name, how near one has to be, and how long it leaves the same
		/// Skelett be once it's remarked on it, in seconds and meters
		/// </summary>
		private const float NamesakeLookInterval = 2f;
		private const float NamesakeReach = 8f;
		private const float NamesakeAgain = 600f;

		/// <summary>
		/// When the viking next looks for a Skelett with its name, and when it last remarked on each, by the Skelett's ZDO
		/// </summary>
		private float nextNamesakeLook;
		private readonly Dictionary<ZDOID, float> namesakeRemarked = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Has the viking remark on a Skelett with its name within NamesakeReach - awake, out of a fight and not running
		/// from one, and at most once every NamesakeAgain seconds for each Skelett - on its owner, every update
		/// </summary>
		private void UpdateSkeletonNamesake()
		{
			if (Time.time < nextNamesakeLook)
			{
				return;
			}
			nextNamesakeLook = Time.time + NamesakeLookInterval + Random.Range(0f, NamesakeLookInterval);
			if (inBed || dulled || fleeing || ai.m_targetCreature != null || (job != null && job.Resting()))
			{
				return;
			}
			string name = VikingNames.Get(humanoid);
			if (name.Length == 0)
			{
				return;
			}
			enemiesNear.Clear();
			Character.GetCharactersInRange(transform.position, NamesakeReach, enemiesNear);
			foreach (Character other in enemiesNear)
			{
				if (other == null || other.IsDead() || other.m_nview == null || !other.m_nview.IsValid() || Utils.GetPrefabName(other.gameObject) != SkeletonNamesakeSpeech.SkeletonPrefab)
				{
					continue;
				}
				Tameable tame = other.GetComponent<Tameable>();
				if (tame == null || !SkeletonNamesakeSpeech.SameName(name, tame.GetText()))
				{
					continue;
				}
				ZDOID id = other.GetZDOID();
				if (namesakeRemarked.TryGetValue(id, out float last) && Time.time - last < NamesakeAgain)
				{
					continue;
				}
				namesakeRemarked[id] = Time.time;
				VikingSpeech.Say(humanoid, LineMemory.ChooseFor(humanoid, SkeletonNamesakeSpeech.Lines), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				Plugin.Log.LogInfo("Namesake: " + LogName() + " walked past a Skelett named " + tame.GetText() + " at " + Coords.Of(other.transform.position, "F1"));
				return;
			}
		}
	}
}
