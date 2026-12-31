using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Text;
using CommandSystem;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using NorthwoodLib.Pools;
using MER.Events.Handlers;
using MER.Features;
using MER.Features.Audio;
using MER.Features.Extensions;
using MER.Features.Objects;
using MER.Features.Serializable;
using MER.Features.Serializable.Schematics;
using MER.Features.ToolGun;
using Utils.NonAllocLINQ;
using YamlDotNet.Serialization;

namespace MER.Commands.Modifying;

/// <summary>
/// Command used for modifying the objects.
/// </summary>
public class Modify : ICommand
{
	/// <inheritdoc/>
	public string Command => "modify";

	/// <inheritdoc/>
	public string[] Aliases { get; } = ["mod"];

	/// <inheritdoc/>
	public string Description => "Allows modifying properties of the selected object.";

	/// <inheritdoc/>
	public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
	{
		if (!sender.HasAnyPermission($"mpr.{Command}"))
		{
			response = $"You don't have permission to execute this command. Required permission: mpr.{Command}";
			return false;
		}

		Player? player = Player.Get(sender);
		if (player is null)
		{
			response = "This command can't be run from the server console.";
			return false;
		}

		if (!ToolGunHandler.TryGetSelectedMapObject(player, out MapEditorObject mapEditorObject))
		{
			response = "You haven't selected any object!";
			return false;
		}

		object instance = mapEditorObject.GetType().GetField("Base").GetValue(mapEditorObject);
		List<PropertyInfo> properties = instance.GetType().GetModifiableProperties().ToList();

		if (arguments.Count == 0)
		{
			StringBuilder sb = StringBuilderPool.Shared.Rent();
			sb.AppendLine();
			sb.Append("Object properties:");
			sb.AppendLine();
			sb.AppendLine();
			sb.Append($"MapName: {MapUtils.GetColoredMapName(mapEditorObject.MapName)}");
			sb.AppendLine();
			sb.Append($"ID: {MapUtils.GetColoredString(mapEditorObject.Id)}");
			sb.AppendLine();
			foreach (string property in properties.GetColoredProperties(instance))
			{
				sb.Append(property);
				sb.AppendLine();
			}

			response = StringBuilderPool.Shared.ToStringReturn(sb);
			return true;
		}

		string propertyName = arguments.At(0).ToUpperInvariant();
		if (propertyName.Contains("MAP"))
			return HandleMap(out response);
		else if (propertyName == "ID")
			return HandleId(out response);

		PropertyInfo? foundProperty = properties.FirstOrDefault(x => x.Name.ToUpperInvariant().Contains(propertyName));
		if (foundProperty == null)
		{
			response = $"There isn't any object property that contains \"{arguments.At(0)}\" in it's name!";
			return false;
		}

		// The current schematic would disappear if the new one couldn't be loaded.
		if (foundProperty.Name == nameof(SerializableSchematic.SchematicName) && arguments.Count > 1)
		{
			try
			{
				_ = MapUtils.GetSchematicDataByName(string.Join(" ", arguments.Skip(1)));
			}
			catch (Exception e)
			{
				response = e.Message;
				return false;
			}
		}

		if (foundProperty.Name == nameof(SerializableSpeaker.AudioFile) && arguments.Count > 1)
		{
			string audioFile = string.Join(" ", arguments.Skip(1));
			if (audioFile != "\"\"" && !SpeakerStream.CanPlay(MER.AudioDir, audioFile, out response))
				return false;
		}

		object? oldValue = foundProperty.GetValue(instance);

		// Lists are modified in place.
		if (oldValue is ICollection)
			oldValue = Activator.CreateInstance(foundProperty.PropertyType, oldValue);

		bool result;
		if (typeof(ICollection).IsAssignableFrom(foundProperty.PropertyType))
			result = HandleCollection(out response);
		else if (foundProperty.PropertyType != typeof(string))
			result = HandleNonString(out response);
		else result = HandleString(out response);

		if (!result)
			return false;

		mapEditorObject.UpdateObjectAndCopies(player, foundProperty.Name, oldValue, foundProperty.GetValue(instance));
		response = "You've successfully modified the object!";
		return true;




		bool HandleMap(out string response)
		{
			if (arguments.Count < 2)
			{
				response = "Not enough arguments!";
				return false;
			}

			string newMapName = arguments.At(1);
			if (mapEditorObject.MapName == newMapName)
			{
				response = $"This object is already a part of this map!";
				return false;
			}

			if (newMapName == MapUtils.UntitledMapName)
			{
				response = $"This map name is reserved for internal use!";
				return false;
			}

			string id = mapEditorObject.Id;
			MapSchematic oldMap = mapEditorObject.Map;
			bool isLoaded = MapUtils.LoadedMaps.TryGetValue(newMapName, out MapSchematic newMap);
			if (!isLoaded)
			{
				try
				{
					newMap = File.Exists(Path.Combine(MER.MapsDir, $"{newMapName}.yml")) ? MapUtils.GetMapData(newMapName) : new MapSchematic(newMapName);
				}
				catch (Exception e)
				{
					response = e.Message;
					return false;
				}
			}

			// Copies of the same map have objects with the same IDs.
			if (newMap.ContainsId(id))
			{
				response = $"The {newMapName} map already has an object with ID of {id}! Change the ID of this object first.";
				return false;
			}

			MapUtils.LoadedMaps[newMapName] = newMap;
			oldMap.TryRemoveElement(id);
			newMap.TryAddElement(id, mapEditorObject.Base);

			oldMap.Reload();
			newMap.Reload();

			if (!isLoaded)
				Maps.OnLoaded(new(newMap));

			OnReloaded(player, id, nameof(MapEditorObject.MapName), mapEditorObject.MapName, newMapName);
			response = "You've successfully modified the object's map!";
			return true;
		}

		bool HandleId(out string response)
		{
			if (arguments.Count < 2)
			{
				response = "Not enough arguments!";
				return false;
			}

			string newId = arguments.At(1);

			if (MapUtils.IsObjectIdUsed(newId))
			{
				response = $"This ID is already used by an other object!";
				return false;
			}

			mapEditorObject.Map.TryAddElement(newId, mapEditorObject.Base);
			mapEditorObject.Map.TryRemoveElement(mapEditorObject.Id);
			mapEditorObject.Map.Reload();
			ToolGunHandler.ReplaceRecentObjectId(mapEditorObject.Id, newId);
			OnReloaded(player, newId, nameof(MapEditorObject.Id), mapEditorObject.Id, newId);
			response = "You've successfully modified the object's ID!";
			return true;
		}

		bool HandleCollection(out string response)
		{
			if (arguments.Count < 3)
			{
				response = $"You need to provide values! Usage: mp modify {foundProperty.Name} <add/remove> <values>";
				return false;
			}

			object listInstance = foundProperty.GetValue(instance);
			Type listType = foundProperty.PropertyType.GetInterfaces().First(x => x.IsGenericType).GetGenericArguments()[0];

			switch (arguments.At(1).ToLower())
			{
				case "a":
				case "add":
					{
						for (int i = 2; i < arguments.Count; i++)
						{
							try
							{
								object value = TypeDescriptor.GetConverter(listType).ConvertFromInvariantString(arguments.At(i));
								foundProperty.PropertyType.GetMethod("Add").Invoke(listInstance, [value]);
							}
							catch (Exception)
							{
								response = $"\"{arguments.At(i)}\" is not a valid argument! The value should be a {listType} type.";
								return false;
							}
						}
						break;
					}

				case "rm":
				case "remove":
					{
						for (int i = 2; i < arguments.Count; i++)
						{
							try
							{
								object value = TypeDescriptor.GetConverter(listType).ConvertFromInvariantString(arguments.At(i));
								foundProperty.PropertyType.GetMethod("Remove").Invoke(listInstance, [value]);
							}
							catch (Exception)
							{
								response = $"\"{arguments.At(i)}\" is not a valid argument! The value should be a {listType} type.";
								return false;
							}
						}
						break;
					}

				default:
					response = "Invalid arguments! Use add/remove.";
					return false;
			}

			response = string.Empty;
			return true;
		}

		bool HandleNonString(out string response)
		{
			if (arguments.Count < 2 && !foundProperty.PropertyType.IsEnum)
			{
				response = $"You need to provide a {foundProperty.PropertyType} value!";
				return false;
			}

			try
			{
				object value = TypeDescriptor.GetConverter(foundProperty.PropertyType).ConvertFromInvariantString(arguments.At(1));
				foundProperty.SetValue(instance, value);
			}
			catch (Exception)
			{
				StringBuilder sb = StringBuilderPool.Shared.Rent();
				if (arguments.Count > 1)
				{
					sb.Append($"\"{arguments.At(1)}\" is not a valid argument! The value should be a {foundProperty.PropertyType} type.");
				}

				if (foundProperty.PropertyType.IsEnum)
				{
					sb.AppendLine();
					Type enumType = foundProperty.PropertyType;
					string flagsHint = enumType.IsDefined(typeof(FlagsAttribute), false) ? ", sum numbers for multiple flags" : string.Empty;
					sb.Append($"{enumType.Name} values (use either text name or number{flagsHint})");
					sb.AppendLine();

					foreach (IGrouping<string, string> names in Enum.GetNames(enumType).GroupBy(name => Enum.Format(enumType, Enum.Parse(enumType, name), "d")))
					{
						sb.Append($"- {string.Join(" / ", names)} = {names.Key}");
						sb.AppendLine();
					}

					sb.Remove(sb.Length - 1, 1);
				}

				response = StringBuilderPool.Shared.ToStringReturn(sb);
				return false;
			}

			response = string.Empty;
			return true;
		}

		bool HandleString(out string response)
		{
			if (arguments.Count < 2)
			{
				response = "You need to provide a string value!";
				return false;
			}

			if (foundProperty.Name == nameof(SerializableObject.Room) && !RoomExtensions.TryParseRoomStringId(arguments.At(1), out _, out _, out _))
			{
				response = $"Room \"{arguments.At(1)}\" does not exist!";
				return false;
			}

			StringBuilder spacedStringBuilder = StringBuilderPool.Shared.Rent(arguments.At(1));
			for (int i = 1; i < arguments.Count - 1; i++)
			{
				spacedStringBuilder.Append($" {arguments.At(1 + i)}");
			}

			string? newValue = StringBuilderPool.Shared.ToStringReturn(spacedStringBuilder);

			// The game skips empty arguments, so two quotes clear the property. Properties that are optional in map files use null.
			if (newValue == "\"\"")
				newValue = foundProperty.GetCustomAttribute<YamlMemberAttribute>()?.DefaultValuesHandling == DefaultValuesHandling.OmitNull ? null : string.Empty;

			try
			{
				foundProperty.SetValue(instance, newValue);
			}
			catch (Exception)
			{
				response = $"\"{arguments.At(1)}\" is not a valid argument! The value should be a {foundProperty.PropertyType} type.";
				return false;
			}

			response = string.Empty;
			return true;
		}
	}

	// Reloading a map spawns its objects again, so the selected one doesn't exist anymore.
	private static void OnReloaded(Player player, string id, string propertyName, string oldValue, string newValue)
	{
		if (!ToolGunHandler.TryGetObjectById(id, out MapEditorObject mapEditorObject))
			return;

		ToolGunHandler.SelectObject(player, mapEditorObject);
		MapObject.OnEdited(new(mapEditorObject, player, propertyName, oldValue, newValue));
	}
}