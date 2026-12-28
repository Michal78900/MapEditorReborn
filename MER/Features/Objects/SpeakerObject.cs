using MER.Features.Audio;
using UnityEngine;
using SpeakerToy = AdminToys.SpeakerToy;

namespace MER.Features.Objects;

/// <summary>
/// Plays an audio file on a speaker until the speaker is destroyed.
/// </summary>
public class SpeakerObject : MonoBehaviour
{
	private SpeakerToy _speaker;
	private SpeakerStream? _stream;
	private string _audioFile = string.Empty;
	private bool _loop;

	private void Awake() => _speaker = GetComponent<SpeakerToy>();

	/// <param name="audioFile">The name of a file in the Audio directory. Empty stops the sound.</param>
	/// <param name="loop">Whether to play it over and over.</param>
	public void SetAudio(string audioFile, bool loop)
	{
		// Changing other settings shouldn't play the sound from the beginning.
		if (_stream != null && audioFile == _audioFile && loop == _loop)
			return;

		Stop();
		_audioFile = audioFile;
		_loop = loop;

		if (!string.IsNullOrEmpty(audioFile))
			_stream = SpeakerStream.Join(_speaker, audioFile, loop);
	}

	private void Stop()
	{
		_stream?.Leave(_speaker);
		_stream = null;
	}

	private void OnDestroy() => Stop();
}
