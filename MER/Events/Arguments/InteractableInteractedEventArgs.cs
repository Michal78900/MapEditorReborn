using LabApi.Events.Arguments.Interfaces;
using LabApi.Features.Wrappers;
using MER.Features.Objects;

namespace MER.Events.Arguments;

public class InteractableInteractedEventArgs : EventArgs, IInteractableEvent, IPlayerEvent
{
	public InteractableInteractedEventArgs(InteractableToy interactable, Player player, SchematicObject? schematic, MapEditorObject? mapEditorObject)
	{
		Interactable = interactable;
		Player = player;
		Schematic = schematic;
		MapEditorObject = mapEditorObject;
	}

	public InteractableToy Interactable { get; }

	public AdminToy AdminToy => Interactable;

	public Player Player { get; }

	/// <summary>
	/// Gets the name of the schematic block, or <see langword="null"/> if the interactable was placed directly on a map.
	/// </summary>
	public string? BlockName => Schematic != null ? Interactable.GameObject.name : null;

	/// <summary>
	/// Gets the schematic the interactable belongs to, or <see langword="null"/> if it was placed directly on a map.
	/// </summary>
	public SchematicObject? Schematic { get; }

	/// <summary>
	/// Gets the map object of the interactable or of its schematic, or <see langword="null"/> if the schematic is not a part of a map.
	/// </summary>
	public MapEditorObject? MapEditorObject { get; }
}
