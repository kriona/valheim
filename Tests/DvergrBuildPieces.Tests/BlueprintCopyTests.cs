using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests how the Dvergr pieces are named in PlanBuild's blueprints and found again by those names
	/// </summary>
	public class BlueprintCopyTests
	{
		/// <summary>
		/// Finds a member whether it's public, private, static or not
		/// </summary>
		private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

		/// <summary>
		/// Checks that every piece is found by its copy's name, so no two copies share one, and that no copy has the name
		/// of a game piece one is drawn over
		/// </summary>
		[Fact]
		public void EveryPieceIsFoundByItsCopysName()
		{
			HashSet<string> sources = new HashSet<string>(DvergrPieces.Kinds.Select(kind => kind.Source));
			foreach (DvergrPieces.Kind kind in DvergrPieces.Kinds)
			{
				Assert.Same(kind, DvergrPieces.ByCopy(kind.PrefabName.GetStableHashCode()));
				Assert.DoesNotContain(kind.PrefabName, sources);
			}
			Assert.Null(DvergrPieces.ByCopy("woodwall".GetStableHashCode()));
		}

		/// <summary>
		/// Checks that only the lookup of a prefab by a ZDO's hash is replaced, keeping the labels other instructions
		/// jump to
		/// </summary>
		[Fact]
		public void ReplacesOnlyTheLookupByZdo()
		{
			CodeInstruction hash = new CodeInstruction(OpCodes.Ldfld, typeof(ZDO).GetField(nameof(ZDO.m_prefab), Any));
			hash.labels.Add(default(Label));
			CodeInstruction byHash = new CodeInstruction(OpCodes.Callvirt, typeof(ZNetScene).GetMethod(nameof(ZNetScene.GetPrefab), new[] { typeof(int) }));
			CodeInstruction byName = new CodeInstruction(OpCodes.Callvirt, typeof(ZNetScene).GetMethod(nameof(ZNetScene.GetPrefab), new[] { typeof(string) }));
			List<CodeInstruction> code = BlueprintCopy.Rename(new[] { new CodeInstruction(OpCodes.Ldstr, "wood"), byName, hash, byHash, new CodeInstruction(OpCodes.Ldc_I4_0), new CodeInstruction(byHash) }, out int replaced);
			Assert.Equal(1, replaced);
			Assert.Equal(6, code.Count);
			Assert.Equal(OpCodes.Callvirt, code[1].opcode);
			Assert.Equal(OpCodes.Nop, code[2].opcode);
			Assert.Single(code[2].labels);
			Assert.Equal(typeof(BlueprintCopy).GetMethod(nameof(BlueprintCopy.PrefabOf), Any), code[3].operand);
			Assert.Equal(OpCodes.Callvirt, code[5].opcode);
		}

		/// <summary>
		/// Checks that items are left out of an array with the rest in order and its type kept
		/// </summary>
		[Fact]
		public void LeavesItemsOutOfAnArray()
		{
			Array kept = BlueprintCopy.Without(new[] { "a", "half", "b", "half" }, item => (string)item == "half");
			Assert.Equal(new[] { "a", "b" }, Assert.IsType<string[]>(kept));
		}
	}
}
