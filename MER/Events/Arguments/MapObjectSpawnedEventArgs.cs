using MER.Features.Objects;

namespace MER.Events.Arguments;

public class MapObjectSpawnedEventArgs : EventArgs
{
	public MapObjectSpawnedEventArgs(MapEditorObject mapEditorObject)
	{
		MapEditorObject = mapEditorObject;
	}

	public MapEditorObject MapEditorObject { get; }
}
