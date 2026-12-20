using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;

namespace SnapPoints
{
	/// <summary>
	/// The build pieces that aren't in ZNetScene, and the game prefab each places - Dvergr Build Pieces' pieces on the
	/// hammer are copies, each swapped for the game's piece or prop as it's placed, so the copy's line decides the snap
	/// points of both, while the placed prefab has no line of its own
	/// </summary>
	/// <remarks>
	/// Dvergr Build Pieces is asked through its Link class by reflection, so neither mod references the other
	/// </remarks>
	internal static class PlacedPrefabs
	{
		/// <summary>
		/// Dvergr Build Pieces' plugin ID, its Link class and the methods that list its pieces and name the prefab each
		/// places
		/// </summary>
		private const string DvergrPiecesGuid = "kriona.DvergrBuildPieces";
		private const string DvergrPiecesLink = "DvergrBuildPieces.Link";
		private const string PlacedPrefabMethod = "PlacedPrefab";
		private const string HammerPiecesMethod = "HammerPieces";

		/// <summary>
		/// The build pieces that aren't in ZNetScene, by name
		/// </summary>
		private static readonly Dictionary<string, GameObject> offScene = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// The prefab name each of those pieces places, by the piece's name, for those another mod names one for
		/// </summary>
		private static readonly Dictionary<string, string> placed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// The build pieces that aren't in ZNetScene
		/// </summary>
		public static IEnumerable<GameObject> OffScene => offScene.Values;

		/// <summary>
		/// The pieces placing another prefab, by the piece's name, with the prefab's name
		/// </summary>
		public static IEnumerable<KeyValuePair<string, string>> Placing => placed;

		/// <summary>
		/// Forgets the pieces found, before the build pieces are read again
		/// </summary>
		public static void Clear()
		{
			offScene.Clear();
			placed.Clear();
		}

		/// <summary>
		/// Notes a build piece when it isn't in ZNetScene, with the prefab it places when Dvergr Build Pieces names one
		/// </summary>
		/// <param name="scene">The scene holding the prefab list</param>
		/// <param name="piece">A build piece's prefab</param>
		public static void Note(ZNetScene scene, GameObject piece)
		{
			if (scene.GetPrefab(piece.name) != null)
			{
				return;
			}
			offScene[piece.name] = piece;
			string prefab = AskDvergrPieces(piece.name);
			if (!string.IsNullOrEmpty(prefab))
			{
				placed[piece.name] = prefab;
			}
		}

		/// <summary>
		/// Finds a piece's prefab - in ZNetScene, or among the build pieces that aren't in it
		/// </summary>
		/// <param name="name">The prefab name</param>
		/// <returns>The prefab, or null when there's none</returns>
		public static GameObject Find(string name)
		{
			GameObject prefab = ZNetScene.instance?.GetPrefab(name);
			if (prefab == null)
			{
				offScene.TryGetValue(name, out prefab);
			}
			return(prefab);
		}

		/// <summary>
		/// The name of the prefab a piece places, which its shape is looked up by - the lid, inner part, outer square or
		/// gap of the game piece it is
		/// </summary>
		/// <param name="name">The piece's prefab name</param>
		/// <returns>The prefab it places, or its own name</returns>
		public static string Shape(string name)
		{
			return(placed.TryGetValue(name, out string prefab) ? prefab : name);
		}

		/// <summary>
		/// Asks Dvergr Build Pieces for its pieces for the hammer, whether they're on it now or not - they're only put on
		/// it while they're buildable, which can start after the build pieces are read, like when a player turns build
		/// costs off
		/// </summary>
		/// <returns>The pieces, or none when Dvergr Build Pieces isn't installed or has no such method</returns>
		public static GameObject[] DvergrPieces()
		{
			MethodInfo method = DvergrPiecesMethod(HammerPiecesMethod, Type.EmptyTypes);
			try
			{
				return((method?.Invoke(null, null) as GameObject[]) ?? new GameObject[0]);
			}
			catch (Exception e)
			{
				Plugin.Log.LogWarning("Couldn't ask Dvergr Build Pieces for its pieces: " + e.Message);
				return(new GameObject[0]);
			}
		}

		/// <summary>
		/// Asks Dvergr Build Pieces which game prefab one of its pieces places
		/// </summary>
		/// <param name="name">The piece's name</param>
		/// <returns>The prefab's name, or null when Dvergr Build Pieces isn't installed, has no such method or doesn't
		/// know the piece</returns>
		private static string AskDvergrPieces(string name)
		{
			MethodInfo method = DvergrPiecesMethod(PlacedPrefabMethod, new[] { typeof(string) });
			try
			{
				return(method?.Invoke(null, new object[] { name }) as string);
			}
			catch (Exception e)
			{
				Plugin.Log.LogWarning("Couldn't ask Dvergr Build Pieces which prefab " + name + " places: " + e.Message);
				return(null);
			}
		}

		/// <summary>
		/// Finds a method of Dvergr Build Pieces' Link class
		/// </summary>
		/// <param name="name">The method's name</param>
		/// <param name="parameters">Its parameter types</param>
		/// <returns>The method, or null when Dvergr Build Pieces isn't installed or has no such method</returns>
		private static MethodInfo DvergrPiecesMethod(string name, Type[] parameters)
		{
			if (!Chainloader.PluginInfos.TryGetValue(DvergrPiecesGuid, out PluginInfo info) || info.Instance == null)
			{
				return(null);
			}
			return(info.Instance.GetType().Assembly.GetType(DvergrPiecesLink)?.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, parameters, null));
		}
	}
}
