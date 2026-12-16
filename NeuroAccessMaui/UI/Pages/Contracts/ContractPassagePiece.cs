namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// A piece of a filled-in sentence of a contract: the template's text, a value, or a blank.
	/// </summary>
	/// <param name="Text">The text shown: the template's text, the value, or the label of a missing value.</param>
	/// <param name="Kind">What the piece is.</param>
	/// <param name="ParameterName">The name of the parameter a value or a blank shows, or null for the template's own text.</param>
	public readonly record struct ContractPassagePiece(string Text, ContractPassagePieceKind Kind, string? ParameterName = null);
}
