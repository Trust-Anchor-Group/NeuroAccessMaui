using System.Globalization;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UI.Controls
{
	/// <summary>
	/// Shows an "In the contract" block: a line down the left side, a heading, and the template's own text, with the values
	/// filled in so far marked and the missing ones shown as blanks, as on the contract's text. It is one text, so screen
	/// readers read it as one block, with each blank said as such. It is hidden while there is nothing to show.
	/// </summary>
	public class ContractPassageView : ContentView
	{
		/// <summary>
		/// Identifies the <see cref="Passage"/> bindable property.
		/// </summary>
		public static readonly BindableProperty PassageProperty = BindableProperty.Create(
			nameof(Passage),
			typeof(ContractPassage),
			typeof(ContractPassageView),
			null,
			propertyChanged: OnPassageChanged);

		/// <summary>
		/// A space that doesn't break, around a marked value or a blank, so its tint reaches past the text.
		/// </summary>
		private const string pad = "\u00A0";

		/// <summary>
		/// The one label that holds the heading and the sentences.
		/// </summary>
		private readonly Label text;

		/// <summary>
		/// Creates an empty block, which shows once it has a passage.
		/// </summary>
		public ContractPassageView()
		{
			// An empty view stretches to the text's height, where a BoxView would ask for a height of its own.
			ContentView Rule = new()
			{
				VerticalOptions = LayoutOptions.Fill
			};
			Rule.SetDynamicResource(WidthRequestProperty, "BoldStrokeThickness");
			Rule.SetDynamicResource(BackgroundColorProperty, "ButtonAccessSecondarybgWL");
			AutomationProperties.SetIsInAccessibleTree(Rule, false);

			this.text = new Label
			{
				FontFamily = "HaasGroteskRegular",
				LineBreakMode = LineBreakMode.WordWrap,
				LineHeight = 1.3,
				VerticalOptions = LayoutOptions.Center
			};
			this.text.SetDynamicResource(Label.FontSizeProperty, "FontSizeSm");
			this.text.SetDynamicResource(Label.TextColorProperty, "TintGreyContentWL");

			Grid Layout = new()
			{
				ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)]
			};
			Layout.SetDynamicResource(Grid.ColumnSpacingProperty, "SmallSpacing");
			Layout.Add(Rule, 0, 0);
			Layout.Add(this.text, 1, 0);

			this.Content = Layout;
			this.IsVisible = false;
		}

		/// <summary>
		/// The block to show, or null to hide it.
		/// </summary>
		public ContractPassage? Passage
		{
			get => (ContractPassage?)this.GetValue(PassageProperty);
			set => this.SetValue(PassageProperty, value);
		}

		/// <summary>
		/// Shows a new block when it changes.
		/// </summary>
		private static void OnPassageChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			if (Bindable is ContractPassageView View)
				View.Show(NewValue as ContractPassage);
		}

		/// <summary>
		/// Writes the block into the label: the heading in small capitals, then each sentence on a line of its own.
		/// </summary>
		/// <param name="Passage">The block, or null to hide it.</param>
		private void Show(ContractPassage? Passage)
		{
			if (Passage is null)
			{
				this.IsVisible = false;
				this.text.ClearValue(Label.FormattedTextProperty);
				this.text.ClearValue(SemanticProperties.DescriptionProperty);
				return;
			}

			FormattedString Formatted = new();

			Span Heading = new()
			{
				Text = Passage.Heading.ToUpper(CultureInfo.CurrentCulture),
				FontFamily = "HaasGroteskMedium"
			};
			Heading.SetDynamicResource(Span.FontSizeProperty, "FontSizeXs");
			Heading.SetDynamicResource(Span.TextColorProperty, "ContentSecondaryWL");
			Formatted.Spans.Add(Heading);

			foreach (IReadOnlyList<ContractPassagePiece> Sentence in Passage.Lines)
			{
				Formatted.Spans.Add(new Span { Text = "\n" });

				foreach (ContractPassagePiece Piece in Sentence)
					Formatted.Spans.Add(CreateSpan(Piece));
			}

			this.text.FormattedText = Formatted;
			SemanticProperties.SetDescription(this.text, Passage.SpokenText);
			this.IsVisible = true;
		}

		/// <summary>
		/// Makes the span for a piece of a sentence. A value is marked on the main colour's tint, and a blank shows its label
		/// on the warning tint, as missing values do on the contract's text.
		/// </summary>
		/// <param name="Piece">The piece.</param>
		/// <returns>The span.</returns>
		private static Span CreateSpan(ContractPassagePiece Piece)
		{
			Span Result = new() { Text = Piece.Text };

			switch (Piece.Kind)
			{
				case ContractPassagePieceKind.Value:
					Result.Text = pad + Piece.Text + pad;
					Result.FontFamily = "HaasGroteskBold";
					Result.SetDynamicResource(Span.TextColorProperty, "TintTealContentWL");
					Result.SetDynamicResource(Span.BackgroundColorProperty, "TintTealbgWL");
					break;

				case ContractPassagePieceKind.Blank:
					Result.Text = pad + Piece.Text + pad;
					Result.FontFamily = "HaasGroteskMedium";
					Result.SetDynamicResource(Span.TextColorProperty, "TnPWarningContentWL");
					Result.SetDynamicResource(Span.BackgroundColorProperty, "TnPWarningbgWL");
					break;
			}

			return Result;
		}
	}
}
