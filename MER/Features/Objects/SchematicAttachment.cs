using Mirror;
using UnityEngine;

namespace MER.Features.Objects;

/// <summary>
/// Keeps an object at the place of a schematic block without making it a child of the schematic.
/// Used for objects that only send their local position to players when they spawn (e.g. lockers, doors).
/// As children they would appear in the wrong place.
/// </summary>
public class SchematicAttachment : MonoBehaviour
{
	/// <summary>
	/// For how long the block has to stand still before the object is spawned again in the new place.
	/// </summary>
	private const float RespawnDelay = 0.5f;

	private Vector3 _position;
	private Quaternion _rotation;
	private Vector3 _scale;
	private float _respawnTime;
	private bool _moved;

	/// <summary>
	/// Gets the schematic this object belongs to.
	/// </summary>
	public SchematicObject Schematic { get; private set; }

	/// <summary>
	/// Gets the schematic block transform which this object follows.
	/// </summary>
	public Transform Block { get; private set; }

	public SchematicAttachment Init(SchematicObject schematic, Transform block)
	{
		Schematic = schematic;
		Block = block;

		SaveBlockTransform();
		ApplyBlockTransform();

		return this;
	}

	private void Update()
	{
		if (Block == null)
		{
			NetworkServer.Destroy(gameObject);
			return;
		}

		if (Block.position != _position || Block.rotation != _rotation || Block.lossyScale != _scale)
		{
			SaveBlockTransform();
			_respawnTime = Time.time + RespawnDelay;
			_moved = true;
			return;
		}

		if (!_moved || Time.time < _respawnTime)
			return;

		_moved = false;
		ApplyBlockTransform();

		NetworkServer.UnSpawn(gameObject);
		NetworkServer.Spawn(gameObject);
	}

	private void SaveBlockTransform()
	{
		_position = Block.position;
		_rotation = Block.rotation;
		_scale = Block.lossyScale;
	}

	private void ApplyBlockTransform()
	{
		transform.SetPositionAndRotation(_position, _rotation);
		transform.localScale = _scale;

		if (TryGetComponent(out LockerItemScale itemScale))
			itemScale.UpdateScale();
	}
}
