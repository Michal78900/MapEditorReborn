using AdminToys;
using Interactables.Interobjects.DoorUtils;
using InventorySystem.Items;
using InventorySystem.Items.Firearms.Attachments;
using LabApi.Features.Wrappers;
using MER.Events.Handlers.Internal;
using MER.Features.Enums;
using MER.Features.Extensions;
using MER.Features.Objects;
using MER.Features.Serializable.Lockers;
using Mirror;
using UnityEngine;
using Utf8Json;
using LightSourceToy = AdminToys.LightSourceToy;
using Locker = MapGeneration.Distributors.Locker;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;
using SpeakerToy = AdminToys.SpeakerToy;
using TextToy = AdminToys.TextToy;
using WaypointToy = AdminToys.WaypointToy;

namespace MER.Features.Serializable.Schematics;

public class SchematicBlockData
{
	public virtual string Name { get; set; }

	public virtual int ObjectId { get; set; }

	public virtual int ParentId { get; set; }

	public virtual string AnimatorName { get; set; }

	public virtual Vector3 Position { get; set; }

	public virtual Vector3 Rotation { get; set; }

	public virtual Vector3 Scale { get; set; }

	public virtual BlockType BlockType { get; set; }

	public virtual Dictionary<string, object> Properties { get; set; }

	public GameObject Create(SchematicObject schematicObject, Transform parentTransform)
	{
		GameObject gameObject = BlockType switch
		{
			BlockType.Empty => CreateEmpty(),
			BlockType.Primitive => CreatePrimitive(),
			BlockType.Light => CreateLight(),
			BlockType.Pickup => CreatePickup(schematicObject),
			BlockType.Workstation => CreateWorkstation(),
			BlockType.Teleport => CreateTeleport(schematicObject),
			BlockType.Locker => CreateEmpty(),
			BlockType.Text => CreateText(),
			BlockType.Interactable => CreateInteractable(),
			BlockType.Waypoint => CreateWaypoint(),
			BlockType.Door => CreateEmpty(),
			BlockType.Speaker => CreateSpeaker(schematicObject),
			_ => CreateEmpty(true)
		};

		gameObject.name = Name;

		Transform transform = gameObject.transform;
		transform.SetParent(parentTransform);
		transform.SetLocalPositionAndRotation(Position, Quaternion.Euler(Rotation));
		
		if (BlockType == BlockType.Waypoint)
			gameObject.GetComponent<WaypointToy>().NetworkBoundsSize = Scale;
		else
			transform.localScale = BlockType switch
			{
				BlockType.Empty when Scale == Vector3.zero => Vector3.one,
				_ => Scale
			};

		if (gameObject.TryGetComponent(out AdminToyBase adminToyBase))
		{
			if (Properties != null && Properties.TryGetValue("Static", out object isStatic) && Convert.ToBoolean(isStatic))
			{
				adminToyBase.NetworkIsStatic = true;
			}
			else
			{
				adminToyBase.NetworkMovementSmoothing = 60;
			}
		}

		// The block itself is an empty object which the locker or door follows.
		if (BlockType == BlockType.Locker)
			SpawnLocker(schematicObject, transform);
		else if (BlockType == BlockType.Door)
			SpawnDoor(schematicObject, transform);

		return gameObject;
	}

	private GameObject CreateEmpty(bool fallback = false)
	{
		if (fallback)
			Logger.Warn($"{BlockType} is not yet implemented. Object will be an empty GameObject instead.");

		PrimitiveObjectToy primitive = GameObject.Instantiate(PrefabManager.PrimitiveObject);
		primitive.NetworkPrimitiveFlags = PrimitiveFlags.None;

		return primitive.gameObject;
	}

	private GameObject CreatePrimitive()
	{
		PrimitiveObjectToy primitive = GameObject.Instantiate(PrefabManager.PrimitiveObject);

		primitive.NetworkPrimitiveType = (PrimitiveToyType)Convert.ToInt32(Properties["PrimitiveType"]);
		primitive.NetworkMaterialColor = Properties["Color"].ToString().GetColorFromString();

		PrimitiveFlags primitiveFlags;
		if (Properties.TryGetValue("PrimitiveFlags", out object flags))
		{
			primitiveFlags = (PrimitiveFlags)Convert.ToByte(flags);
		}
		else
		{
			// Backward compatibility
			primitiveFlags = PrimitiveFlags.Visible;
			if (Scale.x >= 0f)
				primitiveFlags |= PrimitiveFlags.Collidable;
		}

		primitive.NetworkPrimitiveFlags = primitiveFlags;

		if (Properties.TryGetValue("Animated", out object isAnimated) && Convert.ToBoolean(isAnimated))
			primitive.gameObject.AddComponent<AnimatedPrimitive>();

		return primitive.gameObject;
	}

	private GameObject CreateLight()
	{
		LightSourceToy light = GameObject.Instantiate(PrefabManager.LightSource);

		light.NetworkLightType = Properties.TryGetValue("LightType", out object lightType) ? (LightType)Convert.ToInt32(lightType) : LightType.Point;
		light.NetworkLightColor = Properties["Color"].ToString().GetColorFromString();
		light.NetworkLightIntensity = Convert.ToSingle(Properties["Intensity"]);
		light.NetworkLightRange = Convert.ToSingle(Properties["Range"]);

		if (Properties.TryGetValue("Shadows", out object shadows))
		{
			// Backward compatibility
			light.NetworkShadowType = Convert.ToBoolean(shadows) ? LightShadows.Soft : LightShadows.None;
		}
		else
		{
			light.NetworkShadowType = (LightShadows)Convert.ToInt32(Properties["ShadowType"]);
			light.NetworkLightShape = (LightShape)Convert.ToInt32(Properties["Shape"]);
			light.NetworkSpotAngle = Convert.ToSingle(Properties["SpotAngle"]);
			light.NetworkInnerSpotAngle = Convert.ToSingle(Properties["InnerSpotAngle"]);
			light.NetworkShadowStrength = Convert.ToSingle(Properties["ShadowStrength"]);
		}

		return light.gameObject;
	}

	private GameObject CreatePickup(SchematicObject schematicObject)
	{
		if (Properties.TryGetValue("Chance", out object property) && UnityEngine.Random.Range(0, 101) > Convert.ToSingle(property))
			return new("Empty Pickup");

		Pickup pickup = Pickup.Create((ItemType)Convert.ToInt32(Properties["ItemType"]), Vector3.zero, Quaternion.identity, Vector3.one, false)!;
		if (Properties.ContainsKey("Locked"))
			PickupEventsHandler.ButtonPickups.Add(pickup.Serial, schematicObject);

		if (Properties.TryGetValue("Uses", out object uses))
			PickupEventsHandler.PickupUsesLeft.Add(pickup.Serial, Convert.ToInt32(uses));

		Properties.TryGetValue("AttachmentsCode", out object attachmentsCode);
		SerializableItemSpawnpoint.SetupFirearm(pickup, attachmentsCode?.ToString());

		return pickup.GameObject;
	}

	private GameObject CreateWorkstation()
	{
		WorkstationController workstation = GameObject.Instantiate(PrefabManager.Workstation);
		workstation.NetworkStatus = (byte)(Properties.TryGetValue("IsInteractable", out object isInteractable) && Convert.ToBoolean(isInteractable) ? 0 : 4);

		return workstation.gameObject;
	}

	private GameObject CreateTeleport(SchematicObject schematicObject)
	{
		PrimitiveObjectToy primitive = GameObject.Instantiate(PrefabManager.PrimitiveObject);
		primitive.NetworkPrimitiveFlags = PrimitiveFlags.None;

		BoxCollider collider = primitive.gameObject.AddComponent<BoxCollider>();
		collider.isTrigger = true;
		collider.size = Vector3.one;

		SerializableTeleport settings = new();

		if (Properties.TryGetValue("Targets", out object targets) && targets is IEnumerable<object> targetList)
		{
			foreach (object target in targetList)
			{
				string? targetId = target?.ToString();
				if (!string.IsNullOrEmpty(targetId))
					settings.Targets.Add(targetId!);
			}
		}

		if (Properties.TryGetValue("Cooldown", out object cooldown))
			settings.Cooldown = Convert.ToSingle(cooldown);

		string? id = Properties.TryGetValue("Id", out object idValue) ? idValue?.ToString() : null;
		if (string.IsNullOrEmpty(id))
		{
			id = ObjectId.ToString();
			Logger.Warn($"Teleport \"{Name}\" in schematic \"{schematicObject.Name}\" has no Id. Using {id} instead.");
		}

		primitive.gameObject.AddComponent<TeleportObject>().Init(settings, id!, schematicObject);

		return primitive.gameObject;
	}

	private void SpawnLocker(SchematicObject schematicObject, Transform blockTransform)
	{
		if (Properties.TryGetValue("Chance", out object chance) && UnityEngine.Random.value * 100f >= Convert.ToSingle(chance))
			return;

		// SL-CustomObjects 2026.12.20 and older saved chambers as a dictionary.
		if (Properties.TryGetValue("Chambers", out object chambers) && chambers is not IEnumerable<object>)
		{
			Logger.Warn($"Locker \"{Name}\" in schematic \"{schematicObject.Name}\" uses an old format. Export the schematic again with a newer version of SL-CustomObjects.");
			return;
		}

		SerializableLocker settings = JsonSerializer.Deserialize<SerializableLocker>(JsonSerializer.Serialize(Properties));
		if (settings.LockerType == LockerType.None || !Enum.IsDefined(typeof(LockerType), settings.LockerType))
		{
			Logger.Warn($"Locker \"{Name}\" in schematic \"{schematicObject.Name}\" has an unknown type ({(int)settings.LockerType}). It will not be spawned.");
			return;
		}

		// Without this the settings are replaced with the default ones.
		if (chambers != null)
			settings._prevType = settings.LockerType;

		Locker locker = GameObject.Instantiate(SerializableLocker.GetPrefab(settings.LockerType));
		locker.gameObject.AddComponent<SchematicAttachment>().Init(schematicObject, blockTransform);
		settings.SetupLocker(locker);
	}

	private void SpawnDoor(SchematicObject schematicObject, Transform blockTransform)
	{
		// Utf8Json can't deserialize enums with repeated values, such as DoorType.
		SerializableDoor settings = new()
		{
			DoorType = (DoorType)Convert.ToInt32(Properties["DoorType"]),
			IsOpen = Properties.TryGetValue("IsOpen", out object isOpen) && Convert.ToBoolean(isOpen),
			IsLocked = Properties.TryGetValue("IsLocked", out object isLocked) && Convert.ToBoolean(isLocked),
		};

		if (Properties.TryGetValue("RequiredPermissions", out object requiredPermissions))
			settings.RequiredPermissions = (DoorPermissionFlags)Convert.ToUInt16(requiredPermissions);

		if (Properties.TryGetValue("RequireAll", out object requireAll))
			settings.RequireAll = Convert.ToBoolean(requireAll);

		if (!Enum.IsDefined(typeof(DoorType), settings.DoorType))
		{
			Logger.Warn($"Door \"{Name}\" in schematic \"{schematicObject.Name}\" has an unknown type ({(int)settings.DoorType}). It will not be spawned.");
			return;
		}

		DoorVariant door = settings.CreateDoor();
		door.gameObject.AddComponent<SchematicAttachment>().Init(schematicObject, blockTransform);
		settings.SetupDoor(door);
		NetworkServer.Spawn(door.gameObject);
	}

	private GameObject CreateText()
	{
		TextToy text = GameObject.Instantiate(PrefabManager.Text);

		text.TextFormat = Convert.ToString(Properties["Text"]);
		text.DisplaySize = Properties["DisplaySize"].ToVector2() * 20f;

		return text.gameObject;
	}

	private GameObject CreateInteractable()
	{
		InvisibleInteractableToy interactable = GameObject.Instantiate(PrefabManager.Interactable);
		interactable.NetworkShape = (InvisibleInteractableToy.ColliderShape)Convert.ToInt32(Properties["Shape"]);
		interactable.NetworkInteractionDuration = Convert.ToSingle(Properties["InteractionDuration"]);
		interactable.NetworkIsLocked = Properties.TryGetValue("IsLocked", out object isLocked) && Convert.ToBoolean(isLocked);

		return interactable.gameObject;
	}

	private GameObject CreateWaypoint()
	{
		WaypointToy waypoint = GameObject.Instantiate(PrefabManager.Waypoint);
		waypoint.NetworkPriority = byte.MaxValue;

		return waypoint.gameObject;
	}

	private GameObject CreateSpeaker(SchematicObject schematicObject)
	{
		SpeakerToy speaker = GameObject.Instantiate(PrefabManager.Speaker);
		speaker.NetworkVolume = Convert.ToSingle(Properties["Volume"]);
		speaker.NetworkIsSpatial = Convert.ToBoolean(Properties["IsSpatial"]);
		speaker.NetworkMinDistance = Convert.ToSingle(Properties["MinDistance"]);
		speaker.NetworkMaxDistance = Convert.ToSingle(Properties["MaxDistance"]);

		// The exporter puts the sound next to the .json file of the schematic.
		if (Properties.TryGetValue("AudioFile", out object audioFile))
			speaker.gameObject.AddComponent<SpeakerObject>().SetAudio(schematicObject.DirectoryPath, audioFile.ToString(), Convert.ToBoolean(Properties["Loop"]));

		return speaker.gameObject;
	}
}
