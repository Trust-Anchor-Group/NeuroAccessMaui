using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Identity.ViewIdentity
{
	/// <summary>
	/// A sheet, opened from "Technical details" on the ID page, with the ID's technical details: its number, the chat
	/// address, the provider, when it was made and last changed, and the phone it was made on. The number, the chat address
	/// and the phone's ID each have a button that copies them.
	/// </summary>
	public sealed class IdTechnicalSheet : BottomSheetPopup
	{
		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Fields">The technical details, in the order they show.</param>
		private IdTechnicalSheet(IReadOnlyList<IdentityFieldItem> Fields)
		{
			this.AutomationId = AutomationIds.PopupIdentityCardTechnical;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.TechnicalDetails)], null));

			VerticalStackLayout Rows = new();
			foreach (IdentityFieldItem Field in Fields)
				Rows.Add(CreateDetail(Field));

			Border Card = new()
			{
				StrokeShape = KitShapes.Rounded("CardCornerRadius"),
				Padding = new Thickness(16, 4),
				Content = Rows
			};
			Card.SetDynamicResource(Border.StrokeThicknessProperty, "ThinStrokeThickness");
			Card.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Card.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceBackgroundWL");

			this.Add(Card);
		}

		/// <summary>
		/// Shows the sheet.
		/// </summary>
		/// <param name="Fields">The technical details, in the order they show.</param>
		/// <returns>A task that completes when the sheet has closed.</returns>
		public static Task ShowAsync(IReadOnlyList<IdentityFieldItem> Fields)
		{
			return ShowSheetAsync(new IdTechnicalSheet(Fields));
		}

		/// <summary>
		/// A line of the card: the detail's name and its value, and a copy button for the details that are copied. Its
		/// automation ids are keyed by the detail's schema key, as on the ID page.
		/// </summary>
		/// <param name="Field">The detail.</param>
		/// <returns>The row.</returns>
		private static DetailRow CreateDetail(IdentityFieldItem Field)
		{
			DetailRow Row = new()
			{
				Title = Field.Label,
				Value = Field.Value,
				ShowsDivider = Field.ShowsDivider,
				ValueAutomationId = AutomationIds.ForKey(AutomationIds.LabelIdentityCardFieldvalue, Field.Key)
			};
			Row.AutomationId = AutomationIds.ForKey(AutomationIds.LabelIdentityCardFieldname, Field.Key);

			if (IsCopied(Field.Key))
				Row.TrailingContent = CreateCopyButton(Field);

			return Row;
		}

		/// <summary>
		/// A 48 by 48 button that copies a detail's value.
		/// </summary>
		/// <param name="Field">The detail.</param>
		/// <returns>The button.</returns>
		private static TemplatedButton CreateCopyButton(IdentityFieldItem Field)
		{
			Microsoft.Maui.Controls.Shapes.Path Icon = new()
			{
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
				Data = KitIcons.Copy
			};
			Icon.SetDynamicResource(VisualElement.StyleProperty, "KitLineIcon");
			Icon.SetDynamicResource(Shape.StrokeProperty, "ContentSecondaryWL");
			LineIcon.Apply(Icon, 20);
			AutomationProperties.SetIsInAccessibleTree(Icon, false);

			string Value = Field.CopyValue;

			// The tap goes through a command, which the button keeps. The button's Clicked event only keeps weak references to
			// its handlers, so a handler that captures the value could be collected before the tap.
			TemplatedButton Button = new()
			{
				MinimumHeightRequest = 48,
				MinimumWidthRequest = 48,
				Content = new Grid
				{
					HeightRequest = 48,
					WidthRequest = 48,
					InputTransparent = true,
					Children = { Icon }
				},
				Command = new AsyncRelayCommand(() => CopyAsync(Value))
			};
			Button.AutomationId = AutomationIds.ForKey(AutomationIds.ButtonIdentityCardCopy, Field.Key);
			SemanticProperties.SetDescription(Button, ServiceRef.Localizer[nameof(AppResources.IdCopyField), Field.Label]);

			return Button;
		}

		/// <summary>
		/// Copies a value, and says so.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <returns>A task that completes when the value is copied.</returns>
		private static async Task CopyAsync(string Value)
		{
			try
			{
				await Clipboard.Default.SetTextAsync(Value);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactCopied)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Gets if a detail has a copy button: the ID's number, the chat address and the phone's ID, which people paste
		/// elsewhere.
		/// </summary>
		/// <param name="Key">The detail's schema key.</param>
		/// <returns>If the detail can be copied.</returns>
		private static bool IsCopied(string Key)
		{
			return Key is Constants.CustomXmppProperties.Neuro_Id or
				Constants.XmppProperties.Jid or
				Constants.XmppProperties.DeviceId;
		}
	}
}
