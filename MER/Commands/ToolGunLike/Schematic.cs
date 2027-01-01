using System.Text;
using CommandSystem;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using MER.Features;
using MER.Features.Enums;
using MER.Features.ToolGun;
using NorthwoodLib.Pools;

namespace MER.Commands.ToolGunLike;

/// <summary>
/// Command used for choosing the schematic created by the tool gun.
/// </summary>
public class Schematic : ICommand
{
	/// <inheritdoc/>
	public string Command => "schematic";

	/// <inheritdoc/>
	public string[] Aliases { get; } = ["sch", "schem"];

	/// <inheritdoc/>
	public string Description => "Chooses the schematic which your tool gun creates. Without a name, lists all schematics.";

	/// <inheritdoc/>
	public bool SanitizeResponse => false;

	/// <inheritdoc/>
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

		if (!ToolGunItem.TryGet(player, out ToolGunItem toolGun))
		{
			response = "You don't have a Tool Gun! Use mp toolgun to get it.";
			return false;
		}

		string[] schematicNames = MapUtils.GetAvailableSchematicNames();
		if (arguments.Count == 0)
		{
			StringBuilder sb = StringBuilderPool.Shared.Rent();
			sb.AppendLine();
			sb.Append("Usage: mp schematic (name or a part of it)");
			sb.AppendLine();
			sb.AppendLine();
			sb.Append("<color=orange><b>List of schematics:</b></color>");

			foreach (string name in schematicNames)
			{
				sb.AppendLine();
				sb.Append($"- <color=yellow>{name}</color>");
				if (name == toolGun.SchematicName)
					sb.Append(" <color=green>(chosen)</color>");
			}

			response = StringBuilderPool.Shared.ToStringReturn(sb);
			return true;
		}

		string argument = string.Join(" ", arguments);
		string? schematicName = schematicNames.FirstOrDefault(x => x.Equals(argument, StringComparison.OrdinalIgnoreCase));
		if (schematicName is null)
		{
			string[] matches = schematicNames.Where(x => x.IndexOf(argument, StringComparison.OrdinalIgnoreCase) != -1).ToArray();
			if (matches.Length == 0)
			{
				response = "There is no schematic with this name! Use mp schematic to list them.";
				return false;
			}

			if (matches.Length > 1)
			{
				response = $"More than one schematic matches this name: {string.Join(", ", matches)}";
				return false;
			}

			schematicName = matches[0];
		}

		toolGun.SchematicName = schematicName;
		toolGun.SelectedObjectToSpawn = ToolGunObjectType.Schematic;
		response = $"Your Tool Gun now creates {schematicName}!";
		return true;
	}
}
