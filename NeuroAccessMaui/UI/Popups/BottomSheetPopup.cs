using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Popups;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Popups
{
	/// <summary>
	/// A sheet that rises from the bottom, such as for adding a contact, answering a request or a menu of actions. It has a
	/// handle, an optional title with a close button, and content that scrolls. Every tappable row is at least 48 high.
	/// </summary>
	/// <remarks>
	/// The sheet is as tall as its content, up to <see cref="BottomSheetSizing.MaxHeightFraction"/> of the popup layer, and
	/// its content scrolls beyond that. It reaches down to the screen's edge and keeps its content clear of the bottom system
	/// bar, on every page, as <see cref="BottomSheetSizing"/> works out.
	/// </remarks>
	public abstract class BottomSheetPopup : BasicPopup
	{
		private const string closeIcon = "M18 6L6 18M6 6l12 12";

		private static readonly PathGeometryConverter geometryConverter = new();

		private readonly VerticalStackLayout content;
		private readonly ScrollView scroller;
		private readonly Border sheet;
		private Layout? layer;
		private double openedHeight;
		private bool closing;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		protected BottomSheetPopup()
		{
			this.Placement = PopupPlacement.Bottom;
			this.PopupMargin = new Thickness(0);
			this.CardWidthFraction = 1;
			this.CardMaxHeightFraction = BottomSheetSizing.MaxHeightFraction;
			this.CardPadding = new Thickness(0);
			this.CardStyle = new Style(typeof(Border))
			{
				Setters =
				{
					new Setter { Property = Border.StrokeThicknessProperty, Value = 0.0 },
					new Setter { Property = VisualElement.BackgroundColorProperty, Value = Colors.Transparent },
					new Setter { Property = Border.PaddingProperty, Value = new Thickness(0) }
				}
			};

			this.content = new VerticalStackLayout { Spacing = 14 };

			// The handle is a short pill, rounded with the smallest radius token.
			Border Handle = new()
			{
				WidthRequest = 40,
				HeightRequest = 4,
				StrokeThickness = 0,
				StrokeShape = KitShapes.Rounded("SmallCornerRadius"),
				HorizontalOptions = LayoutOptions.Center
			};
			Handle.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceDividerWL");
			AutomationProperties.SetIsInAccessibleTree(Handle, false);
			this.content.Add(Handle);

			double SheetRadius = KitShapes.Radius("SheetCornerRadius");

			// On Android a scroll view placed to fill measures as tall as the room it is offered, which made every sheet as
			// tall as its height limit. Placed at the top, it is as tall as its content, and scrolls once that is taller than
			// the limit. The popup layer already keeps the sheet clear of the system bars, and the sheet pads its own bottom
			// edge, so the scroll view adds no room for them.
			this.scroller = new ScrollView
			{
				VerticalOptions = LayoutOptions.Start,
				SafeAreaEdges = SafeAreaEdges.None,
				Content = this.content
			};

			// The sheet sits against the bottom edge of its card, even if the card is given more room than the sheet needs.
			this.sheet = new Border
			{
				VerticalOptions = LayoutOptions.End,
				StrokeThickness = 0,
				StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(SheetRadius, SheetRadius, 0, 0) },
				Padding = new Thickness(16, 12, 16, BottomSheetSizing.SpaceBelowContent),
				Content = this.scroller
			};
			this.sheet.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceElevation1WL");

			this.CardContent = this.sheet;
			this.SizeChanged += this.OnPopupSizeChanged;
		}

		/// <summary>
		/// An optional body that handles its own scrolling, such as a country list. The handle and any views added with
		/// <see cref="Add"/> stay above it so the list has a bounded viewport and can recycle its rows.
		/// </summary>
		public View? ScrollingBody
		{
			get;
			set
			{
				if (this.sheet.Content is Grid Previous)
					Previous.Clear();

				field = value;
				if (value is null)
				{
					this.scroller.Content = this.content;
					this.sheet.Content = this.scroller;
					return;
				}

				this.scroller.Content = null;
				Grid Layout = new()
				{
					RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
					RowSpacing = this.content.Spacing
				};
				Layout.Add(this.content, 0, 0);
				Layout.Add(value, 0, 1);
				this.sheet.Content = Layout;
			}
		}

		/// <summary>
		/// If the sheet keeps the height it opened with when its content gets shorter, such as a list that a search narrows,
		/// so its top edge, with the handle, the title and the search field, stays in place. It still never grows past its
		/// height limit, which shrinks while the keyboard is open. Off by default, so a sheet follows its content.
		/// </summary>
		protected bool KeepsOpeningHeight { get; set; }

		/// <inheritdoc/>
		public override Task OnAppearingAsync()
		{
			// The sheet has been laid out and has slid in by now, so its height is the one it opened with.
			if (this.KeepsOpeningHeight && this.openedHeight <= 0 && this.sheet.Content is View { Height: > 0 } Body)
			{
				this.openedHeight = Body.Height;
				this.UpdateKeptHeight();
			}

			return base.OnAppearingAsync();
		}

		/// <inheritdoc/>
		protected override void OnParentChanged()
		{
			base.OnParentChanged();
			this.WatchLayer(this.Parent as Layout);
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged([CallerMemberName] string? PropertyName = null)
		{
			base.OnPropertyChanged(PropertyName);

			// Only a shown sheet has an edge to place. The constructor sets the placement before the sheet's parts exist.
			if (PropertyName == nameof(this.Placement) && this.layer is not null)
				this.UpdateBottomEdge();
		}

		/// <summary>
		/// Follows the padding of the popup layer the sheet is shown in, which changes with the page's safe area and the
		/// keyboard.
		/// </summary>
		/// <param name="Layer">The popup layer, or null when the sheet is no longer shown.</param>
		private void WatchLayer(Layout? Layer)
		{
			if (ReferenceEquals(this.layer, Layer))
				return;

			if (this.layer is not null)
				this.layer.PropertyChanged -= this.OnLayerPropertyChanged;

			this.layer = Layer;

			if (this.layer is not null)
				this.layer.PropertyChanged += this.OnLayerPropertyChanged;

			this.UpdateBottomEdge();
		}

		/// <summary>
		/// Places the sheet's bottom edge again when the popup layer's padding changes, such as while the keyboard opens.
		/// </summary>
		/// <param name="Sender">The popup layer.</param>
		/// <param name="Args">Which property changed.</param>
		private void OnLayerPropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			// Spelled out in full: inside a view, the bare name Layout is its Layout method.
			if (Args.PropertyName == Microsoft.Maui.Controls.Layout.PaddingProperty.PropertyName)
				this.UpdateBottomEdge();
		}

		/// <summary>
		/// Places the sheet's bottom edge again when the popup changes size. The popup fills the popup layer, so its size
		/// changes while the keyboard opens and closes, and when the phone is turned and the system bar moves.
		/// </summary>
		/// <param name="Sender">The popup.</param>
		/// <param name="Args">Not used.</param>
		private void OnPopupSizeChanged(object? Sender, EventArgs Args)
		{
			this.UpdateBottomEdge();
		}

		/// <summary>
		/// Lets a sheet at the bottom reach down past the popup layer's bottom padding to the screen's edge, and pads its
		/// content clear of the bottom system bar, as <see cref="BottomSheetSizing.BottomEdge"/> works out. Then keeps the
		/// opening height within the height limit, for a sheet that keeps it.
		/// </summary>
		private void UpdateBottomEdge()
		{
			double LayerBottomPadding = this.layer?.Padding.Bottom ?? 0;
			double BottomInset = SafeArea.ResolveInsetsForMode(SafeAreaMode.Bottom).Bottom;
			(double BottomMargin, double BottomPadding) = BottomSheetSizing.BottomEdge(this.Placement, LayerBottomPadding,
				BottomInset);

			// A negative bottom margin lets the sheet extend over the layer's bottom padding, which lies inside the layer's
			// bounds, so the sheet is neither clipped nor out of reach of taps there.
			Thickness CurrentMargin = this.Margin;
			if (Math.Abs(CurrentMargin.Bottom - BottomMargin) > 0.5)
				this.Margin = new Thickness(CurrentMargin.Left, CurrentMargin.Top, CurrentMargin.Right, BottomMargin);

			Thickness CurrentPadding = this.sheet.Padding;
			if (Math.Abs(CurrentPadding.Bottom - BottomPadding) > 0.5)
			{
				this.sheet.Padding = new Thickness(CurrentPadding.Left, CurrentPadding.Top, CurrentPadding.Right,
					BottomPadding);
			}

			this.UpdateKeptHeight();
		}

		/// <summary>
		/// Keeps the sheet's content at its opening height within the limit calculated by
		/// <see cref="BottomSheetSizing.KeptScrollHeight"/>.
		/// </summary>
		private void UpdateKeptHeight()
		{
			if (!this.KeepsOpeningHeight || this.openedHeight <= 0 || this.sheet.Content is not View Body)
				return;

			double KeptHeight = BottomSheetSizing.KeptScrollHeight(this.openedHeight, this.Height, this.CardMaxHeightFraction,
				this.sheet.Padding.VerticalThickness);

			if (Math.Abs(Body.MinimumHeightRequest - KeptHeight) > 0.5)
				Body.MinimumHeightRequest = KeptHeight;
		}

		/// <summary>
		/// Shows a sheet, sliding up from the bottom.
		/// </summary>
		/// <param name="Sheet">The sheet.</param>
		/// <returns>A task that completes when the sheet has been pushed.</returns>
		protected static Task ShowSheetAsync(BottomSheetPopup Sheet)
		{
			PopupOptions Options = new()
			{
				Placement = PopupPlacement.Bottom,
				ShowTransition = PopupTransition.SlideUp
			};

			return ServiceRef.PopupService.PushAsync(Sheet, Options);
		}

		/// <summary>
		/// Adds a view to the sheet.
		/// </summary>
		/// <param name="View">The view.</param>
		protected void Add(View View)
		{
			this.content.Add(View);
		}

		/// <summary>
		/// Closes the sheet once, then runs an action.
		/// </summary>
		/// <param name="Then">What to do after the sheet has closed, if anything.</param>
		/// <returns>A task that completes when the sheet has closed and the action has run.</returns>
		protected async Task CloseAsync(Func<Task>? Then = null)
		{
			if (this.closing)
				return;

			this.closing = true;

			try
			{
				await ServiceRef.PopupService.PopAsync();

				if (Then is not null)
					await Then();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex);
			}
		}

		/// <summary>
		/// A title, with an optional line below it, and a close button.
		/// </summary>
		/// <param name="Title">The title.</param>
		/// <param name="Subtitle">A line below it, if any.</param>
		/// <returns>The header.</returns>
		protected View CreateHeader(string Title, string? Subtitle)
		{
			Label TitleLabel = new()
			{
				Text = Title,
				FontFamily = "SpaceGroteskBold",
				LineBreakMode = LineBreakMode.WordWrap
			};
			TitleLabel.SetDynamicResource(Label.FontSizeProperty, "FontSize4xl");
			TitleLabel.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");
			SemanticProperties.SetHeadingLevel(TitleLabel, SemanticHeadingLevel.Level1);

			VerticalStackLayout Texts = new()
			{
				Spacing = 4,
				VerticalOptions = LayoutOptions.Center,
				Children = { TitleLabel }
			};

			if (!string.IsNullOrEmpty(Subtitle))
				Texts.Add(CreateText(Subtitle, "FontSizeMd", true));

			Grid Header = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				},
				ColumnSpacing = 12,
				Padding = new Thickness(4, 0, 0, 0)
			};
			Header.Add(Texts, 0, 0);
			Header.Add(this.CreateCloseButton(), 1, 0);

			return Header;
		}

		/// <summary>
		/// A close button: the shared square header button, 48 by 48.
		/// </summary>
		/// <returns>The button.</returns>
		protected View CreateCloseButton()
		{
			// The tap goes through a command, which the button keeps. The button's Clicked event only keeps weak references to
			// its handlers, so a handler that captures this sheet could be collected before the tap.
			HeaderButton Button = new()
			{
				VerticalOptions = LayoutOptions.Start,
				Icon = ParseIcon(closeIcon),
				Command = new AsyncRelayCommand(() => this.CloseAsync())
			};
			Button.AutomationId = AutomationIds.ButtonSharedSheetClose;
			SemanticProperties.SetDescription(Button, ServiceRef.Localizer[nameof(AppResources.Close)]);

			return Button;
		}

		/// <summary>
		/// A row with an icon on a tinted tile, a title, a line below it, and an action. The row is at least 72 high and
		/// grows with the text.
		/// </summary>
		/// <param name="IconData">The icon, as stroke path data in a 24 by 24 box.</param>
		/// <param name="Title">The title.</param>
		/// <param name="Subtitle">A line below the title, if any.</param>
		/// <param name="Danger">If the row does something that can't easily be undone, shown in the danger colour.</param>
		/// <param name="Action">What a tap does, after the sheet has closed.</param>
		/// <param name="Selected">What a tap does at once, before the sheet closes, such as noting the user's choice.</param>
		/// <returns>The row.</returns>
		protected View CreateRow(string IconData, string Title, string? Subtitle, bool Danger, Func<Task>? Action, Action? Selected = null)
		{
			return this.CreateRow(ParseIcon(IconData), Title, Subtitle, Danger, Action, Selected);
		}

		/// <summary>
		/// A row with an icon on a tinted tile, a title, a line below it, and an action. The row is at least 72 high and
		/// grows with the text.
		/// </summary>
		/// <param name="Icon">The icon, drawn in a 24 by 24 box, such as one of <see cref="KitIcons"/>.</param>
		/// <param name="Title">The title.</param>
		/// <param name="Subtitle">A line below the title, if any.</param>
		/// <param name="Danger">If the row does something that can't easily be undone, shown in the danger colour.</param>
		/// <param name="Action">What a tap does, after the sheet has closed.</param>
		/// <param name="Selected">What a tap does at once, before the sheet closes, such as noting the user's choice.</param>
		/// <returns>The row.</returns>
		protected View CreateRow(Geometry Icon, string Title, string? Subtitle, bool Danger, Func<Task>? Action, Action? Selected = null)
		{
			Avatar Tile = new()
			{
				Icon = Icon,
				IsTile = true,
				Size = AvatarSize.Small,
				Tint = Danger ? Tint.Red : Tint.Teal
			};

			Label TitleLabel = CreateText(Title, "FontSizeLg", false);
			TitleLabel.FontFamily = "HaasGroteskMedium";
			if (Danger)
				TitleLabel.SetDynamicResource(Label.TextColorProperty, "TnPDangerContentWL");

			VerticalStackLayout Texts = new()
			{
				Spacing = 2,
				VerticalOptions = LayoutOptions.Center,
				Children = { TitleLabel }
			};

			if (!string.IsNullOrEmpty(Subtitle))
				Texts.Add(CreateText(Subtitle, "FontSizeSm", true));

			Grid Row = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 12,
				Padding = new Thickness(16, 12),
				MinimumHeightRequest = 72,
				InputTransparent = true
			};
			Row.Add(Tile, 0, 0);
			Row.Add(Texts, 1, 0);

			// The tap goes through a command, which the button keeps. The button's Clicked event only keeps weak references to
			// its handlers, so a handler that captures values here can be collected before the tap, and the row does nothing.
			TemplatedButton Button = new()
			{
				Content = Row,
				Command = new AsyncRelayCommand(async () =>
				{
					Selected?.Invoke();
					await this.CloseAsync(Action);
				})
			};
			SemanticProperties.SetDescription(Button, string.IsNullOrEmpty(Subtitle) ? Title : Title + ", " + Subtitle);

			return Button;
		}

		/// <summary>
		/// A card that holds rows, with lines between them that start where the row titles do.
		/// </summary>
		/// <param name="Rows">The rows.</param>
		/// <returns>The card.</returns>
		protected static View CreateCard(params View[] Rows)
		{
			VerticalStackLayout Stack = new();

			for (int i = 0; i < Rows.Length; i++)
			{
				if (i > 0)
				{
					// The line starts after the row's padding, its 40 wide tile and the space after it.
					BoxView Line = new() { HeightRequest = 1, Margin = new Thickness(68, 0, 0, 0) };
					Line.SetDynamicResource(BoxView.ColorProperty, "SurfaceDividerWL");
					Stack.Add(Line);
				}

				Stack.Add(Rows[i]);
			}

			Border Card = new()
			{
				StrokeThickness = 1,
				StrokeShape = KitShapes.Rounded("CardCornerRadius"),
				Padding = new Thickness(0),
				Content = Stack
			};
			Card.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Card.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceBackgroundWL");

			return Card;
		}

		/// <summary>
		/// Creates a full-width sheet action with a localized label and command.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="StyleKey">The style, such as <c>FilledTextButton</c> for the sheet's main action, or
		/// <c>TransparentTextButton</c> for a second one.</param>
		/// <param name="Command">What a tap does.</param>
		/// <returns>The button.</returns>
		protected static TextButton CreateButton(string Text, string StyleKey, ICommand Command)
		{
			TextButton Button = CreateButton(StyleKey);
			Button.LabelData = Text;
			Button.Command = Command;
			SemanticProperties.SetDescription(Button, Text);

			return Button;
		}

		/// <summary>
		/// Creates a full-width sheet action whose label and command can be bound separately.
		/// </summary>
		/// <param name="StyleKey">The shared text button style.</param>
		/// <returns>The button.</returns>
		protected static TextButton CreateButton(string StyleKey)
		{
			TextButton Button = new() { HorizontalOptions = LayoutOptions.Fill };
			Button.SetDynamicResource(VisualElement.StyleProperty, StyleKey);
			return Button;
		}

		/// <summary>
		/// A label, in the primary or quiet text colour.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="Size">The font size.</param>
		/// <param name="Secondary">If the text is in the quiet colour.</param>
		/// <returns>The label.</returns>
		/// <remarks>Prefer the overload that takes a type scale key, so the size follows the theme.</remarks>
		protected static Label CreateText(string Text, double Size, bool Secondary)
		{
			Label Label = CreateText(Text, "FontSizeMd", Secondary);
			Label.FontSize = Size;

			return Label;
		}

		/// <summary>
		/// A label, in the primary or quiet text colour, sized from the type scale.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="SizeKey">The type scale key of the font size, such as <c>FontSizeSm</c>.</param>
		/// <param name="Secondary">If the text is in the quiet colour.</param>
		/// <returns>The label.</returns>
		protected static Label CreateText(string Text, string SizeKey, bool Secondary)
		{
			Label Label = new()
			{
				Text = Text,
				FontFamily = "HaasGroteskRegular",
				LineBreakMode = LineBreakMode.WordWrap
			};
			Label.SetDynamicResource(Label.FontSizeProperty, SizeKey);
			Label.SetDynamicResource(Label.TextColorProperty, Secondary ? "ContentSecondaryWL" : "ContentPrimaryWL");

			return Label;
		}

		/// <summary>
		/// A 24 by 24 line icon, drawn as the shared controls draw theirs.
		/// </summary>
		/// <param name="Data">The path data, in a 24 by 24 box.</param>
		/// <param name="ColorKey">The colour's resource key.</param>
		/// <returns>The icon.</returns>
		protected static Microsoft.Maui.Controls.Shapes.Path CreateIcon(string Data, string ColorKey)
		{
			Microsoft.Maui.Controls.Shapes.Path Icon = new()
			{
				Data = ParseIcon(Data)
			};
			Icon.SetDynamicResource(VisualElement.StyleProperty, "KitLineIcon");
			Icon.SetDynamicResource(Shape.StrokeProperty, ColorKey);
			AutomationProperties.SetIsInAccessibleTree(Icon, false);

			return Icon;
		}

		/// <summary>
		/// Parses icon path data.
		/// </summary>
		/// <param name="Data">The path data, in SVG path syntax on a 24 by 24 grid.</param>
		/// <returns>The geometry.</returns>
		protected static Geometry ParseIcon(string Data)
		{
			return (Geometry)geometryConverter.ConvertFromInvariantString(Data)!;
		}
	}
}
