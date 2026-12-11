using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Lets a player talk to one of a Dvergr envoy's Dvergr - its rogues and mages, but not its Dvergr vikings, whose
	/// DvergrLife answers them - with the use key, which the hover text shows (see EnvoyDvergrHoverPatch). Its owner
	/// answers (see EnvoyLife.AnswerPlayer)
	/// </summary>
	internal class EnvoyDvergrTalk : MonoBehaviour, Interactable
	{
		/// <summary>
		/// The RPC that asks the creature's owner to answer a player talking to it, with the player
		/// </summary>
		private const string TalkRpc = Plugin.PluginGuid + ".EnvoyDvergrTalk";

		private Character character;
		private ZNetView nview;
		private EnvoyLife life;

		/// <summary>
		/// Puts it on one of an envoy that isn't a Dvergr viking, when it hasn't it yet
		/// </summary>
		/// <param name="instance">The creature's game object</param>
		public static void Attach(GameObject instance)
		{
			if (instance != null && instance.GetComponent<LivingVikingBody>() == null && instance.GetComponent<EnvoyDvergrTalk>() == null)
			{
				instance.AddComponent<EnvoyDvergrTalk>();
			}
		}

		/// <summary>
		/// Finds the creature's parts and listens for players talking to it
		/// </summary>
		private void Awake()
		{
			character = GetComponent<Character>();
			nview = GetComponent<ZNetView>();
			life = GetComponent<EnvoyLife>();
			if (nview != null && nview.GetZDO() != null)
			{
				nview.Register<ZDOID>(TalkRpc, RPC_Talk);
			}
		}

		/// <summary>
		/// Has a player talk to it when they can (see CanTalkTo) - its owner answers
		/// </summary>
		/// <param name="user">Who's talking to it</param>
		/// <param name="hold">Whether the key is held</param>
		/// <param name="alt">Whether the alternate key is down</param>
		/// <returns>False, so the player doesn't reach out to it</returns>
		public bool Interact(Humanoid user, bool hold, bool alt)
		{
			if (hold || !CanTalkTo(user as Player))
			{
				return(false);
			}
			nview.InvokeRPC(TalkRpc, user.GetZDOID());
			return(false);
		}

		/// <summary>
		/// Leaves items used on it to the game
		/// </summary>
		/// <param name="user">Who used it</param>
		/// <param name="item">The item</param>
		/// <returns>False</returns>
		public bool UseItem(Humanoid user, ItemDrop.ItemData item)
		{
			return(false);
		}

		/// <summary>
		/// Checks whether a player can talk to it - while the mod is on, it's alive, still with its envoy, and not their
		/// enemy
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>True when they can</returns>
		public bool CanTalkTo(Player player)
		{
			if (life == null)
			{
				life = GetComponent<EnvoyLife>();
			}
			return(ModSwitch.IsOn && player != null && character != null && !character.IsDead() && nview != null && nview.IsValid() && life != null && !life.Gone() && !BaseAI.IsEnemy(character, player));
		}

		/// <summary>
		/// Answers a player talking to it, on its owner
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		private void RPC_Talk(long sender, ZDOID playerId)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(playerId) : null);
			Player player = ((found != null) ? found.GetComponent<Player>() : null);
			if (CanTalkTo(player))
			{
				life.AnswerPlayer(player);
			}
		}
	}
}
