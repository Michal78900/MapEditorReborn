using AdminToys;
using LabApi.Features.Wrappers;
using Mirror;
using MER.Features.Extensions;
using MER.Features.Interfaces;
using MER.Features.Objects;
using UnityEngine;
using YamlDotNet.Serialization;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;
using SpeakerToy = AdminToys.SpeakerToy;

namespace MER.Features.Serializable;

public class SerializableSpeaker : SerializableObject, IIndicatorDefinition
{
	/// <summary>
	/// Gets or sets the name of a file in the Audio directory. The extension is optional.
	/// </summary>
	public string AudioFile { get; set; } = string.Empty;

	public float Volume { get; set; } = 1f;

	public bool Loop { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the sound comes from the place where the speaker is. Without it, the sound is equally loud everywhere within <see cref="MaxDistance"/>.
	/// </summary>
	public bool IsSpatial { get; set; } = true;

	/// <summary>
	/// Gets or sets the distance from which the sound starts to get quieter.
	/// </summary>
	public float MinDistance { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the distance from which the sound can't be heard.
	/// </summary>
	public float MaxDistance { get; set; } = 15f;

	[YamlIgnore]
	public override Vector3 Rotation { get; set; }

	[YamlIgnore]
	public override Vector3 Scale { get; set; }

	public override GameObject SpawnOrUpdateObject(Room? room = null, GameObject? instance = null)
	{
		SpeakerToy speaker = instance == null ? UnityEngine.Object.Instantiate(PrefabManager.Speaker) : instance.GetComponent<SpeakerToy>();
		_prevIndex = Index;

		speaker.transform.position = room.GetAbsolutePosition(Position);
		speaker.NetworkMovementSmoothing = 60;

		speaker.NetworkVolume = Volume;
		speaker.NetworkIsSpatial = IsSpatial;
		speaker.NetworkMinDistance = MinDistance;
		speaker.NetworkMaxDistance = MaxDistance;

		if (!speaker.TryGetComponent(out SpeakerObject speakerObject))
			speakerObject = speaker.gameObject.AddComponent<SpeakerObject>();

		speakerObject.SetAudio(MER.AudioDir, AudioFile, Loop);

		if (instance == null)
			NetworkServer.Spawn(speaker.gameObject);

		return speaker.gameObject;
	}

	public GameObject SpawnOrUpdateIndicator(Room room, GameObject? instance = null)
	{
		PrimitiveObjectToy primitive = instance == null ? UnityEngine.Object.Instantiate(PrefabManager.PrimitiveObject) : instance.GetComponent<PrimitiveObjectToy>();

		primitive.NetworkPrimitiveFlags = PrimitiveFlags.Visible;
		primitive.NetworkPrimitiveType = PrimitiveToyType.Cube;
		primitive.NetworkMaterialColor = string.IsNullOrEmpty(AudioFile) ? new Color(1f, 1f, 1f, 0.5f) : new Color(1f, 0.6f, 0f, 0.9f);
		primitive.transform.localScale = Vector3.one * 0.3f;
		primitive.transform.position = room.GetAbsolutePosition(Position);

		return primitive.gameObject;
	}
}
