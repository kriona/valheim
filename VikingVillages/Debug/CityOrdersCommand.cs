using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_cityorders console command, which lists the work orders of the city the player is in or nearest (see
	/// CityWorkOrders) with who holds the claim on each (see CityOrderClaims), its Smith's order (see CityOrders), its food
	/// level and how old its ledger is
	/// </summary>
	/// <remarks>
	/// It only reads the city's last count (see CityLedger.LastCounted), which the game running the city shares on its
	/// anchor, so it lists the same orders on every game and never counts the city itself
	/// </remarks>
	internal static class CityOrdersCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "vv_cityorders";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- lists the work orders of the city you're in or nearest, with the profession each is for and who has claimed it, the Smith's order, the city's food level and how long ago it was counted", Run, isCheat: true);
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null || ZDOMan.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			Village city = Nearest(player.transform.position);
			if (city == null)
			{
				args.Context.AddString("No city is loaded in your game - go nearer to one first");
				return;
			}
			foreach (string line in Lines(city, player.transform.position))
			{
				args.Context.AddString(line);
				Plugin.Log.LogInfo("City orders: " + line);
			}
		}

		/// <summary>
		/// Finds the loaded city nearest a point
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The city, or null when none is loaded</returns>
		private static Village Nearest(Vector3 point)
		{
			Village nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Village village in Village.Loaded())
			{
				if (!village.IsCity())
				{
					continue;
				}
				float distance = Utils.DistanceXZ(village.Middle, point);
				if (distance < nearestDistance)
				{
					nearest = village;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Lists a city's orders, with its food level and how long ago it was counted
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="from">Where the player is</param>
		/// <returns>The lines</returns>
		private static List<string> Lines(Village city, Vector3 from)
		{
			float outside = city.DistanceOutside(from);
			string name = VillageNames.Get(city);
			List<string> lines = new List<string> { ((name.Length > 0) ? name : "The city") + ((outside > 0f) ? ", " + outside.ToString("F0") + " meters away" : "") };
			CityLedger ledger = CityLedger.LastCounted(city);
			if (ledger == null)
			{
				lines.Add("  " + CityOrderText.NotCounted(city.IsOwner()));
			}
			else
			{
				long now = NetTime.Now();
				lines.Add("  " + CityOrderText.Counted((now - ledger.At) / (float)System.TimeSpan.TicksPerSecond, city.IsOwner()));
				lines.Add("  Food: " + (ledger.FoodCounted ? CityFood.DescribeCount(ledger.Food, ledger.FoodCount) : "not counted yet"));
				List<CityOrderClaims.Claim> claims = CityOrderClaims.Of(city.Zdo);
				List<CityWorkOrders.Order> orders = ledger.Orders();
				lines.Add("  Orders: " + ((orders.Count > 0) ? orders.Count.ToString() : "none"));
				foreach (CityWorkOrders.Order order in orders)
				{
					ZDOID holder = CityOrderClaims.Holder(claims, order.Key(), now);
					lines.Add("    " + CityOrderText.Listed(order, ((holder != ZDOID.None) ? CityOrderText.NameOfViking(holder) : null), CityOrderText.NameOf));
				}
			}
			Character smith = VillageLife.CitySmith(city);
			string smithOrder = ((smith != null) ? CityOrderText.SmithOrder(smith.m_nview.GetZDO()) : "");
			string smithState = ((smithOrder.Length > 0) ? " - " + CityOrderText.SmithState((CityOrders.State)smith.m_nview.GetZDO().GetInt(CityOrders.StateKey)) : "");
			lines.Add("  The Smith's order: " + ((smith == null) ? "unknown, with no Smith loaded in your game" : ((smithOrder.Length > 0) ? smithOrder + smithState : "none")));
			return(lines);
		}
	}
}
