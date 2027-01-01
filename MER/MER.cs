global using Logger = LabApi.Features.Console.Logger;

using HarmonyLib;
using InventorySystem;
using LabApi.Events.CustomHandlers;
using LabApi.Features;
using LabApi.Loader.Features.Paths;
using LabApi.Loader.Features.Plugins;
using MEC;
using MER.Configs;
using MER.Events.Handlers.Internal;
using MER.Features;

namespace MER;

public class MER : Plugin<Config>
{
	private Harmony _harmony;
	private FileSystemWatcher _mapFileSystemWatcher;

	public static MER Singleton { get; private set; }

	/// <summary>
	/// Gets the MapEditorReborn parent folder path.
	/// </summary>
	public static string PluginDir { get; private set; }

	/// <summary>
	/// Gets the folder path in which the maps are stored.
	/// </summary>
	public static string MapsDir { get; private set; }

	/// <summary>
	/// Gets the folder path in which the schematics are stored.
	/// </summary>
	public static string SchematicsDir { get; private set; }

	/// <summary>
	/// Gets the folder path in which the sounds of speakers are stored.
	/// </summary>
	public static string AudioDir { get; private set; }

	public GenericEventsHandler GenericEventsHandler { get; } = new();

	public ToolGunEventsHandler ToolGunEventsHandler { get; } = new();

	public ActionOnEventHandlers AcionOnEventHandlers { get; } = new();

	public PickupEventsHandler PickupEventsHandler { get; } = new();

	public InteractableEventsHandler InteractableEventsHandler { get; } = new();

	public override void Enable()
	{
		Singleton = this;

		PluginDir = Path.Combine(PathManager.Configs.FullName, "MER");
		MapsDir = Path.Combine(PluginDir, "Maps");
		SchematicsDir = Path.Combine(PluginDir, "Schematics");
		AudioDir = Path.Combine(PluginDir, "Audio");

		if (!Directory.Exists(PluginDir))
		{
			Logger.Warn("Plugin directory does not exist. Creating...");
			Directory.CreateDirectory(PluginDir);
		}

		if (!Directory.Exists(MapsDir))
		{
			Logger.Warn("Maps directory does not exist. Creating...");
			Directory.CreateDirectory(MapsDir);
		}

		if (!Directory.Exists(SchematicsDir))
		{
			Logger.Warn("Schematics directory does not exist. Creating...");
			Directory.CreateDirectory(SchematicsDir);
		}

		if (!Directory.Exists(AudioDir))
		{
			Logger.Warn("Audio directory does not exist. Creating...");
			Directory.CreateDirectory(AudioDir);
		}

		SchematicArchives.UnpackAll();

		CustomHandlersManager.RegisterEventsHandler(GenericEventsHandler);
		CustomHandlersManager.RegisterEventsHandler(ToolGunEventsHandler);
		CustomHandlersManager.RegisterEventsHandler(AcionOnEventHandlers);
		CustomHandlersManager.RegisterEventsHandler(PickupEventsHandler);
		CustomHandlersManager.RegisterEventsHandler(InteractableEventsHandler);
		InventoryExtensions.OnItemRemoved += ToolGunEventsHandler.OnItemRemoved;

		_harmony = new Harmony($"michal78900.mapEditorReborn-{DateTime.Now.Ticks}");
		_harmony.PatchAll();

		if (Config!.EnableFileSystemWatcher)
		{
			_mapFileSystemWatcher = new FileSystemWatcher(MapsDir)
			{
				NotifyFilter = NotifyFilters.LastWrite,
				Filter = "*.yml",
				EnableRaisingEvents = true,
			};

			_mapFileSystemWatcher.Changed += OnMapFileChanged;

			Logger.Debug("FileSystemWatcher enabled!");
		}
	}

	private void OnMapFileChanged(object _, FileSystemEventArgs ev)
	{
		string mapName = ev.Name.Split('.')[0];
		if (!MapUtils.LoadedMaps.ContainsKey(mapName))
			return;

		Timing.CallDelayed(0.01f, () =>
		{
			try
			{
				MapUtils.LoadMap(mapName);
			}
			catch (Exception e)
			{
				Logger.Error(e);
			}
		});
	}

	public override void Disable()
	{
		Singleton = null!;

		CustomHandlersManager.UnregisterEventsHandler(GenericEventsHandler);
		CustomHandlersManager.UnregisterEventsHandler(ToolGunEventsHandler);
		CustomHandlersManager.UnregisterEventsHandler(AcionOnEventHandlers);
		CustomHandlersManager.UnregisterEventsHandler(PickupEventsHandler);
		CustomHandlersManager.UnregisterEventsHandler(InteractableEventsHandler);
		InventoryExtensions.OnItemRemoved -= ToolGunEventsHandler.OnItemRemoved;

		_harmony.UnpatchAll(_harmony.Id);
		_mapFileSystemWatcher?.Dispose();
	}

	public override string Name => "MER";

	public override string Description => "MER LabAPI";

	public override string Author => "Michal78900";

	public override Version Version => new Version(2026, 12, 31, 1);

	public override Version RequiredApiVersion => new Version(LabApiProperties.CompiledVersion);
}
