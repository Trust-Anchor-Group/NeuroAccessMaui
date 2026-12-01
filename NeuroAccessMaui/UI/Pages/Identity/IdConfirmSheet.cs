using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// A sheet that asks before an action on the user's ID, such as reporting it as misused: it says what happens, and what
	/// else happens when the caller adds it, with the action as its one main button and Cancel below it. An action that can't
	/// be undone has a button in the danger colour. Nothing is done here; the caller acts on the answer.
	/// </summary>
	public sealed class IdConfirmSheet : BottomSheetPopup
	{
		private bool confirmed;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Kind">The action the sheet asks about.</param>
		/// <param name="Note">A second paragraph about what else happens, or null for none.</param>
		private IdConfirmSheet(IdConfirmKind Kind, string? Note)
		{
			(string Title, string Body, string ActionText, bool IsDanger) = TextsOf(Kind);

			this.Add(this.CreateHeader(Title, null));

			Label BodyLabel = CreateText(Body, "FontSizeMd", false);
			BodyLabel.Padding = new Thickness(4, 0);
			this.Add(BodyLabel);

			Label? NoteLabel = null;
			if (!string.IsNullOrWhiteSpace(Note))
			{
				NoteLabel = CreateText(Note, "FontSizeMd", false);
				NoteLabel.Padding = new Thickness(4, 0);
				this.Add(NoteLabel);
			}

			// Going ahead is the one main action, and fills the width.
			TextButton Confirm = CreateButton(ActionText, IsDanger ? "FilledTextButtonDecline" : "FilledTextButton",
				new AsyncRelayCommand(this.ConfirmAsync));
			this.Add(Confirm);

			TextButton Cancel = CreateButton(ServiceRef.Localizer[nameof(AppResources.Cancel)], "TransparentTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			Cancel.HorizontalOptions = LayoutOptions.Center;
			this.Add(Cancel);

			switch (Kind)
			{
				case IdConfirmKind.Move:
					this.AutomationId = AutomationIds.PopupIdentityMove;
					Confirm.AutomationId = AutomationIds.ButtonIdentityMoveConfirm;
					Cancel.AutomationId = AutomationIds.ButtonIdentityMoveCancel;
					break;

				case IdConfirmKind.Report:
					this.AutomationId = AutomationIds.PopupIdentityReport;
					Confirm.AutomationId = AutomationIds.ButtonIdentityReportConfirm;
					Cancel.AutomationId = AutomationIds.ButtonIdentityReportCancel;
					break;

				case IdConfirmKind.StartOver:
					this.AutomationId = AutomationIds.PopupIdentityStartover;
					Confirm.AutomationId = AutomationIds.ButtonIdentityStartoverConfirm;
					Cancel.AutomationId = AutomationIds.ButtonIdentityStartoverCancel;
					break;

				case IdConfirmKind.StopPersonal:
					this.AutomationId = AutomationIds.PopupIdentityStoppersonal;
					Confirm.AutomationId = AutomationIds.ButtonIdentityStoppersonalConfirm;
					Cancel.AutomationId = AutomationIds.ButtonIdentityStoppersonalCancel;
					if (NoteLabel is not null)
						NoteLabel.AutomationId = AutomationIds.LabelIdentityStoppersonalApplication;
					break;
			}
		}

		/// <summary>
		/// Shows the sheet, and waits until it has closed.
		/// </summary>
		/// <param name="Kind">The action the sheet asks about.</param>
		/// <param name="Note">A second paragraph about what else happens, such as an application that is withdrawn too, or
		/// null for none.</param>
		/// <returns>If the user chose to go ahead. Cancel, and closing the sheet, give <c>false</c>.</returns>
		public static async Task<bool> AskAsync(IdConfirmKind Kind, string? Note = null)
		{
			IdConfirmSheet Sheet = new(Kind, Note);
			await ShowSheetAsync(Sheet);
			return Sheet.confirmed;
		}

		/// <summary>
		/// Gets the sheet's words for an action, and if its button is in the danger colour.
		/// </summary>
		/// <param name="Kind">The action.</param>
		/// <returns>The title, what happens, the button's text, and if the action can't be undone.</returns>
		private static (string Title, string Body, string ActionText, bool IsDanger) TextsOf(IdConfirmKind Kind)
		{
			return Kind switch
			{
				IdConfirmKind.Report => (
					ServiceRef.Localizer[nameof(AppResources.SettingsReportMisused)].Value,
					ServiceRef.Localizer[nameof(AppResources.SettingsReportMisusedConfirm)].Value,
					ServiceRef.Localizer[nameof(AppResources.IdReportConfirm)].Value,
					true),

				IdConfirmKind.StartOver => (
					ServiceRef.Localizer[nameof(AppResources.SettingsStartOver)].Value,
					ServiceRef.Localizer[nameof(AppResources.AreYouSureYouWantToRevokeYourLegalIdentity)].Value,
					ServiceRef.Localizer[nameof(AppResources.IdStartOverConfirm)].Value,
					true),

				IdConfirmKind.StopPersonal => (
					ServiceRef.Localizer[nameof(AppResources.IdStopPersonalTitle)].Value,
					ServiceRef.Localizer[nameof(AppResources.IdStopPersonalBody)].Value,
					ServiceRef.Localizer[nameof(AppResources.IdStopPersonalConfirm)].Value,
					true),

				_ => (
					ServiceRef.Localizer[nameof(AppResources.SettingsMovePhone)].Value,
					ServiceRef.Localizer[nameof(AppResources.SettingsMovePhoneConfirm)].Value,
					ServiceRef.Localizer[nameof(AppResources.IdMovePhoneConfirm)].Value,
					false)
			};
		}

		/// <summary>
		/// Notes that the user wants to go ahead, and closes the sheet. The caller acts once the sheet has closed, so the
		/// next prompt, such as the PIN sheet, never opens under this one.
		/// </summary>
		/// <returns>A task that completes when the sheet has closed.</returns>
		private Task ConfirmAsync()
		{
			this.confirmed = true;
			return this.CloseAsync();
		}
	}
}
