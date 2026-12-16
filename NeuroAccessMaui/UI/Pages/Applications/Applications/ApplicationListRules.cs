using System;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UI.Pages.Applications.Applications
{
	/// <summary>
	/// Decides what a row in the list of the user's applications says: where the application is, the colour of its chip,
	/// and which date it shows.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The current application is read as its status page reads it (<see cref="KycStatusRules"/>), so the list, the page and
	/// the ID card on Home agree. Earlier IDs are read from their state: the ID in use is approved, and an approved ID that is
	/// no longer in use was replaced. The server turns an application the user withdraws into a rejected one (or an
	/// obsoleted one), so an ended application the user withdrew on this phone says withdrawn, not turned down.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class ApplicationListRules
	{
		/// <summary>
		/// Gets the state of the current application from the state its status page shows.
		/// </summary>
		/// <param name="State">The status page's state.</param>
		/// <param name="WasWithdrawn">If the user withdrew the application on this phone, and the server ended it. A
		/// withdrawn application reads as turned down, or as asking for changes when a review named details before.</param>
		/// <returns>The state in the list.</returns>
		public static ApplicationListState StateOf(KycStatusState State, bool WasWithdrawn)
		{
			return State switch
			{
				KycStatusState.NotSent => ApplicationListState.NotSent,
				KycStatusState.WaitingForPeople => ApplicationListState.WaitingForConfirmation,
				KycStatusState.NeedsChanges => WasWithdrawn ? ApplicationListState.Withdrawn : ApplicationListState.NeedsChanges,
				KycStatusState.Finishing => ApplicationListState.Finishing,
				KycStatusState.NotApproved => WasWithdrawn ? ApplicationListState.Withdrawn : ApplicationListState.NotApproved,
				KycStatusState.Approved => ApplicationListState.Approved,
				KycStatusState.Expired => ApplicationListState.Expired,
				KycStatusState.Replaced => WasWithdrawn ? ApplicationListState.Withdrawn : ApplicationListState.Replaced,
				KycStatusState.Blocked => ApplicationListState.Blocked,
				KycStatusState.RanOutOfTime => ApplicationListState.RanOutOfTime,
				_ => ApplicationListState.Checking
			};
		}

		/// <summary>
		/// Gets the state of an earlier ID of the user's.
		/// </summary>
		/// <param name="Status">The ID's state.</param>
		/// <param name="IsInUse">If it is the ID the app uses for the user.</param>
		/// <param name="IsExpired">If it has passed its last valid day.</param>
		/// <param name="WasWithdrawn">If the user withdrew it on this phone, and the server ended it.</param>
		/// <returns>The state in the list.</returns>
		public static ApplicationListState StateOfEarlier(IdCardIdentityStatus Status, bool IsInUse, bool IsExpired, bool WasWithdrawn)
		{
			return Status switch
			{
				IdCardIdentityStatus.Approved when IsInUse => IsExpired ? ApplicationListState.Expired : ApplicationListState.Approved,
				IdCardIdentityStatus.Rejected or IdCardIdentityStatus.Obsoleted when WasWithdrawn => ApplicationListState.Withdrawn,
				IdCardIdentityStatus.Rejected => ApplicationListState.NotApproved,
				IdCardIdentityStatus.Compromised => ApplicationListState.Blocked,
				IdCardIdentityStatus.Created => ApplicationListState.Checking,
				_ => ApplicationListState.Replaced
			};
		}

		/// <summary>
		/// Gets which date a row shows: when an application was started, sent or approved, or when the basic ID was made at
		/// sign-up.
		/// </summary>
		/// <param name="State">The state in the list.</param>
		/// <param name="IsPersonalId">If the ID holds the user's name, which makes it a Personal ID rather than the basic ID
		/// made at sign-up.</param>
		/// <returns>Which date to show.</returns>
		public static ApplicationDateKind DateKindOf(ApplicationListState State, bool IsPersonalId)
		{
			if (State == ApplicationListState.NotSent)
				return ApplicationDateKind.Started;

			if (!IsPersonalId && State is ApplicationListState.Approved or ApplicationListState.Expired or ApplicationListState.Replaced)
				return ApplicationDateKind.MadeAtSignUp;

			return State is ApplicationListState.Approved or ApplicationListState.Expired
				? ApplicationDateKind.Approved
				: ApplicationDateKind.Sent;
		}

		/// <summary>
		/// Gets the tint of a row's chip, the same as the ID card's. The chip always has a text too, so the state never rests
		/// on colour alone.
		/// </summary>
		/// <param name="State">The state in the list.</param>
		/// <returns>The tint.</returns>
		public static Tint TintOf(ApplicationListState State)
		{
			return State switch
			{
				ApplicationListState.Checking => Tint.Blue,
				ApplicationListState.WaitingForConfirmation => Tint.Orange,
				ApplicationListState.Finishing or ApplicationListState.Approved => Tint.Teal,
				ApplicationListState.NeedsChanges or ApplicationListState.NotApproved or ApplicationListState.Expired or
					ApplicationListState.Blocked or ApplicationListState.RanOutOfTime => Tint.Red,
				_ => Tint.Grey
			};
		}

		/// <summary>
		/// Gets the stable key of a state, for automation ids. Keys never change, also if the states are renamed.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The key, in lower case letters.</returns>
		public static string KeyOf(ApplicationListState State)
		{
			return State switch
			{
				ApplicationListState.NotSent => "notsent",
				ApplicationListState.Checking => "checking",
				ApplicationListState.WaitingForConfirmation => "waitingforconfirmation",
				ApplicationListState.NeedsChanges => "needschanges",
				ApplicationListState.Finishing => "finishing",
				ApplicationListState.NotApproved => "notapproved",
				ApplicationListState.Approved => "approved",
				ApplicationListState.Expired => "expired",
				ApplicationListState.Replaced => "replaced",
				ApplicationListState.Withdrawn => "withdrawn",
				ApplicationListState.Blocked => "blocked",
				ApplicationListState.RanOutOfTime => "ranoutoftime",
				_ => throw new ArgumentOutOfRangeException(nameof(State), State, "No key is defined for the state.")
			};
		}
	}
}
