using MEC;
using MER.Features.Objects;
using UnityEngine;

namespace MER.Features.ToolGun;

/// <summary>
/// An object moved by a player. Its position and rotation are saved after it's put down.
/// </summary>
internal sealed class GrabbedObject(MapEditorObject mapEditorObject, float distance)
{
	public MapEditorObject Object => mapEditorObject;

	public CoroutineHandle Coroutine { get; set; }

	/// <summary>
	/// Gets or sets the distance from the player.
	/// </summary>
	public float Distance { get; set; } = distance;

	/// <summary>
	/// Gets or sets the rotation relative to the room, like in <see cref="Serializable.SerializableObject.Rotation"/>.
	/// </summary>
	public Vector3 Rotation { get; set; } = mapEditorObject.Base.Rotation;
}
