using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Controls.Markdown
{
	/// <summary>
	/// An image or a chart in a text. Until it is shown, a placeholder of the image's size holds its place, so the text
	/// does not jump. The image is loaded, or the chart drawn, off the UI thread when the view is first shown.
	/// </summary>
	internal sealed class MarkdownImageView : ContentView
	{
		/// <summary>
		/// The tallest an image is shown in the text, as in <see cref="ZoomableImage"/>.
		/// </summary>
		private const double maxHeight = 480;

		/// <summary>
		/// Height of a chart's placeholder, before its size is known.
		/// </summary>
		private const double chartHeight = 196;

		/// <summary>
		/// The least height of the frame that stands in for an image that could not be loaded.
		/// </summary>
		private const double failedHeight = 96;

		/// <summary>
		/// Size of the crossed-out picture in the frame that stands in for a picture that can't be shown.
		/// </summary>
		private const double unavailableIconSize = 28;

		/// <summary>
		/// The least height of the frame that stands in for a picture the app can't draw, such as a layout.
		/// </summary>
		public const double UnavailableHeight = 150;

		private readonly MdImage image;
		private readonly MarkdownMetrics metrics;
		private readonly string? subtitle;
		private readonly Border placeholder;
		private double aspectRatio;
		private bool loading;

		/// <summary>
		/// Creates the view of an image or a chart.
		/// </summary>
		/// <param name="Image">The image.</param>
		/// <param name="Metrics">Sizes and gaps.</param>
		/// <param name="Subtitle">The line under the title when the image is opened in the viewer. Null shows where the
		/// image is from, and an empty text shows no line.</param>
		public MarkdownImageView(MdImage Image, MarkdownMetrics Metrics, string? Subtitle = null)
		{
			this.image = Image;
			this.metrics = Metrics;
			this.subtitle = Subtitle;

			int? Width = Image.Source.Width;
			int? Height = Image.Source.Height;
			this.aspectRatio = Width > 0 && Height > 0 ? (double)Height.Value / Width.Value : 0;

			this.placeholder = new Border
			{
				StrokeThickness = Image.IsChart ? 1 : 0,
				StrokeShape = new RoundRectangle { CornerRadius = 12 },
				HeightRequest = Image.IsChart ? chartHeight : 160,
				Content = new ActivityIndicator
				{
					IsRunning = true,
					WidthRequest = 24,
					HeightRequest = 24,
					HorizontalOptions = LayoutOptions.Center,
					VerticalOptions = LayoutOptions.Center
				}
			};
			this.placeholder.SetDynamicResource(VisualElement.BackgroundColorProperty, Image.IsChart ? MarkdownColors.Card : MarkdownColors.Chip);
			this.placeholder.SetDynamicResource(Border.StrokeProperty, MarkdownColors.Line);
			((ActivityIndicator)this.placeholder.Content).SetDynamicResource(ActivityIndicator.ColorProperty, MarkdownColors.Muted);

			string? Description = Image.Description ?? Image.Caption;
			if (!string.IsNullOrEmpty(Description))
				SemanticProperties.SetDescription(this, Description);

			this.Content = this.placeholder;
			this.SizeChanged += this.OnSizeChanged;
			this.Loaded += this.OnLoaded;

			if (Image.Source.IsLoaded)
				this.OnLoaded(this, EventArgs.Empty);
		}

		private void OnSizeChanged(object? Sender, EventArgs e)
		{
			if (this.aspectRatio <= 0 || this.Width <= 0 || this.Content != this.placeholder)
				return;

			double Height = Math.Min(this.Width * this.aspectRatio, maxHeight);

			if (Math.Abs(this.placeholder.HeightRequest - Height) > 0.5)
				this.placeholder.HeightRequest = Height;
		}

		private async void OnLoaded(object? Sender, EventArgs e)
		{
			if (this.loading)
				return;

			this.loading = true;
			this.Loaded -= this.OnLoaded;

			try
			{
				MdImageData Data = await this.image.Source.LoadAsync();

				await MainThread.InvokeOnMainThreadAsync(() => this.ShowImage(Data));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await MainThread.InvokeOnMainThreadAsync(this.ShowError);
			}
		}

		private void ShowImage(MdImageData Data)
		{
			ZoomableImage Image = new(Data.ToImageSource(), Data.Width, Data.Height, this.image.Description ?? this.image.Caption,
				this.subtitle);
			AutomationProperties.SetIsInAccessibleTree(Image, false);

			if (string.IsNullOrEmpty(this.image.Caption))
			{
				this.Content = Image;
				return;
			}

			Label Caption = new()
			{
				Text = this.image.Caption,
				FontFamily = MarkdownFonts.Body,
				FontSize = this.metrics.SmallSize,
				LineBreakMode = LineBreakMode.WordWrap,
				HorizontalTextAlignment = Microsoft.Maui.TextAlignment.Center
			};
			Caption.SetDynamicResource(Label.TextColorProperty, MarkdownColors.Muted);

			this.Content = new VerticalStackLayout
			{
				Spacing = 6,
				Children = { Image, Caption }
			};
		}

		private void ShowError()
		{
			View Frame = CreateUnavailable(this.metrics, failedHeight);

			// The view already carries what the image shows, which screen readers may read instead of the frame, so it says
			// both.
			string? Description = this.image.Description ?? this.image.Caption;
			if (!string.IsNullOrEmpty(Description))
			{
				SemanticProperties.SetDescription(this, Description + ", " + ServiceRef.Localizer[nameof(AppResources.PictureCannotBeShown)]);
				AutomationProperties.SetIsInAccessibleTree(Frame, false);
			}

			this.Content = Frame;
		}

		/// <summary>
		/// Creates the frame that stands in for a picture that can't be shown: a dashed outline with a crossed-out picture
		/// and a line that says so. It grows with large text.
		/// </summary>
		/// <param name="Metrics">Sizes and gaps.</param>
		/// <param name="MinimumHeight">The least height of the frame.</param>
		/// <returns>The frame.</returns>
		public static View CreateUnavailable(MarkdownMetrics Metrics, double MinimumHeight)
		{
			string Text = ServiceRef.Localizer[nameof(AppResources.PictureCannotBeShown)];

			Microsoft.Maui.Controls.Shapes.Path Icon = new()
			{
				Data = KitIcons.ImageOff,
				Aspect = Stretch.Uniform,
				WidthRequest = unavailableIconSize,
				HeightRequest = unavailableIconSize,
				StrokeThickness = 1.8,
				StrokeLineCap = PenLineCap.Round,
				StrokeLineJoin = PenLineJoin.Round,
				HorizontalOptions = LayoutOptions.Center
			};
			Icon.SetDynamicResource(Shape.StrokeProperty, MarkdownColors.Muted);
			AutomationProperties.SetIsInAccessibleTree(Icon, false);

			Label Message = new()
			{
				Text = Text,
				FontFamily = MarkdownFonts.Body,
				FontSize = Metrics.SmallSize + 1,
				LineBreakMode = LineBreakMode.WordWrap,
				HorizontalTextAlignment = Microsoft.Maui.TextAlignment.Center
			};
			Message.SetDynamicResource(Label.TextColorProperty, MarkdownColors.Muted);
			AutomationProperties.SetIsInAccessibleTree(Message, false);

			Border Frame = new()
			{
				StrokeThickness = 1.5,
				StrokeDashArray = new DoubleCollection { 4, 3 },
				StrokeShape = new RoundRectangle { CornerRadius = 12 },
				MinimumHeightRequest = MinimumHeight,
				Padding = new Thickness(16, 12),
				Content = new VerticalStackLayout
				{
					Spacing = 8,
					VerticalOptions = LayoutOptions.Center,
					Children = { Icon, Message }
				}
			};
			Frame.SetDynamicResource(VisualElement.BackgroundColorProperty, MarkdownColors.Surface);
			Frame.SetDynamicResource(Border.StrokeProperty, MarkdownColors.Line);
			SemanticProperties.SetDescription(Frame, Text);

			return Frame;
		}
	}
}
