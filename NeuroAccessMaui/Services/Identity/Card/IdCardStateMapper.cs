namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// Turns what the KYC service knows about the user's ID application into facts, decides which of the ID card states the
	/// identity in use gives, which buttons the card has, and names each state with a stable key.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// <para>
	/// The card always shows the ID the user has now: a Personal ID, the basic ID from sign up, one that expires soon or has
	/// expired, one that is blocked or replaced, or no ID at all. An application for a Personal ID never decides the card.
	/// It is a row under the card, decided by <see cref="IdApplicationRowMapper"/>.
	/// </para>
	/// </remarks>
	public static class IdCardStateMapper
	{
		/// <summary>
		/// How many days before its last valid day an ID, a Personal ID or the basic ID, counts as expiring soon.
		/// </summary>
		public const int ExpiresSoonDays = 30;

		#region From the KYC service

		/// <summary>
		/// Gets the status of an application sent without a preview, which the KYC service records as a final application
		/// waiting for approval while the provider still checks it.
		/// </summary>
		/// <param name="Status">The application's status.</param>
		/// <param name="IsDirectApplication">If it was sent without a preview, a reserved preview or a link to a preview.</param>
		/// <returns>The status to show.</returns>
		public static IdCardApplicationStatus StatusOfDirect(IdCardApplicationStatus Status, bool IsDirectApplication) =>
			IsDirectApplication && Status == IdCardApplicationStatus.FinalPendingApproval ? IdCardApplicationStatus.PendingReview : Status;

		/// <summary>
		/// Reads an application status by its name, as the KYC service names it.
		/// </summary>
		/// <param name="Name">The name of the status, such as <c>PendingReview</c>.</param>
		/// <returns>The status, or <see cref="IdCardApplicationStatus.None"/> if the name is unknown.</returns>
		public static IdCardApplicationStatus StatusFromName(string? Name)
		{
			return Enum.TryParse(Name, false, out IdCardApplicationStatus Status) && Enum.IsDefined(Status)
				? Status
				: IdCardApplicationStatus.None;
		}

		/// <summary>
		/// Gets where an application is, as the ID card sees it. An application that was approved, or whose identity was
		/// later replaced, blocked or expired, leaves the card to the identity in use.
		/// </summary>
		/// <param name="Status">The application's status.</param>
		/// <param name="NeverSent">If a stored application exists that was never sent, from <see cref="IsUnsent"/>.</param>
		/// <returns>The stage.</returns>
		public static IdCardApplicationStage StageOf(IdCardApplicationStatus Status, bool NeverSent)
		{
			switch (Status)
			{
				case IdCardApplicationStatus.None:
					return NeverSent ? IdCardApplicationStage.Draft : IdCardApplicationStage.None;

				case IdCardApplicationStatus.ReservedPreview:
					return IdCardApplicationStage.Draft;

				case IdCardApplicationStatus.PendingReview:
				case IdCardApplicationStatus.PreviewPendingReview:
					return IdCardApplicationStage.Checking;

				case IdCardApplicationStatus.PreviewRejected:
					return IdCardApplicationStage.NeedsChanges;

				case IdCardApplicationStatus.Finalizing:
				case IdCardApplicationStatus.FinalizationInProgress:
				case IdCardApplicationStatus.FinalPendingApproval:
					return IdCardApplicationStage.Finishing;

				case IdCardApplicationStatus.Rejected:
					return IdCardApplicationStage.Rejected;

				case IdCardApplicationStatus.RanOutOfTime:
					return IdCardApplicationStage.RanOutOfTime;

				default:
					return IdCardApplicationStage.None;
			}
		}

		/// <summary>
		/// Checks if a stored application has never been sent: it has no stage and no identity was made from it.
		/// </summary>
		/// <param name="HasStage">If the application has reached a stage after it was started.</param>
		/// <param name="CreatedIdentityId">The identity made when the application was sent, if any.</param>
		/// <param name="PreviewIdentityId">The preview identity made from the application, if any.</param>
		/// <param name="FinalIdentityId">The final identity made from the application, if any.</param>
		/// <returns>If the application is a draft.</returns>
		public static bool IsUnsent(bool HasStage, string? CreatedIdentityId, string? PreviewIdentityId, string? FinalIdentityId)
		{
			return !HasStage &&
				string.IsNullOrWhiteSpace(CreatedIdentityId) &&
				string.IsNullOrWhiteSpace(PreviewIdentityId) &&
				string.IsNullOrWhiteSpace(FinalIdentityId);
		}

		/// <summary>
		/// Checks if a review lists details or photos that the user must change.
		/// </summary>
		/// <param name="Review">The review, if any.</param>
		/// <returns>If the review asks for changes.</returns>
		public static bool AsksForChanges(ApplicationReview? Review)
		{
			if (Review is null)
				return false;

			return Review.InvalidClaims?.Length > 0 ||
				Review.InvalidPhotos?.Length > 0 ||
				Review.InvalidClaimDetails?.Length > 0 ||
				Review.InvalidPhotoDetails?.Length > 0;
		}

		/// <summary>
		/// Checks if a review reports a mistake in what the user sent, an error of the type <c>Client</c>. The server turns
		/// such an application down.
		/// </summary>
		/// <param name="Review">The review, if any.</param>
		/// <returns>If the review reports such an error.</returns>
		public static bool HasClientError(ApplicationReview? Review)
		{
			if (Review?.Errors is null)
				return false;

			foreach (ApplicationReviewError Error in Review.Errors)
			{
				if (Error is not null && string.Equals(Error.Type, ApplicationReviewError.ClientType, StringComparison.OrdinalIgnoreCase))
					return true;
			}

			return false;
		}

		/// <summary>
		/// Checks if a review turns the application down: it lists details or photos that must be changed, or reports a
		/// mistake in what the user sent. A review that only leaves details open, or reports that a service or the server
		/// failed, never does.
		/// </summary>
		/// <param name="Review">The review, if any.</param>
		/// <returns>If the review turns the application down.</returns>
		public static bool IsInvalid(ApplicationReview? Review)
		{
			return AsksForChanges(Review) || HasClientError(Review);
		}

		/// <summary>
		/// Claims that are not details the user gave: the chat address and the device, which the app adds, and the ID's own
		/// attributes, which the server adds to the claims it checks: its ID, account, provider, state, when it was created
		/// and updated, and when it is valid from and to. They are never listed as open or confirmed, and never count as a
		/// detail left open. Matched without regard to case.
		/// </summary>
		public static readonly IReadOnlySet<string> TechnicalClaims = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			"JID", "DEVICE_ID",
			"ID", "Account", "Provider", "State", "Created", "Updated", "From", "To"
		};

		/// <summary>
		/// Checks if a claim the review names is a detail the user gave, rather than empty or technical
		/// (<see cref="TechnicalClaims"/>).
		/// </summary>
		/// <param name="Claim">The claim, as the review names it.</param>
		/// <returns>If the claim is a detail the user gave.</returns>
		public static bool IsUserDetail(string? Claim)
		{
			return !string.IsNullOrWhiteSpace(Claim) && !TechnicalClaims.Contains(Claim.Trim());
		}

		/// <summary>
		/// Checks if the automatic check of an application left details open: nothing is wrong, and some details or photos
		/// the user gave could not be confirmed, so a person or a service may confirm them.
		/// </summary>
		/// <param name="Review">The review, if any.</param>
		/// <returns>If the review leaves details open.</returns>
		public static bool LeavesDetailsOpen(ApplicationReview? Review)
		{
			if (Review is null || IsInvalid(Review))
				return false;

			if (Review.UnvalidatedPhotos?.Any(Photo => !string.IsNullOrWhiteSpace(Photo)) == true)
				return true;

			return Review.UnvalidatedClaims?.Any(IsUserDetail) == true;
		}

		/// <summary>
		/// Checks if a final application made from an approved preview waits for a person to review it: the automatic check of
		/// that final application left details open, as when it could not be matched to its preview. It then waits for review,
		/// as an application sent without a preview does, rather than being almost ready.
		/// </summary>
		/// <param name="Review">The review stored with the application, if any.</param>
		/// <param name="FinalApplicationId">The identifier of the final application, if it was sent.</param>
		/// <returns>If the final application waits for review.</returns>
		public static bool FinalWaitsForReview(ApplicationReview? Review, string? FinalApplicationId)
		{
			return !string.IsNullOrWhiteSpace(FinalApplicationId) && LeavesDetailsOpen(Review) && IsFor(Review, FinalApplicationId);
		}

		/// <summary>
		/// Checks if a review is for an application. A review kept by an earlier version of the app names no application,
		/// and is taken to be for the application it is stored with.
		/// </summary>
		/// <param name="Review">The review, if any.</param>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>If the review is for the application.</returns>
		public static bool IsFor(ApplicationReview? Review, string? ApplicationId)
		{
			if (Review is null)
				return false;

			if (string.IsNullOrWhiteSpace(Review.ApplicationId))
				return true;

			return !string.IsNullOrWhiteSpace(ApplicationId) &&
				string.Equals(Review.ApplicationId.Trim(), ApplicationId.Trim(), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets the reviewer's message.
		/// </summary>
		/// <param name="Review">The review, if any.</param>
		/// <returns>The message, or null if there is none.</returns>
		public static string? MessageOf(ApplicationReview? Review)
		{
			string? Message = Review?.Message?.Trim();
			return string.IsNullOrEmpty(Message) ? null : Message;
		}

		/// <summary>
		/// Gets a moment in UTC. A moment without a time zone is taken to be in UTC already, as the server sends it.
		/// </summary>
		/// <param name="Value">The moment.</param>
		/// <returns>The moment in UTC.</returns>
		public static DateTime ToUtc(DateTime Value)
		{
			return Value.Kind switch
			{
				DateTimeKind.Utc => Value,
				DateTimeKind.Local => Value.ToUniversalTime(),
				_ => DateTime.SpecifyKind(Value, DateTimeKind.Utc)
			};
		}

		#endregion

		#region The card's state

		/// <summary>
		/// Decides the ID card's state from the identity in use alone. An approved identity with the user's name is a Personal
		/// ID, and one without is the basic ID from sign up; each is valid, expires soon or has expired. Without an identity,
		/// the card says there is no ID on this phone.
		/// </summary>
		/// <param name="Facts">The facts about the user's identity.</param>
		/// <returns>The state.</returns>
		public static IdCardState Map(IdCardFacts Facts)
		{
			ArgumentNullException.ThrowIfNull(Facts);

			switch (Facts.IdentityStatus)
			{
				case IdCardIdentityStatus.Approved:
					if (IsExpired(Facts))
						return Facts.IdentityHasName ? IdCardState.Expired : IdCardState.BasicExpired;

					if (ExpiresSoon(Facts))
						return Facts.IdentityHasName ? IdCardState.ExpiresSoon : IdCardState.BasicExpiresSoon;

					return Facts.IdentityHasName ? IdCardState.Verified : IdCardState.BasicId;

				case IdCardIdentityStatus.Compromised:
					return IdCardState.Blocked;

				case IdCardIdentityStatus.Obsoleted:
					return IdCardState.Replaced;

				case IdCardIdentityStatus.Rejected:
					return IdCardState.NotApproved;

				case IdCardIdentityStatus.Created:
					return IdCardState.Checking;

				default:
					return IdCardState.NoId;
			}
		}

		/// <summary>
		/// Checks if the identity in use can be used: it is approved and has not passed its last valid moment.
		/// </summary>
		/// <param name="Facts">The facts about the user's identity.</param>
		/// <returns>If the identity can be used, for example to show it.</returns>
		public static bool IsUsable(IdCardFacts Facts)
		{
			ArgumentNullException.ThrowIfNull(Facts);

			return Facts.IdentityStatus == IdCardIdentityStatus.Approved && !IsExpired(Facts);
		}

		/// <summary>
		/// Checks if the identity in use has passed its last valid moment.
		/// </summary>
		/// <param name="Facts">The facts about the user's identity.</param>
		/// <returns>If the identity has expired. An identity without a known end never does.</returns>
		public static bool IsExpired(IdCardFacts Facts)
		{
			ArgumentNullException.ThrowIfNull(Facts);

			return Facts.IdentityValidTo.HasValue && ToUtc(Facts.IdentityValidTo.Value) < ToUtc(Facts.Now);
		}

		/// <summary>
		/// Counts the days on the user's calendar from today to the identity's last valid day.
		/// </summary>
		/// <param name="Facts">The facts about the user's identity.</param>
		/// <returns>The days left, 0 on the last valid day and below 0 after it, or null if the end is not known.</returns>
		public static int? DaysLeft(IdCardFacts Facts)
		{
			ArgumentNullException.ThrowIfNull(Facts);

			if (!Facts.IdentityValidTo.HasValue)
				return null;

			DateTime LastDay = (ToUtc(Facts.IdentityValidTo.Value) + Facts.LocalOffset).Date;
			DateTime Today = (ToUtc(Facts.Now) + Facts.LocalOffset).Date;

			return (LastDay - Today).Days;
		}

		/// <summary>
		/// Gets the stable key of a state, for automation ids and logs. Keys never change, also if the states are renamed.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The key, in lower case letters.</returns>
		public static string KeyOf(IdCardState State)
		{
			return State switch
			{
				IdCardState.BasicId => "basic",
				IdCardState.Checking => "checking",
				IdCardState.NeedsChanges => "needschanges",
				IdCardState.Verified => "verified",
				IdCardState.ExpiresSoon => "expiressoon",
				IdCardState.NotSent => "notsent",
				IdCardState.WaitingForPeople => "waitingforpeople",
				IdCardState.Finishing => "finishing",
				IdCardState.NotApproved => "notapproved",
				IdCardState.Expired => "expired",
				IdCardState.Blocked => "blocked",
				IdCardState.Replaced => "replaced",
				IdCardState.RanOutOfTime => "ranoutoftime",
				IdCardState.BasicExpiresSoon => "basicexpiressoon",
				IdCardState.BasicExpired => "basicexpired",
				IdCardState.NoId => "noid",
				_ => throw new ArgumentOutOfRangeException(nameof(State), State, "No key is defined for the state.")
			};
		}

		/// <summary>
		/// Checks if a state is that of a Personal ID, with the user's name: verified, expiring soon or expired.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>If the state is that of a Personal ID.</returns>
		public static bool IsPersonalId(IdCardState State)
		{
			return State is IdCardState.Verified or IdCardState.ExpiresSoon or IdCardState.Expired;
		}

		/// <summary>
		/// Gets what the card's action button does in a state, before a row for an application is taken into account.
		/// </summary>
		/// <param name="State">The card's state.</param>
		/// <returns>The action, or <see cref="IdCardAction.None"/> when the state has none.</returns>
		public static IdCardAction ActionOf(IdCardState State)
		{
			return State switch
			{
				IdCardState.BasicId => IdCardAction.GetPersonalId,
				IdCardState.ExpiresSoon or IdCardState.Expired => IdCardAction.Renew,
				IdCardState.BasicExpiresSoon or IdCardState.BasicExpired or IdCardState.Blocked or IdCardState.Replaced or
					IdCardState.NoId => IdCardAction.ConfirmPhoneAndEmail,
				IdCardState.Checking => IdCardAction.SeeStatus,
				IdCardState.NotApproved => IdCardAction.ApplyAgain,
				_ => IdCardAction.None
			};
		}

		/// <summary>
		/// Decides the buttons on the card. An action that leads to an application gives way to the row for an application
		/// under the card, which opens it: Get your Personal ID, Renew, See status and Apply again only show without one.
		/// Confirming the phone number and email address always shows. Show my ID shows whenever the ID can be shown; it is the
		/// main button of a Personal ID when no other button is, and always a second button on the basic ID.
		/// </summary>
		/// <param name="State">The card's state.</param>
		/// <param name="CanShowId">If the ID in use can be shown (<see cref="IsUsable"/>).</param>
		/// <param name="HasApplicationRow">If a row for an application shows under the card.</param>
		/// <returns>The buttons.</returns>
		public static IdCardButtons ButtonsOf(IdCardState State, bool CanShowId, bool HasApplicationRow)
		{
			IdCardAction Action = ActionOf(State);
			if (HasApplicationRow && LeadsToApplication(Action))
				Action = IdCardAction.None;

			bool ActionIsMain = Action is not (IdCardAction.None or IdCardAction.SeeStatus);
			bool ShowIdIsMain = CanShowId && !ActionIsMain && IsPersonalId(State);

			return new IdCardButtons(Action, ActionIsMain, CanShowId, ShowIdIsMain);
		}

		/// <summary>
		/// Checks if an action of the card leads to an application for a Personal ID, so the row for an application takes
		/// its place.
		/// </summary>
		/// <param name="Action">The action.</param>
		/// <returns>If the action leads to an application.</returns>
		private static bool LeadsToApplication(IdCardAction Action)
		{
			return Action is IdCardAction.GetPersonalId or IdCardAction.Renew or IdCardAction.SeeStatus or IdCardAction.ApplyAgain;
		}

		/// <summary>
		/// Checks if the identity in use expires within <see cref="ExpiresSoonDays"/> days on the user's calendar.
		/// </summary>
		/// <param name="Facts">The facts about the user's identity.</param>
		/// <returns>If the identity expires soon. An identity without a known end never does.</returns>
		private static bool ExpiresSoon(IdCardFacts Facts)
		{
			int? Days = DaysLeft(Facts);
			return Days.HasValue && Days.Value <= ExpiresSoonDays;
		}

		#endregion
	}
}
