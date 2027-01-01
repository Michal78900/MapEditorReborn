using LabApi.Features.Wrappers;
using MapGeneration;
using MER.Configs;
using MER.Features.Enums;
using MER.Features.Extensions;
using MER.Features.Objects;
using MER.Features.Serializable;
using MER.Features.Serializable.Schematics;
using UnityEngine;

namespace MER.Features.ToolGun;

public static class ToolGunHandler
{
	public static Dictionary<Player, MapEditorObject> PlayerSelectedObjectDict { get; private set; } = [];

	/// <summary>
	/// The IDs of objects each player created or selected, from the oldest. Some of them may not exist anymore.
	/// </summary>
	internal static readonly Dictionary<Player, List<string>> RecentObjectIds = [];

	private const int MaxRecentSchematics = 5;

	/// <summary>
	/// The names of schematics each player created, from the newest. The key is the user ID, so they stay after the end of the round.
	/// </summary>
	private static readonly Dictionary<string, List<string>> RecentSchematics = [];

	public static void CreateObject(Player player, ToolGunObjectType objectType, string schematicName = "")
	{
		if (!Raycast(player, out RaycastHit hit))
			return;

		CreateObject(player, hit.point, objectType, schematicName);
	}

	public static void CreateObject(Vector3 position, ToolGunObjectType objectType, string schematicName = "") => CreateObject(null, position, objectType, schematicName);

	internal static void CreateObject(Player? player, Vector3 position, ToolGunObjectType objectType, string schematicName = "")
	{
		Room room = RoomExtensions.GetBestRoomForPlacement(position);

		position = room.GetRelativePosition(position);
		string roomId = room.GetRoomStringId();

		MapSchematic map = MapUtils.UntitledMap;
		string id = MapUtils.GenerateObjectId();

		SerializableObject serializableObject = (SerializableObject)Activator.CreateInstance(ToolGunItem.TypesDictionary[objectType]);
		serializableObject.Room = roomId;
		serializableObject.Index = room.GetRoomIndex();

		switch (serializableObject)
		{
			case SerializablePlayerSpawnpoint _:
				{
					serializableObject.Position = position + Vector3.up * 0.01f;
					break;
				}

			case SerializableTeleport _:
				{
					serializableObject.Position = position + Vector3.up;
					break;
				}

			case SerializableSchematic serializableSchematic:
				{
					serializableObject.Position = position;
					serializableSchematic.SchematicName = schematicName!;
					break;
				}

			default:
				serializableObject.Position = position;
				break;
		}

		if (map.TryAddElement(id, serializableObject))
			map.SpawnObject(id, serializableObject);

		foreach (MapEditorObject mapEditorObject in map.SpawnedObjects)
		{
			if (mapEditorObject.Id != id)
				continue;

			IndicatorObject.TrySpawnOrUpdateIndicator(mapEditorObject);
		}

		if (player is null || !TryGetObjectById(id, out MapEditorObject createdObject))
			return;

		AddRecentObject(player, id);
		if (serializableObject is SerializableSchematic)
			AddRecentSchematic(player, schematicName);

		if (Config.AutoSelect)
			SelectObject(player, createdObject);
	}

	public static void DeleteObject(MapEditorObject mapEditorObject)
	{
		IndicatorObject.TryDestroyIndicator(mapEditorObject);

		MapSchematic map = MapUtils.LoadedMaps[mapEditorObject.MapName];
		if (map.TryRemoveElement(mapEditorObject.Id))
			map.DestroyObject(mapEditorObject.Id);
	}

	public static bool TryGetMapObject(Player player, out MapEditorObject mapEditorObject) => TryGetMapObject(player, out mapEditorObject, out _, out _);

	/// <summary>
	/// Gets the object the player is aiming at, also one without collisions.
	/// </summary>
	/// <param name="player">The player.</param>
	/// <param name="mapEditorObject">The object.</param>
	/// <param name="target">What the player sees: the object or its indicator.</param>
	/// <param name="distance">The distance from the player.</param>
	internal static bool TryGetMapObject(Player player, out MapEditorObject mapEditorObject, out Transform target, out float distance)
	{
		Ray ray = new(player.Camera.position, player.Camera.forward);
		bool isHit = Raycast(ray.origin, ray.direction, out RaycastHit hit);
		distance = isHit ? hit.distance : MaxDistance;

		MapEditorObject? withoutCollisions = PrimitiveRaycast.GetClosest(ray, ref distance);
		if (withoutCollisions != null)
		{
			mapEditorObject = withoutCollisions;
			target = withoutCollisions.transform;
			return true;
		}

		target = null!;
		mapEditorObject = null!;
		if (!isHit || !TryGetMapObject(hit.transform, out mapEditorObject) || mapEditorObject == null)
			return false;

		target = hit.transform.TryGetComponentInParent(out IndicatorObject indicator) ? indicator.transform : mapEditorObject.transform;
		return true;
	}

	public static bool TryGetMapObject(Transform transform, out MapEditorObject mapEditorObject)
	{
		// Some blocks are kept outside of their schematic.
		if (transform.TryGetComponentInParent(out SchematicAttachment attachment) && attachment.Block != null)
			transform = attachment.Block;

		if (!transform.TryGetComponentInParent(out mapEditorObject))
			return false;

		if (mapEditorObject is IndicatorObject indicatorObject)
			mapEditorObject = IndicatorObject.Dictionary[indicatorObject];

		return true;
	}

	public static bool TryGetSelectedMapObject(Player player, out MapEditorObject mapEditorObject)
	{
		if (!PlayerSelectedObjectDict.ContainsKey(player))
		{
			mapEditorObject = null!;
			return false;
		}

		return PlayerSelectedObjectDict.TryGetValue(player, out mapEditorObject) && mapEditorObject != null;
	}

	public static void SelectObject(Player player, MapEditorObject mapEditorObject)
	{
		PlayerSelectedObjectDict[player] = mapEditorObject;
		if (mapEditorObject != null)
			AddRecentObject(player, mapEditorObject.Id);
	}

	public static bool TryGetObjectById(string id, out MapEditorObject mapEditorObject)
	{
		foreach (MapSchematic map in MapUtils.LoadedMaps.Values)
		{
			foreach (MapEditorObject meo in map.SpawnedObjects)
			{
				if (meo.Id == id)
				{
					mapEditorObject = meo;
					return true;
				}
			}
		}

		mapEditorObject = null!;
		return false;
	}

	/// <summary>
	/// Gets the last object the player created or selected that still exists.
	/// </summary>
	internal static bool TryGetLastObject(Player player, out MapEditorObject mapEditorObject)
	{
		mapEditorObject = null!;
		if (!RecentObjectIds.TryGetValue(player, out List<string> ids))
			return false;

		for (int i = ids.Count - 1; i >= 0; i--)
		{
			if (TryGetObjectById(ids[i], out mapEditorObject))
				return true;
		}

		return false;
	}

	private static void AddRecentObject(Player player, string id)
	{
		List<string> ids = RecentObjectIds.GetOrAdd(player, () => []);
		ids.Remove(id);
		ids.Add(id);
	}

	internal static IEnumerable<string> GetRecentSchematics(Player player) => RecentSchematics.TryGetValue(player.UserId, out List<string> names) ? names : [];

	private static void AddRecentSchematic(Player player, string schematicName)
	{
		List<string> names = RecentSchematics.GetOrAdd(player.UserId, () => []);
		names.Remove(schematicName);
		names.Insert(0, schematicName);
		if (names.Count > MaxRecentSchematics)
			names.RemoveAt(MaxRecentSchematics);
	}

	internal static void ReplaceRecentObjectId(string oldId, string newId)
	{
		foreach (List<string> ids in RecentObjectIds.Values)
		{
			int index = ids.IndexOf(oldId);
			if (index != -1)
				ids[index] = newId;
		}
	}

	public static bool Raycast(Player player, out RaycastHit hit) => Raycast(player.Camera.position, player.Camera.forward, out hit);

	public static bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hit) => Physics.Raycast(origin, direction, out hit, MaxDistance, ToolGunMask.Mask);

	private const float MaxDistance = 100f;

	private static readonly CachedLayerMask ToolGunMask = new("Default", "Door", "CCTV");

	private static Config Config => MER.Singleton.Config!;
}
