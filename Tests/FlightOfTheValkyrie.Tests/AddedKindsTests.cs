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
