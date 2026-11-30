using System.ComponentModel;
using System.Text;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Controls.Markdown;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// Draws an <see cref="XmlLineItem"/>, its binding context: a row of the text of XML in a monospace font, with the
	/// line's number in a gutter on its first row and the text beside it, so the rows of a long line line up. The text is in
	/// the colours of XML, or plain for a long line, with the matches of a search marked, long values as chips and short
	/// lines wrapped with a hanging indent. A row with a chip is at least as tall as a tap target. The line of the part that
	/// was open in the details is tinted, with a teal bar at its start.
	/// </summary>
	public class XmlLineView : ContentView
	{
		private readonly Label gutterLabel;
		private readonly Label textLabel;
		private readonly Grid line;
		private readonly BoxView tint;
		private readonly BoxView bar;
		private XmlLineItem? item;

		/// <summary>
		/// Creates the view of a row.
		/// </summary>
		public XmlLineView()
		{
			this.gutterLabel = new Label
			{
				FontFamily = MarkdownFonts.Monospace,
				LineBreakMode = LineBreakMode.NoWrap,
				Padding = new Thickness(8, 0, 0, 0)
			};
			this.gutterLabel.SetDynamicResource(Label.FontSizeProperty, XmlView.CodeFontSizeKey);
			this.gutterLabel.SetDynamicResource(Label.TextColorProperty, "XmlLineNumberWL");
			AutomationProperties.SetIsInAccessibleTree(this.gutterLabel, false);

			this.textLabel = new Label
			{
				FontFamily = MarkdownFonts.Monospace,
				LineBreakMode = LineBreakMode.CharacterWrap,
				Padding = new Thickness(0, 0, 8, 0)
			};
			this.textLabel.SetDynamicResource(Label.FontSizeProperty, XmlView.CodeFontSizeKey);
			AutomationProperties.SetIsInAccessibleTree(this.textLabel, false);

			this.line = new Grid
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				VerticalOptions = LayoutOptions.Center
			};
			this.line.Add(this.gutterLabel, 0, 0);
			this.line.Add(this.textLabel, 1, 0);

			this.tint = new BoxView { IsVisible = false };
			this.tint.SetDynamicResource(BoxView.ColorProperty, "XmlLineHighlightWL");
			AutomationProperties.SetIsInAccessibleTree(this.tint, false);

			this.bar = new BoxView
			{
				HorizontalOptions = LayoutOptions.Start,
				IsVisible = false
			};
			this.bar.SetDynamicResource(WidthRequestProperty, "XmlLineMarkWidth");
			this.bar.SetDynamicResource(BoxView.ColorProperty, "XmlLineMarkWL");
			AutomationProperties.SetIsInAccessibleTree(this.bar, false);

			this.Content = new Grid
			{
				Children = { this.tint, this.bar, this.line }
			};
		}

		/// <inheritdoc/>
		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();

			if (this.item is not null)
				this.item.PropertyChanged -= this.Item_PropertyChanged;

			this.item = this.BindingContext as XmlLineItem;

			if (this.item is not null)
				this.item.PropertyChanged += this.Item_PropertyChanged;

			this.Render();
		}

		/// <summary>
		/// Draws the row again when its marks, its tint or the width of its rows change.
		/// </summary>
		private void Item_PropertyChanged(object? Sender, PropertyChangedEventArgs e)
		{
			this.Render();
		}

		/// <summary>
		/// Draws the row: the gutter, and a span for each piece, in its colour, with its search mark. A chip is tinted.
		/// </summary>
		private void Render()
		{
			XmlLineItem? Row = this.item;

			this.tint.IsVisible = Row?.IsHighlighted ?? false;
			this.bar.IsVisible = this.tint.IsVisible;

			if (Row is null)
			{
				this.gutterLabel.Text = null;
				this.textLabel.FormattedText = null;
				SemanticProperties.SetDescription(this, null);
				SemanticProperties.SetHint(this, null);
				return;
			}

			this.gutterLabel.Text = Row.Gutter;
			this.MinimumHeightRequest = Row.HasChip ? TemplatedButton.MinimumTouchSize : -1;

			FormattedString Text = new();
			StringBuilder Spoken = new();

			if (Row.IsFirst)
				Spoken.Append(Row.Number).Append(' ');

			foreach (XmlTextToken Token in Row.Layout())
			{
				Span Piece = new() { Text = Token.Text };
				Spoken.Append(Token.Kind == XmlTokenKind.LineNumber ? " " : Token.Text);

				if (Token.Kind == XmlTokenKind.Fold)
				{
					Piece.SetDynamicResource(Span.TextColorProperty, TintKeys.Content(Tint.Blue));
					Piece.SetDynamicResource(Span.BackgroundColorProperty, TintKeys.Background(Tint.Blue));
				}
				else
				{
					Piece.SetDynamicResource(Span.TextColorProperty, ColourKey(Token.Kind));

					if (Token.Kind == XmlTokenKind.Comment)
						Piece.FontAttributes = FontAttributes.Italic;
				}

				if (Token.Mark != XmlMarkKind.None)
				{
					Piece.SetDynamicResource(Span.BackgroundColorProperty,
						Token.Mark == XmlMarkKind.Current ? "XmlSearchCurrentWL" : "XmlSearchMarkWL");
				}

				Text.Spans.Add(Piece);
			}

			this.textLabel.FormattedText = Text;
			// The row is read as one, with its number, as the row is what a tap or a long press acts on.
			SemanticProperties.SetDescription(this, Spoken.ToString());
			SemanticProperties.SetHint(this, Row.Hint);
		}

		/// <summary>
		/// Gets the theme key of the colour of a kind of piece of XML.
		/// </summary>
		/// <param name="Kind">The kind of piece.</param>
		/// <returns>The key.</returns>
		private static string ColourKey(XmlTokenKind Kind)
		{
			return Kind switch
			{
				XmlTokenKind.Element => "XmlElementWL",
				XmlTokenKind.AttributeName => "XmlAttributeNameWL",
				XmlTokenKind.AttributeValue => "XmlAttributeValueWL",
				XmlTokenKind.Comment => "XmlCommentWL",
				XmlTokenKind.LineNumber => "XmlLineNumberWL",
				_ => "XmlTextWL"
			};
		}
	}
}
