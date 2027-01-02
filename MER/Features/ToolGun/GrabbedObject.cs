using MEC;
using MER.Features.Objects;
using UnityEngine;

namespace MER.Features.ToolGun;

/// <summary>
/// An object moved by a player. Its position is saved after it's put down.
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
	/// Gets where the center of the object is from the grabbed point, when the object isn't rotated.
	/// </summary>
	public Vector3 Offset { get; } = Quaternion.Inverse(mapEditorObject.transform.rotation) * (mapEditorObject.transform.position - point);
}
