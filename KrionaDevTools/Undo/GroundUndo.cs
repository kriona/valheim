using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// What one zz_levelground run changed, noted as it goes so zz_undo can put it back (see UndoHistory) - the
	/// ground points it moved and painted, with what they were before, the objects it took away, as their network data
	/// just before they went, and the stone floors it laid
	/// </summary>
	/// <remarks>
	/// Only the ground points the leveling changed are put back, so ground changed elsewhere in the same zone since is
	/// kept. The objects are built back from their network data the way a hammer removal is undone, as new network
	/// objects, which works on a dedicated server like any piece placed. Nothing is taken from the player or dropped,
	/// since the leveling took everything away dropping nothing and laid its floors for free
	/// </remarks>
	internal class GroundUndo
	{
		/// <summary>
		/// The ground points of one zone's terrain compiler the leveling changed, each with what it was before
		/// </summary>
		private class ZoneGround
		{
			public List<int> Heights = new List<int>();
			public List<float> LevelDeltas = new List<float>();
			public List<float> SmoothDeltas = new List<float>();
			public List<bool> ModifiedHeights = new List<bool>();
			public List<int> Paints = new List<int>();
			public List<Color> PaintMasks = new List<Color>();
			public List<bool> ModifiedPaints = new List<bool>();
		}

		/// <summary>
		/// An object the leveling took away - its prefab, where it stood and its network data as it was just before it
		/// went
		/// </summary>
		private class Removed
		{
			public int Prefab;
			public Vector3 Position;
			public byte[] Data;
		}

		/// <summary>
		/// The area that was leveled - its middle, at the height it was leveled to, how far out it reaches in meters,
		/// whether it's a circle rather than a square, and whether it was covered with stone floors - to level it again on
		/// a redo
		/// </summary>
		public Vector3 Center;
		public int Reach;
		public bool Circle;
		public bool Floor;

		/// <summary>
		/// The ground changed, by the network object of each zone's terrain compiler
		/// </summary>
		private readonly Dictionary<ZDOID, ZoneGround> ground = new Dictionary<ZDOID, ZoneGround>();

		/// <summary>
		/// The objects taken away, and the network objects of the stone floors laid
		/// </summary>
		private readonly List<Removed> removed = new List<Removed>();
		private readonly List<ZDOID> floors = new List<ZDOID>();

		/// <summary>
		/// Makes a record for an area about to be leveled
		/// </summary>
		/// <param name="center">The area's middle, at the height it's leveled to</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		/// <param name="floor">Whether it's covered with stone floors</param>
		public GroundUndo(Vector3 center, int reach, bool circle, bool floor)
		{
			Center = center;
			Reach = reach;
			Circle = circle;
			Floor = floor;
		}

		/// <summary>
		/// Gets the record of a zone's ground, making it the first time
		/// </summary>
		/// <param name="terrain">The zone's terrain compiler</param>
		/// <returns>The record</returns>
		private ZoneGround Zone(TerrainComp terrain)
		{
			ZDOID id = terrain.m_nview.GetZDO().m_uid;
			if (!ground.TryGetValue(id, out ZoneGround zone))
			{
				zone = new ZoneGround();
				ground[id] = zone;
			}
			return(zone);
		}

		/// <summary>
		/// Notes a ground point's height as it is, just before the leveling moves it
		/// </summary>
		/// <param name="terrain">The zone's terrain compiler</param>
		/// <param name="index">The point's index in the compiler's arrays</param>
		public void NoteHeight(TerrainComp terrain, int index)
		{
			ZoneGround zone = Zone(terrain);
			zone.Heights.Add(index);
			zone.LevelDeltas.Add(terrain.m_levelDelta[index]);
			zone.SmoothDeltas.Add(terrain.m_smoothDelta[index]);
			zone.ModifiedHeights.Add(terrain.m_modifiedHeight[index]);
		}

		/// <summary>
		/// Notes a ground point's paint as it is, just before the leveling paints it
		/// </summary>
		/// <param name="terrain">The zone's terrain compiler</param>
		/// <param name="index">The point's index in the compiler's arrays</param>
		public void NotePaint(TerrainComp terrain, int index)
		{
			ZoneGround zone = Zone(terrain);
			zone.Paints.Add(index);
			zone.PaintMasks.Add(terrain.m_paintMask[index]);
			zone.ModifiedPaints.Add(terrain.m_modifiedPaint[index]);
		}

		/// <summary>
		/// Notes an object as it is, just before the leveling takes it away
		/// </summary>
		/// <param name="view">The object's network view, owned by this client</param>
		public void NoteRemoved(ZNetView view)
		{
			ZDO zdo = view.GetZDO();
			ZPackage data = new ZPackage();
			zdo.Serialize(data);
			removed.Add(new Removed { Prefab = zdo.GetPrefab(), Position = zdo.GetPosition(), Data = data.GetArray() });
		}

		/// <summary>
		/// Notes a stone floor the leveling laid
		/// </summary>
		/// <param name="view">The floor's network view</param>
		public void NoteFloor(ZNetView view)
		{
			if (view != null && view.IsValid())
			{
				floors.Add(view.GetZDO().m_uid);
			}
		}

		/// <summary>
		/// Puts back what the leveling changed - taking up the floors it laid that still stand, putting the ground back
		/// as it was and building back what it took away - once every zone it changed is loaded
		/// </summary>
		/// <param name="tooFar">Set when a zone it changed isn't loaded, so nothing was put back</param>
		/// <returns>What it did, or why it couldn't</returns>
		public string Restore(out bool tooFar)
		{
			tooFar = false;
			List<KeyValuePair<TerrainComp, ZoneGround>> zones = new List<KeyValuePair<TerrainComp, ZoneGround>>();
			foreach (KeyValuePair<ZDOID, ZoneGround> entry in ground)
			{
				GameObject compiler = ZNetScene.instance.FindInstance(entry.Key);
				TerrainComp terrain = ((compiler != null) ? compiler.GetComponent<TerrainComp>() : null);
				if (terrain == null || !terrain.m_initialized)
				{
					if (ZDOMan.instance.GetZDO(entry.Key) != null)
					{
						tooFar = true;
						return("The ground leveled at " + Coords.Of(Center) + " is too far away to put back - come nearer");
					}
					continue;
				}
				zones.Add(new KeyValuePair<TerrainComp, ZoneGround>(terrain, entry.Value));
			}
			int tornUp = 0;
			foreach (ZDOID id in floors)
			{
				GameObject floor = ZNetScene.instance.FindInstance(id);
				if (floor != null)
				{
					floor.GetComponent<ZNetView>().ClaimOwnership();
					ZNetScene.instance.Destroy(floor);
					tornUp++;
				}
			}
			int points = 0;
			foreach (KeyValuePair<TerrainComp, ZoneGround> zone in zones)
			{
				points += PutBack(zone.Key, zone.Value);
			}
			if (ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(Center, Reach * 1.5f);
			}
			foreach (Removed thing in removed)
			{
				if (ZNetScene.instance.GetPrefab(thing.Prefab) == null)
				{
					continue;
				}
				ZDO zdo = ZDOMan.instance.CreateNewZDO(thing.Position, thing.Prefab);
				zdo.Deserialize(new ZPackage(thing.Data));
				// A client sends the server only the objects whose data has changed since it last did
				zdo.IncreaseDataRevision();
				ZNetScene.instance.CreateObject(zdo);
			}
			return("Put back the ground leveled at " + Coords.Of(Center) + " - " + points + " ground points, " + removed.Count + " objects built back" + (Floor ? ", " + tornUp + " stone floors taken up" : ""));
		}

		/// <summary>
		/// Puts one zone's ground points back as they were before the leveling, last changed first, and saves the zone's
		/// ground for everyone
		/// </summary>
		/// <param name="terrain">The zone's terrain compiler</param>
		/// <param name="zone">What its points were</param>
		/// <returns>How many points it put back</returns>
		private static int PutBack(TerrainComp terrain, ZoneGround zone)
		{
			terrain.m_nview.ClaimOwnership();
			for (int i = zone.Heights.Count - 1; i >= 0; i--)
			{
				int index = zone.Heights[i];
				terrain.m_levelDelta[index] = zone.LevelDeltas[i];
				terrain.m_smoothDelta[index] = zone.SmoothDeltas[i];
				terrain.m_modifiedHeight[index] = zone.ModifiedHeights[i];
			}
			for (int i = zone.Paints.Count - 1; i >= 0; i--)
			{
				int index = zone.Paints[i];
				terrain.m_paintMask[index] = zone.PaintMasks[i];
				terrain.m_modifiedPaint[index] = zone.ModifiedPaints[i];
			}
			terrain.Save();
			terrain.m_hmap.Poke(0, false);
			return(zone.Heights.Count);
		}
	}
}
