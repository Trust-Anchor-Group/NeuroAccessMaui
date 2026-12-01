using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// What the row at the bottom of the ID card on Home shows for the user's latest application for a Personal ID: what the
	/// application is, its state in words, and where a tap leads. The row is one button, with the two lines as its spoken
	/// name.
	/// </summary>
	public sealed record HomeApplicationRow
	{
		/// <summary>
		/// The row's state.
		/// </summary>
		public IdApplicationRowState State { get; init; }

		/// <summary>
		/// The stable key of the state, which keys the row's automation id.
		/// </summary>
		public string StateKey { get; init; } = string.Empty;

		/// <summary>
		/// What the application is: "Personal ID application", or "New Personal ID" under a Personal ID.
		/// </summary>
		public string Title { get; init; } = string.Empty;

		/// <summary>
		/// The application's state in words, such as "Checking automatically".
		/// </summary>
		public string StatusText { get; init; } = string.Empty;

		/// <summary>
		/// If the state is said in the danger colour. The words say it too.
		/// </summary>
		public bool IsWarning { get; init; }

		/// <summary>
		/// If a tap continues the form of an application that is not sent, rather than opening the application's status.
		/// </summary>
		public bool ContinuesForm { get; init; }

		/// <summary>
		/// The identifier of the application, which keys what the phone remembers about it, or null when it is not known.
		/// </summary>
		public string? ApplicationId { get; init; }

		/// <summary>
		/// What screen readers say for the row: what the application is, and its state, such as "Personal ID application,
		/// Checking automatically".
		/// </summary>
		public string Description => string.Join(", ", this.Title, this.StatusText);

		/// <summary>
		/// Creates what the row shows for an application.
		/// </summary>
		/// <param name="State">The row's state. It must not be <see cref="IdApplicationRowState.None"/>.</param>
		/// <param name="CardState">The state of the ID card the row is under.</param>
		/// <param name="NextStep">The next step of an application that is not sent, as it reads inside a sentence, or null when
		/// it can't be told.</param>
		/// <param name="ApplicationId">The identifier of the application, if known.</param>
		/// <returns>What the row shows.</returns>
		public static HomeApplicationRow From(IdApplicationRowState State, IdCardState CardState, string? NextStep, string? ApplicationId)
		{
			string? StatusKey = IdApplicationRowMapper.StatusKeyOf(State, CardState, !string.IsNullOrWhiteSpace(NextStep));

			return new HomeApplicationRow
			{
				State = State,
				StateKey = IdApplicationRowMapper.KeyOf(State),
				Title = ServiceRef.Localizer[IdApplicationRowMapper.TitleKeyOf(CardState)].Value,
				StatusText = StatusTextOf(StatusKey, NextStep),
				IsWarning = IdApplicationRowMapper.IsWarning(State),
				ContinuesForm = IdApplicationRowMapper.ContinuesForm(State),
				ApplicationId = ApplicationId
			};
		}

		/// <summary>
		/// Gets the state in words, with the next step put in when the text names it.
		/// </summary>
		/// <param name="StatusKey">The name of the text, or null when no row shows.</param>
		/// <param name="NextStep">The next step of an application that is not sent, if known.</param>
		/// <returns>The text.</returns>
		private static string StatusTextOf(string? StatusKey, string? NextStep)
		{
			if (StatusKey is null)
				return string.Empty;

			if (StatusKey == IdApplicationRowMapper.NotSentNextKey && !string.IsNullOrWhiteSpace(NextStep))
				return ServiceRef.Localizer[StatusKey, NextStep].Value;

			return ServiceRef.Localizer[StatusKey].Value;
		}
	}
}
