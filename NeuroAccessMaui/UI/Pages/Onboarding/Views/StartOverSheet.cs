using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Onboarding.Views
{
	/// <summary>
	/// A sheet that offers to start sign-up over with the provider an invite code chooses, when an unfinished sign-up has
	/// already made an account on this phone. It says that the unfinished sign-up is discarded, and names its account and
	/// the new provider, with "Start over with this provider" as its main button and Cancel below it. Nothing is done here;
	/// the caller sets the unfinished sign-up aside only when the user agrees.
	/// </summary>
	public sealed class StartOverSheet : BottomSheetPopup
	{
		private bool confirmed;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Domain">The provider the invite code chooses.</param>
		/// <param name="UnfinishedAccount">The account the unfinished sign-up made on this phone.</param>
		private StartOverSheet(string Domain, string UnfinishedAccount)
		{
			this.AutomationId = AutomationIds.PopupOnboardingStartover;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.SignUpStartOverTitle)], null));

			Label BodyLabel = CreateText(ServiceRef.Localizer[nameof(AppResources.SignUpStartOverBody)], "FontSizeMd", false);
			BodyLabel.Padding = new Thickness(4, 0);
			this.Add(BodyLabel);

			// The new provider, and the account that is discarded, named before anything is changed
			DetailRow ProviderRow = new()
			{
				Title = ServiceRef.Localizer[nameof(AppResources.SignUpProviderLabel)],
				Value = Domain,
				ShowsDivider = true
			};
			ProviderRow.AutomationId = AutomationIds.LabelOnboardingStartoverProvider;

			DetailRow AccountRow = new()
			{
				Title = ServiceRef.Localizer[nameof(AppResources.SignUpStartOverAccountLabel)],
				Value = UnfinishedAccount,
				ShowsDivider = false
			};
			AccountRow.AutomationId = AutomationIds.LabelOnboardingStartoverAccount;

			Border Card = new() { Content = new VerticalStackLayout { Children = { ProviderRow, AccountRow } } };
			Card.SetDynamicResource(VisualElement.StyleProperty, "KitCard");
			this.Add(Card);

			// Starting over is the one main action, and fills the width.
			TextButton StartOver = CreateButton(ServiceRef.Localizer[nameof(AppResources.SignUpStartOverButton)], "FilledTextButton",
				new AsyncRelayCommand(this.ConfirmAsync));
			StartOver.AutomationId = AutomationIds.ButtonOnboardingStartoverConfirm;
			this.Add(StartOver);

			TextButton Cancel = CreateButton(ServiceRef.Localizer[nameof(AppResources.Cancel)], "TransparentTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			Cancel.HorizontalOptions = LayoutOptions.Center;
			Cancel.AutomationId = AutomationIds.ButtonOnboardingStartoverCancel;
			this.Add(Cancel);
		}

		/// <summary>
		/// Shows the sheet, and waits until it has closed.
		/// </summary>
		/// <param name="Domain">The provider the invite code chooses.</param>
		/// <param name="UnfinishedAccount">The account the unfinished sign-up made on this phone.</param>
		/// <returns>If the user chose to start over. Cancel, and closing the sheet, give <c>false</c>.</returns>
		public static async Task<bool> AskAsync(string Domain, string UnfinishedAccount)
		{
			StartOverSheet Sheet = new(Domain, UnfinishedAccount);
			await ShowSheetAsync(Sheet);
			return Sheet.confirmed;
		}

		/// <summary>
		/// Notes that the user wants to start over, and closes the sheet. The caller acts once the sheet has closed.
		/// </summary>
		/// <returns>A task that completes when the sheet has closed.</returns>
		private Task ConfirmAsync()
		{
			this.confirmed = true;
			return this.CloseAsync();
		}
	}
}
