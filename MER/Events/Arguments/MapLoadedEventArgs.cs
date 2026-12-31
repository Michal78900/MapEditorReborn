using MER.Features.Serializable;

namespace MER.Events.Arguments;

public class MapLoadedEventArgs : EventArgs
{
	public MapLoadedEventArgs(MapSchematic map)
	{
		Map = map;
	}

	/// <summary>
	/// Gets the loaded map. Its objects are in <see cref="MapSchematic.SpawnedObjects"/>.
	/// </summary>
	public MapSchematic Map { get; }

	public string Name => Map.Name;
}
