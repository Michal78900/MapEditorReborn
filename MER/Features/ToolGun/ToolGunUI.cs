using System.Reflection;
using System.Text;
using LabApi.Features.Wrappers;
using MapGeneration;
using NorthwoodLib.Pools;
using MER.Features.Enums;
using MER.Features.Extensions;
using MER.Features.Objects;
using UnityEngine;

namespace MER.Features.ToolGun;

/// <summary>
/// Content of every tool gun HUD section. A <see langword="null"/> section is hidden.
/// </summary>
public readonly record struct HudContent(string? Object, string? ToolMode, CarouselContent? Carousel, string? ToolInfo, string? Maps, string? Controls)
{
	public bool IsEmpty => Object == null && ToolMode == null && Carousel == null && ToolInfo == null && Maps == null && Controls == null;
}

/// <summary>
/// The three cells of the object type carousel shown in CREATE mode.
/// </summary>
public readonly record struct CarouselContent(string Previous, string Current, string Next);

public static class ToolGunUI
{
	/// <summary>
	/// Builds the content of every HUD section for the given player.
	/// </summary>
	public static HudContent Build(Player player)
	{
		bool holdsToolGun = player.CurrentItem.IsToolGun(out ToolGunItem toolGun);
		string? objectPanel = GetObjectPanel(player);

		if (!holdsToolGun)
			return new HudContent(objectPanel, null, null, null, objectPanel != null ? GetMapsPanel() : null, null);

		RaycastHit? hit = ToolGunHandler.Raycast(player, out RaycastHit raycastHit) ? raycastHit : null;

		return new HudContent(
			objectPanel,
			GetToolGunModeString(toolGun, hit),
			toolGun.CreateMode ? GetTypeCarousel(toolGun) : null,
			GetToolInfo(player, hit),
			GetMapsPanel(),
			GetControlsPanel(toolGun));
	}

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
	/// Builds the tool gun info lines: aim info, player position and room.
	/// </summary>
	public static string GetToolInfo(Player player, RaycastHit? hit)
	{
		StringBuilder sb = StringBuilderPool.Shared.Rent();

		sb.Append(GetAimString(player, hit)).Append('\n');
		sb.Append($"{player.Position:F3}").Append('\n');
		sb.Append(GetRoomString(player));

		return StringBuilderPool.Shared.ToStringReturn(sb);
	}

	/// <summary>
	/// Builds the loaded maps panel content, or <see langword="null"/> if there is nothing to show.
	/// </summary>
	public static string? GetMapsPanel()
	{
		StringBuilder sb = StringBuilderPool.Shared.Rent();
		sb.Append("<b>Loaded maps</b>");

		int count = 0;
		foreach (KeyValuePair<string, Serializable.MapSchematic> pair in MapUtils.LoadedMaps)
		{
			Serializable.MapSchematic map = pair.Value;
			if (pair.Key == MapUtils.UntitledMapName && map.SpawnedObjects.Count == 0)
				continue;

			sb.Append('\n').Append(MapUtils.GetColoredMapName(pair.Key));
			if (map.IsDirty)
				sb.Append("<color=yellow><b>*</b></color>");

			sb.Append($" <color=#AAAAAA>({map.SpawnedObjects.Count})</color>");
			count++;
		}

		if (count == 0)
			sb.Append("\n<color=#AAAAAA><i>none</i></color>");

		return StringBuilderPool.Shared.ToStringReturn(sb);
	}

	/// <summary>
	/// Builds the controls cheat sheet for the current tool gun mode.
	/// Uses action names instead of physical keys, because players can rebind them.
	/// </summary>
	public static string GetControlsPanel(ToolGunItem toolGun)
	{
		string shootAction = toolGun.CreateMode ? "Place" : toolGun.DeleteMode ? "Delete" : toolGun.SelectMode ? "Select" : "-";

		StringBuilder sb = StringBuilderPool.Shared.Rent();
		sb.Append($"{shootAction} <color=#FFD54F>[Shoot]</color>\n");
		sb.Append("Create ↔ Delete <color=#FFD54F>[Flashlight]</color>\n");
		sb.Append("Select mode <color=#FFD54F>[Aim]</color>");

		if (toolGun.CreateMode)
			sb.Append("\nPrev / Next type <color=#FFD54F>[Reload] / [Drop]</color>");

		return StringBuilderPool.Shared.ToStringReturn(sb);
	}

	private static string GetToolGunModeString(ToolGunItem toolGun, RaycastHit? hit)
	{
		if (toolGun.CreateMode)
			return "<color=green>CREATE</color>";

		string name = " ";
		if (TryGetHitMapObject(hit, out MapEditorObject mapEditorObject))
		{
			name = mapEditorObject.gameObject.TryGetComponent(out SchematicObject schematicObject)
				? schematicObject.Name.ToUpper()
				: mapEditorObject.Base.ToString().Split('.').Last().Replace("Serializable", "").ToUpper();

			name = $"<color=yellow>{name}</color>  {MapUtils.GetColoredString(mapEditorObject.Id)} <color=#AAAAAA>in</color> {MapUtils.GetColoredMapName(mapEditorObject.MapName)}";
		}

		if (toolGun.DeleteMode)
			return $"<color=red>DELETE</color>\n{name}";

		if (toolGun.SelectMode)
			return $"<color=yellow>SELECT</color>\n{name}";

		return " ";
	}

	private static CarouselContent GetTypeCarousel(ToolGunItem toolGun)
	{
		ToolGunObjectType current = toolGun.SelectedObjectToSpawn;

		string currentName;
		if (current == ToolGunObjectType.Schematic)
		{
			currentName = $"SCHEMATIC: {toolGun.SchematicName?.ToUpper() ?? "Choose one with: mp schematic (name)"}";
		}
		else
		{
			currentName = current.ToString().ToUpper();
		}

		// Same wrap-around rules as the ToolGunItem.SelectedObjectToSpawn setter.
		int count = ToolGunItem.TypesDictionary.Count;
		ToolGunObjectType previous = (ToolGunObjectType)(((int)current - 1 + count) % count);
		ToolGunObjectType next = (ToolGunObjectType)(((int)current + 1) % count);

		return new CarouselContent(
			$"<color=#888888>‹ {previous.ToString().ToUpper()}</color>",
			$"<color=yellow><b>{currentName}</b></color>",
			$"<color=#888888>{next.ToString().ToUpper()} ›</color>");
	}

	private static string GetAimString(Player player, RaycastHit? hit)
	{
		if (hit is not RaycastHit h)
			return "<color=#AAAAAA>Aim: -</color>";

		Room room = RoomExtensions.GetRoomAtPosition(h.point);
		Vector3 local = room.Name == RoomName.SzExterior ? h.point : room.Transform.InverseTransformPoint(h.point);
		float distance = Vector3.Distance(player.Camera.position, h.point);

		return $"<color=#AAAAAA>Aim:</color> <color=yellow>{distance:F2} m</color>  {h.point:F2}  <color=#AAAAAA>local</color> {local:F2}";
	}

	private static bool TryGetHitMapObject(RaycastHit? hit, out MapEditorObject mapEditorObject)
	{
		mapEditorObject = null!;
		return hit is RaycastHit h && ToolGunHandler.TryGetMapObject(h.transform, out mapEditorObject) && mapEditorObject != null;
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
