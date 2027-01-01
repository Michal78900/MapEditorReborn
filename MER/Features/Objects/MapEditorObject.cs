using LabApi.Features.Wrappers;
using MEC;
using MER.Events.Handlers;
using MER.Features.Serializable;
using MER.Features.Serializable.Schematics;
using MER.Features.ToolGun;
using NorthwoodLib.Pools;
using UnityEngine;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;

namespace MER.Features.Objects;

public class MapEditorObject : MonoBehaviour
{
	public SerializableObject Base;

	public string MapName { get; protected set; }

	public string Id { get; protected set; }

	public Room Room { get; protected set; }

	/// <summary>
	/// Gets the name of the schematic, or the type of any other object.
	/// </summary>
	internal string DisplayName => Base is SerializableSchematic schematic ? schematic.SchematicName : Base.GetType().Name.Replace("Serializable", string.Empty);

	public MapSchematic Map => MapUtils.LoadedMaps[MapName];

	internal PrimitiveObjectToy[] Primitives => _primitives ??= GetComponentsInChildren<PrimitiveObjectToy>();

	private PrimitiveObjectToy[]? _primitives;

	public MapEditorObject Init(SerializableObject serializableObject, string mapName, string id, Room room)
	{
		Base = serializableObject;
		MapName = mapName;
		Id = id;
		Room = room;

		return this;
	}

	// The whole map is already spawned and loaded here.
	protected virtual void Start() => MapObject.OnSpawned(new(this));

	internal void UpdateObjectAndCopies(Player player, string propertyName, object? oldValue, object? newValue)
	{
		UpdateObjectAndCopies();
		MapObject.OnEdited(new(this, player, propertyName, oldValue, newValue));
	}

	public virtual void UpdateObjectAndCopies()
	{
		Map.IsDirty = true;

		if (Base.RequiresReloading)
		{
			Base._prevIndex = Base.Index;
			// The value is null for players who unselected their object.
			List<Player> players = ListPool<Player>.Shared.Rent(ToolGunHandler.PlayerSelectedObjectDict.Where(x => x.Value is not null && x.Value.Id == Id).Select(x => x.Key));

			if (MapUtils.LoadedMaps.TryGetValue(MapName, out MapSchematic map))
			{
				map.DestroyObject(Id);
			}

			Timing.CallDelayed(0.1f, () =>
			{
				map.SpawnObject(Id, Base);

				MapEditorObject respawnedObject = map.SpawnedObjects.Find(x => x.Id == Id);
				foreach (Player player in players)
					ToolGunHandler.SelectObject(player, respawnedObject);

				ListPool<Player>.Shared.Return(players);
			});

			return;
		}

		foreach (MapEditorObject copy in Map.SpawnedObjects.ToList())
		{
			if (copy.Id != Id)
				continue;

			copy.UpdateCopy();
		}
	}

	private void UpdateCopy()
	{
		IndicatorObject.TrySpawnOrUpdateIndicator(this);
		Base.SpawnOrUpdateObject(Room, gameObject);
	}

	/// <summary>
	/// Destroys the object.
	/// </summary>
	public void Destroy()
	{
		IndicatorObject.TryDestroyIndicator(this);
		Destroy(gameObject);
	}
}
