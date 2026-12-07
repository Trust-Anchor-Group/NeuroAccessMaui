using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Popups.Alerts
{
	/// <summary>
	/// The app's own alert: a sheet with a mark and a title, one or two lines, and buttons stacked the full width, the main
	/// action first. It shows on the shell's alert layer, above the page and above any open sheet, which stays open under it.
	/// </summary>
	/// <remarks>
	/// The sheet never closes itself through the popup service. Its buttons, Back and a tap outside it, where the kind
	/// allows one, give the answer, and <see cref="ShowAsync"/> then takes it off the layer. Only the main action is red, and
	/// only for a <see cref="AlertKind.Confirm"/>.
	/// </remarks>
	public sealed class AlertSheet : BottomSheetPopup
	{
		private readonly TaskCompletionSource<AlertAnswer> answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
		private readonly Label titleLabel;
		private readonly Editor? field;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Request">What the alert shows.</param>
		private AlertSheet(AlertRequest Request)
		{
			this.AutomationId = AutomationIds.PopupSharedAlert;
			this.CloseOnBackgroundTap = AlertRules.ClosesOnOutsideTap(Request.Kind);

			this.titleLabel = CreateTitle(Request.Title);
			this.Add(CreateHeader(Request, this.titleLabel));

			if (!string.IsNullOrWhiteSpace(Request.Message))
			{
				Label Message = CreateText(Request.Message, "FontSizeMd", false);
				Message.Padding = new Thickness(4, 0);
				Message.AutomationId = AutomationIds.LabelSharedAlertMessage;
				this.Add(Message);
			}

			if (!string.IsNullOrWhiteSpace(Request.DetailTitle) || !string.IsNullOrWhiteSpace(Request.DetailText))
				this.Add(CreateDetailCard(Request.DetailTitle, Request.DetailText));

			if (Request.Kind == AlertKind.Prompt)
			{
				this.field = CreateField(Request);
				this.Add(CreateFieldFrame(this.field));
			}

			this.AddButtons(Request);

			if (!string.IsNullOrWhiteSpace(Request.SupportDetails))
				this.Add(CreateCopyButton(Request.SupportDetails));
		}

		/// <summary>
		/// Shows an alert on the shell's alert layer, waits for the user's answer, and takes the alert off the layer again.
		/// Runs on the main thread.
		/// </summary>
		/// <param name="Shell">The app's shell.</param>
		/// <param name="Request">What the alert shows.</param>
		/// <returns>How the user answered.</returns>
		public static async Task<AlertAnswer> ShowAsync(CustomShell Shell, AlertRequest Request)
		{
			ArgumentNullException.ThrowIfNull(Shell);
			ArgumentNullException.ThrowIfNull(Request);

			AlertSheet Sheet = new(Request);

			try
			{
				await Shell.ShowAlertAsync(Sheet);
				Sheet.MoveFocusToStart();

				return await Sheet.answer.Task;
			}
			finally
			{
				await HideAsync(Shell, Sheet);
			}
		}

		/// <summary>
		/// Takes the sheet off the alert layer. A failure is logged and not thrown, so it never replaces the answer the user
		/// already gave.
		/// </summary>
		/// <param name="Shell">The app's shell.</param>
		/// <param name="Sheet">The sheet.</param>
		/// <returns>A task that completes when the sheet is off the layer.</returns>
		private static async Task HideAsync(CustomShell Shell, AlertSheet Sheet)
		{
			try
			{
				Sheet.field?.Unfocus();
				await Shell.HideAlertAsync(Sheet);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Closes the sheet as Cancel does, for Back and for a tap outside the sheet.
		/// </summary>
		public void Cancel()
		{
			this.answer.TrySetResult(AlertAnswer.Cancelled);
		}

		/// <summary>
		/// Gives the main action as the answer, with what a prompt's field holds.
		/// </summary>
		private void Accept()
		{
			string? Text = this.field is null ? null : this.field.Text ?? string.Empty;
			this.answer.TrySetResult(new AlertAnswer(true, Text));
		}

		/// <summary>
		/// Puts the screen reader on the title, and the cursor in a prompt's field, once the sheet has been laid out.
		/// </summary>
		private void MoveFocusToStart()
		{
			this.Dispatcher.Dispatch(() =>
			{
				this.field?.Focus();
				this.titleLabel.SetSemanticFocus();
			});
		}

		/// <summary>
		/// Adds the buttons, stacked the full width: the main action, filled, and the plain button below it. Without a main
		/// action, the plain button is the one filled button.
		/// </summary>
		/// <param name="Request">What the alert shows.</param>
		private void AddButtons(AlertRequest Request)
		{
			string PlainText = AlertRules.PlainButtonText(Request, ServiceRef.Localizer[nameof(AppResources.Close)],
				ServiceRef.Localizer[nameof(AppResources.Cancel)]);

			bool HasMain = AlertRules.HasMainAction(Request);

			if (HasMain)
			{
				string MainStyle = Request.Kind == AlertKind.Confirm ? "FilledTextButtonDecline" : "FilledTextButton";
				TextButton Main = CreateWideButton(Request.AcceptText ?? string.Empty, MainStyle, new RelayCommand(this.Accept));
				Main.AutomationId = AutomationIds.ButtonSharedAlertAccept;
				this.Add(Main);
			}

			TextButton Plain = CreateWideButton(PlainText, HasMain ? "TransparentTextButton" : "FilledTextButton",
				new RelayCommand(this.Cancel));
			Plain.AutomationId = AutomationIds.ButtonSharedAlertCancel;
			this.Add(Plain);
		}

		/// <summary>
		/// A button that fills the width, and is never less than 48 by 48.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="StyleKey">The shared text button style.</param>
		/// <param name="Command">What a tap does.</param>
		/// <returns>The button.</returns>
		private static TextButton CreateWideButton(string Text, string StyleKey, RelayCommand Command)
		{
			TextButton Button = CreateButton(Text, StyleKey, Command);
			Button.HorizontalOptions = LayoutOptions.Fill;
			Button.MinimumHeightRequest = 48;
			Button.MinimumWidthRequest = 48;

			return Button;
		}

		/// <summary>
		/// The mark and the title, side by side.
		/// </summary>
		/// <param name="Request">What the alert shows.</param>
		/// <param name="Title">The title label.</param>
		/// <returns>The header.</returns>
		private static View CreateHeader(AlertRequest Request, Label Title)
		{
			Avatar Mark = new()
			{
				VerticalOptions = LayoutOptions.Start,
				Icon = IconOf(Request),
				IsTile = true,
				Size = AvatarSize.Large,
				Tint = TintOf(Request.Kind)
			};
			AutomationProperties.SetIsInAccessibleTree(Mark, false);

			Grid Header = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 12,
				Padding = new Thickness(4, 0, 0, 0)
			};
			Header.Add(Mark, 0, 0);
			Header.Add(Title, 1, 0);

			return Header;
		}

		/// <summary>
		/// The title, marked as the sheet's heading. The screen reader starts here.
		/// </summary>
		/// <param name="Text">The title.</param>
		/// <returns>The label.</returns>
		private static Label CreateTitle(string Text)
		{
			Label Title = new()
			{
				Text = Text,
				AutomationId = AutomationIds.LabelSharedAlertTitle,
				VerticalOptions = LayoutOptions.Center,
				FontFamily = "SpaceGroteskBold",
				LineBreakMode = LineBreakMode.WordWrap
			};
			Title.SetDynamicResource(Label.FontSizeProperty, "FontSize3xl");
			Title.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");
			SemanticProperties.SetHeadingLevel(Title, SemanticHeadingLevel.Level1);

			return Title;
		}

		/// <summary>
		/// A card with a bold line and a quiet line below it, such as the host of a link and the whole link. Both wrap
		/// anywhere, so a long link is never cut off.
		/// </summary>
		/// <param name="DetailTitle">The bold line, if any.</param>
		/// <param name="DetailText">The quiet line, if any.</param>
		/// <returns>The card.</returns>
		private static View CreateDetailCard(string? DetailTitle, string? DetailText)
		{
			VerticalStackLayout Lines = new()
			{
				Spacing = 2,
				Padding = new Thickness(16, 12)
			};

			if (!string.IsNullOrWhiteSpace(DetailTitle))
			{
				Label Bold = CreateText(DetailTitle, "FontSizeMd", false);
				Bold.FontFamily = "HaasGroteskMedium";
				Bold.LineBreakMode = LineBreakMode.CharacterWrap;
				Lines.Add(Bold);
			}

			if (!string.IsNullOrWhiteSpace(DetailText))
			{
				Label Quiet = CreateText(DetailText, "FontSizeSm", true);
				Quiet.LineBreakMode = LineBreakMode.CharacterWrap;
				Lines.Add(Quiet);
			}

			View Card = CreateCard(Lines);
			Card.AutomationId = AutomationIds.LabelSharedAlertDetail;

			return Card;
		}

		/// <summary>
		/// A prompt's field: several lines, growing with the text. Its spoken name is the prompt's title.
		/// </summary>
		/// <param name="Request">What the prompt shows.</param>
		/// <returns>The field.</returns>
		private static Editor CreateField(AlertRequest Request)
		{
			Editor Field = new()
			{
				AutomationId = AutomationIds.InputSharedAlertText,
				AutoSize = EditorAutoSizeOption.TextChanges,
				MinimumHeightRequest = 88,
				BackgroundColor = Colors.Transparent,
				FontFamily = "HaasGroteskRegular",
				Keyboard = Keyboard.Text,
				Placeholder = Request.Placeholder,
				Text = Request.InitialText
			};
			Field.SetDynamicResource(Editor.FontSizeProperty, "FontSizeLg");
			Field.SetDynamicResource(Editor.TextColorProperty, "ContentPrimaryWL");
			Field.SetDynamicResource(Editor.PlaceholderColorProperty, "ContentSecondaryWL");
			SemanticProperties.SetDescription(Field, Request.Title);

			return Field;
		}

		/// <summary>
		/// The frame around a prompt's field.
		/// </summary>
		/// <param name="Field">The field.</param>
		/// <returns>The frame.</returns>
		private static View CreateFieldFrame(Editor Field)
		{
			Border Frame = new()
			{
				Padding = new Thickness(12, 4),
				StrokeThickness = 1,
				StrokeShape = KitShapes.Rounded("ButtonCornerRadius"),
				Content = Field
			};
			Frame.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Frame.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceBackgroundWL");

			return Frame;
		}

		/// <summary>
		/// The link that copies an error's technical text for support, and says so in a short note.
		/// </summary>
		/// <param name="SupportDetails">The technical text.</param>
		/// <returns>The button.</returns>
		private static View CreateCopyButton(string SupportDetails)
		{
			TextButton Button = CreateButton(ServiceRef.Localizer[nameof(AppResources.AlertCopyDetails)], "TransparentTextButton",
				new AsyncRelayCommand(() => CopyAsync(SupportDetails)));
			Button.AutomationId = AutomationIds.ButtonSharedAlertCopydetails;
			Button.HorizontalOptions = LayoutOptions.Center;
			Button.MinimumHeightRequest = 48;
			Button.MinimumWidthRequest = 48;

			return Button;
		}

		/// <summary>
		/// Copies an error's technical text, and says so in a short note.
		/// </summary>
		/// <param name="SupportDetails">The technical text.</param>
		/// <returns>A task that completes when the text has been copied.</returns>
		private static async Task CopyAsync(string SupportDetails)
		{
			try
			{
				await SetSensitiveClipboardTextAsync(SupportDetails);
				await ServiceRef.ToastService.ShowDoneAsync(ServiceRef.Localizer[nameof(AppResources.AlertDetailsCopied)]);
			}
			catch (Exception Ex)
			{
				// Shown nowhere else: an alert about the copy would wait behind this one.
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Puts text on the clipboard. On Android it is marked as sensitive, as an error's text can hold addresses and IDs, so
		/// Android 13 and later don't show it in the note that something was copied.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>A task that completes when the text is on the clipboard.</returns>
		private static Task SetSensitiveClipboardTextAsync(string Text)
		{
#if ANDROID
			if (Android.App.Application.Context.GetSystemService(Android.Content.Context.ClipboardService) is
				Android.Content.ClipboardManager Manager &&
				Android.Content.ClipData.NewPlainText(string.Empty, Text) is Android.Content.ClipData Clip)
			{
				if (Clip.Description is not null)
				{
					// The name of ClipDescription.ExtraIsSensitive, which only Android 13 binds, and which older versions ignore.
					Android.OS.PersistableBundle Extras = new();
					Extras.PutBoolean("android.content.extra.IS_SENSITIVE", true);
					Clip.Description.Extras = Extras;
				}

				Manager.PrimaryClip = Clip;
				return Task.CompletedTask;
			}
#endif
			return Clipboard.Default.SetTextAsync(Text);
		}

		/// <summary>
		/// Gets the icon on the mark: the one the request asks for, or else the kind's own.
		/// </summary>
		/// <param name="Request">What the alert shows.</param>
		/// <returns>The icon.</returns>
		private static Geometry IconOf(AlertRequest Request)
		{
			return Request.Mark switch
			{
				AlertMark.Delete => KitIcons.Trash,
				AlertMark.Link => KitIcons.Link,
				AlertMark.Sign => KitIcons.Sign,
				AlertMark.Lock => KitIcons.Lock,
				_ => Request.Kind switch
				{
					AlertKind.Confirm => KitIcons.Warning,
					AlertKind.Error => KitIcons.Warning,
					AlertKind.Question => KitIcons.Help,
					AlertKind.Prompt => KitIcons.Chats,
					_ => KitIcons.Info
				}
			};
		}

		/// <summary>
		/// Gets the colour of the mark: red before something that can't be undone, orange for an error, and blue otherwise.
		/// </summary>
		/// <param name="Kind">The kind of alert.</param>
		/// <returns>The tint.</returns>
		private static Tint TintOf(AlertKind Kind)
		{
			return Kind switch
			{
				AlertKind.Confirm => Tint.Red,
				AlertKind.Error => Tint.Orange,
				_ => Tint.Blue
			};
		}
	}
}
