using DisplayKit.Elements;
using DisplayKit.Enums;
using UnityEngine;
using UnityEngine.UIElements;
using Position = UnityEngine.UIElements.Position;

namespace MER.Features.ToolGun.Hud;

/// <summary>
/// An arrow around the crosshair that points in the direction of one axis.
/// </summary>
internal sealed class AxisArrow
{
	private const float Start = 14f;
	private const float MaxLength = 60f;
	private const float LabelSize = 20f;

	private readonly HudElement _arrow;
	private readonly HudValue<int> _length;
	private readonly HudValue<int> _angle;
	private readonly HudText _label;
	private readonly HudValue<int> _labelLeft;
	private readonly HudValue<int> _labelTop;

	public AxisArrow(DisplayElement parent, string name, Color color)
	{
		DisplayElement arrow = parent.AddElement();
		arrow.Position.Position = Position.Absolute;
		arrow.Position.Left = 0f;
		arrow.Position.Top = -1f;
		arrow.Size.Height = 2f;
		arrow.Transform.TransformOrigin = new TransformOrigin(0f, 1f);
		_arrow = new HudElement(arrow);
		_length = new(x => arrow.Size.Width = x);
		_angle = new(x => arrow.Transform.Rotate = new Rotate(x));

		// Keeps the crosshair visible.
		DisplayElement line = arrow.AddElement();
		line.Position.Position = Position.Absolute;
		line.Position.Left = Start;
		line.Position.Right = 0f;
		line.Position.Top = 0f;
		line.Position.Bottom = 0f;
		line.Background.Color = color;

		DisplayText label = parent.AddText();
		_label = ToolGunDisplay.StyleText(label, ToolGunDisplay.TextSize, FontType.RobotoBold, color, TextAnchor.MiddleCenter, 0f);
		_label.Content.Set(name);
		label.Position.Position = Position.Absolute;
		label.Size.Width = LabelSize;
		label.Size.Height = LabelSize;
		label.Text.TextShadow = new TextShadow { offset = new Vector2(1f, 1f), blurRadius = 2f, color = Color.black };
		_labelLeft = new(x => label.Position.Left = x);
		_labelTop = new(x => label.Position.Top = x);
	}

	/// <param name="direction">The direction of the axis relative to the camera.</param>
	public void Set(Vector3 direction)
	{
		// The Y axis of the screen points down.
		Vector2 screen = new(direction.x, -direction.y);
		float length = screen.magnitude * MaxLength;

		bool isShown = length > Start;
		_arrow.Shown.Set(isShown);
		_label.Shown.Set(isShown);
		if (!isShown)
			return;

		_length.Set(Mathf.RoundToInt(length));
		_angle.Set(Mathf.RoundToInt(Mathf.Atan2(screen.y, screen.x) * Mathf.Rad2Deg));

		// Axes that point away from the player are dimmer.
		float opacity = direction.z > 0.2f ? 0.65f : 1f;
		_arrow.Opacity.Set(opacity);
		_label.Opacity.Set(opacity);

		Vector2 label = screen.normalized * (length + LabelSize / 2f);
		_labelLeft.Set(Mathf.RoundToInt(label.x - LabelSize / 2f));
		_labelTop.Set(Mathf.RoundToInt(label.y - LabelSize / 2f));
	}
}
