using Mapsui;
using Mapsui.Extensions;
using Mapsui.Layers;
using Mapsui.Manipulations;
using Mapsui.Nts;
using Mapsui.Projections;
using Mapsui.Styles;
using Mapsui.UI.Maui;
using NetTopologySuite.Geometries;
using NeuroAccessMaui.UI.Controls.Geo;
using Waher.Runtime.Geo;
using Map = Mapsui.Map;
using MauiColor = Microsoft.Maui.Graphics.Color;
using Polygon = NetTopologySuite.Geometries.Polygon;

namespace NeuroAccessMaui.UI.Controls
{
	/// <summary>
	/// An OpenStreetMap that shows a place with a pin, and the area the contract allows as a dashed outline, with
	/// OpenStreetMap's credit in its bottom right corner. By default it can't be moved or zoomed, and taps go to the view
	/// around it. With <see cref="IsInteractive"/> on, it can be dragged, pinched and double-tapped, and the pin stays on
	/// the place as the map moves.
	/// </summary>
	public class GeoMapPreview : ContentView, IDisposable
	{
		/// <summary>
		/// How far in the map is zoomed on a place, in metres per pixel.
		/// </summary>
		private const double placeResolution = 10;

		/// <summary>
		/// How long <see cref="Recenter"/> takes to move the map back, in milliseconds.
		/// </summary>
		private const long recenterDuration = 300;

		/// <summary>
		/// If the map can be moved and zoomed. Off by default.
		/// </summary>
		public static readonly BindableProperty IsInteractiveProperty =
			BindableProperty.Create(nameof(IsInteractive), typeof(bool), typeof(GeoMapPreview), false,
				propertyChanged: (Bindable, OldValue, NewValue) => ((GeoMapPreview)Bindable).UpdateInteraction());

		/// <summary>
		/// The place to show, or null.
		/// </summary>
		public static readonly BindableProperty PositionProperty =
			BindableProperty.Create(nameof(Position), typeof(GeoPosition), typeof(GeoMapPreview), null,
				propertyChanged: (Bindable, OldValue, NewValue) => ((GeoMapPreview)Bindable).UpdateMap());

		/// <summary>
		/// One corner of the allowed area, or null.
		/// </summary>
		public static readonly BindableProperty AreaMinProperty =
			BindableProperty.Create(nameof(AreaMin), typeof(GeoPosition), typeof(GeoMapPreview), null,
				propertyChanged: (Bindable, OldValue, NewValue) => ((GeoMapPreview)Bindable).UpdateMap());

		/// <summary>
		/// The opposite corner of the allowed area, or null.
		/// </summary>
		public static readonly BindableProperty AreaMaxProperty =
			BindableProperty.Create(nameof(AreaMax), typeof(GeoPosition), typeof(GeoMapPreview), null,
				propertyChanged: (Bindable, OldValue, NewValue) => ((GeoMapPreview)Bindable).UpdateMap());

		/// <summary>
		/// The size of the pin.
		/// </summary>
		public static readonly BindableProperty PinSizeProperty =
			BindableProperty.Create(nameof(PinSize), typeof(double), typeof(GeoMapPreview), 34.0,
				propertyChanged: (Bindable, OldValue, NewValue) => ((GeoMapPreview)Bindable).UpdatePinSize());

		private readonly MapControl mapControl;
		private readonly Map map;
		private readonly MemoryLayer areaLayer;
		private readonly SvgView pin;
		private bool isDisposed;

		/// <summary>
		/// Creates the map preview.
		/// </summary>
		public GeoMapPreview()
		{
			this.map = new Map();
			this.map.Layers.Add(MapTiles.CreateLayer());
			this.map.Navigator.RotationLock = true;
			this.map.Navigator.PanLock = true;
			this.map.Navigator.ZoomLock = true;
			this.map.Navigator.ViewportChanged += this.OnViewportChanged;
			this.map.Tapped += this.OnMapTapped;

			this.areaLayer = new MemoryLayer { Name = "Area", Style = null };
			this.map.Layers.Add(this.areaLayer);

			this.mapControl = new MapControl
			{
				Map = this.map,
				InputTransparent = true
			};
			this.mapControl.SizeChanged += (Sender, Args) => this.UpdateMap();
#if ANDROID
			this.mapControl.MapPointerPressed += this.OnMapPointerPressed;
#endif

			// The pin's tip is on the place, which is at the middle of the map until the map is moved.
			this.pin = new SvgView
			{
				Source = "kyc_location.svg",
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
				InputTransparent = true
			};
			this.pin.SetDynamicResource(SvgView.TintColorProperty, "ButtonAccessPrimarybgWL");
			this.UpdatePinSize();

			this.InputTransparent = true;
			this.Content = new Grid { Children = { this.mapControl, this.pin, new MapCredit() } };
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
		/// <param name="Disposing">If called from <see cref="Dispose()"/>.</param>
		protected virtual void Dispose(bool Disposing)
		{
			if (this.isDisposed)
				return;

			if (Disposing)
			{
				this.map.Navigator.ViewportChanged -= this.OnViewportChanged;
				this.map.Tapped -= this.OnMapTapped;
#if ANDROID
				this.mapControl.MapPointerPressed -= this.OnMapPointerPressed;
#endif
				this.mapControl.Dispose();
				this.areaLayer.Dispose();
				this.pin.Dispose();
			}

			this.isDisposed = true;
		}

		/// <summary>
		/// If the map can be moved with a finger, zoomed with two fingers and zoomed in with a double tap. Off by default, so a
		/// small preview passes its taps to the view around it.
		/// </summary>
		public bool IsInteractive
		{
			get => (bool)this.GetValue(IsInteractiveProperty);
			set => this.SetValue(IsInteractiveProperty, value);
		}

		/// <summary>
		/// The place to show, or null.
		/// </summary>
		public GeoPosition? Position
		{
			get => (GeoPosition?)this.GetValue(PositionProperty);
			set => this.SetValue(PositionProperty, value);
		}

		/// <summary>
		/// One corner of the allowed area, or null.
		/// </summary>
		public GeoPosition? AreaMin
		{
			get => (GeoPosition?)this.GetValue(AreaMinProperty);
			set => this.SetValue(AreaMinProperty, value);
		}

		/// <summary>
		/// The opposite corner of the allowed area, or null.
		/// </summary>
		public GeoPosition? AreaMax
		{
			get => (GeoPosition?)this.GetValue(AreaMaxProperty);
			set => this.SetValue(AreaMaxProperty, value);
		}

		/// <summary>
		/// The size of the pin.
		/// </summary>
		public double PinSize
		{
			get => (double)this.GetValue(PinSizeProperty);
			set => this.SetValue(PinSizeProperty, value);
		}

		/// <summary>
		/// Moves the map back to the place, or to the area while there is no place, at the zoom it opened with.
		/// </summary>
		public void Recenter()
		{
			this.UpdateMap(recenterDuration);
		}

		/// <summary>
		/// Lets the map be moved and zoomed, and take its own taps, only while it is interactive.
		/// </summary>
		private void UpdateInteraction()
		{
			bool Interactive = this.IsInteractive;

			this.map.Navigator.PanLock = !Interactive;
			this.map.Navigator.ZoomLock = !Interactive;
			this.mapControl.InputTransparent = !Interactive;
			this.InputTransparent = !Interactive;
		}

		/// <summary>
		/// Zooms in on the spot a double tap lands on, while the map is interactive.
		/// </summary>
		/// <param name="Sender">The map.</param>
		/// <param name="Args">Where the tap landed and what kind of tap it was.</param>
		private void OnMapTapped(object? Sender, MapEventArgs Args)
		{
			if (!this.IsInteractive || Args.GestureType != GestureType.DoubleTap)
				return;

			this.map.Navigator.ZoomIn(Args.ScreenPosition, recenterDuration);
			Args.Handled = true;
		}

#if ANDROID
		/// <summary>
		/// Keeps a scrolling view around an interactive map, such as a sheet's, from taking over a drag or a pinch that starts
		/// on the map, until the fingers are lifted.
		/// </summary>
		/// <remarks>
		/// On Android a scroll view takes over a drag that moves up or down from the views inside it, even when it has nothing
		/// to scroll, so the map would only move sideways and a pinch would stop as soon as the fingers drift up or down.
		/// </remarks>
		/// <param name="Sender">The map control.</param>
		/// <param name="Args">Not used.</param>
		private void OnMapPointerPressed(object? Sender, MapEventArgs Args)
		{
			if (this.IsInteractive && this.mapControl.Handler?.PlatformView is Android.Views.View NativeView)
				NativeView.Parent?.RequestDisallowInterceptTouchEvent(true);
		}
#endif

		/// <summary>
		/// Keeps the pin on the place as the map moves.
		/// </summary>
		/// <param name="Sender">The map's navigator.</param>
		/// <param name="Args">Not used.</param>
		private void OnViewportChanged(object? Sender, ViewportChangedEventArgs Args)
		{
			if (MainThread.IsMainThread)
				this.PlacePin();
			else
				MainThread.BeginInvokeOnMainThread(this.PlacePin);
		}

		/// <summary>
		/// Sizes the pin and puts its tip on the place.
		/// </summary>
		private void UpdatePinSize()
		{
			this.pin.WidthRequest = this.PinSize;
			this.pin.HeightRequest = this.PinSize;
			this.PlacePin();
		}

		/// <summary>
		/// Puts the pin's tip on the place, where the map shows it now, or at the middle of the map before the map has a
		/// size. The pin is laid out centred, so it is moved by how far the place is from the middle.
		/// </summary>
		private void PlacePin()
		{
			if (this.isDisposed)
				return;

			double OffsetX = 0;
			double OffsetY = 0;
			Viewport Current = this.map.Navigator.Viewport;

			if (this.Position is GeoPosition Place && Current.Width > 0 && Current.Height > 0)
			{
				ScreenPosition OnScreen = Current.WorldToScreen(ToMapPoint(Place));
				OffsetX = OnScreen.X - Current.Width / 2;
				OffsetY = OnScreen.Y - Current.Height / 2;
			}

			this.pin.TranslationX = OffsetX;
			this.pin.TranslationY = OffsetY - this.PinSize / 2;
		}

		/// <summary>
		/// Draws the allowed area and moves the map to the place, or to the area while there is no place.
		/// </summary>
		/// <param name="Duration">How long the move takes, in milliseconds, or 0 to jump there.</param>
		private void UpdateMap(long Duration = 0)
		{
			MRect? Area = GetArea(this.AreaMin, this.AreaMax);
			this.areaLayer.Features = Area is null ? [] : [CreateAreaFeature(Area)];
			this.areaLayer.DataHasChanged();

			this.pin.IsVisible = this.Position is not null;

			if (this.mapControl.Width <= 0 || this.mapControl.Height <= 0)
				return;

			if (this.Position is GeoPosition Place)
				this.map.Navigator.CenterOnAndZoomTo(ToMapPoint(Place), placeResolution, Duration);
			else if (Area is not null)
				this.map.Navigator.ZoomToBox(Area.Grow(Area.Width * 0.1, Area.Height * 0.1), MBoxFit.Fit, Duration);

			this.PlacePin();
		}

		/// <summary>
		/// Creates a map layer with the dashed outline of the allowed area.
		/// </summary>
		/// <param name="AreaMin">One corner of the area, or null.</param>
		/// <param name="AreaMax">The opposite corner of the area, or null.</param>
		/// <returns>The layer, or null when there is no area.</returns>
		public static MemoryLayer? CreateAreaLayer(GeoPosition? AreaMin, GeoPosition? AreaMax)
		{
			if (GetArea(AreaMin, AreaMax) is not MRect Area)
				return null;

			return new MemoryLayer
			{
				Name = "Area",
				Style = null,
				Features = [CreateAreaFeature(Area)]
			};
		}

		/// <summary>
		/// Gets the allowed area in map coordinates.
		/// </summary>
		/// <param name="AreaMin">One corner of the area, or null.</param>
		/// <param name="AreaMax">The opposite corner of the area, or null.</param>
		/// <returns>The area, or null when the place isn't limited.</returns>
		public static MRect? GetArea(GeoPosition? AreaMin, GeoPosition? AreaMax)
		{
			if (AreaMin is not GeoPosition Min || AreaMax is not GeoPosition Max)
				return null;

			MPoint A = ToMapPoint(Min);
			MPoint B = ToMapPoint(Max);

			return new MRect(Math.Min(A.X, B.X), Math.Min(A.Y, B.Y), Math.Max(A.X, B.X), Math.Max(A.Y, B.Y));
		}

		/// <summary>
		/// Converts a place to a point on the map.
		/// </summary>
		/// <param name="Place">The place.</param>
		/// <returns>The point on the map.</returns>
		private static MPoint ToMapPoint(GeoPosition Place)
		{
			return SphericalMercator.FromLonLat(Place.Longitude, Place.Latitude).ToMPoint();
		}

		/// <summary>
		/// Creates the dashed outline of the allowed area.
		/// </summary>
		/// <param name="Area">The area in map coordinates.</param>
		/// <returns>The outline.</returns>
		private static GeometryFeature CreateAreaFeature(MRect Area)
		{
			Coordinate[] Corners =
			[
				new(Area.MinX, Area.MinY),
				new(Area.MaxX, Area.MinY),
				new(Area.MaxX, Area.MaxY),
				new(Area.MinX, Area.MaxY),
				new(Area.MinX, Area.MinY)
			];

			MauiColor Accent = GetColor("ButtonAccessPrimarybgWL", Microsoft.Maui.Graphics.Colors.Teal);
			GeometryFeature Feature = new(new Polygon(new LinearRing(Corners)));

			Feature.Styles.Add(new VectorStyle
			{
				Fill = new Mapsui.Styles.Brush(Mapsui.Styles.Color.FromArgb(28, ToByte(Accent.Red), ToByte(Accent.Green), ToByte(Accent.Blue))),
				Outline = new Pen(Mapsui.Styles.Color.FromArgb(255, ToByte(Accent.Red), ToByte(Accent.Green), ToByte(Accent.Blue)), 2)
				{
					PenStyle = PenStyle.Dash
				}
			});

			return Feature;
		}

		/// <summary>
		/// Gets a colour from the app's resources.
		/// </summary>
		/// <param name="Key">The resource key.</param>
		/// <param name="Fallback">The colour to use when the resource is missing.</param>
		/// <returns>The colour.</returns>
		private static MauiColor GetColor(string Key, MauiColor Fallback)
		{
			if (Application.Current?.Resources.TryGetValue(Key, out object? Value) == true && Value is MauiColor Color)
				return Color;

			return Fallback;
		}

		/// <summary>
		/// Converts a colour channel from 0–1 to 0–255.
		/// </summary>
		/// <param name="Channel">The channel, from 0 to 1.</param>
		/// <returns>The channel, from 0 to 255.</returns>
		private static int ToByte(float Channel)
		{
			return (int)Math.Round(Math.Clamp(Channel, 0, 1) * 255);
		}
	}
}
