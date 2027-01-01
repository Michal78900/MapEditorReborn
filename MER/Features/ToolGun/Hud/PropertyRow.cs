using System.Reflection;
using DisplayKit.Elements;
using UnityEngine;

namespace MER.Features.ToolGun.Hud;

/// <summary>
/// The name and value of one property of the selected object.
/// </summary>
internal sealed class PropertyRow
{
	public HudElement Row { get; }

	private readonly HudText _name;
	private readonly HudElement _swatch;
	private readonly HudText _value;

	public PropertyRow(DisplayElement parent)
	{
		DisplayElement row = ToolGunDisplay.AddRow(parent);
		Row = new HudElement(row);

		DisplayText name = row.AddText();
		_name = ToolGunDisplay.StyleText(name, ToolGunDisplay.TextSize, color: ToolGunUI.FaintColor);
		name.Flex.Shrink = 0f;
		name.Spacing.MarginRight = 12f;

		DisplayText value = row.AddText();
		_value = ToolGunDisplay.StyleText(value, ToolGunDisplay.TextSize, align: TextAnchor.MiddleRight);
		value.Flex.Grow = 1f;
		value.Flex.Basis = 0f;

		DisplayElement swatch = row.AddElement();
		swatch.Size.Width = 12f;
		swatch.Size.Height = 12f;
		swatch.Border.Radius = 2f;
		swatch.Spacing.MarginLeft = 6f;
		_swatch = new HudElement(swatch);
	}

	public void Set(PropertyInfo property, object? value)
	{
		_name.Content.Set(property.Name);
		_value.Content.Set(ToolGunUI.GetValue(property, value, out Color textColor, out Color? swatch));
		_value.Color.Set(textColor);
		_swatch.Shown.Set(swatch != null);
		if (swatch != null)
			_swatch.Background.Set(swatch.Value);

		Row.Shown.Set(true);
	}
}
