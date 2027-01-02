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
	private const float MinDistance = 0.5f;
	private const float DistanceStep = 0.5f;

	private static readonly Dictionary<Player, GrabbedObject> GrabbedObjects = [];

	public static bool IsGrabbing(Player player) => GrabbedObjects.ContainsKey(player);

	public static bool TryGet(Player player, out GrabbedObject grabbed) => GrabbedObjects.TryGetValue(player, out grabbed);

	/// <summary>
	/// Grabs an object at the point the player is aiming at, or at its center if they're aiming somewhere else.
	/// The player has to have any object selected, otherwise it's put down right away.
	/// </summary>
	public static void Grab(Player player, MapEditorObject mapEditorObject)
	{
		Vector3 point = mapEditorObject.transform.position;
		if (ToolGunHandler.TryGetMapObject(player, out MapEditorObject aimedObject, out _, out float distance) && aimedObject == mapEditorObject)
			point = GetAimedPoint(player, distance);
		else
			distance = Vector3.Distance(player.Camera.position, point);

		GrabbedObject grabbed = new(mapEditorObject, point, distance);
		GrabbedObjects.Add(player, grabbed);
		grabbed.Coroutine = Timing.RunCoroutine(GrabbingCoroutine(player, grabbed));
	}

	/// <summary>
	/// Puts down the grabbed object, even if the player selected another one in the meantime.
	/// </summary>
	/// <returns><see langword="false"/> if the player isn't grabbing anything.</returns>
	public static bool TryPutDown(Player player)
	{
		if (!GrabbedObjects.TryGetValue(player, out GrabbedObject grabbed))
			return false;

		Timing.KillCoroutines(grabbed.Coroutine);
		PutDown(player, grabbed);
		return true;
	}

	/// <summary>
	/// Moves the grabbed object away from the player or closer to them.
	/// </summary>
	/// <param name="player">The player.</param>
	/// <param name="direction">1 to move it away, -1 to move it closer.</param>
	public static void ChangeDistance(Player player, int direction)
	{
		if (TryGet(player, out GrabbedObject grabbed))
			grabbed.Distance = Mathf.Max(grabbed.Distance + direction * DistanceStep, MinDistance);
	}

	private static Vector3 GetAimedPoint(Player player, float distance) => player.Camera.position + (player.Camera.forward * distance);

	/// <summary>
	/// Keeps the grabbed point at the crosshair.
	/// </summary>
	private static void Move(Player player, GrabbedObject grabbed)
	{
		Transform transform = grabbed.Object.transform;
		transform.position = GetAimedPoint(player, grabbed.Distance) + (transform.rotation * grabbed.Offset);
	}

	private static IEnumerator<float> GrabbingCoroutine(Player player, GrabbedObject grabbed)
	{
		MapEditorObject mapEditorObject = grabbed.Object;
		Vector3 previousPosition = mapEditorObject.transform.position;

		while (true)
		{
			yield return Timing.WaitForSeconds(0.1f);

			if (mapEditorObject == null || !ToolGunHandler.TryGetSelectedMapObject(player, out _))
				break;

			Move(player, grabbed);
			Vector3 position = mapEditorObject.transform.position;
			if (position == previousPosition)
				continue;

			previousPosition = position;
			if (mapEditorObject.Base is SerializableDoor _)
			{
				NetworkServer.UnSpawn(mapEditorObject.gameObject);
				NetworkServer.Spawn(mapEditorObject.gameObject);
			}
		}

		PutDown(player, grabbed);
	}

	private static void PutDown(Player player, GrabbedObject grabbed)
	{
		GrabbedObjects.Remove(player);
		MapEditorObject mapEditorObject = grabbed.Object;
		if (mapEditorObject == null)
			return;

		Vector3 oldPosition = mapEditorObject.Base.Position;
		mapEditorObject.Base.Position = mapEditorObject.Room.GetRelativePosition(mapEditorObject.transform.position);
		mapEditorObject.UpdateObjectAndCopies(player, nameof(mapEditorObject.Base.Position), oldPosition, mapEditorObject.Base.Position);
	}
}
