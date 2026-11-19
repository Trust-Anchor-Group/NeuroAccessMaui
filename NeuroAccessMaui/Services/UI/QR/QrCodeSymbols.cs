using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.UI.Pages.Main.Settings;

namespace NeuroAccessMaui.Services.UI.QR
{
	/// <summary>
	/// The one way lists and sheets get the symbols and colours of the app's QR codes, such as the person on an ID code or the
	/// coin on a payment code. The symbols themselves are defined in <see cref="QrCode"/>.
	/// </summary>
	public static class QrCodeSymbols
	{
		/// <summary>
		/// The key on codes that sign the user in to a website.
		/// </summary>
		public static QrCodeSymbol SignIn => QrCode.Symbols.SignIn;

		/// <summary>
		/// The person on ID codes.
		/// </summary>
		public static QrCodeSymbol Person => QrCode.Symbols.Person;

		/// <summary>
		/// The document on contract codes.
		/// </summary>
		public static QrCodeSymbol Contract => QrCode.Symbols.Contract;

		/// <summary>
		/// The thing on codes that claim, find or open things.
		/// </summary>
		public static QrCodeSymbol Thing => QrCode.Symbols.Thing;

		/// <summary>
		/// The coin on payment codes.
		/// </summary>
		public static QrCodeSymbol Payment => QrCode.Symbols.Payment;

		/// <summary>
		/// The cube on token codes.
		/// </summary>
		public static QrCodeSymbol Token => QrCode.Symbols.Token;

		/// <summary>
		/// The symbol on invitation codes.
		/// </summary>
		public static QrCodeSymbol Invitation => QrCode.Symbols.Invitation;

		/// <summary>
		/// The lock on codes with encrypted data.
		/// </summary>
		public static QrCodeSymbol Encrypted => QrCode.Symbols.Encrypted;

		/// <summary>
		/// Whether the app is in dark mode, which picks the symbols' colours, as for the QR codes themselves.
		/// </summary>
		public static bool IsDarkMode => SettingsViewModel.CurrentDisplayMode == AppTheme.Dark;

		/// <summary>
		/// Gets the symbol of a kind of code.
		/// </summary>
		/// <param name="Kind">The kind of code.</param>
		/// <returns>The symbol, or <c>null</c> if the app's codes of that kind have none.</returns>
		public static QrCodeSymbol? For(ScanCodeKind Kind)
		{
			return Kind switch
			{
				ScanCodeKind.SignIn => SignIn,
				ScanCodeKind.Person => Person,
				ScanCodeKind.Contract => Contract,
				ScanCodeKind.Thing => Thing,
				ScanCodeKind.Payment => Payment,
				ScanCodeKind.Token => Token,
				ScanCodeKind.Invitation => Invitation,
				ScanCodeKind.Encrypted => Encrypted,
				_ => null
			};
		}

		/// <summary>
		/// Draws the symbol of a kind of code in a square, in its colour for the current light or dark mode. The symbol is
		/// scaled as a whole with its box, so every symbol keeps the size it has in the QR codes. It is decorative and hidden
		/// from screen readers.
		/// </summary>
		/// <param name="Kind">The kind of code.</param>
		/// <param name="Size">The width and height of the square.</param>
		/// <returns>The symbol, or <c>null</c> if the app's codes of that kind have none.</returns>
		public static View? CreateView(ScanCodeKind Kind, double Size)
		{
			QrCodeSymbol? Symbol = For(Kind);
			if (Symbol is null)
				return null;

			// The symbol's box, which is square or nearly so, is scaled to the square and centred in it. The path is stretched
			// to where its drawing lies in that box, so each symbol keeps its size and place, whatever grid it is drawn on.
			double BoxSize = Math.Max(Symbol.Width, Symbol.Height);
			double Scale = Size / BoxSize;
			Rect Bounds = Symbol.PathBounds;
			bool Dark = IsDarkMode;

			Microsoft.Maui.Controls.Shapes.Path Icon = new()
			{
				Data = Symbol.Geometry,
				Fill = new SolidColorBrush(Symbol.ColorFor(Dark)),
				StrokeThickness = 0,
				Aspect = Stretch.Uniform,
				WidthRequest = Bounds.Width * Scale,
				HeightRequest = Bounds.Height * Scale,
				Margin = new Thickness((Bounds.X + ((BoxSize - Symbol.Width) / 2)) * Scale,
					(Bounds.Y + ((BoxSize - Symbol.Height) / 2)) * Scale, 0, 0),
				HorizontalOptions = LayoutOptions.Start,
				VerticalOptions = LayoutOptions.Start,
				InputTransparent = true
			};
			AutomationProperties.SetIsInAccessibleTree(Icon, false);

			Grid Tile = new()
			{
				WidthRequest = Size,
				HeightRequest = Size,
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
				InputTransparent = true,
				Children = { Icon }
			};
			AutomationProperties.SetIsInAccessibleTree(Tile, false);

			return Tile;
		}
	}
}
