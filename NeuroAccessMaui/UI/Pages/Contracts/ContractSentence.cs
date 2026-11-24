using System.Text;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// One sentence of a contract's text, as the template writes it: its text, and the parameters whose values go in it.
	/// </summary>
	public sealed class ContractSentence
	{
		/// <summary>
		/// Creates a sentence from parts that are already tidied.
		/// </summary>
		/// <param name="Parts">The parts, in reading order.</param>
		/// <param name="ParameterNames">The parameters the sentence uses, each once, in the order they first appear.</param>
		private ContractSentence(IReadOnlyList<ContractSentencePart> Parts, IReadOnlyList<string> ParameterNames)
		{
			this.Parts = Parts;
			this.ParameterNames = ParameterNames;
		}

		/// <summary>
		/// The parts of the sentence, in reading order.
		/// </summary>
		public IReadOnlyList<ContractSentencePart> Parts { get; }

		/// <summary>
		/// The parameters the sentence uses, each once, in the order they first appear.
		/// </summary>
		public IReadOnlyList<string> ParameterNames { get; }

		/// <summary>
		/// Creates a sentence from its parts. Text next to text is joined, runs of spaces and line breaks become one space,
		/// and the spaces at the start and the end are left out.
		/// </summary>
		/// <param name="Parts">The parts, in reading order.</param>
		/// <returns>The sentence, or null when it has nothing but spaces.</returns>
		public static ContractSentence? Create(IEnumerable<ContractSentencePart> Parts)
		{
			List<ContractSentencePart> Joined = [];
			StringBuilder Text = new();

			foreach (ContractSentencePart Part in Parts)
			{
				if (Part.IsParameter)
				{
					AddText(Joined, Text);
					Joined.Add(Part);
				}
				else
					Text.Append(Part.Text);
			}

			AddText(Joined, Text);
			TrimEnds(Joined);

			if (Joined.Count == 0)
				return null;

			List<string> Names = [];
			HashSet<string> Seen = new(StringComparer.Ordinal);

			foreach (ContractSentencePart Part in Joined)
			{
				if (Part.ParameterName is string Name && Seen.Add(Name))
					Names.Add(Name);
			}

			return new ContractSentence(Joined, Names);
		}

		/// <summary>
		/// Adds the text gathered so far as one part, with each run of white space made one space.
		/// </summary>
		/// <param name="Parts">The parts made so far.</param>
		/// <param name="Text">The text gathered since the last parameter. It is emptied.</param>
		private static void AddText(List<ContractSentencePart> Parts, StringBuilder Text)
		{
			if (Text.Length == 0)
				return;

			StringBuilder Tidy = new(Text.Length);
			bool InSpace = false;

			for (int i = 0; i < Text.Length; i++)
			{
				char Ch = Text[i];

				if (char.IsWhiteSpace(Ch))
				{
					if (!InSpace)
						Tidy.Append(' ');

					InSpace = true;
				}
				else
				{
					Tidy.Append(Ch);
					InSpace = false;
				}
			}

			Text.Clear();
			Parts.Add(ContractSentencePart.ForText(Tidy.ToString()));
		}

		/// <summary>
		/// Leaves out the spaces at the start and the end of the sentence, and text parts that are then empty.
		/// </summary>
		/// <param name="Parts">The sentence's parts.</param>
		private static void TrimEnds(List<ContractSentencePart> Parts)
		{
			if (Parts.Count > 0 && !Parts[0].IsParameter)
			{
				string First = Parts[0].Text.TrimStart();

				if (First.Length == 0)
					Parts.RemoveAt(0);
				else
					Parts[0] = ContractSentencePart.ForText(First);
			}

			if (Parts.Count > 0 && !Parts[^1].IsParameter)
			{
				string Last = Parts[^1].Text.TrimEnd();

				if (Last.Length == 0)
					Parts.RemoveAt(Parts.Count - 1);
				else
					Parts[^1] = ContractSentencePart.ForText(Last);
			}
		}
	}
}
