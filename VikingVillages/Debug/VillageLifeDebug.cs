using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a viking is doing, described for the console and the test log - its job, where it's going and why it
	/// left loot lying
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Describes the viking's village life for the debug hover text - its village and home, what it's doing and
		/// the city's orders that's for, its bedtime at night once it's picked, its personality, what has it on edge, and
		/// the loot lying around the village
		/// </summary>
		/// <remarks>
		/// Its job is only known on the client that owns it, which runs its life. Its beds and loot are each timed for
		/// the test log's snapshot (see SnapshotClock)
		/// </remarks>
		/// <returns>The lines, each ending in a line break</returns>
		public string DebugSummary()
		{
			System.Text.StringBuilder text = new System.Text.StringBuilder();
			if (!active)
			{
				text.Append("Village life: off" + ((village == null) ? ", no village" : "") + "\n");
				DescribeRoad(text);
				return(text.ToString());
			}
			ZDO zdo = nview.GetZDO();
			text.Append("Village: " + Coords.Of(village.Farm) + ", home " + Coords.Of(zdo.GetVec3(Village.HomeKey, Vector3.zero)) + "\n");
			if (job != null)
			{
				text.Append("Job: " + job.Describe() + ", for " + (Time.time - job.StartedAt).ToString("F0") + "s\n");
				text.Append(DescribeOrders());
			}
			else
			{
				text.Append("Job: none\n");
			}
			// Tonight's bedtime is picked the first time it's asked for at night (see Bedtime), and a city viking's comes from
			// its schedule
			if (IsNight() && SleepSkip.SleptThroughNight() && !CityActivity().HasValue)
			{
				text.Append("Bedtime: none, the night was slept through\n");
			}
			else if (IsNight() && bedAt >= 0f)
			{
				float left = bedAt - Time.time;
				text.Append("Bedtime: " + ((left > 0f) ? "in " + left.ToString("F0") + "s" : "passed " + (-left).ToString("F0") + "s ago") + "\n");
			}
			if (Time.time - stillSince >= StillShowTime)
			{
				text.Append("Standing still for " + (Time.time - stillSince).ToString("F0") + "s" + (inBed ? ", in bed" : ((attachPoint != null) ? ", seated" : "")) + "\n");
			}
			int was = SnapshotClock.Switch(SnapshotClock.VikingSummaryBeds);
			text.Append(VillageBeds.DescribeFor(zdo, village));
			SnapshotClock.Switch(was);
			CountTwitches(out int starts, out int reversals);
			string lastMover = ((moveSamples.Count > 0) ? moveSamples.ToArray()[moveSamples.Count - 1].Mover : "nothing");
			text.Append("Moved by: " + lastMover + ((starts >= TwitchStarts || reversals >= TwitchReversals) ? ", twitching" : "") + " (" + starts + " starts, " + reversals + " turn-backs in " + TwitchWindow.ToString("F0") + "s)" + ((steeredAround != null && Time.time - steeredAt < SteeredShowTime) ? ", steering around " + steeredAround.GetHoverName() : "") + "\n");
			text.Append("Eaten: " + body.Food.Describe() + "\n");
			text.Append("Rest: " + body.Rest.Describe() + "\n");
			text.Append("Powers: " + body.Powers.Describe() + "\n");
			text.Append("Personality: " + DescribePersonality() + "\n");
			List<string> flags = new List<string>();
			if (IsWatch())
			{
				flags.Add("night watch");
			}
			if (waitingFor != ZDOID.None)
			{
				flags.Add("waiting for a corpse to rise");
			}
			if (RaidReady())
			{
				flags.Add("ready for a raid");
			}
			else if (VillageRaids.On(village))
			{
				flags.Add("raid on, not noticed yet");
			}
			if (returning)
			{
				flags.Add("walking back to the village");
			}
			if (fleeing)
			{
				flags.Add("running home (" + fleeReason.ToString().ToLowerInvariant() + ")");
			}
			if (hangingBack)
			{
				flags.Add("hanging back, badly hurt" + ((hurtShot != null) ? ", shooting " + hurtShot.GetHoverName() : ((Time.time < runUntil) ? ", running from an enemy" : ((flanked != null) ? ", working behind " + flanked.GetHoverName() : ""))));
			}
			if (gettingOffRoof)
			{
				flags.Add("getting off a roof");
			}
			if (dulled)
			{
				flags.Add("senses dulled");
			}
			if (Time.time < noWoodUntil)
			{
				flags.Add("no wood for " + Mathf.CeilToInt(noWoodUntil - Time.time) + "s");
			}
			if (grudge != null && Time.time <= grudgeUntil)
			{
				flags.Add("grudge against " + grudge.GetHoverName());
			}
			if (flags.Count > 0)
			{
				text.Append(string.Join(", ", flags) + "\n");
			}
			SnapshotClock.Switch(SnapshotClock.VikingSummaryLoot);
			text.Append(DebugLoot());
			SnapshotClock.Switch(was);
			return(text.ToString());
		}

		/// <summary>
		/// Describes the city's work orders the viking's job works on, for the debug hover text, by the city's last count
		/// (see CityLedger.LastCounted)
		/// </summary>
		/// <returns>Like "Order: Make 12 Onion Soup", ending in a line break, or "" when it works on none</returns>
		private string DescribeOrders()
		{
			if (job == null || village == null || !village.IsCity())
			{
				return("");
			}
			List<CityWorkOrders.Order> working = new List<CityWorkOrders.Order>();
			job.AddOrders(working);
			// A cook's stations can hold food no order is for
			working.RemoveAll((CityWorkOrders.Order each) => each.Kind == CityWorkOrders.Kind.Make && !CityWorkOrders.Made(each.Item));
			if (working.Count == 0)
			{
				return("");
			}
			CityLedger ledger = CityLedger.LastCounted(village);
			return(CityOrderText.Working(working, ((ledger != null) ? ledger.Orders() : new List<CityWorkOrders.Order>()), CityOrderText.NameOf) + "\n");
		}

		/// <summary>
		/// Describes what sets the viking apart from the rest of its village, for the debug hover text - whether it's the
		/// village's joker (see VillageJoker) and whether it's one of its Providers (see VillageProviders)
		/// </summary>
		/// <returns>Its traits, or "none"</returns>
		private string DescribePersonality()
		{
			List<string> traits = new List<string>();
			if (VillageJoker.IsJoker(humanoid))
			{
				traits.Add("the village's joker, telling puns in half the talks it starts");
			}
			if (VillageProviders.IsProvider(humanoid))
			{
				traits.Add("a Provider, seeing to the village's food first");
			}
			return(((traits.Count > 0) ? string.Join(", ", traits) : "none"));
		}

		/// <summary>
		/// Names what the viking is doing, for its name in debug mode
		/// </summary>
		/// <remarks>
		/// Its job is only known on the client that owns it, which runs its life
		/// </remarks>
		/// <returns>Its job, or null when it has none or its life doesn't run here</returns>
		public string DebugJob()
		{
			return((active && job != null) ? job.Describe() : null);
		}

		/// <summary>
		/// Describes the loot lying around the village for the debug hover text - how much there is, counting each thing in
		/// a viking's tombstone like an item on the ground, and why the viking leaves what it leaves
		/// </summary>
		/// <returns>The line, ending in a line break</returns>
		private string DebugLoot()
		{
			List<Container> chests = UsableChests();
			bool mayLeave = MayLeave();
			bool carriesOut = CarriesOut();
			Dictionary<string, bool> wants = DebugWants(chests);
			int lying = 0;
			int settling = 0;
			int far = 0;
			int avoided = 0;
			int claimed = 0;
			int noRoom = 0;
			int wanted = 0;
			ZNetView looked = null;
			LootStanding standing = LootStanding.Outside;
			foreach (Lying thing in LoadedLying())
			{
				// The things in a tombstone come one after another, so what holds for all of them is worked out once
				if (thing.View != looked)
				{
					looked = thing.View;
					standing = DebugStanding(looked, mayLeave);
				}
				if (standing == LootStanding.Outside)
				{
					continue;
				}
				lying++;
				switch (standing)
				{
					case LootStanding.Settling:
					{
						settling++;
						break;
					}
					case LootStanding.TooFar:
					{
						far++;
						break;
					}
					case LootStanding.Avoided:
					{
						avoided++;
						break;
					}
					case LootStanding.Claimed:
					{
						claimed++;
						break;
					}
					default:
					{
						if ((!DebugWantsLoot(thing.Item, chests, carriesOut, wants) && !NeededToRebuild(thing.Item)) || CarryRoom(thing.Item, CarryLoot) <= 0)
						{
							noRoom++;
						}
						else
						{
							wanted++;
						}
						break;
					}
				}
			}
			if (lying == 0)
			{
				return("Loot: none, " + chests.Count + " usable chests\n");
			}
			return("Loot: " + lying + " lying, " + wanted + " to take, " + chests.Count + " usable chests - left: " + settling + " not loot or settling, " + far + " too far, " + avoided + " unreachable, " + claimed + " taken by others, " + noRoom + " no room\n");
		}

		/// <summary>
		/// Whether the viking may go for an item on the ground or a tombstone, for the debug loot line - whatever the
		/// item or the things in the tombstone are
		/// </summary>
		private enum LootStanding
		{
			/// <summary>
			/// Too far past the village's edge to be counted at all
			/// </summary>
			Outside,

			/// <summary>
			/// Not loot, or not at rest yet (see IsLoot)
			/// </summary>
			Settling,

			/// <summary>
			/// Farther past the village's edge than the viking goes for loot now
			/// </summary>
			TooFar,

			/// <summary>
			/// Left alone after a try at it failed (see Avoided)
			/// </summary>
			Avoided,

			/// <summary>
			/// Another viking is after it (see HeldByOther)
			/// </summary>
			Claimed,

			/// <summary>
			/// Free to take, if the viking wants it and has room
			/// </summary>
			Free
		}

		/// <summary>
		/// Works out whether the viking may go for an item on the ground or a tombstone, for the debug loot line
		/// </summary>
		/// <param name="view">The item or tombstone</param>
		/// <param name="mayLeave">Whether the viking may leave the village now (see MayLeave)</param>
		/// <returns>How it stands</returns>
		private LootStanding DebugStanding(ZNetView view, bool mayLeave)
		{
			float outside = village.DistanceOutside(view.transform.position);
			if (outside > LootReach + DebugLootMargin)
			{
				return(LootStanding.Outside);
			}
			if (!IsLoot(view))
			{
				return(LootStanding.Settling);
			}
			if (outside > (mayLeave ? LootReach : 0f))
			{
				return(LootStanding.TooFar);
			}
			ZDOID id = view.GetZDO().m_uid;
			if (Avoided(id))
			{
				return(LootStanding.Avoided);
			}
			return(HeldByOther(id) ? LootStanding.Claimed : LootStanding.Free);
		}

		/// <summary>
		/// The answers of WantsLoot worked out for the debug loot line this frame, by village and then by LootWantKey -
		/// shared by each of a village's vikings that may use every chest of the village listed this frame, as the
		/// snapshot describes them all in one frame (see DebugWants)
		/// </summary>
		private static readonly Dictionary<Village, Dictionary<string, bool>> debugWants = new Dictionary<Village, Dictionary<string, bool>>();

		/// <summary>
		/// The frame debugWants was filled in, or -1 before it has been
		/// </summary>
		private static int debugWantsAt = -1;

		/// <summary>
		/// Gets where the debug loot line keeps WantsLoot's answers for the viking - its village's for this frame when the
		/// chests it may use are all those listed for the village this frame, which UsableChests keeps in the same order,
		/// so the answers are the same for each viking that uses them, or else a new one for this viking alone
		/// </summary>
		/// <param name="chests">The village's chests the viking may use (see UsableChests)</param>
		/// <returns>The answers, by LootWantKey</returns>
		private Dictionary<string, bool> DebugWants(List<Container> chests)
		{
			if (Time.frameCount != debugWantsAt)
			{
				debugWants.Clear();
				debugWantsAt = Time.frameCount;
			}
			if (chests.Count != FrameVillageChests(village).Count)
			{
				return(new Dictionary<string, bool>());
			}
			if (!debugWants.TryGetValue(village, out Dictionary<string, bool> wants))
			{
				wants = new Dictionary<string, bool>();
				debugWants[village] = wants;
			}
			return(wants);
		}

		/// <summary>
		/// Checks whether a viking wants an item lying around the village (see WantsLoot), for the debug loot line -
		/// answered once for each kind of item, since the answer doesn't depend on how many lie in a stack
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="carriesOut">Whether it may carry things out of the village now (see CarriesOut)</param>
		/// <param name="wants">The answers so far, by LootWantKey (see DebugWants)</param>
		/// <returns>True when it wants it</returns>
		private bool DebugWantsLoot(ItemDrop.ItemData item, List<Container> chests, bool carriesOut, Dictionary<string, bool> wants)
		{
			string name = PrefabNames.Of(item);
			string key = LootWantKey(name, item.m_shared.m_name, item.m_quality, item.m_worldLevel, carriesOut);
			if (!wants.TryGetValue(key, out bool want))
			{
				// What it carries itself counts among what's on its way, so the answer is the same for the whole village
				want = WantsLoot(item, chests, TakesOut(village, item, carriesOut), 0, LootOnTheWay(village, name));
				wants[key] = want;
			}
			return(want);
		}

		/// <summary>
		/// Names a kind of item lying around the village and whether the viking may carry it out, for keeping WantsLoot's
		/// answers by - what a chest takes of the item goes by its prefab, its name, quality and world level
		/// </summary>
		/// <param name="prefab">The item's prefab's name, or null when it has none</param>
		/// <param name="name">The item's name</param>
		/// <param name="quality">The item's quality</param>
		/// <param name="worldLevel">The item's world level</param>
		/// <param name="carriesOut">Whether the viking may carry things out of the village now (see CarriesOut)</param>
		/// <returns>The key</returns>
		internal static string LootWantKey(string prefab, string name, int quality, int worldLevel, bool carriesOut)
		{
			return((prefab ?? "") + "|" + name + "|" + quality + "|" + worldLevel + "|" + (carriesOut ? "leaves" : "stays"));
		}
	}
}
