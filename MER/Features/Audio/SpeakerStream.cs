using LabApi.Features.Audio;
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles;
using UnityEngine;
using SpeakerToy = AdminToys.SpeakerToy;
using SpeakerWrapper = LabApi.Features.Wrappers.SpeakerToy;

namespace MER.Features.Audio;

/// <summary>
/// The sound of one file, sent by the server to players.
/// Speakers with the same file share one stream, because every stream uses about 120 kb/s for each player who hears it.
/// </summary>
public class SpeakerStream
{
	private const float ListenersUpdateInterval = 0.2f;

	/// <summary>
	/// How far outside of the range players get the sound, because they move between updates of the listeners.
	/// </summary>
	private const float ExtraDistance = 5f;

	private static readonly Dictionary<(string Path, DateTime Date, bool Loop), SpeakerStream> Streams = [];

	private readonly (string Path, DateTime Date, bool Loop) _key;
	private readonly byte _controllerId;
	private readonly List<SpeakerToy> _speakers = [];
	private readonly HashSet<Player> _listeners = [];
	private float[]? _samples;
	private float _nextListenersUpdate;

	private SpeakerStream((string Path, DateTime Date, bool Loop) key, byte controllerId)
	{
		_key = key;
		_controllerId = controllerId;
	}

	private AudioTransmitter Transmitter => SpeakerWrapper.GetTransmitter(_controllerId);

	/// <summary>
	/// Finds an audio file in a directory. The extension is optional.
	/// </summary>
	public static bool TryGetPath(string directory, string audioFile, out string path)
	{
		// Path.Combine throws an exception if the name has invalid characters.
		string fullName = $"{directory}{Path.DirectorySeparatorChar}{audioFile}";
		path = fullName;
		if (AudioReader.Extensions.Any(x => fullName.EndsWith(x, StringComparison.OrdinalIgnoreCase)) && File.Exists(path))
			return true;

		foreach (string extension in AudioReader.Extensions)
		{
			path = fullName + extension;
			if (File.Exists(path))
				return true;
		}

		return false;
	}

	/// <summary>
	/// Checks the beginning of a file, because the whole file is read in the background, when it's too late to answer a command.
	/// </summary>
	public static bool CanPlay(string directory, string audioFile, out string error)
	{
		if (!TryGetPath(directory, audioFile, out string path))
		{
			error = $"File {audioFile} ({string.Join(", ", AudioReader.Extensions)}) does not exist in {directory}";
			return false;
		}

		try
		{
			_ = AudioReader.Read(path, 1000);
		}
		catch (Exception e)
		{
			error = $"File {Path.GetFileName(path)} can't be played. {e.Message}";
			return false;
		}

		error = string.Empty;
		return true;
	}

	/// <summary>
	/// Starts playing a file on a speaker, or joins other speakers which already play it.
	/// </summary>
	/// <returns>Null if the file can't be played. The reason is in the console.</returns>
	public static SpeakerStream? Join(SpeakerToy speaker, string directory, string audioFile, bool loop)
	{
		if (!TryGetPath(directory, audioFile, out string path))
		{
			Logger.Error($"Failed to play audio: File {audioFile} ({string.Join(", ", AudioReader.Extensions)}) does not exist in {directory}!");
			return null;
		}

		// With the date, reloading a map also loads a file that was replaced.
		(string, DateTime, bool) key = (path, File.GetLastWriteTimeUtc(path), loop);
		if (!Streams.TryGetValue(key, out SpeakerStream stream))
		{
			if (!TryGetFreeControllerId(out byte controllerId))
			{
				Logger.Error($"Failed to play audio: There are too many different sounds, so {audioFile} can't be played!");
				return null;
			}

			stream = new(key, controllerId);
			Streams.Add(key, stream);
			Timing.RunCoroutine(stream.Load());
		}
		else if (stream._samples != null && !stream.Transmitter.IsPlaying && !stream.Transmitter.IsPaused)
		{
			// The sound has already ended.
			stream.Play();
		}

		stream._speakers.Add(speaker);
		stream._nextListenersUpdate = 0f;
		speaker.NetworkControllerId = stream._controllerId;
		return stream;
	}

	public void Leave(SpeakerToy speaker)
	{
		_speakers.Remove(speaker);
		speaker.NetworkControllerId = 0;

		if (_speakers.Count > 0)
			return;

		Transmitter.Stop();
		Transmitter.ValidPlayers = null;
		Streams.Remove(_key);
	}

	// Other plugins usually start from the lowest IDs.
	private static bool TryGetFreeControllerId(out byte controllerId)
	{
		for (controllerId = byte.MaxValue; controllerId > 0; controllerId--)
		{
			byte id = controllerId;
			if (Streams.Values.All(x => x._controllerId != id) && SpeakerWrapper.List.All(x => x.ControllerId != id))
				return true;
		}

		return false;
	}

	private IEnumerator<float> Load()
	{
		float startTime = Time.time;

		// Reading a long file takes too much time for the main thread.
		Task<float[]> task = Task.Run(() => AudioReader.Read(_key.Path));
		while (!task.IsCompleted)
			yield return Timing.WaitForOneFrame;

		if (task.IsFaulted)
		{
			Logger.Error($"Failed to play audio: File {Path.GetFileName(_key.Path)} can't be read! {task.Exception.InnerException.Message}");
			yield break;
		}

		_samples = task.Result;

		// All speakers could have been destroyed in the meantime.
		if (_speakers.Count == 0)
			yield break;

		Play();

		// Animations didn't wait for the file, so skip the part that should have already been played.
		if (_speakers.Any(x => x.transform.root.GetComponentInChildren<Animator>() != null))
			Transmitter.CurrentPosition = (int)((Time.time - startTime) * AudioTransmitter.SampleRate) % _samples.Length;
	}

	private void Play()
	{
		Transmitter.ValidPlayers = IsListener;
		Transmitter.Play(_samples!, false, _key.Loop);
	}

	// It's called for every player 100 times per second.
	private bool IsListener(Player player)
	{
		if (Time.time >= _nextListenersUpdate)
		{
			_nextListenersUpdate = Time.time + ListenersUpdateInterval;
			_listeners.Clear();

			foreach (Player readyPlayer in Player.ReadyList)
			{
				if (IsInRange(readyPlayer))
					_listeners.Add(readyPlayer);
			}
		}

		return _listeners.Contains(player);
	}

	private bool IsInRange(Player player)
	{
		// They hear from the place where their camera is, not from their own position.
		if (!player.IsAlive || player.Role == RoleTypeId.Scp079)
			return true;

		foreach (SpeakerToy speaker in _speakers)
		{
			float distance = speaker.MaxDistance + ExtraDistance;
			if ((speaker.transform.position - player.Position).sqrMagnitude <= distance * distance)
				return true;
		}

		return false;
	}
}
