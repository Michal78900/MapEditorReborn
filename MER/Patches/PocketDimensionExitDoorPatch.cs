using HarmonyLib;
using Interactables.Interobjects.DoorUtils;
using MapGeneration;
using MER.Features.Objects;
using PlayerRoles.PlayableScps.Scp106;

namespace MER.Patches;

/// <summary>
/// Stops doors spawned by MER from being used as exit points by <see cref="Scp106PocketExitFinder"/>.
/// </summary>
[HarmonyPatch(typeof(Scp106PocketExitFinder), nameof(Scp106PocketExitFinder.ValidateDoor))]
public static class PocketDimensionExitDoorPatch
{
	public static bool Prefix(DoorVariant dv, FacilityZone requiredZone, ref bool __result)
	{
		if (!dv.transform.TryGetComponentInParent(out MapEditorObject _) && !dv.transform.TryGetComponentInParent(out SchematicAttachment _))
			return true;

		__result = false;
		return false;
	}
}
