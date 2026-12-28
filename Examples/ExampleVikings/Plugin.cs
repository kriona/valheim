using System.IO;
using BepInEx;
using UnityEngine;
using VikingVillages;

namespace ExampleVikings
{
	/// <summary>
	/// An example of a mod that adds to Viking Villages - names, lines, a talk, a chapel in new cities with a Priest who
	/// prays there, a village event and a job, and a message as a Viking comes home from a quest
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
		/// How near the fire a Viking makes a toast, in meters, and how long it takes, in seconds
		/// </summary>
		private const float ToastReach = 2.5f;
		private const float ToastTime = 4f;

		/// <summary>
		/// How near the middle of the chapel a Priest prays, in meters, and how long it takes, in seconds
		/// </summary>
		private const float PrayReach = 2f;
		private const float PrayTime = 5f;

		/// <summary>
		/// What a Viking making a toast keeps in their worker's Data - the fire, and when they raised their tankard, in
		/// Time.time seconds, or 0 while they're on their way
		/// </summary>
		private class Toast
		{
			public Fireplace Fire;
			public float RaisedAt;
		}

		/// <summary>
		/// What a Priest praying keeps in their worker's Data - the middle of the chapel, and when they bowed, in Time.time
		/// seconds, or 0 while they're on their way
		/// </summary>
		private class Prayer
		{
			public Vector3 Middle;
			public float BowedAt;
		}

		/// <summary>
		/// Adds everything as the game starts, before any world loads
		/// </summary>
		private void Awake()
		{
			VikingApi.AddFemaleName("Alice");
			VikingApi.AddMaleName("Oswin");
			VikingApi.AddLine(VikingMoment.ChatDay, VikingKinds.Vikings, "Have you tried the stew, {player}?");
			VikingApi.AddLine(VikingMoment.Spotted, VikingKinds.PC | VikingKinds.Dvergr, "{enemy}! Leave it to me!");
			VikingApi.AddTalk(VikingKinds.Everyone, "Is it soup again, {name}?", "It's always soup.");
			// Every new city gets the chapel in Blueprints\Cities\Plains
			VikingApi.AddBlueprints(Path.Combine(Path.GetDirectoryName(Info.Location), "Blueprints"));
			VikingApi.AddEvent(new VikingEvent("example.gift", "Gift from the Gods", GiveGift)
			{
				Chance = 0.2f,
				InCities = false
			});
			VikingApi.AddJob(new VikingJob("example.toast", "make a toast", FindToast, MakeToast)
			{
				When = VikingJobTime.WhenIdle,
				Pause = 600f
			});
			// The profession goes before the job that's only for its Vikings
			VikingApi.AddProfession(new VikingProfession("example.priest", "Priest")
			{
				Building = "Chapel"
			});
			VikingApi.AddJob(new VikingJob("example.pray", "pray", FindPrayer, Pray)
			{
				Profession = "example.priest",
				When = VikingJobTime.WhenIdle,
				Pause = 120f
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
		/// Looks for a burning fire for a Viking with nothing to do to make a toast at
		/// </summary>
		/// <param name="worker">The Viking</param>
		/// <returns>True when there's one, and no one else is making a toast at it</returns>
		private static bool FindToast(VikingWorker worker)
		{
			Fireplace fire = worker.Village.Fire();
			if (fire == null || !fire.IsBurning() || !worker.WorksAt(fire.transform.position) || !worker.Claim(fire.gameObject))
			{
				return(false);
			}
			worker.Data = new Toast { Fire = fire };
			return(true);
		}

		/// <summary>
		/// Walks a Viking to the fire, where they raise a tankard to the village
		/// </summary>
		/// <param name="worker">The Viking</param>
		/// <returns>True once they're done, or can't get there</returns>
		private static bool MakeToast(VikingWorker worker)
		{
			Toast toast = (Toast)worker.Data;
			if (toast.Fire == null)
			{
				return(true);
			}
			if (toast.RaisedAt > 0f)
			{
				return(Time.time - toast.RaisedAt >= ToastTime);
			}
			VikingStep walk = worker.WalkTo(toast.Fire.transform.position, ToastReach);
			if (walk == VikingStep.Done)
			{
				toast.RaisedAt = Time.time;
				worker.Face(toast.Fire.transform.position);
				worker.Hold("Tankard");
				worker.Emote("toast");
				worker.Say("To the village!");
			}
			return(walk == VikingStep.Failed);
		}

		/// <summary>
		/// Looks for the city's chapel for a Priest to pray in
		/// </summary>
		/// <param name="worker">The Priest</param>
		/// <returns>True when there's one, and no one else is praying in it</returns>
		private static bool FindPrayer(VikingWorker worker)
		{
			if (!worker.Village.FindBuilding("Chapel", out Vector3 middle) || !worker.WorksAt(middle) || !worker.Claim("chapel"))
			{
				return(false);
			}
			worker.Data = new Prayer { Middle = middle };
			return(true);
		}

		/// <summary>
		/// Walks a Priest into the chapel, where they bow and say a prayer
		/// </summary>
		/// <param name="worker">The Priest</param>
		/// <returns>True once they're done, or can't get there</returns>
		private static bool Pray(VikingWorker worker)
		{
			Prayer prayer = (Prayer)worker.Data;
			if (prayer.BowedAt > 0f)
			{
				return(Time.time - prayer.BowedAt >= PrayTime);
			}
			VikingStep walk = worker.WalkTo(prayer.Middle, PrayReach);
			if (walk == VikingStep.Done)
			{
				prayer.BowedAt = Time.time;
				worker.Face(prayer.Middle);
				worker.Emote("bow");
				worker.Say("Watch over this city.");
			}
			return(walk == VikingStep.Failed);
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
