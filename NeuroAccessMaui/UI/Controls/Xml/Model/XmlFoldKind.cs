namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// What a long value folded in the text of XML holds, which decides the words on its chip.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum XmlFoldKind
	{
		/// <summary>
		/// Base64 that starts like a PNG, JPEG, GIF or WebP picture, such as "Image, 74 KB".
		/// </summary>
		Picture,

		/// <summary>
		/// Other base64, such as "Binary data, 74 KB".
		/// </summary>
		Binary,

		/// <summary>
		/// Text, such as "Text, 112,000 characters".
		/// </summary>
		Text
	}
}
