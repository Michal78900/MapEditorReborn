using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.CustomHandlers;
using LabApi.Features.Wrappers;
using MER.Features.Objects;

namespace MER.Events.Handlers.Internal;

public class InteractableEventsHandler : CustomEventsHandler
{
	// The game raises this one when the interaction duration is 0, and the one below when it is longer.
	public override void OnPlayerInteractedToy(PlayerInteractedToyEventArgs ev) => HandleInteraction(ev.Interactable, ev.Player);

	public override void OnPlayerSearchedToy(PlayerSearchedToyEventArgs ev) => HandleInteraction(ev.Interactable, ev.Player);

	private static void HandleInteraction(InteractableToy interactable, Player player)
	{
		// The game doesn't check this when the interaction duration is 0.
		if (interactable.IsLocked)
			return;

		SchematicObject? schematic = interactable.GameObject.GetComponentInParent<SchematicObject>();
		MapEditorObject? mapEditorObject = interactable.GameObject.GetComponentInParent<MapEditorObject>();

		// The interactable was spawned by the game or by another plugin.
		if (schematic == null && mapEditorObject == null)
			return;

		Interactable.OnInteracted(new(interactable, player, schematic, mapEditorObject));
	}
}
