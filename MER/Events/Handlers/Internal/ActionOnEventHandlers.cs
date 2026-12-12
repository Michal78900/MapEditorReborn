using System.Text.RegularExpressions;
using LabApi.Events.Arguments.WarheadEvents;
using LabApi.Events.CustomHandlers;
using LabApi.Features.Wrappers;
using MEC;
using NorthwoodLib.Pools;
using MER.Configs;
using MER.Features;

namespace MER.Events.Handlers.Internal;

public class ActionOnEventHandlers : CustomEventsHandler
{
	private static Config Config => MER.Singleton.Config!;

	public override void OnServerWaitingForPlayers() => Timing.CallDelayed(0.1f, () => HandleActionList(Config.OnWaitingForPlayers));
	public override void OnServerRoundStarted() => HandleActionList(Config.OnRoundStarted);
	public override void OnServerLczDecontaminationStarted() => HandleActionList(Config.OnLczDecontaminationStarted);
	public override void OnWarheadStarted(WarheadStartedEventArgs ev) => HandleActionList(Config.OnWarheadStarted);
	public override void OnWarheadStopped(WarheadStoppedEventArgs ev) => HandleActionList(Config.OnWarheadStopped);
	public override void OnWarheadDetonated(WarheadDetonatedEventArgs ev) => HandleActionList(Config.OnWarheadDetonated);

	private static void HandleActionList(List<string> list)
	{
		foreach (string element in list)
		{
			string[] actionSplit = element.Split([':'], 2);
			if (actionSplit.Length < 2)
			{
				Logger.Error($"Invalid action \"{element}\". Expected \"action:argument\".");
				continue;
			}

			string action = actionSplit[0];
			string argument = actionSplit[1];

			switch (action.ToLowerInvariant())
			{
				case "load":
				case "l":
					{
						List<string> allMaps = ListPool<string>.Shared.Rent(Directory.GetFiles(MER.MapsDir).Select(Path.GetFileNameWithoutExtension));
						HandleMaps(argument, allMaps, x => MapUtils.LoadMap(x));
						ListPool<string>.Shared.Return(allMaps);
						continue;
					}

				case "unload":
				case "unl":
					{
						List<string> allMaps = ListPool<string>.Shared.Rent(MapUtils.LoadedMaps.Keys);
						HandleMaps(argument, allMaps, x => MapUtils.UnloadMap(x));
						ListPool<string>.Shared.Return(allMaps);
						continue;
					}

				case "console":
				case "cs":
					{
						Server.RunCommand(argument);
						continue;
					}

				default:
					{
						Logger.Error($"Unknown action: {action}");
						continue;
					}
			}
		}
	}

	private static void HandleMaps(string argument, List<string> allMaps, Action<string> action)
	{
		foreach (string group in argument.Split(','))
		{
			string[] options = group.Split(["||"], StringSplitOptions.None).Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
			if (options.Length == 0)
				continue;

			string pattern = WildCardToRegular(options.RandomItem());
			foreach (string mapName in allMaps)
			{
				if (Regex.IsMatch(mapName, pattern))
					action(mapName);
			}
		}
	}

	private static string WildCardToRegular(string value) => "^" + Regex.Escape(value).Replace("\\?", ".").Replace("\\*", ".*") + "$";
}
