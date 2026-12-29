using CommandSystem;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using MER.Features.Objects;
using MER.Features.ToolGun;

namespace MER.Commands.ToolGunLike;

public class Delete : ICommand
{
	/// <inheritdoc/>
	public string Command => "delete";

	/// <inheritdoc/>
	public string[] Aliases { get; } = ["del", "remove", "rm"];

	/// <inheritdoc/>
	public string Description => "Deletes the object which you are looking at, the one with the given ID or the last one you created or selected (last).";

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

				ToolGunHandler.DeleteObject(lastObject);
				response = $"You've successfully deleted {lastObject.DisplayName} ({lastObject.Id})!";
				return true;
			}

			if (ToolGunHandler.TryGetObjectById(id, out MapEditorObject idObject))
			{
				ToolGunHandler.DeleteObject(idObject);
				response = "You've successfully deleted the object!";
				return true;
			}

			response = $"Unable to find object with ID of {id}!";
			return false;
		}

		if (ToolGunHandler.TryGetMapObject(player, out MapEditorObject mapEditorObject))
		{
			ToolGunHandler.DeleteObject(mapEditorObject);
			response = "You've successfully deleted the object!";

			return true;
		}

		response = "You aren't looking at any Map Editor object!";
		return false;
	}
}
