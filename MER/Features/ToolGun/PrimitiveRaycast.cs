using AdminToys;
using MER.Features.Objects;
using MER.Features.Serializable;
using UnityEngine;

namespace MER.Features.ToolGun;

/// <summary>
/// Finds primitives without collisions, which can't be hit by a normal raycast.
/// </summary>
internal static class PrimitiveRaycast
{
	/// <summary>
	/// Gets the closest object with a visible primitive without collisions on the way.
	/// </summary>
	/// <param name="ray">The ray, with a direction of length 1.</param>
	/// <param name="distance">How far to look. Changes to the distance of the found primitive.</param>
	public static MapEditorObject? GetClosest(Ray ray, ref float distance)
	{
		MapEditorObject? closest = null;
		foreach (MapSchematic map in MapUtils.LoadedMaps.Values)
		{
			foreach (MapEditorObject mapEditorObject in map.SpawnedObjects)
			{
				if (mapEditorObject == null)
					continue;

				foreach (PrimitiveObjectToy primitive in mapEditorObject.Primitives)
				{
					// The flags are first, because checking if an object is destroyed is slower.
					if ((primitive.PrimitiveFlags & (PrimitiveFlags.Visible | PrimitiveFlags.Collidable)) != PrimitiveFlags.Visible || primitive == null)
						continue;

					MeshRenderer renderer = primitive._renderer;
					Matrix4x4 toLocal = renderer.worldToLocalMatrix;
					if (!TryHit(toLocal.MultiplyPoint3x4(ray.origin), toLocal.MultiplyVector(ray.direction), renderer.localBounds, out float hitDistance) || hitDistance >= distance)
						continue;

					distance = hitDistance;
					closest = mapEditorObject;
				}
			}
		}

		return closest;
	}

	/// <summary>
	/// Checks the box around a primitive. Like in a normal raycast, a box with the start of the ray inside is skipped, so big primitives (e.g. fog) don't cover everything.
	/// </summary>
	private static bool TryHit(Vector3 origin, Vector3 direction, Bounds bounds, out float distance)
	{
		distance = float.NegativeInfinity;
		float end = float.PositiveInfinity;
		Vector3 min = bounds.min;
		Vector3 max = bounds.max;
		for (int i = 0; i < 3; i++)
		{
			if (Mathf.Abs(direction[i]) < 1e-6f)
			{
				if (origin[i] < min[i] || origin[i] > max[i])
					return false;

				continue;
			}

			float first = (min[i] - origin[i]) / direction[i];
			float second = (max[i] - origin[i]) / direction[i];
			distance = Mathf.Max(distance, Mathf.Min(first, second));
			end = Mathf.Min(end, Mathf.Max(first, second));
		}

		return distance >= 0f && distance <= end;
	}
}
