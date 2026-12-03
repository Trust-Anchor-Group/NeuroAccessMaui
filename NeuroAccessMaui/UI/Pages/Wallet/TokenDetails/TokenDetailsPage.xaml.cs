using System.ComponentModel;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Wallet.TokenDetails
{
	/// <summary>
	/// A page that allows the user to view information about a token.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class TokenDetailsPage
	{
		/// <summary>
		/// The tallest the token's picture is shown on the page. A taller picture is narrowed to keep its shape.
		/// </summary>
		private const double maxPictureHeight = 480;

		/// <summary>
		/// The height the picture's card holds while the certificate is drawn.
		/// </summary>
		private const double loadingPictureHeight = 200;

		/// <summary>
		/// The card's padding on each side of the picture.
		/// </summary>
		private const double pictureCardPadding = 12;

		/// <summary>
		/// Creates a new instance of the <see cref="TokenDetailsPage"/> class.
		/// </summary>
		public TokenDetailsPage()
		{
			TokenDetailsViewModel ViewModel = new(ServiceRef.NavigationService.PopLatestArgs<TokenDetailsNavigationArgs>());
			this.ContentPageModel = ViewModel;
			this.InitializeComponent();

			ViewModel.PropertyChanged += this.ViewModel_PropertyChanged;
			this.PictureCard.SizeChanged += (Sender, Args) => this.SizePicture();

			foreach (IView Child in this.QuickActions.Children)
			{
				if (Child is VisualElement ActionView)
					ActionView.PropertyChanged += this.Action_PropertyChanged;
			}

			this.PlaceActions();
		}

		/// <summary>
		/// Sizes the picture again when it, or its shape, changes.
		/// </summary>
		private void ViewModel_PropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName is nameof(TokenDetailsViewModel.PictureAspectRatio) or nameof(TokenDetailsViewModel.ShowsPictureCard))
				this.SizePicture();
		}

		/// <summary>
		/// Sizes the token's picture to the card's width, keeping its shape, up to <see cref="maxPictureHeight"/>, so the
		/// round button sits on the picture's corner. Until the picture's shape is known, the card holds a place of
		/// <see cref="loadingPictureHeight"/>.
		/// </summary>
		private void SizePicture()
		{
			if (this.BindingContext is not TokenDetailsViewModel ViewModel)
				return;

			double Available = this.PictureCard.Width - (2 * pictureCardPadding);
			double Ratio = ViewModel.PictureAspectRatio;

			if (Available <= 0 || Ratio <= 0)
			{
				this.PictureFrame.WidthRequest = -1;
				this.PictureFrame.HeightRequest = loadingPictureHeight;
				return;
			}

			double Height = Math.Min(Available * Ratio, maxPictureHeight);

			this.PictureFrame.WidthRequest = Height / Ratio;
			this.PictureFrame.HeightRequest = Height;
		}

		/// <summary>
		/// Places the quick actions again when one is shown or hidden, so the ones that show share the row.
		/// </summary>
		private void Action_PropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName == VisualElement.IsVisibleProperty.PropertyName)
				this.PlaceActions();
		}

		/// <summary>
		/// Places the quick actions that show side by side, in columns of the same width. Each action is measured at its
		/// column's width, so its text wraps and the row grows with it.
		/// </summary>
		private void PlaceActions()
		{
			this.QuickActions.ColumnDefinitions.Clear();
			int Column = 0;

			foreach (IView Child in this.QuickActions.Children)
			{
				if (Child is not VisualElement ActionView)
					continue;

				if (!ActionView.IsVisible)
				{
					Grid.SetColumn(ActionView, 0);
					continue;
				}

				this.QuickActions.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
				Grid.SetColumn(ActionView, Column++);
			}

			if (Column == 0)
				this.QuickActions.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
		}
	}
}
