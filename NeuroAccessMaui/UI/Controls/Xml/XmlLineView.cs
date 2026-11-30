using System.ComponentModel;
using NeuroAccessMaui.UI.Controls.Markdown;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// Draws an <see cref="XmlLineItem"/>, its binding context: the line's number in the gutter and its text in a monospace
	/// font, in the colours of XML, with the matches of a search marked and long lines wrapped with a hanging indent. The
	/// line of the part that was open in the details is tinted, with a teal bar at its start.
	/// </summary>
	public class XmlLineView : ContentView
	{
		private readonly Label textLabel;
		private readonly BoxView tint;
		private readonly BoxView bar;
		private XmlLineItem? item;

		/// <summary>
		/// Creates the view of a line.
		/// </summary>
		public XmlLineView()
		{
			this.textLabel = new Label
			{
				FontFamily = MarkdownFonts.Monospace,
				LineBreakMode = LineBreakMode.CharacterWrap,
				Padding = new Thickness(8, 0)
			};
			this.textLabel.SetDynamicResource(Label.FontSizeProperty, XmlView.CodeFontSizeKey);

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
				Children = { this.tint, this.bar, this.textLabel }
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
		/// Draws the line again when its marks, its tint or the width of its rows change.
		/// </summary>
		private void Item_PropertyChanged(object? Sender, PropertyChangedEventArgs e)
		{
			this.Render();
		}

		/// <summary>
		/// Draws the line: a span for each piece, in its colour, with its search mark.
		/// </summary>
		private void Render()
		{
			XmlLineItem? Line = this.item;

			this.tint.IsVisible = Line?.IsHighlighted ?? false;
			this.bar.IsVisible = this.tint.IsVisible;

			if (Line is null)
			{
				this.textLabel.FormattedText = null;
				return;
			}

			FormattedString Text = new();

			foreach (XmlTextToken Token in Line.Layout())
			{
				Span Piece = new() { Text = Token.Text };
				Piece.SetDynamicResource(Span.TextColorProperty, ColourKey(Token.Kind));

				if (Token.Kind == XmlTokenKind.Comment)
					Piece.FontAttributes = FontAttributes.Italic;

				if (Token.Mark != XmlMarkKind.None)
				{
					Piece.SetDynamicResource(Span.BackgroundColorProperty,
						Token.Mark == XmlMarkKind.Current ? "XmlSearchCurrentWL" : "XmlSearchMarkWL");
				}

				Text.Spans.Add(Piece);
			}

			this.textLabel.FormattedText = Text;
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
