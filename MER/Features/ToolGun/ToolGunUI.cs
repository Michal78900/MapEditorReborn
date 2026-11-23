using System.Reflection;
using System.Text;
using LabApi.Features.Wrappers;
using NorthwoodLib.Pools;
using MER.Features.Enums;
using MER.Features.Extensions;
using MER.Features.Objects;
using UnityEngine;

namespace MER.Features.ToolGun;

public static class ToolGunUI
{
	/// <summary>
	/// Builds the selected object panel content, or <see langword="null"/> if nothing is selected.
	/// </summary>
	public static string? GetObjectPanel(Player player)
	{
		if (!ToolGunHandler.TryGetSelectedMapObject(player, out MapEditorObject mapEditorObject) || mapEditorObject == null)
			return null;

		object instance = mapEditorObject.GetType().GetField("Base").GetValue(mapEditorObject);
		List<PropertyInfo> properties = instance.GetType().GetProperties().ToList();

		StringBuilder sb = StringBuilderPool.Shared.Rent();

		sb.Append("MapName: ").Append(MapUtils.GetColoredMapName(mapEditorObject.MapName)).Append('\n');
		sb.Append("ID: ").Append(MapUtils.GetColoredString(mapEditorObject.Id));

		foreach (string property in properties.GetColoredProperties(instance))
			sb.Append('\n').Append(property);

		return StringBuilderPool.Shared.ToStringReturn(sb);
	}

	/// <summary>
	/// Builds the tool gun panel content (mode, position, room), or <see langword="null"/> if the player isn't holding the tool gun.
	/// </summary>
	public static string? GetToolPanel(Player player)
	{
		if (!player.CurrentItem.IsToolGun(out ToolGunItem toolGun))
			return null;

		StringBuilder sb = StringBuilderPool.Shared.Rent();

		sb.Append(GetToolGunModeString(player, toolGun)).Append('\n');
		sb.Append($"{player.Position:F3}").Append('\n');
		sb.Append(GetRoomString(player));

		return StringBuilderPool.Shared.ToStringReturn(sb);
	}

	private static string GetToolGunModeString(Player player, ToolGunItem toolGun)
	{
		if (toolGun.CreateMode)
		{
			string output;
			if (toolGun.SelectedObjectToSpawn == ToolGunObjectType.Schematic)
			{
				output = toolGun.SchematicName?.ToUpper() ?? "Choose a schematic with: mp schematic (name)";
			}
			else
			{
				output = toolGun.SelectedObjectToSpawn.ToString().ToUpper();
			}

			return $"<color=green>CREATE</color>\n<color=yellow>{output}</color>";
		}

		string name = " ";
		if (ToolGunHandler.Raycast(player, out RaycastHit hit))
		{
			if (ToolGunHandler.TryGetMapObject(hit.transform, out MapEditorObject mapEditorObject))
			{
				if (mapEditorObject.gameObject.TryGetComponent(out SchematicObject schematicObject))
				{
					name = schematicObject.Name.ToUpper();
				}
				else
				{
					name = mapEditorObject.Base.ToString().Split('.').Last().Replace("Serializable", "").ToUpper();
				}
			}
		}

		if (toolGun.DeleteMode)
			return $"<color=red>DELETE</color>\n<color=yellow>{name}</color>";

		if (toolGun.SelectMode)
			return $"<color=yellow>SELECT</color>\n<color=yellow>{name}</color>";

		return "\n ";
	}

	private static string GetRoomString(Player player)
	{
		Room room = RoomExtensions.GetRoomAtPosition(player.Camera.transform.position);
		List<Room> list = ListPool<Room>.Shared.Rent(Room.List.Where(x => x.Base != null && x.Zone == room.Zone && x.Shape == room.Shape && x.Name == room.Name));

		string roomString;
		if (list.Count == 1)
		{
			roomString = room.GetRoomStringId();
		}
		else
		{
			roomString = $"{room.GetRoomStringId()} ({list.IndexOf(room)}) ({list.Count})";
		}

		ListPool<Room>.Shared.Return(list);
		return roomString;
	}
}
