using LabApi.Features.Wrappers;
using MapGeneration;
using NorthwoodLib.Pools;
using MER.Features.Serializable;
using UnityEngine;

namespace MER.Features.Extensions;

public static class RoomExtensions
{
	public static Room GetRoomAtPosition(Vector3 position) => Room.TryGetRoomAtPosition(position, out Room? room) ? room : Room.List.First(x => x.Base != null && x.Name == RoomName.SzExterior);

	/// <summary>
	/// Picks the room to save an object against. Near a door, prefers the room with fewer copies,
	/// because the index of a duplicated room changes after the map is regenerated.
	/// </summary>
	public static Room GetBestRoomForPlacement(Vector3 position)
	{
		Room room = GetRoomAtPosition(position);
		if (room.Name == RoomName.SzExterior)
			return room;

		int bestCount = room.GetCopyCount();
		if (bestCount <= 1)
			return room;

		Room best = room;
		const float doorRadius = 2f;
		float sqrRadius = doorRadius * doorRadius;
		foreach (Door door in Door.List)
		{
			// Only doors close to the hit point.
			if ((door.Position - position).sqrMagnitude > sqrRadius)
				continue;

			Room[] doorRooms = door.Rooms;
			// The door has to lead out of the room that was hit.
			if (doorRooms == null || !doorRooms.Contains(room))
				continue;

			foreach (Room candidate in doorRooms)
			{
				// Skip the hit room itself and rooms that no longer exist.
				if (candidate == null || candidate.Base == null || candidate == room)
					continue;

				int count = candidate.GetCopyCount();
				// Fewer copies means the saved index is less likely to point elsewhere after a reset.
				if (count < bestCount)
				{
					best = candidate;
					bestCount = count;
				}
			}
		}

		return best;
	}

	public static int GetCopyCount(this Room room) => Room.List.Count(x => x.Base != null && x.Zone == room.Zone && x.Shape == room.Shape && x.Name == room.Name);

	public static string GetRoomStringId(this Room room) => $"{room.Zone}_{room.Shape}_{room.Name}";

	public static List<Room> GetRooms(this SerializableObject serializableObject)
	{
		if (serializableObject.Room.Split('_').Length != 3)
			return ListPool<Room>.Shared.Rent(Room.List.Where(x => x.Base != null && x.Name == RoomName.SzExterior));

		if (!TryParseRoomStringId(serializableObject.Room, out FacilityZone facilityZone, out RoomShape roomShape, out RoomName roomName))
		{
			// An exception would stop the rest of the map from loading.
			Logger.Error($"Room \"{serializableObject.Room}\" does not exist! The object that uses it will not be spawned.");
			return ListPool<Room>.Shared.Rent();
		}

		return ListPool<Room>.Shared.Rent(Room.List.Where(x => x.Base != null && x.Zone == facilityZone && x.Shape == roomShape && x.Name == roomName));
	}

	/// <summary>
	/// Reads an ID from <see cref="GetRoomStringId"/>. The room may not be present in the current round.
	/// </summary>
	public static bool TryParseRoomStringId(string id, out FacilityZone zone, out RoomShape shape, out RoomName name)
	{
		zone = default;
		shape = default;
		name = default;

		string[] split = id.Split('_');
		return split.Length == 3 && Enum.TryParse(split[0], true, out zone) && Enum.TryParse(split[1], true, out shape) && Enum.TryParse(split[2], true, out name);
	}

	public static int GetRoomIndex(this Room room)
	{
		List<Room> list = ListPool<Room>.Shared.Rent(Room.List.Where(x => x.Base != null && x.Zone == room.Zone && x.Shape == room.Shape && x.Name == room.Name));
		int index = list.IndexOf(room);
		ListPool<Room>.Shared.Return(list);
		return index;
	}

	public static Vector3 GetAbsolutePosition(this Room? room, Vector3 position)
	{
		if (room is null || room.Name == RoomName.SzExterior)
			return position;

		return room.Transform.TransformPoint(position);
	}

	/// <summary>
	/// Converts a position in the world to the one that is saved in maps. It's the opposite of <see cref="GetAbsolutePosition"/>.
	/// </summary>
	public static Vector3 GetRelativePosition(this Room? room, Vector3 position)
	{
		if (room is null || room.Name == RoomName.SzExterior)
			return position;

		return room.Transform.InverseTransformPoint(position);
	}

	public static Quaternion GetAbsoluteRotation(this Room? room, Vector3 eulerAngles)
	{
		if (room is null || room.Name == RoomName.SzExterior)
			return Quaternion.Euler(eulerAngles);

		return room.Transform.rotation * Quaternion.Euler(eulerAngles);
	}
}
