using CommandSystem;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using MER.Features;
using MER.Features.Objects;
using MER.Features.Serializable;
using MER.Features.ToolGun;

namespace MER.Commands.ToolGunLike;

/// <summary>
/// Command used for selecting the objects.
/// </summary>
public class Select : ICommand
{
	/// <inheritdoc/>
	public string Command => "select";

	/// <inheritdoc/>
	public string[] Aliases { get; } = ["sel", "choose"];

	/// <inheritdoc/>
	public string Description => "Selects the object which you are looking at, the one with the given ID or the last one you created or selected (last).";

	public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
	{
		if (!sender.HasAnyPermission($"mpr.{Command}"))
		{
			response = $"You don't have permission to execute this command. Required permission: mpr.{Command}";
			return false;
		}

		Player? player = Player.Get(sender);
		if (player is null)
		{
			response = "This command can't be run from the server console.";
			return false;
		}

		if (arguments.Count > 0)
		{
			string id = arguments.At(0);
			if (id.Equals("last", StringComparison.OrdinalIgnoreCase))
			{
				if (!ToolGunHandler.TryGetLastObject(player, out MapEditorObject lastObject))
				{
					response = "None of the objects you created or selected exist anymore!";
					return false;
				}

				ToolGunHandler.SelectObject(player, lastObject);
				response = $"You've successfully selected {lastObject.DisplayName} ({lastObject.Id})!";
				return true;
			}

			if (ToolGunHandler.TryGetObjectById(id, out MapEditorObject idObject))
			{
				ToolGunHandler.SelectObject(player, idObject);
				response = "You've successfully selected the object!";
				return true;
			}

			response = $"Unable to find object with ID of {id}!";
			return false;
		}

		// Try getting and selecting the object.
		if (ToolGunHandler.TryGetMapObject(player, out MapEditorObject mapEditorObject))
		{
			ToolGunHandler.SelectObject(player, mapEditorObject);
			response = "You've successfully selected the object!";
			return true;
		}

		// If object wasn't found deselect currently selected object.
		if (ToolGunHandler.TryGetSelectedMapObject(player, out MapEditorObject _))
		{
			ToolGunHandler.SelectObject(player, null!);
			response = "You've successfully unselected the object!";
			return true;
		}

		response = "You aren't looking at any object!";
		return false;
	}
}
