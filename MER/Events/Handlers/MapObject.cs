using LabApi.Events;
using MER.Events.Arguments;

namespace MER.Events.Handlers;

public static class MapObject
{
	public static LabEvent<MapObjectSpawnedEventArgs> Spawned = new();

	public static LabEvent<MapObjectEditedEventArgs> Edited = new();

	internal static void OnSpawned(MapObjectSpawnedEventArgs ev) => Spawned.Invoke(ev);

	internal static void OnEdited(MapObjectEditedEventArgs ev) => Edited.Invoke(ev);
}
