using LabApi.Events.Arguments.Interfaces;
using LabApi.Features.Wrappers;
using MER.Features.Objects;

namespace MER.Events.Arguments;

public class TeleportingEventArgs : EventArgs, IPlayerEvent, ICancellableEvent
{
	public TeleportingEventArgs(Player player, TeleportObject teleport, TeleportObject target)
	{
		Player = player;
		Teleport = teleport;
		Target = target;
		IsAllowed = true;
	}

	public Player Player { get; }

	/// <summary>
	/// Gets the teleport the player entered.
	/// </summary>
	public TeleportObject Teleport { get; }

	/// <summary>
	/// Gets or sets the teleport the player is sent to. It doesn't have to be one of the targets of <see cref="Teleport"/>.
	/// </summary>
	public TeleportObject Target { get; set; }

	/// <summary>
	/// Gets or sets whether the player is teleported. If not, the cooldown doesn't start.
	/// </summary>
	public bool IsAllowed { get; set; }
}
