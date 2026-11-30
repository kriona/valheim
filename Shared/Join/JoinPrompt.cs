using System;
using System.Collections.Generic;

namespace Kriona.Join
{
	/// <summary>
	/// Asks a player who has the mod turned off, while they join a server that requires it, whether to turn it on -
	/// Yes, Only For This Connection or No
	/// </summary>
	/// <remarks>
	/// The join is held at the PeerInfo the client sends once the server's handshake (and any password) is done, the
	/// same point the game's own password box holds it at, so the connection stays open for as long as the player takes
	/// to answer and the password they typed goes with it. Each mod with the prompt holds the join until its own question
	/// is answered, so a player with several of them turned off is asked about each in turn. The mod decides whether to
	/// ask (see Init) and what each answer does - the join goes on after Yes and Only For This Connection, and No leaves
	/// it to the mod
	/// </remarks>
	internal static class JoinPrompt
	{
		/// <summary>
		/// What the player chose
		/// </summary>
		internal enum Answer
		{
			Yes,
			ThisConnection,
			No
		}

		/// <summary>
		/// The label of the button between No and Yes
		/// </summary>
		public const string ThisConnectionLabel = "Only For This Connection";

		private static string modName;

		/// <summary>
		/// Whether the join needs the player's answer before it goes on
		/// </summary>
		private static Func<bool> needsAnswer;

		/// <summary>
		/// Called with the player's answer, before the join goes on
		/// </summary>
		private static Action<Answer> answered;

		/// <summary>
		/// The server connection and password of the PeerInfo held back, while the question is shown
		/// </summary>
		private static ZRpc heldRpc;
		private static string heldPassword;

		/// <summary>
		/// The question shown, or null
		/// </summary>
		private static JoinPopup shown;

		/// <summary>
		/// Sets up the question for this mod
		/// </summary>
		/// <param name="mod">The mod's name, shown in the question</param>
		/// <param name="needs">Whether the join needs the player's answer before it goes on - true while they have
		/// the mod off on a server that requires it and haven't answered</param>
		/// <param name="onAnswer">Called with the player's answer, before the join goes on</param>
		public static void Init(string mod, Func<bool> needs, Action<Answer> onAnswer)
		{
			modName = mod;
			needsAnswer = needs;
			answered = onAnswer;
		}

		/// <summary>
		/// Holds back the PeerInfo a joining client is about to send, asking the question, while the join needs an answer
		/// </summary>
		/// <param name="rpc">The server's connection</param>
		/// <param name="password">The server password the player typed, or blank</param>
		/// <returns>True when it's held back, so the game doesn't send it</returns>
		public static bool Hold(ZRpc rpc, string password)
		{
			if (shown != null)
			{
				heldRpc = rpc;
				heldPassword = password;
				return(true);
			}
			if (needsAnswer == null || !needsAnswer() || !UnifiedPopup.IsAvailable())
			{
				return(false);
			}
			heldRpc = rpc;
			heldPassword = password;
			shown = new JoinPopup(modName, Question(modName), () => Choose(Answer.Yes), () => Choose(Answer.No), () => Choose(Answer.ThisConnection));
			UnifiedPopup.Push(shown);
			return(true);
		}

		/// <summary>
		/// Takes the question down once the connection it's held back for has gone - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (shown != null && (ZNet.instance == null || heldRpc == null || !heldRpc.IsConnected()))
			{
				Close();
			}
		}

		/// <summary>
		/// Takes the question down and forgets the join it held, when leaving a server
		/// </summary>
		public static void Forget()
		{
			Close();
		}

		/// <summary>
		/// The question asked
		/// </summary>
		/// <param name="mod">The mod's name</param>
		/// <returns>The text</returns>
		internal static string Question(string mod)
		{
			return("This server requires " + mod + ", which you have turned off. Turn it on?");
		}

		/// <summary>
		/// Takes the player's answer, then sends the PeerInfo held back unless they said No
		/// </summary>
		/// <param name="answer">What they chose</param>
		private static void Choose(Answer answer)
		{
			ZRpc rpc = heldRpc;
			string password = heldPassword;
			Close();
			answered?.Invoke(answer);
			if (answer != Answer.No && rpc != null && rpc.IsConnected() && ZNet.instance != null)
			{
				ZNet.instance.SendPeerInfo(rpc, password);
			}
		}

		/// <summary>
		/// Takes the question down, wherever it is among the popups shown, and forgets the PeerInfo held back
		/// </summary>
		private static void Close()
		{
			JoinPopup popup = shown;
			shown = null;
			heldRpc = null;
			heldPassword = null;
			if (popup == null || !UnifiedPopup.IsAvailable())
			{
				return;
			}
			Stack<PopupBase> stack = UnifiedPopup.instance.popupStack;
			if (stack.Count > 0 && stack.Peek() == popup)
			{
				UnifiedPopup.Pop();
				return;
			}
			// Another mod's question is on top, so this one is taken out from under it
			List<PopupBase> kept = new List<PopupBase>(stack);
			kept.Remove(popup);
			stack.Clear();
			for (int i = kept.Count - 1; i >= 0; i--)
			{
				stack.Push(kept[i]);
			}
		}
	}

	/// <summary>
	/// The game's Yes/No popup with a third button between them, for Only For This Connection (see
	/// JoinPromptButtonPatch)
	/// </summary>
	internal sealed class JoinPopup : YesNoPopup
	{
		/// <summary>
		/// Called when the middle button is pressed
		/// </summary>
		public readonly PopupButtonCallback thisConnectionCallback;

		/// <summary>
		/// Makes the popup
		/// </summary>
		/// <param name="header">The popup's title</param>
		/// <param name="text">The question</param>
		/// <param name="yesCallback">Called for Yes</param>
		/// <param name="noCallback">Called for No</param>
		/// <param name="thisConnection">Called for Only For This Connection</param>
		public JoinPopup(string header, string text, PopupButtonCallback yesCallback, PopupButtonCallback noCallback, PopupButtonCallback thisConnection) : base(header, text, yesCallback, noCallback, false)
		{
			thisConnectionCallback = thisConnection;
		}
	}
}
