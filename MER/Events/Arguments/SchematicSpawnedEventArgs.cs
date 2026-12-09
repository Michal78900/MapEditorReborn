using MER.Events.Arguments.Interfaces;
using MER.Features.Objects;

namespace MER.Events.Arguments;

public class SchematicSpawnedEventArgs : EventArgs, ISchematicEvent
{
	public SchematicSpawnedEventArgs(SchematicObject schematic, string name)
	{
		Schematic = schematic;
		Name = name;
	}

	public SchematicObject Schematic { get; }

	public string Name { get; }
}
