using System.Text;

namespace MER.Features.Audio;

/// <summary>
/// Reads .wav files and mixes their channels into one.
/// </summary>
public static class WavReader
{
	private const ushort PcmFormat = 1;
	private const ushort FloatFormat = 3;
	private const ushort ExtensibleFormat = 0xFFFE;

	public static float[] Read(Stream stream, int maxSamples, out int sampleRate)
	{
		using BinaryReader reader = new(stream, Encoding.ASCII, true);
		stream.Position = 8;

		if (ReadId(reader) != "WAVE")
			throw new InvalidDataException("It's not a .wav file.");

		ushort format = 0;
		ushort channels = 0;
		sampleRate = 0;
		ushort bits = 0;

		while (stream.Position + 8 <= stream.Length)
		{
			string id = ReadId(reader);
			uint size = reader.ReadUInt32();
			long start = stream.Position;

			if (id == "fmt ")
			{
				format = reader.ReadUInt16();
				channels = reader.ReadUInt16();
				sampleRate = reader.ReadInt32();
				stream.Position += 6;
				bits = reader.ReadUInt16();

				// The real format is at the beginning of the GUID.
				if (format == ExtensibleFormat)
				{
					stream.Position = start + 24;
					format = reader.ReadUInt16();
				}
			}
			else if (id == "data")
			{
				if (!IsSupported(format, bits) || channels == 0 || sampleRate <= 0)
					throw new InvalidDataException($"This kind of .wav is not supported (format {format}, {bits} bits). Save it as 16-bit PCM.");

				// Some programs don't know the size when they start writing, and leave a wrong one.
				long length = Math.Min(Math.Min(size, stream.Length - start), (long)maxSamples * channels * bits / 8);
				byte[] data = reader.ReadBytes((int)length);
				return MixToMono(data, format, channels, bits);
			}

			// Chunks always start at an even position.
			stream.Position = Math.Min(start + size + size % 2, stream.Length);
		}

		throw new InvalidDataException("There is no sound in the file.");
	}

	private static string ReadId(BinaryReader reader) => Encoding.ASCII.GetString(reader.ReadBytes(4));

	private static bool IsSupported(ushort format, ushort bits) => format switch
	{
		PcmFormat => bits is 8 or 16 or 24 or 32,
		FloatFormat => bits == 32,
		_ => false,
	};

	private static float[] MixToMono(byte[] data, ushort format, ushort channels, ushort bits)
	{
		int sampleSize = bits / 8;
		float[] samples = new float[data.Length / (sampleSize * channels)];
		int offset = 0;

		for (int i = 0; i < samples.Length; i++)
		{
			float sum = 0f;
			for (int channel = 0; channel < channels; channel++)
			{
				sum += ReadSample(data, offset, format, bits);
				offset += sampleSize;
			}

			samples[i] = sum / channels;
		}

		return samples;
	}

	private static float ReadSample(byte[] data, int offset, ushort format, ushort bits) => bits switch
	{
		8 => (data[offset] - 128) / 128f,
		16 => BitConverter.ToInt16(data, offset) / 32768f,
		24 => (data[offset] << 8 | data[offset + 1] << 16 | data[offset + 2] << 24) / 2147483648f,
		_ => format == FloatFormat ? BitConverter.ToSingle(data, offset) : BitConverter.ToInt32(data, offset) / 2147483648f,
	};
}
