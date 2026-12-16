using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Controls.Toasts
{
	/// <summary>
	/// A short note that something was done or copied, such as "Link copied": a dark pill with a check and the words, and no
	/// buttons. It grows with the text size.
	/// </summary>
	public sealed class DoneToastView : ContentView
	{
		/// <summary>
		/// Creates the note.
		/// </summary>
		/// <param name="Message">What was done. Plain text.</param>
		public DoneToastView(string Message)
		{
			Microsoft.Maui.Controls.Shapes.Path Icon = new()
			{
				VerticalOptions = LayoutOptions.Center,
				Data = KitIcons.Check
			};
			Icon.SetDynamicResource(StyleProperty, "KitLineIcon");
			Icon.SetDynamicResource(Shape.StrokeProperty, "SurfaceBackgroundWL");
			LineIcon.Apply(Icon, 20);
			AutomationProperties.SetIsInAccessibleTree(Icon, false);

			Label Text = new()
			{
				Text = Message,
				AutomationId = AutomationIds.LabelSharedToastDone,
				VerticalOptions = LayoutOptions.Center,
				FontFamily = "HaasGroteskRegular",
				LineBreakMode = LineBreakMode.WordWrap
			};
			Text.SetDynamicResource(Label.FontSizeProperty, "FontSizeMd");
			Text.SetDynamicResource(Label.TextColorProperty, "SurfaceBackgroundWL");

			Grid Row = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 12
			};
			Row.Add(Icon, 0, 0);
			Row.Add(Text, 1, 0);

			// The pill is the primary text colour, so it is dark in the light theme and light in the dark one, with the page's
			// own colour for the check and the words.
			Border Pill = new()
			{
				Padding = new Thickness(16, 8),
				MinimumHeightRequest = 52,
				StrokeThickness = 0,
				StrokeShape = KitShapes.Rounded("ButtonCornerRadius"),
				Content = Row
			};
			Pill.SetDynamicResource(VisualElement.BackgroundColorProperty, "ContentPrimaryWL");

			this.Content = Pill;
			SemanticProperties.SetDescription(this, Message);
		}
	}
}
