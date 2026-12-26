using AdminToys;
using InventorySystem.Items;
using InventorySystem.Items.Firearms.Attachments;
using InventorySystem.Items.Firearms.Modules;
using InventorySystem.Items.Pickups;
using LabApi.Features.Wrappers;
using MER.Events.Handlers.Internal;
using MER.Features.Extensions;
using MER.Features.Interfaces;
using Mirror;
using UnityEngine;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;

namespace MER.Features.Serializable;

public class SerializableItemSpawnpoint : SerializableObject, IIndicatorDefinition
{
	public ItemType ItemType { get; set; } = ItemType.Lantern;
	public float Weight { get; set; } = -1;
	public string AttachmentsCode { get; set; } = "-1";
	public uint NumberOfItems { get; set; } = 1;
	public int NumberOfUses { get; set; } = 1;
	public bool UseGravity { get; set; } = true;
	public bool CanBePickedUp { get; set; } = true;

	public override GameObject? SpawnOrUpdateObject(Room? room = null, GameObject? instance = null)
	{
		GameObject itemSpawnPoint = instance ?? new GameObject("ItemSpawnpoint");
		Vector3 position = room.GetAbsolutePosition(Position);
		Quaternion rotation = room.GetAbsoluteRotation(Rotation);
		_prevIndex = Index;

		itemSpawnPoint.transform.SetPositionAndRotation(position, rotation);

		if (instance != null)
		{
			foreach (ItemPickupBase pickup in instance.GetComponentsInChildren<ItemPickupBase>())
			{
				PickupEventsHandler.PickupUsesLeft.Remove(pickup.Info.Serial);
				pickup.DestroySelf();
			}
		}

		for (int i = 0; i < NumberOfItems; i++)
		{
			Pickup pickup = Pickup.Create(ItemType, position, rotation, Scale, false)!;

			pickup.Transform.parent = itemSpawnPoint.transform;
			if (Weight != -1)
				pickup.Weight = Weight;

			pickup.Rigidbody!.isKinematic = !UseGravity;
			pickup.IsLocked = !CanBePickedUp;
			PickupEventsHandler.PickupUsesLeft.Add(pickup.Serial, NumberOfUses);

			SetupFirearm(pickup, AttachmentsCode);
			pickup.Spawn();
		}

		return itemSpawnPoint.gameObject;
	}

	/// <summary>
	/// Sets the attachments of a firearm pickup and fills it with ammo. Does nothing for other items.
	/// </summary>
	/// <param name="attachmentsCode">The attachments code. Random attachments are used if it isn't a valid number, e.g. "-1".</param>
	internal static void SetupFirearm(Pickup pickup, string? attachmentsCode)
	{
		if (pickup is not FirearmPickup firearmPickup)
			return;

		// The attachments have to be set first, because the magazine size depends on them.
		firearmPickup.AttachmentCode = uint.TryParse(attachmentsCode, out uint code)
			? firearmPickup.Base.Template.ValidateAttachmentsCode(code)
			: AttachmentsUtils.GetRandomAttachmentsCode(firearmPickup.Type);

		firearmPickup.Base.OnDistributed();

		// OnDistributed doesn't send the ammo to players who are already on the server, and they would see the firearm without a magazine.
		ushort serial = firearmPickup.Serial;
		if (firearmPickup.Base.Template.TryGetModule(out MagazineModule magazineModule) && MagazineModule.SyncData.TryGetValue(serial, out int syncData))
		{
			magazineModule.SendRpc(writer =>
			{
				writer.WriteUShort(serial);
				writer.WriteInt(syncData);
			});
		}
	}

	public GameObject SpawnOrUpdateIndicator(Room room, GameObject? instance = null)
	{
		PrimitiveObjectToy cube;

		Vector3 position = room.GetAbsolutePosition(Position);
		Quaternion rotation = room.GetAbsoluteRotation(Rotation);

		if (instance == null)
		{
			cube = UnityEngine.Object.Instantiate(PrefabManager.PrimitiveObject);
			cube.NetworkPrimitiveType = PrimitiveToyType.Cube;
			cube.NetworkPrimitiveFlags = PrimitiveFlags.Visible;
			cube.NetworkMaterialColor = new Color(0f, 1f, 0f, 0.9f);
			cube.transform.localScale = Vector3.one * 0.25f;
		}
		else
		{
			cube = instance.GetComponent<PrimitiveObjectToy>();
		}

		cube.transform.SetPositionAndRotation(position, rotation);

		return cube.gameObject;
	}
}
