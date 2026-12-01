using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Xmpp;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Identity;

namespace NeuroAccessMaui.UI.Popups.Connection
{
	/// <summary>
	/// The sheet the connection bar's Details opens when the server said no: why, in plain words, and what the user can do.
	/// A pause says when the app connects again by itself; a block shows what support needs to lift it; a turned-off account
	/// and a phone that lost access offer to email support and to check again, at most once every
	/// <see cref="ServerRefusal.CheckAgainInterval"/>, since each attempt counts as a failed one.
	/// </summary>
	/// <remarks>
	/// The sheet never names the server, the provider or its domain, and never shows the server's own words. Those are only
	/// in the details for support.
	/// </remarks>
	public sealed class ServerRefusalSheet : BottomSheetPopup
	{
		private ServerRefusal refusal;
		private TextButton? checkAgainButton;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Refusal">What the server said no to.</param>
		private ServerRefusalSheet(ServerRefusal Refusal)
		{
			this.refusal = Refusal;

			switch (Refusal.Kind)
			{
				case ServerRefusalKind.Paused:
					this.AutomationId = AutomationIds.PopupMainRefusalPaused;
					this.AddPaused();
					break;

				case ServerRefusalKind.Blocked:
					this.AutomationId = AutomationIds.PopupMainRefusalBlocked;
					this.AddBlocked();
					break;

				case ServerRefusalKind.TurnedOff:
					this.AutomationId = AutomationIds.PopupMainRefusalTurnedoff;
					this.AddTurnedOff();
					break;

				default:
					this.AutomationId = AutomationIds.PopupMainRefusalLostaccess;
					this.AddLostAccess();
					break;
			}
		}

		/// <summary>
		/// Shows the sheet.
		/// </summary>
		/// <param name="Refusal">What the server said no to.</param>
		/// <returns>A task that completes when the sheet has closed.</returns>
		public static Task ShowAsync(ServerRefusal Refusal)
		{
			return ShowSheetAsync(new ServerRefusalSheet(Refusal));
		}

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();
			ServiceRef.XmppService.RefusalChanged += this.XmppService_RefusalChanged;
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			ServiceRef.XmppService.RefusalChanged -= this.XmppService_RefusalChanged;
			await base.OnDisposeAsync();
		}

		/// <summary>
		/// The pause: when the app connects again by itself, with OK and a way to copy the details.
		/// </summary>
		private void AddPaused()
		{
			this.Add(this.CreateTitle(KitIcons.Clock, Tint.Orange, nameof(AppResources.ServerPausedTitle)));
			this.Add(CreateParagraph(ServiceRef.Localizer[nameof(AppResources.ServerPausedBody)]));
			this.Add(CreateParagraph(ServiceRef.Localizer[nameof(AppResources.ServerPausedAgain), ServerRefusalTexts.AtPhrase(this.refusal)]));

			TextButton Ok = CreateButton(ServiceRef.Localizer[nameof(AppResources.Ok)], "FilledTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			Ok.AutomationId = AutomationIds.ButtonMainRefusalOk;
			this.Add(Ok);

			this.Add(this.CreateCopyButton(true));
		}

		/// <summary>
		/// The block: what support needs to lift it, with ways to email support and to copy the details.
		/// </summary>
		private void AddBlocked()
		{
			this.Add(this.CreateTitle(KitIcons.Blocked, Tint.Red, nameof(AppResources.ServerBlockedTitle)));
			this.Add(CreateParagraph(ServiceRef.Localizer[nameof(AppResources.ServerBlockedBody)]));

			VerticalStackLayout Rows = new();
			if (!string.IsNullOrEmpty(this.refusal.Account))
			{
				DetailRow AccountRow = CreateDetail(nameof(AppResources.ServerDetailAccount), this.refusal.Account);
				AccountRow.AutomationId = AutomationIds.LabelMainRefusalAccount;
				Rows.Add(AccountRow);
			}

			if (!string.IsNullOrEmpty(this.refusal.NetworkAddress))
			{
				DetailRow NetworkRow = CreateDetail(nameof(AppResources.ServerDetailNetwork), this.refusal.NetworkAddress);
				NetworkRow.AutomationId = AutomationIds.LabelMainRefusalNetwork;
				Rows.Add(NetworkRow);
			}

			DetailRow SinceRow = CreateDetail(nameof(AppResources.ServerDetailBlockedSince), ServerRefusalTexts.SinceText(this.refusal));
			SinceRow.AutomationId = AutomationIds.LabelMainRefusalSince;
			Rows.Add(SinceRow);

			// Only the first row has no line above it.
			for (int i = 0; i < Rows.Count; i++)
			{
				if (Rows[i] is DetailRow Row)
					Row.ShowsDivider = i > 0;
			}

			Border Card = new()
			{
				Padding = new Thickness(16, 4),
				Content = Rows
			};
			Card.SetDynamicResource(VisualElement.StyleProperty, "KitCard");
			this.Add(Card);

			this.Add(this.CreateEmailButton());
			this.Add(this.CreateCopyButton(false));
		}

		/// <summary>
		/// The turned-off account: what the user can't do, with ways to email support, check again and copy the details.
		/// </summary>
		private void AddTurnedOff()
		{
			this.Add(this.CreateTitle(KitIcons.PersonOff, Tint.Red, nameof(AppResources.ServerTurnedOffTitle)));
			this.Add(CreateParagraph(ServiceRef.Localizer[nameof(AppResources.ServerTurnedOffBody)]));

			this.Add(this.CreateEmailButton());
			this.Add(this.CreateCheckAgainButton(false));
			this.Add(this.CreateCopyButton(true));
		}

		/// <summary>
		/// The phone that lost access: what may have happened, with ways to email support, start over and check again.
		/// </summary>
		private void AddLostAccess()
		{
			this.Add(this.CreateTitle(KitIcons.LostAccess, Tint.Red, nameof(AppResources.ServerLostAccessTitle)));
			this.Add(CreateParagraph(ServiceRef.Localizer[nameof(AppResources.ServerLostAccessBody)]));

			this.Add(this.CreateEmailButton());

			TextButton StartOver = CreateButton(ServiceRef.Localizer[nameof(AppResources.ServerStartOverHere)], "SecondTextButton",
				new AsyncRelayCommand(() => this.CloseAsync(OwnIdActions.StartOverWithoutAccessAsync)));
			StartOver.AutomationId = AutomationIds.ButtonMainRefusalStartover;
			this.Add(StartOver);

			this.Add(this.CreateCheckAgainButton(true));
		}

		/// <summary>
		/// The sheet's title, after an icon on a tile in the state's colour, with the close button at the end.
		/// </summary>
		/// <param name="Icon">The icon.</param>
		/// <param name="Tint">The state's colour.</param>
		/// <param name="TitleKey">The resource key of the title.</param>
		/// <returns>The title row.</returns>
		private View CreateTitle(Geometry Icon, Tint Tint, string TitleKey)
		{
			Avatar Tile = new()
			{
				Icon = Icon,
				IsTile = true,
				Size = AvatarSize.Large,
				Tint = Tint,
				VerticalOptions = LayoutOptions.Start
			};
			AutomationProperties.SetIsInAccessibleTree(Tile, false);

			Label Title = CreateText(ServiceRef.Localizer[TitleKey], "FontSize4xl", false);
			Title.FontFamily = "SpaceGroteskBold";
			Title.VerticalOptions = LayoutOptions.Center;
			SemanticProperties.SetHeadingLevel(Title, SemanticHeadingLevel.Level1);

			Grid Header = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				},
				ColumnSpacing = 12,
				Padding = new Thickness(4, 0, 0, 0)
			};
			Header.Add(Tile, 0, 0);
			Header.Add(Title, 1, 0);
			Header.Add(this.CreateCloseButton(), 2, 0);

			return Header;
		}

		/// <summary>
		/// A paragraph of the sheet's text.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The label.</returns>
		private static Label CreateParagraph(string Text)
		{
			Label Paragraph = CreateText(Text, "FontSizeMd", false);
			Paragraph.Padding = new Thickness(4, 0);

			return Paragraph;
		}

		/// <summary>
		/// A row of the details card.
		/// </summary>
		/// <param name="TitleKey">The resource key of the row's name.</param>
		/// <param name="Value">The value.</param>
		/// <returns>The row.</returns>
		private static DetailRow CreateDetail(string TitleKey, string Value)
		{
			return new DetailRow
			{
				Title = ServiceRef.Localizer[TitleKey],
				Value = Value
			};
		}

		/// <summary>
		/// Email support, the main action of every sheet but the pause's.
		/// </summary>
		/// <returns>The button.</returns>
		private View CreateEmailButton()
		{
			View Email = CreateIconButton(KitIcons.Mail, nameof(AppResources.ServerEmailSupport), true, new AsyncRelayCommand(this.EmailSupportAsync));
			Email.AutomationId = AutomationIds.ButtonMainRefusalEmail;

			return Email;
		}

		/// <summary>
		/// Copy details: a second button with an icon on the block's sheet, and a text link under the buttons elsewhere.
		/// </summary>
		/// <param name="AsLink">If it is a text link, "Copy details for support", rather than a button.</param>
		/// <returns>The button or link.</returns>
		private View CreateCopyButton(bool AsLink)
		{
			View Copy;
			if (AsLink)
			{
				TextButton Link = CreateButton(ServiceRef.Localizer[nameof(AppResources.ServerCopyDetailsForSupport)], "TransparentTextButton",
					new AsyncRelayCommand(this.CopyDetailsAsync));
				Link.HorizontalOptions = LayoutOptions.Center;
				Copy = Link;
			}
			else
				Copy = CreateIconButton(KitIcons.Copy, nameof(AppResources.ServerCopyDetails), false, new AsyncRelayCommand(this.CopyDetailsAsync));

			Copy.AutomationId = AutomationIds.ButtonMainRefusalCopy;
			return Copy;
		}

		/// <summary>
		/// Check again: a second button on the turned-off account's sheet, and a text link on the lost access sheet. It is
		/// disabled, with the time it can be used, while the user waits.
		/// </summary>
		/// <param name="AsLink">If it is a text link rather than a button.</param>
		/// <returns>The button.</returns>
		private TextButton CreateCheckAgainButton(bool AsLink)
		{
			TextButton CheckAgain = CreateButton(string.Empty, AsLink ? "TransparentTextButton" : "SecondTextButton",
				new AsyncRelayCommand(this.CheckAgainAsync));
			if (AsLink)
				CheckAgain.HorizontalOptions = LayoutOptions.Center;

			CheckAgain.AutomationId = AutomationIds.ButtonMainRefusalCheckagain;
			this.checkAgainButton = CheckAgain;
			this.UpdateCheckAgain();

			return CheckAgain;
		}

		/// <summary>
		/// A full-width button with an icon before its text, as the main action or a second one.
		/// </summary>
		/// <param name="Icon">The icon.</param>
		/// <param name="TextKey">The resource key of the text.</param>
		/// <param name="IsMain">If it is the sheet's main action, filled, rather than a second one.</param>
		/// <param name="Command">What a tap does.</param>
		/// <returns>The button.</returns>
		private static View CreateIconButton(Geometry Icon, string TextKey, bool IsMain, ICommand Command)
		{
			string Text = ServiceRef.Localizer[TextKey];

			Microsoft.Maui.Controls.Shapes.Path IconPath = new() { Data = Icon, VerticalOptions = LayoutOptions.Center };
			IconPath.SetDynamicResource(VisualElement.StyleProperty, "KitLineIcon");
			IconPath.SetDynamicResource(Microsoft.Maui.Controls.Shapes.Shape.StrokeProperty,
				IsMain ? "ButtonAccessPrimaryContentWL" : "ButtonAccessSecondaryContentWL");
			LineIcon.Apply(IconPath, 18);
			AutomationProperties.SetIsInAccessibleTree(IconPath, false);

			Label TextLabel = new()
			{
				Text = Text,
				VerticalOptions = LayoutOptions.Center,
				HorizontalTextAlignment = TextAlignment.Center,
				LineBreakMode = LineBreakMode.WordWrap
			};
			TextLabel.SetDynamicResource(VisualElement.StyleProperty, IsMain ? "FilledTextButtonLabel" : "SecondTextButtonLabel");

			Grid Content = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Auto)
				},
				ColumnSpacing = 8,
				HorizontalOptions = LayoutOptions.Center
			};
			Content.Add(IconPath, 0, 0);
			Content.Add(TextLabel, 1, 0);

			Border Frame = new()
			{
				InputTransparent = true,
				Content = Content
			};
			Frame.SetDynamicResource(VisualElement.StyleProperty, IsMain ? "FilledTextButtonBorder" : "SecondTextButtonBorder");

			TemplatedButton Button = new()
			{
				Content = Frame,
				Command = Command
			};
			SemanticProperties.SetDescription(Button, Text);

			return Button;
		}

		/// <summary>
		/// Shows Check again as it can be used now: enabled, or disabled with the time it can be used again.
		/// </summary>
		private void UpdateCheckAgain()
		{
			if (this.checkAgainButton is null)
				return;

			string Text = ServerRefusalTexts.CheckAgainText(this.refusal);
			this.checkAgainButton.LabelData = Text;
			this.checkAgainButton.IsEnabled = this.refusal.CanCheckAgain(DateTime.UtcNow);
			SemanticProperties.SetDescription(this.checkAgainButton, Text);
		}

		/// <summary>
		/// Tries to connect once, when the wait allows it. Until the next try is allowed, the button says when it is.
		/// </summary>
		/// <returns>A task that completes when the attempt has started.</returns>
		private async Task CheckAgainAsync()
		{
			try
			{
				if (await ServiceRef.XmppService.CheckAgainAsync())
					this.refusal = this.refusal with { LastAttemptUtc = DateTime.UtcNow };

				this.UpdateCheckAgain();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Copies the details for support.
		/// </summary>
		/// <returns>A task that completes when they are copied.</returns>
		private Task CopyDetailsAsync()
		{
			return ServerRefusalTexts.CopyDetailsAsync(this.refusal);
		}

		/// <summary>
		/// Opens a mail to support with the details.
		/// </summary>
		/// <returns>A task that completes when the mail app has opened.</returns>
		private Task EmailSupportAsync()
		{
			return ServerRefusalTexts.EmailSupportAsync(this.refusal);
		}

		/// <summary>
		/// Follows the server's refusal while the sheet is open: the sheet closes when a connection works, and Check again
		/// follows the latest attempt.
		/// </summary>
		/// <param name="Sender">The XMPP service.</param>
		/// <param name="Args">Not used.</param>
		private void XmppService_RefusalChanged(object? Sender, EventArgs Args)
		{
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				ServerRefusal? Current = ServiceRef.XmppService.Refusal;
				if (Current is null)
				{
					await this.CloseAsync();
					return;
				}

				if (Current.Kind == this.refusal.Kind)
				{
					this.refusal = Current;
					this.UpdateCheckAgain();
				}
			});
		}
	}
}
