using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Mourning one of the village's vikings who died (see MournJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds a corpse of the viking's village for it to mourn, when it would drop what it's doing for that (see
		/// YieldsToMourning) - the nearest within MournRange that stays dead and that it hasn't mourned yet, with fewer
		/// than MournersMax mourning it and no enemy within MournClear of it, and not afloat (see CorpseAfloat)
		/// </summary>
		/// <returns>The job, or null when there's none</returns>
		private Job FindMourning()
		{
			if (!YieldsToMourning())
			{
				return(null);
			}
			Ragdoll corpse = VillageFallen.NearestCorpse(village, transform.position, MournRange, (Ragdoll candidate) => mourned.Contains(candidate.m_nview.GetZDO().m_uid) || Mourners(candidate) >= MournersMax || CorpseAfloat(candidate));
			if (corpse == null || Village.FindEnemyNear(corpse.GetAverageBodyPosition(), MournClear) != null)
			{
				return(null);
			}
			return(new MournJob(this, corpse));
		}

		/// <summary>
		/// Checks whether the viking drops its job to mourn one of its village - anything but mourning already, hunting,
		/// cooking or lightening its load, and never while it keeps watch, lies in bed, rests with its senses dulled or
		/// swims
		/// </summary>
		/// <returns>True when it does</returns>
		private bool YieldsToMourning()
		{
			if (IsWatch() || inBed || dulled || humanoid.IsSwimming() || (job != null && job.Resting()) || VillageRaids.On(village))
			{
				return(false);
			}
			return(!(job is MournJob || job is HuntJob || job is CookJob || job is UnburdenJob));
		}

		/// <summary>
		/// Checks whether a corpse is out in water too deep for the viking to wade (see OutInDeepWater)
		/// </summary>
		/// <param name="corpse">The corpse</param>
		/// <returns>True when it is</returns>
		private bool CorpseAfloat(Ragdoll corpse)
		{
			return(OutInDeepWater(corpse.GetAverageBodyPosition()));
		}

		/// <summary>
		/// Checks whether the spot of one of the dead is out in water too deep for the viking to wade, where it would have
		/// to swim to mourn them - by the ground under it and the calm water, so it's the same on every wave - and not on
		/// a deck or a boat there
		/// </summary>
		/// <param name="spot">The spot, at the height they lie or died at</param>
		/// <returns>True when it is</returns>
		private bool OutInDeepWater(Vector3 spot)
		{
			if (ZoneSystem.instance == null)
			{
				return(false);
			}
			return(HasToSwim(new Vector3(spot.x, ZoneSystem.instance.m_waterLevel, spot.z)) && !HarborEdge.LiesOnDeck(spot));
		}

		/// <summary>
		/// Counts the vikings on this client mourning a corpse
		/// </summary>
		/// <param name="corpse">The corpse</param>
		/// <returns>How many are</returns>
		private static int Mourners(Ragdoll corpse)
		{
			int count = 0;
			foreach (VillageLife life in All)
			{
				if (life.job is MournJob mourning && mourning.Corpse == corpse)
				{
					count++;
				}
			}
			return(count);
		}

		/// <summary>
		/// Works out the spots around a corpse a viking tries to mourn it from, in order, as offsets from the corpse on
		/// the ground - near from it at the angle it comes from, then turned around it a step at a time, one way and then
		/// the other, to the far side, then the same on rings farther out, near apart, and last on a ring far from it
		/// </summary>
		/// <param name="angle">The angle it comes from, in degrees clockwise from the world's forward axis</param>
		/// <param name="near">How far from the corpse it stands first, in meters</param>
		/// <param name="far">How far from the corpse it stands at most, in meters</param>
		/// <param name="step">How far around the corpse it turns at a time, in degrees</param>
		/// <returns>The offsets, across (x) and along the world's forward axis (y), in meters</returns>
		internal static List<Vector2> MournOffsets(float angle, float near, float far, float step)
		{
			List<float> rings = new List<float>();
			for (float ring = near; ring < far; ring += near)
			{
				rings.Add(ring);
			}
			rings.Add(far);
			int turns = Mathf.Max(1, Mathf.RoundToInt(360f / step));
			List<Vector2> offsets = new List<Vector2>();
			foreach (float ring in rings)
			{
				for (int i = 0; i < turns; i++)
				{
					float turned = (angle + Fan(i, step)) * Mathf.Deg2Rad;
					offsets.Add(new Vector2(Mathf.Sin(turned) * ring, Mathf.Cos(turned) * ring));
				}
			}
			return(offsets);
		}

		/// <summary>
		/// Walking over to the corpse of one of the village's vikings and mourning it - standing by it, facing it, with
		/// the player's emotes of grief now and then, and maybe a word of farewell
		/// </summary>
		private class MournJob : Job
		{
			/// <summary>
			/// The corpse it mourns
			/// </summary>
			public readonly Ragdoll Corpse;

			/// <summary>
			/// Whether the viking says a word of farewell, so the others mourning the corpse know one will
			/// </summary>
			public bool Speaks;

			/// <summary>
			/// Where by the corpse it stands, until when it stands there - or -1 until it's there - when it next grieves,
			/// and when it speaks, or -1 when it doesn't or already has
			/// </summary>
			private Vector3 spot;
			private float until = -1f;
			private float nextGrieve;
			private float speakAt = -1f;

			/// <summary>
			/// Whether it has grieved by the corpse yet, kneeling the first time
			/// </summary>
			private bool grieved;

			/// <summary>
			/// Where the corpse lay when the viking last saw it, so it can pick up the gear the dead dropped there once it
			/// has mourned, even when the corpse is gone by then
			/// </summary>
			private Vector3 lay;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="corpse">The corpse</param>
			public MournJob(VillageLife owner, Ragdoll corpse) : base(owner)
			{
				Corpse = corpse;
			}

			/// <summary>
			/// Notes the corpse as mourned, so the viking doesn't come back to it, and picks where it stands - MournDistance
			/// from the corpse, on the side it comes from, turned farther around it for each viking already mourning it.
			/// When that's by a fire (see FireSafety.ByFire), as it is for a corpse lying on a hearth, it takes the first
			/// spot of MournOffsets that isn't, out to WaitFar from the corpse, or WaitFar from it on the side it comes from
			/// when none is clear
			/// </summary>
			public override void Begin()
			{
				if (life.mourned.Count >= CorpseMemory)
				{
					life.mourned.Clear();
				}
				life.mourned.Add(Corpse.m_nview.GetZDO().m_uid);
				Vector3 body = Corpse.GetAverageBodyPosition();
				Vector3 from = life.transform.position - body;
				from.y = 0f;
				float angle = ((from.sqrMagnitude < 0.01f) ? Random.Range(0f, 360f) : Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg);
				int index = Mathf.Max(0, Mourners(Corpse) - 1);
				angle += Fan(index, 360f / MournersMax);
				List<Vector2> offsets = MournOffsets(angle, MournDistance, WaitFar, MournTurnStep);
				spot = body + new Vector3(offsets[0].x, 0f, offsets[0].y);
				if (!FireSafety.ByFire(spot))
				{
					return;
				}
				bool moved = false;
				string how = "none clear of it, so it mourns from " + WaitFar.ToString("F0") + "m off on the side it comes from";
				spot = body + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * WaitFar;
				for (int i = 1; i < offsets.Count; i++)
				{
					Vector3 tried = body + new Vector3(offsets[i].x, 0f, offsets[i].y);
					if (!FireSafety.ByFire(tried))
					{
						spot = tried;
						moved = true;
						how = "so it mourns from " + Coords.Of(tried, "F1") + ", " + offsets[i].magnitude.ToString("F1") + "m from the corpse";
						break;
					}
				}
				TestLog.Count("Mourning spots moved off a fire", (moved ? "moved" : "none clear"));
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Mourn: " + TestLog.Name(life.humanoid, "F1") + " finds its spot by the corpse of " + VikingNames.Get(Corpse.m_nview.GetZDO()) + " at " + Coords.Of(body, "F1") + " by a fire, " + how);
				}
			}

			/// <summary>
			/// Walks to its spot by the corpse, stopping short once it's MournDistance from the corpse unless that's by a
			/// fire - or mourns from where it got to when it can't get there but is within WaitFar of the corpse - then faces
			/// the corpse, grieving every so often and saying its farewell once. Once
			/// it has mourned, it goes on to pick up the gear the dead dropped, the way it does what an enemy it killed
			/// dropped (see FindKillLoot). It gives up, leaving the gear, when the corpse drifts out into deep water (see
			/// CorpseAfloat) or it would have to swim to stay by it. It doesn't come back to the corpse after that, even
			/// when it drifts back in, since Begin noted it as mourned
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has mourned long enough, or the corpse is gone, out of reach or out in deep water
			/// </returns>
			public override bool Tick(float dt)
			{
				if (Corpse == null || Corpse.m_nview == null || !Corpse.m_nview.IsValid())
				{
					if (until >= 0f)
					{
						Mourned();
					}
					return(true);
				}
				if (life.CorpseAfloat(Corpse))
				{
					return(true);
				}
				Vector3 body = Corpse.GetAverageBodyPosition();
				lay = body;
				if (until < 0f)
				{
					if (Utils.DistanceXZ(life.transform.position, spot) > 0.5f && (Utils.DistanceXZ(life.transform.position, body) > MournDistance + 0.5f || FireSafety.ByFire(life.transform.position)))
					{
						life.Go(dt, spot, 0.5f, false);
						if (!life.moveFailed)
						{
							return(false);
						}
						if (Utils.DistanceXZ(life.transform.position, body) > WaitFar)
						{
							return(true);
						}
						life.moveFailed = false;
					}
				}
				// It can swim across a stream on the way there, but doesn't stand by the corpse in the water
				if (life.humanoid.IsSwimming())
				{
					return(true);
				}
				if (until < 0f)
				{
					until = Time.time + Random.Range(MournTimeMin, MournTimeMax);
					nextGrieve = Time.time + Random.Range(0.5f, 1.5f);
					if (!OtherSpeaks() || Random.value < MournSpeakChance)
					{
						Speaks = true;
						speakAt = Time.time + Random.Range(MournSpeakDelayMin, MournSpeakDelayMax);
					}
				}
				life.Face(body);
				if (Time.time >= nextGrieve)
				{
					// It kneels by the dead first, then grieves however it's moved to
					VikingPoses.Grieve(life.humanoid, !grieved);
					grieved = true;
					nextGrieve = Time.time + Random.Range(GrieveIntervalMin, GrieveIntervalMax);
				}
				if (speakAt >= 0f && Time.time >= speakAt)
				{
					speakAt = -1f;
					VikingSpeech.Chatter(life.humanoid, VikingSpeech.Mourn(VikingNames.Get(Corpse.m_nview.GetZDO())), VikingSpeech.TalkTime);
				}
				if (Time.time < until)
				{
					return(false);
				}
				Mourned();
				return(true);
			}

			/// <summary>
			/// Notes where the corpse lay as the spot of a kill, so the viking picks up what lies around it next (see
			/// PicksUpKillLoot)
			/// </summary>
			private void Mourned()
			{
				life.killSpot = lay;
				life.killAt = Time.time;
			}

			/// <summary>
			/// Describes the job for the debug hover text - walking to the corpse, or standing by it and how long it stays
			/// </summary>
			/// <returns>The description</returns>
			public override string Describe()
			{
				if (Corpse == null)
				{
					return("Mourn, the corpse is gone");
				}
				return((until < 0f) ? "Mourn, walking to the corpse, " + Utils.DistanceXZ(life.transform.position, spot).ToString("F1") + "m off" : "Mourn by the corpse, " + Mathf.Max(0f, until - Time.time).ToString("F0") + "s left");
			}

			/// <summary>
			/// Checks whether another viking on this client mourning the same corpse says a word of farewell
			/// </summary>
			/// <returns>True when one does</returns>
			private bool OtherSpeaks()
			{
				foreach (VillageLife other in All)
				{
					if (other != life && other.job is MournJob mourning && mourning.Corpse == Corpse && mourning.Speaks)
					{
						return(true);
					}
				}
				return(false);
			}
		}
	}
}
