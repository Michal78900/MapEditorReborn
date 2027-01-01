using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Attachments;
using InventorySystem.Items.Firearms.Modules;
using LabApi.Features.Wrappers;
using MER.Features.Enums;
using MER.Features.Extensions;
using MER.Features.Objects;
using MER.Features.Serializable;
using MER.Features.Serializable.Lockers;
using MER.Features.Serializable.Schematics;
using UnityEngine;

namespace MER.Features.ToolGun;

public class ToolGunItem
{
	public static Dictionary<ushort, ToolGunItem> ItemDictionary { get; private set; } = [];

	public static Dictionary<ToolGunObjectType, Type> TypesDictionary { get; private set; } = new()
	{
		{ ToolGunObjectType.Primitive, typeof(SerializablePrimitive) },
		{ ToolGunObjectType.Light, typeof(SerializableLight) },
		{ ToolGunObjectType.Door, typeof(SerializableDoor) },
		{ ToolGunObjectType.Workstation, typeof(SerializableWorkstation) },
		{ ToolGunObjectType.ItemSpawnpoint, typeof(SerializableItemSpawnpoint)},
		{ ToolGunObjectType.PlayerSpawnpoint, typeof(SerializablePlayerSpawnpoint) },
		{ ToolGunObjectType.Capybara, typeof(SerializableCapybara) },
		{ ToolGunObjectType.Text, typeof(SerializableText)},
		{ ToolGunObjectType.Schematic, typeof(SerializableSchematic) },
		{ ToolGunObjectType.Scp079Camera, typeof(SerializableScp079Camera) },
		{ ToolGunObjectType.ShootingTarget, typeof(SerializableShootingTarget) },
		{ ToolGunObjectType.Locker, typeof(SerializableLocker) },
		{ ToolGunObjectType.Teleport, typeof(SerializableTeleport) },
		{ ToolGunObjectType.Interactable, typeof(SerializableInteractable) },
		{ ToolGunObjectType.Waypoint, typeof(SerializableWaypoint) },
		{ ToolGunObjectType.Speaker, typeof(SerializableSpeaker) },
	};

	/// <summary>
	/// The types players scroll through. Schematics have their own list.
	/// </summary>
	internal static readonly ToolGunObjectType[] ScrollableTypes = Enum.GetValues(typeof(ToolGunObjectType)).Cast<ToolGunObjectType>().Where(x => x != ToolGunObjectType.Schematic).ToArray();

	private ToolGunObjectType _selectedObjectToSpawn = ScrollableTypes[0];

	/// <summary>
	/// Gets or sets the type of objects to create. <see cref="ToolGunObjectType.Schematic"/> opens the list of schematics.
	/// </summary>
	public ToolGunObjectType SelectedObjectToSpawn
	{
		get => _selectedObjectToSpawn;
		set
		{
			if (!TypesDictionary.ContainsKey(value))
				value = value < 0 ? ScrollableTypes.Last() : ScrollableTypes[0];

			_selectedObjectToSpawn = value;
			if (value != ToolGunObjectType.Schematic)
			{
				_lastScrollableType = value;
				SchematicList = null;
			}
			else if (SchematicList == null)
			{
				LoadSchematicList();
			}
		}
	}

	private ToolGunObjectType _lastScrollableType = ScrollableTypes[0];

	/// <summary>
	/// Gets or sets the name of the schematic to create, or <see langword="null"/> if none was chosen.
	/// </summary>
	public string? SchematicName
	{
		get => _schematicName;
		set
		{
			_schematicName = value;
			if (value != null && SchematicList != null && !SchematicList.Contains(value))
				LoadSchematicList();
		}
	}

	private string? _schematicName;

	/// <summary>
	/// Gets the names of schematics the player is choosing from, or <see langword="null"/> if they are choosing a type of objects.
	/// </summary>
	internal string[]? SchematicList { get; private set; }

	/// <summary>
	/// Opens the list of schematics or goes back to the last type of objects.
	/// </summary>
	internal void ToggleSchematicList() => SelectedObjectToSpawn = SchematicList == null ? ToolGunObjectType.Schematic : _lastScrollableType;

	/// <summary>
	/// Chooses the next or previous schematic, or type of objects when the list of schematics is closed. In the GRAB mode it changes the object.
	/// </summary>
	/// <param name="direction">1 for the next one, -1 for the previous one.</param>
	internal void Scroll(int direction)
	{
		if (GrabMode)
			ObjectGrabber.ChangeOption(Player.Get(Firearm.Owner), GrabOption, direction);
		else if (SchematicList == null)
			SelectedObjectToSpawn = GetNext(ScrollableTypes, SelectedObjectToSpawn, direction);
		else if (SchematicList.Length > 0)
			_schematicName = GetNext(SchematicList, _schematicName, direction);
	}

	private static readonly GrabOption[] GrabOptions = (GrabOption[])Enum.GetValues(typeof(GrabOption));

	private GrabOption _grabOption;

	/// <summary>
	/// Gets what is changed in the GRAB mode. If the chosen option isn't available for the object, it's the next one.
	/// </summary>
	internal GrabOption GrabOption => GetAvailableOption(_grabOption);

	internal void ChooseNextGrabOption() => _grabOption = GetAvailableOption(GetNext(GrabOptions, GrabOption, 1));

	private GrabOption GetAvailableOption(GrabOption option)
	{
		Player player = Player.Get(Firearm.Owner);
		for (int i = 0; i < GrabOptions.Length; i++)
		{
			if (ObjectGrabber.HasOption(player, option))
				break;

			option = GetNext(GrabOptions, option, 1);
		}

		return option;
	}

	private static T GetNext<T>(T[] array, T current, int direction) => array[(Array.IndexOf(array, current) + direction + array.Length) % array.Length];

	private void LoadSchematicList()
	{
		// Recently used schematics are first.
		string[] names = MapUtils.GetAvailableSchematicNames();
		SchematicList = ToolGunHandler.GetRecentSchematics(Player.Get(Firearm.Owner))
			.Where(x => names.Contains(x))
			.Concat(names.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
			.Distinct()
			.ToArray();

		if (!SchematicList.Contains(_schematicName))
			_schematicName = SchematicList.FirstOrDefault();
	}

	public static bool TryAdd(Player player)
	{
		Item? item = player.AddItem(ItemType.GunCOM18);
		if (item == null)
			return false;

		Firearm toolgun = (Firearm)item.Base;
		toolgun.ApplyAttachmentsCode(454, false);
		if (!toolgun.TryGetModules(out MagazineModule magazineModule, out AutomaticActionModule automaticActionModule))
		{
			Logger.Error("Modules not found. This error should never occur.");
			return false;
		}

		magazineModule.AmmoStored = 0;
		magazineModule.ServerResyncData();

		automaticActionModule.Cocked = true;
		automaticActionModule.ServerResync();

		player.AddAmmo(ItemType.Ammo9x19, 1);

		ItemDictionary.Add(toolgun.ItemSerial, new ToolGunItem(toolgun));

		return true;
	}

	public static bool TryGet(Player player, out ToolGunItem toolGun)
	{
		foreach (Item item in player.Items)
		{
			if (item.IsToolGun(out toolGun))
				return true;
		}

		toolGun = null!;
		return false;
	}

	public static bool Remove(Player player)
	{
		foreach (ItemBase itemBase in player.Inventory.UserInventory.Items.Values)
		{
			if (ItemDictionary.ContainsKey(itemBase.ItemSerial))
			{
				ItemDictionary.Remove(itemBase.ItemSerial);
				player.RemoveItem(itemBase);
				return true;
			}
		}

		return false;
	}

	public bool CreateMode => !IsGrabbing && Firearm.IsEmittingLight && !AdsModule.AdsTarget;
	public bool DeleteMode => !IsGrabbing && !Firearm.IsEmittingLight && !AdsModule.AdsTarget;
	public bool SelectMode => !IsGrabbing && Firearm.IsEmittingLight && AdsModule.AdsTarget;
	public bool GrabMode => IsGrabbing || (!Firearm.IsEmittingLight && AdsModule.AdsTarget);

	// Players don't have to aim to keep the object.
	private bool IsGrabbing => ObjectGrabber.IsGrabbing(Player.Get(Firearm.Owner));

	// Without it, a double click could put an object down and delete it.
	private const float PutDownDelay = 0.5f;
	private float _nextShot;

	public void Shot(Player player)
	{
		if (Time.time < _nextShot)
			return;

		if (CreateMode)
		{
			if (SelectedObjectToSpawn != ToolGunObjectType.Schematic)
				ToolGunHandler.CreateObject(player, SelectedObjectToSpawn);
			else if (SchematicName is not null)
				ToolGunHandler.CreateObject(player, SelectedObjectToSpawn, SchematicName);

			return;
		}

		if (ObjectGrabber.TryPutDown(player))
		{
			_nextShot = Time.time + PutDownDelay;
			return;
		}

		if (ToolGunHandler.TryGetMapObject(player, out MapEditorObject mapEditorObject) && DeleteMode)
		{
			ToolGunHandler.DeleteObject(mapEditorObject);
			return;
		}

		if (SelectMode)
			ToolGunHandler.SelectObject(player, mapEditorObject);

		if (GrabMode && mapEditorObject != null)
		{
			ToolGunHandler.SelectObject(player, mapEditorObject);
			ObjectGrabber.Grab(player, mapEditorObject);
		}
	}

	private ToolGunItem(Firearm firearm)
	{
		Firearm = firearm;
		if (!firearm.TryGetModule(out AdsModule))
		{
			throw new Exception("Module not found. This error should never occur.");
		}
	}

	private readonly Firearm Firearm;
	private readonly IAdsModule AdsModule;
}
