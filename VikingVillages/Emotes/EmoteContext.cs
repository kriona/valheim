using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How an emote reaches a viking - aimed at it, seen by it among those around, or pointed at it (see
	/// PlayerEmotes)
	/// </summary>
	internal enum EmoteRole
	{
		Faced,
		Crowd,
		Pointed
	}

	/// <summary>
	/// What the player's client knows about an emote that the viking answering it needs, sent along with it (see
	/// PlayerEmotes) - how it reaches the viking, the viking's place among those it reaches, what it's about and the
	/// player's own state
	/// </summary>
	internal class EmoteContext
	{
		/// <summary>
		/// How the emote reaches the viking, and its place among those it reaches the same way, nearest first
		/// </summary>
		public EmoteRole Role;
		public int Rank;

		/// <summary>
		/// What the emote is about - what the player points at, the enemy they cower from or the corpse they kneel at -
		/// or ZDOID.None
		/// </summary>
		public ZDOID Target = ZDOID.None;

		/// <summary>
		/// A place the emote is about - a spot along where the player points, or the fire they rest at
		/// </summary>
		public Vector3 Point;

		/// <summary>
		/// Whether the player fell just before, or died not long before
		/// </summary>
		public bool Fell;
		public bool Died;

		/// <summary>
		/// The best of the player's fighting skills
		/// </summary>
		public float Skill;

		/// <summary>
		/// Writes it into a package to send with the emote
		/// </summary>
		/// <returns>The package</returns>
		public ZPackage Write()
		{
			ZPackage package = new ZPackage();
			package.Write((int)Role);
			package.Write(Rank);
			package.Write(Target);
			package.Write(Point);
			package.Write(Fell);
			package.Write(Died);
			package.Write(Skill);
			return(package);
		}

		/// <summary>
		/// Reads it from the package sent with an emote
		/// </summary>
		/// <param name="package">The package</param>
		/// <returns>What it says</returns>
		public static EmoteContext Read(ZPackage package)
		{
			EmoteContext context = new EmoteContext();
			context.Role = (EmoteRole)package.ReadInt();
			context.Rank = package.ReadInt();
			context.Target = package.ReadZDOID();
			context.Point = package.ReadVector3();
			context.Fell = package.ReadBool();
			context.Died = package.ReadBool();
			context.Skill = package.ReadSingle();
			return(context);
		}

		/// <summary>
		/// Copies it, with another role and place, for another viking the emote reaches
		/// </summary>
		/// <param name="role">How it reaches that viking</param>
		/// <param name="rank">Its place among those it reaches the same way</param>
		/// <param name="target">What it's about for that viking</param>
		/// <returns>The copy</returns>
		public EmoteContext For(EmoteRole role, int rank, ZDOID target)
		{
			EmoteContext copy = (EmoteContext)MemberwiseClone();
			copy.Role = role;
			copy.Rank = rank;
			copy.Target = target;
			return(copy);
		}
	}
}
