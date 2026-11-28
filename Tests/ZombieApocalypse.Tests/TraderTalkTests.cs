using System.Collections.Generic;
using Kriona.Vikings;

namespace ZombieApocalypse.Tests
{
	/// <summary>
	/// Tests the lines Haldor, Hildir and the Dvergr say about the dead
	/// </summary>
	public class TraderTalkTests
	{
		/// <summary>
		/// Checks that every set of lines has some, each said as it is, with no token for the game to fill in
		/// </summary>
		[Fact]
		public void EveryLineIsSaidAsItIs()
		{
			foreach (string[] lines in new[] { TraderTalk.HaldorTalk, TraderTalk.HaldorGreets, TraderTalk.HildirTalk, TraderTalk.HildirGreets, TraderTalk.DvergrTalk })
			{
				Assert.NotEmpty(lines);
				foreach (string line in lines)
				{
					Assert.False(line.Contains("$") || line.Contains("{"), "\"" + line + "\" has a token");
				}
			}
		}

		/// <summary>
		/// Checks that lines already there aren't added again, so a trader's lines aren't doubled
		/// </summary>
		[Fact]
		public void LinesAreAddedOnce()
		{
			List<string> said = new List<string> { "$npc_haldor_random_talk1" };
			NpcDialog.Add(said, TraderTalk.HaldorTalk);
			NpcDialog.Add(said, TraderTalk.HaldorTalk);
			Assert.Equal(1 + TraderTalk.HaldorTalk.Length, said.Count);
		}
	}
}
