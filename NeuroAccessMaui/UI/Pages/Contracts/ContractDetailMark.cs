namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// How a detail of a contract is marked where the contract's text shows it, with the words for the mark and for the
	/// sheet a tap on it opens.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Made by <see cref="ContractDetailMarkRules.Choose"/>.
	/// </remarks>
	/// <param name="Name">The parameter's name in the template.</param>
	/// <param name="Kind">How the detail is marked.</param>
	/// <param name="Text">What the mark shows: the value, or a word in its place such as "Hidden".</param>
	/// <param name="SpokenText">What screen readers say for the mark: the detail's label and its kind, such as
	/// "Price, encrypted". A plain value and a blank say what they show.</param>
	/// <param name="SheetTitle">The sheet's title: the detail's label, with the value when there is one to show.</param>
	/// <param name="SheetState">The line under the sheet's title, such as "Only people in the contract see this".</param>
	/// <param name="SheetNote">The sheet's sentence about this kind of detail.</param>
	public sealed record ContractDetailMark(string Name, ContractDetailMarkKind Kind, string Text, string SpokenText,
		string SheetTitle, string SheetState, string SheetNote)
	{
		/// <summary>
		/// If the detail gets a mark of its own. A plain value and a blank are shown as they are without one.
		/// </summary>
		public bool IsMarked => this.Kind is not (ContractDetailMarkKind.Plain or ContractDetailMarkKind.Missing);

		/// <summary>
		/// If the mark shows the value itself, rather than a word or a label in its place.
		/// </summary>
		public bool ShowsValue => this.Kind is ContractDetailMarkKind.EncryptedValue or ContractDetailMarkKind.TransientValue or
			ContractDetailMarkKind.RoleSigned;
	}
}
