using System.Collections.Generic;
using Kriona.Areas;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Catches a city up for the time no player reached it, as it runs again - the server noting on its anchor when it
	/// stopped, and as soon as a player reaches it again, before any of its objects are sent to them, pausing what would
	/// have spoiled while it was gone and marking its vikings to start where their schedule has them now (see
	/// VillageLife.UpdateCityCatchUp and CityStartSpots.CatchUpSpot)
	/// </summary>
	/// <remarks>
	/// The game catches its own objects up for the time that passed as they load, the way it does around a player coming
	/// back - crops ripen, fermenters finish and beehives fill. The server moves the times the cooking stations, ovens and
	/// fires last ran on by the time the city was gone, so the food left cooking doesn't burn and the fires keep their
	/// fuel, and moves the fields' rotation on with the days gone when the day's quarter was left part harvested or
	/// planted, so the Farmers come back to it (see CityFields.CaughtUpPlantedDay). It only changes an object no player's
	/// game has loaded (see Free), which no one else writes to while it's gone
	/// </remarks>
	internal static class CityCatchUp
	{
		/// <summary>
		/// On a city's anchor, when the server last found no player reaching it, in ticks of the network time - unset, or
		/// 0, while one does
		/// </summary>
		public static readonly int StoppedAtKey = "kriona.VikingVillages.cityStoppedAt".GetStableHashCode();

		/// <summary>
		/// On a city's viking, when its city was caught up and when the city had stopped, in ticks of the network time -
		/// unset, or 0, once it has started where its schedule has it
		/// </summary>
		public static readonly int VikingAtKey = "kriona.VikingVillages.cityCatchUpAt".GetStableHashCode();
		public static readonly int VikingFromKey = "kriona.VikingVillages.cityCatchUpFrom".GetStableHashCode();

		/// <summary>
		/// How long a city goes without a player reaching it before it's caught up as it runs again, a game hour, in
		/// seconds - a shorter time leaves its vikings to walk where their schedule has them
		/// </summary>
		internal const float CatchUpAfter = CityBrewing.DayLength / 24f;

		/// <summary>
		/// How long after its city was caught up a viking that loads still starts where its schedule has it, in seconds -
		/// past that it's taken to be a viking that was away and is coming back
		/// </summary>
		internal const float FreshFor = 120f;

		/// <summary>
		/// How long a viking caught up waits at most for the navmesh where it starts, how long it waits for its own place
		/// before starting at the plaza instead, and how often it looks, in seconds
		/// </summary>
		internal const float WaitMost = 20f;
		internal const float FallBackAfter = 10f;
		internal const float TryInterval = 1f;

		/// <summary>
		/// How long after a city stopped the server waits to note it on its anchor, so the game that ran it has unloaded
		/// it and writes nothing more to it, in seconds
		/// </summary>
		private const float NoteAfter = 4f;

		/// <summary>
		/// How near a field's spot a crop has to stand to be on it, by the field's spacing
		/// </summary>
		private const float CropReach = 0.5f;

		/// <summary>
		/// What the server changes on an object as its city runs again
		/// </summary>
		[System.Flags]
		private enum Kind
		{
			None = 0,
			Cooking = 1,
			Fire = 2,
			Crop = 4
		}

		/// <summary>
		/// On the server, the anchors of the cities a player reached at the last look, the cities that stopped and are
		/// still to be noted on their anchors with when, and each prefab's kind, worked out the first time it's met
		/// </summary>
		private static readonly HashSet<ZDOID> running = new HashSet<ZDOID>();
		private static readonly Dictionary<ZDOID, long> stopped = new Dictionary<ZDOID, long>();
		private static readonly Dictionary<int, Kind> kinds = new Dictionary<int, Kind>();

		/// <summary>
		/// Checks whether a city gone from some time to another is caught up as it runs again
		/// </summary>
		/// <param name="from">When it stopped, in ticks</param>
		/// <param name="now">The time, in ticks</param>
		/// <returns>True when it was gone CatchUpAfter or longer</returns>
		internal static bool Due(long from, long now)
		{
			return(from > 0L && now - from >= NetTime.Ticks(CatchUpAfter));
		}

		/// <summary>
		/// Checks whether a viking that loads is still within FreshFor of its city being caught up
		/// </summary>
		/// <param name="at">When the city was caught up, in ticks</param>
		/// <param name="now">The time, in ticks</param>
		/// <returns>True when it is</returns>
		internal static bool Fresh(long at, long now)
		{
			return(at > 0L && now >= at && now - at <= NetTime.Ticks(FreshFor));
		}

		/// <summary>
		/// Moves a time an object last ran at on by how long its city was gone, never past now - leaving a time of 0 or
		/// less, which the game reads as unset
		/// </summary>
		/// <param name="stamp">The time, in ticks</param>
		/// <param name="gone">How long the city was gone, in ticks</param>
		/// <param name="now">The time now, in ticks</param>
		/// <returns>The time</returns>
		internal static long Shifted(long stamp, long gone, long now)
		{
			if (stamp <= 0L)
			{
				return(stamp);
			}
			return(System.Math.Min(now, stamp + gone));
		}

		/// <summary>
		/// Forgets the cities running and stopped, as the world is left
		/// </summary>
		internal static void Forget()
		{
			running.Clear();
			stopped.Clear();
		}

		/// <summary>
		/// On the server, notes the cities that stopped since the last look and catches up those that run again - before
		/// the areas they're in are handed out, so none of their objects is sent with what it had - and notes on their
		/// anchors the cities stopped long enough for their games to have unloaded them
		/// </summary>
		/// <param name="reached">The anchors of the cities any player reaches</param>
		internal static void Update(HashSet<ZDOID> reached)
		{
			if (ZDOMan.instance == null || ZNet.instance == null)
			{
				return;
			}
			long now = NetTime.Now();
			foreach (ZDOID id in running)
			{
				if (!reached.Contains(id))
				{
					stopped[id] = now;
				}
			}
			foreach (ZDOID id in reached)
			{
				if (!running.Contains(id))
				{
					Resume(id, now);
				}
			}
			running.Clear();
			running.UnionWith(reached);
			NoteStopped(now);
		}

		/// <summary>
		/// Notes on their anchors when the cities stopped once NoteAfter has passed, while no player's game has the anchor
		/// loaded
		/// </summary>
		/// <param name="now">The time, in ticks</param>
		private static void NoteStopped(long now)
		{
			List<ZDOID> noted = new List<ZDOID>();
			foreach (KeyValuePair<ZDOID, long> city in stopped)
			{
				if (now - city.Value < NetTime.Ticks(NoteAfter))
				{
					continue;
				}
				ZDO anchor = ZDOMan.instance.GetZDO(city.Key);
				if (anchor == null)
				{
					noted.Add(city.Key);
					continue;
				}
				if (!Free(anchor))
				{
					continue;
				}
				anchor.Set(StoppedAtKey, city.Value);
				noted.Add(city.Key);
			}
			foreach (ZDOID id in noted)
			{
				stopped.Remove(id);
			}
		}

		/// <summary>
		/// Starts a city running again - catching it up when it was gone CatchUpAfter or longer, by when it stopped as
		/// noted here or on its anchor - and clears when it stopped from its anchor
		/// </summary>
		/// <param name="id">Its anchor</param>
		/// <param name="now">The time, in ticks</param>
		private static void Resume(ZDOID id, long now)
		{
			ZDO anchor = ZDOMan.instance.GetZDO(id);
			if (anchor == null)
			{
				stopped.Remove(id);
				return;
			}
			if (!stopped.TryGetValue(id, out long from))
			{
				from = anchor.GetLong(StoppedAtKey, 0L);
			}
			stopped.Remove(id);
			if (anchor.GetLong(StoppedAtKey, 0L) != 0L && Free(anchor))
			{
				anchor.Set(StoppedAtKey, 0L);
			}
			if (Due(from, now))
			{
				CatchUp(anchor, from, now);
			}
		}

		/// <summary>
		/// Catches up a city gone since a time - moving the times its cooking stations, ovens and fires last ran at on by
		/// how long it was gone, marking its vikings to start where their schedule has them, and moving its fields'
		/// rotation on when the day's quarter was left unfinished (see CatchUpFields) - for every object within its
		/// circle or at its farm in the Meadows no player's game has loaded, writing it to the log
		/// </summary>
		/// <param name="anchor">Its anchor</param>
		/// <param name="from">When it stopped, in ticks</param>
		/// <param name="now">The time, in ticks</param>
		private static void CatchUp(ZDO anchor, long from, long now)
		{
			Vector3 middle = anchor.GetPosition();
			float reach = CitySize.Of(anchor).Site;
			float zoneSize = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_zoneSize : ZoneSystem.c_ZoneSize);
			List<ZDO> objects = new List<ZDO>();
			HashSet<ZoneSystem.SectorIndex> visited = new HashSet<ZoneSystem.SectorIndex>();
			foreach (Vector2s zone in AreaCircles.ZonesTouching(middle, reach, zoneSize))
			{
				ZDOMan.instance.FindObjects(zone, objects, visited);
			}
			// Its farm in the Meadows stops and runs with it, and a viking left there starts back in the city
			Vector3 farm = CityOutpost.SiteOf(anchor);
			if (farm != Vector3.zero)
			{
				foreach (Vector2s zone in AreaCircles.ZonesTouching(farm, CityOutpost.Reach, zoneSize))
				{
					ZDOMan.instance.FindObjects(zone, objects, visited);
				}
			}
			long gone = now - from;
			int vikings = 0;
			int cooking = 0;
			int fires = 0;
			int loaded = 0;
			List<Vector3> crops = new List<Vector3>();
			foreach (ZDO zdo in objects)
			{
				Vector3 position = zdo.GetPosition();
				if (Utils.DistanceXZ(position, middle) > reach && !CityOutpost.IsAt(farm, position))
				{
					continue;
				}
				int prefab = zdo.GetPrefab();
				bool viking = VikingCore.IsPlayerLikePrefab(prefab);
				Kind kind = (viking ? Kind.None : KindOf(prefab));
				if (!viking && kind == Kind.None)
				{
					continue;
				}
				// Crops are only counted, so those a player at the farm has loaded count too
				if ((kind & Kind.Crop) != 0)
				{
					crops.Add(position);
				}
				if (!Free(zdo))
				{
					loaded++;
					continue;
				}
				if (viking)
				{
					zdo.Set(VikingAtKey, now);
					zdo.Set(VikingFromKey, from);
					vikings++;
				}
				if ((kind & Kind.Cooking) != 0 && Shift(zdo, ZDOVars.s_startTime, gone, now))
				{
					cooking++;
				}
				if ((kind & Kind.Fire) != 0 && Shift(zdo, ZDOVars.s_lastTime, gone, now))
				{
					fires++;
				}
			}
			string fields = CatchUpFields(anchor, from, now, crops);
			Plugin.Log.LogInfo("City catch-up: the city at " + Coords.Of(middle) + " runs again after " + (gone / (double)System.TimeSpan.TicksPerSecond / CityBrewing.DayLength * 24.0).ToString("F1") + " game hours with no player near - " + vikings + " vikings start where their schedule has them, " + cooking + " cooking stations and ovens and " + fires + " fires were paused, " + loaded + " of its objects were already loaded and left as they are, and " + fields);
		}

		/// <summary>
		/// Moves a time an object last ran at on by how long its city was gone (see Shifted)
		/// </summary>
		/// <param name="zdo">The object</param>
		/// <param name="key">The time's key</param>
		/// <param name="gone">How long its city was gone, in ticks</param>
		/// <param name="now">The time, in ticks</param>
		/// <returns>True when it had a time, now moved on</returns>
		private static bool Shift(ZDO zdo, int key, long gone, long now)
		{
			long stamp = zdo.GetLong(key, 0L);
			long shifted = Shifted(stamp, gone, now);
			if (shifted == stamp)
			{
				return(stamp > 0L);
			}
			zdo.Set(key, shifted);
			return(true);
		}

		/// <summary>
		/// Moves a city's fields' rotation on with the days it was gone when the quarter ready the day it stopped has a
		/// spot with no crop on it, part harvested or planted (see CityFields.CaughtUpPlantedDay)
		/// </summary>
		/// <param name="anchor">Its anchor</param>
		/// <param name="from">When it stopped, in ticks</param>
		/// <param name="now">The time, in ticks</param>
		/// <param name="crops">Where the crops within its circle stand, growing or grown</param>
		/// <returns>What was done, for the log</returns>
		private static string CatchUpFields(ZDO anchor, long from, long now, List<Vector3> crops)
		{
			int planted = anchor.GetInt(CityFields.PlantedDayKey, -1);
			List<CityFarms.FieldRecord> fields = CityFarms.ReadFields(anchor.GetByteArray(CityFarms.FieldsKey));
			if (planted < 0 || fields.Count == 0 || EnvMan.instance == null)
			{
				return("it has no fields planted yet");
			}
			int leftDay = EnvMan.instance.GetDay(from / (double)System.TimeSpan.TicksPerSecond);
			int today = EnvMan.instance.GetDay(now / (double)System.TimeSpan.TicksPerSecond);
			int ready = CityFields.ReadyQuarter(leftDay, planted);
			if (leftDay == today)
			{
				return("its fields' quarter " + ready + " is still today's");
			}
			int empty = 0;
			foreach (CityFarms.FieldRecord field in fields)
			{
				empty += CityFields.EmptySpots(CityFields.SpotsIn(field, ready), crops, field.Spacing * CropReach);
			}
			int caught = CityFields.CaughtUpPlantedDay(planted, leftDay, today, empty > 0);
			if (caught == planted)
			{
				return("its fields' quarter " + ready + " was left " + ((empty > 0) ? "with " + empty + " empty spots, today's quarter again" : "finished") + ", so the rotation goes on to quarter " + CityFields.ReadyQuarter(today, planted));
			}
			if (!Free(anchor))
			{
				return("its fields' quarter " + ready + " was left with " + empty + " empty spots, but its anchor is loaded, so the rotation goes on to quarter " + CityFields.ReadyQuarter(today, planted));
			}
			anchor.Set(CityFields.PlantedDayKey, caught);
			return("its fields' quarter " + ready + " was left with " + empty + " empty spots, so the Farmers come back to it today, the rotation moved on " + (caught - planted) + " days");
		}

		/// <summary>
		/// Checks whether no player's game has an object loaded - it has no owner, or isn't in its owner's area (see
		/// ZDOMan.IsInPeerActiveArea, which takes in the ward areas each player reaches), so no one writes to it while the
		/// server does
		/// </summary>
		/// <param name="zdo">The object</param>
		/// <returns>True when none has</returns>
		private static bool Free(ZDO zdo)
		{
			return(!zdo.HasOwner() || !ZDOMan.instance.IsInPeerActiveArea(zdo.GetPosition(), zdo.GetOwner()));
		}

		/// <summary>
		/// Works out what the server changes on an object of a prefab as its city runs again, once for each prefab - a
		/// cooking station or oven, a fire, or a crop, growing or grown
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>Its kind</returns>
		private static Kind KindOf(int prefab)
		{
			if (kinds.TryGetValue(prefab, out Kind kind))
			{
				return(kind);
			}
			kind = Kind.None;
			if (ZNetScene.instance == null)
			{
				return(kind);
			}
			GameObject found = ZNetScene.instance.GetPrefab(prefab);
			if (found != null)
			{
				if (found.GetComponent<CookingStation>() != null)
				{
					kind |= Kind.Cooking;
				}
				if (found.GetComponent<Fireplace>() != null)
				{
					kind |= Kind.Fire;
				}
				if (found.GetComponent<Plant>() != null || found.GetComponent<Pickable>() != null)
				{
					kind |= Kind.Crop;
				}
			}
			kinds[prefab] = kind;
			return(kind);
		}
	}
}
