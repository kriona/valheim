using System.Collections.Generic;
using System.IO;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The designs a city is built from, read from its kind's folder in Blueprints\Cities (see VillageBlueprints and
	/// CityKind.Folder) and sorted by what they are by their file names - the plaza, the gate, the tower, the wall piece,
	/// the wall piece with stairs up to the walkway, the farmhouse and the apiary, and every other design one of the
	/// city's buildings, the taverns and barracks among them. With more than one of the same kind, like Gate and Gate2,
	/// each city is built from one of them (see CityPicks). A building with no design yet is left out of the city until
	/// there is one. A design marks where the ground meets it with a layer of 2x2 wood floors at
	/// its lowest, the ground to paint dirt with 1x1 wood floors in that layer, and the ground to pave with those with a
	/// 1x1 grausten floor right under them, none of which is built (see TakeGroundMarkers)
	/// </summary>
	internal class CityDesigns
	{
		/// <summary>
		/// The file names of the designs that aren't buildings, and the starts of the taverns' and barracks' names
		/// </summary>
		internal const string PlazaName = "Plaza";
		internal const string GateName = "Gate";
		internal const string TowerName = "Tower";
		internal const string WallName = "Wall_Segment";
		internal const string StairsName = "Wall_Stairs";
		internal const string FarmhouseName = "Farmhouse";
		internal const string ApiaryName = "Apiary";
		internal const string TavernName = "Tavern";
		internal const string BarracksName = "Barracks";

		/// <summary>
		/// How many taverns a city has, built from the one tavern design when there's only one
		/// </summary>
		internal const int Taverns = 2;

		/// <summary>
		/// The floor a design marks its ground with - the lowest layer of them, wherever its other pieces reach, like the
		/// poles and stone walls sunk below the ground of the walls, gate and tower
		/// </summary>
		internal const string GroundMarker = "wood_floor";

		/// <summary>
		/// The floor a design marks a square of ground to paint dirt with - one in the layer of ground markers, the same
		/// floor higher up being built as it is
		/// </summary>
		internal const string DirtMarker = "wood_floor_1x1";

		/// <summary>
		/// The floor that, right under a dirt marker, makes it mark a square of ground to pave instead - one anywhere else
		/// being built as it is
		/// </summary>
		internal const string PavedMarker = "Piece_grausten_floor_1x1";

		/// <summary>
		/// How far from a dirt marker's spot, seen from above, the floor under it can be, and how far below it, in meters
		/// </summary>
		private const float PavedAcross = 0.25f;
		private const float PavedBelow = 1f;

		/// <summary>
		/// How far from a ground marker's spot, along each of its sides, a 1x1 grausten floor's spot can be and still
		/// reach under it, in meters - the 2x2 floor's half and the 1x1's half, less a little so one only touching its
		/// edge doesn't count
		/// </summary>
		private const float MarkerOverlap = 1.45f;

		/// <summary>
		/// How far apart in height the floors of the marking layer can lie, in meters
		/// </summary>
		private const float MarkerLayer = 0.05f;

		/// <summary>
		/// Where a Dvergr pole lantern's pole meets what it stands on, from the prefab's position in its own frame - 3
		/// meters below it and a little to the side, in meters
		/// </summary>
		internal static readonly Vector3 PoleLanternFoot = new Vector3(-0.2f, -3f, 0f);

		/// <summary>
		/// The stone fence a Dvergr pole lantern can stand on as on the ground, how high its top is above its position, and
		/// half its length and thickness, along its own x and z, in meters
		/// </summary>
		internal const string StoneFence = "stone_fence";
		internal const float StoneFenceTop = 1f;
		private const float StoneFenceHalfLength = 1f;
		private const float StoneFenceHalfThickness = 0.5f;

		/// <summary>
		/// How far past a stone fence's sides, seen from above, a lantern's foot still stands on it, how far a lantern's
		/// foot can be from the ground or a fence's top and still be stood on it, and how far into it the foot is sunk so
		/// it touches, in meters
		/// </summary>
		private const float StandAcross = 0.15f;
		internal const float StandReach = 1f;
		internal const float StandSink = 0.02f;

		public VillageBlueprints.Design Plaza;
		public VillageBlueprints.Design Gate;
		public VillageBlueprints.Design Tower;
		public VillageBlueprints.Design Wall;
		public VillageBlueprints.Design Stairs;
		public VillageBlueprints.Design Farmhouse;
		public VillageBlueprints.Design Apiary;
		public List<VillageBlueprints.Design> Buildings = new List<VillageBlueprints.Design>();

		/// <summary>
		/// How the wall piece, gate, tower and wall piece with stairs meet the walls' line (see CityParts) - StairsPiece
		/// null when there's no stairs design, and the walls are built without stairs
		/// </summary>
		public CityWalls.Piece WallPiece;
		public CityWalls.Piece GatePiece;
		public CityWalls.Piece TowerPiece;
		public CityWalls.Piece StairsPiece;

		/// <summary>
		/// What's missing for a city to be built, or null when nothing is
		/// </summary>
		public string Missing;

		/// <summary>
		/// Every usable design of each kind of city, by its Id, ready to build from (see Prepare)
		/// </summary>
		private static readonly List<VillageBlueprints.Design>[] pools = new List<VillageBlueprints.Design>[CityKind.All.Length];

		/// <summary>
		/// The designs of the cities asked for, by the kind of city and its picks (see CityPicks)
		/// </summary>
		private static readonly Dictionary<(CityKind, string), CityDesigns> read = new Dictionary<(CityKind, string), CityDesigns>();

		/// <summary>
		/// Gets every usable design a kind of city can be built from, reading them the first time once the game has its
		/// prefabs
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <returns>The designs, or null before the game has its prefabs</returns>
		private static List<VillageBlueprints.Design> PoolOf(CityKind city)
		{
			List<VillageBlueprints.Design> pool = pools[city.Id];
			if (pool != null || ZNetScene.instance == null)
			{
				return(pool);
			}
			StepTimer timer = new StepTimer();
			List<VillageBlueprints.Design> all = Of(city, VillageBlueprints.All(VillageBlueprints.CitiesFolder));
			timer.Lap("reading the blueprints");
			List<string> errors = new List<string>();
			pool = Prepare(all, errors);
			foreach (VillageBlueprints.Design design in WithoutPlace(pool, IsDoor))
			{
				pool.Remove(design);
				errors.Add("the design " + NameOf(design) + " can't stand in the walls the way " + CityPicks.KindOf(NameOf(design)) + " does, so no city is built with it");
			}
			pools[city.Id] = pool;
			timer.Lap("measuring them");
			Plugin.Log.LogInfo("City timing: the " + all.Count + " " + city.Name + " designs took " + timer.Describe());
			foreach (string error in errors)
			{
				Plugin.Log.LogError("City: " + error);
			}
			return(pool);
		}

		/// <summary>
		/// Gets the designs a city is built from, measuring them the first time once the game has its prefabs
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="picks">The city's picks, as they're kept on its anchor (see CityAnchor.DesignsKey), or "" for the
		/// first design of each kind</param>
		/// <returns>The designs, or null before the game has its prefabs</returns>
		public static CityDesigns Get(CityKind city, string picks = "")
		{
			if (read.TryGetValue((city, picks), out CityDesigns loaded))
			{
				return(loaded);
			}
			List<VillageBlueprints.Design> pool = PoolOf(city);
			if (pool == null)
			{
				return(null);
			}
			loaded = Read(Picked(pool, picks));
			read[(city, picks)] = loaded;
			if (loaded.Missing != null)
			{
				Plugin.Log.LogWarning("The " + city.Folder + "' cities can't be built: " + loaded.Missing);
			}
			return(loaded);
		}

		/// <summary>
		/// Picks the designs a new city is built from (see CityPicks)
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="seed">The city's seed</param>
		/// <returns>The picks, as they're kept on its anchor, or "" before the game has its prefabs</returns>
		public static string Pick(CityKind city, int seed)
		{
			List<VillageBlueprints.Design> pool = PoolOf(city);
			return((pool != null) ? CityPicks.Write(PickFrom(pool, seed)) : "");
		}

		/// <summary>
		/// Picks the designs a new city is built from, noting the footprint of each added building (see CityPicks)
		/// </summary>
		/// <param name="pool">The designs there are</param>
		/// <param name="seed">The city's seed</param>
		/// <returns>The picks</returns>
		internal static List<string> PickFrom(List<VillageBlueprints.Design> pool, int seed)
		{
			List<VillageBlueprints.Design> kept = pool.FindAll((VillageBlueprints.Design design) => !design.TakenOut);
			return(CityPicks.Pick(kept.ConvertAll(IdOf), seed).ConvertAll((string id) =>
			{
				VillageBlueprints.Design design = kept.Find((VillageBlueprints.Design candidate) => IdOf(candidate) == id);
				return((design.AddedFrom != null && IsBuilding(NameOf(design))) ? CityPicks.WithFootprint(design) : id);
			}));
		}

		/// <summary>
		/// Takes the largest added building out of a new city's picks (see CityPicks.TakeLargest)
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="picks">The picks, as they're kept, changed to those left</param>
		/// <returns>The name of the building taken out, or null when none is an added one</returns>
		public static string TakeLargest(CityKind city, ref string picks)
		{
			List<VillageBlueprints.Design> pool = PoolOf(city);
			if (pool == null)
			{
				return(null);
			}
			List<string> left = CityPicks.Read(picks);
			string taken = CityPicks.TakeLargest(left, pool.ConvertAll(IdOf));
			picks = CityPicks.Write(left);
			return((taken != null) ? CityPicks.NameIn(taken) : null);
		}

		/// <summary>
		/// Lists the designs a city's picks name
		/// </summary>
		/// <param name="pool">The designs there are</param>
		/// <param name="picks">The picks, as they're kept, or "" for the first design of each kind</param>
		/// <returns>The designs, in the picks' order, with a stand-in for each added building that's gone (see
		/// CityPicks.StandIn)</returns>
		internal static List<VillageBlueprints.Design> Picked(List<VillageBlueprints.Design> pool, string picks)
		{
			List<string> picked = ((picks.Length > 0) ? CityPicks.Found(CityPicks.Read(picks), pool.ConvertAll(IdOf)) : CityPicks.First(pool.FindAll((VillageBlueprints.Design design) => !design.TakenOut).ConvertAll(IdOf)));
			return(picked.ConvertAll((string pick) => pool.Find((VillageBlueprints.Design design) => IdOf(design) == pick) ?? CityPicks.StandIn(pick)));
		}

		/// <summary>
		/// Gets what a city's picks call a design
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>Its ID, or its name when it has none</returns>
		internal static string IdOf(VillageBlueprints.Design design)
		{
			return(design.Id ?? NameOf(design));
		}

		/// <summary>
		/// Checks whether a design is one of the city's buildings, rather than its plaza, a part of its walls or its farms
		/// </summary>
		/// <param name="name">The design's file name, without its extension</param>
		/// <returns>True when it is</returns>
		internal static bool IsBuilding(string name)
		{
			return(!System.Array.Exists(new[] { PlazaName, GateName, TowerName, WallName, StairsName, FarmhouseName, ApiaryName }, (string other) => Is(name, other)));
		}

		/// <summary>
		/// Forgets the designs, so they're read again (see VillageBlueprints.Forget)
		/// </summary>
		public static void Forget()
		{
			System.Array.Clear(pools, 0, pools.Length);
			read.Clear();
		}

		/// <summary>
		/// Gets the name a design goes by, its file's without the extension
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>The name</returns>
		internal static string NameOf(VillageBlueprints.Design design)
		{
			return((design.File != null) ? Path.GetFileNameWithoutExtension(design.File) : design.Name);
		}

		/// <summary>
		/// Readies a kind of city's designs to build from - takes out their ground markers and stands their lanterns -
		/// leaving out those that aren't usable
		/// </summary>
		/// <param name="all">The designs (see Of), their pieces found in the game</param>
		/// <param name="errors">What's wrong in them, a line for each mistake added (see PavingErrors and
		/// ChestSigns.Errors)</param>
		/// <returns>The usable ones</returns>
		private static List<VillageBlueprints.Design> Prepare(List<VillageBlueprints.Design> all, List<string> errors)
		{
			List<VillageBlueprints.Design> usable = all.FindAll((VillageBlueprints.Design design) => design.Usable);
			foreach (VillageBlueprints.Design design in usable)
			{
				errors.AddRange(PavingErrors(design));
				errors.AddRange(ChestSigns.Errors(design));
				TakeGroundMarkers(design);
				StandLanterns(design);
			}
			return(usable);
		}

		/// <summary>
		/// Lists the wall pieces, gates, towers and stairs that can't be measured (see CityParts) while another design of
		/// their kind can, which a city would be left without walls by picking
		/// </summary>
		/// <param name="pool">The designs, their ground markers taken out</param>
		/// <param name="isDoor">Checks whether a design's piece is a door</param>
		/// <returns>The designs</returns>
		internal static List<VillageBlueprints.Design> WithoutPlace(List<VillageBlueprints.Design> pool, System.Predicate<VillageBlueprints.Part> isDoor)
		{
			return(pool.FindAll((VillageBlueprints.Design design) =>
			{
				string kind = CityPicks.KindOf(NameOf(design));
				return(!Measures(design, kind, isDoor) && pool.Exists((VillageBlueprints.Design other) => CityPicks.KindOf(NameOf(other)) == kind && Measures(other, kind, isDoor)));
			}));
		}

		/// <summary>
		/// Checks whether a design can be measured the way its kind stands in the walls
		/// </summary>
		/// <param name="design">The design, its ground markers taken out</param>
		/// <param name="kind">Its kind (see CityPicks.KindOf)</param>
		/// <param name="isDoor">Checks whether a design's piece is a door</param>
		/// <returns>True when it can, or when its kind isn't part of the walls</returns>
		internal static bool Measures(VillageBlueprints.Design design, string kind, System.Predicate<VillageBlueprints.Part> isDoor)
		{
			switch (kind)
			{
				case WallName:
				{
					return(CityParts.MeasureWall(design.Parts, out CityWalls.Piece _));
				}
				case GateName:
				{
					return(CityParts.MeasureGate(design.Parts, isDoor, out CityWalls.Piece _));
				}
				case TowerName:
				{
					return(CityParts.MeasureTower(design.Parts, out CityWalls.Piece _));
				}
				case StairsName:
				{
					return(CityParts.MeasureStairs(design.Parts, out CityWalls.Piece _));
				}
				default:
				{
					return(true);
				}
			}
		}

		/// <summary>
		/// Picks out the designs in a kind of city's folder
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="all">Every design in Blueprints\Cities</param>
		/// <returns>Its designs</returns>
		internal static List<VillageBlueprints.Design> Of(CityKind city, List<VillageBlueprints.Design> all)
		{
			return(all.FindAll((VillageBlueprints.Design design) => string.Equals(design.City, city.Folder, System.StringComparison.OrdinalIgnoreCase)));
		}

		/// <summary>
		/// Sorts a city's designs by what they are and measures the wall piece, gate and tower
		/// </summary>
		/// <param name="picked">The designs the city is built from (see Picked)</param>
		/// <returns>The designs</returns>
		private static CityDesigns Read(List<VillageBlueprints.Design> picked)
		{
			CityDesigns designs = new CityDesigns();
			foreach (VillageBlueprints.Design design in picked)
			{
				string name = NameOf(design);
				if (Is(name, PlazaName))
				{
					designs.Plaza = design;
				}
				else if (Is(name, GateName))
				{
					designs.Gate = design;
				}
				else if (Is(name, TowerName))
				{
					designs.Tower = design;
				}
				else if (Is(name, WallName))
				{
					designs.Wall = design;
				}
				else if (Is(name, StairsName))
				{
					designs.Stairs = design;
				}
				else if (Is(name, FarmhouseName))
				{
					designs.Farmhouse = design;
				}
				else if (Is(name, ApiaryName))
				{
					designs.Apiary = design;
				}
				else
				{
					designs.Buildings.Add(design);
				}
			}
			List<string> missing = new List<string>();
			if (designs.Plaza == null)
			{
				missing.Add("no " + PlazaName + " design");
			}
			if (designs.Wall == null || !CityParts.MeasureWall(designs.Wall.Parts, out designs.WallPiece))
			{
				missing.Add("no " + WallName + " design with a double wall of " + CityParts.WallStone);
			}
			if (designs.Gate == null || !CityParts.MeasureGate(designs.Gate.Parts, IsDoor, out designs.GatePiece))
			{
				missing.Add("no " + GateName + " design with a double wall and doors");
			}
			if (designs.Tower == null || !CityParts.MeasureTower(designs.Tower.Parts, out designs.TowerPiece))
			{
				missing.Add("no " + TowerName + " design with two double walls meeting at a corner");
			}
			if (designs.Stairs != null && !CityParts.MeasureStairs(designs.Stairs.Parts, out designs.StairsPiece))
			{
				Plugin.Log.LogWarning("The " + StairsName + " design has no double wall with stairs climbing along it, so cities are built without stairs up to their walls");
				designs.StairsPiece = null;
			}
			designs.Missing = ((missing.Count > 0) ? string.Join(", ", missing) : null);
			return(designs);
		}

		/// <summary>
		/// Takes a design's ground markers out of it - the lowest layer of its 2x2 wood floors, which marks where the
		/// ground meets it rather than being built, and the 1x1 wood floors in that layer, which mark ground to paint
		/// dirt and are kept in its DirtMarkers, or ground to pave, kept in its PavedMarkers, when a 1x1 grausten floor
		/// lies right under one, which is taken out too - and sets it on the ground at their height, noting again which
		/// of its fires stand on a floor once they're gone. A design with no 2x2 wood floors is left as it is
		/// </summary>
		/// <param name="design">The design, read, taken out only the first time</param>
		/// <returns>How many floors were taken out, of every kind</returns>
		internal static int TakeGroundMarkers(VillageBlueprints.Design design)
		{
			if (design.Parts.Count == 0 || design.GroundMarked)
			{
				return(0);
			}
			design.GroundMarked = true;
			float markers = float.MaxValue;
			foreach (VillageBlueprints.Part part in design.Parts)
			{
				if (part.Prefab == GroundMarker)
				{
					markers = Mathf.Min(markers, part.Position.y);
				}
			}
			if (markers == float.MaxValue)
			{
				return(0);
			}
			List<VillageBlueprints.Part> squares = design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == DirtMarker && Mathf.Abs(part.Position.y - markers) <= MarkerLayer);
			List<VillageBlueprints.Part> under = new List<VillageBlueprints.Part>();
			design.DirtMarkers = new List<VillageBlueprints.Part>();
			design.PavedMarkers = new List<VillageBlueprints.Part>();
			foreach (VillageBlueprints.Part square in squares)
			{
				VillageBlueprints.Part stone = design.Parts.Find((VillageBlueprints.Part part) => IsUnder(part, square));
				if (stone == null)
				{
					design.DirtMarkers.Add(square);
					continue;
				}
				design.PavedMarkers.Add(square);
				under.Add(stone);
			}
			int taken = design.Parts.RemoveAll((VillageBlueprints.Part part) => part.Prefab == GroundMarker && part.Position.y - markers <= MarkerLayer);
			taken += design.Parts.RemoveAll((VillageBlueprints.Part part) => squares.Contains(part) || under.Contains(part));
			foreach (VillageBlueprints.Part part in design.Parts)
			{
				part.Position.y -= markers;
			}
			foreach (VillageBlueprints.Part part in squares)
			{
				part.Position.y -= markers;
			}
			List<VillageBlueprints.Part> floors = design.Parts.FindAll((VillageBlueprints.Part part) => BlueprintPlan.IsFloor(part.Prefab));
			foreach (VillageBlueprints.Part part in design.Parts)
			{
				if (part.IsFire)
				{
					part.OnFloor = BlueprintPlan.OnFloor(part.Position, floors);
				}
			}
			return(taken);
		}

		/// <summary>
		/// Stands each of a design's Dvergr pole lanterns on what's under it, so it doesn't float and break for want of
		/// support or sink into the ground - the top of a stone fence its foot stands over (see FenceTopUnder), or else the
		/// ground, its foot sunk StandSink into it. A lantern whose foot is more than StandReach from both, standing on
		/// something else the design has, is left where it is
		/// </summary>
		/// <param name="design">The design, its ground markers taken out, so its ground is at 0</param>
		/// <returns>How many lanterns were moved</returns>
		internal static int StandLanterns(VillageBlueprints.Design design)
		{
			int moved = 0;
			foreach (VillageBlueprints.Part part in design.Parts)
			{
				if (part.Prefab != CityColors.PoleLanternPrefab)
				{
					continue;
				}
				Vector3 foot = part.Position + part.Rotation * PoleLanternFoot;
				float top = FenceTopUnder(design.Parts, foot);
				if (Mathf.Abs(foot.y - top) > StandReach)
				{
					continue;
				}
				float rise = top - StandSink - foot.y;
				if (Mathf.Abs(rise) > 0.001f)
				{
					part.Position.y += rise;
					moved++;
				}
			}
			return(moved);
		}

		/// <summary>
		/// Finds the height a lantern's foot stands on - the highest top of a stone fence whose top it stands over, seen
		/// from above within StandAcross of its sides, and no more than StandReach above the foot, or else the ground
		/// </summary>
		/// <param name="parts">The design's pieces</param>
		/// <param name="foot">The lantern's foot</param>
		/// <returns>The height, 0 for the ground</returns>
		internal static float FenceTopUnder(List<VillageBlueprints.Part> parts, Vector3 foot)
		{
			float best = 0f;
			foreach (VillageBlueprints.Part fence in parts)
			{
				if (fence.Prefab != StoneFence)
				{
					continue;
				}
				float top = fence.Position.y + StoneFenceTop;
				if (top <= best || top > foot.y + StandReach)
				{
					continue;
				}
				Quaternion turn = fence.Rotation;
				Vector3 local = new Quaternion(-turn.x, -turn.y, -turn.z, turn.w) * (foot - fence.Position);
				if (Mathf.Abs(local.x) <= StoneFenceHalfLength + StandAcross && Mathf.Abs(local.z) <= StoneFenceHalfThickness + StandAcross)
				{
					best = top;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether a piece is a 1x1 grausten floor right under a dirt marker - within PavedAcross of its spot seen
		/// from above, and at most PavedBelow below it
		/// </summary>
		/// <param name="part">The piece</param>
		/// <param name="square">The dirt marker</param>
		/// <returns>True when it is</returns>
		internal static bool IsUnder(VillageBlueprints.Part part, VillageBlueprints.Part square)
		{
			if (part.Prefab != PavedMarker)
			{
				return(false);
			}
			float below = square.Position.y - part.Position.y;
			Vector2 across = new Vector2(part.Position.x - square.Position.x, part.Position.z - square.Position.z);
			return(below >= 0f && below <= PavedBelow && across.magnitude <= PavedAcross);
		}

		/// <summary>
		/// Describes each 1x1 grausten floor a design has right under one of its ground markers, the lowest layer of its
		/// 2x2 wood floors - a mistake in the design, since a square of ground to pave is marked with a 1x1 wood floor over
		/// the grausten (see TakeGroundMarkers), and under a 2x2 one the grausten is built as it is, below the ground.
		/// Looked for before the ground markers are taken out
		/// </summary>
		/// <param name="design">The design, its ground markers still in it</param>
		/// <returns>A line for each, none for a design without the mistake or with its markers taken out</returns>
		internal static List<string> PavingErrors(VillageBlueprints.Design design)
		{
			List<string> errors = new List<string>();
			if (design.GroundMarked)
			{
				return(errors);
			}
			float markers = float.MaxValue;
			foreach (VillageBlueprints.Part part in design.Parts)
			{
				if (part.Prefab == GroundMarker)
				{
					markers = Mathf.Min(markers, part.Position.y);
				}
			}
			List<VillageBlueprints.Part> layer = design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == GroundMarker && part.Position.y - markers <= MarkerLayer);
			string name = ((design.File != null) ? Path.GetFileNameWithoutExtension(design.File) : design.Name);
			foreach (VillageBlueprints.Part stone in design.Parts)
			{
				if (stone.Prefab != PavedMarker)
				{
					continue;
				}
				VillageBlueprints.Part marker = layer.Find((VillageBlueprints.Part floor) => UnderMarker(stone, floor));
				if (marker != null)
				{
					errors.Add("the design " + name + " has a 1x1 grausten floor at " + Coords.Of(stone.Position, "F2") + " under the 2x2 wood floor at " + Coords.Of(marker.Position, "F2") + " that marks its ground - mark ground to pave with a 1x1 wood floor over the grausten");
				}
			}
			return(errors);
		}

		/// <summary>
		/// Checks whether a piece lies under a ground marker - below it by at most PavedBelow, and reaching under its
		/// square seen from above, measured along the marker's own sides (see MarkerOverlap)
		/// </summary>
		/// <param name="part">The piece</param>
		/// <param name="marker">The ground marker, a 2x2 wood floor</param>
		/// <returns>True when it does</returns>
		internal static bool UnderMarker(VillageBlueprints.Part part, VillageBlueprints.Part marker)
		{
			float below = marker.Position.y - part.Position.y;
			if (below < 0f || below > PavedBelow)
			{
				return(false);
			}
			// The marker's turn undone by its conjugate, which a unit quaternion's inverse is - with no turn read, it has none
			Quaternion turn = marker.Rotation;
			if (turn.x == 0f && turn.y == 0f && turn.z == 0f && turn.w == 0f)
			{
				turn = Quaternion.identity;
			}
			Quaternion undo = new Quaternion(-turn.x, -turn.y, -turn.z, turn.w);
			Vector3 local = undo * (part.Position - marker.Position);
			return(Mathf.Abs(local.x) < MarkerOverlap && Mathf.Abs(local.z) < MarkerOverlap);
		}

		/// <summary>
		/// Checks whether a design's file name is a name, or starts with it followed by an underscore or a number, like
		/// Tavern_2
		/// </summary>
		/// <param name="file">The file name, without its extension</param>
		/// <param name="name">The name</param>
		/// <returns>True when it is</returns>
		internal static bool Is(string file, string name)
		{
			if (string.Equals(file, name, System.StringComparison.OrdinalIgnoreCase))
			{
				return(true);
			}
			if (!file.StartsWith(name, System.StringComparison.OrdinalIgnoreCase) || file.Length == name.Length)
			{
				return(false);
			}
			char next = file[name.Length];
			return(next == '_' || char.IsDigit(next));
		}

		/// <summary>
		/// Checks whether a design's piece is a door
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool IsDoor(VillageBlueprints.Part part)
		{
			return(part.Resolved != null && part.Resolved.GetComponent<Door>() != null);
		}

		/// <summary>
		/// Works out what kind of building a design is to the layout, by its file name
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>Its kind</returns>
		internal static CityLayout.Kind KindOf(VillageBlueprints.Design design)
		{
			string name = Path.GetFileNameWithoutExtension(design.File);
			if (Is(name, TavernName))
			{
				return(CityLayout.Kind.Tavern);
			}
			if (Is(name, CityHomes.PlayerHouseName))
			{
				return(CityLayout.Kind.PlayerHouse);
			}
			return(Is(name, BarracksName) ? CityLayout.Kind.Barracks : CityLayout.Kind.Building);
		}

		/// <summary>
		/// Lists the buildings to lay out, each design once but for the taverns, of which there are always Taverns -
		/// the one tavern design built that many times when it's the only one
		/// </summary>
		/// <returns>The buildings, by their design's index in Buildings</returns>
		public List<KeyValuePair<int, CityLayout.Building>> ToLayOut()
		{
			List<KeyValuePair<int, CityLayout.Building>> list = new List<KeyValuePair<int, CityLayout.Building>>();
			List<int> taverns = new List<int>();
			for (int i = 0; i < Buildings.Count; i++)
			{
				CityLayout.Kind kind = KindOf(Buildings[i]);
				if (kind == CityLayout.Kind.Tavern)
				{
					taverns.Add(i);
					continue;
				}
				list.Add(new KeyValuePair<int, CityLayout.Building>(i, Building(i, kind)));
			}
			for (int i = 0; i < Taverns && taverns.Count > 0; i++)
			{
				int index = taverns[i % taverns.Count];
				list.Add(new KeyValuePair<int, CityLayout.Building>(index, Building(index, CityLayout.Kind.Tavern)));
			}
			return(list);
		}

		/// <summary>
		/// Makes the layout's building for one of the designs
		/// </summary>
		/// <param name="index">The design's index in Buildings</param>
		/// <param name="kind">What it is to the layout</param>
		/// <returns>The building</returns>
		private CityLayout.Building Building(int index, CityLayout.Kind kind)
		{
			VillageBlueprints.Design design = Buildings[index];
			return(new CityLayout.Building { Name = design.Name, Half = design.Half, Door = new Vector2(design.DoorDirection.x, design.DoorDirection.z), Hives = new Vector2(design.HiveDirection.x, design.HiveDirection.z), Kind = kind });
		}
	}
}
