using System.Text;

namespace VikingVillages
{
	/// <summary>
	/// The samples of a 16-bit PCM WAV file, for the sounds carried in the DLL
	/// </summary>
	internal sealed class WavData
	{
		/// <summary>
		/// Its samples from -1 to 1, the channels interleaved
		/// </summary>
		public float[] Samples;

		/// <summary>
		/// How many channels it has
		/// </summary>
		public int Channels;

		/// <summary>
		/// How many samples a second each channel has
		/// </summary>
		public int Rate;

		/// <summary>
		/// Reads a WAV file's samples, going through its chunks for its format and data and skipping any others
		/// </summary>
		/// <param name="data">The file's bytes</param>
		/// <returns>Its samples, or null when it isn't a 16-bit PCM WAV file</returns>
		internal static WavData Read(byte[] data)
		{
			if (data == null || data.Length < 12 || Tag(data, 0) != "RIFF" || Tag(data, 8) != "WAVE")
			{
				return(null);
			}
			int channels = 0;
			int rate = 0;
			int bits = 0;
			int at = 12;
			while (at + 8 <= data.Length)
			{
				string tag = Tag(data, at);
				int size = (int)ReadUInt(data, at + 4, 4);
				int body = at + 8;
				if (size < 0 || body + size > data.Length)
				{
					return(null);
				}
				if (tag == "fmt ")
				{
					if (size < 16 || ReadUInt(data, body, 2) != 1)
					{
						return(null);
					}
					channels = (int)ReadUInt(data, body + 2, 2);
					rate = (int)ReadUInt(data, body + 4, 4);
					bits = (int)ReadUInt(data, body + 14, 2);
				}
				else if (tag == "data")
				{
					if (channels <= 0 || rate <= 0 || bits != 16)
					{
						return(null);
					}
					float[] samples = new float[size / 2];
					for (int i = 0; i < samples.Length; i++)
					{
						samples[i] = (short)ReadUInt(data, body + i * 2, 2) / 32768f;
					}
					return(new WavData { Samples = samples, Channels = channels, Rate = rate });
				}
				// Chunks are padded to an even length
				at = body + size + (size & 1);
			}
			return(null);
		}

		/// <summary>
		/// Reads a chunk's four-letter tag
		/// </summary>
		/// <param name="data">The file's bytes</param>
		/// <param name="at">Where the tag starts</param>
		/// <returns>The tag</returns>
		private static string Tag(byte[] data, int at)
		{
			return(Encoding.ASCII.GetString(data, at, 4));
		}

		/// <summary>
		/// Reads a little-endian unsigned number
		/// </summary>
		/// <param name="data">The file's bytes</param>
		/// <param name="at">Where it starts</param>
		/// <param name="length">How many bytes it takes, up to 4</param>
		/// <returns>The number</returns>
		private static uint ReadUInt(byte[] data, int at, int length)
		{
			uint value = 0;
			for (int i = length - 1; i >= 0; i--)
			{
				value = (value << 8) | data[at + i];
			}
			return(value);
		}
	}
}
