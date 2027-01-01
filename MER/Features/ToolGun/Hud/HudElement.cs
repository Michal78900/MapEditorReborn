using DisplayKit.Elements;
using DisplayKit.Interfaces;
using UnityEngine;
using UnityEngine.UIElements;

namespace MER.Features.ToolGun.Hud;

/// <summary>
/// Sends a value to the player only when it changed. DisplayKit sends everything that is set, even the same value.
/// </summary>
internal sealed class HudValue<T>(Action<T> send)
{
	private bool _isSent;
	private T _value = default!;

	public void Set(T value)
	{
		if (_isSent && EqualityComparer<T>.Default.Equals(_value, value))
			return;

		send(value);
		_value = value;
		_isSent = true;
	}
}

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
