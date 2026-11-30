using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// Writes the values of XML for people: dates and times in the app's date format and the phone's local time, months,
	/// durations, yes and no, web addresses as links and long base64 as binary data, or as a picture when it holds one.
	/// Every other number and code is kept exactly as it is written.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static partial class XmlValueFormat
	{
		/// <summary>
		/// The length from which a run of base64 counts as binary data.
		/// </summary>
		public const int MinBase64Length = 64;

		/// <summary>
		/// The app's date format, such as "18 Dec 2025".
		/// </summary>
		private const string dateFormat = "d MMM yyyy";

		/// <summary>
		/// The bytes decoded to tell a picture's kind: enough for the signature of each kind, WebP's being the longest.
		/// </summary>
		private const int pictureSniffBytes = 12;

		/// <summary>
		/// The characters of base64 that decode to <see cref="pictureSniffBytes"/> bytes.
		/// </summary>
		private const int pictureSniffCharacters = pictureSniffBytes / 3 * 4;

		/// <summary>
		/// The shortest line of base64 that is joined with the lines after it, as MIME and XML signatures wrap base64 at 64 or
		/// 76 characters. Words of text are far shorter, so text is never taken for wrapped base64.
		/// </summary>
		private const int minWrappedLine = 40;

		/// <summary>
		/// Writes a value for people.
		/// </summary>
		/// <param name="Raw">The value as the XML writes it, with its white space collapsed.</param>
		/// <param name="Wording">The words to use.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <param name="Zone">The phone's time zone.</param>
		/// <returns>The value as it is shown, what it is, and for a link, the address a tap opens. Base64 that holds a picture
		/// is shown as binary data until the picture is read, and as that if it can't be.</returns>
		public static (string Text, XmlValueKind Kind, string? Url) Format(string Raw, XmlViewWording Wording, CultureInfo Culture,
			TimeZoneInfo Zone)
		{
			if (IsWebAddress(Raw))
			{
				string Shown = Raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? Raw[8..] : Raw;
				return (Shown, XmlValueKind.Link, Raw);
			}

			if (IsBinary(Raw, out string? Base64, out long Size))
			{
				string Text = string.Format(Culture, Wording.BinaryData, ContractFileRules.FormatSize(Size, Culture));
				return (Text, IsPicture(Base64, Size) ? XmlValueKind.Picture : XmlValueKind.Binary, null);
			}

			return (FormatText(Raw, Wording, Culture, Zone), XmlValueKind.Text, null);
		}

		/// <summary>
		/// Writes a value as text for people: a date, a time, a month, a duration, or yes or no, else the value as it is.
		/// </summary>
		/// <param name="Raw">The value as the XML writes it, with its white space collapsed.</param>
		/// <param name="Wording">The words to use.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <param name="Zone">The phone's time zone.</param>
		/// <returns>The text.</returns>
		public static string FormatText(string Raw, XmlViewWording Wording, CultureInfo Culture, TimeZoneInfo Zone)
		{
			if (Raw == "true")
				return Wording.Yes;

			if (Raw == "false")
				return Wording.No;

			if (TryDateTime(Raw, Culture, Zone, out string? Text) ||
				TryDate(Raw, Culture, out Text) ||
				TryYearMonth(Raw, Culture, out Text) ||
				TryDuration(Raw, Wording, Culture, out Text))
			{
				return Text;
			}

			return Raw;
		}

		/// <summary>
		/// Collapses the white space of a text: trims it, and turns each run of spaces, tabs and line breaks into one space.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The collapsed text.</returns>
		public static string Collapse(string Text)
		{
			StringBuilder Result = new(Text.Length);
			bool Space = false;

			foreach (char Ch in Text)
			{
				if (char.IsWhiteSpace(Ch))
					Space = Result.Length > 0;
				else
				{
					if (Space)
						Result.Append(' ');

					Result.Append(Ch);
					Space = false;
				}
			}

			return Result.ToString();
		}

		/// <summary>
		/// Checks if a value looks like an address with a scheme, such as <c>http://…</c>, <c>urn:oid:…</c> or
		/// <c>tel:…</c>: a scheme, a colon and more, without spaces. Previews skip such values.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <returns>If it looks like an address.</returns>
		public static bool IsUriLike(string Value)
		{
			return UriLike().IsMatch(Value);
		}

		/// <summary>
		/// Checks if a value is a web address, which opens as a link.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <returns>If it is an http or https address.</returns>
		public static bool IsWebAddress(string Value)
		{
			return (Value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
				Value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) &&
				Uri.TryCreate(Value, UriKind.Absolute, out Uri? Address) &&
				!string.IsNullOrEmpty(Address.Host) &&
				!Value.Any(char.IsWhiteSpace);
		}

		/// <summary>
		/// Checks if a value is long base64: at least <see cref="MinBase64Length"/> characters of the base64 alphabet only,
		/// without spaces, in whole groups of four, with at most two <c>=</c> at the end. Hexadecimal, such as a digest, and
		/// numbers are kept as written, so a value of digits and the letters A to F only doesn't count.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <param name="Size">The size of the decoded data, in bytes.</param>
		/// <returns>If it is long base64.</returns>
		public static bool IsBase64(string Value, out long Size)
		{
			return IsBase64(Value.AsSpan(), out Size);
		}

		/// <summary>
		/// Checks if a value is long base64, written on one line or wrapped onto lines of the same length, as MIME and XML
		/// signatures write it. With its white space collapsed, wrapped base64 is lines of at least
		/// <see cref="minWrappedLine"/> characters joined by single spaces, with a last line no longer than the others.
		/// </summary>
		/// <param name="Value">The value, with its white space collapsed.</param>
		/// <param name="Base64">The base64 without the spaces between its lines.</param>
		/// <param name="Size">The size of the decoded data, in bytes.</param>
		/// <returns>If it is long base64.</returns>
		public static bool IsBinary(string Value, [NotNullWhen(true)] out string? Base64, out long Size)
		{
			Base64 = null;
			Size = 0;

			if (!Value.Contains(' '))
			{
				if (!IsBase64(Value, out Size))
					return false;

				Base64 = Value;
				return true;
			}

			string[] Lines = Value.Split(' ');
			int Width = Lines[0].Length;

			if (Width < minWrappedLine)
				return false;

			for (int i = 1; i < Lines.Length; i++)
			{
				int Length = Lines[i].Length;

				if (Length == 0 || Length > Width || (i < Lines.Length - 1 && Length != Width))
					return false;
			}

			string Joined = string.Concat(Lines);
			if (!IsBase64(Joined, out Size))
				return false;

			Base64 = Joined;
			return true;
		}

		/// <summary>
		/// Checks if a stretch of text is long base64, as <see cref="IsBase64(string, out long)"/> does.
		/// </summary>
		/// <param name="Value">The text.</param>
		/// <param name="Size">The size of the decoded data, in bytes.</param>
		/// <returns>If it is long base64.</returns>
		public static bool IsBase64(ReadOnlySpan<char> Value, out long Size)
		{
			Size = 0;

			if (Value.Length < MinBase64Length || Value.Length % 4 != 0)
				return false;

			int Padding = Value.EndsWith("==") ? 2 : Value.EndsWith("=") ? 1 : 0;
			bool OnlyHex = true;

			for (int i = 0; i < Value.Length - Padding; i++)
			{
				char Ch = Value[i];

				if (!char.IsAsciiLetterOrDigit(Ch) && Ch is not ('+' or '/'))
					return false;

				if (!char.IsAsciiHexDigit(Ch))
					OnlyHex = false;
			}

			if (OnlyHex)
				return false;

			Size = Value.Length / 4 * 3 - Padding;
			return true;
		}

		/// <summary>
		/// Tells the kind of picture long base64 holds, from the first bytes it decodes to, without decoding the rest.
		/// </summary>
		/// <param name="Base64">Long base64, as <see cref="IsBase64(ReadOnlySpan{char}, out long)"/> accepts.</param>
		/// <returns>A PNG, JPEG, GIF or WebP picture, or <see cref="LogoFormat.Unknown"/> for anything else, an SVG document
		/// included.</returns>
		public static LogoFormat PictureFormat(ReadOnlySpan<char> Base64)
		{
			Span<byte> Start = stackalloc byte[pictureSniffBytes];

			if (Base64.Length < pictureSniffCharacters ||
				!Convert.TryFromBase64Chars(Base64[..pictureSniffCharacters], Start, out int Written))
			{
				return LogoFormat.Unknown;
			}

			LogoFormat Format = LogoRules.FormatOf(Start[..Written]);
			return Format is LogoFormat.Png or LogoFormat.Jpeg or LogoFormat.Gif or LogoFormat.WebP ? Format : LogoFormat.Unknown;
		}

		/// <summary>
		/// Checks if long base64 holds a picture the details show: a PNG, JPEG, GIF or WebP picture no larger than
		/// <see cref="ImageLimits.MaxFileBytes"/>.
		/// </summary>
		/// <param name="Base64">Long base64.</param>
		/// <param name="Size">The size of the decoded data, in bytes.</param>
		/// <returns>If it holds such a picture.</returns>
		public static bool IsPicture(ReadOnlySpan<char> Base64, long Size)
		{
			return ImageLimits.IsAcceptableFileSize(Size) && PictureFormat(Base64) != LogoFormat.Unknown;
		}

		/// <summary>
		/// Writes an <c>xs:dateTime</c> in the app's date format with the time of day, such as "18 Dec 2025, 15:30". A time
		/// with a time zone is shown in the phone's local time; one without is shown as it is written.
		/// </summary>
		/// <param name="Raw">The value.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <param name="Zone">The phone's time zone.</param>
		/// <param name="Text">The date and time for people.</param>
		/// <returns>If the value is an <c>xs:dateTime</c>.</returns>
		public static bool TryDateTime(string Raw, CultureInfo Culture, TimeZoneInfo Zone, [NotNullWhen(true)] out string? Text)
		{
			Text = null;
			Match M = DateTimePattern().Match(Raw);

			if (!M.Success)
				return false;

			DateTime Local;

			if (M.Groups["zone"].Success)
			{
				if (!DateTimeOffset.TryParse(Raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset Moment))
					return false;

				Local = TimeZoneInfo.ConvertTime(Moment, Zone).DateTime;
			}
			else if (!DateTime.TryParse(Raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out Local))
				return false;

			Text = Local.ToString(dateFormat, Culture) + ", " + Local.ToString(Culture.DateTimeFormat.ShortTimePattern, Culture);
			return true;
		}

		/// <summary>
		/// Writes an <c>xs:date</c> in the app's date format, such as "1 Jan 1970".
		/// </summary>
		/// <param name="Raw">The value.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <param name="Text">The date for people.</param>
		/// <returns>If the value is an <c>xs:date</c>.</returns>
		public static bool TryDate(string Raw, CultureInfo Culture, [NotNullWhen(true)] out string? Text)
		{
			Text = null;

			if (!DatePattern().IsMatch(Raw) ||
				!DateTime.TryParseExact(Raw[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime Date))
			{
				return false;
			}

			Text = Date.ToString(dateFormat, Culture);
			return true;
		}

		/// <summary>
		/// Writes an <c>xs:gYearMonth</c> as a month and year, such as "November 2026".
		/// </summary>
		/// <param name="Raw">The value.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <param name="Text">The month for people.</param>
		/// <returns>If the value is an <c>xs:gYearMonth</c>.</returns>
		public static bool TryYearMonth(string Raw, CultureInfo Culture, [NotNullWhen(true)] out string? Text)
		{
			Text = null;

			if (!YearMonthPattern().IsMatch(Raw) ||
				!DateTime.TryParseExact(Raw[..7], "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime Month))
			{
				return false;
			}

			Text = Month.ToString(Culture.DateTimeFormat.YearMonthPattern, Culture);
			return true;
		}

		/// <summary>
		/// Writes an <c>xs:duration</c> for people, such as "1 year" or "2 days, 3 hours".
		/// </summary>
		/// <param name="Raw">The value, such as <c>P1Y</c> or <c>P2DT3H</c>.</param>
		/// <param name="Wording">The words to use.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <param name="Text">The duration for people.</param>
		/// <returns>If the value is an <c>xs:duration</c> longer than zero.</returns>
		public static bool TryDuration(string Raw, XmlViewWording Wording, CultureInfo Culture, [NotNullWhen(true)] out string? Text)
		{
			Text = null;
			Match M = DurationPattern().Match(Raw);

			if (!M.Success || M.Length == 1 || Raw.EndsWith('T') || Raw.EndsWith('P'))
				return false;

			List<string> Parts = [];

			if (!AddUnit(Parts, M.Groups["y"], Wording.Year, Wording.Years, Culture) ||
				!AddUnit(Parts, M.Groups["mo"], Wording.Month, Wording.Months, Culture) ||
				!AddUnit(Parts, M.Groups["d"], Wording.Day, Wording.Days, Culture) ||
				!AddUnit(Parts, M.Groups["h"], Wording.Hour, Wording.Hours, Culture) ||
				!AddUnit(Parts, M.Groups["mi"], Wording.Minute, Wording.Minutes, Culture) ||
				!AddUnit(Parts, M.Groups["s"], Wording.Second, Wording.Seconds, Culture))
			{
				return false;
			}

			if (Parts.Count == 0)
				return false;

			Text = string.Join(", ", Parts);

			if (M.Groups["neg"].Success)
				Text = Wording.Negative + " " + Text;

			return true;
		}

		/// <summary>
		/// Adds an amount of a unit of a duration, such as "3 hours", when the duration has it and it isn't zero.
		/// </summary>
		/// <param name="Parts">The parts of the duration so far.</param>
		/// <param name="Group">The amount as the duration writes it, if it has one.</param>
		/// <param name="One">The unit's name for one, such as "hour".</param>
		/// <param name="Many">The unit's name for several, such as "hours".</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <returns>If the amount could be read.</returns>
		private static bool AddUnit(List<string> Parts, Group Group, string One, string Many, CultureInfo Culture)
		{
			if (!Group.Success)
				return true;

			if (!decimal.TryParse(Group.Value.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
				out decimal Amount))
			{
				return false;
			}

			if (Amount != 0)
				Parts.Add(Amount.ToString(Culture) + " " + (Amount == 1 ? One : Many));

			return true;
		}

		/// <summary>
		/// An <c>xs:dateTime</c>, with an optional fraction of a second and an optional time zone.
		/// </summary>
		[GeneratedRegex(@"^-?\d{4,}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?(?<zone>Z|[+-]\d{2}:\d{2})?$", RegexOptions.CultureInvariant)]
		private static partial Regex DateTimePattern();

		/// <summary>
		/// An <c>xs:date</c>, with an optional time zone.
		/// </summary>
		[GeneratedRegex(@"^\d{4}-\d{2}-\d{2}(Z|[+-]\d{2}:\d{2})?$", RegexOptions.CultureInvariant)]
		private static partial Regex DatePattern();

		/// <summary>
		/// An <c>xs:gYearMonth</c>, with an optional time zone.
		/// </summary>
		[GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])(Z|[+-]\d{2}:\d{2})?$", RegexOptions.CultureInvariant)]
		private static partial Regex YearMonthPattern();

		/// <summary>
		/// An <c>xs:duration</c>, such as <c>P1Y2M3DT4H5M6.5S</c>.
		/// </summary>
		[GeneratedRegex(@"^(?<neg>-)?P(?:(?<y>\d+)Y)?(?:(?<mo>\d+)M)?(?:(?<d>\d+)D)?(?:T(?:(?<h>\d+)H)?(?:(?<mi>\d+)M)?(?:(?<s>\d+(?:[.,]\d+)?)S)?)?$",
			RegexOptions.CultureInvariant)]
		private static partial Regex DurationPattern();

		/// <summary>
		/// A scheme, a colon and more, without spaces, such as <c>urn:oid:1.2.3</c>.
		/// </summary>
		[GeneratedRegex(@"^[A-Za-z][A-Za-z0-9+.\-]*:\S+$", RegexOptions.CultureInvariant)]
		private static partial Regex UriLike();
	}
}
