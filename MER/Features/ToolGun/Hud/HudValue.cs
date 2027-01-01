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
