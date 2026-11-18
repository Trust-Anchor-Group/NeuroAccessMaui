using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using Waher.Networking.XMPP.Abuse;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Popups.Contacts
{
	/// <summary>
	/// Shows a request from someone who wants to add the user: who they are, what accepting means, and Accept, Not now, or
	/// Block or report.
	/// </summary>
	public sealed class ContactRequestPopup : BottomSheetPopup
	{
		private readonly ContactRequest request;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Request">The request.</param>
		public ContactRequestPopup(ContactRequest Request)
		{
			this.request = Request;
			this.AutomationId = AutomationIds.PopupContactsRequest;

			Grid Top = new() { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
			Top.Add(this.CreateCloseButton(), 1, 0);
			this.Add(Top);

			VerticalStackLayout Who = new()
			{
				Spacing = 10,
				Margin = new Thickness(8, -48, 8, 0),
				HorizontalOptions = LayoutOptions.Center,
				Children = { CreateAvatar(Request) }
			};

			Label Title = new()
			{
				Text = ServiceRef.Localizer[nameof(AppResources.ContactRequestWantsToAddYou), Request.Name],
				FontFamily = "SpaceGroteskBold",
				HorizontalTextAlignment = TextAlignment.Center,
				LineBreakMode = LineBreakMode.WordWrap
			};
			Title.SetDynamicResource(Label.FontSizeProperty, "FontSize4xl");
			Title.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");
			SemanticProperties.SetHeadingLevel(Title, SemanticHeadingLevel.Level1);
			Who.Add(Title);

			if (Request.IsVerified)
			{
				StatusChip Verified = new()
				{
					Text = ServiceRef.Localizer[nameof(AppResources.ContactIdVerified)],
					Tint = Tint.Teal,
					Icon = KitIcons.Verified,
					HorizontalOptions = LayoutOptions.Center
				};
				Verified.AutomationId = AutomationIds.LabelContactsRequestVerified;
				Who.Add(Verified);
			}

			Label Explanation = CreateText(ServiceRef.Localizer[nameof(AppResources.ContactRequestExplanation)], "FontSizeLg", false);
			Explanation.HorizontalTextAlignment = TextAlignment.Center;
			Who.Add(Explanation);

			this.Add(Who);

			List<View> Facts = [];

			if (Request.Identity is not null)
			{
				string Provider = ProviderName(Request.Identity);
				if (!string.IsNullOrEmpty(Provider))
					Facts.Add(CreateFact(ServiceRef.Localizer[nameof(AppResources.ContactRequestVerifiedBy)], Provider));

				string Shared = SharedFields(Request.Identity);
				if (!string.IsNullOrEmpty(Shared))
					Facts.Add(CreateFact(ServiceRef.Localizer[nameof(AppResources.ContactRequestSharesWithYou)], Shared));
			}

			if (Facts.Count > 0)
				this.Add(CreateFactsCard(Facts));

			// Accept is the one main action, and fills the width. Not now and Block or report are sized to their text.
			TextButton Accept = CreateButton(ServiceRef.Localizer[nameof(AppResources.ContactRequestAccept)], "FilledTextButton",
				new AsyncRelayCommand(() => this.CloseAsync(this.AcceptAsync)));
			Accept.AutomationId = AutomationIds.ButtonContactsRequestAccept;
			this.Add(Accept);

			TextButton NotNow = CreateButton(ServiceRef.Localizer[nameof(AppResources.ContactRequestNotNow)], "TransparentTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			NotNow.HorizontalOptions = LayoutOptions.Center;
			NotNow.AutomationId = AutomationIds.ButtonContactsRequestNotnow;
			this.Add(NotNow);

			View BlockLink = this.CreateBlockLink();
			BlockLink.AutomationId = AutomationIds.ButtonContactsRequestBlock;
			this.Add(BlockLink);
		}

		/// <summary>
		/// Shows a request.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>A task that completes when the sheet has been shown.</returns>
		public static Task ShowAsync(ContactRequest Request)
		{
			return ShowSheetAsync(new ContactRequestPopup(Request));
		}

		private async Task AcceptAsync()
		{
			await ContactRequests.AcceptAsync(this.request);
			await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactRequestAccepted), this.request.Name]);
		}

		private async Task BlockOrReportAsync()
		{
			BlockChoice? Choice = await BlockOrReportPopup.ShowAsync(this.request.Name);
			if (!Choice.HasValue)
				return;

			ReportingReason? Reason = Choice.Value switch
			{
				BlockChoice.ReportSpam => ReportingReason.Spam,
				BlockChoice.ReportAbuse => ReportingReason.Abuse,
				BlockChoice.ReportOther => ReportingReason.Other,
				_ => null
			};

			await ContactRequests.BlockAsync(this.request, Reason);
			await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactBlocked), this.request.Name]);
		}

		/// <summary>
		/// The person's photo, or their initials on the tint their chat address picks, as everywhere else in the app.
		/// </summary>
		private static View CreateAvatar(ContactRequest Request)
		{
			Avatar Avatar = new()
			{
				Name = Request.Name,
				ColorKey = Request.ChatAddress,
				Size = AvatarSize.Hero,
				HorizontalOptions = LayoutOptions.Center
			};

			if (!string.IsNullOrEmpty(Request.PhotoFile) && File.Exists(Request.PhotoFile))
				Avatar.Photo = ImageSource.FromFile(Request.PhotoFile);

			return Avatar;
		}

		private static View CreateFact(string Label, string Value)
		{
			VerticalStackLayout Fact = new()
			{
				Padding = new Thickness(16, 10),
				Spacing = 2,
				Children = { CreateText(Label, "FontSizeSm", true), CreateText(Value, "FontSizeLg", false) }
			};

			return Fact;
		}

		private static View CreateFactsCard(List<View> Facts)
		{
			VerticalStackLayout Stack = new();

			for (int i = 0; i < Facts.Count; i++)
			{
				if (i > 0)
				{
					BoxView Line = new() { HeightRequest = 1, Margin = new Thickness(16, 0, 0, 0) };
					Line.SetDynamicResource(BoxView.ColorProperty, "SurfaceDividerWL");
					Stack.Add(Line);
				}

				Stack.Add(Facts[i]);
			}

			Border Card = new()
			{
				StrokeThickness = 1,
				StrokeShape = KitShapes.Rounded("CardCornerRadius"),
				Content = Stack
			};
			Card.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Card.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceBackgroundWL");

			return Card;
		}

		private View CreateBlockLink()
		{
			Label Caption = new()
			{
				Text = ServiceRef.Localizer[nameof(AppResources.ContactBlockOrReport)],
				FontFamily = "HaasGroteskMedium",
				Padding = new Thickness(12, 0),
				HorizontalTextAlignment = TextAlignment.Center,
				VerticalTextAlignment = TextAlignment.Center,
				VerticalOptions = LayoutOptions.Center,
				LineBreakMode = LineBreakMode.WordWrap,
				InputTransparent = true
			};
			Caption.SetDynamicResource(Label.FontSizeProperty, "FontSizeMd");
			Caption.SetDynamicResource(Label.TextColorProperty, "TnPDangerContentWL");

			// A command, which the button keeps. The button's Clicked event only keeps weak references to its handlers, so a
			// handler that captures this sheet could be collected before the tap.
			TemplatedButton Button = new()
			{
				HorizontalOptions = LayoutOptions.Center,
				Content = Caption,
				Command = new AsyncRelayCommand(() => this.CloseAsync(this.BlockOrReportAsync))
			};
			SemanticProperties.SetDescription(Button, Caption.Text);

			return Button;
		}

		/// <summary>
		/// The name of the service that checked an ID, from its address.
		/// </summary>
		private static string ProviderName(LegalIdentity Identity)
		{
			string Provider = Identity.Provider ?? string.Empty;
			int i = Provider.IndexOf('@');
			if (i >= 0)
				Provider = Provider[(i + 1)..];

			if (Provider.StartsWith("legal.", StringComparison.OrdinalIgnoreCase))
				Provider = Provider[6..];

			return Provider;
		}

		/// <summary>
		/// What an ID shares, as a short list of plain words.
		/// </summary>
		private static string SharedFields(LegalIdentity Identity)
		{
			List<string> Fields = [];

			if (!string.IsNullOrEmpty(Identity[Constants.XmppProperties.FirstName]) || !string.IsNullOrEmpty(Identity[Constants.XmppProperties.LastNames]) ||
				!string.IsNullOrEmpty(Identity[Constants.XmppProperties.OrgName]))
			{
				Fields.Add(ServiceRef.Localizer[nameof(AppResources.ContactImportFieldName)]);
			}

			if (Identity.Attachments?.Any(A => A.ContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ?? false) ?? false)
				Fields.Add(ServiceRef.Localizer[nameof(AppResources.ContactImportFieldPhoto)]);

			if (!string.IsNullOrEmpty(Identity[Constants.XmppProperties.Phone]))
				Fields.Add(ServiceRef.Localizer[nameof(AppResources.ContactImportFieldPhone)]);

			if (!string.IsNullOrEmpty(Identity[Constants.XmppProperties.EMail]))
				Fields.Add(ServiceRef.Localizer[nameof(AppResources.ContactImportFieldEmail)]);

			if (!string.IsNullOrEmpty(Identity[Constants.XmppProperties.Address]) || !string.IsNullOrEmpty(Identity[Constants.XmppProperties.City]))
				Fields.Add(ServiceRef.Localizer[nameof(AppResources.ContactImportFieldAddress)]);

			if (!string.IsNullOrEmpty(Identity[Constants.XmppProperties.Country]))
				Fields.Add(ServiceRef.Localizer[nameof(AppResources.ContactFieldCountry)]);

			string Text = string.Join(", ", Fields);
			return Text.Length > 0 ? char.ToUpper(Text[0], CultureInfo.CurrentCulture) + Text[1..] : Text;
		}
	}
}
