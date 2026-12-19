using System;

namespace Kriona.Shared
{
	/// <summary>
	/// Marks a Harmony patch class that ModSwitch applies whether the mod is on or off - one that builds or registers
	/// the mod's prefabs and items, so the world keeps what the mod added, or keeps track of what loads, so turning the
	/// mod back on finds it. Every other patch class is applied only while the mod is on
	/// </summary>
	[AttributeUsage(AttributeTargets.Class, Inherited = false)]
	internal sealed class KeepPatchedAttribute : Attribute
	{
	}
}
