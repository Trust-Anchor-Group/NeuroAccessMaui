namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// An answer to an access request, as it is sent: yes or no, who it applies to, and what it allows. The app keeps an
	/// answer the server did not confirm, so only the same answer can be sent again.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	/// <param name="Allow">If the answer allows.</param>
	/// <param name="Scope">Who the answer applies to.</param>
	/// <param name="Token">The token, for a token scope, or null.</param>
	/// <param name="Names">The values or settings allowed, or null for all of them or for a no.</param>
	/// <param name="Types">The kinds of values allowed, for a request to read.</param>
	public sealed class ThingAccessAnswer(bool Allow, ThingAccessScope Scope, string? Token, string[]? Names, ThingReadingTypes Types)
	{
		/// <summary>
		/// If the answer allows.
		/// </summary>
		public bool Allow { get; } = Allow;

		/// <summary>
		/// Who the answer applies to.
		/// </summary>
		public ThingAccessScope Scope { get; } = Scope;

		/// <summary>
		/// The token, for a token scope, or null.
		/// </summary>
		public string? Token { get; } = Token;

		/// <summary>
		/// The values or settings allowed, or null for all of them or for a no.
		/// </summary>
		public string[]? Names { get; } = Names;

		/// <summary>
		/// The kinds of values allowed, for a request to read.
		/// </summary>
		public ThingReadingTypes Types { get; } = Types;
	}
}
