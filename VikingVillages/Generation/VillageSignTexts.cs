using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What's written on each of a village's signs, kept on its generator by where the sign stands, so a sign the
	/// vikings build back says what it said before - its name, or what a player wrote over it, with who wrote it. The
	/// client that owns the generator notes the signs standing each time it looks at them (see VillageSigns.TrySwap),
	/// keeping what it noted of those gone until they're built back, and dropping a sign's once it's no longer among the
	/// village's noted pieces
	/// </summary>
	internal static class VillageSignTexts
	{
		/// <summary>
		/// On a village's generator, what's written on its signs (see Write)
		/// </summary>
		internal static readonly int TextsKey = "kriona.VikingVillages.villageSignTexts".GetStableHashCode();

		/// <summary>
		/// What's written on a sign, where it stands
		/// </summary>
		internal struct Entry
		{
			public Vector3 Position;
			public string Text;
			public string Author;
			public string AuthorName;
		}

		/// <summary>
		/// Notes what's written on a village's signs standing now, keeping what was noted of those that aren't, and
		/// writes it to the generator when it changed
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="seen">The signs standing now</param>
		/// <param name="noted">Where the village's noted signs stand, or null before its pieces are noted, which keeps
		/// every sign's</param>
		/// <returns>True when it changed</returns>
		internal static bool Note(Village village, List<Entry> seen, List<Vector3> noted)
		{
			List<Entry> kept = Read(village.Zdo);
			List<Entry> merged = Merge(kept, seen, noted);
			if (Same(kept, merged))
			{
				return(false);
			}
			village.Zdo.Set(TextsKey, Write(merged));
			return(true);
		}

		/// <summary>
		/// Finds what was written on a village's sign that stood at a spot
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="position">Where the sign stood</param>
		/// <param name="entry">Set to what was written on it</param>
		/// <returns>False when nothing was noted there</returns>
		internal static bool Find(Village village, Vector3 position, out Entry entry)
		{
			return(Find(Read(village.Zdo), position, out entry));
		}

		/// <summary>
		/// Finds what was written on the sign that stood at a spot, among those noted - the nearest that's taken for the
		/// one there (see VillageRecords.Matches)
		/// </summary>
		/// <param name="entries">What was noted</param>
		/// <param name="position">Where the sign stood</param>
		/// <param name="entry">Set to what was written on it</param>
		/// <returns>False when nothing was noted there</returns>
		internal static bool Find(List<Entry> entries, Vector3 position, out Entry entry)
		{
			entry = default(Entry);
			float nearest = float.MaxValue;
			foreach (Entry candidate in entries)
			{
				float distance = Vector3.Distance(candidate.Position, position);
				if (distance < nearest && VillageRecords.Matches(candidate.Position, position))
				{
					entry = candidate;
					nearest = distance;
				}
			}
			return(nearest < float.MaxValue);
		}

		/// <summary>
		/// Works out what's noted of a village's signs from what was noted and the signs standing now - each standing
		/// sign's text in place of what was noted where it stands, keeping its place in the list, or added at the end, what
		/// was noted of the others kept, and with the village's pieces noted, only those where a noted sign stands
		/// </summary>
		/// <param name="kept">What was noted</param>
		/// <param name="seen">The signs standing now</param>
		/// <param name="noted">Where the village's noted signs stand, or null to keep every sign's</param>
		/// <returns>What's noted now, a new list</returns>
		internal static List<Entry> Merge(List<Entry> kept, List<Entry> seen, List<Vector3> noted)
		{
			List<Entry> merged = new List<Entry>(kept);
			foreach (Entry sign in seen)
			{
				int at = merged.FindIndex((Entry entry) => VillageRecords.Matches(entry.Position, sign.Position));
				if (at < 0)
				{
					merged.Add(sign);
				}
				else
				{
					merged[at] = sign;
				}
			}
			if (noted != null)
			{
				merged.RemoveAll((Entry entry) => !noted.Exists((Vector3 position) => VillageRecords.Matches(position, entry.Position)));
			}
			return(merged);
		}

		/// <summary>
		/// Checks whether two lists of what's noted of a village's signs say the same, in the same order
		/// </summary>
		/// <param name="a">The first</param>
		/// <param name="b">The second</param>
		/// <returns>True when they do</returns>
		internal static bool Same(List<Entry> a, List<Entry> b)
		{
			if (a.Count != b.Count)
			{
				return(false);
			}
			for (int i = 0; i < a.Count; i++)
			{
				if (a[i].Position != b[i].Position || a[i].Text != b[i].Text || a[i].Author != b[i].Author || a[i].AuthorName != b[i].AuthorName)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Writes what's noted of a village's signs
		/// </summary>
		/// <param name="entries">What's noted</param>
		/// <returns>The bytes</returns>
		internal static byte[] Write(List<Entry> entries)
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(entries.Count);
			foreach (Entry entry in entries)
			{
				pkg.Write(entry.Position);
				pkg.Write(entry.Text ?? "");
				pkg.Write(entry.Author ?? "");
				pkg.Write(entry.AuthorName ?? "");
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads what's noted of a village's signs
		/// </summary>
		/// <param name="bytes">The bytes, or null</param>
		/// <returns>What's noted, none when nothing is</returns>
		internal static List<Entry> Read(byte[] bytes)
		{
			List<Entry> entries = new List<Entry>();
			if (bytes == null || bytes.Length == 0)
			{
				return(entries);
			}
			ZPackage pkg = new ZPackage(bytes);
			int count = pkg.ReadInt();
			for (int i = 0; i < count; i++)
			{
				entries.Add(new Entry { Position = pkg.ReadVector3(), Text = pkg.ReadString(), Author = pkg.ReadString(), AuthorName = pkg.ReadString() });
			}
			return(entries);
		}

		/// <summary>
		/// Reads what's noted of a village's signs from its generator
		/// </summary>
		/// <param name="zdo">The generator's ZDO</param>
		/// <returns>What's noted, none when nothing is</returns>
		private static List<Entry> Read(ZDO zdo)
		{
			return(Read(zdo.GetByteArray(TextsKey)));
		}
	}
}
