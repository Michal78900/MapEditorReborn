using LabApi.Features.Wrappers;
using MER.Features.Objects;
using MER.Features.ToolGun.Hud;
using UnityEngine;

namespace MER.Features.ToolGun;

/// <summary>
/// Changes selected objects in the EDIT mode of the tool gun.
/// </summary>
internal static class ObjectEditor
{
	private const float RotationStep = 15f;
	private const float ScaleStep = 1.1f;

	/// <summary>
	/// Checks if objects of this type have the value that the option changes.
	/// </summary>
	public static bool CanChange(MapEditorObject mapEditorObject, EditOption option)
	{
		ObjectLayout layout = ToolGunUI.GetLayout(mapEditorObject.Base.GetType());
		return option switch
		{
			EditOption.Move => layout.HasPosition,
			EditOption.Scale => layout.HasScale,
			_ => layout.HasRotation,
		};
	}

	/// <summary>
	/// Changes the selected object or the distance to the grabbed one.
	/// </summary>
	/// <param name="player">The player.</param>
	/// <param name="option">What to change.</param>
	/// <param name="direction">1 to increase, -1 to decrease.</param>
	public static void Change(Player player, EditOption option, int direction)
	{
		if (option == EditOption.Move)
		{
			ObjectGrabber.ChangeDistance(player, direction);
			return;
		}

		if (!ToolGunHandler.TryGetSelectedMapObject(player, out MapEditorObject selected) || !CanChange(selected, option))
			return;

		if (option == EditOption.Scale)
		{
			Vector3 oldScale = selected.Base.Scale;
			selected.Base.Scale *= direction > 0 ? ScaleStep : 1f / ScaleStep;
			selected.UpdateObjectAndCopies(player, nameof(selected.Base.Scale), oldScale, selected.Base.Scale);
			return;
		}

		Vector3 oldRotation = selected.Base.Rotation;
		selected.Base.Rotation = Rotate(oldRotation, option, direction * RotationStep);
		selected.UpdateObjectAndCopies(player, nameof(selected.Base.Rotation), oldRotation, selected.Base.Rotation);
	}

	private static Vector3 Rotate(Vector3 rotation, EditOption option, float angle) => option switch
	{
		EditOption.RotateX => RoomRotation.AroundX(rotation, angle),
		EditOption.RotateZ => RoomRotation.AroundZ(rotation, angle),
		_ => RoomRotation.AroundY(rotation, angle),
	};
}
