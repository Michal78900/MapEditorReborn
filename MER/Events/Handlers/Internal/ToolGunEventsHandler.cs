using InventorySystem.Items;
using InventorySystem.Items.Pickups;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp914Events;
using LabApi.Events.CustomHandlers;
using LabApi.Features.Wrappers;
using MEC;
using MER.Features.Extensions;
using MER.Features.ToolGun;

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
		ToolGunDisplay.Clear();
		_toolGunCoroutine = Timing.RunCoroutine(ToolGunGUI());
	}

	private static IEnumerator<float> ToolGunGUI()
	{
		while (true)
		{
			yield return Timing.WaitForSeconds(0.1f);

			foreach (Player player in Player.List)
			{
				if (player.IsHost)
					continue;

				string? objectPanel;
				string? toolPanel;
				try
				{
					objectPanel = ToolGunUI.GetObjectPanel(player);
					toolPanel = ToolGunUI.GetToolPanel(player);
				}
				catch (Exception e)
				{
					Logger.Error(e);
					objectPanel = null;
					toolPanel = "<color=red>ERROR: Check server console</color>";
				}

				ToolGunDisplay display;
				if (objectPanel == null && toolPanel == null)
				{
					// Don't create a canvas for players that never used the tool gun.
					if (!ToolGunDisplay.TryGet(player, out display))
						continue;
				}
				else
				{
					display = ToolGunDisplay.Get(player);
				}

				try
				{
					display.Update(objectPanel, toolPanel);
				}
				catch (Exception e)
				{
					Logger.Error(e);
				}
			}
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
		toolGun.SelectedObjectToSpawn--;
	}

	public override void OnPlayerDroppingItem(PlayerDroppingItemEventArgs ev)
	{
		if (!ev.Item.IsToolGun(out ToolGunItem toolGun))
			return;

		ev.IsAllowed = false;
		toolGun.SelectedObjectToSpawn++;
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
