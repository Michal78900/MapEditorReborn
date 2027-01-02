using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using LabApi.Features.Wrappers;
using MER.Features.Extensions;
using MER.Features.Serializable;
using NorthwoodLib.Pools;
using UnityEngine;
using YamlDotNet.Serialization;

namespace MER.Features.ToolGun.Hud;

/// <summary>
/// Texts displayed by <see cref="ToolGunDisplay"/>.
/// </summary>
internal static class ToolGunUI
{
	public static readonly Color TextColor = new(0.93f, 0.94f, 0.95f);
	public static readonly Color FaintColor = new(0.93f, 0.94f, 0.95f, 0.55f);
	public static readonly Color GreenColor = new(0.45f, 0.80f, 0.52f);
	public static readonly Color YellowColor = new(0.95f, 0.78f, 0.35f);
	public static readonly Color BlueColor = new(0.45f, 0.70f, 1f);
	public static readonly Color RedColor = new(0.92f, 0.42f, 0.40f);

	private const int MaxValueLength = 64;
	private const int MaxFlagsLength = 24;
	private const int MaxMaps = 8;

	private static readonly Dictionary<Type, ObjectLayout> Layouts = [];

	/// <summary>
	/// Gets the properties to display for a type of map objects.
	/// </summary>
	public static ObjectLayout GetLayout(Type type)
	{
		if (!Layouts.TryGetValue(type, out ObjectLayout layout))
		{
			layout = new ObjectLayout(
				IsSaved(type, nameof(SerializableObject.Position)),
				IsSaved(type, nameof(SerializableObject.Rotation)),
				IsSaved(type, nameof(SerializableObject.Scale)),
				type.GetModifiableProperties().ToArray());

			Layouts.Add(type, layout);
		}

		return layout;
	}

	/// <summary>
	/// Gets a property as text, with the color of the text and, for properties with a color, the color itself.
	/// </summary>
	public static string GetValue(PropertyInfo property, object? value, out Color textColor, out Color? swatch)
	{
		textColor = TextColor;
		swatch = null;

		switch (value)
		{
			case null:
			case string { Length: 0 }:
				textColor = FaintColor;
				return "none";

			case bool boolean:
				textColor = boolean ? GreenColor : RedColor;
				return boolean ? "Yes" : "No";

			case float number:
				return number.ToString("0.###", CultureInfo.InvariantCulture);

			case Vector3 vector:
				return vector.ToString("0.###", CultureInfo.InvariantCulture);

			case string text when property.Name.Contains("Color"):
				Color color = text.GetColorFromString();
				swatch = new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b));
				return Escape(text);

			case string text:
				return Escape(text);

			// The names are shorter here, so the number always fits.
			case Enum flags when Attribute.IsDefined(flags.GetType(), typeof(FlagsAttribute)):
				return $"{Escape(flags.ToString(), MaxFlagsLength)} ({flags:d})";

			case ICollection collection:
				return GetCollection(collection, out textColor);

			default:
				return Escape(Convert.ToString(value, CultureInfo.InvariantCulture));
		}
	}

	/// <summary>
	/// Gets the names of loaded maps with the number of their objects. Maps with unsaved changes have a star.
	/// </summary>
	public static string GetLoadedMaps()
	{
		StringBuilder sb = StringBuilderPool.Shared.Rent();
		int count = 0;

		foreach (KeyValuePair<string, MapSchematic> pair in MapUtils.LoadedMaps)
		{
			if (pair.Key == MapUtils.UntitledMapName && pair.Value.SpawnedObjects.Count == 0)
				continue;

			count++;
			if (count > MaxMaps)
				continue;

			if (sb.Length > 0)
				sb.Append('\n');

			sb.Append(MapUtils.GetColoredMapName(pair.Key));
			if (pair.Value.IsDirty)
				sb.Append($"<color={YellowColor.ToHex()}>*</color>");

			sb.Append($"  <alpha=#8C>{pair.Value.SpawnedObjects.Count}<alpha=#FF>");
		}

		if (count > MaxMaps)
			sb.Append($"\n<alpha=#8C>+ {count - MaxMaps} more<alpha=#FF>");

		if (count == 0)
			sb.Append("<alpha=#8C>none<alpha=#FF>");

		return StringBuilderPool.Shared.ToStringReturn(sb);
	}

	/// <summary>
	/// Gets the ID of a room. If the facility has more rooms like this one, adds a line with the index to use in maps and the number of rooms.
	/// </summary>
	public static string GetRoom(Room room)
	{
		int count = room.GetCopyCount();
		return count > 1 ? $"{room.GetRoomStringId()}\n<alpha=#8C>index {room.GetRoomIndex()}, {count} copies<alpha=#FF>" : room.GetRoomStringId();
	}

	/// <summary>
	/// Gets a scale as text, with one number if it's the same on every axis.
	/// </summary>
	public static string GetScale(Vector3 scale)
	{
		string x = GetNumber(scale.x, "0.##");
		string y = GetNumber(scale.y, "0.##");
		string z = GetNumber(scale.z, "0.##");
		return x == y && y == z ? x : $"{x} {y} {z}";
	}

	public static string GetNumber(float number, string format) => number.ToString(format, CultureInfo.InvariantCulture);

	/// <summary>
	/// Makes text from users safe to display: in one line, not too long and without rich text tags.
	/// </summary>
	public static string Escape(string text, int maxLength = MaxValueLength)
	{
		if (text.Length > maxLength)
			text = text.Substring(0, maxLength) + "...";

		return $"<noparse>{text.Replace("\r", string.Empty).Replace('\n', ' ').Replace("</noparse>", string.Empty)}</noparse>";
	}

	private static string GetCollection(ICollection collection, out Color textColor)
	{
		textColor = collection.Count == 0 ? FaintColor : TextColor;
		if (collection.Count == 0)
			return "none";

		StringBuilder sb = StringBuilderPool.Shared.Rent();
		foreach (object? item in collection)
		{
			// Only the number is displayed for settings with their own properties, like the loot of lockers.
			if (item is not (string or Enum))
			{
				StringBuilderPool.Shared.Return(sb);
				return collection.Count.ToString(CultureInfo.InvariantCulture);
			}

			if (sb.Length > 0)
				sb.Append(", ");

			// Texts in lists are IDs, like the targets of teleports.
			sb.Append(item is string id ? MapUtils.GetColoredString(id) : item.ToString());
		}

		return StringBuilderPool.Shared.ToStringReturn(sb);
	}

	private static bool IsSaved(Type type, string propertyName) => !Attribute.IsDefined(type.GetProperty(propertyName), typeof(YamlIgnoreAttribute));
}
