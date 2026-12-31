using LabApi.Events;
using MER.Events.Arguments;

namespace MER.Events.Handlers;

// Not "Map", because plugins would confuse it with LabApi.Features.Wrappers.Map.
public static class Maps
{
	public static LabEvent<MapLoadedEventArgs> Loaded = new();

	public static LabEvent<MapUnloadedEventArgs> Unloaded = new();

	internal static void OnLoaded(MapLoadedEventArgs ev) => Loaded.Invoke(ev);

	internal static void OnUnloaded(MapUnloadedEventArgs ev) => Unloaded.Invoke(ev);
}
