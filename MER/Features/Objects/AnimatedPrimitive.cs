using AdminToys;
using UnityEngine;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;

namespace MER.Features.Objects;

/// <summary>
/// Sends the values of an animated primitive to players.
/// An Animator changes the color directly in the <see cref="PrimitiveObjectToy"/>, without telling players about it.
/// It can't change <see cref="PrimitiveFlags"/>, so it turns the renderer and the collider on and off instead.
/// </summary>
public class AnimatedPrimitive : MonoBehaviour
{
	private PrimitiveObjectToy _toy;
	private MeshRenderer _renderer;
	private Collider? _collider;

	private Color _color;
	private bool _visible;
	private bool _collidable;

	private void Awake()
	{
		_toy = GetComponent<PrimitiveObjectToy>();
		_renderer = _toy._renderer;

		// By default the game sends changes of a toy at most every 0.1 s, so fast animations would be delayed.
		_toy.syncInterval = 0f;

		// Keep this collider, because the game replaces it in Start and an Animator only finds components which exist when it is added.
		if (_toy._collider == null)
			_toy.SetPrimitive(default, _toy.PrimitiveType);

		_collider = _toy._collider;
		_toy._collider = null;

		_color = _toy.MaterialColor;
		_visible = _toy.PrimitiveFlags.HasFlag(PrimitiveFlags.Visible);
		_collidable = _toy.PrimitiveFlags.HasFlag(PrimitiveFlags.Collidable);
	}

	private void Start()
	{
		// The game has just created its own collider.
		Destroy(_toy._collider);
		_toy._collider = _collider;
	}

	// Only the values changed by the animation are sent, so other plugins can still change the rest.
	private void LateUpdate()
	{
		if (_toy.MaterialColor != _color)
		{
			Color color = _toy.MaterialColor;

			// The value has to be different when it is set, otherwise it isn't sent.
			_toy.MaterialColor = _color;
			_toy.NetworkMaterialColor = _color = color;
		}

		if (_renderer.enabled != _visible)
		{
			_visible = _renderer.enabled;
			SetFlag(PrimitiveFlags.Visible, _visible);
		}

		if (_collider != null && _collider.enabled != _collidable)
		{
			_collidable = _collider.enabled;
			SetFlag(PrimitiveFlags.Collidable, _collidable);
		}
	}

	private void SetFlag(PrimitiveFlags flag, bool value) =>
		_toy.NetworkPrimitiveFlags = value ? _toy.PrimitiveFlags | flag : _toy.PrimitiveFlags & ~flag;
}
