using CommandSystem;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using MER.Features.Extensions;
using MER.Features.Objects;
using MER.Features.Serializable;
using MER.Features.ToolGun;
using UnityEngine;

namespace MER.Commands.Modifying.Position.SubCommands;

/// <summary>
/// Grabs a specific <see cref="MapEditorObject"/>.
/// </summary>
public class Grab : ICommand
{
	public string Command => "grab";

	public string[] Aliases => [];

	public string Description => "Grabs an object.";

	public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
	{
		if (!sender.HasAnyPermission($"mpr.position"))
		{
			response = $"You don't have permission to execute this command. Required permission: mpr.position";
			return false;
		}

		Player? player = Player.Get(sender);
		if (player is null)
		{
			response = "This command can't be run from the server console.";
			return false;
		}

		if (!ToolGunHandler.TryGetSelectedMapObject(player, out MapEditorObject mapEditorObject))
		{
			response = "You need to select an object first!";
			return false;
		}

		if (GrabbingPlayers.ContainsKey(player))
		{
			Timing.KillCoroutines(GrabbingPlayers[player].Coroutine);
			GrabbingPlayers.Remove(player);

			Vector3 oldPosition = mapEditorObject.Base.Position;
			mapEditorObject.Base.Position = mapEditorObject.Room.GetRelativePosition(mapEditorObject.transform.position);
			mapEditorObject.UpdateObjectAndCopies(player, nameof(mapEditorObject.Base.Position), oldPosition, mapEditorObject.Base.Position);

			response = "Ungrabbed";
			return true;
		}

		GrabbingPlayers.Add(player, (Timing.RunCoroutine(GrabbingCoroutine(player, mapEditorObject)), mapEditorObject));

		response = "Grabbed";
		return true;
	}

	private IEnumerator<float> GrabbingCoroutine(Player player, MapEditorObject mapEditorObject)
	{
		Vector3 position = player.Camera.position;
		float multiplier = Vector3.Distance(position, mapEditorObject.transform.position);
		Vector3 prevPos = position + (player.Camera.forward * multiplier);

		while (true)
		{
			yield return Timing.WaitForSeconds(0.1f);

			if (mapEditorObject == null || !ToolGunHandler.TryGetSelectedMapObject(player, out _))
				break;

			Vector3 newPos = mapEditorObject.transform.position = player.Camera.position + (player.Camera.forward * multiplier);

			if (prevPos == newPos)
				continue;

			prevPos = newPos;
			mapEditorObject.transform.position = prevPos;
			if (mapEditorObject.Base is SerializableDoor _)
			{
				NetworkServer.UnSpawn(mapEditorObject.gameObject);
				NetworkServer.Spawn(mapEditorObject.gameObject);
			}
		}

		GrabbingPlayers.Remove(player);
		if (mapEditorObject != null)
		{
			Vector3 oldPosition = mapEditorObject.Base.Position;
			mapEditorObject.Base.Position = mapEditorObject.Room.GetRelativePosition(mapEditorObject.transform.position);
			mapEditorObject.UpdateObjectAndCopies(player, nameof(mapEditorObject.Base.Position), oldPosition, mapEditorObject.Base.Position);
		}
	}

	internal static bool IsGrabbing(Player player, MapEditorObject mapEditorObject) => GrabbingPlayers.TryGetValue(player, out (CoroutineHandle Coroutine, MapEditorObject Object) grabbed) && grabbed.Object == mapEditorObject;

	/// <summary>
	/// Players who are grabbing an object, with the coroutine that moves it.
	/// </summary>
	private static readonly Dictionary<Player, (CoroutineHandle Coroutine, MapEditorObject Object)> GrabbingPlayers = [];
}
