using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// What the row at the bottom of the ID card on Home shows for the user's latest sent application for a Personal ID: its
	/// state in a word or two, under the row's name, ID applications. The row is one button, with the two lines as its
	/// spoken name.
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
		/// The application's state in a word or two, such as "In review".
		/// </summary>
		public string StatusText { get; init; } = string.Empty;

		/// <summary>
		/// If the state is said in the danger colour. The words say it too.
		/// </summary>
		public bool IsWarning { get; init; }

		/// <summary>
		/// The identifier of the application, which keys what the phone remembers about it, or null when it is not known.
		/// </summary>
		public string? ApplicationId { get; init; }

		/// <summary>
		/// Creates what the row shows for a sent application.
		/// </summary>
		/// <param name="State">The row's state. Home must show it (<see cref="IdApplicationRowMapper.ShowsOnHome"/>).</param>
		/// <param name="ApplicationId">The identifier of the application, if known.</param>
		/// <returns>What the row shows.</returns>
		public static HomeApplicationRow From(IdApplicationRowState State, string? ApplicationId)
		{
			string? StatusKey = IdApplicationRowMapper.StatusKeyOf(State);

			return new HomeApplicationRow
			{
				State = State,
				StateKey = IdApplicationRowMapper.KeyOf(State),
				StatusText = StatusKey is null ? string.Empty : ServiceRef.Localizer[StatusKey].Value,
				IsWarning = IdApplicationRowMapper.IsWarning(State),
				ApplicationId = ApplicationId
			};
		}
	}
}
