using System.Globalization;
using System.Text;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Markdown;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UI.Controls
{
	/// <summary>
	/// Shows an "In the contract" block: a line down the left side, a heading, and the template's own text, with the values
	/// filled in so far marked and the missing ones shown as blanks, as on the contract's text. It is one text, so screen
	/// readers read it as one block, with each blank said as such. It is hidden while there is nothing to show.
	/// </summary>
	/// <remarks>
	/// An encrypted value, a value that isn't saved in the contract, a value from a signer's ID and a place get the marks
	/// they have on the contract's text when <see cref="MarkOf"/> tells them apart: spans with the tint of their kind, and a
	/// place underlined too. A tap on a mark opens the sheet about its detail, or the map for a place, and screen readers
	/// reach each mark through a button after the text.
	/// </remarks>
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
		/// Identifies the <see cref="MarkOf"/> bindable property.
		/// </summary>
		public static readonly BindableProperty MarkOfProperty = BindableProperty.Create(
			nameof(MarkOf),
			typeof(Func<string, ContractDetailMark>),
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
		/// The text, with the buttons screen readers use for its marks after it.
		/// </summary>
		private readonly Grid layout;

		/// <summary>
		/// What is shown next to the line down the left side: the label, or the label with the buttons for its marks.
		/// </summary>
		private View shownText;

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

			this.layout = new()
			{
				ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)]
			};
			this.layout.SetDynamicResource(Grid.ColumnSpacingProperty, "SmallSpacing");
			this.layout.Add(Rule, 0, 0);
			this.layout.Add(this.text, 1, 0);
			this.shownText = this.text;

			this.Content = this.layout;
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
		/// Finds how a value in the block is marked, by its parameter's name, such as an encrypted value or a place, or null
		/// when values aren't marked.
		/// </summary>
		public Func<string, ContractDetailMark?>? MarkOf
		{
			get => (Func<string, ContractDetailMark?>?)this.GetValue(MarkOfProperty);
			set => this.SetValue(MarkOfProperty, value);
		}

		/// <summary>
		/// Shows the block again when it, or how its values are marked, changes.
		/// </summary>
		private static void OnPassageChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			if (Bindable is ContractPassageView View)
				View.Show(View.Passage);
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
				this.ShowText([]);
				this.text.ClearValue(Label.FormattedTextProperty);
				this.text.ClearValue(SemanticProperties.DescriptionProperty);
				return;
			}

			Func<string, ContractDetailMark?>? Find = this.MarkOf;
			List<ContractDetailMark> Marks = [];
			List<string> Spoken = new(Passage.Lines.Count);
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
				StringBuilder Speech = new();

				foreach (ContractPassagePiece Piece in Sentence)
				{
					ContractDetailMark? Mark = MarkOfPiece(Piece, Find);

					if (Mark is null)
					{
						Formatted.Spans.Add(CreateSpan(Piece));
						Speech.Append(Piece.Kind == ContractPassagePieceKind.Blank
							? ServiceRef.Localizer[nameof(AppResources.ContractBlankSpoken), Piece.Text].Value
							: Piece.Text);
						continue;
					}

					// A place shows its coordinates as the sentence writes them, as other values do.
					string Shown = Mark.ShowsValue || Mark.Kind == ContractDetailMarkKind.Geo ? Piece.Text : Mark.Text;
					Span Marked = new() { Text = Shown };
					ContractMarkViews.StyleSpan(Marked, Mark);
					Formatted.Spans.Add(Marked);

					Speech.Append(Shown);
					Marks.Add(Mark);
				}

				Spoken.Add(Speech.ToString());
			}

			this.text.FormattedText = Formatted;

			// Without marks, the block reads as the passage has it, with each blank said as such.
			SemanticProperties.SetDescription(this.text, Marks.Count == 0 ? Passage.SpokenText : Speak(Passage.Heading, Spoken));

			this.ShowText(Marks);
			this.IsVisible = true;
		}

		/// <summary>
		/// Finds how a piece of the block is marked. A piece of the template's own text, and a plain value or a blank, has no
		/// mark of its own.
		/// </summary>
		/// <param name="Piece">The piece.</param>
		/// <param name="Find">Finds how a value is marked, by its parameter's name, or null.</param>
		/// <returns>The mark, or null.</returns>
		private static ContractDetailMark? MarkOfPiece(ContractPassagePiece Piece, Func<string, ContractDetailMark?>? Find)
		{
			if (Find is null || Piece.Kind == ContractPassagePieceKind.Text || Piece.ParameterName is not string Name)
				return null;

			ContractDetailMark? Mark = Find(Name);
			return Mark is not null && Mark.IsMarked ? Mark : null;
		}

		/// <summary>
		/// Puts the label next to the line down the left side, with the buttons screen readers use for its marks under it, if
		/// it has any. The buttons shown before let go of their platform views.
		/// </summary>
		/// <param name="Marks">The marks in the label, one for each place, in order.</param>
		private void ShowText(IReadOnlyList<ContractDetailMark> Marks)
		{
			if (Marks.Count == 0 && ReferenceEquals(this.shownText, this.text))
				return;

			// The label leaves the stack it was in before it goes in again.
			if (this.shownText is VerticalStackLayout OldStack)
			{
				OldStack.Remove(this.text);
				this.layout.Remove(OldStack);
				OldStack.DisconnectHandlers();
			}
			else
				this.layout.Remove(this.text);

			this.shownText = ContractMarkViews.WithDetailButtons(this.text, Marks);
			this.layout.Add(this.shownText, 1, 0);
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

		/// <summary>
		/// Joins the heading and the sentences into what screen readers read. A sentence without a full stop at its end gets
		/// one, so the reader pauses between sentences.
		/// </summary>
		/// <param name="Heading">The heading.</param>
		/// <param name="Sentences">The sentences, as they are spoken.</param>
		/// <returns>The text to read.</returns>
		private static string Speak(string Heading, IReadOnlyList<string> Sentences)
		{
			StringBuilder Text = new(Heading);

			for (int i = 0; i < Sentences.Count; i++)
			{
				Text.Append(i == 0 ? ": " : " ");
				Text.Append(Sentences[i]);

				if (Sentences[i].Length > 0 && char.IsLetterOrDigit(Sentences[i][^1]))
					Text.Append('.');
			}

			return Text.ToString();
		}
	}
}
