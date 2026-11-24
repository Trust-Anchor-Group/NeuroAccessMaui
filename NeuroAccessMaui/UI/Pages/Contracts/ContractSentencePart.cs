namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// A part of a sentence in a contract's text: either text, or a parameter whose value goes in its place.
	/// </summary>
	/// <param name="Text">The text, or an empty string for a parameter.</param>
	/// <param name="ParameterName">The name of the parameter, or null for text.</param>
	public readonly record struct ContractSentencePart(string Text, string? ParameterName)
	{
		/// <summary>
		/// If the part is a parameter, rather than text.
		/// </summary>
		public bool IsParameter => this.ParameterName is not null;

		/// <summary>
		/// Creates a part with text.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The part.</returns>
		public static ContractSentencePart ForText(string Text)
		{
			return new ContractSentencePart(Text, null);
		}

		/// <summary>
		/// Creates a part where a parameter's value goes.
		/// </summary>
		/// <param name="Name">The parameter's name.</param>
		/// <returns>The part.</returns>
		public static ContractSentencePart ForParameter(string Name)
		{
			return new ContractSentencePart(string.Empty, Name);
		}
	}
}
