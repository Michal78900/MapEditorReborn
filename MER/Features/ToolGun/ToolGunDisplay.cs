using System.Reflection;
using DisplayKit.Elements;
using DisplayKit.Enums;
using DisplayKit.Interfaces;
using LabApi.Features.Wrappers;
using MER.Features.Enums;
using MER.Features.Extensions;
using MER.Features.Objects;
using MER.Features.Serializable;
using Mirror;
using UnityEngine;
using UnityEngine.UIElements;
using Position = UnityEngine.UIElements.Position;

namespace MER.Features.ToolGun;

/// <summary>
/// The tool gun HUD of one player.
/// </summary>
public class ToolGunDisplay
{
	private const float UpdateInterval = 0.1f;
	private const float ErrorDelay = 5f;
	private const float ControlsDuration = 10f;

	private const float TitleSize = 20f;
	private const float TextSize = 15f;
	private const float SmallTextSize = 13f;

	private const float PanelWidth = 430f;
	private const float ToolPanelWidth = 260f;
	private const int MaxProperties = 12;

	private const float WheelRowHeight = 27f;
	private const float WheelSlideDuration = 0.15f;

	private const float AxisStart = 14f;
	private const float AxisLength = 60f;
	private const float AxisLabelSize = 20f;

	private static readonly Dictionary<Player, ToolGunDisplay> Displays = [];

	private static readonly Color PanelColor = new(0.05f, 0.06f, 0.07f, 0.72f);
	private static readonly Color LineColor = new(1f, 1f, 1f, 0.12f);

	// The same colors as in Unity.
	private static readonly Color[] AxisColors = [new(0.95f, 0.42f, 0.38f), new(0.56f, 0.86f, 0.35f), new(0.40f, 0.66f, 1f)];
	private static readonly string[] AxisNames = ["X", "Y", "Z"];
	private static readonly Vector3[] AxisDirections = [Vector3.right, Vector3.up, Vector3.forward];

	private static readonly string[] TypeNames = Enum.GetNames(typeof(ToolGunObjectType));

	// The names around the selected one.
	private static readonly int[] WheelOffsets = [-2, -1, 0, 1, 2];

	private readonly Player _player;
	private readonly DisplayCanvas _canvas = DisplayCanvas.Create();
	private readonly HudElement _hud;
	private readonly TargetFrame _targetFrame;

	// Location, in the top left corner.
	private readonly HudText _room;
	private readonly HudText[] _playerPosition = new HudText[3];
	private readonly HudElement _aimRow;
	private readonly HudText[] _aimPosition = new HudText[3];
	private readonly HudText _aimRoom;

	// The selected object, on the left.
	private readonly HudElement _object;
	private readonly HudText _objectName;
	private readonly HudText _objectId;
	private readonly HudText _objectMap;
	private readonly HudElement _objectUnsaved;
	private readonly HudElement[] _vectorRows = new HudElement[3];
	private readonly HudText[][] _vectors = [new HudText[3], new HudText[3], new HudText[3]];
	private readonly PropertyRow[] _properties = new PropertyRow[MaxProperties];
	private readonly HudText _hiddenProperties;

	// Loaded maps, in the top right corner.
	private readonly HudText _maps;

	// The tool gun, on the right.
	private readonly HudElement _tool;
	private readonly HudElement _modeLine;
	private readonly HudText _mode;
	private readonly HudText _modeHint;
	private readonly HudElement _wheel;
	private readonly HudValue<int> _wheelSlide;
	private readonly HudText[] _wheelTypes = new HudText[WheelOffsets.Length];
	private readonly HudText _wheelIndex;
	private readonly HudText _schematicName;
	private readonly HudElement _controls;
	private readonly HudText _controlKeys;
	private readonly HudText _controlActions;

	// The middle of the screen.
	private readonly HudElement _axes;
	private readonly AxisArrow[] _axisArrows = new AxisArrow[3];
	private readonly HudElement _target;
	private readonly HudText _targetAction;
	private readonly HudText _targetName;
	private readonly HudText _targetDistance;
	private readonly HudText _targetMap;

	private readonly HudText _error;

	private bool _isConstructed;
	private float _nextUpdate;

	// Null when the tool gun isn't in the hand.
	private ToolGunItem? _toolGun;
	private float _controlsEnd;
	private MapEditorObject? _selectedObject;

	// Types of objects or schematics.
	private string[]? _shownNames;
	private int _shownIndex;
	private float _slideStart = float.NegativeInfinity;
	private int _slideDirection;

	private ToolGunDisplay(Player player)
	{
		_player = player;
		_targetFrame = new TargetFrame(player);

		// The canvas has no size on its own, so everything attached to the bottom would be above the screen.
		Stretch(_canvas);

		DisplayElement hud = _canvas.AddElement();
		Stretch(hud);
		_hud = new HudElement(hud);

		DisplayElement location = AddPanel(hud, PanelWidth);
		location.Position.Left = Length.Percent(1.5f);
		location.Position.Top = Length.Percent(3f);
		_room = AddText(location, TextSize, FontType.RobotoBold);
		AddVectorRow(location, "You", _playerPosition);
		_aimRow = new HudElement(AddVectorRow(location, "Aim", _aimPosition));
		_aimRoom = AddText(location, SmallTextSize, color: ToolGunUI.FaintColor);

		DisplayElement selected = AddPanel(hud, PanelWidth);
		selected.Position.Left = Length.Percent(1.5f);
		selected.Position.Top = Length.Percent(20f);
		_object = new HudElement(selected);

		DisplayElement title = AddRow(selected);
		_objectName = AddText(title, TitleSize, FontType.RobotoBold, grow: true);
		_objectId = AddText(title, TextSize, FontType.RobotoMonoRegular);

		DisplayElement map = AddRow(selected);
		_objectMap = AddText(map, TextSize, grow: true);
		_objectUnsaved = AddText(map, TextSize, color: ToolGunUI.YellowColor, content: "unsaved");

		AddLine(selected);
		HudText[] header = new HudText[3];
		AddVectorRow(selected, " ", header);
		for (int i = 0; i < header.Length; i++)
		{
			header[i].Content.Set(AxisNames[i]);
			header[i].Color.Set(AxisColors[i]);
		}

		_vectorRows[0] = new HudElement(AddVectorRow(selected, "Position", _vectors[0]));
		_vectorRows[1] = new HudElement(AddVectorRow(selected, "Rotation", _vectors[1]));
		_vectorRows[2] = new HudElement(AddVectorRow(selected, "Scale", _vectors[2]));

		AddLine(selected);
		for (int i = 0; i < _properties.Length; i++)
			_properties[i] = new PropertyRow(selected);

		_hiddenProperties = AddText(selected, SmallTextSize, color: ToolGunUI.FaintColor);

		DisplayElement maps = AddPanel(hud);
		maps.Position.Right = Length.Percent(1.5f);
		maps.Position.Top = Length.Percent(3f);
		maps.Size.MinWidth = 150f;
		maps.Size.MaxWidth = PanelWidth;
		AddText(maps, SmallTextSize, color: ToolGunUI.FaintColor, align: TextAnchor.MiddleRight, content: "Loaded maps");
		_maps = AddText(maps, TextSize, align: TextAnchor.MiddleRight);

		DisplayElement tool = hud.AddElement();
		tool.Position.Position = Position.Absolute;
		tool.Position.Right = Length.Percent(1.5f);
		tool.Position.Top = Length.Percent(36f);
		tool.Size.Width = ToolPanelWidth;
		_tool = new HudElement(tool);

		DisplayElement toolPanel = AddPanel(tool);
		toolPanel.Position.Position = Position.Relative;

		DisplayElement modeLine = toolPanel.AddElement();
		modeLine.Position.Position = Position.Absolute;
		modeLine.Position.Right = 0f;
		modeLine.Position.Top = 0f;
		modeLine.Position.Bottom = 0f;
		modeLine.Size.Width = 4f;
		_modeLine = new HudElement(modeLine);

		DisplayElement modeRow = AddRow(toolPanel);
		_mode = AddText(modeRow, TitleSize, FontType.RobotoBold, grow: true);
		_wheelIndex = AddText(modeRow, TextSize, FontType.RobotoMonoRegular, ToolGunUI.FaintColor);
		_modeHint = AddText(toolPanel, TextSize, color: ToolGunUI.FaintColor);

		DisplayElement wheel = toolPanel.AddElement();
		wheel.Display.Overflow = Overflow.Hidden;
		wheel.Size.Height = WheelRowHeight * WheelOffsets.Length;
		wheel.Spacing.MarginTop = 4f;
		_wheel = new HudElement(wheel);

		DisplayElement wheelTypes = wheel.AddElement();
		_wheelSlide = new(x => wheelTypes.Transform.Translate = new Translate(0f, x));
		for (int i = 0; i < _wheelTypes.Length; i++)
		{
			bool isSelected = WheelOffsets[i] == 0;
			DisplayText type = wheelTypes.AddText();
			_wheelTypes[i] = StyleText(type, isSelected ? TitleSize : TextSize, isSelected ? FontType.RobotoBold : FontType.RobotoRegular, margin: 0f);
			type.Size.Height = WheelRowHeight;
			type.Display.Opacity = isSelected ? 1f : Math.Abs(WheelOffsets[i]) == 1 ? 0.55f : 0.25f;
		}

		_schematicName = AddText(toolPanel, TextSize, color: ToolGunUI.YellowColor);

		DisplayElement controls = AddPanel(tool);
		controls.Position.Position = Position.Relative;
		controls.Spacing.MarginTop = 8f;
		_controls = new HudElement(controls);
		DisplayElement controlsRow = AddRow(controls);
		_controlActions = AddText(controlsRow, SmallTextSize, grow: true);
		_controlKeys = AddText(controlsRow, SmallTextSize, color: ToolGunUI.FaintColor, align: TextAnchor.MiddleRight);

		DisplayElement center = hud.AddElement();
		center.Position.Position = Position.Absolute;
		center.Position.Left = Length.Percent(50f);
		center.Position.Top = Length.Percent(50f);
		_axes = new HudElement(center);
		for (int i = 0; i < _axisArrows.Length; i++)
			_axisArrows[i] = new AxisArrow(center, AxisNames[i], AxisColors[i]);

		DisplayElement target = hud.AddElement();
		target.Position.Position = Position.Absolute;
		target.Position.Left = 0f;
		target.Position.Right = 0f;
		target.Position.Top = Length.Percent(60f);
		target.Align.AlignItems = Align.Center;
		_target = new HudElement(target);
		DisplayElement targetPanel = AddPanel(target);
		targetPanel.Position.Position = Position.Relative;
		targetPanel.Align.AlignItems = Align.Center;
		DisplayElement targetRow = AddRow(targetPanel);
		_targetAction = AddText(targetRow, TextSize, FontType.RobotoBold);
		_targetName = AddText(targetRow, TextSize);
		_targetDistance = AddText(targetRow, TextSize, FontType.RobotoMonoRegular, ToolGunUI.FaintColor);
		foreach (IDisplayElement text in targetRow.Children)
		{
			text.Spacing.MarginLeft = 4f;
			text.Spacing.MarginRight = 4f;
		}

		_targetMap = AddText(targetPanel, SmallTextSize, align: TextAnchor.MiddleCenter);

		DisplayElement error = _canvas.AddElement();
		error.Position.Position = Position.Absolute;
		error.Position.Left = 0f;
		error.Position.Right = 0f;
		error.Position.Bottom = Length.Percent(15f);
		_error = AddText(error, TitleSize, FontType.RobotoBold, ToolGunUI.RedColor, TextAnchor.MiddleCenter, content: "MER: an error occurred, check the server console");

		_hud.Shown.Set(false);
		_error.Shown.Set(false);

		_canvas.OnPlayerCanvasConstructed += OnConstructed;
		_canvas.Spawn(player.ReferenceHub);
	}

	/// <summary>
	/// Displays the HUD to everyone who has the tool gun or a selected object, and updates it. It should be called every frame.
	/// </summary>
	internal static void UpdateAll()
	{
		foreach (Player player in Player.List)
		{
			if (player.IsHost || player.IsDummy)
				continue;

			if (!Displays.TryGetValue(player, out ToolGunDisplay display))
			{
				if (!ToolGunItem.TryGet(player, out _) && !ToolGunHandler.TryGetSelectedMapObject(player, out _))
					continue;

				display = new ToolGunDisplay(player);
				Displays.Add(player, display);
			}

			display.TryUpdate();
		}
	}

	internal static void Remove(Player player)
	{
		if (!Displays.TryGetValue(player, out ToolGunDisplay display))
			return;

		Displays.Remove(player);
		display.Destroy();
	}

	internal static void Clear()
	{
		foreach (ToolGunDisplay display in Displays.Values)
			display.Destroy();

		Displays.Clear();
	}

	private void Destroy()
	{
		_canvas.Destroy();
		_targetFrame.Destroy();
	}

	private void OnConstructed(NetworkConnectionToClient connection) => _isConstructed = true;

	private void TryUpdate()
	{
		// DisplayKit drops all changes made before the player's game has built the canvas.
		if (!_isConstructed)
			return;

		try
		{
			if (Time.time >= _nextUpdate)
			{
				_nextUpdate = Time.time + UpdateInterval;
				Update();
				_error.Shown.Set(false);
			}

			// These would be choppy if they were updated less often.
			UpdateWheel();
			UpdateAxes();
			_targetFrame.Update(_toolGun);
		}
		catch (Exception e)
		{
			Logger.Error(e);
			_nextUpdate = Time.time + ErrorDelay;
			_toolGun = null;
			_selectedObject = null;
			_hud.Shown.Set(false);
			_error.Shown.Set(true);
		}
	}

	private void Update()
	{
		bool wasHoldingToolGun = _toolGun != null;
		_toolGun = _player.CurrentItem.IsToolGun(out ToolGunItem toolGun) ? toolGun : null;
		_selectedObject = ToolGunHandler.TryGetSelectedMapObject(_player, out MapEditorObject selectedObject) ? selectedObject : null;

		if (_toolGun == null && _selectedObject == null && !ToolGunItem.TryGet(_player, out _))
		{
			_hud.Shown.Set(false);
			return;
		}

		if (_toolGun != null && !wasHoldingToolGun)
			_controlsEnd = Time.time + ControlsDuration;

		RaycastHit? hit = ToolGunHandler.Raycast(_player, out RaycastHit raycastHit) ? raycastHit : null;
		UpdateLocation(hit);
		UpdateObject();
		_maps.Content.Set(ToolGunUI.GetLoadedMaps());
		UpdateTool();
		UpdateTarget(hit);
		_hud.Shown.Set(true);
	}

	private void UpdateLocation(RaycastHit? hit)
	{
		Room room = RoomExtensions.GetRoomAtPosition(_player.Camera.position);
		_room.Content.Set(ToolGunUI.GetRoom(room));
		SetVector(_playerPosition, _player.Position, "F3");

		_aimRow.Shown.Set(hit != null);
		if (hit is not RaycastHit aim)
		{
			_aimRoom.Shown.Set(false);
			return;
		}

		// The same room and position as the ones saved in the map.
		Room aimRoom = RoomExtensions.GetBestRoomForPlacement(aim.point);
		SetVector(_aimPosition, aimRoom.GetRelativePosition(aim.point), "F3");
		_aimRoom.Shown.Set(aimRoom != room);
		if (aimRoom != room)
			_aimRoom.Content.Set($"Aim is in {ToolGunUI.GetRoom(aimRoom)}");
	}

	private void UpdateObject()
	{
		_object.Shown.Set(_selectedObject != null);
		if (_selectedObject == null)
			return;

		SerializableObject serializableObject = _selectedObject.Base;
		ObjectLayout layout = ToolGunUI.GetLayout(serializableObject.GetType());

		_objectName.Content.Set(ToolGunUI.Escape(_selectedObject.DisplayName));
		_objectId.Content.Set(MapUtils.GetColoredString(_selectedObject.Id));
		_objectMap.Content.Set(MapUtils.GetColoredMapName(_selectedObject.MapName));
		_objectUnsaved.Shown.Set(MapUtils.LoadedMaps.TryGetValue(_selectedObject.MapName, out MapSchematic map) && map.IsDirty);

		_vectorRows[0].Shown.Set(layout.HasPosition);
		_vectorRows[1].Shown.Set(layout.HasRotation);
		_vectorRows[2].Shown.Set(layout.HasScale);
		SetVector(_vectors[0], serializableObject.Position, "F3");
		SetVector(_vectors[1], serializableObject.Rotation, "F1");
		SetVector(_vectors[2], serializableObject.Scale, "F3");

		int count = 0;
		foreach (PropertyInfo property in layout.Properties)
		{
			object? value = property.GetValue(serializableObject);
			if (value == null && property.Name == nameof(SerializableObject.CustomData))
				continue;

			if (count < _properties.Length)
				_properties[count].Set(property, value);

			count++;
		}

		for (int i = count; i < _properties.Length; i++)
			_properties[i].Row.Shown.Set(false);

		_hiddenProperties.Shown.Set(count > _properties.Length);
		if (count > _properties.Length)
			_hiddenProperties.Content.Set($"+ {count - _properties.Length} hidden");
	}

	private void UpdateTool()
	{
		_tool.Shown.Set(_toolGun != null);
		if (_toolGun == null)
			return;

		(string mode, Color color, string hint) = _toolGun switch
		{
			{ CreateMode: true, SchematicList: { Length: 0 } } => ("CREATE", ToolGunUI.GreenColor, "There are no schematics"),
			{ CreateMode: true, SchematicList: not null } => ("CREATE", ToolGunUI.GreenColor, "Choose a schematic"),
			{ CreateMode: true } => ("CREATE", ToolGunUI.GreenColor, ""),
			{ SelectMode: true } => ("SELECT", ToolGunUI.YellowColor, "Shoot an object to select it"),
			{ DeleteMode: true } => ("DELETE", ToolGunUI.RedColor, "Shoot an object to delete it"),
			_ => ("NO MODE", ToolGunUI.FaintColor, "Turn on the flashlight to select"),
		};

		_mode.Content.Set(mode);
		_mode.Color.Set(color);
		_modeLine.Background.Set(color);
		_modeHint.Shown.Set(hint.Length > 0);
		_modeHint.Content.Set(hint);

		_wheel.Shown.Set(_toolGun is { CreateMode: true, SchematicList: not { Length: 0 } });
		_wheelIndex.Shown.Set(_toolGun.CreateMode);

		bool isSchematic = _toolGun is { CreateMode: true, SelectedObjectToSpawn: ToolGunObjectType.Schematic, SchematicList: null };
		_schematicName.Shown.Set(isSchematic);
		if (isSchematic)
			_schematicName.Content.Set(_toolGun.SchematicName != null ? ToolGunUI.Escape(_toolGun.SchematicName) : "Inspect the gun (I) to choose");

		bool showControls = Time.time < _controlsEnd;
		_controls.Shown.Set(showControls);
		if (!showControls)
			return;

		// Only the default keys, because the server doesn't know if players changed them.
		_controlActions.Content.Set(_toolGun switch
		{
			{ CreateMode: true, SchematicList: not null } => "Place\nDelete mode\nSelect mode\nPrevious schematic\nNext schematic\nBack to types",
			{ CreateMode: true } => "Place\nDelete mode\nSelect mode\nPrevious type\nNext type\nSchematics",
			{ SelectMode: true } => "Select\nCreate mode",
			{ DeleteMode: true } => "Delete\nCreate mode",
			_ => "Select mode\nDelete mode",
		});
		_controlKeys.Content.Set(_toolGun switch
		{
			{ CreateMode: true } => "Shoot (LMB)\nFlashlight (F)\nAim (RMB)\nReload (R)\nThrow item (T)\nInspect (I)",
			{ SelectMode: true } => "Shoot (LMB)\nStop aiming (RMB)",
			{ DeleteMode: true } => "Shoot (LMB)\nFlashlight (F)",
			_ => "Flashlight (F)\nStop aiming (RMB)",
		});
	}

	private void UpdateTarget(RaycastHit? hit)
	{
		MapEditorObject? mapEditorObject = null;
		bool isCreating = _toolGun is { CreateMode: true };
		bool isShown = _toolGun != null && hit != null;

		if (isShown && !isCreating)
			isShown = _toolGun is { SelectMode: true } or { DeleteMode: true } && ToolGunHandler.TryGetMapObject(hit!.Value.transform, out mapEditorObject) && mapEditorObject != null;

		_target.Shown.Set(isShown);
		if (!isShown)
			return;

		_targetDistance.Content.Set($"{ToolGunUI.GetNumber(hit!.Value.distance, "F1")} m");
		_targetMap.Shown.Set(!isCreating);

		if (isCreating)
		{
			_targetAction.Content.Set("PLACE");
			_targetAction.Color.Set(ToolGunUI.GreenColor);
			bool isSchematic = _toolGun!.SelectedObjectToSpawn == ToolGunObjectType.Schematic && _toolGun.SchematicName != null;
			_targetName.Content.Set(isSchematic ? ToolGunUI.Escape(_toolGun.SchematicName!) : _toolGun.SelectedObjectToSpawn.ToString());
			return;
		}

		bool isDeleting = _toolGun!.DeleteMode;
		_targetAction.Content.Set(isDeleting ? "DELETE" : "SELECT");
		_targetAction.Color.Set(isDeleting ? ToolGunUI.RedColor : ToolGunUI.YellowColor);
		_targetName.Content.Set(ToolGunUI.Escape(mapEditorObject!.DisplayName));
		_targetMap.Content.Set($"{MapUtils.GetColoredString(mapEditorObject!.Id)} <alpha=#8C>in<alpha=#FF> {MapUtils.GetColoredMapName(mapEditorObject.MapName)}");
	}

	private void UpdateWheel()
	{
		if (_toolGun == null)
			return;

		string[] names = _toolGun.SchematicList ?? TypeNames;
		int count = names.Length;
		int index = _toolGun.SchematicList == null ? (int)_toolGun.SelectedObjectToSpawn : Array.IndexOf(names, _toolGun.SchematicName);

		if (_shownNames != names || _shownIndex != index)
		{
			if (_shownNames == names)
			{
				bool isNext = (index - _shownIndex + count) % count <= count / 2;
				_slideDirection = isNext ? 1 : -1;
				_slideStart = Time.time;
			}

			_shownNames = names;
			_shownIndex = index;
			_wheelIndex.Content.Set($"{index + 1} / {count}");
			for (int i = 0; i < _wheelTypes.Length; i++)
			{
				// Short lists would show the same name more than once.
				int offset = WheelOffsets[i];
				bool isShown = count > 0 && offset <= count / 2 && offset >= -(count - 1) / 2;
				_wheelTypes[i].Content.Set(isShown ? ToolGunUI.Escape(names[(index + offset + count) % count]) : string.Empty);
			}
		}

		float remaining = 1f - Mathf.Clamp01((Time.time - _slideStart) / WheelSlideDuration);
		_wheelSlide.Set(Mathf.RoundToInt(_slideDirection * WheelRowHeight * remaining * remaining));
	}

	private void UpdateAxes()
	{
		_axes.Shown.Set(_selectedObject != null);
		if (_selectedObject == null)
			return;

		// Position and rotation of map objects are relative to their room.
		Quaternion rotation = _selectedObject.Room.GetAbsoluteRotation(Vector3.zero);
		Quaternion toCamera = Quaternion.Inverse(_player.Camera.rotation);
		for (int i = 0; i < _axisArrows.Length; i++)
			_axisArrows[i].Set(toCamera * (rotation * AxisDirections[i]));
	}

	private static void SetVector(HudText[] texts, Vector3 vector, string format)
	{
		for (int i = 0; i < texts.Length; i++)
			texts[i].Content.Set(ToolGunUI.GetNumber(vector[i], format));
	}

	private static void Stretch(DisplayElement element)
	{
		element.Position.Position = Position.Absolute;
		element.Position.Top = 0f;
		element.Position.Bottom = 0f;
		element.Position.Left = 0f;
		element.Position.Right = 0f;
	}

	private static DisplayElement AddPanel(DisplayElement parent, float? width = null)
	{
		DisplayElement panel = parent.AddElement();
		panel.Position.Position = Position.Absolute;
		panel.Background.Color = PanelColor;
		panel.Border.Radius = 4f;
		panel.Spacing.PaddingTop = 8f;
		panel.Spacing.PaddingBottom = 8f;
		panel.Spacing.PaddingLeft = 12f;
		panel.Spacing.PaddingRight = 12f;
		if (width != null)
			panel.Size.Width = width.Value;

		return panel;
	}

	private static DisplayElement AddRow(DisplayElement parent)
	{
		DisplayElement row = parent.AddElement();
		row.Flex.Direction = FlexDirection.Row;
		row.Align.AlignItems = Align.Center;
		return row;
	}

	private static void AddLine(DisplayElement parent)
	{
		DisplayElement line = parent.AddElement();
		line.Size.Height = 1f;
		line.Background.Color = LineColor;
		line.Spacing.MarginTop = 5f;
		line.Spacing.MarginBottom = 5f;
	}

	private static DisplayElement AddVectorRow(DisplayElement parent, string name, HudText[] texts)
	{
		DisplayElement row = AddRow(parent);
		DisplayText label = row.AddText();
		StyleText(label, TextSize, color: ToolGunUI.FaintColor).Content.Set(name);
		label.Size.Width = 80f;

		for (int i = 0; i < texts.Length; i++)
		{
			DisplayText text = row.AddText();
			texts[i] = StyleText(text, TextSize, FontType.RobotoMonoRegular, align: TextAnchor.MiddleRight);
			text.Flex.Grow = 1f;
			text.Flex.Basis = 0f;
		}

		return row;
	}

	private static HudText AddText(DisplayElement parent, float size, FontType font = FontType.RobotoRegular, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft, bool grow = false, string? content = null)
	{
		DisplayText text = parent.AddText();
		if (grow)
		{
			text.Flex.Grow = 1f;
			text.Flex.Basis = 0f;
		}

		HudText hudText = StyleText(text, size, font, color, align);
		if (content != null)
			hudText.Content.Set(content);

		return hudText;
	}

	private static HudText StyleText(DisplayText text, float size, FontType font = FontType.RobotoRegular, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft, float margin = 2f)
	{
		text.Text.Font = font;
		text.Text.FontSize = size;
		text.Text.Align = align;
		text.Text.Wrap = WhiteSpace.NoWrap;
		text.Text.Overflow = TextOverflow.Ellipsis;
		text.Display.Overflow = Overflow.Hidden;

		// By default, the game adds uneven spacing around texts.
		text.Spacing.MarginTop = margin;
		text.Spacing.MarginBottom = margin;
		text.Spacing.MarginLeft = 0f;
		text.Spacing.MarginRight = 0f;
		text.Spacing.PaddingTop = 0f;
		text.Spacing.PaddingBottom = 0f;
		text.Spacing.PaddingLeft = 0f;
		text.Spacing.PaddingRight = 0f;

		HudText hudText = new(text);
		hudText.Color.Set(color ?? ToolGunUI.TextColor);
		return hudText;
	}

	/// <summary>
	/// The name and value of one property of the selected object.
	/// </summary>
	private sealed class PropertyRow
	{
		public HudElement Row { get; }

		private readonly HudText _name;
		private readonly HudElement _swatch;
		private readonly HudText _value;

		public PropertyRow(DisplayElement parent)
		{
			DisplayElement row = AddRow(parent);
			Row = new HudElement(row);

			DisplayText name = row.AddText();
			_name = StyleText(name, TextSize, color: ToolGunUI.FaintColor);
			name.Flex.Shrink = 0f;
			name.Spacing.MarginRight = 12f;

			DisplayText value = row.AddText();
			_value = StyleText(value, TextSize, align: TextAnchor.MiddleRight);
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

	/// <summary>
	/// An arrow around the crosshair that points in the direction of one axis.
	/// </summary>
	private sealed class AxisArrow
	{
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
			line.Position.Left = AxisStart;
			line.Position.Right = 0f;
			line.Position.Top = 0f;
			line.Position.Bottom = 0f;
			line.Background.Color = color;

			DisplayText label = parent.AddText();
			_label = StyleText(label, TextSize, FontType.RobotoBold, color, TextAnchor.MiddleCenter, 0f);
			_label.Content.Set(name);
			label.Position.Position = Position.Absolute;
			label.Size.Width = AxisLabelSize;
			label.Size.Height = AxisLabelSize;
			label.Text.TextShadow = new TextShadow { offset = new Vector2(1f, 1f), blurRadius = 2f, color = Color.black };
			_labelLeft = new(x => label.Position.Left = x);
			_labelTop = new(x => label.Position.Top = x);
		}

		/// <param name="direction">The direction of the axis relative to the camera.</param>
		public void Set(Vector3 direction)
		{
			// The Y axis of the screen points down.
			Vector2 screen = new(direction.x, -direction.y);
			float length = screen.magnitude * AxisLength;

			bool isShown = length > AxisStart;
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

			Vector2 label = screen.normalized * (length + AxisLabelSize / 2f);
			_labelLeft.Set(Mathf.RoundToInt(label.x - AxisLabelSize / 2f));
			_labelTop.Set(Mathf.RoundToInt(label.y - AxisLabelSize / 2f));
		}
	}
}
