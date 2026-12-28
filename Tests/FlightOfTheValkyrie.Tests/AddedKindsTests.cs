using UnityEngine;
using Xunit;

namespace FlightOfTheValkyrie.Tests
{
	/// <summary>
	/// Tests the kinds of valkyrie other mods add
	/// </summary>
	public class AddedKindsTests
	{
		/// <summary>
		/// Changes nothing
		/// </summary>
		/// <param name="prefab">The prefab</param>
		private static void Leave(GameObject prefab)
		{
		}

		[Fact]
		public void AnAddedKindIsKnownByItsPrefab()
		{
			AddedKinds kinds = new AddedKinds();
			Assert.Null(kinds.Add("MyMod_StormValkyrie", Leave));
			Assert.True(kinds.Has("MyMod_StormValkyrie"));
			Assert.False(kinds.Has("VikingValkyrie"));
			Assert.Equal(new[] { "MyMod_StormValkyrie" }, kinds.Names());
		}

		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("Storm Valkyrie")]
		[InlineData("Storm(Clone)")]
		[InlineData("VikingValkyrie")]
		[InlineData("VikingValkyrie_ragdoll")]
		[InlineData("MyMod_StormValkyrie")]
		public void AKindNeedsItsOwnPrefabName(string name)
		{
			AddedKinds kinds = new AddedKinds();
			kinds.Add("MyMod_StormValkyrie", Leave);
			Assert.NotNull(kinds.Add(name, Leave));
			Assert.Single(kinds.All);
		}

		[Fact]
		public void TheSameKindsInAnotherOrderLetAPlayerIn()
		{
			Assert.Null(AddedKinds.Difference(new string[0], new string[0]));
			Assert.Null(AddedKinds.Difference(new[] { "Storm", "Frost" }, new[] { "Frost", "Storm" }));
		}

		[Fact]
		public void AKindOnlyOneSideHasIsNamed()
		{
			string missing = AddedKinds.Difference(new[] { "Storm", "Frost" }, new[] { "Frost" });
			Assert.Contains("requires", missing);
			Assert.Contains("Storm", missing);
			Assert.DoesNotContain("Frost", missing);
			string extra = AddedKinds.Difference(new string[0], new[] { "Frost" });
			Assert.Contains("doesn't have", extra);
			Assert.Contains("Frost", extra);
			Assert.Equal(2, AddedKinds.Difference(new[] { "Storm" }, new[] { "Frost" }).Split('\n').Length);
		}

		[Fact]
		public void AKindThatWasntBuiltIsntCompared()
		{
			AddedKinds kinds = new AddedKinds();
			kinds.Add("MyMod_StormValkyrie", Leave);
			Assert.Empty(kinds.BuiltNames());
		}

		[Fact]
		public void AKindNeedsAChange()
		{
			Assert.NotNull(new AddedKinds().Add("MyMod_StormValkyrie", null));
		}
	}
}
