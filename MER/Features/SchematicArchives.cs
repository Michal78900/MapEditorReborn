using System.IO.Compression;

namespace MER.Features;

/// <summary>
/// Unpacks .zip files from the directory with schematics.
/// </summary>
public static class SchematicArchives
{
	// Files that couldn't be unpacked. They are tried again only after they change, for example when uploading ends,
	// or after one of the newer directories that were in their way is deleted.
	private static readonly Dictionary<string, (DateTime Date, List<string> NewerDirectories)> _skippedArchives = [];

	/// <summary>
	/// Unpacks every new .zip file. Files that were unpacked are deleted.
	/// </summary>
	public static void UnpackAll()
	{
		foreach (string path in Directory.GetFiles(MER.SchematicsDir, "*.zip"))
		{
			DateTime date = File.GetLastWriteTimeUtc(path);
			if (_skippedArchives.TryGetValue(path, out (DateTime Date, List<string> NewerDirectories) skipped) && skipped.Date == date && skipped.NewerDirectories.All(Directory.Exists))
				continue;

			List<string> newerDirectories = new();

			try
			{
				Unpack(path, date, newerDirectories);

				if (newerDirectories.Count == 0)
				{
					File.Delete(path);
					continue;
				}
			}
			catch (Exception e)
			{
				Logger.Error($"Failed to unpack {Path.GetFileName(path)}: {e.Message}");
			}

			_skippedArchives[path] = (date, newerDirectories);
		}
	}

	// Schematics that are older than their existing directories aren't unpacked, and these directories are added to the list.
	private static void Unpack(string archivePath, DateTime archiveDate, List<string> newerDirectories)
	{
		string archiveName = Path.GetFileName(archivePath);

		// It has to be on the same disk as schematics, because directories are moved from it.
		string temporaryPath = Path.Combine(MER.SchematicsDir, $".unpacking-{Guid.NewGuid():N}");

		try
		{
			try
			{
				ZipFile.ExtractToDirectory(archivePath, temporaryPath);
			}
			catch (InvalidDataException e)
			{
				throw new InvalidDataException("The file is damaged or is still being uploaded.", e);
			}

			string[] jsonPaths = GetSchematicJsonPaths(temporaryPath);
			if (jsonPaths.Length == 0)
				throw new InvalidDataException("There is no schematic inside.");

			if (jsonPaths.Select(Path.GetDirectoryName).Distinct().Count() != jsonPaths.Length)
				throw new InvalidDataException("Every schematic has to be in its own directory.");

			foreach (string jsonPath in jsonPaths)
			{
				// The archive can have a different name than the schematic, for example when it was downloaded twice.
				string schematicName = Path.GetFileNameWithoutExtension(jsonPath);
				string schematicPath = Path.Combine(MER.SchematicsDir, schematicName);

				if (Directory.Exists(schematicPath) && GetLastChange(schematicPath) > archiveDate)
				{
					Logger.Warn($"{schematicName} from {archiveName} was not unpacked, because the {schematicName} directory is newer. Delete one of them.");
					newerDirectories.Add(schematicPath);
					continue;
				}

				string newPath = Path.GetDirectoryName(jsonPath);

				// Dates inside of archives don't have a time zone, so files from another one could look newer than the next archive.
				foreach (string file in Directory.GetFiles(newPath))
					File.SetLastWriteTimeUtc(file, archiveDate);

				Replace(schematicPath, newPath, $"{temporaryPath}-old");
				Logger.Info($"{schematicName} has been unpacked from {archiveName}.");
			}
		}
		finally
		{
			if (Directory.Exists(temporaryPath))
				Directory.Delete(temporaryPath, true);
		}
	}

	private static string[] GetSchematicJsonPaths(string path) => Directory.GetFiles(path, "*.json", SearchOption.AllDirectories)
		.Where(x => !x.EndsWith("-Rigidbodies.json") && !x.EndsWith("-Teleports.json") && !Path.GetFileName(x).StartsWith("."))
		.ToArray();

	private static DateTime GetLastChange(string path) => Directory.GetFiles(path).Select(File.GetLastWriteTimeUtc).DefaultIfEmpty().Max();

	private static void Replace(string schematicPath, string newPath, string oldPath)
	{
		if (!Directory.Exists(schematicPath))
		{
			Directory.Move(newPath, schematicPath);
			return;
		}

		Directory.Move(schematicPath, oldPath);

		try
		{
			Directory.Move(newPath, schematicPath);
		}
		catch
		{
			Directory.Move(oldPath, schematicPath);
			throw;
		}

		Directory.Delete(oldPath, true);
	}
}
