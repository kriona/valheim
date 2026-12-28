using System.Collections.Generic;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// What the server tells every client about the valkyrie from the end of the game, for her marker on the map (see
	/// ValkyrieMarker) - where she is, and what she looks like and is called by whom
	/// </summary>
	internal class ValkyrieSighting
	{
		/// <summary>
		/// How far she has to have moved for the clients to be told, in meters
		/// </summary>
		internal const float MoveLeast = 1f;

		/// <summary>
		/// How fast her marker catches up with where she was last seen, in meters a second, as fast as the game's player
		/// markers do, and the distance past which it's put there at once, since she's fast traveled
		/// </summary>
		internal const float GlideSpeed = 200f;
		internal const float JumpDistance = 400f;

		/// <summary>
		/// Her ZDO, where she is, her color as her ZDO holds it - the index of one of the mod's own or -1, and the ID of
		/// one another mod adds or "" - her name or "" when she has none yet, and the IDs of the players who know it
		/// </summary>
		public ZDOID Id;
		public Vector3 Position;
		public int Color = -1;
		public string AddedColor = "";
		public string Name = "";
		public List<long> Known = new List<long>();

		/// <summary>
		/// Checks whether two sightings show her marker the same way, give or take MoveLeast
		/// </summary>
		/// <param name="a">One sighting, or null when there's no such valkyrie</param>
		/// <param name="b">The other, or null when there's no such valkyrie</param>
		/// <returns>True when they do</returns>
		internal static bool Same(ValkyrieSighting a, ValkyrieSighting b)
		{
			if (a == null || b == null)
			{
				return(a == b);
			}
			if (a.Id != b.Id || a.Color != b.Color || a.AddedColor != b.AddedColor || a.Name != b.Name || a.Known.Count != b.Known.Count)
			{
				return(false);
			}
			for (int i = 0; i < a.Known.Count; i++)
			{
				if (a.Known[i] != b.Known[i])
				{
					return(false);
				}
			}
			return(Vector3.Distance(a.Position, b.Position) < MoveLeast);
		}

		/// <summary>
		/// Writes a sighting into a package - whether there is one, then what it holds
		/// </summary>
		/// <param name="pkg">The package, written to</param>
		/// <param name="sighting">The sighting, or null when there's no such valkyrie</param>
		internal static void Write(ZPackage pkg, ValkyrieSighting sighting)
		{
			pkg.Write(sighting != null);
			if (sighting == null)
			{
				return;
			}
			pkg.Write(sighting.Id);
			pkg.Write(sighting.Position);
			pkg.Write(sighting.Color);
			pkg.Write(sighting.AddedColor);
			pkg.Write(sighting.Name);
			pkg.Write(sighting.Known.Count);
			foreach (long id in sighting.Known)
			{
				pkg.Write(id);
			}
		}

		/// <summary>
		/// Reads a sighting written by Write from a package
		/// </summary>
		/// <param name="pkg">The package</param>
		/// <returns>The sighting, or null when there's no such valkyrie</returns>
		internal static ValkyrieSighting Read(ZPackage pkg)
		{
			if (!pkg.ReadBool())
			{
				return(null);
			}
			ValkyrieSighting sighting = new ValkyrieSighting();
			sighting.Id = pkg.ReadZDOID();
			sighting.Position = pkg.ReadVector3();
			sighting.Color = pkg.ReadInt();
			sighting.AddedColor = pkg.ReadString();
			sighting.Name = pkg.ReadString();
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				sighting.Known.Add(pkg.ReadLong());
			}
			return(sighting);
		}

		/// <summary>
		/// The name her marker shows a player - hers once she's told them it, and plain valkyrie until then, as over her
		/// head (see ValkyrieTalk.ShownName)
		/// </summary>
		/// <param name="playerId">The player's ID</param>
		/// <returns>The name</returns>
		internal string Label(long playerId)
		{
			return((Name.Length > 0 && Known.Contains(playerId)) ? Name : ValkyriePrefab.DisplayName);
		}

		/// <summary>
		/// Works out where her marker goes next on its way to where she was last seen
		/// </summary>
		/// <param name="from">Where the marker is</param>
		/// <param name="to">Where she was last seen</param>
		/// <param name="time">The time since it last moved, in seconds</param>
		/// <returns>Where it goes</returns>
		internal static Vector3 Glide(Vector3 from, Vector3 to, float time)
		{
			if (Vector3.Distance(from, to) > JumpDistance)
			{
				return(to);
			}
			return(Vector3.MoveTowards(from, to, GlideSpeed * time));
		}
	}
}
