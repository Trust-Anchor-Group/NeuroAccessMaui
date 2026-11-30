namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// What the steps of a new contract know about one of its values, for <see cref="ContractFillRules"/>.
	/// </summary>
	/// <param name="Name">The parameter's name in the template.</param>
	/// <param name="NeedsFix">If the value is missing, or is one the contract doesn't accept, so the contract can't be created
	/// yet. A file the template requires and the user hasn't chosen, or one that doesn't fit, is such a value.</param>
	/// <param name="IsBlank">If the contract's text shows the value as a blank that the user can still fill in.</param>
	public readonly record struct ContractFieldState(string Name, bool NeedsFix, bool IsBlank);
}
