using System;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Calls what other mods give ValkyrieApi, so an exception in one mod's code reaches neither the valkyrie nor the
	/// other mods
	/// </summary>
	internal static class ModHandlers
	{
		/// <summary>
		/// Calls each of an event's handlers
		/// </summary>
		/// <typeparam name="THandler">The handlers' type</typeparam>
		/// <param name="handlers">The event, or null when nothing listens to it</param>
		/// <param name="call">Calls a handler</param>
		/// <param name="failed">Told of a handler's exception</param>
		public static void Call<THandler>(THandler handlers, Action<THandler> call, Action<Exception> failed) where THandler : Delegate
		{
			if (handlers == null)
			{
				return;
			}
			foreach (Delegate handler in handlers.GetInvocationList())
			{
				try
				{
					call((THandler)handler);
				}
				catch (Exception e)
				{
					failed(e);
				}
			}
		}
	}
}
