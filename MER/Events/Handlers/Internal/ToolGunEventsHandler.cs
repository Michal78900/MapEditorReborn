using InventorySystem.Items;
using InventorySystem.Items.Pickups;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp914Events;
using LabApi.Events.CustomHandlers;
using LabApi.Features.Wrappers;
using MEC;
using MER.Features.Extensions;
using MER.Features.ToolGun;
using MER.Features.ToolGun.Hud;

namespace MER.Events.Handlers.Internal;

public class ToolGunEventsHandler : CustomEventsHandler
{
	private static CoroutineHandle _toolGunCoroutine;

	public override void OnServerWaitingForPlayers()
	{
		Timing.KillCoroutines(_toolGunCoroutine);
		ToolGunDisplay.Clear();
	}

	public override void OnServerRoundStarted()
	{
		Timing.KillCoroutines(_toolGunCoroutine);
		_toolGunCoroutine = Timing.RunCoroutine(ToolGunGUI());
	}

	private static IEnumerator<float> ToolGunGUI()
	{
		while (true)
		{
			yield return Timing.WaitForOneFrame;

			ToolGunDisplay.UpdateAll();
		}
	}

	public override void OnPlayerLeft(PlayerLeftEventArgs ev)
	{
		ToolGunHandler.PlayerSelectedObjectDict.Remove(ev.Player);
		ToolGunHandler.RecentObjectIds.Remove(ev.Player);
		ToolGunDisplay.Remove(ev.Player);
	}

	public override void OnPlayerDryFiringWeapon(PlayerDryFiringWeaponEventArgs ev)
	{
		if (!ev.Weapon.IsToolGun(out ToolGunItem toolGun))
			return;

		ev.IsAllowed = false;
		toolGun.Shot(ev.Player);
	}

	public override void OnPlayerReloadingWeapon(PlayerReloadingWeaponEventArgs ev)
	{
		if (!ev.Weapon.IsToolGun(out ToolGunItem toolGun))
			return;

		ev.IsAllowed = false;
		toolGun.Scroll(-1);
	}

	public override void OnPlayerUnloadingWeapon(PlayerUnloadingWeaponEventArgs ev)
	{
		if (ev.Weapon.IsToolGun(out _))
			ev.IsAllowed = false;
	}

	public override void OnPlayerDroppingItem(PlayerDroppingItemEventArgs ev)
	{
		if (!ev.Item.IsToolGun(out ToolGunItem toolGun))
			return;

		ev.IsAllowed = false;
		toolGun.Scroll(1);
	}

	public override void OnPlayerInspectingItem(PlayerInspectingItemEventArgs ev)
	{
		if (!ev.Item.IsToolGun(out ToolGunItem toolGun))
			return;

		ev.IsAllowed = false;
		if (toolGun.CreateMode)
			toolGun.ToggleSchematicList();
		else if (toolGun.EditMode)
			toolGun.ChooseNextEditOption();
	}

	// Aiming and turning the flashlight on are the two ways to leave the EDIT mode.
	public override void OnPlayerAimedWeapon(PlayerAimedWeaponEventArgs ev)
	{
		if (ev.Aiming && ev.FirearmItem.IsToolGun(out ToolGunItem toolGun))
			toolGun.ResetEditOption();
	}

	public override void OnPlayerToggledWeaponFlashlight(PlayerToggledWeaponFlashlightEventArgs ev)
	{
		if (ev.NewState && ev.FirearmItem.IsToolGun(out ToolGunItem toolGun))
			toolGun.ResetEditOption();
	}

	/// <summary>
	/// Called when an item leaves the inventory for any reason. Death or disarming drops items without calling <see cref="OnPlayerDroppingItem"/>.
	/// </summary>
	internal static void OnItemRemoved(ReferenceHub _, ItemBase item, ItemPickupBase? pickup)
	{
		// Anyone could pick it up and use it, even without permissions.
		if (ToolGunItem.ItemDictionary.Remove(item.ItemSerial) && pickup != null)
			pickup.DestroySelf();
	}

	public override void OnScp914ProcessingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
	{
		if (ev.Item.IsToolGun(out _))
			ev.IsAllowed = false;
	}
}
