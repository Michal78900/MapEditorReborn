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

	private static readonly Color PanelBackground = new(0f, 0f, 0f, 0.5f);

	public DisplayCanvas Canvas { get; }

	private readonly ReferenceHub _hub;
	private readonly Section _object;
	private readonly ElementVisibility _toolColumn;
	private readonly Section _toolMode;
	private readonly ElementVisibility _carouselRow;
	private readonly TextCell _carouselPrevious;
	private readonly TextCell _carouselCurrent;
	private readonly TextCell _carouselNext;
	private readonly Section _toolInfo;
	private readonly Section _maps;
	private readonly Section _controls;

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
		DisplayElement objectPanel = CreatePanel();
		objectPanel.Position.Left = Length.Percent(1.5f);
		objectPanel.Position.Top = Length.Percent(25f);
		objectPanel.Size.MaxWidth = Length.Percent(40f);
		_object = new Section(objectPanel, TextAnchor.UpperLeft, 16f);

		// Tool gun mode / type carousel / aim / position / room (bottom center column).
		DisplayElement toolColumn = Canvas.AddElement();
		toolColumn.Position.Position = Position.Absolute;
		toolColumn.Position.Left = 0f;
		toolColumn.Position.Right = 0f;
		toolColumn.Position.Bottom = Length.Percent(3f);
		toolColumn.Flex.Direction = FlexDirection.Column;
		toolColumn.Align.AlignItems = Align.Center;
		_toolColumn = new ElementVisibility(toolColumn);

		_toolMode = new Section(toolColumn.AddElement(), TextAnchor.LowerCenter, 16f);

		// The left and right cells share the same basis and grow factor, so they always get equal widths
		// and the current type stays exactly centered regardless of the neighbour name lengths.
		DisplayElement carouselRow = toolColumn.AddElement();
		carouselRow.Flex.Direction = FlexDirection.Row;
		carouselRow.Size.Width = Length.Percent(50f);
		carouselRow.Align.AlignItems = Align.Center;
		_carouselRow = new ElementVisibility(carouselRow);

		_carouselPrevious = new TextCell(carouselRow.AddText(), TextAnchor.MiddleRight, 16f);
		_carouselPrevious.Element.Flex.Grow = 1f;
		_carouselPrevious.Element.Flex.Basis = 0f;

		_carouselCurrent = new TextCell(carouselRow.AddText(), TextAnchor.MiddleCenter, 16f);
		_carouselCurrent.Element.Flex.Shrink = 0f;
		_carouselCurrent.Element.Spacing.MarginLeft = 16f;
		_carouselCurrent.Element.Spacing.MarginRight = 16f;

		_carouselNext = new TextCell(carouselRow.AddText(), TextAnchor.MiddleLeft, 16f);
		_carouselNext.Element.Flex.Grow = 1f;
		_carouselNext.Element.Flex.Basis = 0f;

		_toolInfo = new Section(toolColumn.AddElement(), TextAnchor.UpperCenter, 16f);

		// Loaded maps (top right).
		DisplayElement mapsPanel = CreatePanel();
		mapsPanel.Position.Right = Length.Percent(1.5f);
		mapsPanel.Position.Top = Length.Percent(3f);
		mapsPanel.Size.MaxWidth = Length.Percent(30f);
		_maps = new Section(mapsPanel, TextAnchor.UpperRight, 14f);

		// Controls cheat sheet (bottom right).
		DisplayElement controls = Canvas.AddElement();
		controls.Position.Position = Position.Absolute;
		controls.Position.Right = Length.Percent(1.5f);
		controls.Position.Bottom = Length.Percent(3f);
		controls.Display.Opacity = 0.7f;
		_controls = new Section(controls, TextAnchor.LowerRight, 13f);

		Canvas.OnPlayerCanvasConstructed += OnConstructed;
		Canvas.Spawn(_hub);
		Logger.Debug($"Tool gun canvas spawned for {player.Nickname}.");
	}

	private DisplayElement CreatePanel()
	{
		DisplayElement panel = Canvas.AddElement();
		panel.Position.Position = Position.Absolute;
		panel.Background.Color = PanelBackground;
		panel.Border.Radius = 6f;
		panel.Spacing.PaddingTop = 6f;
		panel.Spacing.PaddingBottom = 6f;
		panel.Spacing.PaddingLeft = 10f;
		panel.Spacing.PaddingRight = 10f;
		return panel;
	}

	private void OnConstructed(NetworkConnectionToClient connection)
	{
		if (connection.connectionId != _hub.connectionToClient.connectionId)
			return;

		_constructed = true;
		Logger.Debug($"Tool gun canvas constructed for {_hub.nicknameSync.MyNick}.");
	}

	/// <summary>
	/// Updates every HUD section. A <see langword="null"/> or empty value hides the section.
	/// Only values that actually changed are sent to the client.
	/// </summary>
	public void Update(HudContent content)
	{
		// Changes made while the client is still constructing the canvas are never sent to it,
		// so wait until construction finishes. Until then the client state matches the initial section state.
		if (!_constructed)
			return;

		_object.Set(content.Object);

		_toolColumn.Set(content.ToolMode != null || content.ToolInfo != null);
		_toolMode.Set(content.ToolMode);
		_toolInfo.Set(content.ToolInfo);

		if (content.Carousel is CarouselContent carousel)
		{
			_carouselPrevious.Set(carousel.Previous);
			_carouselCurrent.Set(carousel.Current);
			_carouselNext.Set(carousel.Next);
		}

		_carouselRow.Set(content.Carousel != null);
		_maps.Set(content.Maps);
		_controls.Set(content.Controls);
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

	/// <summary>
	/// Toggles an element between displayed and collapsed, sending only actual changes.
	/// </summary>
	private sealed class ElementVisibility(DisplayElement element)
	{
		private bool _shown = Hide(element);

		private static bool Hide(DisplayElement element)
		{
			element.Display.Display = DisplayStyle.None;
			return false;
		}

		public void Set(bool show)
		{
			if (show == _shown)
				return;

			element.Display.Display = show ? DisplayStyle.Flex : DisplayStyle.None;
			_shown = show;
		}
	}

	/// <summary>
	/// A styled text element that only sends its content when it changes.
	/// </summary>
	private sealed class TextCell
	{
		public DisplayText Element { get; }

		private string? _last;

		public TextCell(DisplayText element, TextAnchor anchor, float fontSize)
		{
			Element = element;
			Element.Text.Font = FontType.LiberationSans;
			Element.Text.FontSize = fontSize;
			Element.Text.Color = Color.white;
			Element.Text.Align = anchor;
			Element.Text.OutlineWidth = 0.15f;
			Element.Text.OutlineColor = Color.black;
		}

		public void Set(string content)
		{
			if (content == _last)
				return;

			Element.Content = content;
			_last = content;
		}
	}

	/// <summary>
	/// A container with a single text cell, collapsed when it has no content.
	/// </summary>
	private sealed class Section(DisplayElement container, TextAnchor anchor, float fontSize)
	{
		private readonly ElementVisibility _visibility = new(container);
		private readonly TextCell _text = new(container.AddText(), anchor, fontSize);

		public void Set(string? content)
		{
			bool show = !string.IsNullOrEmpty(content);
			if (show)
				_text.Set(content!);

			_visibility.Set(show);
		}
	}
}
