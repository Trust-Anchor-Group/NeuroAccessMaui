namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// A value in the details of XML: an element without elements in it, or an attribute, with its label and its value
	/// written for people.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class XmlValue
	{
		/// <summary>
		/// The length from which a value is long, and shows two lines and "Show all".
		/// </summary>
		public const int LongLength = 100;

		/// <summary>
		/// The label, such as "Authored on".
		/// </summary>
		public required string Label { get; init; }

		/// <summary>
		/// The value as it is shown, such as "18 Dec 2025, 15:30".
		/// </summary>
		public required string Text { get; init; }

		/// <summary>
		/// What a long press copies: the value as it is shown, or the base64 itself for binary data.
		/// </summary>
		public required string CopyText { get; init; }

		/// <summary>
		/// What the value is, which decides how it is drawn and what a tap does.
		/// </summary>
		public XmlValueKind Kind { get; init; } = XmlValueKind.Text;

		/// <summary>
		/// Lines under the value, such as "Currency: TST" for an attribute of an element with text, or "The Owner" under
		/// the person who signed as Owner.
		/// </summary>
		public IReadOnlyList<string> Captions { get; init; } = [];

		/// <summary>
		/// The address a tap opens, for a link.
		/// </summary>
		public string? Url { get; init; }

		/// <summary>
		/// The ID a tap opens, for a role someone signed in.
		/// </summary>
		public string? LegalId { get; init; }

		/// <summary>
		/// The line of the XML the value is on, counted from 1.
		/// </summary>
		public int Line { get; init; }

		/// <summary>
		/// If the value is long, and shows two lines and "Show all".
		/// </summary>
		public bool IsLong => this.Text.Length >= LongLength;
	}
}
