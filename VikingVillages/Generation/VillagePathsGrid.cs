using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The grid each path is found on, steering around what blocks it (see Grid)
	/// </summary>
	internal static partial class VillagePaths
	{
		/// <summary>
		/// The ground across a village, in cells, with what's blocked and what costs more to walk through
		/// </summary>
		internal partial class Grid
		{
			private readonly Vector3 origin;
			private readonly float waterLevel;
			private readonly int width;
			private readonly int depth;
			private readonly float[] heights;
			private readonly bool[] blocked;
			private readonly bool[] wet;
			private readonly float[] extra;

			/// <summary>
			/// The cells of ground that burns whoever stands on it, which count as wet however high they're raised
			/// </summary>
			private readonly bool[] burning;

			/// <summary>
			/// The cells under something a path steers around, the water a bridge can cross, and the water under a
			/// bridge already found
			/// </summary>
			private readonly bool[] solid;
			private readonly bool[] bridgeable;
			private readonly bool[] bridged;
			private readonly bool[] onPath;

			/// <summary>
			/// The cells under something blocked by its reach rather than its shape - a portal's site, the ground kept
			/// around the fire, a torch, or an object with nothing solid to measure
			/// </summary>
			private readonly bool[] kept;

			/// <summary>
			/// How far the ground at each cell was moved by flattening, in meters
			/// </summary>
			private readonly float[] changes;

			/// <summary>
			/// The cells under the blueprint buildings' ground floors, and the cells whose height the blueprint buildings
			/// set, under and right around them, which the ground around anything else is fitted without moving
			/// </summary>
			private readonly bool[] underFloor;
			private readonly bool[] settled;

			/// <summary>
			/// The widest water a bridge crosses, from bank to bank, in meters
			/// </summary>
			private readonly float spanMax;

			/// <summary>
			/// Checks whether a spot on the ground is fenced in, where nothing the whole village uses is put
			/// </summary>
			internal System.Func<Vector3, bool> FencedIn = Village.FencedIn;

			/// <summary>
			/// Reads the world's ground across an area, blocking the water, and the Ashlands' lava and the boiling sea
			/// around it as water too, for the bridges of a village's floor piece to cross (see BridgePieceAt)
			/// </summary>
			/// <param name="min">The area's lowest corner</param>
			/// <param name="max">The area's highest corner</param>
			/// <param name="farm">Where the village's farm stands</param>
			public Grid(Vector3 min, Vector3 max, Vector3 farm) : this(min, max, ZoneSystem.instance.m_waterLevel, (Vector3 point) => ZoneSystem.instance.GetGroundHeight(point), DangerousGround.IsDangerous, BridgeSpanOf(BridgePieceAt(farm)))
			{
			}

			/// <summary>
			/// Reads the ground across an area from the height of the ground at each cell, blocking the water, for wood
			/// bridges to cross
			/// </summary>
			/// <param name="min">The area's lowest corner</param>
			/// <param name="max">The area's highest corner</param>
			/// <param name="waterLevel">The water's height</param>
			/// <param name="groundHeight">The ground's height at a point</param>
			internal Grid(Vector3 min, Vector3 max, float waterLevel, System.Func<Vector3, float> groundHeight) : this(min, max, waterLevel, groundHeight, null, BridgeSpanMax)
			{
			}

			/// <summary>
			/// Reads the ground across an area from the height of the ground at each cell, blocking the water and the
			/// ground that burns whoever stands on it, which paths cross and bridge the way they do the water
			/// </summary>
			/// <param name="min">The area's lowest corner</param>
			/// <param name="max">The area's highest corner</param>
			/// <param name="waterLevel">The water's height</param>
			/// <param name="groundHeight">The ground's height at a point</param>
			/// <param name="dangerous">Whether standing on the ground at a point burns, or null when none does</param>
			/// <param name="spanMax">The widest water a bridge crosses, from bank to bank, in meters</param>
			internal Grid(Vector3 min, Vector3 max, float waterLevel, System.Func<Vector3, float> groundHeight, System.Func<Vector3, bool> dangerous, float spanMax)
			{
				this.waterLevel = waterLevel;
				this.spanMax = spanMax;
				// The cells sit on whole meters, where the terrain's vertices are
				origin = new Vector3(Mathf.Floor(min.x), 0f, Mathf.Floor(min.z));
				width = Mathf.CeilToInt((max.x - origin.x) / CellSize) + 1;
				depth = Mathf.CeilToInt((max.z - origin.z) / CellSize) + 1;
				heights = new float[width * depth];
				blocked = new bool[width * depth];
				wet = new bool[width * depth];
				burning = new bool[width * depth];
				solid = new bool[width * depth];
				bridgeable = new bool[width * depth];
				bridged = new bool[width * depth];
				extra = new float[width * depth];
				onPath = new bool[width * depth];
				kept = new bool[width * depth];
				changes = new float[width * depth];
				underFloor = new bool[width * depth];
				settled = new bool[width * depth];
				for (int z = 0; z < depth; z++)
				{
					for (int x = 0; x < width; x++)
					{
						int index = z * width + x;
						float height = groundHeight(Position(x, z, 0f));
						heights[index] = height;
						burning[index] = (dangerous != null && dangerous(Position(x, z, height)));
						wet[index] = (height < waterLevel + WetHeight || burning[index]);
						blocked[index] = wet[index];
					}
				}
			}

			/// <summary>
			/// Blocks the cells under what a path steers around and makes the cells close around it cost more, and makes
			/// the cells under clutter cost more
			/// </summary>
			/// <param name="blockers">The objects around the village</param>
			public void Mark(List<Blocker> blockers)
			{
				foreach (Blocker blocker in blockers)
				{
					if (blocker.Kind == Kind.Avoid && blocker.Colliders != null && blocker.Colliders.Count > 0)
					{
						MarkShape(blocker);
						continue;
					}
					float reach = blocker.Radius + ((blocker.Kind == Kind.Avoid) ? PathClearance : 0f);
					int minX = Mathf.Max(0, Mathf.FloorToInt((blocker.Center.x - reach - origin.x) / CellSize));
					int maxX = Mathf.Min(width - 1, Mathf.CeilToInt((blocker.Center.x + reach - origin.x) / CellSize));
					int minZ = Mathf.Max(0, Mathf.FloorToInt((blocker.Center.z - reach - origin.z) / CellSize));
					int maxZ = Mathf.Min(depth - 1, Mathf.CeilToInt((blocker.Center.z + reach - origin.z) / CellSize));
					for (int z = minZ; z <= maxZ; z++)
					{
						for (int x = minX; x <= maxX; x++)
						{
							if (Utils.DistanceXZ(Position(x, z, 0f), blocker.Center) > reach)
							{
								continue;
							}
							int index = z * width + x;
							if (blocker.Kind == Kind.Clear)
							{
								extra[index] = Mathf.Max(extra[index], ClutterCost);
							}
							else if (Utils.DistanceXZ(Position(x, z, 0f), blocker.Center) <= blocker.Radius)
							{
								blocked[index] = true;
								solid[index] = true;
								kept[index] = true;
							}
							else
							{
								extra[index] = Mathf.Max(extra[index], ClearanceCost);
							}
						}
					}
				}
			}

			/// <summary>
			/// Works out flatter ground for the village - each cell moved toward the blurred ground around it, pulled
			/// part of the way toward the village's average height, fully near the farm's middle and its houses and
			/// fading out away from them, and left alone right around building pieces and under water. In front of a
			/// house's doors it climbs or drops to the ground at the door no steeper than DoorSlope (see EasedToDoor).
			/// Low ground at the water's edge that it raises high enough is dry ground for the paths
			/// </summary>
			/// <param name="farm">The farm's middle</param>
			/// <param name="houses">The village's houses, their doors found</param>
			/// <param name="blockers">The objects around the village</param>
			public void Flatten(Vector3 farm, List<House> houses, List<Blocker> blockers)
			{
				int count = width * depth;
				float[] weight = new float[count];
				double sum = 0d;
				double total = 0d;
				for (int z = 0; z < depth; z++)
				{
					for (int x = 0; x < width; x++)
					{
						int index = z * width + x;
						Vector3 point = Position(x, z, 0f);
						float w = Falloff(Utils.DistanceXZ(point, farm), FarmFlatCore, FarmFlatFade);
						foreach (House house in houses)
						{
							w = Mathf.Max(w, Falloff(Utils.DistanceXZ(point, house.Center), HouseFlatCore, HouseFlatFade));
						}
						float edge = Mathf.Min(Mathf.Min(x, width - 1 - x), Mathf.Min(z, depth - 1 - z)) * CellSize;
						w *= Mathf.Clamp01(edge / EdgeFade);
						if (heights[index] < waterLevel)
						{
							w = 0f;
						}
						weight[index] = w;
						sum += heights[index] * w;
						total += w;
					}
				}
				if (total <= 0d)
				{
					return;
				}
				float mean = (float)(sum / total);
				float[] blurred = Blur(heights, Mathf.RoundToInt(FlatBlur / CellSize));
				float[] near = StructureDistance(blockers);
				// Each door with the ground under it as it stands, which is never flattened since a door is a building piece
				List<Vector3> doorsteps = new List<Vector3>();
				foreach (House house in houses)
				{
					if (house.Doors == null)
					{
						continue;
					}
					foreach (Vector3 door in house.Doors)
					{
						int cell = Cell(door);
						if (cell >= 0)
						{
							doorsteps.Add(new Vector3(door.x, heights[cell], door.z));
						}
					}
				}
				float doorReach = MaxFlatten / DoorSlope + StructureKeep;
				for (int i = 0; i < count; i++)
				{
					float keep = Mathf.Clamp01((near[i] - StructureKeep) / StructureFade);
					float strength = weight[i] * keep * FlatStrength;
					if (strength <= 0f)
					{
						continue;
					}
					float target = Mathf.Lerp(blurred[i], mean, FlatMeanPull);
					float change = AboveWater(heights[i], Mathf.Clamp((target - heights[i]) * strength, -MaxFlatten, MaxFlatten), waterLevel);
					Vector3 point = Position(i % width, i / width, 0f);
					foreach (Vector3 doorstep in doorsteps)
					{
						float distance = Utils.DistanceXZ(point, doorstep);
						if (distance < doorReach)
						{
							change = EasedToDoor(heights[i], change, doorstep.y, distance);
						}
					}
					changes[i] = change;
					heights[i] += change;
					if (change > 0f && !burning[i] && heights[i] >= waterLevel + WetHeight - RaisedSlack)
					{
						wet[i] = false;
						blocked[i] = false;
					}
				}
			}

			/// <summary>
			/// Raises a village's ground out of the water, as in the Swamp or the Plains by the sea - ground lower than
			/// WaterClearance above the water is raised to it, fully near the farm's middle and its houses and fading out
			/// away from them, so the raised ground slopes back down into the water, left alone right around building pieces
			/// the way flattening is, and by no more than MaxFlatten. A cell raised out of the water is no longer water for the paths, so they cross
			/// it rather than bridge it. A pocket of water the raising cuts off from the rest - like the end of a river the
			/// raised ground has dammed - is then filled up to the ground around it (see FillPockets). The ground kept clear
			/// of houses in the middle (see VillageLayout.PlazaRadius) is raised fully right up to the houses around it, so
			/// the bonfire and the vikings gathered at it have dry ground
			/// </summary>
			/// <param name="farm">The farm's middle</param>
			/// <param name="houses">The village's houses</param>
			/// <param name="blockers">The objects around the village</param>
			/// <returns>How many cells were raised</returns>
			public int RaiseOutOfWater(Vector3 farm, List<House> houses, List<Blocker> blockers)
			{
				float[] near = StructureDistance(blockers);
				bool[] reached = new bool[heights.Length];
				int raised = 0;
				for (int z = 0; z < depth; z++)
				{
					for (int x = 0; x < width; x++)
					{
						int index = z * width + x;
						Vector3 point = Position(x, z, 0f);
						float w = Falloff(Utils.DistanceXZ(point, farm), FarmFlatCore, FarmFlatFade);
						foreach (House house in houses)
						{
							w = Mathf.Max(w, Falloff(Utils.DistanceXZ(point, house.Center), HouseFlatCore, HouseFlatFade));
						}
						float edge = Mathf.Min(Mathf.Min(x, width - 1 - x), Mathf.Min(z, depth - 1 - z)) * CellSize;
						bool plaza = (near[index] > StructureKeep && Utils.DistanceXZ(point, farm) <= VillageLayout.PlazaRadius);
						w *= Mathf.Clamp01(edge / EdgeFade) * (plaza ? 1f : Mathf.Clamp01((near[index] - StructureKeep) / StructureFade));
						reached[index] = (w > 0f);
						float change = RaisedOutOfWater(heights[index], w, waterLevel);
						if (change <= 0f)
						{
							continue;
						}
						changes[index] += change;
						heights[index] += change;
						raised++;
						if (heights[index] >= waterLevel + WetHeight - RaisedSlack)
						{
							wet[index] = false;
							blocked[index] = false;
						}
					}
				}
				return(raised + FillPockets(reached));
			}

			/// <summary>
			/// Fills the hollows left where tar was cleared from a village's ground (see ClearTar) - every cell inside the
			/// square the tar covered is raised to the lowest ground at the square's edge, though no cell moves more than
			/// TerrainChangeMost from where the world made it, so a hollow deeper than that is left shallower
			/// </summary>
			/// <param name="hollows">Where the tar lay</param>
			/// <returns>How many cells were raised</returns>
			public int FillHollows(List<Hollow> hollows)
			{
				int filled = 0;
				foreach (Hollow hollow in hollows)
				{
					int x0 = Mathf.Max(0, Mathf.FloorToInt((hollow.Center.x - hollow.Half - origin.x) / CellSize));
					int x1 = Mathf.Min(width - 1, Mathf.CeilToInt((hollow.Center.x + hollow.Half - origin.x) / CellSize));
					int z0 = Mathf.Max(0, Mathf.FloorToInt((hollow.Center.z - hollow.Half - origin.z) / CellSize));
					int z1 = Mathf.Min(depth - 1, Mathf.CeilToInt((hollow.Center.z + hollow.Half - origin.z) / CellSize));
					if (x1 - x0 < 2 || z1 - z0 < 2)
					{
						continue;
					}
					float rim = float.MaxValue;
					for (int z = z0; z <= z1; z++)
					{
						for (int x = x0; x <= x1; x++)
						{
							if (x == x0 || x == x1 || z == z0 || z == z1)
							{
								rim = Mathf.Min(rim, heights[z * width + x]);
							}
						}
					}
					for (int z = z0 + 1; z < z1; z++)
					{
						for (int x = x0 + 1; x < x1; x++)
						{
							int index = z * width + x;
							float change = Mathf.Min(rim - heights[index], TerrainChangeMost - changes[index]);
							if (change <= 0f)
							{
								continue;
							}
							changes[index] += change;
							heights[index] += change;
							filled++;
						}
					}
				}
				return(filled);
			}

			/// <summary>
			/// Fills the pockets of water the raising cut off - each patch of ground still below WaterClearance above the
			/// water, joined only to itself, that reaches no edge of the grid and that the raising reached part of - up to the
			/// lowest ground around it, though no cell moves more than TerrainChangeMost from where the world made it, as
			/// far as the game lets terrain move, so a pocket deeper than that is left shallower rather than filled
			/// </summary>
			/// <param name="reached">Whether the raising reached each cell</param>
			/// <returns>How many cells were filled</returns>
			private int FillPockets(bool[] reached)
			{
				float low = waterLevel + WaterClearance;
				bool[] seen = new bool[heights.Length];
				int filled = 0;
				for (int start = 0; start < heights.Length; start++)
				{
					if (seen[start] || heights[start] >= low)
					{
						continue;
					}
					List<int> pocket = new List<int>();
					Queue<int> next = new Queue<int>();
					next.Enqueue(start);
					seen[start] = true;
					bool open = false;
					bool touched = false;
					float rim = float.MaxValue;
					while (next.Count > 0)
					{
						int index = next.Dequeue();
						pocket.Add(index);
						touched |= reached[index];
						int x = index % width;
						int z = index / width;
						if (x == 0 || z == 0 || x == width - 1 || z == depth - 1)
						{
							open = true;
						}
						foreach (int neighbor in new[] { (x > 0) ? index - 1 : -1, (x < width - 1) ? index + 1 : -1, (z > 0) ? index - width : -1, (z < depth - 1) ? index + width : -1 })
						{
							if (neighbor < 0)
							{
								continue;
							}
							if (heights[neighbor] >= low)
							{
								rim = Mathf.Min(rim, heights[neighbor]);
							}
							else if (!seen[neighbor])
							{
								seen[neighbor] = true;
								next.Enqueue(neighbor);
							}
						}
					}
					if (open || !touched || rim == float.MaxValue)
					{
						continue;
					}
					foreach (int index in pocket)
					{
						float change = Mathf.Min(rim - heights[index], TerrainChangeMost - changes[index]);
						if (change <= 0f)
						{
							continue;
						}
						changes[index] += change;
						heights[index] += change;
						filled++;
						if (heights[index] >= waterLevel + WetHeight - RaisedSlack)
						{
							wet[index] = false;
							blocked[index] = false;
						}
					}
				}
				return(filled);
			}

			/// <summary>
			/// Works out how far a cell of a village's ground is raised out of the water (see RaiseOutOfWater) - up to
			/// WaterClearance above it, by the share it's raised by, and no more than MaxFlatten
			/// </summary>
			/// <param name="height">The ground's height</param>
			/// <param name="weight">How fully it's raised, from 1 near the farm and its houses to 0 away from them</param>
			/// <param name="waterLevel">The water's height</param>
			/// <returns>How far it's raised, or 0 when it's high enough already</returns>
			internal static float RaisedOutOfWater(float height, float weight, float waterLevel)
			{
				float target = waterLevel + WaterClearance;
				if (height >= target || weight <= 0f)
				{
					return(0f);
				}
				return(Mathf.Min((target - height) * Mathf.Clamp01(weight), MaxFlatten));
			}

			/// <summary>
			/// Keeps flattening from lowering dry ground into the water, as it could on low ground like the Plains' by the
			/// sea - ground lowered stops WaterClearance above the water, and ground already that low isn't lowered at all,
			/// though it can still be raised
			/// </summary>
			/// <param name="height">The ground's height</param>
			/// <param name="change">How far flattening would move it, in meters - lower for less than 0</param>
			/// <param name="waterLevel">The water's height</param>
			/// <returns>How far it's moved</returns>
			internal static float AboveWater(float height, float change, float waterLevel)
			{
				if (change >= 0f)
				{
					return(change);
				}
				return(Mathf.Max(change, Mathf.Min(0f, waterLevel + WaterClearance - height)));
			}

			/// <summary>
			/// Finds how far flattening moved the ground at a point
			/// </summary>
			/// <param name="point">The point</param>
			/// <param name="change">How far it moved, in meters</param>
			/// <returns>False when the point is off the grid</returns>
			public bool TryGetChange(Vector3 point, out float change)
			{
				int cell = Cell(point);
				change = ((cell >= 0) ? changes[cell] : 0f);
				return(cell >= 0);
			}

			/// <summary>
			/// Eases how far flattening moves a cell of ground near a door, so the ground in front of the door climbs or
			/// drops to the ground at the door no steeper than DoorSlope - it only ever takes back part of the change,
			/// never moving the ground past where it stood or farther than flattening would
			/// </summary>
			/// <param name="height">The cell's height before flattening</param>
			/// <param name="change">How far flattening moves it, in meters</param>
			/// <param name="doorstep">The height of the ground at the door</param>
			/// <param name="distance">How far the cell is from the door across the ground, in meters</param>
			/// <returns>How far it's moved, in meters</returns>
			internal static float EasedToDoor(float height, float change, float doorstep, float distance)
			{
				float rise = DoorSlope * distance;
				return(Mathf.Clamp(change, Mathf.Min(0f, doorstep - rise - height), Mathf.Max(0f, doorstep + rise - height)));
			}

			/// <summary>
			/// Fits the ground around a village's blueprint buildings to their ground floors - level with where the ground
			/// meets a floor (see GroundFloor.Level) out to FloorLevelMargin past its edge, the lowest floor's where two
			/// meet, and anywhere else inside a building's footprint level with where it meets its nearest ground floor (see
			/// InsideLevel), in front of each door to the outside climbing or dropping to its floor no steeper than
			/// DoorRampSlope (see FittedToDoor), and past those and the footprints banking
			/// back to the ground no steeper than FloorBankSlope (see FittedToFloor), with the creases where those start and
			/// stop rounded off (see SoftenCreases). The ground under the floors is left to
			/// be leveled to them once the ground is reshaped (see LevelUnderFloors), and the ground right around any other
			/// building piece is left as it is. Ground raised out of the water is no longer water for the paths, and ground
			/// lowered into it is
			/// </summary>
			/// <param name="floors">The ground floors</param>
			/// <param name="doors">Their doors to the outside</param>
			/// <param name="others">The objects around the village that aren't part of its blueprint buildings</param>
			/// <returns>How many cells it moved</returns>
			public int FitToFloors(List<GroundFloor> floors, List<FloorDoor> doors, List<Blocker> others)
			{
				if (floors.Count == 0)
				{
					return(0);
				}
				float[] near = StructureDistance(others);
				float bankReach = FloorLevelMargin + TerrainChangeMost / FloorBankSlope;
				float doorReach = FloorLevelMargin + TerrainChangeMost / DoorRampSlope;
				float[] fitted = (float[])heights.Clone();
				bool[] sloped = new bool[heights.Length];
				List<FlooredBuilding> buildings = FlooredBuilding.Group(floors);
				float[] depths = new float[buildings.Count];
				// Most cells already lie within the slope of every bank, so a floor is only measured to where its box is close
				// enough for the distance to change the cell's height
				FloorDistances distances = new FloorDistances(floors, buildings, bankReach);
				for (int i = 0; i < heights.Length; i++)
				{
					if (near[i] <= StructureKeep)
					{
						continue;
					}
					Vector3 point = Position(i % width, i / width, 0f);
					bool reached = distances.MoveTo(point);
					bool under = false;
					float level = float.MaxValue;
					for (int f = 0; reached && f < floors.Count && !under; f++)
					{
						if (distances.Least(f) > FloorLevelMargin)
						{
							continue;
						}
						under = (distances.Outside(f) <= UnderTolerance);
						if (distances.Outside(f) <= FloorLevelMargin)
						{
							level = Mathf.Min(level, floors[f].Level);
						}
					}
					if (under)
					{
						underFloor[i] = true;
						settled[i] = true;
						continue;
					}
					if (level == float.MaxValue)
					{
						for (int b = 0; b < buildings.Count; b++)
						{
							depths[b] = Village.HouseDepth(buildings[b].House, point);
						}
						level = InsideLevel(floors, distances, buildings, depths);
					}
					float height = heights[i];
					if (level < float.MaxValue)
					{
						height = level;
						settled[i] = true;
					}
					else
					{
						sloped[i] = true;
						foreach (FloorDoor door in doors)
						{
							Vector3 offset = point - door.Position;
							float forward = offset.x * door.Out.x + offset.z * door.Out.z;
							if (forward >= 0f && forward <= doorReach)
							{
								height = FittedToDoor(height, door.Position.y, forward, Mathf.Abs(offset.z * door.Out.x - offset.x * door.Out.z));
							}
						}
						// The banks come last, so a door's ramp crossing another building's bank never leaves a step at the
						// edge of that building's leveled ground
						for (int f = 0; reached && f < floors.Count; f++)
						{
							if (distances.Least(f) < bankReach && !WithinBank(height, floors[f].Level, floors[f].Level, distances.Least(f)) && distances.Outside(f) < bankReach)
							{
								height = FittedToFloor(height, floors[f].Level, distances.Outside(f));
							}
						}
						// The ground inside a footprint is level, so it banks from the footprint's edge as well
						for (int b = 0; b < buildings.Count; b++)
						{
							float beyond = -depths[b] + FloorLevelMargin;
							if (beyond < bankReach && !WithinBank(height, buildings[b].Low, buildings[b].High, beyond))
							{
								height = FittedToFloor(height, BuildingLevel(floors, distances, buildings[b]), beyond);
							}
						}
					}
					fitted[i] = height;
				}
				SoftenCreases(fitted, SlopesMoved(heights, fitted, sloped, width, depth), underFloor, width, depth, CreasePasses);
				return(MoveTo(fitted));
			}

			/// <summary>
			/// Fits the ground around a village's fields, pens and windmill to the flat ground each is leveled to (see
			/// FarmFields.Level) - level across each, at the height it'll be leveled at (see FarmFields.MiddleHeight), and
			/// past its edges banking back to the ground no steeper than FloorBankSlope, with the creases rounded off (see
			/// SoftenCreases). The ground of the blueprint buildings and right around any other building piece is left as it
			/// is
			/// </summary>
			/// <param name="plots">The ground leveled for each, as a house's footprint is noted</param>
			/// <param name="others">The objects around the village that aren't part of its blueprint buildings</param>
			/// <returns>How many cells it moved</returns>
			public int FitToPlots(List<House> plots, List<Blocker> others)
			{
				if (plots.Count == 0)
				{
					return(0);
				}
				float[] levels = new float[plots.Count];
				for (int p = 0; p < plots.Count; p++)
				{
					levels[p] = PlotLevel(plots[p]);
				}
				float[] near = StructureDistance(others);
				float[] fitted = (float[])heights.Clone();
				bool[] sloped = new bool[heights.Length];
				for (int i = 0; i < heights.Length; i++)
				{
					Vector3 point = Position(i % width, i / width, 0f);
					float height = heights[i];
					bool inside = false;
					for (int p = 0; p < plots.Count && !inside; p++)
					{
						float beyond = -Village.HouseDepth(plots[p], point);
						inside = (beyond <= 0f);
						height = (inside ? levels[p] : FittedToFloor(height, levels[p], beyond + FloorLevelMargin));
					}
					if (!inside)
					{
						if (settled[i] || near[i] <= StructureKeep)
						{
							continue;
						}
						sloped[i] = true;
					}
					fitted[i] = height;
				}
				SoftenCreases(fitted, SlopesMoved(heights, fitted, sloped, width, depth), underFloor, width, depth, CreasePasses);
				return(MoveTo(fitted));
			}

			/// <summary>
			/// Works out the height a field, pen or windmill is leveled at, from the ground at its middle, its sides and its
			/// corners inside its fence, as FarmFields.LevelHeight does
			/// </summary>
			/// <param name="plot">The ground leveled for it, out past its fence</param>
			/// <returns>The height</returns>
			private float PlotLevel(House plot)
			{
				Vector2 half = plot.Half - new Vector2(FarmFields.LevelReach, FarmFields.LevelReach);
				List<float> found = new List<float>();
				for (int x = -1; x <= 1; x++)
				{
					for (int z = -1; z <= 1; z++)
					{
						int cell = Cell(VillageBarrels.HouseWorld(plot, new Vector2(x * half.x, z * half.y)));
						found.Add((cell >= 0) ? heights[cell] : plot.Center.y);
					}
				}
				return(FarmFields.MiddleHeight(found, waterLevel));
			}

			/// <summary>
			/// Moves the ground to the heights it was fitted to, leaving cells that would move less than MinFlatten. Ground
			/// raised out of the water is no longer water for the paths, and ground lowered into it is
			/// </summary>
			/// <param name="fitted">Each cell's height once fitted</param>
			/// <returns>How many cells it moved</returns>
			private int MoveTo(float[] fitted)
			{
				int moved = 0;
				for (int i = 0; i < heights.Length; i++)
				{
					float height = fitted[i];
					float change = height - heights[i];
					if (Mathf.Abs(change) < MinFlatten)
					{
						continue;
					}
					changes[i] += change;
					heights[i] = height;
					moved++;
					if (change > 0f && height >= waterLevel + WetHeight - RaisedSlack)
					{
						wet[i] = false;
						blocked[i] = false;
					}
					else if (change < 0f && height < waterLevel + WetHeight)
					{
						wet[i] = true;
						blocked[i] = true;
					}
				}
				return(moved);
			}

			/// <summary>
			/// Works out the height of open ground inside a blueprint building's footprint - under its eaves, or where a
			/// piece like a hearth stands on the ground in a gap in its floors - as where the ground meets the building's
			/// nearest ground floor, the lowest building's where two footprints meet, so it lies even with the ground around
			/// the floors and comes up over nothing standing in the building
			/// </summary>
			/// <param name="floors">The ground floors</param>
			/// <param name="distances">How far outside each floor the spot is</param>
			/// <param name="buildings">The buildings the floors are in</param>
			/// <param name="depths">How far inside each building's footprint the spot is (see Village.HouseDepth)</param>
			/// <returns>The height, or float.MaxValue outside every building with a ground floor</returns>
			private static float InsideLevel(List<GroundFloor> floors, FloorDistances distances, List<FlooredBuilding> buildings, float[] depths)
			{
				float level = float.MaxValue;
				for (int b = 0; b < buildings.Count; b++)
				{
					if (depths[b] >= 0f)
					{
						level = Mathf.Min(level, BuildingLevel(floors, distances, buildings[b]));
					}
				}
				return(level);
			}

			/// <summary>
			/// Gets the height the ground meets a building's ground floor nearest a spot at (see GroundFloor.Level)
			/// </summary>
			/// <param name="floors">The ground floors of every building</param>
			/// <param name="distances">How far outside each floor the spot is</param>
			/// <param name="building">The building</param>
			/// <returns>The height</returns>
			private static float BuildingLevel(List<GroundFloor> floors, FloorDistances distances, FlooredBuilding building)
			{
				if (building.Low == building.High)
				{
					return(building.Low);
				}
				int nearest = building.Floors[0];
				foreach (int f in building.Floors)
				{
					// A floor whose box is farther off than the nearest so far can't be nearer
					if (distances.Least(f) <= distances.Outside(nearest) && distances.Outside(f) < distances.Outside(nearest))
					{
						nearest = f;
					}
				}
				return(floors[nearest].Level);
			}

			/// <summary>
			/// Checks whether the ground a distance out from a floor already lies within FloorBankSlope of its top, whichever
			/// height from a lowest to a highest the top is at, so fitting it to the floor leaves it where it stands (see
			/// FittedToFloor)
			/// </summary>
			/// <param name="ground">The ground's height there</param>
			/// <param name="low">The lowest the floor's top can be</param>
			/// <param name="high">The highest the floor's top can be</param>
			/// <param name="outside">The least it can be out from the floor's edge, in meters</param>
			/// <returns>True when it does</returns>
			private static bool WithinBank(float ground, float low, float high, float outside)
			{
				float rise = FloorBankSlope * Mathf.Max(0f, outside - FloorLevelMargin);
				return(ground >= high - rise && ground <= low + rise);
			}

			/// <summary>
			/// Works out the height of the ground a distance out past the ground leveled around a ground floor - left where
			/// it stands when it's within FloorBankSlope of the floor's top for that distance, or else moved toward it until
			/// it is
			/// </summary>
			/// <param name="ground">The ground's height there</param>
			/// <param name="top">The height of the floor's top</param>
			/// <param name="outside">How far out from the floor's edge it is, in meters</param>
			/// <returns>The height</returns>
			internal static float FittedToFloor(float ground, float top, float outside)
			{
				float rise = FloorBankSlope * Mathf.Max(0f, outside - FloorLevelMargin);
				return(Mathf.Clamp(ground, top - rise, top + rise));
			}

			/// <summary>
			/// Works out the height of the ground in front of a door from a ground floor - left where it stands when it's
			/// within DoorRampSlope of the floor's top for how far out past the leveled ground it is, plus FloorBankSlope
			/// for how far past DoorRampHalfWidth it is to the side, or else moved toward the floor until it is
			/// </summary>
			/// <param name="ground">The ground's height there</param>
			/// <param name="top">The height of the floor's top</param>
			/// <param name="forward">How far out in front of the door it is, in meters</param>
			/// <param name="lateral">How far to the side of the door's middle it is, in meters</param>
			/// <returns>The height</returns>
			internal static float FittedToDoor(float ground, float top, float forward, float lateral)
			{
				float rise = DoorRampSlope * Mathf.Max(0f, forward - FloorLevelMargin) + FloorBankSlope * Mathf.Max(0f, lateral - DoorRampHalfWidth);
				return(Mathf.Clamp(ground, top - rise, top + rise));
			}

			/// <summary>
			/// Picks the cells of the banks and ramps around a village's blueprint buildings whose creases are rounded off
			/// (see SoftenCreases) - each that was moved, and the cells of the banks and ramps beside it, so the foot of a
			/// bank meets the ground it ends at smoothly too
			/// </summary>
			/// <param name="before">Each cell's height before the ground was fitted</param>
			/// <param name="after">Each cell's height once fitted</param>
			/// <param name="sloped">Which cells are on a bank or ramp, rather than level with a floor, under one or left
			/// alone</param>
			/// <param name="width">How many cells the grid has across</param>
			/// <param name="depth">How many cells the grid has along</param>
			/// <returns>Which cells are rounded off</returns>
			internal static bool[] SlopesMoved(float[] before, float[] after, bool[] sloped, int width, int depth)
			{
				bool[] soften = new bool[before.Length];
				for (int z = 0; z < depth; z++)
				{
					for (int x = 0; x < width; x++)
					{
						int index = z * width + x;
						if (!sloped[index] || Mathf.Abs(after[index] - before[index]) < MinFlatten)
						{
							continue;
						}
						for (int dz = -1; dz <= 1; dz++)
						{
							for (int dx = -1; dx <= 1; dx++)
							{
								int nx = x + dx;
								int nz = z + dz;
								if (nx >= 0 && nx < width && nz >= 0 && nz < depth && sloped[nz * width + nx])
								{
									soften[nz * width + nx] = true;
								}
							}
						}
					}
				}
				return(soften);
			}

			/// <summary>
			/// Rounds off the creases where the ground fitted to a village's blueprint buildings starts and stops sloping -
			/// each cell picked set to the average of itself and the cells around it, over a number of passes, leaving out
			/// the cells under the buildings' floors, whose ground is leveled to them later
			/// </summary>
			/// <param name="heights">Each cell's height, rounded off in place</param>
			/// <param name="soften">Which cells are rounded off</param>
			/// <param name="leftOut">Which cells aren't counted in the averages</param>
			/// <param name="width">How many cells the grid has across</param>
			/// <param name="depth">How many cells the grid has along</param>
			/// <param name="passes">How many times it's rounded off</param>
			internal static void SoftenCreases(float[] heights, bool[] soften, bool[] leftOut, int width, int depth, int passes)
			{
				for (int pass = 0; pass < passes; pass++)
				{
					float[] before = (float[])heights.Clone();
					for (int z = 0; z < depth; z++)
					{
						for (int x = 0; x < width; x++)
						{
							int index = z * width + x;
							if (!soften[index])
							{
								continue;
							}
							float sum = 0f;
							int count = 0;
							for (int dz = -1; dz <= 1; dz++)
							{
								for (int dx = -1; dx <= 1; dx++)
								{
									int nx = x + dx;
									int nz = z + dz;
									if (nx < 0 || nx >= width || nz < 0 || nz >= depth || leftOut[nz * width + nx])
									{
										continue;
									}
									sum += before[nz * width + nx];
									count++;
								}
							}
							heights[index] = sum / count;
						}
					}
				}
			}

			/// <summary>
			/// Fits the ground under a village's raised blueprint buildings, like Swamp houses on stilts, between their
			/// stilts' feet and their floors - raising what's lower and lowering what's higher, out to RaisedLevelMargin
			/// past each footprint, where its ladders stand, and past that banking back to the ground no steeper than
			/// FloorBankSlope (see FittedToRaised). Ground already in between is left as it is, and so is the ground right
			/// around any other building piece. Ground raised out of the water is no longer water for the paths, and
			/// ground lowered into it is
			/// </summary>
			/// <param name="raised">The raised buildings</param>
			/// <param name="others">The objects around the village that aren't part of its blueprint buildings</param>
			/// <returns>How many cells it moved</returns>
			public int FitToRaised(List<RaisedGround> raised, List<Blocker> others)
			{
				if (raised.Count == 0)
				{
					return(0);
				}
				float[] near = StructureDistance(others);
				float bankReach = RaisedLevelMargin + TerrainChangeMost / FloorBankSlope;
				float[] outside = new float[raised.Count];
				int moved = 0;
				for (int i = 0; i < heights.Length; i++)
				{
					if (near[i] <= StructureKeep)
					{
						continue;
					}
					Vector3 point = Position(i % width, i / width, 0f);
					float height = heights[i];
					int under = -1;
					for (int r = 0; r < raised.Count && under < 0; r++)
					{
						outside[r] = -Village.HouseDepth(raised[r].House, point);
						if (outside[r] <= RaisedLevelMargin)
						{
							under = r;
						}
					}
					if (under >= 0)
					{
						height = Mathf.Clamp(height, raised[under].Low, raised[under].High);
						settled[i] = true;
					}
					else
					{
						for (int r = 0; r < raised.Count; r++)
						{
							if (outside[r] < bankReach)
							{
								height = FittedToRaised(height, raised[r].Low, raised[r].High, outside[r]);
							}
						}
					}
					float change = height - heights[i];
					if (Mathf.Abs(change) < MinFlatten)
					{
						continue;
					}
					changes[i] += change;
					heights[i] = height;
					moved++;
					if (change > 0f && height >= waterLevel + WetHeight - RaisedSlack)
					{
						wet[i] = false;
						blocked[i] = false;
					}
					else if (change < 0f && height < waterLevel + WetHeight)
					{
						wet[i] = true;
						blocked[i] = true;
					}
				}
				return(moved);
			}

			/// <summary>
			/// Works out the height of the ground a distance out from a raised blueprint building's footprint - kept between
			/// its stilts' feet and its floor out to RaisedLevelMargin, and past that left where it stands when it's within
			/// FloorBankSlope of that band for the distance, or else moved toward it until it is
			/// </summary>
			/// <param name="ground">The ground's height there</param>
			/// <param name="low">The lowest the ground under the building can be</param>
			/// <param name="high">The highest the ground under the building can be</param>
			/// <param name="outside">How far out from the building's footprint it is, in meters</param>
			/// <returns>The height</returns>
			internal static float FittedToRaised(float ground, float low, float high, float outside)
			{
				float rise = FloorBankSlope * Mathf.Max(0f, outside - RaisedLevelMargin);
				return(Mathf.Clamp(ground, low - rise, high + rise));
			}

			/// <summary>
			/// Works out how strongly a spot is flattened by its distance from what it's flattened around
			/// </summary>
			/// <param name="distance">The distance, in meters</param>
			/// <param name="core">How far it's flattened fully</param>
			/// <param name="fade">How far it's flattened at all</param>
			/// <returns>From 1 for fully to 0 for not at all, easing between</returns>
			internal static float Falloff(float distance, float core, float fade)
			{
				if (distance <= core)
				{
					return(1f);
				}
				if (distance >= fade)
				{
					return(0f);
				}
				float t = 1f - (distance - core) / (fade - core);
				return(t * t * (3f - 2f * t));
			}

			/// <summary>
			/// Averages each cell's value with the cells around it, out to a reach
			/// </summary>
			/// <param name="values">The values</param>
			/// <param name="reach">How many cells out to average</param>
			/// <returns>The averaged values</returns>
			internal float[] Blur(float[] values, int reach)
			{
				// A running sum of every cell above and to the left of each, so any rectangle's sum takes four lookups
				double[] sums = new double[(width + 1) * (depth + 1)];
				for (int z = 0; z < depth; z++)
				{
					double row = 0d;
					for (int x = 0; x < width; x++)
					{
						row += values[z * width + x];
						sums[(z + 1) * (width + 1) + x + 1] = sums[z * (width + 1) + x + 1] + row;
					}
				}
				float[] blurred = new float[values.Length];
				for (int z = 0; z < depth; z++)
				{
					int z0 = Mathf.Max(0, z - reach);
					int z1 = Mathf.Min(depth - 1, z + reach) + 1;
					for (int x = 0; x < width; x++)
					{
						int x0 = Mathf.Max(0, x - reach);
						int x1 = Mathf.Min(width - 1, x + reach) + 1;
						double area = sums[z1 * (width + 1) + x1] - sums[z0 * (width + 1) + x1] - sums[z1 * (width + 1) + x0] + sums[z0 * (width + 1) + x0];
						blurred[z * width + x] = (float)(area / ((x1 - x0) * (z1 - z0)));
					}
				}
				return(blurred);
			}

			/// <summary>
			/// Measures how far each cell is from the nearest building piece, across the cells
			/// </summary>
			/// <param name="blockers">The objects around the village</param>
			/// <returns>The distances, in meters</returns>
			private float[] StructureDistance(List<Blocker> blockers)
			{
				float[] distance = new float[width * depth];
				for (int i = 0; i < distance.Length; i++)
				{
					distance[i] = float.MaxValue;
				}
				foreach (Blocker blocker in blockers)
				{
					if (!blocker.Structure)
					{
						continue;
					}
					int minX = Mathf.Max(0, Mathf.FloorToInt((blocker.Center.x - blocker.Radius - origin.x) / CellSize));
					int maxX = Mathf.Min(width - 1, Mathf.CeilToInt((blocker.Center.x + blocker.Radius - origin.x) / CellSize));
					int minZ = Mathf.Max(0, Mathf.FloorToInt((blocker.Center.z - blocker.Radius - origin.z) / CellSize));
					int maxZ = Mathf.Min(depth - 1, Mathf.CeilToInt((blocker.Center.z + blocker.Radius - origin.z) / CellSize));
					for (int z = minZ; z <= maxZ; z++)
					{
						for (int x = minX; x <= maxX; x++)
						{
							bool under = ((blocker.Colliders != null && blocker.Colliders.Count > 0) ? Gap(Position(x, z, 0f), blocker.Colliders) <= CellSize / 2f : Utils.DistanceXZ(Position(x, z, 0f), blocker.Center) <= blocker.Radius);
							if (under)
							{
								distance[z * width + x] = 0f;
							}
						}
					}
				}
				// Two sweeps, forward and back, carry each cell's distance to its neighbors
				float diagonal = 1.4142f * CellSize;
				for (int z = 0; z < depth; z++)
				{
					for (int x = 0; x < width; x++)
					{
						int index = z * width + x;
						if (x > 0)
						{
							distance[index] = Mathf.Min(distance[index], distance[index - 1] + CellSize);
						}
						if (z > 0)
						{
							distance[index] = Mathf.Min(distance[index], distance[index - width] + CellSize);
							if (x > 0)
							{
								distance[index] = Mathf.Min(distance[index], distance[index - width - 1] + diagonal);
							}
							if (x < width - 1)
							{
								distance[index] = Mathf.Min(distance[index], distance[index - width + 1] + diagonal);
							}
						}
					}
				}
				for (int z = depth - 1; z >= 0; z--)
				{
					for (int x = width - 1; x >= 0; x--)
					{
						int index = z * width + x;
						if (x < width - 1)
						{
							distance[index] = Mathf.Min(distance[index], distance[index + 1] + CellSize);
						}
						if (z < depth - 1)
						{
							distance[index] = Mathf.Min(distance[index], distance[index + width] + CellSize);
							if (x < width - 1)
							{
								distance[index] = Mathf.Min(distance[index], distance[index + width + 1] + diagonal);
							}
							if (x > 0)
							{
								distance[index] = Mathf.Min(distance[index], distance[index + width - 1] + diagonal);
							}
						}
					}
				}
				return(distance);
			}

			/// <summary>
			/// Blocks the cells under an object a path steers around by the true shape of its colliders, so a long thin
			/// piece like a fence or wall blocks only the cells it stands on and leaves the gaps between pieces open, and
			/// makes the cells close around it cost more
			/// </summary>
			/// <param name="blocker">The object</param>
			private void MarkShape(Blocker blocker)
			{
				float reach = blocker.Radius + PathClearance;
				int minX = Mathf.Max(0, Mathf.FloorToInt((blocker.Center.x - reach - origin.x) / CellSize));
				int maxX = Mathf.Min(width - 1, Mathf.CeilToInt((blocker.Center.x + reach - origin.x) / CellSize));
				int minZ = Mathf.Max(0, Mathf.FloorToInt((blocker.Center.z - reach - origin.z) / CellSize));
				int maxZ = Mathf.Min(depth - 1, Mathf.CeilToInt((blocker.Center.z + reach - origin.z) / CellSize));
				for (int z = minZ; z <= maxZ; z++)
				{
					for (int x = minX; x <= maxX; x++)
					{
						float gap = Gap(Position(x, z, 0f), blocker.Colliders);
						int index = z * width + x;
						if (gap <= CellSize / 2f)
						{
							blocked[index] = true;
							solid[index] = true;
						}
						else if (gap <= PathClearance)
						{
							extra[index] = Mathf.Max(extra[index], ClearanceCost);
						}
					}
				}
			}

			/// <summary>
			/// Measures how far a point is across the ground from the nearest of some colliders
			/// </summary>
			/// <remarks>
			/// The point is taken at each collider's middle height, so a wall or trunk is measured where it stands. A
			/// collider whose nearest point can't be found - a mesh that isn't convex - is measured by its bounds
			/// </remarks>
			/// <param name="point">The point</param>
			/// <param name="colliders">The colliders</param>
			/// <returns>The distance, 0 when the point is inside one</returns>
			private static float Gap(Vector3 point, List<Collider> colliders)
			{
				float nearest = float.MaxValue;
				foreach (Collider collider in colliders)
				{
					if (collider == null)
					{
						continue;
					}
					Vector3 probe = new Vector3(point.x, collider.bounds.center.y, point.z);
					MeshCollider mesh = collider as MeshCollider;
					Vector3 closest = ((mesh != null && !mesh.convex) ? collider.bounds.ClosestPoint(probe) : collider.ClosestPoint(probe));
					nearest = Mathf.Min(nearest, Utils.DistanceXZ(probe, closest));
				}
				return(nearest);
			}

			/// <summary>
			/// Notes the cells the paths were laid across, and the cells beside them the paint reaches
			/// </summary>
			/// <param name="path">Every path's points</param>
			public void MarkPath(List<Vector3> path)
			{
				int reach = Mathf.CeilToInt(PaintSpacing / CellSize);
				foreach (Vector3 point in path)
				{
					int cell = Cell(point);
					if (cell < 0)
					{
						continue;
					}
					int cx = cell % width;
					int cz = cell / width;
					for (int z = Mathf.Max(0, cz - reach); z <= Mathf.Min(depth - 1, cz + reach); z++)
					{
						for (int x = Mathf.Max(0, cx - reach); x <= Mathf.Min(width - 1, cx + reach); x++)
						{
							onPath[z * width + x] = true;
						}
					}
				}
			}

			/// <summary>
			/// Finds the open ground nearest a point with room all around it - nothing blocked, nothing too close to
			/// what paths steer around, no clutter, no path and no water within a radius, on ground that rises and falls
			/// no more than a limit
			/// </summary>
			/// <param name="near">The point</param>
			/// <param name="radius">How much room it needs around it, in meters</param>
			/// <param name="least">How far from the point it stands at the least, in meters</param>
			/// <param name="search">How far from the point to look, in meters</param>
			/// <param name="flatness">The most the ground there can rise and fall, in meters</param>
			/// <param name="spot">The spot found, on the ground</param>
			/// <param name="level">Halfway between the ground's highest and lowest points around the spot</param>
			/// <returns>False when there's no such spot that close</returns>
			public bool FindOpenSpot(Vector3 near, float radius, float least, float search, float flatness, out Vector3 spot, out float level)
			{
				spot = near;
				level = near.y;
				int center = Cell(near);
				if (center < 0)
				{
					return(false);
				}
				int reach = Mathf.CeilToInt(radius / CellSize);
				int limit = Mathf.CeilToInt(search / CellSize);
				int cx = center % width;
				int cz = center / width;
				List<int> candidates = new List<int>();
				for (int z = Mathf.Max(reach, cz - limit); z <= Mathf.Min(depth - 1 - reach, cz + limit); z++)
				{
					for (int x = Mathf.Max(reach, cx - limit); x <= Mathf.Min(width - 1 - reach, cx + limit); x++)
					{
						candidates.Add(z * width + x);
					}
				}
				candidates.Sort((a, b) => Distance(a, center).CompareTo(Distance(b, center)));
				foreach (int candidate in candidates)
				{
					if (Distance(candidate, center) * CellSize < least || !IsOpen(candidate, reach, flatness, out level))
					{
						continue;
					}
					// The open ground inside a pen is no place for a fire the whole village gathers at
					Vector3 found = Position(candidate % width, candidate / width, heights[candidate]);
					if (!FencedIn(found))
					{
						spot = found;
						return(true);
					}
				}
				return(false);
			}

			/// <summary>
			/// Checks whether the ground around a cell is open and flat enough
			/// </summary>
			/// <param name="cell">The cell</param>
			/// <param name="reach">How many cells around it to check</param>
			/// <param name="flatness">The most the ground can rise and fall, in meters</param>
			/// <param name="level">Halfway between the ground's highest and lowest points</param>
			/// <returns>True when it is</returns>
			private bool IsOpen(int cell, int reach, float flatness, out float level)
			{
				return(Openness(cell, reach, flatness, out level, out float _) == SpotTrouble.None);
			}

			/// <summary>
			/// What keeps the ground around a cell from being open and flat enough (see IsOpen), the first one found
			/// </summary>
			internal enum SpotTrouble
			{
				None,
				Water,
				Built,
				Crowding,
				Clutter,
				Path,
				Uneven,
				Fenced,
				TooClose
			}

			/// <summary>
			/// Works out what keeps the ground around a cell from being open and flat enough, if anything - water, what
			/// stands there or is kept clear, the room kept around it, clutter, a path, or ground rising and falling too far
			/// </summary>
			/// <param name="cell">The cell</param>
			/// <param name="reach">How many cells around it to check</param>
			/// <param name="flatness">The most the ground can rise and fall, in meters</param>
			/// <param name="level">Halfway between the ground's highest and lowest points</param>
			/// <param name="rise">How far the ground rises and falls there, in meters, or 0 when something else is in the way</param>
			/// <returns>What's in the way, or SpotTrouble.None when it's open</returns>
			private SpotTrouble Openness(int cell, int reach, float flatness, out float level, out float rise)
			{
				int cx = cell % width;
				int cz = cell / width;
				float low = float.MaxValue;
				float high = float.MinValue;
				level = heights[cell];
				rise = 0f;
				for (int z = cz - reach; z <= cz + reach; z++)
				{
					for (int x = cx - reach; x <= cx + reach; x++)
					{
						if ((x - cx) * (x - cx) + (z - cz) * (z - cz) > reach * reach)
						{
							continue;
						}
						int index = z * width + x;
						if (wet[index] && blocked[index])
						{
							return(SpotTrouble.Water);
						}
						if (blocked[index])
						{
							return(SpotTrouble.Built);
						}
						if (extra[index] >= ClearanceCost)
						{
							return(SpotTrouble.Crowding);
						}
						if (extra[index] > 0f)
						{
							return(SpotTrouble.Clutter);
						}
						if (onPath[index])
						{
							return(SpotTrouble.Path);
						}
						low = Mathf.Min(low, heights[index]);
						high = Mathf.Max(high, heights[index]);
					}
				}
				level = (low + high) / 2f;
				rise = high - low;
				return((rise <= flatness) ? SpotTrouble.None : SpotTrouble.Uneven);
			}

			/// <summary>
			/// Says why no spot near a point has the open ground FindOpenSpot looks for, for the log - how many of the spots
			/// it looked at each thing ruled out, the least the ground rose and fell at a spot ruled out only by that, and the
			/// ground at the point itself against the water
			/// </summary>
			/// <param name="near">The point</param>
			/// <param name="radius">How much room it needs around it, in meters</param>
			/// <param name="least">How far from the point it stands at the least, in meters</param>
			/// <param name="search">How far from the point to look, in meters</param>
			/// <param name="flatness">The most the ground there can rise and fall, in meters</param>
			/// <returns>The words for it</returns>
			public string WhyNoOpenSpot(Vector3 near, float radius, float least, float search, float flatness)
			{
				int center = Cell(near);
				if (center < 0)
				{
					return("the point is off the ground measured");
				}
				int reach = Mathf.CeilToInt(radius / CellSize);
				int limit = Mathf.CeilToInt(search / CellSize);
				int cx = center % width;
				int cz = center / width;
				Dictionary<SpotTrouble, int> counts = new Dictionary<SpotTrouble, int>();
				float flattest = float.MaxValue;
				for (int z = Mathf.Max(reach, cz - limit); z <= Mathf.Min(depth - 1 - reach, cz + limit); z++)
				{
					for (int x = Mathf.Max(reach, cx - limit); x <= Mathf.Min(width - 1 - reach, cx + limit); x++)
					{
						int candidate = z * width + x;
						SpotTrouble trouble;
						if (Distance(candidate, center) * CellSize < least)
						{
							trouble = SpotTrouble.TooClose;
						}
						else
						{
							trouble = Openness(candidate, reach, flatness, out float _, out float rise);
							if (trouble == SpotTrouble.Uneven)
							{
								flattest = Mathf.Min(flattest, rise);
							}
							else if (trouble == SpotTrouble.None && FencedIn(Position(x, z, heights[candidate])))
							{
								trouble = SpotTrouble.Fenced;
							}
						}
						counts.TryGetValue(trouble, out int count);
						counts[trouble] = count + 1;
					}
				}
				int total = 0;
				List<string> parts = new List<string>();
				foreach (KeyValuePair<SpotTrouble, int> each in counts)
				{
					total += each.Value;
					parts.Add(each.Value + " " + SpotTroubleName(each.Key));
				}
				string flattestNote = ((flattest < float.MaxValue) ? ", the flattest uneven one rising and falling " + flattest.ToString("F2") + "m" : "");
				return("of the " + total + " spots within " + search.ToString("F0") + "m, " + string.Join(", ", parts) + flattestNote + " - the ground at the middle stands at " + heights[center].ToString("F2") + ", with the water at " + waterLevel.ToString("F2"));
			}

			/// <summary>
			/// Finds the spot for a bonfire in the clear ground in the middle of a village's houses, before its paths are
			/// found - flat open ground, or else gently sloping ground to flatten, or else the dry ground that takes the
			/// least leveling, or else shallow water to raise the ground out of, moved by no more than FlattenLimit. In a
			/// Swamp village the ground is left low around the houses' stilts, which can leave no dry ground wide enough
			/// </summary>
			/// <param name="middle">The village's middle</param>
			/// <param name="room">How much room the fire needs around it, in meters</param>
			/// <param name="clear">How far from the middle the ground is kept clear of houses, which the fire and its room
			/// stay within, to the nearest cell</param>
			/// <param name="canLevel">Whether the ground can be leveled for it</param>
			/// <param name="spot">Where it goes - at the height the ground is flattened to, when it is</param>
			/// <param name="flatten">Whether the ground there is flattened first</param>
			/// <returns>False when the middle has no room for it</returns>
			public bool FindMiddleSpot(Vector3 middle, float room, float clear, bool canLevel, out Vector3 spot, out bool flatten)
			{
				flatten = false;
				float search = Mathf.Max(0f, Mathf.Floor((clear - room) / CellSize) * CellSize);
				if (FindOpenSpot(middle, room, 0f, search, FireFlatness, out spot, out float level))
				{
					return(true);
				}
				if (!canLevel)
				{
					return(false);
				}
				flatten = true;
				if (FindOpenSpot(middle, room, 0f, search, FlattenLimit, out spot, out level))
				{
					spot.y = level;
					return(true);
				}
				return(FindLevelableSpot(middle, room, search, wet, FlattenLimit, out spot) || FindLevelableSpot(middle, room, search, burning, FlattenLimit, out spot));
			}

			/// <summary>
			/// How many meters of leveling a spot one meter farther from the point is worth, when looking for the ground
			/// that takes the least leveling (see FindLevelableSpot)
			/// </summary>
			private const float LevelableDistanceCost = 0.05f;

			/// <summary>
			/// Finds the ground near a point that takes the least leveling for something that has to stand there when no
			/// open ground is left (see FindOpenSpot) - leveled halfway between its highest and lowest ground, and raised
			/// to WaterClearance above the water when that's lower, favoring spots nearer the point a little. It stays off
			/// what's built and what's kept clear, like fields and pens, but can stand on a path, by clutter, close to a
			/// building or in shallow water
			/// </summary>
			/// <param name="near">The point</param>
			/// <param name="radius">How much room it needs around it, in meters</param>
			/// <param name="search">How far from the point to look, in meters</param>
			/// <param name="spot">The spot found, at the height to level the ground to</param>
			/// <returns>False when there's no such spot that close</returns>
			public bool FindLevelableSpot(Vector3 near, float radius, float search, out Vector3 spot)
			{
				return(FindLevelableSpot(near, radius, search, null, float.MaxValue, out spot));
			}

			/// <summary>
			/// Finds the ground near a point that takes the least leveling (see above), keeping off some of the cells when
			/// asked, and moved by no more than a limit
			/// </summary>
			/// <param name="near">The point</param>
			/// <param name="radius">How much room it needs around it, in meters</param>
			/// <param name="search">How far from the point to look, in meters</param>
			/// <param name="avoid">Whether to keep off each cell - wet to stay on dry ground, burning to stay only off ground
			/// that burns - or null to keep off none</param>
			/// <param name="most">The most any of the ground can be raised or dug, in meters</param>
			/// <param name="spot">The spot found, at the height to level the ground to</param>
			/// <returns>False when there's no such spot that close</returns>
			private bool FindLevelableSpot(Vector3 near, float radius, float search, bool[] avoid, float most, out Vector3 spot)
			{
				spot = near;
				int center = Cell(near);
				if (center < 0)
				{
					return(false);
				}
				int reach = Mathf.CeilToInt(radius / CellSize);
				int limit = Mathf.CeilToInt(search / CellSize);
				int cx = center % width;
				int cz = center / width;
				float bestCost = float.MaxValue;
				for (int z = Mathf.Max(reach, cz - limit); z <= Mathf.Min(depth - 1 - reach, cz + limit); z++)
				{
					for (int x = Mathf.Max(reach, cx - limit); x <= Mathf.Min(width - 1 - reach, cx + limit); x++)
					{
						int candidate = z * width + x;
						float distance = Distance(candidate, center) * CellSize;
						if (distance > search || !Levelable(candidate, reach, avoid, out float low, out float high))
						{
							continue;
						}
						float level = LevelableHeight(low, high, waterLevel);
						float move = LevelingCost(low, high, level);
						float cost = move + distance * LevelableDistanceCost;
						if (move > most || cost >= bestCost)
						{
							continue;
						}
						Vector3 found = Position(x, z, level);
						if (FencedIn(found))
						{
							continue;
						}
						bestCost = cost;
						spot = found;
					}
				}
				return(bestCost < float.MaxValue);
			}

			/// <summary>
			/// Checks whether the ground around a cell can be leveled for something to stand on - nothing built and nothing
			/// kept clear within its reach - and reads how high and low the ground there is
			/// </summary>
			/// <param name="cell">The cell</param>
			/// <param name="reach">How many cells around it to check</param>
			/// <param name="avoid">Whether to keep off each cell, or null to keep off none</param>
			/// <param name="low">Set to the lowest ground there</param>
			/// <param name="high">Set to the highest ground there</param>
			/// <returns>True when it can</returns>
			private bool Levelable(int cell, int reach, bool[] avoid, out float low, out float high)
			{
				int cx = cell % width;
				int cz = cell / width;
				low = float.MaxValue;
				high = float.MinValue;
				for (int z = cz - reach; z <= cz + reach; z++)
				{
					for (int x = cx - reach; x <= cx + reach; x++)
					{
						if ((x - cx) * (x - cx) + (z - cz) * (z - cz) > reach * reach)
						{
							continue;
						}
						int index = z * width + x;
						if (solid[index] || kept[index] || (avoid != null && avoid[index]))
						{
							return(false);
						}
						low = Mathf.Min(low, heights[index]);
						high = Mathf.Max(high, heights[index]);
					}
				}
				return(true);
			}

			/// <summary>
			/// Works out the height ground is leveled to for something that has to stand on it (see FindLevelableSpot) -
			/// halfway between its highest and lowest, so it's cut and filled evenly, or WaterClearance above the water
			/// when that's higher, so it stands dry
			/// </summary>
			/// <param name="low">The lowest ground there</param>
			/// <param name="high">The highest ground there</param>
			/// <param name="waterLevel">The water's height</param>
			/// <returns>The height</returns>
			internal static float LevelableHeight(float low, float high, float waterLevel)
			{
				return(Mathf.Max((low + high) / 2f, waterLevel + WaterClearance));
			}

			/// <summary>
			/// Works out how much leveling ground takes - the most any of it is raised or dug to the height it's leveled to
			/// </summary>
			/// <param name="low">The lowest ground there</param>
			/// <param name="high">The highest ground there</param>
			/// <param name="level">The height it's leveled to</param>
			/// <returns>How far, in meters</returns>
			internal static float LevelingCost(float low, float high, float level)
			{
				return(Mathf.Max(level - low, high - level));
			}

			/// <summary>
			/// Names what keeps a spot from being open, for the log
			/// </summary>
			/// <param name="trouble">What keeps it from being open</param>
			/// <returns>The words for it</returns>
			internal static string SpotTroubleName(SpotTrouble trouble)
			{
				switch (trouble)
				{
					case SpotTrouble.None:
						return("open");
					case SpotTrouble.Water:
						return("in the water");
					case SpotTrouble.Built:
						return("under something built or kept clear");
					case SpotTrouble.Crowding:
						return("crowding something built");
					case SpotTrouble.Clutter:
						return("in clutter");
					case SpotTrouble.Path:
						return("on a path");
					case SpotTrouble.Uneven:
						return("on uneven ground");
					case SpotTrouble.Fenced:
						return("in a field or pen");
					default:
						return("too close");
				}
			}

			/// <summary>
			/// Checks whether something small, like a torch by a door, can stand right at a point beside a building -
			/// out of the water, on ground that rises and falls no more than a limit across the cells around it, clear
			/// of what was kept free by its reach, and a room's width from the solid shapes of what paths steer around,
			/// measured from the point itself. Unlike FindOpenSpot, it leaves out the room paths keep from buildings and
			/// the cells marked under their shapes, which reach a cell's width past them, so it can stand a meter from a
			/// wall
			/// </summary>
			/// <param name="point">The point</param>
			/// <param name="room">How much room it needs around it, in meters</param>
			/// <param name="flatness">The most the ground can rise and fall, in meters</param>
			/// <param name="blockers">The objects around the village</param>
			/// <param name="height">Set to the ground's height at the point</param>
			/// <returns>True when it can</returns>
			public bool HasRoomAt(Vector3 point, float room, float flatness, List<Blocker> blockers, out float height)
			{
				height = point.y;
				int center = Cell(point);
				if (center < 0)
				{
					return(false);
				}
				int reach = Mathf.CeilToInt(room / CellSize);
				int cx = center % width;
				int cz = center / width;
				if (cx < reach || cz < reach || cx >= width - reach || cz >= depth - reach)
				{
					return(false);
				}
				float low = float.MaxValue;
				float high = float.MinValue;
				for (int z = cz - reach; z <= cz + reach; z++)
				{
					for (int x = cx - reach; x <= cx + reach; x++)
					{
						if ((x - cx) * (x - cx) + (z - cz) * (z - cz) > reach * reach)
						{
							continue;
						}
						int index = z * width + x;
						if (wet[index] || kept[index])
						{
							return(false);
						}
						low = Mathf.Min(low, heights[index]);
						high = Mathf.Max(high, heights[index]);
					}
				}
				if (high - low > flatness)
				{
					return(false);
				}
				foreach (Blocker blocker in blockers)
				{
					if (blocker.Kind != Kind.Avoid || blocker.Colliders == null || blocker.Colliders.Count == 0)
					{
						continue;
					}
					// The square its shape is measured across, as MarkShape does
					float across = blocker.Radius + room;
					if (Mathf.Abs(point.x - blocker.Center.x) > across || Mathf.Abs(point.z - blocker.Center.z) > across)
					{
						continue;
					}
					if (Gap(point, blocker.Colliders) <= room)
					{
						return(false);
					}
				}
				height = heights[center];
				return(true);
			}

			/// <summary>
			/// Measures the distance between two cells
			/// </summary>
			/// <param name="a">One cell</param>
			/// <param name="b">The other</param>
			/// <returns>The distance, in cells</returns>
			private float Distance(int a, int b)
			{
				int dx = a % width - b % width;
				int dz = a / width - b / width;
				return(Mathf.Sqrt(dx * dx + dz * dz));
			}

			/// <summary>
			/// Finds the cheapest path between two houses, from the door of each nearest the other, or from the open
			/// ground nearest each toward the other when it has no door - through as little of what paths steer around
			/// and as little water as it can when there's no way around them
			/// </summary>
			/// <remarks>
			/// The path runs between the open cells just outside the doors, which are blocked like the rest of the
			/// house, then on up to each door's threshold so it's painted right to the door
			/// </remarks>
			/// <param name="from">The house it starts at</param>
			/// <param name="to">The house it ends at</param>
			/// <returns>The path's points on the ground, or null when there's no way through</returns>
			public List<Vector3> FindPath(House from, House to)
			{
				Vector3? fromDoor = NearestDoor(from, to.Center);
				Vector3? toDoor = NearestDoor(to, from.Center);
				int start = Doorstep(from, fromDoor, to.Center);
				int goal = Doorstep(to, toDoor, from.Center);
				if (start < 0 || goal < 0)
				{
					return(null);
				}
				List<Vector3> path = Route(start, goal);
				if (path == null)
				{
					return(null);
				}
				if (fromDoor.HasValue)
				{
					path.Insert(0, OnGround(fromDoor.Value));
				}
				if (toDoor.HasValue)
				{
					path.Add(OnGround(toDoor.Value));
				}
				return(path);
			}

			/// <summary>
			/// Finds the cheapest path from a point to the open ground nearest another, through what paths steer around only
			/// when there's no way around it (see FindPath) - starting right at the point, even on ground kept clear of paths
			/// </summary>
			/// <param name="from">The point it starts at</param>
			/// <param name="to">The point it ends at</param>
			/// <returns>The path's points on the ground, or null when there's no way through</returns>
			public List<Vector3> FindPathFrom(Vector3 from, Vector3 to)
			{
				int start = Cell(from);
				int goal = Doorstep(new House { Center = to }, null, from);
				return((start < 0 || goal < 0) ? null : Route(start, goal));
			}

			/// <summary>
			/// Finds the cheapest way between two cells, keeping off water too wide to bridge, and through what paths steer
			/// around only when there's no other way
			/// </summary>
			/// <param name="start">The cell it starts at</param>
			/// <param name="goal">The cell it ends at</param>
			/// <returns>The way's points on the ground, or null when there's no way through</returns>
			private List<Vector3> Route(int start, int goal)
			{
				for (int i = 0; i < BridgeTries; i++)
				{
					List<Vector3> path = Search(start, goal, false);
					if (path == null)
					{
						break;
					}
					if (!ShutWideWater(path))
					{
						return(path);
					}
				}
				return(Search(start, goal, true));
			}

			/// <summary>
			/// Checks whether a point stands on dry ground with nothing solid measured there - ground only kept clear by its
			/// reach, like the margin around a pen, counts as clear
			/// </summary>
			/// <param name="point">The point</param>
			/// <returns>True when it does, false off the grid</returns>
			internal bool IsClear(Vector3 point)
			{
				int cell = Cell(point);
				return(cell >= 0 && !wet[cell] && (!solid[cell] || kept[cell]));
			}

			/// <summary>
			/// Notes the water a bridge can cross - with nothing standing in it, and no farther from dry ground than half
			/// the widest a bridge spans
			/// </summary>
			public void MarkBridgeable()
			{
				int count = width * depth;
				float reach = spanMax / 2f;
				float[] distance = new float[count];
				Queue<int> queue = new Queue<int>();
				for (int i = 0; i < count; i++)
				{
					distance[i] = (wet[i] ? float.MaxValue : 0f);
					if (!wet[i])
					{
						queue.Enqueue(i);
					}
				}
				while (queue.Count > 0)
				{
					int current = queue.Dequeue();
					int cx = current % width;
					int cz = current / width;
					for (int dz = -1; dz <= 1; dz++)
					{
						for (int dx = -1; dx <= 1; dx++)
						{
							int nx = cx + dx;
							int nz = cz + dz;
							if ((dx == 0 && dz == 0) || nx < 0 || nz < 0 || nx >= width || nz >= depth)
							{
								continue;
							}
							int next = nz * width + nx;
							float through = distance[current] + ((dx != 0 && dz != 0) ? 1.4142f : 1f) * CellSize;
							if (wet[next] && through <= reach && through < distance[next])
							{
								distance[next] = through;
								queue.Enqueue(next);
							}
						}
					}
				}
				for (int i = 0; i < count; i++)
				{
					bridgeable[i] = (wet[i] && !solid[i] && distance[i] <= reach);
				}
			}

			/// <summary>
			/// Finds the bridges a path needs over the water it crosses - one from bank to bank over each stretch of
			/// water no bridge found before crosses, when its banks are from BridgeSpanMin to spanMax apart, it's no
			/// steeper than BridgeSlopeMax and has nothing standing in the way - and notes the water under them, so the
			/// paths found after cross on them
			/// </summary>
			/// <param name="path">The path's points on the ground</param>
			/// <returns>The bridges</returns>
			public List<Bridge> FindBridges(List<Vector3> path)
			{
				List<Bridge> bridges = new List<Bridge>();
				foreach (KeyValuePair<int, int> run in WaterRuns(path))
				{
					Vector3 start = path[run.Key - 1];
					Vector3 end = path[run.Value + 1];
					float span = Utils.DistanceXZ(start, end);
					if (span < BridgeSpanMin || span > spanMax || Mathf.Atan2(Mathf.Abs(end.y - start.y), span) * Mathf.Rad2Deg > BridgeSlopeMax)
					{
						continue;
					}
					bool crossed = true;
					for (int i = run.Key; i <= run.Value && crossed; i++)
					{
						int cell = Cell(path[i]);
						crossed = (cell < 0 || !wet[cell] || bridged[cell]);
					}
					if (crossed || Crosses(start, end, solid))
					{
						continue;
					}
					Bridge bridge = new Bridge();
					bridge.Start = start;
					bridge.End = end;
					bridges.Add(bridge);
					MarkBridged(start, end);
				}
				return(bridges);
			}

			/// <summary>
			/// Keeps paths off water too wide to bridge that a path crosses, and the water right beside it
			/// </summary>
			/// <param name="path">The path's points on the ground</param>
			/// <returns>True when the path crosses such water, so it's looked for again</returns>
			private bool ShutWideWater(List<Vector3> path)
			{
				bool shut = false;
				foreach (KeyValuePair<int, int> run in WaterRuns(path))
				{
					if (Utils.DistanceXZ(path[run.Key - 1], path[run.Value + 1]) <= spanMax)
					{
						continue;
					}
					for (int i = run.Key; i <= run.Value; i++)
					{
						int cell = Cell(path[i]);
						if (cell < 0)
						{
							continue;
						}
						int cx = cell % width;
						int cz = cell / width;
						for (int z = Mathf.Max(0, cz - 1); z <= Mathf.Min(depth - 1, cz + 1); z++)
						{
							for (int x = Mathf.Max(0, cx - 1); x <= Mathf.Min(width - 1, cx + 1); x++)
							{
								bridgeable[z * width + x] = false;
							}
						}
					}
					shut = true;
				}
				return(shut);
			}

			/// <summary>
			/// Finds the stretches of water a path crosses with dry ground on both sides
			/// </summary>
			/// <param name="path">The path's points on the ground</param>
			/// <returns>The first and last point in the water of each stretch</returns>
			internal List<KeyValuePair<int, int>> WaterRuns(List<Vector3> path)
			{
				List<KeyValuePair<int, int>> runs = new List<KeyValuePair<int, int>>();
				int first = -1;
				for (int i = 0; i < path.Count; i++)
				{
					int cell = Cell(path[i]);
					bool inWater = (cell >= 0 && wet[cell]);
					if (inWater && first < 0)
					{
						first = i;
					}
					else if (!inWater && first >= 0)
					{
						if (first > 0)
						{
							runs.Add(new KeyValuePair<int, int>(first, i - 1));
						}
						first = -1;
					}
				}
				return(runs);
			}

			/// <summary>
			/// Checks whether a straight line crosses any of a set of cells
			/// </summary>
			/// <param name="start">Where the line starts</param>
			/// <param name="end">Where it ends</param>
			/// <param name="cells">The cells</param>
			/// <returns>True when it does</returns>
			private bool Crosses(Vector3 start, Vector3 end, bool[] cells)
			{
				int steps = Mathf.CeilToInt(Utils.DistanceXZ(start, end) / (CellSize / 2f));
				for (int i = 0; i <= steps; i++)
				{
					int cell = Cell(Vector3.Lerp(start, end, (steps > 0) ? i / (float)steps : 0f));
					if (cell >= 0 && cells[cell])
					{
						return(true);
					}
				}
				return(false);
			}

			/// <summary>
			/// Notes the water under a bridge and beside it, as wide as the bridge, so the paths found after cross on it
			/// </summary>
			/// <param name="start">Where the bridge starts</param>
			/// <param name="end">Where it ends</param>
			private void MarkBridged(Vector3 start, Vector3 end)
			{
				int steps = Mathf.CeilToInt(Utils.DistanceXZ(start, end) / (CellSize / 2f));
				for (int i = 0; i <= steps; i++)
				{
					int cell = Cell(Vector3.Lerp(start, end, (steps > 0) ? i / (float)steps : 0f));
					if (cell < 0)
					{
						continue;
					}
					int cx = cell % width;
					int cz = cell / width;
					for (int z = Mathf.Max(0, cz - 1); z <= Mathf.Min(depth - 1, cz + 1); z++)
					{
						for (int x = Mathf.Max(0, cx - 1); x <= Mathf.Min(width - 1, cx + 1); x++)
						{
							int index = z * width + x;
							if (wet[index])
							{
								bridged[index] = true;
							}
						}
					}
				}
			}

			/// <summary>
			/// Checks whether a path can step into a cell without being forced - open ground, water a bridge can cross,
			/// or water under a bridge already found
			/// </summary>
			/// <param name="cell">The cell</param>
			/// <returns>True when it can</returns>
			private bool Passable(int cell)
			{
				return(!blocked[cell] || bridged[cell] || bridgeable[cell]);
			}

			/// <summary>
			/// Works out the extra cost of a step into a cell for what's there - nothing for open ground or a bridge
			/// already found, BridgeCost for water a bridge can cross, WetCost for other water and ForcedCost for
			/// something a path steers around
			/// </summary>
			/// <param name="cell">The cell</param>
			/// <returns>The extra cost, for each meter</returns>
			private float StepCost(int cell)
			{
				if (!blocked[cell] || bridged[cell])
				{
					return(0f);
				}
				if (bridgeable[cell])
				{
					return(BridgeCost);
				}
				return(wet[cell] ? WetCost : ForcedCost);
			}

			/// <summary>
			/// Finds a house's door nearest a point
			/// </summary>
			/// <param name="house">The house</param>
			/// <param name="toward">The point</param>
			/// <returns>Where the door stands, or null when the house has none</returns>
			private static Vector3? NearestDoor(House house, Vector3 toward)
			{
				if (house.Doors == null || house.Doors.Count == 0)
				{
					return(null);
				}
				Vector3 nearest = house.Doors[0];
				foreach (Vector3 door in house.Doors)
				{
					if (Utils.DistanceXZ(door, toward) < Utils.DistanceXZ(nearest, toward))
					{
						nearest = door;
					}
				}
				return(nearest);
			}

			/// <summary>
			/// Puts a point on the ground of the grid
			/// </summary>
			/// <param name="point">The point</param>
			/// <returns>The point at the ground's height</returns>
			internal Vector3 OnGround(Vector3 point)
			{
				int cell = Cell(point);
				point.y = ((cell >= 0) ? heights[cell] : ZoneSystem.instance.GetGroundHeight(point));
				return(point);
			}

			/// <summary>
			/// Finds the cheapest way across the grid between two cells
			/// </summary>
			/// <param name="start">The cell it starts at</param>
			/// <param name="goal">The cell it ends at</param>
			/// <param name="forced">True to step through blocked cells, at ForcedCost, or WetCost in water no bridge
			/// crosses</param>
			/// <returns>The way's points on the ground, or null when there's no way through</returns>
			internal List<Vector3> Search(int start, int goal, bool forced)
			{
				float[] cost = new float[width * depth];
				int[] came = new int[width * depth];
				bool[] closed = new bool[width * depth];
				for (int i = 0; i < cost.Length; i++)
				{
					cost[i] = float.MaxValue;
					came[i] = -1;
				}
				cost[start] = 0f;
				SortedSet<KeyValuePair<float, int>> open = new SortedSet<KeyValuePair<float, int>>(Comparer<KeyValuePair<float, int>>.Create((a, b) => ((a.Key != b.Key) ? a.Key.CompareTo(b.Key) : a.Value.CompareTo(b.Value))));
				open.Add(new KeyValuePair<float, int>(Estimate(start, goal), start));
				while (open.Count > 0)
				{
					KeyValuePair<float, int> best = open.Min;
					open.Remove(best);
					int current = best.Value;
					if (current == goal)
					{
						return(Trace(came, goal));
					}
					if (closed[current])
					{
						continue;
					}
					closed[current] = true;
					int cx = current % width;
					int cz = current / width;
					for (int dz = -1; dz <= 1; dz++)
					{
						for (int dx = -1; dx <= 1; dx++)
						{
							int nx = cx + dx;
							int nz = cz + dz;
							if ((dx == 0 && dz == 0) || nx < 0 || nz < 0 || nx >= width || nz >= depth)
							{
								continue;
							}
							int next = nz * width + nx;
							if (closed[next] || (!forced && !Passable(next)))
							{
								continue;
							}
							// A diagonal step can't cut the corner of a blocked cell
							if (!forced && dx != 0 && dz != 0 && (!Passable(cz * width + nx) || !Passable(nz * width + cx)))
							{
								continue;
							}
							float through = StepCost(next);
							float step = ((dx != 0 && dz != 0) ? 1.4142f : 1f) * CellSize;
							float climb = Mathf.Abs(heights[next] - heights[current]);
							float total = cost[current] + step * (1f + extra[next] + through) + climb * SlopeCost;
							if (total < cost[next])
							{
								cost[next] = total;
								came[next] = current;
								open.Add(new KeyValuePair<float, int>(total + Estimate(next, goal), next));
							}
						}
					}
				}
				return(null);
			}

			/// <summary>
			/// Finds the open cell a path leaves a house from - the first one out from its door, or without a door the
			/// one just outside its walls toward where the path heads, or else the nearest open cell to the house
			/// </summary>
			/// <param name="house">The house</param>
			/// <param name="door">Where its door stands, or null</param>
			/// <param name="toward">Where the path heads</param>
			/// <returns>The cell's index, or -1 when there's none</returns>
			private int Doorstep(House house, Vector3? door, Vector3 toward)
			{
				if (door.HasValue)
				{
					Vector3 away = door.Value - house.Center;
					away.y = 0f;
					if (away.sqrMagnitude > 0.01f)
					{
						away.Normalize();
						for (float distance = 0f; distance <= DoorstepReach; distance += CellSize / 2f)
						{
							int cell = Cell(door.Value + away * distance);
							if (cell >= 0 && !blocked[cell])
							{
								return(cell);
							}
						}
					}
				}
				Vector3 outward = toward - house.Center;
				outward.y = 0f;
				if (outward.sqrMagnitude > 0.01f)
				{
					outward.Normalize();
					for (float distance = house.HalfSize; distance <= house.HalfSize + Margin; distance += CellSize)
					{
						int cell = Cell(house.Center + outward * distance);
						if (cell >= 0 && !blocked[cell])
						{
							return(cell);
						}
					}
				}
				int nearest = -1;
				float nearestDistance = float.MaxValue;
				for (int i = 0; i < blocked.Length; i++)
				{
					if (blocked[i])
					{
						continue;
					}
					float distance = Utils.DistanceXZ(Position(i % width, i / width, 0f), house.Center);
					if (distance < nearestDistance)
					{
						nearest = i;
						nearestDistance = distance;
					}
				}
				return(nearest);
			}

			/// <summary>
			/// Estimates the cost left from a cell to the goal, as the straight distance between them
			/// </summary>
			/// <param name="cell">The cell</param>
			/// <param name="goal">The goal's cell</param>
			/// <returns>The estimate</returns>
			private float Estimate(int cell, int goal)
			{
				int dx = Mathf.Abs(cell % width - goal % width);
				int dz = Mathf.Abs(cell / width - goal / width);
				return((Mathf.Max(dx, dz) + 0.4142f * Mathf.Min(dx, dz)) * CellSize);
			}

			/// <summary>
			/// Follows a found path back from its goal to its start
			/// </summary>
			/// <param name="came">The cell each cell was reached from</param>
			/// <param name="goal">The goal's cell</param>
			/// <returns>The path's points on the ground, from start to goal</returns>
			private List<Vector3> Trace(int[] came, int goal)
			{
				List<Vector3> path = new List<Vector3>();
				for (int cell = goal; cell >= 0; cell = came[cell])
				{
					path.Add(Position(cell % width, cell / width, heights[cell]));
				}
				path.Reverse();
				return(path);
			}

			/// <summary>
			/// Finds the cell a point is in
			/// </summary>
			/// <param name="point">The point</param>
			/// <returns>The cell's index, or -1 off the grid</returns>
			internal int Cell(Vector3 point)
			{
				int x = Mathf.RoundToInt((point.x - origin.x) / CellSize);
				int z = Mathf.RoundToInt((point.z - origin.z) / CellSize);
				return((x < 0 || z < 0 || x >= width || z >= depth) ? -1 : z * width + x);
			}

			/// <summary>
			/// Works out where a cell is in the world
			/// </summary>
			/// <param name="x">The cell's column</param>
			/// <param name="z">The cell's row</param>
			/// <param name="height">The height to give it</param>
			/// <returns>The cell's middle</returns>
			private Vector3 Position(int x, int z, float height)
			{
				return(new Vector3(origin.x + x * CellSize, height, origin.z + z * CellSize));
			}
		}
	}
}
