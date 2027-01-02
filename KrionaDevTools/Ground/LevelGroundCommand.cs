using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Splatform;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// The zz_levelground console command, for clearing a building site while testing - leveling the ground in a
	/// square or circle around the player to the height of the ground under them, painting it as a hoe's path so no grass grows
	/// there, taking away the trees, logs, stumps, rocks, bushes and pickables standing in it, and the building pieces
	/// once that's confirmed, and with FloorWord covering it with stone floors (see LevelGroundRules) - noting what it
	/// changes as it goes so zz_undo can put it back (see GroundUndo)
	/// </summary>
	/// <remarks>
	/// It changes the world the way a player's game does, so it works on a dedicated server: each zone's ground is
	/// changed through its own terrain compiler, which this client takes over so it can save the change for everyone,
	/// and what it takes away and builds goes through the objects' own network views, as when a player destroys or places
	/// something
	/// </remarks>
	internal static class LevelGroundCommand
	{
		/// <summary>
		/// The command's name, and the stone floor's prefab
		/// </summary>
		private const string Command = "zz_levelground";
		private const string FloorPrefab = "stone_floor_2x2";

		/// <summary>
		/// How long a request held back for building pieces in its area can still be confirmed, in seconds, and how
		/// many of the pieces' names the console lists
		/// </summary>
		private const float ConfirmTime = 120f;
		private const int ListedPieces = 4;

		/// <summary>
		/// A request held back for building pieces in its area, until it's confirmed
		/// </summary>
		private class Pending
		{
			/// <summary>
			/// The area's middle, at the height it's leveled to
			/// </summary>
			public Vector3 Center;

			/// <summary>
			/// How far out it reaches, in meters, whether it's a circle rather than a square, and whether to cover it with
			/// stone floors
			/// </summary>
			public int Reach;
			public bool Circle;
			public bool Floor;

			/// <summary>
			/// When it was asked for
			/// </summary>
			public float AskedAt;
		}

		/// <summary>
		/// The request held back for building pieces in its area, or null
		/// </summary>
		private static Pending pending;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			DevCommands.Add(Command, "<meters> [" + LevelGroundRules.CircleWord + "] [" + LevelGroundRules.FloorWord + "] [" + LevelGroundRules.ConfirmWord + "] - levels the ground in a square reaching that many meters out from you in each direction, up to " + LevelGroundRules.MostReach + ", to the height of the ground under you, paints it as a path so no grass grows, and takes away the trees, logs, stumps, rocks, bushes and pickables in it. " + LevelGroundRules.CircleWord + " levels a circle instead. " + LevelGroundRules.FloorWord + " covers it with stone floors. With building pieces in it, " + Command + " " + LevelGroundRules.ConfirmWord + " destroys them and goes ahead", Run, () => new List<string> { LevelGroundRules.CircleWord, LevelGroundRules.FloorWord, LevelGroundRules.ConfirmWord });
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNetScene.instance == null || ZoneSystem.instance == null)
			{
				args.Context.AddString("Load into a world first");
				return;
			}
			List<string> words = new List<string>();
			for (int i = 1; i < args.Length; i++)
			{
				words.Add(args[i]);
			}
			if (!LevelGroundRules.TryParse(words, out LevelGroundRules.Request request, out string error))
			{
				args.Context.AddString(error);
				return;
			}
			if (!request.HasReach)
			{
				if (!request.Confirm)
				{
					args.Context.AddString("Give how many meters out from you to level, like " + Command + " 10, or " + Command + " 10 " + LevelGroundRules.FloorWord + " to cover it with stone floors");
					return;
				}
				if (pending == null || Time.time - pending.AskedAt > ConfirmTime)
				{
					pending = null;
					args.Context.AddString("Nothing to confirm - ask for the ground to level first, like " + Command + " 10");
					return;
				}
				Pending confirmed = pending;
				pending = null;
				LevelAndNote(args, player, confirmed.Center, confirmed.Reach, confirmed.Circle, confirmed.Floor);
				return;
			}
			Vector3 center = LevelGroundRules.SnapCenter(player.transform.position);
			center.y = ZoneSystem.instance.GetGroundHeight(center);
			List<string> pieces = PiecesIn(center, request.Reach, request.Circle);
			if (pieces.Count > 0 && !request.Confirm)
			{
				pending = new Pending { Center = center, Reach = request.Reach, Circle = request.Circle, Floor = request.Floor, AskedAt = Time.time };
				args.Context.AddString("There " + ((pieces.Count == 1) ? "is 1 building piece" : "are " + pieces.Count + " building pieces") + " in the area - " + PieceNames(pieces) + ". Type " + Command + " " + LevelGroundRules.ConfirmWord + " within " + ConfirmTime.ToString("F0") + " seconds to destroy them, dropping nothing - chests and what's in them too - and level it");
				return;
			}
			pending = null;
			LevelAndNote(args, player, center, request.Reach, request.Circle, request.Floor);
		}

		/// <summary>
		/// Levels the area, says what it did and adds it to zz_undo's history, so it can be undone
		/// </summary>
		/// <remarks>
		/// It only gets here with building pieces in the area once that's been confirmed
		/// </remarks>
		/// <param name="args">The command line, to answer on</param>
		/// <param name="player">The local player, who builds the floors</param>
		/// <param name="center">The area's middle, at the height it's leveled to</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		/// <param name="floor">Whether to cover it with stone floors</param>
		private static void LevelAndNote(Terminal.ConsoleEventArgs args, Player player, Vector3 center, int reach, bool circle, bool floor)
		{
			args.Context.AddString(Level(player, center, reach, circle, floor, out GroundUndo undo));
			UndoHistory.NoteGround(undo);
		}

		/// <summary>
		/// Levels the area - taking away what stands in it, building pieces included, flattening its ground and
		/// painting it as a path, and covering it with stone floors when asked - noting what it changes so it can be put
		/// back
		/// </summary>
		/// <param name="player">The local player, who builds the floors</param>
		/// <param name="center">The area's middle, at the height it's leveled to</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		/// <param name="floor">Whether to cover it with stone floors</param>
		/// <param name="undo">Set to what it changed, for zz_undo</param>
		/// <returns>What it did</returns>
		internal static string Level(Player player, Vector3 center, int reach, bool circle, bool floor, out GroundUndo undo)
		{
			undo = new GroundUndo(center, reach, circle, floor);
			Dictionary<string, int> cleared = Clear(center, reach, circle, undo);
			FlattenAndPath(center, reach, circle, undo, out int changed, out int stopped);
			int floors = (floor ? LayFloors(player, center, reach, circle, undo) : 0);
			if (floors > 0)
			{
				LiftOntoFloors(player, center, reach, circle);
			}
			int total = 0;
			List<string> kinds = new List<string>();
			foreach (KeyValuePair<string, int> kind in cleared)
			{
				total += kind.Value;
				kinds.Add(kind.Value + " " + kind.Key);
			}
			int side = reach * 2;
			string message = "Leveled " + (circle ? "a circle " + side + " meters across" : side + " by " + side + " meters") + " around " + Coords.Of(center) + " to a height of " + center.y.ToString("F1") + " and painted it as a path - " + changed + " ground points moved, " + ((total > 0) ? "took away " + string.Join(", ", kinds) : "nothing to take away") + (floor ? ", " + floors + " stone floors laid" : "");
			if (stopped > 0)
			{
				message += ". " + stopped + " ground points were more than " + GroundRules.MostDelta.ToString("F0") + " meters from the ground the world made, as far as the game lets ground be raised or dug, so they stop there";
			}
			Plugin.Log.LogInfo("Ground: " + message);
			return(message);
		}

		/// <summary>
		/// Checks whether an object is a building piece - a player's or one of the world's ruins, leaving out the rocks
		/// PlanBuild is let select (see PetrifiedPieces)
		/// </summary>
		/// <param name="target">The object</param>
		/// <returns>True when it is</returns>
		private static bool IsPiece(GameObject target)
		{
			if (target.GetComponent<Piece>() != null)
			{
				return(!PetrifiedPieces.IsPetrified(target));
			}
			return(LevelGroundRules.IsAshlandsPiece(Utils.GetPrefabName(target)));
		}

		/// <summary>
		/// Finds the building pieces standing in the area (see IsPiece)
		/// </summary>
		/// <param name="center">The area's middle</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		/// <returns>Each piece's name - its prefab's for one the game gives no name, like "Ashlands Wall 2x2"</returns>
		private static List<string> PiecesIn(Vector3 center, int reach, bool circle)
		{
			List<string> pieces = new List<string>();
			foreach (ZNetView view in ZNetScene.instance.m_instances.Values)
			{
				if (view == null || !view.IsValid() || !LevelGroundRules.InArea(center, reach, circle,view.transform.position))
				{
					continue;
				}
				if (!IsPiece(view.gameObject))
				{
					continue;
				}
				Piece piece = view.GetComponent<Piece>();
				if (piece == null)
				{
					pieces.Add(Utils.GetPrefabName(view.gameObject).Replace('_', ' '));
				}
				else
				{
					pieces.Add((Localization.instance != null) ? Localization.instance.Localize(piece.m_name) : piece.m_name);
				}
			}
			return(pieces);
		}

		/// <summary>
		/// Names the kinds of building pieces in the area, the first few with how many of each
		/// </summary>
		/// <param name="pieces">Each piece's name</param>
		/// <returns>The names, like "3 Wood wall, 1 Bed"</returns>
		private static string PieceNames(List<string> pieces)
		{
			Dictionary<string, int> counts = new Dictionary<string, int>();
			foreach (string name in pieces)
			{
				counts.TryGetValue(name, out int count);
				counts[name] = count + 1;
			}
			List<KeyValuePair<string, int>> sorted = new List<KeyValuePair<string, int>>(counts);
			sorted.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => b.Value.CompareTo(a.Value));
			List<string> names = new List<string>();
			for (int i = 0; i < sorted.Count && i < ListedPieces; i++)
			{
				names.Add(sorted[i].Value + " " + sorted[i].Key);
			}
			return(string.Join(", ", names) + ((sorted.Count > ListedPieces) ? " and more" : ""));
		}

		/// <summary>
		/// Takes away the building pieces, trees, logs, stumps, rocks, bushes, pickables and the rest of the world's
		/// vegetation standing in the area, dropping nothing - leaving creatures, dropped items, chests that aren't
		/// building pieces, like a tombstone, and creature spawners like a greydwarf nest
		/// </summary>
		/// <param name="center">The area's middle</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		/// <param name="undo">Where to note what it takes away</param>
		/// <returns>How many it took away, by kind</returns>
		private static Dictionary<string, int> Clear(Vector3 center, int reach, bool circle, GroundUndo undo)
		{
			HashSet<int> vegetation = new HashSet<int>();
			foreach (ZoneSystem.ZoneVegetation entry in ZoneSystem.instance.m_vegetation)
			{
				if (entry != null && entry.m_prefab != null)
				{
					vegetation.Add(entry.m_prefab.name.GetStableHashCode());
				}
			}
			Dictionary<string, int> cleared = new Dictionary<string, int>();
			foreach (ZNetView view in new List<ZNetView>(ZNetScene.instance.m_instances.Values))
			{
				if (view == null || !view.IsValid() || !LevelGroundRules.InArea(center, reach, circle,view.transform.position))
				{
					continue;
				}
				string kind = ClearedKind(view.gameObject, vegetation.Contains(view.GetZDO().GetPrefab()));
				if (kind.Length == 0)
				{
					continue;
				}
				view.ClaimOwnership();
				undo.NoteRemoved(view);
				ZNetScene.instance.Destroy(view.gameObject);
				cleared.TryGetValue(kind, out int count);
				cleared[kind] = count + 1;
			}
			return(cleared);
		}

		/// <summary>
		/// Says what kind of thing an object is when the command takes it away - a building piece, a tree, log or stump,
		/// a rock, a pickable or other vegetation - or nothing when it's left
		/// </summary>
		/// <param name="target">The object</param>
		/// <param name="isVegetation">Whether its prefab is one of the world's vegetation</param>
		/// <returns>The kind, plural, or empty when it's left</returns>
		private static string ClearedKind(GameObject target, bool isVegetation)
		{
			if (IsPiece(target))
			{
				return("building pieces");
			}
			if (target.GetComponent<Character>() != null || target.GetComponent<ItemDrop>() != null || target.GetComponent<Container>() != null || target.GetComponent<SpawnArea>() != null || target.GetComponent<TerrainComp>() != null)
			{
				return("");
			}
			Destructible destructible = target.GetComponent<Destructible>();
			if (target.GetComponent<TreeBase>() != null || target.GetComponent<TreeLog>() != null || (destructible != null && destructible.m_destructibleType == DestructibleType.Tree))
			{
				return("trees, logs and stumps");
			}
			if (target.GetComponent<MineRock>() != null || target.GetComponent<MineRock5>() != null)
			{
				return("rocks");
			}
			if (target.GetComponent<Pickable>() != null || target.GetComponent<PickableItem>() != null)
			{
				return("pickables");
			}
			if (destructible != null || isVegetation)
			{
				return("bushes, stones and other vegetation");
			}
			return("");
		}

		/// <summary>
		/// Flattens the ground in the area to the height of its middle, the way the game's level operation does (see
		/// GroundRules.LevelDelta), and paints it as the hoe's path does, which keeps grass from growing there (see
		/// PathPaint) - rebuilding it at once so the floors laid next stand on it
		/// </summary>
		/// <param name="center">The area's middle, at the height it's leveled to</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		/// <param name="undo">Where to note the ground points as they were before</param>
		/// <param name="changed">Set to how many ground points it moved</param>
		/// <param name="stopped">Set to how many of them couldn't be moved all the way</param>
		private static void FlattenAndPath(Vector3 center, int reach, bool circle, GroundUndo undo, out int changed, out int stopped)
		{
			changed = 0;
			stopped = 0;
			List<Heightmap> maps = new List<Heightmap>();
			Heightmap.FindHeightmap(center, reach * 1.5f + 1f, maps);
			foreach (Heightmap map in maps)
			{
				TerrainComp terrain = map.GetAndCreateTerrainCompiler();
				if (terrain == null || !terrain.m_initialized || terrain.m_nview == null || !terrain.m_nview.IsValid())
				{
					continue;
				}
				terrain.m_nview.ClaimOwnership();
				int size = terrain.m_width + 1;
				int half = map.m_width / 2;
				float target = center.y - map.transform.position.y;
				bool any = false;
				for (int i = 0; i < size; i++)
				{
					for (int j = 0; j < size; j++)
					{
						Vector3 vertex = map.transform.position + new Vector3((j - half) * map.m_scale, 0f, (i - half) * map.m_scale);
						if (!LevelGroundRules.InArea(center, reach, circle,vertex))
						{
							continue;
						}
						int index = i * size + j;
						float height = map.GetHeight(j, i);
						if (Mathf.Abs(height - target) <= GroundRules.Tolerance)
						{
							continue;
						}
						undo.NoteHeight(terrain, index);
						terrain.m_levelDelta[index] = GroundRules.LevelDelta(terrain.m_levelDelta[index], terrain.m_smoothDelta[index], height, target, out bool reached);
						terrain.m_smoothDelta[index] = 0f;
						terrain.m_modifiedHeight[index] = true;
						any = true;
						changed++;
						if (!reached)
						{
							stopped++;
						}
					}
				}
				if (PathPaint(map, terrain, center, reach, circle, undo))
				{
					any = true;
				}
				if (any)
				{
					// Of two compilers in a zone the game keeps the one with more operations. Another player's game that sees
					// one more regrows the grass only around the last one's spot
					terrain.m_operations++;
					terrain.m_lastOpPoint = center;
					terrain.m_lastOpRadius = reach * 1.5f;
					terrain.Save();
					map.Poke(0, false);
				}
			}
			if (ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(center, reach * 1.5f);
			}
		}

		/// <summary>
		/// Paints the ground of one zone in the area as the hoe's path does, the game's dirt - each square meter of its
		/// paint whose middle lies in the area, keeping what else the paint holds, the way TerrainComp.PaintCleared
		/// does. Ground painted that way counts as cleared, where no grass grows (see Heightmap.IsCleared)
		/// </summary>
		/// <param name="map">The zone's heightmap</param>
		/// <param name="terrain">Its terrain compiler, owned by this client</param>
		/// <param name="center">The area's middle</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		/// <param name="undo">Where to note the paint as it was before</param>
		/// <returns>True when it painted anything</returns>
		private static bool PathPaint(Heightmap map, TerrainComp terrain, Vector3 center, int reach, bool circle, GroundUndo undo)
		{
			int size = terrain.m_width + 1;
			int half = (map.m_width + 1) / 2;
			Color dirt = Heightmap.m_paintMaskDirt;
			bool any = false;
			for (int i = 0; i < size; i++)
			{
				for (int j = 0; j < size; j++)
				{
					Vector3 cell = map.transform.position + new Vector3(GroundRules.MaskCellOffset(j, half, map.m_scale), 0f, GroundRules.MaskCellOffset(i, half, map.m_scale));
					if (!LevelGroundRules.InArea(center, reach, circle,cell))
					{
						continue;
					}
					int index = i * size + j;
					Color paint = terrain.m_paintMask[index];
					if (terrain.m_modifiedPaint[index] && paint.r == dirt.r && paint.g == dirt.g && paint.b == dirt.b)
					{
						continue;
					}
					undo.NotePaint(terrain, index);
					paint.r = dirt.r;
					paint.g = dirt.g;
					paint.b = dirt.b;
					terrain.m_paintMask[index] = paint;
					terrain.m_modifiedPaint[index] = true;
					any = true;
				}
			}
			return(any);
		}

		/// <summary>
		/// Covers the area with stone floors on the leveled ground, built by the player the way the game places a piece
		/// they build (see Player.PlacePiece), so they can take them down with a hammer like their own
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="center">The area's middle, at the ground's height</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		/// <param name="undo">Where to note the floors laid</param>
		/// <returns>How many floors it laid</returns>
		private static int LayFloors(Player player, Vector3 center, int reach, bool circle, GroundUndo undo)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(FloorPrefab);
			if (prefab == null)
			{
				Plugin.Log.LogWarning("Ground: found no " + FloorPrefab + " prefab to lay");
				return(0);
			}
			int laid = 0;
			foreach (Vector3 spot in LevelGroundRules.FloorSpots(center, reach, circle))
			{
				GameObject floor = Object.Instantiate(prefab, spot + Vector3.up * LevelGroundRules.FloorLift, Quaternion.identity);
				Piece piece = floor.GetComponent<Piece>();
				if (piece != null)
				{
					piece.SetCreator(player.GetPlayerID(), PlatformManager.DistributionPlatform.LocalUser.PlatformUserID);
				}
				WearNTear wear = floor.GetComponent<WearNTear>();
				if (wear != null)
				{
					wear.OnPlaced();
				}
				undo.NoteFloor(floor.GetComponent<ZNetView>());
				laid++;
			}
			return(laid);
		}

		/// <summary>
		/// Moves the player up onto the stone floors just laid when they'd be caught inside them (see
		/// LevelGroundRules.InsideFloors) - at once, keeping the way they face, rather than teleporting them, which fades
		/// the screen (see Player.TeleportTo)
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="center">The area's middle, at the height it was leveled to</param>
		/// <param name="reach">How far out it reaches, in meters</param>
		/// <param name="circle">Whether it's a circle rather than a square</param>
		private static void LiftOntoFloors(Player player, Vector3 center, int reach, bool circle)
		{
			Vector3 feet = player.transform.position;
			if (!LevelGroundRules.InsideFloors(center, reach, circle, feet))
			{
				return;
			}
			Vector3 spot = new Vector3(feet.x, LevelGroundRules.FloorTop(center), feet.z);
			player.transform.position = spot;
			if (player.m_body != null)
			{
				player.m_body.position = spot;
				player.m_body.linearVelocity = Vector3.zero;
			}
		}
	}
}
