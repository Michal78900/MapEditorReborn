using DisplayKit.Elements;
using UnityEngine;

namespace MER.Features.ToolGun.Hud;

/// <inheritdoc/>
internal sealed class HudText : HudElement
{
	public HudValue<string> Content { get; }

	public HudValue<Color> Color { get; }

	public HudText(DisplayText text) : base(text)
	{
		Content = new(x => text.Content = x);
		Color = new(x => text.Text.Color = x);
	}
}
