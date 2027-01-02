using System.Collections.Generic;
using System.Linq;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A village's fields - each a plot fenced with stone, holding one or two square beds of crops, its gate facing the
	/// farm's middle. They're planned as the farm is generated, among its rooms, and noted on the farm's generator, then
	/// laid along with the village's paths (see FarmFields)
	/// </summary>
	/// <remarks>
	/// A plot is laid out in its own frame - across it along x, along it along z - and turned about the vertical by its
	/// yaw, the way Unity turns things. A plot of one bed is 8 meters square inside its fence and a plot of two is 8 by
	/// 16, its beds BedOffset either side of its middle, so two crops share one fence. A crop's bed only goes on ground
	/// it grows on, so a village whose biome's crops have nowhere to grow gets the best crops that grow on its ground
	/// instead
	/// </remarks>
	internal static class FarmPlots
	{
		/// <summary>
		/// On a farm's generator, its village's fields (see Write)
		/// </summary>
		public static readonly int PlotsKey = "kriona.VikingVillages.villageFields".GetStableHashCode();

		/// <summary>
		/// How far across a bed is, how long a section of fence is, and how far a two-bed plot's beds stand from its
		/// middle along it, in meters
		/// </summary>
		internal const float BedSize = 6f;
		internal const float SegmentLength = 2f;
		internal const float BedOffset = 3.5f;

		/// <summary>
		/// Half the size inside the fence of a plot of one bed and of two, across and along it, in meters - its fence
		/// stands on that line
		/// </summary>
		internal static readonly Vector2 SingleHalf = new Vector2(4f, 4f);
		internal static readonly Vector2 DoubleHalf = new Vector2(4f, 8f);

		/// <summary>
		/// How far a stone fence reaches either side of its line, and how much open ground a plot keeps around its fence
		/// for the vikings to walk around it, in meters
		/// </summary>
		internal const float FenceReach = 0.5f;
		private const float WalkMargin = 1f;

		/// <summary>
		/// Where along the side facing the farm's middle the plot's gate stands, in meters from the plot's middle
		/// </summary>
		internal const float GateAlong = 1f;

		/// <summary>
		/// How far from the farm's middle a plot keeps at the least past the plaza, and how much the ground can rise and
		/// fall under it before it's leveled, in meters
		/// </summary>
		private const float PlazaMargin = 6f;
		internal const float MaxUnevenness = 3f;

		/// <summary>
		/// How many times the ground its plots cover a farm takes in for them, for the room to place them among its rooms -
		/// enough for the smallest Plains farm to fit its lox pen, fields, hen pen and windmill around four houses
		/// </summary>
		internal const float AreaSlack = 1.7f;

		/// <summary>
		/// How far above the water a plot's ground has to be, in meters, and the least it's leveled to - in a village whose
		/// ground is raised out of the water, its ground can be as far below that as the raising lifts it
		/// </summary>
		internal const float WaterClearance = 0.3f;

		/// <summary>
		/// A field - where its middle stands, which way it's turned in degrees about the vertical, and the crop of each
		/// of its beds by key
		/// </summary>
		internal sealed class Plot
		{
			public Vector3 Center;
			public float Yaw;
			public List<string> Beds = new List<string>();
		}

		/// <summary>
		/// A spot in a field where a plant grows - where it stands, its crop's key, and whether it grows the crop's seeds
		/// </summary>
		internal struct Spot
		{
			public Vector3 Position;
			public string Crop;
			public bool Seed;
		}

		/// <summary>
		/// A section of a field's fence - where its middle stands in the plot's frame, whether it runs along the plot
		/// rather than across it, whether it's the gate, and for a pen's wall, whether it's WallLength long rather than
		/// SegmentLength
		/// </summary>
		internal struct Section
		{
			public Vector2 Local;
			public bool Along;
			public bool Gate;
			public bool Long;
		}

		/// <summary>
		/// How long a section of a pen's wall is, in meters
		/// </summary>
		internal const float WallLength = 4f;

		/// <summary>
		/// The plots planned for the farm being generated, as footprints, so its rooms placed after them keep clear
		/// </summary>
		private static readonly List<VillageLayout.Footprint> planned = new List<VillageLayout.Footprint>();

		/// <summary>
		/// Gets half the size inside the fence of a plot with a number of beds
		/// </summary>
		/// <param name="beds">How many beds it has, 1 or 2</param>
		/// <returns>Half its size across and along it, in meters</returns>
		internal static Vector2 FenceHalf(int beds)
		{
			return((beds >= 2) ? DoubleHalf : SingleHalf);
		}

		/// <summary>
		/// Gets half the ground a plot with a number of beds keeps for itself - inside its fence, the fence and the open
		/// ground around it
		/// </summary>
		/// <param name="beds">How many beds it has</param>
		/// <returns>Half its size across and along it, in meters</returns>
		internal static Vector2 ReservedHalf(int beds)
		{
			return(ReservedHalf(FenceHalf(beds)));
		}

		/// <summary>
		/// Gets half the ground a fenced field or pen keeps for itself - inside its fence, the fence and the open ground
		/// around it
		/// </summary>
		/// <param name="fenceHalf">Half its size inside its fence, across and along it, in meters</param>
		/// <returns>Half its size across and along it, in meters</returns>
		internal static Vector2 ReservedHalf(Vector2 fenceHalf)
		{
			return(new Vector2(fenceHalf.x + FenceReach + WalkMargin, fenceHalf.y + FenceReach + WalkMargin));
		}

		/// <summary>
		/// Gets where the middle of each bed of a plot stands in its frame
		/// </summary>
		/// <param name="beds">How many beds it has</param>
		/// <returns>The middles, in the order of its beds</returns>
		internal static List<Vector2> BedCenters(int beds)
		{
			if (beds >= 2)
			{
				return(new List<Vector2> { new Vector2(0f, -BedOffset), new Vector2(0f, BedOffset) });
			}
			return(new List<Vector2> { Vector2.zero });
		}

		/// <summary>
		/// Lays out the sections of a plot's stone fence, SegmentLength each, along its four sides - its gate one of those
		/// on the side across its frame's x, which faces the farm's middle, GateAlong from the middle of that side
		/// </summary>
		/// <param name="beds">How many beds it has</param>
		/// <returns>The sections</returns>
		internal static List<Section> Fence(int beds)
		{
			return(Fence(FenceHalf(beds)));
		}

		/// <summary>
		/// Lays out the sections of a fence around a rectangle, SegmentLength each, along its four sides - its gate one of
		/// those on the side across its frame's x, GateAlong from the middle of that side
		/// </summary>
		/// <param name="half">Half the size inside the fence, across and along, in meters - each a whole number of
		/// sections</param>
		/// <returns>The sections</returns>
		internal static List<Section> Fence(Vector2 half)
		{
			List<Section> sections = new List<Section>();
			for (float z = -half.y + SegmentLength / 2f; z < half.y; z += SegmentLength)
			{
				sections.Add(new Section { Local = new Vector2(half.x, z), Along = true, Gate = Mathf.Abs(z - GateAlong) < 0.01f });
				sections.Add(new Section { Local = new Vector2(-half.x, z), Along = true });
			}
			for (float x = -half.x + SegmentLength / 2f; x < half.x; x += SegmentLength)
			{
				sections.Add(new Section { Local = new Vector2(x, half.y) });
				sections.Add(new Section { Local = new Vector2(x, -half.y) });
			}
			return(sections);
		}

		/// <summary>
		/// Lays out the sections of a wall around a rectangle, the way its fence is laid out (see Fence) but with each
		/// two of a side's SegmentLength sections in a row made one WallLength section - a section left over beside the
		/// gate or at a side's end staying SegmentLength
		/// </summary>
		/// <param name="half">Half the size inside the wall, across and along, in meters - each a whole number of fence
		/// sections</param>
		/// <returns>The sections</returns>
		internal static List<Section> Walls(Vector2 half)
		{
			List<Section> fence = Fence(half);
			List<Section> walls = new List<Section>();
			foreach (List<Section> side in Sides(fence))
			{
				Section? pending = null;
				foreach (Section section in side)
				{
					if (section.Gate)
					{
						if (pending != null)
						{
							walls.Add(pending.Value);
							pending = null;
						}
						walls.Add(section);
						continue;
					}
					if (pending == null)
					{
						pending = section;
						continue;
					}
					Section joined = pending.Value;
					joined.Local = (joined.Local + section.Local) / 2f;
					joined.Long = true;
					walls.Add(joined);
					pending = null;
				}
				if (pending != null)
				{
					walls.Add(pending.Value);
				}
			}
			return(walls);
		}

		/// <summary>
		/// Leaves out the sections of a fence or wall on the side opposite its gate
		/// </summary>
		/// <param name="sections">The sections (see Fence and Walls)</param>
		/// <returns>The sections on its other three sides</returns>
		internal static List<Section> WithoutBack(List<Section> sections)
		{
			return(sections.FindAll((Section section) => !(section.Along && section.Local.x < 0f)));
		}

		/// <summary>
		/// Splits a fence's sections into its four sides, each in order along it
		/// </summary>
		/// <param name="fence">The sections (see Fence)</param>
		/// <returns>The sides</returns>
		private static List<List<Section>> Sides(List<Section> fence)
		{
			List<List<Section>> sides = new List<List<Section>>();
			foreach (IGrouping<string, Section> side in fence.GroupBy((Section section) => (section.Along ? "along " + section.Local.x : "across " + section.Local.y)))
			{
				sides.Add(side.OrderBy((Section section) => (section.Along ? section.Local.y : section.Local.x)).ToList());
			}
			return(sides);
		}

		/// <summary>
		/// Turns a point in a plot's frame by its yaw, the way Unity turns about the vertical
		/// </summary>
		/// <param name="local">The point, across along x and along along z</param>
		/// <param name="yaw">The turn, in degrees</param>
		/// <returns>The turned point</returns>
		internal static Vector3 Turn(Vector3 local, float yaw)
		{
			float radians = yaw * Mathf.Deg2Rad;
			float cos = Mathf.Cos(radians);
			float sin = Mathf.Sin(radians);
			return(new Vector3(local.x * cos + local.z * sin, local.y, -local.x * sin + local.z * cos));
		}

		/// <summary>
		/// Gets where a point in a plot's frame stands in the world, at the height of its middle
		/// </summary>
		/// <param name="plot">The plot</param>
		/// <param name="local">The point, across and along it</param>
		/// <returns>The point in the world</returns>
		internal static Vector3 ToWorld(Plot plot, Vector2 local)
		{
			return(plot.Center + Turn(new Vector3(local.x, 0f, local.y), plot.Yaw));
		}

		/// <summary>
		/// Works out the yaw that turns a plot's frame so its gate side faces a point
		/// </summary>
		/// <param name="center">The plot's middle</param>
		/// <param name="toward">The point</param>
		/// <returns>The yaw, in degrees</returns>
		internal static float YawToward(Vector3 center, Vector3 toward)
		{
			Vector3 way = toward - center;
			if (way.x * way.x + way.z * way.z < 0.0001f)
			{
				return(0f);
			}
			return(Mathf.Atan2(-way.z, way.x) * Mathf.Rad2Deg);
		}

		/// <summary>
		/// Lists every spot a plant grows in a plot's beds - rows a crop's spacing apart, some growing its seeds for a
		/// crop grown from seeds (see Crops.IsSeedSpot), or the vine spots along the fence for a vine
		/// </summary>
		/// <param name="plot">The plot</param>
		/// <returns>The spots, none for a bed whose crop isn't known</returns>
		public static List<Spot> Spots(Plot plot)
		{
			return(Spots(plot, (string key) => Crops.GrowthOf(Crops.Find(key))));
		}

		/// <summary>
		/// Lists every spot a plant grows in a plot's beds, with how each crop grows given
		/// </summary>
		/// <param name="plot">The plot</param>
		/// <param name="growthOf">How a crop grows by its key, or null when it isn't known</param>
		/// <returns>The spots</returns>
		internal static List<Spot> Spots(Plot plot, System.Func<string, Crops.Growth> growthOf)
		{
			List<Spot> spots = new List<Spot>();
			List<Vector2> centers = BedCenters(plot.Beds.Count);
			for (int bed = 0; bed < plot.Beds.Count && bed < centers.Count; bed++)
			{
				Crops.Growth growth = growthOf(plot.Beds[bed]);
				if (growth == null)
				{
					continue;
				}
				if (growth.Crop.Vine)
				{
					foreach (Vector2 vine in Crops.VineSpots)
					{
						spots.Add(new Spot { Position = ToWorld(plot, centers[bed] + vine), Crop = growth.Crop.Key });
					}
					continue;
				}
				bool seeds = (growth.SeedCost != null);
				foreach (KeyValuePair<Vector2, Vector2Int> spot in Crops.RowSpots(BedSize, growth.Spacing))
				{
					spots.Add(new Spot { Position = ToWorld(plot, centers[bed] + spot.Key), Crop = growth.Crop.Key, Seed = seeds && Crops.IsSeedSpot(growth.Crop, spot.Value.x, spot.Value.y) });
				}
			}
			return(spots);
		}

		/// <summary>
		/// Writes a village's plots for its generator's ZDO
		/// </summary>
		/// <param name="plots">The plots</param>
		/// <returns>The bytes</returns>
		internal static byte[] Write(List<Plot> plots)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(plots.Count);
			foreach (Plot plot in plots)
			{
				pkg.Write(plot.Center);
				pkg.Write(plot.Yaw);
				pkg.Write(plot.Beds.Count);
				foreach (string bed in plot.Beds)
				{
					pkg.Write(bed);
				}
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads a village's plots written by Write
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>The plots, none for null or bytes that can't be read</returns>
		internal static List<Plot> Read(byte[] bytes)
		{
			List<Plot> plots = new List<Plot>();
			if (bytes == null || bytes.Length == 0)
			{
				return(plots);
			}
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				int count = pkg.ReadInt();
				for (int i = 0; i < count; i++)
				{
					Plot plot = new Plot();
					plot.Center = pkg.ReadVector3();
					plot.Yaw = pkg.ReadSingle();
					int beds = pkg.ReadInt();
					for (int bed = 0; bed < beds; bed++)
					{
						plot.Beds.Add(pkg.ReadString());
					}
					plots.Add(plot);
				}
			}
			catch (System.Exception e)
			{
				Plugin.Log.LogWarning("Couldn't read a village's fields: " + e.Message);
			}
			return(plots);
		}

		/// <summary>
		/// Gets the plots noted on a farm's generator
		/// </summary>
		/// <param name="generator">The generator's ZDO, or null</param>
		/// <returns>The plots, none for a village without fields</returns>
		public static List<Plot> Of(ZDO generator)
		{
			return(Read((generator != null) ? generator.GetByteArray(PlotsKey) : null));
		}

		/// <summary>
		/// Works out how many beds a village's plots take for its crops, paired two to a plot except for vines, which
		/// take a plot of their own
		/// </summary>
		/// <param name="crops">The crops</param>
		/// <returns>How many beds each plot has, one entry a plot</returns>
		internal static List<int> PlotSizes(List<Crops.Crop> crops)
		{
			List<int> sizes = new List<int>();
			int rows = crops.Count((Crops.Crop crop) => !crop.Vine);
			int vines = crops.Count((Crops.Crop crop) => crop.Vine);
			for (int i = 0; i < rows / 2; i++)
			{
				sizes.Add(2);
			}
			if (rows % 2 == 1)
			{
				sizes.Add(1);
			}
			for (int i = 0; i < vines; i++)
			{
				sizes.Add(1);
			}
			return(sizes);
		}

		/// <summary>
		/// Works out how much more ground a farm takes in for the plots of its crops - the ground each keeps, with
		/// AreaSlack to spare
		/// </summary>
		/// <param name="crops">The crops it grows</param>
		/// <returns>The ground, in square meters</returns>
		internal static float ExtraArea(List<Crops.Crop> crops)
		{
			float area = 0f;
			foreach (int beds in PlotSizes(crops))
			{
				Vector2 half = ReservedHalf(beds);
				area += 4f * half.x * half.y;
			}
			return(area * AreaSlack);
		}

		/// <summary>
		/// Forgets the plots planned for the last farm, as the next is laid out
		/// </summary>
		public static void StartFarm()
		{
			planned.Clear();
		}

		/// <summary>
		/// Checks whether a footprint overlaps a plot planned for the farm being generated
		/// </summary>
		/// <param name="footprint">The footprint</param>
		/// <returns>True when it does</returns>
		public static bool OverlapsPlanned(VillageLayout.Footprint footprint)
		{
			return(planned.Exists((VillageLayout.Footprint plot) => VillageLayout.Overlaps(footprint, plot)));
		}

		/// <summary>
		/// Plans the fields of a village's farm being generated, once it has the fewest houses it needs and its big pens,
		/// and before its other farmhouses and rooms - a plot for each two of the crops its biome grows (see
		/// CropUse.Wanted), on open ground inside the fence, clear of its rooms, houses, pens, plaza and oaks, the ground
		/// even enough to level, dry and growing the crops of each of its beds - noting them on the generator. A crop of the
		/// village's own biome with no ground to grow on is made up for by the best crop that grows on the farm's ground
		/// (see CropUse.StandIns)
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="reach">How far from its middle its rooms can stand, in meters</param>
		/// <param name="plazaRadius">How far from its middle the plaza reaches, in meters</param>
		public static void Plan(DungeonGenerator generator, Vector3 middle, float reach, float plazaRadius)
		{
			int biome = VillageCooking.BiomeAt(middle);
			List<Crops.Crop> wanted = CropUse.Wanted(biome);
			if (wanted.Count == 0)
			{
				return;
			}
			List<Plot> plots = new List<Plot>();
			List<Crops.Crop> left = new List<Crops.Crop>(wanted);
			bool crowded = PlaceAll(generator, middle, reach, plazaRadius, left, int.MaxValue, plots);
			HashSet<string> placed = new HashSet<string>(plots.SelectMany((Plot plot) => plot.Beds));
			int missing = wanted.Count((Crops.Crop crop) => crop.Biome == biome && !placed.Contains(crop.Key));
			if (missing > 0)
			{
				List<Crops.Crop> standIns = CropUse.StandIns(biome, wanted.Select((Crops.Crop crop) => crop.Key).ToList());
				crowded |= PlaceAll(generator, middle, reach, plazaRadius, standIns, missing, plots);
			}
			ZDO zdo = ((generator.m_nview != null) ? generator.m_nview.GetZDO() : null);
			if (zdo != null && plots.Count > 0)
			{
				zdo.Set(PlotsKey, Write(plots));
			}
			string crops = string.Join(", ", plots.Select((Plot plot) => string.Join(" and ", plot.Beds)));
			Plugin.Log.LogInfo("Planned " + plots.Count + " fields in the farm at " + Coords.Of(middle) + " for its " + wanted.Count + " crops: " + ((plots.Count > 0) ? crops : (crowded ? "no room for any" : "none grows on its ground")));
		}

		/// <summary>
		/// Places plots for crops in order, two to a plot where a second crop grows on the ground beside the first, until
		/// a number of beds are placed - giving up on a crop with no room or ground for it
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="reach">How far from its middle its rooms can stand, in meters</param>
		/// <param name="plazaRadius">How far from its middle the plaza reaches, in meters</param>
		/// <param name="left">The crops still to place, the first first, taken off as they're placed or given up on</param>
		/// <param name="limit">The most beds to place</param>
		/// <param name="plots">The plots placed, added to</param>
		/// <returns>True when a crop that grows on some of the farm's ground was given up on for want of room</returns>
		private static bool PlaceAll(DungeonGenerator generator, Vector3 middle, float reach, float plazaRadius, List<Crops.Crop> left, int limit, List<Plot> plots)
		{
			int beds = 0;
			bool crowded = false;
			while (left.Count > 0 && beds < limit)
			{
				SpotTally tally = new SpotTally();
				Plot plot = PlaceOne(generator, middle, reach, plazaRadius, left, limit - beds, tally);
				if (plot == null)
				{
					if (tally.Total > 0 && !tally.OnlyNothingGrows)
					{
						crowded = true;
						Plugin.Log.LogInfo("Field room: no room for a field of " + left[0].Key + " in the farm at " + Coords.Of(middle) + " " + tally.Describe());
					}
					left.RemoveAt(0);
					continue;
				}
				foreach (string bed in plot.Beds)
				{
					left.RemoveAll((Crops.Crop crop) => crop.Key == bed);
				}
				beds += plot.Beds.Count;
				plots.Add(plot);
			}
			return(crowded);
		}

		/// <summary>
		/// Places a plot for the first crop left, at the spot nearest the farm's edge that fits (see SpotsOutward), facing
		/// the farm's middle - with a second bed for the next crop left that grows on the ground there, when it isn't a
		/// vine and there's room for it
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="reach">How far from its middle its rooms can stand, in meters</param>
		/// <param name="plazaRadius">How far from its middle the plaza reaches, in meters</param>
		/// <param name="left">The crops still to place</param>
		/// <param name="room">The most beds it may have</param>
		/// <param name="tally">Counts what ruled out the spots for a plot of the first crop alone</param>
		/// <returns>The plot, or null when no spot had room or ground for the first crop</returns>
		private static Plot PlaceOne(DungeonGenerator generator, Vector3 middle, float reach, float plazaRadius, List<Crops.Crop> left, int room, SpotTally tally)
		{
			Crops.Crop first = left[0];
			Crops.Growth firstGrowth = Crops.GrowthOf(first);
			if (firstGrowth == null)
			{
				return(null);
			}
			bool pairs = (!first.Vine && room >= 2 && left.Skip(1).Any((Crops.Crop crop) => !crop.Vine));
			// From the farm's edge inward, leaving the ground by the bonfire to the farmhouses still to be placed
			foreach (Vector3 spot in SpotsOutward(middle, plazaRadius + PlazaMargin, reach, reach, RandomTurn))
			{
				Vector3 point = spot;
				point.y = VillageLayout.GroundHeight(point);
				float yaw = YawToward(point, middle);
				for (int beds = (pairs ? 2 : 1); beds >= 1; beds--)
				{
					Plot plot = new Plot { Center = point, Yaw = yaw };
					List<Vector2> centers = BedCenters(beds);
					// A spot is counted once, as its smallest plot is turned down - first for what grows there, so a farm whose
					// ground the crop never grows on is told from one with no room
					SpotTally counted = ((beds == 1) ? tally : null);
					if (!GrowsAt(firstGrowth, plot, centers[0]))
					{
						counted?.Add(SpotRefusal.NothingGrows);
						continue;
					}
					if (!Fits(generator, point, yaw, ReservedHalf(beds), middle, reach, plazaRadius, MaxUnevenness, counted))
					{
						continue;
					}
					plot.Beds.Add(first.Key);
					if (beds == 2)
					{
						Crops.Crop partner = left.Skip(1).FirstOrDefault((Crops.Crop crop) => !crop.Vine && GrowsAt(Crops.GrowthOf(crop), plot, centers[1]));
						if (partner == null)
						{
							continue;
						}
						plot.Beds.Add(partner.Key);
					}
					Reserve(Footprint(point, yaw, ReservedHalf(beds)));
					return(plot);
				}
			}
			return(null);
		}

		/// <summary>
		/// How far apart the rings of spots tried for a field, pen or windmill are, about how far apart the spots on a
		/// ring are, in meters, and the fewest spots on a ring
		/// </summary>
		private const float RingStep = 3f;
		private const float RingSpacing = 4f;
		private const int RingSpotsMin = 8;

		/// <summary>
		/// Gives a ring of spots a random turn, in degrees
		/// </summary>
		/// <returns>The turn, from 0 to 360</returns>
		internal static float RandomTurn()
		{
			return(Random.Range(0f, 360f));
		}

		/// <summary>
		/// Lists the spots tried for a field, pen or windmill - on rings from a first ring out to the farm's reach, then
		/// on rings in from it to the least distance. A first ring by the farmhouses packs them in around those, and one
		/// at the reach puts them by the farm's edge
		/// </summary>
		/// <param name="middle">The farm's middle</param>
		/// <param name="inner">The least distance from the middle a spot stands at, in meters</param>
		/// <param name="start">The distance of the first ring, in meters</param>
		/// <param name="reach">The most distance from the middle a spot stands at, in meters</param>
		/// <param name="turn">Gives each ring the angle its first spot stands at, in degrees</param>
		/// <returns>The spots, level with the middle, in the order they're tried</returns>
		internal static List<Vector3> SpotsOutward(Vector3 middle, float inner, float start, float reach, System.Func<float> turn)
		{
			List<Vector3> spots = new List<Vector3>();
			foreach (float distance in RingDistances(inner, start, reach))
			{
				int count = RingSpots(distance);
				float first = turn();
				for (int i = 0; i < count; i++)
				{
					float angle = (first + i * 360f / count) * Mathf.Deg2Rad;
					spots.Add(middle + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * distance);
				}
			}
			return(spots);
		}

		/// <summary>
		/// Lists the distances of the rings spots are tried on (see SpotsOutward) - from the first ring out to the reach,
		/// RingStep apart, then in from it to the least distance. A first ring outside that range is moved into it
		/// </summary>
		/// <param name="inner">The least distance, in meters</param>
		/// <param name="start">The distance of the first ring, in meters</param>
		/// <param name="reach">The most distance, in meters</param>
		/// <returns>The distances, in the order they're tried, none when the reach is short of the least distance</returns>
		internal static List<float> RingDistances(float inner, float start, float reach)
		{
			List<float> distances = new List<float>();
			if (reach < inner)
			{
				return(distances);
			}
			start = Mathf.Clamp(start, inner, reach);
			for (float distance = start; distance <= reach; distance += RingStep)
			{
				distances.Add(distance);
			}
			for (float distance = start - RingStep; distance >= inner; distance -= RingStep)
			{
				distances.Add(distance);
			}
			return(distances);
		}

		/// <summary>
		/// Works out how many spots are tried on a ring - about RingSpacing apart around it, and at least RingSpotsMin
		/// </summary>
		/// <param name="distance">The ring's distance from the farm's middle, in meters</param>
		/// <returns>The number of spots</returns>
		internal static int RingSpots(float distance)
		{
			return(Mathf.Max(RingSpotsMin, Mathf.CeilToInt(2f * Mathf.PI * distance / RingSpacing)));
		}

		/// <summary>
		/// Notes the ground a field or pen of the farm being generated keeps for itself, so what's placed after keeps
		/// clear of it
		/// </summary>
		/// <param name="footprint">The ground it keeps</param>
		internal static void Reserve(VillageLayout.Footprint footprint)
		{
			planned.Add(footprint);
		}

		/// <summary>
		/// Gets the ground a field or pen keeps for itself, as a footprint
		/// </summary>
		/// <param name="center">Its middle</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">Half the ground it keeps, across and along it, in meters</param>
		/// <returns>The footprint</returns>
		internal static VillageLayout.Footprint Footprint(Vector3 center, float yaw, Vector2 half)
		{
			return(new VillageLayout.Footprint { Center = center, Rotation = Quaternion.Euler(0f, yaw, 0f), Half = half });
		}

		/// <summary>
		/// Checks whether a field or pen fits where it stands - all of it inside the farm's reach, clear of its plaza, the
		/// rooms and houses placed, the other fields and pens, the oaks and the game's locations standing around it (see
		/// FarmNearbyLocations), on ground even enough to level, high enough above the water (see LowestGround) and not
		/// ground that burns
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="center">Its middle</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">Half the ground it keeps, across and along it, in meters</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="reach">How far from its middle its rooms can stand, in meters</param>
		/// <param name="plazaRadius">How far from its middle the plaza reaches, in meters</param>
		/// <param name="unevenness">How much its ground can rise and fall, in meters</param>
		/// <param name="tally">Counts what's in the way when it doesn't fit, or null to leave it uncounted</param>
		/// <returns>True when it fits</returns>
		internal static bool Fits(DungeonGenerator generator, Vector3 center, float yaw, Vector2 half, Vector3 middle, float reach, float plazaRadius, float unevenness, SpotTally tally)
		{
			SpotRefusal refusal = RefusalAt(generator, center, yaw, half, middle, reach, plazaRadius, unevenness, out float rise);
			if (refusal == SpotRefusal.None)
			{
				return(true);
			}
			tally?.Add(refusal, rise);
			return(false);
		}

		/// <summary>
		/// Finds the first thing that keeps a field or pen from fitting where it stands (see Fits)
		/// </summary>
		/// <param name="generator">The farm's generator</param>
		/// <param name="center">Its middle</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">Half the ground it keeps, across and along it, in meters</param>
		/// <param name="middle">The farm's middle</param>
		/// <param name="reach">How far from its middle its rooms can stand, in meters</param>
		/// <param name="plazaRadius">How far from its middle the plaza reaches, in meters</param>
		/// <param name="unevenness">How much its ground can rise and fall, in meters</param>
		/// <param name="rise">Set to how far its ground rises and falls, in meters, or 0 when something else is in the way
		/// first</param>
		/// <returns>What's in the way, or None when it fits</returns>
		private static SpotRefusal RefusalAt(DungeonGenerator generator, Vector3 center, float yaw, Vector2 half, Vector3 middle, float reach, float plazaRadius, float unevenness, out float rise)
		{
			rise = 0f;
			VillageLayout.Footprint footprint = Footprint(center, yaw, half);
			if (VillageLayout.Within(footprint, middle, plazaRadius))
			{
				return(SpotRefusal.Plaza);
			}
			if (OverlapsPlanned(footprint))
			{
				return(SpotRefusal.Plot);
			}
			if (VillageLayout.OverlapsHouse(footprint))
			{
				return(SpotRefusal.House);
			}
			if (VillageOaks.CrowdsField(footprint))
			{
				return(SpotRefusal.Oak);
			}
			if (FarmNearbyLocations.Crowds(footprint))
			{
				return(SpotRefusal.Location);
			}
			if (DungeonGenerator.m_placedRooms.Exists((Room room) => room != null && VillageLayout.Overlaps(footprint, VillageLayout.RoomFootprint(room, room.transform.position, room.transform.rotation))))
			{
				return(SpotRefusal.Room);
			}
			float low = float.MaxValue;
			float high = float.MinValue;
			for (int x = -1; x <= 1; x++)
			{
				for (int z = -1; z <= 1; z++)
				{
					Vector3 point = center + Turn(new Vector3(x * half.x, 0f, z * half.y), yaw);
					if (Utils.DistanceXZ(point, middle) > reach)
					{
						return(SpotRefusal.PastEdge);
					}
					if (DangerousGround.IsDangerous(point))
					{
						return(SpotRefusal.Burning);
					}
					float height = VillageLayout.GroundHeight(point);
					low = Mathf.Min(low, height);
					high = Mathf.Max(high, height);
				}
			}
			float water = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : 0f);
			rise = high - low;
			if (low <= LowestGround(water, VillagePaths.RaisesGround(VillageCooking.GameBiomeAt(middle))))
			{
				return(SpotRefusal.TooLow);
			}
			return((rise <= unevenness) ? SpotRefusal.None : SpotRefusal.Uneven);
		}

		/// <summary>
		/// Works out how low a field's or pen's ground can be and still have it placed - WaterClearance above the water,
		/// or as far below that as the raising lifts it in a village whose ground is raised out of the water, since it's
		/// leveled no lower than WaterClearance above the water (see FarmFields.LevelHeight)
		/// </summary>
		/// <param name="water">The water's height</param>
		/// <param name="raised">True when the village's ground is raised out of the water</param>
		/// <returns>The height its lowest ground has to be above</returns>
		internal static float LowestGround(float water, bool raised)
		{
			return(water + WaterClearance - (raised ? VillagePaths.MaxFlatten : 0f));
		}

		/// <summary>
		/// Checks whether a crop grows on all the ground of a bed of a plot - its middle and corners
		/// </summary>
		/// <param name="growth">How the crop grows, or null</param>
		/// <param name="plot">The plot</param>
		/// <param name="bed">The bed's middle in the plot's frame</param>
		/// <returns>True when it does</returns>
		private static bool GrowsAt(Crops.Growth growth, Plot plot, Vector2 bed)
		{
			if (growth == null || WorldGenerator.instance == null)
			{
				return(false);
			}
			float half = BedSize / 2f;
			for (int x = -1; x <= 1; x++)
			{
				for (int z = -1; z <= 1; z++)
				{
					Vector3 point = ToWorld(plot, bed + new Vector2(x * half, z * half));
					if (!Crops.GrowsOn(growth.Grows, growth.Heat, growth.Cold, WorldGenerator.instance.GetBiome(point)))
					{
						return(false);
					}
				}
			}
			return(true);
		}
	}
}
