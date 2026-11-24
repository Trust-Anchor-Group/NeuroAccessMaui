namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Reads the width and height of an image from its first bytes, without decoding it: PNG, JPEG, GIF and WebP.
	/// </summary>
	public static class FormImageSize
	{
		/// <summary>
		/// The eight bytes every PNG file starts with.
		/// </summary>
		private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

		/// <summary>
		/// Reads an image's size.
		/// </summary>
		/// <param name="Bytes">The image file's bytes.</param>
		/// <param name="Width">The width in pixels.</param>
		/// <param name="Height">The height in pixels.</param>
		/// <returns>If the bytes start a PNG, JPEG, GIF or WebP image whose size could be read.</returns>
		public static bool TryRead(ReadOnlySpan<byte> Bytes, out int Width, out int Height)
		{
			Width = 0;
			Height = 0;

			if (Bytes.StartsWith(PngSignature))
				return TryReadPng(Bytes, out Width, out Height);

			if (Bytes.Length >= 3 && Bytes[0] == 0xFF && Bytes[1] == 0xD8 && Bytes[2] == 0xFF)
				return TryReadJpeg(Bytes, out Width, out Height);

			if (Bytes.Length >= 10 && Bytes[0] == (byte)'G' && Bytes[1] == (byte)'I' && Bytes[2] == (byte)'F')
			{
				Width = Bytes[6] | (Bytes[7] << 8);
				Height = Bytes[8] | (Bytes[9] << 8);
				return Width > 0 && Height > 0;
			}

			if (Bytes.Length >= 16 && Bytes[..4].SequenceEqual("RIFF"u8) && Bytes.Slice(8, 4).SequenceEqual("WEBP"u8))
				return TryReadWebP(Bytes, out Width, out Height);

			return false;
		}

		private static bool TryReadPng(ReadOnlySpan<byte> Bytes, out int Width, out int Height)
		{
			Width = 0;
			Height = 0;

			// The first chunk is the header, IHDR: its width and height follow the chunk's length and name.
			if (Bytes.Length < 24 || !Bytes.Slice(12, 4).SequenceEqual("IHDR"u8))
				return false;

			long W = ReadBigEndian32(Bytes, 16);
			long H = ReadBigEndian32(Bytes, 20);

			if (W <= 0 || H <= 0 || W > int.MaxValue || H > int.MaxValue)
				return false;

			Width = (int)W;
			Height = (int)H;
			return true;
		}

		private static bool TryReadJpeg(ReadOnlySpan<byte> Bytes, out int Width, out int Height)
		{
			Width = 0;
			Height = 0;

			int i = 2;

			while (i + 3 < Bytes.Length)
			{
				if (Bytes[i] != 0xFF)
					return false;

				byte Marker = Bytes[i + 1];

				// Fill bytes before a marker.
				if (Marker == 0xFF)
				{
					i++;
					continue;
				}

				// Markers without a length: the start of the image, restart markers and TEM.
				if (Marker == 0xD8 || Marker == 0x01 || (Marker >= 0xD0 && Marker <= 0xD7))
				{
					i += 2;
					continue;
				}

				// The end of the image, or the start of the scan, before any frame header.
				if (Marker == 0xD9 || Marker == 0xDA)
					return false;

				int Length = (Bytes[i + 2] << 8) | Bytes[i + 3];
				if (Length < 2)
					return false;

				if (IsFrameHeader(Marker))
				{
					if (i + 8 >= Bytes.Length)
						return false;

					Height = (Bytes[i + 5] << 8) | Bytes[i + 6];
					Width = (Bytes[i + 7] << 8) | Bytes[i + 8];
					return Width > 0 && Height > 0;
				}

				i += 2 + Length;
			}

			return false;
		}

		private static bool IsFrameHeader(byte Marker)
		{
			return Marker >= 0xC0 && Marker <= 0xCF && Marker != 0xC4 && Marker != 0xC8 && Marker != 0xCC;
		}

		private static bool TryReadWebP(ReadOnlySpan<byte> Bytes, out int Width, out int Height)
		{
			Width = 0;
			Height = 0;

			ReadOnlySpan<byte> Chunk = Bytes.Slice(12, 4);

			if (Chunk.SequenceEqual("VP8X"u8))
			{
				// The extended format gives the canvas size, less one, as two 24-bit numbers.
				if (Bytes.Length < 30)
					return false;

				Width = 1 + (Bytes[24] | (Bytes[25] << 8) | (Bytes[26] << 16));
				Height = 1 + (Bytes[27] | (Bytes[28] << 8) | (Bytes[29] << 16));
				return true;
			}

			if (Chunk.SequenceEqual("VP8 "u8))
			{
				// A lossy image: a frame tag, a start code, then the width and height in 14 bits each.
				if (Bytes.Length < 30 || Bytes[23] != 0x9D || Bytes[24] != 0x01 || Bytes[25] != 0x2A)
					return false;

				Width = (Bytes[26] | (Bytes[27] << 8)) & 0x3FFF;
				Height = (Bytes[28] | (Bytes[29] << 8)) & 0x3FFF;
				return Width > 0 && Height > 0;
			}

			if (Chunk.SequenceEqual("VP8L"u8))
			{
				// A lossless image: a signature byte, then the width and height, less one, in 14 bits each.
				if (Bytes.Length < 25 || Bytes[20] != 0x2F)
					return false;

				Width = 1 + (Bytes[21] | ((Bytes[22] & 0x3F) << 8));
				Height = 1 + ((Bytes[22] >> 6) | (Bytes[23] << 2) | ((Bytes[24] & 0x0F) << 10));
				return true;
			}

			return false;
		}

		private static long ReadBigEndian32(ReadOnlySpan<byte> Bytes, int Start)
		{
			return ((long)Bytes[Start] << 24) | ((long)Bytes[Start + 1] << 16) | ((long)Bytes[Start + 2] << 8) | Bytes[Start + 3];
		}
	}
}
