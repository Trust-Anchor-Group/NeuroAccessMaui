using System.Globalization;
using System.Security.Cryptography;

namespace NeuroAccessMaui.UI.Controls.Markdown
{
	/// <summary>
	/// The markers that show where a detail of a contract starts and ends in the contract's text, so the text model knows
	/// which parameter a piece of the text shows. They are put in as text around the parameter before the text is written as
	/// Markdown, and taken out again by <see cref="MdDetailMarkerReader"/> when the text model is built.
	/// </summary>
	/// <remarks>
	/// <para>A start is <see cref="Start"/>, the render's token, <see cref="Separator"/>, the number of the detail in
	/// <see cref="MarkdownBuildOptions.DetailMarks"/>, and <see cref="Separator"/>. An end is <see cref="End"/>, the token,
	/// and <see cref="Separator"/>.</para>
	/// <para>The marker characters are for private use, which Markdown neither escapes nor reads as formatting. A template's
	/// text or a typed value can hold them too, so each render gets a token of its own, which nobody can guess. A marker
	/// without the token is read as the text it is.</para>
	/// </remarks>
	public static class MdDetailMarkers
	{
		/// <summary>
		/// Starts a detail.
		/// </summary>
		public const char Start = '\uE000';

		/// <summary>
		/// Ends the token, and the number of a detail that starts.
		/// </summary>
		public const char Separator = '\uE001';

		/// <summary>
		/// Ends a detail.
		/// </summary>
		public const char End = '\uE002';

		/// <summary>
		/// How many random bytes a token has.
		/// </summary>
		private const int tokenBytes = 8;

		/// <summary>
		/// Makes a new token for a render: random hexadecimal digits.
		/// </summary>
		/// <returns>The token.</returns>
		public static string NewToken()
		{
			return Convert.ToHexString(RandomNumberGenerator.GetBytes(tokenBytes));
		}

		/// <summary>
		/// The text that starts a detail.
		/// </summary>
		/// <param name="Token">The render's token.</param>
		/// <param name="Index">The detail's number in <see cref="MarkdownBuildOptions.DetailMarks"/>.</param>
		/// <returns>The text.</returns>
		public static string Open(string Token, int Index)
		{
			return Start + Token + Separator + Index.ToString(CultureInfo.InvariantCulture) + Separator;
		}

		/// <summary>
		/// The text that ends a detail.
		/// </summary>
		/// <param name="Token">The render's token.</param>
		/// <returns>The text.</returns>
		public static string Close(string Token)
		{
			return End + Token + Separator;
		}
	}
}
