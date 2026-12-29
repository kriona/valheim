using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lays out the farm outside each of a city's first FarmCount gates - a stone path running straight out from the
	/// gate's road, its farmhouse beside the path closest to the gate, its fields of onions, barley and flax, a lox pen,
	/// an apiary of beehives, WindmillCount windmills, two carts and a signpost - each placed on the free ground nearest
	/// the gate and the path, in the city's coordinates (see CityLayout)
	/// </summary>
	/// <remarks>
	/// A field is sized by its plants, rows and columns of them at its crop's spacing, and fenced with room to walk
	/// inside, with its gate on the side toward the path. Nothing is placed on the moat's side of where the farm
	/// starts, or on the other farm.
	///
	/// A windmill grinds slower the more of the directions the game looks in from its hub are sheltered within
	/// ShelterReach (see Windmill.GetPowerOutput), so each is weighed by how many the walls, towers, farmhouses and the
	/// windmills placed before it shelter, as well as by how far it stands from the gate. The city's coordinates run
	/// along the world's, like those directions, so windmills standing at an angle between two of them leave each
	/// other's clear. The windmills are placed last, within the ground the rest of the farm spreads across while
	/// there's room, so spreading them out never takes them past the farm's fields.
	///
	/// A farm's ground steps up or down with the world's in terraces, each flat across the whole farm, out from the
	/// walls - the first at the city's height, by the moat. A thing goes on the terrace it lies on; one reaching out past
	/// the last terrace takes it farther out while the world's ground under it lies within TerraceSlack of its height,
	/// and otherwise starts a new terrace up to MostStep higher or lower, past a ramp RampRun meters out for each meter
	/// it climbs or drops, which nothing stands on. A thing that finds no room that way goes on the last terrace
	/// however the ground under it lies.
	///
	/// Nothing is placed where the ground leveled and banked around it would reach past the city's site (see InSite).
	/// The ramps take ground the farm can't spare on a slope, so a farm that leaves something out is laid out again
	/// with each of TerraceSlacks in turn, taking fewer terraces each time
	/// </remarks>
	internal static class CityFarms
	{
		/// <summary>
		/// What a farm's thing is
		/// </summary>
		internal enum Kind
		{
			Farmhouse,
			Field,
			Pen,
			Apiary,
			Windmill,
			Cart,
			Signpost
		}

		/// <summary>
		/// A field a farm has - its crop and how many plants across and along it
		/// </summary>
		internal struct FieldSize
		{
			public string Crop;
			public int Columns;
			public int Rows;
		}

		/// <summary>
		/// The fields each farm has (see PLAINS_CITIES.md's The Farms)
		/// </summary>
		internal static readonly FieldSize[] Fields =
		{
			new FieldSize { Crop = "Onion", Columns = 23, Rows = 23 },
			new FieldSize { Crop = "Onion", Columns = 23, Rows = 23 },
			new FieldSize { Crop = "Onion", Columns = 23, Rows = 23 },
			new FieldSize { Crop = "Barley", Columns = 21, Rows = 21 },
			new FieldSize { Crop = "Flax", Columns = 5, Rows = 10 }
		};

		/// <summary>
		/// The animal the pen keeps
		/// </summary>
		internal const string PenAnimal = "Lox";

		/// <summary>
		/// How many of a city's gates have a farm outside
		/// </summary>
		internal const int FarmCount = 2;

		/// <summary>
		/// On a city's anchor, its farms' fields (see WriteFields)
		/// </summary>
		public static readonly int FieldsKey = "kriona.VikingVillages.cityFields".GetStableHashCode();

		/// <summary>
		/// A field as noted on a city's anchor - where its middle stands, which way it's turned, its crop, how many
		/// plants across and along it and how far apart, and the side of the city its farm is on
		/// </summary>
		internal struct FieldRecord
		{
			public Vector3 Center;
			public float Yaw;
			public string Crop;
			public int Columns;
			public int Rows;
			public float Spacing;
			public int Side;
		}

		/// <summary>
		/// Writes a city's fields for its anchor - how many there are, then each one's middle, yaw, crop, columns, rows,
		/// spacing and side
		/// </summary>
		/// <param name="farms">The city's farms</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="level">The height its ground is leveled to</param>
		/// <returns>The bytes</returns>
		internal static byte[] WriteFields(List<Farm> farms, Vector3 anchor, float level)
		{
			return(WriteFields(PlannedFields(farms, anchor, level)));
		}

		/// <summary>
		/// Lists the fields of a city's farms the way they're noted on its anchor
		/// </summary>
		/// <param name="farms">The city's farms</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="level">The height its ground is leveled to</param>
		/// <returns>The fields</returns>
		internal static List<FieldRecord> PlannedFields(List<Farm> farms, Vector3 anchor, float level)
		{
			List<FieldRecord> fields = new List<FieldRecord>();
			foreach (Farm farm in farms)
			{
				foreach (Thing thing in farm.Things)
				{
					if (thing.Kind == Kind.Field)
					{
						fields.Add(new FieldRecord { Center = anchor + new Vector3(thing.Center.x, level + thing.Level - anchor.y, thing.Center.y), Yaw = thing.Yaw, Crop = thing.Field.Crop, Columns = thing.Field.Columns, Rows = thing.Field.Rows, Spacing = thing.Spacing, Side = farm.Side });
					}
				}
			}
			return(fields);
		}

		/// <summary>
		/// Writes fields as noted on a city's anchor
		/// </summary>
		/// <param name="fields">The fields</param>
		/// <returns>The bytes</returns>
		internal static byte[] WriteFields(List<FieldRecord> fields)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(fields.Count);
			foreach (FieldRecord field in fields)
			{
				pkg.Write(field.Center);
				pkg.Write(field.Yaw);
				pkg.Write(field.Crop);
				pkg.Write(field.Columns);
				pkg.Write(field.Rows);
				pkg.Write(field.Spacing);
				pkg.Write(field.Side);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads the fields noted on a city's anchor
		/// </summary>
		/// <param name="bytes">What WriteFields wrote, or null</param>
		/// <returns>The fields, none when there are no bytes</returns>
		internal static List<FieldRecord> ReadFields(byte[] bytes)
		{
			List<FieldRecord> fields = new List<FieldRecord>();
			if (bytes == null || bytes.Length == 0)
			{
				return(fields);
			}
			ZPackage pkg = new ZPackage(bytes);
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				fields.Add(new FieldRecord { Center = pkg.ReadVector3(), Yaw = pkg.ReadSingle(), Crop = pkg.ReadString(), Columns = pkg.ReadInt(), Rows = pkg.ReadInt(), Spacing = pkg.ReadSingle(), Side = pkg.ReadInt() });
			}
			return(fields);
		}

		/// <summary>
		/// How wide the stone path out from the gate is, how much ground is kept between things, how much room a field
		/// keeps inside its fence around its plants, how far past the moat the farm starts, how far out from it and to
		/// either side of the path it reaches at most, and the step its spots are tried at, in meters
		/// </summary>
		internal const float PathWidth = 3f;
		internal const float Gap = 2f;
		internal const float FieldMargin = 0.5f;
		internal const float StartPastMoat = 3f;
		internal const float MostOut = 70f;

		/// <summary>
		/// How far past the moat the stone trail out from a gate with no farm runs, in meters - short of
		/// CityPlan.BankMax, so it lies on ground the city levels and paints
		/// </summary>
		internal const float TrailPastMoat = 20f;
		internal const float MostAside = 60f;
		internal const float Step = 1f;

		/// <summary>
		/// How far the world's ground under a thing can lie from a terrace's height, on average, for the terrace to reach
		/// out under it, the most a terrace climbs or drops from the one before it, and how many meters its ramp runs out
		/// for each meter it climbs or drops - 1 in 2, about 27 degrees, which players and Vikings walk
		/// </summary>
		internal const float TerraceSlack = 1.5f;
		internal const float MostStep = 3f;
		internal const float RampRun = 2f;

		/// <summary>
		/// The slacks a farm is laid out with in turn, until every thing finds room - TerraceSlack, then looser ones that
		/// take fewer terraces and leave less of the farm's ground to their ramps, and last one terrace across the whole
		/// farm at the city's height, the way it's laid on flat ground
		/// </summary>
		internal static readonly float[] TerraceSlacks = { TerraceSlack, TerraceSlack * 2f, TerraceSlack * 4f, float.MaxValue };

		/// <summary>
		/// How far apart the world's ground under a farm is read for its terraces, in meters
		/// </summary>
		private const float GroundCell = 2f;

		/// <summary>
		/// Half the ground taken by the windmill's base, a cart and the signpost, across and along, in meters
		/// </summary>
		internal static readonly Vector2 WindmillHalf = new Vector2(3f, 3f);
		internal static readonly Vector2 CartHalf = new Vector2(1.5f, 2.5f);
		internal static readonly Vector2 SignpostHalf = new Vector2(0.5f, 0.5f);

		/// <summary>
		/// How many windmills each farm has
		/// </summary>
		internal const int WindmillCount = 5;

		/// <summary>
		/// How high above its terrace a windmill's hub stands on its base, where the game looks out from to see how
		/// sheltered it is, and how far its sails and the shaft they turn on reach from it, in meters
		/// </summary>
		internal const float HubHeight = 5.85f;
		internal const float SailReach = 3.5f;

		/// <summary>
		/// How far the game looks from a windmill's hub for what shelters it, in meters (see Cover.GetCoverForPoint), and
		/// how much a direction sheltered weighs against a windmill's spot, as meters farther out from the gate
		/// </summary>
		internal const float ShelterReach = 30f;
		internal const float ShelterCost = 8f;

		/// <summary>
		/// How far above the middle of a design's highest piece its top is taken to stand, in meters
		/// </summary>
		private const float PieceTop = 1f;

		/// <summary>
		/// The directions the game looks in from a windmill's hub, other than straight up, which nothing around a farm
		/// stands over (see Cover.CreateCoverRays) - each looks ShelterReach out, however far it climbs
		/// </summary>
		private static readonly Vector3[] ShelterRays =
		{
			new Vector3(1f, 0f, 0f),
			new Vector3(-1f, 0f, 0f),
			new Vector3(0f, 0f, 1f),
			new Vector3(0f, 0f, -1f),
			new Vector3(-1f, 0f, -1f),
			new Vector3(1f, 0f, -1f),
			new Vector3(-1f, 0f, 1f),
			new Vector3(1f, 0f, 1f),
			new Vector3(-1f, 1f, 0f),
			new Vector3(1f, 1f, 0f),
			new Vector3(0f, 1f, 1f),
			new Vector3(0f, 1f, -1f),
			new Vector3(-1f, 1f, -1f),
			new Vector3(1f, 1f, -1f),
			new Vector3(-1f, 1f, 1f),
			new Vector3(1f, 1f, 1f)
		};

		/// <summary>
		/// How tall the city's walls and gates, its towers and its farmhouse stand above the ground they're built on, and
		/// half the ground a tower takes, in meters
		/// </summary>
		internal struct Heights
		{
			public float Walls;
			public float Towers;
			public float TowerHalf;
			public float Farmhouse;
		}

		/// <summary>
		/// Something standing tall around the farms that can shelter a windmill - the ground it takes, and the heights its
		/// bottom and top stand at, from the city's
		/// </summary>
		internal struct Tall
		{
			public CityLayout.Box Box;
			public float Bottom;
			public float Top;
		}

		/// <summary>
		/// One thing on a farm - what it is, for a field its crop, plants and spacing, its half size across and along in
		/// its own frame (inside the fence for a field or pen), where its middle stands and which way it's turned, the
		/// ground it takes, fence and all, and the height of the terrace it stands on, from the city's
		/// </summary>
		internal class Thing
		{
			public Kind Kind;
			public FieldSize Field;
			public float Spacing;
			public Vector2 Half;
			public Vector2 Center;
			public float Yaw;
			public CityLayout.Box Box;
			public float Level;
		}

		/// <summary>
		/// One of a farm's terraces - how far out from the city's middle it runs, from and to, along the farm's direction
		/// out, and its height, from the city's
		/// </summary>
		internal class Terrace
		{
			public float From;
			public float To;
			public float Level;
		}

		/// <summary>
		/// A farm - the gate's side, where the path leaves the walls and its direction out, the path, its things, the box
		/// all the ground it takes lies within, the pieces of ground it levels (see GroundOf), and its terraces, nearest
		/// the walls first
		/// </summary>
		internal class Farm
		{
			public int Side;
			public Vector2 Gate;
			public Vector2 Out;
			public CityLayout.Box Path;
			public List<Thing> Things = new List<Thing>();
			public CityLayout.Box Box;
			public List<CityLayout.Box> Ground = new List<CityLayout.Box>();
			public List<Terrace> Terraces = new List<Terrace>();

			/// <summary>
			/// How far its city may reach, which its things keep inside (see InSite)
			/// </summary>
			public CitySize Size = CitySize.Usual;

			/// <summary>
			/// Gets the height of the farm's ground at a point, from the city's height - its terrace's, or climbing or
			/// dropping straight across a ramp between two
			/// </summary>
			/// <param name="point">The point, in the city's coordinates</param>
			/// <returns>The height</returns>
			public float LevelAt(Vector2 point)
			{
				return(TerraceLevel(Terraces, Vector2.Dot(point, Out)));
			}

			/// <summary>
			/// Gets how far a point lies from the ground the farm levels, grown by a margin
			/// </summary>
			/// <param name="point">The point, in the city's coordinates</param>
			/// <param name="margin">How far past each piece of its ground to measure from, in meters</param>
			/// <returns>The distance, 0 on it</returns>
			public float DistanceFrom(Vector2 point, float margin)
			{
				float nearest = float.MaxValue;
				foreach (CityLayout.Box piece in Ground)
				{
					nearest = Mathf.Min(nearest, piece.Grow(margin).DistanceTo(point));
					if (nearest <= 0f)
					{
						break;
					}
				}
				return(nearest);
			}
		}

		/// <summary>
		/// Gets the height of a farm's ground a distance out, from the city's height - the first terrace's nearer in than
		/// it, the last's farther out, a terrace's across it and climbing or dropping straight across a ramp
		/// </summary>
		/// <param name="terraces">The farm's terraces, nearest the walls first</param>
		/// <param name="distance">How far out from the city's middle, along the farm's direction out</param>
		/// <returns>The height, or 0 with no terraces</returns>
		internal static float TerraceLevel(List<Terrace> terraces, float distance)
		{
			for (int i = 0; i < terraces.Count; i++)
			{
				Terrace terrace = terraces[i];
				if (distance > terrace.To)
				{
					continue;
				}
				if (i == 0 || distance >= terrace.From)
				{
					return(terrace.Level);
				}
				Terrace before = terraces[i - 1];
				return(Mathf.Lerp(before.Level, terrace.Level, (distance - before.To) / (terrace.From - before.To)));
			}
			return((terraces.Count > 0) ? terraces[terraces.Count - 1].Level : 0f);
		}

		/// <summary>
		/// Where a thing goes among a farm's terraces - onto one already there, its index, reaching out to To, or onto a
		/// new one, with an index of -1, from From to To at Level
		/// </summary>
		internal struct TerraceStep
		{
			public int Index;
			public float From;
			public float To;
			public float Level;
		}

		/// <summary>
		/// Works out which terrace a thing's ground goes on, if any - one it lies within, the last one reached out under
		/// it when the world's ground there is near the terrace's height, or a new one past a ramp from the last
		/// </summary>
		/// <param name="terraces">The farm's terraces, nearest the walls first, at least one</param>
		/// <param name="from">How far out from the city's middle the thing's ground starts, with the ground leveled
		/// around it</param>
		/// <param name="to">How far out it ends</param>
		/// <param name="ground">How high the world's ground under it stands on average, from the city's height</param>
		/// <param name="anyHeight">Whether the last terrace reaches out under it however the ground lies</param>
		/// <param name="step">Where it goes</param>
		/// <param name="slack">How far the world's ground under it can lie from the last terrace's height for that
		/// terrace to reach out under it</param>
		/// <returns>False when it can't go there - across a ramp, or on a ramp's ground</returns>
		internal static bool TerraceFor(List<Terrace> terraces, float from, float to, float ground, bool anyHeight, out TerraceStep step, float slack = TerraceSlack)
		{
			step = default(TerraceStep);
			Terrace last = terraces[terraces.Count - 1];
			if (to <= last.To)
			{
				for (int i = 0; i < terraces.Count; i++)
				{
					if (terraces[i].From <= from && to <= terraces[i].To)
					{
						step = new TerraceStep { Index = i, To = terraces[i].To, Level = terraces[i].Level };
						return(true);
					}
				}
				return(false);
			}
			if (from < last.From)
			{
				return(false);
			}
			if (anyHeight || Mathf.Abs(ground - last.Level) <= slack)
			{
				step = new TerraceStep { Index = terraces.Count - 1, To = to, Level = last.Level };
				return(true);
			}
			float level = Mathf.Clamp(ground, last.Level - MostStep, last.Level + MostStep);
			if (from - last.To < Mathf.Abs(level - last.Level) * RampRun)
			{
				return(false);
			}
			step = new TerraceStep { Index = -1, From = from, To = to, Level = level };
			return(true);
		}

		/// <summary>
		/// Puts a thing's ground on a farm's terraces as worked out (see TerraceFor)
		/// </summary>
		/// <param name="terraces">The farm's terraces</param>
		/// <param name="step">Where its ground goes</param>
		/// <returns>The height of its terrace</returns>
		internal static float TakeTerrace(List<Terrace> terraces, TerraceStep step)
		{
			if (step.Index < 0)
			{
				terraces.Add(new Terrace { From = step.From, To = step.To, Level = step.Level });
			}
			else
			{
				terraces[step.Index].To = Mathf.Max(terraces[step.Index].To, step.To);
			}
			return(step.Level);
		}

		/// <summary>
		/// The world's ground across a farm, from the city's height, read every GroundCell and summed so its average under
		/// any box is quick to work out
		/// </summary>
		internal class GroundTable
		{
			/// <summary>
			/// The corner of the first cell, how many cells there are across and along, and the sums of the heights of
			/// the cells before each corner, a row longer and a column wider than the cells
			/// </summary>
			private readonly Vector2 min;
			private readonly int columns;
			private readonly int rows;
			private readonly double[] sums;

			/// <summary>
			/// Reads the world's ground across an area
			/// </summary>
			/// <param name="area">The area, in the city's coordinates</param>
			/// <param name="ground">The world's height at a point, from the city's height</param>
			internal GroundTable(CityLayout.Box area, System.Func<Vector2, float> ground)
			{
				min = area.Min;
				columns = Mathf.Max(1, Mathf.CeilToInt((area.Max.x - area.Min.x) / GroundCell));
				rows = Mathf.Max(1, Mathf.CeilToInt((area.Max.y - area.Min.y) / GroundCell));
				sums = new double[(columns + 1) * (rows + 1)];
				for (int row = 0; row < rows; row++)
				{
					for (int column = 0; column < columns; column++)
					{
						float height = ground(min + new Vector2((column + 0.5f) * GroundCell, (row + 0.5f) * GroundCell));
						sums[(row + 1) * (columns + 1) + column + 1] = height + sums[row * (columns + 1) + column + 1] + sums[(row + 1) * (columns + 1) + column] - sums[row * (columns + 1) + column];
					}
				}
			}

			/// <summary>
			/// Gets the average height of the cells whose middles lie in a box, or of the cell nearest its middle along an
			/// axis it takes in no middle of
			/// </summary>
			/// <param name="box">The box, in the city's coordinates</param>
			/// <returns>The height, from the city's</returns>
			internal float Average(CityLayout.Box box)
			{
				Vector2 half = new Vector2(0.5f, 0.5f);
				Vector2Int first = Span((box.Min - min) / GroundCell - half, (box.Max - min) / GroundCell - half, (box.Center - min) / GroundCell - half, out Vector2Int last);
				int stride = columns + 1;
				double sum = sums[(last.y + 1) * stride + last.x + 1] - sums[first.y * stride + last.x + 1] - sums[(last.y + 1) * stride + first.x] + sums[first.y * stride + first.x];
				return((float)(sum / ((last.x - first.x + 1) * (last.y - first.y + 1))));
			}

			/// <summary>
			/// Finds the first and last cells whose middles lie in a box along each axis, kept on the table - the cell
			/// nearest the box's middle along an axis where none does
			/// </summary>
			/// <param name="low">The box's corner with the lowest x and z, in cells from the first cell's middle</param>
			/// <param name="high">Its corner with the highest</param>
			/// <param name="middle">Its middle</param>
			/// <param name="last">The last cell's column and row</param>
			/// <returns>The first cell's column and row</returns>
			private Vector2Int Span(Vector2 low, Vector2 high, Vector2 middle, out Vector2Int last)
			{
				int x0 = Mathf.CeilToInt(low.x);
				int x1 = Mathf.FloorToInt(high.x);
				if (x0 > x1)
				{
					x0 = Mathf.RoundToInt(middle.x);
					x1 = x0;
				}
				int y0 = Mathf.CeilToInt(low.y);
				int y1 = Mathf.FloorToInt(high.y);
				if (y0 > y1)
				{
					y0 = Mathf.RoundToInt(middle.y);
					y1 = y0;
				}
				last = new Vector2Int(Mathf.Clamp(x1, 0, columns - 1), Mathf.Clamp(y1, 0, rows - 1));
				return(new Vector2Int(Mathf.Clamp(x0, 0, columns - 1), Mathf.Clamp(y0, 0, rows - 1)));
			}
		}

		/// <summary>
		/// Lays out a farm outside each of a city's first FarmCount gates, the best placed (see CityLayout.PickGates)
		/// </summary>
		/// <param name="walls">The city's walls</param>
		/// <param name="start">How far out from the walls' line the farms start, past the moat</param>
		/// <param name="farmhouse">Half the farmhouse's design, across and along, and the way its doors face, or a zero
		/// half when there's none</param>
		/// <param name="farmhouseDoor">Which way the farmhouse's doors face in its design</param>
		/// <param name="apiary">Half the apiary's design, across and along, or a zero half when there's none</param>
		/// <param name="spacing">The spacing of a crop's plants, in meters, by its key</param>
		/// <param name="heights">How tall the walls, towers and farmhouse stand, for what shelters the windmills</param>
		/// <param name="ground">The world's height at a point in the city's coordinates, from the city's height, for the
		/// farms' terraces, or null to lay them on one terrace at the city's height</param>
		/// <param name="size">How far the city may reach, or null for the usual size</param>
		/// <returns>The farms, one for each of those gates</returns>
		internal static List<Farm> Lay(CityWalls.Plan walls, float start, Vector2 farmhouse, Vector2 farmhouseDoor, Vector2 apiary, System.Func<string, float> spacing, Heights heights, System.Func<Vector2, float> ground = null, CitySize size = null)
		{
			size = (size ?? CitySize.Usual);
			List<Farm> farms = new List<Farm>();
			List<CityLayout.Box> taken = new List<CityLayout.Box>();
			List<Tall> talls = WallsTall(walls, heights);
			for (int i = 0; i < Mathf.Min(walls.Gates.Length, FarmCount); i++)
			{
				int side = GateSide(walls, walls.Gates[i]);
				Farm farm = null;
				List<Tall> farmTalls = null;
				foreach (float slack in TerraceSlacks)
				{
					farmTalls = new List<Tall>(talls);
					farm = LayOne(walls, side, walls.Gates[i], start, farmhouse, farmhouseDoor, apiary, spacing, taken, ground, heights, farmTalls, slack, size, out bool whole);
					if (whole || ground == null)
					{
						break;
					}
				}
				talls.Clear();
				talls.AddRange(farmTalls);
				farms.Add(farm);
				taken.Add(farm.Box.Grow(Gap));
			}
			return(farms);
		}

		/// <summary>
		/// Measures how tall a city's walls and gates, towers and farmhouse stand, and half the ground a tower takes
		/// </summary>
		/// <param name="designs">The city's designs</param>
		/// <returns>The heights, 0 for a design that's missing</returns>
		internal static Heights Measure(CityDesigns designs)
		{
			Heights heights = new Heights();
			heights.Walls = Mathf.Max(DesignTop(designs.Wall), DesignTop(designs.Gate));
			heights.Towers = DesignTop(designs.Tower);
			heights.TowerHalf = ((designs.Tower != null) ? Mathf.Max(designs.Tower.Half.x, designs.Tower.Half.y) : 0f);
			heights.Farmhouse = DesignTop(designs.Farmhouse);
			return(heights);
		}

		/// <summary>
		/// Gets how tall a design stands above the ground it's built on - its highest piece's middle, and PieceTop more
		/// </summary>
		/// <param name="design">The design, with its ground markers taken out, or null</param>
		/// <returns>The height, in meters, or 0 for no design or one with no pieces</returns>
		internal static float DesignTop(VillageBlueprints.Design design)
		{
			if (design == null || design.Parts.Count == 0)
			{
				return(0f);
			}
			float top = float.MinValue;
			foreach (VillageBlueprints.Part part in design.Parts)
			{
				top = Mathf.Max(top, part.Position.y);
			}
			return(top + PieceTop);
		}

		/// <summary>
		/// Gets what of a city's walls stands tall around its farms - the walls and gates all along the line, out to
		/// their outer face, standing up from the moat's floor, and each tower over its own ground
		/// </summary>
		/// <param name="walls">The city's walls</param>
		/// <param name="heights">How tall the walls and towers stand</param>
		/// <returns>The walls' and towers' tall things</returns>
		internal static List<Tall> WallsTall(CityWalls.Plan walls, Heights heights)
		{
			List<Tall> talls = new List<Tall>();
			talls.Add(new Tall { Box = walls.Line.Grow(CityParts.WallFace), Bottom = float.MinValue, Top = heights.Walls });
			foreach (CityWalls.Placed piece in walls.Pieces)
			{
				if (piece.Kind == CityWalls.Kind.Tower)
				{
					talls.Add(new Tall { Box = CityLayout.Box.Around(piece.Position, new Vector2(heights.TowerHalf, heights.TowerHalf)), Bottom = float.MinValue, Top = heights.Towers });
				}
			}
			return(talls);
		}

		/// <summary>
		/// Gets what a farm's thing stands tall as, for what shelters the windmills - a farmhouse its own height above its
		/// terrace, and a windmill its sails' reach around its hub and above it
		/// </summary>
		/// <param name="thing">The thing, placed</param>
		/// <param name="heights">How tall the farmhouse stands</param>
		/// <param name="tall">Set to what it stands tall as</param>
		/// <returns>False when it's too low to shelter a windmill</returns>
		internal static bool TallOf(Thing thing, Heights heights, out Tall tall)
		{
			tall = default(Tall);
			if (thing.Kind == Kind.Farmhouse)
			{
				tall = new Tall { Box = thing.Box, Bottom = thing.Level, Top = thing.Level + heights.Farmhouse };
				return(true);
			}
			if (thing.Kind == Kind.Windmill)
			{
				tall = new Tall { Box = CityLayout.Box.Around(thing.Center, new Vector2(SailReach, SailReach)), Bottom = thing.Level, Top = thing.Level + HubHeight + SailReach };
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Counts the directions the game looks in from a windmill's hub, all but straight up, that something tall
		/// shelters it in within ShelterReach (see Cover.GetCoverForPoint)
		/// </summary>
		/// <param name="hub">Where the hub stands, in the city's coordinates</param>
		/// <param name="height">How high it stands, from the city's height</param>
		/// <param name="talls">What stands tall around it</param>
		/// <returns>How many are sheltered, out of ShelterRays' length</returns>
		internal static int Sheltered(Vector2 hub, float height, List<Tall> talls)
		{
			int count = 0;
			foreach (Vector3 ray in ShelterRays)
			{
				Vector2 across = new Vector2(ray.x, ray.z);
				float flat = across.magnitude;
				Vector2 direction = across / flat;
				float climb = ray.y / flat;
				float reach = ShelterReach * flat / ray.magnitude;
				foreach (Tall tall in talls)
				{
					if (Blocks(tall, hub, height, direction, climb, reach))
					{
						count++;
						break;
					}
				}
			}
			return(count);
		}

		/// <summary>
		/// Checks whether a line looking out from a point passes through something tall
		/// </summary>
		/// <param name="tall">The tall thing</param>
		/// <param name="from">Where the line starts, in the city's coordinates</param>
		/// <param name="height">How high it starts, from the city's height</param>
		/// <param name="direction">Which way it runs across the ground</param>
		/// <param name="climb">How far it climbs for each meter it runs across the ground</param>
		/// <param name="reach">How far it runs across the ground</param>
		/// <returns>True when it passes through it</returns>
		internal static bool Blocks(Tall tall, Vector2 from, float height, Vector2 direction, float climb, float reach)
		{
			float enter = 0f;
			float leave = reach;
			for (int axis = 0; axis < 2; axis++)
			{
				float start = from[axis];
				float step = direction[axis];
				float min = tall.Box.Min[axis];
				float max = tall.Box.Max[axis];
				if (Mathf.Abs(step) < 0.0001f)
				{
					if (start < min || start > max)
					{
						return(false);
					}
					continue;
				}
				float a = (min - start) / step;
				float b = (max - start) / step;
				enter = Mathf.Max(enter, Mathf.Min(a, b));
				leave = Mathf.Min(leave, Mathf.Max(a, b));
			}
			if (enter > leave)
			{
				return(false);
			}
			return(height + climb * enter <= tall.Top && height + climb * leave >= tall.Bottom);
		}

		/// <summary>
		/// Lays out the landing past each gate after the first FarmCount, which have no farm - ground as wide as the
		/// gate's road, from the walls' line out to where a farm would start, held at the city's height on one terrace
		/// like a farm with nothing on it, so its drawbridge comes down on level ground (see CityPlan.GroundAt)
		/// </summary>
		/// <param name="walls">The city's walls</param>
		/// <param name="start">How far out from the walls' line a farm would start, past the moat</param>
		/// <returns>The landings, one for each of those gates</returns>
		internal static List<Farm> Landings(CityWalls.Plan walls, float start)
		{
			List<Farm> landings = new List<Farm>();
			for (int i = FarmCount; i < walls.Gates.Length; i++)
			{
				Vector2 gate = walls.Gates[i];
				int side = GateSide(walls, gate);
				Vector2 outward = CityLayout.Sides[side];
				float lineAt = CityLayout.Reach(walls.Line, side);
				Farm landing = new Farm { Side = side, Gate = gate, Out = outward };
				Vector2 middle = gate + outward * (lineAt + start / 2f - Vector2.Dot(gate, outward));
				landing.Path = CityLayout.Box.Around(middle, Turned(new Vector2(CityLayout.GateRoadWidth / 2f, start / 2f), side));
				landing.Box = landing.Path;
				landing.Ground.Add(landing.Path);
				landing.Terraces.Add(new Terrace { From = lineAt, To = lineAt + start, Level = 0f });
				landings.Add(landing);
			}
			return(landings);
		}

		/// <summary>
		/// Lays out the stone trail past each gate after the first FarmCount, which have no farm - PathWidth wide, running
		/// straight out from the walls' line over the gate's landing to TrailPastMoat past the moat
		/// </summary>
		/// <param name="walls">The city's walls</param>
		/// <param name="moatTo">How far past the walls' line the moat ends</param>
		/// <returns>The trails, one for each of those gates</returns>
		internal static List<CityLayout.Box> Trails(CityWalls.Plan walls, float moatTo)
		{
			List<CityLayout.Box> trails = new List<CityLayout.Box>();
			float length = moatTo + TrailPastMoat;
			for (int i = FarmCount; i < walls.Gates.Length; i++)
			{
				Vector2 gate = walls.Gates[i];
				int side = GateSide(walls, gate);
				Vector2 outward = CityLayout.Sides[side];
				float lineAt = CityLayout.Reach(walls.Line, side);
				Vector2 middle = gate + outward * (lineAt + length / 2f - Vector2.Dot(gate, outward));
				trails.Add(CityLayout.Box.Around(middle, Turned(new Vector2(PathWidth / 2f, length / 2f), side)));
			}
			return(trails);
		}

		/// <summary>
		/// Finds which side of the walls a gate is on
		/// </summary>
		/// <param name="walls">The city's walls</param>
		/// <param name="gate">Where the gate's opening is</param>
		/// <returns>The side, an index into CityLayout.Sides</returns>
		internal static int GateSide(CityWalls.Plan walls, Vector2 gate)
		{
			int best = 0;
			float nearest = float.MaxValue;
			for (int side = 0; side < 4; side++)
			{
				float distance = Mathf.Abs(Vector2.Dot(gate, CityLayout.Sides[side]) - CityLayout.Reach(walls.Line, side));
				if (distance < nearest)
				{
					nearest = distance;
					best = side;
				}
			}
			return(best);
		}

		/// <summary>
		/// Gets the ground a farm's things placed so far spread across, from the corner of one to the far corner of
		/// another
		/// </summary>
		/// <param name="farm">The farm</param>
		/// <returns>The ground, or null when nothing is placed</returns>
		internal static CityLayout.Box? Spread(Farm farm)
		{
			if (farm.Things.Count == 0)
			{
				return(null);
			}
			CityLayout.Box spread = farm.Things[0].Box;
			foreach (Thing thing in farm.Things)
			{
				spread = spread.Union(thing.Box);
			}
			return(spread);
		}

		/// <summary>
		/// Lays out the farm outside one gate - its path, then its farmhouse, fields, pen, apiary, carts, signpost and
		/// windmills, each on the free spot nearest the gate and the path, and on its terraces. The windmills stay within
		/// the ground the rest spread across while there's room, so they don't stand far out
		/// </summary>
		/// <param name="walls">The city's walls</param>
		/// <param name="side">The gate's side</param>
		/// <param name="gate">Where the gate's opening is, on the walls' line</param>
		/// <param name="start">How far out from the walls' line the farm starts</param>
		/// <param name="farmhouse">Half the farmhouse's design, across and along</param>
		/// <param name="farmhouseDoor">Which way the farmhouse's doors face in its design</param>
		/// <param name="apiary">Half the apiary's design, across and along, or a zero half when there's none</param>
		/// <param name="spacing">The spacing of a crop's plants, by its key</param>
		/// <param name="taken">The ground other farms take, kept clear</param>
		/// <param name="ground">The world's height at a point, from the city's height, or null for flat ground</param>
		/// <param name="heights">How tall the farmhouse stands</param>
		/// <param name="talls">What stands tall around the farms, which its farmhouse and windmills are added to</param>
		/// <param name="slack">How far the world's ground can lie from a terrace's height for it to reach out over it
		/// (see TerraceFor)</param>
		/// <param name="size">How far the city may reach</param>
		/// <param name="whole">Set to whether every thing found room</param>
		/// <returns>The farm</returns>
		private static Farm LayOne(CityWalls.Plan walls, int side, Vector2 gate, float start, Vector2 farmhouse, Vector2 farmhouseDoor, Vector2 apiary, System.Func<string, float> spacing, List<CityLayout.Box> taken, System.Func<Vector2, float> ground, Heights heights, List<Tall> talls, float slack, CitySize size, out bool whole)
		{
			Vector2 outward = CityLayout.Sides[side];
			Vector2 along = CityWalls.AxisOf(side);
			Farm farm = new Farm { Side = side, Gate = gate, Out = outward, Size = size };
			List<Thing> things = new List<Thing>();
			if (farmhouse.sqrMagnitude > 0f)
			{
				things.Add(new Thing { Kind = Kind.Farmhouse, Half = farmhouse });
			}
			foreach (FieldSize field in Fields)
			{
				float gap = spacing(field.Crop);
				Vector2 half = FenceHalf(field, gap);
				things.Add(new Thing { Kind = Kind.Field, Field = field, Spacing = gap, Half = half });
			}
			things.Add(new Thing { Kind = Kind.Pen, Half = FarmPens.BigHalf });
			if (apiary.sqrMagnitude > 0f)
			{
				things.Add(new Thing { Kind = Kind.Apiary, Half = apiary });
			}
			things.Add(new Thing { Kind = Kind.Cart, Half = CartHalf });
			things.Add(new Thing { Kind = Kind.Cart, Half = CartHalf });
			things.Add(new Thing { Kind = Kind.Signpost, Half = SignpostHalf });
			for (int i = 0; i < WindmillCount; i++)
			{
				things.Add(new Thing { Kind = Kind.Windmill, Half = WindmillHalf });
			}
			float lineAt = CityLayout.Reach(walls.Line, side);
			float pathStart = lineAt;
			List<CityLayout.Box> used = new List<CityLayout.Box>(taken);
			float farthest = lineAt + start;
			farm.Terraces.Add(new Terrace { From = lineAt, To = lineAt + start, Level = 0f });
			GroundTable table = null;
			if (ground != null)
			{
				float gateAlong = Vector2.Dot(gate, along);
				table = new GroundTable(CityLayout.Box.Of(along * (gateAlong - MostAside) + outward * lineAt, along * (gateAlong + MostAside) + outward * (lineAt + start + MostOut)), ground);
			}
			whole = true;
			foreach (Thing thing in things)
			{
				List<Tall> shelter = null;
				CityLayout.Box? within = null;
				if (thing.Kind == Kind.Windmill)
				{
					shelter = talls;
					within = Spread(farm);
				}
				bool placed = (within.HasValue && (Place(thing, farm, along, lineAt + start, used, farmhouseDoor, table, false, shelter, within, slack) || Place(thing, farm, along, lineAt + start, used, farmhouseDoor, table, true, shelter, within, slack)));
				if (!placed && !Place(thing, farm, along, lineAt + start, used, farmhouseDoor, table, false, shelter, null, slack) && !Place(thing, farm, along, lineAt + start, used, farmhouseDoor, table, true, shelter, null, slack))
				{
					whole = false;
					continue;
				}
				farm.Things.Add(thing);
				used.Add(thing.Box.Grow(Gap));
				if (TallOf(thing, heights, out Tall tall))
				{
					talls.Add(tall);
				}
				farthest = Mathf.Max(farthest, Vector2.Dot(thing.Box.Max, outward), Vector2.Dot(thing.Box.Min, outward));
			}
			Vector2 pathMiddle = gate + outward * ((pathStart + farthest) / 2f - Vector2.Dot(gate, outward));
			Vector2 pathHalf = Turned(new Vector2(PathWidth / 2f, (farthest - pathStart) / 2f), side);
			farm.Path = CityLayout.Box.Around(pathMiddle, pathHalf);
			CityLayout.Box box = farm.Path;
			foreach (Thing thing in farm.Things)
			{
				box = box.Union(thing.Box);
			}
			farm.Box = box;
			farm.Ground = GroundOf(farm, walls.Line, start);
			return(farm);
		}

		/// <summary>
		/// Gets where a dirt path from a farm's thing meets its stone path - the nearest point of the stone path
		/// </summary>
		/// <param name="farm">The farm, its path laid</param>
		/// <param name="from">Where the dirt path starts, the thing's middle</param>
		/// <returns>Where it ends</returns>
		internal static Vector2 PathEnd(Farm farm, Vector2 from)
		{
			return(new Vector2(Mathf.Clamp(from.x, farm.Path.Min.x, farm.Path.Max.x), Mathf.Clamp(from.y, farm.Path.Min.y, farm.Path.Max.y)));
		}

		/// <summary>
		/// Lists the pieces of ground a farm levels, before CityPlan.FarmMargin around each - its stone path, each of its
		/// things, the dirt path to each of its farmhouse, fields, pen and windmills, and the strip by the moat its fence
		/// stands along, as far along the walls as its fields and pens reach and no farther than the moat's corners (see
		/// CityPlan.AddMoatFence) - leaving the rest of the box they lie in as the world made it
		/// </summary>
		/// <param name="farm">The farm, laid out</param>
		/// <param name="line">The walls' line</param>
		/// <param name="start">How far out from the walls' line the farm starts</param>
		/// <returns>The pieces of ground</returns>
		internal static List<CityLayout.Box> GroundOf(Farm farm, CityLayout.Box line, float start)
		{
			List<CityLayout.Box> ground = new List<CityLayout.Box> { farm.Path };
			Vector2 along = CityWalls.AxisOf(farm.Side);
			float low = float.MaxValue;
			float high = float.MinValue;
			foreach (Thing thing in farm.Things)
			{
				ground.Add(thing.Box);
				if (System.Array.IndexOf(CityPlan.FarmPathKinds, thing.Kind) >= 0)
				{
					ground.Add(CityLayout.Box.Of(thing.Center, PathEnd(farm, thing.Center)).Grow(CityPlan.FarmPathReach));
				}
				if (thing.Kind == Kind.Field || thing.Kind == Kind.Pen)
				{
					low = Mathf.Min(low, Vector2.Dot(thing.Box.Min, along));
					high = Mathf.Max(high, Vector2.Dot(thing.Box.Max, along));
				}
			}
			if (low <= high)
			{
				float moatTo = start - StartPastMoat;
				low = Mathf.Max(low, Vector2.Dot(line.Min, along) - moatTo);
				high = Mathf.Min(high, Vector2.Dot(line.Max, along) + moatTo);
				float lineAt = CityLayout.Reach(line, farm.Side);
				ground.Add(CityLayout.Box.Of(along * low + farm.Out * lineAt, along * high + farm.Out * (lineAt + start)));
			}
			return(ground);
		}

		/// <summary>
		/// Gets the size a field's fence encloses - its plants at its crop's spacing with room around them, rounded up
		/// to whole sections of fence, with its long side an even number of meters from its middle so its gate falls on a
		/// section (see FarmPlots.Fence)
		/// </summary>
		/// <param name="field">The field</param>
		/// <param name="spacing">Its crop's spacing, in meters</param>
		/// <returns>Half its size across (where its gate is) and along, in meters</returns>
		internal static Vector2 FenceHalf(FieldSize field, float spacing)
		{
			float across = Mathf.Ceil(field.Columns * spacing / 2f + FieldMargin);
			float alongHalf = Mathf.Ceil(field.Rows * spacing / 2f + FieldMargin);
			if (alongHalf % 2f != 0f)
			{
				alongHalf += 1f;
			}
			return(new Vector2(across, alongHalf));
		}

		/// <summary>
		/// Turns a size in a farm's frame - across the path, then out along it - into the city's, for the gate's side
		/// </summary>
		/// <param name="half">The size, across and out</param>
		/// <param name="side">The gate's side</param>
		/// <returns>The size along the city's x and z</returns>
		private static Vector2 Turned(Vector2 half, int side)
		{
			return(((side % 2) == 0) ? half : new Vector2(half.y, half.x));
		}

		/// <summary>
		/// Places one of a farm's things on the free spot nearest the gate and the path - its middle a whole step out
		/// and to the side, beside the path, clear of what's placed, and with its ground on one of the farm's terraces
		/// (see TerraceFor) - turned so a field's or pen's gate, or the farmhouse's doors, face the path. A windmill's
		/// spot is weighed by ShelterCost more for each direction sheltered from its hub as well
		/// </summary>
		/// <param name="thing">The thing</param>
		/// <param name="farm">Its farm, whose gate, direction and first terrace are set</param>
		/// <param name="along">The direction along the walls</param>
		/// <param name="startAt">How far out from the city's middle the farm starts, along its direction out</param>
		/// <param name="used">The ground taken, grown by the gap kept</param>
		/// <param name="farmhouseDoor">Which way the farmhouse's doors face in its design</param>
		/// <param name="ground">The world's ground across the farm, or null for flat ground</param>
		/// <param name="anyHeight">Whether the last terrace reaches out under it however the ground lies</param>
		/// <param name="shelter">What stands tall around a windmill, or null for anything else</param>
		/// <param name="within">The ground it has to stay within, or null for anywhere</param>
		/// <param name="slack">How far the world's ground can lie from a terrace's height for it to reach out over it
		/// (see TerraceFor)</param>
		/// <returns>False when there's no room for it</returns>
		private static bool Place(Thing thing, Farm farm, Vector2 along, float startAt, List<CityLayout.Box> used, Vector2 farmhouseDoor, GroundTable ground, bool anyHeight, List<Tall> shelter, CityLayout.Box? within, float slack)
		{
			float gateAlong = Vector2.Dot(farm.Gate, along);
			float pathHalf = PathWidth / 2f + Gap;
			bool found = false;
			float bestCost = float.MaxValue;
			Vector2 bestCenter = Vector2.zero;
			float bestYaw = 0f;
			CityLayout.Box bestBox = default(CityLayout.Box);
			TerraceStep bestStep = default(TerraceStep);
			foreach (int sign in new[] { 1, -1 })
			{
				// Turned so its own x - its gate's side - faces the path, which is across the farm
				Vector2 towardPath = along * -sign;
				float yaw = YawFor(thing, towardPath, farmhouseDoor);
				Vector2 local = Footprint(thing, yaw);
				// How far it reaches across the farm and out along it
				Vector2 across = new Vector2(Mathf.Abs(local.x * along.x) + Mathf.Abs(local.y * along.y), Mathf.Abs(local.x * farm.Out.x) + Mathf.Abs(local.y * farm.Out.y));
				for (float aside = pathHalf + across.x; aside <= MostAside; aside += Step)
				{
					for (float outAt = startAt + across.y; outAt <= startAt + MostOut; outAt += Step)
					{
						float cost = (outAt - startAt) + (aside - pathHalf - across.x) * 0.5f;
						if (cost >= bestCost)
						{
							break;
						}
						Vector2 center = along * (gateAlong + sign * aside) + farm.Out * outAt;
						CityLayout.Box box = CityLayout.Box.Around(center, local);
						if (!InSite(box, farm.Size) || (within.HasValue && !within.Value.Contains(box)) || used.Exists((CityLayout.Box other) => other.Overlaps(box)))
						{
							continue;
						}
						float from = Mathf.Min(Vector2.Dot(box.Min, farm.Out), Vector2.Dot(box.Max, farm.Out)) - CityPlan.FarmMargin;
						float to = Mathf.Max(Vector2.Dot(box.Min, farm.Out), Vector2.Dot(box.Max, farm.Out)) + CityPlan.FarmMargin;
						float under = ((ground != null) ? ground.Average(box) : 0f);
						if (!TerraceFor(farm.Terraces, from, to, under, anyHeight, out TerraceStep step, slack))
						{
							continue;
						}
						if (shelter != null)
						{
							cost += Sheltered(center, step.Level + HubHeight, shelter) * ShelterCost;
							if (cost >= bestCost)
							{
								continue;
							}
						}
						found = true;
						bestCost = cost;
						bestCenter = center;
						bestYaw = yaw;
						bestBox = box;
						bestStep = step;
						// Farther out only costs more, unless it's less sheltered
						if (shelter == null)
						{
							break;
						}
					}
				}
			}
			if (!found)
			{
				return(false);
			}
			thing.Center = bestCenter;
			thing.Yaw = bestYaw;
			thing.Box = bestBox;
			thing.Level = TakeTerrace(farm.Terraces, bestStep);
			return(true);
		}

		/// <summary>
		/// Checks whether a farm's thing keeps the city's ground within the reach its site is picked for - the ground
		/// leveled and banked around a farm reaches CityPlan.FarmMargin and CityPlan.FarmBankMax past its things (see
		/// CityPlan.Make), and the site's ground is read out to its size's Site from the city's middle
		/// </summary>
		/// <param name="box">The ground the thing takes, in the city's coordinates</param>
		/// <param name="size">How far the city may reach</param>
		/// <returns>True when it does</returns>
		internal static bool InSite(CityLayout.Box box, CitySize size)
		{
			float reach = size.Site - CityPlan.FarmMargin - CityPlan.FarmBankMax;
			return(Mathf.Max(-box.Min.x, box.Max.x, -box.Min.y, box.Max.y) <= reach);
		}

		/// <summary>
		/// Works out how a farm's thing is turned to face the path - a field's or pen's own x, where its gate is, and the
		/// farmhouse's doors
		/// </summary>
		/// <param name="thing">The thing</param>
		/// <param name="towardPath">The direction from it to the path</param>
		/// <param name="farmhouseDoor">Which way the farmhouse's doors face in its design</param>
		/// <returns>The yaw, in degrees</returns>
		internal static float YawFor(Thing thing, Vector2 towardPath, Vector2 farmhouseDoor)
		{
			Vector2 facing = ((thing.Kind == Kind.Farmhouse) ? farmhouseDoor : new Vector2(1f, 0f));
			return(CityLayout.YawToFace(facing, towardPath));
		}

		/// <summary>
		/// Gets half the ground a thing takes, along the city's x and z, once turned - a field's or pen's with its fence
		/// </summary>
		/// <param name="thing">The thing</param>
		/// <param name="yaw">How it's turned, a whole quarter turn</param>
		/// <returns>Half its footprint along x and z</returns>
		internal static Vector2 Footprint(Thing thing, float yaw)
		{
			Vector2 half = thing.Half;
			if (thing.Kind == Kind.Field || thing.Kind == Kind.Pen)
			{
				half += new Vector2(FarmPlots.FenceReach, FarmPlots.FenceReach);
			}
			bool quarter = (Mathf.RoundToInt(yaw / 90f) % 2 != 0);
			return(quarter ? new Vector2(half.y, half.x) : half);
		}
	}
}
