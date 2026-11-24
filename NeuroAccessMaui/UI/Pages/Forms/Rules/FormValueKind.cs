namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// The kind of value a single-value form field holds, which decides the input the page shows for it.
	/// </summary>
	public enum FormValueKind
	{
		/// <summary>
		/// Any text.
		/// </summary>
		Text,

		/// <summary>
		/// A web address (xs:anyURI).
		/// </summary>
		Uri,

		/// <summary>
		/// A whole number from -128 to 127 (xs:byte).
		/// </summary>
		Byte,

		/// <summary>
		/// A whole number that fits in 16 bits (xs:short).
		/// </summary>
		Short,

		/// <summary>
		/// A whole number that fits in 32 bits (xs:int).
		/// </summary>
		Int,

		/// <summary>
		/// A whole number that fits in 64 bits (xs:long).
		/// </summary>
		Long,

		/// <summary>
		/// A whole number of any size (xs:integer).
		/// </summary>
		Integer,

		/// <summary>
		/// A decimal number (xs:decimal).
		/// </summary>
		Decimal,

		/// <summary>
		/// A floating-point number (xs:double).
		/// </summary>
		Double,

		/// <summary>
		/// Yes or no (xs:boolean).
		/// </summary>
		Boolean,

		/// <summary>
		/// A date (xs:date), sent as yyyy-MM-dd.
		/// </summary>
		Date,

		/// <summary>
		/// A time of day (xs:time), sent as HH:mm:ss.
		/// </summary>
		Time,

		/// <summary>
		/// A date and a time (xs:dateTime).
		/// </summary>
		DateTime,

		/// <summary>
		/// A length of time (xs:duration), sent as PT#H#M#S.
		/// </summary>
		Duration,

		/// <summary>
		/// A colour as six hexadecimal digits, RRGGBB (xdc:color).
		/// </summary>
		Color,

		/// <summary>
		/// A colour with opacity as eight hexadecimal digits, RRGGBBAA (xdc:colorAlpha).
		/// </summary>
		ColorAlpha
	}
}
