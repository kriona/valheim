using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Rebuilding a piece of the village that was destroyed (see RebuildJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Makes sure the viking carries all the wood a job takes, getting more when it doesn't - from the village's
		/// chests first, then the ground, as many times as it takes, starting from what it carries already
		/// </summary>
		/// <param name="needed">The wood the job takes</param>
		/// <param name="run">The job's wood run, started and finished here</param>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="done">Set to true when there's no wood left to get, so the job is over</param>
		/// <param name="overload">True to get all of it however laden that leaves the viking</param>
		/// <returns>True once it carries enough</returns>
		private bool HaveWood(int needed, ref WoodRun run, float dt, out bool done, bool overload = false)
		{
			done = false;
			if (CarriedWood() >= needed)
			{
				return(true);
			}
			if (run == null)
			{
				run = new WoodRun(this, needed, true, overload);
			}
			if (run.Tick(dt))
			{
				run = null;
				return(false);
			}
			done = run.None;
			return(false);
		}

		/// <summary>
		/// Checks whether the viking is held back by its load as it builds back a piece of the village or builds a bridge,
		/// which it sees through first, since breaking off would have it put what that takes back in a chest (see
		/// UnburdenJob)
		/// </summary>
		/// <returns>True when it is</returns>
		private bool HaulsForRebuild()
		{
			return((job is RebuildJob || job is BridgeJob) && body.IsEncumbered());
		}

		/// <summary>
		/// Gets the ground by a piece, or the water over it, where a viking looks for its way to the piece
		/// </summary>
		/// <param name="piece">Where the piece stands</param>
		/// <returns>The spot</returns>
		private Vector3 GroundBy(Vector3 piece)
		{
			piece.y = Mathf.Max(VillageShoreBoat.GroundHeight(piece.x, piece.z), ZoneSystem.instance.m_waterLevel);
			return(piece);
		}

		/// <summary>
		/// Rebuilding a piece of the village that was destroyed, paying what a player pays for it (see PieceCosts) -
		/// getting what it takes besides wood, like a barrel's hoop, from the village's chests, then wood from the
		/// village's chests or the ground until it carries the piece's wood, then swinging at where it stood and putting
		/// it back, using them up along with the boss drops it takes from the village's hidden store (see BossStore). It
		/// carries all of it at once, however laden that leaves it, and walks encumbered until the piece is built
		/// </summary>
		private class RebuildJob : Job
		{
			private readonly PieceRecord record;
			private readonly bool isFire;

			/// <summary>
			/// Whether it's the portal of the city's farm in the Meadows, which the farm's chest keeps spares for
			/// </summary>
			private readonly bool farmPortal;

			private readonly List<KeyValuePair<string, int>> needs;
			private readonly List<KeyValuePair<string, int>> bossDrops;
			private readonly CraftFetch fetch;
			private readonly bool penFence;
			private WoodRun run;
			private HammerWork work;

			/// <summary>
			/// Whether it carries what the piece takes and walks to a piece of a pen's fence, wall or gate, which it builds
			/// back from inside the pen when that's where its way leads (see GoesIntoPens) - a gap seen from inside the
			/// pen's gate is walked to through the gate
			/// </summary>
			public bool IntoPen { get; private set; }

			/// <summary>
			/// When it next looks for an enemy near the piece (see DropsWorkAt)
			/// </summary>
			private float nextEnemyCheck;

			/// <summary>
			/// Whether it has looked for a swim on the way to the piece that a bridge could save (see WaitsForBridge)
			/// </summary>
			private bool bridgeChecked;

			/// <summary>
			/// Makes the job, with the piece already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="missing">The piece</param>
			/// <param name="fire">True when it's the village's bonfire or campfire, which is built back as the village's</param>
			public RebuildJob(VillageLife owner, PieceRecord missing, bool fire) : base(owner)
			{
				record = missing;
				isFire = fire;
				farmPortal = (owner.village != null && CityOutpostBuilder.IsPortal(owner.village.Zdo, missing));
				needs = (farmPortal ? CityOutpostBuilder.PortalNeeds(missing) : PieceCosts.OthersOf(missing.Prefab, missing.Skin));
				bossDrops = PieceCosts.BossDropsOf(missing.Prefab, missing.Skin);
				fetch = new CraftFetch(owner, true);
				work = new HammerWork(owner, RebuildSwings);
				penFence = (owner.village != null && owner.PenOf(missing) != null);
			}

			/// <summary>
			/// Gets what the piece takes besides wood, gathers the wood, then builds the piece
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's built, what it takes besides wood is gone, there's no more wood to gather, or it
			/// can't get there, which it notes toward giving up on the piece (see NoteRebuildMissed), and for a piece of a
			/// pen's fence (see NoteRebuildStuck), or it leaves it for an enemy near it (see DropsWorkAt) or until
			/// there's a bridge to it (see WaitsForBridge)</returns>
			public override bool Tick(float dt)
			{
				IntoPen = false;
				// The village's fire is built back whatever enemies are near
				if (!isFire && life.DropsWorkAt(record.Position, ref nextEnemyCheck))
				{
					life.ai.StopMoving();
					return(true);
				}
				// It looks for a swim on the way once, from the village, before it gathers anything
				if (!isFire && !bridgeChecked)
				{
					bridgeChecked = true;
					if (life.WaitsForBridge(life.GroundBy(record.Position), "missing " + RecordName(record)))
					{
						DropExpired(life.rebuildAvoided);
						life.rebuildAvoided[RecordKey(record)] = Time.time + RepairAvoidTime;
						return(true);
					}
				}
				if (!BossDropsKept())
				{
					return(true);
				}
				foreach (KeyValuePair<string, int> need in needs)
				{
					int shortBy = need.Value - life.CarriedCraft(need.Key);
					if (shortBy > 0)
					{
						return(fetch.Tick(dt, need.Key, shortBy));
					}
				}
				if (!life.HaveWood(record.Wood, ref run, dt, out bool done, true))
				{
					return(done);
				}
				IntoPen = penFence;
				if (!work.Tick(dt, record.Position))
				{
					if (life.moveFailed)
					{
						// The village's fire is never given up on, so its tries aren't noted
						if (!isFire)
						{
							life.NoteRebuildMissed(record);
						}
						life.NoteRebuildStuck(record, false);
					}
					return(life.moveFailed);
				}
				if (life.CarriedWood() < record.Wood || needs.Exists((KeyValuePair<string, int> need) => life.CarriedCraft(need.Key) < need.Value) || !BossDropsKept())
				{
					return(true);
				}
				bool built;
				if (isFire)
				{
					built = life.village.RebuildFire(record);
				}
				else if (VillageTraining.IsDummyRecord(record))
				{
					built = VillageTraining.Rebuild(life.village, record);
				}
				else if (farmPortal)
				{
					built = CityOutpostBuilder.RebuildPortal(life.village.Zdo);
				}
				else
				{
					built = VillageRecords.Rebuild(life.village, record);
				}
				if (built)
				{
					foreach (KeyValuePair<string, int> need in needs)
					{
						life.UseCarriedCraft(need.Key, need.Value);
					}
					foreach (KeyValuePair<string, int> drop in bossDrops)
					{
						BossStore.Take(life.village, drop.Key, drop.Value, "to build back its " + RecordName(record) + " at " + Coords.Of(record.Position));
					}
					life.UseWood(record.Wood);
					if (farmPortal)
					{
						life.PickUpSpares(record.Position);
					}
					life.NoteWorkDone(EmoteSpeech.BuildWork);
				}
				return(true);
			}

			/// <summary>
			/// Checks whether the village's hidden store keeps the boss drops the piece takes (see BossStore)
			/// </summary>
			/// <returns>True when it does, or the piece takes none</returns>
			private bool BossDropsKept()
			{
				return(!bossDrops.Exists((KeyValuePair<string, int> drop) => BossStore.Count(life.village, drop.Key) < drop.Value));
			}

			/// <summary>
			/// Checks whether the wood the viking is after lies outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(run != null && run.Outing());
			}

			/// <summary>
			/// Notes that the viking drops the job to get out of a pen, so a piece of a pen's fence waits its turn with the
			/// rest of the missing pieces for a while (see NoteRebuildStuck)
			/// </summary>
			public void NoteLeavingPen()
			{
				life.NoteRebuildStuck(record, true);
			}

			/// <summary>
			/// Describes the job for the debug hover text and the log
			/// </summary>
			/// <returns>Its name and the piece, like "Rebuild wood_fence at (...)"</returns>
			public override string Describe()
			{
				return("Rebuild " + RecordName(record) + " at " + Coords.Of(record.Position, "F1"));
			}

			/// <summary>
			/// Lets go of the piece and the wood it was after, and carries what it has left of what the piece takes besides
			/// wood back to a chest
			/// </summary>
			public override void End()
			{
				if (run != null)
				{
					run.Release();
				}
				Release(RecordKey(record));
				if (needs.Count > 0)
				{
					life.ReturnCraft();
				}
			}
		}
	}
}
