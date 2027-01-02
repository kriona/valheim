using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds the village an Ashlands or Deep North village's portal leads to, on the server - a farm in the Plains or an
	/// easier biome no one has found yet, its zone never generated; or with none left, a new farm in a zone no one has
	/// been to; or with nowhere left like that, a new farm on ground already generated, with nothing players built and
	/// no other location near it - and generates the farm at once, names its village and puts its portal up at the
	/// farm's middle, waiting there for its paths to be laid (see VillagePortals)
	/// </summary>
	/// <remarks>
	/// The portal goes up as soon as the farm is picked, so a farm is never picked twice, and a server that stops
	/// before it's done finds the portal and carries on when it's asked again. A new farm goes where the game would put
	/// one (see FitsFarm), but in any of the biomes a portal leads to, and never where a farm is left abandoned (see
	/// FarmSpawns.StaysAbandoned), which would get no village - or, when no spot is as even as the game puts a farm on,
	/// on the flattest spot found within LooseTerrainDelta that passed every other check. A zone no one has been to is generated the way
	/// the game generates the zones just past where players are, without being shown, and a farm on ground already
	/// generated is placed the same way
	/// </remarks>
	internal static class VillagePortalSites
	{
		/// <summary>
		/// How many spots are tried for a new farm, each in a zone of its own, in zones no one has been to and then on
		/// ground already generated
		/// </summary>
		internal const int SiteTries = 2000;

		/// <summary>
		/// How many zones are drawn at most while looking for SiteTries of them not drawn before - a biome's points lie
		/// 12 meters apart, so many of them fall in the same zone
		/// </summary>
		internal const int SiteDraws = SiteTries * 4;

		/// <summary>
		/// How far from the world's middle a new farm can go, in meters - short of the world's edge
		/// </summary>
		internal const float WorldReach = WorldGenerator.worldSize - 500f;

		/// <summary>
		/// How far from a new farm on ground already generated nothing players built, no portal or village and no other
		/// location can be, in meters
		/// </summary>
		private const float ClearReach = 150f;

		/// <summary>
		/// Seconds the server works on a question before giving up on generating the farm, and the portal with it
		/// </summary>
		private const float GiveUpTime = 300f;

		/// <summary>
		/// The most the ground can rise and fall across a new farm's spot, in meters, when no spot looked at is as even as
		/// the game puts a farm on - about 7 degrees across the farm, well under the 25 its farmhouses can stand on
		/// </summary>
		internal const float LooseTerrainDelta = 8f;

		/// <summary>
		/// How many times at most how much the ground rises and falls across a spot is measured, keeping the least - the
		/// game tries each zone that many times for a location, and a farm, as wide as its zone, always stands at the
		/// zone's middle, so only the measure, from points picked at random, changes
		/// </summary>
		private const int TerrainTries = 6;

		/// <summary>
		/// Works on a client's question about an Ashlands or Deep North village's portal - finding the village it leads
		/// to and putting its portal up the first time, then generating its farm and naming it
		/// </summary>
		/// <param name="request">The question</param>
		/// <param name="answer">What was found - nothing, when the portal leads nowhere</param>
		/// <returns>False while the farm is still being generated or its village named</returns>
		internal static bool Advance(VillagePortals.Request request, out VillagePortals.Answer answer)
		{
			answer = new VillagePortals.Answer();
			ZDO link = FindLink(request.Farm, request.Biome);
			if (link == null)
			{
				if (!Pick(request.Biome, out Vector3 destination, out string how, out string why))
				{
					string where = ((request.Biome == Heightmap.Biome.None) ? "in any biome" : ("in the " + request.Biome));
					Plugin.Log.LogInfo("Found no village " + where + " for the portal of the village at " + Coords.Of(request.Farm) + " to lead to, so it has none - " + why);
					return(true);
				}
				link = PutUp(destination, request);
				if (link == null)
				{
					return(true);
				}
				Plugin.Log.LogInfo("The portal " + link.GetString(ZDOVars.s_tag) + " of the village at " + Coords.Of(request.Farm) + " leads to " + how + " at " + Coords.Of(destination));
			}
			Vector3 farm = link.GetVec3(VillagePortals.VillageKey, VillagePortals.Nowhere);
			ZDO generator = VillageRespawn.FindGenerator(farm);
			if (generator == null)
			{
				if (Time.time - request.Since > GiveUpTime || !Generate(farm))
				{
					Plugin.Log.LogWarning("Couldn't generate the farm at " + Coords.Of(farm) + " for the portal of the village at " + Coords.Of(request.Farm) + " to lead to, so it has none");
					VillagePortals.TakeDown(link);
					return(true);
				}
				generator = VillageRespawn.FindGenerator(farm);
				if (generator == null)
				{
					return(false);
				}
			}
			StandOnGround(link, generator);
			if (!Name(generator, farm, request.Name, out string name))
			{
				return(false);
			}
			if (request.City && name.Length > 0)
			{
				NameAfterVillage(link, generator, name);
			}
			answer.Found = true;
			answer.Tag = link.GetString(ZDOVars.s_tag);
			answer.Destination = farm;
			answer.DestinationName = name;
			return(true);
		}

		/// <summary>
		/// Stands a portal waiting at a farm's middle on the ground there, at the height the farm was placed at
		/// </summary>
		/// <remarks>
		/// It's put up before the farm's zone is generated, at the height the world's plan gives the spot, which can be
		/// meters off the zone's ground near the edge of a biome, where the zone blends the heights of the biomes around it
		/// </remarks>
		/// <param name="link">The portal</param>
		/// <param name="generator">The farm's generator</param>
		private static void StandOnGround(ZDO link, ZDO generator)
		{
			Vector3 at = link.GetPosition();
			float height = generator.GetPosition().y - VillagePortals.PortalSink;
			if (!link.GetBool(VillagePortals.WaitingKey) || Mathf.Abs(at.y - height) < 0.01f || ZNetScene.instance.FindInstance(link) != null)
			{
				return;
			}
			link.SetOwner(ZDOMan.GetSessionID());
			link.SetPosition(new Vector3(at.x, height, at.z));
		}

		/// <summary>
		/// Names a city's hub portal's other end after the village it stands in, with a number after the name when another
		/// portal has it, keeping the village's note of its portal's name in step when the portal is already up there
		/// </summary>
		/// <remarks>
		/// A portal already named the same as this one is its other end in the hub, so it's left out of the names taken,
		/// and naming it again keeps the name it has
		/// </remarks>
		/// <param name="link">The portal in the village</param>
		/// <param name="generator">The village's farm's generator</param>
		/// <param name="name">The village's name</param>
		private static void NameAfterVillage(ZDO link, ZDO generator, string name)
		{
			string old = link.GetString(ZDOVars.s_tag);
			List<string> tags = new List<string>();
			foreach (ZDO portal in ZDOMan.instance.GetPortalList())
			{
				string tag = portal.GetString(ZDOVars.s_tag);
				if (portal != link && tag != old)
				{
					tags.Add(tag);
				}
			}
			string named = VillagePortals.UniqueTag(name, tags);
			if (named == old)
			{
				return;
			}
			link.Set(ZDOVars.s_tag, named);
			if (generator.GetString(VillagePortals.LinkTagKey) == old)
			{
				generator.Set(VillagePortals.LinkTagKey, named);
			}
			Plugin.Log.LogInfo("Named the portal " + old + " at " + Coords.Of(link.GetPosition()) + " " + named + ", after its village");
		}

		/// <summary>
		/// Finds the portal of the village an Ashlands or Deep North village's portal leads to - the one whose other side
		/// is that village - or for a city's portal hub, the one in the biome asked for
		/// </summary>
		/// <param name="farm">Where the Ashlands or Deep North village's farm stands</param>
		/// <param name="biome">The biome the village on the other side is in, or none for any</param>
		/// <returns>The portal's ZDO, or null when none has been put up for it</returns>
		private static ZDO FindLink(Vector3 farm, Heightmap.Biome biome)
		{
			foreach (ZDO zdo in ZDOMan.instance.GetPortalList())
			{
				if (Utils.DistanceXZ(zdo.GetVec3(VillagePortals.OtherKey, VillagePortals.Nowhere), farm) <= VillagePortals.FarmMatch && InBiome(zdo.GetVec3(VillagePortals.VillageKey, VillagePortals.Nowhere), biome))
				{
					return(zdo);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a village a portal can lead to stands in the biome asked for, on ground that isn't the ocean's
		/// </summary>
		/// <remarks>
		/// A village's biome counts the ocean as the Meadows (see VillageCooking.GameBiomeAt), so the ocean is turned
		/// down by the game's own biome at the spot
		/// </remarks>
		/// <param name="spot">Where its farm stands</param>
		/// <param name="biome">The biome, or none for any a portal can lead to</param>
		/// <returns>True when it does</returns>
		internal static bool InBiome(Vector3 spot, Heightmap.Biome biome)
		{
			Heightmap.Biome at = VillageCooking.GameBiomeAt(spot);
			return(VillagePortals.IsDestination(at) && (biome == Heightmap.Biome.None || at == biome) && WorldGenerator.instance.GetBiome(spot) != Heightmap.Biome.Ocean);
		}

		/// <summary>
		/// Lists where the farms with a village's portal standing in them are
		/// </summary>
		/// <returns>The farms</returns>
		private static List<Vector3> PortalFarms()
		{
			List<Vector3> farms = new List<Vector3>();
			foreach (ZDO zdo in ZDOMan.instance.GetPortalList())
			{
				Vector3 farm = zdo.GetVec3(VillagePortals.VillageKey, VillagePortals.Nowhere);
				if (farm != VillagePortals.Nowhere)
				{
					farms.Add(farm);
				}
			}
			return(farms);
		}

		/// <summary>
		/// Picks where the village a portal leads to stands - a farm no one has found yet, or else a new one in a zone
		/// no one has been to, added to the world's plan of its locations, or else a spot for a new one on ground already
		/// generated, placed as it's generated (see Generate) - or, when no spot is as even as the game puts a farm on, the
		/// flattest within LooseTerrainDelta, where no one has been first
		/// </summary>
		/// <param name="biome">The biome it has to be in, or none for any a portal can lead to</param>
		/// <param name="destination">Where the farm stands</param>
		/// <param name="how">Which of those it is, for the log</param>
		/// <param name="why">When there's nowhere, why each planned farm and spot looked at was turned down, for the log</param>
		/// <returns>False when there's nowhere</returns>
		private static bool Pick(Heightmap.Biome biome, out Vector3 destination, out string how, out string why)
		{
			how = "";
			why = "";
			PortalSiteTally farms = new PortalSiteTally();
			if (PickUndiscovered(biome, farms, out destination))
			{
				how = "a farm no one has found yet";
				return(true);
			}
			ZoneSystem.ZoneLocation location = RandomFarm();
			if (location == null)
			{
				why = farms.Describe("planned farms") + "; the game has no farms to place";
				return(false);
			}
			PortalSiteTally unexplored = new PortalSiteTally();
			if (PickSite(location, biome, false, unexplored, out destination))
			{
				ZoneSystem.instance.RegisterLocation(location, destination, false);
				how = "a new farm where no one has been";
				return(true);
			}
			PortalSiteTally open = new PortalSiteTally();
			if (PickSite(location, biome, true, open, out destination))
			{
				how = "a new farm on open ground";
				return(true);
			}
			if (unexplored.HasFallback)
			{
				destination = unexplored.Fallback;
				ZoneSystem.instance.RegisterLocation(location, destination, false);
				how = "a new farm where no one has been" + FallbackNote(unexplored, location);
				return(true);
			}
			if (open.HasFallback)
			{
				destination = open.Fallback;
				how = "a new farm on open ground" + FallbackNote(open, location);
				return(true);
			}
			why = farms.Describe("planned farms") + "; " + unexplored.Describe("spots where no one has been") + "; " + open.Describe("spots on open ground");
			return(false);
		}

		/// <summary>
		/// Describes a spot fallen back on for being the flattest found, for the log - like ", on ground rising and falling
		/// 4.8m, the flattest of 684 spots over the 4.0m the game allows"
		/// </summary>
		/// <param name="tally">The tally of the search that kept it</param>
		/// <param name="location">The farm's location</param>
		/// <returns>The description</returns>
		private static string FallbackNote(PortalSiteTally tally, ZoneSystem.ZoneLocation location)
		{
			return(", on ground rising and falling " + tally.FallbackDelta.ToString("F1") + "m, the flattest of " + tally.Count(PortalSiteTally.Reason.TerrainDelta) + " spots over the " + location.m_maxTerrainDelta.ToString("F1") + "m the game allows");
		}

		/// <summary>
		/// Picks one of the world's planned farms in the Plains or an easier biome at random, whose zone has never been
		/// generated and with no portal leading to it already
		/// </summary>
		/// <param name="biome">The biome it has to be in, or none for any a portal can lead to</param>
		/// <param name="tally">Counts the planned farms looked at and why each was turned down</param>
		/// <param name="farm">The farm's planned spot</param>
		/// <returns>False when there's none</returns>
		private static bool PickUndiscovered(Heightmap.Biome biome, PortalSiteTally tally, out Vector3 farm)
		{
			farm = Vector3.zero;
			List<Vector3> portals = PortalFarms();
			List<Vector3> found = new List<Vector3>();
			foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.m_locationInstances.Values)
			{
				if (!FarmSpawns.IsFarm(instance.m_location))
				{
					continue;
				}
				tally.Tried++;
				Vector3 spot = instance.m_position;
				PortalSiteTally.Reason reason = PortalSiteTally.Reason.None;
				if (!FarmSpawns.IsVillageFarm(instance))
				{
					reason = PortalSiteTally.Reason.LeftAbandoned;
				}
				else if (instance.m_placed)
				{
					reason = PortalSiteTally.Reason.Placed;
				}
				else if (ZoneSystem.instance.IsZoneGenerated(ZoneSystem.GetZone(spot)))
				{
					reason = PortalSiteTally.Reason.ZoneGenerated;
				}
				else if (!InBiome(spot, biome))
				{
					reason = PortalSiteTally.Reason.Biome;
				}
				else if (portals.Exists((Vector3 portal) => Utils.DistanceXZ(portal, spot) <= VillagePortals.FarmMatch))
				{
					reason = PortalSiteTally.Reason.BehindPortal;
				}
				if (reason != PortalSiteTally.Reason.None)
				{
					tally.Add(reason);
					continue;
				}
				found.Add(spot);
			}
			if (found.Count == 0)
			{
				return(false);
			}
			farm = found[Random.Range(0, found.Count)];
			return(true);
		}

		/// <summary>
		/// Picks a spot for a new farm in a zone picked at random (see DrawZone), with no location planned - one never
		/// generated, or one already generated with nothing near it (see IsClear) - looking at each zone once. The spot is
		/// moved half a meter at most to a village spot (see FarmSpawns.VillageSpot), so its farm gets its village. The
		/// flattest spot turned down only as too uneven, within LooseTerrainDelta, is kept in the tally to fall back on
		/// </summary>
		/// <param name="location">The farm's location</param>
		/// <param name="biome">The biome it has to be in, or none for any a portal can lead to</param>
		/// <param name="generated">True for a zone already generated</param>
		/// <param name="tally">Counts the spots looked at and why each was turned down, keeping the spot to fall back on</param>
		/// <param name="spot">The spot, on the ground</param>
		/// <returns>False when none of SiteTries spots will do</returns>
		private static bool PickSite(ZoneSystem.ZoneLocation location, Heightmap.Biome biome, bool generated, PortalSiteTally tally, out Vector3 spot)
		{
			float radius = Mathf.Max(location.m_exteriorRadius, location.m_interiorRadius);
			List<Vector2s> generatedZones = (generated ? new List<Vector2s>(ZoneSystem.instance.m_generatedZones) : null);
			HashSet<Vector2s> drawn = new HashSet<Vector2s>();
			for (int i = 0; i < SiteDraws && tally.Tried < SiteTries; i++)
			{
				if (!DrawZone(biome, generatedZones, out Vector2s zone))
				{
					break;
				}
				if (!drawn.Add(zone))
				{
					continue;
				}
				tally.Tried++;
				if (Utils.LengthXZ(ZoneSystem.GetZonePos(zone)) > WorldReach)
				{
					tally.Add(PortalSiteTally.Reason.WorldEdge);
					continue;
				}
				if (ZoneSystem.instance.IsZoneGenerated(zone) != generated)
				{
					tally.Add(generated ? PortalSiteTally.Reason.ZoneNotGenerated : PortalSiteTally.Reason.ZoneGenerated);
					continue;
				}
				if (ZoneSystem.instance.m_locationInstances.ContainsKey(zone))
				{
					tally.Add(PortalSiteTally.Reason.ZoneHasLocation);
					continue;
				}
				// Moved before it's checked, so the checks are of where the farm will stand - half a meter at most, which
				// keeps it in its zone, since the point is drawn the farm's radius in from the zone's edge
				spot = FarmSpawns.VillageSpot(ZoneSystem.GetRandomPointInZone(zone, radius));
				PortalSiteTally.Reason reason = FitsFarm(location, biome, ref spot, out float delta);
				if (reason == PortalSiteTally.Reason.None && generated && !IsClear(spot))
				{
					reason = PortalSiteTally.Reason.NotClear;
				}
				if (reason == PortalSiteTally.Reason.None)
				{
					return(true);
				}
				if (reason == PortalSiteTally.Reason.TerrainDelta)
				{
					tally.AddUneven(delta, location.m_maxTerrainDelta);
					// The checks past the ground's evenness are made only for a spot flatter than the one kept, since IsClear
					// looks through the objects around it
					if (delta >= location.m_minTerrainDelta && tally.BeatsFallback(delta, LooseTerrainDelta) && FitsPastDelta(location, spot, generated))
					{
						tally.Offer(spot, delta, LooseTerrainDelta);
					}
				}
				else
				{
					tally.Add(reason);
				}
			}
			spot = Vector3.zero;
			return(false);
		}

		/// <summary>
		/// Checks whether a farm can stand at a spot turned down only as too uneven - the checks after how much the ground
		/// rises and falls: away from similar locations (see NearSimilar) and, on ground already generated, with nothing
		/// near it (see IsClear)
		/// </summary>
		/// <param name="location">The farm's location</param>
		/// <param name="spot">The spot, on the ground</param>
		/// <param name="generated">True for a zone already generated</param>
		/// <returns>True when it can</returns>
		private static bool FitsPastDelta(ZoneSystem.ZoneLocation location, Vector3 spot, bool generated)
		{
			return(!NearSimilar(location, spot) && (!generated || IsClear(spot)));
		}

		/// <summary>
		/// Draws the zone of the next spot to look at for a new farm - one of the zones already generated not drawn
		/// before, for a farm on open ground, or else a zone with the biome's own ground above the water, drawn from the
		/// world's plan of its biomes the way the game draws one for a location of that biome (see
		/// ZoneSystem.GenerateLocationsTimeSliced), or with no biome asked for, a zone anywhere within WorldReach
		/// </summary>
		/// <param name="biome">The biome it has to be in, or none for any a portal can lead to</param>
		/// <param name="generatedZones">The zones already generated and not drawn yet, which the zone drawn is taken
		/// out of, or null for a zone no one has been to</param>
		/// <param name="zone">The zone</param>
		/// <returns>False when there are no zones already generated left to draw</returns>
		internal static bool DrawZone(Heightmap.Biome biome, List<Vector2s> generatedZones, out Vector2s zone)
		{
			zone = new Vector2s(0, 0);
			if (generatedZones != null)
			{
				if (generatedZones.Count == 0)
				{
					return(false);
				}
				int pick = Random.Range(0, generatedZones.Count);
				zone = generatedZones[pick];
				generatedZones[pick] = generatedZones[generatedZones.Count - 1];
				generatedZones.RemoveAt(generatedZones.Count - 1);
				return(true);
			}
			if (HasBiomePoints(biome))
			{
				zone = ZoneSystem.GetZone(AltBiomeWorldData.MapSpaceToWorldSpace(ZNet.World.m_biomeData.GetRandomPointByBiomesAboveSeaLevel(biome)));
				return(true);
			}
			Vector2 point = Random.insideUnitCircle * WorldReach;
			zone = ZoneSystem.GetZone(new Vector3(point.x, 0f, point.y));
			return(true);
		}

		/// <summary>
		/// Checks whether the world's plan of its biomes is worked out and has points of a biome to draw from
		/// </summary>
		/// <remarks>
		/// Only one biome can be drawn from, since the game's draw for several at once (see
		/// AltBiomeWorldData.RandomBiomeFromBiomes) mixes some of them up
		/// </remarks>
		/// <param name="biome">The biome, or none for any a portal can lead to, which has no points of its own</param>
		/// <returns>True when it has</returns>
		private static bool HasBiomePoints(Heightmap.Biome biome)
		{
			AltBiomeWorldData data = ((ZNet.World != null) ? ZNet.World.m_biomeData : null);
			return(biome != Heightmap.Biome.None && data != null && data.IsReady && data.Biomes.TryGetValue(biome, out BiomeTypeInfo info) && info.AllPoints.Count > 0);
		}

		/// <summary>
		/// Checks whether a farm can stand at a spot, the way ZoneSystem.GenerateLocationsTimeSliced checks a spot for a
		/// location - its biome area, height above the water, how much the ground rises and falls across it (see
		/// TerrainDelta) and how far it is from the farms near it - for a village of the Plains or an easier biome (see
		/// VillageCooking.BiomeAt) rather than the farm's own, and away from the world's start location (see
		/// StartClearance) and the Mistlands (see VillageSiteRules.NearMistlands) - giving the first check it fails, for the log
		/// </summary>
		/// <param name="location">The farm's location</param>
		/// <param name="biome">The biome it has to be in, or none for any a portal can lead to</param>
		/// <param name="spot">The spot, put at the ground's height</param>
		/// <param name="delta">How much the ground rises and falls across it, in meters, or 0 when it was turned down
		/// before that was looked at</param>
		/// <returns>The check it failed, or None when it can</returns>
		private static PortalSiteTally.Reason FitsFarm(ZoneSystem.ZoneLocation location, Heightmap.Biome biome, ref Vector3 spot, out float delta)
		{
			delta = 0f;
			if (!InBiome(spot, biome))
			{
				return(PortalSiteTally.Reason.Biome);
			}
			if ((location.m_biomeArea & WorldGenerator.instance.GetBiomeArea(spot)) == 0)
			{
				return(PortalSiteTally.Reason.BiomeArea);
			}
			if (StartClearance.NearStart(spot))
			{
				return(PortalSiteTally.Reason.NearStart);
			}
			if (VillageSiteRules.NearMistlands(spot))
			{
				return(PortalSiteTally.Reason.NearMistlands);
			}
			spot.y = WorldGenerator.instance.GetHeight(spot.x, spot.z);
			float altitude = spot.y - ZoneSystem.instance.m_waterLevel;
			if (altitude < location.m_minAltitude || altitude > location.m_maxAltitude)
			{
				return(PortalSiteTally.Reason.Altitude);
			}
			delta = TerrainDelta(location, spot, LooseTerrainDelta);
			if (delta > location.m_maxTerrainDelta || delta < location.m_minTerrainDelta)
			{
				return(PortalSiteTally.Reason.TerrainDelta);
			}
			if (NearSimilar(location, spot))
			{
				return(PortalSiteTally.Reason.NearSimilar);
			}
			return(PortalSiteTally.Reason.None);
		}

		/// <summary>
		/// Measures how much the ground rises and falls across a farm's spot the way the game does for a location (see
		/// WorldGenerator.GetTerrainDelta), from points picked at random - measured again, up to TerrainTries times in all,
		/// while it's over the most the game allows but within a looser limit, keeping the least, the way
		/// ZoneSystem.GenerateLocationsTimeSliced tries a zone again
		/// </summary>
		/// <param name="location">The farm's location</param>
		/// <param name="spot">The spot, on the ground</param>
		/// <param name="loosest">The most the ground can rise and fall across a spot fallen back on, in meters</param>
		/// <returns>The least measured, in meters</returns>
		internal static float TerrainDelta(ZoneSystem.ZoneLocation location, Vector3 spot, float loosest)
		{
			float least = float.MaxValue;
			for (int i = 0; i < TerrainTries; i++)
			{
				WorldGenerator.instance.GetTerrainDelta(spot, location.m_exteriorRadius, out float delta, out Vector3 _);
				least = Mathf.Min(least, delta);
				if (least <= location.m_maxTerrainDelta || least > loosest)
				{
					break;
				}
			}
			return(least);
		}

		/// <summary>
		/// Checks whether a farm's spot is too near a location like it, the way the game checks a spot for a location, or
		/// within VillageSites.FarmGap of any other farm the world plans, so every village keeps that gap from the next
		/// </summary>
		/// <param name="location">The farm's location</param>
		/// <param name="spot">The spot</param>
		/// <returns>True when it is</returns>
		internal static bool NearSimilar(ZoneSystem.ZoneLocation location, Vector3 spot)
		{
			if (FarmSpawns.FarmNear(spot, VillageSites.FarmGap))
			{
				return(true);
			}
			return(location.m_minDistanceFromSimilar > 0f && ZoneSystem.instance.HaveLocationInRange(location.m_prefab.m_assetID, location.m_group, spot, location.m_minDistanceFromSimilar));
		}

		/// <summary>
		/// Checks whether there's nothing near a spot on ground already generated - nothing players built, no portal,
		/// farm or village a player started, and no other location - within ClearReach
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when there's nothing</returns>
		private static bool IsClear(Vector3 spot)
		{
			Vector2s center = ZoneSystem.GetZone(spot);
			int zones = Mathf.CeilToInt(ClearReach / ZoneSystem.c_ZoneSize);
			for (int x = -zones; x <= zones; x++)
			{
				for (int y = -zones; y <= zones; y++)
				{
					if (ZoneSystem.instance.m_locationInstances.TryGetValue(new Vector2s(center.x + x, center.y + y), out ZoneSystem.LocationInstance instance) && Utils.DistanceXZ(instance.m_position, spot) <= ClearReach)
					{
						return(false);
					}
				}
			}
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(spot, ClearReach, zdos);
			foreach (ZDO zdo in zdos)
			{
				if (Utils.DistanceXZ(zdo.GetPosition(), spot) > ClearReach)
				{
					continue;
				}
				int prefab = zdo.GetPrefab();
				if (zdo.GetLong(ZDOVars.s_creator, 0L) != 0L || Game.instance.PortalPrefabHash.Contains(prefab) || Village.IsAnchorPrefab(prefab))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Picks one of the game's farm locations at random
		/// </summary>
		/// <returns>The location, or null when the game has none</returns>
		internal static ZoneSystem.ZoneLocation RandomFarm()
		{
			List<ZoneSystem.ZoneLocation> farms = VillageSpawnCommand.FarmLocations();
			return((farms.Count > 0) ? farms[Random.Range(0, farms.Count)] : null);
		}

		/// <summary>
		/// Puts up the portal of the village a portal leads to at its farm's spot, waiting for its paths to be laid - a
		/// wood portal named after the Ashlands or Deep North village, or with a number after the name when another
		/// portal has it, glowing in the city's color when it leads to one - saved without being shown, the way a zone's
		/// objects are as it's generated out of sight
		/// </summary>
		/// <param name="farm">The farm's spot</param>
		/// <param name="request">The question about the Ashlands or Deep North village</param>
		/// <returns>The portal's ZDO, or null when it couldn't be put up</returns>
		private static ZDO PutUp(Vector3 farm, VillagePortals.Request request)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(VillagePortals.WoodPortal);
			if (prefab == null)
			{
				Plugin.Log.LogWarning("Couldn't find the " + VillagePortals.WoodPortal + " prefab to put up a portal at " + Coords.Of(farm));
				return(null);
			}
			List<string> tags = new List<string>();
			foreach (ZDO portal in ZDOMan.instance.GetPortalList())
			{
				tags.Add(portal.GetString(ZDOVars.s_tag));
			}
			Vector3 at = farm;
			at.y = (ZoneSystem.instance.IsZoneLoaded(farm) ? ZoneSystem.instance.GetGroundHeight(farm) : WorldGenerator.instance.GetHeight(farm.x, farm.z)) - VillagePortals.PortalSink;
			GameObject instance;
			ZNetView.StartGhostInit();
			try
			{
				instance = Object.Instantiate(prefab, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
			}
			finally
			{
				ZNetView.FinishGhostInit();
			}
			ZNetView view = instance.GetComponent<ZNetView>();
			ZDO zdo = ((view != null) ? view.GetZDO() : null);
			if (zdo != null)
			{
				zdo.Set(ZDOVars.s_tag, VillagePortals.UniqueTag(request.Name, tags));
				zdo.Set(VillagePortals.VillageKey, farm);
				zdo.Set(VillagePortals.OtherKey, request.Farm);
				zdo.Set(VillagePortals.WaitingKey, true);
				zdo.Set(VillagePortals.SignTextKey, request.Name);
				ZDO city = (request.City ? ZDOMan.instance.GetZDO(request.Generator) : null);
				if (city != null)
				{
					CityColors.Glow(instance, CityColors.Of(city).Portal);
				}
			}
			Object.Destroy(instance);
			return(zdo);
		}

		/// <summary>
		/// Generates the farm a portal leads to - its zone, when it's never been generated, with the farm planned there,
		/// or else the farm itself, placed on the ground already generated. Either waits until the zone's ground has been
		/// worked out and the farm is ready to place, so it's called again until the farm's generator turns up
		/// </summary>
		/// <param name="farm">The farm's spot</param>
		/// <returns>False when it can't be generated - its zone was generated with a location planned there that left no
		/// generator, or the game has no farms</returns>
		private static bool Generate(Vector3 farm)
		{
			Vector2s zone = ZoneSystem.GetZone(farm);
			if (!ZoneSystem.instance.IsZoneGenerated(zone))
			{
				// Planned when the farm was picked, unless the server stopped before the world was saved
				if (!ZoneSystem.instance.m_locationInstances.ContainsKey(zone))
				{
					ZoneSystem.ZoneLocation planned = RandomFarm();
					if (planned == null)
					{
						return(false);
					}
					ZoneSystem.instance.RegisterLocation(planned, farm, false);
				}
				ZoneSystem.instance.SpawnZone(zone, ZoneSystem.SpawnMode.Ghost, out GameObject _);
				return(true);
			}
			if (ZoneSystem.instance.m_locationInstances.ContainsKey(zone))
			{
				return(false);
			}
			ZoneSystem.ZoneLocation location = RandomFarm();
			if (location == null)
			{
				return(false);
			}
			Quaternion rotation = Quaternion.Euler(0f, Random.Range(0, 16) * 22.5f, 0f);
			int seed = Random.Range(0, 99999);
			List<GameObject> ghosts = new List<GameObject>();
			if (ZoneSystem.instance.IsZoneLoaded(zone))
			{
				farm.y = ZoneSystem.instance.GetGroundHeight(farm);
				ZoneSystem.instance.SpawnLocation(location, seed, farm, rotation, ZoneSystem.SpawnMode.Full, ghosts);
			}
			else
			{
				Heightmap map = ZoneSystem.instance.m_zonePrefab.GetComponentInChildren<Heightmap>();
				Vector3 zonePos = ZoneSystem.GetZonePos(zone);
				if (!HeightmapBuilder.instance.IsTerrainReady(zonePos, map.m_width, map.m_scale, map.IsDistantLod, WorldGenerator.instance) || !ZoneSystem.instance.PokeCanSpawnLocation(location, true))
				{
					return(true);
				}
				// The zone's ground, for the farm to be placed on as it is when a zone is generated, taken away after
				GameObject root = Object.Instantiate(ZoneSystem.instance.m_zonePrefab, zonePos, Quaternion.identity);
				try
				{
					farm.y = ZoneSystem.instance.GetGroundHeight(farm);
					ZoneSystem.instance.SpawnLocation(location, seed, farm, rotation, ZoneSystem.SpawnMode.Ghost, ghosts);
				}
				finally
				{
					foreach (GameObject ghost in ghosts)
					{
						Object.Destroy(ghost);
					}
					Object.Destroy(root);
				}
			}
			ZoneSystem.instance.RegisterLocation(location, farm, true);
			Plugin.Log.LogInfo("Placed the farm " + location.m_prefabName + " at " + Coords.Of(farm) + " on ground already generated, for a portal to lead to");
			return(true);
		}

		/// <summary>
		/// Names the village a portal leads to on the server, unless it's named already, the way its own client would
		/// name it (see VillageNames.TryAutoName) - leaving out the name of the Ashlands or Deep North village, which the
		/// server may not have heard yet. A village a client is running is left for that client to name
		/// </summary>
		/// <param name="generator">The village's farm's generator</param>
		/// <param name="farm">The farm's spot</param>
		/// <param name="other">The Ashlands or Deep North village's name</param>
		/// <param name="name">The village's name, or "" when it has none</param>
		/// <returns>False while it waits for the names to be known, or for the client running it to name it</returns>
		private static bool Name(ZDO generator, Vector3 farm, string other, out string name)
		{
			if (VillageNames.At(generator, out name, out string _) || VillageNames.EverNamed(generator))
			{
				return(true);
			}
			if (!VillagePlannedNames.Ready || !VillageNameList.Ready)
			{
				return(false);
			}
			if (!generator.IsOwner())
			{
				long owner = generator.GetOwner();
				if (owner != 0L && ZNet.instance.GetPeer(owner) != null)
				{
					return(false);
				}
				generator.SetOwner(ZDOMan.GetSessionID());
			}
			HashSet<string> taken = VillageNames.TakenNames(generator);
			taken.Add(other.ToLowerInvariant());
			name = (VillageNames.PickName(farm, taken) ?? "");
			if (name.Length > 0)
			{
				VillageNames.Give(generator, farm, name);
			}
			return(true);
		}
	}
}
