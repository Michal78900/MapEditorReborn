using MEC;
using MER.Features.Objects;
using UnityEngine;

namespace MER.Features.ToolGun;

/// <summary>
/// An object moved by a player. Its position, rotation and scale are saved after it's put down.
/// </summary>
internal sealed class GrabbedObject(MapEditorObject mapEditorObject, Vector3 point, float distance)
{
	public MapEditorObject Object => mapEditorObject;

	public CoroutineHandle Coroutine { get; set; }

	/// <summary>
	/// Gets or sets the distance from the player to the grabbed point of the object.
	/// </summary>
	public float Distance { get; set; } = distance;

	/// <summary>
	/// Gets or sets where the center of the object is from the grabbed point, when the object isn't rotated.
	/// </summary>
	public Vector3 Offset { get; set; } = Quaternion.Inverse(mapEditorObject.transform.rotation) * (mapEditorObject.transform.position - point);

	/// <summary>
	/// Gets or sets the rotation relative to the room, like in <see cref="Serializable.SerializableObject.Rotation"/>.
	/// </summary>
	public Vector3 Rotation { get; set; } = mapEditorObject.Base.Rotation;

	/// <summary>
	/// Gets or sets the new value of <see cref="Serializable.SerializableObject.Scale"/>.
	/// </summary>
	public Vector3 Scale { get; set; } = mapEditorObject.Base.Scale;

	/// <summary>
	/// Gets the scale of the model before it was grabbed. Some objects, like teleports, don't use their saved scale for it.
	/// </summary>
	public Vector3 OriginalModelScale { get; } = mapEditorObject.transform.localScale;
}
