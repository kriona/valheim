using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lays out the farm outside each of a city's first FarmCount gates - a stone path running straight out from the
	/// gate's road, its farmhouse beside the path closest to the gate, its fields of onions, barley and flax, a lox pen,
	/// a windmill, a ward, two carts and a signpost - each placed on the free ground nearest the gate and the path, in
	/// the city's coordinates (see CityLayout)
	/// </summary>
	/// <remarks>
	/// A field is sized by its plants, rows and columns of them at its crop's spacing, and fenced with room to walk
	/// inside, with its gate on the side toward the path. Nothing is placed on the moat's side of where the farm
	/// starts, or on the other farm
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
			Windmill,
			Ward,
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
		/// The fields each farm has (see CITIES.md's The Farms)
		/// </summary>
		internal static readonly FieldSize[] Fields =
		{
			new FieldSize { Crop = "Onion", Columns = 19, Rows = 19 },
			new FieldSize { Crop = "Onion", Columns = 19, Rows = 20 },
			new FieldSize { Crop = "Onion", Columns = 20, Rows = 20 },
			new FieldSize { Crop = "Onion", Columns = 20, Rows = 20 },
			new FieldSize { Crop = "Barley", Columns = 18, Rows = 19 },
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
			List<FieldRecord> fields = new List<FieldRecord>();
			foreach (Farm farm in farms)
			{
				foreach (Thing thing in farm.Things)
				{
					if (thing.Kind == Kind.Field)
					{
						fields.Add(new FieldRecord { Center = anchor + new Vector3(thing.Center.x, level - anchor.y, thing.Center.y), Yaw = thing.Yaw, Crop = thing.Field.Crop, Columns = thing.Field.Columns, Rows = thing.Field.Rows, Spacing = thing.Spacing, Side = farm.Side });
					}
				}
			}
			return(WriteFields(fields));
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
		internal const float MostAside = 50f;
		internal const float Step = 1f;

		/// <summary>
		/// Half the ground taken by the windmill's base, the ward, a cart and the signpost, across and along, in meters
		/// </summary>
		internal static readonly Vector2 WindmillHalf = new Vector2(3f, 3f);
		internal static readonly Vector2 WardHalf = new Vector2(1f, 1f);
		internal static readonly Vector2 CartHalf = new Vector2(1.5f, 2.5f);
		internal static readonly Vector2 SignpostHalf = new Vector2(0.5f, 0.5f);

		/// <summary>
		/// One thing on a farm - what it is, for a field its crop, plants and spacing, its half size across and along in
		/// its own frame (inside the fence for a field or pen), where its middle stands and which way it's turned, and the
		/// ground it takes, fence and all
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
		}

		/// <summary>
		/// A farm - the gate's side, where the path leaves the walls and its direction out, the path, its things, and all
		/// the ground it takes
		/// </summary>
		internal class Farm
		{
			public int Side;
			public Vector2 Gate;
			public Vector2 Out;
			public CityLayout.Box Path;
			public List<Thing> Things = new List<Thing>();
			public CityLayout.Box Box;
		}

		/// <summary>
		/// Lays out a farm outside each of a city's first FarmCount gates, the best placed (see CityLayout.PickGates)
		/// </summary>
		/// <param name="walls">The city's walls</param>
		/// <param name="start">How far out from the walls' line the farms start, past the moat</param>
		/// <param name="farmhouse">Half the farmhouse's design, across and along, and the way its doors face, or a zero
		/// half when there's none</param>
		/// <param name="farmhouseDoor">Which way the farmhouse's doors face in its design</param>
		/// <param name="spacing">The spacing of a crop's plants, in meters, by its key</param>
		/// <returns>The farms, one for each of those gates</returns>
		internal static List<Farm> Lay(CityWalls.Plan walls, float start, Vector2 farmhouse, Vector2 farmhouseDoor, System.Func<string, float> spacing)
		{
			List<Farm> farms = new List<Farm>();
			List<CityLayout.Box> taken = new List<CityLayout.Box>();
			for (int i = 0; i < Mathf.Min(walls.Gates.Length, FarmCount); i++)
			{
				int side = GateSide(walls, walls.Gates[i]);
				Farm farm = LayOne(walls, side, walls.Gates[i], start, farmhouse, farmhouseDoor, spacing, taken);
				farms.Add(farm);
				taken.Add(farm.Box.Grow(Gap));
			}
			return(farms);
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
		/// Lays out the farm outside one gate - its path, then its farmhouse, fields, pen, windmill, ward, carts and
		/// signpost, each on the free spot nearest the gate and the path
		/// </summary>
		/// <param name="walls">The city's walls</param>
		/// <param name="side">The gate's side</param>
		/// <param name="gate">Where the gate's opening is, on the walls' line</param>
		/// <param name="start">How far out from the walls' line the farm starts</param>
		/// <param name="farmhouse">Half the farmhouse's design, across and along</param>
		/// <param name="farmhouseDoor">Which way the farmhouse's doors face in its design</param>
		/// <param name="spacing">The spacing of a crop's plants, by its key</param>
		/// <param name="taken">The ground other farms take, kept clear</param>
		/// <returns>The farm</returns>
		private static Farm LayOne(CityWalls.Plan walls, int side, Vector2 gate, float start, Vector2 farmhouse, Vector2 farmhouseDoor, System.Func<string, float> spacing, List<CityLayout.Box> taken)
		{
			Vector2 outward = CityLayout.Sides[side];
			Vector2 along = CityWalls.AxisOf(side);
			Farm farm = new Farm { Side = side, Gate = gate, Out = outward };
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
			things.Add(new Thing { Kind = Kind.Windmill, Half = WindmillHalf });
			things.Add(new Thing { Kind = Kind.Ward, Half = WardHalf });
			things.Add(new Thing { Kind = Kind.Cart, Half = CartHalf });
			things.Add(new Thing { Kind = Kind.Cart, Half = CartHalf });
			things.Add(new Thing { Kind = Kind.Signpost, Half = SignpostHalf });
			float lineAt = CityLayout.Reach(walls.Line, side);
			float pathStart = lineAt;
			List<CityLayout.Box> used = new List<CityLayout.Box>(taken);
			float farthest = lineAt + start;
			foreach (Thing thing in things)
			{
				if (!Place(thing, farm, along, lineAt + start, used, farmhouseDoor))
				{
					continue;
				}
				farm.Things.Add(thing);
				used.Add(thing.Box.Grow(Gap));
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
			return(farm);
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
		/// and to the side, beside the path, clear of what's placed - turned so a field's or pen's gate, or the
		/// farmhouse's doors, face the path
		/// </summary>
		/// <param name="thing">The thing</param>
		/// <param name="farm">Its farm, whose gate and direction are set</param>
		/// <param name="along">The direction along the walls</param>
		/// <param name="startAt">How far out from the city's middle the farm starts, along its direction out</param>
		/// <param name="used">The ground taken, grown by the gap kept</param>
		/// <param name="farmhouseDoor">Which way the farmhouse's doors face in its design</param>
		/// <returns>False when there's no room for it</returns>
		private static bool Place(Thing thing, Farm farm, Vector2 along, float startAt, List<CityLayout.Box> used, Vector2 farmhouseDoor)
		{
			float gateAlong = Vector2.Dot(farm.Gate, along);
			float pathHalf = PathWidth / 2f + Gap;
			bool found = false;
			float bestCost = float.MaxValue;
			Vector2 bestCenter = Vector2.zero;
			float bestYaw = 0f;
			CityLayout.Box bestBox = default(CityLayout.Box);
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
						if (used.Exists((CityLayout.Box other) => other.Overlaps(box)))
						{
							continue;
						}
						found = true;
						bestCost = cost;
						bestCenter = center;
						bestYaw = yaw;
						bestBox = box;
						break;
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
			return(true);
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
