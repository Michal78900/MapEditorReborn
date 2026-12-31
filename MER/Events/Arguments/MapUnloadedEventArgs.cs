using MER.Features.Serializable;

namespace MER.Events.Arguments;

public class MapUnloadedEventArgs : EventArgs
{
	public MapUnloadedEventArgs(MapSchematic map)
	{
		Map = map;
	}

	/// <summary>
	/// Gets the map that was unloaded. Its objects are already destroyed.
	/// </summary>
	public MapSchematic Map { get; }

	public string Name => Map.Name;
}
