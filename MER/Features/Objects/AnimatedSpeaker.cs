using UnityEngine;
using SpeakerToy = AdminToys.SpeakerToy;

namespace MER.Features.Objects;

/// <summary>
/// Sends the volume and range of an animated speaker to players.
/// An Animator changes the <see cref="AudioSource"/> component on the server, but players only receive the values of the <see cref="SpeakerToy"/>.
/// </summary>
public class AnimatedSpeaker : MonoBehaviour
{
	private SpeakerToy _toy;
	private AudioSource _source;

	private float _volume;
	private float _minDistance;
	private float _maxDistance;

	private void Awake()
	{
		_toy = GetComponent<SpeakerToy>();
		_source = GetComponent<AudioSource>();

		// By default the game sends changes of a toy at most every 0.1 s, so fast animations would be delayed.
		_toy.syncInterval = 0f;

		// The game keeps the volume outside of the AudioSource.
		_source.volume = _toy.Volume;
		_source.minDistance = _toy.MinDistance;
		_source.maxDistance = _toy.MaxDistance;

		_volume = _source.volume;
		_minDistance = _source.minDistance;
		_maxDistance = _source.maxDistance;
	}

	// Only the values changed by the animation are sent, so other plugins can still change the rest.
	private void LateUpdate()
	{
		if (_source.volume != _volume)
			_toy.NetworkVolume = _volume = _source.volume;

		if (_source.minDistance != _minDistance)
			_toy.NetworkMinDistance = _minDistance = _source.minDistance;

		if (_source.maxDistance != _maxDistance)
			_toy.NetworkMaxDistance = _maxDistance = _source.maxDistance;
	}
}
