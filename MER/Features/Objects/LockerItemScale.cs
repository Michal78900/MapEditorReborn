using MapGeneration.Distributors;
using UnityEngine;

namespace MER.Features.Objects;

/// <summary>
/// Keeps items at their normal size in a scaled locker.
/// The game makes items children of the locker, but players only get their local scale.
/// Without this, items in a locker that is twice as big would look twice as small.
/// </summary>
public class LockerItemScale : MonoBehaviour
{
	private readonly List<Transform> _spawnpoints = [];

	/// <summary>
	/// Must be called before the game fills the locker.
	/// </summary>
	public LockerItemScale Init(Locker locker)
	{
		foreach (LockerChamber chamber in locker.Chambers)
		{
			chamber.Spawnpoint = CreateSpawnpoint(chamber.Spawnpoint);

			for (int i = 0; i < chamber._spawnpoints.Length; i++)
				chamber._spawnpoints[i] = CreateSpawnpoint(chamber._spawnpoints[i]);

			if (chamber is not PrecisionLockerChamber precisionChamber)
				continue;

			for (int i = 0; i < precisionChamber._spawnpointOverrides.Length; i++)
				precisionChamber._spawnpointOverrides[i].Spawnpoint = CreateSpawnpoint(precisionChamber._spawnpointOverrides[i].Spawnpoint);
		}

		return this;
	}

	/// <summary>
	/// Must be called every time the scale of the locker changes.
	/// </summary>
	public void UpdateScale()
	{
		foreach (Transform spawnpoint in _spawnpoints)
		{
			Vector3 scale = spawnpoint.parent.lossyScale;
			spawnpoint.localScale = new Vector3(Invert(scale.x), Invert(scale.y), Invert(scale.z));
		}
	}

	// The original spawnpoint can't be scaled, because it can have other children.
	private Transform? CreateSpawnpoint(Transform? original)
	{
		if (original == null)
			return null;

		Transform spawnpoint = new GameObject("Item Spawnpoint").transform;
		spawnpoint.SetParent(original, false);
		_spawnpoints.Add(spawnpoint);

		return spawnpoint;
	}

	private static float Invert(float value) => value == 0f ? 1f : 1f / value;
}
