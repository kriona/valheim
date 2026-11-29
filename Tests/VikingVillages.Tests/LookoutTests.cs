using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests keeping a lookout from a village's tower - finding the tower rooms among the rooms a farm's generator
	/// saves, and what a viking up there says
	/// </summary>
	public class LookoutTests
	{
		/// <summary>
		/// Writes rooms the way a dungeon generator saves them - how many, then each one's hash, position and rotation
		/// as three angles (see DungeonGenerator.Save)
		/// </summary>
		/// <param name="rooms">Each room's name and position</param>
		/// <returns>The saved rooms</returns>
		private static byte[] Saved(params (string Name, Vector3 Position)[] rooms)
		{
			using (MemoryStream stream = new MemoryStream())
			{
				using (BinaryWriter writer = new BinaryWriter(stream))
				{
					writer.Write(rooms.Length);
					foreach ((string name, Vector3 position) in rooms)
					{
						writer.Write(name.GetStableHashCode());
						writer.Write(position.x);
						writer.Write(position.y);
						writer.Write(position.z);
						writer.Write(0f);
						writer.Write(90f);
						writer.Write(0f);
					}
				}
				return(stream.ToArray());
			}
		}

		/// <summary>
		/// Checks that only the tower rooms are found among a farm's rooms, wherever they come in the list
		/// </summary>
		[Fact]
		public void TowersAreFoundAmongTheRooms()
		{
			byte[] data = Saved(("woodfarm_farmhouse1", new Vector3(1f, 2f, 3f)), (VillageLookout.TowerRoom, new Vector3(10f, 20f, 30f)), ("woodfarm_yard", new Vector3(4f, 5f, 6f)), (VillageLookout.TowerRoom, new Vector3(-7f, 8f, -9f)));
			var towers = VillageLookout.RoomsOf(data, VillageLookout.TowerRoom.GetStableHashCode());
			Assert.Equal(2, towers.Count);
			Assert.Equal(new Vector3(10f, 20f, 30f), towers[0]);
			Assert.Equal(new Vector3(-7f, 8f, -9f), towers[1]);
		}

		/// <summary>
		/// Checks that a farm with no tower has none found
		/// </summary>
		[Fact]
		public void FarmsWithoutATowerHaveNone()
		{
			byte[] data = Saved(("woodfarm_farmhouse1", new Vector3(1f, 2f, 3f)));
			Assert.Empty(VillageLookout.RoomsOf(data, VillageLookout.TowerRoom.GetStableHashCode()));
		}

		/// <summary>
		/// Checks that an enemy in sight is talked about most of the time, an animal some of the time, the evening light
		/// some of the time, and otherwise just the view
		/// </summary>
		[Fact]
		public void LinesFollowWhatIsSeen()
		{
			Assert.Same(LookoutSpeech.EnemyLines, LookoutSpeech.LinesFor(LookoutSpeech.Sight.Enemy, false, 0.1f));
			Assert.Same(LookoutSpeech.LookLines, LookoutSpeech.LinesFor(LookoutSpeech.Sight.Enemy, false, 0.9f));
			Assert.Same(LookoutSpeech.AnimalLines, LookoutSpeech.LinesFor(LookoutSpeech.Sight.Animal, true, 0.1f));
			Assert.Same(LookoutSpeech.LookLines, LookoutSpeech.LinesFor(LookoutSpeech.Sight.Animal, false, 0.5f));
			Assert.Same(LookoutSpeech.EveningLines, LookoutSpeech.LinesFor(LookoutSpeech.Sight.Nothing, true, 0.1f));
			Assert.Same(LookoutSpeech.LookLines, LookoutSpeech.LinesFor(LookoutSpeech.Sight.Nothing, false, 0.1f));
		}

		/// <summary>
		/// Checks that a creature's name is said in lowercase after "a", or "an" before a vowel
		/// </summary>
		[Theory]
		[InlineData("Greydwarf", "a greydwarf")]
		[InlineData("Abomination", "an abomination")]
		[InlineData("Fuling berserker", "a fuling berserker")]
		[InlineData("", "")]
		public void NamesTakeTheirArticle(string name, string expected)
		{
			Assert.Equal(expected, LookoutSpeech.Phrase(name));
		}

		/// <summary>
		/// Checks that the lines about what's seen fill in only what's seen, the rest nothing, and the answers only the
		/// player's name
		/// </summary>
		[Fact]
		public void LinesOnlyUseTokensThatAreFilledIn()
		{
			foreach (string[] lines in new[] { LookoutSpeech.EnemyLines, LookoutSpeech.AnimalLines, LookoutSpeech.AnswerLines })
			{
				foreach (string line in lines)
				{
					Assert.Contains("{0}", line);
					foreach (Match token in Regex.Matches(line, "\\{[0-9a-z]+\\}"))
					{
						Assert.Equal("{0}", token.Value);
					}
				}
			}
			foreach (string[] lines in new[] { LookoutSpeech.LookLines, LookoutSpeech.EveningLines })
			{
				foreach (string line in lines)
				{
					Assert.DoesNotMatch("\\{[0-9a-z]+\\}", line);
				}
			}
		}
	}
}
