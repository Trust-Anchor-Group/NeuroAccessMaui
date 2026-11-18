using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Popups.Groups
{
	/// <summary>
	/// A sheet with one or more text fields and a Save button, such as for the user's name in a group, or a group's name and
	/// description. The first field must not be empty.
	/// </summary>
	public sealed class GroupTextEditPopup : BottomSheetPopup
	{
		private readonly TaskCompletionSource<string[]?> result = new();
		private readonly List<Entry> entries = [];
		private readonly AsyncRelayCommand saveCommand;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Title">The sheet's title.</param>
		/// <param name="Fields">Each field's stable key, such as <c>name</c>, its label, and its text to start with.</param>
		public GroupTextEditPopup(string Title, params (string Key, string Caption, string Text)[] Fields)
		{
			this.AutomationId = AutomationIds.PopupGroupsEdit;
			this.saveCommand = new AsyncRelayCommand(this.SaveAsync, this.CanSave);

			this.Add(this.CreateHeader(Title, null));

			foreach ((string Key, string Caption, string Text) in Fields)
				this.Add(this.CreateField(Key, Caption, Text));

			// Save is the sheet's one main action, and fills the width. It can't be used while the first field is empty.
			TextButton Save = CreateButton(ServiceRef.Localizer[nameof(AppResources.ContactSave)].Value, "FilledTextButton", this.saveCommand);
			Save.AutomationId = AutomationIds.ButtonGroupsEditSave;
			this.Add(Save);
		}

		/// <summary>
		/// Shows the sheet, and waits for the user to save.
		/// </summary>
		/// <param name="Title">The sheet's title.</param>
		/// <param name="Fields">Each field's stable key, such as <c>name</c>, its label, and its text to start with.</param>
		/// <returns>The texts, trimmed, in the order of the fields, or null if the sheet was closed.</returns>
		public static async Task<string[]?> ShowAsync(string Title, params (string Key, string Caption, string Text)[] Fields)
		{
			GroupTextEditPopup Sheet = new(Title, Fields);
			await ShowSheetAsync(Sheet);
			return await Sheet.result.Task;
		}

		/// <inheritdoc/>
		public override Task OnDisappearingAsync()
		{
			this.result.TrySetResult(null);
			return base.OnDisappearingAsync();
		}

		private View CreateField(string Key, string Caption, string Text)
		{
			Label FieldLabel = CreateText(Caption, "FontSizeSm", true);
			FieldLabel.FontFamily = "HaasGroteskMedium";
			FieldLabel.Margin = new Thickness(4, 0, 0, 6);

			Entry Field = new()
			{
				Text = Text,
				Keyboard = Keyboard.Text,
				FontFamily = "HaasGroteskRegular",
				BackgroundColor = Colors.Transparent,
				VerticalOptions = LayoutOptions.Center
			};
			Field.AutomationId = AutomationIds.ForKey(AutomationIds.InputGroupsEditField, Key);
			Field.SetDynamicResource(Entry.FontSizeProperty, "FontSizeLg");
			Field.SetDynamicResource(Entry.TextColorProperty, "ContentPrimaryWL");
			SemanticProperties.SetDescription(Field, Caption);
			Field.TextChanged += (Sender, e) => this.saveCommand.NotifyCanExecuteChanged();
			this.entries.Add(Field);

			Border Frame = new()
			{
				Padding = new Thickness(14, 0),
				MinimumHeightRequest = 48,
				StrokeThickness = 1,
				StrokeShape = KitShapes.Rounded("ButtonCornerRadius"),
				Content = Field
			};
			Frame.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Frame.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceBackgroundWL");

			return new VerticalStackLayout
			{
				Children = { FieldLabel, Frame }
			};
		}

		private bool CanSave()
		{
			return this.entries.Count > 0 && !string.IsNullOrWhiteSpace(this.entries[0].Text);
		}

		/// <summary>
		/// Hands the texts to whoever showed the sheet, and closes it.
		/// </summary>
		private async Task SaveAsync()
		{
			if (!this.CanSave())
				return;

			this.result.TrySetResult([.. this.entries.Select(Entry => Entry.Text?.Trim() ?? string.Empty)]);
			await this.CloseAsync();
		}
	}
}
