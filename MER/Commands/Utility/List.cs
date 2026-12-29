using System.Text;
using CommandSystem;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using NorthwoodLib.Pools;
using MER.Features;
using MER.Features.Objects;
using MER.Features.Serializable;
using UnityEngine;
using Utils.NonAllocLINQ;

namespace MER.Commands.Utility;

/// <summary>
/// Command used for listing all saved maps and schematics.
/// </summary>
public class List : ICommand
{
	/// <inheritdoc/>
	public string Command => "list";

	/// <inheritdoc/>
	public string[] Aliases { get; } = ["li", "ls"];

	/// <inheritdoc/>
	public string Description => "Shows the list of all available maps and schematics, or the objects nearest to you (near).";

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

		if (arguments.Count > 0 && arguments.At(0).Equals("near", StringComparison.OrdinalIgnoreCase))
			return ListNearestObjects(sender, out response);

		StringBuilder builder = StringBuilderPool.Shared.Rent();

		builder.AppendLine();
		builder.AppendLine();
		builder.Append("<color=green><b>List of maps:</b></color>");

		List<MapStatus> mapStatuses = ListPool<MapStatus>.Shared.Rent();

		foreach (string filePath in Directory.GetFiles(MER.MapsDir))
			mapStatuses.AddIfNotContains(new MapStatus(Path.GetFileNameWithoutExtension(filePath)));
		foreach (string loaderMapName in MapUtils.LoadedMaps.Keys)
			mapStatuses.AddIfNotContains(new MapStatus(loaderMapName));

		foreach (MapStatus mapStatus in mapStatuses.OrderByDescending(x => x.IsLoaded).ThenByDescending(x => x.IsDirty))
		{
			builder.AppendLine();
			builder.Append($"- {mapStatus}");
		}

		ListPool<MapStatus>.Shared.Return(mapStatuses);

		builder.AppendLine();
		builder.AppendLine();
		builder.Append("<color=orange><b>List of schematics:</b></color>");

		foreach (string schematicName in MapUtils.GetAvailableSchematicNames())
		{
			builder.AppendLine();
			builder.Append($"- <color=yellow>{schematicName}</color>");
		}

		response = StringBuilderPool.Shared.ToStringReturn(builder);
		return true;
	}

	private static bool ListNearestObjects(ICommandSender sender, out string response)
	{
		Player? player = Player.Get(sender);
		if (player is null)
		{
			response = "The nearest objects can't be listed from the server console.";
			return false;
		}

		// Copies of an object share its ID, so only the nearest one is shown.
		IEnumerable<MapEditorObject> nearestObjects = MapUtils.LoadedMaps.Values
			.SelectMany(x => x.SpawnedObjects)
			.Where(x => x != null)
			.OrderBy(x => Vector3.Distance(player.Position, x.transform.position))
			.GroupBy(x => x.Id)
			.Select(x => x.First())
			.Take(NearestObjectsCount);

		StringBuilder builder = StringBuilderPool.Shared.Rent();
		builder.AppendLine();
		builder.AppendLine();
		builder.Append("<color=green><b>Nearest objects:</b></color>");

		foreach (MapEditorObject mapEditorObject in nearestObjects)
		{
			float distance = Vector3.Distance(player.Position, mapEditorObject.transform.position);
			builder.AppendLine();
			builder.Append($"- <color=yellow>{mapEditorObject.DisplayName}</color> {MapUtils.GetColoredString(mapEditorObject.Id)} ({distance:F1} m, {MapUtils.GetColoredMapName(mapEditorObject.MapName)})");
		}

		response = StringBuilderPool.Shared.ToStringReturn(builder);
		return true;
	}

	private const int NearestObjectsCount = 10;

	private readonly struct MapStatus
	{
		public MapStatus(string mapName)
		{
			MapName = mapName;
			IsLoaded = MapUtils.LoadedMaps.TryGetValue(MapName, out MapSchematic map);
			IsDirty = map != null && map.IsDirty;
		}

		public readonly string MapName;
		public readonly bool IsLoaded;
		public readonly bool IsDirty;

		public override readonly string ToString()
		{
			StringBuilder sb = StringBuilderPool.Shared.Rent(MapUtils.GetColoredMapName(MapName));
			sb.Append(" ");

			if (IsLoaded && !IsDirty)
				sb.Append("<color=green>(loaded, saved)</color>");
			else if (IsLoaded && IsDirty)
				sb.Append("<color=red>(loaded, not saved)</color>");
			else
				sb.Append("<color=grey>(unloaded)</color>");

			return StringBuilderPool.Shared.ToStringReturn(sb);
		}
	}
}