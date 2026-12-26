using LabApi.Events;
using MER.Events.Arguments;

namespace MER.Events.Handlers;

public static class Schematic
{
	public static LabEvent<SchematicSpawningEventArgs> SchematicSpawning = new();

	public static LabEvent<SchematicSpawnedEventArgs> SchematicSpawned = new();

	public static LabEvent<ButtonInteractedEventArgs> ButtonInteracted = new();

	public static LabEvent<SchematicDestroyedEventArgs> SchematicDestroyed = new();

	internal static void OnSchematicSpawning(SchematicSpawningEventArgs ev) => SchematicSpawning.Invoke(ev);

	internal static void OnSchematicSpawned(SchematicSpawnedEventArgs ev) => SchematicSpawned.Invoke(ev);

	internal static void OnButtonInteracted(ButtonInteractedEventArgs ev) => ButtonInteracted.Invoke(ev);

	internal static void OnSchematicDestroyed(SchematicDestroyedEventArgs ev) => SchematicDestroyed.Invoke(ev);
}
