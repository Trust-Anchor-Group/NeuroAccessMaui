using System.Globalization;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// What the ID card on Home shows for an <see cref="IdCard"/>: its words, its chip, and which buttons it has. Each state
	/// has a chip that says the state in words, and at most one main button.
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
		/// When a verified ID is valid until, in words, or null.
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
		/// If a bar shows how far the user got in an application that is not sent.
		/// </summary>
		public bool ShowsProgress { get; init; }

		/// <summary>
		/// How far the user got in an application that is not sent, from 0 to 1.
		/// </summary>
		public double Progress { get; init; }

		/// <summary>
		/// The text of the button that applies for, continues, fixes or renews an ID, or shows the application, or null when
		/// the card has none.
		/// </summary>
		public string? ApplicationActionText { get; init; }

		/// <summary>
		/// If the card has the application button.
		/// </summary>
		public bool HasApplicationAction => !string.IsNullOrEmpty(this.ApplicationActionText);

		/// <summary>
		/// If the application button is the card's main button, rather than a second button.
		/// </summary>
		public bool ApplicationActionIsMain { get; init; }

		/// <summary>
		/// If the card has the Show my ID button. It does whenever the ID in use can be shown.
		/// </summary>
		public bool ShowsShowId { get; init; }

		/// <summary>
		/// If Show my ID is the card's main button, as it is for a verified Personal ID.
		/// </summary>
		public bool ShowIdIsMain { get; init; }

		/// <summary>
		/// Creates what the card shows for an ID card.
		/// </summary>
		/// <param name="Card">The ID card.</param>
		/// <returns>What the card on Home shows.</returns>
		public static HomeIdCard From(IdCard Card)
		{
			ArgumentNullException.ThrowIfNull(Card);

			HomeIdCard Common = new()
			{
				State = Card.State,
				StateKey = Card.StateKey,
				Name = Card.FullName,
				ShowsShowId = Card.CanShowId
			};

			switch (Card.State)
			{
				case IdCardState.BasicId:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipBasic)),
						Title = Text(nameof(AppResources.IdCardBasicTitle)),
						Body = Text(nameof(AppResources.IdCardBasicBody)),
						ApplicationActionText = Text(nameof(AppResources.IdCardGetStarted)),
						ApplicationActionIsMain = true
					};

				case IdCardState.Checking:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipChecking)),
						ChipTint = Tint.Blue,
						Title = Text(nameof(AppResources.IdCardCheckingTitle)),
						Body = Text(nameof(AppResources.IdCardCheckingBody)),
						ApplicationActionText = Text(nameof(AppResources.IdCardSeeStatus))
					};

				case IdCardState.NeedsChanges:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipNeedsChanges)),
						ChipTint = Tint.Red,
						Title = Text(nameof(AppResources.IdCardNeedsChangesTitle)),
						Body = Card.ReviewMessage is null
							? Text(nameof(AppResources.IdCardNeedsChangesBody))
							: Text(nameof(AppResources.IdCardNeedsChangesReason), Card.ReviewMessage),
						ApplicationActionText = Text(nameof(AppResources.IdCardFixIt)),
						ApplicationActionIsMain = true
					};

				case IdCardState.Verified:
					return Common with
					{
						ShowsPerson = true,
						ChipText = Text(nameof(AppResources.IdCardChipVerified)),
						ChipTint = Tint.Teal,
						ChipIcon = KitIcons.Verified,
						ValidUntilText = Card.ValidTo.HasValue ? Text(nameof(AppResources.IdCardValidUntil), DateText(Card.ValidTo.Value)) : null,
						ShowIdIsMain = true
					};

				case IdCardState.ExpiresSoon:
					return Common with
					{
						ShowsPerson = true,
						ChipText = ExpiresText(Card.DaysLeft ?? 0),
						ChipTint = Tint.Orange,
						Body = Card.ValidTo.HasValue ? Text(nameof(AppResources.IdCardExpiresSoonBody), DateText(Card.ValidTo.Value)) : null,
						ApplicationActionText = Text(nameof(AppResources.IdCardRenew)),
						ApplicationActionIsMain = true
					};

				case IdCardState.NotSent:
					int Percent = (int)Math.Round(Card.ApplicationProgress * 100, MidpointRounding.AwayFromZero);
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipNotSent)),
						Title = Text(nameof(AppResources.IdCardNotSentTitle)),
						ShowsProgress = true,
						Progress = Card.ApplicationProgress,
						Body = Percent > 0
							? Text(nameof(AppResources.IdCardNotSentProgress), Percent)
							: Text(nameof(AppResources.IdCardNotSentBody)),
						ApplicationActionText = Text(nameof(AppResources.Continue)),
						ApplicationActionIsMain = true
					};

				case IdCardState.WaitingForPeople:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipWaitingConfirmation)),
						ChipTint = Tint.Orange,
						Title = Card.ConfirmedPeerReviews > 0
							? Text(nameof(AppResources.IdCardWaitingTitle))
							: Text(nameof(AppResources.IdCardWaitingConfirmationTitle)),
						Body = Card.ConfirmedPeerReviews switch
						{
							0 => Text(nameof(AppResources.IdCardWaitingConfirmationBody)),
							1 => Text(nameof(AppResources.IdCardWaitingBodyOne)),
							_ => Text(nameof(AppResources.IdCardWaitingBodyMany), Card.ConfirmedPeerReviews)
						},
						ApplicationActionText = Text(nameof(AppResources.IdCardSeeStatus))
					};

				case IdCardState.Finishing:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipFinishing)),
						ChipTint = Tint.Teal,
						Title = Text(nameof(AppResources.IdCardFinishingTitle)),
						Body = Text(nameof(AppResources.IdCardFinishingBody)),
						ApplicationActionText = Text(nameof(AppResources.IdCardSeeStatus))
					};

				case IdCardState.NotApproved:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipNotApproved)),
						ChipTint = Tint.Red,
						Title = Text(nameof(AppResources.IdCardNotApprovedTitle)),
						Body = Card.ReviewMessage is null
							? Text(nameof(AppResources.IdCardNotApprovedBody))
							: Text(nameof(AppResources.IdCardNotApprovedReason), Card.ReviewMessage),
						ApplicationActionText = Text(nameof(AppResources.IdCardApplyAgain)),
						ApplicationActionIsMain = true
					};

				case IdCardState.Expired:
					// A Personal ID is renewed with a new application. The basic ID from sign up is renewed by signing up again.
					bool IsPersonalId = Card.FullName is not null;
					return Common with
					{
						ShowsPerson = IsPersonalId,
						AvatarTint = Tint.Grey,
						ChipText = Card.ValidTo.HasValue
							? Text(nameof(AppResources.IdCardChipExpiredOn), DateText(Card.ValidTo.Value))
							: Text(nameof(AppResources.Expired)),
						ChipTint = Tint.Red,
						Title = Text(nameof(AppResources.IdCardExpiredTitle)),
						Body = IsPersonalId
							? Text(nameof(AppResources.IdCardExpiredBody))
							: Text(nameof(AppResources.IdCardReplacedBody)),
						ApplicationActionText = IsPersonalId
							? Text(nameof(AppResources.IdCardRenew))
							: Text(nameof(AppResources.IdCardGetNewId)),
						ApplicationActionIsMain = true
					};

				case IdCardState.Blocked:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipBlocked)),
						ChipTint = Tint.Red,
						Title = Text(nameof(AppResources.IdCardBlockedTitle)),
						Body = Text(nameof(AppResources.IdCardBlockedBody)),
						ApplicationActionText = Text(nameof(AppResources.IdCardGetNewId)),
						ApplicationActionIsMain = true
					};

				case IdCardState.Replaced:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipReplaced)),
						Title = Text(nameof(AppResources.IdCardReplacedTitle)),
						Body = Text(nameof(AppResources.IdCardReplacedBody)),
						ApplicationActionText = Text(nameof(AppResources.IdCardGetNewId)),
						ApplicationActionIsMain = true
					};

				case IdCardState.RanOutOfTime:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipRanOutOfTime)),
						ChipTint = Tint.Red,
						Title = Text(nameof(AppResources.IdCardRanOutOfTimeTitle)),
						Body = Text(nameof(AppResources.IdCardRanOutOfTimeBody)),
						ApplicationActionText = Text(nameof(AppResources.IdCardApplyAgain)),
						ApplicationActionIsMain = true
					};

				default:
					return Common with
					{
						ChipText = Text(nameof(AppResources.IdCardChipBasic)),
						Title = Text(nameof(AppResources.IdCardBasicTitle))
					};
			}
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
