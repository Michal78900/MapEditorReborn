using CommandSystem;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using MER.Features.Extensions;
using MER.Features.Objects;
using MER.Features.ToolGun;
using UnityEngine;

namespace MER.Commands.Modifying.Position.SubCommands;

/// <summary>
/// Modifies object's position by setting it to the sender's current position.
/// </summary>
public class Bring : ICommand
{
	/// <inheritdoc/>
	public string Command => "bring";

	/// <inheritdoc/>
	public string[] Aliases { get; } = [];

	/// <inheritdoc/>
	public string Description => "Brings an object to player's position.";

	/// <inheritdoc/>
	public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
	{
		if (!sender.HasAnyPermission($"mpr.position"))
		{
			response = $"You don't have permission to execute this command. Required permission: mpr.position";
			return false;
		}

		Player? player = Player.Get(sender);
		if (player is null)
		{
			response = "This command can't be run from the server console.";
			return false;
		}

		if (!ToolGunHandler.TryGetSelectedMapObject(player, out MapEditorObject mapEditorObject))
		{
			response = "You need to select an object first!";
			return false;
		}

		Vector3 oldPosition = mapEditorObject.Base.Position;
		mapEditorObject.Base.Position = mapEditorObject.Room.GetRelativePosition(player.Position);
		mapEditorObject.UpdateObjectAndCopies(player, nameof(mapEditorObject.Base.Position), oldPosition, mapEditorObject.Base.Position);

		response = mapEditorObject.Base.Position.ToString("F3");
		return true;
	}
}