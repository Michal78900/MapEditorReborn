using MER.Events.Arguments.Interfaces;
using MER.Features.Objects;

namespace MER.Events.Arguments;

public class SchematicDestroyedEventArgs : EventArgs, ISchematicEvent
{
	public SchematicDestroyedEventArgs(SchematicObject schematic, string name)
	{
		Schematic = schematic;
		Name = name;
	}

	public SchematicObject Schematic { get; }

	public string Name { get; }
}
