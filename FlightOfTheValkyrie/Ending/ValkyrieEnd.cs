using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Puts a befriended valkyrie in the place of the game's own at its end, in her color, once she's landed (see
	/// ValkyrieEnding) - and another if that one dies. The game's own is hidden rather than removed, so she's back while
	/// the mod is off
	/// </summary>
	internal class ValkyrieEnd : MonoBehaviour
	{
		/// <summary>
		/// How often she's checked, in seconds
		/// </summary>
		private const float CheckInterval = 0.25f;

		/// <summary>
		/// The most time until one takes the place of the game's valkyrie even if she's never found done landing, in
		/// seconds
		/// </summary>
		internal const float SwapMost = 20f;

		/// <summary>
		/// The clip the game's valkyrie plays once she's landed
		/// </summary>
		private const string IdleClip = "Idle";

		/// <summary>
		/// How far above the game's valkyrie's feet the one in her place is put, in meters
		/// </summary>
		private const float Lift = 0.2f;

		private ZNetView nview;
		private ConditionalObject conditional;
		private EndCredits credits;
		private Animator animator;
		private Collider body;
		private Renderer[] renderers;

		/// <summary>
		/// When she's next checked, how long she's been waiting for one to take her place, and whether one has, which
		/// keeps the game's own hidden until the next one comes
		/// </summary>
		private float nextCheck;
		private float waited;
		private bool replaced;

		/// <summary>
		/// Finds the parts of the game's valkyrie
		/// </summary>
		private void Awake()
		{
			nview = GetComponent<ZNetView>();
			conditional = GetComponent<ConditionalObject>();
			credits = GetComponentInChildren<EndCredits>(true);
			if (credits != null)
			{
				animator = credits.GetComponent<Animator>();
				body = credits.GetComponent<Collider>();
				renderers = credits.GetComponentsInChildren<Renderer>(true);
			}
		}

		/// <summary>
		/// Checks her every CheckInterval seconds
		/// </summary>
		private void Update()
		{
			if (Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			if (credits == null || conditional == null || conditional.m_enableObject == null || nview == null || !nview.IsValid())
			{
				return;
			}
			if (!ModSwitch.IsOn || !ServerCheck.Active || ZNetScene.instance.GetPrefab(ValkyriePrefab.PrefabName) == null)
			{
				replaced = false;
				waited = 0f;
				Show(true, true);
				return;
			}
			if (ValkyrieEnding.InWorld || ValkyrieEnding.Loaded())
			{
				replaced = true;
				waited = 0f;
			}
			else if (conditional.m_enableObject.activeInHierarchy)
			{
				waited += CheckInterval;
				if (nview.IsOwner() && ShouldSwap(waited, Landed()))
				{
					Swap();
				}
			}
			// The game's own can't be talked to while one is about to take her place
			Show(!replaced, false);
		}

		/// <summary>
		/// Works out whether it's time for a valkyrie to take the place of the game's own - as soon as she's landed
		/// </summary>
		/// <param name="waited">How long she's been waiting for one, in seconds</param>
		/// <param name="landed">Whether she's done landing</param>
		/// <returns>True when it is</returns>
		internal static bool ShouldSwap(float waited, bool landed)
		{
			return(landed || waited >= SwapMost);
		}

		/// <summary>
		/// Checks whether the game's valkyrie is done landing and stands idle
		/// </summary>
		/// <returns>True when she does</returns>
		private bool Landed()
		{
			if (animator == null || animator.IsInTransition(0))
			{
				return(false);
			}
			AnimatorClipInfo[] clips = animator.GetCurrentAnimatorClipInfo(0);
			return(clips.Length > 0 && clips[0].clip != null && clips[0].clip.name == IdleClip);
		}

		/// <summary>
		/// Spawns the valkyrie who takes her place, where she stands and in her color
		/// </summary>
		private void Swap()
		{
			waited = 0f;
			// The game's valkyrie's model faces back along its own forward (see ValkyriePrefab.Build)
			Quaternion facing = Quaternion.Euler(0f, credits.transform.eulerAngles.y + 180f, 0f);
			replaced = ValkyrieEnding.Spawn(credits.transform.position + Vector3.up * Lift, facing, ValkyrieColor.Get(nview.GetZDO())) || replaced;
		}

		/// <summary>
		/// Shows or hides the game's valkyrie, leaving Hugin and Munin beside her
		/// </summary>
		/// <param name="seen">Whether she's seen</param>
		/// <param name="solid">Whether she can be bumped into and talked to</param>
		private void Show(bool seen, bool solid)
		{
			foreach (Renderer renderer in renderers)
			{
				if (renderer != null && renderer.enabled != seen)
				{
					renderer.enabled = seen;
				}
			}
			if (body != null && body.enabled != solid)
			{
				body.enabled = solid;
			}
		}
	}
}
