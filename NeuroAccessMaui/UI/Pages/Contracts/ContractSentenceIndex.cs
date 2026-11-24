using System.Xml;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// The sentences of a contract's text that use parameters, found once for a template, so the sentences around a value
	/// can be shown while the user fills it in. Only paragraphs are read, also those inside sections. Lists, tables and
	/// headings are left out. The text is read from its XML form, so the class needs nothing but .NET.
	/// </summary>
	public sealed class ContractSentenceIndex
	{
		private readonly Dictionary<string, IReadOnlyList<ContractSentence>> byParameter;

		/// <summary>
		/// Creates an index.
		/// </summary>
		/// <param name="ByParameter">The sentences that use each parameter, by the parameter's name.</param>
		/// <param name="ReferencedNames">Every parameter the text uses anywhere, each once.</param>
		/// <param name="SentenceCount">How many sentences use parameters.</param>
		private ContractSentenceIndex(Dictionary<string, IReadOnlyList<ContractSentence>> ByParameter,
			IReadOnlyList<string> ReferencedNames, int SentenceCount)
		{
			this.byParameter = ByParameter;
			this.ReferencedNames = ReferencedNames;
			this.SentenceCount = SentenceCount;
		}

		/// <summary>
		/// An index of a text that has no sentences with parameters.
		/// </summary>
		public static ContractSentenceIndex Empty { get; } =
			new(new Dictionary<string, IReadOnlyList<ContractSentence>>(StringComparer.Ordinal), [], 0);

		/// <summary>
		/// Every parameter the text uses anywhere, also in lists, tables and headings, each once, in reading order.
		/// </summary>
		public IReadOnlyList<string> ReferencedNames { get; }

		/// <summary>
		/// How many sentences in the text's paragraphs use parameters.
		/// </summary>
		public int SentenceCount { get; }

		/// <summary>
		/// If any sentence uses a parameter.
		/// </summary>
		public bool HasSentences => this.SentenceCount > 0;

		/// <summary>
		/// Gets the sentences that use a parameter, in reading order. A sentence that uses the parameter twice is listed once.
		/// </summary>
		/// <param name="ParameterName">The parameter's name.</param>
		/// <returns>The sentences, or none when the text's paragraphs don't use the parameter.</returns>
		public IReadOnlyList<ContractSentence> GetSentences(string ParameterName)
		{
			return this.byParameter.TryGetValue(ParameterName, out IReadOnlyList<ContractSentence>? Sentences) ? Sentences : [];
		}

		/// <summary>
		/// Counts the parameters the text uses that are blanks, each once, however often the text uses it.
		/// </summary>
		/// <param name="IsBlank">Checks if a parameter, by its name, is a blank to count. The caller leaves out values the
		/// user can't fill in, such as those from signers' IDs or from other contracts.</param>
		/// <returns>How many blanks the text has.</returns>
		public int CountBlanks(Func<string, bool> IsBlank)
		{
			int Count = 0;

			foreach (string Name in this.ReferencedNames)
			{
				if (IsBlank(Name))
					Count++;
			}

			return Count;
		}

		/// <summary>
		/// Splits the name of a value from another contract, such as "Ref.Price", into the name of the parameter that refers
		/// to that contract and the value's name there, at the first point, as the contract library reads it.
		/// </summary>
		/// <param name="Name">The name as the text uses it.</param>
		/// <param name="Reference">The name of the parameter that refers to the other contract, such as "Ref".</param>
		/// <param name="Inner">The value's name in the other contract, such as "Price".</param>
		/// <returns>If the name has a point with a name on both sides.</returns>
		public static bool TrySplitReference(string Name, out string Reference, out string Inner)
		{
			int i = Name.IndexOf('.');

			if (i <= 0 || i >= Name.Length - 1)
			{
				Reference = string.Empty;
				Inner = string.Empty;
				return false;
			}

			Reference = Name[..i];
			Inner = Name[(i + 1)..];
			return true;
		}

		/// <summary>
		/// Gets the last part of a name with points, such as "Price" for "Ref.Price", to show instead of the whole name.
		/// </summary>
		/// <param name="Name">The name.</param>
		/// <returns>The part after the last point, or the name itself when it has none.</returns>
		public static string LastNamePart(string Name)
		{
			int i = Name.LastIndexOf('.');
			return i >= 0 && i < Name.Length - 1 ? Name[(i + 1)..] : Name;
		}

		/// <summary>
		/// Finds the sentences of a contract's text, from the text in its XML form, as the contract library writes it.
		/// </summary>
		/// <param name="TextXml">The text as XML, or null when the contract has none.</param>
		/// <returns>The index. A missing or broken text gives an index without sentences.</returns>
		public static ContractSentenceIndex Parse(string? TextXml)
		{
			if (string.IsNullOrWhiteSpace(TextXml))
				return Empty;

			// Spaces are kept, since the space between two values is a text of its own.
			XmlDocument Doc = new() { XmlResolver = null, PreserveWhitespace = true };
			try
			{
				Doc.LoadXml(TextXml);
			}
			catch (XmlException)
			{
				return Empty;
			}

			if (Doc.DocumentElement is not XmlElement Root)
				return Empty;

			List<ContractSentence> Sentences = [];
			ReadBlocks(Root, Sentences);

			Dictionary<string, List<ContractSentence>> ByName = new(StringComparer.Ordinal);
			foreach (ContractSentence Sentence in Sentences)
			{
				foreach (string Name in Sentence.ParameterNames)
				{
					if (!ByName.TryGetValue(Name, out List<ContractSentence>? ForName))
					{
						ForName = [];
						ByName[Name] = ForName;
					}

					ForName.Add(Sentence);
				}
			}

			Dictionary<string, IReadOnlyList<ContractSentence>> ByParameter = new(StringComparer.Ordinal);
			foreach (KeyValuePair<string, List<ContractSentence>> Entry in ByName)
				ByParameter[Entry.Key] = Entry.Value;

			List<string> Referenced = [];
			FindReferences(Root, Referenced, new HashSet<string>(StringComparer.Ordinal));

			return new ContractSentenceIndex(ByParameter, Referenced, Sentences.Count);
		}

		/// <summary>
		/// Reads the paragraphs among a list of blocks, and those in the sections among them.
		/// </summary>
		/// <param name="Container">The element that holds the blocks: the text itself, or a section's body.</param>
		/// <param name="Sentences">Gets the sentences that use parameters.</param>
		private static void ReadBlocks(XmlElement Container, List<ContractSentence> Sentences)
		{
			foreach (XmlNode Node in Container.ChildNodes)
			{
				if (Node is not XmlElement Block)
					continue;

				if (Block.LocalName == "paragraph")
					ReadParagraph(Block, Sentences);
				else if (Block.LocalName == "section")
				{
					foreach (XmlNode Part in Block.ChildNodes)
					{
						if (Part is XmlElement Body && Body.LocalName == "body")
							ReadBlocks(Body, Sentences);
					}
				}
			}
		}

		/// <summary>
		/// Splits a paragraph into sentences, at the end of the paragraph, at a line break, and where
		/// <see cref="EndsSentence"/> finds that a full stop, question mark or exclamation mark ends one.
		/// </summary>
		/// <param name="Paragraph">The paragraph.</param>
		/// <param name="Sentences">Gets the sentences that use parameters.</param>
		private static void ReadParagraph(XmlElement Paragraph, List<ContractSentence> Sentences)
		{
			// A null token is a line break.
			List<ContractSentencePart?> Tokens = [];
			Flatten(Paragraph, Tokens);

			List<ContractSentencePart> Current = [];

			for (int i = 0; i < Tokens.Count; i++)
			{
				if (Tokens[i] is not ContractSentencePart Token)
				{
					AddSentence(Current, Sentences);
					continue;
				}

				if (Token.IsParameter)
				{
					Current.Add(Token);
					continue;
				}

				string Text = Token.Text;
				int Start = 0;

				for (int j = 0; j < Text.Length; j++)
				{
					if (!IsSentenceEnd(Text[j]))
						continue;

					int End = j + 1;
					while (End < Text.Length && IsCloser(Text[End]))
						End++;

					if (EndsSentence(Tokens, i, Text, j, End))
					{
						Current.Add(ContractSentencePart.ForText(Text[Start..End]));
						AddSentence(Current, Sentences);
						Start = End;
					}

					j = End - 1;
				}

				if (Start < Text.Length)
					Current.Add(ContractSentencePart.ForText(Text[Start..]));
			}

			AddSentence(Current, Sentences);
		}

		/// <summary>
		/// Lists a paragraph's text, parameters and line breaks in reading order, through bold, italic and other formatting.
		/// </summary>
		/// <param name="Node">The paragraph, or an element inside it.</param>
		/// <param name="Tokens">Gets the parts. A line break is added as null.</param>
		private static void Flatten(XmlNode Node, List<ContractSentencePart?> Tokens)
		{
			foreach (XmlNode Child in Node.ChildNodes)
			{
				if (Child is XmlCharacterData Data && Child is not XmlComment)
				{
					// Text is written inside text elements. Anything between elements is only layout of the XML.
					if (Node is XmlElement Parent && Parent.LocalName == "text")
						Tokens.Add(ContractSentencePart.ForText(Data.Value ?? string.Empty));
				}
				else if (Child is XmlElement Element)
				{
					if (Element.LocalName == "parameter")
					{
						string Name = Element.GetAttribute("name");
						if (Name.Length > 0)
							Tokens.Add(ContractSentencePart.ForParameter(Name));
					}
					else if (Element.LocalName == "lineBreak")
						Tokens.Add(null);
					else
						Flatten(Element, Tokens);
				}
			}
		}

		/// <summary>
		/// Checks if a full stop, question mark or exclamation mark ends its sentence. It does when a space, a line break or
		/// the end of the paragraph follows, and the next word doesn't start with a small letter. A full stop doesn't end one
		/// after an abbreviation or an ordinal number either, see <see cref="IsAbbreviation"/>. When in doubt the sentence
		/// goes on, since a longer sentence still has every word it needs.
		/// </summary>
		/// <param name="Tokens">The paragraph's parts.</param>
		/// <param name="Index">Where the text with the mark is among the parts.</param>
		/// <param name="Text">The text with the mark.</param>
		/// <param name="Mark">Where the mark is in the text.</param>
		/// <param name="End">Where the sentence would end in the text: after the mark and any closing quotes or brackets.</param>
		/// <returns>If the sentence ends there.</returns>
		private static bool EndsSentence(List<ContractSentencePart?> Tokens, int Index, string Text, int Mark, int End)
		{
			bool SpaceFollows = End < Text.Length ? char.IsWhiteSpace(Text[End]) : SpaceOrEndFollows(Tokens, Index + 1);
			if (!SpaceFollows)
				return false;

			if (char.IsLower(NextWordStart(Tokens, Index, Text, End)))
				return false;

			return Text[Mark] != '.' || !IsAbbreviation(WordBefore(Text, Mark));
		}

		/// <summary>
		/// Checks if a space, a line break or the end of the paragraph comes next, from a part on.
		/// </summary>
		/// <param name="Tokens">The paragraph's parts.</param>
		/// <param name="Index">Where the next part is.</param>
		/// <returns>If a space or the end comes next. Not when a parameter does, as in "No.[%Number]".</returns>
		private static bool SpaceOrEndFollows(List<ContractSentencePart?> Tokens, int Index)
		{
			for (int i = Index; i < Tokens.Count; i++)
			{
				if (Tokens[i] is not ContractSentencePart Token)
					return true;

				if (Token.IsParameter)
					return false;

				if (Token.Text.Length > 0)
					return char.IsWhiteSpace(Token.Text[0]);
			}

			return true;
		}

		/// <summary>
		/// Finds the first letter or digit of the next word, past spaces, quotes and brackets, also in the parts after the
		/// text.
		/// </summary>
		/// <param name="Tokens">The paragraph's parts.</param>
		/// <param name="Index">Where the text is among the parts.</param>
		/// <param name="Text">The text.</param>
		/// <param name="From">Where to start looking in the text.</param>
		/// <returns>The letter or digit, or a null character when a parameter, a line break or the end of the paragraph
		/// comes first.</returns>
		private static char NextWordStart(List<ContractSentencePart?> Tokens, int Index, string Text, int From)
		{
			for (int k = From; k < Text.Length; k++)
			{
				if (char.IsLetterOrDigit(Text[k]))
					return Text[k];
			}

			for (int i = Index + 1; i < Tokens.Count; i++)
			{
				if (Tokens[i] is not ContractSentencePart Token || Token.IsParameter)
					return '\0';

				foreach (char Ch in Token.Text)
				{
					if (char.IsLetterOrDigit(Ch))
						return Ch;
				}
			}

			return '\0';
		}

		/// <summary>
		/// Gets the word right before a mark, without quotes or brackets in front of it.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <param name="Mark">Where the mark is in the text.</param>
		/// <returns>The word, or an empty string when a space or a parameter comes right before the mark.</returns>
		private static string WordBefore(string Text, int Mark)
		{
			int Start = Mark;
			while (Start > 0 && !char.IsWhiteSpace(Text[Start - 1]))
				Start--;

			while (Start < Mark && !char.IsLetterOrDigit(Text[Start]))
				Start++;

			return Text[Start..Mark];
		}

		/// <summary>
		/// Checks if the word before a full stop makes it an abbreviation or an ordinal number rather than the end of a
		/// sentence: a word with a point inside, as in "e.g." or "t.ex.", a short word in small letters, as in "inkl." or
		/// "zzgl.", or a number of one or two digits, as in "1. Mai".
		/// </summary>
		/// <param name="Word">The word before the full stop.</param>
		/// <returns>If the full stop doesn't end the sentence.</returns>
		private static bool IsAbbreviation(string Word)
		{
			if (Word.Length == 0)
				return false;

			if (Word.Contains('.'))
				return true;

			if (Word.Length <= 2 && Word.All(char.IsDigit))
				return true;

			return Word.Length <= 4 && Word.All(Ch => char.IsLetter(Ch) && char.IsLower(Ch));
		}

		/// <summary>
		/// Adds the parts gathered so far as a sentence, when it uses a parameter, and starts a new one.
		/// </summary>
		/// <param name="Current">The parts gathered so far. They are cleared.</param>
		/// <param name="Sentences">The sentences found so far.</param>
		private static void AddSentence(List<ContractSentencePart> Current, List<ContractSentence> Sentences)
		{
			ContractSentence? Sentence = ContractSentence.Create(Current);
			Current.Clear();

			if (Sentence is not null && Sentence.ParameterNames.Count > 0)
				Sentences.Add(Sentence);
		}

		/// <summary>
		/// Lists every parameter used anywhere under an element, each once, in reading order.
		/// </summary>
		/// <param name="Node">The element.</param>
		/// <param name="Names">Gets the names.</param>
		/// <param name="Seen">The names already listed.</param>
		private static void FindReferences(XmlNode Node, List<string> Names, HashSet<string> Seen)
		{
			foreach (XmlNode Child in Node.ChildNodes)
			{
				if (Child is not XmlElement Element)
					continue;

				if (Element.LocalName == "parameter")
				{
					string Name = Element.GetAttribute("name");
					if (Name.Length > 0 && Seen.Add(Name))
						Names.Add(Name);
				}
				else
					FindReferences(Element, Names, Seen);
			}
		}

		/// <summary>
		/// Checks if a character ends a sentence.
		/// </summary>
		/// <param name="Ch">The character.</param>
		/// <returns>If it is a full stop, a question mark or an exclamation mark.</returns>
		private static bool IsSentenceEnd(char Ch)
		{
			return Ch is '.' or '!' or '?';
		}

		/// <summary>
		/// Checks if a character closes a quote or a bracket, which belongs to the sentence before it.
		/// </summary>
		/// <param name="Ch">The character.</param>
		/// <returns>If it closes a quote or a bracket.</returns>
		private static bool IsCloser(char Ch)
		{
			return Ch is '"' or '\'' or ')' or ']' or '\u201D' or '\u2019' or '\u00BB';
		}
	}
}
