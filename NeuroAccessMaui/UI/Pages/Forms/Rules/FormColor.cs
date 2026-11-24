using System.Globalization;

namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// A colour as a form sends it: red, green, blue and, for xdc:colorAlpha, opacity, each from 0 to 255.
	/// </summary>
	/// <param name="Red">Red, from 0 to 255.</param>
	/// <param name="Green">Green, from 0 to 255.</param>
	/// <param name="Blue">Blue, from 0 to 255.</param>
	/// <param name="Alpha">Opacity, from 0 (clear) to 255 (solid).</param>
	public readonly record struct FormColor(byte Red, byte Green, byte Blue, byte Alpha)
	{
		/// <summary>
		/// Reads a colour written as hexadecimal digits, RRGGBB or RRGGBBAA, with or without a leading #.
		/// </summary>
		/// <param name="Text">The text to read.</param>
		/// <param name="HasAlpha">If the colour has opacity, so eight digits are expected rather than six.</param>
		/// <param name="Color">The colour read. A colour without opacity is solid.</param>
		/// <returns>If the text is a colour with the expected number of digits.</returns>
		public static bool TryParse(string? Text, bool HasAlpha, out FormColor Color)
		{
			Color = default;

			if (string.IsNullOrWhiteSpace(Text))
				return false;

			string Digits = Text.Trim();
			if (Digits.StartsWith('#'))
				Digits = Digits[1..];

			if (Digits.Length != (HasAlpha ? 8 : 6))
				return false;

			if (!TryParseByte(Digits, 0, out byte R) || !TryParseByte(Digits, 2, out byte G) || !TryParseByte(Digits, 4, out byte B))
				return false;

			byte A = 255;
			if (HasAlpha && !TryParseByte(Digits, 6, out A))
				return false;

			Color = new FormColor(R, G, B, A);
			return true;
		}

		/// <summary>
		/// Tells if two colour codes give the same colour, whatever their case and whether they start with a #.
		/// </summary>
		/// <param name="First">The first colour code.</param>
		/// <param name="Second">The second colour code.</param>
		/// <param name="HasAlpha">If the colours have opacity, so eight digits are expected rather than six.</param>
		/// <returns>If both are colours, and the same one.</returns>
		public static bool IsSame(string? First, string? Second, bool HasAlpha)
		{
			return TryParse(First, HasAlpha, out FormColor A) && TryParse(Second, HasAlpha, out FormColor B) && A == B;
		}

		/// <summary>
		/// Writes the colour as the form expects it: six or eight upper-case hexadecimal digits, without a #.
		/// </summary>
		/// <param name="HasAlpha">If the opacity is written too, as the last two digits.</param>
		/// <returns>The hexadecimal digits.</returns>
		public string ToHex(bool HasAlpha)
		{
			string Hex = this.Red.ToString("X2", CultureInfo.InvariantCulture) +
				this.Green.ToString("X2", CultureInfo.InvariantCulture) +
				this.Blue.ToString("X2", CultureInfo.InvariantCulture);

			if (HasAlpha)
				Hex += this.Alpha.ToString("X2", CultureInfo.InvariantCulture);

			return Hex;
		}

		private static bool TryParseByte(string Digits, int Start, out byte Value)
		{
			return byte.TryParse(Digits.AsSpan(Start, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out Value);
		}
	}
}
