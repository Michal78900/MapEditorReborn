using DisplayKit.Elements;
using DisplayKit.Enums;
using UnityEngine;

namespace MER.Features.ToolGun.Hud;

/// <summary>
/// The name and value of something that the tool gun can change.
/// </summary>
internal sealed class OptionRow
{
	private readonly HudText _name;
	private readonly HudText _value;

	public OptionRow(DisplayElement parent, string name)
	{
		DisplayElement row = ToolGunDisplay.AddRow(parent);

		DisplayText nameText = row.AddText();
		_name = ToolGunDisplay.StyleText(nameText, ToolGunDisplay.TextSize);
		_name.Content.Set(name);
		nameText.Flex.Grow = 1f;

		_value = ToolGunDisplay.StyleText(row.AddText(), ToolGunDisplay.TextSize, FontType.RobotoMonoRegular, align: TextAnchor.MiddleRight, fitsText: true);
	}

	public void Set(string value, bool isSelected)
	{
		Color color = isSelected ? ToolGunUI.BlueColor : ToolGunUI.FaintColor;
		_name.Color.Set(color);
		_value.Color.Set(color);
		_value.Content.Set(value);
	}
}
