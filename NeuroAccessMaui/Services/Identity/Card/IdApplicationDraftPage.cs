namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// A page of the form of an application that is not sent, as the row under the ID card sees it: its title, if it shows,
	/// and if the user has filled in all it asks for.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	/// <param name="Title">The page's title in the user's language, if it has one.</param>
	/// <param name="IsVisible">If the form shows the page, by its condition and the values filled in so far.</param>
	/// <param name="IsFinished">If every detail the page shows and requires has a value.</param>
	public sealed record IdApplicationDraftPage(string? Title, bool IsVisible, bool IsFinished);
}
