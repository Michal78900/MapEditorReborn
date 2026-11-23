using MER.Features.Objects;

namespace MER.Events.Arguments.Interfaces;

public interface ISchematicEvent
{
	public SchematicObject Schematic { get; }
}
