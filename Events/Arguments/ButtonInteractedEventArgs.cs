using LabApi.Events.Arguments.Interfaces;
using LabApi.Features.Wrappers;
using MER.Events.Arguments.Interfaces;
using MER.Features.Objects;

namespace MER.Events.Arguments;

public class ButtonInteractedEventArgs : EventArgs, IPickupEvent, IPlayerEvent, ISchematicEvent
{
	public ButtonInteractedEventArgs(Pickup button, Player player, SchematicObject schematic)
	{
		Button = button;
		Player = player;
		Schematic = schematic;
	}

	public Pickup Button { get; }

	public Pickup Pickup => Button;

	public Player Player { get; }

	public SchematicObject Schematic { get; }
}
