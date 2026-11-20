using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Petitions;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// A sheet that shares or sends the user's ID, and lists what the other person gets: everything the ID holds, as a request
	/// for the ID lists it.
	/// </summary>
	public abstract class OwnIdSheet : BottomSheetPopup
	{
		/// <summary>
		/// The heading above the list of what the other person gets.
		/// </summary>
		/// <returns>The label.</returns>
		protected static Label CreateWhatTheyGetHeading()
		{
			Label Heading = CreateText(ServiceRef.Localizer[nameof(AppResources.IdWhatTheyGet)], "FontSizeSm", true);
			Heading.FontFamily = "HaasGroteskMedium";
			Heading.Padding = new Thickness(4, 0);
			SemanticProperties.SetHeadingLevel(Heading, SemanticHeadingLevel.Level2);

			return Heading;
		}

		/// <summary>
		/// A card that lists what the other person gets, each with a check mark.
		/// </summary>
		/// <param name="Details">What the ID holds.</param>
		/// <returns>The card. The caller gives it its automation id.</returns>
		protected static Border CreateWhatTheyGet(IReadOnlyList<IdDetail> Details)
		{
			VerticalStackLayout Rows = new();

			foreach (IdDetail Detail in Details)
			{
				if (Detail.ShowsDivider)
				{
					BoxView Line = new();
					Line.SetDynamicResource(VisualElement.HeightRequestProperty, "ThinStrokeThickness");
					Line.SetDynamicResource(BoxView.ColorProperty, "SurfaceDividerWL");
					Rows.Add(Line);
				}

				Rows.Add(CreateDetail(Detail));
			}

			Border Card = new()
			{
				StrokeShape = KitShapes.Rounded("CardCornerRadius"),
				Padding = new Thickness(16, 0),
				Content = Rows
			};
			Card.SetDynamicResource(Border.StrokeThicknessProperty, "ThinStrokeThickness");
			Card.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Card.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceBackgroundWL");

			return Card;
		}

		/// <summary>
		/// A line of the list: what the ID holds, and its value when the list shows it.
		/// </summary>
		/// <param name="Detail">The detail.</param>
		/// <returns>The line.</returns>
		private static Grid CreateDetail(IdDetail Detail)
		{
			Microsoft.Maui.Controls.Shapes.Path Check = new()
			{
				VerticalOptions = LayoutOptions.Center,
				Data = KitIcons.Check
			};
			Check.SetDynamicResource(VisualElement.StyleProperty, "KitLineIcon");
			Check.SetDynamicResource(Shape.StrokeProperty, "ContentAccessWL");
			LineIcon.Apply(Check, 18);
			AutomationProperties.SetIsInAccessibleTree(Check, false);

			VerticalStackLayout Texts = new()
			{
				VerticalOptions = LayoutOptions.Center,
				Spacing = 4
			};
			Texts.Add(CreateText(Detail.Title, "FontSizeMd", false));

			if (Detail.HasValue && Detail.Value is not null)
				Texts.Add(CreateText(Detail.Value, "FontSizeSm", true));

			Grid Line = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				Padding = new Thickness(0, 12),
				ColumnSpacing = 12,
				MinimumHeightRequest = 48
			};
			Line.Add(Check, 0, 0);
			Line.Add(Texts, 1, 0);

			return Line;
		}
	}
}
