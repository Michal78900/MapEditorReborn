using LabApi.Events;
using MER.Events.Arguments;

namespace MER.Events.Handlers;

public static class Interactable
{
	public static LabEvent<InteractableInteractedEventArgs> Interacted = new();

	internal static void OnInteracted(InteractableInteractedEventArgs ev) => Interacted.Invoke(ev);
}
