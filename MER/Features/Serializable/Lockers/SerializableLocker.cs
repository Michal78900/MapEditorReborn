using InventorySystem.Items.Pickups;
using MapGeneration.Distributors;
using MEC;
using Mirror;
using MER.Features.Enums;
using MER.Features.Extensions;
using MER.Features.Objects;
using UnityEngine;

using Room = LabApi.Features.Wrappers.Room;
using LabApiLocker = LabApi.Features.Wrappers.Locker;
using LapApiLockerChamber = LabApi.Features.Wrappers.LockerChamber;

namespace MER.Features.Serializable.Lockers;

public class SerializableLocker : SerializableObject
{
	public LockerType LockerType { get; set; } = LockerType.PedestalScp500;

	public List<SerializableLockerLoot> Loot { get; set; } = [];

	public List<SerializableLockerChamber> Chambers { get; set; } = [];

	/// <summary>
	/// How many random chambers get items. 0 fills all of them, -1 loads the default values of this locker type.
	/// </summary>
	public int MinChambersToFill { get; set; } = -1;

	public int MaxChambersToFill { get; set; } = -1;

	public override GameObject? SpawnOrUpdateObject(Room? room = null, GameObject? instance = null)
	{
		Locker locker = instance == null ? UnityEngine.Object.Instantiate(GetPrefab(LockerType)) : instance.GetComponent<Locker>();
		Vector3 position = room.GetAbsolutePosition(Position);
		Quaternion rotation = room.GetAbsoluteRotation(Rotation);
		_prevIndex = Index;

		locker.transform.SetPositionAndRotation(position, rotation);
		locker.transform.localScale = Scale;

		SetupLocker(locker);

		return locker.gameObject;
	}

	/// <summary>
	/// Applies the settings to the locker and spawns it for players.
	/// </summary>
	internal void SetupLocker(Locker locker)
	{
		LabApiLocker labApiLocker = LabApiLocker.Get(locker);
		if (LockerType != _prevType)
			SetDefaultSettings(labApiLocker);

		labApiLocker.ClearLockerLoot();
		foreach (SerializableLockerLoot loot in Loot)
		{
			labApiLocker.AddLockerLoot(loot.TargetItem, loot.RemainingUses, loot.ProbabilityPoints, loot.MinPerChamber, loot.MaxPerChamber);
		}

		// Files saved before these settings existed don't have them.
		if (MinChambersToFill < 0)
			MinChambersToFill = locker.MinChambersToFill;

		if (MaxChambersToFill < 0)
			MaxChambersToFill = locker.MaxChambersToFill;

		// The game fills all chambers if the maximum is lower than the minimum.
		locker.MinChambersToFill = MinChambersToFill;
		locker.MaxChambersToFill = Math.Max(MinChambersToFill, MaxChambersToFill);

		int i = 0;
		labApiLocker.ClearAllChambers();
		foreach (LapApiLockerChamber chamber in labApiLocker.Chambers)
		{
			if (i > Chambers.Count - 1)
				break;

			chamber.AcceptableItems = Chambers[i].AcceptableItems.ToArray();
			chamber.RequiredPermissions = Chambers[i].RequiredPermissions;
			i++;
		}

		if (!locker.TryGetComponent(out LockerItemScale itemScale))
			itemScale = locker.gameObject.AddComponent<LockerItemScale>().Init(locker);

		itemScale.UpdateScale();

		_prevType = LockerType;
		NetworkServer.UnSpawn(locker.gameObject);
		NetworkServer.Spawn(locker.gameObject);

		Timing.CallDelayed(0.25f, () =>
		{
			if (locker == null)
				return;

			foreach (ItemPickupBase itemPickupBase in locker.GetComponentsInChildren<ItemPickupBase>())
			{
				if (itemPickupBase.TryGetComponent(out Rigidbody rigidbody))
					rigidbody.isKinematic = false;
			}

			int i = 0;
			foreach (LapApiLockerChamber chamber in labApiLocker.Chambers)
			{
				if (i > Chambers.Count - 1)
					break;

				chamber.IsOpen = Chambers[i].IsOpen;
				i++;
			}
		});
	}

	private void SetDefaultSettings(LabApiLocker labApiLocker)
	{
		Loot.Clear();
		Chambers.Clear();
		MinChambersToFill = -1;
		MaxChambersToFill = -1;

		foreach (LockerLoot loot in labApiLocker.Loot)
		{
			Loot.Add(new SerializableLockerLoot(loot.TargetItem, loot.RemainingUses, loot.MaxPerChamber, loot.ProbabilityPoints, loot.MinPerChamber));
		}

		foreach (LapApiLockerChamber chamber in labApiLocker.Chambers)
		{
			Chambers.Add(new SerializableLockerChamber(chamber.AcceptableItems, chamber.IsOpen, chamber.RequiredPermissions));
		}
	}

	internal static Locker GetPrefab(LockerType lockerType)
	{
		return lockerType switch
		{
			LockerType.PedestalScp500 => PrefabManager.PedestalScp500,
			LockerType.LargeGun => PrefabManager.LockerLargeGun,
			LockerType.RifleRack => PrefabManager.LockerRifleRack,
			LockerType.Misc => PrefabManager.LockerMisc,
			LockerType.Medkit => PrefabManager.LockerRegularMedkit,
			LockerType.Adrenaline => PrefabManager.LockerAdrenalineMedkit,
			LockerType.PedestalScp018 => PrefabManager.PedestalScp018,
			LockerType.PedestalScp207 => PrefabManager.PedstalScp207,
			LockerType.PedestalScp244 => PrefabManager.PedestalScp244,
			LockerType.PedestalScp268 => PrefabManager.PedestalScp268,
			LockerType.PedestalScp1853 => PrefabManager.PedstalScp1853,
			LockerType.PedestalScp2176 => PrefabManager.PedestalScp2176,
			LockerType.PedestalScpScp1576 => PrefabManager.PedestalScp1576,
			LockerType.PedestalAntiScp207 => PrefabManager.PedestalAntiScp207,
			LockerType.PedestalScp1344 => PrefabManager.PedestalScp1344,
			LockerType.ExperimentalWeapon => PrefabManager.LockerExperimentalWeapon,
			LockerType.PedestalScp1509 => PrefabManager.PedestalScp1509,
			LockerType.Pedestal => PrefabManager.Pedestal,
			LockerType.PedestalRounded => PrefabManager.PedestalRounded,
			_ => throw new InvalidOperationException(),
		};
	}

	public override bool RequiresReloading => true;

	internal LockerType _prevType = LockerType.None;
}
