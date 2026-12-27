using UnityEngine;

namespace Kriona.Shared
{
	/// <summary>
	/// Drops the broken patches of mods that load after this one (see BrokenPatches), then removes itself. BepInEx loads
	/// every plugin in one go, and Unity calls Start only after that
	/// </summary>
	internal sealed class BrokenPatchCheck : MonoBehaviour
	{
		/// <summary>
		/// Drops them once every plugin has loaded
		/// </summary>
		private void Start()
		{
			BrokenPatches.Drop();
			Destroy(this);
		}
	}
}
