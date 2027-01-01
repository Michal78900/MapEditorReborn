using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using MER.Features.Extensions;
using MER.Features.Objects;
using MER.Features.Serializable;
using UnityEngine;

namespace MER.Features.ToolGun;

/// <summary>
/// Moves objects with the view of the players who grabbed them.
/// </summary>
internal static class ObjectGrabber
{
	/// <summary>
	/// Players who are grabbing an object, with the coroutine that moves it.
	/// </summary>
	private static readonly Dictionary<Player, (CoroutineHandle Coroutine, MapEditorObject Object)> GrabbingPlayers = [];

	public static bool IsGrabbing(Player player) => GrabbingPlayers.ContainsKey(player);

	public static bool IsGrabbing(Player player, MapEditorObject mapEditorObject) => GrabbingPlayers.TryGetValue(player, out (CoroutineHandle Coroutine, MapEditorObject Object) grabbed) && grabbed.Object == mapEditorObject;

	/// <summary>
	/// Grabs an object. The player has to have any object selected, otherwise it's put down right away.
	/// </summary>
	public static void Grab(Player player, MapEditorObject mapEditorObject) => GrabbingPlayers.Add(player, (Timing.RunCoroutine(GrabbingCoroutine(player, mapEditorObject)), mapEditorObject));

	/// <summary>
	/// Puts down the grabbed object, even if the player selected another one in the meantime.
	/// </summary>
	/// <returns><see langword="false"/> if the player isn't grabbing anything.</returns>
	public static bool TryPutDown(Player player)
	{
		if (!GrabbingPlayers.TryGetValue(player, out (CoroutineHandle Coroutine, MapEditorObject Object) grabbed))
			return false;

		Timing.KillCoroutines(grabbed.Coroutine);
		PutDown(player, grabbed.Object);
		return true;
	}

	private static IEnumerator<float> GrabbingCoroutine(Player player, MapEditorObject mapEditorObject)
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

		PutDown(player, mapEditorObject);
	}

	private static void PutDown(Player player, MapEditorObject? mapEditorObject)
	{
		GrabbingPlayers.Remove(player);
		if (mapEditorObject == null)
			return;

		Vector3 oldPosition = mapEditorObject.Base.Position;
		mapEditorObject.Base.Position = mapEditorObject.Room.GetRelativePosition(mapEditorObject.transform.position);
		mapEditorObject.UpdateObjectAndCopies(player, nameof(mapEditorObject.Base.Position), oldPosition, mapEditorObject.Base.Position);
	}
}
