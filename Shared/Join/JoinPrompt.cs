using System;
using System.Collections.Generic;

namespace Kriona.Join
{
	/// <summary>
	/// Asks a player who has mods turned off, while they join a server that requires them, whether to turn them on -
	/// Yes, Only For This Connection or No - in one question for every mod with the prompt
	/// </summary>
	/// <remarks>
	/// The join is held at the PeerInfo the client sends once the server's handshake (and any password) is done, the
	/// same point the game's own password box holds it at, so the connection stays open for as long as the player takes
	/// to answer and the password they typed goes with it. Every mod with the prompt compiles its own copy of this class,
	/// and each copy lists its mod in the AppDomain's data, since none can reference another's types. The first copy to
	/// hold the join asks about every listed mod that needs an answer, and the others hold the join while that question
	/// is shown. The answer goes to each mod asked about, which decides what it does - the join goes on after Yes and
	/// Only For This Connection, and No leaves it to the mods
	/// </remarks>
	internal static class JoinPrompt
	{
		/// <summary>
		/// What the player chose - passed between the mods' copies as its number, so the numbers never change
		/// </summary>
		internal enum Answer
		{
			Yes = 0,
			ThisConnection = 1,
			No = 2
		}

		/// <summary>
		/// The label of the button between No and Yes
		/// </summary>
		public const string ThisConnectionLabel = "Only For This Connection";

		/// <summary>
		/// The question's title when it asks about more than one mod
		/// </summary>
		internal const string SeveralHeader = "Required Mods";

		/// <summary>
		/// The AppDomain data holding every mod with the prompt, by its name, each as its Func&lt;bool&gt; of whether
		/// the join needs its answer and its Action&lt;int&gt; taking the answer - and the name of the mod whose copy
		/// shows the question, while one's shown
		/// </summary>
		private const string AskersKey = "kriona.JoinPrompt.Askers";
		private const string ShownByKey = "kriona.JoinPrompt.ShownBy";

		private static string modName;

		/// <summary>
		/// The server connection and password of the PeerInfo held back, while this copy shows the question
		/// </summary>
		private static ZRpc heldRpc;
		private static string heldPassword;

		/// <summary>
		/// The question this copy shows, or null
		/// </summary>
		private static JoinPopup shown;

		/// <summary>
		/// What each mod the shown question asks about does with the answer
		/// </summary>
		private static List<Action<int>> askedFor;

		/// <summary>
		/// Lists this mod among those asked about
		/// </summary>
		/// <param name="mod">The mod's name, shown in the question</param>
		/// <param name="needs">Whether the join needs the player's answer before it goes on - true while they have
		/// the mod off on a server that requires it and haven't answered</param>
		/// <param name="onAnswer">Called with the player's answer, before the join goes on</param>
		public static void Init(string mod, Func<bool> needs, Action<Answer> onAnswer)
		{
			modName = mod;
			Action<int> answer = (int chosen) => onAnswer((Answer)chosen);
			Askers()[mod] = new object[] { needs, answer };
		}

		/// <summary>
		/// Holds back the PeerInfo a joining client is about to send, while the join needs an answer for any mod -
		/// asking about every one that does unless another mod's copy already is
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
			if (AppDomain.CurrentDomain.GetData(ShownByKey) is string shownBy && shownBy != modName)
			{
				return(true);
			}
			if (!UnifiedPopup.IsAvailable())
			{
				return(false);
			}
			List<string> names = new List<string>();
			List<Action<int>> answers = new List<Action<int>>();
			foreach (KeyValuePair<string, object[]> each in Pending())
			{
				names.Add(each.Key);
				answers.Add((Action<int>)each.Value[1]);
			}
			if (names.Count == 0)
			{
				return(false);
			}
			heldRpc = rpc;
			heldPassword = password;
			askedFor = answers;
			shown = new JoinPopup(Header(names), Question(names), () => Choose(Answer.Yes), () => Choose(Answer.No), () => Choose(Answer.ThisConnection));
			AppDomain.CurrentDomain.SetData(ShownByKey, modName);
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
		/// The question's title
		/// </summary>
		/// <param name="mods">The names of the mods asked about</param>
		/// <returns>The mod's name when it asks about one, otherwise SeveralHeader</returns>
		internal static string Header(List<string> mods)
		{
			return(((mods.Count == 1) ? mods[0] : SeveralHeader));
		}

		/// <summary>
		/// The question asked
		/// </summary>
		/// <param name="mods">The names of the mods asked about</param>
		/// <returns>The text</returns>
		internal static string Question(List<string> mods)
		{
			return("This server requires " + NameList(mods) + ", which you have turned off. Turn " + ((mods.Count == 1) ? "it" : "them") + " on?");
		}

		/// <summary>
		/// Joins names into a list for a sentence - "A", "A and B", "A, B and C"
		/// </summary>
		/// <param name="names">The names</param>
		/// <returns>The list</returns>
		internal static string NameList(List<string> names)
		{
			if (names.Count <= 1)
			{
				return(((names.Count == 1) ? names[0] : ""));
			}
			return(string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1]);
		}

		/// <summary>
		/// Gets every mod with the prompt, from the AppDomain's data, making the list when this is the first
		/// </summary>
		/// <returns>The mods, by name</returns>
		private static Dictionary<string, object[]> Askers()
		{
			if (!(AppDomain.CurrentDomain.GetData(AskersKey) is Dictionary<string, object[]> askers))
			{
				askers = new Dictionary<string, object[]>();
				AppDomain.CurrentDomain.SetData(AskersKey, askers);
			}
			return(askers);
		}

		/// <summary>
		/// Finds the mods whose join needs an answer, by name in alphabetical order
		/// </summary>
		/// <returns>The mods</returns>
		private static List<KeyValuePair<string, object[]>> Pending()
		{
			List<KeyValuePair<string, object[]>> pending = new List<KeyValuePair<string, object[]>>();
			foreach (KeyValuePair<string, object[]> each in Askers())
			{
				if (each.Value.Length >= 2 && each.Value[0] is Func<bool> needs && each.Value[1] is Action<int> && needs())
				{
					pending.Add(each);
				}
			}
			pending.Sort((KeyValuePair<string, object[]> a, KeyValuePair<string, object[]> b) => string.CompareOrdinal(a.Key, b.Key));
			return(pending);
		}

		/// <summary>
		/// Takes the player's answer for every mod asked about, then sends the PeerInfo held back unless they said No
		/// </summary>
		/// <param name="answer">What they chose</param>
		private static void Choose(Answer answer)
		{
			ZRpc rpc = heldRpc;
			string password = heldPassword;
			List<Action<int>> answers = askedFor;
			Close();
			if (answers != null)
			{
				foreach (Action<int> each in answers)
				{
					// Each mod's answer is its own copy's code, so one that fails doesn't stop the others
					try
					{
						each((int)answer);
					}
					catch (Exception e)
					{
						UnityEngine.Debug.LogError("Answering the join question failed: " + e);
					}
				}
			}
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
			askedFor = null;
			if (popup != null && AppDomain.CurrentDomain.GetData(ShownByKey) is string shownBy && shownBy == modName)
			{
				AppDomain.CurrentDomain.SetData(ShownByKey, null);
			}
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
