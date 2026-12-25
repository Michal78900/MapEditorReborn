using Interactables.Interobjects.DoorUtils;
using LabApi.Features.Wrappers;
using Mirror;
using MER.Features.Enums;
using MER.Features.Extensions;
using UnityEngine;

namespace MER.Features.Serializable;

public class SerializableDoor : SerializableObject
{
	public DoorType DoorType { get; set; } = DoorType.Lcz;
	public bool IsOpen { get; set; } = false;
	public bool IsLocked { get; set; } = false;
	public DoorPermissionFlags RequiredPermissions { get; set; } = DoorPermissionFlags.None;
	public bool RequireAll { get; set; } = true;

	public override GameObject SpawnOrUpdateObject(Room? room = null, GameObject? instance = null)
	{
		Vector3 position = room.GetAbsolutePosition(Position);
		Quaternion rotation = room.GetAbsoluteRotation(Rotation);
		_prevIndex = Index;

		DoorVariant doorVariant = instance == null ? CreateDoor() : instance.GetComponent<DoorVariant>();
		doorVariant.transform.SetPositionAndRotation(position, rotation);
		doorVariant.transform.localScale = Scale;

		_prevType = DoorType;
		SetupDoor(doorVariant);

		NetworkServer.UnSpawn(doorVariant.gameObject);
		NetworkServer.Spawn(doorVariant.gameObject);

		return doorVariant.gameObject;
	}

	/// <summary>
	/// Creates the door without its settings and without spawning it for players.
	/// </summary>
	internal DoorVariant CreateDoor()
	{
		DoorVariant doorVariant = GameObject.Instantiate(DoorPrefab);
		if (doorVariant.TryGetComponent(out DoorRandomInitialStateExtension doorRandomInitialStateExtension))
			GameObject.Destroy(doorRandomInitialStateExtension);

		// Checkpoint prefabs have no name set, which makes this component throw in Start.
		if (doorVariant.TryGetComponent(out DoorNametagExtension doorNametagExtension))
		{
			doorNametagExtension.enabled = false;
			GameObject.Destroy(doorNametagExtension);
		}

		return doorVariant;
	}

	public void SetupDoor(DoorVariant doorVariant)
	{
		doorVariant.NetworkTargetState = IsOpen;
		doorVariant.ServerChangeLock(DoorLockReason.SpecialDoorFeature, IsLocked);
		doorVariant.RequiredPermissions = new DoorPermissionsPolicy(RequiredPermissions, RequireAll);
	}

	private DoorVariant DoorPrefab
	{
		get
		{
			DoorVariant prefab = DoorType switch
			{
				DoorType.Lcz => PrefabManager.DoorLcz,
				DoorType.Hcz => PrefabManager.DoorHcz,
				DoorType.Ez => PrefabManager.DoorEz,
				DoorType.Bulkdoor => PrefabManager.DoorHeavyBulk,
				DoorType.Gate => PrefabManager.DoorGate,
				DoorType.LczKeycard => PrefabManager.DoorLczKeycard,
				DoorType.EzKeycard => PrefabManager.DoorEzKeycard,
				DoorType.GateKeycard => PrefabManager.DoorGateKeycard,
				DoorType.Checkpoint => PrefabManager.DoorCheckpoint,
				DoorType.CheckpointGate => PrefabManager.DoorCheckpointGate,
				DoorType.Prison => PrefabManager.DoorPrison,
				DoorType.SzExterior => PrefabManager.DoorSzExterior,
				DoorType.SzExteriorDouble => PrefabManager.DoorSzExteriorDouble,
				DoorType.SzInterior => PrefabManager.DoorSzInterior,
				DoorType.GarageYellow => PrefabManager.DoorGarageYellow,
				DoorType.GarageWhite => PrefabManager.DoorGarageWhite,
				DoorType.GarageWhiteTall => PrefabManager.DoorGarageWhiteTall,
				DoorType.Scp914 => PrefabManager.DoorScp914,
				_ => throw new InvalidOperationException(),
			};

			return prefab;
		}
	}

	public override bool RequiresReloading => DoorType != _prevType || base.RequiresReloading;

	internal DoorType _prevType;
}
