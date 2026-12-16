namespace NeuroAccessMaui.UI.Pages.Things.ControlForm
{
	/// <summary>
	/// What the user is told after sending the changes made in a thing's control form: the banner's texts, the fields that
	/// show an error, and if the user can try again.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The texts are named, not localized. Their arguments are given by
	/// <see cref="Kind"/>: the counts for <c>ThingControlSomeApplied</c>, the names of the refused fields for
	/// <c>ThingControlNotAllowed</c>, and the thing's name for the others that take one.
	/// </remarks>
	public sealed class ThingControlOutcome
	{
		/// <summary>
		/// What came of the changes.
		/// </summary>
		public ThingControlOutcomeKind Kind { get; init; }

		/// <summary>
		/// The name of the banner's title, or null when the banner has none.
		/// </summary>
		public string? TitleKey { get; init; }

		/// <summary>
		/// The name of the banner's text, or null when the banner has none.
		/// </summary>
		public string? TextKey { get; init; }

		/// <summary>
		/// The name of the error shown on each field in <see cref="FieldErrorVars"/>, with the thing's name as {0}, or null.
		/// </summary>
		public string? FieldErrorKey { get; init; }

		/// <summary>
		/// The variables of the fields the thing refused, in the order it named them.
		/// </summary>
		public IReadOnlyList<string> FieldErrorVars { get; init; } = [];

		/// <summary>
		/// The variables of the changed fields the owner did not allow, in the order they were sent.
		/// </summary>
		public IReadOnlyList<string> RefusedVars { get; init; } = [];

		/// <summary>
		/// How many changes were sent.
		/// </summary>
		public int SentCount { get; init; }

		/// <summary>
		/// How many of the changes were applied, when the thing says so.
		/// </summary>
		public int AppliedCount { get; init; }

		/// <summary>
		/// If the banner offers to try again with the same changes.
		/// </summary>
		public bool OffersRetry { get; init; }
	}
}
