using LabApi.Features.Wrappers;
using MER.Events.Arguments;
using MER.Events.Handlers;
using MER.Features.Serializable;
using Mirror;
using NorthwoodLib.Pools;
using UnityEngine;

namespace MER.Features.Objects;

/// <summary>
/// A teleport trigger. Used both by map teleports (<see cref="SerializableTeleport"/> placed in a map)
/// and by teleport blocks inside schematics. Both share one ID space.
/// </summary>
public class TeleportObject : MonoBehaviour
{
	private static readonly List<TeleportObject> _instances = [];

	private SerializableTeleport? _base;
	private string? _id;
	private MapEditorObject? _mapEditorObject;
	private GameObject? _indicator;

	/// <summary>
	/// Gets every active teleport.
	/// </summary>
	public static IReadOnlyList<TeleportObject> Instances => _instances;

	/// <summary>
	/// Gets whether indicators of schematic teleports are shown. Map teleports use <see cref="IndicatorObject"/> instead.
	/// </summary>
	public static bool SchematicIndicatorsShown { get; private set; }

	/// <summary>
	/// Gets the teleport settings.
	/// </summary>
	public SerializableTeleport Base => _base ??= (SerializableTeleport)MapEditorObject!.Base;

	/// <summary>
	/// Gets the teleport ID. Targets refer to teleports by this ID.
	/// </summary>
	public string Id => _id ??= MapEditorObject!.Id;

	/// <summary>
	/// Gets the schematic this teleport is a part of, or <see langword="null"/> for a map teleport.
	/// </summary>
	public SchematicObject? Schematic { get; private set; }

	/// <summary>
	/// Gets the map object of a map teleport, or <see langword="null"/> for a schematic teleport.
	/// </summary>
	public MapEditorObject? MapEditorObject => Schematic == null ? _mapEditorObject ??= GetComponent<MapEditorObject>() : null;

	/// <summary>
	/// When each player (by network ID) can use this teleport again.
	/// </summary>
	private readonly Dictionary<uint, DateTime> _nextTimeUse = [];

	/// <summary>
	/// Target IDs that were not found and already logged, so the warning is not repeated on every use.
	/// </summary>
	private readonly HashSet<string> _missingTargets = [];

	/// <summary>
	/// Initializes a teleport that is a part of a schematic.
	/// </summary>
	public TeleportObject Init(SerializableTeleport settings, string id, SchematicObject schematic)
	{
		_base = settings;
		_id = id;
		Schematic = schematic;

		return this;
	}

	public TeleportObject? GetRandomTarget()
	{
		if (Base.Targets.Count == 0)
			return null;

		string targetId = Base.Targets.RandomItem();

		List<TeleportObject> sameSchematic = ListPool<TeleportObject>.Shared.Rent();
		List<TeleportObject> sameRoom = ListPool<TeleportObject>.Shared.Rent();
		List<TeleportObject> any = ListPool<TeleportObject>.Shared.Rent();

		foreach (TeleportObject teleport in _instances)
		{
			if (teleport == this || teleport == null || teleport.Id != targetId)
				continue;

			any.Add(teleport);

			if (Schematic != null)
			{
				if (teleport.Schematic == Schematic)
					sameSchematic.Add(teleport);

				continue;
			}

			MapEditorObject? own = MapEditorObject;
			MapEditorObject? other = teleport.MapEditorObject;
			if (own != null && other != null && own.MapName == other.MapName && own.Room == other.Room)
				sameRoom.Add(teleport);
		}

		List<TeleportObject> candidates = sameSchematic.Count > 0 ? sameSchematic : sameRoom.Count > 0 ? sameRoom : any;
		TeleportObject? target = candidates.Count > 0 ? candidates.RandomItem() : null;

		if (target != null)
			_missingTargets.Remove(targetId);
		else if (_missingTargets.Add(targetId))
			Logger.Warn($"Teleport \"{Id}\" from {Source} targets \"{targetId}\", but no teleport with that ID is loaded.");

		ListPool<TeleportObject>.Shared.Return(sameSchematic);
		ListPool<TeleportObject>.Shared.Return(sameRoom);
		ListPool<TeleportObject>.Shared.Return(any);

		return target;
	}

	/// <summary>
	/// Shows indicators of all schematic teleports, and of schematic teleports spawned later.
	/// </summary>
	public static void ShowSchematicIndicators()
	{
		SchematicIndicatorsShown = true;

		foreach (TeleportObject teleport in _instances)
			teleport.SpawnOrUpdateIndicator();
	}

	/// <summary>
	/// Hides indicators of all schematic teleports.
	/// </summary>
	public static void HideSchematicIndicators()
	{
		SchematicIndicatorsShown = false;

		foreach (TeleportObject teleport in _instances)
			teleport.DestroyIndicator();
	}

	private void OnEnable()
	{
		if (!_instances.Contains(this))
			_instances.Add(this);

		// On the first OnEnable a schematic teleport isn't initialized yet; Start covers that case.
		if (SchematicIndicatorsShown)
			SpawnOrUpdateIndicator();
	}

	private void Start()
	{
		WarnAboutIdConflicts();

		if (SchematicIndicatorsShown)
			SpawnOrUpdateIndicator();
	}

	private void Update()
	{
		// The schematic may move or be animated, so the indicator follows the teleport.
		if (_indicator == null || !transform.hasChanged)
			return;

		transform.hasChanged = false;
		SpawnOrUpdateIndicator();
	}

	private void OnDisable()
	{
		_instances.Remove(this);
		DestroyIndicator();
	}

	/// <summary>
	/// Reuses the map teleport indicator. The settings of a schematic teleport aren't saved anywhere,
	/// so its Position, Rotation and Scale can hold the world transform that the indicator reads.
	/// </summary>
	private void SpawnOrUpdateIndicator()
	{
		if (Schematic == null)
			return;

		Base.Position = transform.position;
		Base.Rotation = transform.eulerAngles;
		Base.Scale = transform.lossyScale;

		if (_indicator != null)
		{
			Base.SpawnOrUpdateIndicator(null!, _indicator);
			return;
		}

		_indicator = Base.SpawnOrUpdateIndicator(null!);
		foreach (NetworkIdentity identity in _indicator.GetComponentsInChildren<NetworkIdentity>())
			NetworkServer.Spawn(identity.gameObject);
	}

	private void DestroyIndicator()
	{
		if (_indicator == null)
			return;

		Destroy(_indicator);
		_indicator = null;
	}

	/// <summary>
	/// Gets where this teleport comes from. Teleports from the same source may share an ID on purpose
	/// (copies of a map object in several rooms, several instances of one schematic).
	/// </summary>
	private string? Source => Schematic != null ? $"schematic \"{Schematic.Name}\"" : MapEditorObject != null ? $"map \"{MapEditorObject.MapName}\"" : null;

	private void WarnAboutIdConflicts()
	{
		string? source = Source;
		if (source == null)
			return;

		foreach (TeleportObject teleport in _instances)
		{
			if (teleport == this || teleport == null || teleport.Id != Id)
				continue;

			string? otherSource = teleport.Source;
			if (otherSource == null || otherSource == source)
				continue;

			Logger.Warn($"Teleport ID \"{Id}\" is used by both {source} and {otherSource}. Teleports that target this ID may lead to either of them.");
			return;
		}
	}

	private bool IsOnCooldown(Player player)
	{
		if (!_nextTimeUse.TryGetValue(player.NetworkId, out DateTime nextTimeUse))
			return false;

		if (nextTimeUse > DateTime.Now)
			return true;

		_nextTimeUse.Remove(player.NetworkId);
		return false;
	}

	public void OnTriggerEnter(Collider other)
	{
		Player? player = Player.Get(other.gameObject);
		if (player is null)
			return;

		if (IsOnCooldown(player))
			return;

		TeleportObject? target = GetRandomTarget();
		if (target == null)
			return;

		TeleportingEventArgs ev = new(player, this, target);
		Teleport.OnTeleporting(ev);

		// A plugin could have destroyed the target.
		target = ev.Target;
		if (!ev.IsAllowed || target == null)
			return;

		// The target gets the cooldown too, so the player isn't sent straight back.
		DateTime nextTimeUse = DateTime.Now.AddSeconds(Base.Cooldown);
		_nextTimeUse[player.NetworkId] = nextTimeUse;
		target._nextTimeUse[player.NetworkId] = nextTimeUse;

		player.Position = target.gameObject.transform.position;
		player.LookRotation = target.gameObject.transform.eulerAngles;

		Teleport.OnTeleported(new(player, this, target));
	}
}
