using UnityEngine;
using LightSourceToy = AdminToys.LightSourceToy;

namespace MER.Features.Objects;

/// <summary>
/// Sends the values of an animated light to players.
/// An Animator changes the <see cref="Light"/> component on the server, but players only receive the values of the <see cref="LightSourceToy"/>.
/// </summary>
public class AnimatedLight : MonoBehaviour
{
	private LightSourceToy _toy;
	private Light _light;

	private Color _color;
	private float _intensity;
	private float _range;
	private float _spotAngle;
	private float _innerSpotAngle;
	private float _shadowStrength;

	private void Awake()
	{
		_toy = GetComponent<LightSourceToy>();
		_light = _toy._light;

		// By default the game sends changes of a toy at most every 0.1 s, so fast animations would be delayed.
		_toy.syncInterval = 0f;

		// The game doesn't apply values which are the same as the toy's defaults, and the light in the prefab has different ones.
		_light.type = _toy.LightType;
		_light.color = _toy.LightColor;
		_light.intensity = _toy.LightIntensity;
		_light.range = _toy.LightRange;
		_light.spotAngle = _toy.SpotAngle;
		_light.innerSpotAngle = _toy.InnerSpotAngle;
		_light.shadowStrength = _toy.ShadowStrength;

		_color = _light.color;
		_intensity = _light.intensity;
		_range = _light.range;
		_spotAngle = _light.spotAngle;
		_innerSpotAngle = _light.innerSpotAngle;
		_shadowStrength = _light.shadowStrength;
	}

	// Only the values changed by the animation are sent, so other plugins can still change the rest.
	private void LateUpdate()
	{
		if (_light.color != _color)
			_toy.NetworkLightColor = _color = _light.color;

		if (_light.intensity != _intensity)
			_toy.NetworkLightIntensity = _intensity = _light.intensity;

		if (_light.range != _range)
			_toy.NetworkLightRange = _range = _light.range;

		if (_light.spotAngle != _spotAngle)
			_toy.NetworkSpotAngle = _spotAngle = _light.spotAngle;

		if (_light.innerSpotAngle != _innerSpotAngle)
			_toy.NetworkInnerSpotAngle = _innerSpotAngle = _light.innerSpotAngle;

		if (_light.shadowStrength != _shadowStrength)
			_toy.NetworkShadowStrength = _shadowStrength = _light.shadowStrength;
	}
}
