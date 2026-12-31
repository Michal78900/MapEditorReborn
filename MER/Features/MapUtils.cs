using MER.Events.Handlers;
using MER.Features.Objects;
using MER.Features.Serializable;
using MER.Features.Serializable.Schematics;
using NorthwoodLib.Pools;
using UnityEngine;
using Utf8Json;
using YamlDotNet.Core;

namespace MER.Features;

public static class MapUtils
{
	public const string UntitledMapName = "Untitled";

	public static MapSchematic UntitledMap => LoadedMaps.GetOrAdd(UntitledMapName, () => new(UntitledMapName));

	public static Dictionary<string, MapSchematic> LoadedMaps { get; private set; } = [];

	public static void SaveMap(string mapName)
	{
		if (mapName == UntitledMapName)
			throw new InvalidOperationException("This map name is reserved for internal use!");

		if (LoadedMaps.TryGetValue(mapName, out MapSchematic map)) // Map is already loaded
		{
			map.Merge(UntitledMap);
		}
		else if (TryGetMapData(mapName, out map)) // Map isn't loaded but map file exists
		{
			map.Merge(UntitledMap);
		}
		else // Map isn't loaded and map file doesn't exist
		{
			map = new MapSchematic(mapName).Merge(UntitledMap);
		}

		string path = Path.Combine(MER.MapsDir, $"{mapName}.yml");
		File.WriteAllText(path, YamlParser.Serializer.Serialize(map));
		map.IsDirty = false;

		UnloadMap(UntitledMapName);
		LoadMap(mapName);
	}

	public static void LoadMap(string mapName)
	{
		MapSchematic map = GetMapData(mapName);
		UnloadMap(mapName);
		map.Reload();

		LoadedMaps.Add(mapName, map);
		Maps.OnLoaded(new(map));
	}

	public static bool UnloadMap(string mapName)
	{
		if (!LoadedMaps.TryGetValue(mapName, out MapSchematic map))
			return false;

		foreach (MapEditorObject mapEditorObject in map.SpawnedObjects)
			mapEditorObject.Destroy();

		LoadedMaps.Remove(mapName);
		RaiseUnloaded(map);
		return true;
	}

	/// <summary>
	/// Forgets all maps after a round restart. The game has already destroyed their objects.
	/// </summary>
	internal static void ClearLoadedMaps()
	{
		List<MapSchematic> maps = ListPool<MapSchematic>.Shared.Rent(LoadedMaps.Values);
		LoadedMaps.Clear();

		foreach (MapSchematic map in maps)
			RaiseUnloaded(map);

		ListPool<MapSchematic>.Shared.Return(maps);
	}

	// The map for new objects is never loaded from a file, so it doesn't raise Loaded either.
	private static void RaiseUnloaded(MapSchematic map)
	{
		if (map.Name != UntitledMapName)
			Maps.OnUnloaded(new(map));
	}

	public static bool TryGetMapData(string mapName, out MapSchematic mapSchematic)
	{
		try
		{
			mapSchematic = GetMapData(mapName);
			return true;
		}
		catch (Exception)
		{
			mapSchematic = null!;
			return false;
		}
	}

	public static MapSchematic GetMapData(string mapName)
	{
		MapSchematic map;

		string path = Path.Combine(MER.MapsDir, $"{mapName}.yml");
		if (!File.Exists(path))
		{
			string error = $"Failed to load map data: File {mapName}.yml does not exist!";
			throw new FileNotFoundException(error);
		}

		try
		{
			map = YamlParser.Deserializer.Deserialize<MapSchematic>(File.ReadAllText(path));
			map.Name = mapName;
		}
		catch (YamlException e)
		{
			string error = $"Failed to load map data: File {mapName}.yml has YAML errors!\n{e.ToString().Split('\n')[0]}";
			throw new YamlException(error);
		}

		return map;
	}

	public static bool TryGetSchematicDataByName(string schematicName, out SchematicObjectDataList data)
	{
		try
		{
			data = GetSchematicDataByName(schematicName);
			return true;
		}
		catch (Exception)
		{
			data = null!;
			return false;
		}
	}

	public static SchematicObjectDataList GetSchematicDataByName(string schematicName)
	{
		SchematicArchives.UnpackAll();

		SchematicObjectDataList data;
		string schematicDirPath = Path.Combine(MER.SchematicsDir, schematicName);
		string schematicJsonPath = Path.Combine(schematicDirPath, $"{schematicName}.json");
		string misplacedSchematicJsonPath = schematicDirPath + ".json";

		if (!Directory.Exists(schematicDirPath))
		{
			// Some users may throw a single JSON file into Schematics folder, this automatically creates and moved the file to the correct schematic directory.
			if (File.Exists(misplacedSchematicJsonPath))
			{
				Directory.CreateDirectory(schematicDirPath);
				File.Move(misplacedSchematicJsonPath, schematicJsonPath);
				return GetSchematicDataByName(schematicName);
			}

			string error = $"Failed to load schematic data: Directory {schematicName} does not exist!";
			Logger.Error(error);
			throw new DirectoryNotFoundException(error);
		}

		if (!File.Exists(schematicJsonPath))
		{
			// Same as above but with the folder existing and file not being there for some reason.
			if (File.Exists(misplacedSchematicJsonPath))
			{
				File.Move(misplacedSchematicJsonPath, schematicJsonPath);
				return GetSchematicDataByName(schematicName);
			}

			string error = $"Failed to load schematic data: File {schematicName}.json does not exist!";
			Logger.Error(error);
			throw new FileNotFoundException(error);
		}

		string json = File.ReadAllText(schematicJsonPath);

		try
		{
			data = JsonSerializer.Deserialize<SchematicObjectDataList>(json);
			data.Path = schematicDirPath;
		}
		catch (Exception e) // Files that are cut off or empty throw other exceptions than JsonParsingException.
		{
			string error = $"Failed to load schematic data: File {schematicName}.json has JSON errors!\n{e.ToString().Split('\n')[0]}";
			Logger.Error(error);
			throw new JsonParsingException(error);
		}

		return data;
	}

	public static string[] GetAvailableSchematicNames()
	{
		SchematicArchives.UnpackAll();
		return Directory.GetFiles(MER.SchematicsDir, "*.json", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension).Where(x => !x.Contains('-')).ToArray();
	}

	public static string GetColoredMapName(string mapName)
	{
		if (mapName == UntitledMapName)
			return $"<color=grey><b><i>{UntitledMapName}</i></b></color>";

		bool isDirty = false;
		if (LoadedMaps.TryGetValue(mapName, out MapSchematic mapSchematic))
			isDirty = mapSchematic.IsDirty;

		return isDirty ? $"<i>{GetColoredString(mapName)}</i>" : GetColoredString(mapName);
	}

	public static string GetColoredString(string s)
	{
		// FNV-1a
		uint h = 2166136261;
		foreach (char c in s)
		{
			h ^= c;
			h *= 16777619;
		}

		h ^= h >> 16;
		h *= 0x85EBCA6B;
		h ^= h >> 13;
		h *= 0xC2B2AE35;
		h ^= h >> 16;

		float hue = (h & 0xFFFF) / 65536f;
		float sat = 0.55f + ((h >> 16) & 0xFF) / 255f * 0.35f;
		float val = 0.85f + ((h >> 24) & 0xFF) / 255f * 0.15f;

		string colorHex = ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(hue, sat, val));
		return $"<color=#{colorHex}><b>{s}</b></color>";
	}

	public static string GenerateObjectId()
	{
		string id;
		do
		{
			id = Guid.NewGuid().ToString("N").Substring(0, 8);
		}
		while (IsObjectIdUsed(id));

		return id;
	}

	public static bool IsObjectIdUsed(string id)
	{
		foreach (MapSchematic map in LoadedMaps.Values)
		{
			if (map.ContainsId(id))
				return true;
		}

		foreach (TeleportObject teleport in TeleportObject.Instances)
		{
			if (teleport != null && teleport.Id == id)
				return true;
		}

		return false;
	}
}
