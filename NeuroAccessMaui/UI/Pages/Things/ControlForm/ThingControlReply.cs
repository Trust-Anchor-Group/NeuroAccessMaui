namespace NeuroAccessMaui.UI.Pages.Things.ControlForm
{
	/// <summary>
	/// What came back when the app sent the changes made in a thing's control form, in plain values, so
	/// <see cref="ThingControlRules"/> can decide what the user is told.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class ThingControlReply
	{
		/// <summary>
		/// A reply for changes that got no answer in time, or could not be sent.
		/// </summary>
		public static ThingControlReply Unanswered { get; } = new() { NoAnswer = true };

		/// <summary>
		/// If no answer came in time, or the changes could not be sent.
		/// </summary>
		public bool NoAnswer { get; init; }

		/// <summary>
		/// If the thing accepted the request. When the owner allowed only some of the changes, it still accepts it.
		/// </summary>
		public bool Ok { get; init; }

		/// <summary>
		/// The error condition the answer gave, such as forbidden or item-not-found, or null.
		/// </summary>
		public string? ErrorCondition { get; init; }

		/// <summary>
		/// The parameters the answer said the thing refused.
		/// </summary>
		public IReadOnlyList<ThingParamError> ParamErrors { get; init; } = [];

		/// <summary>
		/// The parameters the owner allowed, when the answer lists them because the owner allowed only some, or null when it
		/// does not list them.
		/// </summary>
		public IReadOnlyList<string>? AllowedParameters { get; init; }

		/// <summary>
		/// If the answer lists the nodes the owner allowed, and the node the form is about is not among them, so nothing was
		/// changed.
		/// </summary>
		public bool NodeRefused { get; init; }
	}
}
