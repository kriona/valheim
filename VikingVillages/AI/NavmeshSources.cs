using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Notes a hash of the sources each of the vikings' navmesh tiles was last built from, so a tile built again can be
	/// told apart from one built the same as before (see JumpLinks.Scan). The game's build turns the same sources into
	/// the same navmesh, so the same hash means the same navmesh, however many builds came between
	/// </summary>
	/// <remarks>
	/// The game builds a tile again every few seconds while creatures find paths across it, and something in a busy
	/// tile, like a door a viking swings open and shut, has nearly always moved since a look through it a while ago, even
	/// when it's back where it was. The hash adds up a hash of each source, so it doesn't change with their order, and
	/// rounds their sizes and places to about a millimeter, so a door swung back counts as the same. The ground's
	/// collision mesh is changed in place when the ground is dug or raised, so each one's rebuilds are counted (see
	/// GroundChanged) and the count is hashed with it
	/// </remarks>
	internal static class NavmeshSources
	{
		/// <summary>
		/// A tile's build hashed - all its sources, and the ground's and the doors' leaves' among them, so why a tile
		/// changed can be counted. The doors' leaves are only told apart during a test run
		/// </summary>
		internal struct Hashes
		{
			public ulong All;
			public ulong Ground;
			public ulong Doors;
		}

		/// <summary>
		/// How many times a ground collision mesh has been rebuilt
		/// </summary>
		private class Version
		{
			public int Count;
		}

		/// <summary>
		/// How finely the sources' sizes and places are told apart, as steps a meter
		/// </summary>
		private const double Steps = 1024.0;

		/// <summary>
		/// Each of the vikings' tiles' last build hashed, by the game's key for the tile
		/// </summary>
		private static readonly Dictionary<Vector3Int, Hashes> tiles = new Dictionary<Vector3Int, Hashes>();

		/// <summary>
		/// How many times each ground collision mesh seen rebuilt has been
		/// </summary>
		private static readonly ConditionalWeakTable<Mesh, Version> groundVersions = new ConditionalWeakTable<Mesh, Version>();

		/// <summary>
		/// Whether each collider seen so far is a door's leaf, held as DoorLeaf or NotDoorLeaf
		/// </summary>
		private static readonly ConditionalWeakTable<Collider, object> doorLeaves = new ConditionalWeakTable<Collider, object>();
		private static readonly object DoorLeaf = new object();
		private static readonly object NotDoorLeaf = new object();

		/// <summary>
		/// The tile the game is starting to build, and whether there's one
		/// </summary>
		private static Vector3Int building;
		private static bool hasBuilding;

		/// <summary>
		/// Notes the tile the game is starting to build, for Note
		/// </summary>
		/// <param name="tile">The game's key for the tile</param>
		public static void StartBuild(Vector3Int tile)
		{
			building = tile;
			hasBuilding = true;
		}

		/// <summary>
		/// Hashes the sources of the tile the game is starting to build (see StartBuild), when it's one of the vikings'
		/// </summary>
		/// <param name="sources">The tile's sources, as they're built</param>
		/// <param name="agentTypeID">The agent the tile is built for</param>
		public static void Note(List<NavMeshBuildSource> sources, int agentTypeID)
		{
			if (!hasBuilding)
			{
				return;
			}
			hasBuilding = false;
			if (!WallGatePaths.ForVikings(agentTypeID))
			{
				return;
			}
			long start = PerfLog.Start();
			bool findDoors = TestLog.On;
			Hashes hashes = new Hashes();
			foreach (NavMeshBuildSource source in sources)
			{
				int objectId = 0;
				int version = 0;
				bool ground = false;
				if (source.shape == NavMeshBuildSourceShape.Mesh || source.shape == NavMeshBuildSourceShape.Terrain)
				{
					Object shape = source.sourceObject;
					if (shape != null)
					{
						objectId = shape.GetInstanceID();
						if (shape is Mesh mesh && groundVersions.TryGetValue(mesh, out Version rebuilt))
						{
							version = rebuilt.Count;
							ground = true;
						}
					}
				}
				ulong each = SourceHash((int)source.shape, source.area, source.size, source.transform, objectId, version);
				hashes.All = Combine(hashes.All, each);
				if (ground)
				{
					hashes.Ground = Combine(hashes.Ground, each);
				}
				else if (findDoors && source.component is Collider collider && IsDoorLeaf(collider))
				{
					hashes.Doors = Combine(hashes.Doors, each);
				}
			}
			tiles[building] = hashes;
			PerfLog.End(PerfLog.ModGroup, "NavmeshSources", start);
		}

		/// <summary>
		/// Gets the hash of the sources a tile was last built from
		/// </summary>
		/// <param name="tile">The game's key for the tile</param>
		/// <param name="hashes">Set to the hash</param>
		/// <returns>True when its sources were noted</returns>
		public static bool TryGet(Vector3Int tile, out Hashes hashes)
		{
			return(tiles.TryGetValue(tile, out hashes));
		}

		/// <summary>
		/// Puts what changed between two builds of a tile into words for the log - anything but the ground and the
		/// doors' leaves first, then the doors' leaves alone, then the ground alone
		/// </summary>
		/// <param name="was">The earlier build hashed</param>
		/// <param name="now">The later build hashed</param>
		/// <returns>The words, or null when the two were built from the same sources</returns>
		internal static string WhatChanged(Hashes was, Hashes now)
		{
			if (was.All == now.All)
			{
				return(null);
			}
			if (unchecked(was.All - was.Ground - was.Doors) != unchecked(now.All - now.Ground - now.Doors))
			{
				return("something else changed");
			}
			if (was.Doors != now.Doors)
			{
				return("a door swung");
			}
			return("the ground changed");
		}

		/// <summary>
		/// Counts a rebuild of a ground collision mesh, which the game changes in place as the ground is dug or raised
		/// </summary>
		/// <param name="mesh">The mesh</param>
		public static void GroundChanged(Mesh mesh)
		{
			if (mesh == null)
			{
				return;
			}
			groundVersions.GetOrCreateValue(mesh).Count++;
		}

		/// <summary>
		/// Forgets the tiles' hashes, as the world is left or the mod is turned off
		/// </summary>
		public static void Forget()
		{
			tiles.Clear();
			hasBuilding = false;
		}

		/// <summary>
		/// Checks whether a collider belongs to a door's leaf, remembering the answer
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <returns>True when it does</returns>
		private static bool IsDoorLeaf(Collider collider)
		{
			if (collider == null)
			{
				return(false);
			}
			if (doorLeaves.TryGetValue(collider, out object known))
			{
				return(known == DoorLeaf);
			}
			bool door = (collider.GetComponentInParent<Door>() != null);
			doorLeaves.Add(collider, (door ? DoorLeaf : NotDoorLeaf));
			return(door);
		}

		/// <summary>
		/// Hashes one source of a tile's build - its shape, area, size and place, rounded to Steps, and for a mesh, which
		/// mesh and how many times it has been rebuilt
		/// </summary>
		/// <param name="shape">The source's shape, as its NavMeshBuildSourceShape's number</param>
		/// <param name="area">The navmesh area it's built into</param>
		/// <param name="size">Its size, for a box, sphere, capsule or modifier box</param>
		/// <param name="transform">Its place, turn and scale in the world</param>
		/// <param name="objectId">The instance ID of its mesh or terrain, or 0</param>
		/// <param name="version">How many times its mesh has been rebuilt, or 0</param>
		/// <returns>The hash</returns>
		internal static ulong SourceHash(int shape, int area, Vector3 size, Matrix4x4 transform, int objectId, int version)
		{
			ulong hash = 14695981039346656037UL;
			hash = Mix(hash, (ulong)shape);
			hash = Mix(hash, (ulong)area);
			hash = Mix(hash, Round(size.x));
			hash = Mix(hash, Round(size.y));
			hash = Mix(hash, Round(size.z));
			for (int row = 0; row < 3; row++)
			{
				for (int column = 0; column < 4; column++)
				{
					hash = Mix(hash, Round(transform[row, column]));
				}
			}
			hash = Mix(hash, (ulong)objectId);
			hash = Mix(hash, (ulong)version);
			return(Scramble(hash));
		}

		/// <summary>
		/// Adds one source's hash to a tile's - a sum, so the order of the sources doesn't matter and two the same don't
		/// cancel out
		/// </summary>
		/// <param name="total">The tile's hash so far</param>
		/// <param name="each">The source's hash</param>
		/// <returns>The tile's hash with it</returns>
		internal static ulong Combine(ulong total, ulong each)
		{
			return(unchecked(total + each));
		}

		/// <summary>
		/// Rounds a size or a place to Steps
		/// </summary>
		/// <param name="value">The value</param>
		/// <returns>The steps, as bits to hash</returns>
		private static ulong Round(float value)
		{
			return(unchecked((ulong)(long)System.Math.Round(value * Steps)));
		}

		/// <summary>
		/// Mixes a value into a hash
		/// </summary>
		/// <param name="hash">The hash so far</param>
		/// <param name="value">The value</param>
		/// <returns>The hash with it</returns>
		private static ulong Mix(ulong hash, ulong value)
		{
			return(unchecked((hash ^ value) * 1099511628211UL));
		}

		/// <summary>
		/// Spreads a hash's bits, so sums of hashes stay apart (SplitMix64's finish)
		/// </summary>
		/// <param name="hash">The hash</param>
		/// <returns>The spread hash</returns>
		private static ulong Scramble(ulong hash)
		{
			unchecked
			{
				hash ^= hash >> 30;
				hash *= 0xBF58476D1CE4E5B9UL;
				hash ^= hash >> 27;
				hash *= 0x94D049BB133111EBUL;
				hash ^= hash >> 31;
			}
			return(hash);
		}
	}
}
