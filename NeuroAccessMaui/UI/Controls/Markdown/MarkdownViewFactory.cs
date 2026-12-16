using System.Globalization;
using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Controls.Markdown
{
	/// <summary>
	/// Creates the views of the blocks of a text model. Runs on the UI thread.
	/// </summary>
	internal sealed class MarkdownViewFactory
	{
		private static readonly Color onAccentText = Colors.White;
		private static readonly Color onAccentMuted = Color.FromArgb("#D9FFFFFF");
		private static readonly Color onAccentChip = Color.FromArgb("#26FFFFFF");
		private static readonly Color onAccentCard = Color.FromArgb("#1FFFFFFF");
		private static readonly Color onAccentLine = Color.FromArgb("#4DFFFFFF");

		private readonly MarkdownMetrics metrics;
		private readonly ICommand linkCommand;
		private readonly MarkdownTone tone;
		private readonly string? imageSubtitle;

		/// <summary>
		/// How a block is shown where it is.
		/// </summary>
		/// <param name="Muted">If text is in the quiet color, as in quotes.</param>
		/// <param name="Small">If text is small, as in footnotes.</param>
		private readonly record struct Context(bool Muted, bool Small);

		/// <summary>
		/// Creates the views of the blocks of a text model.
		/// </summary>
		/// <param name="Metrics">Sizes and gaps.</param>
		/// <param name="OnLink">Called with the link when a link or a card is tapped.</param>
		/// <param name="Tone">What the text is shown on.</param>
		/// <param name="ImageSubtitle">The line under the title when an image is opened in the viewer. Null shows where the
		/// image is from, and an empty text shows no line.</param>
		public MarkdownViewFactory(MarkdownMetrics Metrics, Action<string> OnLink, MarkdownTone Tone = MarkdownTone.Default,
			string? ImageSubtitle = null)
		{
			this.metrics = Metrics;
			this.tone = Tone;
			this.imageSubtitle = ImageSubtitle;
			this.linkCommand = new Command<string>(Url =>
			{
				if (!string.IsNullOrEmpty(Url))
					OnLink(Url);
			});
		}

		/// <summary>
		/// Gives a view one of the text's colors: the theme's color, or on an accent surface, its white counterpart.
		/// </summary>
		/// <param name="Target">The view or span.</param>
		/// <param name="Property">The color property.</param>
		/// <param name="Key">One of the keys in <see cref="MarkdownColors"/>.</param>
		private void SetColor(Element Target, BindableProperty Property, string Key)
		{
			Color? OnAccent = this.tone == MarkdownTone.OnAccent ? OnAccentColor(Key) : null;

			if (OnAccent is not null)
				Target.SetValue(Property, OnAccent);
			else
				Target.SetDynamicResource(Property, Key);
		}

		/// <summary>
		/// The color used on an accent surface in place of a theme color, or null to keep the theme color, as warnings do.
		/// </summary>
		private static Color? OnAccentColor(string Key)
		{
			return Key switch
			{
				MarkdownColors.Text or MarkdownColors.Accent or MarkdownColors.Danger => onAccentText,
				MarkdownColors.Muted => onAccentMuted,
				MarkdownColors.Chip or MarkdownColors.AccentBackground => onAccentChip,
				MarkdownColors.Card => onAccentCard,
				MarkdownColors.Line => onAccentLine,
				_ => null
			};
		}

		/// <summary>
		/// Sizes and gaps.
		/// </summary>
		public MarkdownMetrics Metrics => this.metrics;

		/// <summary>
		/// Creates the view of a top-level block.
		/// </summary>
		/// <param name="Block">The block.</param>
		/// <param name="First">If it is the first block, which gets no extra room above it.</param>
		/// <returns>The view.</returns>
		public View Create(MdBlock Block, bool First)
		{
			View View;

			try
			{
				View = this.Create(Block, new Context(false, false));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				View = this.CreateNotice(Ex.Message, new Context(false, false));
			}

			if (!First && Block is MdHeading Heading)
				View.Margin = new Thickness(0, this.metrics.HeadingTopMargins[Heading.Level - 1], 0, 0);

			return View;
		}

		private View Create(MdBlock Block, Context Context)
		{
			return Block switch
			{
				MdParagraph Paragraph => ContractMarkViews.WithDetailButtons(
					this.CreateLabel(Paragraph.Runs, Paragraph.Alignment, Context), DetailMarksOf(Paragraph.Runs)),
				MdHeading Heading => ContractMarkViews.WithDetailButtons(
					this.CreateHeading(Heading), DetailMarksOf(Heading.Runs)),
				MdList List => this.CreateList(List, Context),
				MdFrame Frame => this.CreateFrame(Frame, Context),
				MdCode Code => this.CreateCode(Code),
				MdTable Table => this.CreateTable(Table, Context),
				MdRule => this.CreateRule(),
				MdImage Image => new MarkdownImageView(Image, this.metrics, this.imageSubtitle),
				MdUnavailablePicture => MarkdownImageView.CreateUnavailable(this.metrics, MarkdownImageView.UnavailableHeight),
				MdEmbed Embed => this.CreateEmbed(Embed),
				MdHtml Html => this.CreateHtml(Html, Context),
				MdNotice Notice => this.CreateNotice(Notice.Text, Context),
				MdFootnotes Footnotes => this.CreateFootnotes(Footnotes),
				_ => new ContentView()
			};
		}

		private View CreateBlocks(IReadOnlyList<MdBlock> Blocks, double Spacing, Context Context)
		{
			if (Blocks.Count == 1)
				return this.Create(Blocks[0], Context);

			VerticalStackLayout Stack = new() { Spacing = Spacing };

			foreach (MdBlock Block in Blocks)
				Stack.Add(this.Create(Block, Context));

			return Stack;
		}

		#region Text

		private static Microsoft.Maui.TextAlignment ToTextAlignment(MdAlignment Alignment)
		{
			return Alignment switch
			{
				MdAlignment.Center => Microsoft.Maui.TextAlignment.Center,
				MdAlignment.End => Microsoft.Maui.TextAlignment.End,
				_ => Microsoft.Maui.TextAlignment.Start
			};
		}

		private double TextSize(Context Context) => Context.Small ? this.metrics.SmallSize + 1 : this.metrics.BodySize;

		/// <summary>
		/// Creates a label for runs of text. Formatting, links and the marks of a contract's details are spans in the one
		/// label.
		/// </summary>
		private Label CreateLabel(IReadOnlyList<MdRun> Runs, MdAlignment Alignment, Context Context)
		{
			double Size = this.TextSize(Context);

			Label Label = new()
			{
				FontFamily = MarkdownFonts.Body,
				FontSize = Size,
				LineHeight = this.metrics.LineHeight,
				LineBreakMode = LineBreakMode.WordWrap,
				HorizontalTextAlignment = ToTextAlignment(Alignment)
			};
			this.SetColor(Label, Label.TextColorProperty, Context.Muted ? MarkdownColors.Muted : MarkdownColors.Text);

			this.SetText(Label, Runs, Size, false);

			return Label;
		}

		/// <summary>
		/// Gets the places of contract details that runs of text mark, one for each place of a detail, in order.
		/// </summary>
		/// <param name="Runs">The runs.</param>
		/// <returns>The places, with their marks and files.</returns>
		private static List<MdDetail> DetailMarksOf(IReadOnlyList<MdRun> Runs)
		{
			List<MdDetail> Details = [];
			MdDetail? Last = null;

			foreach (MdRun Run in Runs)
			{
				if (Run.Detail is MdDetail Detail && !ReferenceEquals(Detail, Last))
					Details.Add(Detail);

				Last = Run.Detail;
			}

			return Details;
		}

		private void SetText(Label Label, IReadOnlyList<MdRun> Runs, double Size, bool IsHeading)
		{
			if (Runs.Count == 1 && Runs[0].Link is null && Runs[0].Detail is null &&
				(Runs[0].Style == MdTextStyle.None || (IsHeading && Runs[0].Style == MdTextStyle.Bold)))
			{
				Label.Text = Runs[0].Text;
				return;
			}

			FormattedString Text = new();

			foreach (MdRun Run in Runs)
				Text.Spans.Add(this.CreateSpan(Run, Size, IsHeading));

			Label.FormattedText = Text;
		}

		private Span CreateSpan(MdRun Run, double Size, bool IsHeading)
		{
			Span Span = new() { Text = Run.Text };

			// A contract's detail, such as an encrypted value, is marked with its tint. A tap on it opens the sheet about it, or
			// the file it shows.
			if (Run.Detail is MdDetail Detail)
			{
				ContractMarkViews.StyleSpan(Span, Detail);
				return Span;
			}

			MdTextStyle Style = Run.Style;
			TextDecorations Decorations = TextDecorations.None;

			if (Style.HasFlag(MdTextStyle.Bold) && !IsHeading)
				Span.FontFamily = MarkdownFonts.Bold;

			if (Style.HasFlag(MdTextStyle.Italic))
				Span.FontAttributes = FontAttributes.Italic;

			if (Style.HasFlag(MdTextStyle.Underline))
				Decorations |= TextDecorations.Underline;

			if (Style.HasFlag(MdTextStyle.Strikethrough))
				Decorations |= TextDecorations.Strikethrough;

			if (Style.HasFlag(MdTextStyle.Placeholder))
			{
				// A value that is still missing shows its guide on a warning tint.
				Span.Text = " " + Run.Text + " ";
				Span.FontFamily = MarkdownFonts.Medium;
				Span.SetDynamicResource(Span.TextColorProperty, MarkdownColors.Warning);
				Span.SetDynamicResource(Span.BackgroundColorProperty, MarkdownColors.WarningBackground);
			}
			else if (Style.HasFlag(MdTextStyle.Code))
			{
				Span.Text = " " + Run.Text + " ";
				Span.FontFamily = MarkdownFonts.InlineCode;
				this.SetColor(Span, Span.BackgroundColorProperty, MarkdownColors.Chip);
			}
			else if (Style.HasFlag(MdTextStyle.Tag))
			{
				Span.Text = " " + Run.Text + " ";
				Span.FontFamily = MarkdownFonts.Medium;
				Span.FontSize = Size - 2;
				this.SetColor(Span, Span.BackgroundColorProperty, MarkdownColors.Chip);
			}

			if (Run.Link is not null)
			{
				if (Style.HasFlag(MdTextStyle.FootnoteReference))
					Span.FontFamily = MarkdownFonts.Bold;
				else
					Decorations |= TextDecorations.Underline;

				if (!Style.HasFlag(MdTextStyle.Placeholder))
					this.SetColor(Span, Span.TextColorProperty, MarkdownColors.Accent);

				Span.GestureRecognizers.Add(new TapGestureRecognizer
				{
					Command = this.linkCommand,
					CommandParameter = Run.Link
				});
			}

			if (Decorations != TextDecorations.None)
				Span.TextDecorations = Decorations;

			return Span;
		}

		private Label CreateHeading(MdHeading Heading)
		{
			double Size = this.metrics.HeadingSizes[Heading.Level - 1];

			Label Label = new()
			{
				FontFamily = MarkdownFonts.Heading,
				FontSize = Size,
				LineHeight = 1.1,
				LineBreakMode = LineBreakMode.WordWrap,
				HorizontalTextAlignment = ToTextAlignment(Heading.Alignment)
			};
			this.SetColor(Label, Label.TextColorProperty, MarkdownColors.Text);
			SemanticProperties.SetHeadingLevel(Label, (SemanticHeadingLevel)Heading.Level);

			this.SetText(Label, Heading.Runs, Size, true);

			return Label;
		}

		private Label CreateNotice(string Text, Context Context)
		{
			Label Label = new()
			{
				Text = Text,
				FontFamily = MarkdownFonts.Body,
				FontSize = this.TextSize(Context),
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.SetColor(Label, Label.TextColorProperty, MarkdownColors.Danger);

			return Label;
		}

		private Label CreateHtml(MdHtml Html, Context Context)
		{
			Label Label = new()
			{
				Text = Html.Html,
				TextType = TextType.Html,
				FontFamily = MarkdownFonts.Body,
				FontSize = this.TextSize(Context),
				LineBreakMode = LineBreakMode.WordWrap,
				HorizontalTextAlignment = ToTextAlignment(Html.Alignment)
			};
			this.SetColor(Label, Label.TextColorProperty, Context.Muted ? MarkdownColors.Muted : MarkdownColors.Text);

			return Label;
		}

		#endregion

		#region Lists

		private View CreateList(MdList List, Context Context)
		{
			VerticalStackLayout Stack = new() { Spacing = this.metrics.ListSpacing };
			double Size = this.TextSize(Context);

			foreach (MdListItem Item in List.Items)
			{
				Grid Row = new()
				{
					ColumnDefinitions =
					{
						new ColumnDefinition(GridLength.Auto),
						new ColumnDefinition(GridLength.Star)
					},
					ColumnSpacing = this.metrics.MarkerGap
				};

				View Marker = List.Kind == MdListKind.Task ?
					this.CreateCheckBox(Item.Checked ?? false) :
					this.CreateMarker(Item.Marker, List.Kind == MdListKind.Numbered, Size);

				Row.Add(Marker, 0, 0);

				if (Item.Blocks.Count > 0)
					Row.Add(this.CreateBlocks(Item.Blocks, this.metrics.ListSpacing, Context), 1, 0);

				Stack.Add(Row);
			}

			return Stack;
		}

		private Label CreateMarker(string Marker, bool Numbered, double Size)
		{
			Label Label = new()
			{
				Text = Marker,
				FontFamily = MarkdownFonts.Body,
				FontSize = Size,
				LineHeight = this.metrics.LineHeight,
				MinimumWidthRequest = Numbered ? Size * 1.1 : Size * 0.75,
				HorizontalTextAlignment = Numbered ? Microsoft.Maui.TextAlignment.End : Microsoft.Maui.TextAlignment.Center,
				VerticalOptions = LayoutOptions.Start
			};
			this.SetColor(Label, Label.TextColorProperty, MarkdownColors.Muted);
			SemanticProperties.SetDescription(Label, Numbered ? Marker : string.Empty);

			if (!Numbered)
				AutomationProperties.SetIsInAccessibleTree(Label, false);

			return Label;
		}

		private View CreateCheckBox(bool Checked)
		{
			Border Box = new()
			{
				WidthRequest = 20,
				HeightRequest = 20,
				Margin = new Thickness(0, 1, 0, 0),
				StrokeThickness = 2,
				StrokeShape = new RoundRectangle { CornerRadius = 5 },
				VerticalOptions = LayoutOptions.Start,
				Padding = 0
			};

			if (Checked)
			{
				this.SetColor(Box, Border.StrokeProperty, MarkdownColors.Accent);
				this.SetColor(Box, VisualElement.BackgroundColorProperty, MarkdownColors.Accent);

				Label Check = new()
				{
					Text = "✓",
					FontFamily = MarkdownFonts.Bold,
					FontSize = 13,
					FontAutoScalingEnabled = false,
					HorizontalTextAlignment = Microsoft.Maui.TextAlignment.Center,
					VerticalTextAlignment = Microsoft.Maui.TextAlignment.Center
				};
				// On an accent surface the box is white, so the check takes the accent color.
				Check.SetDynamicResource(Label.TextColorProperty,
					this.tone == MarkdownTone.OnAccent ? MarkdownColors.Accent : MarkdownColors.Surface);
				AutomationProperties.SetIsInAccessibleTree(Check, false);

				Box.Content = Check;
			}
			else
			{
				this.SetColor(Box, Border.StrokeProperty, MarkdownColors.Muted);
				Box.BackgroundColor = Colors.Transparent;
			}

			SemanticProperties.SetDescription(Box, ServiceRef.Localizer[Checked ? nameof(AppResources.MarkdownTaskDone) : nameof(AppResources.MarkdownTaskNotDone)]);

			return Box;
		}

		#endregion

		#region Frames, code, tables, rules

		private View CreateFrame(MdFrame Frame, Context Context)
		{
			if (Frame.Kind == MdFrameKind.Indented)
			{
				return new ContentView
				{
					Padding = new Thickness(16, 0, 0, 0),
					Content = this.CreateBlocks(Frame.Blocks, this.metrics.ListSpacing, Context)
				};
			}

			Border Border = new()
			{
				Padding = this.metrics.CardPadding,
				StrokeThickness = 1,
				StrokeShape = new RoundRectangle { CornerRadius = 12 },
				Content = this.CreateBlocks(Frame.Blocks, this.metrics.ListSpacing,
					Context with { Muted = Frame.Kind == MdFrameKind.Quote || Context.Muted })
			};

			this.SetColor(Border, VisualElement.BackgroundColorProperty, MarkdownColors.Card);
			this.SetColor(Border, Border.StrokeProperty, Frame.Kind switch
			{
				MdFrameKind.Inserted => MarkdownColors.Inserted,
				MdFrameKind.Deleted => MarkdownColors.Deleted,
				_ => MarkdownColors.Line
			});

			return Border;
		}

		private BoxView CreateRule()
		{
			BoxView Rule = new()
			{
				HeightRequest = 1,
				Margin = new Thickness(0, 4)
			};
			this.SetColor(Rule, BoxView.ColorProperty, MarkdownColors.Line);

			return Rule;
		}

		/// <summary>
		/// A code block: a card with the language, a Copy button, and the code, which scrolls sideways in the card.
		/// </summary>
		private View CreateCode(MdCode Code)
		{
			Label Language = new()
			{
				Text = string.IsNullOrEmpty(Code.Language) ? ServiceRef.Localizer[nameof(AppResources.MarkdownCode)] : Code.Language,
				FontFamily = MarkdownFonts.Medium,
				FontSize = this.metrics.SmallSize - 1,
				VerticalOptions = LayoutOptions.Center,
				Margin = new Thickness(14, 0, 0, 0),
				LineBreakMode = LineBreakMode.TailTruncation
			};
			this.SetColor(Language, Label.TextColorProperty, MarkdownColors.Muted);

			Label CodeLabel = new()
			{
				Text = Code.Text,
				FontFamily = MarkdownFonts.Monospace,
				FontSize = this.metrics.CodeSize,
				LineHeight = 1.2,
				LineBreakMode = LineBreakMode.NoWrap
			};
			this.SetColor(CodeLabel, Label.TextColorProperty, MarkdownColors.Text);

			ScrollView Scroll = new()
			{
				Orientation = ScrollOrientation.Horizontal,
				HorizontalScrollBarVisibility = ScrollBarVisibility.Default,
				Padding = new Thickness(14, 0, 14, 12),
				Content = CodeLabel
			};

			Grid Header = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				}
			};
			Header.Add(Language, 0, 0);
			Header.Add(this.CreateCopyButton(Code.Text), 1, 0);

			Grid Layout = new()
			{
				RowDefinitions =
				{
					new RowDefinition(GridLength.Auto),
					new RowDefinition(GridLength.Auto)
				}
			};
			Layout.Add(Header, 0, 0);
			Layout.Add(Scroll, 0, 1);

			Border Card = new()
			{
				StrokeThickness = 0,
				StrokeShape = new RoundRectangle { CornerRadius = 12 },
				Padding = 0,
				Content = Layout
			};
			this.SetColor(Card, VisualElement.BackgroundColorProperty, MarkdownColors.Chip);

			return Card;
		}

		/// <summary>
		/// Copy: a small pill in a tap area of at least 48 by 48.
		/// </summary>
		private View CreateCopyButton(string Text)
		{
			string CopyText = ServiceRef.Localizer[nameof(AppResources.MarkdownCopy)];
			string CopiedText = ServiceRef.Localizer[nameof(AppResources.MarkdownCopied)];

			Microsoft.Maui.Controls.Shapes.Path Icon = new()
			{
				Data = Geometries.ClipboardIconPath,
				Aspect = Stretch.Uniform,
				WidthRequest = 14,
				HeightRequest = 14,
				VerticalOptions = LayoutOptions.Center
			};
			Icon.SetDynamicResource(Microsoft.Maui.Controls.Shapes.Path.FillProperty, MarkdownColors.Text);

			Label Caption = new()
			{
				Text = CopyText,
				FontFamily = MarkdownFonts.Medium,
				FontSize = this.metrics.SmallSize,
				VerticalOptions = LayoutOptions.Center
			};
			Caption.SetDynamicResource(Label.TextColorProperty, MarkdownColors.Text);

			Border Pill = new()
			{
				StrokeThickness = 0,
				StrokeShape = new RoundRectangle { CornerRadius = 15 },
				Padding = new Thickness(10, 5),
				VerticalOptions = LayoutOptions.Center,
				Content = new HorizontalStackLayout
				{
					Spacing = 6,
					Children = { Icon, Caption }
				}
			};
			Pill.SetDynamicResource(VisualElement.BackgroundColorProperty, MarkdownColors.Card);

			ContentView Button = new()
			{
				MinimumHeightRequest = 48,
				MinimumWidthRequest = 48,
				Padding = new Thickness(8, 4),
				Content = Pill
			};
			SemanticProperties.SetDescription(Button, CopyText);

			bool Busy = false;
			TapGestureRecognizer Tap = new();
			Tap.Tapped += async (Sender, e) =>
			{
				if (Busy)
					return;

				Busy = true;

				try
				{
					await Clipboard.Default.SetTextAsync(Text);

					Caption.Text = CopiedText;
					ScreenReader.Announce(CopiedText);

					await Task.Delay(2000);
					Caption.Text = CopyText;
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
				finally
				{
					Busy = false;
				}
			};
			Button.GestureRecognizers.Add(Tap);

			return Button;
		}

		/// <summary>
		/// A table: a card whose rows scroll sideways in the card when they are wider than it.
		/// </summary>
		private View CreateTable(MdTable Table, Context Context)
		{
			Grid Cells = new()
			{
				ColumnSpacing = 0,
				RowSpacing = 0
			};

			for (int i = 0; i < Table.Columns; i++)
				Cells.ColumnDefinitions.Add(new ColumnDefinition(i == Table.Columns - 1 ? GridLength.Star : GridLength.Auto));

			double Size = this.TextSize(Context) - 1;
			int RowIndex = 0;

			foreach (MdTableRow Row in Table.Rows)
			{
				Cells.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

				// Header rows are tinted, and other rows have a line above them.
				if (Row.IsHeader || RowIndex > 0)
				{
					BoxView Background = new()
					{
						VerticalOptions = Row.IsHeader ? LayoutOptions.Fill : LayoutOptions.Start,
						HeightRequest = Row.IsHeader ? -1 : 1
					};
					this.SetColor(Background, BoxView.ColorProperty, Row.IsHeader ? MarkdownColors.Chip : MarkdownColors.Line);
					Cells.Add(Background, 0, RowIndex);
					Microsoft.Maui.Controls.Grid.SetColumnSpan(Background, Math.Max(1, Table.Columns));
				}

				foreach (MdTableCell Cell in Row.Cells)
				{
					View Content;

					if (Cell.Runs is not null)
					{
						Label Label = new()
						{
							FontFamily = Row.IsHeader ? MarkdownFonts.Medium : MarkdownFonts.Body,
							FontSize = Size,
							LineHeight = this.metrics.LineHeight,
							LineBreakMode = LineBreakMode.WordWrap,
							MaximumWidthRequest = 280,
							HorizontalTextAlignment = ToTextAlignment(Cell.Alignment)
						};
						this.SetColor(Label, Label.TextColorProperty, Context.Muted ? MarkdownColors.Muted : MarkdownColors.Text);
						this.SetText(Label, Cell.Runs, Size, false);
						Content = ContractMarkViews.WithDetailButtons(Label, DetailMarksOf(Cell.Runs));
					}
					else
					{
						Content = this.CreateBlocks(Cell.Blocks ?? [], this.metrics.ListSpacing, Context);
						Content.MaximumWidthRequest = 320;
					}

					ContentView Host = new()
					{
						Padding = new Thickness(12, 10),
						Content = Content,
						HorizontalOptions = Cell.Alignment switch
						{
							MdAlignment.Center => LayoutOptions.Center,
							MdAlignment.End => LayoutOptions.End,
							_ => LayoutOptions.Fill
						}
					};

					Cells.Add(Host, Cell.Column, RowIndex);

					if (Cell.ColumnSpan > 1)
						Microsoft.Maui.Controls.Grid.SetColumnSpan(Host, Cell.ColumnSpan);
				}

				RowIndex++;
			}

			ScrollView Scroll = new()
			{
				Orientation = ScrollOrientation.Horizontal,
				Content = Cells
			};

			// A narrow table fills the card; a wide one scrolls sideways in it.
			Scroll.SizeChanged += (Sender, e) =>
			{
				if (Scroll.Width > 0 && Math.Abs(Cells.MinimumWidthRequest - Scroll.Width) > 0.5)
					Cells.MinimumWidthRequest = Scroll.Width;
			};

			Border Card = new()
			{
				StrokeThickness = 1,
				StrokeShape = new RoundRectangle { CornerRadius = 12 },
				Padding = 0,
				Content = Scroll
			};
			this.SetColor(Card, VisualElement.BackgroundColorProperty, MarkdownColors.Card);
			this.SetColor(Card, Border.StrokeProperty, MarkdownColors.Line);

			if (Table.Caption is null)
				return Card;

			Label Caption = new()
			{
				Text = Table.Caption,
				FontFamily = MarkdownFonts.Body,
				FontSize = this.metrics.SmallSize,
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.SetColor(Caption, Label.TextColorProperty, MarkdownColors.Muted);

			return new VerticalStackLayout
			{
				Spacing = 6,
				Children = { Card, Caption }
			};
		}

		#endregion

		#region Cards and footnotes

		private static Geometry EmbedIcon(MdEmbedKind Kind)
		{
			return Kind switch
			{
				MdEmbedKind.Token => Geometries.TokenPath,
				MdEmbedKind.Identity => Geometries.PersonPath,
				MdEmbedKind.Contract => Geometries.ContractPath,
				MdEmbedKind.Payment => Geometries.EDalerIconPath,
				MdEmbedKind.Chat => Geometries.PersonPath,
				MdEmbedKind.App => Geometries.TapPath,
				_ => Geometries.AttachmentPath
			};
		}

		/// <summary>
		/// A card for something the app can open, or a link that is a paragraph of its own. It is at least 56 high.
		/// </summary>
		private View CreateEmbed(MdEmbed Embed)
		{
			bool IsWeb = Embed.Kind == MdEmbedKind.Web;

			Microsoft.Maui.Controls.Shapes.Path Icon = new()
			{
				Data = EmbedIcon(Embed.Kind),
				Aspect = Stretch.Uniform,
				WidthRequest = 18,
				HeightRequest = 18,
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center
			};
			Icon.SetDynamicResource(Microsoft.Maui.Controls.Shapes.Path.FillProperty, IsWeb ? MarkdownColors.Text : MarkdownColors.Accent);

			Border Avatar = new()
			{
				WidthRequest = 36,
				HeightRequest = 36,
				StrokeThickness = 0,
				StrokeShape = new RoundRectangle { CornerRadius = 18 },
				VerticalOptions = LayoutOptions.Center,
				Content = Icon
			};
			Avatar.SetDynamicResource(VisualElement.BackgroundColorProperty, IsWeb ? MarkdownColors.Chip : MarkdownColors.AccentBackground);

			Label Title = new()
			{
				Text = Embed.Title,
				FontFamily = MarkdownFonts.Medium,
				FontSize = this.metrics.BodySize - 1,
				LineBreakMode = LineBreakMode.WordWrap,
				MaxLines = 2
			};
			Title.SetDynamicResource(Label.TextColorProperty, IsWeb ? MarkdownColors.Accent : MarkdownColors.Text);

			VerticalStackLayout Texts = new()
			{
				Spacing = 2,
				VerticalOptions = LayoutOptions.Center,
				Children = { Title }
			};

			if (!string.IsNullOrEmpty(Embed.Subtitle))
			{
				Label Subtitle = new()
				{
					Text = Embed.Subtitle,
					FontFamily = MarkdownFonts.Body,
					FontSize = this.metrics.SmallSize,
					LineBreakMode = LineBreakMode.TailTruncation,
					MaxLines = 1
				};
				Subtitle.SetDynamicResource(Label.TextColorProperty, MarkdownColors.Muted);
				Texts.Add(Subtitle);
			}

			Microsoft.Maui.Controls.Shapes.Path Chevron = new()
			{
				Data = Geometries.ArrowRightPath,
				Aspect = Stretch.Uniform,
				WidthRequest = 14,
				HeightRequest = 14,
				VerticalOptions = LayoutOptions.Center
			};
			Chevron.SetDynamicResource(Microsoft.Maui.Controls.Shapes.Path.FillProperty, MarkdownColors.Muted);

			Grid Layout = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				},
				ColumnSpacing = 12
			};
			Layout.Add(Avatar, 0, 0);
			Layout.Add(Texts, 1, 0);
			Layout.Add(Chevron, 2, 0);

			Border Card = new()
			{
				StrokeThickness = 1,
				StrokeShape = new RoundRectangle { CornerRadius = 12 },
				Padding = new Thickness(12, 8),
				MinimumHeightRequest = 56,
				Content = Layout
			};
			Card.SetDynamicResource(VisualElement.BackgroundColorProperty, MarkdownColors.Card);
			Card.SetDynamicResource(Border.StrokeProperty, MarkdownColors.Line);

			SemanticProperties.SetDescription(Card, string.IsNullOrEmpty(Embed.Subtitle) ? Embed.Title : Embed.Title + ", " + Embed.Subtitle);
			AutomationProperties.SetIsInAccessibleTree(Texts, false);
			AutomationProperties.SetIsInAccessibleTree(Avatar, false);
			AutomationProperties.SetIsInAccessibleTree(Chevron, false);

			Card.GestureRecognizers.Add(new TapGestureRecognizer
			{
				Command = this.linkCommand,
				CommandParameter = Embed.Uri
			});

			return Card;
		}

		private View CreateFootnotes(MdFootnotes Footnotes)
		{
			VerticalStackLayout Stack = new() { Spacing = this.metrics.ListSpacing };
			Stack.Add(this.CreateRule());

			Context Small = new(true, true);

			foreach (MdFootnote Footnote in Footnotes.Items)
			{
				Grid Row = new()
				{
					ColumnDefinitions =
					{
						new ColumnDefinition(GridLength.Auto),
						new ColumnDefinition(GridLength.Star)
					},
					ColumnSpacing = 8
				};

				Label Number = new()
				{
					Text = Footnote.Number.ToString(CultureInfo.CurrentCulture),
					FontFamily = MarkdownFonts.Bold,
					FontSize = this.metrics.SmallSize,
					MinimumWidthRequest = this.metrics.SmallSize,
					HorizontalTextAlignment = Microsoft.Maui.TextAlignment.End,
					VerticalOptions = LayoutOptions.Start
				};
				this.SetColor(Number, Label.TextColorProperty, MarkdownColors.Accent);

				Row.Add(Number, 0, 0);
				Row.Add(this.CreateBlocks(Footnote.Blocks, this.metrics.ListSpacing, Small), 1, 0);
				Stack.Add(Row);
			}

			return Stack;
		}

		#endregion
	}
}
