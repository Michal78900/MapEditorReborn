using AdminToys;
using HarmonyLib;
using LabApi.Features.Wrappers;
using MER.Features.Extensions;
using MER.Features.Objects;
using Mirror;
using NorthwoodLib.Pools;
using UnityEngine;
using Object = UnityEngine.Object;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;

namespace MER.Features.ToolGun;

/// <summary>
/// Shows a player where they aim with the tool gun: a dot in that place and a frame around the object to select or delete. Other players don't see it.
/// </summary>
internal sealed class AimMarker(Player player)
{
	/// <summary>
	/// How often the object is measured again while the player aims at it. Schematics are measured only once, because it takes too long for the big ones.
	/// </summary>
	private const float MeasureInterval = 1f;

	/// <summary>
	/// Models from the game are smaller. Parts of garage doors can be left far away on the server.
	/// </summary>
	private const float MaxModelDistance = 15f;

	// Values above 1 make the colors visible in dark rooms.
	private static readonly Color CreateColor = new(0f, 5f, 0f);
	private static readonly Color SelectColor = new(5f, 3.5f, 0f);
	private static readonly Color DeleteColor = new(5f, 0f, 0f);
	private static readonly Color NoModeColor = new(5f, 5f, 5f);

	private static readonly Action<NetworkIdentity, NetworkConnectionToClient> AddObserver =
		AccessTools.MethodDelegate<Action<NetworkIdentity, NetworkConnectionToClient>>(AccessTools.Method(typeof(NetworkIdentity), "AddObserver"));

	private readonly PrimitiveObjectToy[] _edges = new PrimitiveObjectToy[12];

	private PrimitiveObjectToy? _dot;
	private PrimitiveObjectToy? _frame;

	private Transform? _target;
	private Vector3 _targetScale;
	private Bounds _targetBounds;
	private float _nextMeasure;
	private float _thickness;

	/// <summary>
	/// It should be called every frame.
	/// </summary>
	/// <param name="toolGun">The tool gun in the player's hand.</param>
	public void Update(ToolGunItem? toolGun)
	{
		if (toolGun == null || !ToolGunHandler.Raycast(player, out RaycastHit hit))
		{
			Hide(_dot);
			Hide(_frame);
			return;
		}

		Color color = toolGun switch
		{
			{ CreateMode: true } => CreateColor,
			{ SelectMode: true } => SelectColor,
			{ DeleteMode: true } => DeleteColor,
			_ => NoModeColor,
		};

		UpdateDot(hit, color);

		if (toolGun is { SelectMode: true } or { DeleteMode: true } && ToolGunHandler.TryGetMapObject(hit.transform, out MapEditorObject mapEditorObject) && mapEditorObject != null)
			UpdateFrame(hit, mapEditorObject, color);
		else
			Hide(_frame);
	}

	public void Destroy()
	{
		if (_dot != null)
			NetworkServer.Destroy(_dot.gameObject);

		if (_frame != null)
			NetworkServer.Destroy(_frame.gameObject);
	}

	private void UpdateDot(RaycastHit hit, Color color)
	{
		if (_dot == null)
		{
			_dot = Create(PrimitiveToyType.Sphere, PrimitiveFlags.Visible);
			_dot.transform.position = hit.point;
			Spawn(_dot);
		}

		// Looks the same from every distance.
		_dot.transform.position = hit.point;
		_dot.transform.localScale = Vector3.one * Mathf.Max(hit.distance * 0.01f, 0.01f);
		_dot.NetworkMaterialColor = color;
	}

	private void UpdateFrame(RaycastHit hit, MapEditorObject mapEditorObject, Color color)
	{
		if (_frame == null)
			CreateFrame();

		// Objects without a model are selected by their indicators.
		Transform target = hit.transform.TryGetComponentInParent(out IndicatorObject indicator) ? indicator.transform : mapEditorObject.transform;
		_frame!.transform.SetPositionAndRotation(target.position, target.rotation);
		_frame.transform.localScale = Vector3.one;

		// Thicker edges stay visible from far away.
		float thickness = Mathf.Min(Mathf.Ceil(hit.distance / 4f), 4f) * 0.015f;
		bool isMeasured = target == _target && target.lossyScale == _targetScale && Time.time < _nextMeasure;
		if (!isMeasured)
		{
			_target = target;
			_targetScale = target.lossyScale;
			_targetBounds = GetBounds(target);
			_nextMeasure = target.TryGetComponent(out SchematicObject _) ? float.PositiveInfinity : Time.time + MeasureInterval;
		}

		if (!isMeasured || thickness != _thickness)
		{
			_thickness = thickness;
			SetFrameSize(_targetBounds, thickness);
		}

		foreach (PrimitiveObjectToy edge in _edges)
			edge.NetworkMaterialColor = color;
	}

	private void CreateFrame()
	{
		_frame = Create(PrimitiveToyType.Cube, PrimitiveFlags.None);
		for (int i = 0; i < _edges.Length; i++)
		{
			_edges[i] = Create(PrimitiveToyType.Cube, PrimitiveFlags.Visible);
			_edges[i].transform.SetParent(_frame.transform, false);
		}

		Spawn(_frame);
		foreach (PrimitiveObjectToy edge in _edges)
			Spawn(edge);

		_target = null;
	}

	private void SetFrameSize(Bounds bounds, float thickness)
	{
		// Without it, the edges would be hidden inside of the object.
		bounds.Expand(thickness);

		for (int i = 0; i < _edges.Length; i++)
		{
			// Four edges along each axis.
			int axis = i / 4;
			Vector3 side = Vector3.zero;
			side[(axis + 1) % 3] = i % 2 == 0 ? -1f : 1f;
			side[(axis + 2) % 3] = i % 4 < 2 ? -1f : 1f;

			Vector3 scale = Vector3.one * thickness;
			scale[axis] += bounds.size[axis];

			_edges[i].transform.localPosition = bounds.center + Vector3.Scale(bounds.extents, side);
			_edges[i].transform.localScale = scale;
		}
	}

	/// <summary>
	/// Gets the size of everything the object consists of, relative to its position and rotation.
	/// </summary>
	private static Bounds GetBounds(Transform target)
	{
		Matrix4x4 toTarget = Matrix4x4.TRS(target.position, target.rotation, Vector3.one).inverse;
		Bounds? bounds = null;
		bool isSchematic = target.TryGetComponent(out SchematicObject schematic);
		AddColliders(target, toTarget, isSchematic ? float.PositiveInfinity : MaxModelDistance, ref bounds);

		if (isSchematic)
		{
			AddRenderers(target, toTarget, ref bounds);

			// Lockers and doors are kept outside of their schematic.
			foreach (SchematicAttachment attachment in Object.FindObjectsByType<SchematicAttachment>(FindObjectsSortMode.None))
			{
				if (attachment.Schematic == schematic)
					AddColliders(attachment.transform, toTarget, MaxModelDistance, ref bounds);
			}
		}
		else if (bounds == null)
		{
			AddRenderers(target, toTarget, ref bounds);
		}

		return bounds ?? new Bounds(Vector3.zero, Vector3.one * 0.5f);
	}

	private static void AddRenderers(Transform parent, Matrix4x4 toTarget, ref Bounds? bounds)
	{
		List<Renderer> renderers = ListPool<Renderer>.Shared.Rent();
		parent.GetComponentsInChildren(renderers);
		foreach (Renderer renderer in renderers)
		{
			if (renderer.enabled && renderer is MeshRenderer)
				AddBounds(toTarget * renderer.transform.localToWorldMatrix, renderer.localBounds, ref bounds);
		}

		ListPool<Renderer>.Shared.Return(renderers);
	}

	private static void AddColliders(Transform parent, Matrix4x4 toTarget, float maxDistance, ref Bounds? bounds)
	{
		List<Collider> colliders = ListPool<Collider>.Shared.Rent();
		parent.GetComponentsInChildren(colliders);
		foreach (Collider collider in colliders)
		{
			if (!collider.enabled || collider.isTrigger || Vector3.Distance(collider.transform.position, parent.position) > maxDistance)
				continue;

			Matrix4x4 matrix = toTarget * collider.transform.localToWorldMatrix;
			if (collider is BoxCollider box)
				AddBounds(matrix, new Bounds(box.center, box.size), ref bounds);
			else if (collider is MeshCollider mesh && mesh.sharedMesh != null)
				AddBounds(matrix, mesh.sharedMesh.bounds, ref bounds);
		}

		ListPool<Collider>.Shared.Return(colliders);
	}

	private static void AddBounds(Matrix4x4 matrix, Bounds local, ref Bounds? bounds)
	{
		// Some colliders in the game have a negative size.
		Vector3 extents = Vector3.zero;
		for (int i = 0; i < 3; i++)
			extents[i] = Mathf.Abs(matrix[i, 0] * local.extents.x) + Mathf.Abs(matrix[i, 1] * local.extents.y) + Mathf.Abs(matrix[i, 2] * local.extents.z);

		Bounds added = new(matrix.MultiplyPoint3x4(local.center), extents * 2f);
		if (bounds is Bounds current)
			added.Encapsulate(current);

		bounds = added;
	}

	private static PrimitiveObjectToy Create(PrimitiveToyType type, PrimitiveFlags flags)
	{
		PrimitiveObjectToy primitive = Object.Instantiate(PrefabManager.PrimitiveObject);
		primitive.NetworkPrimitiveType = type;
		primitive.NetworkPrimitiveFlags = flags;
		primitive.NetworkMovementSmoothing = 0;

		// By default, changes are sent every 0.1 s.
		primitive.syncInterval = 0f;
		return primitive;
	}

	private void Spawn(PrimitiveObjectToy primitive)
	{
		// Hidden from everyone, except for players added by hand.
		primitive.netIdentity.visible = Visibility.ForceHidden;
		NetworkServer.Spawn(primitive.gameObject);
		AddObserver(primitive.netIdentity, player.ReferenceHub.connectionToClient);
	}

	// Costs one change, no matter how many edges there are.
	private static void Hide(PrimitiveObjectToy? primitive)
	{
		if (primitive != null)
			primitive.transform.localScale = Vector3.zero;
	}
}
