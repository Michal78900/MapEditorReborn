using InventorySystem.Items;
using InventorySystem.Items.Armor;
using InventorySystem.Items.Firearms.Attachments;
using InventorySystem.Items.Firearms.Modules;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.CustomHandlers;
using LabApi.Features.Wrappers;
using MER.Features.Objects;
using FirearmPickup = LabApi.Features.Wrappers.FirearmPickup;

namespace MER.Events.Handlers.Internal;

public class PickupEventsHandler : CustomEventsHandler
{
	internal static readonly Dictionary<ushort, SchematicObject> ButtonPickups = [];
	internal static readonly Dictionary<ushort, int> PickupUsesLeft = [];

	public override void OnPlayerSearchingPickup(PlayerSearchingPickupEventArgs ev)
	{
		if (!ButtonPickups.TryGetValue(ev.Pickup.Serial, out SchematicObject schematic))
			return;

		ev.IsAllowed = false;
		Schematic.OnButtonInteracted(new(ev.Pickup, ev.Player, schematic));
	}

	public override void OnPlayerPickingUpItem(PlayerPickingUpItemEventArgs ev)
	{
		if (!TryUsePickup(ev.Pickup))
			return;

		ev.IsAllowed = false;

		Item item = ev.Player.AddItem(ev.Pickup.Type, ItemAddReason.PickedUp)!;
		if (ev.Pickup is not FirearmPickup firearmPickup || item is not FirearmItem firearmItem)
			return;

		firearmItem.Base.ApplyAttachmentsCode(firearmPickup.AttachmentCode, false);
		if (firearmItem.Base.TryGetModule(out MagazineModule magazineModule))
		{
			magazineModule.MagazineInserted = true;
			magazineModule.AmmoStored = magazineModule.AmmoMax;
			magazineModule.ServerResyncData();
		}
		else if (firearmItem.Base.TryGetModule(out CylinderAmmoModule cylinderAmmoModule))
		{
			cylinderAmmoModule.ServerModifyAmmo(cylinderAmmoModule.AmmoMax);
			cylinderAmmoModule.ServerResync();
		}
	}

	public override void OnPlayerPickingUpAmmo(PlayerPickingUpAmmoEventArgs ev)
	{
		if (!TryUsePickup(ev.Pickup))
			return;

		ev.IsAllowed = false;
		ev.Player.AddAmmo(ev.AmmoType, ev.AmmoAmount);
	}

	public override void OnPlayerPickingUpArmor(PlayerPickingUpArmorEventArgs ev)
	{
		if (!TryUsePickup(ev.BodyArmorPickup))
			return;

		ev.IsAllowed = false;

		// The same steps as in the game: the new armor replaces the one the player is wearing.
		if (ev.Player.Inventory.TryGetBodyArmor(out BodyArmor currentArmor))
			ev.Player.DropItem(currentArmor);

		ev.Player.AddItem(ev.BodyArmorPickup.Type, ItemAddReason.PickedUp);
		BodyArmorUtils.SetPlayerDirty(ev.Player.ReferenceHub);
	}

	/// <summary>
	/// Takes one use from the pickup.
	/// </summary>
	/// <returns><see langword="true"/> if the pickup has uses left and must stay, so the player gets a copy of it. <see langword="false"/> if the game should pick it up normally.</returns>
	private static bool TryUsePickup(Pickup pickup)
	{
		if (!PickupUsesLeft.ContainsKey(pickup.Serial))
			return false;

		if (--PickupUsesLeft[pickup.Serial] == 0)
		{
			PickupUsesLeft.Remove(pickup.Serial);
			return false;
		}

		pickup.IsInUse = false;
		return true;
	}
}
