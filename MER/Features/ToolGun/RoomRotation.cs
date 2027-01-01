using UnityEngine;

namespace MER.Features.ToolGun;

/// <summary>
/// Rotates objects around the axes of their room, the same ones that the HUD displays at the crosshair.
/// </summary>
/// <remarks>
/// It doesn't use <see cref="Quaternion"/>, because its angles are inaccurate when X is close to 90, e.g. 89.98 instead of 90.
/// </remarks>
internal static class RoomRotation
{
	private const double Deg2Rad = Math.PI / 180;

	public static Vector3 AroundX(Vector3 rotation, float angle)
	{
		double[] m = GetMatrix(rotation);
		RotateRows(m, 1, 2, angle);
		return GetAngles(m, rotation);
	}

	public static Vector3 AroundY(Vector3 rotation, float angle)
	{
		rotation.y = Mathf.Repeat(rotation.y + angle, 360f);
		return rotation;
	}

	public static Vector3 AroundZ(Vector3 rotation, float angle)
	{
		double[] m = GetMatrix(rotation);
		RotateRows(m, 0, 1, angle);
		return GetAngles(m, rotation);
	}

	// Three rows of three numbers. Unity rotates around Z first, then X and Y.
	private static double[] GetMatrix(Vector3 rotation)
	{
		double sinX = Math.Sin(rotation.x * Deg2Rad), cosX = Math.Cos(rotation.x * Deg2Rad);
		double sinY = Math.Sin(rotation.y * Deg2Rad), cosY = Math.Cos(rotation.y * Deg2Rad);
		double sinZ = Math.Sin(rotation.z * Deg2Rad), cosZ = Math.Cos(rotation.z * Deg2Rad);

		return
		[
			cosY * cosZ + sinY * sinX * sinZ, sinY * sinX * cosZ - cosY * sinZ, sinY * cosX,
			cosX * sinZ, cosX * cosZ, -sinX,
			cosY * sinX * sinZ - sinY * cosZ, sinY * sinZ + cosY * sinX * cosZ, cosY * cosX,
		];
	}

	private static void RotateRows(double[] m, int first, int second, float angle)
	{
		double sin = Math.Sin(angle * Deg2Rad), cos = Math.Cos(angle * Deg2Rad);
		for (int i = 0; i < 3; i++)
		{
			double a = m[first * 3 + i];
			double b = m[second * 3 + i];
			m[first * 3 + i] = cos * a - sin * b;
			m[second * 3 + i] = sin * a + cos * b;
		}
	}

	private static Vector3 GetAngles(double[] m, Vector3 previous)
	{
		double cosX = Math.Sqrt(m[3] * m[3] + m[4] * m[4]);
		double x = Math.Atan2(-m[5], cosX) / Deg2Rad;

		// When X is 90 or -90, Y and Z rotate around the same axis, so Z can stay as it was.
		if (cosX < 1e-6)
			return Normalize(x, Math.Atan2(-m[6], m[0]) / Deg2Rad + Math.Sign(x) * previous.z, previous.z);

		Vector3 angles = Normalize(x, Math.Atan2(m[2], m[8]) / Deg2Rad, Math.Atan2(m[3], m[4]) / Deg2Rad);

		// The same rotation can be written in two ways. The one closer to the old angles is easier to read, e.g. (105, 0, 0) after (90, 0, 0), not (75, 180, 180).
		Vector3 other = Normalize(180 - angles.x, angles.y + 180, angles.z + 180);
		return GetDifference(other, previous) < GetDifference(angles, previous) ? other : angles;
	}

	private static Vector3 Normalize(double x, double y, double z) => new(Normalize(x), Normalize(y), Normalize(z));

	private static float Normalize(double angle) => Mathf.Repeat((float)Math.Round(angle, 4), 360f);

	private static float GetDifference(Vector3 a, Vector3 b) => Mathf.Abs(Mathf.DeltaAngle(a.x, b.x)) + Mathf.Abs(Mathf.DeltaAngle(a.y, b.y)) + Mathf.Abs(Mathf.DeltaAngle(a.z, b.z));
}
