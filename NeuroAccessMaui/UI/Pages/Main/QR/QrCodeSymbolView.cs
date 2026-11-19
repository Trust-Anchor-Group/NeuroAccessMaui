using NeuroAccessMaui.Services.UI.QR;

namespace NeuroAccessMaui.UI.Pages.Main.QR
{
	/// <summary>
	/// Shows the symbol of a kind of code, as the app's QR codes draw it, through <see cref="QrCodeSymbols"/>. Its colour follows
	/// light and dark mode, also when the mode changes while it is shown. It is decorative and hidden from screen readers.
	/// </summary>
	public class QrCodeSymbolView : ContentView
	{
		/// <summary>
		/// Identifies the <see cref="Kind"/> bindable property.
		/// </summary>
		public static readonly BindableProperty KindProperty = BindableProperty.Create(
			nameof(Kind),
			typeof(ScanCodeKind),
			typeof(QrCodeSymbolView),
			ScanCodeKind.Other,
			propertyChanged: OnSymbolChanged);

		/// <summary>
		/// Identifies the <see cref="SymbolSize"/> bindable property.
		/// </summary>
		public static readonly BindableProperty SymbolSizeProperty = BindableProperty.Create(
			nameof(SymbolSize),
			typeof(double),
			typeof(QrCodeSymbolView),
			36.0,
			propertyChanged: OnSymbolChanged);

		private bool? drawnForDarkMode;

		/// <summary>
		/// Creates the view.
		/// </summary>
		public QrCodeSymbolView()
		{
			this.VerticalOptions = LayoutOptions.Center;
			AutomationProperties.SetIsInAccessibleTree(this, false);
			this.Loaded += this.OnLoaded;
			this.Unloaded += this.OnUnloaded;
		}

		/// <summary>
		/// The kind of code whose symbol is shown.
		/// </summary>
		public ScanCodeKind Kind
		{
			get => (ScanCodeKind)this.GetValue(KindProperty);
			set => this.SetValue(KindProperty, value);
		}

		/// <summary>
		/// The width and height of the symbol.
		/// </summary>
		public double SymbolSize
		{
			get => (double)this.GetValue(SymbolSizeProperty);
			set => this.SetValue(SymbolSizeProperty, value);
		}

		private static void OnSymbolChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((QrCodeSymbolView)Bindable).Draw();
		}

		/// <summary>
		/// Follows changes of light and dark mode while the symbol is shown, and catches up with one made while it wasn't.
		/// </summary>
		private void OnLoaded(object? Sender, EventArgs Args)
		{
			if (Application.Current is Application App)
			{
				App.RequestedThemeChanged -= this.OnThemeChanged;
				App.RequestedThemeChanged += this.OnThemeChanged;
			}

			if (this.drawnForDarkMode != QrCodeSymbols.IsDarkMode)
				this.Draw();
		}

		private void OnUnloaded(object? Sender, EventArgs Args)
		{
			if (Application.Current is Application App)
				App.RequestedThemeChanged -= this.OnThemeChanged;
		}

		private void OnThemeChanged(object? Sender, AppThemeChangedEventArgs Args)
		{
			this.Dispatcher.Dispatch(() =>
			{
				if (this.drawnForDarkMode != QrCodeSymbols.IsDarkMode)
					this.Draw();
			});
		}

		/// <summary>
		/// Draws the symbol for the current kind, size, and light or dark mode.
		/// </summary>
		private void Draw()
		{
			this.drawnForDarkMode = QrCodeSymbols.IsDarkMode;
			this.Content = QrCodeSymbols.CreateView(this.Kind, this.SymbolSize);
		}
	}
}
