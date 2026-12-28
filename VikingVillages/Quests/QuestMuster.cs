using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Whether a quest's vikings leave together, wait for each other or call the quest off - worked out from how far each
	/// has got with packing, apart from the game, so it can be tested (see VillageQuests.LookAtMuster)
	/// </summary>
	internal static class QuestMuster
	{
		/// <summary>
		/// How far a viking has got with getting ready for a quest - whether it has started packing, has what it's to
		/// spend there, the tool it takes and any food at all (each noted for one that needs none too, like a PC or NPC
		/// Dvergr its food), needs nothing more from the chests, and stands at the spot they leave from or is on board its
		/// boat
		/// </summary>
		[System.Flags]
		internal enum PackState
		{
			None = 0,
			Started = 1,
			HasSpend = 2,
			HasTool = 4,
			HasFood = 8,
			Packed = 16,
			There = 32
		}

		/// <summary>
		/// What a quest's vikings do
		/// </summary>
		internal enum Call
		{
			Wait,
			Go,
			CallOff
		}

		/// <summary>
		/// What a quest is called off for - what one of its vikings lacks, or that nobody who can go has what the quest
		/// needs, or that nobody can go at all
		/// </summary>
		internal enum Lack
		{
			None,
			Spend,
			Tool,
			Food,
			Nobody
		}

		/// <summary>
		/// One of a quest's vikings - its GUID, whether it's loaded in the village, stands frozen out of every player's
		/// simulated area, how far it has got, and whether it takes something along to spend there, takes a tool from a
		/// chest or works with one it already carries
		/// </summary>
		internal class Member
		{
			public string Id = "";
			public bool Here = true;
			public bool Frozen;
			public PackState State;
			public bool BringsSpend;
			public bool BringsTool;
			public bool OwnsTool;

			/// <summary>
			/// Checks whether the viking has got as far as a state
			/// </summary>
			/// <param name="state">The state</param>
			/// <returns>True when it has</returns>
			public bool Has(PackState state)
			{
				return((State & state) == state);
			}

			/// <summary>
			/// Finds what the viking can't leave without that it lacks
			/// </summary>
			/// <param name="fights">Whether the quest fights</param>
			/// <returns>What it lacks, or None</returns>
			public Lack Lacks(bool fights)
			{
				if (BringsSpend && !Has(PackState.HasSpend))
				{
					return(Lack.Spend);
				}
				if (BringsTool && !Has(PackState.HasTool))
				{
					return(Lack.Tool);
				}
				return((fights && !Has(PackState.HasFood)) ? Lack.Food : Lack.None);
			}

			/// <summary>
			/// Checks whether the viking can leave now, with the others - in the village, packed and at the spot they leave
			/// from
			/// </summary>
			/// <param name="fights">Whether the quest fights</param>
			/// <returns>True when it can</returns>
			public bool Ready(bool fights)
			{
				return(CanGo() && Has(PackState.Packed | PackState.There) && Lacks(fights) == Lack.None);
			}

			/// <summary>
			/// Checks whether the viking can go along at all - in the village, not frozen, and having started to pack
			/// </summary>
			/// <returns>True when it can</returns>
			public bool CanGo()
			{
				return(Here && !Frozen && Has(PackState.Started));
			}
		}

		/// <summary>
		/// What a quest's vikings do, the GUIDs of those left behind when they go, and when the quest is called off, for
		/// what, and the GUID of the one who lacks it, or "" when it's nobody in particular
		/// </summary>
		internal class Verdict
		{
			public Call Call;
			public List<string> LeftBehind = new List<string>();
			public Lack Lack;
			public string Who = "";
		}

		/// <summary>
		/// Writes how far a viking has got with getting ready for a quest, for its ZDO
		/// </summary>
		/// <param name="questId">The quest's ID</param>
		/// <param name="state">How far it has got</param>
		/// <returns>The note</returns>
		public static string Encode(string questId, PackState state)
		{
			return(questId + "|" + (int)state);
		}

		/// <summary>
		/// Reads how far a viking has got with getting ready for a quest from the note on its ZDO
		/// </summary>
		/// <param name="note">The note, or ""</param>
		/// <param name="questId">The quest's ID</param>
		/// <returns>How far it has got, None when the note is for another quest or there's none</returns>
		public static PackState Decode(string note, string questId)
		{
			int split = (note ?? "").LastIndexOf('|');
			if (split < 0 || note.Substring(0, split) != questId || !int.TryParse(note.Substring(split + 1), out int state))
			{
				return(PackState.None);
			}
			return((PackState)state);
		}

		/// <summary>
		/// Works out what a quest's vikings do. Once all of them are ready, they go. Until their time is up they wait for
		/// those who aren't. Then those missing, frozen or not packing yet are left behind, and the quest is called off
		/// when anyone else lacks what they're to spend, their tool or any food for a fight - or else they go, those who
		/// never got to the spot they leave from too. With nobody left to go, or nobody with what the quest spends or a
		/// tool for its work, it's called off
		/// </summary>
		/// <param name="members">The quest's vikings</param>
		/// <param name="fights">Whether the quest fights</param>
		/// <param name="timeUp">Whether the time they had to get ready is up</param>
		/// <param name="needsSpend">Whether the quest takes along something to spend there</param>
		/// <param name="needsTool">Whether its work takes a tool</param>
		/// <returns>What they do</returns>
		public static Verdict Decide(List<Member> members, bool fights, bool timeUp, bool needsSpend, bool needsTool)
		{
			Verdict verdict = new Verdict();
			if (!timeUp && !members.TrueForAll((Member member) => member.Ready(fights)))
			{
				return(verdict);
			}
			List<Member> going = members.FindAll((Member member) => member.CanGo());
			Member lacking = going.Find((Member member) => member.Lacks(fights) != Lack.None);
			if (lacking != null)
			{
				return(new Verdict { Call = Call.CallOff, Lack = lacking.Lacks(fights), Who = lacking.Id });
			}
			if (going.Count == 0)
			{
				return(new Verdict { Call = Call.CallOff, Lack = Lack.Nobody });
			}
			if (needsSpend && !going.Exists((Member member) => member.BringsSpend))
			{
				return(new Verdict { Call = Call.CallOff, Lack = Lack.Spend });
			}
			if (needsTool && !going.Exists((Member member) => member.BringsTool || member.OwnsTool))
			{
				return(new Verdict { Call = Call.CallOff, Lack = Lack.Tool });
			}
			verdict.Call = Call.Go;
			verdict.LeftBehind = members.FindAll((Member member) => !member.CanGo()).ConvertAll((Member member) => member.Id);
			return(verdict);
		}
	}
}
