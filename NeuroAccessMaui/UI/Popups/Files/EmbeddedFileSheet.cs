using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Popups.Files
{
	/// <summary>
	/// A sheet that shows a picture carried in a contract or a token, such as the photo a signer's ID added to a contract:
	/// what it is, where it comes from, the picture as large as fits, and Close.
	/// </summary>
	public sealed class EmbeddedFileSheet : BottomSheetPopup
	{
		/// <summary>
		/// The tallest the picture is drawn.
		/// </summary>
		private const double maxPictureHeight = 360;

		/// <summary>
		/// The room the sheet keeps on each side of its content.
		/// </summary>
		private const double sidePadding = 16;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="File">The picture's file, which is an image.</param>
		/// <param name="Title">What the picture is, such as "Seller's photo of face".</param>
		/// <param name="Subtitle">Where it comes from, or null for no line under the title.</param>
		private EmbeddedFileSheet(EmbeddedFile File, string Title, string? Subtitle)
		{
			this.AutomationId = AutomationIds.PopupSharedFile;

			Label TitleLabel = CreateText(Title, "FontSizeXl", false);
			TitleLabel.FontFamily = "SpaceGroteskBold";
			SemanticProperties.SetHeadingLevel(TitleLabel, SemanticHeadingLevel.Level1);

			VerticalStackLayout Texts = new()
			{
				Spacing = 2,
				Padding = new Thickness(4, 0),
				Children = { TitleLabel }
			};

			if (!string.IsNullOrEmpty(Subtitle))
				Texts.Add(CreateText(Subtitle, "FontSizeSm", true));

			this.Add(Texts);

			// The frame takes the picture's own shape, so its rounded corners are the picture's.
			(double Width, double Height) = FitPicture(File.Width, File.Height);

			Microsoft.Maui.Controls.Image Picture = new()
			{
				Source = File.Image,
				Aspect = Aspect.AspectFill
			};
			SemanticProperties.SetDescription(Picture, Title);

			Border Frame = new()
			{
				WidthRequest = Width,
				HeightRequest = Height,
				HorizontalOptions = LayoutOptions.Center,
				StrokeThickness = 0,
				StrokeShape = KitShapes.Rounded("LargeCornerRadius"),
				Content = Picture
			};
			Frame.SetDynamicResource(VisualElement.BackgroundColorProperty, TintKeys.Background(Tint.Blue));
			this.Add(Frame);

			// Close is the sheet's only action, so it fills the width.
			TextButton CloseButton = CreateButton(ServiceRef.Localizer[nameof(AppResources.Close)], "SecondTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			CloseButton.AutomationId = AutomationIds.ButtonSharedFileClose;
			this.Add(CloseButton);
		}

		/// <summary>
		/// Shows a picture in the sheet.
		/// </summary>
		/// <param name="File">The picture's file, which is an image.</param>
		/// <param name="Title">What the picture is.</param>
		/// <param name="Subtitle">Where it comes from, or null for no line under the title.</param>
		/// <returns>A task that completes when the sheet has been shown.</returns>
		public static async Task ShowAsync(EmbeddedFile File, string Title, string? Subtitle)
		{
			try
			{
				await ShowSheetAsync(new EmbeddedFileSheet(File, Title, Subtitle));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Works out how large the picture is drawn: as large as fits the sheet's width and <see cref="maxPictureHeight"/>,
		/// and at most half the screen's height, in its own shape.
		/// </summary>
		/// <param name="PictureWidth">The picture's width, in pixels.</param>
		/// <param name="PictureHeight">The picture's height, in pixels.</param>
		/// <returns>The width and height to draw it at.</returns>
		private static (double Width, double Height) FitPicture(int PictureWidth, int PictureHeight)
		{
			DisplayInfo Display = DeviceDisplay.Current.MainDisplayInfo;
			double Density = Display.Density > 0 ? Display.Density : 1;
			double MaxWidth = Math.Max(1, Display.Width / Density - 2 * sidePadding);
			double MaxHeight = Math.Max(1, Math.Min(maxPictureHeight, Display.Height / Density / 2));

			if (PictureWidth <= 0 || PictureHeight <= 0)
				return (MaxWidth, MaxHeight);

			double Scale = Math.Min(MaxWidth / PictureWidth, MaxHeight / PictureHeight);
			return (PictureWidth * Scale, PictureHeight * Scale);
		}
	}
}
