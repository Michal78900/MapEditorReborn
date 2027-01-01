using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using MER.Events.Handlers;
using MER.Features.Extensions;
using MER.Features.Objects;
using MER.Features.Serializable;
using MER.Features.ToolGun.Hud;
using UnityEngine;

namespace MER.Features.ToolGun;

/// <summary>
/// Moves objects with the view of the players who grabbed them.
/// </summary>
internal static class ObjectGrabber
{
	private const float MinDistance = 0.5f;
	private const float DistanceStep = 0.5f;
	private const float RotationStep = 15f;
	private const float ScaleStep = 1.1f;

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
	/// Checks if an option can be changed for the grabbed object or, if there is none, for the selected one.
	/// </summary>
	public static bool HasOption(Player player, GrabOption option)
	{
		bool isGrabbing = TryGet(player, out GrabbedObject grabbed);
		if (option == GrabOption.Distance)
			return isGrabbing;

		MapEditorObject? mapEditorObject = isGrabbing ? grabbed.Object : ToolGunHandler.TryGetSelectedMapObject(player, out MapEditorObject selected) ? selected : null;
		if (mapEditorObject == null)
			return false;

		ObjectLayout layout = ToolGunUI.GetLayout(mapEditorObject.Base.GetType());
		return option == GrabOption.Scale ? layout.HasScale : layout.HasRotation;
	}

	/// <summary>
	/// Changes the grabbed object or, if there is none, the selected one.
	/// </summary>
	/// <param name="player">The player.</param>
	/// <param name="option">What to change.</param>
	/// <param name="direction">1 to increase, -1 to decrease.</param>
	public static void ChangeOption(Player player, GrabOption option, int direction)
	{
		if (!HasOption(player, option))
			return;

		bool isGrabbing = TryGet(player, out GrabbedObject grabbed);
		if (option == GrabOption.Distance)
		{
			grabbed.Distance = Mathf.Max(grabbed.Distance + direction * DistanceStep, MinDistance);
			return;
		}

		float scale = direction > 0 ? ScaleStep : 1f / ScaleStep;
		if (isGrabbing)
		{
			if (option == GrabOption.Scale)
			{
				grabbed.Scale *= scale;
				grabbed.Offset *= scale;
				grabbed.Object.transform.localScale *= scale;
				Move(player, grabbed);
				return;
			}

			grabbed.Rotation = Rotate(grabbed.Rotation, option, direction);
			grabbed.Object.transform.rotation = grabbed.Object.Room.GetAbsoluteRotation(grabbed.Rotation);
			Move(player, grabbed);
			return;
		}

		MapEditorObject selected = ToolGunHandler.PlayerSelectedObjectDict[player];
		if (option == GrabOption.Scale)
		{
			Vector3 oldScale = selected.Base.Scale;
			selected.Base.Scale *= scale;
			selected.UpdateObjectAndCopies(player, nameof(selected.Base.Scale), oldScale, selected.Base.Scale);
			return;
		}

		Vector3 oldRotation = selected.Base.Rotation;
		selected.Base.Rotation = Rotate(oldRotation, option, direction);
		selected.UpdateObjectAndCopies(player, nameof(selected.Base.Rotation), oldRotation, selected.Base.Rotation);
	}

	private static Vector3 Rotate(Vector3 rotation, GrabOption option, int direction) => option switch
	{
		GrabOption.RotateX => RoomRotation.AroundX(rotation, direction * RotationStep),
		GrabOption.RotateZ => RoomRotation.AroundZ(rotation, direction * RotationStep),
		_ => RoomRotation.AroundY(rotation, direction * RotationStep),
	};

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
		Vector3 previousRotation = grabbed.Rotation;
		Vector3 previousScale = grabbed.Scale;

		while (true)
		{
			yield return Timing.WaitForSeconds(0.1f);

			if (mapEditorObject == null || !ToolGunHandler.TryGetSelectedMapObject(player, out _))
				break;

			Move(player, grabbed);
			Vector3 position = mapEditorObject.transform.position;
			if (position == previousPosition && grabbed.Rotation == previousRotation && grabbed.Scale == previousScale)
				continue;

			previousPosition = position;
			previousRotation = grabbed.Rotation;
			previousScale = grabbed.Scale;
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
		Vector3 oldRotation = mapEditorObject.Base.Rotation;
		Vector3 oldScale = mapEditorObject.Base.Scale;
		mapEditorObject.Base.Position = mapEditorObject.Room.GetRelativePosition(mapEditorObject.transform.position);
		mapEditorObject.Base.Rotation = grabbed.Rotation;
		mapEditorObject.Base.Scale = grabbed.Scale;
		mapEditorObject.transform.localScale = grabbed.OriginalModelScale;
		mapEditorObject.UpdateObjectAndCopies(player, nameof(mapEditorObject.Base.Position), oldPosition, mapEditorObject.Base.Position);

		if (grabbed.Rotation != oldRotation)
			MapObject.OnEdited(new(mapEditorObject, player, nameof(mapEditorObject.Base.Rotation), oldRotation, grabbed.Rotation));

		if (grabbed.Scale != oldScale)
			MapObject.OnEdited(new(mapEditorObject, player, nameof(mapEditorObject.Base.Scale), oldScale, grabbed.Scale));
	}
}
