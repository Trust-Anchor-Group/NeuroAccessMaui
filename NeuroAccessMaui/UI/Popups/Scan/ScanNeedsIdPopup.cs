using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.QR;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Pages.Main.QR;

namespace NeuroAccessMaui.UI.Popups.Scan
{
	/// <summary>
	/// The sheet over the scanner after a code that needs a valid ID, when the user's ID isn't one. It shows the code's symbol,
	/// says what the code does and why the ID isn't enough, and offers to get, renew or follow the ID.
	/// </summary>
	public sealed class ScanNeedsIdPopup : BottomSheetPopup
	{
		private const double symbolSize = 44;

		private bool opensId;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Decision">The decision about the code, with its kind and why the user's ID isn't enough.</param>
		private ScanNeedsIdPopup(ScanDecision Decision)
		{
			this.AutomationId = AutomationIds.PopupScanNeedsid;

			// The code's symbol, as on the app's QR codes, beside the title.
			Grid Top = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 12,
				Padding = new Thickness(4, 0)
			};

			Label Title = CreateTitle(ServiceRef.Localizer[TitleKey(Decision.IdStatus)]);

			// Chat addresses have no symbol in the app's codes, so their title takes the whole row.
			View? Symbol = QrCodeSymbols.For(Decision.Kind) is null ? null :
				new QrCodeSymbolView { Kind = Decision.Kind, SymbolSize = symbolSize };
			if (Symbol is null)
			{
				Grid.SetColumnSpan(Title, 2);
				Top.Add(Title, 0, 0);
			}
			else
			{
				Top.Add(Symbol, 0, 0);
				Top.Add(Title, 1, 0);
			}

			this.Add(Top);

			Label BodyLabel = CreateText(CreateBodyText(Decision), "FontSizeMd", false);
			BodyLabel.Padding = new Thickness(4, 0);
			this.Add(BodyLabel);

			// The way to the ID is the one main action, and fills the width.
			TextButton OpenId = CreateButton(ServiceRef.Localizer[ActionKey(Decision.IdStatus)], "FilledTextButton",
				new AsyncRelayCommand(this.OpenIdAsync));
			OpenId.AutomationId = AutomationIds.ButtonScanNeedsidGetid;
			this.Add(OpenId);

			TextButton NotNow = CreateButton(ServiceRef.Localizer[nameof(AppResources.ContactRequestNotNow)], "TransparentTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			NotNow.HorizontalOptions = LayoutOptions.Center;
			NotNow.AutomationId = AutomationIds.ButtonScanNeedsidNotnow;
			this.Add(NotNow);
		}

		/// <summary>
		/// Shows the sheet over the scanner, and waits until it has closed.
		/// </summary>
		/// <param name="Decision">The decision about the code, with its kind and why the user's ID isn't enough.</param>
		/// <returns>Whether the user chose to go to their ID. Not now, and closing the sheet, give <c>false</c>.</returns>
		public static async Task<bool> ShowAsync(ScanDecision Decision)
		{
			ScanNeedsIdPopup Sheet = new(Decision);
			await ShowSheetAsync(Sheet);
			return Sheet.opensId;
		}

		/// <summary>
		/// Notes that the user wants to go to their ID, and closes the sheet. The scanner then closes and opens the ID.
		/// </summary>
		/// <returns>A task that completes when the sheet has closed.</returns>
		private Task OpenIdAsync()
		{
			this.opensId = true;
			return this.CloseAsync();
		}

		/// <summary>
		/// The sheet's title, a heading.
		/// </summary>
		/// <param name="Title">The title.</param>
		/// <returns>The label.</returns>
		private static Label CreateTitle(string Title)
		{
			Label TitleLabel = new()
			{
				Text = Title,
				FontFamily = "SpaceGroteskSemiBold",
				VerticalOptions = LayoutOptions.Center,
				LineBreakMode = LineBreakMode.WordWrap
			};
			TitleLabel.SetDynamicResource(Label.FontSizeProperty, "FontSize2xl");
			TitleLabel.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");
			SemanticProperties.SetHeadingLevel(TitleLabel, SemanticHeadingLevel.Level1);

			return TitleLabel;
		}

		/// <summary>
		/// What the code does, and why the user's ID isn't enough.
		/// </summary>
		/// <param name="Decision">The decision about the code.</param>
		/// <returns>The text.</returns>
		private static string CreateBodyText(ScanDecision Decision)
		{
			string What = ServiceRef.Localizer[Decision.Kind switch
			{
				ScanCodeKind.Person => nameof(AppResources.ScanNeedsIdPerson),
				ScanCodeKind.Contract => nameof(AppResources.ScanNeedsIdContract),
				ScanCodeKind.Thing => nameof(AppResources.ScanNeedsIdThing),
				ScanCodeKind.Payment => nameof(AppResources.ScanNeedsIdPayment),
				ScanCodeKind.Token => nameof(AppResources.ScanNeedsIdToken),
				_ => nameof(AppResources.ScanNeedsIdChat)
			}];

			string Why = Decision.IdStatus switch
			{
				ScanIdStatus.BeingChecked => ServiceRef.Localizer[nameof(AppResources.ScanNeedsIdChecking)],
				ScanIdStatus.Expired when Decision.IdExpiredOn.HasValue => ServiceRef.Localizer[nameof(AppResources.ScanNeedsIdExpired),
					Decision.IdExpiredOn.Value.ToString("d MMM yyyy", CultureInfo.CurrentCulture)],
				_ => ServiceRef.Localizer[nameof(AppResources.ScanNeedsIdMissing)]
			};

			return What + " " + Why;
		}

		/// <summary>
		/// The localization key of the title for why the user's ID isn't enough.
		/// </summary>
		/// <param name="Status">Why the user's ID isn't enough.</param>
		/// <returns>The key.</returns>
		private static string TitleKey(ScanIdStatus Status)
		{
			return Status switch
			{
				ScanIdStatus.BeingChecked => nameof(AppResources.ScanNeedsIdCheckingTitle),
				ScanIdStatus.Expired => nameof(AppResources.ScanNeedsIdRenewTitle),
				_ => nameof(AppResources.ScanNeedsIdGetTitle)
			};
		}

		/// <summary>
		/// The localization key of the main action for why the user's ID isn't enough.
		/// </summary>
		/// <param name="Status">Why the user's ID isn't enough.</param>
		/// <returns>The key.</returns>
		private static string ActionKey(ScanIdStatus Status)
		{
			return Status switch
			{
				ScanIdStatus.BeingChecked => nameof(AppResources.ScanSeeApplication),
				ScanIdStatus.Expired => nameof(AppResources.ScanRenewId),
				_ => nameof(AppResources.ScanGetId)
			};
		}
	}
}
