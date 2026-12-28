using System.IO;
using BepInEx;
using UnityEngine;
using VikingVillages;

namespace ExampleVikings
{
	/// <summary>
	/// An example of a mod that adds to Viking Villages - names, lines, a talk, a chapel in new cities and a village event,
	/// and a message as a Viking comes home from a quest
	/// </summary>
	[BepInPlugin("example.ExampleVikings", "Example Vikings", "1.0.0")]
	[BepInDependency("kriona.VikingVillages", "1.0.0")]
	public class Plugin : BaseUnityPlugin
	{
		/// <summary>
		/// How many coins the gift is
		/// </summary>
		private const int GiftCoins = 20;

		/// <summary>
		/// Adds everything as the game starts, before any world loads
		/// </summary>
		private void Awake()
		{
			VikingApi.AddFemaleName("Alice");
			VikingApi.AddMaleName("Oswin");
			VikingApi.AddLine(VikingMoment.ChatDay, VikingSpeakers.Vikings, "Have you tried the stew, {player}?");
			VikingApi.AddLine(VikingMoment.Spotted, VikingSpeakers.PC | VikingSpeakers.Dvergr, "{enemy}! Leave it to me!");
			VikingApi.AddTalk(VikingSpeakers.Everyone, "Is it soup again, {name}?", "It's always soup.");
			// Every new city gets the chapel in Blueprints\Cities\Plains
			VikingApi.AddBlueprints(Path.Combine(Path.GetDirectoryName(Info.Location), "Blueprints"));
			VikingApi.AddEvent(new VikingEvent("example.gift", "Gift from the Gods", GiveGift)
			{
				Chance = 0.2f,
				InCities = false
			});
			VikingApi.ReturnedFromQuest += OnReturnedFromQuest;
		}

		/// <summary>
		/// Stops listening when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			VikingApi.ReturnedFromQuest -= OnReturnedFromQuest;
		}

		/// <summary>
		/// Drops some coins in a village and tells the players there. In game, "vv_event example.gift" starts it in the
		/// village you're in
		/// </summary>
		/// <param name="village">The village, which this game runs</param>
		/// <returns>False when there's no open ground for them yet</returns>
		private static bool GiveGift(VikingVillage village)
		{
			if (!village.FindOpenSpot(out Vector3 spot))
			{
				return(false);
			}
			// The prefab is networked, so every player sees the coins
			GameObject coins = Instantiate(ZNetScene.instance.GetPrefab("Coins"), spot + Vector3.up, Quaternion.identity);
			coins.GetComponent<ItemDrop>().SetStack(GiftCoins);
			Player.MessageAllInRange(village.Middle, village.Radius, MessageHud.MessageType.Center, "The gods have left a gift in the village");
			return(true);
		}

		/// <summary>
		/// Tells the players in a village that a Viking is home
		/// </summary>
		/// <param name="viking">The Viking</param>
		/// <param name="village">Their village, or null when it isn't loaded</param>
		private static void OnReturnedFromQuest(Character viking, VikingVillage village)
		{
			string name = VikingApi.GetName(viking);
			if (village != null && name.Length > 0)
			{
				Player.MessageAllInRange(village.Middle, village.Radius, MessageHud.MessageType.TopLeft, name + " is home from a quest");
			}
		}
	}
}
