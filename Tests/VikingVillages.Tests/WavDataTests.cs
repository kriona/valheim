using System;
using System.Collections.Generic;
using System.Text;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests reading the samples of the WAV files carried in the DLL
	/// </summary>
	public class WavDataTests
	{
		/// <summary>
		/// Builds a WAV file from its chunks
		/// </summary>
		/// <param name="chunks">Each chunk's tag and body</param>
		/// <returns>The file's bytes</returns>
		private static byte[] Wav(params (string Tag, byte[] Body)[] chunks)
		{
			List<byte> body = new List<byte>(Encoding.ASCII.GetBytes("WAVE"));
			foreach ((string tag, byte[] data) in chunks)
			{
				body.AddRange(Encoding.ASCII.GetBytes(tag));
				body.AddRange(BitConverter.GetBytes(data.Length));
				body.AddRange(data);
				if ((data.Length & 1) == 1)
				{
					body.Add(0);
				}
			}
			List<byte> file = new List<byte>(Encoding.ASCII.GetBytes("RIFF"));
			file.AddRange(BitConverter.GetBytes(body.Count));
			file.AddRange(body);
			return(file.ToArray());
		}

		/// <summary>
		/// Builds a format chunk's body
		/// </summary>
		/// <param name="format">The format, 1 for PCM</param>
		/// <param name="channels">How many channels</param>
		/// <param name="rate">Samples a second per channel</param>
		/// <param name="bits">Bits a sample</param>
		/// <returns>The body</returns>
		private static byte[] Format(short format, short channels, int rate, short bits)
		{
			List<byte> data = new List<byte>();
			data.AddRange(BitConverter.GetBytes(format));
			data.AddRange(BitConverter.GetBytes(channels));
			data.AddRange(BitConverter.GetBytes(rate));
			data.AddRange(BitConverter.GetBytes(rate * channels * bits / 8));
			data.AddRange(BitConverter.GetBytes((short)(channels * bits / 8)));
			data.AddRange(BitConverter.GetBytes(bits));
			return(data.ToArray());
		}

		/// <summary>
		/// Builds a data chunk's body of 16-bit samples
		/// </summary>
		/// <param name="samples">The samples</param>
		/// <returns>The body</returns>
		private static byte[] Samples(params short[] samples)
		{
			List<byte> data = new List<byte>();
			foreach (short sample in samples)
			{
				data.AddRange(BitConverter.GetBytes(sample));
			}
			return(data.ToArray());
		}

		/// <summary>
		/// Checks that a mono file's samples come out from -1 to 1 with its rate
		/// </summary>
		[Fact]
		public void ReadsMono()
		{
			WavData wav = WavData.Read(Wav(("fmt ", Format(1, 1, 48000, 16)), ("data", Samples(0, 16384, -32768, 32767))));
			Assert.NotNull(wav);
			Assert.Equal(1, wav.Channels);
			Assert.Equal(48000, wav.Rate);
			Assert.Equal(new float[] { 0f, 0.5f, -1f, 32767f / 32768f }, wav.Samples);
		}

		/// <summary>
		/// Checks that a stereo file keeps its channels interleaved
		/// </summary>
		[Fact]
		public void ReadsStereo()
		{
			WavData wav = WavData.Read(Wav(("fmt ", Format(1, 2, 44100, 16)), ("data", Samples(16384, -16384))));
			Assert.NotNull(wav);
			Assert.Equal(2, wav.Channels);
			Assert.Equal(new float[] { 0.5f, -0.5f }, wav.Samples);
		}

		/// <summary>
		/// Checks that chunks besides the format and data, an odd-length one with its padding included, are skipped
		/// </summary>
		[Fact]
		public void SkipsOtherChunks()
		{
			WavData wav = WavData.Read(Wav(("LIST", new byte[] { 1, 2, 3 }), ("fmt ", Format(1, 1, 22050, 16)), ("data", Samples(-16384))));
			Assert.NotNull(wav);
			Assert.Equal(22050, wav.Rate);
			Assert.Equal(new float[] { -0.5f }, wav.Samples);
		}

		/// <summary>
		/// Checks that what isn't a 16-bit PCM WAV file isn't read
		/// </summary>
		[Fact]
		public void RefusesOthers()
		{
			Assert.Null(WavData.Read(null));
			Assert.Null(WavData.Read(Encoding.ASCII.GetBytes("not a wav file")));
			Assert.Null(WavData.Read(Wav(("fmt ", Format(3, 1, 48000, 32)), ("data", new byte[8]))));
			Assert.Null(WavData.Read(Wav(("fmt ", Format(1, 1, 48000, 8)), ("data", new byte[4]))));
			Assert.Null(WavData.Read(Wav(("data", Samples(1, 2)))));
		}

		/// <summary>
		/// Checks that the deer's snort carried in the DLL can be read
		/// </summary>
		[Fact]
		public void ReadsDeerSnort()
		{
			using (System.IO.Stream stream = typeof(Plugin).Assembly.GetManifestResourceStream("Farming/Sounds/deer_pet.wav"))
			{
				Assert.NotNull(stream);
				using (System.IO.MemoryStream memory = new System.IO.MemoryStream())
				{
					stream.CopyTo(memory);
					WavData wav = WavData.Read(memory.ToArray());
					Assert.NotNull(wav);
					Assert.NotEmpty(wav.Samples);
				}
			}
		}

		/// <summary>
		/// Checks that a chunk running past the end of the file isn't read
		/// </summary>
		[Fact]
		public void RefusesCutShort()
		{
			byte[] whole = Wav(("fmt ", Format(1, 1, 48000, 16)), ("data", Samples(1, 2, 3, 4)));
			byte[] cut = new byte[whole.Length - 2];
			Array.Copy(whole, cut, cut.Length);
			Assert.Null(WavData.Read(cut));
		}
	}
}
