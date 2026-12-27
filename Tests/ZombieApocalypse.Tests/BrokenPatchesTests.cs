using System.Reflection;
using Kriona.Shared;

namespace ZombieApocalypse.Tests
{
	/// <summary>
	/// Tests which patches count as broken for asking for a result their method doesn't return
	/// </summary>
	public class BrokenPatchesTests
	{
		/// <summary>
		/// Stands in for a game class with methods to patch
		/// </summary>
		private class Target
		{
			/// <summary>
			/// Returns nothing
			/// </summary>
			public void Place()
			{
			}

			/// <summary>
			/// Returns a result
			/// </summary>
			/// <returns>Always true</returns>
			public bool TryPlace()
			{
				return(true);
			}
		}

		/// <summary>
		/// A patch that sets the method's result
		/// </summary>
		/// <param name="__result">The result</param>
		private static void WithResult(ref bool __result)
		{
			__result = false;
		}

		/// <summary>
		/// A patch that doesn't ask for the result
		/// </summary>
		/// <param name="__instance">The object patched</param>
		private static void WithoutResult(object __instance)
		{
		}

		/// <summary>
		/// Checks that only a patch asking for the result of a method that returns nothing is broken
		/// </summary>
		/// <param name="original">The method patched</param>
		/// <param name="patch">The patch</param>
		/// <param name="expected">Whether it's broken</param>
		[Theory]
		[InlineData(nameof(Target.Place), nameof(WithResult), true)]
		[InlineData(nameof(Target.Place), nameof(WithoutResult), false)]
		[InlineData(nameof(Target.TryPlace), nameof(WithResult), false)]
		[InlineData(nameof(Target.TryPlace), nameof(WithoutResult), false)]
		public void FindsPatchesAskingForAMissingResult(string original, string patch, bool expected)
		{
			Assert.Equal(expected, BrokenPatches.AsksForMissingResult(typeof(Target).GetMethod(original), PatchMethod(patch)));
		}

		/// <summary>
		/// Checks that a constructor counts as returning nothing
		/// </summary>
		[Fact]
		public void ConstructorsReturnNothing()
		{
			ConstructorInfo constructor = typeof(Target).GetConstructors()[0];
			Assert.True(BrokenPatches.AsksForMissingResult(constructor, PatchMethod(nameof(WithResult))));
			Assert.False(BrokenPatches.AsksForMissingResult(constructor, PatchMethod(nameof(WithoutResult))));
		}

		/// <summary>
		/// Finds one of the patches above
		/// </summary>
		/// <param name="name">Its name</param>
		/// <returns>Its method</returns>
		private static MethodInfo PatchMethod(string name)
		{
			return(typeof(BrokenPatchesTests).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static));
		}
	}
}
