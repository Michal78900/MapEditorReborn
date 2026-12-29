using LabApi.Events.Arguments.Interfaces;
using LabApi.Features.Wrappers;
using MER.Features.Objects;

namespace MER.Events.Arguments;

public class MapObjectEditedEventArgs : EventArgs, IPlayerEvent
{
	public MapObjectEditedEventArgs(MapEditorObject mapEditorObject, Player player, string propertyName, object? oldValue, object? newValue)
	{
		MapEditorObject = mapEditorObject;
		Player = player;
		PropertyName = propertyName;
		OldValue = oldValue;
		NewValue = newValue;
	}

	/// <summary>
	/// Gets the object the player selected. Its copies in other rooms share the same <see cref="MapEditorObject.Base"/>.
	/// </summary>
	/// <remarks>Some changes, for example of the door type, spawn the object again. This one is then about to be destroyed.</remarks>
	public MapEditorObject MapEditorObject { get; }

	public Player Player { get; }

	/// <summary>
	/// Gets the name of the changed property of <see cref="MapEditorObject.Base"/>, <see cref="MapEditorObject.Id"/> or <see cref="MapEditorObject.MapName"/>.
	/// </summary>
	public string PropertyName { get; }

	public object? OldValue { get; }

	public object? NewValue { get; }
}
