namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// What the steps of a new contract know about one of its values, for <see cref="ContractFillRules"/>.
	/// </summary>
	/// <param name="Name">The parameter's name in the template.</param>
	/// <param name="NeedsFix">If the value is missing, or is one the contract doesn't accept, so the contract can't be created
	/// yet.</param>
	/// <param name="IsMissingFile">If the value is a file the template requires and that has none. The app can't add files, so
	/// such a contract can't be created in the app.</param>
	/// <param name="IsBlank">If the contract's text shows the value as a blank that the user can still fill in.</param>
	public readonly record struct ContractFieldState(string Name, bool NeedsFix, bool IsMissingFile, bool IsBlank);
}
