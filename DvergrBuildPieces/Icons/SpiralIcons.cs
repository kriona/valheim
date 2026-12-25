using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Gives the game's Dvergr spiral staircases icons drawn in the tan wood they're built in, since the game's icons
	/// show them in dark wood like the Dvergr Wood Spiral Staircases
	/// </summary>
	internal static class SpiralIcons
	{
		/// <summary>
		/// The game's left and right spiral staircases
		/// </summary>
		private const string LeftPrefab = "piece_dvergr_spiralstair";
		private const string RightPrefab = "piece_dvergr_spiralstair_right";

		/// <summary>
		/// A staircase's piece with the game's icon and the one drawn
		/// </summary>
		private class Entry
		{
			public Piece Piece;
			public Sprite Game;
			public Sprite Drawn;
		}

		/// <summary>
		/// The staircases whose icons were drawn
		/// </summary>
		private static readonly List<Entry> entries = new List<Entry>();

		/// <summary>
		/// Draws the icons the first time, or when the staircases were loaded anew - the right staircase's as the mirror
		/// image of the left's
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		public static void Draw(ZNetScene scene)
		{
			entries.RemoveAll(entry => entry.Piece == null);
			if (entries.Count > 0)
			{
				return;
			}
			Draw(scene, LeftPrefab, false);
			Draw(scene, RightPrefab, true);
		}

		/// <summary>
		/// Draws a staircase's icon, leaving it the game's when it can't be drawn, like on a dedicated server
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="name">The staircase's prefab name</param>
		/// <param name="mirrored">Whether it's drawn as the mirror image (see DvergrProps.DrawIcon)</param>
		private static void Draw(ZNetScene scene, string name, bool mirrored)
		{
			GameObject prefab = scene.GetPrefab(name);
			Piece piece = ((prefab != null) ? prefab.GetComponent<Piece>() : null);
			if (piece == null)
			{
				return;
			}
			Sprite drawn = DvergrProps.DrawIcon(scene, prefab, mirrored);
			if (drawn != null)
			{
				entries.Add(new Entry { Piece = piece, Game = piece.m_icon, Drawn = drawn });
			}
		}

		/// <summary>
		/// Shows the drawn icons, or the game's
		/// </summary>
		/// <param name="on">Whether the drawn ones are shown</param>
		public static void Apply(bool on)
		{
			foreach (Entry entry in entries)
			{
				if (entry.Piece != null)
				{
					entry.Piece.m_icon = (on ? entry.Drawn : entry.Game);
				}
			}
		}
	}
}
