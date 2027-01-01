using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules of the boats vikings build to cross the sea in the world - how many boats a group takes and who sits
	/// where, how they steer - and of a viking's stamina in the water, how long it swims before it starts to drown and
	/// how fast it gets its stamina back - worked out apart from the game so they can be tested
	/// </summary>
	internal static class BoatRules
	{
		/// <summary>
		/// How far off the boat's heading the next waypoint has to be for the rudder to be hard over, in degrees
		/// </summary>
		private const float FullRudderAngle = 45f;

		/// <summary>
		/// The stamina a viking has before any food, the same as a player's base stamina (see Player.m_baseStamina), and
		/// how much stamina a second swimming takes at no Swim skill and at full Swim skill (see
		/// Player.m_swimStaminaDrainMinSkill and Player.m_swimStaminaDrainMaxSkill) - the numbers on the game's Player
		/// prefab, which differ from the defaults in its code
		/// </summary>
		internal const float BaseStamina = 50f;
		internal const float SwimDrainUnskilled = 6f;
		internal const float SwimDrainSkilled = 3f;

		/// <summary>
		/// How much of its max health a viking loses each second it swims with no stamina left, as a player drowning
		/// does (see Player.OnSwimming)
		/// </summary>
		internal const float DrownShare = 20f;

		/// <summary>
		/// How much stamina a viking gets back each second at full stamina - twice that when it has none left - and how
		/// long after it last used stamina it starts getting it back, in seconds, the same as a player (see
		/// Player.m_staminaRegen and Player.m_staminaRegenDelay) - the numbers on the game's Player prefab
		/// </summary>
		internal const float StaminaRegen = 6f;
		internal const float StaminaRegenDelay = 1f;

		/// <summary>
		/// Works out how much stamina a second swimming takes a viking, the way it does a player (see
		/// Player.OnSwimming) - less the more Swim skill it has, before its effects and the world's stamina rate
		/// </summary>
		/// <param name="skillFactor">Its Swim skill, from 0 to 1</param>
		/// <returns>The stamina a second takes</returns>
		internal static float SwimDrain(float skillFactor)
		{
			return(Mathf.Lerp(SwimDrainUnskilled, SwimDrainSkilled, Mathf.Clamp01(skillFactor)));
		}

		/// <summary>
		/// Works out how much stamina a viking gets back a second, the way a player does (see Player.UpdateStats) - faster
		/// the less it has left, before its effects and the world's stamina regen rate
		/// </summary>
		/// <param name="stamina">The stamina it has</param>
		/// <param name="maxStamina">The most it can have</param>
		/// <returns>The stamina it gets back a second</returns>
		internal static float StaminaRegain(float stamina, float maxStamina)
		{
			if (maxStamina <= 0f)
			{
				return(0f);
			}
			return(StaminaRegen + (1f - Mathf.Clamp01(stamina / maxStamina)) * StaminaRegen);
		}

		/// <summary>
		/// Works out how many boats a group takes
		/// </summary>
		/// <param name="vikings">How many vikings are in the group</param>
		/// <param name="crew">How many each boat carries</param>
		/// <returns>How many boats</returns>
		internal static int BoatsFor(int vikings, int crew)
		{
			if (vikings <= 0)
			{
				return(0);
			}
			return((vikings + Mathf.Max(1, crew) - 1) / Mathf.Max(1, crew));
		}

		/// <summary>
		/// Shares a group out among its boats as evenly as they go - the first vikings by ID to the first boat, and so on -
		/// each list's first viking at the helm
		/// </summary>
		/// <param name="ids">The vikings' IDs</param>
		/// <param name="crew">How many each boat carries</param>
		/// <returns>Each boat's crew, in order</returns>
		internal static List<List<string>> Crews(List<string> ids, int crew)
		{
			List<string> sorted = new List<string>(ids);
			sorted.Sort(System.StringComparer.Ordinal);
			int boats = BoatsFor(sorted.Count, crew);
			List<List<string>> crews = new List<List<string>>();
			int at = 0;
			for (int i = 0; i < boats; i++)
			{
				// Spread the rest over the boats left, so no boat sails nearly empty
				int size = (sorted.Count - at + (boats - i) - 1) / (boats - i);
				crews.Add(sorted.GetRange(at, size));
				at += size;
			}
			return(crews);
		}

		/// <summary>
		/// Picks the viking that builds a group's boats - the one whose biome has the best boat (see
		/// TravelTime.BetterBoat), the lowest ID among those
		/// </summary>
		/// <param name="ids">The vikings' IDs</param>
		/// <param name="biomes">Each one's biome, by VikingGear's order</param>
		/// <returns>The builder's index, or -1 when there's no one</returns>
		internal static int Builder(List<string> ids, List<int> biomes)
		{
			int best = -1;
			for (int i = 0; i < ids.Count; i++)
			{
				if (best < 0 || (biomes[i] != biomes[best] && TravelTime.BetterBoat(biomes[i], biomes[best]) == biomes[i]) || (biomes[i] == biomes[best] && string.CompareOrdinal(ids[i], ids[best]) < 0))
				{
					best = i;
				}
			}
			return(best);
		}

		/// <summary>
		/// Picks who a viking gathering at the shore builds boats for - everyone gathering there with no boat yet when it's
		/// the one that builds them (see Builder), and no one while it waits on another's boats. One that has waited too
		/// long on another builds for itself alone
		/// </summary>
		/// <param name="self">The viking's ID</param>
		/// <param name="gathering">The IDs of the group's vikings gathering at the shore with no boat yet, itself
		/// included</param>
		/// <param name="biomes">Each one's biome, by VikingGear's order</param>
		/// <param name="building">Whether another of the group is building boats</param>
		/// <param name="waitedLong">Whether it has waited too long on another</param>
		/// <returns>The IDs of the vikings it builds for, or none while it waits</returns>
		internal static List<string> CrewToBuildFor(string self, List<string> gathering, List<int> biomes, bool building, bool waitedLong)
		{
			if (!building)
			{
				int builder = Builder(gathering, biomes);
				if (builder >= 0 && gathering[builder] == self)
				{
					return(new List<string>(gathering));
				}
			}
			return(waitedLong ? new List<string> { self } : new List<string>());
		}

		/// <summary>
		/// Finds the lowest number none of a group's boats has, for its next boat, so each keeps its own key (see
		/// VikingBoat.KeyOf)
		/// </summary>
		/// <param name="taken">The numbers its boats have, in any order</param>
		/// <returns>The number, from 0</returns>
		internal static int FreeNumber(List<int> taken)
		{
			int number = 0;
			while (taken.Contains(number))
			{
				number++;
			}
			return(number);
		}

		/// <summary>
		/// How near a boat already in the water a new one can't be put - to its side, as a share of how far apart boats
		/// are put, and ahead of or behind it, in meters, about a boat's length
		/// </summary>
		private const float BesideShare = 0.75f;
		private const float BoatLength = 24f;

		/// <summary>
		/// Works out where a group's new boats go in the water - the first where the water was found, the rest to either
		/// side of it in turn, leaving out each spot one of the group's boats already lies at
		/// </summary>
		/// <param name="launch">Where the water was found</param>
		/// <param name="facing">Which way the boats face, along the ground</param>
		/// <param name="side">Which way is to their side, along the ground, a meter long</param>
		/// <param name="lying">Where the group's boats already in the water are</param>
		/// <param name="count">How many new boats there are</param>
		/// <param name="spacing">How far apart they go, in meters</param>
		/// <returns>A spot for each</returns>
		internal static List<Vector3> LaunchSpots(Vector3 launch, Vector3 facing, Vector3 side, List<Vector3> lying, int count, float spacing)
		{
			Vector3 ahead = facing.normalized;
			List<Vector3> spots = new List<Vector3>();
			for (int i = 0; spots.Count < count; i++)
			{
				Vector3 spot = launch + side * (((i + 1) / 2) * ((i % 2 == 1) ? 1f : -1f) * spacing);
				if (!lying.Exists((Vector3 boat) => Mathf.Abs(Vector3.Dot(boat - spot, side)) < spacing * BesideShare && Mathf.Abs(Vector3.Dot(boat - spot, ahead)) < BoatLength))
				{
					spots.Add(spot);
				}
			}
			return(spots);
		}

		/// <summary>
		/// Works out where to set the rudder to head for a point - hard over when the point is FullRudderAngle or more off
		/// the boat's heading, to the right for a point to the right
		/// </summary>
		/// <param name="forward">Which way the boat faces</param>
		/// <param name="toward">Which way the point is from the boat</param>
		/// <returns>The rudder, from -1 for hard to the left to 1 for hard to the right</returns>
		internal static float Rudder(Vector3 forward, Vector3 toward)
		{
			forward.y = 0f;
			toward.y = 0f;
			if (forward.sqrMagnitude < 0.0001f || toward.sqrMagnitude < 0.0001f)
			{
				return(0f);
			}
			float angle = Vector3.SignedAngle(forward, toward, Vector3.up);
			return(Mathf.Clamp(angle / FullRudderAngle, -1f, 1f));
		}

		/// <summary>
		/// Works out how long a viking swims before its stamina runs out, the way a player's does - its base stamina and
		/// what its food gives, used faster the less Swim skill it has, and by the world's stamina rate
		/// </summary>
		/// <param name="foodStamina">The stamina its food gives</param>
		/// <param name="skillFactor">Its Swim skill, from 0 to 1</param>
		/// <param name="staminaRate">The world's rate of stamina use (see Game.m_moveStaminaRate)</param>
		/// <returns>How long, in seconds</returns>
		internal static float SwimSeconds(float foodStamina, float skillFactor, float staminaRate)
		{
			float drain = SwimDrain(skillFactor) * Mathf.Max(0.01f, staminaRate);
			return((BaseStamina + Mathf.Max(0f, foodStamina)) / drain);
		}

		/// <summary>
		/// Works out how far a viking swims before its stamina runs out (see SwimSeconds)
		/// </summary>
		/// <param name="foodStamina">The stamina its food gives</param>
		/// <param name="skillFactor">Its Swim skill, from 0 to 1</param>
		/// <param name="staminaRate">The world's rate of stamina use (see Game.m_moveStaminaRate)</param>
		/// <param name="swimSpeed">How fast it swims, in meters a second</param>
		/// <returns>How far, in meters</returns>
		internal static float SwimMeters(float foodStamina, float skillFactor, float staminaRate, float swimSpeed)
		{
			return(SwimSeconds(foodStamina, skillFactor, staminaRate) * Mathf.Max(0f, swimSpeed));
		}

		/// <summary>
		/// The share of how far a viking in the water can still swim that its boat may be away for it to swim there - less
		/// than all of it, since the boat may drift and the way to its ladder isn't straight
		/// </summary>
		internal const float SwimMargin = 0.75f;

		/// <summary>
		/// Works out how far a viking in the water can still swim on the stamina it has left (see LivingVikingBody.OnSwimming)
		/// </summary>
		/// <param name="stamina">The stamina it has left</param>
		/// <param name="skillFactor">Its Swim skill, from 0 to 1</param>
		/// <param name="staminaRate">The world's rate of stamina use (see Game.m_moveStaminaRate)</param>
		/// <param name="swimSpeed">How fast it swims, in meters a second</param>
		/// <returns>How far, in meters</returns>
		internal static float SwimMetersLeft(float stamina, float skillFactor, float staminaRate, float swimSpeed)
		{
			float drain = SwimDrain(skillFactor) * Mathf.Max(0.01f, staminaRate);
			return(Mathf.Max(0f, stamina) / drain * Mathf.Max(0f, swimSpeed));
		}

		/// <summary>
		/// Checks whether a viking overboard swims for its boat's ladder, or treads water - which takes no stamina - until
		/// the boat comes near enough for it to make it (see SwimMargin)
		/// </summary>
		/// <param name="metersLeft">How far it can still swim (see SwimMetersLeft)</param>
		/// <param name="distance">How far the ladder is, in meters</param>
		/// <returns>True when it swims for it</returns>
		internal static bool SwimsForBoat(float metersLeft, float distance)
		{
			return(distance <= metersLeft * SwimMargin);
		}

		/// <summary>
		/// How a quest goes by boat from its village (see QuestSea) - how near the village its road has to reach the sea
		/// for the quest to sail from the village, how long the sea stretch has to be for it to be worth a boat, how far out
		/// the boats sail before the vikings are gone from the world, and how far out the boats come back from, in meters
		/// </summary>
		internal const float QuestSeaReach = 120f;
		internal const float QuestSeaMin = 200f;
		internal const float QuestSailAway = 150f;
		internal const float QuestSailIn = 150f;

		/// <summary>
		/// Checks whether a quest's boat stuck on its way out lets its crew off to walk out on the quest from the village
		/// rather than going on from where it's stuck - while it's still nearer where it set sail than QuestSailAway,
		/// short of where its crew would be gone from the world
		/// </summary>
		/// <param name="fromLaunch">How far it is from where it set sail, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool TurnsBack(float fromLaunch)
		{
			return(fromLaunch < QuestSailAway);
		}

		/// <summary>
		/// How long past its time to set off a quest's boat can still be boarding before its crew gives up on it, in
		/// seconds - a boat that runs sets off by then, so one still boarding never will
		/// </summary>
		internal const float LaunchStallGrace = 60f;

		/// <summary>
		/// The longest a quest's boat waits for its crew while its village isn't loaded to say when they leave, in seconds
		/// - as long as a sailing quest's vikings can take to start packing, pack and get on board
		/// </summary>
		internal static readonly float QuestBoardMost = QuestRules.StartWait + QuestRules.PackTime(true, false, QuestRules.TorchLeaveMost) + VikingBoat.BoardTime;

		/// <summary>
		/// How long a loaded village has to be without a quest before its boat takes it for called off, in seconds, as what
		/// the village notes can reach the boat's game a moment after the boat does
		/// </summary>
		internal const float CalledOffSettle = 3f;

		/// <summary>
		/// How long a boat has to be without its quest's village before it takes it for not loaded, in seconds, as the boat
		/// can load before the village does
		/// </summary>
		internal const float UnseenSettle = 30f;

		/// <summary>
		/// What a quest's boat waiting at the shore does (see QuestLaunch)
		/// </summary>
		internal enum LaunchCall
		{
			Wait,
			Sail,
			LetOff
		}

		/// <summary>
		/// What a quest's boat waiting at the shore knows of its quest (see VikingBoat.LookAtQuest) - whether the village
		/// is loaded, how long it hasn't been, how long the village hasn't had the quest any more, as it was called off, or
		/// less than 0 while it has it, how long ago its vikings were let go to leave together (see QuestRecord.GoAt), or
		/// less than 0 before they are, whether any of them is still getting on board, and how long the boat has been
		/// boarding, in seconds
		/// </summary>
		internal struct QuestLaunch
		{
			public bool Seen;
			public float UnseenFor;
			public float CalledOffFor;
			public float SinceGo;
			public bool Boarding;
			public float Waited;

			/// <summary>
			/// Works out what the boat does - waiting until the quest's vikings are let go, then sailing once all of them
			/// getting on board its boats have, so the boats sail together, or VikingBoat.BoardTime after they were let go.
			/// It lets its crew off when the quest was called off, and with its village not loaded, sails after
			/// QuestBoardMost
			/// </summary>
			/// <returns>What it does</returns>
			public LaunchCall Decide()
			{
				if (Overdue() < 0f && (!Seen || CalledOffFor >= 0f || SinceGo < 0f || Boarding))
				{
					return(LaunchCall.Wait);
				}
				return((Seen && CalledOffFor >= 0f) ? LaunchCall.LetOff : LaunchCall.Sail);
			}

			/// <summary>
			/// Checks whether the boat is still boarding so long after it was to set off or let its crew off that it never
			/// will - LaunchStallGrace past the latest it does
			/// </summary>
			/// <returns>True when it is</returns>
			public bool Stalled()
			{
				return(Overdue() > LaunchStallGrace);
			}

			/// <summary>
			/// Works out how long ago the boat was to have set off or let its crew off at the latest
			/// </summary>
			/// <returns>How long, in seconds, less than 0 before then</returns>
			private float Overdue()
			{
				if (!Seen)
				{
					return(System.Math.Min(Waited - QuestBoardMost, UnseenFor - UnseenSettle));
				}
				if (CalledOffFor >= 0f)
				{
					return(CalledOffFor - CalledOffSettle);
				}
				return((SinceGo >= 0f) ? SinceGo - VikingBoat.BoardTime : -1f);
			}
		}

		/// <summary>
		/// Finds the sea a quest's road sets out across from its village - its first sea stretch, when the road reaches
		/// the sea within a reach of where the village stands through no portal and the stretch is QuestSeaMin long at
		/// least - from the shore it sets sail from, across the sea, to the shore past it
		/// </summary>
		/// <param name="road">The quest's road there</param>
		/// <param name="from">Where the village stands</param>
		/// <param name="reach">How far from where the village stands the road has to reach the sea, in meters -
		/// QuestSeaReach, and past a city's moat for a city (see CityDock.SeaReach)</param>
		/// <returns>The stretch - the shore, the sea's waypoints and the shore past them - or null when the quest goes on
		/// foot from the village</returns>
		internal static TravelRoad QuestSea(TravelRoad road, Vector3 from, float reach)
		{
			if (road == null)
			{
				return(null);
			}
			int first = -1;
			for (int i = 1; i < road.Count; i++)
			{
				if (road.PortalLeg(i))
				{
					return(null);
				}
				if (road.SeaLeg(i))
				{
					first = i;
					break;
				}
			}
			if (first < 0 || TravelRoad.Flat(road.Points[first - 1], from) > reach)
			{
				return(null);
			}
			int ashore = Ashore(road, first, out int lastSea);
			TravelRoad sea = new TravelRoad();
			sea.Add(road.Points[first - 1], TravelLeg.Foot);
			for (int i = first; i <= lastSea; i++)
			{
				sea.Add(road.Points[i], TravelLeg.Sea);
			}
			if (ashore < road.Count)
			{
				sea.Add(road.Points[ashore], TravelLeg.Foot);
			}
			return((sea.Meters(1, sea.Points[0]) >= QuestSeaMin) ? sea : null);
		}

		/// <summary>
		/// Picks which of a village's own boats a quest sails in - the smallest that holds all its vikings, which leaves
		/// the bigger ones for bigger quests, or when none does, the biggest, and so on for those it doesn't hold
		/// </summary>
		/// <param name="seats">How many each boat seats</param>
		/// <param name="crew">How many vikings sail</param>
		/// <returns>The boats picked, by their index, in the order they're filled</returns>
		internal static List<int> QuestBoats(List<int> seats, int crew)
		{
			List<int> picked = new List<int>();
			while (crew > 0 && picked.Count < seats.Count)
			{
				int best = -1;
				for (int i = 0; i < seats.Count; i++)
				{
					if (picked.Contains(i))
					{
						continue;
					}
					bool holds = seats[i] >= crew;
					if (best < 0 || (holds ? (seats[best] < crew || seats[i] < seats[best]) : seats[i] > seats[best]))
					{
						best = i;
					}
				}
				picked.Add(best);
				crew -= Mathf.Max(1, seats[best]);
			}
			return(picked);
		}

		/// <summary>
		/// Shares a quest's vikings out among the boats they sail in - the village's own boats first, each filled up to its
		/// seats, as many as they need, and the rest shared out evenly among as many new boats as they take (see Crews)
		/// </summary>
		/// <param name="ids">The vikings' IDs</param>
		/// <param name="owned">How many each of the village's own boats seats, in the order they're filled</param>
		/// <param name="built">How many a new boat seats</param>
		/// <param name="ownedCrews">Set to the crew of each of the village's boats that goes, in their order, as many as
		/// go</param>
		/// <returns>The crews of the new boats built for the rest</returns>
		internal static List<List<string>> QuestCrews(List<string> ids, List<int> owned, int built, out List<List<string>> ownedCrews)
		{
			ownedCrews = new List<List<string>>();
			int at = 0;
			for (int i = 0; i < owned.Count && at < ids.Count; i++)
			{
				int take = Mathf.Min(Mathf.Max(1, owned[i]), ids.Count - at);
				ownedCrews.Add(ids.GetRange(at, take));
				at += take;
			}
			List<string> rest = ids.GetRange(at, ids.Count - at);
			return((rest.Count > 0) ? Crews(rest, built) : new List<List<string>>());
		}

		/// <summary>
		/// Finds where a quest's boats come back into the world from - a reach along its sea from the shore it set sail
		/// from, at most QuestSailIn, or the sea's far end when it's shorter - and the road home from there, back to that
		/// shore
		/// </summary>
		/// <param name="sea">The quest's sea (see QuestSea)</param>
		/// <param name="reach">How far along the sea they come back from, in meters</param>
		/// <param name="home">Set to the road home, by sea, ending at the shore the quest set sail from</param>
		/// <returns>Where the boats come back from, on the sea</returns>
		internal static Vector3 SailInFrom(TravelRoad sea, float reach, out TravelRoad home)
		{
			home = new TravelRoad();
			int last = sea.Count - 1;
			while (last > 0 && !sea.SeaLeg(last))
			{
				last--;
			}
			Vector3 start = sea.Points[Mathf.Max(0, last)];
			int at = Mathf.Max(0, last);
			float covered = 0f;
			for (int i = 1; i <= last; i++)
			{
				covered += TravelRoad.Flat(sea.Points[i - 1], sea.Points[i]);
				if (covered >= reach)
				{
					float over = covered - reach;
					float leg = TravelRoad.Flat(sea.Points[i - 1], sea.Points[i]);
					start = Vector3.Lerp(sea.Points[i], sea.Points[i - 1], (leg > 0f) ? over / leg : 0f);
					at = i;
					break;
				}
			}
			home.Add(start, TravelLeg.Foot);
			for (int i = at - 1; i >= 1; i--)
			{
				home.Add(sea.Points[i], TravelLeg.Sea);
			}
			return(start);
		}

		/// <summary>
		/// How a boat comes in to the far shore before it lets its crew off - how near the spot ashore it comes, in meters,
		/// how shallow the water ahead of its bow can get before it stops short of running aground, in meters, and how long
		/// it goes without getting a meter nearer before it counts as aground already, in seconds
		/// </summary>
		internal const float ShoreNear = 6f;
		internal const float ShoalDepth = 1.5f;
		internal const float BeachStall = 4f;

		/// <summary>
		/// How near the spot ashore a boat past the last waypoint of its road starts coming in to the far shore, and how
		/// near it takes in sail to slow, in meters - the spot ashore is the last point of the road on land, which can lie
		/// farther from the water than the boat can come
		/// </summary>
		internal const float ComeInReach = 60f;
		internal const float ShoreSlow = 30f;

		/// <summary>
		/// Checks whether a boat comes in to the far shore (see Beached) rather than steering for the spot ashore and
		/// backing off when it's stuck - once it's past the last waypoint of its road, within ComeInReach of the spot
		/// </summary>
		/// <param name="pastRoad">Whether it has passed the last waypoint of its road</param>
		/// <param name="distance">How far the spot ashore is, in meters</param>
		/// <returns>True when it comes in</returns>
		internal static bool ComingIn(bool pastRoad, float distance)
		{
			return(pastRoad && distance < ComeInReach);
		}

		/// <summary>
		/// Picks how fast a boat coming in to the far shore goes - at half sail until it's within ShoreSlow of the spot
		/// ashore, and slow from there
		/// </summary>
		/// <param name="distance">How far the spot ashore is, in meters</param>
		/// <returns>The speed</returns>
		internal static Ship.Speed ComeInSpeed(float distance)
		{
			return((distance < ShoreSlow) ? Ship.Speed.Slow : Ship.Speed.Half);
		}

		/// <summary>
		/// Checks whether a boat coming in to the far shore has come as near as it can - near the spot ashore, about to
		/// run aground, or aground already, no longer getting nearer
		/// </summary>
		/// <param name="distance">How far the spot ashore is, in meters</param>
		/// <param name="depthAhead">How deep the water is just ahead of its bow, in meters</param>
		/// <param name="stalledFor">How long it has gone without getting a meter nearer, in seconds</param>
		/// <returns>True when it lets its crew off</returns>
		internal static bool Beached(float distance, float depthAhead, float stalledFor)
		{
			return(distance <= ShoreNear || depthAhead < ShoalDepth || stalledFor >= BeachStall);
		}

		/// <summary>
		/// How deep the water where a viking stands has to be for it to count as out in the water rather than wading at the
		/// shore, in meters
		/// </summary>
		internal const float OutInWaterDepth = 1.5f;

		/// <summary>
		/// Checks whether water is too deep for a viking standing in it to count as ashore
		/// </summary>
		/// <param name="depth">How far the ground is under the water, in meters, below 0 for dry ground</param>
		/// <returns>True when it is</returns>
		internal static bool TooDeepToLand(float depth)
		{
			return(depth >= OutInWaterDepth);
		}

		/// <summary>
		/// Checks whether a boat's way ends out at sea, with no shore past it to let its crew off on - when where it lets
		/// them off is the last point it sails to and the water there is too deep to land in. A spot ashore past the last
		/// point it sails to is a shore however deep it lies, since a road can go on by swimming from there
		/// </summary>
		/// <param name="route">The boat's way across the sea, without the spot ashore past it</param>
		/// <param name="land">Where it lets its crew off</param>
		/// <param name="depth">How far the ground there is under the water, in meters, below 0 for dry ground</param>
		/// <returns>True when it does</returns>
		internal static bool EndsAtSea(TravelRoad route, Vector3 land, float depth)
		{
			int last = route.Count - 1;
			return(TooDeepToLand(depth) && last > 0 && route.SeaLeg(last) && TravelRoad.Flat(route.Points[last], land) < SamePoint);
		}

		/// <summary>
		/// How near each other two points of a road are to count as the same one, in meters
		/// </summary>
		private const float SamePoint = 0.5f;

		/// <summary>
		/// How long a viking swims for the shore without getting SwimGain nearer before something counts as holding it up,
		/// in seconds, and how much nearer that is, in meters
		/// </summary>
		internal const float SwimStall = 10f;
		internal const float SwimGain = 1f;

		/// <summary>
		/// Follows how near a viking has got to the shore it swims for, and checks whether it has stopped getting nearer
		/// </summary>
		/// <param name="distance">How far the shore is, in meters</param>
		/// <param name="now">The time, in seconds</param>
		/// <param name="nearest">The nearest it has come, in meters, or float.MaxValue to start over</param>
		/// <param name="since">When it came that near, in seconds</param>
		/// <returns>True once it has gone SwimStall seconds without getting SwimGain nearer</returns>
		internal static bool SwimStalled(float distance, float now, ref float nearest, ref float since)
		{
			if (distance <= nearest - SwimGain)
			{
				nearest = distance;
				since = now;
				return(false);
			}
			return(now - since >= SwimStall);
		}

		/// <summary>
		/// How far out to sea from where a boat turns to back in to a dock its road there can come in from, in line with
		/// the dock, and in what steps that's tried, in meters (see DockRoad)
		/// </summary>
		internal const float DockWayOut = 80f;
		internal const float DockWayStep = 20f;

		/// <summary>
		/// Finds the shortest road for a boat coming home to where it turns to back in to a dock - along its road home,
		/// leaving it at one of its points for the spot, or for a point farther out in line with the dock and in from there
		/// </summary>
		/// <param name="home">Its road home</param>
		/// <param name="turnAt">Where it turns</param>
		/// <param name="outward">Which way the dock runs out over the water, flat</param>
		/// <param name="clear">Whether the boat can sail from one point to another</param>
		/// <returns>The road, ending where it turns, or null when it can't get there</returns>
		internal static TravelRoad DockRoad(TravelRoad home, Vector3 turnAt, Vector3 outward, System.Func<Vector3, Vector3, bool> clear)
		{
			TravelRoad best = null;
			float shortest = float.MaxValue;
			float covered = 0f;
			for (int p = 0; p < home.Count; p++)
			{
				covered += ((p > 0) ? TravelRoad.Flat(home.Points[p - 1], home.Points[p]) : 0f);
				for (float away = 0f; away <= DockWayOut; away += DockWayStep)
				{
					Vector3 via = turnAt + outward * away;
					float length = covered + TravelRoad.Flat(home.Points[p], via) + away;
					if (length >= shortest || !clear(home.Points[p], via) || (away > 0f && !clear(via, turnAt)))
					{
						continue;
					}
					shortest = length;
					best = new TravelRoad();
					for (int i = 0; i <= p; i++)
					{
						best.Add(home.Points[i], home.LegTo(i));
					}
					if (away > 0f)
					{
						best.Add(via, TravelLeg.Sea);
					}
					best.Add(turnAt, TravelLeg.Sea);
				}
			}
			return(best);
		}

		/// <summary>
		/// How far a boat's crew pushes it off the shore at most and in what steps that's tried, in meters, the ways it's
		/// tried, in degrees off dead astern, and the longest they take to push it off and turn it out to sea, in seconds
		/// (see PushOffSpot and VikingBoat.PushOff)
		/// </summary>
		internal const float PushOffReach = 24f;
		internal const float PushOffStep = 2f;
		private static readonly float[] PushOffWays = { 0f, 30f, -30f };
		internal const float PushOffMost = 60f;

		/// <summary>
		/// Finds where a boat lying at the shore is pushed off to before it's turned out to sea - where it lies when it has
		/// room to turn there, or else the nearest spot behind it that does, with clear water for its stern on the way
		/// </summary>
		/// <param name="at">Where its middle is</param>
		/// <param name="forward">Which way it faces</param>
		/// <param name="halfLength">How far it reaches from its middle to its stern, in meters</param>
		/// <param name="room">Whether the boat has room to turn around at a spot</param>
		/// <param name="clear">Whether the boat can go from one point to another</param>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when there's none within PushOffReach</returns>
		internal static bool PushOffSpot(Vector3 at, Vector3 forward, float halfLength, System.Func<Vector3, bool> room, System.Func<Vector3, Vector3, bool> clear, out Vector3 spot)
		{
			spot = at;
			if (room(at))
			{
				return(true);
			}
			Vector3 astern = -Flat(forward).normalized;
			Vector3 stern = astern * halfLength;
			for (float away = PushOffStep; away <= PushOffReach; away += PushOffStep)
			{
				foreach (float way in PushOffWays)
				{
					float radians = way * Mathf.Deg2Rad;
					float cos = Mathf.Cos(radians);
					float sin = Mathf.Sin(radians);
					Vector3 off = new Vector3(astern.x * cos + astern.z * sin, 0f, astern.z * cos - astern.x * sin) * away;
					if (room(at + off) && clear(at + stern, at + stern + off))
					{
						spot = at + off;
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds which point of a quest's sea a boat makes for first from where it sets off - the one that gets it across
		/// soonest of those within QuestSailAway it has clear water to
		/// </summary>
		/// <param name="from">Where it sets off</param>
		/// <param name="sea">The quest's sea (see QuestSea)</param>
		/// <param name="clear">Whether the boat can sail from one point to another</param>
		/// <returns>The point's index, or -1 when it can't get to any</returns>
		internal static int JoinSea(Vector3 from, TravelRoad sea, System.Func<Vector3, Vector3, bool> clear)
		{
			int best = -1;
			float shortest = float.MaxValue;
			float covered = 0f;
			for (int p = 1; p < sea.Count; p++)
			{
				covered += TravelRoad.Flat(sea.Points[p - 1], sea.Points[p]);
				float there = TravelRoad.Flat(from, sea.Points[p]);
				// The rest of the sea is shorter by as much as is covered by this point
				float length = there - covered;
				if (sea.SeaLeg(p) && there <= QuestSailAway && length < shortest && clear(from, sea.Points[p]))
				{
					shortest = length;
					best = p;
				}
			}
			return(best);
		}

		/// <summary>
		/// Makes the road a boat sails on a quest - from where it lies to a point of the quest's sea, and on along it
		/// </summary>
		/// <param name="at">Where it lies</param>
		/// <param name="sea">The quest's sea (see QuestSea)</param>
		/// <param name="join">The index of the first point it makes for</param>
		/// <returns>The road</returns>
		internal static TravelRoad QuestRoute(Vector3 at, TravelRoad sea, int join)
		{
			TravelRoad route = new TravelRoad();
			route.Add(at, TravelLeg.Foot);
			for (int p = join; p < sea.Count; p++)
			{
				if (sea.SeaLeg(p))
				{
					route.Add(sea.Points[p], TravelLeg.Sea);
				}
			}
			return(route);
		}

		/// <summary>
		/// Where vikings can set sail from when they can't get to the water's edge their quest sets sail at (see
		/// LaunchStands and LaunchBoats) - how far apart the spots on the way there are looked at, how far back each spot
		/// tried is from the one before, in meters, how many are tried, and how many places for the boats are checked for
		/// a clear way to the sea from each
		/// </summary>
		private const float StandLook = 2f;
		private const float StandBack = 6f;
		internal const int StandTries = 4;
		internal const int LaunchJoinTries = 3;

		/// <summary>
		/// Lists the spots vikings could set sail from short of a shore they can't get to - the last ground they can stand
		/// on toward it before the first swim, spots back from there toward them, and where they stand
		/// </summary>
		/// <param name="from">Where they stand</param>
		/// <param name="shore">The shore they can't get to</param>
		/// <param name="swims">Whether a spot has to be swum</param>
		/// <returns>The spots, nearest the shore first and where they stand last, StandTries of them at most</returns>
		internal static List<Vector3> LaunchStands(Vector3 from, Vector3 shore, System.Func<Vector3, bool> swims)
		{
			Vector3 way = Flat(shore - from);
			float length = way.magnitude;
			Vector3 toward = way.normalized;
			float last = 0f;
			for (float along = StandLook; along <= length && !swims(from + toward * along); along += StandLook)
			{
				last = along;
			}
			List<Vector3> stands = new List<Vector3>();
			for (float along = last; along > 0f && stands.Count < StandTries - 1; along -= StandBack)
			{
				stands.Add(from + toward * along);
			}
			stands.Add(from);
			return(stands);
		}

		/// <summary>
		/// Finds where boats can be put in the water out from a spot on the shore, side by side, each where it fits and
		/// has a way to the quest's sea - checking LaunchJoinTries places at most for the way to the sea, which costs the
		/// most
		/// </summary>
		/// <param name="stand">The spot on the shore</param>
		/// <param name="toward">The point they're looked for toward</param>
		/// <param name="boats">How many boats there are</param>
		/// <param name="step">How far apart the places are, in meters</param>
		/// <param name="most">How far out they're looked for, in meters</param>
		/// <param name="spacing">How far apart the boats are, in meters</param>
		/// <param name="fits">Whether a boat fits at a spot</param>
		/// <param name="joins">The index of the sea's point a boat can sail to from a spot, or -1 (see JoinSea)</param>
		/// <param name="spots">Set to where each boat goes</param>
		/// <param name="joined">Set to the index of the sea's point each sails to first</param>
		/// <returns>False when there's nowhere they all can</returns>
		internal static bool LaunchBoats(Vector3 stand, Vector3 toward, int boats, float step, float most, float spacing, System.Func<Vector3, bool> fits, System.Func<Vector3, int> joins, out List<Vector3> spots, out List<int> joined)
		{
			spots = new List<Vector3>();
			joined = new List<int>();
			Vector3 way = Flat(toward - stand);
			if (way.sqrMagnitude < 0.01f)
			{
				return(false);
			}
			way.Normalize();
			Vector3 side = Vector3.Cross(Vector3.up, way);
			int tries = 0;
			for (float away = step; away <= most && tries < LaunchJoinTries; away += step)
			{
				spots.Clear();
				for (int i = 0; i < boats; i++)
				{
					spots.Add(stand + way * away + side * BesideLaunch(i, spacing));
				}
				if (!spots.TrueForAll((Vector3 spot) => fits(spot)))
				{
					continue;
				}
				tries++;
				joined = spots.ConvertAll((Vector3 spot) => joins(spot));
				if (joined.TrueForAll((int join) => join > 0))
				{
					return(true);
				}
			}
			spots.Clear();
			joined.Clear();
			return(false);
		}

		/// <summary>
		/// Works out how far to the side of where a group's boats are launched one of them goes - the first right there,
		/// and the rest to either side of it in turn
		/// </summary>
		/// <param name="index">Which of the boats it is</param>
		/// <param name="spacing">How far apart they are, in meters</param>
		/// <returns>How far, in meters, below 0 for the other side</returns>
		internal static float BesideLaunch(int index, float spacing)
		{
			return(((index + 1) / 2) * ((index % 2 == 1) ? 1f : -1f) * spacing);
		}

		/// <summary>
		/// How near where it turns a boat coming in to a dock is moved by its crew rather than sailed (see DockStep), in
		/// meters, how fast it goes there and how much faster it may still go for each meter farther out, how fast it backs
		/// in, slow enough that bumping the dock hurts neither, in meters a second, and how fast it turns at most, in
		/// degrees a second
		/// </summary>
		internal const float DockGuide = 20f;
		internal const float DockSpeed = 2.5f;
		internal const float DockSlowing = 0.15f;
		internal const float DockBackSpeed = 1.3f;
		internal const float DockTurnMost = 15f;

		/// <summary>
		/// How near where it turns a boat stops to turn, how far to either side of its berth's line and how far off facing
		/// out along the dock, in degrees, it can be and still back in, how near its place in the berth it's moored, and how
		/// far to either side of the line it still counts as between the two, in meters
		/// </summary>
		private const float DockTurnReach = 4f;
		private const float DockLineReach = 1f;
		internal const float DockLineAngle = 8f;
		internal const float DockedReach = 0.5f;
		private const float DockLaneReach = 3f;

		/// <summary>
		/// Works out the fastest a boat sailing in to a dock may go, by how far it still is from where it turns to back in
		/// </summary>
		/// <param name="distance">How far that is, in meters</param>
		/// <returns>The speed, in meters a second</returns>
		internal static float DockApproachSpeed(float distance)
		{
			return(DockSpeed + Mathf.Max(0f, distance - DockGuide) * DockSlowing);
		}

		/// <summary>
		/// Checks whether a boat is moved by its crew rather than sailed as it comes in to a dock - within DockGuide of
		/// where it turns, or between there and its berth
		/// </summary>
		/// <param name="at">Where the boat's middle is</param>
		/// <param name="berth">Where it goes in its berth</param>
		/// <param name="turnAt">Where it turns, out past the dock's end in line with the berth</param>
		/// <returns>True when it is</returns>
		internal static bool DockGuided(Vector3 at, Vector3 berth, Vector3 turnAt)
		{
			if (TravelRoad.Flat(at, turnAt) <= DockGuide)
			{
				return(true);
			}
			Vector3 lane = Flat(turnAt - berth);
			Vector3 from = Flat(at - berth);
			float along = Vector3.Dot(from, lane.normalized);
			return(along >= -DockLaneReach && along <= lane.magnitude && (from - lane.normalized * along).magnitude <= DockLaneReach);
		}

		/// <summary>
		/// Works out how a boat moves in to its berth at a dock from where it is - ahead to where it turns, around there
		/// until it faces out along the dock, then back into the berth, keeping to its line
		/// </summary>
		/// <param name="at">Where the boat's middle is</param>
		/// <param name="forward">Which way it faces</param>
		/// <param name="berth">Where it goes in its berth</param>
		/// <param name="turnAt">Where it turns, out past the dock's end in line with the berth</param>
		/// <param name="velocity">Set to how fast it moves and which way, flat, in meters a second</param>
		/// <param name="turn">Set to how fast it turns, in degrees a second, to the right above 0</param>
		/// <returns>True once it lies in its berth</returns>
		internal static bool DockStep(Vector3 at, Vector3 forward, Vector3 berth, Vector3 turnAt, out Vector3 velocity, out float turn)
		{
			velocity = Vector3.zero;
			turn = 0f;
			forward = Flat(forward).normalized;
			Vector3 outward = Flat(turnAt - berth).normalized;
			Vector3 from = Flat(at - berth);
			float along = Vector3.Dot(from, outward);
			Vector3 across = from - outward * along;
			float off = Vector3.SignedAngle(forward, outward, Vector3.up);
			if (across.magnitude <= DockLineReach && Mathf.Abs(off) <= DockLineAngle)
			{
				if (Mathf.Abs(along) <= DockedReach)
				{
					return(true);
				}
				velocity = -outward * Mathf.Clamp(along, -DockBackSpeed, DockBackSpeed) - across;
				turn = DockTurn(off);
				return(false);
			}
			Vector3 toTurn = Flat(turnAt - at);
			if (toTurn.magnitude > DockTurnReach)
			{
				off = Vector3.SignedAngle(forward, toTurn, Vector3.up);
				velocity = forward * (DockSpeed * Mathf.Max(0f, Mathf.Cos(off * Mathf.Deg2Rad)));
			}
			else
			{
				velocity = Vector3.ClampMagnitude(toTurn, DockBackSpeed);
			}
			turn = DockTurn(off);
			return(false);
		}

		/// <summary>
		/// Works out how fast a boat coming in to a dock turns - slower the nearer it is to facing where it turns to
		/// </summary>
		/// <param name="off">How far off it still is, in degrees, to the right above 0</param>
		/// <returns>How fast, in degrees a second, to the right above 0</returns>
		private static float DockTurn(float off)
		{
			return(Mathf.Clamp(off * 0.5f, -DockTurnMost, DockTurnMost));
		}

		/// <summary>
		/// Leaves the height out of a vector
		/// </summary>
		/// <param name="vector">The vector</param>
		/// <returns>It, flat</returns>
		private static Vector3 Flat(Vector3 vector)
		{
			return(new Vector3(vector.x, 0f, vector.z));
		}

		/// <summary>
		/// Works out how a viking has to jump off to come down on a spot
		/// </summary>
		/// <param name="from">Where it jumps from</param>
		/// <param name="to">The spot</param>
		/// <param name="up">How fast it jumps up, in meters a second</param>
		/// <param name="gravity">How strong gravity is, in meters a second each second</param>
		/// <param name="most">The fastest it can jump out, in meters a second</param>
		/// <returns>The velocity it jumps off with</returns>
		internal static Vector3 Leap(Vector3 from, Vector3 to, float up, float gravity, float most)
		{
			float air = (up + Mathf.Sqrt(Mathf.Max(0f, up * up - 2f * gravity * (to.y - from.y)))) / gravity;
			return(Vector3.ClampMagnitude(Flat(to - from) / air, most) + Vector3.up * up);
		}

		/// <summary>
		/// How near a boat comes to someone overboard before it stops for them, and how near it slows for them, in meters
		/// </summary>
		internal const float RescueStop = 8f;
		internal const float RescueSlow = 30f;

		/// <summary>
		/// Picks how fast a boat goes as it comes about for someone overboard - stopped beside them, slow as it closes in,
		/// and at half sail farther off
		/// </summary>
		/// <param name="distance">How far they are from the boat, in meters</param>
		/// <returns>The speed</returns>
		internal static Ship.Speed RescueSpeed(float distance)
		{
			if (distance <= RescueStop)
			{
				return(Ship.Speed.Stop);
			}
			return((distance <= RescueSlow) ? Ship.Speed.Slow : Ship.Speed.Half);
		}

		/// <summary>
		/// How fast a boat goes through a harbor to someone in the water, in meters a second, slow enough that bumping a
		/// deck hurts neither, how fast it turns at most, in degrees a second, and how near a point it counts as there, in
		/// meters
		/// </summary>
		internal const float HarborSpeed = 3.5f;
		internal const float HarborTurnMost = 30f;
		internal const float HarborReach = 0.6f;

		/// <summary>
		/// Works out how a boat moves toward a point in a harbor, keeping to the line there - slowing as it nears it, and
		/// turning before it goes
		/// </summary>
		/// <param name="at">Where the boat's middle is</param>
		/// <param name="forward">Which way it faces</param>
		/// <param name="to">The point</param>
		/// <param name="facing">Which way it faces as it goes there sideways, or zero to turn toward the point and sail</param>
		/// <param name="velocity">Set to how fast it moves and which way, flat, in meters a second</param>
		/// <param name="turn">Set to how fast it turns, in degrees a second, to the right above 0</param>
		/// <returns>True once it's there, facing the way it's meant to</returns>
		internal static bool HarborStep(Vector3 at, Vector3 forward, Vector3 to, Vector3 facing, out Vector3 velocity, out float turn)
		{
			Vector3 way = Flat(to - at);
			bool sideways = (facing != Vector3.zero);
			Vector3 toward = (sideways ? Flat(facing) : way);
			bool there = (way.magnitude <= HarborReach);
			float off = ((there && !sideways) ? 0f : Vector3.SignedAngle(Flat(forward), toward, Vector3.up));
			turn = Mathf.Clamp(off, -HarborTurnMost, HarborTurnMost);
			float speed = Mathf.Min(way.magnitude, (sideways ? DockBackSpeed : HarborSpeed * Mathf.Max(0f, Mathf.Cos(off * Mathf.Deg2Rad))));
			velocity = way.normalized * speed;
			return(there && Mathf.Abs(off) <= DockLineAngle);
		}

		/// <summary>
		/// The least share of the sail's push a vikings' boat keeps sailing into the wind, as if it tacked - half what a
		/// wind from straight behind gives, where a player's stops dead (see SailWind)
		/// </summary>
		internal const float HeadwindFloor = 0.35f;

		/// <summary>
		/// Works out how much of the wind a sail catches by where the wind comes from, the way the game does (see
		/// Ship.GetWindAngleFactor) - most with it from the side, 0.7 of that from straight behind, and none heading into
		/// it
		/// </summary>
		/// <param name="windDot">How much the wind blows from straight ahead of the boat - the dot of the way it blows
		/// with the boat's back, 1 straight ahead and -1 straight behind</param>
		/// <returns>The share, from 0 to 1</returns>
		internal static float WindAngle(float windDot)
		{
			float across = Mathf.Lerp(0.7f, 1f, 1f - Mathf.Abs(windDot));
			float ahead = 1f - Mathf.Clamp01((windDot - 0.75f) / 0.05f);
			return(across * ahead);
		}

		/// <summary>
		/// Works out the share of the sail's push a vikings' boat gets from the wind - the game's, by where the wind comes
		/// from and how strong it is (see Ship.GetSailForce), but never less than HeadwindFloor of it for where it comes
		/// from, so the boat makes its way into the wind too
		/// </summary>
		/// <param name="windDot">How much the wind blows from straight ahead (see WindAngle), -1 with Moder's power on
		/// board</param>
		/// <param name="intensity">How strong the wind is, from 0 to 1 (see EnvMan.GetWindIntensity)</param>
		/// <returns>The share</returns>
		internal static float SailWind(float windDot, float intensity)
		{
			return(Mathf.Max(WindAngle(windDot), HeadwindFloor) * Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(intensity)));
		}

		/// <summary>
		/// How many times a second the game's buoyancy pushes a ship up by its m_force - it scales each fixed step's push by
		/// the step's length times this (see Ship.CustomFixedUpdate)
		/// </summary>
		private const float BuoyancyRate = 50f;

		/// <summary>
		/// Works out how far below its water line a ship's center of mass rides at rest, where the game's buoyancy holds it
		/// (see Ship.CustomFixedUpdate) - the push, its m_force for every m_forceDistance down, meeting gravity. A ship
		/// whose push outweighs gravity at the m_disableLevel the push starts at has no rest, bobbing about that level,
		/// which is taken for its depth
		/// </summary>
		/// <param name="gravity">How strong gravity is, in meters a second each second</param>
		/// <param name="force">The ship's m_force</param>
		/// <param name="forceDistance">The ship's m_forceDistance</param>
		/// <param name="disableLevel">The ship's m_disableLevel, how far above its water line the push stops</param>
		/// <returns>The depth, in meters</returns>
		internal static float FloatDepth(float gravity, float force, float forceDistance, float disableLevel)
		{
			float held = ((force > 0f) ? gravity / (BuoyancyRate * force) * forceDistance : 0f);
			return(Mathf.Max(held, -disableLevel));
		}

		/// <summary>
		/// Works out how fast a ship sails at rest in the water with a steady push from its sail - where the game's drag
		/// ahead, which grows with the square of its speed and with how deep it rides, takes off each step what the sail
		/// gives (see Ship.CustomFixedUpdate)
		/// </summary>
		/// <param name="push">The sail's push each step, its m_sailForce</param>
		/// <param name="dampingForward">The ship's m_dampingForward</param>
		/// <param name="depth">How far below its water line it rides (see FloatDepth)</param>
		/// <param name="forceDistance">The ship's m_forceDistance</param>
		/// <returns>The speed, in meters a second</returns>
		internal static float CruiseSpeed(float push, float dampingForward, float depth, float forceDistance)
		{
			float drag = dampingForward * Mathf.Clamp01((forceDistance > 0f) ? depth / forceDistance : 1f);
			return((push > 0f && drag > 0f) ? Mathf.Sqrt(push / drag) : 0f);
		}

		/// <summary>
		/// Checks whether Moder's power would help a boat - the wind from behind it, as the power turns it, filling its
		/// sail more than the wind it has
		/// </summary>
		/// <param name="windDot">How much the wind blows from straight ahead (see WindAngle)</param>
		/// <returns>True when it would</returns>
		internal static bool ModerHelps(float windDot)
		{
			return(WindAngle(windDot) < WindAngle(-1f));
		}

		/// <summary>
		/// Works out how much a viking drowning loses each second
		/// </summary>
		/// <param name="maxHealth">Its max health</param>
		/// <returns>The damage</returns>
		internal static float DrownDamage(float maxHealth)
		{
			return(Mathf.Ceil(Mathf.Max(0f, maxHealth) / DrownShare));
		}

		/// <summary>
		/// Finds the stretch of a road crossed by sea that starts at a waypoint - the last waypoint reached by sea, and the
		/// first after it on land
		/// </summary>
		/// <param name="road">The road</param>
		/// <param name="first">The index of the first waypoint reached by sea</param>
		/// <param name="lastSea">Set to the index of the last waypoint reached by sea</param>
		/// <returns>The index of the waypoint ashore after it, or the road's count when the sea leads to its end</returns>
		internal static int Ashore(TravelRoad road, int first, out int lastSea)
		{
			lastSea = first;
			int at = first;
			while (at < road.Count && road.SeaLeg(at))
			{
				lastSea = at;
				at++;
			}
			return(at);
		}

		/// <summary>
		/// Turns a boat's way around once it's at the end of it, back to where it set sail from
		/// </summary>
		/// <param name="way">The way it came</param>
		/// <param name="from">Where the boat is</param>
		/// <returns>The way back, all of it by sea</returns>
		internal static TravelRoad WayBack(TravelRoad way, Vector3 from)
		{
			TravelRoad back = new TravelRoad();
			back.Add(from, TravelLeg.Foot);
			for (int i = Mathf.Max(0, way.Count - 2); i >= 0 && i < way.Count; i--)
			{
				back.Add(way.Points[i], TravelLeg.Sea);
			}
			return(back);
		}

		/// <summary>
		/// Works out where in the water beside a ship a player who got on it is put - off the side they're nearest, or the
		/// other, as far along the ship as they stand
		/// </summary>
		/// <param name="middle">The ship's middle</param>
		/// <param name="forward">Which way it points</param>
		/// <param name="player">Where the player is</param>
		/// <param name="aside">How far to the side of its middle they're put, in meters</param>
		/// <param name="halfLength">How far the ship reaches from its middle to its bow, in meters</param>
		/// <param name="otherSide">Whether to use the side they're farther from</param>
		/// <returns>The spot, at the height of the ship's middle</returns>
		internal static Vector3 AsideSpot(Vector3 middle, Vector3 forward, Vector3 player, float aside, float halfLength, bool otherSide)
		{
			forward.y = 0f;
			forward = ((forward.sqrMagnitude > 0.0001f) ? forward.normalized : Vector3.forward);
			Vector3 right = Vector3.Cross(Vector3.up, forward);
			Vector3 from = player - middle;
			from.y = 0f;
			float side = (((Vector3.Dot(from, right) >= 0f) != otherSide) ? 1f : -1f);
			float along = Mathf.Clamp(Vector3.Dot(from, forward), -halfLength, halfLength);
			return(middle + right * (side * aside) + forward * along);
		}

		/// <summary>
		/// Finds the last leg of a boat's way that takes it into the Ashlands or their boiling sea from outside them - a
		/// way that starts there and leaves, or never leaves, has none
		/// </summary>
		/// <param name="points">The way's points, from where the boat is</param>
		/// <param name="land">Where the boat goes past the last of them</param>
		/// <param name="ashlands">Whether a point, by its x and z, is in the Ashlands or their sea</param>
		/// <param name="step">How far apart the points looked at along each leg are at most, in meters</param>
		/// <returns>The index of the point the leg leads to, the number of points for the one to land, or 0 for none</returns>
		internal static int AshlandsLeg(List<Vector3> points, Vector3 land, System.Func<float, float, bool> ashlands, float step)
		{
			if (points.Count == 0)
			{
				return(0);
			}
			int last = 0;
			Vector3 from = points[0];
			bool within = ashlands(from.x, from.z);
			for (int i = 1; i <= points.Count; i++)
			{
				Vector3 to = ((i < points.Count) ? points[i] : land);
				int samples = Mathf.Max(1, Mathf.CeilToInt(TravelRoad.Flat(from, to) / step));
				for (int s = 1; s <= samples; s++)
				{
					Vector3 point = Vector3.Lerp(from, to, (float)s / samples);
					bool now = ashlands(point.x, point.z);
					if (now && !within)
					{
						last = i;
					}
					within = now;
				}
				from = to;
			}
			return(last);
		}
	}
}
