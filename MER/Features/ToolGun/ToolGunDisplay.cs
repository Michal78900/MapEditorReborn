using DisplayKit.Elements;
using DisplayKit.Enums;
using LabApi.Features.Wrappers;
using Mirror;
using UnityEngine;
using UnityEngine.UIElements;
using Position = UnityEngine.UIElements.Position;

namespace MER.Features.ToolGun;

/// <summary>
/// Per-player DisplayKit canvas that renders the tool gun HUD.
/// </summary>
public class ToolGunDisplay
{
	private static readonly Dictionary<Player, ToolGunDisplay> Displays = [];

	private const float FontSize = 16f;

	public DisplayCanvas Canvas { get; }

	private readonly ReferenceHub _hub;
	private readonly DisplayElement _objectPanel;
	private readonly DisplayText _objectText;
	private readonly DisplayElement _toolRow;
	private readonly DisplayText _toolText;

	private string? _lastObject;
	private string? _lastTool;
	private bool _objectShown;
	private bool _toolShown;
	private bool _constructed;

	private ToolGunDisplay(Player player)
	{
		_hub = player.ReferenceHub;

		// Keep the default Visible visibility: DisplayKit shows the canvas by itself once the client finishes constructing it.
		// Show/Hide called before that are silently dropped. Sections are hidden through Display instead.
		Canvas = DisplayCanvas.Create();

		// The canvas root has no size by default, so with only absolutely positioned children it is 0 px tall
		// and bottom-anchored elements end up above the screen. Stretch it over the whole screen.
		Canvas.Position.Position = Position.Absolute;
		Canvas.Position.Top = 0f;
		Canvas.Position.Bottom = 0f;
		Canvas.Position.Left = 0f;
		Canvas.Position.Right = 0f;

		// Selected object panel (left side).
		_objectPanel = Canvas.AddElement();
		_objectPanel.Position.Position = Position.Absolute;
		_objectPanel.Position.Left = Length.Percent(1.5f);
		_objectPanel.Position.Top = Length.Percent(25f);
		_objectPanel.Size.MaxWidth = Length.Percent(40f);
		_objectPanel.Background.Color = new Color(0f, 0f, 0f, 0.5f);
		_objectPanel.Border.Radius = 6f;
		_objectPanel.Spacing.PaddingTop = 6f;
		_objectPanel.Spacing.PaddingBottom = 6f;
		_objectPanel.Spacing.PaddingLeft = 10f;
		_objectPanel.Spacing.PaddingRight = 10f;
		_objectPanel.Display.Display = DisplayStyle.None;

		_objectText = _objectPanel.AddText();
		StyleText(_objectText, TextAnchor.UpperLeft);

		// Tool gun mode / position / room (bottom center).
		_toolRow = Canvas.AddElement();
		_toolRow.Position.Position = Position.Absolute;
		_toolRow.Position.Left = 0f;
		_toolRow.Position.Right = 0f;
		_toolRow.Position.Bottom = Length.Percent(12f);
		_toolRow.Align.AlignItems = Align.Center;
		_toolRow.Align.JustifyContent = Justify.Center;
		_toolRow.Display.Display = DisplayStyle.None;

		_toolText = _toolRow.AddText();
		StyleText(_toolText, TextAnchor.LowerCenter);

		Canvas.OnPlayerCanvasConstructed += OnConstructed;
		Canvas.Spawn(_hub);
		Logger.Debug($"Tool gun canvas spawned for {player.Nickname}.");
	}

	private void OnConstructed(NetworkConnectionToClient connection)
	{
		if (connection.connectionId != _hub.connectionToClient.connectionId)
			return;

		_constructed = true;
		Logger.Debug($"Tool gun canvas constructed for {_hub.nicknameSync.MyNick}.");
	}

	private static void StyleText(DisplayText text, TextAnchor anchor)
	{
		text.Text.Font = FontType.LiberationSans;
		text.Text.FontSize = FontSize;
		text.Text.Color = Color.white;
		text.Text.Align = anchor;
		text.Text.OutlineWidth = 0.15f;
		text.Text.OutlineColor = Color.black;
	}

	/// <summary>
	/// Updates the HUD sections. A <see langword="null"/> or empty value hides the section.
	/// Only values that actually changed are sent to the client.
	/// </summary>
	public void Update(string? objectContent, string? toolContent)
	{
		// Changes made while the client is still constructing the canvas are never sent to it,
		// so wait until construction finishes. Until then the client state matches the initial caches.
		if (!_constructed)
			return;

		UpdateSection(_objectPanel, _objectText, objectContent, ref _lastObject, ref _objectShown);
		UpdateSection(_toolRow, _toolText, toolContent, ref _lastTool, ref _toolShown);
	}

	private static void UpdateSection(DisplayElement container, DisplayText text, string? content, ref string? last, ref bool shown)
	{
		bool show = !string.IsNullOrEmpty(content);
		if (show && content != last)
		{
			text.Content = content!;
			last = content;
		}

		if (show == shown)
			return;

		container.Display.Display = show ? DisplayStyle.Flex : DisplayStyle.None;
		shown = show;
	}

	public static bool TryGet(Player player, out ToolGunDisplay display) => Displays.TryGetValue(player, out display);

	public static ToolGunDisplay Get(Player player)
	{
		if (!Displays.TryGetValue(player, out ToolGunDisplay display))
		{
			display = new ToolGunDisplay(player);
			Displays.Add(player, display);
		}

		return display;
	}

	public static void Remove(Player player)
	{
		if (!Displays.TryGetValue(player, out ToolGunDisplay display))
			return;

		Displays.Remove(player);
		display.Destroy();
	}

	public static void Clear()
	{
		foreach (ToolGunDisplay display in Displays.Values)
			display.Destroy();

		Displays.Clear();
	}

	private void Destroy()
	{
		try
		{
			Canvas.Destroy();
		}
		catch (Exception e)
		{
			Logger.Debug($"Failed to destroy tool gun canvas: {e.Message}");
		}
	}
}
