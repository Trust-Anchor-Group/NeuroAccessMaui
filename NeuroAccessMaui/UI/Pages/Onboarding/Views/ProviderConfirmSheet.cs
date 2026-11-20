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
	/// A sheet that asks before an invite code, a link or a scanned code sets anything up: it names the provider, and for a
	/// move from an old phone the account, with Continue as its main button and Cancel below it. When the move replaces the
	/// account an unfinished sign-up made on this phone, it says so and names that account. Nothing is done here; the caller
	/// applies the code only when the user continues.
	/// </summary>
	public sealed class ProviderConfirmSheet : BottomSheetPopup
	{
		private bool confirmed;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Domain">The provider's domain.</param>
		/// <param name="AccountName">For a move from an old phone, the account's username, otherwise null.</param>
		/// <param name="ReplacedAccount">The account on this phone that the moved account replaces, otherwise null.</param>
		private ProviderConfirmSheet(string Domain, string? AccountName, string? ReplacedAccount)
		{
			this.AutomationId = AutomationIds.PopupOnboardingProviderConfirm;

			bool IsTransfer = !string.IsNullOrEmpty(AccountName);
			string HeaderText = IsTransfer
				? ServiceRef.Localizer[nameof(AppResources.SignUpTransferTitle)]
				: ServiceRef.Localizer[nameof(AppResources.SignUpProviderTitle), Domain];
			string BodyText = !IsTransfer
				? ServiceRef.Localizer[nameof(AppResources.SignUpProviderBody)]
				: string.IsNullOrEmpty(ReplacedAccount)
					? ServiceRef.Localizer[nameof(AppResources.SignUpTransferBody)]
					: ServiceRef.Localizer[nameof(AppResources.SignUpTransferReplaceBody), ReplacedAccount];

			this.Add(this.CreateHeader(HeaderText, null));

			Label BodyLabel = CreateText(BodyText, "FontSizeMd", false);
			BodyLabel.Padding = new Thickness(4, 0);
			this.Add(BodyLabel);

			// What the code sets up, named before anything is applied
			DetailRow ProviderRow = new()
			{
				Title = ServiceRef.Localizer[nameof(AppResources.SignUpProviderLabel)],
				Value = Domain,
				ShowsDivider = IsTransfer
			};
			ProviderRow.AutomationId = AutomationIds.LabelOnboardingProviderConfirmProvider;

			VerticalStackLayout Details = new() { Children = { ProviderRow } };

			if (IsTransfer)
			{
				DetailRow AccountRow = new()
				{
					Title = ServiceRef.Localizer[nameof(AppResources.SignUpAccountLabel)],
					Value = AccountName!,
					ShowsDivider = false
				};
				AccountRow.AutomationId = AutomationIds.LabelOnboardingProviderConfirmAccount;
				Details.Add(AccountRow);
			}

			Border Card = new() { Content = Details };
			Card.SetDynamicResource(VisualElement.StyleProperty, "KitCard");
			this.Add(Card);

			// Going on is the one main action, and fills the width.
			TextButton Continue = CreateButton(ServiceRef.Localizer[nameof(AppResources.Continue)], "FilledTextButton",
				new AsyncRelayCommand(this.ConfirmAsync));
			Continue.AutomationId = AutomationIds.ButtonOnboardingProviderConfirmContinue;
			this.Add(Continue);

			TextButton Cancel = CreateButton(ServiceRef.Localizer[nameof(AppResources.Cancel)], "TransparentTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			Cancel.HorizontalOptions = LayoutOptions.Center;
			Cancel.AutomationId = AutomationIds.ButtonOnboardingProviderConfirmCancel;
			this.Add(Cancel);
		}

		/// <summary>
		/// Shows the sheet, and waits until it has closed.
		/// </summary>
		/// <param name="Domain">The provider's domain.</param>
		/// <param name="AccountName">For a move from an old phone, the account's username, otherwise null.</param>
		/// <param name="ReplacedAccount">The account on this phone that the moved account replaces, otherwise null.</param>
		/// <returns>If the user chose to continue. Cancel, and closing the sheet, give <c>false</c>.</returns>
		public static async Task<bool> AskAsync(string Domain, string? AccountName, string? ReplacedAccount)
		{
			ProviderConfirmSheet Sheet = new(Domain, AccountName, ReplacedAccount);
			await ShowSheetAsync(Sheet);
			return Sheet.confirmed;
		}

		/// <summary>
		/// Notes that the user wants to continue, and closes the sheet. The caller applies the code once the sheet has closed.
		/// </summary>
		/// <returns>A task that completes when the sheet has closed.</returns>
		private Task ConfirmAsync()
		{
			this.confirmed = true;
			return this.CloseAsync();
		}
	}
}
