using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Popups.Password
{
	/// <summary>
	/// The sheet that asks for the app PIN, to unlock, or to confirm a payment or a signature. It shows what the user
	/// confirms when the caller says so, can offer the fingerprint or face instead, says why the PIN is asked for when they
	/// cannot be used, and links to the page for a forgotten PIN. Its texts, state and actions come from
	/// <see cref="CheckPasswordViewModel"/>, which the popup service sets as the binding context.
	/// </summary>
	public sealed class CheckPasswordPopup : BottomSheetPopup
	{
		private readonly Entry passwordEntry;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		public CheckPasswordPopup()
		{
			this.passwordEntry = CreatePasswordEntry();

			VerticalStackLayout Body = new()
			{
				AutomationId = AutomationIds.PopupSecurityPassword,
				Spacing = 12,
				Children =
				{
					CreateTitle(),
					CreateDetails(),
					CreateBody(),
					CreateNotice(),
					this.CreatePasswordField(),
					CreateError(),
					CreateEnterButton(),
					CreateOtherActions(),
					CreateForgotPinButton()
				}
			};

			this.Add(Body);
			this.Loaded += this.OnLoaded;
		}

		/// <summary>
		/// Picks the keyboard for the kind of PIN the user has, and puts the cursor in the PIN.
		/// </summary>
		/// <param name="Sender">The sheet.</param>
		/// <param name="Args">Not used.</param>
		private void OnLoaded(object? Sender, EventArgs Args)
		{
			this.Loaded -= this.OnLoaded;
			this.passwordEntry.Keyboard = ServiceRef.TagProfile.IsNumericPassword ? Keyboard.Numeric : Keyboard.Default;
			this.passwordEntry.Focus();
		}

		/// <summary>
		/// The title, marked as the sheet's heading, after an icon tile.
		/// </summary>
		/// <returns>The title row.</returns>
		private static View CreateTitle()
		{
			Avatar Tile = new()
			{
				VerticalOptions = LayoutOptions.Start,
				IsTile = true,
				Size = AvatarSize.Small,
				Tint = Tint.Teal
			};
			Tile.SetBinding(Avatar.IconProperty, new Binding(nameof(CheckPasswordViewModel.TitleIcon)));

			Label Title = new()
			{
				AutomationId = AutomationIds.LabelSecurityPasswordTitle,
				VerticalOptions = LayoutOptions.Center,
				FontFamily = "SpaceGroteskSemiBold",
				LineBreakMode = LineBreakMode.WordWrap
			};
			Title.SetDynamicResource(Label.FontSizeProperty, "FontSize2xl");
			Title.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");
			Title.SetBinding(Label.TextProperty, new Binding(nameof(CheckPasswordViewModel.Title)));
			SemanticProperties.SetHeadingLevel(Title, SemanticHeadingLevel.Level1);

			Grid Row = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 12
			};
			Row.Add(Tile, 0, 0);
			Row.Add(Title, 1, 0);

			return Row;
		}

		/// <summary>
		/// The line that says what the user confirms, such as a payment, right under the title. It is in the primary colour and
		/// a medium weight, so it reads as the thing being confirmed.
		/// </summary>
		/// <returns>The line, hidden when there is none.</returns>
		private static View CreateDetails()
		{
			Label Details = CreateText(string.Empty, "FontSizeMd", false);
			Details.AutomationId = AutomationIds.LabelSecurityPasswordDetails;
			Details.FontFamily = "HaasGroteskMedium";
			Details.SetBinding(Label.TextProperty, new Binding(nameof(CheckPasswordViewModel.Details)));
			Details.SetBinding(VisualElement.IsVisibleProperty, new Binding(nameof(CheckPasswordViewModel.HasDetails)));

			return Details;
		}

		/// <summary>
		/// The text below the title, shown when signing.
		/// </summary>
		/// <returns>The text, hidden when there is none.</returns>
		private static View CreateBody()
		{
			Label Body = CreateText(string.Empty, "FontSizeMd", true);
			Body.SetBinding(Label.TextProperty, new Binding(nameof(CheckPasswordViewModel.Body)));
			Body.SetBinding(VisualElement.IsVisibleProperty, new Binding(nameof(CheckPasswordViewModel.HasBody)));

			return Body;
		}

		/// <summary>
		/// The note that says why the PIN is asked for instead of the fingerprint or face, for example because the phone's
		/// fingerprints or faces have changed. It has an icon and words, and screen readers read it out when it appears or
		/// changes.
		/// </summary>
		/// <returns>The note, hidden while there is none.</returns>
		private static View CreateNotice()
		{
			InfoBanner Notice = new()
			{
				AutomationId = AutomationIds.LabelSecurityPasswordNotice,
				Tint = Tint.Orange,
				Icon = KitIcons.Info,
				AnnouncesChanges = true
			};
			Notice.SetBinding(InfoBanner.TextProperty, new Binding(nameof(CheckPasswordViewModel.NoticeText)));
			Notice.SetBinding(VisualElement.IsVisibleProperty, new Binding(nameof(CheckPasswordViewModel.HasNotice)));

			return Notice;
		}

		/// <summary>
		/// The PIN, with its label above it and a button that shows or hides it. After a wrong PIN it gets a red outline, next
		/// to the message that says so in words.
		/// </summary>
		/// <returns>The labelled PIN field.</returns>
		private View CreatePasswordField()
		{
			Label Caption = CreateText(ServiceRef.Localizer[nameof(AppResources.UnlockPinLabel)], "FontSizeSm", false);
			Caption.FontFamily = "HaasGroteskMedium";
			Caption.Margin = new Thickness(4, 0, 0, 0);

			// The field itself has this label as its spoken name, so screen readers skip the caption.
			AutomationProperties.SetIsInAccessibleTree(Caption, false);

			Grid Row = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				}
			};
			Row.Add(this.passwordEntry, 0, 0);
			Row.Add(CreateVisibilityButton(), 1, 0);

			// The field grows with the text size, and is never lower than the canvas's 52.
			Border Frame = new()
			{
				Padding = new Thickness(16, 0, 0, 0),
				MinimumHeightRequest = 52,
				StrokeThickness = 1,
				StrokeShape = KitShapes.Rounded("ButtonCornerRadius"),
				Content = Row
			};
			Frame.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Frame.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceElevation1WL");

			Border ErrorOutline = new()
			{
				StrokeThickness = 2,
				StrokeShape = KitShapes.Rounded("ButtonCornerRadius"),
				InputTransparent = true
			};
			ErrorOutline.SetDynamicResource(Border.StrokeProperty, "TnPDangerContentWL");
			ErrorOutline.SetBinding(VisualElement.IsVisibleProperty, new Binding(nameof(CheckPasswordViewModel.HasError)));
			AutomationProperties.SetIsInAccessibleTree(ErrorOutline, false);

			Grid Field = new()
			{
				Children = { Frame, ErrorOutline }
			};

			return new VerticalStackLayout
			{
				Spacing = 8,
				Children = { Caption, Field }
			};
		}

		/// <summary>
		/// The PIN entry. Its text is the PIN, so it never gets a spoken name or an automation id from what is typed.
		/// </summary>
		/// <returns>The PIN entry.</returns>
		private static Entry CreatePasswordEntry()
		{
			Entry Field = new()
			{
				AutomationId = AutomationIds.InputSecurityPasswordValue,
				VerticalOptions = LayoutOptions.Center,
				CharacterSpacing = 4,
				FontFamily = "HaasGroteskRegular",
				IsSpellCheckEnabled = false,
				IsTextPredictionEnabled = false,
				ReturnType = ReturnType.Done
			};
			Field.SetDynamicResource(Entry.FontSizeProperty, "FontSize3xl");
			Field.SetDynamicResource(Entry.TextColorProperty, "ContentPrimaryWL");
			Field.SetBinding(Entry.TextProperty, new Binding(nameof(CheckPasswordViewModel.PasswordText), BindingMode.TwoWay));
			Field.SetBinding(Entry.IsPasswordProperty, new Binding(nameof(CheckPasswordViewModel.IsPasswordHidden)));
			Field.SetBinding(Entry.ReturnCommandProperty, new Binding(nameof(CheckPasswordViewModel.EnterPasswordCommand)));
			SemanticProperties.SetDescription(Field, ServiceRef.Localizer[nameof(AppResources.UnlockPinLabel)]);

			return Field;
		}

		/// <summary>
		/// The button that shows or hides the PIN, 48 by 48.
		/// </summary>
		/// <returns>The button.</returns>
		private static View CreateVisibilityButton()
		{
			Microsoft.Maui.Controls.Shapes.Path Icon = new();
			Icon.SetDynamicResource(StyleProperty, "KitLineIcon");
			Icon.SetDynamicResource(Shape.StrokeProperty, "ContentSecondaryWL");
			Icon.SetBinding(Microsoft.Maui.Controls.Shapes.Path.DataProperty, new Binding(nameof(CheckPasswordViewModel.PasswordVisibilityPathData)));
			LineIcon.Apply(Icon, 20);

			TemplatedButton Button = new()
			{
				AutomationId = AutomationIds.ButtonSecurityPasswordVisibility,
				Content = Icon
			};
			Button.SetBinding(TemplatedButton.CommandProperty, new Binding(nameof(CheckPasswordViewModel.TogglePasswordVisibilityCommand)));
			Button.SetBinding(SemanticProperties.DescriptionProperty, new Binding(nameof(CheckPasswordViewModel.PasswordVisibilityDescription)));

			return Button;
		}

		/// <summary>
		/// The message after a wrong PIN: an icon and the words, so it is never told by colour alone. Screen readers read it
		/// out when it appears or changes.
		/// </summary>
		/// <returns>The message row, hidden while there is no error.</returns>
		private static View CreateError()
		{
			Microsoft.Maui.Controls.Shapes.Path Icon = new()
			{
				VerticalOptions = LayoutOptions.Start,
				Data = KitIcons.Warning
			};
			Icon.SetDynamicResource(StyleProperty, "KitLineIcon");
			Icon.SetDynamicResource(Shape.StrokeProperty, "TnPDangerContentWL");
			LineIcon.Apply(Icon, 18);
			AutomationProperties.SetIsInAccessibleTree(Icon, false);

			Label Message = CreateText(string.Empty, "FontSizeSm", false);
			Message.AutomationId = AutomationIds.LabelSecurityPasswordError;
			Message.SetDynamicResource(Label.TextColorProperty, "TnPDangerContentWL");
			Message.SetBinding(Label.TextProperty, new Binding(nameof(CheckPasswordViewModel.ErrorText)));
			ScreenReader.SetAnnouncesChanges(Message, true);

			Grid Row = new()
			{
				Margin = new Thickness(4, 0, 0, 0),
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 8
			};
			Row.Add(Icon, 0, 0);
			Row.Add(Message, 1, 0);
			Row.SetBinding(VisualElement.IsVisibleProperty, new Binding(nameof(CheckPasswordViewModel.HasError)));

			return Row;
		}

		/// <summary>
		/// The main button, Unlock or Sign, the only full-width action on the sheet. It is off until a PIN is typed.
		/// </summary>
		/// <returns>The button.</returns>
		private static View CreateEnterButton()
		{
			TextButton Button = new()
			{
				AutomationId = AutomationIds.ButtonSecurityPasswordEnter,
				HorizontalOptions = LayoutOptions.Fill
			};
			Button.SetDynamicResource(StyleProperty, "FilledTextButton");
			Button.SetBinding(TextButton.LabelDataProperty, new Binding(nameof(CheckPasswordViewModel.EnterText)));
			Button.SetBinding(TemplatedButton.CommandProperty, new Binding(nameof(CheckPasswordViewModel.EnterPasswordCommand)));

			return Button;
		}

		/// <summary>
		/// The fingerprint button, when offered, and Cancel, sized to their text. They wrap onto two lines with large text.
		/// </summary>
		/// <returns>The row of buttons.</returns>
		private static View CreateOtherActions()
		{
			TextButton Biometrics = new()
			{
				AutomationId = AutomationIds.ButtonSecurityPasswordBiometrics,
				Margin = new Thickness(4)
			};
			Biometrics.SetDynamicResource(StyleProperty, "TransparentTextButton");
			Biometrics.SetBinding(TextButton.LabelDataProperty, new Binding(nameof(CheckPasswordViewModel.BiometricsActionText)));
			Biometrics.SetBinding(TemplatedButton.CommandProperty, new Binding(nameof(CheckPasswordViewModel.UseBiometricsCommand)));
			Biometrics.SetBinding(VisualElement.IsVisibleProperty, new Binding(nameof(CheckPasswordViewModel.OffersBiometrics)));

			TextButton Cancel = new()
			{
				AutomationId = AutomationIds.ButtonSecurityPasswordCancel,
				Margin = new Thickness(4),
				LabelData = ServiceRef.Localizer[nameof(AppResources.Cancel)]
			};
			Cancel.SetDynamicResource(StyleProperty, "OutlinedTextButton");
			Cancel.SetBinding(TemplatedButton.CommandProperty, new Binding(nameof(CheckPasswordViewModel.CancelCommand)));

			return new FlexLayout
			{
				AlignItems = FlexAlignItems.Center,
				JustifyContent = FlexJustify.Center,
				Wrap = FlexWrap.Wrap,
				Children = { Biometrics, Cancel }
			};
		}

		/// <summary>
		/// The link to the page for a forgotten PIN, with a 48 high tap area.
		/// </summary>
		/// <returns>The link, hidden when a reset is not offered.</returns>
		private static View CreateForgotPinButton()
		{
			string Text = ServiceRef.Localizer[nameof(AppResources.ForgotPin)];

			Label Link = new()
			{
				Text = Text,
				VerticalOptions = LayoutOptions.Center,
				HorizontalOptions = LayoutOptions.Center,
				FontFamily = "HaasGroteskMedium",
				InputTransparent = true,
				LineBreakMode = LineBreakMode.WordWrap
			};
			Link.SetDynamicResource(View.MarginProperty, "SmallLeftRightMargins");
			Link.SetDynamicResource(Label.FontSizeProperty, "FontSizeMd");
			Link.SetDynamicResource(Label.TextColorProperty, "ContentAccessWL");

			TemplatedButton Button = new()
			{
				AutomationId = AutomationIds.ButtonSecurityPasswordForgot,
				HorizontalOptions = LayoutOptions.Center,
				Content = Link
			};
			SemanticProperties.SetDescription(Button, Text);
			Button.SetBinding(TemplatedButton.CommandProperty, new Binding(nameof(CheckPasswordViewModel.ForgotPinCommand)));
			Button.SetBinding(VisualElement.IsVisibleProperty, new Binding(nameof(CheckPasswordViewModel.OffersForgotPin)));

			return Button;
		}
	}
}
