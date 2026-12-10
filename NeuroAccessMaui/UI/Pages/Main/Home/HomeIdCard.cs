using System.Globalization;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// What the ID card on Home shows for an <see cref="IdCard"/>: its words, its chip, its button, and what a tap on it does.
	/// The card always shows the ID the user has now. Each state has a chip that says the state in words, and at most one
	/// button, only when there is something to do. A tap on the card shows the ID whenever it can be shown.
	/// </summary>
	public sealed record HomeIdCard
	{
		/// <summary>
		/// The card's state.
		/// </summary>
		public IdCardState State { get; init; }

		/// <summary>
		/// The stable key of the state, which keys the card's automation id.
		/// </summary>
		public string StateKey { get; init; } = string.Empty;

		/// <summary>
		/// If the card shows the person, with their picture and name, instead of a title. It does for a Personal ID.
		/// </summary>
		public bool ShowsPerson { get; init; }

		/// <summary>
		/// The name on the ID, when the card shows the person.
		/// </summary>
		public string? Name { get; init; }

		/// <summary>
		/// The colour of the person's picture, or null for the colour that the user's chat address picks.
		/// </summary>
		public Tint? AvatarTint { get; init; }

		/// <summary>
		/// The state, in words, on the chip.
		/// </summary>
		public string ChipText { get; init; } = string.Empty;

		/// <summary>
		/// The colour of the chip.
		/// </summary>
		public Tint ChipTint { get; init; } = Tint.Grey;

		/// <summary>
		/// The icon on the chip, if any.
		/// </summary>
		public Geometry? ChipIcon { get; init; }

		/// <summary>
		/// When a Personal ID that can be used is valid until, in words, or null.
		/// </summary>
		public string? ValidUntilText { get; init; }

		/// <summary>
		/// If <see cref="ValidUntilText"/> shows.
		/// </summary>
		public bool HasValidUntil => !string.IsNullOrEmpty(this.ValidUntilText);

		/// <summary>
		/// The card's title, when it does not show the person.
		/// </summary>
		public string? Title { get; init; }

		/// <summary>
		/// If the chip and the title show at the top, instead of the person.
		/// </summary>
		public bool ShowsTitle => !this.ShowsPerson;

		/// <summary>
		/// What the state means for the user, and what happens next, or null.
		/// </summary>
		public string? Body { get; init; }

		/// <summary>
		/// If <see cref="Body"/> shows.
		/// </summary>
		public bool HasBody => !string.IsNullOrEmpty(this.Body);

		/// <summary>
		/// What the card's button does, or <see cref="IdCardAction.None"/> when the card has none.
		/// </summary>
		public IdCardAction Action { get; init; }

		/// <summary>
		/// The text of the card's button, which gets a Personal ID, renews it, confirms the phone number and email address, or
		/// applies again, or null when the card has none.
		/// </summary>
		public string? ApplicationActionText { get; init; }

		/// <summary>
		/// If the card has its button.
		/// </summary>
		public bool HasApplicationAction => !string.IsNullOrEmpty(this.ApplicationActionText);

		/// <summary>
		/// If the ID in use can be shown, on Show my ID. A tap on the card on Home then shows it, and the card has the code
		/// symbol on its right, centred against the picture and name.
		/// </summary>
		public bool CanShowId { get; init; }

		/// <summary>
		/// What a tap on the card does when it can't show the ID, or <see cref="IdCardAction.None"/> when the tap opens the
		/// list of applications instead.
		/// </summary>
		public IdCardAction TapAction { get; init; }

		/// <summary>
		/// What screen readers say a tap on the card does.
		/// </summary>
		public string TapHint { get; init; } = string.Empty;

		/// <summary>
		/// If the row for the user's ID applications shows at the bottom of the card. It does once the user has signed up and
		/// has an ID.
		/// </summary>
		public bool ShowsApplications { get; init; }

		/// <summary>
		/// Creates what the card shows for an ID card.
		/// </summary>
		/// <param name="Card">The ID card.</param>
		/// <param name="HasApplicationRow">If a sent application is under way, which the row for applications shows. It takes
		/// the place of the buttons that lead to an application. An application that is not sent has no row, so the button
		/// stays and carries on with it.</param>
		/// <returns>What the card on Home shows.</returns>
		public static HomeIdCard From(IdCard Card, bool HasApplicationRow = false)
		{
			ArgumentNullException.ThrowIfNull(Card);

			IdCardButtons Buttons = IdCardStateMapper.ButtonsOf(Card.State, Card.CanShowId, HasApplicationRow);
			IdCardAction TapAction = IdCardStateMapper.ActionOf(Card.State);
			bool CanShowId = Buttons.TapShowsId && !Card.NeedsOnboarding;

			HomeIdCard Common = new()
			{
				State = Card.State,
				StateKey = Card.StateKey,
				Name = Card.FullName,
				Action = Buttons.Action,
				ApplicationActionText = ActionText(Buttons.Action),
				CanShowId = CanShowId,
				TapAction = TapAction,
				TapHint = CanShowId ? Text(nameof(AppResources.IdCardShowMyId)) :
					ActionText(TapAction) ?? Text(nameof(AppResources.IdApplications)),
				ShowsApplications = !Card.NeedsOnboarding && Card.State != IdCardState.NoId
			};

			switch (Card.State)
			{
				case IdCardState.BasicId:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipBasic)),
						Title = Text(nameof(AppResources.IdCardBasicIdTitle)),
						Body = Text(nameof(AppResources.IdCardBasicIdBody))
					};

				case IdCardState.BasicExpiresSoon:
					return Common with
					{
						ChipText = ExpiresText(Card.DaysLeft ?? 0),
						ChipTint = Tint.Orange,
						Title = Text(nameof(AppResources.IdCardBasicIdTitle)),
						Body = Text(nameof(AppResources.IdCardBasicExpiresSoonBody))
					};

				case IdCardState.BasicExpired:
					return Common with
					{
						ChipText = ExpiredText(Card),
						ChipTint = Tint.Red,
						Title = Text(nameof(AppResources.IdCardBasicExpiredTitle)),
						Body = Text(nameof(AppResources.IdCardBasicExpiredBody))
					};

				case IdCardState.Verified:
					return Common with
					{
						ShowsPerson = true,
						ChipText = Text(nameof(AppResources.IdCardChipVerified)),
						ChipTint = Tint.Teal,
						ChipIcon = KitIcons.Verified,
						ValidUntilText = ValidUntilOf(Card)
					};

				case IdCardState.ExpiresSoon:
					return Common with
					{
						ShowsPerson = true,
						ChipText = ExpiresText(Card.DaysLeft ?? 0),
						ChipTint = Tint.Orange,
						ValidUntilText = ValidUntilOf(Card)
					};

				case IdCardState.Expired:
					return Common with
					{
						ShowsPerson = true,
						AvatarTint = Tint.Grey,
						ChipText = ExpiredText(Card),
						ChipTint = Tint.Red
					};

				case IdCardState.Checking:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipChecking)),
						ChipTint = Tint.Blue,
						Title = Text(nameof(AppResources.IdCardCheckingTitle)),
						Body = Text(nameof(AppResources.IdCardCheckingBody))
					};

				case IdCardState.NotApproved:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipNotApproved)),
						ChipTint = Tint.Red,
						Title = Text(nameof(AppResources.IdCardNotApprovedTitle)),
						Body = Card.ReviewMessage is null
							? Text(nameof(AppResources.IdCardNotApprovedBody))
							: Text(nameof(AppResources.IdCardNotApprovedReason), Card.ReviewMessage)
					};

				case IdCardState.Blocked:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipBlocked)),
						ChipTint = Tint.Red,
						Title = Text(nameof(AppResources.IdCardBlockedTitle)),
						Body = Text(nameof(AppResources.IdCardBlockedNewIdBody))
					};

				case IdCardState.Replaced:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipReplaced)),
						Title = Text(nameof(AppResources.IdCardReplacedTitle)),
						Body = Text(nameof(AppResources.IdCardReplacedBody))
					};

				case IdCardState.NoId:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipNoId)),
						Title = Text(nameof(AppResources.IdCardNoIdTitle)),
						Body = Text(nameof(AppResources.IdCardNoIdBody))
					};

				default:
					// The states of an application are never the card's, since an application is a row under the card.
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipBasic)),
						Title = Text(nameof(AppResources.IdCardBasicIdTitle))
					};
			}
		}

		/// <summary>
		/// Gets the text of the card's button, or of what a tap on the card does.
		/// </summary>
		/// <param name="Action">What the button or the tap does.</param>
		/// <returns>The text, or null when the action is none.</returns>
		private static string? ActionText(IdCardAction Action)
		{
			return Action switch
			{
				IdCardAction.GetPersonalId => Text(nameof(AppResources.IdCardBasicTitle)),
				IdCardAction.Renew => Text(nameof(AppResources.IdCardRenew)),
				IdCardAction.ConfirmPhoneAndEmail => Text(nameof(AppResources.IdCardConfirmPhoneAndEmail)),
				IdCardAction.SeeStatus => Text(nameof(AppResources.IdCardSeeStatus)),
				IdCardAction.ApplyAgain => Text(nameof(AppResources.IdCardApplyAgain)),
				_ => null
			};
		}

		/// <summary>
		/// Says when a Personal ID is valid until, such as "Valid until 14 Mar 2028".
		/// </summary>
		/// <param name="Card">The ID card.</param>
		/// <returns>The text, or null when the end is not known.</returns>
		private static string? ValidUntilOf(IdCard Card)
		{
			return Card.ValidTo.HasValue ? Text(nameof(AppResources.IdCardValidUntil), DateText(Card.ValidTo.Value)) : null;
		}

		/// <summary>
		/// Says when an ID expired, such as "Expired 20 Nov 2026", or only that it expired when the day is not known.
		/// </summary>
		/// <param name="Card">The ID card.</param>
		/// <returns>The text.</returns>
		private static string ExpiredText(IdCard Card)
		{
			return Card.ValidTo.HasValue
				? Text(nameof(AppResources.IdCardChipExpiredOn), DateText(Card.ValidTo.Value))
				: Text(nameof(AppResources.Expired));
		}

		/// <summary>
		/// Says how soon an ID expires, as the token pages do.
		/// </summary>
		/// <param name="DaysLeft">Calendar days left until the last valid day.</param>
		/// <returns>The text.</returns>
		private static string ExpiresText(int DaysLeft)
		{
			return DaysLeft switch
			{
				<= 0 => Text(nameof(AppResources.ExpiresToday)),
				1 => Text(nameof(AppResources.ExpiresTomorrow)),
				_ => Text(nameof(AppResources.ExpiresInDays), DaysLeft)
			};
		}

		/// <summary>
		/// Writes a date as the ID card shows it, such as "14 Mar 2028", on the phone's calendar.
		/// </summary>
		/// <param name="Utc">The moment, in UTC.</param>
		/// <returns>The date in words.</returns>
		private static string DateText(DateTime Utc)
		{
			DateTime Local = IdCardStateMapper.ToUtc(Utc).ToLocalTime();
			return Local.ToString("d MMM yyyy", CultureInfo.CurrentCulture);
		}

		/// <summary>
		/// Gets a localized text.
		/// </summary>
		/// <param name="Key">The text's key in <see cref="AppResources"/>.</param>
		/// <returns>The text.</returns>
		private static string Text(string Key)
		{
			return ServiceRef.Localizer[Key];
		}

		/// <summary>
		/// Gets a localized text with values put in.
		/// </summary>
		/// <param name="Key">The text's key in <see cref="AppResources"/>.</param>
		/// <param name="Arguments">The values.</param>
		/// <returns>The text.</returns>
		private static string Text(string Key, params object[] Arguments)
		{
			return ServiceRef.Localizer[Key, Arguments];
		}
	}
}
