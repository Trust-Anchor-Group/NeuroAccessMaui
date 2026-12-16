using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Contracts.InviteParts
{
	/// <summary>
	/// Lets the sender choose recipients, edit the shared message and see each result.
	/// </summary>
	public sealed class InvitePartsPopup : BottomSheetPopup
	{
		private InvitePartsPopup(InvitePartsViewModel Model)
		{
			this.BindingContext = Model;
			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.InviteToSign)],
				ServiceRef.Localizer[nameof(AppResources.InviteToSignInfo)]));

			foreach (InviteRecipient Recipient in Model.Recipients)
				this.Add(CreateRecipient(Recipient));

			string Title = ServiceRef.Localizer[nameof(AppResources.Message)];
			this.Add(CreateText(Title, "FontSizeMd", false));
			this.Add(CreateMessageField(Title));

			ActivityIndicator Progress = new() { HorizontalOptions = LayoutOptions.Center };
			Progress.SetBinding(ActivityIndicator.IsRunningProperty, static (InvitePartsViewModel Vm) => Vm.IsSending);
			Progress.SetBinding(IsVisibleProperty, static (InvitePartsViewModel Vm) => Vm.IsSending);
			this.Add(Progress);

			TextButton Send = CreateButton(ServiceRef.Localizer[nameof(AppResources.Send)], "FilledTextButton", Model.SendCommand);
			Send.SetBinding(IsVisibleProperty, static (InvitePartsViewModel Vm) => Vm.CanSend);
			this.Add(Send);

			TextButton Done = CreateButton(ServiceRef.Localizer[nameof(AppResources.ContractSignDone)], "OutlinedTextButton", Model.CloseCommand);
			Done.SetBinding(IsVisibleProperty, static (InvitePartsViewModel Vm) => Vm.HasSent);
			this.Add(Done);
		}

		/// <summary>
		/// Opens the invitation sheet.
		/// </summary>
		/// <param name="Model">The invitation and recipients.</param>
		/// <returns>A task that completes when the sheet closes.</returns>
		internal static Task ShowAsync(InvitePartsViewModel Model)
		{
			return ShowSheetAsync(new InvitePartsPopup(Model));
		}

		private static Grid CreateRecipient(InviteRecipient Recipient)
		{
			Grid Row = new()
			{
				BindingContext = Recipient,
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 8
			};
			CheckBox Selected = new() { MinimumHeightRequest = 48, MinimumWidthRequest = 48, VerticalOptions = LayoutOptions.Center };
			Selected.SetBinding(CheckBox.IsCheckedProperty, static (InviteRecipient Person) => Person.IsSelected, BindingMode.TwoWay);
			Selected.SetBinding(IsEnabledProperty, static (InviteRecipient Person) => Person.CanChange);
			SemanticProperties.SetDescription(Selected, Recipient.FriendlyName + ", " + Recipient.Role);
			Row.Add(Selected, 0, 0);

			VerticalStackLayout Details = new() { VerticalOptions = LayoutOptions.Center };
			Details.Add(CreateText(Recipient.FriendlyName, "FontSizeLg", false));
			Details.Add(CreateText(Recipient.Role, "FontSizeMd", true));
			Label Status = CreateText(string.Empty, "FontSizeMd", false);
			Status.SetBinding(Label.TextProperty, static (InviteRecipient Person) => Person.StatusText);
			Status.SetBinding(IsVisibleProperty, static (InviteRecipient Person) => Person.HasStatus);
			Details.Add(Status);
			Row.Add(Details, 1, 0);
			return Row;
		}

		private static Border CreateMessageField(string Title)
		{
			Editor Field = new()
			{
				AutoSize = EditorAutoSizeOption.TextChanges,
				MinimumHeightRequest = 88,
				MinimumWidthRequest = 48,
				BackgroundColor = Colors.Transparent,
				FontFamily = "HaasGroteskRegular"
			};
			Field.SetDynamicResource(Editor.FontSizeProperty, "FontSizeLg");
			Field.SetDynamicResource(Editor.TextColorProperty, "ContentPrimaryWL");
			Field.SetBinding(Editor.TextProperty, static (InvitePartsViewModel Vm) => Vm.Message, BindingMode.TwoWay);
			Field.SetBinding(IsEnabledProperty, static (InvitePartsViewModel Vm) => Vm.HasNotSent);
			SemanticProperties.SetDescription(Field, Title);

			Border Frame = new()
			{
				Padding = new Thickness(12, 4),
				StrokeShape = KitShapes.Rounded("ButtonCornerRadius"),
				Content = Field
			};
			Frame.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Frame.SetDynamicResource(BackgroundColorProperty, "SurfaceBackgroundWL");
			return Frame;
		}
	}
}
