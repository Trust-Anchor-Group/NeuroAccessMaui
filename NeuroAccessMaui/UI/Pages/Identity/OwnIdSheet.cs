using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Petitions;
using NeuroAccessMaui.UI.Popups;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// A sheet about the user's own ID: one that shares or sends it, one that asks someone for theirs, which carries the
	/// user's ID too, or the one that lists what the other person gets. The first ones say in a line that the whole ID goes,
	/// and offer "See what you share", which opens the list on a sheet of its own, so their actions show without scrolling.
	/// </summary>
	public abstract class OwnIdSheet : BottomSheetPopup
	{
		/// <summary>
		/// The link "See what you share", which opens the list of what the user's ID holds on a sheet of its own.
		/// </summary>
		/// <param name="Identity">The user's ID.</param>
		/// <returns>The link, or null when the ID holds nothing to list, or there is no ID.</returns>
		/// <remarks>The caller gives it its automation id.</remarks>
		protected static TextButton? CreateSeeWhatYouShare(LegalIdentity? Identity)
		{
			if (IdDetail.SharedBy(Identity).Count == 0)
				return null;

			TextButton Link = CreateButton(ServiceRef.Localizer[nameof(AppResources.IdSeeWhatYouShare)], "TransparentTextButton",
				new AsyncRelayCommand(() => OwnIdDetailsSheet.ShowAsync(Identity)));
			Link.HorizontalOptions = LayoutOptions.Start;
			Link.MinimumHeightRequest = 48;
			Link.MinimumWidthRequest = 48;

			return Link;
		}

		/// <summary>
		/// A card that lists what the other person gets, each with a check mark.
		/// </summary>
		/// <param name="Details">What the ID holds.</param>
		/// <returns>The card. The caller gives it its automation id.</returns>
		protected static Border CreateSharedDetails(IReadOnlyList<IdDetail> Details)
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
