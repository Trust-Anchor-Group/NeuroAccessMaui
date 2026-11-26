using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;
using Waher.Runtime.Geo;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// A sheet that shows a place of a contract on a map: the detail's label as the title, the coordinates under it, an
	/// OpenStreetMap map with a pin on the place, and buttons that copy and share the coordinates. A tap on a place in the
	/// contract's text, in the sentences under a field, or in a list of the contract's values opens it.
	/// </summary>
	/// <remarks>
	/// The map is the app's <see cref="GeoMapPreview"/>, which can't be moved, zoomed or used to pick a place. It is released
	/// as soon as the sheet has closed.
	/// </remarks>
	public sealed class ContractGeoSheet : BottomSheetPopup, IDisposable
	{
		/// <summary>
		/// The height of the map.
		/// </summary>
		private const double mapHeight = 300;

		/// <summary>
		/// The map, released when the sheet closes.
		/// </summary>
		private readonly GeoMapPreview map;

		/// <summary>
		/// What the place is, such as "Pick-up place".
		/// </summary>
		private readonly string label;

		/// <summary>
		/// The coordinates, as the sheet shows, copies and shares them.
		/// </summary>
		private readonly string coordinates;

		/// <summary>
		/// The link to the place on OpenStreetMap, which a share carries.
		/// </summary>
		private readonly string link;

		/// <summary>
		/// If the map has been released.
		/// </summary>
		private bool disposed;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Label">What the place is.</param>
		/// <param name="Latitude">Degrees north, or south when negative.</param>
		/// <param name="Longitude">Degrees east, or west when negative.</param>
		/// <param name="AreaMin">One corner of the area the contract allows the place in, or null.</param>
		/// <param name="AreaMax">The opposite corner of that area, or null.</param>
		private ContractGeoSheet(string Label, double Latitude, double Longitude, GeoPosition? AreaMin, GeoPosition? AreaMax)
		{
			this.label = Label;
			this.coordinates = ContractGeoText.FormatCoordinates(Latitude, Longitude);
			this.link = ContractGeoText.OpenStreetMapLink(Latitude, Longitude);
			this.AutomationId = AutomationIds.PopupContractsGeo;

			this.map = new GeoMapPreview
			{
				Position = new GeoPosition(Latitude, Longitude),
				AreaMin = AreaMin,
				AreaMax = AreaMax
			};

			this.Add(this.CreateHeader(Label, this.coordinates));
			this.Add(this.CreateMap());
			this.Add(this.CreateButtons());
		}

		/// <summary>
		/// Shows a place on the map.
		/// </summary>
		/// <param name="Label">What the place is, the sheet's title.</param>
		/// <param name="Position">The place.</param>
		/// <param name="AreaMin">One corner of the area the contract allows the place in, or null.</param>
		/// <param name="AreaMax">The opposite corner of that area, or null.</param>
		/// <returns>A task that completes when the sheet has been shown.</returns>
		public static async Task ShowAsync(string Label, GeoPosition Position, GeoPosition? AreaMin = null,
			GeoPosition? AreaMax = null)
		{
			try
			{
				await ShowSheetAsync(new ContractGeoSheet(Label, Position.Latitude, Position.Longitude, AreaMin, AreaMax));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shows the place a mark in a contract's text stands for. The mark of a place carries its coordinates as the line
		/// under the sheet's title. A mark whose coordinates can't be read opens the sheet about the detail instead.
		/// </summary>
		/// <param name="Mark">The mark of the place.</param>
		/// <returns>A task that completes when the sheet has been shown.</returns>
		public static async Task ShowAsync(ContractDetailMark Mark)
		{
			if (!ContractGeoText.TryParseCoordinates(Mark.SheetState, out double Latitude, out double Longitude))
			{
				await ContractDetailSheet.ShowAsync(Mark);
				return;
			}

			try
			{
				await ShowSheetAsync(new ContractGeoSheet(Mark.SheetTitle, Latitude, Longitude, null, null));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <inheritdoc/>
		public override Task OnDisposeAsync()
		{
			this.Dispose();
			return base.OnDisposeAsync();
		}

		/// <summary>
		/// Releases the map.
		/// </summary>
		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// Releases the map.
		/// </summary>
		/// <param name="Disposing">If managed resources are released.</param>
		private void Dispose(bool Disposing)
		{
			if (this.disposed)
				return;

			if (Disposing)
				this.map.Dispose();

			this.disposed = true;
		}

		/// <summary>
		/// Makes the map, about 300 high with rounded corners, with OpenStreetMap's credit in its corner. Screen readers say
		/// which place it shows.
		/// </summary>
		/// <returns>The map.</returns>
		private Border CreateMap()
		{
			Label Credit = new()
			{
				Text = ServiceRef.Localizer[nameof(AppResources.ThingMapAttribution)],
				FontFamily = "HaasGroteskRegular",
				Margin = new Thickness(8, 4),
				Padding = new Thickness(4, 0),
				HorizontalOptions = LayoutOptions.End,
				VerticalOptions = LayoutOptions.End
			};
			Credit.SetDynamicResource(Label.FontSizeProperty, "FontSize2xs");
			Credit.SetDynamicResource(Label.TextColorProperty, "ContentSecondaryWL");
			Credit.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceElevation1WL");

			Border MapFrame = new()
			{
				HeightRequest = mapHeight,
				StrokeThickness = 0,
				StrokeShape = KitShapes.Rounded("LargeCornerRadius"),
				Padding = new Thickness(0),
				Content = new Grid
				{
					Children = { this.map, Credit }
				}
			};
			MapFrame.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceBackgroundWL");
			MapFrame.AutomationId = AutomationIds.ControlContractsGeoMap;
			SemanticProperties.SetDescription(MapFrame,
				ServiceRef.Localizer[nameof(AppResources.ContractGeoMapDescription), this.coordinates]);

			return MapFrame;
		}

		/// <summary>
		/// Makes Copy and Share, side by side, each half the width.
		/// </summary>
		/// <returns>The buttons.</returns>
		private Grid CreateButtons()
		{
			TextButton CopyButton = CreateButton(ServiceRef.Localizer[nameof(AppResources.MarkdownCopy)], "SecondTextButton",
				new AsyncRelayCommand(this.CopyAsync));
			CopyButton.HorizontalOptions = LayoutOptions.Fill;
			CopyButton.AutomationId = AutomationIds.ButtonContractsGeoCopy;

			TextButton ShareButton = CreateButton(ServiceRef.Localizer[nameof(AppResources.Share)], "SecondTextButton",
				new AsyncRelayCommand(this.ShareAsync));
			ShareButton.HorizontalOptions = LayoutOptions.Fill;
			ShareButton.AutomationId = AutomationIds.ButtonContractsGeoShare;

			Grid Buttons = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Star)
				}
			};
			Buttons.SetDynamicResource(Grid.ColumnSpacingProperty, "SmallSpacing");
			Buttons.Add(CopyButton, 0, 0);
			Buttons.Add(ShareButton, 1, 0);

			return Buttons;
		}

		/// <summary>
		/// Copies the coordinates, and says so.
		/// </summary>
		/// <returns>A task that completes when the coordinates are copied.</returns>
		private async Task CopyAsync()
		{
			try
			{
				await Clipboard.Default.SetTextAsync(this.coordinates);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.MarkdownCopied)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shares what the place is, its coordinates and its link on OpenStreetMap through the phone's share menu.
		/// </summary>
		/// <returns>A task that completes when the share menu has closed.</returns>
		private async Task ShareAsync()
		{
			try
			{
				await Share.Default.RequestAsync(new ShareTextRequest
				{
					Title = this.label,
					Subject = this.label,
					Text = ServiceRef.Localizer[nameof(AppResources.ContractDetailTitleValue), this.label, this.coordinates],
					Uri = this.link
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}
	}
}
