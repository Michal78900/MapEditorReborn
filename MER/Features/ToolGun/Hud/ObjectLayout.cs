using System.Reflection;

namespace MER.Features.ToolGun.Hud;

/// <summary>
/// What the HUD displays for a type of map objects.
/// </summary>
internal sealed record ObjectLayout(bool HasPosition, bool HasRotation, bool HasScale, PropertyInfo[] Properties);
