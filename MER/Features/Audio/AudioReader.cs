using System.Text;
using LabApi.Features.Audio;
using NLayer;
using NVorbis;

namespace MER.Features.Audio;

/// <summary>
/// Reads audio files into the only format that speakers in the game can play: mono, 48 kHz.
/// </summary>
public static class AudioReader
{
	/// <summary>
	/// The extensions of supported files. If the name of a file has no extension, they are tried in this order.
	/// </summary>
	public static readonly string[] Extensions = [".wav", ".ogg", ".mp3"];

	/// <param name="path">The full path of the file.</param>
	/// <param name="maxSamples">About how many samples to read. A small number is enough to check if a file can be played.</param>
	public static float[] Read(string path, int maxSamples = int.MaxValue)
	{
		using FileStream stream = File.OpenRead(path);
		byte[] header = new byte[4];
		_ = stream.Read(header, 0, header.Length);
		stream.Position = 0;

		// The extension can be wrong, so only the content matters.
		string id = Encoding.ASCII.GetString(header);
		float[] samples;

		if (id == "RIFF")
			samples = WavReader.Read(stream, maxSamples, out int sampleRate).Resample(sampleRate);
		else if (id == "OggS")
			samples = ReadOgg(stream, maxSamples);
		else if (id.StartsWith("ID3", StringComparison.Ordinal) || IsMp3Frame(header))
			samples = ReadMp3(stream, maxSamples);
		else
			throw new InvalidDataException("It's not a .wav, .ogg or .mp3 file. Changing the extension of another file isn't enough, it has to be converted.");

		return samples.Length > 0 ? samples : throw new InvalidDataException("There is no sound in the file.");
	}

	// AAC files start in a similar way, but the last two bits checked here are always 0 there.
	private static bool IsMp3Frame(byte[] header) => header[0] == 0xFF && (header[1] & 0xE0) == 0xE0 && (header[1] & 0b110) != 0;

	// The libraries are used only in these two methods, so .wav files work even if the libraries can't be loaded.
	private static float[] ReadMp3(Stream stream, int maxSamples)
	{
		using MpegFile file = new(stream);
		return ReadMono(file.ReadSamples, file.Channels, maxSamples).Resample(file.SampleRate);
	}

	private static float[] ReadOgg(Stream stream, int maxSamples)
	{
		VorbisReader file;
		try
		{
			file = new(stream, false);
		}
		catch (ArgumentException)
		{
			throw new InvalidDataException("This kind of .ogg is not supported. Save it as Ogg Vorbis.");
		}

		using (file)
			return ReadMono(file.ReadSamples, file.Channels, maxSamples).Resample(file.SampleRate);
	}

	private static float[] ReadMono(Func<float[], int, int, int> readSamples, int channels, int maxSamples)
	{
		List<float> samples = [];
		float[] buffer = new float[4096 * channels];
		float sum = 0f;
		int channel = 0;
		int count;

		while (samples.Count < maxSamples && (count = readSamples(buffer, 0, buffer.Length)) > 0)
		{
			for (int i = 0; i < count; i++)
			{
				sum += buffer[i];
				if (++channel < channels)
					continue;

				samples.Add(sum / channels);
				sum = 0f;
				channel = 0;
			}
		}

		return samples.ToArray();
	}

	private static float[] Resample(this float[] samples, int sampleRate)
	{
		if (sampleRate == AudioTransmitter.SampleRate)
			return samples;

		double step = (double)sampleRate / AudioTransmitter.SampleRate;
		float[] result = new float[(int)(samples.Length / step)];

		for (int i = 0; i < result.Length; i++)
		{
			double position = i * step;
			int index = (int)position;
			float next = samples[Math.Min(index + 1, samples.Length - 1)];
			result[i] = samples[index] + (next - samples[index]) * (float)(position - index);
		}

		return result;
	}
}
