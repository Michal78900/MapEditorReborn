using LabApi.Events.Arguments.Interfaces;
using LabApi.Features.Wrappers;
using MER.Features.Objects;

namespace MER.Events.Arguments;

public class TeleportedEventArgs : EventArgs, IPlayerEvent
{
	public TeleportedEventArgs(Player player, TeleportObject teleport, TeleportObject target)
	{
		Player = player;
		Teleport = teleport;
		Target = target;
	}

	public Player Player { get; }

	/// <summary>
	/// Gets the teleport the player entered.
	/// </summary>
	public TeleportObject Teleport { get; }

	/// <summary>
	/// Gets the teleport the player was sent to.
	/// </summary>
	public TeleportObject Target { get; }
}
