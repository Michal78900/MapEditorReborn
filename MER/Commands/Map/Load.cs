using CommandSystem;
using LabApi.Features.Permissions;
using MER.Features;
using MER.Features.Audio;

namespace MER.Commands.Map;

public class Load : ICommand
{
	public string Command => "load";

	public string[] Aliases => ["l"];

	public string Description => "Loads a map";

	public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
	{
		if (!sender.HasAnyPermission($"mpr.{Command}"))
		{
			response = $"You don't have permission to execute this command. Required permission: mpr.{Command}";
			return false;
		}

		if (arguments.Count == 0)
		{
			response = "You need to provide a map name!";
			return false;
		}

		string mapName = arguments.At(0);

		try
		{
			MapUtils.LoadMap(mapName);
		}
		catch (Exception e)
		{
			response = e.Message;
			return false;
		}

		response = $"{mapName} map has been loaded!";
		foreach (string audioFile in MapUtils.LoadedMaps[mapName].Speakers.Values.Select(x => x.AudioFile).Distinct())
		{
			if (!string.IsNullOrEmpty(audioFile) && !SpeakerStream.CanPlay(MER.AudioDir, audioFile, out string error))
				response += $"\n<color=yellow>{error}</color>";
		}

		return true;
	}
}
