using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// The sheet that opens when the user picks a review service to confirm their details. It says what the service is,
	/// that it may ask questions in the app or open a web page or another app, and that nothing changes if it can't confirm
	/// them. Nothing is opened or sent from the sheet; the page acts once the user chose to continue.
	/// </summary>
	public sealed class KycServiceSheet : BottomSheetPopup
	{
		private bool continues;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Service">The review service.</param>
		private KycServiceSheet(KycServiceItem Service)
		{
			this.AutomationId = AutomationIds.PopupKycService;

			// The service's logo, or its initials on a tile when it has none. The heading below names the service, so the logo
			// is not read.
			View Logo = LogoOf(Service);
			Logo.AutomationId = AutomationIds.ImageKycServiceLogo;
			this.Add(Logo);

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.KycServiceSheetTitle), Service.Name], null));

			Label About = CreateText(ServiceRef.Localizer[nameof(AppResources.KycServiceSheetBody), Service.Name], "FontSizeMd", true);
			About.Padding = new Thickness(4, 0);
			this.Add(About);

			Label NoRisk = CreateText(ServiceRef.Localizer[nameof(AppResources.KycServiceSheetNoRisk)], "FontSizeMd", true);
			NoRisk.Padding = new Thickness(4, 0);
			this.Add(NoRisk);

			TextButton Continue = CreateButton(
				ServiceRef.Localizer[nameof(AppResources.KycServiceSheetContinue), Service.Name],
				"FilledTextButton",
				new AsyncRelayCommand(() =>
				{
					this.continues = true;
					return this.CloseAsync();
				}));
			Continue.HorizontalOptions = LayoutOptions.Fill;
			Continue.MinimumHeightRequest = 48;
			Continue.AutomationId = AutomationIds.ButtonKycServiceContinue;
			this.Add(Continue);

			TextButton NotNow = CreateButton(
				ServiceRef.Localizer[nameof(AppResources.KycServiceSheetNotNow)],
				"OutlinedTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			NotNow.HorizontalOptions = LayoutOptions.Center;
			NotNow.MinimumHeightRequest = 48;
			NotNow.MinimumWidthRequest = 48;
			NotNow.AutomationId = AutomationIds.ButtonKycServiceNotnow;
			this.Add(NotNow);
		}

		/// <summary>
		/// Makes the service's logo, in a strip with rounded corners, or its initials on a tile when it has no logo.
		/// </summary>
		/// <param name="Service">The review service.</param>
		/// <returns>The logo.</returns>
		private static View LogoOf(KycServiceItem Service)
		{
			if (string.IsNullOrWhiteSpace(Service.LogoUrl))
			{
				Avatar Tile = new()
				{
					Name = Service.Name,
					IsTile = true,
					Size = AvatarSize.ExtraLarge,
					HorizontalOptions = LayoutOptions.Start
				};
				return Tile;
			}

			LogoStrip Strip = new()
			{
				LogoUrl = Service.LogoUrl,
				LogoWidth = Service.LogoWidth,
				LogoHeight = Service.LogoHeight,
				Name = Service.Name
			};

			Border Frame = new()
			{
				Padding = 0,
				StrokeThickness = 0,
				StrokeShape = KitShapes.Rounded("CardCornerRadius"),
				Content = Strip
			};
			AutomationProperties.SetIsInAccessibleTree(Frame, false);

			return Frame;
		}

		/// <summary>
		/// Shows the sheet, and waits until it has closed.
		/// </summary>
		/// <param name="Service">The review service.</param>
		/// <returns>If the user chose to continue to the service.</returns>
		public static async Task<bool> AskAsync(KycServiceItem Service)
		{
			KycServiceSheet Sheet = new(Service);
			await ShowSheetAsync(Sheet);
			return Sheet.continues;
		}
	}
}
