using DisplayKit.Interfaces;
using UnityEngine;
using UnityEngine.UIElements;

namespace MER.Features.ToolGun.Hud;

/// <summary>
/// A part of the tool gun HUD that changes while it's displayed.
/// </summary>
internal class HudElement
{
	public HudValue<bool> Shown { get; }

	public HudValue<float> Opacity { get; }

	public HudValue<Color> Background { get; }

	public HudElement(IDisplayElement element)
	{
		Shown = new(x => element.Display.Display = x ? DisplayStyle.Flex : DisplayStyle.None);
		Opacity = new(x => element.Display.Opacity = x);
		Background = new(x => element.Background.Color = x);
	}
}
