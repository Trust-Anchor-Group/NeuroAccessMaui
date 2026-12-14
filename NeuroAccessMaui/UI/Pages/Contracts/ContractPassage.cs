using System.Globalization;
using System.Text;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// An "In the contract" block: a heading, and lines of the template's own text. Under a value they are the sentences
	/// that use it, with the values filled in so far marked and the missing ones shown as blanks with their labels. Screen
	/// readers read the block as one text. Two blocks that show the same are equal, so a view is built again only when
	/// something changed.
	/// </summary>
	public sealed class ContractPassage : IEquatable<ContractPassage>
	{
		/// <summary>
		/// Everything the block shows, as one text, to compare blocks with.
		/// </summary>
		private readonly string key;

		/// <summary>
		/// Creates a block.
		/// </summary>
		/// <param name="Heading">The heading, such as "In the contract".</param>
		/// <param name="Lines">The lines under the heading.</param>
		/// <param name="SpokenText">What screen readers read for the whole block.</param>
		private ContractPassage(string Heading, IReadOnlyList<IReadOnlyList<ContractPassagePiece>> Lines, string SpokenText)
		{
			this.Heading = Heading;
			this.Lines = Lines;
			this.SpokenText = SpokenText;
			this.key = MakeKey(Heading, Lines);
		}

		/// <summary>
		/// The heading, such as "In the contract" or "In the contract, 2 places".
		/// </summary>
		public string Heading { get; }

		/// <summary>
		/// The lines under the heading, each one sentence, in pieces of text, values and blanks.
		/// </summary>
		public IReadOnlyList<IReadOnlyList<ContractPassagePiece>> Lines { get; }

		/// <summary>
		/// What screen readers read for the whole block: the heading, then the sentences, with each blank said as such.
		/// </summary>
		public string SpokenText { get; }

		/// <summary>
		/// Fills in sentences of a contract with the values the user has entered so far.
		/// </summary>
		/// <param name="Heading">The heading, such as "In the contract".</param>
		/// <param name="Sentences">The sentences.</param>
		/// <param name="ValueOf">Gets a parameter's value as the sentence shows it, or null or an empty string when it has
		/// none yet.</param>
		/// <param name="LabelOf">Gets the label a blank shows for a parameter without a value.</param>
		/// <param name="SpeakBlank">Gets what screen readers say for a blank, from its label.</param>
		/// <returns>The block.</returns>
		public static ContractPassage Fill(string Heading, IReadOnlyList<ContractSentence> Sentences, Func<string, string?> ValueOf,
			Func<string, string> LabelOf, Func<string, string> SpeakBlank)
		{
			List<IReadOnlyList<ContractPassagePiece>> Lines = new(Sentences.Count);
			List<string> Spoken = new(Sentences.Count);

			foreach (ContractSentence Sentence in Sentences)
			{
				List<ContractPassagePiece> Pieces = new(Sentence.Parts.Count);
				StringBuilder Speech = new();

				foreach (ContractSentencePart Part in Sentence.Parts)
				{
					if (Part.ParameterName is not string Name)
					{
						Pieces.Add(new ContractPassagePiece(Part.Text, ContractPassagePieceKind.Text));
						Speech.Append(Part.Text);
						continue;
					}

					string? Value = ValueOf(Name);

					if (string.IsNullOrWhiteSpace(Value))
					{
						string Label = LabelOf(Name);
						Pieces.Add(new ContractPassagePiece(Label, ContractPassagePieceKind.Blank, Name));
						Speech.Append(SpeakBlank(Label));
					}
					else
					{
						// A value on several lines is shown on one, as the contract's text runs it into the sentence.
						string Shown = string.Join(' ', Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
						Pieces.Add(new ContractPassagePiece(Shown, ContractPassagePieceKind.Value, Name));
						Speech.Append(Shown);
					}
				}

				Lines.Add(Pieces);
				Spoken.Add(Speech.ToString());
			}

			return new ContractPassage(Heading, Lines, Speak(Heading, Spoken));
		}

		/// <summary>
		/// Shortens a calculation's decimal tail only when the shorter amount represents the same floating-point
		/// value and the text pairs it with a currency. The contract still holds the exact value.
		/// </summary>
		/// <param name="Value">The calculated value.</param>
		/// <param name="Name">The calculated parameter.</param>
		/// <param name="Currency">The currency parameter.</param>
		/// <param name="Sentences">Where the value occurs.</param>
		/// <param name="Culture">The display culture.</param>
		/// <returns>The shorter amount, or null to keep the original text.</returns>
		internal static string? ShortAmount(decimal Value, string Name, string Currency,
			IReadOnlyList<ContractSentence> Sentences, CultureInfo Culture)
		{
			if (Value.Scale <= 15)
				return null;

			decimal Amount = decimal.Round(Value, 3);
			if (Amount == Value || (double)Amount != (double)Value)
				return null;

			foreach (ContractSentence Sentence in Sentences)
			{
				string? Previous = null;
				foreach (ContractSentencePart Part in Sentence.Parts)
				{
					if (!Part.IsParameter && string.IsNullOrWhiteSpace(Part.Text))
						continue;

					if ((Previous == Name && Part.ParameterName == Currency) || (Previous == Currency && Part.ParameterName == Name))
						return Amount.ToString("#,##0.00#", Culture);

					Previous = Part.ParameterName;
				}
			}

			return null;
		}

		/// <summary>
		/// Makes a block of plain text from the template, such as what a role does, one line for each line of the text.
		/// </summary>
		/// <param name="Heading">The heading, such as "In the contract".</param>
		/// <param name="Text">The text.</param>
		/// <returns>The block, or null when there is no text.</returns>
		public static ContractPassage? FromText(string Heading, string? Text)
		{
			if (string.IsNullOrWhiteSpace(Text))
				return null;

			List<IReadOnlyList<ContractPassagePiece>> Lines = [];
			List<string> Spoken = [];

			foreach (string Line in Text.Split('\n'))
			{
				string Trimmed = Line.Trim();
				if (Trimmed.Length == 0)
					continue;

				Lines.Add([new ContractPassagePiece(Trimmed, ContractPassagePieceKind.Text)]);
				Spoken.Add(Trimmed);
			}

			return new ContractPassage(Heading, Lines, Speak(Heading, Spoken));
		}

		/// <inheritdoc/>
		public bool Equals(ContractPassage? Other)
		{
			return Other is not null && string.Equals(this.key, Other.key, StringComparison.Ordinal);
		}

		/// <inheritdoc/>
		public override bool Equals(object? Obj)
		{
			return this.Equals(Obj as ContractPassage);
		}

		/// <inheritdoc/>
		public override int GetHashCode()
		{
			return StringComparer.Ordinal.GetHashCode(this.key);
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

		/// <summary>
		/// Writes everything a block shows as one text, with characters that never occur in a contract between the parts.
		/// </summary>
		/// <param name="Heading">The heading.</param>
		/// <param name="Lines">The lines.</param>
		/// <returns>The text.</returns>
		private static string MakeKey(string Heading, IReadOnlyList<IReadOnlyList<ContractPassagePiece>> Lines)
		{
			StringBuilder Key = new(Heading);

			foreach (IReadOnlyList<ContractPassagePiece> Line in Lines)
			{
				Key.Append('\u001E');

				foreach (ContractPassagePiece Piece in Line)
				{
					Key.Append((char)('0' + (int)Piece.Kind));
					Key.Append(Piece.Text);
					Key.Append('\u001F');
				}
			}

			return Key.ToString();
		}
	}
}
