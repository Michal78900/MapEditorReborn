using LabApi.Events;
using MER.Events.Arguments;

namespace MER.Events.Handlers;

public static class Teleport
{
	public static LabEvent<TeleportingEventArgs> Teleporting = new();

	public static LabEvent<TeleportedEventArgs> Teleported = new();

	internal static void OnTeleporting(TeleportingEventArgs ev) => Teleporting.Invoke(ev);

	internal static void OnTeleported(TeleportedEventArgs ev) => Teleported.Invoke(ev);
}
